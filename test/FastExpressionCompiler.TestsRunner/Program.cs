//#define INTERPRETATION_DIAGNOSTICS

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using FastExpressionCompiler.IssueTests;

namespace FastExpressionCompiler.UnitTests
{
    public class Program
    {
        public static void Main(string[] args)
        {
            RunRuntimeAccessorContracts();
            if (Array.IndexOf(args, "--runtime-accessor-contracts") >= 0)
                return;

            var csharpValidator = new CSharpOutputValidator();
            csharpValidator.Attach();

            // TestTools.AllowPrintCS = false;
            // TestTools.AllowPrintIL = false;
            // TestTools.AllowPrintExpression = false;

            // ILGeneratorTools.DisableILGeneratorPooling = true;
            // LightExpression.ILGeneratorTools.DisableILGeneratorPooling = true;

            // new LightExpression.IssueTests.Issue414_Incorrect_il_when_passing_by_ref_value().Run();
            // new TryCatchTests().Run();
            // new Issue320_Bad_label_content_in_ILGenerator_when_creating_through_DynamicModule().Run();
            // new Issue422_InvalidProgramException_when_having_TryCatch_Default_in_Catch().Run();
            // new Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values().Run();
            // new LightExpression.IssueTests.Issue365_Working_with_ref_return_values().Run();
            // new LightExpression.IssueTests.Issue321_Call_with_out_parameter_to_field_type_that_is_not_value_type_fails().Run();
            // new LightExpression.IssueTests.Issue363_ActionFunc16Generics().Run();
            // new Issue455_TypeAs_should_return_null().Run();
            // new BlockTests().Run();
            // new LightExpression.IssueTests.Issue237_Trying_to_implement_For_Foreach_loop_but_getting_an_InvalidProgramException_thrown().Run();
            // new AssignTests().Run();
            // new LightExpression.IssueTests.Issue365_Working_with_ref_return_values().Run();
            // new ArithmeticOperationsTests().Run();
            // new Issue156_InvokeAction().Run();
            // new Issue252_Bad_code_gen_for_comparison_of_nullable_type_to_null().Run();
            // new ConditionalOperatorsTests().Run();
            // new ConstantAndConversionTests().Run();
            // new Issue284_Invalid_Program_after_Coalesce().Run(); // test print cs
            // new Issue440_Errors_with_simplified_Switch_cases().Run(); // test print cs
            // new LoopTests().Run(); // test print cs
            // new Issue458_Support_TryFault().Run();
            // new Issue127_Switch_is_supported().Run();
            // new Issue316_in_parameter().Run();
            // new LightExpression.IssueTests.Issue347_InvalidProgramException_on_compiling_an_expression_that_returns_a_record_which_implements_IList().Run();
            // new LightExpression.UnitTests.NestedLambdasSharedToExpressionCodeStringTest().Run();
            // new LightExpression.IssueTests.Issue274_Failing_Expressions_in_Linq2DB().Run();
            // new LightExpression.IssueTests.Issue55_CompileFast_crash_with_ref_parameter().Run();
            // new LightExpression.IssueTests.Issue341_Equality_comparison_between_nullable_and_null_inside_Any_produces_incorrect_compiled_expression().Run();
            // new Issue441_Fails_to_pass_Constant_as_call_parameter_by_reference().Run();
            // new Issue461_InvalidProgramException_when_null_checking_type_by_ref().Run();

            var testXStopwatch = Stopwatch.StartNew();
            var st = new TestRun(TestFlags.RethrowException);
            var lt = new LightExpression.TestRun(LightExpression.TestFlags.RethrowException);
            var ft = new FlatExpression.TestRun(FlatExpression.TestFlags.RethrowException);
            var ftTime = 0L;
            var ftTask = Task.Run(() =>
            {
                var ftStopwatch = Stopwatch.StartNew();
                ft.Run(new FlatExpression.UnitTests.IntAddCompileTests());
                ft.Run(new FlatExpression.UnitTests.CallTests());
                ft.Run(new FlatExpression.UnitTests.ArithmeticOperationsTests());
                ft.Run(new FlatExpression.UnitTests.UnaryExpressionTests());
                ft.Run(new FlatExpression.UnitTests.DefaultTests());
                ft.Run(new FlatExpression.UnitTests.CoalesceTests());
                ft.Run(new FlatExpression.UnitTests.TypeBinaryExpressionTests());
                ft.Run(new FlatExpression.UnitTests.EqualityOperatorsTests());
                ft.Run(new FlatExpression.UnitTests.ConditionalOperatorsTests());
                ft.Run(new FlatExpression.UnitTests.GotoTests());
                ft.Run(new FlatExpression.UnitTests.LoopTests());
                ft.Run(new FlatExpression.UnitTests.ArithmeticExceptionOperandsTests());
                ft.Run(new FlatExpression.UnitTests.ArrayBoundsExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ArrayIndexExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ArrayInitializerExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.AssignmentNullCheckTests());
                ft.Run(new FlatExpression.UnitTests.BlockVariableBindingRegressionTests());
                ft.Run(new FlatExpression.UnitTests.BoxedCaptureRefTests());
                ft.Run(new FlatExpression.UnitTests.CatchEntryStackTests());
                ft.Run(new FlatExpression.UnitTests.CheckedFloatingArithmeticRegressionTests());
                ft.Run(new FlatExpression.UnitTests.CompoundAssignmentExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.CompoundIndexExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.DelegateExceptionArgumentsTests());
                ft.Run(new FlatExpression.UnitTests.ExceptionRegionValidationRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ExcessiveArityRegressionTests());
                ft.Run(new FlatExpression.UnitTests.FrameworkFilterRejectionTests());
                ft.Run(new FlatExpression.UnitTests.IndexerExceptionSpillRegressionTests());
                ft.Run(new FlatExpression.UnitTests.IndexerReadExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.InlinedRethrowBoundaryRegressionTests());
                ft.Run(new FlatExpression.UnitTests.IntegerSwitchDispatchRegressionTests());
                ft.Run(new FlatExpression.UnitTests.LiftedOperandEvaluationRegressionTests());
                ft.Run(new FlatExpression.UnitTests.LocalReturnTargetTests());
                ft.Run(new FlatExpression.UnitTests.MethodBasedNotRegressionTests());
                ft.Run(new FlatExpression.UnitTests.MultidimensionalGetStorageRegressionTests());
                ft.Run(new FlatExpression.UnitTests.MultiRankArrayReceiverRegressionTests());
                ft.Run(new FlatExpression.UnitTests.NestedCompoundExceptionRegressionTests());
#if NET8_0_OR_GREATER
                ft.Run(new FlatExpression.UnitTests.NestedStructFieldAddressRegressionTests());
#endif
                ft.Run(new FlatExpression.UnitTests.NonVectorArrayRegressionTests());
                ft.Run(new FlatExpression.UnitTests.NullableCompoundWritebackTests());
                ft.Run(new FlatExpression.UnitTests.OperandValueContextRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ReadonlyRefFieldRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ReadonlyValueReceiverRegressionTests());
                ft.Run(new FlatExpression.UnitTests.RefAssignmentExceptionTests());
                ft.Run(new FlatExpression.UnitTests.RefCopybackReceiverReviewTests());
                ft.Run(new FlatExpression.UnitTests.RefCopybackRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ReferenceInstanceCallRegressionTests());
                ft.Run(new FlatExpression.UnitTests.ReturnPatternScopeTests());
                ft.Run(new FlatExpression.UnitTests.RuntimeExpressionInvokeTests());
                ft.Run(new FlatExpression.UnitTests.RuntimeSwitchCaseRegressionTests());
                ft.Run(new FlatExpression.UnitTests.RuntimeSwitchExceptionRegressionTests());
                ft.Run(new FlatExpression.UnitTests.StaticFieldAddressRegressionTests());
                ft.Run(new FlatExpression.UnitTests.TryResultValueRegressionTests());
                ft.Run(new FlatExpression.UnitTests.UnaryParameterAssignmentTests());
                ft.Run(new FlatExpression.UnitTests.UnboxStorageRegressionTests());
                ft.Run(new FlatExpression.UnitTests.UserDefinedLogicalRegressionTests());
                ft.Run(new FlatExpression.UnitTests.VoidLabelValueRegressionTests());
                ftTime = ftStopwatch.ElapsedMilliseconds;
            });

            // the Light tests run on the thread pool in parallel with the System ones
            var ltTime = 0L;
            var ltTask = Task.Run(() =>
            {
                var ltStopwatch = Stopwatch.StartNew();
                lt.Run(new LightExpression.UnitTests.IntAddCompileTests());
                lt.Run(new LightExpression.UnitTests.CallTests());
                lt.Run(new LightExpression.UnitTests.ArithmeticOperationsTests());
                lt.Run(new LightExpression.UnitTests.UnaryExpressionTests());
                lt.Run(new LightExpression.UnitTests.DefaultTests());
                lt.Run(new LightExpression.UnitTests.CoalesceTests());
                lt.Run(new LightExpression.UnitTests.TypeBinaryExpressionTests());
                lt.Run(new LightExpression.UnitTests.EqualityOperatorsTests());
                lt.Run(new LightExpression.UnitTests.ConditionalOperatorsTests());
                lt.Run(new LightExpression.UnitTests.GotoTests());
                lt.Run(new LightExpression.UnitTests.LoopTests());
                lt.Run(new LightExpression.UnitTests.InvokeRefArgumentRegressionTests());
                lt.Run(new LightExpression.UnitTests.StructInterfaceSettersTests());
                lt.Run(new LightExpression.UnitTests.NullableBoxingRegressionTests());
                lt.Run(new LightExpression.UnitTests.LocalReturnTargetTests());
                lt.Run(new LightExpression.UnitTests.NullableRefAddressTests());
                lt.Run(new LightExpression.UnitTests.RuntimeSwitchCaseRegressionTests());
                lt.Run(new LightExpression.UnitTests.RefDelegateReceiversTests());
                lt.Run(new LightExpression.UnitTests.StaticFieldAddressRegressionTests());
                lt.Run(new LightExpression.UnitTests.UnaryParameterAssignmentTests());
                lt.Run(new LightExpression.UnitTests.ReferenceUnboxingRegressionTests());
                lt.Run(new LightExpression.UnitTests.BoxedCaptureRefTests());
                lt.Run(new LightExpression.UnitTests.ReferenceComparisonExceptionTests());
                lt.Run(new LightExpression.UnitTests.DelegateExceptionArgumentsTests());
                lt.Run(new LightExpression.UnitTests.MultidimensionalGetStorageRegressionTests());
                lt.Run(new LightExpression.UnitTests.AbstractConstructorRegressionTests());
                lt.Run(new LightExpression.UnitTests.AssignmentNullCheckTests());
                lt.Run(new LightExpression.UnitTests.DirectLogicalFactoryRegressionTests());
                lt.Run(new LightExpression.UnitTests.IntrinsicConstructorSpillsTests());
                lt.Run(new LightExpression.UnitTests.RefCopybackReceiverReviewTests());
                lt.Run(new LightExpression.UnitTests.RefCopybackRegressionTests());
                lt.Run(new LightExpression.UnitTests.ArrayBoundsExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.BackwardTypedLabelTests());
                lt.Run(new LightExpression.UnitTests.TryResultValueRegressionTests());
                lt.Run(new LightExpression.UnitTests.FrameworkFilterRejectionTests());
                lt.Run(new LightExpression.UnitTests.ExceptionRegionValidationRegressionTests());
                lt.Run(new LightExpression.UnitTests.NonVectorArrayRegressionTests());
                lt.Run(new LightExpression.UnitTests.UnboxStorageRegressionTests());
                lt.Run(new LightExpression.UnitTests.AtomicArithmeticSpillTests());
                lt.Run(new LightExpression.UnitTests.ArrayInitializerExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.VoidSwitchConversionRegressionTests());
                lt.Run(new LightExpression.UnitTests.ReadonlyRefFieldRegressionTests());
                lt.Run(new LightExpression.UnitTests.NullableCompoundWritebackTests());
                lt.Run(new LightExpression.UnitTests.LiftedUserDefinedLogicalRegressionTests());
                lt.Run(new LightExpression.UnitTests.UserDefinedLogicalRegressionTests());
                lt.Run(new LightExpression.UnitTests.RuntimeSwitchExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.NestedBindingSpillsTests());
                lt.Run(new LightExpression.UnitTests.RuntimeExpressionInvokeTests());
                lt.Run(new LightExpression.UnitTests.IgnoredMemberInitializerTests());
                lt.Run(new LightExpression.UnitTests.VoidLabelValueRegressionTests());
                lt.Run(new LightExpression.UnitTests.ReferenceInstanceCallRegressionTests());
                lt.Run(new LightExpression.UnitTests.NestedBindingNullReceiversTests());
                lt.Run(new LightExpression.UnitTests.ReadonlyNestedBindingTests());
                lt.Run(new LightExpression.UnitTests.MultiRankArrayReceiverRegressionTests());
                lt.Run(new LightExpression.UnitTests.FormalReferenceTemporariesTests());
                lt.Run(new LightExpression.UnitTests.ArrayIndexExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.IndexerExceptionSpillRegressionTests());
                lt.Run(new LightExpression.UnitTests.ValuePropertyBindingValidationTests());
                lt.Run(new LightExpression.UnitTests.ReadonlyValueReceiverRegressionTests());
                lt.Run(new LightExpression.UnitTests.ReturnPatternScopeTests());
                lt.Run(new LightExpression.UnitTests.DirectQuotedInvocationTests());
                lt.Run(new LightExpression.UnitTests.InlinedRethrowBoundaryRegressionTests());
                lt.Run(new LightExpression.UnitTests.BlockVariableBindingRegressionTests());
                lt.Run(new LightExpression.UnitTests.ComparisonReductionRegressionTests());
                lt.Run(new LightExpression.UnitTests.CompoundAssignmentExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.NestedCompoundExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.ArithmeticExceptionOperandsTests());
                lt.Run(new LightExpression.UnitTests.IndexerReadExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.MemberBindingExceptionTests());
                lt.Run(new LightExpression.UnitTests.CaptureFreeQuoteRegressionTests());
                lt.Run(new LightExpression.UnitTests.QuoteIdentityRegressionTests());
                lt.Run(new LightExpression.UnitTests.ArrayBoundConversionRegressionTests());
                lt.Run(new LightExpression.UnitTests.EmptyRuntimeVariablesTests());
                lt.Run(new LightExpression.UnitTests.CheckedFloatingArithmeticRegressionTests());
                lt.Run(new LightExpression.UnitTests.CollectionInitializerExceptionTests());
                lt.Run(new LightExpression.UnitTests.NestedLambdaValidationTests());
                lt.Run(new LightExpression.UnitTests.OperandValueContextRegressionTests());
                lt.Run(new LightExpression.UnitTests.ByrefLambdaInliningTests());
                lt.Run(new LightExpression.UnitTests.CompoundIndexExceptionRegressionTests());
                lt.Run(new LightExpression.UnitTests.ExcessiveArityRegressionTests());
#if NET8_0_OR_GREATER
                lt.Run(new LightExpression.UnitTests.NestedStructFieldAddressRegressionTests());
                lt.Run(new LightExpression.IssueTests.Issue490_Regression_in_compiling_lambdas_with_ref_struct_parameters());
#endif

                lt.Run(new LightExpression.IssueTests.Issue398_Optimize_Switch_with_OpCodes_Switch());
                lt.Run(new LightExpression.IssueTests.Issue431_Add_structural_equality_comparison_to_LightExpression());
                lt.Run(new LightExpression.IssueTests.Issue468_Optimize_the_delegate_access_to_the_Closure_object_for_the_modern_NET());
                lt.Run(new LightExpression.IssueTests.Issue472_TryInterpret_and_Reduce_primitive_arithmetic_and_logical_expressions_during_the_compilation());
                lt.Run(new LightExpression.IssueTests.Issue473_InvalidProgramException_when_using_Expression_Condition_with_converted_decimal_expression());
                lt.Run(new LightExpression.IssueTests.Issue476_System_ExecutionEngineException_with_nullables_on_repeated_calls_to_ConcurrentDictionary());
                lt.Run(new LightExpression.IssueTests.Issue499_InvalidProgramException_for_Sorting_and_comparison_function());
                lt.Run(new LightExpression.IssueTests.Issue561_NonBooleanEqualityOperator());
                lt.Run(new LightExpression.UnitTests.ByRefConversionRegressionTests());
                lt.Run(new LightExpression.UnitTests.RefAssignmentExceptionTests());
                lt.Run(new LightExpression.UnitTests.PropertyGetterReceiverRegressionTests());
                lt.Run(new LightExpression.UnitTests.RuntimeTypeConstantRegressionTests());
                lt.Run(new LightExpression.UnitTests.MemberConstructorExceptionTests());
                lt.Run(new LightExpression.UnitTests.MethodBasedNotRegressionTests());
                lt.Run(new LightExpression.UnitTests.ExtensionReductionIdentityRegressionTests());
                lt.Run(new LightExpression.UnitTests.LiftedOperandEvaluationRegressionTests());
                lt.Run(new LightExpression.UnitTests.StringReferenceIdentityTests());
                lt.Run(new LightExpression.UnitTests.IntegerSwitchDispatchRegressionTests());
                lt.Run(new LightExpression.UnitTests.ParityTests());
                lt.Run(new LightExpression.UnitTests.CatchEntryStackTests());
                ltTime = ltStopwatch.ElapsedMilliseconds;
            });

            var stStopwatch = Stopwatch.StartNew();
            st.Run(new IntAddCompileTests());
            st.Run(new CallTests());
            st.Run(new ArithmeticOperationsTests());
            st.Run(new UnaryExpressionTests());
            st.Run(new DefaultTests());
            st.Run(new CoalesceTests());
            st.Run(new TypeBinaryExpressionTests());
            st.Run(new EqualityOperatorsTests());
            st.Run(new ConditionalOperatorsTests());
            st.Run(new GotoTests());
            st.Run(new LoopTests());
            st.Run(new InvokeRefArgumentRegressionTests());
            st.Run(new StructInterfaceSettersTests());
            st.Run(new NullableBoxingRegressionTests());
            st.Run(new LocalReturnTargetTests());
            st.Run(new NullableRefAddressTests());
            st.Run(new LiftedRefConversionRegressionTests());
            st.Run(new RuntimeSwitchCaseRegressionTests());
            st.Run(new RefDelegateReceiversTests());
            st.Run(new StaticFieldAddressRegressionTests());
            st.Run(new UnaryParameterAssignmentTests());
            st.Run(new ReferenceUnboxingRegressionTests());
            st.Run(new BoxedCaptureRefTests());
            st.Run(new ReferenceComparisonExceptionTests());
            st.Run(new DelegateExceptionArgumentsTests());
            st.Run(new MultidimensionalGetStorageRegressionTests());
            st.Run(new AbstractConstructorRegressionTests());
            st.Run(new AssignmentNullCheckTests());
            st.Run(new DirectLogicalFactoryRegressionTests());
            st.Run(new IntrinsicConstructorSpillsTests());
            st.Run(new RefCopybackReceiverReviewTests());
            st.Run(new RefCopybackRegressionTests());
            st.Run(new ArrayBoundsExceptionRegressionTests());
            st.Run(new BackwardTypedLabelTests());
            st.Run(new TryResultValueRegressionTests());
            st.Run(new FrameworkFilterRejectionTests());
            st.Run(new ExceptionRegionValidationRegressionTests());
            st.Run(new NonVectorArrayRegressionTests());
            st.Run(new RefConversionStorageTests());
            st.Run(new UnboxStorageRegressionTests());
            st.Run(new AtomicArithmeticSpillTests());
            st.Run(new ArrayInitializerExceptionRegressionTests());
            st.Run(new ReadonlyRefFieldRegressionTests());
            st.Run(new NullableCompoundWritebackTests());
            st.Run(new LiftedUserDefinedLogicalRegressionTests());
            st.Run(new UserDefinedLogicalRegressionTests());
            st.Run(new RuntimeSwitchExceptionRegressionTests());
            st.Run(new NestedBindingSpillsTests());
            st.Run(new RuntimeExpressionInvokeTests());
            st.Run(new IgnoredMemberInitializerTests());
            st.Run(new VoidLabelValueRegressionTests());
            st.Run(new ReferenceInstanceCallRegressionTests());
            st.Run(new NestedBindingNullReceiversTests());
            st.Run(new ReadonlyNestedBindingTests());
            st.Run(new MultiRankArrayReceiverRegressionTests());
            st.Run(new FormalReferenceTemporariesTests());
            st.Run(new ArrayIndexExceptionRegressionTests());
            st.Run(new IndexerExceptionSpillRegressionTests());
            st.Run(new ValuePropertyBindingValidationTests());
            st.Run(new ReadonlyValueReceiverRegressionTests());
            st.Run(new ReturnPatternScopeTests());
            st.Run(new DirectQuotedInvocationTests());
            st.Run(new InlinedRethrowBoundaryRegressionTests());
            st.Run(new BlockVariableBindingRegressionTests());
            st.Run(new ComparisonReductionRegressionTests());
            st.Run(new CompoundAssignmentExceptionRegressionTests());
            st.Run(new NestedCompoundExceptionRegressionTests());
            st.Run(new ArithmeticExceptionOperandsTests());
            st.Run(new IndexerReadExceptionRegressionTests());
            st.Run(new MemberBindingExceptionTests());
            st.Run(new CaptureFreeQuoteRegressionTests());
            st.Run(new QuoteIdentityRegressionTests());
            st.Run(new ArrayBoundConversionRegressionTests());
            st.Run(new EmptyRuntimeVariablesTests());
            st.Run(new CheckedFloatingArithmeticRegressionTests());
            st.Run(new CollectionInitializerExceptionTests());
            st.Run(new NestedLambdaValidationTests());
            st.Run(new OperandValueContextRegressionTests());
            st.Run(new ByrefLambdaInliningTests());
            st.Run(new CompoundIndexExceptionRegressionTests());
            st.Run(new ExcessiveArityRegressionTests());
            st.Run(new NestedStructFieldAddressRegressionTests());
            st.Run(new Issue499_InvalidProgramException_for_Sorting_and_comparison_function());
            st.Run(new Issue561_NonBooleanEqualityOperator());
            st.Run(new ReductionProgressRegressionTests());
            st.Run(new ByRefConversionRegressionTests());
            st.Run(new RefAssignmentExceptionTests());
            st.Run(new PropertyGetterReceiverRegressionTests());
            st.Run(new RuntimeTypeConstantRegressionTests());
            st.Run(new MemberConstructorExceptionTests());
            st.Run(new MethodBasedNotRegressionTests());
            st.Run(new CustomReducibleNodeRegressionTests());
            st.Run(new ExtensionReductionIdentityRegressionTests());
            st.Run(new LiftedOperandEvaluationRegressionTests());
            st.Run(new StringReferenceIdentityTests());
            st.Run(new IntegerSwitchDispatchRegressionTests());
            st.Run(new ParityTests());
            st.Run(new CatchEntryStackTests());
            st.Run(new Issue498_InvalidProgramException_when_using_loop());
            st.Run(new Issue495_Incomplete_pattern_detection_for_NotSupported_1007_Return_goto_from_TryCatch_with_Assign_generates_invalid_IL());
            st.Run(new Issue480_CLR_detected_an_invalid_program_exception());
            st.Run(new Issue431_Add_structural_equality_comparison_to_LightExpression());
#if NET8_0_OR_GREATER
            st.Run(new Issue487_Fix_ToCSharpString_output_for_boolean_equality_expressions());
            st.Run(new Issue475_Reuse_DynamicMethod_if_possible());
#endif


            var stTime = stStopwatch.ElapsedMilliseconds;
            ltTask.Wait();
            ftTask.Wait();

            if (st.FailedTestCount > 0 || lt.FailedTestCount > 0 || ft.FailedTestCount > 0)
            {
                Console.WriteLine("ERROR: Some TestX tests are FAILED!");
                Environment.Exit(1);
            }
            Console.WriteLine($"//TestX: {st.TotalTestCount + lt.TotalTestCount + ft.TotalTestCount} tests are passing in {testXStopwatch.ElapsedMilliseconds} ms (System: {st.TotalTestCount} in {stTime} ms, Light: {lt.TotalTestCount} in {ltTime} ms, Flat: {ft.TotalTestCount} in {ftTime} ms, in parallel).");

            RunAllTests();
            csharpValidator.Detach();
            if (!csharpValidator.ReportAndVerify())
                Environment.ExitCode = 1;
        }

