using System;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue107_Assign_also_works_for_variables : ITestX
    {
        public void Run(TestRun t)
        {
            VariableAssignIsSupported(t);
            VariableAssignIsSupportedWithUneededConstant(t);
            VariableAssignIsSupportedWithConstantReturn(t);
            VariableAddAssignIsSupported(t);
        }


        public void VariableAssignIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Assign(eVar, Constant(7)),
                    eVar
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());
        }


        public void VariableAssignIsSupportedWithUneededConstant(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Assign(eVar, Constant(7)),
                    Constant(9),
                    eVar
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());
        }


        public void VariableAssignIsSupportedWithConstantReturn(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Assign(eVar, Constant(7)),
                    eVar,
                    Constant(9)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(9, fastCompiled());
        }


        public void VariableAddAssignIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Assign(eVar, Constant(7)),
                    AddAssign(eVar, Constant(8)),
                    eVar
                );
            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(15, fastCompiled());
        }
    }
}
