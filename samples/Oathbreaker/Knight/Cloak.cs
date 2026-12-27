using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>How a cloak is cut: where it is pinned, how far it falls and flares, and what the years have torn from it.</summary>
/// <param name="Top">Height of the pins on the unposed body.</param>
/// <param name="Fall">Its length.</param>
/// <param name="Pins">Half the width that lies on the shoulders.</param>
/// <param name="Hem">Half the width at the hem.</param>
/// <param name="Torn">From 0, whole, to 1, in rags.</param>
/// <param name="Seed">Where it is torn.</param>
/// <param name="Cloth">rgb of the wool, roughness.</param>
/// <param name="Border">rgb of the thread along the edge and how much of it is left.</param>
internal sealed record Drape(float Top, float Fall, float Pins, float Hem, float Torn, int Seed, Vector4 Cloth, Vector4 Border)
{
    /// <summary>rgb of the side that lies on his back, roughness.</summary>
    public Vector4 Lining { get; init; } = new(.070f, .0055f, .006f, .9f);
    /// <summary>How much light shines through it.</summary>
    public float Sheer { get; init; }
    /// <summary>How far feathers or plates stand out under it below the belt, in metres.</summary>
    public float Train { get; init; }
    /// <summary>How far the pins stand behind the middle of the chest, in metres, and how thick the body is under the cloth against the shared one.</summary>
    public float Deep { get; init; } = .148f;
    public float Girth { get; init; } = 1;
    /// <summary>Points along the hem, like the wing of a bat, and how far they hang below it in metres.</summary>
    public int Points { get; init; }
    public float Dag { get; init; }
    /// <summary>How well the raven can still be seen that was once sewn on it, and how much of it is worked in black silk feathers.</summary>
    public float Raven { get; init; }
    public float Plumage { get; init; }
    /// <summary>Moves that throw it open like wings: when it begins to open, when it is wide and when he lets it fall.</summary>
    public (string Move, int From, int Wide, int Until)[] Wings { get; init; } = [];

    /// <summary>How heavy it is and how it moves.</summary>
    public ClothSettings Stuff { get; init; } = new() { Weight = 1.1f, Stiffness = .16f, Drag = .30f, Damping = .92f, Settling = 4.5f, Sinking = 22, Gravity = 15, Friction = .25f, Room = .022f, Steps = 8, FadeTicks = 9 };

    public static readonly Drape Knight = new(1.500f, 1.10f, .236f, .70f, .75f, 11, new(.115f, .0085f, .0092f, .92f), new(.30f, .19f, .07f, .55f))
    {
        // Thick wool, wet from the snow. It hangs from his shoulders and drags behind him.
        Raven = 1, Deep = .180f, Girth = 1.24f, Stuff = new() { Weight = 2.6f, Stiffness = .30f, Drag = .30f, Damping = .92f, Settling = 4.5f, Sinking = 25, Gravity = 21, Friction = .30f, Room = .022f, Steps = 8, FadeTicks = 9 },
    };
    /// <summary>The lord's: black velvet as long as he is tall, lined with crimson silk, cut to open into wings.</summary>
    public static readonly Drape Lord = new(1.485f, 1.36f, .190f, 1.25f, .22f, 5, new(.0065f, .0060f, .0085f, .78f), new(.38f, .20f, .05f, .8f))
    {
        Lining = new(.19f, .0056f, .009f, .46f), Sheer = 3.4f, Deep = .188f, Train = .15f, Plumage = 1, Points = 9, Dag = .13f, Wings = [("wings", 27, 39, 60), ("unveil", 42, 60, 84)],
    };
}

