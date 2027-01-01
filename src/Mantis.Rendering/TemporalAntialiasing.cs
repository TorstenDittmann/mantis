using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Temporal anti-aliasing for the main camera. Each frame shifts the projection by a sub-pixel
/// offset, writes motion vectors for the camera, rigid instances and changed vertices, and blends
/// the frame with the reprojected history. Requires <see cref="Scene.Lighting"/>. Camera views do
/// not use it. See docs/temporal-antialiasing.md.
/// </summary>
/// <param name="Feedback">
/// Weight of the history in each frame, from zero (the jittered frame alone) to 0.98. Higher values
/// smooth edges more and need more frames to settle after motion.
/// </param>
public readonly record struct TemporalAntialiasing(float Feedback = .9f)
{
    /// <summary>Fraction of the normal camera offset. Zero retains reprojection without moving the projection.</summary>
    public float JitterScale { get; init; } = 1;

    /// <summary>
    /// At native resolution, clip stale colors more strongly for flashes and transparent effects
    /// without motion vectors. Can increase shimmer on subpixel details. Upscaling already reacts
    /// to brightness changes separately.
    /// </summary>
    public bool Reactive { get; init; }

    /// <summary>
    /// Write motion vectors together with the camera's depth, so the opaque geometry is drawn once less. It takes effect
    /// in single-sample scenes that draw depth first and changes rounding at moving edges.
    /// See docs/temporal-antialiasing.md#share-camera-depth.
    /// </summary>
    public bool ShareDepth { get; init; }

    /// <summary>
    /// When the world is drawn smaller than the output, build the picture at the output's size from the samples of several
    /// frames instead of stretching it. See docs/temporal-antialiasing.md#reconstruct-at-output-resolution.
    /// </summary>
    public bool Upscale { get; init; }

    /// <summary>
    /// The share of the render scale that this scene needs with <see cref="Upscale"/>, from .5 to 1. A picture that a screen
    /// function paints or simplifies looks the same with fewer samples. Dynamic resolution still goes lower when it has to.
    /// </summary>
    public float Detail { get; init; } = 1;

    /// <summary>The largest history weight. One would keep the first frame forever.</summary>
    public const float MaxFeedback = .98f;
    /// <summary>Sub-pixel offsets in one jitter cycle, from the Halton (2, 3) sequence.</summary>
    public const int JitterPhases = 8;

    /// <summary>The default history weight of 0.9.</summary>
    public TemporalAntialiasing() : this(.9f) { }

    internal void Validate()
    {
        if (!(JitterScale is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(JitterScale));
        if (!(Detail is >= .5f and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Detail), "Expected a share of the render scale from .5 to 1.");
        if (!(Feedback is >= 0 and <= MaxFeedback))
            throw new ArgumentOutOfRangeException(nameof(Feedback), $"Expected a temporal feedback in [0, {MaxFeedback}].");
    }

    /// <summary>
    /// Offset of a frame's sample from the pixel center, in pixels within [-0.5, 0.5). Frame zero,
    /// the first frame after a history reset, is not shifted, so it matches a frame drawn without TAA.
    /// </summary>
    public static Vector2 Jitter(int frame)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frame);
        if (frame == 0) return Vector2.Zero;
        int index = (frame - 1) % JitterPhases + 1;
        return new(Halton(index, 2) - .5f, Halton(index, 3) - .5f);
    }

    /// <summary>The radical inverse of an index in a base, in [0, 1).</summary>
    public static float Halton(int index, int radix)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfLessThan(radix, 2);
        float result = 0, fraction = 1;
        while (index > 0)
        {
            fraction /= radix;
            result += fraction * (index % radix);
            index /= radix;
        }
        return result;
    }

    /// <summary>
    /// Shift a view-projection by a pixel offset on a target of this size. The offset moves every
    /// clip-space position by the same number of pixels, whatever its depth.
    /// </summary>
    public static Matrix4x4 Jittered(Matrix4x4 viewProjection, Vector2 pixels, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var ndc = JitterNdc(pixels, width, height);
        return viewProjection * Matrix4x4.CreateTranslation(ndc.X, ndc.Y, 0);
    }

    /// <summary>
    /// Map a point on the far background from one camera to the previous one: (x, y, 1, 0) in normalized
    /// device coordinates becomes the previous clip position (x, y, w, 0). A point infinitely far away is a
    /// direction, so the cameras' positions drop out. Null for an orthographic camera, where a direction has
    /// no place on the screen.
    /// </summary>
    internal static Matrix4x4? FarReprojection(Matrix4x4 current, Matrix4x4 previous)
    {
        // Clip x, y and w of the three axis directions. The row of the translation does not apply to them.
        static Matrix4x4 Directions(Matrix4x4 m) => new(
            m.M11, m.M12, m.M14, 0,
            m.M21, m.M22, m.M24, 0,
            m.M31, m.M32, m.M34, 0,
            0, 0, 0, 1);
        Matrix4x4 now = Directions(current), before = Directions(previous);
        if (!Matrix4x4.Invert(now, out var inverse)) return null;
        // A camera that did not turn reprojects exactly in place, without rounding.
        return now == before ? Matrix4x4.Identity : inverse * before;
    }

    // How far away the points lie that CameraMoves follows, in world units.
    private const float MovedDistance = 10;

    /// <summary>
    /// Whether a new camera moves most of a picture of this size by a quarter of a pixel or more, from which on the
    /// resolve clips all history without a search. It follows five points that lie 10 units away. A camera that only
    /// sways a little leaves them in place.
    /// </summary>
    internal static bool CameraMoves(Matrix4x4 current, Matrix4x4 previous, int width, int height)
    {
        if (current == previous || !Matrix4x4.Invert(current, out var inverse)) return false;
        int moved = 0;
        ReadOnlySpan<Vector2> places = [new(0, 0), new(-.6f, -.6f), new(.6f, -.6f), new(-.6f, .6f), new(.6f, .6f)];
        foreach (var place in places)
        {
            Vector3 near = At(new(place, 0), inverse), far = At(new(place, .5f), inverse);
            var point = near + Vector3.Normalize(far - near) * MovedDistance;
            // Both go through the same rounding, so what is left of it far from the origin mostly cancels.
            Vector3 now = At(point, current), before = At(point, previous);
            var pixels = new Vector2(now.X - before.X, now.Y - before.Y) * new Vector2(width, height) * .5f;
            // Also counts a point that the previous camera had behind it, whose place is not a number at worst.
            if (!(pixels.Length() < .25f)) moved++;
        }
        return moved >= 3;

        static Vector3 At(Vector3 p, Matrix4x4 m)
        {
            var clip = Vector4.Transform(new Vector4(p, 1), m);
            return new Vector3(clip.X, clip.Y, clip.Z) / clip.W;
        }
    }

    internal static Vector2 JitterNdc(Vector2 pixels, int width, int height) =>
        new(2 * pixels.X / width, 2 * pixels.Y / height);
}

