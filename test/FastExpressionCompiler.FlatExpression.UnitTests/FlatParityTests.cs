using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using SysExpr = System.Linq.Expressions.Expression;

namespace FastExpressionCompiler.FlatExpression.UnitTests;

public struct FlatParityTests : ITestX
{
    public void Run(TestRun t)
    {
        Switch_overloads_and_constant_branch_elimination(t);
        ReferenceEqual_and_ReferenceNotEqual_on_strings_and_CSharp_printing(t);
        DebugInfo_compact_and_ClearDebugInfo_roundtrip(t);
        Nested_lambda_deduplication_and_debug_info(t);
        Interpreter_bool_shortcut_arithmetic_folding_and_conditional_reduction(t);
        CompileFastToIL_and_closure_entry_points(t);
        Factory_and_tooling_parity(t);
    }

    public static int StaticField = 41;
    public static int StaticProp => 42;
    public sealed class Box { public int Value { get; set; } = 7; public int Add(int x) => Value + x; public static T Echo<T>(T x) => x; }

    public void Switch_overloads_and_constant_branch_elimination(TestContext t)
    {
        // Switch(switchValue, cases) without default must have void type (not switchValue.Type)
        var tree = new ExprTree();
        var x = tree.Parameter(typeof(int), "x");
        var hit = tree.Variable(typeof(int), "hit");
        var sw = tree.Switch(x, tree.SwitchCase(tree.Assign(hit, tree.ConstantInt(99)), tree.ConstantInt(2)));
        t.AreEqual(typeof(void), tree.Nodes[sw].Type);
        var body = tree.Block(new[] { hit }, sw, hit);
        tree.RootIdx = tree.Lambda<Func<int, int>>(body, x).Idx;
        var fn = tree.CompileFast<Func<int, int>>(true);
        if (t.IsNotNull(fn))
        {
            t.AreEqual(99, fn(2));
            t.AreEqual(0, fn(5));
        }

        // Switch(switchValue, defaultBody, cases) + compile-time int branch elimination
        var intSw = new ExprTree();
        var deadObj = new object();
        var swInt = intSw.Switch(
            intSw.Add(intSw.ConstantInt(1), intSw.ConstantInt(1)),
            intSw.ConstantInt(-1),
            intSw.SwitchCase(intSw.Block(intSw.Constant(deadObj), intSw.ConstantInt(10)), intSw.ConstantInt(1)),
            intSw.SwitchCase(intSw.ConstantInt(20), intSw.ConstantInt(2)));
        intSw.RootIdx = intSw.Lambda<Func<int>>(swInt).Idx;
        var intFn = intSw.CompileFast<Func<int>>(true);
        if (t.IsNotNull(intFn))
            t.AreEqual(20, intFn());

        // Compile-time string switch branch elimination
        var strSw = new ExprTree();
        var swStr = strSw.Switch(
            strSw.Constant("b"),
            strSw.ConstantInt(0),
            strSw.SwitchCase(strSw.ConstantInt(1), strSw.Constant("a")),
            strSw.SwitchCase(strSw.ConstantInt(2), strSw.Constant("b")));
        strSw.RootIdx = strSw.Lambda<Func<int>>(swStr).Idx;
        var strFn = strSw.CompileFast<Func<int>>(true);
        if (t.IsNotNull(strFn))
            t.AreEqual(2, strFn());
    }