/// <summary>A cloak on a fighter's shoulders. It is simulated with the game, so a replay folds it the same way, and nothing in the rules reads it.</summary>
internal sealed class Cloak
{
    private const int Columns = 36, Rows = 28;
    private readonly ClothDesign _design; private readonly Cloth _cloth; private readonly Vector3[] _targets, _now; private readonly Drape _cut; private readonly float[] _across; private readonly Sheet _close, _plain; private bool _hung;
    private readonly ClothCollider[] _body = new ClothCollider[25];
    private Vector4 _seat, _before; // Hips and the height at which cloth meets the ground.
    private float _scale;
    private static readonly Dictionary<Drape, (Mantis.Rendering.ShaderMaterial Look, SurfaceMaps Maps)> Woven = [];

    public Cloak(Drape cut)
    {
        _cut = cut; var tears = Loom.Tears(cut, Columns);
        // Beside a tear every point exists twice, a hair apart.
        var split = tears.ToDictionary(t => (int)Round(t.U * Columns), t => (int)Floor(t.V * Rows)); var points = new List<Vector3>(); var place = new Dictionary<(int, int, int), int>();
        foreach (int j in Enumerable.Range(0, Rows + 1)) foreach (int i in Enumerable.Range(0, Columns + 1)) foreach (int side in split.TryGetValue(i, out int high) && j > high ? (int[])[-1, 1] : [0])
        {
            float u = (float)i / Columns, v = (float)j / Rows, across = 2 * u - 1, half = float.Lerp(cut.Pins, cut.Hem, Pow(v, .8f)), bend = across * 1.15f, depth = cut.Deep + .06f * v;
            // Pinned along the back of the collar. Pleats give it more cloth than width.
            float pleat = Cos(across * PI * 5.5f) * (.012f + .040f * v); var p = new Vector3(half * Sin(bend) / Sin(1.15f), cut.Top - cut.Fall * v - .030f * across * across * (1 - v), .012f - (depth + pleat) * (.62f + .38f * Cos(bend)) - .02f * v);
            if (side != 0) p.X += side * .0015f * (j - high);
            // Between two points of the hem the cloth is cut away in an arch.
            if (cut.Points > 0) { float x = u * cut.Points % 1 * 2 - 1; p.Y += cut.Dag * (1 - x * x) * Turn.Smooth(.72f, 1, v); }
            place[(i, j, side)] = points.Count; points.Add(p);
        }
        int Point(int i, int j, int side) => place.TryGetValue((i, j, side), out int one) ? one : place[(i, j, 0)];
        var triangles = new List<int>(); for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
        {
            int a = Point(i, j, 1), b = Point(i + 1, j, -1), c = Point(i, j + 1, 1), d = Point(i + 1, j + 1, -1); triangles.AddRange((i + j) % 2 == 0 ? [a, b, c, b, d, c] : [a, d, c, a, b, d]);
        }
        _design = new([.. points], [.. triangles]); _targets = new Vector3[points.Count]; _now = new Vector3[points.Count]; _across = new float[points.Count]; foreach (var ((i, _, _), at) in place) _across[at] = 2f * i / Columns - 1;
        if (!Woven.TryGetValue(cut, out var cloth))
            Woven[cut] = cloth = (Assets.Load(typeof(ProjectGame).Assembly).Surface("wool").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), Bodies.Solid).With("ells", new Vector4(cut.Pins, cut.Hem, cut.Fall, cut.Sheer)).With("lining", cut.Lining), Loom.Weave(cut, tears, cut.Hem > 1 ? 1536 : 1024));
        Sheet Drawn(int fine) => new(fine, (i, j, side) => split.TryGetValue(i, out int high) && j > high ? (Point(i, j, side), true) : (Point(i, j, 0), false), cloth.Look, cloth.Maps); _close = Drawn(3); _plain = Drawn(1);
        float Slack(Vector3 p) { float down = (cut.Top - p.Y) / cut.Fall; return down < .035f ? 0 : down < .075f ? .008f : .86f * (cut.Top - p.Y); }
        _cloth = new(_design, Slack, cut.Stuff);
    }

    /// <summary>
    /// What is drawn of the cloth: a sheet that runs smoothly through its points, with each cell cut into smaller ones. Every vertex is a fixed sum of
    /// the sixteen points around it, and so are the two directions that give its normal.
    /// </summary>
    private sealed class Sheet
    {
        private readonly Mesh _mesh; private Mesh? _ashen; private readonly Vertex[] _vertices; private readonly int[] _point; private readonly Vector3[] _share; private static readonly Instance[] Placed = [new(Matrix4x4.Identity, Vector4.One)];

        public Sheet(int fine, Func<int, int, int, (int Point, bool Split)> point, Mantis.Rendering.ShaderMaterial look, SurfaceMaps maps)
        {
            var vertices = new List<Vertex>(); var indices = new List<uint>(); var points = new List<int>(); var shares = new List<Vector3>(); var place = new Dictionary<(int, int, int), uint>(); Span<int> at = stackalloc int[16]; Span<Vector3> share = stackalloc Vector3[16];
            // Weights of four points in a row at t between the middle two, and those of the slope there.
            static (Vector4, Vector4) Curve(float t) => (new Vector4(-t + 2 * t * t - t * t * t, 2 - 5 * t * t + 3 * t * t * t, t + 4 * t * t - 3 * t * t * t, -t * t + t * t * t) / 2, new Vector4(-1 + 4 * t - 3 * t * t, -10 * t + 9 * t * t, 1 + 8 * t - 9 * t * t, -2 * t + 3 * t * t) / 2);
            // Past an edge the sheet runs straight on.
            static Vector4 Ends(Vector4 w, bool first, bool last) { if (first) (w.Y, w.Z, w.X) = (w.Y + 2 * w.X, w.Z - w.X, 0); if (last) (w.Z, w.Y, w.W) = (w.Z + 2 * w.W, w.Y - w.W, 0); return w; }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++) for (int y = 0; y < fine; y++) for (int x = 0; x < fine; x++)
            {
                uint a = Corner(x, y), b = Corner(x + 1, y), c = Corner(x, y + 1), d = Corner(x + 1, y + 1); indices.AddRange((i * fine + x + j * fine + y) % 2 == 0 ? [a, b, c, b, d, c] : [a, d, c, a, b, d]);
                uint Corner(int s, int t)
                {
                    int side = s == 0 && point(i, j + 1, 1).Split ? 1 : s == fine && point(i + 1, j + 1, -1).Split ? -1 : 0; if (side != 0 && t == 0 && !point(s == 0 ? i : i + 1, j, side).Split) side = 0;
                    if (place.TryGetValue((i * fine + s, j * fine + t, side), out uint found)) return found; Span<int> four = stackalloc int[4]; int n = points.Count;
                    var (down, falls) = Curve((float)t / fine); (down, falls) = (Ends(down, j == 0, j == Rows - 1), Ends(falls, j == 0, j == Rows - 1));
                    for (int r = 0; r < 4; r++)
                    {
                        int row = Math.Clamp(j + r - 1, 0, Rows); var (left, cutLeft) = point(i, row, 1); var (right, cutRight) = point(i + 1, row, -1); bool first = i == 0 || cutLeft, last = i == Columns - 1 || cutRight;
                        four[0] = first ? left : point(i - 1, row, 1).Point; four[1] = left; four[2] = right; four[3] = last ? right : point(i + 2, row, -1).Point; var (over, runs) = Curve((float)s / fine); (over, runs) = (Ends(over, first, last), Ends(runs, first, last));
                        for (int k = 0; k < 4; k++) { points.Add(four[k]); shares.Add(new(over[k] * down[r], runs[k] * down[r], over[k] * falls[r])); }
                    }
                    vertices.Add(new(default, Vector3.UnitY, Vector4.One, new((i + (float)s / fine) / Columns, (j + (float)t / fine) / Rows))); return place[(i * fine + s, j * fine + t, side)] = (uint)vertices.Count - 1;
                }
            }
            _vertices = [.. vertices]; _point = [.. points]; _share = [.. shares]; _mesh = new(_vertices, [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .9f), Shading = look, Maps = maps, Uv1 = new Vector2[_vertices.Length] };
        }

        public Batch Draw(ReadOnlySpan<Vector3> points, float ash, Vector4 seat, float scale)
        {
            var hips = new Vector3(seat.X, seat.Y, seat.Z);
            for (int i = 0, k = 0; i < _vertices.Length; i++)
            {
                Vector3 at = default, across = default, down = default; for (int e = k + 16; k < e; k++) { var p = points[_point[k]]; var w = _share[k]; at += p * w.X; across += p * w.Y; down += p * w.Z; }
                // A cubic fold can dip below both its endpoints, or arch back up between
                // two points trapped beneath the hip plates. Keep the contact in the fine mesh.
                at.Y = Max(at.Y, seat.W);
                if (at.Y < hips.Y && at.Y < seat.W + .13f * scale && hips.Y < seat.W + .50f * scale)
                {
                    float under = Turn.Smooth(.37f, .26f, Vector3.Distance(at, hips) / scale);
                    float flat = Turn.Smooth(.13f, .07f, (at.Y - seat.W) / scale);
                    at.Y = float.Lerp(at.Y, seat.W, under * flat);
                }
                var n = Vector3.Cross(across, down); float length = n.Length(); _vertices[i] = _vertices[i] with { Position = at, Normal = length > 1e-9f ? n / length : Vector3.UnitY };
            }
            // Cloth that is full of holes shows itself in the pass after the world, and only blended cloth may.
            var mesh = Bodies.Shown(ash) != RenderPass.Transparent ? _mesh : _ashen ??= new(_vertices, _mesh.Indices) { Material = _mesh.Material, Shading = _mesh.Shading, Maps = _mesh.Maps! with { Alpha = AlphaMode.Blend }, Uv1 = _mesh.Uv1 };
            mesh.MarkVerticesChanged(); return new(mesh, ash <= 0 ? Placed : [new(Matrix4x4.Identity, new(1, 1, 1, 1 - ash))]);
        }
    }

    public void Reset() => _hung = false;

    /// <summary>From 0, hanging, to 1, wide open.</summary>
    private float Open(Fighter wearer)
    {
        if (_cut.Wings.Length > 0 && wearer.Acting is { Wings: > 0 } acting) return acting.Wings * acting.Weight;
        if (wearer.Doing != Doing.Moving || wearer.Motion is not { } move) return 0;
        foreach (var (name, from, wide, until) in _cut.Wings) if (move.Name == name)
            return Turn.Smooth(from, wide, wearer.At) * Turn.Smooth(until, until - _cut.Stuff.FadeTicks, wearer.At);
        return 0;
    }

    /// <summary>One tick. Far away the cloth only follows his back, which costs next to nothing.</summary>
    public void Tick(Fighter wearer, WindField wind, bool near = true)
    {
        float scale = wearer.Kind.Scale; var chest = wearer.Joint(Rig.Chest); var bind = Rig.At(Rig.Chest);
        // The pins follow the chest. Farther down the cloth would hang straight behind him however he bends, and it may only stray so far from
        // there, so that it never flies over his head.
        var forward = Vector3.Transform(Vector3.UnitZ, chest.Rotation) + .35f * wearer.Heading; var upright = Turn.Yaw(Atan2(forward.X, forward.Z)); var points = _design.Points;
        // As the body topples the hem follows the spine towards the feet instead of folding straight down through the shoulders.
        float fallen = Turn.Smooth(.72f, .20f, Vector3.Transform(Vector3.UnitY, chest.Rotation).Y);
        if (fallen > 0) upright = Quaternion.Slerp(upright, chest.Rotation, fallen);
        var hips = wearer.Joint(Rig.Hips).Position; var back = -Vector3.Transform(Vector3.UnitZ, upright);
        // Without the solver, and when the wings close in a dive, the cloth must come down behind the hips even if the shoulders are well ahead.
        float lean = Vector3.Dot(hips - chest.Position, back);
        float train = Max(1.7f * _cut.Train, .20f) * scale + Max(0, lean);
        for (int i = 0; i < points.Length; i++)
        {
            var from = (points[i] - bind) * scale; float k = Math.Clamp((_cut.Top - points[i].Y) / _cut.Fall * 3 - .2f, 0, 1);
            _targets[i] = chest.Position + Vector3.Transform(from, k == 0 ? chest.Rotation : Quaternion.Slerp(chest.Rotation, upright, k));
            if (_cut.Train > 0 || !near) _targets[i] += back * (train * k);
        }
        // Wide open he holds it himself: every thread runs straight away from its shoulder, and between them the cloth bellies out. The folds take
        // over again when he lets go.
        float open = Open(wearer); _cloth.Simulate = near && open <= 0;
        if (open > 0)
        {
            var side = Vector3.Transform(Vector3.UnitX, upright); var top = chest.Position + Vector3.Transform((new Vector3(0, _cut.Top, 0) - bind) * scale, upright);
            float spread = Turn.Smooth(0, .30f, open);
            for (int i = 0; i < points.Length; i++)
            {
                float down = _cut.Top - points[i].Y, u = _across[i], v = down / _cut.Fall; if (v < .075f) continue;
                float turn = u * float.Lerp(.45f, 1.42f, open), far = down * (.96f + .12f * u * u), belly = (1 - 1.35f * u * u) * .24f * down + (.055f * Cos(u * PI * _cut.Points) + .022f * Sin(wearer.At * .55f + u * 7)) * v;
                // The wings pass behind his elbows and the long feathers on his arms.
                float depth = .205f + .14f * Turn.Smooth(.06f, .18f, v);
                var wing = top + (side * (_cut.Pins * u + far * Sin(turn)) - Vector3.UnitY * (far * Cos(turn) - .10f * v * Abs(u)) + back * (depth + belly)) * scale;
                _targets[i] = Vector3.Lerp(_targets[i], wing, spread);
            }
        }
        // The body's weight presses the wool flat. At a distance there is no contact solver to stop it going below the floor.
        var floor = wearer.Feet - Vector3.UnitY * (.75f * _cut.Stuff.Room * Turn.Smooth(-.3f, -.85f, back.Y));
        _scale = scale;
        _before = _seat; _seat = new(hips, floor.Y + _cut.Stuff.Room);
        if (!_hung) _before = _seat;
        for (int i = 0; i < points.Length; i++) _targets[i].Y = Max(floor.Y + _cut.Stuff.Room, _targets[i].Y);
        if (!_hung) { _cloth.Reset(_targets); _hung = true; }
        Vector3 At(int bone, float x, float y, float z) { var j = wearer.Joint(bone); return j.Position + Vector3.Transform(new Vector3(x, y, z) * scale, j.Rotation); }
        ClothCollider Bar(Vector3 a, Vector3 b, float ra, float rb) => ClothCollider.Capsule(a, b, ra * scale * _cut.Girth, rb * scale * _cut.Girth);
        int n = 0;
        // A sudden stop used to send the hem between the arms and through the breastplate. Keep it on the back side of the spine.
        var rear = back + Vector3.UnitY * ((1 - fallen) * Math.Clamp(lean / (.34f * scale), -.25f, .5f));
        // Face down, leave room for the loose sides to reach the ground.
        _body[n++] = ClothCollider.Plane(hips + back * ((.06f - .30f * Max(0, back.Y)) * scale), rear);
        foreach (int side in (int[])[1, -1])
        {
            bool left = side > 0; int arm = left ? Rig.ArmL : Rig.ArmR, shin = left ? Rig.ShinL : Rig.ShinR, foot = left ? Rig.FootL : Rig.FootR, fore = left ? Rig.ForeL : Rig.ForeR, cop = left ? Rig.CopL : Rig.CopR, hand = left ? Rig.HandL : Rig.HandR;
            // The trunk is broad and flat, so two bars stand beside each other.
            _body[n++] = Bar(At(Rig.Chest, side * .075f, .13f, -.006f), At(Rig.Hips, side * .085f, -.02f, -.018f), .136f, .158f);
            _body[n++] = Bar(At(cop, side * -.02f, .0f, 0), At(arm, 0, -.13f, 0), .115f, .082f);
            _body[n++] = Bar(At(arm, 0, -.13f, 0), At(fore, 0, 0, 0), .079f, _cut.Train > 0 ? .18f : .10f);
            // A fist that he keeps behind his back is thicker, because the cloth must never slip past it in a lunge.
            float behind = Turn.Smooth(.06f, .15f, -Vector3.Transform(wearer.Joint(hand).Position - chest.Position, Quaternion.Inverse(chest.Rotation)).Z / scale);
            _body[n++] = Bar(At(fore, 0, 0, 0), At(hand, 0, -.075f, 0), .09f + .03f * behind, .08f + .075f * behind);
            _body[n++] = Bar(At(Rig.Hips, side * .115f, -.05f, -.01f), At(shin, side * .012f, 0, 0), .145f, .10f);
            if (_cut.Train > 0)
            {
                // The outer feathers swing with the tassets as he sidesteps.
                int skirt = left ? Rig.TassetL : Rig.TassetR;
                _body[n++] = Bar(At(Rig.Hips, side * .154f, -.07f, -.055f), At(Rig.Hips, side * .228f, -.41f, -.145f), .132f, .185f);
                _body[n++] = Bar(At(skirt, side * .18f, -.24f, -.040f), At(skirt, side * .25f, -.67f, -.095f), .16f, .18f);
            }
            _body[n++] = Bar(At(shin, 0, 0, 0), At(foot, 0, .02f, -.016f - .35f * _cut.Train), .097f, .075f);
            _body[n++] = Bar(At(foot, 0, -.03f, -.05f), At(foot, 0, -.05f, .14f), .066f, .055f);
        }
        // The plates over the seat stand out behind, and so do the edges of the back plate.
        _body[n++] = Bar(At(Rig.Hips, .10f, .0f, -.075f), At(Rig.Hips, -.10f, .0f, -.075f), .135f, .135f); _body[n++] = Bar(At(Rig.Chest, .09f, .05f, -.050f), At(Rig.Chest, -.09f, .05f, -.050f), .118f, .118f);
        _body[n++] = Bar(At(Rig.Chest, 0, 0, -.05f), At(Rig.Chest, 0, -.185f, -.048f), .118f, .111f);
        _body[n++] = Bar(At(Rig.Hips, 0, -.04f, -.08f), At(Rig.Hips, 0, -.36f - 1.6f * _cut.Train, -.05f - 1.3f * _cut.Train), .12f, .06f + .8f * _cut.Train);
        // Nearly a metre of Matei's halberd projects behind the grip.
        if (wearer.Kind.WeaponEnds.Butt < -.5f) _body[n++] = Bar(At(Rig.Sword, 0, 0, wearer.Kind.WeaponEnds.Butt), At(Rig.Sword, 0, 0, .06f), .04f, .04f);
        _body[n++] = ClothCollider.Plane(floor, Vector3.UnitY);
        _cloth.Step(_targets, wind, _body.AsSpan(0, n));
    }

    /// <summary>Between the tick before and this one. Close to the eye the folds are drawn finer than they are simulated.</summary>
    public void Draw(Scene scene, float blend, bool close = true, float ash = 0)
    {
        if (!_hung) return; for (int i = 0; i < _now.Length; i++) _now[i] = _cloth.At(i, blend);
        scene.Batches.Add((close ? _close : _plain).Draw(_now, ash, Vector4.Lerp(_before, _seat, blend), _scale) with { Passes = ash <= 0 ? RenderPass.Both : Bodies.Shown(ash) });
    }
}
