using System.Numerics;

namespace Mantis.Rendering;

/// <summary>One particle effect of a <see cref="VisualEffect"/>.</summary>
/// <param name="Effect">The emitter's definition.</param>
/// <param name="Offset">World offset from the position of the whole effect.</param>
/// <param name="Delay">Seconds after the start of the whole effect when this one starts.</param>
public sealed record EffectLayer(ParticleEffect Effect, Vector3 Offset = default, float Delay = 0);

/// <summary>The light a burning effect casts, as a flickering <see cref="LocalLight"/>.</summary>
/// <param name="Intensity">Linear RGB at unit distance, before the flicker.</param>
/// <param name="Range">World units the light reaches.</param>
/// <param name="Offset">World offset from the position of the effect.</param>
/// <param name="Flicker">Largest share of the light that comes and goes, from 0 to 1.</param>
/// <param name="Shadows">Whether the light asks for one of the scene's shadow slots.</param>
public sealed record EffectLight(Vector3 Intensity, float Range, Vector3 Offset = default, float Flicker = .3f, bool Shadows = false);

/// <summary>
/// A lasting effect made of particle layers and a light, such as a fire with its flames, embers, smoke and haze.
/// Start any number of <see cref="VisualEmitter"/>s from it. <see cref="EffectLibrary"/> holds ready ones.
/// One-off blasts are <see cref="ImpactEffect"/>s instead. See docs/fire-and-smoke.md.
/// </summary>
public sealed record VisualEffect
{
    /// <summary>Particle layers in draw order. Haze always draws first, whatever its place.</summary>
    public IReadOnlyList<EffectLayer> Layers { get; init; } = [];
    public EffectLight? Light { get; init; }

    /// <summary>Particle slots one running copy holds at full detail.</summary>
    public int Capacity => Layers.Sum(l => l.Effect.Capacity);

    /// <summary>The same effect giving off <paramref name="scale"/> times the light, to match the exposure of a scene.</summary>
    public VisualEffect Brighten(float scale) => this with
    {
        Layers = [.. Layers.Select(l => l with { Effect = l.Effect.Brighten(scale) })],
        Light = Light is { } light ? light with { Intensity = light.Intensity * scale } : null
    };

    /// <summary>Throws an ArgumentException that names the first invalid setting.</summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Layers);
        if (Layers.Count is < 1 or > 16) throw new ArgumentException("Expected 1 to 16 effect layers.", nameof(Layers));
        foreach (var layer in Layers)
        {
            ArgumentNullException.ThrowIfNull(layer);
            layer.Effect.Validate();
            if (!ImpactRibbons.Finite(layer.Offset) || !(layer.Delay is >= 0 and <= 3600))
                throw new ArgumentException("Expected a finite layer offset and a delay in [0, 3600] seconds.", nameof(Layers));
        }
        if (Light is { } light && (!ImpactLight.Valid(light.Intensity, light.Range) || !ImpactRibbons.Finite(light.Offset)
            || !(light.Flicker is >= 0 and <= 1)))
            throw new ArgumentException("Expected light channels in [0, 1e8], a range in [0.01, 10000], a finite offset and a flicker in [0, 1].", nameof(Light));
    }
}

/// <summary>
/// One running <see cref="VisualEffect"/>. Call <see cref="Advance"/> with the scene seconds, then <see cref="Draw"/>, and
/// add <see cref="Light"/> to <see cref="Scene.LocalLights"/>. The same effect, seed, position and times always look the
/// same, and going back in time rebuilds an effect that stands still exactly. See docs/fire-and-smoke.md.
/// </summary>
public sealed class VisualEmitter
{
    /// <summary>Seconds the light takes to die after <see cref="Stop"/>.</summary>
    public const float LightFade = .8f;

    private readonly ParticleEmitter[] _emitters;
    private readonly int[] _drawOrder;
    private float _time;
    private Vector3 _position;
    private float? _stop;

    /// <param name="effect">The validated definition.</param>
    /// <param name="seed">Chooses the particles and the flicker. Derive it from game state for replays.</param>
    /// <param name="position">World position at <paramref name="start"/>.</param>
    /// <param name="start">Scene seconds when the effect starts. Use a time in the past for a fire that already burns.</param>
    /// <param name="detail">Fraction of the particles to keep, as in <see cref="ParticleEmitter.Detail"/>.</param>
    public VisualEmitter(VisualEffect effect, uint seed, Vector3 position, float start, float detail = 1)
    {
        ArgumentNullException.ThrowIfNull(effect);
        effect.Validate();
        Effect = effect;
        Seed = seed;
        Start = _time = start;
        _position = position;
        _emitters = [.. effect.Layers.Select((layer, i) => new ParticleEmitter(layer.Effect,
            seed * 0x9E3779B9u ^ (uint)(i + 1) * 0x27D4EB2Fu, position + layer.Offset, start + layer.Delay, detail))];
        _drawOrder = [.. Enumerable.Range(0, _emitters.Length).OrderBy(i => effect.Layers[i].Effect.Look == ParticleLook.Haze ? 0 : 1)];
    }

