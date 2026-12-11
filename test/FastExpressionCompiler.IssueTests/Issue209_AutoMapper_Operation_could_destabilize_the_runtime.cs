using System;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue209_AutoMapper_Operation_could_destabilize_the_runtime : ITestX
    {
        public void Run(TestRun t)
        {
            ShouldAlsoWork(t);
        }


        public void ShouldAlsoWork(TestContext t)
        {
            var srcParam = Parameter(typeof(OrderWithNullableStatus), "src");
            var destParam = Parameter(typeof(OrderDtoWithNullableStatus), "dest");
            var resolvedValueParam = Parameter(typeof(Status?), "resolvedValue");
            var propertyValueParam = Parameter(typeof(Status?), "propertyValue");

            var expression = Lambda<Func<OrderWithNullableStatus, OrderDtoWithNullableStatus>>(
                Block(typeof(OrderDtoWithNullableStatus), new[] { destParam, resolvedValueParam, propertyValueParam },
                    Assign(destParam, New(typeof(OrderDtoWithNullableStatus).GetConstructors()[0])),
                    Assign(resolvedValueParam, Property(srcParam, "Status")),
                    Assign(propertyValueParam, Condition(
                        Equal(resolvedValueParam, Constant(null)),
                        Default(typeof(Status?)),
                        Convert(Property(resolvedValueParam, "Value"), typeof(Status?)))),
                    Assign(Property(destParam, "Status"), propertyValueParam),
                    destParam
                ),
                srcParam
            );

            var compiled = expression.CompileFast(true);

            var src = new OrderWithNullableStatus
            {
                Status = Status.InProgress
            };

            var dest = compiled(src);

            Asserts.IsNotNull(dest);
            Asserts.AreEqual(Status.InProgress, dest.Status);
        }

        public enum Status
        {
            InProgress = 1,
            Complete = 2
        }

        public class OrderWithNullableStatus
        {
            public Status? Status { get; set; }
        }

        public class OrderDtoWithNullableStatus
        {
            public Status? Status { get; set; }
        }
    }
}
