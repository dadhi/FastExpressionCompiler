using System;
using System.Diagnostics;


#pragma warning disable IDE1006 // Naming Styles for linq2db
#pragma warning disable 649 // Unassigned fields

#if LIGHT_EXPRESSION
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.IssueTests
#else
using static System.Linq.Expressions.Expression;
namespace FastExpressionCompiler.IssueTests
#endif
{

    public class Issue146_bool_par : ITestX
    {
        public void Run(TestRun t)
        {
            Test1(t);
            Test2(t);
        }

        class MyObject
        {
            public bool A<B>(B i)
            {
                return Equals(i, false);
            }
        }


        public void Test1(TestContext t)
        {
            var objParam = Parameter(typeof(MyObject), "myObj");
            var boolParam = Parameter(typeof(bool), "isSomething");
            var myMethod = typeof(MyObject).GetMethod("A").MakeGenericMethod(typeof(bool));
            var call = Call(objParam, myMethod, boolParam);

            var lambda = Lambda<Func<MyObject, bool, bool>>(
                call,
                objParam,
                boolParam);

            var func = lambda.CompileFast(true);

            var ret = func.Invoke(new MyObject(), false);

            Asserts.AreEqual(true, ret);
        }

        private class MyClass
        {
            public bool MyMethod<T>(bool i)
            {
                Debug.WriteLine("Got " + i);

                return Equals(i, false);
            }
        }


        public void Test2(TestContext t)
        {
            var objParam = Parameter(typeof(MyClass), "myObj");
            var boolParam = Parameter(typeof(bool), "isSomething");
            var myMethod = typeof(MyClass).GetMethod("MyMethod").MakeGenericMethod(typeof(object));
            var call = Call(objParam, myMethod, boolParam);

            var lambda = Lambda<Func<MyClass, bool, bool>>(
                call,
                objParam,
                boolParam);

            var func = lambda.CompileFast(true);

            func.Invoke(new MyClass(), false);
        }
    }
}
