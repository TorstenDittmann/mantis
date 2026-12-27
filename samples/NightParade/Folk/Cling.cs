using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;
using Bone = Mantis.Rendering.Bone;

/// <summary>Somebody who has climbed a tree in fear: arms and legs round the trunk, the cheek on the bark, his cloth pulled up and torn, and one sandal gone.</summary>
internal sealed partial class Likeness
{
    /// <summary>How thick the trunk is that somebody clings to, or 0.</summary>
    public float Clings { get; set; }
    /// <summary>Whether the cloth is torn and pulled up, as after a climb.</summary>
    public bool Ragged_ { get; set; }
    /// <summary>How far somebody has let go of the trunk, from 0 to 1.</summary>
    public float Lets { get; set; }
    /// <summary>How far down a foot and a hand look for a hold, from 0 to 1.</summary>
    public float Feels { get; set; }
    private float _shiver, _cheek = 1;

    /// <summary>The cheek lies on the bark, and the eyes go as far to whoever stands below as they can.</summary>
    public void Press(Vector3 seen, float cheek, float time)
    {
        (_shiver, _cheek) = (time, cheek); var to = seen - new Vector3(0, 1.36f, .05f); var over = new Vector3(cheek * 1.22f, -.30f, -cheek * .10f); over += new Vector3(.010f * Sin(time * 27), .008f * Sin(time * 33 + 1), 0); var was = Turn; Turn = Vector3.Lerp(over, was, Lets);
        float left = Atan2(to.X, to.Z), up = Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)); Gaze = Vector2.Lerp(new(Math.Clamp(left - over.X, -.45f, .45f), Math.Clamp(up - over.Y, -.40f, .30f)), Gaze, Lets);
    }

    private void Cling(SkinnedModel model, Bone[] bones, float tall)
    {
        int B(string name) => model.FindBone(name); float r = Clings / tall, deep = People.Off(Clings) / tall; Vector3 rest(string name) => Worlds([.. model.Bones])[B(name)].Translation; float shiver(float phase) => .0028f * Sin(_shiver * 29 + phase) + .0016f * Sin(_shiver * 43 + phase * 2);
        Bone[] free = [.. bones]; void Set(string name, Quaternion by) { int b = B(name); bones[b] = bones[b] with { Rotation = by }; }
        // The back is bent round the trunk, and the hips hang back a little from the weight.
        int hips = B("hips"); bones[hips] = bones[hips] with { Translation = bones[hips].Translation + new Vector3(shiver(0), shiver(2), -.015f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .03f) }; Set("spine", Quaternion.CreateFromAxisAngle(Vector3.UnitX, .05f)); Set("chest", Quaternion.CreateFromAxisAngle(Vector3.UnitX, .04f + shiver(1)));
        Vector3 Bark(float a, float y, float off) => new(Sin(a) * (r + off), y, deep - Cos(a) * (r + off));
        foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
        {
            float high = s == _cheek ? 1.03f : 1.36f - .16f * Feels, low = s == _cheek ? .44f - .22f * Feels : .28f; // the arm below the face hides nothing of it
            Reach("arm" + side, "elbow" + side, "hand" + side, high, .006f, .975f, new Vector3(s * 1, -.55f, -.35f), a =>
            {
                Vector3 inward = new(-s * Sin(a), 0, Cos(a)), round = new Vector3(s * Cos(a), .22f, Sin(a)) + inward * .42f; var c = rest("hand" + side) - rest("elbow" + side); return Turned(Vector3.Normalize(round), inward) * Quaternion.Inverse(Turned(Vector3.Normalize(c with { Y = 0 }), Vector3.UnitY));
            }, s);
            Reach("thigh" + side, "knee" + side, "foot" + side, low, .055f, .93f, new Vector3(s * 1, .75f, -.35f), a =>
            {
                // The inner edge of the sole is on the bark, and the toes go round with it.
                Vector3 round = new(s * Cos(a), -.25f, Sin(a)), inward = new(-s * Sin(a), -.75f, Cos(a)); return Turned(Vector3.Normalize(round), inward) * Quaternion.Inverse(Turned(Vector3.UnitZ, -Vector3.UnitY)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Sandals.Flat);
            }, s);
        }
        if (Lets > 0) for (int i = 0; i < bones.Length; i++) bones[i] = bones[i] with { Translation = Vector3.Lerp(bones[i].Translation, free[i].Translation, Lets), Rotation = Quaternion.Slerp(bones[i].Rotation, free[i].Rotation, Lets) };
        void Reach(string upper, string middle, string end, float y, float off, float most, Vector3 pole, Func<float, Quaternion> lies, float s)
        {
            int u = B(upper), m = B(middle), e = B(end); var now = Worlds(bones); var a = now[u].Translation; Vector3 first = bones[m].Translation, second = bones[e].Translation; float l1 = first.Length(), l2 = second.Length();
            // As far round as the limb is long.
            float angle = 1.9f; while (angle > .2f && Vector3.Distance(Bark(s * angle, y, off), a) > (l1 + l2) * most) angle -= .02f; var to = Bark(s * angle, y + shiver(y * 9), off); var way = to - a; float far = Math.Clamp(way.Length(), .05f, (l1 + l2) * .995f); way = Vector3.Normalize(way);
            float cos = Math.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way)); var bend = a + (way * cos + pole * Sqrt(1 - cos * cos)) * l1;
            var root = Quaternion.CreateFromRotationMatrix(now[bones[u].Parent]); var one = Between(first, bend - a); var two = Between(second, a + way * far - bend); bones[u] = bones[u] with { Rotation = Quaternion.Inverse(root) * one }; bones[m] = bones[m] with { Rotation = Quaternion.Inverse(one) * two }; bones[e] = bones[e] with { Rotation = Quaternion.Inverse(two) * lies(angle) };
        }
    }

    /// <summary>Bare legs under a cloth that goes with the thighs, bare feet, and a left sleeve that stayed on a branch.</summary>
    private static void Ragged(List<SkinPart> parts, SkinnedModel from, Model who)
    {
        var rest = Worlds([.. from.Bones]); int hips = from.FindBone("hips"); int[] thighs = [from.FindBone("thigh.L"), from.FindBone("thigh.R")]; Matrix4x4 Undo(int b) => Matrix4x4.Invert(rest[b], out var to) ? to : default;
        int i = parts.FindIndex(p => p.Name == "silk"); var silk = parts[i]; List<int> joints = [.. silk.Palette]; foreach (int b in (int[])[hips, .. thighs]) if (!joints.Contains(b)) joints.Add(b);
        var elbow = rest[from.FindBone("elbow.L")].Translation; var hand = rest[from.FindBone("hand.L")].Translation; var fore = Vector3.Normalize(hand - elbow); float l = Vector3.Distance(hand, elbow); int e = joints.IndexOf(from.FindBone("elbow.L"));
        var at = silk.Mesh.Vertices; var weights = silk.Influences.Select((w, k) =>
        {
            var p = at[k].Position; float down = Math.Clamp((.80f - p.Y) / .16f, 0, 1); if (down == 0 || Abs(p.X) > .20f) return w; float left = Math.Clamp(p.X / .15f + .5f, 0, 1); left = left * left * (3 - 2 * left); down = down * down * (3 - 2 * down) * .92f; return new SkinWeights(joints.IndexOf(hips), joints.IndexOf(thighs[0]), joints.IndexOf(thighs[1]), 0, new(1 - down, down * left, down * (1 - left), 0));
        }).ToArray();
        float Sleeve(int k) { var w = silk.Influences[k]; float on = (w.A == e ? w.Weights.X : 0) + (w.B == e ? w.Weights.Y : 0) + (w.C == e ? w.Weights.Z : 0) + (w.D == e ? w.Weights.W : 0); if (on < .5f) return 0; var d = at[k].Position - elbow; float t = Vector3.Dot(d, fore) / l; d -= fore * Vector3.Dot(d, fore); float round = Atan2(d.Y, d.X); return t + .16f * Abs(IEEERemainder(round * 1.6f, 1)) + .07f * Sin(round * 5); }
        uint[] kept = [.. silk.Mesh.Indices.ToArray().Chunk(3).Where(t => t.Average(k => Sleeve((int)k)) < .42f).SelectMany(t => t)];
        parts[i] = new("silk", new Mesh(silk.Mesh.Vertices, kept) { Shading = silk.Mesh.Shading }, [.. joints], [.. joints.Select(Undo)], weights, []);
        Legs(parts, from, who, rest);
    }

    /// <summary>Bare feet and bare legs, from the thigh down. Those of the ferryman are brown to below the knee from fifty years of standing in peat water.</summary>
    private static void Legs(List<SkinPart> parts, SkinnedModel from, Model who, Matrix4x4[] rest)
    {
        int[] thighs = [from.FindBone("thigh.L"), from.FindBone("thigh.R")], knees = [from.FindBone("knee.L"), from.FindBone("knee.R")]; Matrix4x4 Undo(int b) => Matrix4x4.Invert(rest[b], out var to) ? to : default;
        for (int k = 0; k < parts.Count; k++) if (parts[k].Name is "sock" or "tabi") { var p = parts[k]; parts[k] = new(p.Name, new Mesh([.. p.Mesh.Vertices.Select(v => v with { Color = new(.75f, .06f, 0, who.Name == "ferryman" ? 0 : 1), UV = new(v.Position.X, v.Position.Y + v.Position.Z) })], Only(p.Mesh, v => v.Position.Y < .092f)) { Shading = who.Flesh }, [.. p.Palette], [.. p.Palette.Select(Undo)], [.. p.Influences], []); }
        const int Round = 20, Down = 22; var skin = new List<Vertex>(); var ix = new List<uint>(); var hold = new List<SkinWeights>(); for (int side = 0; side < 2; side++)
        {
            var knee = rest[knees[side]].Translation; uint start = (uint)skin.Count; for (int j = 0; j <= Down; j++) for (int n = 0; n <= Round; n++)
            {
                // Thigh, knee, calf and shin, from the ankle up.
                float y = .070f + (.62f - .070f) * j / Down, a = Tau * n / Round, calf = Exp(-Pow((y - .295f) / .085f, 2)), over = Math.Clamp((y - .40f) / .2f, 0, 1), w = .040f + .006f * calf + .012f * Math.Clamp((y - .15f) / .25f, 0, 1) + .026f * over, z = -.004f - .014f * calf * (Cos(a) < 0 ? 1 : .2f); if (Cos(a) > 0) w += .006f * Exp(-Pow((y - .425f) / .035f, 2));
                w *= .62f + .38f * Math.Clamp((y - .07f) / .05f, 0, 1); var normal = Vector3.Normalize(new(Sin(a), 0, Cos(a) - .15f * calf)); skin.Add(new(new(knee.X + Sin(a) * w, y, knee.Z + z + Cos(a) * w * 1.04f), normal, new(.85f, .03f + .05f * Exp(-Pow((y - .425f) / .03f, 2)), 0, who.Name == "ferryman" ? 1 - Math.Clamp((.325f + .012f * Sin(a * 3 + side) - y) / .05f, 0, 1) : 1), new(a * w + side, y))); float t = Math.Clamp((y - knee.Y) / .09f + .5f, 0, 1); hold.Add(new(side * 2, side * 2 + 1, 0, 0, new(1 - t, t, 0, 0)));
                if (j < Down && n < Round) { uint q = start + (uint)(j * (Round + 1) + n), up = q + Round + 1; ix.AddRange([q, q + 1, up + 1, q, up + 1, up]); }
            }
        }
        int[] four = [knees[0], thighs[0], knees[1], thighs[1]]; parts.Add(new("legs", new Mesh([.. skin], [.. ix]) { Shading = who.Flesh }, four, [.. four.Select(Undo)], [.. hold], []));
    }
}
