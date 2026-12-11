using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection.Emit;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests;
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests;
#endif

public class Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values : ITestX
{
    public void Run(TestRun t)
    {
        Original_case(t);
        Not_so_original_case(t);
    }

    private static List<String> _cases = new();
    public static void AddCase(string value) => _cases.Add(value);
    public static void DebugWriteCase(string value, int n) => Debug.WriteLine($"{value}-{n}");

    public void Original_case(TestContext t)
    {
        var number = Parameter(typeof(int), "n");
        var caseMethod = GetType().GetMethod(nameof(AddCase));

        var expr = Lambda<Action<int>>(
            Switch(
                number,
                new SwitchCase[]
                {
                    SwitchCase(Call(null, caseMethod, Constant("1")), Constant(1)),
                    SwitchCase(Call(null, caseMethod, Constant("2")), Constant(2))
                }
            ),
            number);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        fs(1);
        fs(2);
        fs(3);
        Asserts.AreEqual(new[] { "1", "2" }, _cases);
        _cases.Clear();

        var ff = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
        ff.PrintIL();
        ff(1);
        ff(2);
        ff(3);
        Asserts.AreEqual(new[] { "1", "2" }, _cases);
        _cases.Clear();
    }

    public void Not_so_original_case(TestContext t)
    {
        var number = Parameter(typeof(int), "n");
        var caseMethod = GetType().GetMethod(nameof(DebugWriteCase));

        var expr = Lambda<Action<int>>(
            Switch(
                number,
                new SwitchCase[]
                {
                    SwitchCase(Call(null, caseMethod, Constant("Case"), Constant(1)), Constant(1)),
                    SwitchCase(Call(null, caseMethod, Constant("Case"), Constant(2)), Constant(2))
                }
            ),
            number);

        expr.PrintCSharp();
        expr.PrintExpression();

        var fs = expr.CompileSys();
        fs.PrintIL();
        fs(3);

        var ff = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
        ff.PrintIL();
        ff(3);
    }
}