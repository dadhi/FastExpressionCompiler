
using System;
using System.Diagnostics;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#elif FLAT_EXPRESSION
using static FastExpressionCompiler.FlatExpression.Expr;
namespace FastExpressionCompiler.FlatExpression.UnitTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public struct ConditionalOperatorsTests : ITestX
    {
        public void Run(TestRun t)
        {
            Ternarary_operator_with_logical_op(t);
            Test_IfThenElse(t);
            IfThen_with_block(t);
            IfThenElse_with_block(t);

            Logical_and(t);
            Logical_or(t);
            Logical_and_with_or(t);
            Logical_and_or_and(t);
            Ternarary_operator_with_equality(t);
            Ternarary_operator_with_not_equality(t);
            Ternarary_operator_with_less_then(t);
            Ternarary_operator_with_greater_then(t);
        }


        public void Logical_and(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<bool>> sExpr = () => x == 1 && s.Contains("S");
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<bool>>();

            Asserts.IsNotNull(dlg);
            Asserts.IsFalse(dlg());
        }


        public void Logical_or(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<bool>> sExpr = () => x == 0 || s.Contains("S");
            var expr = sExpr.FromSysExpression();

            var dele = expr.TryCompile<Func<bool>>();

            Asserts.IsNotNull(dele);
        }


        public void Logical_and_with_or(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<bool>> sExpr = () => x == 1 && (s.Contains("S") || s.Contains("s"));
            var expr = sExpr.FromSysExpression();

            var dele = expr.TryCompile<Func<bool>>();

            Asserts.IsNotNull(dele);
        }


        public void Logical_and_or_and(TestContext tc)
        {
            var f = false;
            var t = true;
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<bool>> sExpr = () =>
                (f || x == 1) && (s.Contains("S") || s.Contains("s")) || t;
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<bool>>();

            Asserts.IsNotNull(dlg);
            Asserts.IsTrue(dlg());
        }


        public void Ternarary_operator_with_equality(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<object>> sExpr = () => x == 1 ? s : string.Empty;
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<object>>();

            Asserts.IsNotNull(dlg);
            Asserts.AreEqual(s, dlg());
        }


        public void Ternarary_operator_with_not_equality(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<object>> sExpr = () => x != 1 ? string.Concat(s, "ccc") : string.Empty;
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<object>>();

            Asserts.IsNotNull(dlg);
            Asserts.AreEqual(string.Empty, dlg());
        }


        public void Ternarary_operator_with_less_then(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<object>> sExpr = () => x < 1 ? string.Concat(s, "ccc") : string.Empty;
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<object>>();

            Asserts.IsNotNull(dlg);
            Asserts.AreEqual(string.Empty, dlg());
        }


        public void Ternarary_operator_with_greater_then(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<object>> sExpr = () => x > 0 ? string.Concat(s, "ccc") : string.Empty;
            var expr = sExpr.FromSysExpression();

            var dlg = expr.TryCompile<Func<object>>();

            Asserts.IsNotNull(dlg);
            Asserts.AreEqual(string.Concat(s, "ccc"), dlg());
        }

        public void Ternarary_operator_with_logical_op(TestContext t)
        {
            var x = 1;
            var s = "Test";
            System.Linq.Expressions.Expression<Func<object>> sExpr = () =>
                x > 0 &&
                (s.Contains("e") && s.Contains("X") ||
                 s.StartsWith("T") && s.EndsWith("t"))
                ? string.Concat(s, "ccc")
                : string.Empty;
            var expr = sExpr.FromSysExpression();
            expr.PrintCSharp();

            var dlg = expr.TryCompile<Func<object>>();

            Asserts.IsNotNull(dlg);
            Asserts.AreEqual(string.Concat(s, "ccc"), dlg());
        }

        public void Test_IfThenElse(TestContext t)
        {
            const bool test = true;

            // This expression represents the conditional block.
            var ifThenElseExpr = IfThenElse(
                Constant(test),
                Call(GetType(),
                    "WriteLine", Type.EmptyTypes,
                    Constant("The condition is true.")
                ),
                Call(GetType(),
                    "WriteLine", Type.EmptyTypes,
                    Constant("The condition is false.")
                )
            );

            // The following statement first creates an expression tree,
            // then compiles it, and then runs it.
            var f = Lambda<Action>(ifThenElseExpr).CompileFast(true);
            Asserts.IsNotNull(f);

            f();
        }

        public static void WriteLine(string s) => Debug.WriteLine(s);


        public void IfThen_with_block(TestContext t)
        {
            var variable = Variable(typeof(int));
            var param = Parameter(typeof(bool));
            var block = Block(new[] { variable },
                Assign(variable, Default(typeof(int))),
                IfThen(
                    param,
                    Assign(variable, Constant(5))
                ),
                variable
            );

            var dlgt = Lambda<Func<bool, int>>(block, param).TryCompile<Func<bool, int>>();

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(5, dlgt(true));
            Asserts.AreEqual(default(int), dlgt(false));
        }


        public void IfThenElse_with_block(TestContext t)
        {
            var variable = Variable(typeof(int));
            var param = Parameter(typeof(bool));
            var block = Block(new[] { variable },
                IfThenElse(
                    param,
                    Assign(variable, Constant(5)),
                    Assign(variable, Constant(6))
                ),
                variable
            );

            var dlgt = Lambda<Func<bool, int>>(block, param).TryCompile<Func<bool, int>>();

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(5, dlgt(true));
            Asserts.AreEqual(6, dlgt(false));
        }
    }
}
