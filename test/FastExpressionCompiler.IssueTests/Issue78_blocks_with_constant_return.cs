using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{
    public class Issue78_blocks_with_constant_return : ITestX
    {
        public void Run(TestRun t)
        {
            BlockWithConstantReturnIsSupported(t);
            MultipleConstantReturnsAreRemoved(t);
            ConstantReturnIsSupported(t);
            ConstantReturnIsSupported2(t);
            Block1(t);
            Block2(t);
        }


        public void BlockWithConstantReturnIsSupported(TestContext t)
        {
            var ret = Block(Label(Label(typeof(int)), Constant(7)));
            var lambda = Lambda<Func<int>>(ret);
            var fastCompiled = lambda.CompileFast<Func<int>>(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());
        }


        public void MultipleConstantReturnsAreRemoved(TestContext t)
        {
            var ret = Block(Constant(7), Constant(7), Constant(7));
            var lambda = Lambda<Func<int>>(ret);
            var fastCompiled = lambda.CompileFast<Func<int>>(true, CompilerFlags.EnableDelegateDebugInfo);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());

            fastCompiled.AssertOpCodes(
                OpCodes.Ldc_I4_7,
                OpCodes.Ret
            );
        }


        public void ConstantReturnIsSupported(TestContext t)
        {
            var lambda = Lambda<Func<int>>(Label(Label(typeof(int)), Constant(7)));
            var fastCompiled = lambda.CompileFast<Func<int>>(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());
        }


        public void ConstantReturnIsSupported2(TestContext t)
        {
            var varr = Variable(typeof(int), "xxx");
            var assign = Assign(varr, Constant(7));
            var lambda = Lambda<Func<int>>(Block(new List<ParameterExpression> { varr }, assign, Label(Label(typeof(int)), varr)));
            var fastCompiled = lambda.CompileFast<Func<int>>(true);
            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(7, fastCompiled());
        }


        public void Block1(TestContext t)
        {
            var ret = Block(Constant(7));
            var lambda = Lambda<Action>(ret);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            fastCompiled();
        }


        public void Block2(TestContext t)
        {
            var p = Parameter(typeof(object));
            var ret = Block(Convert(p, typeof(string)));
            var lambda = Lambda<Action<object>>(ret, p);
            var fastCompiled = lambda.CompileFast(true);
            Asserts.IsNotNull(fastCompiled);
            fastCompiled("a");
            Asserts.Throws<InvalidCastException>(() => fastCompiled(1));
        }
    }
}
