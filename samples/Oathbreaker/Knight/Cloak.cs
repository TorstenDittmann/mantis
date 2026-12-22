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
/// <param name="Cloth">rgb of the wool, roughness.</param>
/// <param name="Border">rgb of the thread along the edge and how much of it is left.</param>
internal sealed record Drape(float Top, float Fall, float Pins, float Hem, float Torn, int Seed, Vector4 Cloth, Vector4 Border)
{
    public static readonly Drape Knight = new(1.500f, 1.10f, .185f, .60f, .75f, 11, new(.070f, .0062f, .0066f, .94f), new(.30f, .19f, .07f, .55f));
}

/// <summary>A cloak on a fighter's shoulders. It is simulated with the game, so a replay folds it the same way, and nothing in the rules reads it.</summary>
internal sealed class Cloak
{
    private readonly ClothMesh _mesh; private readonly Cloth _cloth; private readonly Vector3[] _targets; private readonly Drape _cut; private bool _hung;
    private readonly ClothCollider[] _body = new ClothCollider[17];

    public Cloak(Drape cut)
    {
        _cut = cut; const int Columns = 36, Rows = 28; var random = new Random(cut.Seed);
        var vertices = new List<Vertex>(); var indices = new List<uint>(); var ragged = new float[Columns + 1]; float walk = 0;
        for (int i = 0; i <= Columns; i++) { walk = walk * .55f + (random.NextSingle() - .5f) * 2; ragged[i] = Math.Clamp(cut.Torn * (.075f + .075f * walk), 0, .24f); }
        // Three long tears run up from the hem between the folds.
        var tears = Enumerable.Range(0, 4).ToDictionary(k => 5 + k * 8 + random.Next(5), _ => .62f + .25f * random.NextSingle());
        Vector3 At(float u, float v)
        {
            // Pinned along the back of the collar. Pleats give it more cloth than width.
            float across = 2 * u - 1, half = float.Lerp(cut.Pins, cut.Hem, Pow(v, .8f)), bend = across * 1.15f, depth = .148f + .06f * v;
            float pleat = Cos(across * PI * 5.5f) * (.012f + .040f * v); return new(half * Sin(bend) / Sin(1.15f), cut.Top - cut.Fall * v - .030f * across * across * (1 - v), .012f - (depth + pleat) * (.62f + .38f * Cos(bend)) - .02f * v);
        }
        var place = new Dictionary<(int, int, int), uint>();
        uint Point(int i, int j, int side)
        {
            // Beside a tear every point exists twice, a hair apart.
            bool split = tears.TryGetValue(i, out float high) && j > high * Rows && cut.Torn > 0; int key = split ? side : 0; if (place.TryGetValue((i, j, key), out uint found)) return found;
            float u = (float)i / Columns, v = (float)j / Rows; var p = At(u, v) + new Vector3(split ? side * .0015f * (j - high * Rows) : 0, 0, 0); if (j == Rows) p.Y += ragged[i] * cut.Fall;
            var n = Vector3.Normalize(Vector3.Cross(At(u, v + .01f) - At(u, v - .01f), At(u + .01f, v) - At(u - .01f, v))); if (n.Z > 0) n = -n;
            vertices.Add(new(p, n, new((u * 2 - 1) * float.Lerp(cut.Pins, cut.Hem, v) * 1.2f, v * cut.Fall, Min(u, 1 - u) * 2 * cut.Hem, (1 - v) * cut.Fall - (j == Rows ? 0 : 0)), new(u, v))); return place[(i, j, key)] = (uint)vertices.Count - 1;
        }
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
        {
            uint a = Point(i, j, 1), b = Point(i + 1, j, -1), c = Point(i, j + 1, 1), d = Point(i + 1, j + 1, -1); indices.AddRange((i + j) % 2 == 0 ? [a, c, b, b, c, d] : [a, c, d, a, d, b]);
        }
        var look = Assets.Load(typeof(ProjectGame).Assembly).Surface("wool").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("dye", cut.Cloth).With("thread", cut.Border).With("rags", new Vector4(cut.Torn, cut.Seed, cut.Fall, 0));
        // Wind the triangles so that their front looks away from the back they hang on.
        var first = Vector3.Cross(vertices[(int)indices[1]].Position - vertices[(int)indices[0]].Position, vertices[(int)indices[2]].Position - vertices[(int)indices[0]].Position);
        if (Vector3.Dot(first, vertices[(int)indices[0]].Normal) < 0) for (int t = 0; t < indices.Count; t += 3) (indices[t + 1], indices[t + 2]) = (indices[t + 2], indices[t + 1]);
        _mesh = new(new Mesh([.. vertices], [.. indices]) { Shading = look }, thickness: .006f);
        float Slack(Vector3 p) { float down = (cut.Top - p.Y) / cut.Fall; return down < .035f ? 0 : down < .075f ? .008f : .86f * (cut.Top - p.Y); }
        _cloth = new(_mesh.Design, Slack, new() { Weight = 1.1f, Stiffness = .16f, Drag = .30f, Damping = .92f, Gravity = 15, Friction = .25f, Room = .022f, Steps = 8 }); _targets = new Vector3[_mesh.Design.Points.Length];
    }

