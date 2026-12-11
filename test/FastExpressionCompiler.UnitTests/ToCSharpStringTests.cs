using System;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public class ToCSharpStringTests : ITestX
    {
        public void Run(TestRun t)
        {
            Outputs_default_null_for_reference_types(t);
            Outputs_closed_generic_type_constant_correctly(t);
            Outputs_type_equals(t);
            Outputs_power_ones_complement_and_unary_plus(t);
            Outputs_indexed_property_calls_and_escaped_literals(t);
            Outputs_return_block_assign_and_try_finally_without_leaving_finally(t);
            TestTools_PrintCSharp_handles_null_and_debug_info(t);
        }


        public void Outputs_closed_generic_type_constant_correctly(TestContext t)
        {
            var e = Lambda<Func<Type>>(Constant(typeof(A<string>)));

            var cs = e.ToCSharpString();

            Asserts.Contains("A<string>", cs);

            var f = e.CompileFast(true);
            Asserts.AreEqual(typeof(A<string>), f());
        }


        public void Outputs_type_equals(TestContext t)
        {
            var p = Parameter(typeof(object), "p");
            var eSealed = TypeEqual(p, typeof(string));
            var eStruct = TypeEqual(p, typeof(int));
            var eArray = TypeEqual(p, typeof(object[]));
            var eOpen = TypeEqual(p, typeof(System.Collections.Generic.List<string>));

            Asserts.AreEqual("(p is string)", eSealed.ToCSharpString());
            Asserts.AreEqual("(p is int)", eStruct.ToCSharpString());
            Asserts.AreEqual("(p.GetType() == typeof(object[]))", eArray.ToCSharpString());
            Asserts.AreEqual("(p.GetType() == typeof(List<string>))", eOpen.ToCSharpString());
        }

        public void Outputs_default_null_for_reference_types(TestContext t)
        {
            Asserts.AreEqual("(string)null", Constant(null, typeof(string)).ToCSharpString());
            Asserts.AreEqual("(string)null", Default(typeof(string)).ToCSharpString());
            Asserts.AreEqual("(List<string>)null", Constant(null, typeof(System.Collections.Generic.List<string>)).ToCSharpString());
            Asserts.AreEqual("(List<string>)null", Default(typeof(System.Collections.Generic.List<string>)).ToCSharpString());
            Asserts.AreEqual("(int?)null", Constant(null, typeof(int?)).ToCSharpString());
            Asserts.AreEqual("(int?)null", Default(typeof(int?)).ToCSharpString());

            Asserts.AreEqual("default(int)", Default(typeof(int)).ToCSharpString());

            var e = Block(
                new[] { Variable(typeof(int), "integer"), Variable(typeof(int?), "maybe_integer"), Variable(typeof(string), "str") },
                Empty()
            );

            Asserts.AreEqual(
                "int integer = default;" + Environment.NewLine +
                "int? maybe_integer = null;" + Environment.NewLine +
                "string str = null;",
                e.ToCSharpString().Trim());
        }

        public void Outputs_power_ones_complement_and_unary_plus(TestContext t)
        {
            var x = Parameter(typeof(double), "x");
            var y = Parameter(typeof(double), "y");
            Asserts.AreEqual("System.Math.Pow(x, y)", Power(x, y).ToCSharpString());

            var n = Parameter(typeof(int), "n");
            Asserts.AreEqual("~n", OnesComplement(n).ToCSharpString());
            Asserts.AreEqual("+n", UnaryPlus(n).ToCSharpString());
        }

        public void Outputs_indexed_property_calls_and_escaped_literals(TestContext t)
        {
            var list = Parameter(typeof(System.Collections.Generic.List<int>), "list");
            var idx = Parameter(typeof(int), "i");
            var getItem = typeof(System.Collections.Generic.List<int>).GetProperty("Item").GetGetMethod();
            var setItem = typeof(System.Collections.Generic.List<int>).GetProperty("Item").GetSetMethod();
            Asserts.AreEqual("list[i]", Call(list, getItem, idx).ToCSharpString());
            Asserts.AreEqual("list[i] = 42;", Call(list, setItem, idx, Constant(42)).ToCSharpString());

            var s = Parameter(typeof(string), "s");
            var getChars = typeof(string).GetProperty("Chars").GetGetMethod();
            Asserts.AreEqual("s[i]", Call(s, getChars, idx).ToCSharpString());

            Asserts.AreEqual("\"a\\\\b\\\"c\\r\\n\\0\"", Constant("a\\b\"c\r\n\0").ToCSharpString());
            Asserts.AreEqual("'\\''", Constant('\'').ToCSharpString());
            Asserts.AreEqual("'\\\\'", Constant('\\').ToCSharpString());
            Asserts.AreEqual("'\\0'", Constant('\0').ToCSharpString());
            Asserts.AreEqual("double.NaN", Constant(double.NaN).ToCSharpString());
            Asserts.AreEqual("double.PositiveInfinity", Constant(double.PositiveInfinity).ToCSharpString());
            Asserts.AreEqual("float.NegativeInfinity", Constant(float.NegativeInfinity).ToCSharpString());
            Asserts.AreEqual("1.5f", Constant(1.5f).ToCSharpString());
        }

        public void Outputs_return_block_assign_and_try_finally_without_leaving_finally(TestContext tr)
        {
            var x = Variable(typeof(int), "x");
            var t = Variable(typeof(int), "t");
            var blkAssign = Lambda<Func<int>>(
                Block(new[] { x },
                    Assign(x, Block(new[] { t },
                        Assign(t, Constant(1)),
                        Add(t, Constant(2))))));
            var blkCs = blkAssign.ToCSharpString();
            Asserts.IsFalse(blkCs.Contains("return //"));
            Asserts.Contains("return x;", blkCs);

            var r = Variable(typeof(int), "r");
            var tryFin = Lambda<Func<int>>(
                Block(new[] { r },
                    TryFinally(
                        Constant(1),
                        Block(Assign(r, Constant(2)), r))));
            var tryCs = tryFin.ToCSharpString();
            var finIdx = tryCs.IndexOf("finally", StringComparison.Ordinal);
            Asserts.IsTrue(finIdx > 0);
            Asserts.IsFalse(tryCs.Substring(finIdx).Contains("return "));

            // Ensure InsertTopFFuncDefinitionOnce does not throw when StringBuilder starts empty (< 6 chars)
            var blockInExpr = Add(Block(Constant(1)), Constant(2));
            var blockInExprCs = blockInExpr.ToCSharpString();
            Asserts.IsTrue(blockInExprCs.StartsWith("T __f<T>"));
        }

        public void TestTools_PrintCSharp_handles_null_and_debug_info(TestContext t)
        {
            var prevHook = TestTools.OnPrintCSharp;
            string capturedTag = null, capturedCode = null;
            try
            {
                TestTools.OnPrintCSharp = (tag, code) =>
                {
                    prevHook?.Invoke(tag, code);
                    if (tag.EndsWith(".TestTools_PrintCSharp_handles_null_and_debug_info", StringComparison.Ordinal))
                    {
                        capturedTag = tag;
                        capturedCode = code;
                    }
                };
                string res = null;
                TestTools.PrintCSharp(null, ref res);
                Asserts.AreEqual("<null expression>", res);
                Asserts.AreEqual("<null expression>", capturedCode);

                var e = Lambda<Func<int>>(Constant(7));
                var f = e.CompileFast(true, CompilerFlags.EnableDelegateDebugInfo);
                var info = f.TryGetDebugInfo();
                info.PrintCSharp();
                Asserts.IsTrue(capturedTag.EndsWith(".TestTools_PrintCSharp_handles_null_and_debug_info"));
                Asserts.IsTrue(capturedCode.StartsWith("var _ = "));
            }
            finally
            {
                TestTools.OnPrintCSharp = prevHook;
            }
        }

        class A<X> { }
    }
}
