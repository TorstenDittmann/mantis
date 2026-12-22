using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace Mantis.Rendering;

/// <summary>How an emitter's particles reach the frame.</summary>
public enum ParticleLook
{
    /// <summary>Transparent soft discs that emit their color, such as sparks, embers and glowing dust.</summary>
    Glow,
    /// <summary>Transparent soft discs lit by the sun, local lights and the environment, such as smoke and dust.</summary>
    Lit,
    /// <summary>
    /// Splats into the accumulation layer for a project resolve function. Each particle adds its color times
    /// its opacity to RGB and its opacity to alpha. Requires <see cref="Scene.Resolve"/>.
    /// </summary>
    Accumulate,
    /// <summary>
    /// Balls of noisy gas: smoke, steam, dust and fire. They have thickness, so they sink into walls and floors
    /// without a seam, scatter sunlight and local lights, and wear away with <see cref="ParticleEffect.Erosion"/>.
    /// <see cref="ParticleEffect.Heat"/> makes them burn. Particles draw from the farthest to the nearest.
    /// </summary>
    Puff,
    /// <summary>Hot air that bends the opaque world behind it by up to <see cref="ParticleEffect.Bend"/>. It has no color.</summary>
    Haze
}

/// <summary>The volume new particles start in, centered on the emitter.</summary>
public enum ParticleShape
{
    /// <summary>The emitter position.</summary>
    Point,
    /// <summary>Uniformly inside a ball of radius <see cref="ParticleEffect.ShapeSize"/>.X.</summary>
    Sphere,
    /// <summary>Uniformly inside a box with half extents <see cref="ParticleEffect.ShapeSize"/>.</summary>
    Box,
    /// <summary>Uniformly on a horizontal disc of radius <see cref="ParticleEffect.ShapeSize"/>.X.</summary>
    Disc
}

/// <summary>A value drawn uniformly between Min and Max for each particle.</summary>
public readonly record struct ParticleRange(float Min, float Max)
{
    public static implicit operator ParticleRange(float value) => new(value, value);
    /// <summary>The value at <paramref name="unit"/> from 0 (Min) to 1 (Max).</summary>
    public float At(float unit) => Min + (Max - Min) * unit;
}

/// <summary>
/// A multiplier over a particle's life with four keys at ages 0, 1/3, 2/3 and 1 of its lifetime,
/// linear between them. The GPU program evaluates the same curve.
/// </summary>
public readonly record struct ParticleCurve(float Start, float First, float Second, float End)
{
    public static implicit operator ParticleCurve(float value) => new(value, value, value, value);
    public static ParticleCurve Constant(float value) => value;
    /// <summary>A straight line from start to end.</summary>
    public static ParticleCurve Line(float start, float end) =>
        new(start, start + (end - start) / 3, start + (end - start) * 2 / 3, end);
    public Vector4 Keys => new(Start, First, Second, End);
    public float Max => MathF.Max(MathF.Max(Start, First), MathF.Max(Second, End));

    /// <summary>The multiplier at <paramref name="t"/>, the fraction of the lifetime that has passed.</summary>
    public float Evaluate(float t)
    {
        float x = Math.Clamp(t, 0, 1) * 3;
        float segment = MathF.Min(MathF.Floor(x), 2);
        var (a, b) = segment < .5f ? (Start, First) : segment < 1.5f ? (First, Second) : (Second, End);
        return a + (b - a) * (x - segment);
    }
}

/// <summary>A number of particles released at once, Time seconds after the emitter starts.</summary>
public readonly record struct ParticleBurst(float Time, int Count);

/// <summary>
/// A world plane that particles bounce off: points p with dot(Normal, p) = Offset. A particle that starts in
/// front of it bounces once with Restitution of its normal speed and keeps 1 - Friction of its speed along
/// the plane, then slides along it. With Kill set it dies at the first contact instead.
/// </summary>
public readonly record struct ParticleCollision(Vector3 Normal, float Offset, float Restitution = .3f, float Friction = .3f,
    bool Kill = false)
{
    /// <summary>A horizontal floor at <paramref name="height"/>.</summary>
    public static ParticleCollision Floor(float height, float restitution = .3f, float friction = .3f) =>
        new(Vector3.UnitY, height, restitution, friction);
}

