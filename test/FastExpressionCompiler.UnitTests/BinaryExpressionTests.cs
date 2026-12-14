using System;


#if LIGHT_EXPRESSION
using ExpressionType = System.Linq.Expressions.ExpressionType;
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.UnitTests
#endif
{

    public class BinaryExpressionTests : ITestX
    {
        public void Run(TestRun t)
        {
            Issue399_Coalesce_for_nullable_long_and_non_nullable_long(t);
            Issue399_Coalesce_for_nullable_long_Automapper_test_Should_substitute_zero_for_null(t);
            Add_compiles(t);
            AddAssign_compiles(t);
            AddAssignChecked_compiles(t);
            AddChecked_compiles(t);
            And_compiles(t);
            AndAlso_compiles(t);
            AndAssign_compiles(t);
            ArrayIndex_compiles(t);
            Assign_compiles(t);
            Coalesce_compiles(t);
            Divide_compiles(t);
            DivideAssign_compiles(t);
            Equal_compiles(t);
            ExclusiveOr_compiles(t);
            ExclusiveOrAssign_compiles(t);
            GreaterThan_compiles(t);
            GreaterThanOrEqual_compiles(t);
            LeftShift_compiles(t);
            LeftShiftAssign_compiles(t);
            LessThan_compiles(t);
            LessThanOrEqual_compiles(t);
            MakeBinary_Add_compiles(t);
            MakeBinary_ArrayIndex_compiles(t);
            MakeBinary_Assign_compiles(t);
            MakeBinary_Coalesce_compiles(t);
            Modulo_compiles(t);
            ModuloAssign_compiles(t);
            Multiply_compiles(t);
            MultiplyAssign_compiles(t);
            MultiplyAssignChecked_compiles(t);
            MultiplyChecked_compiles(t);
            NotEqual_compiles(t);
            Or_compiles(t);
            OrAssign_compiles(t);
            OrElse_compiles(t);
            Power_compiles(t);
            PowerAssign_compiles(t);
            ReferenceEqual_compiles(t);
            ReferenceEqual_in_Action_compiles(t);
            ReferenceNotEqual_compiles(t);
            RightShift_compiles(t);
            RightShiftAssign_compiles(t);
            Subtract_compiles(t);
            SubtractAssign_compiles(t);
            SubtractAssignChecked_compiles(t);
            SubtractChecked_compiles(t);
        }


        public void Add_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Add(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(3, result);
        }


        public void AddAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                AddAssign(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(3, result);
        }


        public void AddAssignChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                AddAssignChecked(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(3, result);
        }


        public void AddChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                AddChecked(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(3, result);
        }


        public void And_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                And(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(1, result);
        }


        public void AndAlso_compiles(TestContext t)
        {
            var param = Parameter(typeof(bool), "b");
            var expression = Lambda<Func<bool, bool>>(
                AndAlso(param, Constant(false)),
                param);

            bool result = expression.CompileFast(true)(true);

            Asserts.IsFalse(result);
        }


        public void AndAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                AndAssign(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(1, result);
        }


        public void ArrayIndex_compiles(TestContext t)
        {
            var param = Parameter(typeof(string[]), "s");
            var expression = Lambda<Func<string[], string>>(
                ArrayIndex(param, Constant(1)),
                param);

            string result = expression.CompileFast(true)(new[] { "1", "2" });

            Asserts.AreEqual("2", result);
        }


        public void Assign_compiles(TestContext t)
        {
            var param = Parameter(typeof(string), "s");
            var expression = Lambda<Func<string, string>>(
                Assign(param, Constant("test")),
                param);

            string result = expression.CompileFast(true)("original");

            Asserts.AreEqual("test", result);
        }


        public void Coalesce_compiles(TestContext t)
        {
            var param = Parameter(typeof(string), "s");
            var expression = Lambda<Func<string, string>>(
                Coalesce(param, Constant("<null>")),
                param);

            string result = expression.CompileFast(true)(null);

            Asserts.AreEqual("<null>", result);
        }


        public void Divide_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Divide(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(6);

            Asserts.AreEqual(3, result);
        }


        public void DivideAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                DivideAssign(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(6);

            Asserts.AreEqual(3, result);
        }


        public void Equal_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                Equal(param, Constant(1)),
                param);

            bool result = expression.CompileFast(true)(1);

            Asserts.IsTrue(result);
        }


        public void ExclusiveOr_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                ExclusiveOr(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(6, result);
        }


        public void ExclusiveOrAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                ExclusiveOrAssign(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(6, result);
        }


        public void GreaterThan_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                GreaterThan(param, Constant(2)),
                param);

            bool result = expression.CompileFast(true)(3);

            Asserts.IsTrue(result);
        }


        public void GreaterThanOrEqual_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                GreaterThanOrEqual(param, Constant(2)),
                param);

            var fs = expression.CompileSys();
            fs.PrintIL();

            var fx = expression.CompileFast(true);
            fx.PrintIL();

            Asserts.IsTrue(fx(2));
        }


        public void LeftShift_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                LeftShift(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(12, result);
        }


        public void LeftShiftAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                LeftShiftAssign(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(12, result);
        }


        public void LessThan_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                LessThan(param, Constant(2)),
                param);

            bool result = expression.CompileFast(true)(1);

            Asserts.IsTrue(result);
        }


        public void LessThanOrEqual_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                LessThanOrEqual(param, Constant(2)),
                param);

            bool result = expression.CompileFast(true)(2);

            Asserts.IsTrue(result);
        }


        public void MakeBinary_Add_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                MakeBinary(ExpressionType.Add, param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(1);

            Asserts.AreEqual(3, result);
        }


        public void MakeBinary_ArrayIndex_compiles(TestContext t)
        {
            var param = Parameter(typeof(string[]), "s");
            var expression = Lambda<Func<string[], string>>(
                MakeBinary(ExpressionType.ArrayIndex, param, Constant(1)),
                param);

            string result = expression.CompileFast(true)(new[] { "1", "2" });

            Asserts.AreEqual("2", result);
        }


        public void MakeBinary_Assign_compiles(TestContext t)
        {
            var param = Parameter(typeof(string), "s");
            var expression = Lambda<Func<string, string>>(
                MakeBinary(ExpressionType.Assign, param, Constant("test")),
                param);

            string result = expression.CompileFast(true)("original");

            Asserts.AreEqual("test", result);
        }


        public void MakeBinary_Coalesce_compiles(TestContext t)
        {
            var param = Parameter(typeof(string), "s");
            var expression = Lambda<Func<string, string>>(
                MakeBinary(ExpressionType.Coalesce, param, Constant("<null>")),
                param);

            string result = expression.CompileFast(true)(null);

            Asserts.AreEqual("<null>", result);
        }


        public void Issue399_Coalesce_for_nullable_long_Automapper_test_Should_substitute_zero_for_null(TestContext t)
        {
            var paramSource = Parameter(typeof(Source), "s");
            var paramDest = Parameter(typeof(Destination), "d");
            var tmpVar = Parameter(typeof(long?), "tmp");
            var e = Lambda<Action<Source, Destination>>(
                Block(new[] { tmpVar },
                    Assign(tmpVar, Coalesce(Property(paramSource, nameof(Source.Number)), Constant(0L, typeof(long?)))),
                    Assign(Property(paramDest, nameof(Destination.Number)), tmpVar)
                ),
                paramSource, paramDest);

            e.PrintCSharp();

            var fs = e.CompileSys();
            fs.PrintIL();
            var d = new Destination();
            fs(new Source(), d);
            Asserts.AreEqual(0, d.Number);

            var ff = e.CompileFast(true);
            ff.PrintIL();
            d = new Destination();
            ff(new Source(), d);
            Asserts.AreEqual(0, d.Number);
        }


        public void Issue399_Coalesce_for_nullable_long_and_non_nullable_long(TestContext t)
        {
            var paramSource = Parameter(typeof(Source), "s");
            var paramDest = Parameter(typeof(Destination), "d");
            var tmpVar = Parameter(typeof(long), "tmp");
            var e = Lambda<Action<Source, Destination>>(
                Block(new[] { tmpVar },
                    Assign(tmpVar, Coalesce(Property(paramSource, nameof(Source.Number)), Constant(0L))),
                    Assign(Property(paramDest, nameof(Destination.NumberNonNullable)), tmpVar)
                ),
                paramSource, paramDest);

            e.PrintCSharp();

            var fs = e.CompileSys();
            fs.PrintIL();
            var d = new Destination();
            fs(new Source(), d);
            Asserts.AreEqual(0, d.NumberNonNullable);

            var ff = e.CompileFast(true);
            ff.PrintIL();
            d = new Destination();
            ff(new Source(), d);
            Asserts.AreEqual(0, d.NumberNonNullable);
        }

        class Source
        {
            public long? Number { get; set; }
        }
        class Destination
        {
            public long? Number { get; set; }
            public long NumberNonNullable { get; set; }
        }


        public void Modulo_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Modulo(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(2, result);
        }


        public void ModuloAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                ModuloAssign(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(2, result);
        }


        public void Multiply_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Multiply(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(6, result);
        }


        public void MultiplyAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                MultiplyAssign(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(6, result);
        }


        public void MultiplyAssignChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                MultiplyAssignChecked(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(6, result);
        }


        public void MultiplyChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                MultiplyChecked(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(2);

            Asserts.AreEqual(6, result);
        }


        public void NotEqual_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, bool>>(
                NotEqual(param, Constant(1)),
                param);

            bool result = expression.CompileFast(true)(1);

            Asserts.IsFalse(result);
        }


        public void Or_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Or(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(7, result);
        }


        public void OrAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                OrAssign(param, Constant(3)),
                param);

            int result = expression.CompileFast(true)(5);

            Asserts.AreEqual(7, result);
        }


        public void OrElse_compiles(TestContext t)
        {
            var param = Parameter(typeof(bool), "b");
            var expression = Lambda<Func<bool, bool>>(
                OrElse(param, Constant(true)),
                param);

            bool result = expression.CompileFast(true)(false);

            Asserts.IsTrue(result);
        }


        public void Power_compiles(TestContext t)
        {
            var param = Parameter(typeof(double), "d");
            var expression = Lambda<Func<double, double>>(
                Power(param, Constant(2.0)),
                param);

            double result = expression.CompileFast(true)(3.0);

            Asserts.AreEqual(9.0, result);
        }


        public void PowerAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(double), "d");
            var expression = Lambda<Func<double, double>>(
                PowerAssign(param, Constant(2.0)),
                param);

            double result = expression.CompileFast(true)(3.0);

            Asserts.AreEqual(9.0, result);
        }


        public void ReferenceEqual_compiles(TestContext t)
        {
            const string Value = "test";
            var param = Parameter(typeof(object), "o");
            var expression = Lambda<Func<object, bool>>(
                ReferenceEqual(param, Constant(Value)),
                param);

            bool result = expression.CompileFast(true)(Value);

            Asserts.IsTrue(result);
        }


        public void ReferenceEqual_in_Action_compiles(TestContext t)
        {
            const string Value = "test";
            var param = Parameter(typeof(object), "o");
            var expression = Lambda<Action<object>>(
                ReferenceEqual(param, Constant(Value)),
                param);

            var fs = expression.CompileSys();
            fs.PrintIL();

            var fx = expression.CompileFast(true);
            fx.PrintIL();
            fx(Value);
        }


        public void ReferenceNotEqual_compiles(TestContext t)
        {
            const string Value = "test";
            var param = Parameter(typeof(object), "o");
            var expression = Lambda<Func<object, bool>>(
                ReferenceNotEqual(param, Constant(Value)),
                param);

            var fs = expression.CompileSys();
            fs.PrintIL();

            var fx = expression.CompileFast(true);
            fx.PrintIL();

            Asserts.IsFalse(fx(Value));
        }


        public void RightShift_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                RightShift(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(12);

            Asserts.AreEqual(3, result);
        }


        public void RightShiftAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                RightShiftAssign(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(12);

            Asserts.AreEqual(3, result);
        }


        public void Subtract_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                Subtract(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(1, result);
        }


        public void SubtractAssign_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                SubtractAssign(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(1, result);
        }


        public void SubtractAssignChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                SubtractAssignChecked(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(1, result);
        }


        public void SubtractChecked_compiles(TestContext t)
        {
            var param = Parameter(typeof(int), "i");
            var expression = Lambda<Func<int, int>>(
                SubtractChecked(param, Constant(2)),
                param);

            int result = expression.CompileFast(true)(3);

            Asserts.AreEqual(1, result);
        }
    }
}
