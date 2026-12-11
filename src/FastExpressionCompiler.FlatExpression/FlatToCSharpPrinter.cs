namespace FastExpressionCompiler.FlatExpression;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using FastExpressionCompiler.FlatExpression.ImTools;

public static partial class ToCSharpPrinter
{
    /// <summary>Converts the flat expression tree directly into valid C# code without round-tripping through System.Linq.Expressions.</summary>
    public static string ToCSharpString(ref this ExprTree tree, EnclosedIn enclosedIn = EnclosedIn.AvoidParens) =>
        tree.ToCSharpString(new StringBuilder(1024), enclosedIn, stripNamespace: true).ToString();

    /// <summary>Converts the flat expression tree directly into valid C# code with a custom unrecognized-object printer.</summary>
    public static string ToCSharpString(ref this ExprTree tree, CodePrinter.ObjectToCode notRecognizedToCode,
        EnclosedIn enclosedIn = EnclosedIn.AvoidParens) =>
        tree.ToCSharpString(new StringBuilder(1024), enclosedIn, stripNamespace: true, notRecognizedToCode: notRecognizedToCode).ToString();

    /// <summary>Converts a specific node index of the flat expression tree directly into valid C# code.</summary>
    public static string ToCSharpString(ref this ExprTree tree, ushort exprIdx, EnclosedIn enclosedIn = EnclosedIn.AvoidParens)
    {
        var sb = new StringBuilder(1024);
        FlatPrintContext ctx = default;
        return FlatToCSharpString(ref tree, exprIdx, sb, enclosedIn, ref ctx, 0, stripNamespace: true).ToString();
    }

    /// <summary>Converts a <see cref="LambdaIdx{TDelegate}"/> in <see cref="TestTools.TestTree"/> directly to C# code.</summary>
    public static string ToCSharpString<TDelegate>(this LambdaIdx<TDelegate> lambdaIdx,
        EnclosedIn enclosedIn = EnclosedIn.AvoidParens) where TDelegate : Delegate =>
        TestTools.TestTree.ToCSharpString(lambdaIdx.Idx, enclosedIn);

    /// <summary>Converts a <see cref="LambdaNodeIdx"/> in <see cref="TestTools.TestTree"/> directly to C# code.</summary>
    public static string ToCSharpString(this LambdaNodeIdx lambdaIdx,
        EnclosedIn enclosedIn = EnclosedIn.AvoidParens) =>
        TestTools.TestTree.ToCSharpString(lambdaIdx.Idx, enclosedIn);

    /// <summary>Converts a <see cref="LambdaIdx{TDelegate}"/> in <see cref="TestTools.TestTree"/> to a System expression.</summary>
    public static System.Linq.Expressions.Expression ToExpression<TDelegate>(this LambdaIdx<TDelegate> lambdaIdx) where TDelegate : Delegate
    {
        ref var tree = ref TestTools.TestTree;
        tree.RootIdx = lambdaIdx.Idx;
        return tree.ToExpression();
    }