    public void ReferenceEqual_and_ReferenceNotEqual_on_strings_and_CSharp_printing(TestContext t)
    {
        var s1 = new string("hello".ToCharArray());
        var s2 = new string("hello".ToCharArray());

        var eqTree = new ExprTree();
        var p1 = eqTree.Parameter(typeof(string), "a");
        var p2 = eqTree.Parameter(typeof(string), "b");
        eqTree.RootIdx = eqTree.Lambda<Func<string, string, bool>>(eqTree.ReferenceEqual(p1, p2), p1, p2).Idx;
        var csEq = eqTree.ToCSharpString();
        t.IsTrue(csEq.Contains("object.ReferenceEquals("));
        var eqFn = eqTree.CompileFast<Func<string, string, bool>>(true);
        if (t.IsNotNull(eqFn))
        {
            t.IsTrue(eqFn(s1, s1));
            t.IsFalse(eqFn(s1, s2));
        }

        var neqTree = new ExprTree();
        var q1 = neqTree.Parameter(typeof(string), "a");
        var q2 = neqTree.Parameter(typeof(string), "b");
        neqTree.RootIdx = neqTree.Lambda<Func<string, string, bool>>(neqTree.ReferenceNotEqual(q1, q2), q1, q2).Idx;
        var csNeq = neqTree.ToCSharpString();
        t.IsTrue(csNeq.Contains("!object.ReferenceEquals("));
        var neqFn = neqTree.CompileFast<Func<string, string, bool>>(true);
        if (t.IsNotNull(neqFn))
        {
            t.IsFalse(neqFn(s1, s1));
            t.IsTrue(neqFn(s1, s2));
        }
    }

    public void DebugInfo_compact_and_ClearDebugInfo_roundtrip(TestContext t)
    {
        var doc = SysExpr.SymbolDocument("test.cs");
        var sys = SysExpr.Lambda<Func<int>>(
            SysExpr.Block(
                SysExpr.DebugInfo(doc, 1, 2, 3, 4),
                SysExpr.ClearDebugInfo(doc),
                SysExpr.Constant(42)));

        var tree = new ExprTree();
        tree.FromSysExpr(sys);
        var roundtripped = (LambdaExpression)tree.ToExpression();
        var block = (BlockExpression)roundtripped.Body;
        var d0 = (DebugInfoExpression)block.Expressions[0];
        var d1 = (DebugInfoExpression)block.Expressions[1];
        t.AreEqual(1, d0.StartLine);
        t.AreEqual(4, d0.EndColumn);
        t.IsTrue(d1.IsClear);
        t.AreEqual(0xfeefee, d1.StartLine);

        var fn = tree.CompileFast<Func<int>>(true);
        if (t.IsNotNull(fn))
            t.AreEqual(42, fn());
    }

    public void Nested_lambda_deduplication_and_debug_info(TestContext t)
    {
        var tree = new ExprTree();
        var inner = tree.Lambda<Func<int>>(tree.ConstantInt(7)).Idx;
        tree.RootIdx = tree.Lambda<Func<Func<int>[]>>(tree.NewArrayInit(typeof(Func<int>), inner, inner)).Idx;
        var fn = tree.CompileFast<Func<Func<int>[]>>(true, CompilerFlags.EnableDelegateDebugInfo);
        if (!t.IsNotNull(fn))
            return;
        var arr = fn();
        t.AreEqual(2, arr.Length);
        t.AreEqual(7, arr[0]());
        t.IsTrue(ReferenceEquals(arr[0], arr[1]));

        var dbg = fn.TryGetDebugInfo();
        t.IsNotNull(dbg);
        t.IsNotNull(dbg.Expression);
        var nestedDbg = arr[0].TryGetDebugInfo();
        t.IsNotNull(nestedDbg);
        t.IsNotNull(nestedDbg.Expression);
    }

    public void Interpreter_bool_shortcut_arithmetic_folding_and_conditional_reduction(TestContext t)
    {
        var trueTree = new ExprTree();
        trueTree.RootIdx = trueTree.Lambda<Func<bool>>(trueTree.Equal(trueTree.Add(trueTree.ConstantInt(2), trueTree.ConstantInt(3)), trueTree.ConstantInt(5))).Idx;
        var trueFn = trueTree.CompileFast<Func<bool>>(true);
        t.IsTrue(ReferenceEquals(ExpressionCompiler.Interpreter.TrueFunc, trueFn));

        var falseTree = new ExprTree();
        falseTree.RootIdx = falseTree.Lambda<Func<bool>>(falseTree.GreaterThan(falseTree.ConstantInt(1), falseTree.ConstantInt(2))).Idx;
        var falseFn = falseTree.CompileFast<Func<bool>>(true);
        t.IsTrue(ReferenceEquals(ExpressionCompiler.Interpreter.FalseFunc, falseFn));

        // Dead conditional branch must not be collected into closure
        var condTree = new ExprTree();
        var deadParam = condTree.Parameter(typeof(int), "unbound");
        var cond = condTree.Condition(condTree.Constant(true), condTree.Add(condTree.ConstantInt(10), condTree.ConstantInt(32)), deadParam);
        condTree.RootIdx = condTree.Lambda<Func<int>>(cond).Idx;
        var condFn = condTree.CompileFast<Func<int>>(true);
        if (t.IsNotNull(condFn))
            t.AreEqual(42, condFn());
    }