    public void Reset() => _hung = false;

    public void Tick(Fighter wearer, WindField wind)
    {
        float scale = wearer.Kind.Scale; var chest = wearer.Joint(Rig.Chest); var bind = Rig.At(Rig.Chest);
        // The pins follow the chest. Farther down the cloth would hang straight behind him however he bends, and it may only stray so far from
        // there, so that it never flies over his head.
        var forward = Vector3.Transform(Vector3.UnitZ, chest.Rotation) + .35f * wearer.Heading; var upright = Turn.Yaw(Atan2(forward.X, forward.Z)); var points = _mesh.Design.Points;
        for (int i = 0; i < points.Length; i++)
        {
            var from = (points[i] - bind) * scale; float k = Math.Clamp((_cut.Top - points[i].Y) / _cut.Fall * 3 - .2f, 0, 1);
            _targets[i] = chest.Position + Vector3.Transform(from, k == 0 ? chest.Rotation : Quaternion.Slerp(chest.Rotation, upright, k));
        }
        if (!_hung) { _cloth.Reset(_targets); _hung = true; }
        Vector3 At(int bone, float x, float y, float z) { var j = wearer.Joint(bone); return j.Position + Vector3.Transform(new Vector3(x, y, z) * scale, j.Rotation); }
        ClothCollider Bar(Vector3 a, Vector3 b, float ra, float rb) => ClothCollider.Capsule(a, b, ra * scale, rb * scale);
        int n = 0;
        foreach (int side in (int[])[1, -1])
        {
            bool left = side > 0; int arm = left ? Rig.ArmL : Rig.ArmR, thigh = left ? Rig.ThighL : Rig.ThighR, shin = left ? Rig.ShinL : Rig.ShinR, foot = left ? Rig.FootL : Rig.FootR, fore = left ? Rig.ForeL : Rig.ForeR, cop = left ? Rig.CopL : Rig.CopR, hand = left ? Rig.HandL : Rig.HandR;
            // The trunk is broad and flat, so two bars stand beside each other.
            _body[n++] = Bar(At(Rig.Chest, side * .075f, .13f, -.006f), At(Rig.Hips, side * .085f, -.02f, -.018f), .128f, .150f);
            _body[n++] = Bar(At(cop, side * -.02f, .0f, 0), At(arm, 0, -.13f, 0), .115f, .082f);
            _body[n++] = Bar(At(arm, 0, -.13f, 0), At(fore, 0, 0, 0), .075f, .072f);
            _body[n++] = Bar(At(fore, 0, 0, 0), At(hand, 0, 0, 0), .072f, .055f);
            _body[n++] = Bar(At(Rig.Hips, side * .10f, -.05f, -.01f), At(shin, 0, 0, 0), .135f, .082f);
            _body[n++] = Bar(At(shin, 0, 0, 0), At(foot, 0, .02f, 0), .085f, .062f);
            _body[n++] = Bar(At(foot, 0, -.03f, -.03f), At(foot, 0, -.05f, .14f), .055f, .05f);
        }
        // The plates over the seat stand out behind, and so do the edges of the back plate.
        _body[n++] = Bar(At(Rig.Hips, .10f, .0f, -.075f), At(Rig.Hips, -.10f, .0f, -.075f), .135f, .135f); _body[n++] = Bar(At(Rig.Chest, .09f, .05f, -.050f), At(Rig.Chest, -.09f, .05f, -.050f), .118f, .118f);
        _body[n++] = ClothCollider.Plane(wearer.Feet, Vector3.UnitY);
        _cloth.Step(_targets, wind, _body);
    }

    public void Draw(Scene scene, float blend) { if (_hung) scene.Batches.Add(_mesh.Draw(_cloth, blend)); }
}
