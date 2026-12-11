using System;
using System.Collections.Generic;
using System.Linq;

#pragma warning disable CS0164, CS0649

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{
    public class Issue284_Invalid_Program_after_Coalesce : ITestX
    {
        public void Run(TestRun t)
        {
            New_test(t);
            Invalid_expression_with_Coalesce_when_invoked_should_throw_NullRef_the_same_as_system_compiled(t);
            Invalid_Program_after_Coalesce(t);
            Coalesce_in_Assign_in_Block(t);
        }

        public void Invalid_expression_with_Coalesce_when_invoked_should_throw_NullRef_the_same_as_system_compiled(TestContext t)
        {
            var input = Parameter(typeof(Variable));
            var text = Parameter(typeof(string));
            var ctor = typeof(Variable).GetConstructor(new Type[] { typeof(string) });
            var prop = typeof(Variable).GetProperty(nameof(Variable.Name));

            var lambda = Lambda<Func<Variable, string, Variable>>(
                Block(
                    Coalesce(input, New(ctor, Constant("default"))),
                    Assign(Property(input, prop), text),
                    input),
                input, text);

            lambda.PrintCSharp();
            var @cs = (Func<Variable, string, Variable>)((
                Variable variable_0, 
                string string_1) => //Variable
                {
                    _ = variable_0 ?? new Variable("default");
                    variable_0.Name = string_1;
                    return variable_0;
                });

            var fs = lambda.CompileSys();
            fs.PrintIL();
            Asserts.Throws<NullReferenceException>(() =>
                fs(null, "a"));

            var fx = lambda.CompileFast(true);
            fx.PrintIL();
            Asserts.Throws<NullReferenceException>(() =>
                fx(null, "a"));
        }

        public void Invalid_Program_after_Coalesce(TestContext tr)
        {
            var input = Parameter(typeof(Variable));
            var text = Parameter(typeof(string));
            var ctor = typeof(Variable).GetConstructor(new Type[] { typeof(string) });
            var property = typeof(Variable).GetProperty(nameof(Variable.Name));

            var lambda = Lambda<Func<Variable, string, Variable>>(
                Block(
                    Assign(input, // NOTE: Don't forget to Assign!
                        Coalesce(input, New(ctor, Constant("default")))),
                    Assign(Property(input, property), text),
                    input),
                input, text);

            lambda.PrintCSharp();

            var fs = lambda.CompileSys();
            fs.PrintIL();
            Asserts.IsNotNull(fs(null, "a"));

            var f = lambda.CompileFast(true, CompilerFlags.EnableDelegateDebugInfo);
            f.PrintIL();
            var v = f(null, "a");
            Asserts.AreEqual("a", v.Name);
        }

        public void Coalesce_in_Assign_in_Block(TestContext t)
        {
            var input = Parameter(typeof(Variable));
            var text = Parameter(typeof(string));
            var ctor = typeof(Variable).GetConstructor(new Type[] { typeof(string) });
            var property = typeof(Variable).GetProperty(nameof(Variable.Name));

            var lambda = Lambda<Func<Variable, string, Variable>>(
                Block(
                    Assign(input, Coalesce(input, New(ctor, Constant("default")))),
                    input),
                input, text);

            lambda.PrintCSharp();

            var fs = lambda.CompileSys();
            fs.PrintIL();
            Asserts.IsNotNull(fs(null, "a"));

            var f = lambda.CompileFast(true, CompilerFlags.EnableDelegateDebugInfo);
            f.PrintIL();
            var v = f(null, "a");
            Asserts.AreEqual("default", v.Name);
        }

        public void New_test(TestContext t)
        {
            var input = Parameter(typeof(Variable));
            var text = Parameter(typeof(string));
            var ctor = typeof(Variable).GetConstructor(new Type[] { typeof(string) });
            var property = typeof(Variable).GetProperty(nameof(Variable.Name));

            var lambda = Lambda<Func<Variable, string, Variable>>(
                Block(
                    Coalesce(input, New(ctor, Constant("default"))),
                    Assign(Property(input, property), text),
                    input),
                input,
                text);

            lambda.PrintCSharp(s => s.Replace(GetType().Name + ".", ""));

            var fSys = lambda.CompileSys();
            fSys.PrintIL();
            Asserts.Throws<NullReferenceException>(() =>
                fSys(null, "a"));

            var fFec = lambda.CompileFast();
            Asserts.IsNotNull(fFec);
            fFec.PrintIL();
            Asserts.Throws<NullReferenceException>(() =>
                fFec(null, "a"));
        }

        public class Variable
        {
            public string Name { get; set; }
            public Variable(string name)
            {
                Name = name;
            }
        }
    }
}