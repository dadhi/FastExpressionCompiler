using System;
using System.Linq.Expressions;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests;
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests;
#endif


public class Issue440_Errors_with_simplified_Switch_cases : ITestX
{
    public void Run(TestRun t)
    {
        Switch_with_single_case_without_default(t);
#if !NETFRAMEWORK
        Switch_with_no_cases_but_default(t);
        // Switch without cases is not supported in .NET 472
        Switch_with_no_cases(t);
#endif
    }


    public void Switch_with_single_case_without_default(TestContext t)
    {
        var label = Label("after_switch");
        var block = Block(
            Switch(
                Constant(1),
                SwitchCase(Goto(label), Constant(1)) // This gets emitted as a conditional with a null False block
            ),
            Label(label),
            Constant(2)
        );

        var expr = Lambda<Func<int>>(block);
        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();

        var sr = fs();
        Asserts.AreEqual(2, sr);

        var ff = expr.CompileFast(false);
        ff.PrintIL();

        var fr = ff();
        Asserts.AreEqual(2, fr);
    }


    public void Switch_with_no_cases(TestContext t)
    {
        var block = Block(
            Switch(
                Constant(1),
                Tools.Empty<SwitchCase>()
            ),
            Constant(2)
        );

        var expr = Lambda<Func<int>>(block);
        expr.PrintCSharp(); // empty switch is not outputted
        var @cs = (Func<int>)(() => //int
        {
            return 2;
        });

        var fs = expr.CompileSys();
        fs.PrintIL();

        var sr = fs();
        Asserts.AreEqual(2, sr);

        var ff = expr.CompileFast(false);
        ff.PrintIL();

        var fr = ff();
        Asserts.AreEqual(2, fr);
    }


    public void Switch_with_no_cases_but_default(TestContext t)
    {
        var block = Block(
            Switch(
                Constant(1),
                Constant(42), // default case
                Tools.Empty<SwitchCase>()
            )
        );

        var expr = Lambda<Func<int>>(block);
        expr.PrintCSharp();
        var @cs = (Func<int>)(() => //int
        {
            switch (1)
            {
                default:
                    return 42;
            }
        });

        var fs = expr.CompileSys();
        fs.PrintIL();

        var sr = fs();
        Asserts.AreEqual(42, sr);

        var ff = expr.CompileFast(false);
        ff.PrintIL();

        var fr = ff();
        Asserts.AreEqual(42, fr);
    }
}