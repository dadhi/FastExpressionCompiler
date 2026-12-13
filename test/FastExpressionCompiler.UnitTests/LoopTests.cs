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
    public struct LoopTests : ITestX
    {
        public void Run(TestRun t)
        {
            Loop_with_return(t);
            Loop_with_break(t);
            Loop_with_unused_break(t);
            Loop_with_break_and_continue(t);
            Loop_with_unused_continue(t);
            Loop_with_unused_break_and_continue(t);
            Loop_with_return_value(t);
        }

        public void Loop_with_return(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var returnLabel = Label();

            var lambdaBody = Block(
                new[] { intVariable },
                Loop(
                    Block(
                        IfThen(GreaterThan(intVariable, Constant(3)), Return(returnLabel)),
                        PreIncrementAssign(intVariable)
                )),
                Label(returnLabel));

            var loopLambda = Lambda<Action>(lambdaBody);
            loopLambda.PrintCSharp();

            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_break(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var breakLabel = Label();

            var loopLambda = Lambda<Action>(
                Loop(
                    Block(
                        new[] { intVariable },
                        IfThen(GreaterThan(intVariable, Constant(3)), Break(breakLabel)),
                        PreIncrementAssign(intVariable)),
                    breakLabel)
                );
            var loopFunc = loopLambda.CompileFast(true);
            loopLambda.PrintCSharp();

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_unused_break(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var incrementVariable = PreIncrementAssign(intVariable);

            var breakLabel = Label();
            var returnLabel = Label();

            var variableMoreThanThree = GreaterThan(intVariable, Constant(3));
            var ifMoreThanThreeReturn = IfThen(variableMoreThanThree, Return(returnLabel));

            var loop = Loop(Block(ifMoreThanThreeReturn, incrementVariable), breakLabel);
            var lambdaBody = Block(new[] { intVariable }, loop, Label(returnLabel));

            var loopLambda = Lambda<Action>(lambdaBody);
            loopLambda.PrintCSharp();
            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_break_and_continue(TestContext t)
        {
            var intVariable1 = Variable(typeof(int), "i");
            var incrementVariable1 = PreIncrementAssign(intVariable1);

            var intVariable2 = Variable(typeof(int), "j");
            var incrementVariable2 = PreIncrementAssign(intVariable2);

            var breakLabel = Label();
            var continueLabel = Label();

            var variable2EqualsZero = Equal(intVariable2, Constant(0));
            var incrementVariable2AndContinue = Block(incrementVariable2, Continue(continueLabel));
            var ifVariable2IsZeroIncrementAndContinue = IfThen(variable2EqualsZero, incrementVariable2AndContinue);

            var variable1MoreThanThree = GreaterThan(intVariable1, Constant(3));
            var ifVariable1MoreThanThreeBreak = IfThen(variable1MoreThanThree, Break(breakLabel));

            var loopBody = Block(ifVariable2IsZeroIncrementAndContinue, ifVariable1MoreThanThreeBreak, incrementVariable1);
            var loopWithBreakAndContinue = Loop(loopBody, breakLabel, continueLabel);
            var lambdaBody = Block(new[] { intVariable1, intVariable2 }, loopWithBreakAndContinue);

            var loopLambda = Lambda<Action>(lambdaBody);
            loopLambda.PrintCSharp();
            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_unused_continue(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var incrementVariable = PreIncrementAssign(intVariable);

            var breakLabel = Label();
            var continueLabel = Label();

            var variableMoreThanThree = GreaterThan(intVariable, Constant(3));
            var ifMoreThanThreeReturn = IfThen(variableMoreThanThree, Break(breakLabel));

            var loop = Loop(Block(ifMoreThanThreeReturn, incrementVariable), breakLabel, continueLabel);
            var lambdaBody = Block(new[] { intVariable }, loop);

            var loopLambda = Lambda<Action>(lambdaBody);
            loopLambda.PrintCSharp();
            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_unused_break_and_continue(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var incrementVariable = PreIncrementAssign(intVariable);

            var breakLabel = Label();
            var continueLabel = Label();
            var returnLabel = Label();

            var variableMoreThanThree = GreaterThan(intVariable, Constant(3));
            var ifMoreThanThreeReturn = IfThen(variableMoreThanThree, Return(returnLabel));

            var loop = Loop(Block(ifMoreThanThreeReturn, incrementVariable), breakLabel, continueLabel);
            var lambdaBody = Block(new[] { intVariable }, loop, Label(returnLabel));

            var loopLambda = Lambda<Action>(lambdaBody);
            loopLambda.PrintCSharp();
            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            loopFunc.Invoke();
        }

        public void Loop_with_return_value(TestContext t)
        {
            var intVariable = Variable(typeof(int), "i");
            var assignVariable = Assign(intVariable, Constant(4));

            var returnLabel = Label(typeof(int));

            var variableMoreThanThree = GreaterThan(intVariable, Constant(3));
            var ifMoreThanThreeReturnFive = IfThen(variableMoreThanThree, Return(returnLabel, Constant(5)));

            var loop = Loop(Block(assignVariable, ifMoreThanThreeReturnFive));
            var lambdaBody = Block(new[] { intVariable }, loop, Label(returnLabel, Constant(3)));

            var loopLambda = Lambda<Func<int>>(lambdaBody);
            loopLambda.PrintCSharp();
            var loopFunc = loopLambda.CompileFast(true);

            Asserts.IsNotNull(loopFunc);

            var result = loopFunc.Invoke();

            Asserts.AreEqual(5, result);
        }
    }
}
