using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public class TryCatchTests : ITestX
    {
        public void Run(TestRun t)
        {
            Can_return_nested_catch_block_result(t);
            Can_handle_the_exception_and_return_result_from_TryCatch_block(t);
            Issue424_Can_be_nested_in_call_expression(t);
            Can_be_nested_in_binary(t);
            Can_catch_exception(t);
            Can_execute_finally(t);
            Can_use_exception_parameter(t);
            Can_return_from_catch_block(t);
            Can_return_with_return_goto_from_the_catch_block(t);
            Can_throw_an_exception(t);
            Can_return_from_try_block_using_label(t);
            Can_return_from_catch_block_using_label(t);
            Can_return_try_block_result_using_label_from_the_inner_try(t);
            Can_return_from_try_block_using_goto_to_label_with_default_value(t);
            Can_return_from_try_block_using_goto_to_label_with_the_more_code_after_label(t);
            Can_rethrow(t);
            Can_rethrow_void(t);
            Can_rethrow_or_wrap(t);
            Can_rethrow_or_suppress(t);

        }


        public void Can_catch_exception(TestContext t)
        {
            var expr = Lambda<Action>(TryCatch(
                    Throw(Constant(new DivideByZeroException())),
                    Catch(typeof(DivideByZeroException),
                        Throw(Constant(new InvalidTimeZoneException())
                    )
                )
            ));

            var func = expr.CompileFast(true);

            Asserts.IsNotNull(func);
            Asserts.Throws<InvalidTimeZoneException>(() => func());
        }

        public class InvalidDataSourceException : Exception { }

        public void Can_execute_finally(TestContext t)
        {
            var expr = Lambda<Action>(
                TryCatchFinally(
                    Throw(Constant(new DivideByZeroException())),
                    Throw(Constant(new InvalidDataSourceException())),
                    Catch(typeof(DivideByZeroException),
                        Throw(Constant(new InvalidTimeZoneException())
                    )
                )
            ));

            var func = expr.CompileFast(true);

            Asserts.IsNotNull(func);
            Asserts.Throws<InvalidDataSourceException>(() => func());
        }

        public void Can_handle_the_exception_and_return_result_from_TryCatch_block(TestContext t)
        {
            var aParamExpr = Parameter(typeof(string), "a");
            var exParamExpr = Parameter(typeof(Exception), "ex");

            var body = TryCatch(
                Call(typeof(int).GetTypeInfo().DeclaredMethods.First(m => m.Name == nameof(int.Parse)),
                    aParamExpr
                ),
                Catch(exParamExpr,
                    Condition(
                        GreaterThan(
                            Property(
                                Property(exParamExpr, typeof(Exception).GetTypeInfo()
                                    .DeclaredProperties.First(p => p.Name == nameof(Exception.Message))),
                                typeof(string).GetTypeInfo()
                                    .DeclaredProperties.First(p => p.Name == nameof(string.Length))
                            ),
                            Constant(0)),
                        Constant(47),
                        Constant(0)
                    ))
            );

            var fe = Lambda<Func<string, int>>(body, aParamExpr);

            fe.PrintCSharp();
            // should print this:
            var @cs = (Func<string, int>)((string a) => //int
            {
                try
                {
                    return int.Parse(a);
                }
                catch (Exception ex)
                {
                    return (ex.Message.Length > 0) ? 47 : 0;
                }
            });

            var fs = fe.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(47, fs("A"));
            Asserts.AreEqual(123, fs("123"));

            var ff = fe.CompileFast(ifFastFailedReturnNull: true);
            ff.PrintIL();
            Asserts.AreEqual(47, ff("A"));
            Asserts.AreEqual(123, ff("123"));
        }

        public void Can_use_exception_parameter(TestContext t)
        {
            var exPar = Parameter(typeof(Exception), "exc");
            var getExceptionMessage = typeof(Exception)
                .GetProperty(nameof(Exception.Message), BindingFlags.Public | BindingFlags.Instance).GetMethod;
            var writeLine = typeof(Debug).GetMethod(nameof(Debug.WriteLine), new[] { typeof(string) });

            var expr = Lambda<Action>(TryCatch(
                Throw(Constant(new DivideByZeroException())),
                Catch(
                    exPar,
                    Call(
                        writeLine,
                        Call(exPar, getExceptionMessage)
                    )
                )
            ));

            var func = expr.CompileFast(true);
            Asserts.IsNotNull(func);
            func();
        }


        public void Can_return_from_catch_block(TestContext t)
        {
            var expr = Lambda<Func<bool>>(TryCatch(
                Block(
                    Throw(Constant(new DivideByZeroException())),
                    Constant(false)
                ),
                Catch(typeof(DivideByZeroException),
                    Constant(true)
                )
            ));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL("sys");
            Asserts.IsTrue(fs());

            var f = expr.CompileFast(true);
            f.PrintIL("fec");
            Asserts.IsTrue(f());
        }


        public void Can_return_with_return_goto_from_the_catch_block(TestContext t)
        {
            var returnLabel = Label(typeof(bool));

            var expr = Lambda<Func<bool>>(TryCatch(
                Block(
                    Throw(Constant(new DivideByZeroException())),
                    Constant(false)
                ),
                Catch(typeof(DivideByZeroException),
                    Block(
                        Return(returnLabel, Constant(true)),
                        Label(returnLabel, Constant(false))
                    )
                )
            ));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL("sys");
            Asserts.IsTrue(fs());

            var f = expr.CompileFast();
            f.PrintIL("fec");
            Asserts.IsTrue(f());
        }


        public void Can_throw_an_exception(TestContext t)
        {
            var expr = Lambda<Action>(Throw(Constant(new DivideByZeroException())));

            var func = expr.CompileFast(true);

            Asserts.IsNotNull(func);
            Asserts.Throws<DivideByZeroException>(() => func());
        }


        public void Can_return_from_try_block_using_label(TestContext t)
        {
            var returnLabel = Label(typeof(string));

            var expr = Lambda<Func<string>>(
                Block(
                    TryCatch(
                        Return(returnLabel, Constant("From Try block"), typeof(string)),
                        Catch(
                            typeof(Exception),
                            Return(returnLabel, Constant("From Catch block"), typeof(string))
                        )
                    ),
                    Label(returnLabel, Default(returnLabel.Type))));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual("From Try block", fs());

            var ff = expr.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual("From Try block", ff());
        }


        public void Can_return_from_try_block_using_goto_to_label_with_default_value(TestContext t)
        {
            var label = Label(typeof(string));
            var result = Parameter(typeof(string), "s");

            var expr = Lambda<Func<string>>(Block(
                typeof(string),
                new[] { result },
                TryCatch(
                        Goto(label, Constant("From Try block"), typeof(string)),
                    Catch(typeof(Exception),
                        Goto(label, Constant("From Catch block"), typeof(string))
                    )
                ),
                Label(label, result)
            ));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual("From Try block", fs());

            var ff = expr.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual("From Try block", ff());
        }


        public void Can_return_from_try_block_using_goto_to_label_with_the_more_code_after_label(TestContext t)
        {
            var label = Label(typeof(void));
            var result = Parameter(typeof(string), "s");

            var expr = Lambda<Func<string>>(Block(
                new[] { result },
                TryCatch(
                        // Block(
                        // Assign(result, Constant("trying...")),
                        Goto(label, Constant("From Try block"), typeof(string)),
                    Catch(typeof(Exception),
                        // Block(
                        // Assign(result, Constant("catching..."))
                        Goto(label, Constant("From Catch block"), typeof(string))
                    )
                ),
                Label(label),
                Assign(result, Constant("the end")),
                result
            ));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual("the end", fs());

            var ff = expr.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual("the end", ff());
        }


        public void Can_return_from_catch_block_using_label(TestContext t)
        {
            var returnLabel = Label(typeof(string));

            var expr = Lambda<Func<string>>(
                Block(
                    TryCatch(
                        Throw(New(typeof(Exception).GetConstructor(Type.EmptyTypes)), typeof(string)),
                        Catch(typeof(Exception), Return(returnLabel, Constant("From Catch block"), typeof(string)))
                    ),
                    Label(returnLabel, Default(returnLabel.Type))
                ));

            expr.PrintCSharp();

            var funcSys = expr.CompileSys();
            Asserts.AreEqual("From Catch block", funcSys());

            var func = expr.CompileFast(true);
            Asserts.AreEqual("From Catch block", func());

            var funcWithoutClosure = expr.TryCompileWithoutClosure<Func<string>>();// ?? expr.CompileSys();
            Asserts.IsNull(funcWithoutClosure);
        }


        public void Can_return_try_block_result_using_label_from_the_inner_try(TestContext t)
        {
            var returnType = typeof(string);
            var innerReturnLabel = Label(returnType);
            var outerReturnLabel = Label(returnType);

            var expr = Lambda<Func<string>>(Block(
                TryCatch(
                    Return(
                        outerReturnLabel,
                        Block(
                            TryCatch(
                                Return(innerReturnLabel, Constant("From inner Try block"), returnType),
                                Catch(typeof(Exception),
                                    Return(innerReturnLabel, Constant("From inner Catch block"), returnType)
                                )
                            ),
                            Label(innerReturnLabel, Default(innerReturnLabel.Type))),
                        returnType),
                    Catch(typeof(Exception),
                        Return(outerReturnLabel, Constant("From outer Catch block"), returnType)
                    )
                ),
                Label(outerReturnLabel, Default(outerReturnLabel.Type))));

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual("From inner Try block", fs());

            var ff = expr.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual("From inner Try block", ff());
        }

        public void Can_return_nested_catch_block_result(TestContext t)
        {
            var returnType = typeof(string);
            var innerReturnLabel = Label(returnType);
            var outerReturnLabel = Label(returnType);

            var expr = Lambda<Func<string>>(Block(
                TryCatch(
                    Return(
                        outerReturnLabel,
                        Block(
                            TryCatch(
                                Throw(New(typeof(Exception).GetConstructor(Type.EmptyTypes)), returnType),
                                Catch(
                                    typeof(Exception),
                                    Return(innerReturnLabel, Constant("From inner Catch block"), returnType)
                                )
                            ),
                            Label(innerReturnLabel, Default(innerReturnLabel.Type))),
                        returnType),
                    Catch(
                        typeof(Exception),
                        Return(outerReturnLabel, Constant("From outer Catch block"), returnType)
                    )
                ),
                Label(outerReturnLabel, Default(outerReturnLabel.Type))));

            expr.PrintCSharp();
            var _ = (Func<string>)(() => //string
            {
                try
                {
                    try
                    {
                        throw new Exception();
                    }
                    catch (Exception)
                    {
                        return "From inner Catch block";
                    }
                    string_0:;
                }
                catch (Exception)
                {
                    return "From outer Catch block";
                }
                string_1:;
            });

            var func = expr.CompileFast(true);

            Asserts.IsNotNull(func);
            Asserts.AreEqual("From inner Catch block", func());
        }

        public void Can_rethrow(TestContext t)
        {
            var exceptions = new System.Collections.Generic.List<Exception>();
            var pFn = Parameter(typeof(Func<string>), "fn");
            var pEx = Parameter(typeof(Exception), "ex");
            var expr = Lambda<Func<Func<string>, string>>(
                TryCatch(
                    Invoke(pFn),
                    Catch(
                        pEx,
                        Block(
                            Invoke(Constant(new Action<Exception>(exceptions.Add)), pEx),
                            Rethrow(typeof(string))
                        )
                    )
                ),
                pFn
            );

            var compiledFast = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            var compiled = expr.CompileSys();
            compiledFast.PrintIL();

            // no exception
            Asserts.AreEqual("ok", compiledFast(() => "ok"));
            Asserts.AreEqual("ok", compiled(() => "ok"));
            // rethrown exception
            Asserts.AreEqual(0, exceptions.Count);
            Asserts.Throws<ArgumentException>(() => compiledFast(() => { throw new ArgumentException(); }));
            Asserts.AreEqual(1, exceptions.Count);
            Asserts.Throws<ArgumentException>(() => compiled(() => { throw new ArgumentException(); }));
            Asserts.AreEqual(2, exceptions.Count);
        }


        public void Can_rethrow_void(TestContext t)
        {
            var pFn = Parameter(typeof(Action), "fn");
            var pEx = Parameter(typeof(Exception), "ex");
            var expr = Lambda<Action<Action>>(
                TryCatch(
                    Invoke(pFn),
                    Catch(
                        pEx,
                        Rethrow(typeof(void))
                    )
                ),
                pFn
            );

            var compiledFast = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            var compiled = expr.CompileSys();
            compiledFast.PrintIL();

            // no exception
            var executed = 0;
            compiledFast(() => executed++);
            Asserts.AreEqual(1, executed);
            compiled(() => executed++);
            Asserts.AreEqual(2, executed);
            // rethrown exception
            Asserts.Throws<ArgumentException>(() => compiledFast(() => { throw new ArgumentException(); }));
            Asserts.Throws<ArgumentException>(() => compiled(() => { throw new ArgumentException(); }));
        }


        public void Can_rethrow_or_wrap(TestContext t)
        {
            var pFn = Parameter(typeof(Func<string>), "fn");
            var pEx = Parameter(typeof(Exception), "ex");
            var expr = Lambda<Func<Func<string>, string>>(
                TryCatch(
                    Invoke(pFn),
                    Catch(
                        pEx,
                        // ex is ArgumentException ? throw : throw new Exception("wrapped", ex);
                        Condition(
                            TypeIs(pEx, typeof(ArgumentException)),
                            Rethrow(typeof(string)),
                            Throw(
                                New(typeof(Exception).GetConstructor(new[] { typeof(string), typeof(Exception) }), Constant("wrapped"), pEx),
                                typeof(string)
                            )
                        )
                    )
                ),
                pFn
            );

            var compiledFast = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            var compiled = expr.CompileSys();
            compiledFast.PrintIL();

            // no exception
            Asserts.AreEqual("ok", compiledFast(() => "ok"));
            Asserts.AreEqual("ok", compiled(() => "ok"));
            // rethrown exception
            Asserts.Throws<ArgumentException>(() => compiledFast(() => { throw new ArgumentException(); }));
            Asserts.Throws<ArgumentException>(() => compiled(() => { throw new ArgumentException(); }));
            // wrapped exception
            var exception = Asserts.Throws<Exception>(() => compiledFast(() => { throw new InvalidOperationException(); }));
            Asserts.AreEqual("wrapped", exception.Message);
            Asserts.IsInstanceOf<InvalidOperationException>(exception.InnerException);
            exception = Asserts.Throws<Exception>(() => compiled(() => { throw new InvalidOperationException(); }));
            Asserts.AreEqual("wrapped", exception.Message);
            Asserts.IsInstanceOf<InvalidOperationException>(exception.InnerException);
        }


        public void Can_rethrow_or_suppress(TestContext t)
        {
            var pFn = Parameter(typeof(Func<string>), "fn");
            var pEx = Parameter(typeof(Exception), "ex");
            var expr = Lambda<Func<Func<string>, string>>(
                TryCatch(
                    Invoke(pFn),
                    Catch(
                        pEx,
                        // ex is ArgumentException ? throw : "exception suppressed";
                        Condition(
                            TypeIs(pEx, typeof(ArgumentException)),
                            Rethrow(typeof(string)),
                            Constant("exception suppressed")
                        )
                    )
                ),
                pFn
            );

            var compiledFast = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            var compiled = expr.CompileSys();
            compiledFast.PrintIL();

            // no exception
            Asserts.AreEqual("ok", compiledFast(() => "ok"));
            Asserts.AreEqual("ok", compiled(() => "ok"));
            // rethrown exception
            Asserts.Throws<ArgumentException>(() => compiledFast(() => { throw new ArgumentException(); }));
            Asserts.Throws<ArgumentException>(() => compiled(() => { throw new ArgumentException(); }));
            // caught exception
            Asserts.AreEqual("exception suppressed", compiledFast(() => { throw new InvalidOperationException(); }));
            Asserts.AreEqual("exception suppressed", compiled(() => { throw new InvalidOperationException(); }));

            // throw null;
        }


        public void Can_be_nested_in_binary(TestContext t)
        {
            var p = Parameter(typeof(Func<int>), "p");
            var expr = Lambda<Func<Func<int>, int>>(Add(
                Constant(1),
                TryCatch(
                    Invoke(p),
                    Catch(typeof(Exception),
                        Constant(0)
                    )
                )
            ), p);

            expr.PrintCSharp();

            var fs = expr.CompileSys();
            Asserts.AreEqual(3, fs(() => 2));
            Asserts.AreEqual(1, fs(() => throw new Exception()));

            var ff = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            Asserts.AreEqual(3, ff(() => 2));
            Asserts.AreEqual(1, ff(() => throw new Exception()));
        }


        public void Issue424_Can_be_nested_in_call_expression(TestContext t)
        {
            var pa = Parameter(typeof(Func<string>), "pa");
            var pb = Parameter(typeof(Func<string>), "pb");
            var pc = Parameter(typeof(Func<string>), "pc");
            var ex = Parameter(typeof(Exception), "ex");
            var expr = Lambda<Func<Func<string>, Func<string>, Func<string>, string>>(
                Call(
                    typeof(TryCatchTests).GetTypeInfo().DeclaredMethods.First(m => m.Name == nameof(TestMethod)),
                    TryCatch(
                        Invoke(pa),
                        Catch(ex,
                            Property(ex, "Message")
                        )
                    ),
                    TryCatch(
                        Invoke(pb),
                        Catch(ex,
                            Property(ex, "Message")
                        )
                    ),
                    TryCatch(
                        Invoke(pc),
                        Catch(ex,
                            Property(ex, "Message")
                        )
                    )
                ),
                pa, pb, pc);

            expr.PrintCSharp();
            T __f<T>(System.Func<T> f) => f();
            var @cs = (Func<Func<string>, Func<string>, Func<string>, string>)((
                Func<string> pa,
                Func<string> pb,
                Func<string> pc) => //string
                TryCatchTests.TestMethod(
                __f(() =>
                {
                    try
                    {
                        return pa.Invoke();
                    }
                    catch (Exception ex)
                    {
                        return ex.Message;
                    }
                }),
                __f(() =>
                {
                    try
                    {
                        return pb.Invoke();
                    }
                    catch (Exception ex)
                    {
                        return ex.Message;
                    }
                }),
                __f(() =>
                {
                    try
                    {
                        return pc.Invoke();
                    }
                    catch (Exception ex)
                    {
                        return ex.Message;
                    }
                })));

            Asserts.AreEqual("a b c", @cs(() => "a", () => "b", () => "c"));
            Asserts.AreEqual("a errB c", @cs(() => "a", () => throw new Exception("errB"), () => "c"));

            var fs = expr.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual("a b c", fs(() => "a", () => "b", () => "c"));
            Asserts.AreEqual("a errB c", fs(() => "a", () => throw new Exception("errB"), () => "c"));

            var ff = expr.CompileFast(true, CompilerFlags.ThrowOnNotSupportedExpression);
            ff.PrintIL();
            Asserts.AreEqual("a b c", ff(() => "a", () => "b", () => "c"));
            Asserts.AreEqual("a errB c", ff(() => "a", () => throw new Exception("errB"), () => "c"));
        }

        public static string TestMethod(string a, string b, string c) => $"{a} {b} {c}";
    }
}
