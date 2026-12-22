using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The roadblock and the single impact that removes its central section.</summary>
internal sealed class Breach
{
    public const int Impact = 780;
    // The shell is in flight for 0.4 s. The simulation records it when it is fired, so the presentation can draw its
    // trail from the recorded event alone.
    private const int Fired = Impact - 24;
    private const float Z = -9, Edge = 2.25f;
    private static readonly Vector3 Origin = new(0, 1.25f, Z);
    private static readonly Vector3 Gravity = new(0, -9.81f, 0);
    private static readonly Mesh Smoke = MakeSmoke();
    private static readonly PhysicsBox Left = PhysicsBox.FromBounds(new(-5, 0, Z - .42f), new(-Edge, 2.8f, Z + .42f));
    private static readonly PhysicsBox Right = PhysicsBox.FromBounds(new(Edge, 0, Z - .42f), new(5, 2.8f, Z + .42f));
    private static readonly PhysicsBox[] Scenery =
    [
        Left, Right,
        PhysicsBox.FromBounds(new(-10, -1, -35), new(10, 0, 15)),
        // Street facades, kerbs, and the bridge barricade.
        PhysicsBox.FromBounds(new(-10, 0, -24), new(-5.15f, 9, 10)),
        PhysicsBox.FromBounds(new(5.18f, 0, -24), new(10, 9, 10)),
        PhysicsBox.FromBounds(new(-6, 0, -24), new(-4, .11f, 10)),
        PhysicsBox.FromBounds(new(4, 0, -24), new(6, .11f, 10)),
        PhysicsBox.FromBounds(new(-3.6f, 0, 5.6f), new(3.6f, .8f, 6.4f))
    ];

    private readonly record struct Stone(Vector3 Position, Vector3 Size, int Tint, bool Breaks);
    private readonly record struct Fleck(Vector3 Velocity, float Size, float Life, float Phase);
    private struct Piece
    {
        public PhysicsBody Body;
        public Vector3 Impulse, Offset;
        public JointPose Before;
        public int Tint;
    }

    private readonly List<Stone> _stones = new(128);
    private readonly Piece[] _pieces = new Piece[144];
    private readonly Fleck[] _spray = new Fleck[112];
    private int _count;
    public bool Open { get; private set; }
    /// <summary>The recorded shell, from the tick it is fired. Its effects are rebuilt from this alone.</summary>
    public ImpactEvent? Shell { get; private set; }
    private uint _seed, _sidesSeed;
    private Mesh? _sides;
    public int Moving { get; private set; }
    public float Flash { get; private set; }
    private float _lastFlash;
    public float FlashAt(float blend) => float.Lerp(_lastFlash, Flash, blend);
    public Vector3 Marker => _pieces[28].Body.Center;

    public int WriteColliders(Span<PhysicsBox> destination)
    {
        if (!Open)
        {
            destination[0] = new PhysicsBox(new(0, 1.4f, Z), new(5, 1.4f, .42f));
            return 1;
        }
        destination[0] = Left;
        destination[1] = Right;
        return 2;
    }

