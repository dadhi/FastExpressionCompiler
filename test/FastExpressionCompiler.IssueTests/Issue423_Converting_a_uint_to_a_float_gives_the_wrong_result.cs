using System;
using System.Reflection.Emit;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests;
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests;
#endif


public class Issue423_Converting_a_uint_to_a_float_gives_the_wrong_result : ITestX
{
    public void Run(TestRun t)
    {
        Original_case(t);
    }


    public void Original_case(TestContext t)
    {
        var p = Parameter(typeof(uint), "p");
        var expr = Lambda<Func<uint, float>>(Convert(p, typeof(float)), p);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();

        var ff = expr.CompileFast(true, CompilerFlags.EnableDelegateDebugInfo | CompilerFlags.ThrowOnNotSupportedExpression);
        ff.PrintIL();

        ff.AssertOpCodes(
            OpCodes.Ldarg_1,
            OpCodes.Conv_R_Un,
            OpCodes.Conv_R4,
            OpCodes.Ret
        );

        Asserts.AreEqual((float)uint.MaxValue, fs(uint.MaxValue));

        Asserts.AreEqual((float)uint.MaxValue, ff(uint.MaxValue));
    }
}