/// <summary>
/// A reusable particle emitter definition: where and how often particles spawn, how they move and how they
/// look over their life. Define one in C# with an object initializer or in JSON with <see cref="Parse"/> or
/// an asset manifest's particles section, then start any number of <see cref="ParticleEmitter"/>s from it.
/// Effects are immutable. Use <c>with</c> to derive a variant. See docs/particles.md.
/// </summary>
public sealed record ParticleEffect
{
    /// <summary>Most particles one emitter can hold.</summary>
    public const int MaxCapacity = 65536;
    /// <summary>Largest end color channel. End colors are stored as squared bytes up to this value.</summary>
    public const float MaxEndColor = 16;
    public const int MaxBursts = 64;

    /// <summary>Particles alive at once. A new particle replaces the oldest when the pool is full.</summary>
    public int Capacity { get; init; } = 256;
    /// <summary>Continuous spawns per second.</summary>
    public float Rate { get; init; }
    /// <summary>Seconds of continuous spawning from the start. Zero spawns until the emitter is stopped.</summary>
    public float Duration { get; init; }
    /// <summary>Particles released at fixed times after the start.</summary>
    public IReadOnlyList<ParticleBurst> Bursts { get; init; } = [];
    /// <summary>Seconds each particle lives.</summary>
    public ParticleRange Lifetime { get; init; } = 1;
    public ParticleShape Shape { get; init; } = ParticleShape.Point;
    /// <summary>Radius in X for spheres and discs, half extents for boxes.</summary>
    public Vector3 ShapeSize { get; init; }
    /// <summary>Center of the launch cone. Normalized when the particles spawn.</summary>
    public Vector3 Direction { get; init; } = Vector3.UnitY;
    /// <summary>Half angle of the launch cone in radians, from 0 (a line) to π (every direction).</summary>
    public float Spread { get; init; }
    /// <summary>Launch speed in units per second.</summary>
    public ParticleRange Speed { get; init; } = 1;
    /// <summary>Acceleration in units per second squared.</summary>
    public Vector3 Gravity { get; init; } = new(0, -9.81f, 0);
    /// <summary>
    /// Linear drag per second towards the wind velocity. Zero ignores the wind. A particle settles at
    /// wind + gravity / drag.
    /// </summary>
    public float Drag { get; init; }
    /// <summary>Particle width in world units.</summary>
    public ParticleRange Size { get; init; } = .1f;
    /// <summary>Width multiplier over the lifetime.</summary>
    public ParticleCurve SizeCurve { get; init; } = 1;
    /// <summary>Opacity over the lifetime, from 0 to 1.</summary>
    public ParticleCurve Opacity { get; init; } = new(1, 1, 1, 0);
    /// <summary>Linear color at spawn. Glowing particles may exceed 1 in an HDR scene.</summary>
    public Vector3 StartColor { get; init; } = Vector3.One;
    /// <summary>Linear color at death, from 0 to <see cref="MaxEndColor"/>, mixed linearly from the start color.</summary>
    public Vector3 EndColor { get; init; } = Vector3.One;
    public ParticleLook Look { get; init; } = ParticleLook.Glow;
    /// <summary>Fade near opaque geometry in world units, as <see cref="Batch.SoftDistance"/>.</summary>
    public float SoftDistance { get; init; }
    /// <summary>
    /// Seconds of motion a particle stretches along, as seen from the eye, up to four times its width.
    /// Zero keeps particles round.
    /// </summary>
    public float Stretch { get; init; }
    /// <summary>
    /// How hot a <see cref="ParticleLook.Puff"/> burns over its life, from 0 (smoke) to 1 (white-hot). Hot gas gives off
    /// <see cref="HeatColor"/>, and cools through orange to dull red before only the smoke is left.
    /// </summary>
    public ParticleCurve Heat { get; init; } = 0;
    /// <summary>Linear light of the hottest gas. Values above 1 bloom in an HDR scene.</summary>
    public Vector3 HeatColor { get; init; } = new(3.6f);
    /// <summary>How much of a puff has worn away into wisps by the end of its life, from 0 to 1.</summary>
    public float Erosion { get; init; } = .6f;
    /// <summary>Billows across a <see cref="ParticleLook.Puff"/> or ripples across <see cref="ParticleLook.Haze"/>, 0.25 to 8.</summary>
    public float Billows { get; init; } = 2;
    /// <summary>How freely light passes through a puff, from 0 (thick soot) to 1 (thin steam that glows against the sun).</summary>
    public float Translucency { get; init; } = .4f;
    /// <summary>Largest shift of the world behind <see cref="ParticleLook.Haze"/>, as a fraction of the particle's size, 0 to 1.</summary>
    public float Bend { get; init; } = .1f;
    /// <summary>Optional plane the particles bounce off or die on.</summary>
    public ParticleCollision? Collision { get; init; }

