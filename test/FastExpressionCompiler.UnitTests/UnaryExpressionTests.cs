using System;
using System.Reflection.Emit;
using SysExpr = System.Linq.Expressions;
#pragma warning disable CS0649
#if LIGHT_EXPRESSION
using ExpressionType = System.Linq.Expressions.ExpressionType;
using Expr = FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#elif FLAT_EXPRESSION
using ExpressionType = System.Linq.Expressions.ExpressionType;
using Expr = FastExpressionCompiler.FlatExpression.Expr;
namespace FastExpressionCompiler.FlatExpression.UnitTests
#else
using System.Linq.Expressions;
using Expr = System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{
    public struct UnaryExpressionTests : ITestX
    {
        public void Run(TestRun t)
        {
            PostDecrementAssign_compiles(t);
            ArrayOfStructParameter_MemberPostDecrementAssign_works(t);
            ArrayOfStructParameter_MemberPreDecrementAssign_works(t);
            ArrayLength_compiles(t);
            Convert_compiles(t);
            ConvertChecked_compiles(t);
            ConvertToFloat(t);
            Increment_Constant_compiles(t);
            Decrement_compiles(t);
            Increment_compiles(t);
            IsFalse_compiles(t);
            IsFalse_nullable_compiles(t);
            IsTrue_compiles(t);
            IsTrue_nullable_compiles(t);
            MakeUnary_compiles(t);
            Negate_compiles(t);
            NegateChecked_compiles(t);
            Lifted_unary_factory_preserves_nullable_result(t);
            Binary_Not_compiles(t);
            OnesComplement_compiles(t);
            Parameter_PostIncrementAssign_compiles(t);
            RefParameter_PostIncrementAssign_works(t);
            ArrayParameter_PostIncrementAssign_works(t);
            ArrayParameterByRef_PostIncrementAssign_works(t);
            ArrayItemRefParameter_PostIncrementAssign_works(t);
            PreDecrementAssign_compiles(t);
            PreIncrementAssign_compiles(t);
            Throw_compiles(t);
            TypeAs_compiles(t);
            UnaryPlus_compiles(t);
            Unbox_compiles(t);
        }

        public void ArrayLength_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int[]), "i");
            var expression = Expr.Lambda<Func<int[], int>>(
                Expr.ArrayLength(param),
                param);

            var f = expression.CompileFast(true);
            var result = f(new[] { 1, 2, 3 });

            Asserts.AreEqual(3, result);
        }

        public void Convert_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(double), "d");
            var expression = Expr.Lambda<Func<double, int>>(
                Expr.Convert(param, typeof(int)),
                param);

            int result = expression.CompileFast(true)(1.5);

            Asserts.AreEqual(1, result);
        }


        public void ConvertChecked_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(double), "d");
            var expression = Expr.Lambda<Func<double, int>>(
                Expr.ConvertChecked(param, typeof(int)),
                param);

            int result = expression.CompileFast(true)(1.5);

            Asserts.AreEqual(1, result);
        }

        public void ConvertToFloat(TestContext t)
        {
            var tests = new object[] {
                sbyte.MinValue, sbyte.MaxValue,
                short.MinValue, short.MaxValue,
                int.MinValue, int.MaxValue,
                long.MinValue, long.MaxValue,
                uint.MaxValue, uint.MaxValue - 1,
                ulong.MaxValue, ulong.MaxValue-10000,
                ushort.MaxValue, byte.MaxValue,
                char.MaxValue, 'a',
                true, false,
                double.MaxValue, float.MaxValue, (float)float.Epsilon,
#if NET7_0_OR_GREATER
                Int128.MaxValue, Int128.MinValue, UInt128.MaxValue, // these use op_Explicit, but there isn't much coverage of that anyway
#endif
            };
            foreach (var constant in tests)
            {
#if FLAT_EXPRESSION
                Expr.Reset();
#endif
                var toFloat32 = Expr.Lambda<Func<float>>(Expr.Convert(Expr.Constant(constant), typeof(float)));
                var toFloat64 = Expr.Lambda<Func<double>>(Expr.Convert(Expr.Constant(constant), typeof(double)));

                Asserts.AreEqual(toFloat32.CompileSys()(), toFloat32.CompileFast(true)(), $"(float){constant.ToCode()}");
                Asserts.AreEqual(toFloat64.CompileSys()(), toFloat64.CompileFast(true)(), $"(double){constant.ToCode()}");
            }
        }

        public void Increment_Constant_compiles(TestContext t)
        {
            var expression = Expr.Lambda<Func<double>>(
                Expr.Increment(Expr.Constant(2.2)));

            var result = expression.CompileFast(true)();

            Asserts.AreEqual(3.2, result);
        }

        public void Decrement_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.Decrement(param),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(1, result);
        }

        public void Increment_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.Increment(param),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(3, result);
        }

        public void IsFalse_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(bool), "b");
            var expression = Expr.Lambda<Func<bool, bool>>(
                Expr.IsFalse(param),
                param);

            bool result = expression.CompileFast(true)(false);

            Asserts.IsTrue(result);
        }

        public void IsFalse_nullable_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(bool?), "b");
            var expression = Expr.Lambda<Func<bool?, bool?>>(Expr.IsFalse(param), param);
            var sys = expression.CompileSys();
            var fast = expression.CompileFast(true);

            Asserts.AreEqual(false, sys(true));
            Asserts.AreEqual(true, sys(false));
            Asserts.AreEqual(null, sys(null));

            Asserts.AreEqual(false, fast(true));
            Asserts.AreEqual(true, fast(false));
            Asserts.AreEqual(null, fast(null));
        }

        public void IsTrue_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(bool), "b");
            var expression = Expr.Lambda<Func<bool, bool>>(
                Expr.IsTrue(param),
                param);

            bool result = expression.CompileFast(true)(true);

            Asserts.IsTrue(result);
        }

        public void IsTrue_nullable_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(bool?), "b");
            var expression = Expr.Lambda<Func<bool?, bool?>>(Expr.IsTrue(param), param);
            var sys = expression.CompileSys();
            var fast = expression.CompileFast(true);

            Asserts.AreEqual(true, sys(true));
            Asserts.AreEqual(false, sys(false));
            Asserts.AreEqual(null, sys(null));

            Asserts.AreEqual(true, fast(true));
            Asserts.AreEqual(false, fast(false));
            Asserts.AreEqual(null, fast(null));
        }

        public void MakeUnary_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.MakeUnary(ExpressionType.Increment, param, null),
                param);

            var f = expression.CompileFast(true);

            var result = f(2);

            Asserts.AreEqual(3, result);
        }

        public void Negate_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.Negate(param),
                param);

            var result = expression.CompileFast(true)(1);
            Asserts.AreEqual(-1, result);

            var result2 = expression.CompileFast(true)(2);
            Asserts.AreEqual(-2, result2);

            var result3 = expression.CompileFast(true)(-3);
            Asserts.AreEqual(3, result3);
        }


        public void NegateChecked_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.NegateChecked(param),
                param);

            var f = expression.CompileFast(true);
            var result = f(1);

            Asserts.AreEqual(-1, result);
        }

        public void Lifted_unary_factory_preserves_nullable_result(TestContext t)
        {
            var param = Expr.Parameter(typeof(decimal?), "d");
            var method = typeof(decimal).GetMethod("op_UnaryNegation",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var expression = Expr.Lambda<Func<decimal?, decimal?>>(
                Expr.Negate(param, method), param);
            var f = expression.CompileFast(true);
            Asserts.AreEqual(-1m, f(1m));
            Asserts.AreEqual(null, f(null));
        }

        public void Binary_Not_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.Not(param),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(-2, result);
        }

        public void OnesComplement_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(uint), "i");
            var expression = Expr.Lambda<Func<uint, uint>>(
                Expr.OnesComplement(param),
                param);

            var fs = expression.CompileSys();
            Asserts.AreEqual((uint)0x0000FFFF, fs(0xFFFF0000));
            Asserts.AreEqual(0xF000FFFF, fs(0x0FFF0000));


            var f = expression.CompileFast(true);
            Asserts.AreEqual((uint)0x0000FFFF, f(0xFFFF0000));
            Asserts.AreEqual(0xF000FFFF, f(0x0FFF0000));
        }

        public void PostDecrementAssign_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var e = Expr.Lambda<Func<int, int>>(
                Expr.PostDecrementAssign(param),
                param);

            e.PrintCSharp();
            var @cs = (Func<int, int>)((int i) =>
                i--);
            Asserts.AreEqual(2, @cs(2));

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(2, fs(2));

            var ff = e.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(2, ff(2));
        }

        public void Parameter_PostIncrementAssign_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var e = Expr.Lambda<Func<int, int>>(
                Expr.PostIncrementAssign(param),
                param);

            e.PrintCSharp();

            var fs = e.CompileSys();
            fs.PrintIL();
            Asserts.AreEqual(2, fs(2));

            var ff = e.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(2, ff(2));
        }

        delegate int FuncByRef(ref int n);

        public void RefParameter_PostIncrementAssign_works(TestContext t)
        {
            var param = Expr.Parameter(typeof(int).MakeByRefType(), "i");
            var expression = Expr.Lambda<FuncByRef>(
                Expr.PostIncrementAssign(param),
                param);

            expression.PrintCSharp();

            var fs = expression.CompileSys();
            fs.PrintIL();
            var n = 2;
            Asserts.AreEqual(2, fs(ref n));
            Asserts.AreEqual(3, n);

            var ff = expression.CompileFast(true);
            ff.PrintIL();
            n = 3;
            Asserts.AreEqual(3, ff(ref n));
            Asserts.AreEqual(4, n);
        }

        public void ArrayItemRefParameter_PostIncrementAssign_works(TestContext t)
        {
            var param = Expr.Parameter(typeof(int).MakeByRefType(), "i");
            var expression = Expr.Lambda<FuncByRef>(
                Expr.PostIncrementAssign(param),
                param);

            expression.PrintCSharp();

            var fs = expression.CompileSys();
            fs.PrintIL();
            var arr = new[] { 42, 33 };
            Asserts.AreEqual(33, fs(ref arr[1]));
            Asserts.AreEqual(34, arr[1]);

            var ff = expression.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(34, ff(ref arr[1]));
            Asserts.AreEqual(35, arr[1]);
        }

        public void ArrayParameter_PostIncrementAssign_works(TestContext t)
        {
            var a = Expr.Parameter(typeof(int[]), "a");
            var i = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int[], int, int>>(
                Expr.PostIncrementAssign(Expr.ArrayAccess(a, i)),
                a, i);

            expression.PrintCSharp();

            var fs = expression.CompileSys();
            fs.PrintIL();

            var arr = new int[] { 42, 33 };
            Asserts.AreEqual(33, fs(arr, 1));
            Asserts.AreEqual(34, arr[1]);

            var ff = expression.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(34, fs(arr, 1));
            Asserts.AreEqual(35, arr[1]);
        }

        struct X { public int N; public string S; }

        public void ArrayOfStructParameter_MemberPostDecrementAssign_works(TestContext t)
        {
            var a = Expr.Parameter(typeof(X[]), "a");
            var i = Expr.Parameter(typeof(int), "i");
            var e = Expr.Lambda<Func<X[], int, int>>(
                Expr.PostDecrementAssign(Expr.Field(Expr.ArrayAccess(a, i), nameof(X.N))),
                a, i);

            e.PrintCSharp();

            var @cs = (Func<X[], int, int>)((
                X[] a,
                int i) =>
                a[i].N--);

            var arr = new X[] { new X { N = 42 }, new X { N = 33 } };
            Asserts.AreEqual(33, @cs(arr, 1));
            Asserts.AreEqual(32, arr[1].N);

            var fs = e.CompileSys();
            fs.PrintIL();

            arr = new X[] { new X { N = 42 }, new X { N = 33 } };
            Asserts.AreEqual(33, fs(arr, 1));
            Asserts.AreEqual(33 /*should be 32*/, arr[1].N); // todo: @sys Compile is wrong and evaluates to 33

            var ff = e.CompileFast(true, CompilerFlags.EnableDelegateDebugInfo);
            ff.PrintIL();
            ff.AssertOpCodes(
                OpCodes.Ldarg_1,
                OpCodes.Ldarg_2,
                OpCodes.Ldelema, //X
                OpCodes.Ldflda, //X.N
                OpCodes.Dup,
                OpCodes.Ldind_I4,
                OpCodes.Stloc_0,
                OpCodes.Ldloc_0,
                OpCodes.Ldc_I4_1,
                OpCodes.Sub,
                OpCodes.Stind_I4,
                OpCodes.Ldloc_0,
                OpCodes.Ret
            );

            arr = new X[] { new X { N = 42 }, new X { N = 33 } };
            Asserts.AreEqual(33, ff(arr, 1));
            Asserts.AreEqual(32, arr[1].N);
        }

        public void ArrayOfStructParameter_MemberPreDecrementAssign_works(TestContext t)
        {
            var a = Expr.Parameter(typeof(X[]), "a");
            var i = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<X[], int, int>>(
                Expr.PreDecrementAssign(Expr.Field(Expr.ArrayAccess(a, i), nameof(X.N))),
                a, i);

            expression.PrintCSharp();

            var f = (Func<X[], int, int>)((
                UnaryExpressionTests.X[] a, int i) => //$
                (--a[i].N));

            var arr = new X[] { new X { N = 42 }, new X { N = 33 } };
            Asserts.AreEqual(32, f(arr, 1));
            Asserts.AreEqual(32, arr[1].N);

            var fs = expression.CompileSys();
            fs.PrintIL();

            Asserts.AreEqual(31, fs(arr, 1));
            Asserts.AreEqual(32, arr[1].N); // It should be 31, No? - The System Expression is wrong, what??

            var ff = expression.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(31, ff(arr, 1));
            Asserts.AreEqual(31, arr[1].N);
        }

        delegate int FuncArrByRef(ref int[] a, int i);

        public void ArrayParameterByRef_PostIncrementAssign_works(TestContext t)
        {
            var a = Expr.Parameter(typeof(int[]).MakeByRefType(), "a");
            var i = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<FuncArrByRef>(
                Expr.PostIncrementAssign(Expr.ArrayAccess(a, i)),
                a, i);

            expression.PrintCSharp();

            var fs = expression.CompileSys();
            fs.PrintIL();

            var arr = new int[] { 42, 33 };
            Asserts.AreEqual(33, fs(ref arr, 1));
            Asserts.AreEqual(34, arr[1]);

            var ff = expression.CompileFast(true);
            ff.PrintIL();
            Asserts.AreEqual(34, fs(ref arr, 1));
            Asserts.AreEqual(35, arr[1]);
        }

        public void PreDecrementAssign_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.PreDecrementAssign(param),
                param);

            var f = expression.CompileFast(true);

            Asserts.AreEqual(1, f(2));
        }

        public void PreIncrementAssign_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.PreIncrementAssign(param),
                param);

            var f = expression.CompileFast(true);

            Asserts.AreEqual(3, f(2));
        }

        // todo: Quote is not supported yet
