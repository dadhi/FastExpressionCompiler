namespace FastExpressionCompiler.FlatExpression;

using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using FastExpressionCompiler.FlatExpression.ImTools;
using SysCatchBlock = System.Linq.Expressions.CatchBlock;
using SysElementInit = System.Linq.Expressions.ElementInit;
using SysExpr = System.Linq.Expressions.Expression;
using SysLabelTarget = System.Linq.Expressions.LabelTarget;
using SysMemberBinding = System.Linq.Expressions.MemberBinding;
using SysParameterExpression = System.Linq.Expressions.ParameterExpression;
using SysSwitchCase = System.Linq.Expressions.SwitchCase;
using ChildIdxs = FastExpressionCompiler.FlatExpression.ImTools.SmallList<ushort, FastExpressionCompiler.FlatExpression.ImTools.Stack8<ushort>, FastExpressionCompiler.FlatExpression.ImTools.NoArrayPool<ushort>>;

/// <summary>Kind if the node payload.</summary>
public enum ExprNodeKind : byte
{
    /// <summary>Represents a regular expression node.</summary>
    Expression = 0,
    /// <summary>Represents a switch case sub-node.</summary>
    SwitchCase,
    /// <summary>Represents a switch cases sub-node.</summary>
    SwitchCases,
    /// <summary>Represents a catch block payload.</summary>
    CatchBlock,
    /// <summary>Represents a label target payload.</summary>
    LabelTarget,
    /// <summary>Represents a member-assignment binding payload.</summary>
    MemberAssignment,
    /// <summary>Represents a nested member-binding payload.</summary>
    MemberMemberBinding,
    /// <summary>Represents a list-binding payload.</summary>
    MemberListBinding,
    /// <summary>Represents an element initializer payload.</summary>
    ElementInit,
    /// <summary>Represents an internal object-reference metadata node.</summary>
    ObjectReference,
    /// <summary>Expressions in Block as a separate sub-node Block child node, it has the same ExpressionType.Block but this kind.</summary>
    BlockExprs,
    /// <summary>Represents an internal pair of UInt16 values.</summary>
    UInt16Pair,
}

/// <summary>Stores one flat expression node and its child-link metadata in 24 bytes on 64-bit runtimes.
/// Size stays 24: two more bytes would pad the array stride to 32 and slow every collect/emit walk.
/// Arg identity is a stack list of declaration ids on CompilerContext, not a field here.</summary>
[StructLayout(LayoutKind.Explicit, Size = 24)]
public struct ExprNode
{
    // _meta layout (little-endian): bits [63:56]=FlagsAndKind | [55:48]=NodeType | [47:32]=NextIdx | [31:16]=ChildCount | [15:0]=ChildIdx
    private const int ChildCountShift = 16;
    private const uint ChildCountMask = 0xFFFF0000u;
    private const uint FirstChildIdxMask = 0xFFFFu;

    internal const byte ConstInlineFlag = 1;
    internal const byte ConstClosureFlag = 2;
    private const ulong InlineConstantMeta =
        ((ulong)(byte)ExpressionType.Constant << 48) | ((ulong)(ConstInlineFlag << 4) << 56);

    /// <summary>Gets or sets the runtime type of the represented node.</summary>
    [FieldOffset(0)]
    public Type Type;

    /// <summary>Gets or sets the runtime payload associated with the node.</summary>
    [FieldOffset(8)]
    public object Obj;

    [FieldOffset(16)]
    private ulong _meta;

    /// <summary>ChildCount(16b) | ChildIdx(16b) or raw 32-bit inline constant value.</summary>
    [FieldOffset(16)]
    private uint _child;

    /// <summary>Index of the next sibling node if any.</summary>
    [FieldOffset(20)]
    public ushort NextIdx;

    [FieldOffset(22)]
    private byte _nodeType;

    /// <summary>4bits:Flags|4bits:Kind</summary>
    [FieldOffset(23)]
    public byte FlagsAndKind;

    /// <summary>Gets the expression kind encoded for this node.</summary>
    public ExpressionType NodeType => (ExpressionType)_nodeType;

    /// <summary>Gets the payload classification for this node.</summary>
    public ExprNodeKind Kind => (ExprNodeKind)(FlagsAndKind & 0b1111);

    internal byte Flags => (byte)(FlagsAndKind >> 4);

