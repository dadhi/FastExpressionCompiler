using System;
using System.Collections.Generic;
using SysExpr = System.Linq.Expressions.Expression;

#if LIGHT_EXPRESSION
namespace FastExpressionCompiler.LightExpression.UnitTests;
#elif FLAT_EXPRESSION
namespace FastExpressionCompiler.FlatExpression.UnitTests;
#else
namespace FastExpressionCompiler.UnitTests;
#endif
public struct CompoundAssignmentExceptionRegressionTests : ITestX
{
    public void Run(TestRun t)
    {
        Nullable_targets_accept_exception_block_rhs(t);
        Array_index_spills_preserve_order_at_each_supported_rank(t);
        Throwing_rhs_runs_finally_without_writeback(t);
    }

    public sealed class Box
    {
        public int? Stored;
        public int Gets, Sets;
        public List<string> Events;
        public int? Value
        {
            get
            {
                ++Gets;
                Events?.Add("get");
                return Stored;
            }

            set
            {
                ++Sets;
                Events?.Add("set");
                Stored = value;
            }
        }

        public int? this[int index]
        {
            get
            {
                ++Gets;
                Events?.Add("get");
                return Stored;
            }

            set
            {
                ++Sets;
                Events?.Add("set");
                Stored = value;
            }
        }
    }

    public delegate int RefInt(ref int value, Func<int> right);
    public delegate int? RefNullableInt(ref int? value, Func<int?> right);
    public static int? AddNullable(int? left, int? right) => left + right;
    public void Nullable_targets_accept_exception_block_rhs(TestContext t)
    {
        foreach (var kind in new[]
        {
            "field",
            "property",
            "index",
            "array",
            "matrix"
        }

        )
            foreach (var left in new int? []
            {
                null,
                5
            }

            )
                foreach (var right in new int? []
                {
                    null,
                    3
                }

                )
                {
                    var box = new Box
                    {
                        Stored = left
                    };
                    var array = new[]
                    {
                        left
                    };
                    var matrix = new int? [, ]
                    {
                        {
                            left
                        }
                    };
                    var receivers = 0;
                    var indexes = 0;
                    var rightCalls = 0;
                    Func<Box> receiver = () =>
                    {
                        ++receivers;
                        return box;
                    };
                    Func<int> index = () =>
                    {
                        ++indexes;
                        return 0;
                    };
                    Func<int?> rhs = () =>
                    {
                        ++rightCalls;
                        return right;
                    };
                    var obj = SysExpr.Invoke(SysExpr.Constant(receiver));
                    var idx = SysExpr.Invoke(SysExpr.Constant(index));
                    System.Linq.Expressions.Expression target = kind switch
                    {
                        "field" => SysExpr.Field(obj, nameof(Box.Stored)),
                        "property" => SysExpr.Property(obj, nameof(Box.Value)),
                        "index" => SysExpr.MakeIndex(obj, typeof(Box).GetProperty("Item"), new[] { idx }),
                        "array" => SysExpr.ArrayAccess(SysExpr.Constant(array), idx),
                        _ => SysExpr.ArrayAccess(SysExpr.Constant(matrix), idx, SysExpr.Constant(0))};
                    var body = SysExpr.AddAssign(target, SysExpr.TryCatch(SysExpr.Invoke(SysExpr.Constant(rhs)), SysExpr.Catch(typeof(InvalidOperationException), SysExpr.Default(typeof(int? )))));
                    var fast = SysExpr.Lambda<Func<int?>>(body).FromSysExpression().CompileFast(true);
                    if (!t.IsNotNull(fast))
                        return;
                    t.AreEqual(left + right, fast());
                    t.AreEqual(left + right, kind == "array" ? array[0] : kind == "matrix" ? matrix[0, 0] : box.Stored);
                    t.AreEqual(1, rightCalls);
                    t.AreEqual(kind == "array" || kind == "matrix" ? 0 : 1, receivers);
                    t.AreEqual(kind == "field" || kind == "property" ? 0 : 1, indexes);
                    if (kind == "property" || kind == "index")
                    {
                        t.AreEqual(1, box.Gets);
                        t.AreEqual(1, box.Sets);
                    }
                }
    }

    public void Array_index_spills_preserve_order_at_each_supported_rank(TestContext t)
    {
        foreach (var rank in new[]
        {
            1,
            2,
            3,
            4
        }

        )
            foreach (var discard in new[]
            {
                false,
                true
            }

            )
            {
                var lengths = new int[rank];
                var positions = new int[rank];
                var arguments = new System.Linq.Expressions.Expression[rank];
                var trace = new List<string>();
                var expectedTrace = new List<string>
                {
                    "receiver"
                };
                for (var i = 0; i < rank; ++i)
                {
                    lengths[i] = 3;
                    positions[i] = (i + 1) % 3;
                    var index = i;
                    Func<int> getIndex = () =>
                    {
                        trace.Add("i" + index);
                        return positions[index];
                    };
                    arguments[i] = SysExpr.Invoke(SysExpr.Constant(getIndex));
                    expectedTrace.Add("i" + i);
                }

                var array = Array.CreateInstance(typeof(int), lengths);
                Func<Array> receiver = () =>
                {
                    trace.Add("receiver");
                    return array;
                };
                Func<int> rhs = () =>
                {
                    trace.Add("rhs");
                    return 3;
                };
                Action cleanup = () => trace.Add("finally");
                var target = SysExpr.ArrayAccess(SysExpr.Convert(SysExpr.Invoke(SysExpr.Constant(receiver)), array.GetType()), arguments);
                var assignment = SysExpr.AddAssign(target, SysExpr.TryFinally(SysExpr.Invoke(SysExpr.Constant(rhs)), SysExpr.Invoke(SysExpr.Constant(cleanup))));
                var body = discard ? (System.Linq.Expressions.Expression)SysExpr.Block(assignment, SysExpr.Constant(7)) : assignment;
                var tree = SysExpr.Lambda<Func<int>>(body);
                var fast = tree.FromSysExpression().CompileFast(true);
                if (!t.IsNotNull(fast))
                    return;
                expectedTrace.Add("rhs");
                expectedTrace.Add("finally");
                foreach (var compiled in new[]
                {
                    tree.Compile(),
                    fast
                }

                )
                {
                    array.SetValue(5, positions);
                    trace.Clear();
                    t.AreEqual(discard ? 7 : 8, compiled());
                    t.AreEqual(8, (int)array.GetValue(positions));
                    t.AreEqual(string.Join(",", expectedTrace), string.Join(",", trace));
                }
            }
    }

    public void Throwing_rhs_runs_finally_without_writeback(TestContext t)
    {
        var box = new Box
        {
            Stored = 5
        };
        var finalizers = 0;
        Action finalize = () => ++finalizers;
        var rhs = SysExpr.TryFinally(SysExpr.Throw(SysExpr.New(typeof(InvalidOperationException)), typeof(int? )), SysExpr.Invoke(SysExpr.Constant(finalize)));
        var body = SysExpr.AddAssign(SysExpr.Property(SysExpr.Constant(box), nameof(Box.Value)), rhs);
        var fast = SysExpr.Lambda<Action>(SysExpr.Block(body, SysExpr.Empty())).FromSysExpression().CompileFast(true);
        if (!t.IsNotNull(fast))
            return;
        try
        {
            fast();
        }
        catch (InvalidOperationException)
        {
        }

        t.AreEqual(1, box.Gets);
        t.AreEqual(0, box.Sets);
        t.AreEqual((int? )5, box.Stored);
        t.AreEqual(1, finalizers);
    }
}