    /// <summary>Prints a <see cref="LambdaIdx{TDelegate}"/> in <see cref="TestTools.TestTree"/> as C# code.</summary>
    public static void PrintCSharp<TDelegate>(this LambdaIdx<TDelegate> lambdaIdx, bool completeTypeNames = false,
        bool stripNamespace = true, string assignToVar = "_",
        [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "") where TDelegate : Delegate
    {
        ref var tree = ref TestTools.TestTree;
        tree.RootIdx = lambdaIdx.Idx;
        tree.PrintCSharp(completeTypeNames, stripNamespace, assignToVar, caller, filePath);
    }

    /// <summary>Appends the C# code representation of the flat expression tree directly into <paramref name="sb"/>.</summary>
    public static StringBuilder ToCSharpString(ref this ExprTree tree, StringBuilder sb,
        EnclosedIn enclosedIn = EnclosedIn.ParensByDefault, int lineIndent = 0, bool stripNamespace = false,
        Func<Type, string, string> printType = null, int indentSpaces = 4, CodePrinter.ObjectToCode notRecognizedToCode = null)
    {
        if (tree.RootIdx == 0 || tree.Nodes.Count == 0)
            return sb;
        FlatPrintContext ctx = default;
        return FlatToCSharpString(ref tree, (ushort)tree.RootIdx, sb, enclosedIn, ref ctx,
            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
    }

    private struct FlatNameEntry
    {
        public ushort Id;
        public bool IsLabel;
        public string Name;
        public int Index;
    }

    private struct FlatLambdaPars
    {
        public ushort LambdaIdx;
        public ParameterInfo[] Infos;
    }

    private struct FlatPrintContext
    {
        public SmallList<FlatNameEntry, Stack8<FlatNameEntry>, NoArrayPool<FlatNameEntry>> SameNamed;
        public SmallList<FlatLambdaPars, Stack4<FlatLambdaPars>, NoArrayPool<FlatLambdaPars>> LambdaPars;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ushort FlatNext(ref ExprTree tree, ushort child, ushort owner)
    {
        var next = tree.Nodes.GetSurePresentRef(child).NextIdx;
        return next == 0 | next == owner ? (ushort)0 : next;
    }

    private static bool IsFlatOut(ref ExprTree tree, ushort paramId, ref FlatPrintContext ctx)
    {
        for (var i = ctx.LambdaPars.Count - 1; i >= 0; --i)
        {
            ref var it = ref ctx.LambdaPars.GetSurePresentRef(i);
            ref var lam = ref tree.Nodes.GetSurePresentRef(it.LambdaIdx);
            var p = FlatNext(ref tree, lam.ChildIdx, it.LambdaIdx);
            for (var j = 0; j < it.Infos.Length && p != 0; ++j)
            {
                if (tree.Nodes.GetSurePresentRef(p).ChildIdx == paramId)
                    return it.Infos[j].IsOut;
                p = FlatNext(ref tree, p, it.LambdaIdx);
            }
        }
        return false;
    }

    private static StringBuilder AppendFlatName(StringBuilder sb, ushort id, bool isLabel, string name,
        string typeCode, ref FlatPrintContext ctx, string nameSuffix = null)
    {
        var nameIndex = 0;
        var found = false;
        for (var i = 0; i < ctx.SameNamed.Count; ++i)
        {
            ref var n = ref ctx.SameNamed.GetSurePresentRef(i);
            if (n.Id == id && n.IsLabel == isLabel)
            {
                found = true;
                nameIndex = n.Index;
                break;
            }
            if (n.IsLabel == isLabel && n.Name == name)
                ++nameIndex;
        }
        if (!found)
            ctx.SameNamed.Add(new FlatNameEntry { Id = id, IsLabel = isLabel, Name = name, Index = nameIndex });

        var effectiveName = nameSuffix == null ? name : name + nameSuffix;
        if (!string.IsNullOrWhiteSpace(effectiveName))
        {
            if (effectiveName[0] != '@' && CodePrinter.IsCSharpKeyword(effectiveName))
                sb.Append('@');
            sb.Append(effectiveName);
            return nameIndex == 0 ? sb : sb.Append('_').Append(nameIndex);
        }

        for (var k = 0; k < typeCode.Length; ++k)
        {
            var ch = typeCode[k];
            var toUnder = ch == '.' | ch == '<' | ch == '>' | ch == ',' | ch == '?' | ch == ' ' | ch == '^' | ch == '[';
            var toArray = ch == ']';
            sb.Append(toUnder | toArray ? (toUnder ? '_' : 'a') : k == 0 ? char.ToLowerInvariant(ch) : ch);
        }
        return sb.Append('_').Append(nameIndex);
    }

    private static StringBuilder AppendFlatLabelName(StringBuilder sb, ref ExprTree tree, ushort labelTargetNodeIdx, ref FlatPrintContext ctx)
    {
        ref var lt = ref tree.Nodes.GetSurePresentRef(labelTargetNodeIdx);
        return AppendFlatName(sb, lt.ChildIdx, isLabel: true, (string)lt.Obj, lt.Type.ToCode(stripNamespace: true), ref ctx);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool FlatIsReturnable(ref ExprTree tree, ushort idx)
    {
        var nt = tree.Nodes.GetSurePresentRef(idx).NodeType;
        return nt != ExpressionType.Block && nt != ExpressionType.Loop && nt != ExpressionType.Try &&
            nt != ExpressionType.Switch && nt != ExpressionType.Label && nt != ExpressionType.Goto &&
            nt != ExpressionType.Throw &&
            !(nt == ExpressionType.Conditional && tree.Nodes.GetSurePresentRef(idx).Type == typeof(void));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool FlatNeedsDiscard(ref ExprTree tree, ushort idx)
    {
        ref var n = ref tree.Nodes.GetSurePresentRef(idx);
        var nt = n.NodeType;
        return nt == ExpressionType.Coalesce ||
            nt == ExpressionType.Conditional && n.Type != typeof(void) ||
            nt == ExpressionType.Parameter || nt == ExpressionType.Constant ||
            nt == ExpressionType.MemberAccess || nt == ExpressionType.ArrayIndex || nt == ExpressionType.Index ||
            nt == ExpressionType.New || nt == ExpressionType.NewArrayInit || nt == ExpressionType.NewArrayBounds ||
            nt == ExpressionType.MemberInit || nt == ExpressionType.ListInit || nt == ExpressionType.Lambda ||
            nt == ExpressionType.TypeIs || nt == ExpressionType.TypeEqual || nt == ExpressionType.TypeAs ||
            nt == ExpressionType.Convert || nt == ExpressionType.ConvertChecked || nt == ExpressionType.Unbox ||
            nt == ExpressionType.Not || nt == ExpressionType.Negate || nt == ExpressionType.NegateChecked ||
            nt == ExpressionType.OnesComplement || nt == ExpressionType.UnaryPlus || nt == ExpressionType.ArrayLength ||
            nt == ExpressionType.Increment || nt == ExpressionType.Decrement || nt == ExpressionType.IsTrue || nt == ExpressionType.IsFalse ||
            nt == ExpressionType.Default && n.Type != typeof(void);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool FlatIsConstOrDefault(ref ExprTree tree, ushort idx)
    {
        var nt = tree.Nodes.GetSurePresentRef(idx).NodeType;
        return nt == ExpressionType.Constant || nt == ExpressionType.Default;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool FlatIsParamOrConstOrDefault(ref ExprTree tree, ushort idx)
    {
        while (true)
        {
            var nt = tree.Nodes.GetSurePresentRef(idx).NodeType;
            if (nt == ExpressionType.Convert)
            {
                idx = tree.Nodes.GetSurePresentRef(idx).ChildIdx;
                continue;
            }
            return nt.IsParamOrConstantOrDefault();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static StringBuilder AppendFlatSemicolonOnce(StringBuilder sb, ref ExprTree tree, ushort idx = 0) =>
        idx != 0 && tree.Nodes.GetSurePresentRef(idx).NodeType.IsBracedBlockLike()
            ? sb
            : sb.Length > 0 && sb[sb.Length - 1] != ';' ? sb.Append(';') : sb;

    private static object GetFlatConstValue(ref ExprTree tree, ref ExprNode n)
    {
        if (n.IsInlineConstant)
            return ExprTree.ReadInlineValue(n.Type, n.InlineValue);
        if (n.IsClosureConstant)
            return tree.ClosureConstants.GetSurePresentRef(n.ChildIdx);
        return n.Obj;
    }

    private static StringBuilder FlatToCSharpString(ref ExprTree tree, ushort idx, StringBuilder sb,
        EnclosedIn enclosedIn, ref FlatPrintContext ctx, int lineIndent = 0, bool stripNamespace = false,
        Func<Type, string, string> printType = null, int indentSpaces = 4, CodePrinter.ObjectToCode notRecognizedToCode = null,
        bool isReturnByRef = false, bool containerIgnoresResult = false)
    {
        ref var n = ref tree.Nodes.GetSurePresentRef(idx);
        var nodeType = n.NodeType;
        var exprType = n.Type;

        switch (nodeType)
        {
            case ExpressionType.Constant:
                {
                    var val = GetFlatConstValue(ref tree, ref n);
                    if (val == null)
                        return exprType == null ? sb.Append("null") : NullConstantOrDefaultToCSharpString(exprType, sb, enclosedIn, stripNamespace, printType);
                    if (val is Type t)
                        return sb.AppendTypeOf(t, stripNamespace, printType);
                    var actualType = val.GetType();
                    if (actualType != exprType && (actualType.IsValueType || exprType != typeof(object)))
                        sb.Append('(').Append(exprType.ToCode(stripNamespace, printType)).Append(')');
                    return sb.Append(val.ToCode(notRecognizedToCode ?? CodePrinter.DefaultNotRecognizedToCode, stripNamespace, printType));
                }

            case ExpressionType.Parameter:
                if (isReturnByRef) sb.AppendRefOnce();
                return AppendFlatName(sb, n.ChildIdx, isLabel: false, (string)n.Obj, exprType.ToCode(stripNamespace, printType), ref ctx);

            case ExpressionType.Default:
                return exprType == typeof(void)
                    ? sb
                    : NullConstantOrDefaultToCSharpString(exprType, sb, enclosedIn, stripNamespace, printType);

            case ExpressionType.New:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var argIndent = lineIndent + indentSpaces;
                    sb.Append("new ").Append(exprType.ToCode(stripNamespace, printType)).Append('(');
                    var argCount = n.ChildCount;
                    if (argCount == 1)
                        FlatToCSharpString(ref tree, n.ChildIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    else if (argCount > 1)
                    {
                        var a = n.ChildIdx;
                        for (var i = 0; i < argCount && a != 0; ++i)
                        {
                            (i > 0 ? sb.Append(',') : sb).NewLineIndent(argIndent);
                            FlatToCSharpString(ref tree, a, sb, EnclosedIn.ParensByDefault, ref ctx,
                                argIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            a = FlatNext(ref tree, a, idx);
                        }
                    }
                    return sb.Append(')');
                }

            case ExpressionType.Call:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var argIndent = lineIndent + indentSpaces;
                    var method = (MethodInfo)n.Obj;
                    var methodReturnType = method.ReturnType;
                    if (methodReturnType.IsByRef &&
                        (enclosedIn == EnclosedIn.LambdaBody ? isReturnByRef : enclosedIn != EnclosedIn.Instance))
                        sb.AppendRefOnce();

                    var diffTypes = exprType != methodReturnType;
                    if (diffTypes) sb.Append("((").Append(exprType.ToCode(stripNamespace, printType)).Append(')');

                    ushort firstArg;
                    int argCount;
                    if (!method.IsStatic)
                    {
                        var objIdx = n.ChildIdx;
                        FlatToCSharpString(ref tree, objIdx, sb, EnclosedIn.Instance, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        firstArg = FlatNext(ref tree, objIdx, idx);
                        argCount = n.ChildCount - 1;
                    }
                    else
                    {
                        sb.Append(method.DeclaringType.ToCode(stripNamespace, printType));
                        firstArg = n.ChildIdx;
                        argCount = n.ChildCount;
                    }

                    var name = method.Name;
                    if (method.IsSpecialName)
                    {
                        if (name.StartsWith("get_"))
                        {
                            if (argCount == 0)
                            {
                                sb.Append('.').Append(name.Substring(4));
                                return diffTypes ? sb.Append("))") : sb;
                            }
                            if (name == "get_Item" || (name == "get_Chars" && method.DeclaringType == typeof(string)))
                            {
                                sb.Append('[');
                                var a = firstArg;
                                for (var i = 0; i < argCount && a != 0; ++i)
                                {
                                    FlatToCSharpExpression(ref tree, a, i > 0 ? sb.Append(", ") : sb, EnclosedIn.AvoidParens, ref ctx,
                                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                    a = FlatNext(ref tree, a, idx);
                                }
                                sb.Append(']');
                                return diffTypes ? sb.Append("))") : sb;
                            }
                        }
                        else if (name.StartsWith("set_"))
                        {
                            if (argCount == 1)
                            {
                                sb.Append('.').Append(name.Substring(4)).Append(" = ");
                                FlatToCSharpExpression(ref tree, firstArg, sb, EnclosedIn.AvoidParens, ref ctx,
                                    false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                return diffTypes ? sb.Append("))") : sb.AppendSemicolonOnce();
                            }
                            if (name == "set_Item" && argCount > 1)
                            {
                                sb.Append('[');
                                var a = firstArg;
                                for (var i = 0; i < argCount - 1 && a != 0; ++i)
                                {
                                    FlatToCSharpExpression(ref tree, a, i > 0 ? sb.Append(", ") : sb, EnclosedIn.AvoidParens, ref ctx,
                                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                    a = FlatNext(ref tree, a, idx);
                                }
                                sb.Append("] = ");
                                FlatToCSharpExpression(ref tree, a, sb, EnclosedIn.AvoidParens, ref ctx,
                                    false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                return diffTypes ? sb.Append("))") : sb.AppendSemicolonOnce();
                            }
                        }
                    }

                    sb.Append('.').Append(name);
                    if (method.IsGenericMethod)
                    {
                        sb.Append('<');
                        var typeArgs = method.GetGenericArguments();
                        for (var i = 0; i < typeArgs.Length; ++i)
                            (i == 0 ? sb : sb.Append(", ")).Append(typeArgs[i].ToCode(stripNamespace, printType));
                        sb.Append('>');
                    }

                    sb.Append('(');
                    var pars = method.GetParameters();
                    if (argCount == 1)
                    {
                        var p = pars[0];
                        if (p.ParameterType.IsByRef && !FlatIsConstOrDefault(ref tree, firstArg))
                            sb.Append(p.IsOut ? "out " : p.IsIn ? "in " : "ref ");
                        FlatToCSharpExpression(ref tree, firstArg, sb, EnclosedIn.AvoidParens, ref ctx,
                            false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    }
                    else if (argCount > 1)
                    {
                        var a = firstArg;
                        for (var i = 0; i < argCount && a != 0; ++i)
                        {
                            (i == 0 ? sb : sb.Append(',')).NewLineIndent(argIndent);
                            var p = pars[i];
                            if (p.ParameterType.IsByRef && !FlatIsConstOrDefault(ref tree, a))
                                sb.Append(p.IsOut ? "out " : p.IsIn ? "in " : "ref ");
                            FlatToCSharpExpression(ref tree, a, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, argIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            a = FlatNext(ref tree, a, idx);
                        }
                    }
                    return diffTypes ? sb.Append("))") : sb.Append(')');
                }

            case ExpressionType.MemberAccess:
                {
                    var member = (MemberInfo)n.Obj;
                    if (n.ChildCount != 0)
                    {
                        var inst = n.ChildIdx;
                        var isNew = tree.Nodes.GetSurePresentRef(inst).NodeType == ExpressionType.New;
                        if (isNew) sb.Append('(');
                        FlatToCSharpString(ref tree, inst, sb, EnclosedIn.Instance, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        if (isNew) sb.Append(')');
                    }
                    else
                        sb.Append(member.DeclaringType.ToCode(stripNamespace, printType));
                    return sb.Append('.').Append(member.GetCSharpName());
                }

            case ExpressionType.NewArrayBounds:
            case ExpressionType.NewArrayInit:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var nextIndent = lineIndent + indentSpaces;
                    sb.Append("new ").Append(exprType.GetElementType().ToCode(stripNamespace, printType));
                    sb.Append(nodeType == ExpressionType.NewArrayInit ? "[]{" : "[");
                    var count = n.ChildCount;
                    if (count == 1)
                        FlatToCSharpString(ref tree, n.ChildIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    else if (count > 1)
                    {
                        var e = n.ChildIdx;
                        for (var i = 0; i < count && e != 0; ++i)
                        {
                            (i > 0 ? sb.Append(',') : sb).NewLineIndent(nextIndent);
                            FlatToCSharpString(ref tree, e, sb, EnclosedIn.AvoidParens, ref ctx,
                                nextIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            e = FlatNext(ref tree, e, idx);
                        }
                    }
                    return sb.Append(nodeType == ExpressionType.NewArrayInit ? "}" : "]");
                }

            case ExpressionType.MemberInit:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var newIdx = n.ChildIdx;
                    FlatToCSharpString(ref tree, newIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.NewLineIndent(lineIndent).Append('{');
                    FlatBindingsToCSharpString(ref tree, FlatNext(ref tree, newIdx, idx), idx, n.ChildCount - 1,
                        sb, EnclosedIn.ParensByDefault, ref ctx, lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    return sb.NewLineIndent(lineIndent).Append('}');
                }

            case ExpressionType.ListInit:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var elemIndent = lineIndent + indentSpaces;
                    var newIdx = n.ChildIdx;
                    FlatToCSharpString(ref tree, newIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.NewLineIndent(lineIndent).Append('{');
                    var ei = FlatNext(ref tree, newIdx, idx);
                    var initCount = n.ChildCount - 1;
                    for (var i = 0; i < initCount && ei != 0; ++i)
                    {
                        (i == 0 ? sb : sb.Append(", ")).NewLineIndent(elemIndent);
                        ref var ein = ref tree.Nodes.GetSurePresentRef(ei);
                        var aCount = ein.ChildCount;
                        if (aCount == 1)
                            FlatToCSharpString(ref tree, ein.ChildIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                                elemIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        else
                        {
                            sb.Append('{');
                            var a = ein.ChildIdx;
                            for (var j = 0; j < aCount && a != 0; ++j)
                            {
                                if (j > 0) sb.Append(", ");
                                FlatToCSharpString(ref tree, a, sb, EnclosedIn.AvoidParens, ref ctx,
                                    elemIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                a = FlatNext(ref tree, a, ei);
                            }
                            sb.Append('}');
                        }
                        ei = FlatNext(ref tree, ei, idx);
                    }
                    return sb.NewLineIndent(lineIndent).Append('}');
                }

            case ExpressionType.Lambda:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    sb.Append('(').Append(exprType.ToCode(stripNamespace, printType)).Append(")((");
                    var lambdaMethod = GetFlatDelegateInvokeMethod(exprType);
                    var bodyIdx = n.ChildIdx;
                    var count = n.ChildCount - 1;
                    if (count > 0)
                    {
                        var parInfos = lambdaMethod.GetParameters();
                        var p = FlatNext(ref tree, bodyIdx, idx);
                        for (var i = 0; i < count && p != 0; ++i)
                        {
                            if (i > 0) sb.Append(',');
                            if (count > 1) sb.NewLineIndent(lineIndent + indentSpaces);
                            ref var pn = ref tree.Nodes.GetSurePresentRef(p);
                            var pi = parInfos[i];
                            if (pn.HasFlag(ExprTree.ParameterByRefFlag))
                                sb.Append(pi.IsOut ? "out " : pi.IsIn ? "in " : "ref ");
                            var typeCode = pn.Type.ToCode(stripNamespace, printType);
                            sb.Append(typeCode).Append(' ');
                            AppendFlatName(sb, pn.ChildIdx, isLabel: false, (string)pn.Obj, typeCode, ref ctx);
                            p = FlatNext(ref tree, p, idx);
                        }
                        ctx.LambdaPars.Add(new FlatLambdaPars { LambdaIdx = idx, Infos = parInfos });
                    }

                    var retType = lambdaMethod.ReturnType;
                    sb.Append(") => //").Append(retType.ToCode(stripNamespace, printType));
                    var isReturnable = FlatIsReturnable(ref tree, bodyIdx);
                    var lambdaIgnoresResult = retType == typeof(void);
                    if (isReturnable & !lambdaIgnoresResult)
                    {
                        var newLineIndent = lineIndent + indentSpaces;
                        sb.NewLineIndent(newLineIndent);
                        FlatToCSharpString(ref tree, bodyIdx, sb, EnclosedIn.LambdaBody, ref ctx,
                            newLineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, retType.IsByRef);
                    }
                    else
                    {
                        sb.NewLineIndent(lineIndent).Append('{');
                        if (tree.Nodes.GetSurePresentRef(bodyIdx).NodeType == ExpressionType.Block)
                            FlatBlockToCSharpString(ref tree, bodyIdx, sb, ref ctx,
                                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode,
                                inTheLastBlock: true, containerIgnoresResult: lambdaIgnoresResult);
                        else
                        {
                            sb.NewLineIndent(lineIndent + indentSpaces);
                            FlatToCSharpString(ref tree, bodyIdx, sb, EnclosedIn.LambdaBody, ref ctx,
                                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode,
                                containerIgnoresResult: lambdaIgnoresResult);
                            if (isReturnable || lambdaIgnoresResult)
                                sb.AppendSemicolonOnce();
                        }
                        sb.NewLineIndent(lineIndent).Append('}');
                    }
                    if (count > 0)
                        ctx.LambdaPars.TryRemoveLastNoDrop();
                    return sb.Append(')');
                }

            case ExpressionType.Invoke:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var argIndent = lineIndent + indentSpaces;
                    var targetIdx = n.ChildIdx;
                    var targetNt = tree.Nodes.GetSurePresentRef(targetIdx).NodeType;
                    var encloseInParens = targetNt != ExpressionType.Parameter;
                    if (encloseInParens) sb.Append('(');
                    FlatToCSharpString(ref tree, targetIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    if (encloseInParens) sb.Append(')');
                    if (targetNt == ExpressionType.Lambda)
                        sb.NewLineIndent(lineIndent);
                    sb.Append(".Invoke(");
                    var arg = FlatNext(ref tree, targetIdx, idx);
                    var argCount = n.ChildCount - 1;
                    for (var i = 0; i < argCount && arg != 0; ++i)
                    {
                        if (i > 0) sb.Append(',');
                        sb.NewLineIndent(argIndent);
                        FlatToCSharpString(ref tree, arg, sb, EnclosedIn.AvoidParens, ref ctx,
                            argIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        arg = FlatNext(ref tree, arg, idx);
                    }
                    return sb.Append(')');
                }

            case ExpressionType.Conditional:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var testIdx = n.ChildIdx;
                    var ifTrueIdx = FlatNext(ref tree, testIdx, idx);
                    var ifFalseIdx = FlatNext(ref tree, ifTrueIdx, idx);
                    if (exprType == typeof(void))
                    {
                        sb.Append("if (");
                        FlatToCSharpString(ref tree, testIdx, sb, EnclosedIn.IfTest, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        sb.Append(')');
                        FlatToCSharpBlock(ref tree, ifTrueIdx, sb, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        ref var fn = ref tree.Nodes.GetSurePresentRef(ifFalseIdx);
                        if (fn.NodeType != ExpressionType.Default || fn.Type != typeof(void))
                        {
                            sb.NewLineIndent(lineIndent).Append("else");
                            FlatToCSharpBlock(ref tree, ifFalseIdx, sb, ref ctx,
                                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        }
                    }
                    else
                    {
                        var avoidParens = AvoidParens(enclosedIn);
                        if (!avoidParens) sb.Append('(');
                        FlatToCSharpString(ref tree, testIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        sb.Append(" ? ");
                        FlatToCSharpExpression(ref tree, ifTrueIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                            !FlatIsParamOrConstOrDefault(ref tree, ifTrueIdx), lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        sb.Append(" : ");
                        FlatToCSharpExpression(ref tree, ifFalseIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                            !FlatIsParamOrConstOrDefault(ref tree, ifFalseIdx), lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        if (!avoidParens) sb.Append(')');
                    }
                    return sb;
                }

            case ExpressionType.Block:
                return FlatBlockToCSharpString(ref tree, idx, sb, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);

            case ExpressionType.Loop:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    sb.NewLineIndent(lineIndent).Append("while (true)");
                    sb.NewLineIndent(lineIndent).Append('{');
                    var bodyIdx = n.ChildIdx;
                    ushort breakNode = 0, continueNode = 0;
                    if (n.HasFlag(ExprTree.LoopHasBreakFlag))
                    {
                        breakNode = FlatNext(ref tree, bodyIdx, idx);
                        if (n.HasFlag(ExprTree.LoopHasContinueFlag))
                            continueNode = FlatNext(ref tree, breakNode, idx);
                    }
                    else if (n.HasFlag(ExprTree.LoopHasContinueFlag))
                        continueNode = FlatNext(ref tree, bodyIdx, idx);

                    if (continueNode != 0)
                    {
                        sb.NewLineIndent(lineIndent);
                        AppendFlatLabelName(sb, ref tree, continueNode, ref ctx).Append(":;");
                    }
                    sb.NewLineIndent(lineIndent + indentSpaces);
                    FlatToCSharpString(ref tree, bodyIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                        lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.NewLineIndent(lineIndent).Append('}');
                    if (breakNode != 0)
                    {
                        sb.NewLineIndent(lineIndent);
                        AppendFlatLabelName(sb, ref tree, breakNode, ref ctx).Append(":;");
                    }
                    return sb;
                }

            case ExpressionType.Index:
                {
                    var objIdx = n.ChildIdx;
                    var indexer = n.Obj as PropertyInfo;
                    FlatToCSharpString(ref tree, objIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                        lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    var isStandard = indexer == null || indexer.Name == "Item";
                    if (isStandard) sb.Append('[');
                    else sb.Append('.').Append(indexer.Name).Append('(');
                    var a = FlatNext(ref tree, objIdx, idx);
                    var argCount = n.ChildCount - 1;
                    for (var i = 0; i < argCount && a != 0; ++i)
                    {
                        if (i > 0) sb.Append(", ");
                        FlatToCSharpString(ref tree, a, sb, EnclosedIn.AvoidParens, ref ctx,
                            lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        a = FlatNext(ref tree, a, idx);
                    }
                    return sb.Append(isStandard ? ']' : ')');
                }

            case ExpressionType.Try:
                {
                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    var returnsValue = exprType != typeof(void);
                    var bodyIdx = n.ChildIdx;
                    var isTryFault = n.HasFlag(ExprTree.TryFaultFlag);
                    var hasFinally = n.HasFlag(ExprTree.TryHasFinallyFlag);
                    var faultOrFinally = isTryFault || hasFinally ? FlatNext(ref tree, bodyIdx, idx) : (ushort)0;

                    sb.AppendNewLineOnce();
                    if (isTryFault)
                    {
                        sb.Append("var fault = 0; // emulating try-fault");
                        sb.NewLineIndent(lineIndent);
                    }

                    sb.Append("try");
                    sb.NewLineIndent(lineIndent).Append('{');
                    FlatPrintTryPart(ref tree, bodyIdx, returnsValue, sb, ref ctx, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.NewLineIndent(lineIndent).Append('}');
                    if (isTryFault)
                        sb.NewLineIndent(lineIndent).Append("catch (Exception) when (fault++ != 0) {}");

                    if (!isTryFault)
                    {
                        var h = hasFinally ? FlatNext(ref tree, faultOrFinally, idx) : FlatNext(ref tree, bodyIdx, idx);
                        var hCount = n.ChildCount - (hasFinally ? 2 : 1);
                        for (var i = 0; i < hCount && h != 0; ++i)
                        {
                            ref var hn = ref tree.Nodes.GetSurePresentRef(h);
                            sb.NewLineIndent(lineIndent).Append("catch (").Append(hn.Type.ToCode(stripNamespace, printType));
                            var hc = hn.ChildIdx;
                            if (hn.HasFlag(ExprTree.CatchHasVariableFlag))
                            {
                                ref var vn = ref tree.Nodes.GetSurePresentRef(hc);
                                sb.Append(' ');
                                AppendFlatName(sb, vn.ChildIdx, isLabel: false, (string)vn.Obj, vn.Type.ToCode(stripNamespace, printType), ref ctx);
                                hc = FlatNext(ref tree, hc, h);
                            }
                            sb.Append(')');
                            var hBody = hc;
                            if (hn.HasFlag(ExprTree.CatchHasFilterFlag))
                            {
                                var hFilter = FlatNext(ref tree, hBody, h);
                                sb.Append(" when (");
                                sb.NewLineIndent(lineIndent);
                                FlatToCSharpString(ref tree, hFilter, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                sb.NewLineIndent(lineIndent).Append(')');
                            }
                            sb.NewLineIndent(lineIndent).Append('{');
                            FlatPrintTryPart(ref tree, hBody, returnsValue, sb, ref ctx, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            sb.NewLineIndent(lineIndent).Append('}');
                            h = FlatNext(ref tree, h, idx);
                        }
                    }

                    if (faultOrFinally != 0)
                    {
                        sb.NewLineIndent(lineIndent).Append("finally");
                        sb.NewLineIndent(lineIndent).Append('{');
                        if (isTryFault) sb.Append("if (fault != 0) {");
                        FlatPrintTryPart(ref tree, faultOrFinally, returnsValue: false, sb, ref ctx, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        sb.NewLineIndent(lineIndent).Append('}');
                        if (isTryFault) sb.Append('}');
                    }
                    return sb;
                }

            case ExpressionType.Label:
                sb.NewLineIndent(lineIndent);
                return AppendFlatLabelName(sb, ref tree, n.ChildIdx, ref ctx).Append(":;");

            case ExpressionType.Goto:
                {
                    var kind = (GotoExpressionKind)n.Flags;
                    var gtValue = n.ChildCount > 1 ? FlatNext(ref tree, n.ChildIdx, idx) : (ushort)0;
                    if (kind == GotoExpressionKind.Return || gtValue != 0)
                    {
                        if (gtValue == 0)
                            return enclosedIn == EnclosedIn.Return ? sb.Append(';') : sb.Append("return;");
                        var isRet = FlatIsReturnable(ref tree, gtValue);
                        if (isRet & enclosedIn != EnclosedIn.Return)
                            sb.Append("return ");
                        FlatToCSharpString(ref tree, gtValue, sb, EnclosedIn.AvoidParens, ref ctx,
                            lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        if (isRet) sb.AppendSemicolonOnce();
                        return sb;
                    }
                    sb.Append("goto ");
                    return AppendFlatLabelName(sb, ref tree, n.ChildIdx, ref ctx);
                }

            case ExpressionType.Switch:
                {
                    var switchVal = n.ChildIdx;
                    var hasDefault = n.HasFlag(ExprTree.SwitchHasDefaultFlag);
                    var defaultBody = hasDefault ? FlatNext(ref tree, switchVal, idx) : (ushort)0;
                    var casesNodeIdx = hasDefault ? FlatNext(ref tree, defaultBody, idx) : FlatNext(ref tree, switchVal, idx);
                    var caseCount = casesNodeIdx != 0 ? tree.Nodes.GetSurePresentRef(casesNodeIdx).ChildCount : 0;
                    if (caseCount == 0 && defaultBody == 0) return sb;

                    lineIndent = sb.GetRealLineIndent(lineIndent);
                    sb.Append("switch (");
                    FlatToCSharpString(ref tree, switchVal, sb, EnclosedIn.AvoidParens, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.Append(')');
                    sb.NewLineIndent(lineIndent).Append('{');

                    var caseValueIndent = lineIndent + indentSpaces;
                    var caseBodyIndent = caseValueIndent + indentSpaces;
                    if (casesNodeIdx != 0)
                    {
                        var cs = tree.Nodes.GetSurePresentRef(casesNodeIdx).ChildIdx;
                        for (var i = 0; i < caseCount && cs != 0; ++i)
                        {
                            ref var csn = ref tree.Nodes.GetSurePresentRef(cs);
                            var tv = csn.ChildIdx;
                            var tvCount = csn.ChildCount - 1;
                            for (var t = 0; t < tvCount && tv != 0; ++t)
                            {
                                sb.NewLineIndent(caseValueIndent).Append("case ");
                                FlatToCSharpString(ref tree, tv, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    caseValueIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(':');
                                tv = FlatNext(ref tree, tv, cs);
                            }
                            var caseBody = tv;
                            sb.NewLineIndent(caseBodyIndent);
                            if (enclosedIn == EnclosedIn.LambdaBody)
                            {
                                if (tree.Nodes.GetSurePresentRef(caseBody).NodeType == ExpressionType.Block)
                                {
                                    FlatBlockToCSharpString(ref tree, caseBody, sb, ref ctx,
                                        caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: true);
                                    sb.NewLineIndent(caseBodyIndent).Append("break;");
                                }
                                else
                                {
                                    var bodyIn = tree.Nodes.GetSurePresentRef(caseBody).Type != typeof(void) ? EnclosedIn.Return : EnclosedIn.AvoidParens;
                                    if (bodyIn == EnclosedIn.Return) sb.Append("return ");
                                    FlatToCSharpString(ref tree, caseBody, sb, bodyIn, ref ctx,
                                        caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                    AppendFlatSemicolonOnce(sb, ref tree, caseBody);
                                    if (bodyIn != EnclosedIn.Return)
                                        sb.NewLineIndent(caseBodyIndent).Append("break;");
                                }
                            }
                            else
                            {
                                FlatToCSharpString(ref tree, caseBody, sb, enclosedIn, ref ctx,
                                    caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                AppendFlatSemicolonOnce(sb, ref tree, caseBody);
                                sb.NewLineIndent(caseBodyIndent).Append("break;");
                            }
                            cs = FlatNext(ref tree, cs, casesNodeIdx);
                        }
                    }

                    if (defaultBody != 0)
                    {
                        sb.NewLineIndent(caseValueIndent).Append("default:");
                        sb.NewLineIndent(caseBodyIndent);
                        if (enclosedIn == EnclosedIn.LambdaBody | enclosedIn == EnclosedIn.Return)
                        {
                            if (tree.Nodes.GetSurePresentRef(defaultBody).NodeType == ExpressionType.Block)
                                FlatBlockToCSharpString(ref tree, defaultBody, sb, ref ctx,
                                    caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: true);
                            else
                            {
                                var bodyIn = enclosedIn == EnclosedIn.Return ? EnclosedIn.Return
                                    : tree.Nodes.GetSurePresentRef(defaultBody).Type != typeof(void) ? EnclosedIn.Return : EnclosedIn.AvoidParens;
                                if (bodyIn == EnclosedIn.Return) sb.Append("return ");
                                FlatToCSharpString(ref tree, defaultBody, sb, bodyIn, ref ctx,
                                    caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                AppendFlatSemicolonOnce(sb, ref tree, defaultBody);
                            }
                        }
                        else
                        {
                            FlatToCSharpString(ref tree, defaultBody, sb, enclosedIn, ref ctx,
                                caseBodyIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            AppendFlatSemicolonOnce(sb, ref tree, defaultBody);
                            sb.NewLineIndent(caseBodyIndent).Append("break;");
                        }
                    }
                    return sb.NewLineIndent(lineIndent).Append('}');
                }

            case ExpressionType.TypeIs:
            case ExpressionType.TypeEqual:
                {
                    var typeOp = (Type)n.Obj;
                    sb.Append('(');
                    FlatToCSharpString(ref tree, n.ChildIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    if (nodeType == ExpressionType.TypeIs || (typeOp.IsSealed && !typeOp.IsArray))
                        sb.Append(" is ").Append(typeOp.ToCode(stripNamespace, printType));
                    else
                        sb.Append(".GetType() == typeof(").Append(typeOp.ToCode(stripNamespace, printType)).Append(')');
                    return sb.Append(')');
                }

            case ExpressionType.Coalesce:
                {
                    var left = n.ChildIdx;
                    var right = FlatNext(ref tree, left, idx);
                    FlatToCSharpExpression(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.Append(" ?? ");
                    FlatToCSharpExpression(ref tree, right, sb, EnclosedIn.ParensByDefault, ref ctx,
                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    return sb;
                }

            case ExpressionType.Throw:
                if (n.ChildCount == 0)
                    return sb.Append("throw");
                sb.Append("throw ");
                return FlatToCSharpString(ref tree, n.ChildIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);

            case ExpressionType.Dynamic:
            case ExpressionType.RuntimeVariables:
            case ExpressionType.DebugInfo:
            case ExpressionType.Quote:
                return sb.NewLineIndent(lineIndent).Append(NotSupportedExpression).Append(nodeType).NewLineIndent(lineIndent);

            default:
                {
                    var avoidParens = AvoidParens(enclosedIn);
                    // Unary nodes
                    if (n.ChildCount == 1)
                    {
                        var op = n.ChildIdx;
                        var opType = tree.Nodes.GetSurePresentRef(op).Type;
                        switch (nodeType)
                        {
                            case ExpressionType.ArrayLength:
                                return FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(".Length");

                            case ExpressionType.Not:
                                sb.Append(exprType == typeof(bool) || exprType == typeof(bool?) ? "!(" : "~(");
                                return FlatToCSharpString(ref tree, op, sb, enclosedIn, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(')');

                            case ExpressionType.Convert:
                            case ExpressionType.ConvertChecked:
                                if (exprType == opType || exprType == typeof(Enum) && opType.IsEnum)
                                    return FlatToCSharpExpression(ref tree, op, sb, EnclosedIn.AvoidParens, ref ctx,
                                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                sb.Append(avoidParens ? "(" : "((").Append(exprType.ToCode(stripNamespace, printType)).Append(')');
                                var opNode = tree.Nodes.GetSurePresentRef(op);
                                var opParens = opNode.ChildCount >= 2 && opNode.NodeType != ExpressionType.Call && opNode.NodeType != ExpressionType.New
                                    || opNode.NodeType.IsBlockLikeOrConditional() ? EnclosedIn.ParensByDefault : EnclosedIn.AvoidParens;
                                FlatToCSharpExpression(ref tree, op, sb, opParens, ref ctx,
                                    false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                return avoidParens ? sb : sb.Append(')');

                            case ExpressionType.Decrement:
                            case ExpressionType.Increment:
                                if (!avoidParens) sb.Append('(');
                                FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                sb.Append(nodeType == ExpressionType.Decrement ? " - 1" : " + 1");
                                return avoidParens ? sb : sb.Append(')');

                            case ExpressionType.Negate:
                            case ExpressionType.NegateChecked:
                            case ExpressionType.OnesComplement:
                            case ExpressionType.UnaryPlus:
                                if (!avoidParens) sb.Append('(');
                                sb.Append(nodeType == ExpressionType.OnesComplement ? '~' : nodeType == ExpressionType.UnaryPlus ? '+' : '-');
                                FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                return avoidParens ? sb : sb.Append(')');

                            case ExpressionType.PostIncrementAssign:
                            case ExpressionType.PreIncrementAssign:
                            case ExpressionType.PostDecrementAssign:
                            case ExpressionType.PreDecrementAssign:
                                if (!avoidParens) sb.Append('(');
                                if (nodeType == ExpressionType.PreIncrementAssign) sb.Append("++");
                                else if (nodeType == ExpressionType.PreDecrementAssign) sb.Append("--");
                                FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                if (nodeType == ExpressionType.PostIncrementAssign) sb.Append("++");
                                else if (nodeType == ExpressionType.PostDecrementAssign) sb.Append("--");
                                return avoidParens ? sb : sb.Append(')');

                            case ExpressionType.IsTrue:
                                return FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append("==true");

                            case ExpressionType.IsFalse:
                                return FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append("==false");

                            case ExpressionType.TypeAs:
                                if (!avoidParens) sb.Append('(');
                                var valueOp = opType.IsValueType;
                                if (valueOp) sb.Append("(object)(");
                                FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                if (valueOp) sb.Append(')');
                                sb.Append(" as ").Append(exprType.ToCode(stripNamespace, printType));
                                return avoidParens ? sb : sb.Append(')');

                            case ExpressionType.Unbox:
                                sb.Append(avoidParens ? "(" : "((").Append(exprType.ToCode(stripNamespace, printType)).Append(')');
                                FlatToCSharpString(ref tree, op, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                return avoidParens ? sb : sb.Append(')');
                        }
                    }

                    // Binary nodes
                    if (n.ChildCount >= 2)
                    {
                        var left = n.ChildIdx;
                        var right = FlatNext(ref tree, left, idx);
                        if (nodeType == ExpressionType.ArrayIndex)
                        {
                            if (containerIgnoresResult | enclosedIn == EnclosedIn.Block)
                                sb.Append("_ = ");
                            var arrInParens = tree.Nodes.GetSurePresentRef(left).NodeType != ExpressionType.Parameter;
                            if (arrInParens) sb.Append('(');
                            FlatToCSharpString(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            if (arrInParens) sb.Append(')');
                            sb.Append('[');
                            return FlatToCSharpString(ref tree, right, sb, EnclosedIn.ParensByDefault, ref ctx,
                                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(']');
                        }

                        if (nodeType.IsAssignNodeType())
                        {
                            if (tree.Nodes.GetSurePresentRef(right).NodeType == ExpressionType.Block)
                            {
                                sb.Append("// { The block result will be assigned to `");
                                FlatToCSharpString(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                                sb.Append('`');
                                FlatBlockToCSharpString(ref tree, right, sb, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, false, blockResultAssignmentIdx: idx);
                                return sb.NewLineIndent(lineIndent).Append("// } end of block assignment");
                            }

                            FlatToCSharpString(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                            if (nodeType == ExpressionType.PowerAssign)
                            {
                                sb.Append(" = System.Math.Pow(");
                                FlatToCSharpString(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(", ");
                                return FlatToCSharpString(ref tree, right, sb, EnclosedIn.ParensByDefault, ref ctx,
                                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(')');
                            }

                            sb.Append(OperatorToCSharpString(nodeType));
                            ref var ln = ref tree.Nodes.GetSurePresentRef(left);
                            if (ln.NodeType == ExpressionType.Parameter && ln.HasFlag(ExprTree.ParameterByRefFlag) &&
                                !FlatIsConstOrDefault(ref tree, right) && !IsFlatOut(ref tree, ln.ChildIdx, ref ctx))
                                sb.Append("ref ");
                            return FlatToCSharpExpression(ref tree, right, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        }

                        if (containerIgnoresResult | enclosedIn == EnclosedIn.Block)
                            sb.Append("_ = ");

                        if (nodeType == ExpressionType.Power)
                        {
                            sb.Append("System.Math.Pow(");
                            FlatToCSharpExpression(ref tree, left, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(", ");
                            return FlatToCSharpExpression(ref tree, right, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(')');
                        }

                        if (n.HasFlag(ExprTree.BinaryReferenceComparisonFlag))
                        {
                            if (nodeType == ExpressionType.NotEqual)
                                sb.Append('!');
                            sb.Append("object.ReferenceEquals(");
                            FlatToCSharpExpression(ref tree, left, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(", ");
                            return FlatToCSharpExpression(ref tree, right, sb, EnclosedIn.AvoidParens, ref ctx,
                                false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(')');
                        }

                        sb.AddParenIfNeeded('(', avoidParens);
                        FlatToCSharpExpression(ref tree, left, sb, EnclosedIn.ParensByDefault, ref ctx,
                            false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);

                        if (nodeType == ExpressionType.Equal)
                        {
                            ref var rn = ref tree.Nodes.GetSurePresentRef(right);
                            if (rn.NodeType == ExpressionType.Constant && rn.Type == typeof(bool) &&
                                rn.IsInlineConstant && rn.InlineValue != 0)
                                return sb.AddParenIfNeeded(')', avoidParens);
                            sb.Append(" == ");
                        }
                        else if (nodeType == ExpressionType.NotEqual)
                        {
                            ref var rn = ref tree.Nodes.GetSurePresentRef(right);
                            if (rn.NodeType == ExpressionType.Constant && rn.Type == typeof(bool) &&
                                rn.IsInlineConstant)
                                return (rn.InlineValue != 0 ? sb.Append(" == false") : sb).AddParenIfNeeded(')', avoidParens);
                            sb.Append(" != ");
                        }
                        else
                            sb.Append(OperatorToCSharpString(nodeType));

                        FlatToCSharpExpression(ref tree, right, sb, EnclosedIn.ParensByDefault, ref ctx,
                            false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        return avoidParens ? sb : sb.Append(')');
                    }

                    return sb.Append(NotSupportedExpression).Append(nodeType);
                }
        }
    }

    private static void FlatPrintTryPart(ref ExprTree tree, ushort partIdx, bool returnsValue, StringBuilder sb,
        ref FlatPrintContext ctx, int lineIndent, bool stripNamespace, Func<Type, string, string> printType,
        int indentSpaces, CodePrinter.ObjectToCode notRecognizedToCode)
    {
        var incIndent = lineIndent + indentSpaces;
        if (tree.Nodes.GetSurePresentRef(partIdx).NodeType == ExpressionType.Block)
            FlatBlockToCSharpString(ref tree, partIdx, sb, ref ctx,
                incIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: returnsValue);
        else
        {
            sb.NewLineIndent(incIndent);
            var isRet = returnsValue && FlatIsReturnable(ref tree, partIdx) &&
                !tree.Nodes.GetSurePresentRef(partIdx).NodeType.IsAssignNodeType();
            if (isRet) sb.Append("return ");
            else if (FlatNeedsDiscard(ref tree, partIdx)) sb.Append("_ = ");
            FlatToCSharpString(ref tree, partIdx, sb, EnclosedIn.AvoidParens, ref ctx,
                incIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            AppendFlatSemicolonOnce(sb, ref tree, partIdx);
        }
    }

    private static StringBuilder FlatToCSharpBlock(ref ExprTree tree, ushort idx, StringBuilder sb, ref FlatPrintContext ctx,
        int lineIndent, bool stripNamespace, Func<Type, string, string> printType, int indentSpaces, CodePrinter.ObjectToCode notRecognizedToCode)
    {
        sb.NewLineIndent(lineIndent).Append('{');
        if (tree.Nodes.GetSurePresentRef(idx).NodeType == ExpressionType.Block)
            FlatBlockToCSharpString(ref tree, idx, sb, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: false);
        else
        {
            sb.NewLineIndent(lineIndent + indentSpaces);
            if (FlatNeedsDiscard(ref tree, idx))
                sb.Append("_ = ");
            FlatToCSharpString(ref tree, idx, sb, EnclosedIn.ParensByDefault, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            AppendFlatSemicolonOnce(sb, ref tree, idx);
        }
        return sb.NewLineIndent(lineIndent).Append('}');
    }

    private static StringBuilder FlatToCSharpExpression(ref ExprTree tree, ushort idx, StringBuilder sb,
        EnclosedIn enclosedIn, ref FlatPrintContext ctx, bool newLineExpr, int lineIndent, bool stripNamespace,
        Func<Type, string, string> printType, int indentSpaces, CodePrinter.ObjectToCode notRecognizedToCode)
    {
        var nt = tree.Nodes.GetSurePresentRef(idx).NodeType;
        if (!nt.IsBracedBlockLike())
        {
            if (!newLineExpr)
                return FlatToCSharpString(ref tree, idx, sb, enclosedIn, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            sb.NewLineIndent(lineIndent);
            return FlatToCSharpString(ref tree, idx, sb, enclosedIn, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
        }

        InsertTopFFuncDefinitionOnce(sb);
        sb.NewLineIndent(lineIndent).Append("__f(() => {");
        if (nt == ExpressionType.Block)
            FlatBlockToCSharpString(ref tree, idx, sb, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: true);
        else
        {
            sb.NewLineIndent(lineIndent + indentSpaces);
            FlatToCSharpString(ref tree, idx, sb, EnclosedIn.LambdaBody, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
        }
        return sb.NewLineIndent(lineIndent).Append("})");
    }

    private static StringBuilder FlatBindingsToCSharpString(ref ExprTree tree, ushort firstBinding, ushort owner, int count,
        StringBuilder sb, EnclosedIn enclosedIn, ref FlatPrintContext ctx, int lineIndent, bool stripNamespace,
        Func<Type, string, string> printType, int indentSpaces, CodePrinter.ObjectToCode notRecognizedToCode)
    {
        var b = firstBinding;
        for (var i = 0; i < count && b != 0; ++i)
        {
            ref var bn = ref tree.Nodes.GetSurePresentRef(b);
            var member = (MemberInfo)bn.Obj;
            sb.NewLineIndent(lineIndent).Append(member.Name).Append(" = ");
            if (bn.Kind == ExprNodeKind.MemberAssignment)
                FlatToCSharpString(ref tree, bn.ChildIdx, sb, EnclosedIn.ParensByDefault, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            else if (bn.Kind == ExprNodeKind.MemberMemberBinding)
            {
                sb.Append('{');
                FlatBindingsToCSharpString(ref tree, bn.ChildIdx, b, bn.ChildCount, sb, enclosedIn, ref ctx,
                    lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                sb.NewLineIndent(lineIndent + indentSpaces).Append('}');
            }
            else if (bn.Kind == ExprNodeKind.MemberListBinding)
            {
                sb.Append('{');
                var ei = bn.ChildIdx;
                var eiCount = bn.ChildCount;
                for (var e = 0; e < eiCount && ei != 0; ++e)
                {
                    ref var ein = ref tree.Nodes.GetSurePresentRef(ei);
                    sb.NewLineIndent(lineIndent + indentSpaces);
                    var manyArgs = ein.ChildCount > 1;
                    if (manyArgs) sb.Append('(');
                    var a = ein.ChildIdx;
                    for (var k = 0; k < ein.ChildCount && a != 0; ++k)
                    {
                        if (k > 0) sb.Append(", ");
                        FlatToCSharpString(ref tree, a, sb, EnclosedIn.ParensByDefault, ref ctx,
                            lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                        a = FlatNext(ref tree, a, ei);
                    }
                    if (manyArgs) sb.Append(')');
                    if (e < eiCount - 1) sb.Append(',');
                    ei = FlatNext(ref tree, ei, b);
                }
                sb.NewLineIndent(lineIndent + indentSpaces).Append('}');
            }
            if (i < count - 1) sb.Append(',');
            b = FlatNext(ref tree, b, owner);
        }
        return sb;
    }

    private static StringBuilder FlatBlockToCSharpString(ref ExprTree tree, ushort blockIdx, StringBuilder sb,
        ref FlatPrintContext ctx, int lineIndent = 0, bool stripNamespace = false, Func<Type, string, string> printType = null,
        int indentSpaces = 4, CodePrinter.ObjectToCode notRecognizedToCode = null, bool inTheLastBlock = false,
        ushort blockResultAssignmentIdx = 0, bool containerIgnoresResult = false)
    {
        ref var bn = ref tree.Nodes.GetSurePresentRef(blockIdx);
        var blockType = bn.Type;
        var exprsIdx = bn.ChildIdx;
        ref var en = ref tree.Nodes.GetSurePresentRef(exprsIdx);
        var exprCount = en.ChildCount;
        var varCount = bn.ChildCount - 1;
        if (exprCount == 0) return sb;

        // AutoMapper-style single temp var reassignment compression
        if (varCount == 1 & exprCount == 2)
        {
            var st0 = en.ChildIdx;
            var st1 = FlatNext(ref tree, st0, exprsIdx);
            ref var s0 = ref tree.Nodes.GetSurePresentRef(st0);
            ref var s1 = ref tree.Nodes.GetSurePresentRef(st1);
            if (s0.NodeType == ExpressionType.Assign && s1.NodeType == ExpressionType.Assign)
            {
                var v0Id = tree.Nodes.GetSurePresentRef(FlatNext(ref tree, exprsIdx, blockIdx)).ChildIdx;
                var s0L = s0.ChildIdx;
                var s1L = s1.ChildIdx;
                var s1R = FlatNext(ref tree, s1L, st1);
                if (tree.Nodes.GetSurePresentRef(s0L).NodeType == ExpressionType.Parameter &&
                    tree.Nodes.GetSurePresentRef(s0L).ChildIdx == v0Id &&
                    tree.Nodes.GetSurePresentRef(s1R).NodeType == ExpressionType.Parameter &&
                    tree.Nodes.GetSurePresentRef(s1R).ChildIdx == v0Id)
                {
                    sb.NewLineIndent(lineIndent);
                    FlatToCSharpString(ref tree, s1L, sb, EnclosedIn.ParensByDefault, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    sb.Append(" = ");
                    FlatToCSharpExpression(ref tree, FlatNext(ref tree, s0L, st0), sb, EnclosedIn.AvoidParens, ref ctx,
                        false, lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                    return sb.AppendSemicolonOnce();
                }
            }
        }

        // Print variable declarations
        if (varCount > 0)
        {
            var v = FlatNext(ref tree, exprsIdx, blockIdx);
            for (var i = 0; i < varCount && v != 0; ++i)
            {
                ref var vn = ref tree.Nodes.GetSurePresentRef(v);
                sb.NewLineIndent(lineIndent);
                var vType = vn.Type;
                var vIsByRef = vn.HasFlag(ExprTree.ParameterByRefFlag);
                var vTypeCode = vType.ToCode(stripNamespace, printType);
                sb.Append(vTypeCode).Append(' ');
                var nameStart = sb.Length;
                AppendFlatName(sb, vn.ChildIdx, isLabel: false, (string)vn.Obj, vTypeCode, ref ctx, vIsByRef ? "__discard_init_by_ref" : null);
                var vNameStr = vIsByRef ? sb.ToString(nameStart, sb.Length - nameStart) : null;
                sb.Append(vType.IsValueType && !vType.IsNullable() ? " = default;" : " = null;");
                if (vIsByRef)
                {
                    sb.Append(" ref var ");
                    AppendFlatName(sb, vn.ChildIdx, isLabel: false, (string)vn.Obj, vTypeCode, ref ctx);
                    sb.Append(" = ref ").Append(vNameStr).Append(';');
                }
                v = FlatNext(ref tree, v, blockIdx);
            }
        }

        // Statements 0 .. exprCount - 2
        var cur = en.ChildIdx;
        for (var i = 0; i < exprCount - 1 && cur != 0; ++i)
        {
            var next = FlatNext(ref tree, cur, exprsIdx);
            ref var cn = ref tree.Nodes.GetSurePresentRef(cur);
            if (cn.NodeType == ExpressionType.Goto && (GotoExpressionKind)cn.Flags == GotoExpressionKind.Return &&
                next != 0 && tree.Nodes.GetSurePresentRef(next).NodeType == ExpressionType.Label &&
                tree.Nodes.GetSurePresentRef(tree.Nodes.GetSurePresentRef(next).ChildIdx).ChildIdx ==
                tree.Nodes.GetSurePresentRef(cn.ChildIdx).ChildIdx)
            {
                sb.NewLineIndent(lineIndent);
                var gtVal = cn.ChildCount > 1 ? FlatNext(ref tree, cn.ChildIdx, cur) : (ushort)0;
                if (gtVal == 0)
                    sb.Append("return;");
                else
                {
                    sb.Append("return ");
                    FlatToCSharpString(ref tree, gtVal, sb, EnclosedIn.Return, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).AppendSemicolonOnce();
                }
                return sb;
            }

            if (cn.NodeType == ExpressionType.Block)
                FlatBlockToCSharpString(ref tree, cur, sb, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock: false);
            else
            {
                sb.NewLineIndent(lineIndent);
                var needsDiscard = FlatNeedsDiscard(ref tree, cur);
                if (needsDiscard) sb.Append("_ = ");
                FlatToCSharpString(ref tree, cur, sb, EnclosedIn.Block, ref ctx,
                    lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                if (cn.NodeType.IsBlockLikeOrConditional())
                {
                    if (needsDiscard) sb.AppendSemicolonOnce();
                    sb.NewLineIndent(lineIndent);
                }
                else if (cn.NodeType != ExpressionType.Label & cn.NodeType != ExpressionType.Default)
                    sb.AppendSemicolonOnce();
            }
            cur = next;
        }

        var lastIdx = cur;
        ref var ln = ref tree.Nodes.GetSurePresentRef(lastIdx);
        if (ln.NodeType == ExpressionType.Default && ln.Type == typeof(void))
            return sb;

        if (ln.NodeType == ExpressionType.Block)
            return FlatBlockToCSharpString(ref tree, lastIdx, sb, ref ctx,
                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode, inTheLastBlock, blockResultAssignmentIdx);

        if (ln.NodeType == ExpressionType.Label)
        {
            FlatToCSharpString(ref tree, lastIdx, sb, EnclosedIn.Block, ref ctx,
                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            if (inTheLastBlock)
            {
                var labelDef = ln.ChildCount > 1 ? FlatNext(ref tree, ln.ChildIdx, lastIdx) : (ushort)0;
                if (labelDef != 0 &&
                    tree.Nodes.GetSurePresentRef(labelDef).NodeType != ExpressionType.Constant &&
                    tree.Nodes.GetSurePresentRef(labelDef).NodeType != ExpressionType.Default)
                {
                    sb.NewLineIndent(lineIndent).Append("return ");
                    FlatToCSharpString(ref tree, labelDef, sb, EnclosedIn.Return, ref ctx,
                        lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                }
                sb.AppendSemicolonOnce();
            }
            return sb;
        }

        sb.NewLineIndent(lineIndent);
        var enclosedIn = EnclosedIn.Block;
        var isBraceLike = ln.NodeType.IsBracedBlockLike();
        var isBlockAssign = ln.NodeType == ExpressionType.Assign &&
            tree.Nodes.GetSurePresentRef(FlatNext(ref tree, ln.ChildIdx, lastIdx)).NodeType == ExpressionType.Block;
        var isPowerAssign = false;
        if (blockResultAssignmentIdx != 0)
        {
            enclosedIn = EnclosedIn.AvoidParens;
            ref var bra = ref tree.Nodes.GetSurePresentRef(blockResultAssignmentIdx);
            var braLeft = bra.ChildIdx;
            FlatToCSharpString(ref tree, braLeft, sb, EnclosedIn.Block, ref ctx,
                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            if (bra.NodeType != ExpressionType.PowerAssign)
                sb.Append(OperatorToCSharpString(bra.NodeType));
            else
            {
                isPowerAssign = true;
                sb.Append(" = System.Math.Pow(");
                FlatToCSharpString(ref tree, braLeft, sb, EnclosedIn.Block, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode).Append(", ");
            }
        }
        else if (inTheLastBlock & !containerIgnoresResult && blockType != typeof(void) && ln.Type != typeof(void))
        {
            if (ln.NodeType != ExpressionType.Throw)
            {
                enclosedIn = EnclosedIn.Return;
                if (!isBraceLike && !isBlockAssign) sb.Append("return ");
            }
        }

        if (isBraceLike || ln.NodeType == ExpressionType.Default && ln.Type == typeof(void))
            FlatToCSharpString(ref tree, lastIdx, sb, enclosedIn, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
        else if (isBlockAssign)
        {
            FlatToCSharpString(ref tree, lastIdx, sb, enclosedIn, ref ctx,
                lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            if (enclosedIn == EnclosedIn.Return)
            {
                sb.NewLineIndent(lineIndent).Append("return ");
                FlatToCSharpString(ref tree, ln.ChildIdx, sb, EnclosedIn.Return, ref ctx,
                    lineIndent, stripNamespace, printType, indentSpaces, notRecognizedToCode);
                sb.AppendSemicolonOnce();
            }
        }
        else
        {
            FlatToCSharpString(ref tree, lastIdx, sb, enclosedIn, ref ctx,
                lineIndent + indentSpaces, stripNamespace, printType, indentSpaces, notRecognizedToCode);
            if (isPowerAssign) sb.Append(')');
            if (ln.NodeType != ExpressionType.Conditional || ln.Type != typeof(void))
                sb.AppendSemicolonOnce();
        }
        return sb;
    }

    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026", Justification = Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2067", Justification = Trimming.Message)]
    private static MethodInfo GetFlatDelegateInvokeMethod(Type delegateType) =>
        delegateType.FindDelegateInvokeMethod();
}
