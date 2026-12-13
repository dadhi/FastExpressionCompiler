using System;


#if LIGHT_EXPRESSION
using System.Linq.Expressions;
using FastExpressionCompiler.LightExpression;
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests;
#else
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests;
#endif


public class Issue386_Value_can_not_be_null_in_Nullable_convert : ITestX
{
    public void Run(TestRun t)
    {
        Test_null_spec(t);
        Test_non_nullable_UserType_nullable_type(t);
        Test_non_nullable_UserType_non_nullable_type(t);
        Test_nullable_type(t);
        Test_non_nullable_type(t);
    }

    public enum UserType { Default, Foo, Bar }

    public class Message
    {
        public UserType? UserType { get; set; }
    }

    public class MessageSpec
    {
        public UserType type;
    }


    public void Test_non_nullable_type(TestContext t)
    {
        var spec = new MessageSpec { type = UserType.Foo };

        var p = new ParameterExpression[1]; // the parameter expressions
        var e = new Expression[6]; // the unique expressions
        var expr = Lambda<Func<Message, bool>>(
        e[0] = MakeBinary(ExpressionType.NotEqual,
            e[1] = Convert(
            e[2] = Property(
                p[0] = Parameter(typeof(Message), "x"),
                typeof(Message).GetProperty("UserType")),
            typeof(int?)),
            e[3] = Convert(
            e[4] = Field(
                e[5] = Constant(spec),
                typeof(MessageSpec).GetField("type")),
            typeof(int?))),
        p[0 // (Message x)
            ]);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        var r = fs(new Message { UserType = UserType.Foo });
        Asserts.IsFalse(r);

        var ff = expr.CompileFast(true);
        ff.PrintIL();
        r = ff(new Message { UserType = UserType.Foo });
        Asserts.IsFalse(r);
    }

    public class MessageSpec_NullableType
    {
        public UserType? type;
    }


    public void Test_nullable_type(TestContext t)
    {
        var spec = new MessageSpec_NullableType { type = null };

        var p = new ParameterExpression[1]; // the parameter expressions
        var e = new Expression[6]; // the unique expressions
        var expr = Lambda<Func<Message, bool>>(
        e[0] = MakeBinary(ExpressionType.NotEqual,
            e[1] = Convert(
            e[2] = Property(
                p[0] = Parameter(typeof(Message), "x"),
                typeof(Message).GetProperty("UserType")),
            typeof(int?)),
            e[3] = Convert(
            e[4] = Field(
                e[5] = Constant(spec),
                typeof(MessageSpec_NullableType).GetField("type")),
            typeof(int?))),
        p[0 // (Message x)
            ]);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        var r = fs(new Message { UserType = UserType.Foo });
        Asserts.IsTrue(r);

        var ff = expr.CompileFast(true);
        ff.PrintIL();
        r = ff(new Message { UserType = UserType.Foo });
        Asserts.IsTrue(r);
    }

    public class Message_non_nullable
    {
        public UserType UserType { get; set; }
    }


    public void Test_null_spec(TestContext t)
    {
        var spec = default(MessageSpec);

        var p = new ParameterExpression[1]; // the parameter expressions
        var e = new Expression[6]; // the unique expressions
        var expr = Lambda<Func<Message_non_nullable, bool>>(
        e[0] = MakeBinary(ExpressionType.NotEqual,
            e[1] = Convert(
            e[2] = Property(
                p[0] = Parameter(typeof(Message_non_nullable), "x"),
                typeof(Message_non_nullable).GetProperty("UserType")),
            typeof(int?)),
            e[3] = Convert(
            e[4] = Field(
                e[5] = Constant(spec, typeof(MessageSpec)),
                typeof(MessageSpec).GetField("type")),
            typeof(int?))),
        p[0 // (Message x)
            ]);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        Asserts.Throws<NullReferenceException>(() =>
            fs(new Message_non_nullable { UserType = UserType.Foo }));

        var ff = expr.CompileFast(true);
        ff.PrintIL();
        Asserts.Throws<NullReferenceException>(() =>
            ff(new Message_non_nullable { UserType = UserType.Foo }));
    }


    public void Test_non_nullable_UserType_non_nullable_type(TestContext t)
    {
        var spec = new MessageSpec { type = UserType.Foo };

        var p = new ParameterExpression[1]; // the parameter expressions
        var e = new Expression[6]; // the unique expressions
        var expr = Lambda<Func<Message_non_nullable, bool>>(
        e[0] = MakeBinary(ExpressionType.NotEqual,
            e[1] = Convert(
            e[2] = Property(
                p[0] = Parameter(typeof(Message_non_nullable), "x"),
                typeof(Message_non_nullable).GetProperty("UserType")),
            typeof(int?)),
            e[3] = Convert(
            e[4] = Field(
                e[5] = Constant(spec),
                typeof(MessageSpec).GetField("type")),
            typeof(int?))),
        p[0 // (Message x)
            ]);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        var r = fs(new Message_non_nullable { UserType = UserType.Foo });
        Asserts.IsFalse(r);

        var ff = expr.CompileFast(true);
        ff.PrintIL();
        r = ff(new Message_non_nullable { UserType = UserType.Foo });
        Asserts.IsFalse(r);
    }


    public void Test_non_nullable_UserType_nullable_type(TestContext t)
    {
        var spec = new MessageSpec_NullableType { type = null };

        var p = new ParameterExpression[1]; // the parameter expressions
        var e = new Expression[6]; // the unique expressions
        var expr = Lambda<Func<Message_non_nullable, bool>>(
        e[0] = MakeBinary(ExpressionType.NotEqual,
            e[1] = Convert(
            e[2] = Property(
                p[0] = Parameter(typeof(Message_non_nullable), "x"),
                typeof(Message_non_nullable).GetProperty("UserType")),
            typeof(int?)),
            e[3] = Convert(
            e[4] = Field(
                e[5] = Constant(spec),
                typeof(MessageSpec_NullableType).GetField("type")),
            typeof(int?))),
        p[0 // (Message x)
            ]);

        expr.PrintCSharp();

        var fs = expr.CompileSys();
        fs.PrintIL();
        var r = fs(new Message_non_nullable { UserType = UserType.Foo });
        Asserts.IsTrue(r);

        var ff = expr.CompileFast(true);
        ff.PrintIL();
        r = ff(new Message_non_nullable { UserType = UserType.Foo });
        Asserts.IsTrue(r);
    }
}
