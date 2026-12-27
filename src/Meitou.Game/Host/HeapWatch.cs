using Meitou.Data;
using Meitou.Game.Rendering.Frame;
using Meitou.Simulation.Navigation;

namespace Meitou.Game.Host;

/// <summary>
/// Under 12 GB of memory (<see cref="ShortMemory"/>, docs/engine.md "Heap watch"): starts a background gen2 collection once the managed heap has grown
/// by <see cref="CollectStep"/> since the last one, since streaming garbage otherwise waits for the collector's own budget while a phone's system
/// looks for a process to kill; and writes what the game was doing when the heap jumped (<see cref="JumpStep"/> within <see cref="JumpSeconds"/>),
/// for a phone's bug report. Other machines are left alone.
/// </summary>
sealed class HeapWatch
{
    /// <summary>
    /// The seconds between two looks at the heap.
    /// </summary>
    const double Interval = 1;

    /// <summary>
    /// The heap's growth since the last gen2 collection that starts a background one.
    /// </summary>
    const long CollectStep = 256L << 20;

    /// <summary>
    /// The growth within <see cref="JumpSeconds"/> that is written to the log.
    /// </summary>
    const long JumpStep = 512L << 20;

    /// <summary>
    /// The seconds a jump is measured over, and the least between two reports.
    /// </summary>
    const double JumpSeconds = 30;

    /// <summary>
    /// Whether this machine is watched at all.
    /// </summary>
    readonly bool _on = ShortMemory.IsShort;

    /// <summary>
    /// The heap at each look of the last <see cref="JumpSeconds"/>, with what the process had allocated by then, oldest first.
    /// </summary>
    readonly Queue<(double Time, long Heap, long Allocated)> _looks = new();

    /// <summary>
    /// When the heap was last looked at and a jump last reported, in the frame clock's seconds.
    /// </summary>
    double _lastLook = double.NegativeInfinity, _lastReport = double.NegativeInfinity;

    /// <summary>
    /// The gen2 collections counted at the last look, and the lowest heap seen since that count changed.
    /// </summary>
    (int Count, long Lowest) _gen2 = (-1, 0);

    /// <summary>
    /// Once a frame, at <paramref name="now"/> seconds of the frame clock: every <see cref="Interval"/> a look, then the collection and the report
    /// when they are due.
    /// </summary>
    internal void Tick(GameHost host, double now)
    {
        if (!_on || now - _lastLook < Interval) return;

        _lastLook = now;
        long heap = GC.GetTotalMemory(false);
        ReportJump(host, now, heap);
        CollectWhenGrown(heap);
    }

    /// <summary>
    /// Starts the background collection when <paramref name="heap"/> is <see cref="CollectStep"/> above its lowest since the last gen2 collection.
    /// </summary>
    void CollectWhenGrown(long heap)
    {
        int count = GC.CollectionCount(2);
        _gen2 = count != _gen2.Count ? (count, heap) : (count, Math.Min(_gen2.Lowest, heap));
        if (heap - _gen2.Lowest < CollectStep) return;

        // Counted from here on, also while the collection still runs in the background.
        _gen2.Lowest = heap;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: false, compacting: false);
    }

    /// <summary>
    /// Writes one line when <paramref name="heap"/> is <see cref="JumpStep"/> above the lowest look of the last <see cref="JumpSeconds"/>: how much
    /// was allocated meanwhile (much more than the growth: garbage waiting; about the growth: memory really held), the large object heap, and what
    /// was streaming, baking and building.
    /// </summary>
    void ReportJump(GameHost host, double now, long heap)
    {
        long allocated = GC.GetTotalAllocatedBytes(false);
        while (_looks.TryPeek(out var old) && now - old.Time > JumpSeconds) _looks.Dequeue();
        _looks.Enqueue((now, heap, allocated));
        var low = _looks.MinBy(l => l.Heap);
        if (heap - low.Heap < JumpStep || now - _lastReport < JumpSeconds) return;

        _lastReport = now;
        var large = GC.GetGCMemoryInfo().GenerationInfo[3];
        Console.WriteLine($"memory    the heap grew {(heap - low.Heap) >> 20} MB in {now - low.Time:0} s to {heap >> 20} MB: "
            + $"{(allocated - low.Allocated) >> 20} MB allocated, large objects {large.SizeAfterBytes >> 20} MB "
            + $"({large.FragmentationAfterBytes >> 20} free) after the last collection; "
            + $"{host.Session.CurrentSnapshot.Characters.Count} characters, "
            + $"objects {host.Gpu?.Objects?.PendingDetail ?? "-"}; foliage {host.Gpu?.Foliage?.PendingDetail ?? "-"}; "
            + $"terrain {(host.Gpu?.Streamer?.Idle == false ? "pending" : "ready")}; streaming {BackgroundWork.Describe()}; "
            + $"navmesh buffers {NavTilePool.IdleBytes >> 20} MB");
    }
}
