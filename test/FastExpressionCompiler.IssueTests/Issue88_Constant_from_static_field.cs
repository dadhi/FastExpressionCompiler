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
    public class Issue88_Constant_from_static_field : ITestX
    {
        public void Run(TestRun t)
        {
            ConstantFromStaticField(t);
            ConstantFromStaticField2(t);
        }


        public void ConstantFromStaticField(TestContext t)
        {
            var lambda = Lambda<Func<IntPtr>>(Block(Constant(IntPtr.Zero)));
            var compiledB = lambda.CompileFast<Func<IntPtr>>(true);
            Asserts.IsNotNull(compiledB);
            Asserts.AreEqual(IntPtr.Zero, compiledB());
        }


        public void ConstantFromStaticField2(TestContext t)
        {
            var lambda = Lambda<Func<UIntPtr>>(Block(Constant(UIntPtr.Zero)));
            var compiledB = lambda.CompileFast<Func<UIntPtr>>(true);
            Asserts.IsNotNull(compiledB);
            Asserts.AreEqual(UIntPtr.Zero, compiledB());
        }
    }
}