    public void CompileFastToIL_and_closure_entry_points(TestContext t)
    {
        var ilTree = new ExprTree();
        var a = ilTree.Parameter(typeof(int), "a");
        var b = ilTree.Parameter(typeof(int), "b");
        ilTree.RootIdx = ilTree.Lambda<Func<int, int, int>>(ilTree.Add(a, b), a, b).Idx;

        var dm = new DynamicMethod("FlatToIL", typeof(int), new[] { typeof(int), typeof(int) }, typeof(FlatParityTests), true);
        t.IsTrue(ilTree.CompileFastToIL(dm.GetILGenerator()));
        var dmFn = (Func<int, int, int>)dm.CreateDelegate(typeof(Func<int, int, int>));
        t.AreEqual(15, dmFn(7, 8));

        var noClosure = ilTree.TryCompileWithoutClosure<Func<int, int, int>>();
        if (t.IsNotNull(noClosure))
            t.AreEqual(15, noClosure(7, 8));

        var tryFn = ilTree.TryCompile<Func<int, int, int>>();
        if (t.IsNotNull(tryFn))
            t.AreEqual(15, tryFn(7, 8));

        var box = new Box { Value = 19 };
        var clTree = new ExprTree();
        var cIdx = clTree.Constant(box);
        clTree.RootIdx = clTree.Lambda<Func<int>>(clTree.Property(cIdx, nameof(Box.Value))).Idx;
        var preObj = clTree.TryCompileWithPreCreatedClosure<Func<int>>(new object[] { box });
        if (t.IsNotNull(preObj))
            t.AreEqual(19, preObj());
        var preIdx = clTree.TryCompileWithPreCreatedClosure<Func<int>>(cIdx);
        if (t.IsNotNull(preIdx))
            t.AreEqual(19, preIdx());
    }

    public void Factory_and_tooling_parity(TestContext t)
    {
        var tree = new ExprTree();
        var boxParam = tree.Parameter(typeof(Box), "b");
        var getter = typeof(Box).GetProperty(nameof(Box.Value)).GetMethod;
        var sum = tree.Add(
            tree.Add(tree.Field(typeof(FlatParityTests), nameof(StaticField)), tree.Property(typeof(FlatParityTests), nameof(StaticProp))),
            tree.Add(
                tree.Property(boxParam, getter),
                tree.Call(typeof(Box), nameof(Box.Echo), new[] { typeof(int) }, tree.Call(boxParam, nameof(Box.Add), null, tree.ConstantInt(3)))));
        var full = tree.Block(tree.Empty(), tree.Block(), sum);
        tree.RootIdx = tree.Lambda<Func<Box, int>>(full, boxParam).Idx;

        var exprStr = tree.ToExpressionString();
        t.IsTrue(exprStr.Contains("Lambda"));

        var fn = tree.CompileFast<Func<Box, int>>(true);
        if (t.IsNotNull(fn))
            t.AreEqual(41 + 42 + 7 + (7 + 3), fn(new Box()));

        // ConstantNull<T>(), Quote(), RuntimeVariables()
        var misc = new ExprTree();
        var nullRef = misc.ConstantNull<string>();
        misc.RootIdx = misc.Lambda<Func<string>>(nullRef).Idx;
        var nullFn = misc.CompileFast<Func<string>>(true);
        if (t.IsNotNull(nullFn))
            t.IsNull(nullFn());

        var rv = new ExprTree();
        rv.RootIdx = rv.Lambda<Func<IRuntimeVariables>>(rv.RuntimeVariables()).Idx;
        var rvFn = rv.CompileFast<Func<IRuntimeVariables>>(true);
        if (t.IsNotNull(rvFn))
            t.AreEqual(0, rvFn().Count);
    }
}
