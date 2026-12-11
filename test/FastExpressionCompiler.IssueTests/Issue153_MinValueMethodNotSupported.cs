using System;

#pragma warning disable 659
#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue153_MinValueMethodNotSupported : ITestX
    {
        public void Run(TestRun t)
        {
            Int_MinValue_Should_Work(t);
        }


        public void Int_MinValue_Should_Work(TestContext t)
        {
            var minValueField = typeof(int).GetField("MinValue");
            var minValue = Field(null, minValueField);
            var minValueLambda = Lambda<Func<int>>(minValue);
            var res = minValueLambda.CompileFast(true);
            Asserts.AreEqual(int.MinValue, res());
        }
    }
}