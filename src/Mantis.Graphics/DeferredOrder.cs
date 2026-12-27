using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Most triangles that a frame orders while it waits. A place that comes into view brings a hundred times as many, and
    // ordering those took seconds. They are drawn in the order they came until a worker is done with them.
    private const int OrderedPerFrame = 16 * 1024, OrderedPerFrameAlone = 1536;
    private const double OrderMilliseconds = 2;
    private int _orderLeft;

    /// <summary>
    /// Whether a frame may draw a large mesh in the order it came while its vertex cache order is made, so that nobody waits for
    /// that. Windows and canvases do it. A host without a window orders everything before it draws: of two triangles in the same
    /// plane the later one wins, and a saved picture must not depend on how fast a computer is.
    /// </summary>
    public bool OrdersLater { get; set; }

    /// <summary>Whether frames order triangles in steps, as a browser with its single thread has to. Tests set it.</summary>
    internal static bool OrdersAlone { get; set; } = OperatingSystem.IsBrowser();

    private static readonly ConditionalWeakTable<GeometryStore, object> Ordering = new();
    private static readonly ConcurrentQueue<(WeakReference<GeometryStore<uint>> Store, int Vertices)> ToOrder = new();
    private static readonly int Orderers = Math.Max(1, Environment.ProcessorCount / 4);
    private static int _orderers;
    private static (GeometryStore<uint> Store, IEnumerator<uint[]?> Steps)? _orderSteps;

    /// <summary>Index buffers that are drawn in the order they came until theirs is ready.</summary>
    internal static int WaitingForOrder => ToOrder.Count + (_orderSteps == null ? 0 : 1) + Volatile.Read(ref _orderers);

    // Can this frame upload these indices in vertex cache order? Null says yes and that this is the order they are in.
    private bool? OrderNow(GeometryStore<uint> indices, int vertices)
    {
        if (CacheOrdered.TryGetValue(indices, out var ordered)) return ordered == indices.Data ? null : true;
        if (OrdersLater && Ordering.TryGetValue(indices, out _)) return false;
        int triangles = indices.Length / 3;
        if (triangles <= _orderLeft)
        {
            _orderLeft -= triangles;
            return true;
        }
        if (Ordering.TryAdd(indices, indices)) ToOrder.Enqueue((new(indices), vertices));
        return false;
    }

    // At the start of a frame.
    private void ContinueOrdering()
    {
        _orderLeft = !OrdersLater ? int.MaxValue : OrdersAlone ? OrderedPerFrameAlone : OrderedPerFrame;
        if (OrdersAlone) OrderInSteps(OrderMilliseconds);
        else if (!ToOrder.IsEmpty)
        {
            if (Interlocked.Increment(ref _orderers) <= Orderers) _ = Task.Run(OrderAll);
            else Interlocked.Decrement(ref _orderers);
        }
    }

    private static void OrderAll()
    {
        while (NextToOrder(out var store, out var data, out int vertices)) Order(store, VertexCacheOrder.Of(data, vertices));
        Interlocked.Decrement(ref _orderers);
    }

    /// <summary>Order what waits for about as long as this, and one step of about a thousand triangles at least.</summary>
    internal static void OrderInSteps(double milliseconds)
    {
        long began = Stopwatch.GetTimestamp();
        do
        {
            if (_orderSteps == null)
            {
                if (!NextToOrder(out var store, out var data, out int vertices)) return;
                _orderSteps = (store, VertexCacheOrder.Steps(data, vertices).GetEnumerator());
            }
            var (current, steps) = _orderSteps.Value;
            steps.MoveNext();
            if (steps.Current is not { } ordered) continue;
            Order(current, ordered);
            _orderSteps = null;
        } while (Stopwatch.GetElapsedTime(began).TotalMilliseconds < milliseconds);
    }

    private static void Order(GeometryStore<uint> store, uint[] ordered)
    {
        CacheOrdered.TryAdd(store, ordered);
        Ordering.Remove(store);
    }

    // What the game has let go of in the meantime needs no order any more.
    private static bool NextToOrder(out GeometryStore<uint> store, out uint[] data, out int vertices)
    {
        while (ToOrder.TryDequeue(out var next))
        {
            if (!next.Store.TryGetTarget(out store!)) continue;
            if (store.TryLoad() is { } there)
            {
                (data, vertices) = (there, next.Vertices);
                return true;
            }
            Ordering.Remove(store);
        }
        (store, data, vertices) = (null!, null!, 0);
        return false;
    }
}
