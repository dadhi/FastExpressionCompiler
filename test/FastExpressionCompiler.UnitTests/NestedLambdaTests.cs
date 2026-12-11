using System;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public class NestedLambdaTests : ITestX
    {
        public void Run(TestRun t)
        {
            Issue401_What_happens_if_inlined_invocation_of_lambda_overrides_the_same_parameter(t);
            Hmm_I_can_use_the_same_parameter_for_outer_and_nested_lambda(t);
            Using_try_finally_as_arithmetic_operand_use_void_block_in_finally(t);
            Using_try_finally_as_arithmetic_operand(t);
            Nested_lambda_using_outer_parameter(t);
            Nested_lambda_using_outer_parameter_and_closed_value(t);
            Nested_lambda_using_outer_parameter_and_closed_value_deeply_nested_lambda(t);
            Given_composed_expr_with_closure_over_parameters_in_nested_lambda_should_work(t);
            Given_composed_expr_with_closure_over_parameters_used_in_2_levels_of_nested_lambda(t);
            Given_composed_expr_with_closure_over_2_parameters_used_in_2_levels_of_nested_lambda(t);
            Given_composed_expr_with_closure_over_2_same_parameters_used_in_2_levels_of_nested_lambda(t);
            Two_same_nested_lambdas_should_compile_once(t);

            Nested_Hoisted_Func_using_outer_parameter(t);
            Nested_Hoisted_Func_using_outer_parameter_and_closed_value(t);
            Nested_Hoisted_Action_using_outer_parameter_and_closed_value(t);
            Nested_Hoisted_lambda_using_outer_parameter_and_closed_value_deeply_nested_lambda(t);
            Given_hoisted_expr_with_closure_over_parameters_in_nested_lambda_should_work(t);
            Shared_body_lambdas_with_different_types_do_not_collide(t);
            Sibling_nested_lambda_dedup_finds_match_after_child_bearing_sibling(t);
            Concurrent_invocations_with_captured_mutated_variable_do_not_race(t);
            Trivial_nested_lambdas_constant_default_and_identity(t);

        }


        public void Nested_Hoisted_Func_using_outer_parameter(TestContext t)
        {
            System.Linq.Expressions.Expression<Func<string, string>> sExpr = a => GetS(() => a);
            var expr = sExpr.FromSysExpression();

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("a", f("a"));
        }


        public void Nested_Hoisted_Func_using_outer_parameter_and_closed_value(TestContext t)
        {
            var b = new S { Value = "b" };

            System.Linq.Expressions.Expression<Func<string, string>> sExpr = a => GetS(() => b.Append(a));
            var expr = sExpr.FromSysExpression();

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("ba", f("a"));
        }


        public void Nested_Hoisted_Action_using_outer_parameter_and_closed_value(TestContext t)
        {
            // The same hoisted expression: 
            var s = new S();
            System.Linq.Expressions.Expression<Func<Action<string>>> sExpr = () => a => s.SetValue(a);
            var expr = sExpr.FromSysExpression();

            var f = expr.TryCompile<Func<Action<string>>>();

            f()("a");
            Asserts.AreEqual("a", s.Value);
        }

        public void Nested_Hoisted_lambda_using_outer_parameter_and_closed_value_deeply_nested_lambda(TestContext t)
        {
            var b = new S { Value = "b" };

            System.Linq.Expressions.Expression<Func<string, string>> sExpr =
                a => GetS(
                    () => b.Prepend(a,
                        rest => b.Append(rest)));
            var expr = sExpr.FromSysExpression();

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("abb", f("a"));
        }


        public void Given_hoisted_expr_with_closure_over_parameters_in_nested_lambda_should_work(TestContext t)
        {
            System.Linq.Expressions.Expression<Func<object, object>> sExpr = a =>
                new Func<object>(() =>
                    new Func<object>(() => a)())();
            var expr = sExpr.FromSysExpression();

            var func = expr.CompileSys();

            var arg1 = new object();
            Asserts.AreSame(arg1, func(arg1));

            var arg2 = new object();
            Asserts.AreSame(arg2, func(arg2));

            var funcFec = expr.TryCompile<Func<object, object>>();

            Asserts.AreSame(arg1, funcFec(arg1));
            Asserts.AreSame(arg2, funcFec(arg2));
        }

        public static string GetS(Func<string> getS)
        {
            return getS();
        }

        public class S
        {
            public string Value;

            public string Append(string s)
            {
                return Value + s;
            }

            public string Prepend(string s, Func<string, string> restTransform)
            {
                return s + restTransform(Value);
            }

            public void SetValue(string s)
            {
                Value = s;
            }
        }


        public void Nested_lambda_using_outer_parameter(TestContext t)
        {
            // The same hoisted expression: 
            //Expression<Func<string, string>> expr = a => GetS(() => a);

            var aParam = Parameter(typeof(string), "a");
            var expr = Lambda(
                Call(GetType(), nameof(GetS), Type.EmptyTypes,
                    Lambda(aParam)),
                aParam);

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("a", f("a"));
        }


        public void Nested_lambda_using_outer_parameter_and_closed_value(TestContext t)
        {
            var b = new S { Value = "b" };

            // The same hoisted expression: 
            //Expression<Func<string, string>> expr = a => GetS(() => b.Append(a));

            var bExpr = Constant(b);

            var aParam = Parameter(typeof(string), "a");
            var expr = Lambda(
                Call(GetType(), nameof(GetS), Type.EmptyTypes,
                    Lambda(
                        Call(bExpr, "Append", Type.EmptyTypes,
                            aParam))),
                aParam);

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("ba", f("a"));
        }


        public void Nested_lambda_using_outer_parameter_and_closed_value_deeply_nested_lambda(TestContext t)
        {
            var b = new S { Value = "b" };

            // The same hoisted expression: 
            //Expression<Func<string, string>> expr =
            //    a => GetS(
            //        () => b.Prepend(a,
            //            rest => b.Append(rest)));

            var bExpr = Constant(b);

            var aParam = Parameter(typeof(string), "a");
            var bbParam = Parameter(typeof(string), "bb");

            var expr = Lambda(
                Call(GetType(), nameof(GetS), Type.EmptyTypes,
                    Lambda(
                        Call(bExpr, "Prepend", Type.EmptyTypes,
                            aParam,
                            Lambda(Call(bExpr, "Append", Type.EmptyTypes, bbParam),
                                bbParam)))),
                aParam);

            var f = expr.TryCompile<Func<string, string>>();

            Asserts.AreEqual("abb", f("a"));
        }


        public void Given_composed_expr_with_closure_over_parameters_in_nested_lambda_should_work(TestContext t)
        {
            var argExpr = Parameter(typeof(object));
            var funcExpr = Lambda(
                Invoke(Lambda(
                    Invoke(Lambda(argExpr)))),
                argExpr);

            var funcFec = funcExpr.TryCompile<Func<object, object>>();

            var arg1 = new object();
            Asserts.AreSame(arg1, funcFec(arg1));

            var arg2 = new object();
            Asserts.AreSame(arg2, funcFec(arg2));

            Asserts.AreSame(arg1, funcFec(arg1));
        }


        public void Given_composed_expr_with_closure_over_parameters_used_in_2_levels_of_nested_lambda(TestContext t)
        {
            //Func<A, A> funcEthalon = a => a.Increment(() => a.Increment(() => a.Increment(null)));

            var aExpr = Parameter(typeof(A));
            var funcExpr = Lambda(
                Call(aExpr, "Increment", new Type[0],
                    Lambda(
                        Call(aExpr, "Increment", new Type[0],
                            Lambda(
                                Call(aExpr, "Increment", new Type[0],
                                    Constant(null, typeof(Func<A>))
                                )
                            )
                        )
                    )
                ),
                aExpr);

            var func = funcExpr.TryCompile<Func<A, A>>();

            var a1 = new A();
            var result1 = func(a1);
            Asserts.AreEqual(3, result1.X);
            Asserts.AreSame(a1, result1);

            var a2 = new A();
            Asserts.AreSame(a2, func(a2));
        }


        public void Given_composed_expr_with_closure_over_2_parameters_used_in_2_levels_of_nested_lambda(TestContext t)
        {
            Func<A, A, A> funcEthalon = (a, b) => a.Increment(b, () => a.Increment(b, () => a.Increment(b, null, null), () => a), () => a);
            var aa = new A();
            var bb = new A();
            funcEthalon(aa, bb);
            Asserts.AreEqual(3, aa.X);
            Asserts.AreEqual(-3, bb.X);

            var aExpr = Parameter(typeof(A), "a");
            var bExpr = Parameter(typeof(A), "b");

            var aLambdaExpr = Lambda(aExpr);
            var aNullLambdaExpr = Constant(null, typeof(Func<A>));
            var funcExpr = Lambda(
                Call(aExpr, "Increment", new Type[0],
                    bExpr,
                    Lambda(
                        Call(aExpr, "Increment", new Type[0],
                            bExpr,
                            Lambda(
                                Call(aExpr, "Increment", new Type[0],
                                    bExpr,
                                    aNullLambdaExpr,
                                    aNullLambdaExpr
                                )
                            ),
                            aLambdaExpr
                        )
                    ),
                    aLambdaExpr
                ),
                aExpr, bExpr);

            var func = funcExpr.TryCompile<Func<A, A, A>>();

            var a1 = new A();
            var b1 = new A();
            var result1 = func(a1, b1);
            Asserts.AreEqual(3, result1.X);
            Asserts.AreSame(a1, result1);

            var a2 = new A();
            var b2 = new A();
            Asserts.AreSame(a2, func(a2, b2));
        }


        public void Given_composed_expr_with_closure_over_2_same_parameters_used_in_2_levels_of_nested_lambda(TestContext t)
        {
            Func<A, A, A> funcEthalon = (a, b) => a.Increment(b, () => a.Increment(b, () => a.Increment(b, null, null), () => a), () => a);
            var aa = new A();
            funcEthalon(aa, aa);
            Asserts.AreEqual(0, aa.X);

            var aExpr = Parameter(typeof(A));
            var bExpr = Parameter(typeof(A));

            var funcExpr = Lambda(
                Call(aExpr, "Increment", new Type[0],
                    aExpr,
                    Lambda(
                        Call(aExpr, "Increment", new Type[0],
                            aExpr,
                            Lambda(
                                Call(aExpr, "Increment", new Type[0],
                                    aExpr,
                                    Constant(null, typeof(Func<A>)),
                                    Constant(null, typeof(Func<A>))
                                )
                            ),
                            Lambda(aExpr)
                        )
                    ),
                    Lambda(aExpr)
                ),
                aExpr, bExpr);

            var func = funcExpr.TryCompile<Func<A, A, A>>();

            var a1 = new A();
            var result1 = func(a1, a1);
            Asserts.AreEqual(0, result1.X);
            Asserts.AreSame(a1, result1);

            var a2 = new A();
            Asserts.AreSame(a2, func(a2, a2));
        }

        public class A
        {
            public int X { get; private set; }

            public A Increment(Func<A> then)
            {
                X += 1;
                if (then == null)
                    return this;
                return then();
            }

            public A Increment(A b, Func<A> then, Func<A> then2)
            {
                X += 1;
                b.X -= 1;
                if (then == null)
                    return this;
                return then();
            }
        }


        public void Two_same_nested_lambdas_should_compile_once(TestContext t)
        {
            var n = Parameter(typeof(int), "n");
            var add = Lambda<Func<int, int>>(Add(n, Constant(1)), n);

            var m = Parameter(typeof(int), "m");
            var sub = Lambda<Func<int, int>>(Subtract(
                m, Invoke(add, Constant(5))),
                m);

            var e = Lambda<Func<int>>(
                Add(Invoke(sub, Constant(42)),
                    Invoke(add, Constant(13))));

            var f = e.CompileFast(true);
            Asserts.IsNotNull(f);
            Asserts.AreEqual(50, f());
        }


        public void Hmm_I_can_use_the_same_parameter_for_outer_and_nested_lambda(TestContext t)
        {
            var nParam = Parameter(typeof(int), "n");

            var add = Lambda<Func<int, int>>(Add(nParam, Constant(1)), nParam);

            var e = Lambda<Func<int>>(
                Add(
                    Invoke(Lambda<Func<int, int>>(Subtract(nParam, Invoke(add, nParam)), nParam), Constant(42)),
                    Invoke(add, Constant(13))
                ));

            e.PrintCSharp();
            var @cs = (Func<int>)(() =>
                ((Func<int, int>)((int n) =>
                        n - ((Func<int, int>)((int n) =>
                                n + 1)).Invoke(
                            n))).Invoke(
                    42) + ((Func<int, int>)((int n) =>
                        n + 1)).Invoke(
                    13));
            Asserts.AreEqual(13, @cs());

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(13, fs());

            var fi = e.CompileFast(true);
            fi.PrintIL();
            Asserts.AreEqual(13, fi());

            var f = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.AreEqual(13, f());
        }


        public void Using_try_finally_as_arithmetic_operand(TestContext t)
        {
            var n = Parameter(typeof(int), "n");
            var nSaved = Parameter(typeof(int), "nSaved");

            var e = Lambda<Func<int, int>>(
                Subtract(n,
                    Block(
                        new[] { nSaved },
                        TryFinally(
                            Block(
                                Assign(nSaved, n),
                                Add(n, Constant(10))
                            ),
                            Assign(n, nSaved)
                        )
                    )
                ),
                n);

            e.PrintCSharp();

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(-10, fs(42));

            var ff = e.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(-10, ff(42));
        }


        public void Using_try_finally_as_arithmetic_operand_use_void_block_in_finally(TestContext t)
        {
            var n = Parameter(typeof(int), "n");
            var nSaved = Parameter(typeof(int), "nSaved");

            var e = Lambda<Func<int, int>>(
                Subtract(n,
                    Block(
                        new[] { nSaved },
                        TryFinally(
                            Block(
                                Assign(nSaved, n),
                                Add(n, Constant(10))
                            ),
                            Block(typeof(void),
                                Assign(n, nSaved)
                            )
                        )
                    )
                ),
                n);

            e.PrintCSharp();

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(-10, fs(42));

            var ff = e.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(-10, ff(42));
        }


        public void Issue401_What_happens_if_inlined_invocation_of_lambda_overrides_the_same_parameter(TestContext t)
        {
            var np = Parameter(typeof(int));
            var e = Lambda<Func<int, int>>(
                Block(
                    Assign(np, Constant(42)),
                    Invoke(Lambda<Action<int>>(Assign(np, Subtract(np, Constant(2))), np), np),
                    np
                ),
                np);

            e.PrintCSharp();
            var @cs = (Func<int, int>)((int int__54267293) => //int
            {
                int__54267293 = 42;
                ((Action<int>)((int int__54267293) => //void
                {
                    int__54267293 = int__54267293 - 2;
                }))
                .Invoke(
                    int__54267293);
                return int__54267293;
            });
            Asserts.AreEqual(42, @cs(0));

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(42, fs(0));

            var fi = e.CompileFast(true);
            fi.PrintIL();
            Asserts.AreEqual(42, fi(0));

            // just to be sure the both options work
            var ff = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.AreEqual(42, ff(0));
        }

        public void Shared_body_lambdas_with_different_types_do_not_collide(TestContext t)
        {
            var body = Constant(42);
            var p = Parameter(typeof(int), "p");
            var f0 = Lambda<Func<int>>(body);
            var f1 = Lambda<Func<int, int>>(body, p);

            var e = Lambda<Func<int>>(
                Add(Invoke(f0), Invoke(f1, Constant(1))));

            var ff = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.IsNotNull(ff);
            Asserts.AreEqual(84, ff());
        }

        public void Sibling_nested_lambda_dedup_finds_match_after_child_bearing_sibling(TestContext t)
        {
            var shared = Lambda<Func<int>>(Constant(7));
            var outerWithChild = Lambda<Func<Func<int>>>(Lambda<Func<int>>(Constant(3)));

            var e = Lambda<Func<int>>(
                Add(
                    Invoke(Invoke(outerWithChild)),
                    Add(Invoke(shared), Invoke(shared))));

            var ff = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.IsNotNull(ff);
            Asserts.AreEqual(17, ff());
        }

        public void Concurrent_invocations_with_captured_mutated_variable_do_not_race(TestContext t)
        {
            var x = Parameter(typeof(int), "x");
            var v = Variable(typeof(int), "v");
            var e = Lambda<Func<int, int>>(
                Block(
                    new[] { v },
                    Assign(v, x),
                    Invoke(Lambda<Action>(Assign(v, Add(v, Constant(1))))),
                    v),
                x);

            var ff = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.IsNotNull(ff);

            var failures = 0;
            System.Threading.Tasks.Parallel.For(0, 2000, i =>
            {
                if (ff(i) != i + 1)
                    System.Threading.Interlocked.Increment(ref failures);
            });
            Asserts.AreEqual(0, failures);
        }

        public void Trivial_nested_lambdas_constant_default_and_identity(TestContext t)
        {
            var marker = new S { Value = "ok" };
            var x = Parameter(typeof(int), "x");
            var fConstVal = Lambda<Func<int>>(Constant(42));
            var fConstRef = Lambda<Func<S>>(Constant(marker));
            var fConstNull = Lambda<Func<string>>(Constant(null, typeof(string)));
            var fDefault = Lambda<Func<int>>(Default(typeof(int)));
            var fId = Lambda<Func<int, int>>(x, x);

            var e = Lambda<Func<int>>(
                Add(
                    Invoke(fConstVal),
                    Add(
                        Invoke(fDefault),
                        Add(
                            Invoke(fId, Constant(8)),
                            Condition(
                                ReferenceEqual(Invoke(fConstNull), Constant(null, typeof(string))),
                                Property(Field(Invoke(fConstRef), typeof(S).GetField(nameof(S.Value))), nameof(string.Length)),
                                Constant(-100))))));

            var ff = e.CompileFast(true, CompilerFlags.NoInvocationLambdaInlining);
            Asserts.IsNotNull(ff);
            Asserts.AreEqual(52, ff());
        }
    }
}
