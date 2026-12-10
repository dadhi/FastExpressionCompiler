#if FLAT_EXPRESSION
using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using FastExpressionCompiler.FlatExpression;

namespace FastExpressionCompiler.FlatExpression;

/// <summary>Static expression factory facade backed by <see cref="TestTools.TestTree"/> so tests compile identically across System, Light, and Flat.</summary>
public static class Expr
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Reset() => TestTools.TestTree = default;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Parameter(Type type, string name = null) => TestTools.TestTree.Parameter(type, name);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ParameterOf<T>(string name = null) => TestTools.TestTree.ParameterOf<T>(name);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Variable(Type type, string name = null) => TestTools.TestTree.Variable(type, name);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Default(Type type) => TestTools.TestTree.Default(type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Empty() => TestTools.TestTree.Default(typeof(void));
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Constant(object value) => TestTools.TestTree.Constant(value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Constant(object value, Type type) => TestTools.TestTree.Constant(value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ConstantInt(int value) => TestTools.TestTree.ConstantInt(value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ConstantNull(Type type = null) => TestTools.TestTree.ConstantNull(type);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LambdaIdx<TDelegate> Lambda<TDelegate>(ushort body, params ushort[] pars) where TDelegate : Delegate =>
        TestTools.TestTree.Lambda<TDelegate>(body, pars);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LambdaNodeIdx Lambda(Type delegateType, ushort body, params ushort[] pars) =>
        new(TestTools.TestTree.Lambda(delegateType, body, pars));
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LambdaNodeIdx Lambda(ushort body, params ushort[] pars) =>
        new(TestTools.TestTree.Lambda(body, pars));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort New(Type type) => TestTools.TestTree.New(type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort New(ConstructorInfo ctor) => TestTools.TestTree.New(ctor);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort New(ConstructorInfo ctor, params ushort[] args) => TestTools.TestTree.New(ctor, args);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort NewArrayInit(Type elemType, params ushort[] exprs) => TestTools.TestTree.NewArrayInit(elemType, exprs);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort NewArrayBounds(Type elemType, params ushort[] bounds) => TestTools.TestTree.NewArrayBounds(elemType, bounds);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MemberInit(ushort newExpr, params ushort[] bindings) => TestTools.TestTree.MemberInit(newExpr, bindings);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ListInit(ushort newExpr, params ushort[] inits) => TestTools.TestTree.ListInit(newExpr, inits);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Bind(MemberInfo member, ushort expr) => TestTools.TestTree.Bind(member, expr);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MemberBind(MemberInfo member, params ushort[] bindings) => TestTools.TestTree.MemberBind(member, bindings);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ListBind(MemberInfo member, params ushort[] inits) => TestTools.TestTree.ListBind(member, inits);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ElementInit(MethodInfo addMethod, params ushort[] args) => TestTools.TestTree.ElementInit(addMethod, args);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Call(MethodInfo method, params ushort[] args) => TestTools.TestTree.Call(method, args);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Call(ushort instance, MethodInfo method, params ushort[] args) => TestTools.TestTree.Call(instance, method, args);
    public static ushort Call(Type type, string methodName, Type[] typeArguments, params ushort[] args) =>
        TestTools.TestTree.Call(FindMethod(type, methodName, typeArguments, args, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy), args);
    public static ushort Call(ushort instance, string methodName, Type[] typeArguments, params ushort[] args) =>
        TestTools.TestTree.Call(instance, FindMethod(TestTools.TestTree.Nodes.GetSurePresentRef(instance).Type, methodName, typeArguments, args, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), args);
    private static MethodInfo FindMethod(Type type, string name, Type[] typeArgs, ushort[] args, BindingFlags flags)
    {
        var argTypes = new Type[args.Length];
        for (var i = 0; i < args.Length; ++i)
            argTypes[i] = TestTools.TestTree.Nodes.GetSurePresentRef(args[i]).Type;
        foreach (var m in type.GetMethods(flags))
        {
            if (m.Name != name) continue;
            var candidate = m;
            if (typeArgs != null && typeArgs.Length != 0)
            {
                if (!m.IsGenericMethodDefinition || m.GetGenericArguments().Length != typeArgs.Length) continue;
                candidate = m.MakeGenericMethod(typeArgs);
            }
            else if (m.IsGenericMethodDefinition) continue;
            var ps = candidate.GetParameters();
            if (ps.Length != argTypes.Length) continue;
            var ok = true;
            for (var i = 0; i < ps.Length; ++i)
                if (!ps[i].ParameterType.IsAssignableFrom(argTypes[i])) { ok = false; break; }
            if (ok) return candidate;
        }
        throw new InvalidOperationException($"Cannot find method {type}.{name}({string.Join(", ", (object[])argTypes)})");
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Invoke(ushort expr, params ushort[] args) => TestTools.TestTree.Invoke(expr, args);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeMemberAccess(MemberInfo member) => TestTools.TestTree.MakeMemberAccess(member);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeMemberAccess(ushort instance, MemberInfo member) => TestTools.TestTree.MakeMemberAccess(instance, member);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Field(FieldInfo field) => TestTools.TestTree.Field(field);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Field(ushort instance, FieldInfo field) => TestTools.TestTree.Field(instance, field);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Field(ushort instance, string fieldName) => TestTools.TestTree.Field(instance, fieldName);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Property(PropertyInfo prop) => TestTools.TestTree.Property(prop);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Property(ushort instance, PropertyInfo prop) => TestTools.TestTree.Property(instance, prop);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Property(ushort instance, string propertyName) => TestTools.TestTree.Property(instance, propertyName);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Property(ushort instance, PropertyInfo prop, params ushort[] args) => TestTools.TestTree.Property(instance, prop, args);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PropertyOrField(ushort instance, string name) => TestTools.TestTree.PropertyOrField(instance, name);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeIndex(ushort instance, PropertyInfo indexer, params ushort[] args) => TestTools.TestTree.MakeIndex(instance, indexer, args);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ArrayIndex(ushort array, ushort idx) => TestTools.TestTree.ArrayIndex(array, idx);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ArrayAccess(ushort array, params ushort[] idxs) => TestTools.TestTree.ArrayAccess(array, idxs);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ArrayLength(ushort array) => TestTools.TestTree.ArrayLength(array);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeBinary(ExpressionType nt, ushort left, ushort right, bool isLiftedToNull = false, MethodInfo method = null, ushort conversion = 0, Type type = null) =>
        TestTools.TestTree.MakeBinary(nt, left, right, isLiftedToNull, method, conversion, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeUnary(ExpressionType nt, ushort operand, Type type = null, MethodInfo method = null) =>
        TestTools.TestTree.MakeUnary(nt, operand, type, method);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Assign(ushort left, ushort right) => TestTools.TestTree.Assign(left, right);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Add(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Add(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort AddChecked(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.AddChecked(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Subtract(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Subtract(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort SubtractChecked(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.SubtractChecked(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Multiply(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Multiply(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MultiplyChecked(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.MultiplyChecked(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Divide(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Divide(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Modulo(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Modulo(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Power(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Power(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort And(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.And(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Or(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Or(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ExclusiveOr(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.ExclusiveOr(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort LeftShift(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.LeftShift(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort RightShift(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.RightShift(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort AndAlso(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.AndAlso(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort OrElse(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.OrElse(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Coalesce(ushort left, ushort right, ushort conversion = 0) => TestTools.TestTree.Coalesce(left, right, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Equal(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.Equal(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort NotEqual(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.NotEqual(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort LessThan(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.LessThan(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort LessThanOrEqual(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.LessThanOrEqual(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort GreaterThan(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.GreaterThan(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort GreaterThanOrEqual(ushort left, ushort right, MethodInfo method = null) => TestTools.TestTree.GreaterThanOrEqual(left, right, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ReferenceEqual(ushort left, ushort right) => TestTools.TestTree.ReferenceEqual(left, right);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ReferenceNotEqual(ushort left, ushort right) => TestTools.TestTree.ReferenceNotEqual(left, right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort AddAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.AddAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort AddAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.AddAssignChecked(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort SubtractAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.SubtractAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort SubtractAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.SubtractAssignChecked(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MultiplyAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.MultiplyAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MultiplyAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.MultiplyAssignChecked(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort DivideAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.DivideAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ModuloAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.ModuloAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PowerAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.PowerAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort AndAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.AndAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort OrAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.OrAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ExclusiveOrAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.ExclusiveOrAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort LeftShiftAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.LeftShiftAssign(left, right, method, conversion);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort RightShiftAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => TestTools.TestTree.RightShiftAssign(left, right, method, conversion);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Convert(ushort operand, Type type, MethodInfo method = null) => TestTools.TestTree.Convert(operand, type, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort ConvertChecked(ushort operand, Type type, MethodInfo method = null) => TestTools.TestTree.ConvertChecked(operand, type, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TypeAs(ushort operand, Type type) => TestTools.TestTree.TypeAs(operand, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TypeIs(ushort expr, Type type) => TestTools.TestTree.TypeIs(expr, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TypeEqual(ushort expr, Type type) => TestTools.TestTree.TypeEqual(expr, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Unbox(ushort operand, Type type) => TestTools.TestTree.Unbox(operand, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort IsTrue(ushort operand, MethodInfo method = null) => TestTools.TestTree.IsTrue(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort IsFalse(ushort operand, MethodInfo method = null) => TestTools.TestTree.IsFalse(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Negate(ushort operand, MethodInfo method = null) => TestTools.TestTree.Negate(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort NegateChecked(ushort operand, MethodInfo method = null) => TestTools.TestTree.NegateChecked(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Not(ushort operand, MethodInfo method = null) => TestTools.TestTree.Not(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort OnesComplement(ushort operand, MethodInfo method = null) => TestTools.TestTree.OnesComplement(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort UnaryPlus(ushort operand, MethodInfo method = null) => TestTools.TestTree.UnaryPlus(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Increment(ushort operand, MethodInfo method = null) => TestTools.TestTree.Increment(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Decrement(ushort operand, MethodInfo method = null) => TestTools.TestTree.Decrement(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PreIncrementAssign(ushort operand, MethodInfo method = null) => TestTools.TestTree.PreIncrementAssign(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PostIncrementAssign(ushort operand, MethodInfo method = null) => TestTools.TestTree.PostIncrementAssign(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PreDecrementAssign(ushort operand, MethodInfo method = null) => TestTools.TestTree.PreDecrementAssign(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort PostDecrementAssign(ushort operand, MethodInfo method = null) => TestTools.TestTree.PostDecrementAssign(operand, method);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Throw(ushort value = 0, Type type = null) => TestTools.TestTree.Throw(value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Rethrow(Type type = null) => TestTools.TestTree.Rethrow(type);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Condition(ushort test, ushort ifTrue, ushort ifFalse, Type type = null) => TestTools.TestTree.Condition(test, ifTrue, ifFalse, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort IfThen(ushort test, ushort ifTrue) => TestTools.TestTree.IfThen(test, ifTrue);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort IfThenElse(ushort test, ushort ifTrue, ushort ifFalse) => TestTools.TestTree.IfThenElse(test, ifTrue, ifFalse);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Block(params ushort[] exprs) => TestTools.TestTree.Block(exprs);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Block(Type type, params ushort[] exprs) => TestTools.TestTree.Block(type, exprs);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Block(ushort[] vars, params ushort[] exprs) => TestTools.TestTree.Block(vars, exprs);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Block(Type type, ushort[] vars, params ushort[] exprs) => TestTools.TestTree.Block(type, vars, exprs);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Label(Type type = null, string name = null) => TestTools.TestTree.Label(type, name);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Label(ushort target, ushort defaultValue = 0) => TestTools.TestTree.Label(target, defaultValue);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeGoto(GotoExpressionKind kind, ushort target, ushort value = 0, Type type = null) => TestTools.TestTree.MakeGoto(kind, target, value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Goto(ushort target, ushort value = 0, Type type = null) => TestTools.TestTree.Goto(target, value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Return(ushort target, ushort value = 0, Type type = null) => TestTools.TestTree.Return(target, value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Break(ushort target, ushort value = 0, Type type = null) => TestTools.TestTree.Break(target, value, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Continue(ushort target, Type type = null) => TestTools.TestTree.Continue(target, type);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Loop(ushort body, ushort @break = 0, ushort @continue = 0) => TestTools.TestTree.Loop(body, @break, @continue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort SwitchCase(ushort body, params ushort[] testValues) => TestTools.TestTree.SwitchCase(body, testValues);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Switch(ushort switchValue, params ushort[] cases) => TestTools.TestTree.Switch(switchValue, cases);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Switch(Type type, ushort switchValue, ushort defaultBody, MethodInfo comparison, params ushort[] cases) =>
        TestTools.TestTree.Switch(type, switchValue, defaultBody, comparison, cases);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Catch(ushort variable, ushort body) => TestTools.TestTree.Catch(variable, body);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort Catch(Type test, ushort body) => TestTools.TestTree.Catch(test, body);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort MakeCatchBlock(Type test, ushort variable, ushort body, ushort filter = 0) => TestTools.TestTree.MakeCatchBlock(test, variable, body, filter);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TryCatch(ushort body, params ushort[] handlers) => TestTools.TestTree.TryCatch(body, handlers);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TryFinally(ushort body, ushort @finally) => TestTools.TestTree.TryFinally(body, @finally);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TryFault(ushort body, ushort fault) => TestTools.TestTree.TryFault(body, fault);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort TryCatchFinally(ushort body, ushort @finally, params ushort[] handlers) => TestTools.TestTree.TryCatchFinally(body, @finally, handlers);
}
#endif
