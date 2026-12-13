
using System;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#elif FLAT_EXPRESSION
using static FastExpressionCompiler.FlatExpression.Expr;
namespace FastExpressionCompiler.FlatExpression.UnitTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public struct CoalesceTests : ITestX
    {
        public void Run(TestRun t)
        {
            Coalesce_bodyless_left_null(t);
            Coalesce_bodyless_left_not_null(t);
            Coalesce_block_variable_assign_constant(t);
            Coalesce_block_variable_assign_constant_right_box(t);
            Coalesce_block_variable_assign_constant_right_cast(t);
            Coalesce_block_variable_assign_with_param(t);
        }


        public void Coalesce_bodyless_left_null(TestContext t)
        {
            var a = new object();
            var dlgt = Lambda<Func<object>>(Coalesce(Constant(null), Constant(a))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreSame(a, dlgt());
        }


        public void Coalesce_bodyless_left_not_null(TestContext t)
        {
            var a = new object();
            var dlgt = Lambda<Func<object>>(Coalesce(Constant(a), Constant(new object()))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreSame(a, dlgt());
        }


        public void Coalesce_block_variable_assign_constant(TestContext t)
        {
            var a = new object();
            var variable = Variable(typeof(object));
            var block = Block(new[] { variable },
                Assign(variable, Coalesce(variable, Constant(a))),
                variable);

            var dlgt = Lambda<Func<object>>(block).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreSame(a, dlgt());
        }


        public void Coalesce_block_variable_assign_constant_right_box(TestContext t)
        {
            var variable = Variable(typeof(object));
            var block = Block(new[] { variable },
                Assign(variable, Coalesce(variable, Constant(5))),
                variable);

            var dlgt = Lambda<Func<object>>(block).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(5, dlgt());
        }


        public void Coalesce_block_variable_assign_constant_right_cast(TestContext t)
        {
            var a = new A();
            var variable = Variable(typeof(object));
            var block = Block(new[] { variable },
                Assign(variable, Coalesce(variable, Constant(a))),
                variable);

            var dlgt = Lambda<Func<object>>(block).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(a, dlgt());
        }


        public void Coalesce_block_variable_assign_with_param(TestContext t)
        {
            var a = new object();
            var variable = Variable(typeof(object));
            var param = Variable(typeof(object));
            var param2 = Variable(typeof(object));
            var block = Block(new[] { variable },
                Assign(variable, Coalesce(param, param2)),
                variable);

            var dlgt = Lambda<Func<object, object, object>>(block, param, param2).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreSame(a, dlgt(null, a));
            Asserts.AreSame(a, dlgt(a, new object()));
        }

        private class A { }
    }
}