    public void Reset(int seed)
    {
        Open = false;
        Shell = null;
        _seed = (uint)seed;
        if (_sidesSeed != _seed) _sides = null;
        Flash = _lastFlash = 0;
        _count = Moving = 0;
        _stones.Clear();
        var rng = new Random(seed ^ 0x50daf);
        float Range(float min, float max) => min + rng.NextSingle() * (max - min);
        ReadOnlySpan<int> palette = [0xad9b83, 0xbfb299, 0x938775, 0xa89579, 0x8f8378, 0xb6a387, 0xc2b697];
        for (int row = 0; row < 8; row++)
        {
            // Stagger the joints within each section without changing the passage width.
            for (int section = -1; section <= 1; section++)
            {
                int count = section == 0 ? 8 : 4;
                float left = section switch { -1 => -5, 0 => -Edge, _ => Edge };
                float end = section switch { -1 => -Edge, 0 => Edge, _ => 5 };
                float spacing = (end - left) / count;
                for (int i = 0; i < count; i++)
                {
                    float joint = i == count - 1 ? end :
                        end - (count - i - 1) * spacing + (row % 2 == 0 ? -.1f : .1f) + Range(-.06f, .06f);
                    var size = new Vector3(joint - left - .011f, .338f, Range(.75f, .85f));
                    var position = new Vector3((joint + left) * .5f, (row + .5f) * .35f, Z);
                    int tint = palette[rng.Next(palette.Length)];
                    _stones.Add(new Stone(position, size, tint, section == 0));
                    if (section == 0)
                        Fragment(position, size * Range(.16f, .31f), tint);
                    left = joint;
                }
            }
        }
        while (_count < _pieces.Length)
        {
            float radius = Range(.02f, .085f);
            Fragment(new(Range(-2, 2), Range(.15f, 2.7f), Z), new(radius, radius * .63f, radius * 1.15f),
                palette[rng.Next(palette.Length)]);
        }
        for (int i = 0; i < _spray.Length; i++)
        {
            float angle = Range(0, MathF.Tau);
            var velocity = new Vector3(MathF.Sin(angle), Range(-.23f, 1.36f), MathF.Cos(angle)) * Range(3.5f, 13);
            _spray[i] = new(velocity, Range(.015f, .042f), Range(.3f, 1.15f), angle);
        }

        void Fragment(Vector3 position, Vector3 half, int tint)
        {
            // Pieces peel off both faces of the wall. The impulse acts away from the center of mass.
            float face = rng.Next(2) == 0 ? 1 : -1;
            position.Z += face * (.42f + half.Length());
            float mass = half.X * half.Y * half.Z * 8 * 2100;
            var speed = new Vector3(MathF.CopySign(Range(3.8f, 6.3f), position.X),
                Range(2.8f, 9.3f), face * Range(2.4f, 7.3f));
            var offset = half * new Vector3(Range(-.23f, .23f), Range(-.21f, .21f), Range(-.14f, .14f));
            _pieces[_count++] = new Piece
            {
                Body = new PhysicsBody(position, half, mass),
                Before = new(position, Quaternion.Identity),
                Impulse = speed * mass,
                Offset = offset,
                Tint = tint
            };
        }
    }

    public void Step(int tick)
    {
        // It strikes the near face of the wall, which the camera sees, falling steeply from beyond it.
        if (Shell == null && tick >= Fired)
            Shell = new ImpactEvent(Impact, Impact / 60f, Origin + new Vector3(0, 0, .42f), Vector3.UnitZ, new(-7, -31, 3), _seed);
        if (tick < Impact) return;
        if (!Open)
        {
            Open = true;
            foreach (ref var p in _pieces.AsSpan())
                p.Body.ApplyImpulse(p.Impulse, p.Body.Center + p.Offset);
            Moving = _pieces.Length;
        }
        _lastFlash = Flash;
        Flash = MathF.Max(0, 1 - (tick - Impact) / 27f);
        Flash *= Flash;
        if (Moving == 0) return;
        Moving = 0;
        foreach (ref var p in _pieces.AsSpan())
        {
            p.Before = new(p.Body.Center, p.Body.Orientation);
            if (p.Body.Sleeping) continue;
            p.Body.Step(Scenery, Gravity, restitution: .18f, friction: .77f, damping: .15f);
            if (!p.Body.Sleeping) Moving++;
        }
    }

    public void Draw(Shapes s, float seconds, float blend)
    {
        DrawWall(s);
        float age = seconds - Impact / 60f;
        if (!Open) return;
        foreach (ref readonly var p in _pieces.AsSpan())
        {
            var pose = JointPose.Lerp(p.Before, new(p.Body.Center, p.Body.Orientation), blend);
            var model = CreateScale(p.Body.HalfSize * 2) * CreateFromQuaternion(pose.Rotation);
            model.Translation = pose.Position;
            s.Box(model, p.Tint);
        }
        if (age < 6) DrawBlast(s, MathF.Max(age, 0));
    }

