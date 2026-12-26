using System.Numerics;

namespace Mantis.Rendering;

/// <summary>One ball of gas in a <see cref="PuffField"/>.</summary>
/// <param name="Position">World center.</param>
/// <param name="Size">Width in world units, the same from every side.</param>
/// <param name="Color">Linear color from 0 to 1.</param>
/// <param name="Cover">Opacity through the middle, from 0 to 1.</param>
/// <param name="Seed">Chooses the shape from 0 to 1. Keep it for the life of the puff, or the shape jumps.</param>
/// <param name="Heat">How hot the gas burns, from 0 (smoke) to 1 (white-hot).</param>
/// <param name="Wear">How far the gas has worn away into wisps, from 0 to 1, times <see cref="PuffStyle.Erosion"/>.</param>
/// <param name="Start">Scene seconds when the puff appeared. The gas boils from then on. Keep it for the life of the puff.</param>
/// <param name="Height">Height in world units, up to 16 times more or less than the width. 0 makes it as high as wide, a ball.</param>
public readonly record struct Puff(Vector3 Position, float Size, Vector3 Color, float Cover = 1, float Seed = 0,
    float Heat = 0, float Wear = 0, float Start = 0, float Height = 0)
{
    internal float Tall => Height > 0 ? Height : Size;
}

/// <summary>What every puff of a <see cref="PuffField"/> shares.</summary>
public sealed record PuffStyle
{
    /// <inheritdoc cref="ParticleEffect.Erosion"/>
    public float Erosion { get; init; } = .6f;
    /// <inheritdoc cref="ParticleEffect.Translucency"/>
    public float Translucency { get; init; } = .4f;
    /// <summary>Billows across a puff, or across the shorter side of one that is not a ball, 0.25 to 8.</summary>
    public float Billows { get; init; } = 2;
    /// <summary>How much the gas looks painted, from 0 to 1: patches with an edge in three planes of light. Thin gas gets smaller patches. At 1 it is also cheaper.</summary>
    public float Strokes { get; init; }
    /// <inheritdoc cref="ParticleEffect.HeatColor"/>
    public Vector3 HeatColor { get; init; } = new(3.6f);

    /// <summary>Throws ArgumentException naming the first invalid setting.</summary>
    public void Validate()
    {
        new ParticleEffect
        {
            Rate = 1, Look = ParticleLook.Puff, Erosion = Erosion, Translucency = Translucency, Billows = Billows, HeatColor = HeatColor,
        }.Validate();
        if (Strokes is not (>= 0 and <= 1)) throw new ArgumentException("Expected strokes from 0 to 1.", nameof(Strokes));
    }
}

/// <summary>
/// Smoke, steam, dust or fire whose puffs the game places itself, for example from its own simulation. Each frame call
/// <see cref="Clear"/>, <see cref="Add"/> every puff and <see cref="Draw"/>. The field sorts the puffs and draws them as
/// one batch with the program of <see cref="ParticleLook.Puff"/>. Use a <see cref="ParticleEmitter"/> when the engine
/// should move the puffs. See docs/fire-and-smoke.md.
/// </summary>
public sealed class PuffField
{
    // A puff needs some age before the program can tell how worn it is.
    private const float MinAge = 1 / 16f;

    private readonly Puff[] _puffs;
    private readonly (float Distance, int Index)[] _order;
    private readonly DynamicInstances _instances;
    private readonly Vector4[] _data;
    private readonly Batch _batch;
    private int _written;

    /// <param name="capacity">Most puffs in one frame, from 1 to <see cref="ParticleEffect.MaxCapacity"/>.</param>
    /// <param name="style">Shared look, or null for the defaults.</param>
    public PuffField(int capacity, PuffStyle? style = null)
    {
        if (capacity is < 1 or > ParticleEffect.MaxCapacity)
            throw new ArgumentOutOfRangeException(nameof(capacity), $"Expected a capacity from 1 to {ParticleEffect.MaxCapacity}.");
        Style = style ?? new PuffStyle();
        Style.Validate();
        _puffs = new Puff[capacity];
        _order = new (float, int)[capacity];
        _instances = new DynamicInstances(capacity);
        _data = new Vector4[capacity];
        // A negative opacity exponent makes the program read each puff's own cover and color.
        var material = ParticleEmitter.PuffShader
            .CreateMaterial(new PbrMaterial(Vector4.One, Style.Erosion, Style.Translucency, Style.HeatColor))
            .With("billow", BillowNoise.Volume)
            .With("drift", new Vector4(0, -1, -Style.Strokes, Style.Billows))
            .With("ground", Vector4.Zero).With("grow", Vector4.One).With("wane", Vector4.One);
        _batch = _instances.Bind(ParticleEmitter.QuadMesh(material), RenderPass.Transparent) with { Data = _data };
    }

