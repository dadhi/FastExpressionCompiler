using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using FlatExprTree = FastExpressionCompiler.FlatExpression.ExprTree;

namespace FastExpressionCompiler.UnitTests
{
    internal sealed class CSharpOutputValidator
    {
        private static readonly CSharpParseOptions ParseOptions =
            CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);

        // Symbol-independent structural semantic diagnostics that always indicate broken generated C#
        // even when external types/namespaces are intentionally stripped in PrintCSharp output.
        private static readonly HashSet<string> StructuralSemanticErrorIds = new(StringComparer.Ordinal)
        {
            "CS0157", // Control cannot leave the body of a finally clause
            "CS0201", // Only assignment, call, increment, decrement, await, and new object expressions can be used as a statement
            "CS0128", // A local variable or function named '...' is already defined in this scope
            "CS0136", // A local or parameter named '...' cannot be declared in this scope because that name is used in an enclosing local scope
            "CS0159", // No such label '...' within the scope of the goto statement
            "CS0163", // Control cannot fall through from one case label to another
            "CS8150", // By-value returns may only be used in methods that return by value
            "CS8152", // Return type mismatch for ref return
        };

        // Tests whose #if LIGHT_EXPRESSION branch intentionally constructs a different expression tree
        // than the C# compiler-generated System expression in #else.
        private static readonly HashSet<string> KnownIntentionalSystemLightDivergence = new(StringComparer.Ordinal)
        {
            "ConvertOperatorsTests.Convert_Func_to_Custom_delegate_should_work",
            "Issue380_Comparisons_with_nullable_types.Test_left_decimal_Nullable_constant",
            "Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation.Case_1_simplified",
            "Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation.Case_1_Simplified_less",
            "Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation.Case_1_Simplified_less_reversed_mul_args",
            "Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation.Original_Case_1",
        };

        // Tests where #if LIGHT_EXPRESSION prints an extra round-tripped `restoredExpr.PrintCSharp()`;
        // snippet #0 is still parity-checked against System.
        private static readonly HashSet<string> KnownLightExtraRoundtripPrint = new(StringComparer.Ordinal)
        {
            "AssignTests.Array_multi_dimensional_index_assign_value_type_block",
            "Issue261_Loop_wih_conditions_fails.Serialize_the_nullable_decimal_array",
            "Issue430_TryCatch_Bad_label_content_in_ILGenerator.Original_case",
        };

        private readonly ConcurrentBag<string> _syntaxErrors = new();
        private readonly ConcurrentBag<string> _notSupported = new();
        private readonly ConcurrentDictionary<(string Variant, string Tag), ConcurrentQueue<string>> _captured = new();
        private int _sysCount, _lightCount, _flatCount, _skippedNull;

        public void Attach()
        {
            TestTools.OnPrintCSharp = (tag, code) => Record("System", tag, code);
            LightExpression.TestTools.OnPrintCSharp = (tag, code) => Record("Light", tag, code);
            FlatExpression.TestTools.OnPrintCSharp = (tag, code) => Record("Flat", tag, code);
        }

        public void Detach()
        {
            TestTools.OnPrintCSharp = null;
            LightExpression.TestTools.OnPrintCSharp = null;
            FlatExpression.TestTools.OnPrintCSharp = null;
        }

        public void Record(string variant, string tag, string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code == "<null expression>")
            {
                Interlocked.Increment(ref _skippedNull);
                return;
            }

            Interlocked.Increment(ref variant == "System" ? ref _sysCount : ref variant == "Light" ? ref _lightCount : ref _flatCount);
            _captured.GetOrAdd((variant, tag), static _ => new ConcurrentQueue<string>()).Enqueue(code);

            if (code.Contains("NOT_SUPPORTED_EXPRESSION"))
                _notSupported.Add($"[{variant}] {tag}");

