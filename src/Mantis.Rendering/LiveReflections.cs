using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// A reflection probe that the host draws while the game runs, so polished floors, puddles, glass and paint also show
/// things that move and things the camera does not see. It draws the scene from <see cref="Center"/> into six faces.
/// Things that stand still are kept and drawn again in turn, and things that move are drawn over them. Surfaces inside
/// the box follow their mirror ray through the depths of the faces, so a reflection lies where the object stands.
/// Keep one object and add it to <see cref="Scene.LiveReflections"/> every frame. See docs/reflections.md.
/// </summary>
public sealed class LiveReflection
{
    /// <summary>Live probes per scene.</summary>
    public const int Limit = 4;
    /// <summary>Batches on every layer.</summary>
    public const int AllLayers = LocalLight.AllLayers;

    /// <param name="center">Where the probe looks from. Choose an open place at about the height of what it should show.</param>
    /// <param name="extents">Half the size of the box in which surfaces reflect the probe, along each world axis.</param>
    /// <param name="blend">Width of the transition band inside the box faces, in meters. Zero gives a hard edge.</param>
    /// <param name="size">Pixels along each edge of a face: 32, 64, 128 or 256.</param>
    public LiveReflection(Vector3 center, Vector3 extents, float blend = 1, int size = 128)
    {
        if (!(float.IsFinite(center.X) && float.IsFinite(center.Y) && float.IsFinite(center.Z)))
            throw new ArgumentException("Expected a finite probe center.", nameof(center));
        if (!(extents.X > 0 && extents.Y > 0 && extents.Z > 0 && float.IsFinite(extents.X + extents.Y + extents.Z)))
            throw new ArgumentException("Expected positive finite probe extents.", nameof(extents));
        if (!(blend >= 0 && float.IsFinite(blend)))
            throw new ArgumentOutOfRangeException(nameof(blend), "Expected a nonnegative blend distance.");
        if (size is not (32 or 64 or 128 or 256))
            throw new ArgumentOutOfRangeException(nameof(size), "Expected 32, 64, 128 or 256 pixels.");
        (Center, Extents, Blend, Size) = (center, extents, blend, size);
        for (int face = 0; face < 6; face++) _cameras[face] = Camera(face);
    }

    public Vector3 Center { get; }
    public Vector3 Extents { get; }
    public float Blend { get; }
    public int Size { get; }

    /// <summary>Multiplier of the light it shows.</summary>
    public float Intensity
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected a nonnegative intensity.");
    } = 1;

    /// <summary>
    /// The layers it shows. Give an object a <see cref="Batch.Layers"/> bit that is not in here to leave it out, such as
    /// a body that surrounds the probe.
    /// </summary>
    public int Layers
    {
        get;
        set => field = (value & ~AllLayers) == 0 ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected layers in bits 0 to 15.");
    } = AllLayers;

    /// <summary>Clip distances of the six cameras.</summary>
    internal const float Near = .05f, Far = 2000;

    private readonly Matrix4x4[] _cameras = new Matrix4x4[6];

    /// <summary>The camera of a face: +X, -X, +Y, -Y, +Z, -Z.</summary>
    internal Matrix4x4 ViewProjection(int face) => _cameras[face];

    // Faces keep the orientation of EnvironmentMap, seen from inside. The host mirrors the picture afterwards.
    private Matrix4x4 Camera(int face)
    {
        var (forward, up) = face switch
        {
            0 => (Vector3.UnitX, Vector3.UnitY), 1 => (-Vector3.UnitX, Vector3.UnitY),
            2 => (Vector3.UnitY, -Vector3.UnitZ), 3 => (-Vector3.UnitY, Vector3.UnitZ),
            4 => (Vector3.UnitZ, Vector3.UnitY), _ => (-Vector3.UnitZ, Vector3.UnitY)
        };
        return Matrix4x4.CreateLookAt(Center, Center + forward, up)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, Near, Far);
    }

    internal bool Reaches(in Matrix4x4 viewProjection) => Geometry.Visible(Center - Extents, Center + Extents, viewProjection);

    // Whether a box covers at least a pixel of a face.
    internal bool Shows(Vector3 min, Vector3 max) =>
        Vector3.DistanceSquared(Vector3.Clamp(Center, min, max), Center) < Vector3.DistanceSquared(min, max) * Size * Size / 4;

    // The texels it needs in the environment atlas: six faces wide, with the sharp picture above the blurred ones. Rows
    // are a multiple of 32 texels, because buffer copies need rows of 256 bytes.
    internal const int Levels = 6, SmallestSide = 8;
    internal static int Side(int size, int level) => Math.Max(size >> level, SmallestSide);
    internal (int Width, int Height) Block
    {
        get
        {
            int height = 0;
            for (int level = 0; level < Levels; level++) height += Side(Size, level) + 2;
            return ((6 * (Size + 2) + 31) & ~31, height);
        }
    }

    // The uniform block: the number of probes and the frame of temporal anti-aliasing, which the host adds, then for each its center and blend, its extents and intensity, and its
    // place in the atlas and face size.
    internal const int Floats = 4 * (1 + 3 * Limit);

    internal static void Write(Span<float> data, IReadOnlyList<LiveReflection> probes, EnvironmentAtlas atlas)
    {
        var v = MemoryMarshal.Cast<float, Vector4>(data);
        v.Clear();
        v[0] = new(probes.Count, 0, 0, 0);
        for (int i = 0; i < probes.Count; i++)
        {
            var (x, y) = atlas.Live[i];
            v[1 + 3 * i] = new(probes[i].Center, probes[i].Blend);
            v[2 + 3 * i] = new(probes[i].Extents, probes[i].Intensity);
            v[3 + 3 * i] = new(x, y, probes[i].Size, 0);
        }
    }

    internal static void Validate(Scene scene)
    {
        var probes = scene.LiveReflections;
        ArgumentNullException.ThrowIfNull(probes);
        if (scene.LiveReflectionBudget < 1)
            throw new ArgumentOutOfRangeException(nameof(scene.LiveReflectionBudget), "Expected a budget of at least one face.");
        if (probes.Count == 0) return;
        if (scene.Environment is null) throw new ArgumentException("Live reflections require Scene.Environment.");
        if (probes.Count > Limit) throw new ArgumentException($"A scene accepts at most {Limit} live reflections.");
        for (int i = 0; i < probes.Count; i++)
        {
            ArgumentNullException.ThrowIfNull(probes[i]);
            for (int j = 0; j < i; j++)
                if (ReferenceEquals(probes[i], probes[j])) throw new ArgumentException("Add each live reflection once per frame.");
        }
    }
}

