using System;
using System.Reflection;
using System.Reflection.Emit;


#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue179_Add_something_like_LambdaExpression_CompileToMethod : ITestX
    {
        public void Run(TestRun t)
        {
            Test(t);
            Void_lambda_has_no_il_after_return(t);
        }


        public void Test(TestContext t)
        {
            var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("MyDynamicAssembly"), AssemblyBuilderAccess.Run);

            var moduleBuilder = assemblyBuilder.DefineDynamicModule("MyDynamicModule");

            var typeBuilder = moduleBuilder.DefineType("MyType", TypeAttributes.Public);

            var methodBuilder = typeBuilder.DefineMethod("MyAdd",
                MethodAttributes.Public | MethodAttributes.Static, // static is required to be able to compile to method
                CallingConventions.Standard,
                typeof(int), new[] { typeof(int), typeof(int) });

            var paramA = Parameter(typeof(int));
            var paramB = Parameter(typeof(int));

            var funcExpr = Lambda<Func<int, int, int>>(Add(paramA, paramB), paramA, paramB);

            var success = funcExpr.CompileFastToIL(methodBuilder.GetILGenerator());
            Asserts.IsTrue(success);

            var dynamicType = typeBuilder.CreateType();
            var myAddMethod = dynamicType.GetTypeInfo().GetDeclaredMethod("MyAdd");
            var func = (Func<int, int, int>)Delegate.CreateDelegate(funcExpr.Type, myAddMethod);

            Asserts.AreEqual(42, func(39, 3));
        }

        public void Void_lambda_has_no_il_after_return(TestContext t)
        {
            var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("VoidDynamicAssembly"), AssemblyBuilderAccess.Run);
            var moduleBuilder = assemblyBuilder.DefineDynamicModule("VoidDynamicModule");
            var typeBuilder = moduleBuilder.DefineType("VoidType", TypeAttributes.Public);
            var methodBuilder = typeBuilder.DefineMethod("Noop", MethodAttributes.Public | MethodAttributes.Static,
                CallingConventions.Standard, typeof(void), Type.EmptyTypes);
            var expression = Lambda<Action>(Empty());

            Asserts.IsTrue(expression.CompileFastToIL(methodBuilder.GetILGenerator()));

            var type = typeBuilder.CreateType();
            var action = (Action)Delegate.CreateDelegate(expression.Type, type.GetMethod("Noop"));
            action();
        }
    }
}