    /// <summary>Throws ArgumentException naming the first invalid setting.</summary>
    public void Validate()
    {
        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        static bool Color(Vector3 v, float max) => Finite(v) && v.X >= 0 && v.Y >= 0 && v.Z >= 0 && v.X <= max && v.Y <= max && v.Z <= max;
        static bool Range(ParticleRange r, float min, float max) => r.Min >= min && r.Max >= r.Min && r.Max <= max;
        static bool Curve(ParticleCurve c, float max) =>
            c.Start is >= 0 && c.First >= 0 && c.Second >= 0 && c.End >= 0 && c.Max <= max;
        Require(Capacity is >= 1 and <= MaxCapacity, nameof(Capacity), $"Expected a capacity from 1 to {MaxCapacity}.");
        Require(Rate is >= 0 and <= 1_000_000, nameof(Rate), "Expected a rate from 0 to 1,000,000 per second.");
        Require(Duration is >= 0 and <= 1_000_000, nameof(Duration), "Expected a duration from 0 to 1,000,000 seconds.");
        Require(Bursts != null && Bursts.Count <= MaxBursts, nameof(Bursts), $"Expected at most {MaxBursts} bursts.");
        foreach (var burst in Bursts!)
            Require(burst.Time is >= 0 and <= 1_000_000 && burst.Count is >= 1 and <= MaxCapacity, nameof(Bursts),
                $"Expected burst times from 0 to 1,000,000 seconds and counts from 1 to {MaxCapacity}.");
        Require(Rate > 0 || Bursts.Count > 0, nameof(Rate), "Expected a rate or at least one burst.");
        Require(Range(Lifetime, 1e-3f, 3600) && Lifetime.Min > 0, nameof(Lifetime), "Expected lifetimes from 0.001 to 3600 seconds.");
        Require(Enum.IsDefined(Shape), nameof(Shape), "Expected a point, sphere, box or disc shape.");
        Require(Finite(ShapeSize) && ShapeSize.X >= 0 && ShapeSize.Y >= 0 && ShapeSize.Z >= 0 && ShapeSize.Length() <= 1e5f,
            nameof(ShapeSize), "Expected a nonnegative shape size.");
        Require(Finite(Direction) && Direction.LengthSquared() > 1e-12f, nameof(Direction), "Expected a nonzero direction.");
        Require(Spread is >= 0 and <= MathF.PI, nameof(Spread), "Expected a spread from 0 to π radians.");
        Require(Range(Speed, 0, 1e5f), nameof(Speed), "Expected speeds from 0 to 100,000.");
        Require(Finite(Gravity) && Gravity.Length() <= 1e4f, nameof(Gravity), "Expected a finite gravity.");
        Require(Drag is >= 0 and <= 100, nameof(Drag), "Expected a drag from 0 to 100 per second.");
        Require(Range(Size, 0, 1e4f) && Size.Max > 0, nameof(Size), "Expected sizes from 0 to 10,000 with a positive maximum.");
        Require(Curve(SizeCurve, 1e3f), nameof(SizeCurve), "Expected size multipliers from 0 to 1000.");
        Require(Curve(Opacity, 1), nameof(Opacity), "Expected opacities from 0 to 1.");
        Require(Color(StartColor, 65504), nameof(StartColor), "Expected a nonnegative start color.");
        Require(Color(EndColor, MaxEndColor), nameof(EndColor), $"Expected end color channels from 0 to {MaxEndColor}.");
        Require(Enum.IsDefined(Look), nameof(Look), "Expected glow, lit, accumulate, puff or haze.");
        Require(SoftDistance is >= 0 and <= Batch.MaxSoftDistance, nameof(SoftDistance),
            $"Expected a soft distance from 0 to {Batch.MaxSoftDistance}.");
        Require(Stretch is >= 0 and <= 10, nameof(Stretch), "Expected a stretch from 0 to 10 seconds.");
        Require(Curve(Heat, 1), nameof(Heat), "Expected heats from 0 to 1.");
        Require(Color(HeatColor, 1000), nameof(HeatColor), "Expected heat color channels from 0 to 1000.");
        Require(Erosion is >= 0 and <= 1, nameof(Erosion), "Expected an erosion from 0 to 1.");
        Require(Billows is >= .25f and <= 8, nameof(Billows), "Expected 0.25 to 8 billows.");
        Require(Translucency is >= 0 and <= 1, nameof(Translucency), "Expected a translucency from 0 to 1.");
        Require(Bend is >= 0 and <= 1, nameof(Bend), "Expected a bend from 0 to 1.");
        if (Collision is { } c)
            Require(Finite(c.Normal) && MathF.Abs(c.Normal.Length() - 1) < 1e-3f && float.IsFinite(c.Offset)
                && c.Restitution is >= 0 and <= 1 && c.Friction is >= 0 and <= 1, nameof(Collision),
                "Expected a unit collision normal, a finite offset and restitution and friction from 0 to 1.");

        static void Require(bool condition, string name, string message)
        {
            if (!condition) throw new ArgumentException($"{name}: {message}", name);
        }
    }

