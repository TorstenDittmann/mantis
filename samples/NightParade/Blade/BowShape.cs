using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>
/// The bow in both hands, and the arrows wherever they are. The wood really bends: its string keeps its length, so for every hand's width that it is pulled
/// both ends come so much nearer, and that is searched once and kept.
/// </summary>
internal static class BowShape
{
    // Held at a third of its height, as in every old picture.
    private const float Top = .96f, Foot = .62f, Shaft = .80f, Brace = .15f, Longest = .53f, Beside = .0185f, Above = .046f; private const int Steps = 40;
    private static readonly PbrMaterial Lacquer = new(new(.020f, .0125f, .010f, 1), 0, .22f), Rattan = new(new(.30f, .185f, .075f, 1), 0, .52f), Red = new(new(.24f, .022f, .010f, 1), 0, .34f), Hide = new(new(.085f, .042f, .022f, 1), 0, .68f);
    private static readonly Mesh Hemp = Solid.Cylinder(1, 1, 8).With(new PbrMaterial(new(.42f, .33f, .20f, 1), 0, .7f));

    /// <summary>Where the wood runs at a height, how far it leans there, and where the string is held.</summary>
    private sealed class Bent { public Vector2[] Up = [], Down = []; public float Nock; public (string Name, Mesh Mesh)[] Parts = []; }
    private static readonly Bent?[] Known = new Bent?[Steps + 1]; private static float _string;

    // One limb from the hand to its end: (height, toward the archer). It leaves the hand forward, bows back, and its end turns away again.
    private static Vector2[] Run(float length, float bend)
    {
        const int Pieces = 48; var all = new Vector2[Pieces + 1]; float y = 0, z = 0;
        for (int i = 0; i < Pieces; i++)
        {
            float s = (i + .5f) / Pieces, lean = -.10f + .52f * s * s * (3 - 2 * s) - .40f * MathF.Pow(s, 7) + bend * (1.15f * s - .28f * s * s * s); (float sin, float cos) = MathF.SinCos(lean);
            all[i] = new(y, z); y += cos * length / Pieces; z += sin * length / Pieces;
        }
        all[Pieces] = new(y, z); return all;
    }
    private static Mesh Of(Mesh mesh, PbrMaterial material) => new(mesh.Vertices, mesh.Indices) { Material = material };
    /// <summary>The bow as it hangs, and the arrow.</summary>
    public static void Make() { At(0); _ = Arrow; }
    private static Bent At(float pull)
    {
        int step = Math.Clamp((int)MathF.Round(pull * Steps), 0, Steps); if (Known[step] is { } made) return made;
        float Needs(float bend, float nock) { var u = Run(Top, bend)[^1]; var d = Run(Foot, bend)[^1]; d.X = -d.X; var n = new Vector2(Above, nock); return Vector2.Distance(u, n) + Vector2.Distance(n, d); }
        if (_string == 0) { var u = Run(Top, 0)[^1]; var d = Run(Foot, 0)[^1]; _string = Vector2.Distance(u, new(-d.X, d.Y)); }
        float rest = Nocked(0), at = rest + (Longest - rest) * step / Steps, low = 0, high = 1.6f;
        if (step > 0) for (int i = 0; i < 24; i++) { float mid = (low + high) / 2; if (Needs(mid, at) > _string) low = mid; else high = mid; }
        float found = step == 0 ? 0 : low; var b = new Bent { Up = Run(Top, found), Down = Run(Foot, found), Nock = at };
        b.Parts = [("lacquer", Of(Wood(b, false), Lacquer)), ("rattan", Of(Wood(b, true), Rattan)), ("red", Of(Ring(b, [(.082f, .010f), (-.058f, .010f), (.40f, .006f), (-.33f, .006f)], .0016f), Red)), ("hide", Of(Ring(b, [(.012f, .058f)], .0022f), Hide))]; return Known[step] = b;
    }
    // Where the string crosses the arrow when nobody pulls.
    private static float Nocked(float bend) { var u = Run(Top, bend)[^1]; var d = Run(Foot, bend)[^1]; float t = (Above + d.X) / (u.X + d.X); return d.Y + (u.Y - d.Y) * t; }