/// <summary>
/// Frame-to-frame camera state behind <see cref="TemporalAntialiasing"/>, shared by both hosts.
/// A host begins each frame that has a motion stage and ends it once the frame was submitted.
/// </summary>
public sealed class TemporalHistory
{
    private Matrix4x4 _previous;
    private float _previousTime;
    private (int Width, int Height, int Format, int Shot) _key;
    private bool _valid, _active;
    private Matrix4x4 _current;
    private float _currentTime;
    private Vector3 _currentEye, _previousEye;

    /// <summary>Frames since the last reset. Zero means this frame has no history.</summary>
    public int Frame { get; private set; }
    /// <summary>True when this frame starts a new history: it is drawn without jitter or blending.</summary>
    public bool Reset => Frame == 0;
    /// <summary>History resets since the host started, including the first frame.</summary>
    public int Resets { get; private set; }
    /// <summary>Why the last reset happened: start, resize, format, cut, request, settings or failure.</summary>
    public string? LastReason { get; private set; }
    /// <summary>This frame's sample offset in pixels.</summary>
    public Vector2 Jitter { get; private set; }
    /// <summary>The same offset in normalized device coordinates, as the motion shaders add it.</summary>
    public Vector2 JitterNdc { get; private set; }
    /// <summary>The unjittered camera of this frame and the previous one. Equal after a reset.</summary>
    public Matrix4x4 Current => _current;
    public Matrix4x4 Previous => _previous;
    /// <summary>Lighting.EyeTime.W of this frame and the previous one, for animated foliage.</summary>
    public float CurrentTime => _currentTime;
    public float PreviousTime => _previousTime;
    /// <summary>The camera position (Lighting.EyeTime) of this frame and the previous one, for vertex functions.</summary>
    public Vector3 CurrentEye => _currentEye;
    public Vector3 PreviousEye => _previousEye;

    /// <summary>Drop the history, for example after a replay seek. The next frame starts again.</summary>
    public void Invalidate()
    {
        _valid = false;
        _pending ??= "request";
    }

    private string? _pending;
    // The vertex and instance arrays of each batch in the last submitted frame.
    // A GPU pose shares its bind vertices with every other pose of the rig, so it is keyed by its skin.
    private readonly List<(object? Vertices, Instance[] Instances)> _last = [];
    private readonly List<Instance[]?> _replaced = [];