    /// <summary>True when a Constant node stores a small primitive/enum value inline in <see cref="InlineValue"/>.</summary>
    internal bool IsInlineConstant
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (FlagsAndKind & (ConstInlineFlag << 4)) != 0;
    }

    /// <summary>True when a Constant node references an entry in <see cref="ExprTree.ClosureConstants"/> via <see cref="ChildIdx"/>.</summary>
    internal bool IsClosureConstant
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (FlagsAndKind & (ConstClosureFlag << 4)) != 0;
    }

    /// <summary>Gets the number of direct children linked from this node.</summary>
    public ushort ChildCount => (ushort)(_child >> ChildCountShift);

    /// <summary>Gets the first child idx or an auxiliary payload idx (parameter/label id, closure constant idx).</summary>
    public ushort ChildIdx => (ushort)(_child & FirstChildIdxMask);

    /// <summary>Gets the raw 32-bit value for inline primitive constants. Only valid when <see cref="IsInlineConstant"/> is true.</summary>
    internal uint InlineValue => _child;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Set(ref ExprNode n, ExpressionType nodeType, Type type, object obj = null)
    {
        n.Type = type;
        n.Obj = obj;
        n._meta = (ulong)(byte)nodeType << 48;
    }

    /// <summary>Sets the child-link metadata for the node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetChildrenInfo(ushort childCount, ushort childIdx) => _child = ((uint)childCount << ChildCountShift) | childIdx;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Set(ref ExprNode n, ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind,
        ushort childIdx = 0, ushort childCount = 0, ushort nextIdx = 0)
    {
        n.Type = type;
        n.Obj = obj;
        n._meta = childIdx
            | ((ulong)childCount << 16)
            | ((ulong)nextIdx << 32)
            | ((ulong)(byte)nodeType << 48)
            | ((ulong)(byte)((flags << 4) | ((byte)kind & 0b1111)) << 56);
    }

    /// <summary>Constructs an inline primitive constant node (<see cref="Obj"/> is null, <see cref="ConstInlineFlag"/> is set).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Set(ref ExprNode n, Type type, uint inlineValue)
    {
        n.Type = type;
        n.Obj = null;
        n._meta = inlineValue | InlineConstantMeta;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Is(ExprNodeKind kind) => Kind == kind;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool RequiresInlineConstantStorage(Type type, object obj, ExpressionType nodeType) =>
        nodeType == ExpressionType.Constant && obj != null &&
        (type.IsEnum
            ? IsSmallPrimitive(Type.GetTypeCode(Enum.GetUnderlyingType(type)))
            : type.IsPrimitive && IsSmallPrimitive(Type.GetTypeCode(type)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSmallPrimitive(TypeCode tc) =>
        tc == TypeCode.Boolean || tc == TypeCode.Byte || tc == TypeCode.SByte ||
        tc == TypeCode.Char || tc == TypeCode.Int16 || tc == TypeCode.UInt16 ||
        tc == TypeCode.Int32 || tc == TypeCode.UInt32 || tc == TypeCode.Single;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool HasFlag(byte flag) => (Flags & flag) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool HasSameShapeExceptChildIdx(ref ExprNode other) =>
        Type == other.Type && NodeType == other.NodeType && FlagsAndKind == other.FlagsAndKind &&
        (_child & ChildCountMask) == (other._child & ChildCountMask);
}

/// <summary>Lambda index that still knows <typeparamref name="TDelegate"/>.</summary>
public readonly struct LambdaIdx<TDelegate> where TDelegate : Delegate
{
    /// <summary>The lambda node index.</summary>
    public readonly ushort Idx;
    /// <summary>Creates the index.</summary>
    public LambdaIdx(ushort idx) => Idx = idx;
    /// <summary>The index, for a factory that takes <see cref="ushort"/>.</summary>
    public static implicit operator ushort(LambdaIdx<TDelegate> idx) => idx.Idx;
    /// <summary>Implicitly converts to untyped <see cref="LambdaNodeIdx"/>.</summary>
    public static implicit operator LambdaNodeIdx(LambdaIdx<TDelegate> idx) => new(idx.Idx);
}

/// <summary>Untyped lambda node index.</summary>
public readonly struct LambdaNodeIdx
{
    /// <summary>The lambda node index.</summary>
    public readonly ushort Idx;
    /// <summary>Creates the index.</summary>
    public LambdaNodeIdx(ushort idx) => Idx = idx;
    /// <summary>The index, for a factory that takes <see cref="ushort"/>.</summary>
    public static implicit operator ushort(LambdaNodeIdx idx) => idx.Idx;
}

/// <summary>Contiguous 1-based flat node storage: 32 inline nodes, spilling to a single contiguous array.</summary>
public struct ExprNodes
{
    internal const int InlineCapacity = 32;

    [InlineArray(InlineCapacity)]
    private struct Inline32
    {
        private ExprNode _0;
    }

    private Inline32 _inline;
    private ExprNode[] _heap;
    private int _count;

    /// <summary>Gets the number of stored nodes (valid handles are <c>1..Count</c>; <c>0</c> means absent).</summary>
    public readonly int Count => _count;

    /// <summary>Resets node storage for reuse without clearing the inline buffer.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset()
    {
        _count = 0;
        _heap = null;
    }

    /// <summary>Gets a reference to slot 0 (handle 1) of the active contiguous backing store.</summary>
    [UnscopedRef]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref ExprNode GetBaseRef()
    {
        var heap = _heap;
        return ref heap == null
            ? ref _inline[0]
            : ref MemoryMarshal.GetArrayDataReference(heap);
    }

    /// <summary>Returns a contiguous read-only span of all live nodes (index <c>i</c> corresponds to handle <c>i + 1</c>).</summary>
    [UnscopedRef]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ReadOnlySpan<ExprNode> AsSpan()
    {
        var heap = _heap;
        return heap == null
            ? ((ReadOnlySpan<ExprNode>)_inline).Slice(0, _count)
            : new ReadOnlySpan<ExprNode>(heap, 0, _count);
    }

    /// <summary>Gets a reference to the node for a valid 1-based handle (<c>1..Count</c>).</summary>
    [UnscopedRef]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref ExprNode GetSurePresentRef(int idx)
    {
        Debug.Assert((uint)(idx - 1) < (uint)_count);
        var heap = _heap;
        if (heap == null)
            return ref Unsafe.Add(ref _inline[0], idx - 1);
        return ref GetHeapRef(heap, idx);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ref ExprNode GetHeapRef(ExprNode[] heap, int idx) =>
        ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(heap), idx - 1);

    /// <summary>Gets or sets the node for a valid 1-based handle (<c>1..Count</c>).</summary>
    public ExprNode this[int idx]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly get
        {
            if ((uint)(idx - 1) >= (uint)_count)
                throw new ArgumentOutOfRangeException(nameof(idx));
            var heap = _heap;
            return heap == null
                ? _inline[idx - 1]
                : heap[idx - 1];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set
        {
            if ((uint)(idx - 1) >= (uint)_count)
                throw new ArgumentOutOfRangeException(nameof(idx));
            GetSurePresentRef(idx) = value;
        }
    }

    /// <summary>Appends a node slot and returns a reference to it along with its 1-based handle (<c>1..ushort.MaxValue</c>).</summary>
    [UnscopedRef]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref ExprNode AddDefaultAndGetRef(out ushort idx)
    {
        var slot = _count;
        if ((uint)slot < InlineCapacity)
        {
            var next = slot + 1;
            _count = next;
            idx = (ushort)next;
            return ref Unsafe.Add(ref _inline[0], slot);
        }
        ref var node = ref AddDefaultSlow(slot);
        idx = (ushort)_count;
        return ref node;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ref ExprNode AddDefaultSlow(int slot)
    {
        if (slot >= ushort.MaxValue)
            throw new OverflowException($"Flat expression tree exceeded the maximum of {ushort.MaxValue} nodes.");
        var heap = _heap;
        if (heap == null)
        {
            heap = new ExprNode[InlineCapacity * 2];
            ((ReadOnlySpan<ExprNode>)_inline).CopyTo(heap);
            _heap = heap;
        }
        else if (slot == heap.Length)
        {
            var nextCap = heap.Length << 1;
            if (nextCap > ushort.MaxValue)
                nextCap = ushort.MaxValue;
            Array.Resize(ref heap, nextCap);
            _heap = heap;
        }
        _count = slot + 1;
        return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(heap), slot);
    }
}

/// <summary>Stores an expression tree as flat nodes plus separate closure constants.</summary>
public partial struct ExprTree : IEquatable<ExprTree>
{
    internal const byte ParameterByRefFlag = 1;
    internal const byte BinaryLiftedToNullFlag = 1;
    internal const byte BinaryLiftedFlag = 2;
    internal const byte BinaryReferenceComparisonFlag = 4;
    internal const byte LoopHasBreakFlag = 1;
    internal const byte LoopHasContinueFlag = 2;
    internal const byte CatchHasVariableFlag = 1;
    internal const byte CatchHasFilterFlag = 2;
    internal const byte TryFaultFlag = 1;
    internal const byte TryHasFinallyFlag = 2;
    internal const byte SwitchHasDefaultFlag = 1;

    // Right-by-construction tree summary flags packed in the 4 bytes after RootIdx (zero ExprTree growth).
    internal const ushort TreeFlagHasLambda = 1 << 0;
    internal const ushort TreeFlagHasNestedLambda = 1 << 1;
    internal const ushort TreeFlagHasControlFlow = 1 << 2; // Block, Try, Loop, Goto, Label, Invoke, Switch
    internal const ushort TreeFlagHasUnsupported = 1 << 3; // Dynamic, RuntimeVariables, Extension, Quote
    internal const ushort TreeFlagHasStringLengthFold = 1 << 4; // string.Length member access may fold a closure string constant
    internal const ushort TreeFlagHasDupClosureConst = 1 << 5; // duplicate closure constant or cloned subtree
    internal const ushort TreeFlagNeedsFullCollect = TreeFlagHasNestedLambda | TreeFlagHasControlFlow | TreeFlagHasUnsupported;

    private static readonly PropertyInfo _stringLengthProperty = typeof(string).GetProperty(nameof(string.Length));

    /// <summary>Gets or sets the root node idx.</summary>
    public int RootIdx;

    internal ushort _treeFlags;
    internal ushort _paramDeclCount;

    /// <summary>Gets or sets the flat node storage (1-based handles: <c>1..Nodes.Count</c>, <c>0</c> = absent).</summary>
    public ExprNodes Nodes;

    /// <summary>Unique closure-bound constants, classified at Constant() (deduped by ref).
    /// Collect copies hits into the current lambda; do not dump this list into the root (nested would over-close).</summary>
    public SmallList<object, Stack4<object>, NoArrayPool<object>> ClosureConstants;

    /// <summary>Resets the tree for reuse without zeroing the full inline node buffer (all written node slots overwrite all 24 bytes).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset()
    {
        Nodes.Reset();
        ClosureConstants.Count = 0;
        RootIdx = 0;
        _treeFlags = 0;
        _paramDeclCount = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort AddNode(ExpressionType nodeType, Type type, object obj = null)
    {
        ExprNode.Set(ref Nodes.AddDefaultAndGetRef(out var idx), nodeType, type, obj);
        return idx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort AddNode(ExpressionType nodeType, Type type, object obj, byte flags = 0, ExprNodeKind kind = default,
        ushort childIdx = 0, ushort childCount = 0)
    {
        ExprNode.Set(ref Nodes.AddDefaultAndGetRef(out var idx), nodeType, type, obj, flags, kind, childIdx, childCount);
        return idx;
    }

    /// <summary>Adds a parameter node and returns its idx.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Parameter(Type type, string name = null)
    {
        ++_paramDeclCount;
        return ParameterWithId(type, name, 0);
    }

    /// <summary>id is the index of the parameter declaration node set as its child index (0 assigns this node's own idx).
    /// Stores the non-ByRef element type in Type and sets ParameterByRefFlag when by-ref, matching System/Light.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort ParameterWithId(Type type, string name, ushort id, bool isByRef = false)
    {
        if (type.IsByRef)
        {
            isByRef = true;
            type = type.GetElementType();
        }
        ref var n = ref Nodes.AddDefaultAndGetRef(out var idx);
        ExprNode.Set(ref n, ExpressionType.Parameter, type, name, isByRef ? ParameterByRefFlag : (byte)0, default, childIdx: id != 0 ? id : idx);
        return idx;
    }

    /// <summary>Adds a typed parameter node and returns its idx.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ParameterOf<T>(string name = null)
    {
        ++_paramDeclCount;
        ref var n = ref Nodes.AddDefaultAndGetRef(out var id);
        ExprNode.Set(ref n, ExpressionType.Parameter, typeof(T), name, 0, default, childIdx: id);
        return id;
    }

    /// <summary>Adds a variable node and returns its idx.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Variable(Type type, string name = null) => Parameter(type, name);

    /// <summary>Adds a default-value node and returns its idx.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Default(Type type) => AddNode(ExpressionType.Default, type);

    /// <summary>Adds a constant node with an explicit constant type.</summary>
    public ushort Constant(object value, Type type)
    {
        if (value == null)
            return AddNode(ExpressionType.Constant, type, value);

        if (type.IsEnum)
        {
            if (!ExprNode.IsSmallPrimitive(Type.GetTypeCode(Enum.GetUnderlyingType(type))))
                return AddNode(ExpressionType.Constant, type, value);
            ref var n = ref Nodes.AddDefaultAndGetRef(out var idx);
            ExprNode.Set(ref n, type, unchecked((uint)System.Convert.ToInt64(value)));
            return idx;
        }

        if (type.IsPrimitive)
        {
            var tc = Type.GetTypeCode(type);
            if (!ExprNode.IsSmallPrimitive(tc))
                return AddNode(ExpressionType.Constant, type, value);
            var inline = tc switch
            {
                TypeCode.Boolean => (bool)value ? 1u : 0u,
                TypeCode.Byte => (byte)value,
                TypeCode.SByte => (uint)(byte)(sbyte)value,
                TypeCode.Char => (char)value,
                TypeCode.Int16 => (uint)(ushort)(short)value,
                TypeCode.UInt16 => (ushort)value,
                TypeCode.Int32 => (uint)(int)value,
                TypeCode.UInt32 => (uint)value,
                TypeCode.Single => BitConverter.SingleToUInt32Bits((float)value),
                _ => FlatExpressionThrow.UnsupportedInlineConstantType<uint>(value, tc)
            };
            ref var n = ref Nodes.AddDefaultAndGetRef(out var idx);
            ExprNode.Set(ref n, type, inline);
            return idx;
        }

        // Nullable value-type constant (e.g., Constant(42, typeof(int?))) can be emitted inline without closure.
        var valueType = value.GetType();
        if (type.IsValueType && (valueType.IsPrimitive || valueType.IsEnum || value is decimal))
            return AddNode(ExpressionType.Constant, type, value);

        // ldstr / ldtoken / decimal — not closure. Non-interned strings, TypeDelegator, boxed identity go to ClosureConstants.
        if (value is decimal && type.IsValueType ||
            value is string text && ReferenceEquals(string.IsInterned(text), text) ||
            value is Type && valueType == typeof(object).GetType())
            return AddNode(ExpressionType.Constant, type, value);

        return AddClosureConstant(value, type);
    }

    ushort AddClosureConstant(object value, Type type)
    {
        var i = ClosureConstants.Count - 1;
        while (i != -1 && !ReferenceEquals(ClosureConstants.GetSurePresentRef(i), value))
            --i;
        int cidx;
        if (i == -1)
            cidx = ClosureConstants.Add(value);
        else
        {
            cidx = i;
            _treeFlags |= TreeFlagHasDupClosureConst;
        }
        return AddNode(ExpressionType.Constant, type, null, ExprNode.ConstClosureFlag, childIdx: checked((ushort)cidx));
    }

    /// <summary>Adds a constant node using the runtime type of the supplied value.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Constant(object value) => Constant(value, value?.GetType() ?? typeof(object));

    /// <summary>Adds a null constant node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ConstantNull(Type type = null) => AddNode(ExpressionType.Constant, type ?? typeof(object));

    /// <summary>Adds a typed null constant node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ConstantNull<T>() => AddNode(ExpressionType.Constant, typeof(T));

    /// <summary>Adds a <see cref="bool"/> constant node without boxing.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Constant(bool value)
    {
        ref var n = ref Nodes.AddDefaultAndGetRef(out var idx);
        ExprNode.Set(ref n, typeof(bool), value ? 1u : 0u);
        return idx;
    }

    /// <summary>Adds an empty (<see cref="void"/> default) node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Empty() => AddNode(ExpressionType.Default, typeof(void));

    /// <summary>Adds an <see cref="int"/> constant node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ConstantInt(int value)
    {
        ref var n = ref Nodes.AddDefaultAndGetRef(out var idx);
        ExprNode.Set(ref n, typeof(int), unchecked((uint)value));
        return idx;
    }

    /// <summary>Adds a typed constant node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ConstantOf<T>(T value) => Constant(value, typeof(T));

    /// <summary>Adds a constructor-call node for the specified constructor.</summary>
    /// <param name="ctor">The constructor to represent.</param>
    /// <returns>The node index of the added constructor-call node.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort New(ConstructorInfo ctor) => AddNode(ExpressionType.New, ctor.DeclaringType, ctor);

    /// <summary>Adds a parameterless <c>new</c> node for the specified type.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort New(Type type)
    {
        if (type.IsValueType)
            return AddNode(ExpressionType.New, type);

        foreach (var ctor in type.GetConstructors())
            if (ctor.GetParameters().Length == 0)
                return New(ctor);

        throw new ArgumentException($"The type {type} is missing the default constructor");
    }

    /// <summary>Prepares a non-zero child and links its <see cref="ExprNode.NextIdx"/> directly to <paramref name="nextIdx"/>.
    /// Clones when already linked (<see cref="ExprNode.NextIdx"/> != 0) or when the node is a
    /// <see cref="ExpressionType.Parameter"/> (each attach is a distinct usage/def slot).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort MayBeCloneChildForOwner(ushort childIdx, ushort nextIdx)
    {
        Debug.Assert(childIdx != 0);
        Debug.Assert(nextIdx != 0);
        ref var childRef = ref Nodes.GetSurePresentRef(childIdx);
        if (childRef.NextIdx != 0 || childRef.NodeType == ExpressionType.Parameter)
            return CloneChildForOwner(childIdx, nextIdx);
        childRef.NextIdx = nextIdx;
        return childIdx;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ushort CloneChildForOwner(ushort childIdx, ushort nextIdx)
    {
        ref var childRef = ref Nodes.GetSurePresentRef(childIdx);
        if (childRef.NextIdx != 0 && ClosureConstants.Count != 0)
            _treeFlags |= TreeFlagHasDupClosureConst;
        ExprNode childCopy = childRef;
        ref var dst = ref Nodes.AddDefaultAndGetRef(out var idx);
        dst = childCopy;
        dst.NextIdx = nextIdx;
        return idx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithOneChild(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0)
    {
        if (ch0 == 0)
            return AddNode(nodeType, type, obj, flags, kind);
        ref var ownerRef = ref Nodes.AddDefaultAndGetRef(out var ownerIdx);
        ref var ch0Ref = ref Nodes.GetSurePresentRef(ch0);
        if (ch0Ref.NextIdx == 0 && ch0Ref.NodeType != ExpressionType.Parameter)
        {
            ch0Ref.NextIdx = ownerIdx;
            ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind, childIdx: ch0, childCount: 1);
            return ownerIdx;
        }
        ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind);
        return FinishOneChildSlow(ownerIdx, ch0);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ushort FinishOneChildSlow(ushort ownerIdx, ushort ch0)
    {
        var child = CloneChildForOwner(ch0, ownerIdx);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(1, child);
        return ownerIdx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithTwoNonZeroChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0, ushort ch1)
    {
        ref var ownerRef = ref Nodes.AddDefaultAndGetRef(out var ownerIdx);
        ref var baseRef = ref Nodes.GetBaseRef();
        ref var ch1Ref = ref Unsafe.Add(ref baseRef, ch1 - 1);
        ref var ch0Ref = ref Unsafe.Add(ref baseRef, ch0 - 1);
        if (ch0 != ch1 && (ch1Ref.NextIdx | ch0Ref.NextIdx) == 0 &&
            ch1Ref.NodeType != ExpressionType.Parameter && ch0Ref.NodeType != ExpressionType.Parameter)
        {
            ch1Ref.NextIdx = ownerIdx;
            ch0Ref.NextIdx = ch1;
            ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind, childIdx: ch0, childCount: 2);
            return ownerIdx;
        }
        ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind);
        return FinishTwoChildrenSlow(ownerIdx, ch0, ch1);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ushort FinishTwoChildrenSlow(ushort ownerIdx, ushort ch0, ushort ch1)
    {
        var c1 = MayBeCloneChildForOwner(ch1, ownerIdx);
        var c0 = MayBeCloneChildForOwner(ch0, c1);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(2, c0);
        return ownerIdx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithThreeNonZeroChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0, ushort ch1, ushort ch2)
    {
        ref var ownerRef = ref Nodes.AddDefaultAndGetRef(out var ownerIdx);
        ref var baseRef = ref Nodes.GetBaseRef();
        ref var ch2Ref = ref Unsafe.Add(ref baseRef, ch2 - 1);
        ref var ch1Ref = ref Unsafe.Add(ref baseRef, ch1 - 1);
        ref var ch0Ref = ref Unsafe.Add(ref baseRef, ch0 - 1);
        if (ch0 != ch1 && ch1 != ch2 && ch0 != ch2 &&
            (ch2Ref.NextIdx | ch1Ref.NextIdx | ch0Ref.NextIdx) == 0 &&
            ch2Ref.NodeType != ExpressionType.Parameter &&
            ch1Ref.NodeType != ExpressionType.Parameter &&
            ch0Ref.NodeType != ExpressionType.Parameter)
        {
            ch2Ref.NextIdx = ownerIdx;
            ch1Ref.NextIdx = ch2;
            ch0Ref.NextIdx = ch1;
            ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind, childIdx: ch0, childCount: 3);
            return ownerIdx;
        }
        ExprNode.Set(ref ownerRef, nodeType, type, obj, flags, kind);
        return FinishThreeChildrenSlow(ownerIdx, ch0, ch1, ch2);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ushort FinishThreeChildrenSlow(ushort ownerIdx, ushort ch0, ushort ch1, ushort ch2)
    {
        var c2 = MayBeCloneChildForOwner(ch2, ownerIdx);
        var c1 = MayBeCloneChildForOwner(ch1, c2);
        var c0 = MayBeCloneChildForOwner(ch0, c1);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(3, c0);
        return ownerIdx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithTwoChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0, ushort ch1) =>
        WithThreeChildren(nodeType, type, obj, flags, kind, ch0, ch1, 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithThreeChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0, ushort ch1, ushort ch2)
    {
        var ownerIdx = AddNode(nodeType, type, obj, flags, kind);
        var next = ownerIdx;
        ushort count = 0;
        if (ch2 != 0) { next = MayBeCloneChildForOwner(ch2, next); ++count; }
        if (ch1 != 0) { next = MayBeCloneChildForOwner(ch1, next); ++count; }
        if (ch0 != 0) { next = MayBeCloneChildForOwner(ch0, next); ++count; }
        if (count != 0)
            Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(count, next);
        return ownerIdx;
    }

    private ushort WithOneOrMoreChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, ushort ch0, ReadOnlySpan<ushort> more)
    {
        var ownerIdx = AddNode(nodeType, type, obj, flags, kind);
        var next = ownerIdx;
        for (var i = more.Length - 1; i >= 0; --i)
            next = MayBeCloneChildForOwner(more[i], next);
        var first = MayBeCloneChildForOwner(ch0, next);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(checked((ushort)(more.Length + 1)), first);
        return ownerIdx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort WithChildren(ExpressionType nodeType, Type type, object obj, byte flags, ExprNodeKind kind, params ReadOnlySpan<ushort> children)
    {
        var ownerIdx = AddNode(nodeType, type, obj, flags, kind);
        if (children.Length == 0)
            return ownerIdx;
        var next = ownerIdx;
        for (var i = children.Length - 1; i >= 0; --i)
            next = MayBeCloneChildForOwner(children[i], next);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(checked((ushort)children.Length), next);
        return ownerIdx;
    }

    /// <summary>Adds a constructor call node with 1 argument.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort New(ConstructorInfo ctor, ushort arg0) =>
        WithOneChild(ExpressionType.New, ctor.DeclaringType, ctor, default, default, arg0);

    /// <summary>Adds a constructor call node with 2 arguments.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort New(ConstructorInfo ctor, ushort arg0, ushort arg1) =>
        WithTwoNonZeroChildren(ExpressionType.New, ctor.DeclaringType, ctor, default, default, arg0, arg1);

    /// <summary>Adds a constructor call node with 3 arguments.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort New(ConstructorInfo ctor, ushort arg0, ushort arg1, ushort arg2) =>
        WithThreeNonZeroChildren(ExpressionType.New, ctor.DeclaringType, ctor, default, default, arg0, arg1, arg2);

    /// <summary>Adds a constructor call node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort New(ConstructorInfo ctor, params ReadOnlySpan<ushort> args) =>
        WithChildren(ExpressionType.New, ctor.DeclaringType, ctor, default, default, args);

    /// <summary>Adds an array initialization node with 1 element.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NewArrayInit(Type elementType, ushort el0) =>
        WithOneChild(ExpressionType.NewArrayInit, elementType.MakeArrayType(), null, default, default, el0);

    /// <summary>Adds an array initialization node with 2 elements.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NewArrayInit(Type elementType, ushort el0, ushort el1) =>
        WithTwoNonZeroChildren(ExpressionType.NewArrayInit, elementType.MakeArrayType(), null, default, default, el0, el1);

    /// <summary>Adds an array initialization node with 3 elements.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NewArrayInit(Type elementType, ushort el0, ushort el1, ushort el2) =>
        WithThreeNonZeroChildren(ExpressionType.NewArrayInit, elementType.MakeArrayType(), null, default, default, el0, el1, el2);

    /// <summary>Adds an array initialization node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NewArrayInit(Type elementType, params ReadOnlySpan<ushort> expressions) =>
        WithChildren(ExpressionType.NewArrayInit, elementType.MakeArrayType(), null, default, default, expressions);

    /// <summary>Adds an array-bounds node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NewArrayBounds(Type elementType, params ReadOnlySpan<ushort> bounds) =>
        WithChildren(ExpressionType.NewArrayBounds, bounds.Length == 1 ? elementType.MakeArrayType() : elementType.MakeArrayType(bounds.Length), null, default, default, bounds);

    /// <summary>Adds an invocation node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Invoke(ushort expr, params ReadOnlySpan<ushort> args)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        var targetType = Nodes.GetSurePresentRef(expr).Type;
        var returnType = GetDelegateReturnType(targetType) ?? targetType;
        return WithOneOrMoreChildren(ExpressionType.Invoke, returnType, null, default, default, expr, args);
    }

    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026", Justification = Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2067", Justification = Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2072", Justification = Trimming.Message)]
    private static Type GetDelegateReturnType(Type targetType) =>
        (targetType.FindDelegateInvokeMethod()
            ?? targetType.FindExpressionCompileMethod()?.ReturnType.FindDelegateInvokeMethod())?.ReturnType;

    /// <summary>Adds a static-call node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Call(MethodInfo method, params ReadOnlySpan<ushort> args) =>
        args.Length == 0
            ? AddNode(ExpressionType.Call, method.ReturnType, method)
            : WithChildren(ExpressionType.Call, method.ReturnType, method, default, default, args);

    /// <summary>Adds an instance-call node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Call(ushort instance, MethodInfo method, params ReadOnlySpan<ushort> args) =>
        WithOneOrMoreChildren(ExpressionType.Call, method.ReturnType, method, default, default, instance, args);

    /// <summary>Adds a static-call node resolving the method by name, optional type arguments, and argument types.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Call(Type type, string methodName, Type[] typeArguments, params ReadOnlySpan<ushort> args) =>
        Call(FindMethod(type, methodName, typeArguments, args, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy), args);

    /// <summary>Adds an instance-call node resolving the method by name, optional type arguments, and argument types.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Call(ushort instance, string methodName, Type[] typeArguments, params ReadOnlySpan<ushort> args) =>
        Call(instance, FindMethod(Nodes.GetSurePresentRef(instance).Type, methodName, typeArguments, args, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), args);

    [RequiresUnreferencedCode(Trimming.Message)]
    private MethodInfo FindMethod(Type type, string name, Type[] typeArgs, ReadOnlySpan<ushort> args, BindingFlags flags)
    {
        var argCount = args.Length;
        var argTypes = argCount == 0 ? Type.EmptyTypes : new Type[argCount];
        for (var i = 0; i < argCount; ++i)
            argTypes[i] = Nodes.GetSurePresentRef(args[i]).Type;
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
            if (ps.Length != argCount) continue;
            var ok = true;
            for (var i = 0; i < argCount; ++i)
            {
                var pt = ps[i].ParameterType;
                if (pt.IsByRef) pt = pt.GetElementType();
                if (!pt.IsAssignableFrom(argTypes[i])) { ok = false; break; }
            }
            if (ok) return candidate;
        }
        throw new InvalidOperationException($"Cannot find method {type}.{name}({string.Join(", ", (object[])argTypes)})");
    }

    /// <summary>Adds a field or property access node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MakeMemberAccess(MemberInfo member) =>
        AddNode(ExpressionType.MemberAccess, GetMemberType(member), member);

    /// <summary>Adds a member-access node for the specified member on a supplied instance target.</summary>
    /// <param name="instance">The node index representing the instance target.</param>
    /// <param name="member">The member to access.</param>
    /// <returns>The node index of the added member-access node.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MakeMemberAccess(ushort instance, MemberInfo member)
    {
        if (ReferenceEquals(member, _stringLengthProperty))
            _treeFlags |= TreeFlagHasStringLengthFold;
        return WithOneChild(ExpressionType.MemberAccess, GetMemberType(member), member, default, default, instance);
    }

    /// <summary>Adds a field-access node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Field(FieldInfo field) => MakeMemberAccess(field);

    /// <summary>Adds a field-access node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Field(ushort instance, FieldInfo field) => MakeMemberAccess(instance, field);

    /// <summary>Adds an instance field-access node by field name.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Field(ushort instance, string fieldName)
    {
        var t = Nodes.GetSurePresentRef(instance).Type;
        return MakeMemberAccess(instance, t.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new ArgumentException($"Field '{fieldName}' not found on type '{t}'."));
    }

    /// <summary>Adds a static field-access node by declaring type and field name.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Field(Type type, string fieldName) =>
        MakeMemberAccess(type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)
            ?? throw new ArgumentException($"Static field '{fieldName}' not found on type '{type}'."));

    /// <summary>Adds a static property-access node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Property(PropertyInfo prop) => MakeMemberAccess(prop);

    /// <summary>Adds a property-access node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Property(ushort instance, PropertyInfo prop) => MakeMemberAccess(instance, prop);

    /// <summary>Adds an instance property-access node by property name.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Property(ushort instance, string propertyName)
    {
        var t = Nodes.GetSurePresentRef(instance).Type;
        return MakeMemberAccess(instance, t.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new ArgumentException($"Property '{propertyName}' not found on type '{t}'."));
    }

    /// <summary>Adds a static property-access node by declaring type and property name.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Property(Type type, string propertyName) =>
        MakeMemberAccess(type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)
            ?? throw new ArgumentException($"Static property '{propertyName}' not found on type '{type}'."));

    /// <summary>Adds a property-access node from a property getter or setter <see cref="MethodInfo"/>.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Property(ushort instance, MethodInfo propertyAccessor)
    {
        var declType = propertyAccessor.DeclaringType;
        PropertyInfo prop = null;
        foreach (var p in declType.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (p.GetMethod == propertyAccessor || p.SetMethod == propertyAccessor)
            {
                prop = p;
                break;
            }
        }
        if (prop == null)
            throw new ArgumentException($"Property for accessor '{propertyAccessor}' not found on type '{declType}'.");
        return instance != 0 ? MakeMemberAccess(instance, prop) : MakeMemberAccess(prop);
    }

    /// <summary>Adds an instance property or field access node by name.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort PropertyOrField(ushort instance, string name)
    {
        var t = Nodes.GetSurePresentRef(instance).Type;
        var member = (MemberInfo)t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new ArgumentException($"Property or field '{name}' not found on type '{t}'.");
        return MakeMemberAccess(instance, member);
    }

    /// <summary>Adds an indexed property-access node.</summary>
    public ushort Property(ushort instance, PropertyInfo prop, params ReadOnlySpan<ushort> args) =>
        args.Length == 0
            ? Property(instance, prop)
            : WithOneOrMoreChildren(ExpressionType.Index, prop.PropertyType, prop, default, default, instance, args);

    /// <summary>Adds an indexer node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MakeIndex(ushort instance, PropertyInfo indexer, params ReadOnlySpan<ushort> args) =>
        indexer != null
            ? WithOneOrMoreChildren(ExpressionType.Index, indexer.PropertyType, indexer, default, default, instance, args)
            : ArrayAccess(instance, args);

    /// <summary>Adds a binary node of the specified kind.</summary>
    public ushort MakeBinary(ExpressionType nodeType, ushort left, ushort right, bool isLiftedToNull = false,
        MethodInfo method = null, ushort conversion = 0, Type type = null, bool isLifted = false, bool referenceComparison = false)
    {
        var leftType = Nodes.GetSurePresentRef(left).Type;
        var rightType = Nodes.GetSurePresentRef(right).Type;
        byte flags = isLiftedToNull ? BinaryLiftedToNullFlag : (byte)0;
        if (referenceComparison)
            flags |= BinaryReferenceComparisonFlag;
        if (isLifted)
            flags |= BinaryLiftedFlag;
        else if (!isLiftedToNull && nodeType != ExpressionType.Coalesce && nodeType != ExpressionType.Assign && nodeType != ExpressionType.ArrayIndex &&
            (Nullable.GetUnderlyingType(leftType) != null || Nullable.GetUnderlyingType(rightType) != null))
        {
            if (method == null)
            {
                if (Nullable.GetUnderlyingType(leftType) != null)
                    flags |= BinaryLiftedFlag;
            }
            else
            {
                var pars = method.GetParameters();
                if (pars.Length == 2 && (leftType != pars[0].ParameterType || rightType != pars[1].ParameterType))
                    flags |= BinaryLiftedFlag;
            }
        }
        Type resultType = type;
        if (resultType == null)
        {
            if (method != null)
            {
                resultType = isLiftedToNull && method.ReturnType.IsValueType && Nullable.GetUnderlyingType(method.ReturnType) == null
                    ? typeof(Nullable<>).MakeGenericType(method.ReturnType)
                    : method.ReturnType;
            }
            else if (nodeType == ExpressionType.Coalesce)
            {
                resultType = conversion != 0
                    ? GetDelegateReturnType(Nodes.GetSurePresentRef(conversion).Type) ?? leftType
                    : Nullable.GetUnderlyingType(leftType) == rightType ? rightType : leftType;
            }
            else
            {
                resultType = nodeType switch
                {
                    ExpressionType.Equal or ExpressionType.NotEqual or ExpressionType.GreaterThan or ExpressionType.GreaterThanOrEqual
                        or ExpressionType.LessThan or ExpressionType.LessThanOrEqual
                        => isLiftedToNull ? typeof(bool?) : typeof(bool),
                    ExpressionType.ArrayIndex => leftType.GetElementType(),
                    _ => leftType
                };
            }
        }
        return WithThreeChildren(nodeType, resultType, method, flags, default, left, right, conversion);
    }

    /// <summary>Adds a one-dimensional array index node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ArrayIndex(ushort array, ushort idx) =>
        WithTwoNonZeroChildren(ExpressionType.ArrayIndex, Nodes.GetSurePresentRef(array).Type.GetElementType(), null, default, default, array, idx);

    /// <summary>Adds an array access node.</summary>
    public ushort ArrayAccess(ushort array, params ReadOnlySpan<ushort> idxs) =>
        WithOneOrMoreChildren(ExpressionType.Index, Nodes.GetSurePresentRef(array).Type.GetElementType() ?? typeof(object), null, default, default, array, idxs);

    /// <summary>Adds an array-length node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ArrayLength(ushort array) =>
        WithOneChild(ExpressionType.ArrayLength, typeof(int), null, default, default, array);

    /// <summary>Adds a throw node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Throw(ushort value = 0, Type type = null) =>
        WithOneChild(ExpressionType.Throw, type ?? typeof(void), null, default, default, value);

    /// <summary>Adds a rethrow node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Rethrow(Type type = null) => AddNode(ExpressionType.Throw, type ?? typeof(void));

    /// <summary>Adds an increment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Increment(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.Increment, operand, method: method);

    /// <summary>Adds a decrement node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Decrement(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.Decrement, operand, method: method);

    /// <summary>Adds a pre-increment assign node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort PreIncrementAssign(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.PreIncrementAssign, operand, method: method);

    /// <summary>Adds a post-increment assign node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort PostIncrementAssign(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.PostIncrementAssign, operand, method: method);

    /// <summary>Adds a pre-decrement assign node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort PreDecrementAssign(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.PreDecrementAssign, operand, method: method);

    /// <summary>Adds a post-decrement assign node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort PostDecrementAssign(ushort operand, MethodInfo method = null) => MakeUnary(ExpressionType.PostDecrementAssign, operand, method: method);

    /// <summary>Adds a conversion node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Convert(ushort operand, Type type, MethodInfo method = null) =>
        WithOneChild(ExpressionType.Convert, type, method, default, default, operand);

    /// <summary>Adds a checked conversion node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ConvertChecked(ushort operand, Type type, MethodInfo method = null) =>
        WithOneChild(ExpressionType.ConvertChecked, type, method, default, default, operand);

    /// <summary>Adds a type-as node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort TypeAs(ushort operand, Type type) =>
        WithOneChild(ExpressionType.TypeAs, type, null, default, default, operand);

    /// <summary>Adds an operator-false test node.</summary>
    public ushort IsFalse(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.IsFalse, operand, Nullable.GetUnderlyingType(Nodes.GetSurePresentRef(operand).Type) != null ? typeof(bool?) : typeof(bool), method);

    /// <summary>Adds an operator-true test node.</summary>
    public ushort IsTrue(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.IsTrue, operand, Nullable.GetUnderlyingType(Nodes.GetSurePresentRef(operand).Type) != null ? typeof(bool?) : typeof(bool), method);

    /// <summary>Adds a numeric negation node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Negate(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.Negate, operand, method: method);

    /// <summary>Adds a checked numeric negation node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NegateChecked(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.NegateChecked, operand, method: method);

    /// <summary>Adds a one's-complement node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort OnesComplement(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.OnesComplement, operand, method: method);

    /// <summary>Adds a unary-plus node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort UnaryPlus(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.UnaryPlus, operand, method: method);

    /// <summary>Adds an unboxing node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Unbox(ushort operand, Type type) =>
        MakeUnary(ExpressionType.Unbox, operand, type);

    /// <summary>Adds a logical or bitwise not node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Not(ushort operand, MethodInfo method = null) =>
        MakeUnary(ExpressionType.Not, operand, method: method);

    /// <summary>Adds a unary node of the specified kind.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MakeUnary(ExpressionType nodeType, ushort operand, Type type = null, MethodInfo method = null)
    {
        if (nodeType == ExpressionType.Quote)
            _treeFlags |= TreeFlagHasUnsupported;
        if (type == null)
        {
            var operandType = Nodes.GetSurePresentRef(operand).Type;
            var methodResult = method?.ReturnType;
            var underlying = Nullable.GetUnderlyingType(operandType);
            type = methodResult == null
                ? nodeType is ExpressionType.IsFalse or ExpressionType.IsTrue or ExpressionType.TypeIs or ExpressionType.TypeEqual
                    ? typeof(bool)
                    : operandType
                : underlying != null && methodResult.IsValueType &&
                    method.GetParameters()[0].ParameterType == underlying
                    ? typeof(Nullable<>).MakeGenericType(methodResult)
                    : methodResult;
        }
        return WithOneChild(nodeType, type, method, default, default, operand);
    }

    /// <summary>Adds an assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Assign(ushort left, ushort right) => MakeBinary(ExpressionType.Assign, left, right);

    /// <summary>Adds an addition node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Add(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Add, left, right, method: method);

    /// <summary>Adds a checked addition node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort AddChecked(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.AddChecked, left, right, method: method);

    /// <summary>Adds a subtraction node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Subtract(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Subtract, left, right, method: method);

    /// <summary>Adds a checked subtraction node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort SubtractChecked(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.SubtractChecked, left, right, method: method);

    /// <summary>Adds a multiplication node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Multiply(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Multiply, left, right, method: method);

    /// <summary>Adds a checked multiplication node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MultiplyChecked(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.MultiplyChecked, left, right, method: method);

    /// <summary>Adds a division node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Divide(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Divide, left, right, method: method);

    /// <summary>Adds a modulo node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Modulo(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Modulo, left, right, method: method);

    /// <summary>Adds a power node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Power(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Power, left, right, method: method);

    /// <summary>Adds a bitwise/logical AND node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort And(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.And, left, right, method: method);

    /// <summary>Adds a bitwise/logical OR node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Or(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Or, left, right, method: method);

    /// <summary>Adds an XOR node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ExclusiveOr(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.ExclusiveOr, left, right, method: method);

    /// <summary>Adds a left-shift node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort LeftShift(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.LeftShift, left, right, method: method);

    /// <summary>Adds a right-shift node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort RightShift(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.RightShift, left, right, method: method);

    /// <summary>Adds a short-circuiting AND node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort AndAlso(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.AndAlso, left, right, method: method);

    /// <summary>Adds a short-circuiting OR node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort OrElse(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.OrElse, left, right, method: method);

    /// <summary>Adds a null-coalescing node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Coalesce(ushort left, ushort right, ushort conversion = 0) => MakeBinary(ExpressionType.Coalesce, left, right, conversion: conversion);

    /// <summary>Adds an equality node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Equal(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.Equal, left, right, method: method);

    /// <summary>Adds a non-equality node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort NotEqual(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.NotEqual, left, right, method: method);

    /// <summary>Adds a less-than node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort LessThan(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.LessThan, left, right, method: method);

    /// <summary>Adds a less-than-or-equal node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort LessThanOrEqual(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.LessThanOrEqual, left, right, method: method);

    /// <summary>Adds a greater-than node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort GreaterThan(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.GreaterThan, left, right, method: method);

    /// <summary>Adds a greater-than-or-equal node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort GreaterThanOrEqual(ushort left, ushort right, MethodInfo method = null) => MakeBinary(ExpressionType.GreaterThanOrEqual, left, right, method: method);

    /// <summary>Adds a reference-equality node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ReferenceEqual(ushort left, ushort right) => MakeBinary(ExpressionType.Equal, left, right, referenceComparison: true);

    /// <summary>Adds a reference-inequality node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ReferenceNotEqual(ushort left, ushort right) => MakeBinary(ExpressionType.NotEqual, left, right, referenceComparison: true);

    /// <summary>Adds a quote node wrapping a lambda expression.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort Quote(ushort expr)
    {
        var operandType = Nodes.GetSurePresentRef(expr).Type;
        var quoteType = typeof(Delegate).IsAssignableFrom(operandType)
            ? typeof(System.Linq.Expressions.Expression<>).MakeGenericType(operandType)
            : typeof(SysExpr);
        return MakeUnary(ExpressionType.Quote, expr, quoteType);
    }

    /// <summary>Adds a compound addition-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort AddAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.AddAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a checked compound addition-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort AddAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.AddAssignChecked, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound subtraction-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort SubtractAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.SubtractAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a checked compound subtraction-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort SubtractAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.SubtractAssignChecked, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound multiplication-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MultiplyAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.MultiplyAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a checked compound multiplication-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MultiplyAssignChecked(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.MultiplyAssignChecked, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound division-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort DivideAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.DivideAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound modulo-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ModuloAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.ModuloAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound power-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort PowerAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.PowerAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound AND-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort AndAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.AndAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound OR-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort OrAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.OrAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound XOR-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ExclusiveOrAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.ExclusiveOrAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound left-shift-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort LeftShiftAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.LeftShiftAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a compound right-shift-assignment node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort RightShiftAssign(ushort left, ushort right, MethodInfo method = null, ushort conversion = 0) => MakeBinary(ExpressionType.RightShiftAssign, left, right, method: method, conversion: conversion);

    /// <summary>Adds a conditional node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Condition(ushort test, ushort ifTrue, ushort ifFalse, Type type = null) =>
        WithThreeNonZeroChildren(ExpressionType.Conditional, type ?? Nodes.GetSurePresentRef(ifTrue).Type, null, default, default, test, ifTrue, ifFalse);

    /// <summary>Adds a void if-then conditional node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort IfThen(ushort test, ushort ifTrue) =>
        Condition(test, ifTrue, Default(typeof(void)), typeof(void));

    /// <summary>Adds a void if-then-else conditional node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort IfThenElse(ushort test, ushort ifTrue, ushort ifFalse) =>
        Condition(test, ifTrue, ifFalse, typeof(void));

    /// <summary>Block layout: first child = BlockExprs sub-node (expression list);
    /// optional following siblings = variable declarations. </summary>
    public ushort Block(Type type, ReadOnlySpan<ushort> vars, params ReadOnlySpan<ushort> exprs)
    {
        if (exprs.Length == 0)
            return Default(type ?? typeof(void));

        _treeFlags |= TreeFlagHasControlFlow;
        var exprsSubNode = WithChildren(ExpressionType.Block, null, null, default, ExprNodeKind.BlockExprs, exprs);

        type ??= Nodes.GetSurePresentRef(exprs[exprs.Length - 1]).Type;
        return WithOneOrMoreChildren(ExpressionType.Block, type, null, default, default, exprsSubNode, vars);
    }

    /// <summary>Adds a block node without explicit variables.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Block(params ReadOnlySpan<ushort> exprs) =>
        Block(null, ReadOnlySpan<ushort>.Empty, exprs);

    /// <summary>Adds a typed block node without explicit variables.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Block(Type type, params ReadOnlySpan<ushort> exprs) =>
        Block(type, ReadOnlySpan<ushort>.Empty, exprs);

    /// <summary>Adds a block whose variables are the first argument, matching <c>Expression.Block(variables, expressions)</c>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Block(ReadOnlySpan<ushort> vars, params ReadOnlySpan<ushort> exprs) =>
        Block(null, vars, exprs);

    /// <summary>Adds a lambda node. Layout: body then parameters.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Lambda(Type delegateType, ushort bodyIdx, params ReadOnlySpan<ushort> pars)
    {
        _treeFlags |= (_treeFlags & TreeFlagHasLambda) != 0 ? TreeFlagHasNestedLambda : TreeFlagHasLambda;
        var lambdaIdx = AddNode(ExpressionType.Lambda, delegateType);

        var next = lambdaIdx;
        for (var i = pars.Length - 1; i >= 0; --i)
        {
            var p = pars[i];
            Debug.Assert(p != 0, "The parameter should be defined - otherwise why are you doing this");
            ref var parRef = ref Nodes.GetSurePresentRef(p);
            if (parRef.NextIdx != 0)
                p = CloneChildForOwner(p, next);
            else
                parRef.NextIdx = next;
            next = p;
        }

        ushort firstIdx;
        if (bodyIdx != 0)
            firstIdx = MayBeCloneChildForOwner(bodyIdx, next);
        else
        {
            firstIdx = AddNode(ExpressionType.Default, typeof(void));
            Nodes.GetSurePresentRef(firstIdx).NextIdx = next;
        }

        Nodes.GetSurePresentRef(lambdaIdx).SetChildrenInfo(checked((ushort)(pars.Length + 1)), firstIdx);
        return lambdaIdx;
    }

    /// <summary>Adds a parameterless typed lambda node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LambdaIdx<TDelegate> Lambda<TDelegate>(ushort bodyIdx) where TDelegate : Delegate
    {
        _treeFlags |= (_treeFlags & TreeFlagHasLambda) != 0 ? TreeFlagHasNestedLambda : TreeFlagHasLambda;
        if (bodyIdx == 0)
            bodyIdx = AddNode(ExpressionType.Default, typeof(void));
        return new(WithOneChild(ExpressionType.Lambda, typeof(TDelegate), null, default, default, bodyIdx));
    }

    /// <summary>Adds a 1-parameter typed lambda node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LambdaIdx<TDelegate> Lambda<TDelegate>(ushort bodyIdx, ushort par0) where TDelegate : Delegate
    {
        _treeFlags |= (_treeFlags & TreeFlagHasLambda) != 0 ? TreeFlagHasNestedLambda : TreeFlagHasLambda;
        ref var lambdaRef = ref Nodes.AddDefaultAndGetRef(out var lambdaIdx);
        ExprNode.Set(ref lambdaRef, ExpressionType.Lambda, typeof(TDelegate));

        var p = par0;
        ref var parRef = ref Nodes.GetSurePresentRef(p);
        if (parRef.NextIdx != 0)
            p = CloneChildForOwner(p, lambdaIdx);
        else
            parRef.NextIdx = lambdaIdx;

        var firstIdx = bodyIdx != 0
            ? MayBeCloneChildForOwner(bodyIdx, p)
            : AddNode(ExpressionType.Default, typeof(void));
        if (bodyIdx == 0)
            Nodes.GetSurePresentRef(firstIdx).NextIdx = p;

        Nodes.GetSurePresentRef(lambdaIdx).SetChildrenInfo(2, firstIdx);
        return new(lambdaIdx);
    }

    /// <summary>Adds a typed lambda node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LambdaIdx<TDelegate> Lambda<TDelegate>(ushort bodyIdx, params ReadOnlySpan<ushort> parameters) where TDelegate : Delegate =>
        new(Lambda(typeof(TDelegate), bodyIdx, parameters));

    /// <summary>Adds a lambda node inferring its Func/Action delegate type from body and parameters.</summary>
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026", Justification = Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL3050", Justification = Trimming.Message)]
    public ushort Lambda(ushort bodyIdx, params ReadOnlySpan<ushort> parameters)
    {
        var count = parameters.Length;
        var parTypes = count == 0 ? Type.EmptyTypes : new Type[count];
        for (var i = 0; i < count; ++i)
        {
            ref var pn = ref Nodes.GetSurePresentRef(parameters[i]);
            parTypes[i] = pn.HasFlag(ParameterByRefFlag) && !pn.Type.IsByRef ? pn.Type.MakeByRefType() : pn.Type;
        }
        return Lambda(Tools.GetFuncOrActionType(parTypes, Nodes.GetSurePresentRef(bodyIdx).Type), bodyIdx, parameters);
    }

    /// <summary>Adds a member-assignment binding node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Bind(MemberInfo member, ushort expr) =>
        WithOneChild(default, null, member, default, ExprNodeKind.MemberAssignment, expr);

    /// <summary>Adds a nested member-binding node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MemberBind(MemberInfo member, params ReadOnlySpan<ushort> bindings) =>
        WithChildren(default, null, member, default, ExprNodeKind.MemberMemberBinding, bindings);

    /// <summary>Adds an element-initializer node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ElementInit(MethodInfo addMethod, params ReadOnlySpan<ushort> args) =>
        WithChildren(default, null, addMethod, default, ExprNodeKind.ElementInit, args);

    /// <summary>Adds a list-binding node.</summary>
    public ushort ListBind(MemberInfo member, params ReadOnlySpan<ushort> initializers) =>
        WithChildren(default, null, member, default, ExprNodeKind.MemberListBinding, initializers);

    /// <summary>Adds a member-init node with 1 binding.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MemberInit(ushort expr, ushort b0) =>
        WithTwoNonZeroChildren(ExpressionType.MemberInit, Nodes.GetSurePresentRef(expr).Type, null, default, default, expr, b0);

    /// <summary>Adds a member-init node with 2 bindings.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MemberInit(ushort expr, ushort b0, ushort b1) =>
        WithThreeNonZeroChildren(ExpressionType.MemberInit, Nodes.GetSurePresentRef(expr).Type, null, default, default, expr, b0, b1);

    /// <summary>Adds a member-init node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MemberInit(ushort expr, params ReadOnlySpan<ushort> bindings) =>
        WithOneOrMoreChildren(ExpressionType.MemberInit, Nodes.GetSurePresentRef(expr).Type, null, default, default, expr, bindings);

    /// <summary>Adds a list-init node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort ListInit(ushort @new, params ReadOnlySpan<ushort> initializers) =>
        WithOneOrMoreChildren(ExpressionType.ListInit, Nodes.GetSurePresentRef(@new).Type, null, default, default, @new, initializers);

    /// <summary>Adds a label-target node with its own declaration index as stable identity in <see cref="ExprNode.ChildIdx"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Label(Type type = null, string name = null)
    {
        ref var n = ref Nodes.AddDefaultAndGetRef(out var id);
        ExprNode.Set(ref n, ExpressionType.Extension, type ?? typeof(void), name, 0, ExprNodeKind.LabelTarget, childIdx: id);
        return id;
    }

    /// <summary>Adds a label-expression node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Label(ushort target, ushort defaultValue = 0)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        return WithTwoChildren(ExpressionType.Label, Nodes.GetSurePresentRef(target).Type, null, default, default, target, defaultValue);
    }

    /// <summary>Adds a goto-family node. Kind is stored in flags.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort MakeGoto(GotoExpressionKind gotoKind, ushort target, ushort value = 0, Type type = null)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        var resultType = type ?? (value != 0 ? Nodes.GetSurePresentRef(value).Type : typeof(void));
        return WithTwoChildren(ExpressionType.Goto, resultType, null, (byte)gotoKind, default, target, value);
    }

    /// <summary>Adds a goto node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Goto(ushort target, ushort value = 0, Type type = null) => MakeGoto(GotoExpressionKind.Goto, target, value, type);

    /// <summary>Adds a return node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Return(ushort target, ushort value = 0, Type type = null) => MakeGoto(GotoExpressionKind.Return, target, value, type);

    /// <summary>Adds a break node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Break(ushort target, ushort value = 0, Type type = null) => MakeGoto(GotoExpressionKind.Break, target, value, type);

    /// <summary>Adds a continue node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Continue(ushort target, Type type = null) => MakeGoto(GotoExpressionKind.Continue, target, 0, type);

    /// <summary>Adds a loop node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Loop(ushort body, ushort @break = 0, ushort @continue = 0)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        byte flags = 0;
        if (@break != 0) flags |= LoopHasBreakFlag;
        if (@continue != 0) flags |= LoopHasContinueFlag;
        return WithThreeChildren(ExpressionType.Loop, @break != 0 ? Nodes.GetSurePresentRef(@break).Type : typeof(void), null, flags, default, body, @break, @continue);
    }

    /// <summary>Adds a switch-case node. Layout: test values then body (zero temp-array allocation).</summary>
    public ushort SwitchCase(ushort body, params ReadOnlySpan<ushort> testValues)
    {
        var ownerIdx = AddNode(default, null, null, default, ExprNodeKind.SwitchCase);
        var next = MayBeCloneChildForOwner(body, ownerIdx);
        for (var i = testValues.Length - 1; i >= 0; --i)
            next = MayBeCloneChildForOwner(testValues[i], next);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(checked((ushort)(testValues.Length + 1)), next);
        return ownerIdx;
    }

    /// <summary>Adds a switch node. Layout: switchValue, optional defaultBody, optional SwitchCases group.</summary>
    public ushort Switch(Type type, ushort switchValue, ushort defaultBody, MethodInfo comparison, params ReadOnlySpan<ushort> cases)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        type ??= defaultBody != 0 ? Nodes.GetSurePresentRef(defaultBody).Type : typeof(void);
        var casesIdx = cases.Length == 0
            ? (ushort)0
            : WithChildren(ExpressionType.Switch, type, null, default, ExprNodeKind.SwitchCases, cases);
        return WithThreeChildren(ExpressionType.Switch, type, comparison, defaultBody != 0 ? SwitchHasDefaultFlag : (byte)0, default, switchValue, defaultBody, casesIdx);
    }

    /// <summary>Adds a switch node without an explicit default case or comparer.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Switch(ushort switchValue, params ReadOnlySpan<ushort> cases) =>
        Switch(typeof(void), switchValue, 0, null, cases);

    /// <summary>Adds a switch node, automatically distinguishing <c>Switch(val, defaultBody, cases...)</c> from <c>Switch(val, case0, moreCases...)</c> by node kind.</summary>
    public ushort Switch(ushort switchValue, ushort defaultBodyOrFirstCase, params ReadOnlySpan<ushort> cases)
    {
        if (defaultBodyOrFirstCase == 0 || Nodes.GetSurePresentRef(defaultBodyOrFirstCase).Kind != ExprNodeKind.SwitchCase)
            return Switch(defaultBodyOrFirstCase != 0 ? Nodes.GetSurePresentRef(defaultBodyOrFirstCase).Type : typeof(void),
                switchValue, defaultBodyOrFirstCase, null, cases);
        _treeFlags |= TreeFlagHasControlFlow;
        var casesIdx = WithOneOrMoreChildren(ExpressionType.Switch, typeof(void), null, default, ExprNodeKind.SwitchCases, defaultBodyOrFirstCase, cases);
        return WithThreeChildren(ExpressionType.Switch, typeof(void), null, default, default, switchValue, 0, casesIdx);
    }

    /// <summary>Adds a catch block with an exception variable. Layout: variable, body [, filter].</summary>
    public ushort Catch(ushort variable, ushort body) =>
        WithTwoNonZeroChildren(default, Nodes.GetSurePresentRef(variable).Type, null, CatchHasVariableFlag, ExprNodeKind.CatchBlock, variable, body);

    /// <summary>Adds a catch block without an exception variable.</summary>
    public ushort Catch(Type test, ushort body) =>
        WithOneChild(default, test, null, default, ExprNodeKind.CatchBlock, body);

    /// <summary>Adds a catch block with optional exception variable and filter. Layout: [variable,] body [, filter].</summary>
    public ushort MakeCatchBlock(Type test, ushort variable, ushort body, ushort filter = 0)
    {
        byte flags = 0;
        if (variable != 0) flags |= CatchHasVariableFlag;
        if (filter != 0) flags |= CatchHasFilterFlag;
        return WithThreeChildren(default, test, null, flags, ExprNodeKind.CatchBlock, variable, body, filter);
    }

    /// <summary>Adds a try/catch node. Layout: body, handlers…</summary>
    public ushort TryCatch(ushort body, params ReadOnlySpan<ushort> handlers)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        return WithOneOrMoreChildren(ExpressionType.Try, Nodes.GetSurePresentRef(body).Type, null, default, default, body, handlers);
    }

    /// <summary>Adds a try/finally node.</summary>
    public ushort TryFinally(ushort body, ushort @finally)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        return WithTwoNonZeroChildren(ExpressionType.Try, Nodes.GetSurePresentRef(body).Type, null, TryHasFinallyFlag, default, body, @finally);
    }

    /// <summary>Adds a try/fault node.</summary>
    public ushort TryFault(ushort body, ushort fault)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        return WithTwoNonZeroChildren(ExpressionType.Try, Nodes.GetSurePresentRef(body).Type, null, TryFaultFlag, default, body, fault);
    }

    /// <summary>Adds a try node with optional finally block and catch handlers. Layout: body, finally, handlers…</summary>
    public ushort TryCatchFinally(ushort body, ushort @finally, params ReadOnlySpan<ushort> handlers)
    {
        _treeFlags |= TreeFlagHasControlFlow;
        var ownerIdx = AddNode(ExpressionType.Try, Nodes.GetSurePresentRef(body).Type, null, TryHasFinallyFlag);
        var next = ownerIdx;
        for (var i = handlers.Length - 1; i >= 0; --i)
            next = MayBeCloneChildForOwner(handlers[i], next);
        next = MayBeCloneChildForOwner(@finally, next);
        next = MayBeCloneChildForOwner(body, next);
        Nodes.GetSurePresentRef(ownerIdx).SetChildrenInfo(checked((ushort)(handlers.Length + 2)), next);
        return ownerIdx;
    }

    /// <summary>Adds a type-test node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort TypeIs(ushort expr, Type type) =>
        WithOneChild(ExpressionType.TypeIs, typeof(bool), type, default, default, expr);

    /// <summary>Adds a type-equality test node.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort TypeEqual(ushort expr, Type type) =>
        WithOneChild(ExpressionType.TypeEqual, typeof(bool), type, default, default, expr);

    /// <summary>Adds a dynamic-expression node. Delegate type stored as ObjectReference first child.</summary>
    public ushort Dynamic(Type delegateType, CallSiteBinder binder, params ReadOnlySpan<ushort> args)
    {
        _treeFlags |= TreeFlagHasUnsupported;
        var delRef = AddNode(ExpressionType.Extension, typeof(Type), delegateType, 0, ExprNodeKind.ObjectReference);
        return WithOneOrMoreChildren(ExpressionType.Dynamic, typeof(object), binder, default, default, delRef, args);
    }

    /// <summary>Adds a runtime-variables node.</summary>
    public ushort RuntimeVariables(params ReadOnlySpan<ushort> vars)
    {
        _treeFlags |= TreeFlagHasUnsupported;
        return WithChildren(ExpressionType.RuntimeVariables, typeof(IRuntimeVariables), null, default, default, vars);
    }

    private sealed record DebugInfoData(string FileName, int StartLine, int StartColumn, int EndLine, int EndColumn);

    /// <summary>Adds a debug-info node. Compact coordinates fit inline in UInt16Pair children; wide coordinates (e.g. ClearDebugInfo 0xfeefee) fall back to DebugInfoData.</summary>
    public ushort DebugInfo(string fileName, int startLine, int startColumn, int endLine, int endColumn)
    {
        if ((uint)startLine <= ushort.MaxValue && (uint)startColumn <= ushort.MaxValue &&
            (uint)endLine <= ushort.MaxValue && (uint)endColumn <= ushort.MaxValue)
        {
            var start = AddNode(ExpressionType.Extension, null, null, 0, ExprNodeKind.UInt16Pair,
                childIdx: (ushort)startLine, childCount: (ushort)startColumn);
            var end = AddNode(ExpressionType.Extension, null, null, 0, ExprNodeKind.UInt16Pair,
                childIdx: (ushort)endLine, childCount: (ushort)endColumn);
            return WithTwoChildren(ExpressionType.DebugInfo, typeof(void), fileName, default, default, start, end);
        }
        return AddNode(ExpressionType.DebugInfo, typeof(void), new DebugInfoData(fileName, startLine, startColumn, endLine, endColumn));
    }

    /// <summary>Flattens a System.Linq expression into this tree and sets <see cref="RootIdx"/>.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public ushort FromSysExpr(SysExpr expr)
    {
        var importer = new SysExprImporter(ref this);
        RootIdx = importer.Add(expr);
        return (ushort)RootIdx;
    }

    // Stack-local importer keeps parameter/label identity maps off ExprTree (~540 bytes smaller per ExprTree).
    private ref struct SysExprImporter
    {
        private ref ExprTree _tree;
        private SmallMap8<object, int, RefEq<object>> _parameterIds;
        private SmallMap16<object, int, RefEq<object>> _labelIds;
        private SmallMap4<object, ushort, RefEq<object>> _sharedLambdas;

        public SysExprImporter(ref ExprTree tree)
        {
            _tree = ref tree;
            _parameterIds = default;
            _labelIds = default;
            _sharedLambdas = default;
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        public ushort Add(SysExpr expr)
        {
            switch (expr.NodeType)
            {
                case ExpressionType.Constant:
                    return _tree.Constant(((ConstantExpression)expr).Value, expr.Type);

                case ExpressionType.Default:
                    return _tree.Default(expr.Type);

                case ExpressionType.Parameter:
                    {
                        var parameter = (SysParameterExpression)expr;
                        ref var declId = ref _parameterIds.Map.AddOrGetValueRef(parameter, out var found);
                        if (!found)
                        {
                            ++_tree._paramDeclCount;
                            var id = _tree.ParameterWithId(parameter.Type, parameter.Name, 0, parameter.IsByRef);
                            declId = id;
                            return id;
                        }
                        return _tree.ParameterWithId(parameter.Type, parameter.Name, (ushort)declId, parameter.IsByRef);
                    }
                case ExpressionType.Lambda:
                    {
                        var lambda = (LambdaExpression)expr;
                        // SmallMap4 keeps stack slots in place and uses stable-ref Grr on heap, so `cached` stays valid across recursive Add().
                        ref var cached = ref _sharedLambdas.Map.AddOrGetValueRef(lambda, out var foundLambda);
                        if (foundLambda)
                            return cached;
                        var pars = new ushort[lambda.Parameters.Count];
                        for (var i = 0; i < pars.Length; ++i)
                            pars[i] = Add(lambda.Parameters[i]);
                        var lamIdx = _tree.Lambda(expr.Type, Add(lambda.Body), pars);
                        cached = lamIdx;
                        return lamIdx;
                    }
                case ExpressionType.Block:
                    {
                        var block = (BlockExpression)expr;
                        ushort[] vars = null;
                        if (block.Variables.Count != 0)
                        {
                            vars = new ushort[block.Variables.Count];
                            for (var i = 0; i < vars.Length; ++i)
                                vars[i] = Add(block.Variables[i]);
                        }
                        var exprs = new ushort[block.Expressions.Count];
                        for (var i = 0; i < exprs.Length; ++i)
                            exprs[i] = Add(block.Expressions[i]);
                        return _tree.Block(expr.Type, vars, exprs);
                    }
                case ExpressionType.MemberAccess:
                    {
                        var member = (MemberExpression)expr;
                        return member.Expression != null
                            ? _tree.MakeMemberAccess(Add(member.Expression), member.Member)
                            : _tree.MakeMemberAccess(member.Member);
                    }
                case ExpressionType.Call:
                    {
                        var call = (MethodCallExpression)expr;
                        var args = new ushort[call.Arguments.Count];
                        for (var i = 0; i < args.Length; ++i)
                            args[i] = Add(call.Arguments[i]);
                        return call.Object != null
                            ? _tree.Call(Add(call.Object), call.Method, args)
                            : _tree.Call(call.Method, args);
                    }
                case ExpressionType.New:
                    {
                        var @new = (NewExpression)expr;
                        if (@new.Constructor == null)
                            return _tree.New(expr.Type);
                        if (@new.Arguments.Count == 0)
                            return _tree.New(@new.Constructor);
                        var args = new ushort[@new.Arguments.Count];
                        for (var i = 0; i < args.Length; ++i)
                            args[i] = Add(@new.Arguments[i]);
                        return _tree.New(@new.Constructor, args);
                    }
                case ExpressionType.NewArrayInit:
                case ExpressionType.NewArrayBounds:
                    {
                        var array = (NewArrayExpression)expr;
                        var items = new ushort[array.Expressions.Count];
                        for (var i = 0; i < items.Length; ++i)
                            items[i] = Add(array.Expressions[i]);
                        return expr.NodeType == ExpressionType.NewArrayInit
                            ? _tree.NewArrayInit(expr.Type.GetElementType(), items)
                            : _tree.NewArrayBounds(expr.Type.GetElementType(), items);
                    }
                case ExpressionType.Invoke:
                    {
                        var invoke = (InvocationExpression)expr;
                        var args = new ushort[invoke.Arguments.Count];
                        for (var i = 0; i < args.Length; ++i)
                            args[i] = Add(invoke.Arguments[i]);
                        return _tree.Invoke(Add(invoke.Expression), args);
                    }
                case ExpressionType.Index:
                    {
                        var indexExpr = (IndexExpression)expr;
                        var args = new ushort[indexExpr.Arguments.Count];
                        for (var i = 0; i < args.Length; ++i)
                            args[i] = Add(indexExpr.Arguments[i]);
                        var instance = indexExpr.Object != null ? Add(indexExpr.Object) : (ushort)0;
                        return indexExpr.Indexer != null
                            ? _tree.Property(instance, indexExpr.Indexer, args)
                            : _tree.ArrayAccess(instance, args);
                    }
                case ExpressionType.Conditional:
                    {
                        var conditional = (ConditionalExpression)expr;
                        return _tree.Condition(
                            Add(conditional.Test),
                            Add(conditional.IfTrue),
                            Add(conditional.IfFalse),
                            expr.Type);
                    }
                case ExpressionType.Loop:
                    {
                        var loop = (LoopExpression)expr;
                        return _tree.Loop(
                            Add(loop.Body),
                            loop.BreakLabel != null ? AddLabelTarget(loop.BreakLabel) : (ushort)0,
                            loop.ContinueLabel != null ? AddLabelTarget(loop.ContinueLabel) : (ushort)0);
                    }
                case ExpressionType.Goto:
                    {
                        var @goto = (GotoExpression)expr;
                        return _tree.MakeGoto(@goto.Kind, AddLabelTarget(@goto.Target),
                            @goto.Value != null ? Add(@goto.Value) : (ushort)0, expr.Type);
                    }
                case ExpressionType.Label:
                    {
                        var label = (LabelExpression)expr;
                        return _tree.Label(AddLabelTarget(label.Target),
                            label.DefaultValue != null ? Add(label.DefaultValue) : (ushort)0);
                    }
                case ExpressionType.Switch:
                    {
                        var @switch = (SwitchExpression)expr;
                        var cases = new ushort[@switch.Cases.Count];
                        for (var i = 0; i < cases.Length; ++i)
                        {
                            var sc = @switch.Cases[i];
                            var tests = new ushort[sc.TestValues.Count];
                            for (var t = 0; t < tests.Length; ++t)
                                tests[t] = Add(sc.TestValues[t]);
                            cases[i] = _tree.SwitchCase(Add(sc.Body), tests);
                        }
                        return _tree.Switch(expr.Type, Add(@switch.SwitchValue),
                            @switch.DefaultBody != null ? Add(@switch.DefaultBody) : (ushort)0,
                            @switch.Comparison, cases);
                    }
                case ExpressionType.Try:
                    {
                        var @try = (TryExpression)expr;
                        if (@try.Fault != null)
                            return _tree.TryFault(Add(@try.Body), Add(@try.Fault));

                        var handlers = new ushort[@try.Handlers.Count];
                        for (var i = 0; i < handlers.Length; ++i)
                        {
                            var h = @try.Handlers[i];
                            var variable = h.Variable != null ? Add(h.Variable) : (ushort)0;
                            var filter = h.Filter != null ? Add(h.Filter) : (ushort)0;
                            handlers[i] = _tree.MakeCatchBlock(h.Test, variable, Add(h.Body), filter);
                        }

                        if (@try.Finally != null)
                            return handlers.Length != 0
                                ? _tree.TryCatchFinally(Add(@try.Body), Add(@try.Finally), handlers)
                                : _tree.TryFinally(Add(@try.Body), Add(@try.Finally));

                        return _tree.TryCatch(Add(@try.Body), handlers);
                    }
                case ExpressionType.MemberInit:
                    {
                        var memberInit = (MemberInitExpression)expr;
                        var bindings = new ushort[memberInit.Bindings.Count];
                        for (var i = 0; i < bindings.Length; ++i)
                            bindings[i] = AddMemberBinding(memberInit.Bindings[i]);
                        return _tree.MemberInit(Add(memberInit.NewExpression), bindings);
                    }
                case ExpressionType.ListInit:
                    {
                        var listInit = (ListInitExpression)expr;
                        var inits = new ushort[listInit.Initializers.Count];
                        for (var i = 0; i < inits.Length; ++i)
                            inits[i] = AddElementInit(listInit.Initializers[i]);
                        return _tree.ListInit(Add(listInit.NewExpression), inits);
                    }
                case ExpressionType.TypeIs:
                    {
                        var typeBinary = (TypeBinaryExpression)expr;
                        return _tree.TypeIs(Add(typeBinary.Expression), typeBinary.TypeOperand);
                    }
                case ExpressionType.TypeEqual:
                    {
                        var typeBinary = (TypeBinaryExpression)expr;
                        return _tree.TypeEqual(Add(typeBinary.Expression), typeBinary.TypeOperand);
                    }
                case ExpressionType.Throw:
                    {
                        var throwUnary = (UnaryExpression)expr;
                        return _tree.Throw(throwUnary.Operand != null ? Add(throwUnary.Operand) : (ushort)0, expr.Type);
                    }
                case ExpressionType.Dynamic:
                    {
                        var dynamic = (DynamicExpression)expr;
                        var args = new ushort[dynamic.Arguments.Count];
                        for (var i = 0; i < args.Length; ++i)
                            args[i] = Add(dynamic.Arguments[i]);
                        return _tree.Dynamic(dynamic.DelegateType, dynamic.Binder, args);
                    }
                case ExpressionType.RuntimeVariables:
                    {
                        var runtime = (RuntimeVariablesExpression)expr;
                        var vars = new ushort[runtime.Variables.Count];
                        for (var i = 0; i < vars.Length; ++i)
                            vars[i] = Add(runtime.Variables[i]);
                        return _tree.RuntimeVariables(vars);
                    }
                case ExpressionType.DebugInfo:
                    {
                        var debug = (DebugInfoExpression)expr;
                        return _tree.DebugInfo(debug.Document.FileName, debug.StartLine, debug.StartColumn, debug.EndLine, debug.EndColumn);
                    }
                default:
                    if (expr is UnaryExpression unary)
                        return _tree.MakeUnary(expr.NodeType, Add(unary.Operand), expr.Type, unary.Method);

                    if (expr is BinaryExpression binary)
                    {
                        var isRefCmp = (expr.NodeType == ExpressionType.Equal | expr.NodeType == ExpressionType.NotEqual) &&
                            binary.Method == null && !binary.IsLiftedToNull && binary.Conversion == null &&
                            !binary.Left.Type.IsValueType && !binary.Right.Type.IsValueType;
                        return _tree.MakeBinary(expr.NodeType,
                            Add(binary.Left),
                            Add(binary.Right),
                            binary.IsLiftedToNull,
                            binary.Method,
                            binary.Conversion != null ? Add(binary.Conversion) : (ushort)0,
                            expr.Type,
                            binary.IsLifted,
                            isRefCmp);
                    }

                    throw new NotSupportedException($"Flattening of `ExpressionType.{expr.NodeType}` is not supported yet.");
            }
        }

        private ushort AddLabelTarget(SysLabelTarget target)
        {
            ref var id = ref _labelIds.Map.AddOrGetValueRef(target, out var found);
            if (!found)
                id = _tree.Label(target.Type, target.Name);
            return (ushort)id;
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        private ushort AddMemberBinding(SysMemberBinding binding)
        {
            switch (binding.BindingType)
            {
                case MemberBindingType.Assignment:
                    return _tree.Bind(binding.Member, Add(((MemberAssignment)binding).Expression));
                case MemberBindingType.MemberBinding:
                    {
                        var memberBinding = (MemberMemberBinding)binding;
                        var bindings = new ushort[memberBinding.Bindings.Count];
                        for (var i = 0; i < bindings.Length; ++i)
                            bindings[i] = AddMemberBinding(memberBinding.Bindings[i]);
                        return _tree.MemberBind(binding.Member, bindings);
                    }
                case MemberBindingType.ListBinding:
                    {
                        var listBinding = (MemberListBinding)binding;
                        var inits = new ushort[listBinding.Initializers.Count];
                        for (var i = 0; i < inits.Length; ++i)
                            inits[i] = AddElementInit(listBinding.Initializers[i]);
                        return _tree.ListBind(binding.Member, inits);
                    }
                default:
                    throw new NotSupportedException($"Flattening of member binding `{binding.BindingType}` is not supported yet.");
            }
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        private ushort AddElementInit(SysElementInit init)
        {
            var args = new ushort[init.Arguments.Count];
            for (var i = 0; i < args.Length; ++i)
                args[i] = Add(init.Arguments[i]);
            return _tree.ElementInit(init.AddMethod, args);
        }
    }

    /// <summary>Reconstructs the flat tree as a System.Linq expression tree.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2077",
        Justification = "Flat expression round-trip stores the runtime type metadata explicitly for reconstruction.")]
    public SysExpr ToExpression() =>
        Nodes.Count != 0
            ? new SysExprBuilder(ref this).ReadExpression(RootIdx)
            : throw new InvalidOperationException("Flat expression tree is empty.");

    /// <summary>Prints the flat tree in expression construction syntax (delegating to <see cref="ToExpression()"/>).</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public string ToExpressionString(CodePrinter.ObjectToCode notRecognizedToCode = null) =>
        ToExpression().ToExpressionString(notRecognizedToCode);

    /// <summary>Prints the flat tree in expression construction syntax with formatting options.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public string ToExpressionString(
        out System.Collections.Generic.List<SysParameterExpression> paramsExprs,
        out System.Collections.Generic.List<SysExpr> uniqueExprs,
        out System.Collections.Generic.List<SysLabelTarget> lts,
        bool stripNamespace = false, Func<Type, string, string> printType = null, int indentSpaces = 2,
        CodePrinter.ObjectToCode notRecognizedToCode = null) =>
        ToExpression().ToExpressionString(out paramsExprs, out uniqueExprs, out lts, stripNamespace, printType, indentSpaces, notRecognizedToCode);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal object GetConstantValue(ref ExprNode n) =>
        n.IsClosureConstant ? ClosureConstants.GetSurePresentRef(n.ChildIdx)
        : n.IsInlineConstant ? ReadInlineValue(n.Type, n.InlineValue)
        : n.Obj;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int CanonicalNodeKey(ushort idx)
    {
        ref var n = ref Nodes.GetSurePresentRef(idx);
        return n.ChildCount != 0 && n.ChildIdx != 0
            ? (int)((1u << 31) | ((uint)n.NodeType << 16) | n.ChildIdx)
            : (int)(((uint)n.NodeType << 16) | idx);
    }

    [RequiresUnreferencedCode(Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2077",
        Justification = "Flat expression round-trip stores the runtime type metadata explicitly for reconstruction.")]
    internal SysExpr ToExpression(int nodeIdx) =>
        nodeIdx != 0 && Nodes.Count != 0
            ? new SysExprBuilder(ref this).ReadExpression(nodeIdx)
            : null;

    [RequiresUnreferencedCode(Trimming.Message)]
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2077",
        Justification = "Flat expression round-trip stores the runtime type metadata explicitly for reconstruction.")]
    internal SysExpr ToExpression(int nodeIdx, ref SmallMap4<int, SysExpr, IntEq> converted)
    {
        if (nodeIdx == 0 || Nodes.Count == 0)
            return null;
        return new SysExprBuilder(ref this, ref converted).ReadExpression(nodeIdx);
    }

    /// <summary>Structurally compares two flat expression trees.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(ExprTree other) =>
        new StructuralComparer().Eq(ref this, ref other);

    /// <summary>Structurally compares this tree with another object.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool Equals(object obj) =>
        obj is ExprTree other && Equals(other);

    /// <summary>Computes a content-addressable hash for the flat expression tree.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() =>
        new StructuralComparer().Hash(ref this);

    /// <summary>Determines whether two flat expression trees are structurally equal.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(ExprTree left, ExprTree right) => left.Equals(right);

    /// <summary>Determines whether two flat expression trees are not structurally equal.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(ExprTree left, ExprTree right) => !left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Type GetMemberType(MemberInfo member) => member switch
    {
        FieldInfo field => field.FieldType,
        PropertyInfo property => property.PropertyType,
        _ => typeof(object)
    };

    private struct StructuralComparer
    {
        private ChildIdxs _xParameterIds, _yParameterIds;
        private ChildIdxs _xLabelIds, _yLabelIds;
        private SmallList<TraversalFrame, Stack16<TraversalFrame>, NoArrayPool<TraversalFrame>> _eqFrames;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Eq(ref ExprTree xTree, ref ExprTree yTree)
        {
            if (xTree.Nodes.Count == 0 || yTree.Nodes.Count == 0)
                return xTree.Nodes.Count == yTree.Nodes.Count;

            var xIdx = xTree.RootIdx;
            var yIdx = yTree.RootIdx;
            var remainingSiblings = 0;
            while (true)
            {
                ref var x = ref xTree.Nodes.GetSurePresentRef(xIdx);
                ref var y = ref yTree.Nodes.GetSurePresentRef(yIdx);
                if (x.Kind == ExprNodeKind.UInt16Pair)
                {
                    if (x.Type != y.Type || x.NodeType != y.NodeType || x.FlagsAndKind != y.FlagsAndKind ||
                        x.ChildIdx != y.ChildIdx || x.ChildCount != y.ChildCount)
                        return false;
                }
                else if (x.NodeType == ExpressionType.Constant)
                {
                    if (x.Type != y.Type || x.NodeType != y.NodeType || x.Kind != y.Kind)
                        return false;
                }
                else if (!x.HasSameShapeExceptChildIdx(ref y))
                    return false;

                var descendX = 0;
                var descendY = 0;
                var descendChildCount = 0;
                var restoreXParameterCount = -1;
                var restoreYParameterCount = -1;

                if (x.Kind != ExprNodeKind.UInt16Pair)
                {
                    if (x.Kind == ExprNodeKind.LabelTarget)
                    {
                        if (!EqLabelTarget(ref x, ref y))
                            return false;
                    }
                    else if (x.Kind == ExprNodeKind.CatchBlock)
                    {
                        restoreXParameterCount = _xParameterIds.Count;
                        restoreYParameterCount = _yParameterIds.Count;
                        descendX = x.ChildIdx;
                        descendY = y.ChildIdx;
                        var hasVariable = x.Flags & CatchHasVariableFlag;
                        descendChildCount = x.ChildCount - hasVariable;
                        if (hasVariable != 0)
                        {
                            ref var xv = ref xTree.Nodes.GetSurePresentRef(descendX);
                            ref var yv = ref yTree.Nodes.GetSurePresentRef(descendY);
                            if (!AreEquivalentParameterDeclarations(ref xv, ref yv))
                                return false;
                            _xParameterIds.Add(xv.ChildIdx);
                            _yParameterIds.Add(yv.ChildIdx);
                            descendX = xv.NextIdx;
                            descendY = yv.NextIdx;
                        }
                    }
                    else
                    {
                        switch (x.NodeType)
                        {
                            case ExpressionType.Parameter:
                                if (!EqParameter(ref x, ref y))
                                    return false;
                                break;

                            case ExpressionType.Constant:
                                if (!AreConstantsEqual(ref xTree, ref x, ref yTree, ref y))
                                    return false;
                                break;

                            case ExpressionType.Lambda:
                                if (x.ChildCount == 0)
                                    return false;

                                restoreXParameterCount = _xParameterIds.Count;
                                restoreYParameterCount = _yParameterIds.Count;
                                descendX = x.ChildIdx;
                                descendY = y.ChildIdx;
                                descendChildCount = 1;
                                var xParameterIdx = xTree.Nodes.GetSurePresentRef(descendX).NextIdx;
                                var yParameterIdx = yTree.Nodes.GetSurePresentRef(descendY).NextIdx;
                                for (var i = 1; i < x.ChildCount; ++i)
                                {
                                    ref var xp = ref xTree.Nodes.GetSurePresentRef(xParameterIdx);
                                    ref var yp = ref yTree.Nodes.GetSurePresentRef(yParameterIdx);
                                    if (!AreEquivalentParameterDeclarations(ref xp, ref yp))
                                        return false;
                                    _xParameterIds.Add(xp.ChildIdx);
                                    _yParameterIds.Add(yp.ChildIdx);
                                    xParameterIdx = xp.NextIdx;
                                    yParameterIdx = yp.NextIdx;
                                }
                                break;

                            case ExpressionType.Block when x.Kind != ExprNodeKind.BlockExprs:
                                // Layout: first child = BlockExprs; remaining siblings = variables.
                                if (x.ChildCount == 0)
                                    return false;

                                restoreXParameterCount = _xParameterIds.Count;
                                restoreYParameterCount = _yParameterIds.Count;
                                descendX = x.ChildIdx;
                                descendY = y.ChildIdx;
                                descendChildCount = 1;

                                ref var xExprList = ref xTree.Nodes.GetSurePresentRef(descendX);
                                ref var yExprList = ref yTree.Nodes.GetSurePresentRef(descendY);
                                if (xExprList.Kind != ExprNodeKind.BlockExprs || yExprList.Kind != ExprNodeKind.BlockExprs ||
                                    x.ChildCount != y.ChildCount)
                                    return false;

                                var xVariableIdx = xExprList.NextIdx;
                                var yVariableIdx = yExprList.NextIdx;
                                for (var i = 1; i < x.ChildCount; ++i)
                                {
                                    ref var xv = ref xTree.Nodes.GetSurePresentRef(xVariableIdx);
                                    ref var yv = ref yTree.Nodes.GetSurePresentRef(yVariableIdx);
                                    if (!AreEquivalentParameterDeclarations(ref xv, ref yv))
                                        return false;
                                    _xParameterIds.Add(xv.ChildIdx);
                                    _yParameterIds.Add(yv.ChildIdx);
                                    xVariableIdx = xv.NextIdx;
                                    yVariableIdx = yv.NextIdx;
                                }
                                break;

                            default:
                                if (!ReferenceEquals(x.Obj, y.Obj) && !Equals(x.Obj, y.Obj))
                                    return false;
                                if (x.ChildCount != 0)
                                {
                                    descendX = x.ChildIdx;
                                    descendY = y.ChildIdx;
                                    descendChildCount = x.ChildCount;
                                }
                                break;
                        }
                    }
                }

                if (descendChildCount != 0)
                {
                    _eqFrames.Add(new TraversalFrame(x.NextIdx, y.NextIdx, remainingSiblings, restoreXParameterCount, restoreYParameterCount));
                    xIdx = descendX;
                    yIdx = descendY;
                    remainingSiblings = descendChildCount - 1;
                    continue;
                }

                var advanced = false;
                while (true)
                {
                    if (remainingSiblings != 0)
                    {
                        xIdx = x.NextIdx;
                        yIdx = y.NextIdx;
                        remainingSiblings--;
                        advanced = true;
                        break;
                    }

                    if (_eqFrames.Count == 0)
                        return true;

                    var frame = _eqFrames[_eqFrames.Count - 1];
                    _eqFrames.Count -= 1;
                    if (frame.XParameterCount >= 0)
                        _xParameterIds.Count = frame.XParameterCount;
                    if (frame.YParameterCount >= 0)
                        _yParameterIds.Count = frame.YParameterCount;
                    if (frame.RemainingSiblingsAfterNode != 0)
                    {
                        xIdx = frame.XNextIdx;
                        yIdx = frame.YNextIdx;
                        remainingSiblings = frame.RemainingSiblingsAfterNode - 1;
                        advanced = true;
                        break;
                    }
                }
                if (advanced)
                    continue;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Hash(ref ExprTree tree) =>
            tree.Nodes.Count == 0 ? 0 : HashNode(ref tree, tree.RootIdx);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int Combine(int h1, int h2) =>
            unchecked(h1 ^ (h2 + (int)0x9e3779b9 + (h1 << 6) + (h1 >> 2)));

        private bool EqParameter(ref ExprNode x, ref ExprNode y)
        {
            var xId = x.ChildIdx;
            for (var i = 0; i < _xParameterIds.Count; ++i)
                if (_xParameterIds.GetSurePresentRef(i) == xId)
                    return _yParameterIds.GetSurePresentRef(i) == y.ChildIdx;

            return x.HasFlag(ParameterByRefFlag) == y.HasFlag(ParameterByRefFlag) &&
                Equals(x.Obj, y.Obj);
        }

        private bool EqLabelTarget(ref ExprNode x, ref ExprNode y)
        {
            var xId = x.ChildIdx;
            for (var i = 0; i < _xLabelIds.Count; ++i)
                if (_xLabelIds.GetSurePresentRef(i) == xId)
                    return _yLabelIds.GetSurePresentRef(i) == y.ChildIdx;

            _xLabelIds.Add(xId);
            _yLabelIds.Add(y.ChildIdx);
            return Equals(x.Obj, y.Obj);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool AreEquivalentParameterDeclarations(ref ExprNode x, ref ExprNode y) =>
            x.NodeType == ExpressionType.Parameter &&
            y.NodeType == ExpressionType.Parameter &&
            x.HasSameShapeExceptChildIdx(ref y);

        private int HashNode(ref ExprTree tree, int idx)
        {
            ref var node = ref tree.Nodes.GetSurePresentRef(idx);
            if (node.Kind == ExprNodeKind.LabelTarget)
                return Combine(Combine((int)node.Kind, node.Type?.GetHashCode() ?? 0), node.Obj?.GetHashCode() ?? 0);

            if (node.Kind == ExprNodeKind.CatchBlock)
            {
                var catchHash = Combine(Combine((int)node.Kind, node.Type?.GetHashCode() ?? 0), node.Flags);
                var scopeCount = _xParameterIds.Count;
                var catchChildIdx = node.ChildIdx;
                if (node.HasFlag(CatchHasVariableFlag))
                {
                    ref var variable = ref tree.Nodes.GetSurePresentRef(catchChildIdx);
                    _xParameterIds.Add(variable.ChildIdx);
                    catchHash = Combine(catchHash, Combine(variable.Type?.GetHashCode() ?? 0, variable.HasFlag(ParameterByRefFlag) ? 1 : 0));
                    catchChildIdx = variable.NextIdx;
                }

                catchHash = Combine(catchHash, HashNode(ref tree, catchChildIdx));
                catchChildIdx = tree.Nodes.GetSurePresentRef(catchChildIdx).NextIdx;
                if (node.HasFlag(CatchHasFilterFlag))
                    catchHash = Combine(catchHash, HashNode(ref tree, catchChildIdx));

                _xParameterIds.Count = scopeCount;
                return catchHash;
            }

            if (node.Kind == ExprNodeKind.UInt16Pair)
                return Combine(Combine((int)node.Kind, node.ChildIdx), node.ChildCount);

            var h = Combine(Combine((int)node.Kind, (int)node.NodeType), node.Type?.GetHashCode() ?? 0);
            if (node.NodeType != ExpressionType.Constant)
                h = Combine(h, node.Flags);

            switch (node.NodeType)
            {
                case ExpressionType.Parameter:
                    {
                        var id = node.ChildIdx;
                        for (var i = 0; i < _xParameterIds.Count; ++i)
                            if (_xParameterIds.GetSurePresentRef(i) == id)
                                return Combine(h, i);
                        return Combine(h, node.Obj?.GetHashCode() ?? 0);
                    }

                case ExpressionType.Constant:
                    if (node.IsInlineConstant)
                    {
                        if (!node.Type.IsEnum)
                        {
                            var typeCode = Type.GetTypeCode(node.Type);
                            Debug.Assert(ExprNode.IsSmallPrimitive(typeCode));
                            if (typeCode == TypeCode.Single)
                                return Combine(h, BitConverter.UInt32BitsToSingle(node.InlineValue).GetHashCode());
                        }
                        return Combine(h, node.InlineValue.GetHashCode());
                    }

                    Debug.Assert(!ExprNode.RequiresInlineConstantStorage(node.Type, node.Obj, node.NodeType));
                    return Combine(h, GetStoredConstantValue(ref tree, ref node)?.GetHashCode() ?? 0);

                case ExpressionType.Lambda:
                    {
                        var scopeCount = _xParameterIds.Count;
                        var bodyIdx = node.ChildIdx;
                        var parameterIdx = tree.Nodes.GetSurePresentRef(bodyIdx).NextIdx;
                        for (var i = 1; i < node.ChildCount; ++i)
                        {
                            ref var parameter = ref tree.Nodes.GetSurePresentRef(parameterIdx);
                            _xParameterIds.Add(parameter.ChildIdx);
                            h = Combine(h, Combine(parameter.Type?.GetHashCode() ?? 0, parameter.HasFlag(ParameterByRefFlag) ? 1 : 0));
                            parameterIdx = parameter.NextIdx;
                        }

                        h = Combine(h, HashNode(ref tree, bodyIdx));
                        _xParameterIds.Count = scopeCount;
                        return h;
                    }

                case ExpressionType.Block when node.Kind != ExprNodeKind.BlockExprs:
                    {
                        // Layout: first child = BlockExprs; remaining siblings = variables.
                        var scopeCount = _xParameterIds.Count;
                        var bodyListIdx = node.ChildIdx;
                        var variableIdx = tree.Nodes.GetSurePresentRef(bodyListIdx).NextIdx;
                        for (var i = 1; i < node.ChildCount; ++i)
                        {
                            ref var variable = ref tree.Nodes.GetSurePresentRef(variableIdx);
                            _xParameterIds.Add(variable.ChildIdx);
                            h = Combine(h, Combine(variable.Type?.GetHashCode() ?? 0, variable.HasFlag(ParameterByRefFlag) ? 1 : 0));
                            variableIdx = variable.NextIdx;
                        }

                        h = Combine(h, HashNode(ref tree, bodyListIdx));
                        _xParameterIds.Count = scopeCount;
                        return h;
                    }
            }

            h = Combine(h, node.Obj?.GetHashCode() ?? 0);
            var childIdx = node.ChildIdx;
            for (var i = 0; i < node.ChildCount; ++i)
            {
                h = Combine(h, HashNode(ref tree, childIdx));
                childIdx = tree.Nodes.GetSurePresentRef(childIdx).NextIdx;
            }
            return h;
        }

        private static bool AreConstantsEqual(ref ExprTree xTree, ref ExprNode x, ref ExprTree yTree, ref ExprNode y)
        {
            var xInline = x.IsInlineConstant;
            var yInline = y.IsInlineConstant;
            Debug.Assert(xInline == yInline);
            if (xInline != yInline)
                return false;

            if (!xInline)
            {
                Debug.Assert(!ExprNode.RequiresInlineConstantStorage(x.Type, x.Obj, x.NodeType));
                var xObj = GetStoredConstantValue(ref xTree, ref x);
                var yObj = GetStoredConstantValue(ref yTree, ref y);
                return xObj?.Equals(yObj) ?? yObj == null;
            }

            if (x.Type.IsEnum)
                return x.InlineValue == y.InlineValue;

            var typeCode = Type.GetTypeCode(x.Type);
            Debug.Assert(ExprNode.IsSmallPrimitive(typeCode));
            return typeCode != TypeCode.Single
                ? x.InlineValue == y.InlineValue
                : BitConverter.UInt32BitsToSingle(x.InlineValue).Equals(BitConverter.UInt32BitsToSingle(y.InlineValue));
        }

        private static object GetStoredConstantValue(ref ExprTree tree, ref ExprNode node) =>
            node.IsClosureConstant ? tree.ClosureConstants.GetSurePresentRef(node.ChildIdx) : node.Obj;

        [StructLayout(LayoutKind.Sequential)]
        private struct TraversalFrame
        {
            public int RemainingSiblingsAfterNode;
            public int XParameterCount;
            public int YParameterCount;
            public ushort XNextIdx;
            public ushort YNextIdx;

            public TraversalFrame(int xNextIdx, int yNextIdx, int remainingSiblingsAfterNode, int xParameterCount, int yParameterCount)
            {
                RemainingSiblingsAfterNode = remainingSiblingsAfterNode;
                XParameterCount = xParameterCount;
                YParameterCount = yParameterCount;
                XNextIdx = checked((ushort)xNextIdx);
                YNextIdx = checked((ushort)yNextIdx);
            }
        }
    }

    /// <summary>Reconstructs System.Linq nodes from the flat representation while reusing parameter and label identities.</summary>
    private ref struct SysExprBuilder
    {
        private ref ExprTree _tree;
        private SmallMap8<int, SysParameterExpression, IntEq> _parametersById;
        private SmallMap16<int, SysLabelTarget, IntEq> _labelsById;
        private ref SmallMap4<int, SysExpr, IntEq> _converted;
        private readonly bool _cacheLambdas;

        public SysExprBuilder(ref ExprTree tree)
        {
            _tree = ref tree;
            _parametersById = default;
            _labelsById = default;
            _converted = ref Unsafe.NullRef<SmallMap4<int, SysExpr, IntEq>>();
            _cacheLambdas = false;
        }

        public SysExprBuilder(ref ExprTree tree, ref SmallMap4<int, SysExpr, IntEq> converted)
        {
            _tree = ref tree;
            _parametersById = default;
            _labelsById = default;
            _converted = ref converted;
            _cacheLambdas = true;
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2077",
            Justification = "Flat expression round-trip stores the runtime type metadata explicitly for reconstruction.")]
        public SysExpr ReadExpression(int idx)
        {
            ref var node = ref _tree.Nodes.GetSurePresentRef(idx);
            if (node.Kind != ExprNodeKind.Expression)
                throw new InvalidOperationException($"Node at idx {idx} is not an expression node.");

            switch (node.NodeType)
            {
                case ExpressionType.Constant:
                    return SysExpr.Constant(_tree.GetConstantValue(ref node), node.Type);
                case ExpressionType.Default:
                    return SysExpr.Default(node.Type);
                case ExpressionType.Parameter:
                    {
                        ref var parameter = ref _parametersById.Map.AddOrGetValueRef(node.ChildIdx, out var found);
                        if (found)
                            return parameter;

                        var parameterType = node.HasFlag(ParameterByRefFlag) && !node.Type.IsByRef ? node.Type.MakeByRefType() : node.Type;
                        return parameter = SysExpr.Parameter(parameterType, (string)node.Obj);
                    }
                case ExpressionType.Lambda:
                    {
                        if (_cacheLambdas)
                        {
                            var key = _tree.CanonicalNodeKey((ushort)idx);
                            ref var cached = ref _converted.Map.AddOrGetValueRef(key, out var found);
                            if (found)
                                return cached;
                            return cached = ReadLambda(idx, node.Type);
                        }
                        return ReadLambda(idx, node.Type);
                    }
                case ExpressionType.Block:
                    {
                        // Layout: children[0] = BlockExprs; children[1..] = variable decls.
                        // Register variables first so body refs resolve to the same parameter objects.
                        var children = GetChildren(idx);
                        var variables = new SysParameterExpression[children.Count - 1];
                        for (var i = 1; i < children.Count; ++i)
                            variables[i - 1] = (SysParameterExpression)ReadExpression(children.GetSurePresentRef(i));
                        var expressionIdxs = GetChildren(children.GetSurePresentRef0());
                        var expressions = new SysExpr[expressionIdxs.Count];
                        for (var i = 0; i < expressions.Length; ++i)
                            expressions[i] = ReadExpression(expressionIdxs.GetSurePresentRef(i));
                        return SysExpr.Block(node.Type, variables, expressions);
                    }
                case ExpressionType.MemberAccess:
                    {
                        var children = GetChildren(idx);
                        return SysExpr.MakeMemberAccess(children.Count != 0 ? ReadExpression(children.GetSurePresentRef0()) : null, (MemberInfo)node.Obj);
                    }
                case ExpressionType.Call:
                    {
                        var method = (MethodInfo)node.Obj;
                        var children = GetChildren(idx);
                        var hasInstance = !method.IsStatic;
                        var instance = hasInstance ? ReadExpression(children.GetSurePresentRef0()) : null;
                        var arguments = new SysExpr[children.Count - (hasInstance ? 1 : 0)];
                        for (var i = hasInstance ? 1 : 0; i < children.Count; ++i)
                            arguments[i - (hasInstance ? 1 : 0)] = ReadExpression(children.GetSurePresentRef(i));
                        return SysExpr.Call(instance, method, arguments);
                    }
                case ExpressionType.New:
                    {
                        var children = GetChildren(idx);
                        var arguments = ReadExpressions(children);
                        return node.Obj is ConstructorInfo ctor
                            ? SysExpr.New(ctor, arguments)
                            : SysExpr.New(node.Type);
                    }
                case ExpressionType.NewArrayInit:
                    return SysExpr.NewArrayInit(node.Type.GetElementType(), ReadExpressions(GetChildren(idx)));
                case ExpressionType.NewArrayBounds:
                    return SysExpr.NewArrayBounds(node.Type.GetElementType(), ReadExpressions(GetChildren(idx)));
                case ExpressionType.Invoke:
                    {
                        var children = GetChildren(idx);
                        var arguments = new SysExpr[children.Count - 1];
                        for (var i = 1; i < children.Count; ++i)
                            arguments[i - 1] = ReadExpression(children.GetSurePresentRef(i));
                        return SysExpr.Invoke(ReadExpression(children.GetSurePresentRef0()), arguments);
                    }
                case ExpressionType.Index:
                    {
                        var children = GetChildren(idx);
                        var property = (PropertyInfo)node.Obj;
                        var hasInstance = property != null || children.Count > 1;
                        var instance = hasInstance ? ReadExpression(children.GetSurePresentRef0()) : null;
                        var arguments = new SysExpr[children.Count - (hasInstance ? 1 : 0)];
                        for (var i = hasInstance ? 1 : 0; i < children.Count; ++i)
                            arguments[i - (hasInstance ? 1 : 0)] = ReadExpression(children.GetSurePresentRef(i));
                        return property != null
                            ? SysExpr.Property(instance, property, arguments)
                            : SysExpr.ArrayAccess(instance, arguments);
                    }
                case ExpressionType.Conditional:
                    {
                        var children = GetChildren(idx);
                        return SysExpr.Condition(ReadExpression(children.GetSurePresentRef0()), ReadExpression(children.GetSurePresentRef1()), ReadExpression(children.GetSurePresentRef(2)), node.Type);
                    }
                case ExpressionType.Loop:
                    {
                        var children = GetChildren(idx);
                        var childIdx = 1;
                        var breakLabel = node.HasFlag(LoopHasBreakFlag) ? ReadLabelTarget(children.GetSurePresentRef(childIdx++)) : null;
                        var continueLabel = node.HasFlag(LoopHasContinueFlag) ? ReadLabelTarget(children.GetSurePresentRef(childIdx)) : null;
                        return SysExpr.Loop(ReadExpression(children.GetSurePresentRef0()), breakLabel, continueLabel);
                    }
                case ExpressionType.Goto:
                    {
                        var children = GetChildren(idx);
                        var value = children.Count > 1 ? ReadExpression(children.GetSurePresentRef1()) : null;
                        return SysExpr.MakeGoto((GotoExpressionKind)node.Flags, ReadLabelTarget(children.GetSurePresentRef0()), value, node.Type);
                    }
                case ExpressionType.Label:
                    {
                        var children = GetChildren(idx);
                        var defaultValue = children.Count > 1 ? ReadExpression(children.GetSurePresentRef1()) : null;
                        return SysExpr.Label(ReadLabelTarget(children.GetSurePresentRef0()), defaultValue);
                    }
                case ExpressionType.Switch:
                    {
                        // Layout: switchValue, optional defaultBody, optional SwitchCases group.
                        var children = GetChildren(idx);
                        var hasDefault = node.HasFlag(SwitchHasDefaultFlag);
                        var defaultBody = hasDefault ? ReadExpression(children.GetSurePresentRef1()) : null;
                        var casesIdx = hasDefault ? 2 : 1;
                        var caseIdxs = children.Count > casesIdx ? GetChildren(children.GetSurePresentRef(casesIdx)) : default;
                        var cases = new SysSwitchCase[caseIdxs.Count];
                        for (var i = 0; i < cases.Length; ++i)
                        {
                            Debug.Assert(_tree.Nodes.GetSurePresentRef(caseIdxs.GetSurePresentRef(i)).Is(ExprNodeKind.SwitchCase));
                            var caseChildren = GetChildren(caseIdxs.GetSurePresentRef(i));
                            var testValues = new SysExpr[caseChildren.Count - 1];
                            for (var t = 0; t < testValues.Length; ++t)
                                testValues[t] = ReadExpression(caseChildren.GetSurePresentRef(t));
                            cases[i] = SysExpr.SwitchCase(ReadExpression(caseChildren.GetSurePresentRef(caseChildren.Count - 1)), testValues);
                        }
                        return SysExpr.Switch(node.Type, ReadExpression(children.GetSurePresentRef0()), defaultBody, (MethodInfo)node.Obj, cases);
                    }
                case ExpressionType.Try:
                    {
                        // Layout: body, optional finally/fault, then CatchBlock handlers as direct children.
                        var children = GetChildren(idx);
                        if (node.HasFlag(TryFaultFlag))
                            return SysExpr.TryFault(ReadExpression(children.GetSurePresentRef0()), ReadExpression(children.GetSurePresentRef1()));

                        var hasFinally = node.HasFlag(TryHasFinallyFlag);
                        var @finally = hasFinally ? ReadExpression(children.GetSurePresentRef1()) : null;
                        var handlerStart = hasFinally ? 2 : 1;

                        var handlers = new SysCatchBlock[children.Count - handlerStart];
                        for (var i = 0; i < handlers.Length; ++i)
                        {
                            ref var handler = ref _tree.Nodes.GetSurePresentRef(children.GetSurePresentRef(handlerStart + i));
                            Debug.Assert(handler.Is(ExprNodeKind.CatchBlock));
                            var handlerChildren = GetChildren(children.GetSurePresentRef(handlerStart + i));
                            var handlerChild = 0;
                            var variable = handler.HasFlag(CatchHasVariableFlag) ? (SysParameterExpression)ReadExpression(handlerChildren.GetSurePresentRef(handlerChild++)) : null;
                            var body = ReadExpression(handlerChildren.GetSurePresentRef(handlerChild++));
                            var filter = handler.HasFlag(CatchHasFilterFlag) ? ReadExpression(handlerChildren.GetSurePresentRef(handlerChild)) : null;
                            handlers[i] = SysExpr.MakeCatchBlock(handler.Type, variable, body, filter);
                        }
                        return SysExpr.TryCatchFinally(ReadExpression(children.GetSurePresentRef0()), @finally, handlers);
                    }
                case ExpressionType.MemberInit:
                    {
                        var children = GetChildren(idx);
                        var bindings = new SysMemberBinding[children.Count - 1];
                        for (var i = 1; i < children.Count; ++i)
                            bindings[i - 1] = ReadMemberBinding(children.GetSurePresentRef(i));
                        return SysExpr.MemberInit((NewExpression)ReadExpression(children.GetSurePresentRef0()), bindings);
                    }
                case ExpressionType.ListInit:
                    {
                        var children = GetChildren(idx);
                        var initializers = new SysElementInit[children.Count - 1];
                        for (var i = 1; i < children.Count; ++i)
                            initializers[i - 1] = ReadElementInit(children.GetSurePresentRef(i));
                        return SysExpr.ListInit((NewExpression)ReadExpression(children.GetSurePresentRef0()), initializers);
                    }
                case ExpressionType.TypeIs:
                    return SysExpr.TypeIs(ReadExpression(GetChildren(idx).GetSurePresentRef0()), (Type)node.Obj);
                case ExpressionType.TypeEqual:
                    return SysExpr.TypeEqual(ReadExpression(GetChildren(idx).GetSurePresentRef0()), (Type)node.Obj);
                case ExpressionType.Quote:
                    return SysExpr.Quote(ReadExpression(node.ChildIdx));
                case ExpressionType.Throw:
                    return node.ChildCount == 0
                        ? SysExpr.Rethrow(node.Type)
                        : SysExpr.Throw(ReadExpression(node.ChildIdx), node.Type);
                case ExpressionType.Dynamic:
                    {
                        var children = GetChildren(idx);
                        ref var delegateNode = ref _tree.Nodes.GetSurePresentRef(children.GetSurePresentRef0());
                        Debug.Assert(delegateNode.Is(ExprNodeKind.ObjectReference));
                        var delegateType = (Type)delegateNode.Obj;
                        var arguments = new SysExpr[children.Count - 1];
                        for (var i = 1; i < children.Count; ++i)
                            arguments[i - 1] = ReadExpression(children.GetSurePresentRef(i));
                        return SysExpr.MakeDynamic(delegateType, (CallSiteBinder)node.Obj, arguments);
                    }
                case ExpressionType.RuntimeVariables:
                    {
                        var children = GetChildren(idx);
                        var variables = new SysParameterExpression[children.Count];
                        for (var i = 0; i < children.Count; ++i)
                            variables[i] = (SysParameterExpression)ReadExpression(children.GetSurePresentRef(i));
                        return SysExpr.RuntimeVariables(variables);
                    }
                case ExpressionType.DebugInfo:
                    {
                        if (node.Obj is DebugInfoData d)
                        {
                            var doc = SysExpr.SymbolDocument(d.FileName);
                            return d.StartLine == 0xfeefee && d.StartColumn == 0 && d.EndLine == 0xfeefee && d.EndColumn == 0
                                ? SysExpr.ClearDebugInfo(doc)
                                : SysExpr.DebugInfo(doc, d.StartLine, d.StartColumn, d.EndLine, d.EndColumn);
                        }
                        var children = GetChildren(idx);
                        ReadUInt16Pair(children.GetSurePresentRef0(), out var startLine, out var startColumn);
                        ReadUInt16Pair(children.GetSurePresentRef1(), out var endLine, out var endColumn);
                        return SysExpr.DebugInfo(SysExpr.SymbolDocument((string)node.Obj), startLine, startColumn, endLine, endColumn);
                    }
                default:
                    if (node.ChildCount == 1)
                    {
                        var method = node.Obj as MethodInfo;
                        return SysExpr.MakeUnary(node.NodeType, ReadExpression(GetChildren(idx).GetSurePresentRef0()), node.Type, method);
                    }

                    if (node.ChildCount >= 2)
                    {
                        var children = GetChildren(idx);
                        var left = ReadExpression(children.GetSurePresentRef0());
                        var right = ReadExpression(children.GetSurePresentRef1());
                        if (node.HasFlag(BinaryReferenceComparisonFlag))
                            return node.NodeType == ExpressionType.Equal
                                ? SysExpr.ReferenceEqual(left, right)
                                : SysExpr.ReferenceNotEqual(left, right);
                        var conversion = children.Count > 2 ? (LambdaExpression)ReadExpression(children.GetSurePresentRef(2)) : null;
                        return SysExpr.MakeBinary(node.NodeType, left, right,
                            node.HasFlag(BinaryLiftedToNullFlag), (MethodInfo)node.Obj, conversion);
                    }

                    throw new NotSupportedException($"Reconstruction of `ExpressionType.{node.NodeType}` is not supported yet.");
            }
        }

        private SysLabelTarget ReadLabelTarget(int idx)
        {
            ref var node = ref _tree.Nodes.GetSurePresentRef(idx);
            Debug.Assert(node.Is(ExprNodeKind.LabelTarget));
            ref var label = ref _labelsById.Map.AddOrGetValueRef(node.ChildIdx, out var found);
            if (found)
                return label;

            return label = SysExpr.Label(node.Type, (string)node.Obj);
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2077",
            Justification = "Flat expression round-trip stores the runtime type metadata explicitly for reconstruction.")]
        private SysExpr ReadLambda(int idx, Type delegateType)
        {
            // Layout: children[0] = body, children[1..n] = parameter decl nodes.
            // Body is read first; parameter refs inside it are resolved via _parametersById
            // even before the decl nodes at children[1..n] are visited (out-of-order decl).
            var children = GetChildren(idx);
            var body = ReadExpression(children.GetSurePresentRef0());
            var parameters = new SysParameterExpression[children.Count - 1];
            for (var i = 1; i < children.Count; ++i)
                parameters[i - 1] = (SysParameterExpression)ReadExpression(children.GetSurePresentRef(i));
            return SysExpr.Lambda(delegateType, body, parameters);
        }

        private void ReadUInt16Pair(int idx, out int first, out int second)
        {
            ref var node = ref _tree.Nodes.GetSurePresentRef(idx);
            Debug.Assert(node.Is(ExprNodeKind.UInt16Pair));
            first = node.ChildIdx;
            second = node.ChildCount;
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        private SysMemberBinding ReadMemberBinding(int idx)
        {
            ref var node = ref _tree.Nodes.GetSurePresentRef(idx);
            var member = (MemberInfo)node.Obj;
            switch (node.Kind)
            {
                case ExprNodeKind.MemberAssignment:
                    return SysExpr.Bind(member, ReadExpression(GetChildren(idx).GetSurePresentRef0()));
                case ExprNodeKind.MemberMemberBinding:
                    {
                        var childIdxs = GetChildren(idx);
                        var bindings = new SysMemberBinding[childIdxs.Count];
                        for (var i = 0; i < childIdxs.Count; ++i)
                            bindings[i] = ReadMemberBinding(childIdxs.GetSurePresentRef(i));
                        return SysExpr.MemberBind(member, bindings);
                    }
                case ExprNodeKind.MemberListBinding:
                    {
                        var childIdxs = GetChildren(idx);
                        var initializers = new SysElementInit[childIdxs.Count];
                        for (var i = 0; i < childIdxs.Count; ++i)
                            initializers[i] = ReadElementInit(childIdxs.GetSurePresentRef(i));
                        return SysExpr.ListBind(member, initializers);
                    }
                default:
                    throw new InvalidOperationException($"Node at idx {idx} is not a member binding node.");
            }
        }

        [RequiresUnreferencedCode(Trimming.Message)]
        private SysElementInit ReadElementInit(int idx)
        {
            ref var node = ref _tree.Nodes.GetSurePresentRef(idx);
            Debug.Assert(node.Is(ExprNodeKind.ElementInit));
            return SysExpr.ElementInit((MethodInfo)node.Obj, ReadExpressions(GetChildren(idx)));
        }

        private ChildIdxs GetChildren(int idx) => ExprTree.GetChildren(ref _tree, idx);

        [RequiresUnreferencedCode(Trimming.Message)]
        private SysExpr[] ReadExpressions(in ChildIdxs childIdxs)
        {
            var expressions = new SysExpr[childIdxs.Count];
            for (var i = 0; i < expressions.Length; ++i)
                expressions[i] = ReadExpression(childIdxs.GetSurePresentRef(i));
            return expressions;
        }

    }

    private static ChildIdxs GetChildren(ref ExprTree tree, int idx)
    {
        ref var node = ref tree.Nodes.GetSurePresentRef(idx);
        if (node.NodeType == ExpressionType.Constant || node.ChildCount == 0 || node.ChildIdx == 0)
            return default;
        var count = node.ChildCount;
        ChildIdxs children = default;
        // Stop after ChildCount. Also stop if the sibling chain hits 0 or loops back to this
        // owner (last-child.NextIdx is the parent up-link).
        var childIdx = node.ChildIdx;
        for (var i = 0; i < count && childIdx != 0 && childIdx != idx; ++i)
        {
            children.Add(childIdx);
            childIdx = tree.Nodes.GetSurePresentRef(childIdx).NextIdx;
        }
        return children;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static object ReadInlineValue(Type type, uint data)
    {
        if (type.IsEnum)
            return Enum.ToObject(type, Type.GetTypeCode(Enum.GetUnderlyingType(type)) switch
            {
                TypeCode.Byte => (object)(byte)data,
                TypeCode.SByte => (object)(sbyte)(byte)data,
                TypeCode.Char => (object)(char)(ushort)data,
                TypeCode.Int16 => (object)(short)(ushort)data,
                TypeCode.UInt16 => (object)(ushort)data,
                TypeCode.Int32 => (object)(int)data,
                TypeCode.UInt32 => (object)data,
                var tc => FlatExpressionThrow.UnsupportedInlineConstantType<object>(type, tc)
            });
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => (object)(data != 0),
            TypeCode.Byte => (object)(byte)data,
            TypeCode.SByte => (object)(sbyte)(byte)data,
            TypeCode.Char => (object)(char)(ushort)data,
            TypeCode.Int16 => (object)(short)(ushort)data,
            TypeCode.UInt16 => (object)(ushort)data,
            TypeCode.Int32 => (object)(int)data,
            TypeCode.UInt32 => (object)data,
            TypeCode.Single => (object)BitConverter.UInt32BitsToSingle(data),
            _ => FlatExpressionThrow.UnsupportedInlineConstantType<object>(type)
        };
    }
}

/// <summary>Throw helpers that prevent bare <c>throw</c> from blocking inlining of hot-path callers.</summary>
internal static class FlatExpressionThrow
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static T UnsupportedInlineConstantType<T>(Type type) =>
        throw new NotSupportedException($"Cannot reconstruct inline constant of type {type}");

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static T UnsupportedInlineConstantType<T>(Type type, TypeCode tc) =>
        throw new NotSupportedException($"Cannot reconstruct inline constant of type {type} with TypeCode {tc}");

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static T UnsupportedInlineConstantType<T>(object value, TypeCode tc) =>
        throw new NotSupportedException($"Cannot convert value '{value}' of TypeCode {tc} to an inline constant");
}

/// <summary>Provides conversions from System expression trees to <see cref="ExprTree"/>.</summary>
public static class FlatExpressionExtensions
{
    /// <summary>Flattens a System.Linq expression tree into a new <see cref="ExprTree"/>.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public static ExprTree ToFlatExpression(this SysExpr expression)
    {
        ExprTree tree = default;
        tree.FromSysExpr(expression);
        return tree;
    }

    /// <summary>Flattens a System.Linq expression tree into the supplied <see cref="ExprTree"/>.</summary>
    [RequiresUnreferencedCode(Trimming.Message)]
    public static ref ExprTree ToFlatExpression(this SysExpr expression, ref ExprTree exprTree)
    {
        exprTree.FromSysExpr(expression);
        return ref exprTree;
    }
}