    public PuffStyle Style { get; }
    public int Capacity => _puffs.Length;
    /// <summary>Puffs added since the last <see cref="Clear"/>.</summary>
    public int Count { get; private set; }

    /// <summary>Remove every puff.</summary>
    public void Clear() => Count = 0;

    /// <summary>Add one puff. Returns false, and leaves it out, when the field is full.</summary>
    public bool Add(in Puff puff)
    {
        if (!Finite(puff.Position)) throw new ArgumentException("Expected a finite position.", nameof(puff));
        if (!(puff.Size is > 0 and <= 1e4f)) throw new ArgumentException("Expected a size above 0, up to 10,000.", nameof(puff));
        if (!(Unit(puff.Color.X) && Unit(puff.Color.Y) && Unit(puff.Color.Z)))
            throw new ArgumentException("Expected color channels from 0 to 1.", nameof(puff));
        if (!(Unit(puff.Cover) && Unit(puff.Seed) && Unit(puff.Heat) && Unit(puff.Wear)))
            throw new ArgumentException("Expected a cover, seed, heat and wear from 0 to 1.", nameof(puff));
        if (!(puff.Height == 0 || puff.Height >= puff.Size / 16 && puff.Height <= puff.Size * 16))
            throw new ArgumentException("Expected a height from a 16th to 16 times the size, or 0 for a ball.", nameof(puff));
        if (!float.IsFinite(puff.Start)) throw new ArgumentException("Expected finite start seconds.", nameof(puff));
        if (Count == _puffs.Length) return false;
        _puffs[Count++] = puff;
        return true;

        static bool Unit(float value) => value is >= 0 and <= 1;
    }

    /// <summary>
    /// Sort the puffs from the farthest to the nearest as seen from <see cref="Lighting.EyeTime"/> and add them to the scene
    /// as one batch. Set the scene's lighting first. Draw a field once per frame.
    /// </summary>
    public void Draw(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Lighting is not { } lighting)
            throw new InvalidOperationException("Set Scene.Lighting before drawing a puff field. It holds the eye and the time.");
        if (Count == 0) return;
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        float now = lighting.EyeTime.W;
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int i = 0; i < Count; i++)
        {
            ref readonly var puff = ref _puffs[i];
            _order[i] = (-Vector3.DistanceSquared(puff.Position, eye), i);
            var half = new Vector3(puff.Size, puff.Tall, puff.Size) * .5f;
            min = Vector3.Min(min, puff.Position - half);
            max = Vector3.Max(max, puff.Position + half);
        }
        // Equal distances fall back to the order of Add.
        _order.AsSpan(0, Count).Sort();
        for (int i = 0; i < Count; i++)
        {
            ref readonly var puff = ref _puffs[_order[i].Index];
            float start = MathF.Min(puff.Start, now - MinAge), age = now - start;
            // The program wears a puff by the part of its life that has passed.
            float life = age / Math.Clamp(puff.Wear, 1e-6f, .9999f);
            _instances[i] = new Instance(new Matrix4x4(
                puff.Position.X, puff.Position.Y, puff.Position.Z, start,
                0, 0, 0, life,
                0, 0, 0, life,
                puff.Cover, puff.Size, puff.Tall, 0), new Vector4(puff.Color, Thickness(puff, eye)));
            _data[i] = new(start, life, puff.Seed, Pack(puff));
        }
        for (int i = Count; i < _written; i++) _instances[i] = default;
        _written = Count;
        InstanceData.MarkChanged(_data);
        scene.Batches.Add(_batch with { Bounds = new BatchBounds(min, max) });
    }

    // The heat as in PuffField's part of puff.glsl, and the height over the width in 512ths of a doubling from a 16th.
    private static float Pack(in Puff puff)
    {
        float heat = MathF.Round(puff.Heat * 63);
        return puff.Tall == puff.Size ? heat : heat + 64 * Math.Clamp(MathF.Round((MathF.Log2(puff.Tall / puff.Size) + 4) * 512), 1, 4096);
    }

    // How far the line from the eye through the middle runs inside the puff.
    private static float Thickness(in Puff puff, Vector3 eye)
    {
        if (puff.Tall == puff.Size) return puff.Size;
        var away = puff.Position - eye;
        float range2 = away.LengthSquared(), steep = range2 > 1e-12f ? away.Y * away.Y / range2 : 0;
        return puff.Size * puff.Tall / MathF.Sqrt(puff.Tall * puff.Tall * (1 - steep) + puff.Size * puff.Size * steep);
    }

    private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