    /// <summary>
    /// Per batch of this frame, the instance array drawn at the same position in the previous frame
    /// when the game replaced the array instead of updating it: same mesh vertices, same instance
    /// count, different array. Null for static transforms and where the array is unchanged, new or of another shape.
    /// Hosts read the replaced array as the previous transforms.
    /// </summary>
    public IReadOnlyList<Instance[]?> ReplacedInstances => _replaced;

    /// <summary>
    /// Start a frame with the unjittered camera in scene.ViewProjection. Returns the jittered
    /// matrix that every pass of this frame should use. Format identifies the history storage.
    /// </summary>
    /// <remarks>
    /// A multisampled world already averages coverage inside each pixel. Hosts then pass a jitter
    /// scale of one half, so the history does not blur edges over two pixels. Motion blur without
    /// temporal anti-aliasing passes zero: the motion vectors follow the camera without jitter.
    /// A host that stretches its history to a new render size passes <paramref name="rescaled"/>, so a new
    /// size does not reset it.
    /// </remarks>
    public Matrix4x4 Begin(Scene scene, int width, int height, int format, float jitterScale = 1, bool rescaled = false)
    {
        if (!(jitterScale is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(jitterScale));
        ArgumentNullException.ThrowIfNull(scene);
        if (_active) throw new InvalidOperationException("End the previous temporal frame first.");
        (int Width, int Height, int Format, int Shot) key = (width, height, format, scene.CameraShot);
        string? reason = !_valid ? _pending ?? "start"
            : !rescaled && (key.Width != _key.Width || key.Height != _key.Height) ? "resize"
            : key.Format != _key.Format ? "format"
            : key.Shot != _key.Shot ? "cut" : null;
        _current = scene.ViewProjection;
        _currentTime = scene.Lighting?.EyeTime.W ?? 0;
        var eye = scene.Lighting?.EyeTime ?? default;
        _currentEye = new Vector3(eye.X, eye.Y, eye.Z);
        if (reason != null)
        {
            Frame = 0;
            Resets++;
            LastReason = reason;
            _previous = _current;
            _previousTime = _currentTime;
            _previousEye = _currentEye;
        }
        else Frame++;
        _pending = null;
        _key = key;
        _replaced.Clear();
        var batches = scene.Batches;
        for (int i = 0; i < batches.Count; i++)
        {
            var mesh = batches[i].Mesh;
            // With the data that a vertex function reads, so an array of new data has a previous frame too.
            var instances = DataInstances.Of(batches[i]);
            Instance[]? previous = null;
            if (reason == null && !batches[i].StaticTransforms && i < _last.Count && !ReferenceEquals(_last[i].Instances, instances)
                && ReferenceEquals(_last[i].Vertices, (object?)mesh.Skin ?? mesh.VertexStore) && _last[i].Instances.Length == instances.Length)
                previous = _last[i].Instances;
            _replaced.Add(previous);
        }
        _batches = batches;
        Jitter = TemporalAntialiasing.Jitter(Frame) * (jitterScale * (scene.Temporal?.JitterScale ?? 1));
        JitterNdc = TemporalAntialiasing.JitterNdc(Jitter, width, height);
        _active = true;
        return Frame == 0 ? _current : _current * Matrix4x4.CreateTranslation(JitterNdc.X, JitterNdc.Y, 0);
    }

    /// <summary>Keep this frame's camera as the next frame's previous camera.</summary>
    public void End(bool submitted)
    {
        if (!_active) return;
        _active = false;
        if (!submitted)
        {
            // A failed frame wrote no history. Start over rather than blend with stale data.
            _valid = false;
            _pending = "failure";
            return;
        }
        _previous = _current;
        _previousTime = _currentTime;
        _previousEye = _currentEye;
        _valid = true;
        _last.Clear();
        if (_batches != null)
            foreach (var batch in _batches)
            {
                // Static pages can be repacked and change slots when cells leave the scene. Never use
                // such a slot as the previous pose of an unrelated draw with the same mesh and count.
                _last.Add(batch.StaticTransforms ? (null, []) : ((object?)batch.Mesh.Skin ?? batch.Mesh.VertexStore, DataInstances.Of(batch)));
            }
        _batches = null;
    }

    private List<Batch>? _batches;

    /// <summary>Forget everything when the scene turns temporal anti-aliasing off.</summary>
    public void Stop()
    {
        _active = false;
        _last.Clear();
        _replaced.Clear();
        _batches = null;
        if (_valid) _pending = "settings";
        _valid = false;
    }
}
