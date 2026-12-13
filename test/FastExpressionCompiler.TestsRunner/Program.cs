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

            var totalSw = Stopwatch.StartNew();

            var sysUnit = RunBucket(() => new TestRun(TestFlags.RethrowException), RunSystemUnitTests);
            var sysParity = RunBucket(() => new TestRun(TestFlags.RethrowException), RunSystemParityTests);
            var sysIssue = RunBucket(() => new TestRun(TestFlags.RethrowException), RunSystemIssueTests);

            var lightUnit = RunBucket(() => new LightExpression.TestRun(LightExpression.TestFlags.RethrowException), RunLightUnitTests);
            var lightParity = RunBucket(() => new LightExpression.TestRun(LightExpression.TestFlags.RethrowException), RunLightParityTests);
            var lightIssue = RunBucket(() => new LightExpression.TestRun(LightExpression.TestFlags.RethrowException), RunLightIssueTests);

            var flatAll = RunBucket(() => new FlatExpression.TestRun(FlatExpression.TestFlags.RethrowException), RunFlatTests);

            Task.WaitAll(sysUnit, sysParity, sysIssue, lightUnit, lightParity, lightIssue, flatAll);

            var failed =
                sysUnit.Result.Run.FailedTestCount + sysParity.Result.Run.FailedTestCount + sysIssue.Result.Run.FailedTestCount +
                lightUnit.Result.Run.FailedTestCount + lightParity.Result.Run.FailedTestCount + lightIssue.Result.Run.FailedTestCount +
                flatAll.Result.Run.FailedTestCount;

            if (failed > 0)
            {
                Console.WriteLine("ERROR: Some TestX tests are FAILED!");
                Environment.Exit(1);
            }

            var sysTotal = sysUnit.Result.Run.TotalTestCount + sysParity.Result.Run.TotalTestCount + sysIssue.Result.Run.TotalTestCount;
            var lightTotal = lightUnit.Result.Run.TotalTestCount + lightParity.Result.Run.TotalTestCount + lightIssue.Result.Run.TotalTestCount;
            var flatTotal = flatAll.Result.Run.TotalTestCount;

            Console.WriteLine($"//TestX: {sysTotal + lightTotal + flatTotal} tests are passing in {totalSw.ElapsedMilliseconds} ms (parallel by variant x category):");
            Console.WriteLine($"//  System: {sysTotal} (Unit: {sysUnit.Result.Run.TotalTestCount} in {sysUnit.Result.Ms} ms, Parity: {sysParity.Result.Run.TotalTestCount} in {sysParity.Result.Ms} ms, Issue: {sysIssue.Result.Run.TotalTestCount} in {sysIssue.Result.Ms} ms)");
            Console.WriteLine($"//  Light:  {lightTotal} (Unit: {lightUnit.Result.Run.TotalTestCount} in {lightUnit.Result.Ms} ms, Parity: {lightParity.Result.Run.TotalTestCount} in {lightParity.Result.Ms} ms, Issue: {lightIssue.Result.Run.TotalTestCount} in {lightIssue.Result.Ms} ms)");
            Console.WriteLine($"//  Flat:   {flatTotal} (in {flatAll.Result.Ms} ms)");

            csharpValidator.Detach();
            if (!csharpValidator.ReportAndVerify())
                Environment.ExitCode = 1;
        }

        private static Task<(TRun Run, long Ms)> RunBucket<TRun>(Func<TRun> createRun, Action<TRun> execute) =>
            Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                var run = createRun();
                execute(run);
                return (run, sw.ElapsedMilliseconds);
            });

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

        private static void RunSystemUnitTests(TestRun t)
        {
            t.Run(new IntAddCompileTests());
            t.Run(new CallTests());
            t.Run(new ArithmeticOperationsTests());
            t.Run(new UnaryExpressionTests());
            t.Run(new DefaultTests());
            t.Run(new CoalesceTests());
            t.Run(new TypeBinaryExpressionTests());
            t.Run(new EqualityOperatorsTests());
            t.Run(new ConditionalOperatorsTests());
            t.Run(new GotoTests());
            t.Run(new LoopTests());
            t.Run(new AssignTests());
            t.Run(new BinaryExpressionTests());
            t.Run(new BlockTests());
            t.Run(new ClosureConstantTests());
            t.Run(new ConstantAndConversionTests());
            t.Run(new ConvertOperatorsTests());
            t.Run(new ConstructorCallTests());
            t.Run(new HoistedLambdaExprTests());
            t.Run(new ListInitTests());
            t.Run(new ManuallyComposedExprTests());
            t.Run(new NestedLambdaTests());
            t.Run(new PreConstructedClosureTests());
            t.Run(new TryCatchTests());
            t.Run(new ValueTypeTests());
            t.Run(new ToCSharpStringTests());
        }

        private static void RunSystemParityTests(TestRun t)
        {
            t.Run(new InvokeRefArgumentRegressionTests());
            t.Run(new StructInterfaceSettersTests());
            t.Run(new NullableBoxingRegressionTests());
            t.Run(new LocalReturnTargetTests());
            t.Run(new NullableRefAddressTests());
            t.Run(new LiftedRefConversionRegressionTests());
            t.Run(new RuntimeSwitchCaseRegressionTests());
            t.Run(new RefDelegateReceiversTests());
            t.Run(new StaticFieldAddressRegressionTests());
            t.Run(new UnaryParameterAssignmentTests());
            t.Run(new ReferenceUnboxingRegressionTests());
            t.Run(new BoxedCaptureRefTests());
            t.Run(new ReferenceComparisonExceptionTests());
            t.Run(new DelegateExceptionArgumentsTests());
            t.Run(new MultidimensionalGetStorageRegressionTests());
            t.Run(new AbstractConstructorRegressionTests());
            t.Run(new AssignmentNullCheckTests());
            t.Run(new DirectLogicalFactoryRegressionTests());
            t.Run(new IntrinsicConstructorSpillsTests());
            t.Run(new RefCopybackReceiverReviewTests());
            t.Run(new RefCopybackRegressionTests());
            t.Run(new ArrayBoundsExceptionRegressionTests());
            t.Run(new BackwardTypedLabelTests());
            t.Run(new TryResultValueRegressionTests());
            t.Run(new FrameworkFilterRejectionTests());
            t.Run(new ExceptionRegionValidationRegressionTests());
            t.Run(new NonVectorArrayRegressionTests());
            t.Run(new RefConversionStorageTests());
            t.Run(new UnboxStorageRegressionTests());
            t.Run(new AtomicArithmeticSpillTests());
            t.Run(new ArrayInitializerExceptionRegressionTests());
            t.Run(new ReadonlyRefFieldRegressionTests());
            t.Run(new NullableCompoundWritebackTests());
            t.Run(new LiftedUserDefinedLogicalRegressionTests());
            t.Run(new UserDefinedLogicalRegressionTests());
            t.Run(new RuntimeSwitchExceptionRegressionTests());
            t.Run(new NestedBindingSpillsTests());
            t.Run(new RuntimeExpressionInvokeTests());
            t.Run(new IgnoredMemberInitializerTests());
            t.Run(new VoidLabelValueRegressionTests());
            t.Run(new ReferenceInstanceCallRegressionTests());
            t.Run(new NestedBindingNullReceiversTests());
            t.Run(new ReadonlyNestedBindingTests());
            t.Run(new MultiRankArrayReceiverRegressionTests());
            t.Run(new FormalReferenceTemporariesTests());
            t.Run(new ArrayIndexExceptionRegressionTests());
            t.Run(new IndexerExceptionSpillRegressionTests());
            t.Run(new ValuePropertyBindingValidationTests());
            t.Run(new ReadonlyValueReceiverRegressionTests());
            t.Run(new ReturnPatternScopeTests());
            t.Run(new DirectQuotedInvocationTests());
            t.Run(new InlinedRethrowBoundaryRegressionTests());
            t.Run(new BlockVariableBindingRegressionTests());
            t.Run(new ComparisonReductionRegressionTests());
            t.Run(new CompoundAssignmentExceptionRegressionTests());
            t.Run(new NestedCompoundExceptionRegressionTests());
            t.Run(new ArithmeticExceptionOperandsTests());
            t.Run(new IndexerReadExceptionRegressionTests());
            t.Run(new MemberBindingExceptionTests());
            t.Run(new CaptureFreeQuoteRegressionTests());
            t.Run(new QuoteIdentityRegressionTests());
            t.Run(new ArrayBoundConversionRegressionTests());
            t.Run(new EmptyRuntimeVariablesTests());
            t.Run(new CheckedFloatingArithmeticRegressionTests());
            t.Run(new CollectionInitializerExceptionTests());
            t.Run(new NestedLambdaValidationTests());
            t.Run(new OperandValueContextRegressionTests());
            t.Run(new ByrefLambdaInliningTests());
            t.Run(new CompoundIndexExceptionRegressionTests());
            t.Run(new ExcessiveArityRegressionTests());
            t.Run(new NestedStructFieldAddressRegressionTests());
            t.Run(new ReductionProgressRegressionTests());
            t.Run(new ByRefConversionRegressionTests());
            t.Run(new RefAssignmentExceptionTests());
            t.Run(new PropertyGetterReceiverRegressionTests());
            t.Run(new RuntimeTypeConstantRegressionTests());
            t.Run(new MemberConstructorExceptionTests());
            t.Run(new MethodBasedNotRegressionTests());
            t.Run(new CustomReducibleNodeRegressionTests());
            t.Run(new ExtensionReductionIdentityRegressionTests());
            t.Run(new LiftedOperandEvaluationRegressionTests());
            t.Run(new StringReferenceIdentityTests());
            t.Run(new IntegerSwitchDispatchRegressionTests());
            t.Run(new ParityTests());
            t.Run(new CatchEntryStackTests());
        }

        private static void RunSystemIssueTests(TestRun t)
        {
            t.Run(new Issue499_InvalidProgramException_for_Sorting_and_comparison_function());
            t.Run(new Issue561_NonBooleanEqualityOperator());
            t.Run(new Issue498_InvalidProgramException_when_using_loop());
            t.Run(new Issue495_Incomplete_pattern_detection_for_NotSupported_1007_Return_goto_from_TryCatch_with_Assign_generates_invalid_IL());
            t.Run(new Issue480_CLR_detected_an_invalid_program_exception());
            t.Run(new Issue431_Add_structural_equality_comparison_to_LightExpression());
#if NET8_0_OR_GREATER
            t.Run(new Issue487_Fix_ToCSharpString_output_for_boolean_equality_expressions());
            t.Run(new Issue475_Reuse_DynamicMethod_if_possible());
#endif
#if NET8_0_OR_GREATER && !LIGHT_EXPRESSION
            t.Run(new EmitHacksTest());
#endif
            t.Run(new Issue14_String_constant_comparisons_fail());
            t.Run(new Issue19_Nested_CallExpression_causes_AccessViolationException());
            t.Run(new Issue44_Conversion_To_Nullable_Throws_Exception());
            t.Run(new Issue55_CompileFast_crash_with_ref_parameter());
            t.Run(new Issue67_Equality_comparison_with_nullables_throws_at_delegate_invoke());
            t.Run(new Issue71_Cannot_bind_to_the_target_method_because_its_signature());
            t.Run(new Issue72_Try_CompileFast_for_MS_Extensions_ObjectMethodExecutor());
            t.Run(new Issue76_Expression_Convert_causing_signature_or_security_transparency_is_not_compatible_exception());
            t.Run(new Issue78_blocks_with_constant_return());
            t.Run(new Issue83_linq2db());
            t.Run(new Issue88_Constant_from_static_field());
            t.Run(new Issue91_Issue95_Tests());
            t.Run(new Issue100_LightExpression_wrong_return_type());
            t.Run(new Issue101_Not_supported_Assign_Modes());
            t.Run(new Issue102_Label_and_Goto_Expression());
            t.Run(new Issue106_Power_support());
            t.Run(new Issue107_Assign_also_works_for_variables());
            t.Run(new Issue127_Switch_is_supported());
            t.Run(new Issue146_bool_par());
            t.Run(new Issue147_int_try_parse());
            t.Run(new Issue150_New_AttemptToReadProtectedMemory());
            t.Run(new Issue153_MinValueMethodNotSupported());
            t.Run(new Issue156_InvokeAction());
            t.Run(new Issue159_NumericConversions());
            t.Run(new Issue170_Serializer_Person_Ref());
            t.Run(new Issue174_NullReferenceInSetter());
            t.Run(new Issue177_Cannot_compile_to_the_required_delegate_type_with_non_generic_CompileFast());
            t.Run(new Issue179_Add_something_like_LambdaExpression_CompileToMethod());
            t.Run(new Issue181_TryEmitIncDecAssign_InvalidCastException());
            t.Run(new Issue190_Inc_Dec_Assign_Parent_Block_Var());
            t.Run(new Issue196_AutoMapper_tests_are_failing_when_using_FEC());
            t.Run(new Issue197_Operation_could_destabilize_the_runtime());
            t.Run(new Issue204_Operation_could_destabilize_the_runtime__AutoMapper());
            t.Run(new Issue209_AutoMapper_Operation_could_destabilize_the_runtime());
            t.Run(new Issue243_Pass_Parameter_By_Ref_is_supported());
            t.Run(new Nested_lambdas_assigned_to_vars());
            t.Run(new Issue252_Bad_code_gen_for_comparison_of_nullable_type_to_null());
            t.Run(new Issue248_Calling_method_with_in_out_parameters_in_expression_lead_to_NullReferenceException_on_calling_site());
            t.Run(new Issue251_Bad_code_gen_for_byRef_parameters());
#if NET8_0_OR_GREATER
            t.Run(new Issue237_Trying_to_implement_For_Foreach_loop_but_getting_an_InvalidProgramException_thrown());
#endif
            t.Run(new Issue261_Loop_wih_conditions_fails());
            t.Run(new Issue274_Failing_Expressions_in_Linq2DB());
            t.Run(new Issue281_Index_Out_of_Range());
            t.Run(new Issue284_Invalid_Program_after_Coalesce());
            t.Run(new Issue293_Recursive_Methods());
            t.Run(new Issue300_Bad_label_content_in_ILGenerator_in_the_Mapster_benchmark_with_FEC_V3());
            t.Run(new Issue302_Error_compiling_expression_with_array_access());
            t.Run(new Issue305_CompileFast_generates_incorrect_code_with_arrays_and_printing());
            t.Run(new Issue307_Switch_with_fall_through_throws_InvalidProgramException());
            t.Run(new Issue308_Wrong_delegate_type_returned_with_closure());
            t.Run(new Issue309_InvalidProgramException_with_MakeBinary_liftToNull_true());
            t.Run(new Issue310_InvalidProgramException_ignored_nullable());
            t.Run(new Issue314_LiftToNull_ToExpressionString());
            t.Run(new Issue316_in_parameter());
            t.Run(new Issue320_Bad_label_content_in_ILGenerator_when_creating_through_DynamicModule());
            t.Run(new Issue321_Call_with_out_parameter_to_field_type_that_is_not_value_type_fails());
            t.Run(new Issue322_NullableIntArgumentWithDefaultIntValue());
            t.Run(new Issue333_AccessViolationException_and_other_suspicious_behavior_on_invoking_result_of_CompileFast());
            t.Run(new Issue341_Equality_comparison_between_nullable_and_null_inside_Any_produces_incorrect_compiled_expression());
            t.Run(new Issue347_InvalidProgramException_on_compiling_an_expression_that_returns_a_record_which_implements_IList());
            t.Run(new Issue352_xxxAssign_does_not_work_with_MemberAccess());
            t.Run(new Issue353_NullReferenceException_when_calling_CompileFast_results());
            t.Run(new Issue355_Error_with_converting_to_from_signed_unsigned_integers());
            t.Run(new Issue357_Invalid_program_exception());
            t.Run(new Issue366_FEC334_gives_incorrect_results_in_some_linq_operations());
            t.Run(new Issue374_CompileFast_does_not_work_with_HasFlag());
            t.Run(new Issue380_Comparisons_with_nullable_types());
            t.Run(new Issue386_Value_can_not_be_null_in_Nullable_convert());
#if NET8_0_OR_GREATER && !LIGHT_EXPRESSION
            t.Run(new Issue390_405_406_Mapster_tests());
#endif
            t.Run(new Issue400_Fix_the_direct_assignment_of_Try_to_Member());
            t.Run(new Issue404_String_plus_parameter_causes_Exception_in_target_invocation());
            t.Run(new Issue408_Dictionary_mapping_failing_when_the_InvocationExpression_inlining_is_involved());
            t.Run(new Issue414_Incorrect_il_when_passing_by_ref_value());
            t.Run(new Issue418_Wrong_output_when_comparing_NaN_value());
            t.Run(new Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation());
            t.Run(new Issue420_Nullable_DateTime_comparison_differs_from_Expression_Compile());
            t.Run(new Issue421_Date_difference_is_giving_wrong_negative_value());
            t.Run(new Issue422_InvalidProgramException_when_having_TryCatch_Default_in_Catch());
            t.Run(new Issue423_Converting_a_uint_to_a_float_gives_the_wrong_result());
            t.Run(new Issue426_Directly_passing_a_method_result_to_another_method_by_ref_fails_with_InvalidProgramException());
            t.Run(new Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values());
            t.Run(new Issue430_TryCatch_Bad_label_content_in_ILGenerator());
            t.Run(new Issue437_Shared_variables_with_nested_lambdas_returning_incorrect_values());
            t.Run(new Issue439_Support_unused_Field_access_in_Block());
            t.Run(new Issue440_Errors_with_simplified_Switch_cases());
            t.Run(new Issue441_Fails_to_pass_Constant_as_call_parameter_by_reference());
            t.Run(new Issue442_TryCatch_and_the_Goto_outside_problems());
            t.Run(new Issue443_Nested_Calls_with_lambda_parameters());
            t.Run(new Issue449_MemberInit_produces_InvalidProgram());
            t.Run(new Issue451_Operator_implicit_explicit_produces_InvalidProgram());
            t.Run(new Issue455_TypeAs_should_return_null());
            t.Run(new Issue458_Support_TryFault());
            t.Run(new Issue460_ArgumentException_when_converting_from_object_to_type_with_explicit_operator());
            t.Run(new Issue461_InvalidProgramException_when_null_checking_type_by_ref());
            t.Run(new Issue500_IndexOutOfRangeException_with_value_objects_implicit_conversions());
            t.Run(new Issue553_CompileFast_returns_wrong_values_when_a_member_is_accessed_on_an_interface_converted_to_a_struct());
        }

        private static void RunLightUnitTests(LightExpression.TestRun t)
        {
            t.Run(new LightExpression.UnitTests.IntAddCompileTests());
            t.Run(new LightExpression.UnitTests.CallTests());
            t.Run(new LightExpression.UnitTests.ArithmeticOperationsTests());
            t.Run(new LightExpression.UnitTests.UnaryExpressionTests());
            t.Run(new LightExpression.UnitTests.DefaultTests());
            t.Run(new LightExpression.UnitTests.CoalesceTests());
            t.Run(new LightExpression.UnitTests.TypeBinaryExpressionTests());
            t.Run(new LightExpression.UnitTests.EqualityOperatorsTests());
            t.Run(new LightExpression.UnitTests.ConditionalOperatorsTests());
            t.Run(new LightExpression.UnitTests.GotoTests());
            t.Run(new LightExpression.UnitTests.LoopTests());
            t.Run(new LightExpression.UnitTests.AssignTests());
            t.Run(new LightExpression.UnitTests.BinaryExpressionTests());
            t.Run(new LightExpression.UnitTests.BlockTests());
            t.Run(new LightExpression.UnitTests.ClosureConstantTests());
            t.Run(new LightExpression.UnitTests.ConstantAndConversionTests());
            t.Run(new LightExpression.UnitTests.ConvertOperatorsTests());
            t.Run(new LightExpression.UnitTests.ConstructorCallTests());
            t.Run(new LightExpression.UnitTests.HoistedLambdaExprTests());
            t.Run(new LightExpression.UnitTests.ListInitTests());
            t.Run(new LightExpression.UnitTests.ManuallyComposedExprTests());
            t.Run(new LightExpression.UnitTests.NestedLambdaTests());
            t.Run(new LightExpression.UnitTests.PreConstructedClosureTests());
            t.Run(new LightExpression.UnitTests.TryCatchTests());
            t.Run(new LightExpression.UnitTests.ValueTypeTests());
            t.Run(new LightExpression.UnitTests.NestedLambdasSharedToExpressionCodeStringTest());
            t.Run(new LightExpression.UnitTests.LightExpressionTests());
            t.Run(new LightExpression.UnitTests.NamedMemberLookupRegressionTests());
            t.Run(new LightExpression.UnitTests.ToCSharpStringTests());
        }

        private static void RunLightParityTests(LightExpression.TestRun t)
        {
            t.Run(new LightExpression.UnitTests.InvokeRefArgumentRegressionTests());
            t.Run(new LightExpression.UnitTests.StructInterfaceSettersTests());
            t.Run(new LightExpression.UnitTests.NullableBoxingRegressionTests());
            t.Run(new LightExpression.UnitTests.LocalReturnTargetTests());
            t.Run(new LightExpression.UnitTests.NullableRefAddressTests());
            t.Run(new LightExpression.UnitTests.RuntimeSwitchCaseRegressionTests());
            t.Run(new LightExpression.UnitTests.RefDelegateReceiversTests());
            t.Run(new LightExpression.UnitTests.StaticFieldAddressRegressionTests());
            t.Run(new LightExpression.UnitTests.UnaryParameterAssignmentTests());
            t.Run(new LightExpression.UnitTests.ReferenceUnboxingRegressionTests());
            t.Run(new LightExpression.UnitTests.BoxedCaptureRefTests());
            t.Run(new LightExpression.UnitTests.ReferenceComparisonExceptionTests());
            t.Run(new LightExpression.UnitTests.DelegateExceptionArgumentsTests());
            t.Run(new LightExpression.UnitTests.MultidimensionalGetStorageRegressionTests());
            t.Run(new LightExpression.UnitTests.AbstractConstructorRegressionTests());
            t.Run(new LightExpression.UnitTests.AssignmentNullCheckTests());
            t.Run(new LightExpression.UnitTests.DirectLogicalFactoryRegressionTests());
            t.Run(new LightExpression.UnitTests.IntrinsicConstructorSpillsTests());
            t.Run(new LightExpression.UnitTests.RefCopybackReceiverReviewTests());
            t.Run(new LightExpression.UnitTests.RefCopybackRegressionTests());
            t.Run(new LightExpression.UnitTests.ArrayBoundsExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.BackwardTypedLabelTests());
            t.Run(new LightExpression.UnitTests.TryResultValueRegressionTests());
            t.Run(new LightExpression.UnitTests.FrameworkFilterRejectionTests());
            t.Run(new LightExpression.UnitTests.ExceptionRegionValidationRegressionTests());
            t.Run(new LightExpression.UnitTests.NonVectorArrayRegressionTests());
            t.Run(new LightExpression.UnitTests.UnboxStorageRegressionTests());
            t.Run(new LightExpression.UnitTests.AtomicArithmeticSpillTests());
            t.Run(new LightExpression.UnitTests.ArrayInitializerExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.VoidSwitchConversionRegressionTests());
            t.Run(new LightExpression.UnitTests.ReadonlyRefFieldRegressionTests());
            t.Run(new LightExpression.UnitTests.NullableCompoundWritebackTests());
            t.Run(new LightExpression.UnitTests.LiftedUserDefinedLogicalRegressionTests());
            t.Run(new LightExpression.UnitTests.UserDefinedLogicalRegressionTests());
            t.Run(new LightExpression.UnitTests.RuntimeSwitchExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.NestedBindingSpillsTests());
            t.Run(new LightExpression.UnitTests.RuntimeExpressionInvokeTests());
            t.Run(new LightExpression.UnitTests.IgnoredMemberInitializerTests());
            t.Run(new LightExpression.UnitTests.VoidLabelValueRegressionTests());
            t.Run(new LightExpression.UnitTests.ReferenceInstanceCallRegressionTests());
            t.Run(new LightExpression.UnitTests.NestedBindingNullReceiversTests());
            t.Run(new LightExpression.UnitTests.ReadonlyNestedBindingTests());
            t.Run(new LightExpression.UnitTests.MultiRankArrayReceiverRegressionTests());
            t.Run(new LightExpression.UnitTests.FormalReferenceTemporariesTests());
            t.Run(new LightExpression.UnitTests.ArrayIndexExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.IndexerExceptionSpillRegressionTests());
            t.Run(new LightExpression.UnitTests.ValuePropertyBindingValidationTests());
            t.Run(new LightExpression.UnitTests.ReadonlyValueReceiverRegressionTests());
            t.Run(new LightExpression.UnitTests.ReturnPatternScopeTests());
            t.Run(new LightExpression.UnitTests.DirectQuotedInvocationTests());
            t.Run(new LightExpression.UnitTests.InlinedRethrowBoundaryRegressionTests());
            t.Run(new LightExpression.UnitTests.BlockVariableBindingRegressionTests());
            t.Run(new LightExpression.UnitTests.ComparisonReductionRegressionTests());
            t.Run(new LightExpression.UnitTests.CompoundAssignmentExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.NestedCompoundExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.ArithmeticExceptionOperandsTests());
            t.Run(new LightExpression.UnitTests.IndexerReadExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.MemberBindingExceptionTests());
            t.Run(new LightExpression.UnitTests.CaptureFreeQuoteRegressionTests());
            t.Run(new LightExpression.UnitTests.QuoteIdentityRegressionTests());
            t.Run(new LightExpression.UnitTests.ArrayBoundConversionRegressionTests());
            t.Run(new LightExpression.UnitTests.EmptyRuntimeVariablesTests());
            t.Run(new LightExpression.UnitTests.CheckedFloatingArithmeticRegressionTests());
            t.Run(new LightExpression.UnitTests.CollectionInitializerExceptionTests());
            t.Run(new LightExpression.UnitTests.NestedLambdaValidationTests());
            t.Run(new LightExpression.UnitTests.OperandValueContextRegressionTests());
            t.Run(new LightExpression.UnitTests.ByrefLambdaInliningTests());
            t.Run(new LightExpression.UnitTests.CompoundIndexExceptionRegressionTests());
            t.Run(new LightExpression.UnitTests.ExcessiveArityRegressionTests());
#if NET8_0_OR_GREATER
            t.Run(new LightExpression.UnitTests.NestedStructFieldAddressRegressionTests());
#endif
            t.Run(new LightExpression.UnitTests.ByRefConversionRegressionTests());
            t.Run(new LightExpression.UnitTests.RefAssignmentExceptionTests());
            t.Run(new LightExpression.UnitTests.PropertyGetterReceiverRegressionTests());
            t.Run(new LightExpression.UnitTests.RuntimeTypeConstantRegressionTests());
            t.Run(new LightExpression.UnitTests.MemberConstructorExceptionTests());
            t.Run(new LightExpression.UnitTests.MethodBasedNotRegressionTests());
            t.Run(new LightExpression.UnitTests.ExtensionReductionIdentityRegressionTests());
            t.Run(new LightExpression.UnitTests.LiftedOperandEvaluationRegressionTests());
            t.Run(new LightExpression.UnitTests.StringReferenceIdentityTests());
            t.Run(new LightExpression.UnitTests.IntegerSwitchDispatchRegressionTests());
            t.Run(new LightExpression.UnitTests.ParityTests());
            t.Run(new LightExpression.UnitTests.CatchEntryStackTests());
        }

        private static void RunLightIssueTests(LightExpression.TestRun t)
        {
#if NET8_0_OR_GREATER
            t.Run(new LightExpression.IssueTests.Issue490_Regression_in_compiling_lambdas_with_ref_struct_parameters());
#endif
            t.Run(new LightExpression.IssueTests.Issue398_Optimize_Switch_with_OpCodes_Switch());
            t.Run(new LightExpression.IssueTests.Issue431_Add_structural_equality_comparison_to_LightExpression());
            t.Run(new LightExpression.IssueTests.Issue468_Optimize_the_delegate_access_to_the_Closure_object_for_the_modern_NET());
            t.Run(new LightExpression.IssueTests.Issue472_TryInterpret_and_Reduce_primitive_arithmetic_and_logical_expressions_during_the_compilation());
            t.Run(new LightExpression.IssueTests.Issue473_InvalidProgramException_when_using_Expression_Condition_with_converted_decimal_expression());
            t.Run(new LightExpression.IssueTests.Issue476_System_ExecutionEngineException_with_nullables_on_repeated_calls_to_ConcurrentDictionary());
            t.Run(new LightExpression.IssueTests.Issue499_InvalidProgramException_for_Sorting_and_comparison_function());
            t.Run(new LightExpression.IssueTests.Issue561_NonBooleanEqualityOperator());
            t.Run(new LightExpression.IssueTests.Issue14_String_constant_comparisons_fail());
            t.Run(new LightExpression.IssueTests.Issue19_Nested_CallExpression_causes_AccessViolationException());
            t.Run(new LightExpression.IssueTests.Issue44_Conversion_To_Nullable_Throws_Exception());
            t.Run(new LightExpression.IssueTests.Issue55_CompileFast_crash_with_ref_parameter());
            t.Run(new LightExpression.IssueTests.Issue65_Add_LightExpression_Elvis_operator_support());
            t.Run(new LightExpression.IssueTests.Issue71_Cannot_bind_to_the_target_method_because_its_signature());
            t.Run(new LightExpression.IssueTests.Issue76_Expression_Convert_causing_signature_or_security_transparency_is_not_compatible_exception());
            t.Run(new LightExpression.IssueTests.Issue78_blocks_with_constant_return());
            t.Run(new LightExpression.IssueTests.Issue83_linq2db());
            t.Run(new LightExpression.IssueTests.Issue88_Constant_from_static_field());
            t.Run(new LightExpression.IssueTests.Issue91_Issue95_Tests());
            t.Run(new LightExpression.IssueTests.Issue100_LightExpression_wrong_return_type());
            t.Run(new LightExpression.IssueTests.Issue101_Not_supported_Assign_Modes());
            t.Run(new LightExpression.IssueTests.Issue102_Label_and_Goto_Expression());
            t.Run(new LightExpression.IssueTests.Issue106_Power_support());
            t.Run(new LightExpression.IssueTests.Issue107_Assign_also_works_for_variables());
            t.Run(new LightExpression.IssueTests.Issue127_Switch_is_supported());
            t.Run(new LightExpression.IssueTests.Issue146_bool_par());
            t.Run(new LightExpression.IssueTests.Issue147_int_try_parse());
            t.Run(new LightExpression.IssueTests.Issue150_New_AttemptToReadProtectedMemory());
            t.Run(new LightExpression.IssueTests.Issue153_MinValueMethodNotSupported());
            t.Run(new LightExpression.IssueTests.Issue156_InvokeAction());
            t.Run(new LightExpression.IssueTests.Issue159_NumericConversions());
            t.Run(new LightExpression.IssueTests.Issue170_Serializer_Person_Ref());
            t.Run(new LightExpression.IssueTests.Issue174_NullReferenceInSetter());
            t.Run(new LightExpression.IssueTests.Issue177_Cannot_compile_to_the_required_delegate_type_with_non_generic_CompileFast());
            t.Run(new LightExpression.IssueTests.Issue179_Add_something_like_LambdaExpression_CompileToMethod());
            t.Run(new LightExpression.IssueTests.Issue181_TryEmitIncDecAssign_InvalidCastException());
            t.Run(new LightExpression.IssueTests.Issue190_Inc_Dec_Assign_Parent_Block_Var());
            t.Run(new LightExpression.IssueTests.Issue196_AutoMapper_tests_are_failing_when_using_FEC());
            t.Run(new LightExpression.IssueTests.Issue197_Operation_could_destabilize_the_runtime());
            t.Run(new LightExpression.IssueTests.Issue204_Operation_could_destabilize_the_runtime__AutoMapper());
            t.Run(new LightExpression.IssueTests.Issue209_AutoMapper_Operation_could_destabilize_the_runtime());
            t.Run(new LightExpression.IssueTests.Issue243_Pass_Parameter_By_Ref_is_supported());
            t.Run(new LightExpression.IssueTests.Nested_lambdas_assigned_to_vars());
            t.Run(new LightExpression.IssueTests.Issue231_ExpressionNew_does_not_work_with_struct());
            t.Run(new LightExpression.IssueTests.Issue252_Bad_code_gen_for_comparison_of_nullable_type_to_null());
            t.Run(new LightExpression.IssueTests.Issue248_Calling_method_with_in_out_parameters_in_expression_lead_to_NullReferenceException_on_calling_site());
            t.Run(new LightExpression.IssueTests.Issue251_Bad_code_gen_for_byRef_parameters());
#if NET8_0_OR_GREATER
            t.Run(new LightExpression.IssueTests.Issue237_Trying_to_implement_For_Foreach_loop_but_getting_an_InvalidProgramException_thrown());
#endif
            t.Run(new LightExpression.IssueTests.Issue261_Loop_wih_conditions_fails());
            t.Run(new LightExpression.IssueTests.Issue274_Failing_Expressions_in_Linq2DB());
            t.Run(new LightExpression.IssueTests.Issue281_Index_Out_of_Range());
            t.Run(new LightExpression.IssueTests.Issue284_Invalid_Program_after_Coalesce());
            t.Run(new LightExpression.IssueTests.Issue293_Recursive_Methods());
            t.Run(new LightExpression.IssueTests.Issue300_Bad_label_content_in_ILGenerator_in_the_Mapster_benchmark_with_FEC_V3());
            t.Run(new LightExpression.IssueTests.Issue302_Error_compiling_expression_with_array_access());
            t.Run(new LightExpression.IssueTests.Issue305_CompileFast_generates_incorrect_code_with_arrays_and_printing());
            t.Run(new LightExpression.IssueTests.Issue307_Switch_with_fall_through_throws_InvalidProgramException());
            t.Run(new LightExpression.IssueTests.Issue308_Wrong_delegate_type_returned_with_closure());
            t.Run(new LightExpression.IssueTests.Issue309_InvalidProgramException_with_MakeBinary_liftToNull_true());
            t.Run(new LightExpression.IssueTests.Issue310_InvalidProgramException_ignored_nullable());
            t.Run(new LightExpression.IssueTests.Issue314_LiftToNull_ToExpressionString());
            t.Run(new LightExpression.IssueTests.Issue316_in_parameter());
            t.Run(new LightExpression.IssueTests.Issue320_Bad_label_content_in_ILGenerator_when_creating_through_DynamicModule());
            t.Run(new LightExpression.IssueTests.Issue321_Call_with_out_parameter_to_field_type_that_is_not_value_type_fails());
            t.Run(new LightExpression.IssueTests.Issue322_NullableIntArgumentWithDefaultIntValue());
            t.Run(new LightExpression.IssueTests.Issue333_AccessViolationException_and_other_suspicious_behavior_on_invoking_result_of_CompileFast());
            t.Run(new LightExpression.IssueTests.Issue341_Equality_comparison_between_nullable_and_null_inside_Any_produces_incorrect_compiled_expression());
            t.Run(new LightExpression.IssueTests.Issue346_Is_it_possible_to_implement_ref_local_variables());
            t.Run(new LightExpression.IssueTests.Issue347_InvalidProgramException_on_compiling_an_expression_that_returns_a_record_which_implements_IList());
            t.Run(new LightExpression.IssueTests.Issue352_xxxAssign_does_not_work_with_MemberAccess());
            t.Run(new LightExpression.IssueTests.Issue353_NullReferenceException_when_calling_CompileFast_results());
            t.Run(new LightExpression.IssueTests.Issue355_Error_with_converting_to_from_signed_unsigned_integers());
            t.Run(new LightExpression.IssueTests.Issue363_ActionFunc16Generics());
            t.Run(new LightExpression.IssueTests.Issue365_Working_with_ref_return_values());
            t.Run(new LightExpression.IssueTests.Issue374_CompileFast_does_not_work_with_HasFlag());
            t.Run(new LightExpression.IssueTests.Issue380_Comparisons_with_nullable_types());
            t.Run(new LightExpression.IssueTests.Issue386_Value_can_not_be_null_in_Nullable_convert());
            t.Run(new LightExpression.IssueTests.Issue400_Fix_the_direct_assignment_of_Try_to_Member());
            t.Run(new LightExpression.IssueTests.Issue404_String_plus_parameter_causes_Exception_in_target_invocation());
            t.Run(new LightExpression.IssueTests.Issue408_Dictionary_mapping_failing_when_the_InvocationExpression_inlining_is_involved());
            t.Run(new LightExpression.IssueTests.Issue414_Incorrect_il_when_passing_by_ref_value());
            t.Run(new LightExpression.IssueTests.Issue418_Wrong_output_when_comparing_NaN_value());
            t.Run(new LightExpression.IssueTests.Issue419_The_JIT_compiler_encountered_invalid_IL_code_or_an_internal_limitation());
            t.Run(new LightExpression.IssueTests.Issue420_Nullable_DateTime_comparison_differs_from_Expression_Compile());
            t.Run(new LightExpression.IssueTests.Issue422_InvalidProgramException_when_having_TryCatch_Default_in_Catch());
            t.Run(new LightExpression.IssueTests.Issue423_Converting_a_uint_to_a_float_gives_the_wrong_result());
            t.Run(new LightExpression.IssueTests.Issue426_Directly_passing_a_method_result_to_another_method_by_ref_fails_with_InvalidProgramException());
            t.Run(new LightExpression.IssueTests.Issue428_Expression_Switch_without_a_default_case_incorrectly_calls_first_case_for_unmatched_values());
            t.Run(new LightExpression.IssueTests.Issue430_TryCatch_Bad_label_content_in_ILGenerator());
            t.Run(new LightExpression.IssueTests.Issue437_Shared_variables_with_nested_lambdas_returning_incorrect_values());
            t.Run(new LightExpression.IssueTests.Issue439_Support_unused_Field_access_in_Block());
            t.Run(new LightExpression.IssueTests.Issue440_Errors_with_simplified_Switch_cases());
            t.Run(new LightExpression.IssueTests.Issue441_Fails_to_pass_Constant_as_call_parameter_by_reference());
            t.Run(new LightExpression.IssueTests.Issue442_TryCatch_and_the_Goto_outside_problems());
            t.Run(new LightExpression.IssueTests.Issue443_Nested_Calls_with_lambda_parameters());
            t.Run(new LightExpression.IssueTests.Issue449_MemberInit_produces_InvalidProgram());
            t.Run(new LightExpression.IssueTests.Issue451_Operator_implicit_explicit_produces_InvalidProgram());
            t.Run(new LightExpression.IssueTests.Issue455_TypeAs_should_return_null());
            t.Run(new LightExpression.IssueTests.Issue458_Support_TryFault());
            t.Run(new LightExpression.IssueTests.Issue460_ArgumentException_when_converting_from_object_to_type_with_explicit_operator());
            t.Run(new LightExpression.IssueTests.Issue461_InvalidProgramException_when_null_checking_type_by_ref());
            t.Run(new LightExpression.IssueTests.Issue500_IndexOutOfRangeException_with_value_objects_implicit_conversions());
            t.Run(new LightExpression.IssueTests.Issue553_CompileFast_returns_wrong_values_when_a_member_is_accessed_on_an_interface_converted_to_a_struct());
        }

        private static void RunFlatTests(FlatExpression.TestRun t)
        {
            t.Run(new FlatExpression.UnitTests.IntAddCompileTests());
            t.Run(new FlatExpression.UnitTests.CallTests());
            t.Run(new FlatExpression.UnitTests.ArithmeticOperationsTests());
            t.Run(new FlatExpression.UnitTests.UnaryExpressionTests());
            t.Run(new FlatExpression.UnitTests.DefaultTests());
            t.Run(new FlatExpression.UnitTests.CoalesceTests());
            t.Run(new FlatExpression.UnitTests.TypeBinaryExpressionTests());
            t.Run(new FlatExpression.UnitTests.EqualityOperatorsTests());
            t.Run(new FlatExpression.UnitTests.ConditionalOperatorsTests());
            t.Run(new FlatExpression.UnitTests.GotoTests());
            t.Run(new FlatExpression.UnitTests.LoopTests());
            t.Run(new FlatExpression.UnitTests.ArithmeticExceptionOperandsTests());
            t.Run(new FlatExpression.UnitTests.ArrayBoundsExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.ArrayIndexExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.ArrayInitializerExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.AssignmentNullCheckTests());
            t.Run(new FlatExpression.UnitTests.BlockVariableBindingRegressionTests());
            t.Run(new FlatExpression.UnitTests.BoxedCaptureRefTests());
            t.Run(new FlatExpression.UnitTests.CatchEntryStackTests());
            t.Run(new FlatExpression.UnitTests.CheckedFloatingArithmeticRegressionTests());
            t.Run(new FlatExpression.UnitTests.CompoundAssignmentExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.CompoundIndexExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.DelegateExceptionArgumentsTests());
            t.Run(new FlatExpression.UnitTests.ExceptionRegionValidationRegressionTests());
            t.Run(new FlatExpression.UnitTests.ExcessiveArityRegressionTests());
            t.Run(new FlatExpression.UnitTests.FrameworkFilterRejectionTests());
            t.Run(new FlatExpression.UnitTests.IndexerExceptionSpillRegressionTests());
            t.Run(new FlatExpression.UnitTests.IndexerReadExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.InlinedRethrowBoundaryRegressionTests());
            t.Run(new FlatExpression.UnitTests.IntegerSwitchDispatchRegressionTests());
            t.Run(new FlatExpression.UnitTests.LiftedOperandEvaluationRegressionTests());
            t.Run(new FlatExpression.UnitTests.LocalReturnTargetTests());
            t.Run(new FlatExpression.UnitTests.MethodBasedNotRegressionTests());
            t.Run(new FlatExpression.UnitTests.MultidimensionalGetStorageRegressionTests());
            t.Run(new FlatExpression.UnitTests.MultiRankArrayReceiverRegressionTests());
            t.Run(new FlatExpression.UnitTests.NestedCompoundExceptionRegressionTests());
#if NET8_0_OR_GREATER
            t.Run(new FlatExpression.UnitTests.NestedStructFieldAddressRegressionTests());
#endif
            t.Run(new FlatExpression.UnitTests.NonVectorArrayRegressionTests());
            t.Run(new FlatExpression.UnitTests.NullableCompoundWritebackTests());
            t.Run(new FlatExpression.UnitTests.OperandValueContextRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReadonlyRefFieldRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReadonlyValueReceiverRegressionTests());
            t.Run(new FlatExpression.UnitTests.RefAssignmentExceptionTests());
            t.Run(new FlatExpression.UnitTests.RefCopybackReceiverReviewTests());
            t.Run(new FlatExpression.UnitTests.RefCopybackRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReferenceInstanceCallRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReturnPatternScopeTests());
            t.Run(new FlatExpression.UnitTests.RuntimeExpressionInvokeTests());
            t.Run(new FlatExpression.UnitTests.RuntimeSwitchCaseRegressionTests());
            t.Run(new FlatExpression.UnitTests.RuntimeSwitchExceptionRegressionTests());
            t.Run(new FlatExpression.UnitTests.StaticFieldAddressRegressionTests());
            t.Run(new FlatExpression.UnitTests.TryResultValueRegressionTests());
            t.Run(new FlatExpression.UnitTests.UnaryParameterAssignmentTests());
            t.Run(new FlatExpression.UnitTests.UnboxStorageRegressionTests());
            t.Run(new FlatExpression.UnitTests.UserDefinedLogicalRegressionTests());
            t.Run(new FlatExpression.UnitTests.VoidLabelValueRegressionTests());
            t.Run(new FlatExpression.UnitTests.FlatParityTests());
            t.Run(new FlatExpression.UnitTests.CaptureFreeQuoteRegressionTests());
            t.Run(new FlatExpression.UnitTests.QuoteIdentityRegressionTests());
            t.Run(new FlatExpression.UnitTests.DirectQuotedInvocationTests());
            t.Run(new FlatExpression.UnitTests.EmptyRuntimeVariablesTests());
            t.Run(new FlatExpression.UnitTests.ComparisonReductionRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReferenceComparisonExceptionTests());
            t.Run(new FlatExpression.UnitTests.StringReferenceIdentityTests());
            t.Run(new FlatExpression.UnitTests.NestedLambdaValidationTests());
            t.Run(new FlatExpression.UnitTests.AtomicArithmeticSpillTests());
            t.Run(new FlatExpression.UnitTests.BackwardTypedLabelTests());
            t.Run(new FlatExpression.UnitTests.FormalReferenceTemporariesTests());
            t.Run(new FlatExpression.UnitTests.LiftedUserDefinedLogicalRegressionTests());
            t.Run(new FlatExpression.UnitTests.ConstantAndConversionTests());
            t.Run(new FlatExpression.UnitTests.HoistedLambdaExprTests());
            t.Run(new FlatExpression.UnitTests.ByRefConversionRegressionTests());
            t.Run(new FlatExpression.UnitTests.StructInterfaceSettersTests());
            t.Run(new FlatExpression.UnitTests.ByrefLambdaInliningTests());
            t.Run(new FlatExpression.UnitTests.RefDelegateReceiversTests());
            t.Run(new FlatExpression.UnitTests.RuntimeTypeConstantRegressionTests());
            t.Run(new FlatExpression.UnitTests.ReadonlyNestedBindingTests());
        }
    }
}