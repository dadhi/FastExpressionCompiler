using System;
#if LIGHT_EXPRESSION
using Expr = FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests;
#elif FLAT_EXPRESSION
using Expr = FastExpressionCompiler.FlatExpression.Expr;
namespace FastExpressionCompiler.FlatExpression.UnitTests;
#else
using Expr = System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests;
#endif

public struct IntAddCompileTests : ITestX
{
    public void Run(TestRun t) => Can_add_two_ints(t);

    public void Can_add_two_ints(TestContext t)
    {
        var a = Expr.Parameter(typeof(int), "a");
        var b = Expr.Parameter(typeof(int), "b");
        var expression = Expr.Lambda<Func<int, int, int>>(Expr.Add(a, b), a, b);
        var fast = expression.CompileFast(true);
        if (!t.IsNotNull(fast)) return;
        t.AreEqual(4, fast(1, 3));
    }
}
