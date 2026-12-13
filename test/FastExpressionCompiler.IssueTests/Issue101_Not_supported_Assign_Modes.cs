using System;
using System.Reflection;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue101_Not_supported_Assign_Modes : ITestX
    {
        public void Run(TestRun t)
        {
            ComplexSupported_MultiPreIncrement(t);
            ComplexSupported_SinglePreIncrement(t);
            PreIncIsSupported(t);
            PostIncIsSupported(t);
            PreDecIsSupported(t);
            PostDecIsSupported(t);
            PreIncShortIsSupported(t);
            PreInc3IsSupported(t);
            Complex2Supported(t);
            Complex3Supported(t);
        }


        public void PreIncIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(1, fastCompiled());
        }


        public void PostIncIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    PostIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(0, fastCompiled());
        }


        public void PreDecIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    PreDecrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(-1, fastCompiled());
        }


        public void PostDecIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    PostDecrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(0, fastCompiled());
        }


        public void PreIncShortIsSupported(TestContext t)
        {
            var eVar = Variable(typeof(short));
            var blockExpr =
                Block(new[] { eVar },
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<short>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(1, fastCompiled());
        }


        public void PreInc3IsSupported(TestContext t)
        {
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    PreIncrementAssign(eVar),
                    PreIncrementAssign(eVar),
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(3, fastCompiled());
        }


        public void ComplexSupported_SinglePreIncrement(TestContext t)
        {
            int j = 0;
            Action a = () => { j++; };
            var eVar = Variable(typeof(int));
            var pVar = Parameter(typeof(Action));
            var blockExpr =
                Block(new[] { eVar },
                    Call(Constant(a), a.GetType().GetTypeInfo().GetDeclaredMethod("Invoke")),
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(1, fastCompiled());
        }


        public void ComplexSupported_MultiPreIncrement(TestContext t)
        {
            int j = 0;
            Action a = () => { j++; };
            var eVar = Variable(typeof(int));
            var pVar = Parameter(typeof(Action));
            var blockExpr =
                Block(new[] { eVar },
                    Call(Constant(a), a.GetType().GetTypeInfo().GetDeclaredMethod("Invoke")),
                    PreIncrementAssign(eVar),
                    PreIncrementAssign(eVar),
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(3, fastCompiled());
        }


        public void Complex2Supported(TestContext t)
        {
            int j = 0;
            Func<int> a = () => { return j++; };
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Call(Constant(a), a.GetType().GetTypeInfo().GetDeclaredMethod("Invoke"))
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            j = 88;
            Asserts.AreEqual(88, fastCompiled());
        }


        public void Complex3Supported(TestContext t)
        {
            int j = 0;
            Func<int> a = () => { return j++; };
            var eVar = Variable(typeof(int));
            var blockExpr =
                Block(new[] { eVar },
                    Call(Constant(a), a.GetType().GetTypeInfo().GetDeclaredMethod("Invoke")),
                    PreIncrementAssign(eVar)
                );

            var lambda = Lambda<Func<int>>(blockExpr);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(1, fastCompiled());
        }
    }
}
