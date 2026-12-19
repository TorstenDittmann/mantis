using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Many concurrent emitters under one particle budget. <see cref="Start"/> refuses an emitter whose pool would
/// exceed the budget, <see cref="Advance"/> removes emitters that have finished and keeps their pools for the
/// next emitter of the same capacity, and <see cref="Draw"/> adds the live ones to a scene. Keep one set in the
/// presentation and start emitters from recorded gameplay events. See docs/particles.md.
/// </summary>
public sealed class ParticleSet
{
    private readonly List<ParticleEmitter> _emitters = [];
    private readonly Dictionary<int, Stack<DynamicInstances>> _pools = [];
    private int _pooled;

    /// <param name="budget">Most particle slots the live emitters may reserve together.</param>
    public ParticleSet(int budget = 262_144)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(budget);
        Budget = budget;
    }

    /// <summary>Most particle slots the live emitters may reserve together.</summary>
    public int Budget { get; }
    /// <summary>Fraction of particles that emitters started from now on keep. See <see cref="ParticleEmitter.Detail"/>.</summary>
    public float Detail
    {
        get;
        set => field = value is > 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected a detail in (0, 1].");
    } = 1;
    public IReadOnlyList<ParticleEmitter> Emitters => _emitters;
    /// <summary>Slots the live emitters reserve, at most <see cref="Budget"/>.</summary>
    public int Reserved { get; private set; }
    /// <summary>Slots kept in pools of finished emitters for reuse. Never more than <see cref="Budget"/>.</summary>
    public int Pooled => _pooled;
    /// <summary>Emitters refused because the budget was full.</summary>
    public int Rejected { get; private set; }
    /// <summary>Emitters removed after they finished.</summary>
    public int Released { get; private set; }
    /// <summary>Emitters that reused a pool.</summary>
    public int Reused { get; private set; }

    /// <summary>
    /// Start an emitter, or return null and count a rejection when its capacity does not fit in the budget.
    /// Finished emitters are released first to make room.
    /// </summary>
    public ParticleEmitter? Start(ParticleEffect effect, uint seed, Vector3 position, float time)
    {
        ArgumentNullException.ThrowIfNull(effect);
        effect.Validate();
        int capacity = ParticleEmitter.CapacityFor(effect, Detail);
        if (Reserved + capacity > Budget) Release(time);
        if (Reserved + capacity > Budget)
        {
            Rejected++;
            return null;
        }
        DynamicInstances? pool = null;
        if (_pools.TryGetValue(capacity, out var stack) && stack.TryPop(out pool))
        {
            _pooled -= capacity;
            Reused++;
        }
        var emitter = new ParticleEmitter(effect, seed, position, time, Detail, pool);
        _emitters.Add(emitter);
        Reserved += capacity;
        return emitter;
    }

    /// <summary>Advance every emitter to <paramref name="time"/>, then release those that have finished.</summary>
    public void Advance(float time)
    {
        foreach (var emitter in _emitters) emitter.Advance(time);
        Release(time);
    }

    /// <summary>Particles alive at <paramref name="time"/> across all emitters.</summary>
    public int Alive(float time)
    {
        int count = 0;
        foreach (var emitter in _emitters) count += emitter.Alive(time);
        return count;
    }

    /// <summary>Add the draw of every emitter with live particles.</summary>
    public void Draw(Scene scene)
    {
        foreach (var emitter in _emitters) emitter.Draw(scene);
    }

    /// <summary>Stop and remove every emitter, keeping pools within the budget.</summary>
    public void Clear()
    {
        foreach (var emitter in _emitters) Recycle(emitter);
        Released += _emitters.Count;
        _emitters.Clear();
        Reserved = 0;
    }

    private void Release(float time)
    {
        for (int i = _emitters.Count - 1; i >= 0; i--)
        {
            var emitter = _emitters[i];
            if (!emitter.Finished(time)) continue;
            _emitters.RemoveAt(i);
            Reserved -= emitter.Capacity;
            Released++;
            Recycle(emitter);
        }
    }

    private void Recycle(ParticleEmitter emitter)
    {
        if (_pooled + emitter.Capacity > Budget) return;
        if (!_pools.TryGetValue(emitter.Capacity, out var stack)) _pools[emitter.Capacity] = stack = new();
        stack.Push(emitter.Pool);
        _pooled += emitter.Capacity;
    }
}
