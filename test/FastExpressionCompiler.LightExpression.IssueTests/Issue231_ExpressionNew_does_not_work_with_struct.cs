using System;


namespace FastExpressionCompiler.LightExpression.IssueTests
{

    public class Issue231_ExpressionNew_does_not_work_with_struct : ITestX
    {
        public void Run(TestRun t)
        {
            Test(t);
        }


        public void Test(TestContext t)
        {
            var newExample = Expression.New(typeof(Example));

            var e = Expression.Lambda<Func<Example>>(newExample);

            var f = e.CompileFast(true);

            Asserts.IsInstanceOf<Example>(f());
        }

        struct Example { }
    }
}
