# FastExpressionCompiler

<img src="./logo.png" alt="logo"/>

[DryIoc]: https://github.com/dadhi/DryIoc
[ExpressionToCodeLib]: https://github.com/EamonNerbonne/ExpressionToCode
[ExpressionTree]: https://msdn.microsoft.com/en-us/library/mt654263.aspx
[Marten]: https://github.com/JasperFx/marten
[Rebus]: https://github.com/rebus-org/Rebus
[StructureMap]: https://github.com/structuremap/structuremap
[Lamar]: https://github.com/JasperFx/lamar
[NServiceBus]: https://github.com/Particular/NServiceBus/pull/5071

[LINQ2DB]: https://github.com/linq2db/linq2db/pull/1277
[Moq]: https://github.com/moq/moq4/issues/504#issuecomment-406714210
[Apex.Serialization]: https://github.com/dbolin/Apex.Serialization
[MapsterMapper]: https://github.com/MapsterMapper/Mapster 

[![Latest Release Notes](https://img.shields.io/badge/latest%20release%20notes-v6.0.0-blue)](https://github.com/dadhi/FastExpressionCompiler/releases/tag/v6.0.0)[![License](https://img.shields.io/github/license/dadhi/FastExpressionCompiler.svg)](http://opensource.org/licenses/MIT)[![Build Windows,Ubuntu](https://github.com/dadhi/FastExpressionCompiler/actions/workflows/build.yml/badge.svg)](https://github.com/dadhi/FastExpressionCompiler/actions/workflows/build.yml)

Targets .NET 8, 10, 11, .NET 4.7.2, .NET Standard 2.1

NuGet packages:

- FastExpressionCompiler [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler)](https://www.nuget.org/packages/FastExpressionCompiler)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler)
  * sources package: FastExpressionCompiler.src [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler.src)](https://www.nuget.org/packages/FastExpressionCompiler.src)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler.src)
  * sources with the public code made internal: FastExpressionCompiler.Internal.src [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler.Internal.src)](https://www.nuget.org/packages/FastExpressionCompiler.Internal.src)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler.Internal.src)
- FastExpressionCompiler.LightExpression [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler.LightExpression)](https://www.nuget.org/packages/FastExpressionCompiler.LightExpression)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler.LightExpression)  
  * sources package: FastExpressionCompiler.LightExpression.src [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler.LightExpression.src)](https://www.nuget.org/packages/FastExpressionCompiler.LightExpression.src)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler.LightExpression.src)  
  * sources with the public code made internal: FastExpressionCompiler.LightExpression.Internal.src [![NuGet Version](https://img.shields.io/nuget/v/FastExpressionCompiler.LightExpression.Internal.src)](https://www.nuget.org/packages/FastExpressionCompiler.LightExpression.Internal.src)![NuGet Downloads](https://img.shields.io/nuget/dt/FastExpressionCompiler.LightExpression.Internal.src)

The project was originally a part of the [DryIoc], so check it out ;-)

## The problem

[ExpressionTree] compilation is used by the wide variety of tools, e.g. IoC/DI containers, Serializers, ORMs and OOMs.
But `Expression.Compile()` is just slow. 
Moreover the compiled delegate may be slower than the manually created delegate because of the [reasons](https://blogs.msdn.microsoft.com/seteplia/2017/02/01/dissecting-the-new-constraint-in-c-a-perfect-example-of-a-leaky-abstraction/):

_TL;DR;_
> Expression.Compile creates a DynamicMethod and associates it with an anonymous assembly to run it in a sand-boxed environment. This makes it safe for a dynamic method to be emitted and executed by partially trusted code but adds some run-time overhead.

See also [a deep dive to Delegate internals](https://mattwarren.org/2017/01/25/How-do-.NET-delegates-work/#different-types-of-delegates).


## The solution

The FastExpressionCompiler `.CompileFast()` extension method is __10-40x times faster__ than `.Compile()`.  
The compiled delegate may be _in some cases_ a lot faster than the one produced by `.Compile()`.

__Note:__ The actual performance may vary depending on the multiple factors: 
platform, how complex is expression, does it have a closure, does it contain nested lambdas, etc.

In addition, the memory consumption taken by the compilation will be much smaller (check the `Allocated` column in the [benchmarks](#benchmarks) below).

## Benchmarks

**Updated to .NET 11.0**

```ini
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core i9-8950HK CPU 2.90GHz (Coffee Lake), 1 CPU, 12 logical and 6 physical cores
.NET SDK 10.0.400
  [Host]     : .NET 10.0.11 (10.0.11, 10.0.1126.37416), X64 RyuJIT x86-64-v3
  Job-RMOVLD : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

EnvironmentVariables=DOTNET_ROLL_FORWARD=LatestMajor
```

### Hoisted expression with the constructor and two arguments in closure

```cs
var a = new A();
var b = new B();
Expression<Func<X>> e = () => new X(a, b);
```

Compiling expression:

| Method      | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
| ----------- | ---------: | --------: | --------: | ----: | ------: | ---: | -----: | -----: | --------: | ----------: |
| CompileFast |   2.579 μs | 0.0508 μs | 0.1218 μs |  1.00 |    0.07 |    1 | 0.1221 | 0.0916 |     782 B |        1.00 |
| Compile     | 182.901 μs | 3.6500 μs | 9.0898 μs | 71.09 |    4.82 |    2 | 0.7324 |      - |    4600 B |        5.88 |

Invoking the compiled delegate (comparing to the direct constructor call):

| Method                | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
| --------------------- | -------: | --------: | --------: | ----: | ------: | ---: | -----: | --------: | ----------: |
| DirectConstructorCall | 7.347 ns | 0.2318 ns | 0.6798 ns |  1.01 |    0.13 |    1 | 0.0051 |      32 B |        1.00 |
| CompiledLambda        | 8.172 ns | 0.2441 ns | 0.7199 ns |  1.12 |    0.14 |    2 | 0.0051 |      32 B |        1.00 |
| FastCompiledLambda    | 8.510 ns | 0.2317 ns | 0.5595 ns |  1.17 |    0.13 |    2 | 0.0051 |      32 B |        1.00 |


### Hoisted expression with the static method and two nested lambdas and two arguments in closure

```cs
var a = new A();
var b = new B();
Expression<Func<X>> getXExpr = () => CreateX((aa, bb) => new X(aa, bb), new Lazy<A>(() => a), b);
```

Compiling expression:

| Method      | Mean       | Error      | StdDev      | Median     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
| ----------- | ---------: | ---------: | ----------: | ---------: | ----: | ------: | ---: | -----: | -----: | --------: | ----------: |
| CompileFast |   9.535 μs |  0.1964 μs |   0.5636 μs |   9.453 μs |  1.00 |    0.08 |    1 | 0.3967 | 0.3662 |    2.6 KB |        1.00 |
| Compile     | 672.055 μs | 51.0347 μs | 149.6760 μs | 611.696 μs | 70.72 |   16.20 |    2 | 1.9531 | 0.9766 |  12.05 KB |        4.64 |

Invoking compiled delegate comparing to direct method call:

| Method              | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
| ------------------- | ----------: | --------: | --------: | ----------: | ----: | ------: | ---: | -----: | --------: | ----------: |
| Invoke_CompiledFast |    37.74 ns |  0.738 ns |  1.864 ns |    38.05 ns |  0.93 |    0.07 |    1 | 0.0166 |     104 B |        0.65 |
| DirectMethodCall    |    40.63 ns |  0.877 ns |  2.415 ns |    40.64 ns |  1.00 |    0.09 |    2 | 0.0255 |     160 B |        1.00 |
| Invoke_Compiled     | 1,149.84 ns | 22.820 ns | 51.040 ns | 1,128.40 ns | 28.40 |    2.14 |    3 | 0.0381 |     248 B |        1.55 |


### Manually composed expression with parameters and closure

```cs
var a = new A();
var bParamExpr = Expression.Parameter(typeof(B), "b");
var expr = Expression.Lambda(
    Expression.New(_ctorX,
        Expression.Constant(a, typeof(A)), bParamExpr),
    bParamExpr);
```

Compiling expression:

| Method                       | Mean       | Error     | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
| ---------------------------- | ---------: | --------: | ---------: | ----: | ------: | ---: | -----: | -----: | --------: | ----------: |
| CompileFast_FlatExpression   |   2.572 μs | 0.0720 μs |  0.2067 μs |  0.94 |    0.10 |    1 | 0.1068 | 0.0992 |     687 B |        1.00 |
| CompileFast_SystemExpression |   2.756 μs | 0.0772 μs |  0.2139 μs |  1.01 |    0.11 |    1 | 0.1068 | 0.0992 |     687 B |        1.00 |
| CompileFast_LightExpression  |   2.761 μs | 0.0714 μs |  0.2094 μs |  1.01 |    0.11 |    1 | 0.1068 | 0.0763 |     686 B |        1.00 |
| Compile_SystemExpression     | 150.592 μs | 4.2603 μs | 11.9462 μs | 54.97 |    6.05 |    2 | 0.7324 | 0.4883 |    4855 B |        7.07 |

Invoking the compiled delegate compared to the normal delegate and the direct call:

| Method                        | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
| ----------------------------- | -------: | -------: | -------: | -------: | ----: | ------: | ---: | -----: | --------: | ----------: |
| DirectCall                    | 10.71 ns | 0.213 ns | 0.501 ns | 10.61 ns |  1.00 |    0.07 |    1 | 0.0051 |      32 B |        1.00 |
| Compiled_SystemExpression     | 11.22 ns | 0.223 ns | 0.446 ns | 11.22 ns |  1.05 |    0.06 |    1 | 0.0051 |      32 B |        1.00 |
| CompiledFast_LightExpression  | 11.28 ns | 0.207 ns | 0.183 ns | 11.28 ns |  1.06 |    0.05 |    1 | 0.0051 |      32 B |        1.00 |
| CompiledFast_FlatExpression   | 11.58 ns | 0.230 ns | 0.455 ns | 11.38 ns |  1.08 |    0.06 |    1 | 0.0051 |      32 B |        1.00 |
| CompiledFast_SystemExpression | 11.80 ns | 0.235 ns | 0.623 ns | 11.58 ns |  1.10 |    0.08 |    1 | 0.0051 |      32 B |        1.00 |


### FlatExpression vs LightExpression vs System.Linq.Expressions

`FastExpressionCompiler.LightExpression.Expression` is the lightweight version of `System.Linq.Expressions.Expression`. 
It is designed to be a __drop-in replacement__ for the System Expression - just install the __FastExpressionCompiler.LightExpression__ package instead of __FastExpressionCompiler__ and replace the usings

```cs
using System.Linq.Expressions;
using static System.Linq.Expressions.Expression;
```

with

```cs
using static FastExpressionCompiler.LightExpression.Expression;
namespace FastExpressionCompiler.LightExpression.UnitTests
```

You may look at it as a bare-bone wrapper for the computation operation node which helps you to compose the computation tree (without messing with the IL emit directly).
It __won't validate operations compatibility__ for the tree the way `System.Linq.Expression` does it, and partially why it is so slow.
Hopefully you are checking the expression arguments yourself and not waiting for the `Expression` exceptions to blow-up.

`FastExpressionCompiler.FlatExpression` goes further by storing the expression tree as a flat, index-linked `ExprTree` value type (24-byte `ExprNode` entries backed by an inline buffer), avoiding per-node heap allocations and compiling directly without a tree-collection walk.

[Sample expression](https://github.com/dadhi/FastExpressionCompiler/blob/6da130c62f6adaa293f34a1a0c19ea4522f9c989/test/FastExpressionCompiler.LightExpression.UnitTests/LightExpressionTests.cs#L167)

Creating the expression:

| Method                  | Mean       | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
| ----------------------- | ---------: | -------: | -------: | -------: | ----: | ------: | ---: | -----: | --------: | ----------: |
| Create_LightExpression  |   169.9 ns |  3.46 ns |  9.00 ns | 169.1 ns |  1.00 |    0.07 |    1 | 0.0827 |     520 B |        1.00 |
| Create_FlatExpression   |   180.9 ns |  3.63 ns |  8.05 ns | 180.3 ns |  1.07 |    0.07 |    2 |      - |         - |        0.00 |
| Create_SystemExpression | 1,012.0 ns | 20.79 ns | 60.96 ns | 986.1 ns |  5.97 |    0.48 |    3 | 0.2060 |    1304 B |        2.51 |

Creating and compiling:

| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
| --------------------------------------- | ---------: | --------: | --------: | ----: | ------: | ---: | -----: | -----: | --------: | ----------: |
| Create_FlatExpression_and_CompileFast   |   3.261 μs | 0.0646 μs | 0.1061 μs |  0.91 |    0.05 |    1 | 0.1373 | 0.1221 |     934 B |        0.59 |
| Create_LightExpression_and_CompileFast  |   3.589 μs | 0.0713 μs | 0.1776 μs |  1.00 |    0.07 |    2 | 0.2441 | 0.2136 |    1584 B |        1.00 |
| Create_SystemExpression_and_CompileFast |   4.897 μs | 0.0972 μs | 0.2175 μs |  1.37 |    0.09 |    3 | 0.3662 | 0.3357 |    2328 B |        1.47 |
| Create_SystemExpression_and_Compile     | 243.983 μs | 4.6548 μs | 4.7802 μs | 68.15 |    3.59 |    4 | 0.9766 | 0.4883 |    7253 B |        4.58 |


## Difference between FastExpressionCompiler, LightExpression, and FlatExpression

FastExpressionCompiler

- Provides the `CompileFast` extension methods for the `System.Linq.Expressions.LambdaExpression`.

FastExpressionCompiler.LightExpression

- Provides the `CompileFast` extension methods for `FastExpressionCompiler.LightExpression.LambdaExpression`.
- Provides the drop-in expression replacement with the less consumed memory and the faster construction at the cost of the less validation.
- Includes its own `ExpressionVisitor`.
- Supports `ToExpression` method to convert back **to the** `System.Linq.Expressions.Expression`.
- Supports `ToLightExpression` conversion method to convert **from the** `System.Linq.Expressions.Expression` to `FastExpressionCompiler.LightExpression.Expression`.

FastExpressionCompiler.FlatExpression

- Stores nodes in a flat `ExprTree` value type (zero heap allocations for trees up to 32 nodes, reusable via `Reset()`).
- Provides `CompileFast` directly over `ref ExprTree`.
- Supports `ToCSharpString()` and `ToExpression()` directly on `ExprTree`.

Both FastExpressionCompiler and FastExpressionCompiler.LightExpression

- Support `ToCSharpString()` method to output the compilable C# code represented by the expression.
- Support `ToExpressionString()` method to output the expression construction C# code, so given the expression object you'll get e.g. `Expression.Lambda(Expression.New(...))`.


## Who's using it

[Marten], [Rebus], [StructureMap], [Lamar], [ExpressionToCodeLib], [NServiceBus], [LINQ2DB], [MapsterMapper]

Considering: [Moq], [Apex.Serialization]


## How to use

Install from the NuGet and add the `using FastExpressionCompiler;` and replace the call to the `.Compile()` with the `.CompileFast()` extension method.

__Note:__ `CompileFast` has an optional parameter `bool ifFastFailedReturnNull = false` to disable fallback to `Compile`.

### Examples

Hoisted lambda expression (created by the C# Compiler):

```cs
var a = new A(); var b = new B();
Expression<Func<X>> expr = () => new X(a, b);

var getX = expr.CompileFast();
var x = getX();
```

Manually composed lambda expression:

```cs
var a = new A();
var bParamExpr = Expression.Parameter(typeof(B), "b");
var expr = Expression.Lambda<Func<B, X>>(
    Expression.New(_ctorX,
        Expression.Constant(a, typeof(A)), bParamExpr),
    bParamExpr);

var f = expr.CompileFast();
var x = f(new B());
```

__Note:__ You may simplify Expression usage and enable faster refactoring with the C# `using static` statement:

```cs
using static System.Linq.Expressions.Expression;
// or
// using static FastExpressionCompiler.LightExpression.Expression;

var a = new A();
var bParamExpr = Parameter(typeof(B), "b");
var expr = Lambda<Func<B, X>>(
    New(_ctorX, Constant(a, typeof(A)), bParamExpr),
    bParamExpr);

var f = expr.CompileFast();
var x = f(new B());
```


## How it works

The idea is to provide the fast compilation for the supported expression types
and fallback to the system `Expression.Compile()` for the not supported types:

### What's not supported yet

**FEC does not support yet:** 

- `Quote`
- `Dynamic`
- `RuntimeVariables`
- `DebugInfo`
- `MemberInit` with the `MemberMemberBinding` and the `ListMemberBinding` binding types
- `NewArrayInit` multi-dimensional array initializer is not supported yet

To find what nodes are not supported in your expression you may use the technic described below in the [Diagnostics](#diagnostics) section. 

The compilation is done by traversing the expression nodes and emitting the IL. 
The code is tuned for the performance and the minimal memory consumption. 

The expression is traversed twice:

- 1st round is to collect the constants and nested lambdas into the closure objects.
- 2nd round is to emit the IL code and create the delegate using the `DynamicMethod`.

If visitor finds the not supported expression node or the error condition, 
the compilation is aborted, and `null` is returned enabling the fallback to System `.Compile()`.


## Diagnostics and Code Generation

FEC V3 has added powerful diagnostics and code generation tools.

### Diagnostics

You may pass the optional `CompilerFlags.EnableDelegateDebugInfo`  into the `CompileFast` methods.

`EnableDelegateDebugInfo` adds the diagnostic info into the compiled delegate including its source Expression and compiled IL code. 

It can be used as following:

```cs
System.Linq.Expressions.Expression<Func<int, Func<int>>> e = 
  n => () => n + 1;
var f = e.CompileFast(flags: CompilerFlags.EnableDelegateDebugInfo);
var d = f.TryGetDebugInfo();
d.PrintExpression();
d.PrintCSharp();
d.PrintIL(); // available in NET8+
```

<details><summary>Expand to see the output of the above code...</summary>


Output of `d.PrintExpression()` is the valid C#:

```cs
var p = new ParameterExpression[1]; // the parameter expressions
var e = new Expression[3]; // the unique expressions
var expr = Lambda<Func<int, Func<int>>>(
  e[0]=Lambda<Func<int>>(
      e[1]=MakeBinary(ExpressionType.Add,
          p[0]=Parameter(typeof(int), "n"),
          e[2]=Constant(1)), new ParameterExpression[0]),
  p[0 // (int n)
      ]);
```

Output of `d.PrintCSharp()` is the valid C#:

```cs
var @cs = (Func<int, Func<int>>)((int n) => //Func<int>
    (Func<int>)(() => //int
        n + 1));
```

Output of `d.PrintIL()` (includes the IL of the nested lambda):

```
<Caller>
0   ldarg.0
1   ldfld object[] ExpressionCompiler.ArrayClosure.ConstantsAndNestedLambdas
6   stloc.0
7   ldloc.0
8   ldc.i4.0
9   ldelem.ref
10  stloc.1
11  ldloc.1
12  ldc.i4.1
13  newarr object
18  stloc.2
19  ldloc.2
20  stfld object[] ExpressionCompiler.NestedLambdaForNonPassedParams.NonPassedParams
25  ldloc.2
26  ldc.i4.0
27  ldarg.1
28  box int
33  stelem.ref
34  ldloc.1
35  ldfld object ExpressionCompiler.NestedLambdaForNonPassedParams.NestedLambda
40  ldloc.2
41  ldloc.1
42  ldfld object[] ExpressionCompiler.NestedLambdaForNonPassedParamsWithConstants.ConstantsAndNestedLambdas
47  newobj ExpressionCompiler.ArrayClosureWithNonPassedParams(System.Object[], System.Object[])
52  call Func<int> ExpressionCompiler.CurryClosureFuncs.Curry(System.Func`2[FastExpressionCompiler.LightExpression.ExpressionCompiler+ArrayClosure,System.Int32], ArrayClosure)
57  ret
</Caller>
<0_nested_in_Caller>
0   ldarg.0
1   ldfld object[] ExpressionCompiler.ArrayClosureWithNonPassedParams.NonPassedParams
6   ldc.i4.0
7   ldelem.ref
8   unbox.any int
13  ldc.i4.1
14  add
15  ret
</0_nested_in_Caller>
```

</details>


### ThrowOnNotSupportedExpression and NotSupported_ flags

FEC V3.1 has added the compiler flag `CompilerFlags.ThrowOnNotSupportedExpression`.
When passed to `CompileFast(flags: CompilerFlags.ThrowOnNotSupportedExpression)` and the expression contains not (yet) supported Expression node the compilation will throw the exception instead of returning `null`.

To get the whole list of the not yet supported cases you may check in `Result.NotSupported_` enum values.


### Label validation

FEC checks the labels and jumps with the same rules as `System.Linq.Expressions` and throws the `InvalidOperationException` for the ambiguous jump,
the jump into the expression or into the block with the value, the label defined again in the scope where it is already visible,
the jump out of the `finally` or `fault` block, and the `Rethrow` outside of the `catch` body.
The info is collected together with the other info in the single pass over the expression tree.


### Code Generation

The Code Generation capabilities are available via the `ToCSharpString` and `ToExpressionString` extension methods.

**Note:** When converting the source expression to either C# code or to the Expression construction code you may find 
the `// NOT_SUPPORTED_EXPRESSION` comments marking the not supported yet expressions by FEC. So you may test the presence or absence of this comment.


## Upcoming V7 Breaking Changes

The following changes apply to the upcoming FEC V7 release (normal `CompileFast` / `TryCompile*` callers are unaffected unless inspecting compiled delegate internals or low-level compiler types):

1. **Specialized delegate closure targets (`Delegate.Target`)**:
   - Without `CompilerFlags.EnableDelegateDebugInfo`, compiled delegates no longer wrap every closure in `ExpressionCompiler.ArrayClosure`:
     - **0 closure items**: binds the shared `ExpressionCompiler.EmptyArrayClosure` (unchanged).
     - **1 constant or 1 non-capturing nested lambda**: `Delegate.Target` is the item object directly (no closure allocation).
     - **2+ items or pre-created `object[]` closures**: `Delegate.Target` is the `object[]` directly.
     - **Captured-variable nested lambdas**: `Delegate.Target` is a merged `ArrayClosureWithNonPassedParams` subclass instead of a `CurryClosureFuncs`/`CurryClosureActions` wrapper holding a separate closure object.
   - With `CompilerFlags.EnableDelegateDebugInfo`, delegates still bind `DebugArrayClosure`, so `TryGetDebugInfo()` and `EnumerateNestedLambdas()` are unaffected.
2. **Low-level `ExpressionCompiler` types**:
   - `CompilerContext` is now a `ref struct`; `Constants` changed from `SmallList<object>` to `SmallList<object, Stack4<object>, NoArrayPool<object>>`, and `ConstantUsageThenVarIndex` widened from `Stack2<short>` to `Stack4<short>` (with negative hoisted local slot encoding `-(varIndex + 1)`).
   - `NestedLambdaForNonPassedParams.NonPassedParams` (and `NonPassedParamsField`) were removed for thread safety; `ConstantsAndNestedLambdas` moved onto `NestedLambdaForNonPassedParams` (inherited by `NestedLambdaForNonPassedParamsWithConstants`).
   - `NestedLambdaInfo.LambdaVarIndex` and `EmittingVisitor.TryEmitNonByRefNonValueTypeParameter` were removed.


## Additional optimizations

1. Using `FastExpressionCompiler.LightExpression.Expression` instead of `System.Linq.Expressions.Expression` for the faster expression creation.  
2. Using `.TryCompileWithPreCreatedClosure` and `.TryCompileWithoutClosure` methods when you know the expression at hand and may skip the first traversing round, e.g. for the "static" expression which does not contain the bound constants. __Note:__ You cannot skip the 1st round if the expression contains the `Block`, `Try`, or `Goto` expressions.

---
<a target="_blank" href="https://icons8.com/icons/set/bitten-ice-pop">Bitten Ice Pop icon</a> icon by <a target="_blank" href="https://icons8.com">Icons8</a>
