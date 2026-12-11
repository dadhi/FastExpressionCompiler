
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

    public struct DefaultTests : ITestX
    {
        public void Run(TestRun t)
        {
            void Can_compile_default_values_of<T>() => Can_compile_default_values(t, typeof(T), default(T));

            Can_compile_default_values_of<int>();
            Can_compile_default_values_of<bool>();
            Can_compile_default_values_of<byte>();
            Can_compile_default_values_of<char>();
            Can_compile_default_values_of<ushort>();
            Can_compile_default_values_of<uint>();
            Can_compile_default_values_of<ulong>();
            Can_compile_default_values_of<sbyte>();
            Can_compile_default_values_of<short>();
            Can_compile_default_values_of<long>();
            Can_compile_default_values_of<string>();
            Can_compile_default_values_of<float>();
            Can_compile_default_values_of<double>();
            Can_compile_default_values_of<object>();
            Can_compile_default_decimal_value(t);
            Can_compile_default_datetime_value(t);
            Can_compile_default_timespan_value(t);
        }

        public static void Can_compile_default_values(TestContext t, Type type, object expectedResult)
        {
            var dlgt = Lambda<Func<object>>(Convert(Default(type), typeof(object))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(expectedResult, dlgt());
        }


        public void Can_compile_default_decimal_value(TestContext t)
        {
            var dlgt = Lambda<Func<decimal>>(Default(typeof(decimal))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(default(decimal), dlgt());
        }


        public void Can_compile_default_datetime_value(TestContext t)
        {
            var dlgt = Lambda<Func<DateTime>>(Default(typeof(DateTime))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(default(DateTime), dlgt());
        }


        public void Can_compile_default_timespan_value(TestContext t)
        {
            var dlgt = Lambda<Func<TimeSpan>>(Default(typeof(TimeSpan))).CompileFast(true);

            Asserts.IsNotNull(dlgt);
            Asserts.AreEqual(default(TimeSpan), dlgt());
        }
    }
}