            var tree = CSharpSyntaxTree.ParseText("void __M() {\n" + code + "\n}", ParseOptions);
            foreach (var diag in tree.GetDiagnostics())
            {
                if (diag.Severity == DiagnosticSeverity.Error)
                {
                    var line = diag.Location.GetLineSpan().StartLinePosition.Line;
                    _syntaxErrors.Add($"[{variant}] {tag} (line {line}): {diag.Id} {diag.GetMessage()}\n  CODE: {FirstLines(code, 8)}");
                    break;
                }
            }
        }

        public bool ReportAndVerify()
        {
            var sw = Stopwatch.StartNew();
            var refs = GetCoreMetadataReferences();
            var parityDiffs = CheckParity();
            var structuralErrors = CheckStructuralSemantics(refs);
            var fullCompileErrors = RunFullSemanticCompilationSuite(refs, out var fullCompileCount);

            var total = _sysCount + _lightCount + _flatCount;
            Console.WriteLine();
            Console.WriteLine(
                $"//CSharpOutputValidator: checked {total} PrintCSharp snippets (System: {_sysCount}, Light: {_lightCount}, Flat: {_flatCount}, skipped null: {_skippedNull}, NOT_SUPPORTED: {_notSupported.Count}) + {fullCompileCount} full-compile 3-way parity cases in {sw.ElapsedMilliseconds} ms.");

            var ok = true;
            ok &= ReportErrors("C# syntax errors", _syntaxErrors.OrderBy(x => x).ToList());
            ok &= ReportErrors("System/Light/Flat C# parity differences", parityDiffs);
            ok &= ReportErrors("structural semantic errors across PrintCSharp snippets", structuralErrors);
            ok &= ReportErrors("full-compilation / 3-way parity errors", fullCompileErrors);
            return ok;
        }

        private static bool ReportErrors(string title, IReadOnlyCollection<string> errors)
        {
            if (errors.Count == 0) return true;
            Console.WriteLine($"ERROR: {errors.Count} {title} found:");
            foreach (var err in errors)
                Console.WriteLine(err);
            return false;
        }

        private List<string> CheckStructuralSemantics(MetadataReference[] refs)
        {
            var sb = new StringBuilder(64 * 1024);
            sb.AppendLine("using System;");
            sb.AppendLine("class __CSharpStructuralCheck {");
            var lineMap = new List<(int StartLine, int EndLine, string Label, string Code)>();
            var currentLine = 2;
            var methodIdx = 0;

            foreach (var kv in _captured.OrderBy(x => x.Key.Variant).ThenBy(x => x.Key.Tag))
            {
                var seq = 0;
                foreach (var code in kv.Value)
                    AppendMethod(sb, ref currentLine, lineMap, $"void __M{methodIdx++}() {{", code, null, $"[{kv.Key.Variant}] {kv.Key.Tag}#{seq++}", code);
            }
            sb.AppendLine("}");

            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var diag in CompileDiagnostics("__CSharpStructuralCheck", sb.ToString(), refs))
            {
                if (!StructuralSemanticErrorIds.Contains(diag.Id)) continue;
                var line = diag.Location.GetLineSpan().StartLinePosition.Line;
                var entry = FindByLine(lineMap, line);
                if (seen.Add($"{entry.Label}:{diag.Id}"))
                    errors.Add($"  {entry.Label} (line {line - entry.StartLine}): {diag.Id} {diag.GetMessage()}");
            }
            return errors;
        }

        private List<string> CheckParity()
        {
            var diffs = new List<string>();
            var byTag = new Dictionary<string, Dictionary<string, string[]>>();
            foreach (var kv in _captured)
            {
                if (!byTag.TryGetValue(kv.Key.Tag, out var variants))
                    byTag[kv.Key.Tag] = variants = new Dictionary<string, string[]>();
                variants[kv.Key.Variant] = kv.Value.ToArray();
            }

            foreach (var kv in byTag.OrderBy(x => x.Key))
            {
                var tag = kv.Key;
                var variants = kv.Value;
                if (variants.TryGetValue("System", out var sys) && variants.TryGetValue("Light", out var light))
                {
                    if (KnownLightExtraRoundtripPrint.Contains(tag))
                    {
                        if (sys.Length > 0 && light.Length > 0 && !string.Equals(sys[0], light[0], StringComparison.Ordinal))
                            diffs.Add($"[System vs Light] {tag}#0:\n  System: {FirstLines(sys[0], 6)}\n  Light: {FirstLines(light[0], 6)}");
                    }
                    else if (!KnownIntentionalSystemLightDivergence.Contains(tag))
                    {
                        CompareVariantLists(diffs, tag, "System", sys, "Light", light);
                    }
                }

                if (variants.TryGetValue("Flat", out var flat))
                {
                    if (variants.TryGetValue("System", out var sys2))
                        CompareVariantLists(diffs, tag, "System", sys2, "Flat", flat);
                    else if (variants.TryGetValue("Light", out var light2))
                        CompareVariantLists(diffs, tag, "Light", light2, "Flat", flat);
                }
            }
            return diffs;
        }

        private static void CompareVariantLists(List<string> diffs, string tag, string leftName, string[] left, string rightName, string[] right)
        {
            if (left.Length != right.Length)
            {
                diffs.Add($"[{leftName} vs {rightName}] {tag}: snippet count mismatch ({left.Length} vs {right.Length})");
                return;
            }
            for (var i = 0; i < left.Length; ++i)
            {
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                    diffs.Add($"[{leftName} vs {rightName}] {tag}#{i}:\n  {leftName}: {FirstLines(left[i], 6)}\n  {rightName}: {FirstLines(right[i], 6)}");
            }
        }

        private static List<string> RunFullSemanticCompilationSuite(MetadataReference[] refs, out int caseCount)
        {
            var dp1 = Expression.Parameter(typeof(double), "x");
            var dp2 = Expression.Parameter(typeof(double), "y");
            var ip = Expression.Parameter(typeof(int), "n");
            var yParam = Expression.Parameter(typeof(int), "y");
            var xVar = Expression.Variable(typeof(int), "x");
            var tVar = Expression.Variable(typeof(int), "t");
            var outVar = Expression.Variable(typeof(int), "r");
            var exVar = Expression.Parameter(typeof(InvalidOperationException), "ex");
            var listParam = Expression.Parameter(typeof(List<int>), "list");
            var strParam = Expression.Parameter(typeof(string), "s");
            var getItem = typeof(List<int>).GetProperty("Item")!.GetGetMethod()!;
            var setItem = typeof(List<int>).GetProperty("Item")!.GetSetMethod()!;
            var getChars = typeof(string).GetProperty("Chars")!.GetGetMethod()!;

            var cases = new (string Name, Expression Sys)[]
            {
                ("Power", Expression.Lambda<Func<double, double, double>>(Expression.Power(dp1, dp2), dp1, dp2)),
                ("PowerAssign", Expression.Lambda<Func<double, double, double>>(Expression.PowerAssign(dp1, dp2), dp1, dp2)),
                ("OnesComplement", Expression.Lambda<Func<int, int>>(Expression.OnesComplement(ip), ip)),
                ("UnaryPlus", Expression.Lambda<Func<int, int>>(Expression.UnaryPlus(ip), ip)),
                ("ReturnBlockAssign", Expression.Lambda<Func<int, int>>(
                    Expression.Block(new[] { xVar },
                        Expression.Assign(xVar, Expression.Block(new[] { tVar },
                            Expression.Assign(tVar, Expression.Add(ip, Expression.Constant(1))),
                            Expression.Multiply(tVar, Expression.Constant(2))))), ip)),
                ("ListGetItem", Expression.Lambda<Func<List<int>, int, int>>(Expression.Call(listParam, getItem, ip), listParam, ip)),
                ("ListSetItem", Expression.Lambda<Action<List<int>, int>>(Expression.Call(listParam, setItem, ip, Expression.Constant(99)), listParam, ip)),
                ("StringGetChars", Expression.Lambda<Func<string, int, char>>(Expression.Call(strParam, getChars, ip), strParam, ip)),
                ("StringEscaping", Expression.Lambda<Func<string>>(Expression.Constant("a\\b\"c\r\n\0d"))),
                ("CharEscaping", Expression.Lambda<Func<char[]>>(Expression.NewArrayInit(typeof(char),
                    Expression.Constant('\''), Expression.Constant('\\'), Expression.Constant('\n'),
                    Expression.Constant('\r'), Expression.Constant('\0'), Expression.Constant('\t')))),
                ("DoubleSpecials", Expression.Lambda<Func<double[]>>(Expression.NewArrayInit(typeof(double),
                    Expression.Constant(1.5), Expression.Constant(double.NaN),
                    Expression.Constant(double.PositiveInfinity), Expression.Constant(double.NegativeInfinity)))),
                ("FloatSpecials", Expression.Lambda<Func<float[]>>(Expression.NewArrayInit(typeof(float),
                    Expression.Constant(1.5f), Expression.Constant(float.NaN),
                    Expression.Constant(float.PositiveInfinity), Expression.Constant(float.NegativeInfinity)))),
                ("DecimalLiteral", Expression.Lambda<Func<decimal>>(Expression.Constant(12.34m))),
                ("TryCatchFinallyReturningValue", Expression.Lambda<Func<int, int>>(
                    Expression.Block(new[] { outVar },
                        Expression.TryCatchFinally(
                            Expression.Add(ip, Expression.Constant(1)),
                            Expression.Block(Expression.Assign(outVar, Expression.Constant(7))),
                            Expression.Catch(exVar, Expression.Constant(-1)))), ip)),
                ("NestedLambda", Expression.Lambda<Func<int, Func<int, int>>>(
                    Expression.Lambda<Func<int, int>>(Expression.Add(ip, yParam), yParam), ip)),
            };

            caseCount = cases.Length;
            var errors = new List<string>();
            var sb = new StringBuilder(8192);
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("public static class __FullCompileSuite {");

            var lineMap = new List<(int StartLine, int EndLine, string Label, string Code)>();
            var currentLine = 3;

            foreach (var (name, sysExpr) in cases)
            {
                var lightExpr = LightExpression.FromSysExpressionConverter.ToLightExpression(sysExpr);
                var flatTree = default(FlatExprTree);
                FlatExpression.FlatExpressionExtensions.ToFlatExpression(sysExpr, ref flatTree);

                var sysCs = EnsureSemicolon(sysExpr.ToCSharpString(new StringBuilder(256), ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());
                var lightCs = EnsureSemicolon(LightExpression.ToCSharpPrinter.ToCSharpString(
                    lightExpr, new StringBuilder(256), LightExpression.ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());
                var flatCs = EnsureSemicolon(FlatExpression.ToCSharpPrinter.ToCSharpString(
                    ref flatTree, new StringBuilder(256), FlatExpression.ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());

                if (!string.Equals(sysCs, lightCs, StringComparison.Ordinal))
                    errors.Add($"[FullSuite System vs Light] {name}:\n  System: {sysCs}\n  Light:  {lightCs}");
                if (!string.Equals(sysCs, flatCs, StringComparison.Ordinal))
                    errors.Add($"[FullSuite System vs Flat] {name}:\n  System: {sysCs}\n  Flat:   {flatCs}");

                AppendMethod(sb, ref currentLine, lineMap, $"public static object __Case_{name}() {{", "var _ = " + sysCs, "return _;", name, sysCs);
            }
            sb.AppendLine("}");

            foreach (var diag in CompileDiagnostics("__FullCompileSuite", sb.ToString(), refs))
            {
                var line = diag.Location.GetLineSpan().StartLinePosition.Line;
                var entry = FindByLine(lineMap, line);
                errors.Add($"[FullCompile {entry.Label}] {diag.Id} {diag.GetMessage()}\n  CODE: {FirstLines(entry.Code, 8)}");
            }
            return errors;
        }

        private static void AppendMethod(
            StringBuilder sb, ref int currentLine,
            List<(int StartLine, int EndLine, string Label, string Code)> lineMap,
            string header, string body, string epilogue, string label, string code)
        {
            var startLine = currentLine;
            sb.AppendLine(header);
            currentLine++;

            var normalized = body.Replace("\r\n", "\n");
            sb.AppendLine(normalized);
            currentLine += normalized.Count(c => c == '\n') + 1;

            if (epilogue != null)
            {
                sb.AppendLine(epilogue);
                currentLine++;
            }
            sb.AppendLine("}");
            currentLine++;

            lineMap.Add((startLine, currentLine - 1, label, code));
        }

        private static IEnumerable<Diagnostic> CompileDiagnostics(string assemblyName, string source, MetadataReference[] refs)
        {
            var tree = CSharpSyntaxTree.ParseText(source, ParseOptions);
            var compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { tree },
                refs,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error);
        }

        private static (int StartLine, int EndLine, string Label, string Code) FindByLine(
            List<(int StartLine, int EndLine, string Label, string Code)> map, int line)
        {
            int lo = 0, hi = map.Count - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var item = map[mid];
                if (line < item.StartLine) hi = mid - 1;
                else if (line > item.EndLine) lo = mid + 1;
                else return item;
            }
            return (0, 0, "<unknown>", "");
        }

        private static string EnsureSemicolon(string s) =>
            s.Length > 0 && s[s.Length - 1] == ';' ? s : s + ";";

        private static MetadataReference[] GetCoreMetadataReferences()
        {
            var refs = new List<MetadataReference>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.IsDynamic || string.IsNullOrEmpty(asm.Location)) continue;
                if (seen.Add(asm.Location))
                    refs.Add(MetadataReference.CreateFromFile(asm.Location));
            }
            return refs.ToArray();
        }

        private static string FirstLines(string text, int maxLines)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            return lines.Length <= maxLines
                ? string.Join(" | ", lines)
                : string.Join(" | ", lines.Take(maxLines)) + $" | ... (+{lines.Length - maxLines} lines)";
        }
    }
}