    /// <summary>
    /// The two sections that survive the breach, merged into one batch with an ID, so the impact's scorch decal can
    /// project onto their faces.
    /// </summary>
    public Batch Sides => new(_sides ??= BuildSides(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "wall" };

    private Mesh BuildSides()
    {
        _sidesSeed = _seed;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        void Add(float x, float y, float z, float w, float h, float d, int rgb)
        {
            var model = CreateScale(w, h, d) * CreateTranslation(x, y, z);
            var color = new Vector4((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);
            uint start = (uint)vertices.Count;
            foreach (var v in Geometry.Cube.Vertices)
                vertices.Add(v with
                {
                    Position = Vector3.Transform(v.Position, model),
                    Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, model)), Color = v.Color * color
                });
            foreach (uint i in Geometry.Cube.Indices) indices.Add(start + i);
        }
        for (int side = -1; side <= 1; side += 2)
            Add(side * 3.625f, 1.4f, Z, 2.75f, 2.78f, .713f, 0x554b42);
        int index = 0;
        foreach (var stone in _stones)
        {
            index++;
            if (stone.Breaks) continue;
            var p = stone.Position;
            var d = stone.Size;
            Add(p.X, p.Y, p.Z, d.X, d.Y, d.Z, stone.Tint);
            if (index % 3 == 0)
                Add(p.X - .054f, p.Y + .106f, p.Z + d.Z * .5f, d.X * .44f, .037f, .013f, index % 2 == 0 ? 0x907c63 : 0xb8aa8e);
        }
        return new Mesh([.. vertices], [.. indices]);
    }

