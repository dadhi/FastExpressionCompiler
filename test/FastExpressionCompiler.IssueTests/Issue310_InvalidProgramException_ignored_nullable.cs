
using System;
using System.Linq.Expressions;
#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue310_InvalidProgramException_ignored_nullable : ITestX
    {
        public void Run(TestRun t)
        {
            Test1(t);
            Test2(t);
        }


        public void Test1(TestContext t)
        {
            var p = Parameter(typeof(int), "tmp0");
            var expr =
                Lambda<Action<int>>(Block(
                Convert(p, typeof(int?)),
                Default(typeof(void))), p);

            var f = expr.CompileFast();
            f(2);
        }


        public void Test2(TestContext t)
        {
            var p = Parameter(typeof(int), "tmp0");
            var expr =
                Lambda<Action<int>>(Convert(p, typeof(int?)), new[] { p });
            var f = expr.CompileFast();
            f(2);
        }
    }
}
