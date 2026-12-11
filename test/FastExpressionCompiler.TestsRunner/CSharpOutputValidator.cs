using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using LightExpr = FastExpressionCompiler.LightExpression.Expression;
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
        private int _sysCount;
        private int _lightCount;
        private int _flatCount;
        private int _skippedNull;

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

            if (variant == "System") Interlocked.Increment(ref _sysCount);
            else if (variant == "Light") Interlocked.Increment(ref _lightCount);
            else Interlocked.Increment(ref _flatCount);

            var queue = _captured.GetOrAdd((variant, tag), static _ => new ConcurrentQueue<string>());
            queue.Enqueue(code);

            if (code.Contains("NOT_SUPPORTED_EXPRESSION"))
                _notSupported.Add($"[{variant}] {tag}");

            var wrapped = "void __M() {\n" + code + "\n}";
            var tree = CSharpSyntaxTree.ParseText(wrapped, ParseOptions);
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
            var parityDiffs = CheckParity();
            var structuralErrors = CheckStructuralSemantics();
            var fullCompileErrors = RunFullSemanticCompilationSuite(out var fullCompileCount);

            var total = _sysCount + _lightCount + _flatCount;
            Console.WriteLine();
            Console.WriteLine(
                $"//CSharpOutputValidator: checked {total} PrintCSharp snippets (System: {_sysCount}, Light: {_lightCount}, Flat: {_flatCount}, skipped null: {_skippedNull}, NOT_SUPPORTED: {_notSupported.Count}) + {fullCompileCount} full-compile 3-way parity cases in {sw.ElapsedMilliseconds} ms.");

            var ok = true;
            if (!_syntaxErrors.IsEmpty)
            {
                ok = false;
                Console.WriteLine($"ERROR: {_syntaxErrors.Count} C# syntax errors found:");
                foreach (var err in _syntaxErrors.OrderBy(x => x))
                    Console.WriteLine(err);
            }

            if (parityDiffs.Count > 0)
            {
                ok = false;
                Console.WriteLine($"ERROR: {parityDiffs.Count} System/Light/Flat C# parity differences found:");
                foreach (var diff in parityDiffs)
                    Console.WriteLine(diff);
            }

            if (structuralErrors.Count > 0)
            {
                ok = false;
                Console.WriteLine($"ERROR: {structuralErrors.Count} structural semantic errors found across PrintCSharp snippets:");
                foreach (var err in structuralErrors)
                    Console.WriteLine("  " + err);
            }

            if (fullCompileErrors.Count > 0)
            {
                ok = false;
                Console.WriteLine($"ERROR: {fullCompileErrors.Count} full-compilation / 3-way parity errors found:");
                foreach (var err in fullCompileErrors)
                    Console.WriteLine(err);
            }

            return ok;
        }

        private List<string> CheckStructuralSemantics()
        {
            var sb = new StringBuilder(64 * 1024);
            sb.AppendLine("using System;");
            sb.AppendLine("class __CSharpStructuralCheck {");
            var lineMap = new List<(int StartLine, int EndLine, string Label, string Code)>();
            var currentLine = 2; // 0-based lines already emitted: 0=using, 1=class
            var methodIdx = 0;

            foreach (var kv in _captured.OrderBy(x => x.Key.Variant).ThenBy(x => x.Key.Tag))
            {
                var seq = 0;
                foreach (var code in kv.Value)
                {
                    var startLine = currentLine;
                    sb.Append("void __M").Append(methodIdx++).AppendLine("() {");
                    currentLine++;

                    var normalized = code.Replace("\r\n", "\n");
                    sb.AppendLine(normalized);
                    currentLine += normalized.Count(c => c == '\n') + 1;

                    sb.AppendLine("}");
                    currentLine++;

                    lineMap.Add((startLine, currentLine - 1, $"[{kv.Key.Variant}] {kv.Key.Tag}#{seq++}", code));
                }
            }
            sb.AppendLine("}");

            var tree = CSharpSyntaxTree.ParseText(sb.ToString(), ParseOptions);
            var compilation = CSharpCompilation.Create(
                "__CSharpStructuralCheck",
                new[] { tree },
                GetCoreMetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            var errors = new List<string>();
            var seenMethods = new HashSet<string>(StringComparer.Ordinal);
            foreach (var diag in compilation.GetDiagnostics())
            {
                if (diag.Severity != DiagnosticSeverity.Error || !StructuralSemanticErrorIds.Contains(diag.Id))
                    continue;
                var line = diag.Location.GetLineSpan().StartLinePosition.Line;
                var entry = FindByLine(lineMap, line);
                var key = $"{entry.Label}:{diag.Id}";
                if (seenMethods.Add(key))
                    errors.Add($"{entry.Label} (line {line - entry.StartLine}): {diag.Id} {diag.GetMessage()}");
            }
            return errors;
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
                {
                    diffs.Add($"[{leftName} vs {rightName}] {tag}#{i}:\n  {leftName}: {FirstLines(left[i], 6)}\n  {rightName}: {FirstLines(right[i], 6)}");
                }
            }
        }

        private static List<string> RunFullSemanticCompilationSuite(out int caseCount)
        {
            var cases = new List<(string Name, Expression Sys)>();

            // 1. Power & PowerAssign
            var dp1 = Expression.Parameter(typeof(double), "x");
            var dp2 = Expression.Parameter(typeof(double), "y");
            cases.Add(("Power", Expression.Lambda<Func<double, double, double>>(Expression.Power(dp1, dp2), dp1, dp2)));
            cases.Add(("PowerAssign", Expression.Lambda<Func<double, double, double>>(Expression.PowerAssign(dp1, dp2), dp1, dp2)));

            // 2. OnesComplement & UnaryPlus
            var ip = Expression.Parameter(typeof(int), "n");
            cases.Add(("OnesComplement", Expression.Lambda<Func<int, int>>(Expression.OnesComplement(ip), ip)));
            cases.Add(("UnaryPlus", Expression.Lambda<Func<int, int>>(Expression.UnaryPlus(ip), ip)));

            // 3. Returning block ending in block-assignment
            var xVar = Expression.Variable(typeof(int), "x");
            var tVar = Expression.Variable(typeof(int), "t");
            cases.Add(("ReturnBlockAssign", Expression.Lambda<Func<int, int>>(
                Expression.Block(new[] { xVar },
                    Expression.Assign(xVar, Expression.Block(new[] { tVar },
                        Expression.Assign(tVar, Expression.Add(ip, Expression.Constant(1))),
                        Expression.Multiply(tVar, Expression.Constant(2))))),
                ip)));

            // 4. Special-name calls: get_Item, set_Item, string.get_Chars, property getter
            var listParam = Expression.Parameter(typeof(List<int>), "list");
            var getItem = typeof(List<int>).GetProperty("Item")!.GetGetMethod()!;
            var setItem = typeof(List<int>).GetProperty("Item")!.GetSetMethod()!;
            cases.Add(("ListGetItem", Expression.Lambda<Func<List<int>, int, int>>(
                Expression.Call(listParam, getItem, ip), listParam, ip)));
            cases.Add(("ListSetItem", Expression.Lambda<Action<List<int>, int>>(
                Expression.Call(listParam, setItem, ip, Expression.Constant(99)), listParam, ip)));
            var strParam = Expression.Parameter(typeof(string), "s");
            var getChars = typeof(string).GetProperty("Chars")!.GetGetMethod()!;
            cases.Add(("StringGetChars", Expression.Lambda<Func<string, int, char>>(
                Expression.Call(strParam, getChars, ip), strParam, ip)));

            // 5. Constant escaping & culture-invariant floating/decimal literals
            cases.Add(("StringEscaping", Expression.Lambda<Func<string>>(
                Expression.Constant("a\\b\"c\r\n\0d"))));
            cases.Add(("CharEscaping", Expression.Lambda<Func<char[]>>(
                Expression.NewArrayInit(typeof(char),
                    Expression.Constant('\''),
                    Expression.Constant('\\'),
                    Expression.Constant('\n'),
                    Expression.Constant('\r'),
                    Expression.Constant('\0'),
                    Expression.Constant('\t')))));
            cases.Add(("DoubleSpecials", Expression.Lambda<Func<double[]>>(
                Expression.NewArrayInit(typeof(double),
                    Expression.Constant(1.5),
                    Expression.Constant(double.NaN),
                    Expression.Constant(double.PositiveInfinity),
                    Expression.Constant(double.NegativeInfinity)))));
            cases.Add(("FloatSpecials", Expression.Lambda<Func<float[]>>(
                Expression.NewArrayInit(typeof(float),
                    Expression.Constant(1.5f),
                    Expression.Constant(float.NaN),
                    Expression.Constant(float.PositiveInfinity),
                    Expression.Constant(float.NegativeInfinity)))));
            cases.Add(("DecimalLiteral", Expression.Lambda<Func<decimal>>(
                Expression.Constant(12.34m))));

            // 6. Try/catch/finally returning a value (must NOT emit `return` inside finally -> CS0157)
            var outVar = Expression.Variable(typeof(int), "r");
            var exVar = Expression.Parameter(typeof(InvalidOperationException), "ex");
            cases.Add(("TryCatchFinallyReturningValue", Expression.Lambda<Func<int, int>>(
                Expression.Block(new[] { outVar },
                    Expression.TryCatchFinally(
                        Expression.Add(ip, Expression.Constant(1)),
                        Expression.Block(Expression.Assign(outVar, Expression.Constant(7))),
                        Expression.Catch(exVar, Expression.Constant(-1)))),
                ip)));

            // 7. Nested lambda + ternary + switch + loop
            var yParam = Expression.Parameter(typeof(int), "y");
            cases.Add(("NestedLambda", Expression.Lambda<Func<int, Func<int, int>>>(
                Expression.Lambda<Func<int, int>>(Expression.Add(ip, yParam), yParam),
                ip)));

            caseCount = cases.Count;
            var errors = new List<string>();
            var sb = new StringBuilder(8192);
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("public static class __FullCompileSuite {");

            var lineMap = new List<(int StartLine, int EndLine, string Label, string Code)>();
            var currentLine = 3;

            for (var i = 0; i < cases.Count; ++i)
            {
                var (name, sysExpr) = cases[i];
                var lightExpr = FastExpressionCompiler.LightExpression.FromSysExpressionConverter.ToLightExpression(sysExpr);
                var flatTree = default(FlatExprTree);
                FastExpressionCompiler.FlatExpression.FlatExpressionExtensions.ToFlatExpression(sysExpr, ref flatTree);

                var sysCs = EnsureSemicolon(sysExpr.ToCSharpString(new StringBuilder(256), ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());
                var lightCs = EnsureSemicolon(FastExpressionCompiler.LightExpression.ToCSharpPrinter.ToCSharpString(
                    lightExpr, new StringBuilder(256), LightExpression.ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());
                var flatCs = EnsureSemicolon(FastExpressionCompiler.FlatExpression.ToCSharpPrinter.ToCSharpString(
                    ref flatTree, new StringBuilder(256), FlatExpression.ToCSharpPrinter.EnclosedIn.AvoidParens, stripNamespace: false).ToString());

                if (!string.Equals(sysCs, lightCs, StringComparison.Ordinal))
                    errors.Add($"[FullSuite System vs Light] {name}:\n  System: {sysCs}\n  Light:  {lightCs}");
                if (!string.Equals(sysCs, flatCs, StringComparison.Ordinal))
                    errors.Add($"[FullSuite System vs Flat] {name}:\n  System: {sysCs}\n  Flat:   {flatCs}");

                var startLine = currentLine;
                sb.Append("public static object __Case_").Append(name).AppendLine("() {");
                currentLine++;
                var stmt = "var _ = " + sysCs;
                var normalized = stmt.Replace("\r\n", "\n");
                sb.AppendLine(normalized);
                currentLine += normalized.Count(c => c == '\n') + 1;
                sb.AppendLine("return _;");
                currentLine++;
                sb.AppendLine("}");
                currentLine++;
                lineMap.Add((startLine, currentLine - 1, name, sysCs));
            }
            sb.AppendLine("}");

            var tree = CSharpSyntaxTree.ParseText(sb.ToString(), ParseOptions);
            var compilation = CSharpCompilation.Create(
                "__FullCompileSuite",
                new[] { tree },
                GetCoreMetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            foreach (var diag in compilation.GetDiagnostics())
            {
                if (diag.Severity == DiagnosticSeverity.Error)
                {
                    var line = diag.Location.GetLineSpan().StartLinePosition.Line;
                    var entry = FindByLine(lineMap, line);
                    errors.Add($"[FullCompile {entry.Label}] {diag.Id} {diag.GetMessage()}\n  CODE: {FirstLines(entry.Code, 8)}");
                }
            }

            return errors;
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
            if (lines.Length <= maxLines)
                return string.Join(" | ", lines);
            return string.Join(" | ", lines.Take(maxLines)) + $" | ... (+{lines.Length - maxLines} lines)";
        }
    }
}