    private static (Vector2 At, Vector2 Way) On(Bent b, float y)
    {
        var limb = y >= 0 ? b.Up : b.Down; float s = MathF.Min(1, MathF.Abs(y) / (y >= 0 ? Top : Foot)) * (limb.Length - 1); int i = Math.Min((int)s, limb.Length - 2); var p = Vector2.Lerp(limb[i], limb[i + 1], s - i); var w = Vector2.Normalize(limb[i + 1] - limb[i]);
        return y >= 0 ? (p, w) : (new(-p.X, p.Y), new(w.X, -w.Y));
    }
    /// <summary>Half the width and half the depth of the wood at a height. Bamboo on both faces, so it is nearly square: thin in the hand, full in the middle of each limb, and thin at the ends.</summary>
    private static Vector2 Thick(float y) { float s = MathF.Abs(y) / (y >= 0 ? Top : Foot); float full = MathF.Sin(MathF.PI * MathF.Pow(MathF.Min(1, s), .7f)); return new(.0138f + .0070f * full - .0034f * s * s, .0118f + .0060f * full - .0030f * s); }

    // A tube with rounded corners between two heights, thicker than the wood by a little.
    private static void Tube(List<Vertex> v, List<uint> n, Bent b, float from, float to, float over, int along)
    {
        const int Round = 16; uint first = (uint)v.Count;
        for (int i = -1; i <= along + 1; i++)
        {
            // The ends of a binding close down to the wood.
            float y = from + (to - from) * Math.Clamp(i, 0, along) / along; var (p, w) = On(b, y); var half = Thick(y) + new Vector2(i < 0 || i > along ? -.0005f : over); var up = new Vector3(0, w.X, w.Y); var back = new Vector3(0, -w.Y, w.X);
            for (int k = 0; k <= Round; k++)
            {
                var (sin, cos) = MathF.SinCos(k * MathF.Tau / Round); float sx = MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), .62f), sz = MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), .62f);
                var normal = Vector3.Normalize(new Vector3(cos / half.X, 0, 0) + back * (sin / half.Y) + up * (i < 0 ? -60 : i > along ? 60 : 0)); v.Add(new(new Vector3(sx * half.X, p.X, p.Y) + back * (sz * half.Y), normal, Vector4.One, new(k / (float)Round, y)));
            }
        }
        for (uint i = 0; i < along + 2; i++) for (uint k = 0; k < Round; k++) { uint a = first + i * (Round + 1) + k, c = a + Round + 1; n.AddRange([a, a + 1, c, a + 1, c + 1, c]); }
    }
    private static Mesh Wood(Bent b, bool bound)
    {
        var v = new List<Vertex>(); var n = new List<uint>();
        if (!bound) Tube(v, n, b, -Foot, Top, 0, 96);
        else
        {
            // Rattan, close together near the hand and further apart toward the ends, each a few turns wide.
            for (int k = 0; k < 13; k++) { float y = .108f + .050f * k + .0016f * k * k; if (y < Top - .05f) for (int t = 0; t < 4; t++) Tube(v, n, b, y + t * .0031f, y + t * .0031f + .0028f, .0013f, 2); }
            for (int k = 0; k < 9; k++) { float y = -.086f - .050f * k - .0018f * k * k; if (y > -Foot + .05f) for (int t = 0; t < 4; t++) Tube(v, n, b, y - t * .0031f - .0028f, y - t * .0031f, .0013f, 2); }
            Tube(v, n, b, Top - .050f, Top - .030f, .0016f, 4); Tube(v, n, b, -Foot + .030f, -Foot + .050f, .0016f, 4);
        }
        return new([.. v], [.. n]);
    }
    private static Mesh Ring(Bent b, (float Y, float Half)[] at, float over) { var v = new List<Vertex>(); var n = new List<uint>(); foreach (var (y, half) in at) Tube(v, n, b, y - half, y + half, over, 8); return new([.. v], [.. n]); }

    // ---- The arrow: its point at the origin, its shaft along -Y.
    private static readonly (string Name, Mesh Mesh)[] Arrow = Fletched();
    private static (string, Mesh)[] Fletched()
    {
        // Bamboo has three knots, and is a little thicker in its middle.
        var cane = new List<Vector2>(); for (int i = 0; i <= 60; i++) { float t = i / 60f, knot = 0; foreach (float k in (float[])[.22f, .50f, .78f]) knot += MathF.Exp(-MathF.Pow((t - k) * 90, 2)); cane.Add(new(.0050f + .0012f * MathF.Sin(t * MathF.PI) + .0005f * knot, -Shaft + t * (Shaft - .055f))); }
        cane.Insert(0, new(0, -Shaft)); cane.Add(new(0, -.055f));
        var head = Solid.Turned([new(0, -.062f), new(.0046f, -.061f), new(.0044f, -.048f), new(.0030f, -.044f), new(.0052f, -.030f), new(.0040f, -.014f), new(0, 0)], 6);
        var silk = Solid.Turned([new(0, -.092f), new(.0047f, -.0915f), new(.0050f, -.076f), new(.0048f, -.062f), new(0, -.0615f)], 12); var tail = Solid.Turned([new(0, -Shaft - .001f), new(.0044f, -Shaft), new(.0044f, -Shaft + .012f), new(0, -Shaft + .0125f)], 12);
        // Three vanes of a hawk's tail: barred, and the edge of each a little torn.
        var v = new List<Vertex>(); var n = new List<uint>(); const int Long = 44;
        for (int f = 0; f < 3; f++)
        {
            var (sin, cos) = MathF.SinCos(f * MathF.Tau / 3 + .5f); var way = new Vector3(cos, 0, sin); var side = new Vector3(-sin, 0, cos);
            for (int face = 0; face < 2; face++)
            {
                uint first = (uint)v.Count; var normal = face == 0 ? side : -side;
                for (int i = 0; i <= Long; i++)
                {
                    float t = i / (float)Long, wide = .0165f * MathF.Min(1, MathF.Min(t * 9, (1 - t) * 3.2f)) * (.94f + .06f * MathF.Sin(i * 12.9f)); if (i is 17 or 31) wide *= .62f; float bar = MathF.Sin(t * 21 + .5f * MathF.Sin(t * 40)); var tint = bar > .15f ? new Vector4(.018f, .011f, .007f, 1) : new Vector4(.115f, .088f, .056f, 1);
                    var foot = way * .0036f + new Vector3(0, -Shaft + .030f + t * .135f, 0) + normal * .00015f; v.Add(new(foot, normal, tint * .8f, new(0, t))); v.Add(new(foot + way * wide + new Vector3(0, -wide * .55f, 0), normal, tint, new(1, t)));
                }
                for (uint i = 0; i < Long; i++) { uint a = first + i * 2; if (face == 0) n.AddRange([a, a + 2, a + 1, a + 1, a + 2, a + 3]); else n.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2]); }
            }
        }
        return [("cane", Solid.Turned([.. cane], 12).With(new PbrMaterial(new(.24f, .135f, .048f, 1), 0, .62f))), ("head", head.With(new PbrMaterial(new(.24f, .23f, .22f, 1), 1, .34f))), ("silk", silk.With(new PbrMaterial(new(.22f, .020f, .010f, 1), 0, .5f))), ("tail", tail.With(new PbrMaterial(new(.05f, .035f, .025f, 1), 0, .4f))), ("vanes", new Mesh([.. v], [.. n]) { Material = new PbrMaterial(Vector4.One, 0, 1) })];
    }

    // Where it went in: wet flesh drawn up along the shaft, blood on the cane, and hair that the blow pressed against it.
    // It begins inside the body, so it closes with the skin wherever that lies.
    private static readonly Mesh Wound = Torn();
    private static Mesh Torn()
    {
        var v = new List<Vertex>(); var n = new List<uint>(); float Any(int i) { float x = MathF.Sin(i * 127.1f + 3.7f) * 43758.547f; return x - MathF.Floor(x); }
        const int Round = 14; (float Y, float R)[] rows = [(-.092f, .0115f), (-.112f, .0098f), (-.132f, .0078f), (-.158f, .0056f), (-.195f, .0046f), (-.225f, .0042f)];
        for (int r = 0; r < rows.Length; r++) for (int i = 0; i <= Round; i++)
            {
                var (sin, cos) = MathF.SinCos(i % Round * MathF.Tau / Round); float rough = 1 + (r < 4 ? .75f : .10f) * (Any(i % Round + r * 20) - .5f), run = r > 2 ? .022f * (Any(i % Round) - .5f) : 0;
                v.Add(new(new(cos * rows[r].R * rough, rows[r].Y + run, sin * rows[r].R * rough), Vector3.Normalize(new(cos, -.35f, sin)), Vector4.Lerp(new(.012f, .0015f, .0012f, 1), new(.060f, .004f, .0025f, 1), r / 5f), default));
            }
        for (uint r = 0; r < rows.Length - 1; r++) for (uint i = 0; i < Round; i++) { uint a = r * (Round + 1) + i, b = a + Round + 1; n.AddRange([a, b, a + 1, a + 1, b, b + 1, a, a + 1, b, a + 1, b + 1, b]); }
        for (int t = 0; t < 90; t++)
        {
            int lock_ = t / 5; float turn = lock_ * 2.399f + .34f * (Any(t + 420) - .5f), end = lock_ * 2.399f + .9f * (Any(lock_ + 500) - .5f), long_ = .050f + .080f * Any(lock_) + .008f * Any(t), wide = .0008f + .0008f * Any(t + 70), from = .021f + .013f * Any(lock_ + 140) + .004f * Any(t + 140); uint first = (uint)v.Count; var tone = Vector4.Lerp(new(.008f, .003f, .0025f, 1), new(.040f, .015f, .010f, 1), Any(t + 280));
            for (int i = 0; i <= 5; i++)
            {
                float u = i / 5f, y = -.085f - long_ * u, r = .0062f + (from - .0062f) * (1 - u) * (1 - u) + .003f * u * u * Any(lock_ + 350); var (sin, cos) = MathF.SinCos(float.Lerp(turn, end, u)); var out_ = new Vector3(cos, 0, sin); var side = new Vector3(-sin, 0, cos) * (wide * (1 - u * u)); var at = out_ * r + new Vector3(0, y, 0);
                v.Add(new(at - side, out_, tone with { W = 1 }, default)); v.Add(new(at + side, out_, tone with { W = 1 }, default));
            }
            for (uint i = 0; i < 5; i++) { uint a = first + i * 2; n.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2, a, a + 2, a + 1, a + 1, a + 2, a + 3]); }
        }
        return new([.. v], [.. n]) { Material = new PbrMaterial(Vector4.One, 0, .24f) };
    }

    // ---- In your hands. Everything in the space of the eyes, X to the right and -Z ahead.

    /// <summary>What the hands do with it: where the grip is, where the arrow is, and both hands.</summary>
    public static void Draw(Canvas canvas, Limbs limbs, Hunter h, in Matrix4x4 eyes, Vector3 sway, float wander)
    {
        var bow = h.Bow; float blend = canvas.Blend, drawn = float.Lerp(bow.DrawnBefore, bow.Drawn, blend), since = bow.Since + blend, change = bow.Change > 0 ? bow.Change + blend : Bow.Takes * 2; if (bow.Drawn == 0) drawn = bow.Since < 3 ? 0 : MathF.Max(0, bow.DrawnBefore * (1 - blend));
        float pull = Bow.Pull(drawn), rises = Ease(MathF.Min(1, drawn / 16)), kick = since < 40 ? MathF.Exp(-since / 7) : 0; if (bow.Drawn == 0 && since < 26) rises = MathF.Max(rises, 1 - Ease(MathF.Max(0, since - 6) / 20));
        // At rest it lies across the body, and it stands up as it is drawn. It comes from below.
        float away = 1 - Ease(MathF.Min(1, MathF.Max(0, change - Bow.Takes / 2f) / (Bow.Takes / 2f))); if (!bow.Out) away = Ease(MathF.Min(1, change / (Bow.Takes / 2f)));
        // When the arrow has left, the bow turns over in the open hand and swings out to the left, so that one sees what it has done.
        float opens = bow.Drawn > 0 || since >= 44 ? 0 : Ease(since / 7) * (1 - Ease((since - 24) / 20));
        float lean = float.Lerp(.95f, .30f, rises) + .10f * kick + .30f * opens; var point = Vector3.Lerp(new(-.17f, -.255f, -.62f), new(-.026f, -.104f, -.780f - .035f * kick), rises) + sway * (1 - .7f * rises) - new Vector3(.04f, .52f, -.06f) * away - new Vector3(.21f, .05f, .02f) * opens;
        var ahead = Vector3.Normalize(Vector3.Lerp(new(.42f, .16f, -1), new(.0009f, .0029f, -1), rises)); var up = new Vector3(-MathF.Sin(lean), MathF.Cos(lean), 0); up = Vector3.Normalize(up - ahead * Vector3.Dot(up, ahead)); var right = Vector3.Cross(ahead, up);
        // The arms begin to shake when they tire.
        float tired = Math.Clamp((drawn - Bow.Tires) / 120, 0, 1), time = canvas.Time; point += new Vector3(MathF.Sin(time * 71), MathF.Sin(time * 83), 0) * (.0005f * pull + .0028f * tired);
        var grip = point - right * Beside - up * Above; var frame = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -ahead.X, -ahead.Y, -ahead.Z, 0, grip.X, grip.Y, grip.Z, 1); var bent = At(pull);
        Vector3 In(float x, float y, float z) => grip + right * x + up * y - ahead * z;
        // Released, the string sings.
        float hum = since < 30 ? .012f * MathF.Exp(-since / 6) * MathF.Sin(since * 2.6f) : 0; var nock = In(Beside * MathF.Min(1, pull * 3), Above, bent.Nock + hum);
        var all = frame * eyes; foreach (var (name, mesh) in bent.Parts) Add(canvas.Scene, mesh, all, "bow-" + name);
        var (tip, _) = On(bent, Top - .012f); var (end, _) = On(bent, -Foot + .012f); Line(canvas.Scene, In(0, tip.X, tip.Y), nock, eyes); Line(canvas.Scene, nock, In(0, end.X, end.Y), eyes);

        // The left hand never leaves the grip. Its back looks outward, and the ball of the thumb pushes the wood.
        var mirror = new Vector3(-1, 1, 1); limbs.Hand = null; var (at, turn, curl) = Limbs.Around(In(0, -.006f, .002f) * mirror, up * mirror, (-right - ahead * .25f) * mirror, .0125f); limbs.Hand = (at, turn, curl, 1);

        // The right one: string, cheek, open behind the ear, down to the quiver, and back with the next one.
        float loose = bow.Drawn > 0 || since >= Bow.Nocks ? 0 : since; bool has = bow.Arrows > 0 && (bow.Drawn > 0 || since >= Bow.Nocks * .62f); var onto = nock; var facing = Limbs.Facing(ahead * .66f - right * .52f + up * .42f, right * .62f + up * .70f - ahead * .1f);
        var hip = new Vector3(.30f, -.62f, -.10f); var hook = Hook;
        if (loose > 0 || bow.Arrows == 0 && bow.Drawn == 0 && since < 9000)
        {
            var back = In(Beside, Above, Longest) - ahead * .06f + right * .24f - up * .12f; float t = since / Bow.Nocks;
            onto = t < .28f ? Vector3.Lerp(In(Beside, Above, Longest), back, 1 - MathF.Pow(1 - t / .28f, 3)) : t < .62f ? Vector3.Lerp(back, hip, Ease((t - .28f) / .34f)) : bow.Arrows > 0 ? Vector3.Lerp(hip, nock, Ease(MathF.Min(1, (t - .62f) / .38f))) : hip; if (t < .5f) hook = Open;
        }
        limbs.Right = (onto - Vector3.Transform(Pinch, facing), facing, hook, 1); limbs.Bare = true;
        if (has)
        {
            // Its tail is in the hand, and its shaft lies on the hand that holds the bow.
            var rest = In(Beside, Above, 0); float settles = loose > 0 ? Ease(MathF.Max(0, (since / Bow.Nocks - .80f) / .20f)) : 1; var way = Vector3.Normalize(Vector3.Lerp(new Vector3(-.35f, .75f, -.55f), Vector3.Normalize(rest - onto), settles)); var tipAt = onto + way * (Shaft - .004f);
            foreach (var (name, mesh) in Arrow) Add(canvas.Scene, mesh, Canvas.Upright(way) * Matrix4x4.CreateTranslation(tipAt) * eyes, "nocked-" + name);
        }
        limbs.Twist = -.35f * rises; limbs.Shoulders = new(0, -.225f, .10f); limbs.Wring = pull; limbs.Off = 0; limbs.Inside = limbs.Sticks = false;
        limbs.Draw(canvas.Scene, Strokes.Low, eyes); limbs.Right = null; limbs.Bare = false; limbs.Hand = null;
    }
    /// <summary>Where the string lies in the right hand, seen from its palm: in the bend of the thumb.</summary>
    private static readonly Vector3 Pinch = new(-.030f, -.004f, -.030f);
    // The thumb goes around the string, and two fingers hold the thumb.
    private static readonly float[] Hook = [.80f, .22f, .55f, .75f, 1.15f, 1.30f, .60f, 1.38f, 1.52f, .80f, 1.46f, 1.58f, .85f, 1.50f, 1.58f, .85f, .02f], Open = [.10f, -.05f, .10f, .10f, .12f, .20f, .10f, .20f, .28f, .15f, .30f, .36f, .20f, .40f, .45f, .25f, .8f];
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static void Add(Scene scene, Mesh mesh, in Matrix4x4 at, string id) => scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = id });
    private static void Line(Scene scene, Vector3 a, Vector3 b, in Matrix4x4 eyes) { var d = b - a; float l = d.Length(); scene.Batches.Add(new(Hemp, [new(Matrix4x4.CreateScale(.0021f, l, .0021f) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((a + b) / 2) * eyes, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = "string" }); }

    /// <summary>Those that fly, and those that stick somewhere.</summary>
    public static void Fly(Canvas canvas, ProjectGame game)
    {
        // In a coat of hair one sees only the feathers, so there an arrow is a little stouter and its feathers are pale.
        var all = new List<Instance>(); var bright = new List<Instance>(); var torn = new List<Instance>();
        foreach (var a in game.Hunter.Bow.Flown)
        {
            var at = canvas.Between(a.Before, a.At); if (!canvas.Sees(at, 1, 120)) continue; var way = Vector3.Normalize(Vector3.Lerp(a.WayBefore, a.Way, canvas.Blend)); float t = a.Sticks ? a.Since + canvas.Blend : 99;
            // It shivers when it has struck, and its point is a hand's width deep.
            if (t < 26) { var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY) + new Vector3(0, .001f, 0)); way = Vector3.Normalize(way + side * (.055f * MathF.Exp(-t / 6) * MathF.Sin(t * 2.1f))); }
            var stands = Canvas.Upright(way) * Matrix4x4.CreateTranslation(at + (a.Sticks && a.In == null ? way * .07f : default)); if (a.In != null) stands = Matrix4x4.CreateScale(1.7f, 1, 1.7f) * stands;
            if (a.In is { Dry: false }) torn.Add(new(Matrix4x4.CreateScale(1.25f, 1, 1.25f) * Matrix4x4.CreateTranslation(0, -.048f, 0) * stands, Vector4.One)); all.Add(new(stands, Vector4.One)); bright.Add(new(stands, a.In != null ? new Vector4(4.5f, 4.3f, 4.0f, 1) : new Vector4(2, 2, 2, 1)));
        }
        if (torn.Count > 0) canvas.Scene.Batches.Add(new(Wound, [.. torn]) { Id = "arrow-wound", Passes = RenderPass.Color });
        if (all.Count > 0) foreach (var (name, mesh) in Arrow) canvas.Scene.Batches.Add(new(mesh, name == "vanes" ? [.. bright] : [.. all]) { Id = "arrow-" + name });
    }
}
