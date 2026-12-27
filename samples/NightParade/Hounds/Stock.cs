using Mantis.Rendering;

namespace MantisProject.Hounds;

/// <summary>
/// The models of one animal, from the finest to the coarsest. The finest is as large as all others together and is seen only from a few steps away, so it is let go when nobody has come that close for a while.
/// When it is wanted again it is made beside the game, and until then one sees the next one.
/// </summary>
/// <param name="lets">How many of the finest are let go. The others stay once they are made.</param>
internal sealed class Stock(int levels, Func<int, SkinnedModel> make, int lets = 1)
{
    private const long Rests = 40_000, Between = 5_000;
    private static readonly List<Stock> All = []; private static long _swept;
    private readonly SkinnedModel?[] _made = new SkinnedModel?[levels]; private readonly long[] _seen = new long[levels]; private readonly Task?[] _comes = new Task?[levels]; private readonly Lock[] _each = [.. Enumerable.Range(0, levels).Select(_ => new Lock())];
    private readonly List<WeakReference<Poses>> _poses = []; private Task? _whole; private bool _listed;

    /// <summary>One of them, made at once if it has to be.</summary>
    public SkinnedModel Model(int level)
    {
        Volatile.Write(ref _seen[level], Environment.TickCount64); if (Volatile.Read(ref _made[level]) is { } there) return there;
        lock (_each[level]) { if (_made[level] is { } ready) return ready; var made = make(level); Volatile.Write(ref _seen[level], Environment.TickCount64); Volatile.Write(ref _made[level], made); return made; }
    }
    /// <summary>Makes all of them beside the game. True when it can be drawn without a stop.</summary>
    public bool Ready(bool waits = false)
    {
        if (!waits && (OperatingSystem.IsBrowser() || Show.Still)) return true; var task = _whole ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Parts(Enumerable.Range(0, levels).Select(i => (Action)(() => Model(i))), later: false);
        if (task.IsFaulted || waits && Show.Still) task.GetAwaiter().GetResult(); return task.IsCompleted;
    }

    /// <summary>What one animal keeps of each of the models.</summary>
    public Poses Own() { var own = new Poses(this, levels); lock (_poses) { _poses.RemoveAll(p => !p.TryGetTarget(out _)); _poses.Add(new(own)); } if (!_listed) lock (All) if (!_listed) { _listed = true; All.Add(this); } return own; }
    public sealed class Poses(Stock stock, int levels)
    {
        private readonly SkinPose?[] _of = new SkinPose?[levels];
        public SkinPose this[int level] { get { level = stock.Now(level); return _of[level] ??= stock.Model(level).CreatePose(SkinningMode.Gpu); } }
        /// <summary>The same with the model it belongs to.</summary>
        public SkinPose At(int level, out SkinnedModel model) { level = stock.Now(level); model = stock.Model(level); return _of[level] ??= model.CreatePose(SkinningMode.Gpu); }
        internal void Drop(int level) => _of[level] = null;
    }

    private int Now(int level)
    {
        if (level >= lets || Volatile.Read(ref _made[level]) != null || Show.Still || OperatingSystem.IsBrowser() || _made[level + 1] == null) return level;
        int fine = level; var task = _comes[level] ??= Backstage.Run(() => { Model(fine); }); if (task.IsFaulted) task.GetAwaiter().GetResult(); if (!task.IsCompleted) return level + 1; _comes[level] = null; return level;
    }
    /// <summary>Once in each picture.</summary>
    public static void Sweep()
    {
        long now = Environment.TickCount64; if (now - _swept < Between || Show.Still) return; _swept = now;
        lock (All) foreach (var stock in All) for (int i = 0; i < stock.Lets; i++)
        {
            if (stock._made[i] == null || now - Volatile.Read(ref stock._seen[i]) < Rests) continue; Volatile.Write(ref stock._made[i], null); stock._comes[i] = null;
            lock (stock._poses) foreach (var p in stock._poses) if (p.TryGetTarget(out var own)) own.Drop(i);
        }
    }
    private int Lets => lets;
}