        private static void RunRuntimeAccessorContracts()
        {
            var standard = new TestRun(TestFlags.RethrowException);
            standard.Run(new RuntimeAccessorContractTests());
            var light = new LightExpression.TestRun(LightExpression.TestFlags.RethrowException);
            light.Run(new LightExpression.UnitTests.RuntimeAccessorContractTests());
            if (standard.FailedTestCount != 0 || light.FailedTestCount != 0)
                throw new InvalidOperationException("Runtime accessor contracts failed; see the member/assertion diagnostics above.");
            Console.WriteLine($"Runtime accessor contracts passed: {standard.TotalTestCount} Standard, {light.TotalTestCount} LightExpression.");
        }

        public static void RunAllTests()
        {
            var failed = false;
            var totalTestsPassed = 0;
            void Run(Func<int> run, string name = null)
            {
                try
                {
                    var testsPassed = run();
                    totalTestsPassed += testsPassed;
#if DEBUG
                    // we don't need to list the tests one-by-one on CI, and it makes avoiding it saves 30% of time
                    var testsName = name ?? run.Method.DeclaringType.FullName;
                    Console.WriteLine($"{testsPassed,-4} of {testsName}");
#endif
                }
                catch (Exception ex)
                {
                    failed = true;
                    var testsName = name ?? run.Method.DeclaringType.FullName;
                    Console.WriteLine($"""
                    --------------------------------------------
                    ERROR: Tests `{testsName}` failed with
                    {ex}
                    --------------------------------------------
                    """);
                }
            }

            Console.WriteLine("""

            //## .NET Latest (Core): Running UnitTests and IssueTests in parallel...
            """);

            var sw = Stopwatch.StartNew();

            var unitTests = Task.Run(() =>
            {
                Run(new AssignTests().Run);
                Run(new LightExpression.UnitTests.AssignTests().Run);
                Run(new BinaryExpressionTests().Run);
                Run(new LightExpression.UnitTests.BinaryExpressionTests().Run);
                Run(new BlockTests().Run);
                Run(new LightExpression.UnitTests.BlockTests().Run);
                Run(new ClosureConstantTests().Run);
                Run(new LightExpression.UnitTests.ClosureConstantTests().Run);
                Run(new ConstantAndConversionTests().Run);
                Run(new LightExpression.UnitTests.ConstantAndConversionTests().Run);
                Run(new ConvertOperatorsTests().Run);
                Run(new LightExpression.UnitTests.ConvertOperatorsTests().Run);
                Run(new ConstructorCallTests().Run);
                Run(new LightExpression.UnitTests.ConstructorCallTests().Run);
                Run(new HoistedLambdaExprTests().Run);
                Run(new LightExpression.UnitTests.HoistedLambdaExprTests().Run);
                Run(new ListInitTests().Run);
                Run(new LightExpression.UnitTests.ListInitTests().Run);
                Run(new ManuallyComposedExprTests().Run);
                Run(new LightExpression.UnitTests.ManuallyComposedExprTests().Run);
                Run(new NestedLambdaTests().Run);
                Run(new LightExpression.UnitTests.NestedLambdaTests().Run);
                Run(new PreConstructedClosureTests().Run);
                Run(new LightExpression.UnitTests.PreConstructedClosureTests().Run);
                Run(new TryCatchTests().Run);
                Run(new LightExpression.UnitTests.TryCatchTests().Run);
                Run(new ValueTypeTests().Run);
                Run(new LightExpression.UnitTests.ValueTypeTests().Run);
                Run(new LightExpression.UnitTests.NestedLambdasSharedToExpressionCodeStringTest().Run);
                Run(new LightExpression.UnitTests.LightExpressionTests().Run);
                Run(new ToCSharpStringTests().Run);
                Run(new LightExpression.UnitTests.ToCSharpStringTests().Run);

                Console.WriteLine($"{Environment.NewLine}//UnitTests are passing in {sw.ElapsedMilliseconds} ms.");

            });

            var issueTests = Task.Run(() =>
            {
#if NET8_0_OR_GREATER && !LIGHT_EXPRESSION
                Run(new EmitHacksTest().Run);
#endif
                Run(new Issue14_String_constant_comparisons_fail().Run);
                Run(new LightExpression.IssueTests.Issue14_String_constant_comparisons_fail().Run);
                Run(new Issue19_Nested_CallExpression_causes_AccessViolationException().Run);
                Run(new LightExpression.IssueTests.Issue19_Nested_CallExpression_causes_AccessViolationException().Run);
                Run(new Issue44_Conversion_To_Nullable_Throws_Exception().Run);
                Run(new LightExpression.IssueTests.Issue44_Conversion_To_Nullable_Throws_Exception().Run);
                Run(new Issue55_CompileFast_crash_with_ref_parameter().Run);
                Run(new LightExpression.IssueTests.Issue55_CompileFast_crash_with_ref_parameter().Run);
                Run(new LightExpression.IssueTests.Issue65_Add_LightExpression_Elvis_operator_support().Run);
                Run(new Issue67_Equality_comparison_with_nullables_throws_at_delegate_invoke().Run);
                Run(new Issue71_Cannot_bind_to_the_target_method_because_its_signature().Run);
                Run(new LightExpression.IssueTests.Issue71_Cannot_bind_to_the_target_method_because_its_signature().Run);
                Run(new Issue72_Try_CompileFast_for_MS_Extensions_ObjectMethodExecutor().Run);
                Run(new Issue76_Expression_Convert_causing_signature_or_security_transparency_is_not_compatible_exception().Run);
                Run(new LightExpression.IssueTests.Issue76_Expression_Convert_causing_signature_or_security_transparency_is_not_compatible_exception().Run);
                Run(new Issue78_blocks_with_constant_return().Run);
                Run(new LightExpression.IssueTests.Issue78_blocks_with_constant_return().Run);
                Run(new Issue83_linq2db().Run);
                Run(new LightExpression.IssueTests.Issue83_linq2db().Run);
                Run(new Issue88_Constant_from_static_field().Run);
                Run(new LightExpression.IssueTests.Issue88_Constant_from_static_field().Run);
                Run(new Issue91_Issue95_Tests().Run);
                Run(new LightExpression.IssueTests.Issue91_Issue95_Tests().Run);
                Run(new Issue100_LightExpression_wrong_return_type().Run);
                Run(new LightExpression.IssueTests.Issue100_LightExpression_wrong_return_type().Run);
                Run(new Issue101_Not_supported_Assign_Modes().Run);
                Run(new LightExpression.IssueTests.Issue101_Not_supported_Assign_Modes().Run);
                Run(new Issue102_Label_and_Goto_Expression().Run);
                Run(new LightExpression.IssueTests.Issue102_Label_and_Goto_Expression().Run);
                Run(new Issue106_Power_support().Run);
                Run(new LightExpression.IssueTests.Issue106_Power_support().Run);
                Run(new Issue107_Assign_also_works_for_variables().Run);
                Run(new LightExpression.IssueTests.Issue107_Assign_also_works_for_variables().Run);
                Run(new Issue127_Switch_is_supported().Run);
                Run(new LightExpression.IssueTests.Issue127_Switch_is_supported().Run);
                Run(new Issue146_bool_par().Run);
                Run(new LightExpression.IssueTests.Issue146_bool_par().Run);
                Run(new Issue147_int_try_parse().Run);
                Run(new LightExpression.IssueTests.Issue147_int_try_parse().Run);
                Run(new Issue150_New_AttemptToReadProtectedMemory().Run);
                Run(new LightExpression.IssueTests.Issue150_New_AttemptToReadProtectedMemory().Run);
                Run(new Issue153_MinValueMethodNotSupported().Run);
                Run(new LightExpression.IssueTests.Issue153_MinValueMethodNotSupported().Run);
                Run(new Issue156_InvokeAction().Run);
                Run(new LightExpression.IssueTests.Issue156_InvokeAction().Run);
                Run(new Issue159_NumericConversions().Run);
                Run(new LightExpression.IssueTests.Issue159_NumericConversions().Run);
                Run(new Issue170_Serializer_Person_Ref().Run);
                Run(new LightExpression.IssueTests.Issue170_Serializer_Person_Ref().Run);
                Run(new Issue174_NullReferenceInSetter().Run);
                Run(new LightExpression.IssueTests.Issue174_NullReferenceInSetter().Run);
                Run(new Issue177_Cannot_compile_to_the_required_delegate_type_with_non_generic_CompileFast().Run);
                Run(new LightExpression.IssueTests.Issue177_Cannot_compile_to_the_required_delegate_type_with_non_generic_CompileFast().Run);
                Run(new Issue179_Add_something_like_LambdaExpression_CompileToMethod().Run);
                Run(new LightExpression.IssueTests.Issue179_Add_something_like_LambdaExpression_CompileToMethod().Run);
                Run(new Issue181_TryEmitIncDecAssign_InvalidCastException().Run);
                Run(new LightExpression.IssueTests.Issue181_TryEmitIncDecAssign_InvalidCastException().Run);
                // todo: @wip
                // Run(new Issue183_NullableDecimal().Run);
                // Run(new LightExpression.IssueTests.Issue183_NullableDecimal().Run);
                Run(new Issue190_Inc_Dec_Assign_Parent_Block_Var().Run);
                Run(new LightExpression.IssueTests.Issue190_Inc_Dec_Assign_Parent_Block_Var().Run);
                Run(new Issue196_AutoMapper_tests_are_failing_when_using_FEC().Run);
                Run(new LightExpression.IssueTests.Issue196_AutoMapper_tests_are_failing_when_using_FEC().Run);
                Run(new Issue197_Operation_could_destabilize_the_runtime().Run);
                Run(new LightExpression.IssueTests.Issue197_Operation_could_destabilize_the_runtime().Run);
                Run(new Issue204_Operation_could_destabilize_the_runtime__AutoMapper().Run);
                Run(new LightExpression.IssueTests.Issue204_Operation_could_destabilize_the_runtime__AutoMapper().Run);
                Run(new Issue209_AutoMapper_Operation_could_destabilize_the_runtime().Run);
                Run(new LightExpression.IssueTests.Issue209_AutoMapper_Operation_could_destabilize_the_runtime().Run);
                Run(new Issue243_Pass_Parameter_By_Ref_is_supported().Run);
                Run(new LightExpression.IssueTests.Issue243_Pass_Parameter_By_Ref_is_supported().Run);
                Run(new Nested_lambdas_assigned_to_vars().Run);
                Run(new LightExpression.IssueTests.Nested_lambdas_assigned_to_vars().Run);
                Run(new LightExpression.IssueTests.Issue231_ExpressionNew_does_not_work_with_struct().Run);
                Run(new Issue252_Bad_code_gen_for_comparison_of_nullable_type_to_null().Run);
                Run(new LightExpression.IssueTests.Issue252_Bad_code_gen_for_comparison_of_nullable_type_to_null().Run);

                Run(new Issue248_Calling_method_with_in_out_parameters_in_expression_lead_to_NullReferenceException_on_calling_site().Run);
                Run(new LightExpression.IssueTests.Issue248_Calling_method_with_in_out_parameters_in_expression_lead_to_NullReferenceException_on_calling_site().Run);

                Run(new Issue251_Bad_code_gen_for_byRef_parameters().Run);
                Run(new LightExpression.IssueTests.Issue251_Bad_code_gen_for_byRef_parameters().Run);

#if NET8_0_OR_GREATER
                Run(new Issue237_Trying_to_implement_For_Foreach_loop_but_getting_an_InvalidProgramException_thrown().Run);
                Run(new LightExpression.IssueTests.Issue237_Trying_to_implement_For_Foreach_loop_but_getting_an_InvalidProgramException_thrown().Run);
#endif
                Run(new Issue261_Loop_wih_conditions_fails().Run);
                Run(new LightExpression.IssueTests.Issue261_Loop_wih_conditions_fails().Run);

                Run(new Issue274_Failing_Expressions_in_Linq2DB().Run);
                Run(new LightExpression.IssueTests.Issue274_Failing_Expressions_in_Linq2DB().Run);

                Run(new Issue281_Index_Out_of_Range().Run);
                Run(new LightExpression.IssueTests.Issue281_Index_Out_of_Range().Run);

                Run(new Issue284_Invalid_Program_after_Coalesce().Run);
                Run(new LightExpression.IssueTests.Issue284_Invalid_Program_after_Coalesce().Run);

                Run(new Issue293_Recursive_Methods().Run);
                Run(new LightExpression.IssueTests.Issue293_Recursive_Methods().Run);

                Run(new Issue300_Bad_label_content_in_ILGenerator_in_the_Mapster_benchmark_with_FEC_V3().Run);
                Run(new LightExpression.IssueTests.Issue300_Bad_label_content_in_ILGenerator_in_the_Mapster_benchmark_with_FEC_V3().Run);

                Run(new Issue302_Error_compiling_expression_with_array_access().Run);
                Run(new LightExpression.IssueTests.Issue302_Error_compiling_expression_with_array_access().Run);

                Run(new Issue305_CompileFast_generates_incorrect_code_with_arrays_and_printing().Run);
                Run(new LightExpression.IssueTests.Issue305_CompileFast_generates_incorrect_code_with_arrays_and_printing().Run);

                Run(new Issue307_Switch_with_fall_through_throws_InvalidProgramException().Run);
                Run(new LightExpression.IssueTests.Issue307_Switch_with_fall_through_throws_InvalidProgramException().Run);

                Run(new Issue308_Wrong_delegate_type_returned_with_closure().Run);
                Run(new LightExpression.IssueTests.Issue308_Wrong_delegate_type_returned_with_closure().Run);

                Run(new Issue309_InvalidProgramException_with_MakeBinary_liftToNull_true().Run);
                Run(new LightExpression.IssueTests.Issue309_InvalidProgramException_with_MakeBinary_liftToNull_true().Run);

                Run(new Issue310_InvalidProgramException_ignored_nullable().Run);
                Run(new LightExpression.IssueTests.Issue310_InvalidProgramException_ignored_nullable().Run);

                Run(new Issue314_LiftToNull_ToExpressionString().Run);
                Run(new LightExpression.IssueTests.Issue314_LiftToNull_ToExpressionString().Run);

                Run(new Issue316_in_parameter().Run);
                Run(new LightExpression.IssueTests.Issue316_in_parameter().Run);

                Run(new Issue320_Bad_label_content_in_ILGenerator_when_creating_through_DynamicModule().Run);
                Run(new LightExpression.IssueTests.Issue320_Bad_label_content_in_ILGenerator_when_creating_through_DynamicModule().Run);

                Run(new Issue321_Call_with_out_parameter_to_field_type_that_is_not_value_type_fails().Run);
                Run(new LightExpression.IssueTests.Issue321_Call_with_out_parameter_to_field_type_that_is_not_value_type_fails().Run);

                Run(new Issue322_NullableIntArgumentWithDefaultIntValue().Run);
                Run(new LightExpression.IssueTests.Issue322_NullableIntArgumentWithDefaultIntValue().Run);

                Run(new Issue333_AccessViolationException_and_other_suspicious_behavior_on_invoking_result_of_CompileFast().Run);
                Run(new LightExpression.IssueTests.Issue333_AccessViolationException_and_other_suspicious_behavior_on_invoking_result_of_CompileFast().Run);

                Run(new Issue341_Equality_comparison_between_nullable_and_null_inside_Any_produces_incorrect_compiled_expression().Run);
                Run(new LightExpression.IssueTests.Issue341_Equality_comparison_between_nullable_and_null_inside_Any_produces_incorrect_compiled_expression().Run);

                Run(new LightExpression.IssueTests.Issue346_Is_it_possible_to_implement_ref_local_variables().Run);

                Run(new Issue347_InvalidProgramException_on_compiling_an_expression_that_returns_a_record_which_implements_IList().Run);
                Run(new LightExpression.IssueTests.Issue347_InvalidProgramException_on_compiling_an_expression_that_returns_a_record_which_implements_IList().Run);

                Run(new Issue352_xxxAssign_does_not_work_with_MemberAccess().Run);
                Run(new LightExpression.IssueTests.Issue352_xxxAssign_does_not_work_with_MemberAccess().Run);

                Run(new Issue353_NullReferenceException_when_calling_CompileFast_results().Run);
                Run(new LightExpression.IssueTests.Issue353_NullReferenceException_when_calling_CompileFast_results().Run);

                Run(new Issue355_Error_with_converting_to_from_signed_unsigned_integers().Run);
                Run(new LightExpression.IssueTests.Issue355_Error_with_converting_to_from_signed_unsigned_integers().Run);

                Run(new Issue357_Invalid_program_exception().Run);

                Run(new LightExpression.IssueTests.Issue363_ActionFunc16Generics().Run);

                Run(new LightExpression.IssueTests.Issue365_Working_with_ref_return_values().Run);

                Run(new Issue366_FEC334_gives_incorrect_results_in_some_linq_operations().Run);

                Run(new Issue374_CompileFast_does_not_work_with_HasFlag().Run);
                Run(new LightExpression.IssueTests.Issue374_CompileFast_does_not_work_with_HasFlag().Run);

                Run(new Issue380_Comparisons_with_nullable_types().Run);
                Run(new LightExpression.IssueTests.Issue380_Comparisons_with_nullable_types().Run);

                Run(new Issue386_Value_can_not_be_null_in_Nullable_convert().Run);
                Run(new LightExpression.IssueTests.Issue386_Value_can_not_be_null_in_Nullable_convert().Run);

#if NET8_0_OR_GREATER && !LIGHT_EXPRESSION
                Run(new Issue390_405_406_Mapster_tests().Run);
#endif
                Run(new Issue400_Fix_the_direct_assignment_of_Try_to_Member().Run);
                Run(new LightExpression.IssueTests.Issue400_Fix_the_direct_assignment_of_Try_to_Member().Run);

                Run(new Issue404_String_plus_parameter_causes_Exception_in_target_invocation().Run);
                Run(new LightExpression.IssueTests.Issue404_String_plus_parameter_causes_Exception_in_target_invocation().Run);

                Run(new Issue408_Dictionary_mapping_failing_when_the_InvocationExpression_inlining_is_involved().Run);
                Run(new LightExpression.IssueTests.Issue408_Dictionary_mapping_failing_when_the_InvocationExpression_inlining_is_involved().Run);

                Run(new Issue414_Incorrect_il_when_passing_by_ref_value().Run);
                Run(new LightExpression.IssueTests.Issue414_Incorrect_il_when_passing_by_ref_value().Run);

                Run(new Issue418_Wrong_output_when_comparing_NaN_value().Run);
                Run(new LightExpression.IssueTests.Issue418_Wrong_output_when_comparing_NaN_value().Run);

                Run(new Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation().Run);
                Run(new LightExpression.IssueTests.Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation().Run);

                Run(new Issue420_Nullable_DateTime_comparison_differs_from_Expression_Compile().Run);
                Run(new LightExpression.IssueTests.Issue420_Nullable_DateTime_comparison_differs_from_Expression_Compile().Run);

                Run(new Issue421_Date_difference_is_giving_wrong_negative_value().Run);

                Run(new Issue422_InvalidProgramException_when_having_TryCatch_Default_in_Catch().Run);
                Run(new LightExpression.IssueTests.Issue422_InvalidProgramException_when_having_TryCatch_Default_in_Catch().Run);

                Run(new Issue423_Converting_a_uint_to_a_float_gives_the_wrong_result().Run);
                Run(new LightExpression.IssueTests.Issue423_Converting_a_uint_to_a_float_gives_the_wrong_result().Run);

                Run(new Issue426_Directly_passing_a_method_result_to_another_method_by_ref_fails_with_InvalidProgramException().Run);
                Run(new LightExpression.IssueTests.Issue426_Directly_passing_a_method_result_to_another_method_by_ref_fails_with_InvalidProgramException().Run);

                Run(new Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values().Run);
                Run(new LightExpression.IssueTests.Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values().Run);

                Run(new Issue430_TryCatch_Bad_label_content_in_ILGenerator().Run);
                Run(new LightExpression.IssueTests.Issue430_TryCatch_Bad_label_content_in_ILGenerator().Run);

                Run(new Issue437_Shared_variables_with_nested_lambdas_returning_incorrect_values().Run);
                Run(new LightExpression.IssueTests.Issue437_Shared_variables_with_nested_lambdas_returning_incorrect_values().Run);

                Run(new Issue439_Support_unused_Field_access_in_Block().Run);
                Run(new LightExpression.IssueTests.Issue439_Support_unused_Field_access_in_Block().Run);

                Run(new Issue440_Errors_with_simplified_Switch_cases().Run);
                Run(new LightExpression.IssueTests.Issue440_Errors_with_simplified_Switch_cases().Run);

                Run(new Issue441_Fails_to_pass_Constant_as_call_parameter_by_reference().Run);
                Run(new LightExpression.IssueTests.Issue441_Fails_to_pass_Constant_as_call_parameter_by_reference().Run);

                Run(new Issue442_TryCatch_and_the_Goto_outside_problems().Run);
                Run(new LightExpression.IssueTests.Issue442_TryCatch_and_the_Goto_outside_problems().Run);

                Run(new Issue443_Nested_Calls_with_lambda_parameters().Run);
                Run(new LightExpression.IssueTests.Issue443_Nested_Calls_with_lambda_parameters().Run);

                Run(new Issue449_MemberInit_produces_InvalidProgram().Run);
                Run(new LightExpression.IssueTests.Issue449_MemberInit_produces_InvalidProgram().Run);

                Run(new Issue451_Operator_implicit_explicit_produces_InvalidProgram().Run);
                Run(new LightExpression.IssueTests.Issue451_Operator_implicit_explicit_produces_InvalidProgram().Run);

                Run(new Issue455_TypeAs_should_return_null().Run);
                Run(new LightExpression.IssueTests.Issue455_TypeAs_should_return_null().Run);

                Run(new Issue458_Support_TryFault().Run);
                Run(new LightExpression.IssueTests.Issue458_Support_TryFault().Run);

                Run(new Issue460_ArgumentException_when_converting_from_object_to_type_with_explicit_operator().Run);
                Run(new LightExpression.IssueTests.Issue460_ArgumentException_when_converting_from_object_to_type_with_explicit_operator().Run);

                Run(new Issue461_InvalidProgramException_when_null_checking_type_by_ref().Run);
                Run(new LightExpression.IssueTests.Issue461_InvalidProgramException_when_null_checking_type_by_ref().Run);

                Run(new Issue500_IndexOutOfRangeException_with_value_objects_implicit_conversions().Run);
                Run(new LightExpression.IssueTests.Issue500_IndexOutOfRangeException_with_value_objects_implicit_conversions().Run);

                Run(new Issue553_CompileFast_returns_wrong_values_when_a_member_is_accessed_on_an_interface_converted_to_a_struct().Run);
                Run(new LightExpression.IssueTests.Issue553_CompileFast_returns_wrong_values_when_a_member_is_accessed_on_an_interface_converted_to_a_struct().Run);

                Console.WriteLine($"{Environment.NewLine}//IssueTests are passing in {sw.ElapsedMilliseconds} ms.");
            });

            Task.WaitAll(unitTests, issueTests);
            Console.WriteLine();
            if (failed)
            {
                Console.WriteLine("ERROR: Some tests are FAILED!");
                Environment.ExitCode = 1; // error exit code
                return;
            }

            Console.WriteLine($"//ALL {totalTestsPassed,-4} tests are passing in {sw.ElapsedMilliseconds} ms.");
        }
    }
}