#if !FLAT_EXPRESSION
        public void Quote_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, SysExpr.Expression<Func<int>>>>(
                Expr.Quote(Expr.Lambda(param)),
                param);

            var fs = expression.CompileSys();
            var resultExpression = fs(2);
            var result1 = resultExpression.Compile().Invoke();
            Asserts.AreEqual(2, result1);

            var f = expression.CompileFast(true);
            resultExpression = f(2);

            var result2 = resultExpression.Compile().Invoke();
            Asserts.AreEqual(2, result2);
        }
#endif
        public void Throw_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(Exception), "e");
            var expression = Expr.Lambda<Action<Exception>>(
                Expr.Throw(param),
                param);

            Action<Exception> result = expression.CompileFast(true);

            Asserts.Throws<DivideByZeroException>(() => result(new DivideByZeroException()));
        }

        public void TypeAs_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(object), "o");
            var expression = Expr.Lambda<Func<object, string>>(
                Expr.TypeAs(param, typeof(string)),
                param);

            string result = expression.CompileFast(true)("123");

            Asserts.AreEqual("123", result);
        }


        public void UnaryPlus_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(int), "i");
            var expression = Expr.Lambda<Func<int, int>>(
                Expr.UnaryPlus(param),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(1, result);
        }


        public void Unbox_compiles(TestContext t)
        {
            var param = Expr.Parameter(typeof(object), "o");
            var expression = Expr.Lambda<Func<object, int>>(
                Expr.Unbox(param, typeof(int)),
                param);

            var fs = expression.CompileSys();
            Asserts.AreEqual(1, fs(1));

            var f = expression.CompileFast(true);
            Asserts.AreEqual(1, f(1));
        }
    }
}
