#pragma warning disable CS0219

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{
    public class BlockTests : ITestX
    {
        public void Run(TestRun t)
        {
            Block_local_variable_assignment(t);
            Block_local_variable_assignment_array_closure(t);
            Block_local_variable_assignment_with_lambda_with_param(t);
            Block_local_variable_assignment_with_lambda_with_param_array_closure(t);
            Block_local_variable_assignment_return_with_variable(t);
            Block_local_variable_assignment_return_with_variable_array_closure(t);
            Block_local_variable_assignment_with_member_init(t);
            Block_local_variable_assignment_with_member_init_array_closure(t);
            Block_local_variable_assignment_with_lambda_invoke(t);
            Block_returning_the_nested_lambda_assigning_the_outer_parameter(t);
            Block_calling_non_void_method_returning_the_nested_lambda_assigning_the_outer_parameter(t);
            Block_calling_non_void_method_returning_the_nested_lambda_incrementing_the_outer_parameter(t);
            Block_assigning_local_variable_then_returning_the_nested_lambda_which_reassigns_the_variable(t);
            Block_assigning_local_ValueType_variable_then_returning_the_nested_lambda_which_reassigns_the_variable(t);
            Block_local_variable_assignment_with_lambda_invoke_plus_external_assignment(t);
            Block_local_variable_assignment_with_lambda_invoke_array_closure(t);
            Block_local_variable_assignment_with_lambda_invoke_with_param_override(t);
            Block_local_variable_assignment_with_lambda_invoke_with_param_override_array_closure(t);

        }

        public void Block_local_variable_assignment(TestContext t)
        {
            var variable = Variable(typeof(int));
            var variable2 = Variable(typeof(int));

            var block = Block(new[] { variable, variable2 },
                Assign(variable, Constant(5)),
                Assign(variable2, Constant(6)));

            var e = Lambda<Func<int>>(block);
            e.PrintCSharp();
            var @cs = (Func<int>)(() =>
            {
                int int__58225482 = default;
                int int__54267293 = default;
                int__58225482 = 5;
                return int__54267293 = 6;
            });

            var ff = e.CompileSys();
            ff.PrintIL();

            var fs = e.CompileFast(true);
            fs.PrintIL();

            Asserts.IsNotNull(fs);
            Asserts.AreEqual(6, fs());
        }


        public void Block_local_variable_assignment_array_closure(TestContext t)
        {
            var variables = Vars<int>().Take(2).ToArray();

            var block = Block(new[] { variables[0], variables[1] },
                Assign(variables[0], Constant(5)),
                Assign(variables[1], Constant(6)));

            var lambda = Lambda<Func<int>>(block);

            var fastCompiled = lambda.CompileFast<Func<int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(6, fastCompiled());
        }


        public void Block_local_variable_assignment_with_lambda_invoke(TestContext t)
        {
            var variable = Variable(typeof(int));

            var block = Block(new[] { variable },
                Invoke(Lambda(Assign(variable, Constant(6)))));

            var lambda = Lambda<Func<int>>(block);

#if LIGHT_EXPRESSION
            lambda.PrintCSharp();
#endif

            var s = lambda.CompileSys();
            s.PrintIL("system il");

            var f = lambda.CompileFast<Func<int>>(true);
            f.PrintIL("fec il");

            Asserts.IsNotNull(f);
            Asserts.AreEqual(6, f());
        }

        public static int Inc(int i) => i + 1;


        public void Block_calling_non_void_method_returning_the_nested_lambda_assigning_the_outer_parameter(TestContext t)
        {
            var p = Parameter(typeof(int), "p");

            var lambda = Lambda<Func<int, Func<int>>>(
                Block(
                    Call(null, GetType().GetTypeInfo().GetDeclaredMethod(nameof(Inc)), p),
                    Lambda(Assign(p, Constant(42)))
                ),
                p);

            lambda.PrintCSharp();

            var s = lambda.CompileSys();
            s.PrintIL("system il");

            var f = lambda.CompileFast<Func<int, Func<int>>>(true);
            f.PrintIL("fec il");

            Asserts.IsNotNull(f);
            var ff = f(17);
            Asserts.IsInstanceOf<Func<int>>(ff);

            Asserts.AreEqual(42, ff());
        }


        public void Block_calling_non_void_method_returning_the_nested_lambda_incrementing_the_outer_parameter(TestContext t)
        {
            var p = Parameter(typeof(int), "p");

            var lambda = Lambda<Func<int, Func<int>>>(
                Block(
                    Lambda(PreIncrementAssign(p))
                ),
                p);

            lambda.PrintCSharp();
            var @cs = (Func<int, Func<int>>)((int p) =>
            {
                return (Func<int>)(() =>
                        ++p);
            });
            var f = @cs(17);
            Asserts.AreEqual(18, f());

            var fs = lambda.CompileSys();
            fs.PrintIL();
            f = fs(17);
            Asserts.AreEqual(18, f());

            var ff = lambda.CompileFast(true);
            ff.PrintIL();
            f = ff(17);
            Asserts.IsInstanceOf<Func<int>>(f);
            Asserts.AreEqual(18, f());
        }


        public void Block_returning_the_nested_lambda_assigning_the_outer_parameter(TestContext t)
        {
            var p = Parameter(typeof(int), "p");

            var lambda = Lambda<Func<int, Func<int>>>(
                    Lambda(Assign(p, Constant(42))),
                p);

            lambda.PrintCSharp();

            var s = lambda.CompileSys();
            s.PrintIL("system il");

            var f = lambda.CompileFast<Func<int, Func<int>>>(true);
            f.PrintIL("fec il");

            Asserts.IsNotNull(f);
            var ff = f(17);
            Asserts.IsInstanceOf<Func<int>>(ff);

            Asserts.AreEqual(42, ff());
        }


        public void Block_assigning_local_variable_then_returning_the_nested_lambda_which_reassigns_the_variable(TestContext t)
        {
            var variable = Variable(typeof(string));

            var lambda = Lambda<Func<Func<string>>>(
                Block(new[] { variable },
                    Assign(variable, Constant("35")),
                    Lambda(Assign(variable, Constant("42")))
                )
            );

#if LIGHT_EXPRESSION
            lambda.PrintCSharp();
#endif

            var s = lambda.CompileSys();
            s.PrintIL("system il");

            var f = lambda.CompileFast(true);
            f.PrintIL("fec il");

            Asserts.IsNotNull(f);
            var ff = f();
            Asserts.IsInstanceOf<Func<string>>(ff);
            Asserts.AreEqual("42", ff());
        }


        public void Block_assigning_local_ValueType_variable_then_returning_the_nested_lambda_which_reassigns_the_variable(TestContext t)
        {
            var variable = Variable(typeof(int));

            var lambda = Lambda<Func<Func<int>>>(
                Block(new[] { variable },
                    Assign(variable, Constant(35)),
                    Lambda(Assign(variable, Constant(42)))
                )
            );

            var f = lambda.CompileFast(true);
            Asserts.IsNotNull(f);

            var ff = f();
            Asserts.IsInstanceOf<Func<int>>(ff);
            Asserts.AreEqual(42, ff());
        }


        public void Block_local_variable_assignment_with_lambda_invoke_plus_external_assignment(TestContext t)
        {
            var variable = Variable(typeof(int));

            var block = Block(new[] { variable },
                Assign(variable, Constant(5)),
                Invoke(Lambda(Assign(variable, Constant(6)))));

            var lambda = Lambda<Func<int>>(block);

            var f = lambda.CompileFast<Func<int>>(true);
            Asserts.AreEqual(6, f());
        }


        public void Block_local_variable_assignment_with_lambda_invoke_array_closure(TestContext t)
        {
            var variables = Vars<int>().Take(20).ToArray();

            var block = Block(variables,
                Assign(variables[0], Constant(5)),
                Invoke(Lambda(Assign(variables[0], Constant(6)))));

            var expr = Lambda<Func<int>>(block);

            var f = expr.CompileFast<Func<int>>(true);

            Asserts.IsNotNull(f);
            Asserts.AreEqual(6, f());
        }


        public void Block_local_variable_assignment_with_lambda_with_param(TestContext t)
        {
            var variable = Variable(typeof(int));
            var variable2 = Variable(typeof(int));
            var param = Parameter(typeof(int));

            var block = Block(new[] { variable },
                Assign(variable, Constant(5)),
                Invoke(Lambda(Block(new[] { variable2 },
                Assign(variable2, param)))));

            var lambda = Lambda<Func<int, int>>(block, param);

            var fastCompiled = lambda.CompileFast<Func<int, int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(8, fastCompiled(8));
        }


        public void Block_local_variable_assignment_with_lambda_with_param_array_closure(TestContext t)
        {
            var variables = Vars<int>().Take(20).ToArray();
            var param = Parameter(typeof(int));

            var block = Block(new[] { variables[0] },
                Assign(variables[0], Constant(5)),
                Invoke(Lambda(Block(new[] { variables[1] },
                    Assign(variables[1], param)))));

            var lambda = Lambda<Func<int, int>>(block, param);

            var fastCompiled = lambda.CompileFast<Func<int, int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(8, fastCompiled(8));
        }


        public void Block_local_variable_assignment_with_lambda_invoke_with_param_override(TestContext t)
        {
            var variable = Variable(typeof(int));
            var param = Parameter(typeof(int));

            var block = Block(new[] { variable },
                Assign(variable, Constant(5)),
                Invoke(Lambda(Block(Assign(param, variable)))));

            var lambda = Lambda<Func<int, int>>(block, param);

            var fastCompiled = lambda.CompileFast<Func<int, int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled(8));
        }


        public void Block_local_variable_assignment_with_lambda_invoke_with_param_override_array_closure(TestContext t)
        {
            var variables = Vars<int>().Take(20).ToArray();
            var param = Parameter(typeof(int));

            var block = Block(new[] { variables[0] },
                Assign(variables[0], Constant(5)),
                Invoke(Lambda(Block(Assign(param, variables[0])))));

            var lambda = Lambda<Func<int, int>>(block, param);

            var fastCompiled = lambda.CompileFast<Func<int, int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled(8));
        }


        public void Block_local_variable_assignment_return_with_variable(TestContext t)
        {
            var variable = Variable(typeof(int));

            var block = Block(new[] { variable },
                Assign(variable, Constant(5)),
                variable);

            var lambda = Lambda<Func<int>>(block);

            var fastCompiled = lambda.CompileFast<Func<int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled());
        }


        public void Block_local_variable_assignment_return_with_variable_array_closure(TestContext t)
        {
            var variables = Vars<int>().Take(20).ToArray();

            var block = Block(new[] { variables[0] },
                Assign(variables[0], Constant(5)),
                variables[0]);

            var lambda = Lambda<Func<int>>(block);

            var fastCompiled = lambda.CompileFast<Func<int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled());
        }


        public void Block_local_variable_assignment_with_member_init(TestContext t)
        {
            var variable = Variable(typeof(A));

            var block = Block(new[] { variable },
                Assign(variable, MemberInit(New(
                    typeof(A).GetTypeInfo().DeclaredConstructors.First()),
                    Bind(typeof(A).GetTypeInfo().GetDeclaredProperty("K"), Constant(5)))),
                Property(variable, typeof(A).GetTypeInfo().GetDeclaredProperty("K")));

            var lambda = Lambda<Func<int>>(block);

            var fastCompiled = lambda.CompileFast<Func<int>>();

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled());
        }


        public void Block_local_variable_assignment_with_member_init_array_closure(TestContext t)
        {
            var variables = Vars<A>().Take(20).ToArray();

            var block = Block(new[] { variables[0] },
                Assign(variables[0], MemberInit(New(typeof(A).GetTypeInfo().DeclaredConstructors.First()),
                Bind(typeof(A).GetTypeInfo().GetDeclaredProperty("K"), Constant(5)))),
                Property(variables[0], typeof(A).GetTypeInfo().GetDeclaredProperty("K")));

            var lambda = Lambda<Func<int>>(block);

            var fastCompiled = lambda.CompileFast<Func<int>>(true);

            Asserts.IsNotNull(fastCompiled);
            Asserts.AreEqual(5, fastCompiled());
        }

        private class A
        {
            public int K { get; set; }
        }

        private IEnumerable<ParameterExpression> Vars<T>()
        {
            while (true)
                yield return Variable(typeof(T));
            // ReSharper disable once IteratorNeverReturns
        }
    }
}