    /// <summary>
    /// The same effect giving off <paramref name="scale"/> times the light: the heat of a puff and the colors of glowing
    /// particles. Lit smoke and dust keep their colors. Use it to match an effect to the exposure of a scene.
    /// </summary>
    public ParticleEffect Brighten(float scale)
    {
        if (!(scale is >= 0 and <= 1000)) throw new ArgumentOutOfRangeException(nameof(scale), "Expected a scale from 0 to 1000.");
        return Look == ParticleLook.Glow
            ? this with { StartColor = StartColor * scale, EndColor = Vector3.Min(EndColor * scale, new(MaxEndColor)) }
            : this with { HeatColor = Vector3.Min(HeatColor * scale, new(1000)) };
    }

    /// <summary>The longest any particle of this effect can live after its spawn.</summary>
    public float MaxLifetime => Lifetime.Max;

    // ---- JSON ----

    private const int MaxJsonBytes = 64 * 1024;

    /// <summary>Read and validate an effect. Throws InvalidDataException naming the setting.</summary>
    public static ParticleEffect Load(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int count;
        while ((count = input.Read(chunk)) > 0)
        {
            if (buffer.Length + count > MaxJsonBytes) throw new InvalidDataException("Particle effects are limited to 64 KiB.");
            buffer.Write(chunk, 0, count);
        }
        return Parse(Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
    }

    /// <summary>Read and validate an effect from JSON. Unknown settings are errors. See docs/particles.md.</summary>
    public static ParticleEffect Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowDuplicateProperties = false, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true
            });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected a particle effect object.");
            var effect = new ParticleEffect();
            foreach (var p in root.EnumerateObject())
            {
                var v = p.Value;
                effect = p.Name switch
                {
                    "capacity" => effect with { Capacity = Int(v, p.Name) },
                    "rate" => effect with { Rate = Number(v, p.Name) },
                    "duration" => effect with { Duration = Number(v, p.Name) },
                    "bursts" => effect with { Bursts = ReadBursts(v) },
                    "lifetime" => effect with { Lifetime = ReadRange(v, p.Name) },
                    "shape" => effect with { Shape = Choice<ParticleShape>(v, p.Name) },
                    "shapeSize" => effect with { ShapeSize = ReadVector(v, p.Name, allowScalar: true) },
                    "direction" => effect with { Direction = ReadVector(v, p.Name) },
                    "spread" => effect with { Spread = Number(v, p.Name) },
                    "speed" => effect with { Speed = ReadRange(v, p.Name) },
                    "gravity" => effect with { Gravity = ReadVector(v, p.Name) },
                    "drag" => effect with { Drag = Number(v, p.Name) },
                    "size" => effect with { Size = ReadRange(v, p.Name) },
                    "sizeCurve" => effect with { SizeCurve = ReadCurve(v, p.Name) },
                    "opacity" => effect with { Opacity = ReadCurve(v, p.Name) },
                    "startColor" => effect with { StartColor = ReadVector(v, p.Name, allowScalar: true) },
                    "endColor" => effect with { EndColor = ReadVector(v, p.Name, allowScalar: true) },
                    "look" => effect with { Look = Choice<ParticleLook>(v, p.Name) },
                    "softDistance" => effect with { SoftDistance = Number(v, p.Name) },
                    "stretch" => effect with { Stretch = Number(v, p.Name) },
                    "heat" => effect with { Heat = ReadCurve(v, p.Name) },
                    "heatColor" => effect with { HeatColor = ReadVector(v, p.Name, allowScalar: true) },
                    "erosion" => effect with { Erosion = Number(v, p.Name) },
                    "billows" => effect with { Billows = Number(v, p.Name) },
                    "translucency" => effect with { Translucency = Number(v, p.Name) },
                    "bend" => effect with { Bend = Number(v, p.Name) },
                    "collision" => effect with { Collision = ReadCollision(v) },
                    "license" => effect,
                    _ => throw new InvalidDataException($"Unknown particle setting '{p.Name}'.")
                };
            }
            effect.Validate();
            return effect;
        }
        catch (JsonException e) { throw new InvalidDataException($"Invalid particle JSON. {e.Message}", e); }
        catch (ArgumentException e) { throw new InvalidDataException($"Invalid particle effect. {e.Message}", e); }
    }

    /// <summary>Write the JSON form that <see cref="Parse"/> reads back to an equal effect.</summary>
    public string ToJson()
    {
        var defaults = new ParticleEffect();
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteNumber("capacity", Capacity);
            if (Rate != 0) w.WriteNumber("rate", Rate);
            if (Duration != 0) w.WriteNumber("duration", Duration);
            if (Bursts.Count > 0)
            {
                w.WriteStartArray("bursts");
                foreach (var b in Bursts)
                {
                    w.WriteStartObject();
                    w.WriteNumber("time", b.Time);
                    w.WriteNumber("count", b.Count);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
            }
            Floats(w, "lifetime", Lifetime.Min, Lifetime.Max);
            w.WriteString("shape", Shape.ToString().ToLowerInvariant());
            Floats(w, "shapeSize", ShapeSize.X, ShapeSize.Y, ShapeSize.Z);
            Floats(w, "direction", Direction.X, Direction.Y, Direction.Z);
            w.WriteNumber("spread", Spread);
            Floats(w, "speed", Speed.Min, Speed.Max);
            Floats(w, "gravity", Gravity.X, Gravity.Y, Gravity.Z);
            w.WriteNumber("drag", Drag);
            Floats(w, "size", Size.Min, Size.Max);
            Floats(w, "sizeCurve", SizeCurve.Start, SizeCurve.First, SizeCurve.Second, SizeCurve.End);
            Floats(w, "opacity", Opacity.Start, Opacity.First, Opacity.Second, Opacity.End);
            Floats(w, "startColor", StartColor.X, StartColor.Y, StartColor.Z);
            Floats(w, "endColor", EndColor.X, EndColor.Y, EndColor.Z);
            w.WriteString("look", Look.ToString().ToLowerInvariant());
            w.WriteNumber("softDistance", SoftDistance);
            w.WriteNumber("stretch", Stretch);
            if (Look == ParticleLook.Puff || Heat != 0 || HeatColor != defaults.HeatColor || Erosion != defaults.Erosion
                || Translucency != defaults.Translucency)
            {
                Floats(w, "heat", Heat.Start, Heat.First, Heat.Second, Heat.End);
                Floats(w, "heatColor", HeatColor.X, HeatColor.Y, HeatColor.Z);
                w.WriteNumber("erosion", Erosion);
                w.WriteNumber("translucency", Translucency);
            }
            if (Look is ParticleLook.Puff or ParticleLook.Haze || Billows != defaults.Billows) w.WriteNumber("billows", Billows);
            if (Look == ParticleLook.Haze || Bend != defaults.Bend) w.WriteNumber("bend", Bend);
            if (Collision is { } c)
            {
                w.WriteStartObject("collision");
                Floats(w, "normal", c.Normal.X, c.Normal.Y, c.Normal.Z);
                w.WriteNumber("offset", c.Offset);
                w.WriteNumber("restitution", c.Restitution);
                w.WriteNumber("friction", c.Friction);
                if (c.Kill) w.WriteBoolean("kill", true);
                w.WriteEndObject();
            }
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";

        static void Floats(Utf8JsonWriter w, string name, params ReadOnlySpan<float> values)
        {
            w.WriteStartArray(name);
            foreach (float v in values) w.WriteNumberValue(v);
            w.WriteEndArray();
        }
    }

    // Value equality compares burst contents rather than list references.
    public bool Equals(ParticleEffect? other) =>
        other is not null && Capacity == other.Capacity && Rate == other.Rate && Duration == other.Duration &&
        Bursts.SequenceEqual(other.Bursts) && Lifetime == other.Lifetime && Shape == other.Shape &&
        ShapeSize == other.ShapeSize && Direction == other.Direction && Spread == other.Spread && Speed == other.Speed &&
        Gravity == other.Gravity && Drag == other.Drag && Size == other.Size && SizeCurve == other.SizeCurve &&
        Opacity == other.Opacity && StartColor == other.StartColor && EndColor == other.EndColor && Look == other.Look &&
        SoftDistance == other.SoftDistance && Stretch == other.Stretch && Heat == other.Heat && HeatColor == other.HeatColor &&
        Erosion == other.Erosion && Billows == other.Billows && Translucency == other.Translucency && Bend == other.Bend &&
        Collision == other.Collision;

    public override int GetHashCode() => HashCode.Combine(Capacity, Rate, Bursts.Count, Lifetime, Look, Size, Speed, Collision);

    private static float Number(JsonElement v, string name)
    {
        if (v.ValueKind != JsonValueKind.Number || !v.TryGetSingle(out float f) || !float.IsFinite(f))
            throw new InvalidDataException($"Expected a number for '{name}'.");
        return f;
    }

    private static int Int(JsonElement v, string name)
    {
        if (v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int i))
            throw new InvalidDataException($"Expected a whole number for '{name}'.");
        return i;
    }

    private static float[] Numbers(JsonElement v, string name, int min, int max)
    {
        if (v.ValueKind == JsonValueKind.Number) return [Number(v, name)];
        if (v.ValueKind != JsonValueKind.Array || v.GetArrayLength() < min || v.GetArrayLength() > max)
            throw new InvalidDataException($"Expected {(min == max ? $"{min}" : $"{min} to {max}")} numbers for '{name}'.");
        return [.. v.EnumerateArray().Select(e => Number(e, name))];
    }

    private static ParticleRange ReadRange(JsonElement v, string name)
    {
        var n = Numbers(v, name, 1, 2);
        return new(n[0], n[^1]);
    }

    private static ParticleCurve ReadCurve(JsonElement v, string name)
    {
        var n = Numbers(v, name, 1, 4);
        return n.Length switch
        {
            1 => n[0],
            2 => ParticleCurve.Line(n[0], n[1]),
            4 => new(n[0], n[1], n[2], n[3]),
            _ => throw new InvalidDataException($"Expected 1, 2 or 4 numbers for '{name}'.")
        };
    }

    private static Vector3 ReadVector(JsonElement v, string name, bool allowScalar = false)
    {
        var n = Numbers(v, name, allowScalar ? 1 : 3, 3);
        if (n.Length == 1 && allowScalar) return new Vector3(n[0]);
        if (n.Length != 3) throw new InvalidDataException($"Expected 3 numbers for '{name}'.");
        return new(n[0], n[1], n[2]);
    }

    private static T Choice<T>(JsonElement v, string name) where T : struct, Enum
    {
        if (v.ValueKind == JsonValueKind.String && v.GetString() is { } text && text.All(char.IsAsciiLetterLower) &&
            Enum.TryParse<T>(text, ignoreCase: true, out var value) && Enum.IsDefined(value))
            return value;
        throw new InvalidDataException($"Expected one of {string.Join(", ", Enum.GetNames<T>().Select(n => n.ToLowerInvariant()))} for '{name}'.");
    }

    private static ParticleBurst[] ReadBursts(JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Expected an array of bursts.");
        var list = new List<ParticleBurst>();
        foreach (var b in v.EnumerateArray())
        {
            if (b.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected burst objects with time and count.");
            float time = 0;
            int count = -1;
            foreach (var p in b.EnumerateObject())
            {
                if (p.Name == "time") time = Number(p.Value, "bursts.time");
                else if (p.Name == "count") count = Int(p.Value, "bursts.count");
                else throw new InvalidDataException($"Unknown burst setting '{p.Name}'.");
            }
            if (count < 0) throw new InvalidDataException("Expected a count in every burst.");
            list.Add(new(time, count));
        }
        return [.. list];
    }

    private static ParticleCollision ReadCollision(JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected a collision object.");
        var c = new ParticleCollision(Vector3.UnitY, 0);
        foreach (var p in v.EnumerateObject())
        {
            c = p.Name switch
            {
                "normal" => c with { Normal = ReadVector(p.Value, "collision.normal") },
                "offset" => c with { Offset = Number(p.Value, "collision.offset") },
                "restitution" => c with { Restitution = Number(p.Value, "collision.restitution") },
                "friction" => c with { Friction = Number(p.Value, "collision.friction") },
                "kill" => p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False ? c with { Kill = p.Value.GetBoolean() }
                    : throw new InvalidDataException("Expected true or false for 'collision.kill'."),
                _ => throw new InvalidDataException($"Unknown collision setting '{p.Name}'.")
            };
        }
        return c;
    }
}
