using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>A finite point or spot source for PBR surfaces. Intensity is linear RGB at unit distance.</summary>
public readonly record struct LocalLight
{
    public const int Limit = 4;
    public Vector3 Position { get; init; }
    public Vector3 Intensity { get; init; }
    public float Range { get; init; }
    public bool Shadows { get; init; }
    public bool IsSpot { get; private init; }
    public Vector3 Direction { get; init; }
    public float InnerAngle { get; init; }
    public float OuterAngle { get; init; }

    public static LocalLight Point(Vector3 position, Vector3 intensity, float range, bool shadows = false) =>
        new() { Position = position, Intensity = intensity, Range = range, Shadows = shadows };

    /// <summary>Cone half angles in radians, measured from the light's outward direction.</summary>
    public static LocalLight Spot(Vector3 position, Vector3 intensity, float range,
        Vector3 direction, float innerAngle, float outerAngle, bool shadows = false) =>
        Point(position, intensity, range, shadows) with
        {
            IsSpot = true, Direction = direction, InnerAngle = innerAngle, OuterAngle = outerAngle
        };

    internal bool Casts => Shadows && Intensity != Vector3.Zero;

    internal void Validate()
    {
        if (!float.IsFinite(Position.LengthSquared()) || !float.IsFinite(Intensity.LengthSquared()) ||
            Intensity.X < 0 || Intensity.Y < 0 || Intensity.Z < 0)
            throw new ArgumentException("Expected a finite local light position and nonnegative RGB intensity.");
        if (!float.IsFinite(Range) || Range < .01f)
            throw new ArgumentOutOfRangeException(nameof(Range), "Expected a finite light range of at least 0.01.");
        if (!IsSpot) return;
        if (!float.IsFinite(Direction.LengthSquared()) || Direction.LengthSquared() < 1e-8f)
            throw new ArgumentException("Expected a finite nonzero spot direction.");
        if (!(0 <= InnerAngle && InnerAngle < OuterAngle && OuterAngle < MathF.PI / 2 &&
            MathF.Cos(InnerAngle) > MathF.Cos(OuterAngle)))
            throw new ArgumentException("Expected distinct spot cones with 0 <= inner < outer < pi/2 radians.");
    }
}

/// <summary>Reusable uniform data shared by native and browser hosts. Update after validating a scene.</summary>
public sealed class LocalLightBuffer
{
    public const int Columns = 6;
    public const int Rows = LocalLight.Limit;
    private const int MatrixOffset = 4 * (1 + 4 * Rows);
    // The std140 layout in lit.frag has one header, four vec4s per light, then six matrices per light.
    public const int Floats = MatrixOffset + Columns * Rows * 16;
    public float[] Data { get; } = new float[Floats];
    public int[] Tiles { get; } = new int[Columns * Rows];
    public int ShadowFaces { get; private set; }
    /// <summary>Shadowed lights that did not fit Scene.LocalShadowBudget in the last update.</summary>
    public int ShadowsDropped { get; private set; }
    private readonly bool[] _granted = new bool[Rows];

    // Rank casters by the distance from the eye to their range, then by index, and admit
    // each one whose faces still fit. A point light costs six projections, a spotlight one.
    private void Grant(Scene scene)
    {
        var lights = scene.LocalLights;
        Array.Clear(_granted);
        if (scene.LocalShadowBudget < 0)
            throw new ArgumentOutOfRangeException(nameof(scene.LocalShadowBudget), "Expected a nonnegative shadow budget.");
        Span<int> order = stackalloc int[Rows];
        Span<float> distance = stackalloc float[Rows];
        int casters = 0;
        var sun = scene.Lighting.GetValueOrDefault();
        var eye = new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z);
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i].Casts) continue;
            distance[i] = MathF.Max(0, Vector3.Distance(eye, lights[i].Position) - lights[i].Range);
            int at = casters++;
            while (at > 0 && distance[order[at - 1]] > distance[i]) order[at] = order[--at];
            order[at] = i;
        }
        int budget = scene.LocalShadowBudget;
        foreach (int i in order[..casters])
        {
            int faces = lights[i].IsSpot ? 1 : Columns;
            if (faces <= budget)
            {
                _granted[i] = true;
                budget -= faces;
            }
            else ShadowsDropped++;
        }
    }

    public Matrix4x4 Matrix(int tile) => MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(MatrixOffset))[tile];

    public void Update(Scene scene)
    {
        var lights = scene.LocalLights;
        ShadowFaces = ShadowsDropped = 0;
        Grant(scene);
        Data[0] = lights.Length;
        // The spare header components control IBL. Zero intensity removes ambient light.
        if (scene.Environment is { } env)
        {
            Data[1] = env.Intensity;
            (Data[3], Data[2]) = MathF.SinCos(env.Rotation);
        }
        else Data[1] = -1;
        var fields = MemoryMarshal.Cast<float, Vector4>(Data.AsSpan(4, MatrixOffset - 4));
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(MatrixOffset));
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            var axis = light.IsSpot ? Vector3.Normalize(light.Direction) : Vector3.Zero;
            fields[4 * i] = new(light.Position, light.Range);
            fields[4 * i + 1] = new(light.Intensity, light.IsSpot ? 1 : 0);
            fields[4 * i + 2] = new(axis, light.IsSpot ? MathF.Cos(light.OuterAngle) : 0);
            fields[4 * i + 3] = new(light.IsSpot ? MathF.Cos(light.InnerAngle) : 0, _granted[i] ? 1 : 0, 0, 0);
            if (!_granted[i]) continue;

            float fov = light.IsSpot ? light.OuterAngle * 2 : MathF.PI / 2;
            var projection = Matrix4x4.CreatePerspectiveFieldOfView(fov, 1, MathF.Min(.02f, light.Range * .005f), light.Range);
            for (int face = 0; face < (light.IsSpot ? 1 : Columns); face++)
            {
                var forward = light.IsSpot ? axis : face switch
                {
                    0 => Vector3.UnitX, 1 => -Vector3.UnitX,
                    2 => Vector3.UnitY, 3 => -Vector3.UnitY,
                    4 => Vector3.UnitZ, _ => -Vector3.UnitZ
                };
                var up = MathF.Abs(forward.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
                int tile = i * Columns + face;
                Tiles[ShadowFaces++] = tile;
                matrices[tile] = Matrix4x4.CreateLookTo(light.Position, forward, up) * projection;
            }
        }
    }
}