    public VisualEffect Effect { get; }
    public uint Seed { get; }
    public float Start { get; }
    /// <summary>The time of the last <see cref="Advance"/>.</summary>
    public float Time => _time;
    /// <summary>The running layers, in the effect's order, for inspection.</summary>
    public IReadOnlyList<ParticleEmitter> Emitters => _emitters;

    /// <summary>World position. A moving effect leaves an even trail, as <see cref="ParticleEmitter.Position"/>.</summary>
    public Vector3 Position
    {
        get => _position;
        set
        {
            _position = value;
            for (int i = 0; i < _emitters.Length; i++) _emitters[i].Position = value + Effect.Layers[i].Offset;
        }
    }

    /// <summary>Air velocity for particles spawned from now on.</summary>
    public Vector3 Wind
    {
        get => _emitters[0].Wind;
        set { foreach (var emitter in _emitters) emitter.Wind = value; }
    }

    /// <summary>Move to <paramref name="time"/> scene seconds, forward or back.</summary>
    public void Advance(float time)
    {
        for (int i = 0; i < _emitters.Length; i++) _emitters[i].Advance(MathF.Max(time, _emitters[i].Start));
        _time = time;
    }

    /// <summary>Seconds of its path that a moving effect remembers, as <see cref="ParticleEmitter.Memory"/>.</summary>
    public float Memory
    {
        get => _emitters[0].Memory;
        set { foreach (var emitter in _emitters) emitter.Memory = value; }
    }

    /// <summary>Go back to <paramref name="time"/> with the game, as <see cref="ParticleEmitter.Return"/>.</summary>
    public void Return(float time)
    {
        if (_stop > time) _stop = null;
        foreach (var emitter in _emitters) emitter.Return(MathF.Max(time, emitter.Start));
        _position = _emitters[0].Position - Effect.Layers[0].Offset;
        _time = time;
    }

    /// <summary>Stop spawning at <paramref name="time"/>. The smoke that is left drifts away and the light dies.</summary>
    public void Stop(float time)
    {
        foreach (var emitter in _emitters) emitter.Stop(time);
        _stop = _stop is { } earlier ? MathF.Min(earlier, time) : time;
    }

    /// <summary>True when nothing will spawn after <paramref name="time"/> and every particle has died by then.</summary>
    public bool Finished(float time) => time >= Start && _emitters.All(e => e.Finished(time));

    /// <summary>Live particles of every layer at <paramref name="time"/>.</summary>
    public int Alive(float time) => _emitters.Sum(e => e.Alive(time));

    /// <summary>Add every layer to the scene, haze first.</summary>
    public void Draw(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        foreach (int i in _drawOrder)
            if (_time >= _emitters[i].Start) _emitters[i].Draw(scene);
    }

    /// <summary>
    /// The light at the last <see cref="Advance"/>, with its flicker, or null when the effect has none, has not started or
    /// has gone out. The flicker depends only on the seed and the time.
    /// </summary>
    public LocalLight? Light()
    {
        if (Effect.Light is not { } light || _time < Start) return null;
        float strength = 1;
        if (_stop is { } stop && _time > stop)
        {
            strength = 1 - (_time - stop) / LightFade;
            if (strength <= 0) return null;
            strength *= strength;
        }
        float age = _time - Start;
        // A slow surge and a fast crackle, each smooth noise from 0 to 1.
        float wave = .6f * Noise(age * 3.1f, 60) + .4f * Noise(age * 11.3f, 61);
        strength *= 1 - light.Flicker * wave;
        var sway = new Vector3(Noise(age * 4.3f, 62) - .5f, Noise(age * 5.9f, 63) - .5f, Noise(age * 4.7f, 64) - .5f)
            * (light.Flicker * light.Range * .02f);
        return LocalLight.Point(_position + light.Offset + sway, light.Intensity * strength, light.Range, light.Shadows);
    }

    private float Noise(float x, uint channel)
    {
        float cell = MathF.Floor(x), f = x - cell;
        f = f * f * (3 - 2 * f);
        return float.Lerp(ParticleEmitter.Unit(Seed, (long)cell, channel), ParticleEmitter.Unit(Seed, (long)cell + 1, channel), f);
    }
}