    private void DrawWall(Shapes s)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            // Split timber braces, rusty fixings, chipped warning paint and fragments of coping.
            float x = side * 3.74f;
            s.Box(x, 1.46f, Z + .48f, .19f, 2.96f, .17f, 0x684332, roll: side * .045f, material: 6);
            s.Box(x, 1.2f, Z + .615f, .125f, 2.22f, .125f, 0x533b2d, roll: side * .47f, material: 6);
            for (int i = 0; i < 2; i++)
            {
                float y = 1.7f + i * .31f;
                s.Box(x, y, Z + .71f, 1.97f, .29f, .065f, 0xc8b899, material: 6);
                for (int k = -1; k <= 1; k++)
                    s.Box(x + k * .57f + (i - .5f) * .176f, y, Z + .748f, .23f, .295f, .016f,
                        0x993b29, roll: -.526f, material: 6);
                for (int bolt = -1; bolt <= 1; bolt += 2)
                    s.Box(x + bolt * .88f, y, Z + .76f, .046f, .046f, .025f, 0x443a33);
            }
            for (int i = 0; i < 4; i++)
            {
                float at = side * (2.77f + .61f * i);
                s.Box(at, 2.86f, Z, .585f, .13f, .89f, 0xada088, roll: i == 0 ? side * .09f : 0);
                s.Box(at, .16f, Z + .61f, .63f, .31f, .4f, 0x827758, i * .06f, .11f, .04f);
                s.Box(at, .31f, Z + .61f, .49f, .065f, .31f, 0x928566, i * .06f, .11f, .04f);
            }
            if (Open)
            {
                for (int i = 0; i < 8; i++)
                {
                    // The blast tears out small chips around the opening.
                    float y = i * .35f + .12f;
                    s.Box(side * (Edge + .04f), y, Z + .18f, .19f, .21f, .42f,
                        i % 2 == 0 ? 0x6b5a4c : 0x746452, yaw: i * .24f, roll: .12f * i);
                }
            }
        }
        if (!Open)
            s.Box(0, 1.4f, Z, 4.5f, 2.78f, .713f, 0x554b42);
        int index = 0;
        foreach (var stone in _stones)
        {
            index++;
            if (Open || !stone.Breaks) continue;
            var p = stone.Position;
            var d = stone.Size;
            s.Box(p.X, p.Y, p.Z, d.X, d.Y, d.Z, stone.Tint);
            if (index % 3 == 0)
                s.Box(p.X - .054f, p.Y + .106f, p.Z + d.Z * .5f, d.X * .44f, .037f, .013f,
                    index % 2 == 0 ? 0x907c63 : 0xb8aa8e);
        }
    }

    private void DrawBlast(Shapes s, float age)
    {
        if (age < .45f)
        {
            float size = (1.15f + age * 10) * (1 - age / .45f);
            s.Add(Smoke, CreateScale(size * 1.4f, size * .97f, size) * CreateTranslation(0, 1.28f + age, Z),
                0xffe18b, 3);
            for (int i = 0; i < 16; i++)
            {
                var p = Origin + _spray[i].Velocity * (age * .54f);
                s.Add(Smoke, CreateScale(size * .74f, size * .8f, size * .66f)
                    * CreateFromYawPitchRoll(i, age * 3, i * 2) * CreateTranslation(p),
                    i % 3 == 0 ? 0xffed97 : 0xfd772d, 3);
            }
        }
        for (int i = 0; i < 50; i++)
        {
            ref readonly var f = ref _spray[i];
            bool dust = i >= 30;
            float life = f.Life * (dust ? 2.1f : 4.9f);
            if (age >= life) continue;
            float progress = age / life;
            float rise = dust ? .18f + age * .2f : 1.05f + age * (1.35f + f.Life);
            float expansion = 1 - MathF.Exp(-age * (dust ? 5 : 2.65f));
            float radius = (dust ? 3.7f : 1.45f) * expansion * (.42f + .6f * f.Life);
            var center = new Vector3(MathF.Sin(f.Phase) * radius - age * .38f,
                rise + f.Velocity.Y * expansion * (dust ? .035f : .096f),
                Z + MathF.Cos(f.Phase) * radius);
            float size = (.24f + expansion * .85f + progress * 1.1f) * (.63f + f.Size * 14);
            float alpha = (dust ? .33f : .48f) * (1 - progress) * (1 - progress);
            int color = dust ? 0xe0c19c : i % 3 == 0 ? 0x6b615b : i % 3 == 1 ? 0x453e38 : 0xaa9480;
            var model = CreateScale(size, size * (dust ? .42f : 1.1f), size)
                * CreateFromYawPitchRoll(f.Phase + age, age * .4f, .33f * MathF.Sin(f.Phase + age));
            model.Translation = center;
            s.Add(Smoke, model, color, 5, alpha);
        }
    }

    // Two nested faceted shells give each tumbling plume a denser core and a faint outer edge.
    private static Mesh MakeSmoke()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        const int sides = 7;
        void Layer(float radius, float opacity)
        {
            uint start = (uint)vertices.Count;
            for (int row = 0; row <= 4; row++)
            {
                float y = (row - 2) * .5f;
                float r = MathF.Sqrt(1 - y * y);
                for (int i = 0; i < sides; i++)
                {
                    float angle = MathF.Tau * i / sides + .31f * row;
                    var normal = new Vector3(r * MathF.Cos(angle), y, r * MathF.Sin(angle));
                    var tint = new Vector4(new Vector3(.9f + .1f * y), opacity);
                    vertices.Add(new Vertex(normal * radius, normal, tint, Vector2.Zero));
                    if (row == 4) continue;
                    uint a = start + (uint)(row * sides + i);
                    uint b = start + (uint)(row * sides + (i + 1) % sides);
                    if (row > 0) indices.AddRange([a, a + sides, b]);
                    if (row < 3) indices.AddRange([b, a + sides, b + sides]);
                }
            }
        }
        Layer(.68f, .28f);
        Layer(.47f, .78f);
        return new Mesh(vertices.ToArray(), indices.ToArray()) { Surface = Surface.Smoke };
    }
}