/// <summary>
/// Chooses the faces of live reflections that one frame draws. Everything a face shows is current right after its turn,
/// so a new probe and a seek, which draw every face, give the picture that a run with a sufficient budget shows.
/// </summary>
internal sealed class LiveReflectionPlan
{
    public const int Faces = 6 * LiveReflection.Limit;

    /// <summary>What a face needs this frame.</summary>
    [Flags]
    public enum Need
    {
        None = 0,
        /// <summary>Something in it moves or moved until now.</summary>
        Movement = 1,
        /// <summary>Something it keeps has gone or moved away.</summary>
        Scenery = 2,
        /// <summary>It has never been drawn, or not since a seek.</summary>
        Everything = 4,
        /// <summary>It belongs to a probe that nothing in view reflects.</summary>
        Hidden = 8
    }

    public readonly record struct Turn(int Face, bool Scenery);

    private struct State { public int Scenery, Waiting; public Need Owed; }

    private readonly State[] _faces = new State[Faces];
    private readonly List<Turn> _turns = [];
    private readonly List<int> _order = [];

    /// <summary>The faces to draw, in order.</summary>
    public IReadOnlyList<Turn> Turns => _turns;
    /// <summary>The most frames for which a face in use has shown something in an earlier place.</summary>
    public int Age { get; private set; }

    /// <summary>
    /// Plan one frame. One turn goes to the scenery that was drawn longest ago, and the others to the faces with changes
    /// that have waited longest. Faces that need everything are drawn at once and do not count.
    /// </summary>
    public void Next(ReadOnlySpan<Need> needs, int budget)
    {
        _turns.Clear();
        _order.Clear();
        int oldest = -1;
        for (int i = 0; i < needs.Length; i++)
        {
            ref var face = ref _faces[i];
            face.Owed |= needs[i] & (Need.Movement | Need.Scenery);
            if ((needs[i] & Need.Everything) != 0)
            {
                Take(i, scenery: true);
                continue;
            }
            face.Scenery++;
            if (face.Owed != 0) face.Waiting++;
            if ((needs[i] & Need.Hidden) != 0) continue;
            if (oldest < 0 || face.Scenery > _faces[oldest].Scenery) oldest = i;
            if (face.Owed != 0) _order.Add(i);
        }
        if (oldest >= 0)
        {
            Take(oldest, scenery: true);
            budget--;
        }
        // Few enough to pick the longest wait each time.
        for (; budget > 0; budget--)
        {
            int next = -1;
            foreach (int i in _order)
                if (_faces[i].Owed != 0 && (next < 0 || _faces[i].Waiting > _faces[next].Waiting)) next = i;
            if (next < 0) break;
            Take(next, (_faces[next].Owed & Need.Scenery) != 0);
        }
        Age = 0;
        for (int i = 0; i < needs.Length; i++)
            if ((needs[i] & Need.Hidden) == 0) Age = Math.Max(Age, _faces[i].Waiting);
    }

    private void Take(int face, bool scenery)
    {
        _turns.Add(new(face, scenery));
        ref var state = ref _faces[face];
        state.Waiting = 0;
        state.Owed = Need.None;
        if (scenery) state.Scenery = 0;
    }
}
