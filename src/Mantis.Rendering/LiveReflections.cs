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
        Block = MeasureBlock();
        for (int face = 0; face < 6; face++) _cameras[face] = Camera(face);
    }

    private LiveReflection(Vector3 center, Vector3 extents, float blend, int size, bool floor) : this(center, extents, blend)
    {
        if (size is not (256 or 512 or 1024 or 2048))
            throw new ArgumentOutOfRangeException(nameof(size), "Expected 256, 512, 1024 or 2048 pixels.");
        (IsFloor, Size) = (floor, size);
        Block = MeasureBlock();
    }

    /// <summary>
    /// A mirror for a flat, level floor or still water. It draws the world above the floor as the camera sees it
    /// upside down, so the reflection is as sharp and complete as a real one. It costs one more camera instead of six
    /// faces, is always current and does not count for <see cref="Scene.LiveReflectionBudget"/>. Surfaces that face up
    /// inside the box reflect it, in the main camera only.
    /// </summary>
    /// <remarks>What lies lower than the mirror is left out. A puddle or a kerb that stands higher would cover the
    /// reflection from below, so give it a mirror at its own height.</remarks>
    /// <param name="center">A point on the floor. Its height is the height of the mirror.</param>
    /// <param name="extents">Half the size of the box in which surfaces reflect it. Keep Y small, such as 0.05, so that a step gets a mirror of its own.</param>
    /// <param name="blend">Width of the transition band inside the sides of the box, in meters.</param>
    /// <param name="size">Pixels along each edge of the picture that covers the camera's view: 256, 512, 1024 or 2048.</param>
    public static LiveReflection Floor(Vector3 center, Vector3 extents, float blend = 0, int size = 1024) => new(center, extents, blend, size, true);

    /// <summary>Whether this is a mirror made by <see cref="Floor"/>.</summary>
    public bool IsFloor { get; }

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

    /// <summary>
    /// Multiplier of <see cref="Scene.LodPixelError"/> for what it shows. A larger number draws distant plants and models
    /// from coarser levels, which waves and rough floors hide. The shape of the ground does not change.
    /// </summary>
    public float LodError
    {
        get;
        set => field = float.IsFinite(value) && value is >= 1 and <= 64 ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected a finite multiplier from 1 to 64.");
    } = 1;

    /// <summary>
    /// The reflection leaves out what is smaller than this many of its pixels: the longest side of the box around all
    /// instances of a <see cref="Batch"/>. Zero shows everything. A village far behind a lake has hundreds of small things.
    /// </summary>
    public float Smallest
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected a nonnegative number of pixels.");
    }

    /// <summary>
    /// A floor is drawn in one of this many frames, 1 to 4. In between, its last picture shows things where they were, at
    /// the right place for the camera of now. All floors in view keep to the smallest number among them.
    /// </summary>
    public int Every
    {
        get;
        set => field = value is >= 1 and <= 4 ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected one of 1 to 4 frames.");
    } = 1;

    // A picture that lasts shows this much more than the camera sees, for when the camera turns.
    internal const float Margin = 1.06f;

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

    // The world upside down in the main camera, drawn from below the floor.
    internal readonly record struct Mirror(Matrix4x4 Camera, Matrix4x4 Clipped, Vector3 Eye, Vector4 Ahead, Vector4 Right, Vector4 Up);

    // Whether the last camera saw the floor from above.
    internal bool Mirrors { get; private set; }

    // Null when the camera is not above the floor or has no perspective.
    internal Mirror? MirrorOf(in Matrix4x4 viewProjection, Vector3 eye)
    {
        Mirrors = false;
        // Leave out what lies in the floor itself.
        float floor = Center.Y + .004f, below = 2 * Center.Y - eye.Y, height = floor - below;
        if (height < .01f || viewProjection.M14 == 0 && viewProjection.M24 == 0 && viewProjection.M34 == 0) return null;
        var camera = MirrorCamera(viewProjection);
        // The way from the eye to one unit of depth, for the middle of the picture and for one step right and up in it.
        var a = new Matrix4x4(camera.M11, camera.M12, camera.M14, 0, camera.M21, camera.M22, camera.M24, 0,
            camera.M31, camera.M32, camera.M34, 0, 0, 0, 0, 1);
        if (!Matrix4x4.Invert(a, out var ways)) return null;
        float steepest = ways.M32 + MathF.Abs(ways.M12) + MathF.Abs(ways.M22);
        if (!(steepest > 1e-4f)) return null;
        // The near plane lies in the floor. Depth then grows from 0 there to at most 1 along the steepest ray.
        var clipped = camera;
        (clipped.M13, clipped.M23, clipped.M33, clipped.M43) = (0, 1 / steepest, 0, -floor / steepest);
        Mirrors = true;
        return new(camera, clipped, new(eye.X, below, eye.Z), new(ways.M31, ways.M32, ways.M33, steepest),
            new(ways.M11, ways.M12, ways.M13, height), new(ways.M21, ways.M22, ways.M23, 1));
    }

    // Upside down in the world and in the picture, so triangles keep their front.
    private Matrix4x4 MirrorCamera(in Matrix4x4 viewProjection) =>
        Matrix4x4.CreateScale(1, -1, 1) * Matrix4x4.CreateTranslation(0, 2 * Center.Y, 0) * viewProjection * Matrix4x4.CreateScale(1, -1, 1);

    internal bool Reaches(in Matrix4x4 viewProjection) => Geometry.Visible(Center - Extents, Center + Extents, viewProjection);

    // Whether a box covers at least a pixel of a face.
    internal bool Shows(Vector3 min, Vector3 max) =>
        Vector3.DistanceSquared(Vector3.Clamp(Center, min, max), Center) < Vector3.DistanceSquared(min, max) * Size * Size / 4;

    // The same for the picture of a camera, which the six faces do not depend on.
    internal bool Shows(Vector3 min, Vector3 max, in Matrix4x4 viewProjection) =>
        IsFloor ? max.Y > Center.Y && Geometry.Visible(min, max, MirrorCamera(viewProjection)) : Shows(min, max);

    // The texels it needs in the environment atlas: six faces wide, with the sharp picture above the blurred ones. Rows
    // are a multiple of 32 texels, because buffer copies need rows of 256 bytes.
    internal const int SmallestSide = 8;

    // A floor has a picture for each halving down to the smallest side.
    internal int Levels => IsFloor ? BitOperations.Log2((uint)Size) - 2 : 6;
    internal static int Side(int size, int level) => Math.Max(size >> level, SmallestSide);
    internal (int Width, int Height) Block { get; }
    private (int Width, int Height) MeasureBlock()
    {
        int height = 0;
        for (int level = 0; level < Levels; level++) height += Side(Size, level) + 2;
        return (((IsFloor ? 1 : 6) * (Size + 2) + 31) & ~31, height);
    }

    // The uniform block: the number of probes, then for each its center and blend, its extents and intensity, and its
    // place in the atlas, size and 1 for a floor. At the end, what turns a point into its place in the camera's picture.
    internal const int Floats = 4 * (1 + 3 * Limit + 3);

    // The camera of an earlier picture with the jitter of this frame, so that each pixel still finds the same place.
    internal static Matrix4x4 Jittered(in Matrix4x4 earlier, in Matrix4x4 camera, in Matrix4x4 jittered)
    {
        Vector4 w = new(camera.M14, camera.M24, camera.M34, camera.M44);
        float square = w.LengthSquared();
        if (square == 0) return earlier;
        float x = Vector4.Dot(new Vector4(jittered.M11 - camera.M11, jittered.M21 - camera.M21, jittered.M31 - camera.M31, jittered.M41 - camera.M41), w) / square;
        float y = Vector4.Dot(new Vector4(jittered.M12 - camera.M12, jittered.M22 - camera.M22, jittered.M32 - camera.M32, jittered.M42 - camera.M42), w) / square;
        return earlier * new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x / Margin, y / Margin, 0, 1);
    }

    // Only the main camera sees floors.
    internal static void Write(Span<float> data, IReadOnlyList<LiveReflection> probes, EnvironmentAtlas atlas, in Matrix4x4 camera, bool main = true)
    {
        var v = MemoryMarshal.Cast<float, Vector4>(data);
        v.Clear();
        v[0] = new(probes.Count, 0, 0, 0);
        for (int i = 0; i < probes.Count; i++)
        {
            var (x, y) = atlas.Live[i];
            v[1 + 3 * i] = new(probes[i].Center, probes[i].Blend);
            v[2 + 3 * i] = probes[i].IsFloor && !(main && probes[i].Mirrors) ? default : new(probes[i].Extents, probes[i].Intensity);
            v[3 + 3 * i] = new(x, y, probes[i].Size, probes[i].IsFloor ? 1 : 0);
        }
        int at = 1 + 3 * Limit;
        v[at] = new(camera.M11, camera.M21, camera.M31, camera.M41);
        v[at + 1] = new(camera.M12, camera.M22, camera.M32, camera.M42);
        v[at + 2] = new(camera.M14, camera.M24, camera.M34, camera.M44);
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

    // Pending turns belong to a probe, even if list order changes its priority.
    internal void Reorder(ReadOnlySpan<LiveReflection> previous, ReadOnlySpan<LiveReflection> current)
    {
        Span<State> saved = stackalloc State[Faces];
        _faces.CopyTo(saved);
        Array.Clear(_faces);
        for (int i = 0; i < current.Length; i++)
            for (int j = 0; j < previous.Length; j++)
                if (ReferenceEquals(current[i], previous[j]))
                {
                    saved.Slice(j * 6, 6).CopyTo(_faces.AsSpan(i * 6));
                    break;
                }
    }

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
