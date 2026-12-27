using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// What stands so high beside the roads that one wants to go there. Each belongs to a way out of a place where nothing else called: a finger of ice before the castle, a dead cedar with red cloth
/// behind the shut gate, an umbrella as large as a house at the umbrella maker's, a white cherry above all others before the bamboo, a red maple alone in the fields
/// before Momiji, and one more on the hill over the lake.
/// Each has a light of its own by night. Where they stand was read from the heights of the land and of the trees in front of them.
/// </summary>
internal static class Afar
{
    private static Lazy<Vector3> On(float x, float z) => new(() => Ground.On(new(x, 0, z)));
    internal static readonly Lazy<Vector3> Needle = On(-1372, -170), Dead = On(-984, -487), Kasa = On(-441, 523), White = On(-1191, 567), Red = On(-735, -482), Lone = On(-466, -347);
    private static readonly (Lazy<Vector3> At, float Clear, float Foot, float High)[] All = [(Needle, 9, 3.6f, 20), (Dead, 11, 1.05f, 30), (Kasa, 9, .5f, 16), (White, 15, 1.2f, 20), (Red, 17, 2.4f, 25), (Lone, 13, 1.7f, 25)];
    private const float Bones = 2.2f, Bloom = 3.2f, Leaves = 2.9f, Field = 2.1f, Sharp = 1.45f, Spread = 1.6f;
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1701 + row);

    /// <summary>The three that are trees. The wood draws them with its own.</summary>
    public static PlacedPlant Cloth => new(Dead.Value.X, Dead.Value.Z) { Height = Dead.Value.Y - .1f, Scale = Bones, Turn = 0, Rank = 0 };
    public static PlacedPlant Pale => new(White.Value.X, White.Value.Z) { Height = White.Value.Y - .1f, Scale = Bloom, Tint = new(1.08f, 1.02f, 1.0f), Rank = 0 };
    public static PlacedPlant Crimson => new(Red.Value.X, Red.Value.Z) { Height = Red.Value.Y - .3f, Scale = Leaves, Tint = new(.80f, .055f, .022f), Rank = 0 };
    public static PlacedPlant Alone => new(Lone.Value.X, Lone.Value.Z) { Height = Lone.Value.Y - .3f, Scale = Field, Turn = .37f, Tint = new(.86f, .070f, .020f), Rank = 0 };

    // The heights are not needed to say what is free, so this may be asked while the land is still being made.
    private static readonly Vector2[] Spots = [new(-1372, -170), new(-984, -487), new(-441, 523), new(-1191, 567), new(-735, -482), new(-466, -347)], Eyes = [new(-1436, -254), new(-904, -479), new(-335, 564), new(-1264, 598), new(-588, -419), new(-390, -312)];
    private static bool Within(Vector3 p, Func<int, float> far) { for (int i = 0; i < Spots.Length; i++) { float x = p.X - Spots[i].X, z = p.Z - Spots[i].Y, r = far(i); if (x * x + z * z < r * r) return true; } return false; }
    public static bool Open(Vector3 p)
    {
        // Nothing grows between it and the point on the road from which one first sees it, for the last sixty metres.
        // Two firs stood so close to the road east of Tokowa that their limbs hid the whole way.
        if (p.Z is > 578 and < 583.5f && p.X is > -1428 and < -1419) return true; if (Within(p, i => All[i].Clear)) return true; var o = new Vector2(p.X, p.Z);
        for (int i = 0; i < Spots.Length; i++) { var to = Eyes[i] - Spots[i]; to /= MathF.Sqrt(to.X * to.X + to.Y * to.Y); var d = o - Spots[i]; float s = d.X * to.X + d.Y * to.Y, a = MathF.Abs(d.X * to.Y - d.Y * to.X); if (s is > 0 and < 60 && a < All[i].Clear * (1 - s / 90)) return true; } return false;
    }
    public static bool Bare(Vector3 p) => Within(p, i => All[i].Foot * 1.25f);
    public static void Solids(Plan plan) { foreach (var one in All) plan.Post(one.At.Value, one.Foot, one.High); }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Ice = new("ash", default) { Plain = new(new(.27f, .54f, .78f, 1), 0, .22f, new(.010f, .045f, .090f)) };

    /// <summary>One crystal: a crooked column with flat sides and a point that lies beside its middle. Each side has a tone of its own.</summary>
    private static void Crystal(Maker m, Vector3 foot, Vector3 top, float wide, int sides, int seed)
    {
        var up = Vector3.Normalize(top - foot); var x = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitX)); var y = Vector3.Cross(up, x); float length = Vector3.Distance(foot, top); float[] at = [0, .34f, .66f, .86f], thick = [1.12f, 1, .80f, .52f];
        Vector3 P(int ring, int k) { k %= sides; float a = (k + .55f * (Dice(k + seed * 31, 1) - .5f)) * MathF.Tau / sides, r = wide * thick[ring] * (.80f + .40f * Dice(k + seed * 31, 2)); return foot + up * length * (at[ring] + (ring == 0 ? 0 : .10f * (Dice(k + seed * 31 + ring * 7, 3) - .5f))) + (x * MathF.Cos(a) + y * MathF.Sin(a)) * r; }
        for (int ring = 0; ring < 4; ring++) for (int k = 0; k < sides; k++)
        {
            Vector3 a = P(ring, k), b = P(ring, k + 1), c = ring == 3 ? top : P(ring + 1, k + 1), d = ring == 3 ? top : P(ring + 1, k), out_ = (a + b) / 2 - foot; out_ -= up * Vector3.Dot(out_, up); float tone = .55f + .75f * Dice(k * 5 + ring * 3 + seed * 17, 4);
// Each side is laid on in slanting strokes: pale at an edge and near the point, deep in the middle.
            Vector3 On(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, ring == 3 ? Vector3.Lerp(b, top, .995f) : c, u), v); int across = m.Coarse ? 1 : 3, along = m.Coarse ? 1 : ring == 0 ? 5 : 3;
            for (int v = 0; v < along; v++) for (int u = 0; u < across; u++)
            {
                float Up(int e, int f) => f == 0 ? 0 : f == along ? 1 : (f + .55f * (Dice(k * 7 + ring * 41 + f * 3 + seed * 17, 20) - .5f) + .5f * (e / (float)across - .5f)) / along; float edge = MathF.Abs((u + .5f) / across * 2 - 1), light = m.Coarse ? tone : tone * (.62f + .62f * Dice(k * 11 + ring * 5 + u * 3 + v * 13 + seed * 7, 21)) + .30f * edge * edge * Dice(u + v * 5 + k * 3 + seed, 22) + .12f * ring; float x0 = u / (float)across, x1 = (u + 1f) / across;
                m.Quad(Ice, On(x0, Up(u, v)), On(x1, Up(u + 1, v)), On(x1, Up(u + 1, v + 1)), On(x0, Up(u, v + 1)), out_, new(new Vector3(light * (.55f + .55f * light), light * (.86f + .14f * light), light), 1), default, new(1, 0), new(1, 1), new(0, 1));
            }
        }
    }
    private static readonly House Finger = new("afar-ice", (m, _, _) =>
    {
        Crystal(m, new(0, -1.5f, 0), new(1.6f, 27, -.8f), 2.3f, 7, 1);
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 2.5f + 1.1f * Dice(i, 5), h = 3.5f + 9.5f * Dice(i, 6) * Dice(i, 7) + (i == 2 ? 6 : 0); var foot = new Vector3(MathF.Cos(a) * r, -1.2f, MathF.Sin(a) * r); Crystal(m, foot, foot + new Vector3(MathF.Cos(a) * h * .32f, h, MathF.Sin(a) * h * .32f), .55f + .06f * h, 5, 3 + i); }
    }, 9) { Plain = 120, Casts = 0b0111 };

    private static readonly Lazy<Vector3[]> Stakes = new(() => [.. Enumerable.Range(0, 7).Select(i => { float a = i * MathF.Tau / 7 + .25f * Dice(i, 10), r = 13f + 3f * Dice(i, 11); return Ground.On(Dead.Value + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r)); })]);
    /// <summary>Whoever came through the winter road has tied something red here. Seven ropes run down from the dead tree, and one long cloth is wound round it.</summary>
    private static readonly House Strips = new("afar-cloth", (m, _, _) =>
    {
        var trunk = Cedar.All[Cedar.Dead];
        Vector3 Skin(float around, float y, float off) { float h = y / Bones; float t = h / trunk.Height; var core = new Vector3(.020f * trunk.Height * MathF.Sin(t * 2.6f + trunk.Seed) * t, h, .016f * trunk.Height * MathF.Sin(t * 3.4f + trunk.Seed * 2) * t) * Bones; float r = trunk.Radius * Bones * (1.12f * MathF.Pow(1 - t, .82f) + .05f) * (1 + .12f * MathF.Exp(-y)) + off; return core + new Vector3(MathF.Cos(around) * r, 0, MathF.Sin(around) * r); }
        m.Sheet(Looks.Dyed, (u, v) => Skin(u * MathF.Tau * 4.5f, 3.2f + 17f * u + (v - .5f) * 2.3f, .05f + .04f * MathF.Sin(u * 90 + v * 5)), 108, 3, Vector3.UnitY, (u, v) => new(u * 18, v * 1.5f), (u, v) => new(Vector3.One * (.8f + .3f * v), 1), (u, v, n) => { float a = u * MathF.Tau * 4.5f; return Vector3.Normalize(new(MathF.Cos(a), .1f, MathF.Sin(a))); });
        for (int i = 0; i < Stakes.Value.Length; i++)
        {
            var to = Stakes.Value[i] - Dead.Value; m.Log(Looks.Cedar, to - new Vector3(0, .5f, 0), to + new Vector3(0, 1.3f, 0), .07f, .05f, default, new(.6f, .55f, .5f), .08f, 6); float side = MathF.Atan2(to.Z, to.X); var from = Skin(side, 20.5f - .7f * (i % 3), 0); to.Y += 1.2f;
            Vector3 Line(float t) => Vector3.Lerp(from, to, t) - new Vector3(0, 1.5f * 4 * t * (1 - t), 0); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(k => Line(k / 12f))], _ => .03f, null, m.Coarse ? 3 : 5); var along = Vector3.Normalize((to - from) with { Y = 0 });
            for (int k = 1; k < 17; k++)
            {
                int n = i * 20 + k; if (Dice(n, 12) < .12f) continue; float t = (k + .4f * (Dice(n, 13) - .5f)) / 17, wide = .85f + .35f * Dice(n, 14), drop = 1.5f + 1.6f * Dice(n, 15), blows = .25f + .5f * Dice(n, 16); var top = Line(t); if (top.Y - drop < to.Y - .9f) drop = MathF.Max(.5f, top.Y - to.Y + .9f);
                var tint = Dice(n, 17) < .16f ? new Vector3(1.6f, 6.5f, 9f) * .28f : Vector3.One * (.75f + .5f * Dice(n, 18)); m.Sheet(Looks.Dyed, (u, v) => top + along * ((u - .5f) * wide * (1 - .15f * v)) + new Vector3(blows * v * v + .07f * MathF.Sin(v * 6 + n), -drop * v, .5f * blows * v * v + .06f * MathF.Sin(v * 5 + u * 3 + n)), 2, 4, new(-along.Z, 0, along.X), (u, v) => new(u * wide, v * drop), (_, v) => new(tint * (1 - .2f * v), 1));
            }
        }
    }, 14) { Plain = 90, Casts = 0b0111 };

    private const int Ribs = 24; private const float Wide = 4.3f, Tip = 11.2f;
    /// <summary>The sign of the umbrella maker. It is a real one: it can be shut, if one has a whole village to help.</summary>
    private static readonly House Great = new("afar-umbrella", (m, fine, _) =>
    {
        Vector3 Skin(float u, float v) { float a = u * MathF.Tau, r = Wide * v, sag = .10f * v * MathF.Abs(MathF.Sin(a * Ribs / 2)); return new(MathF.Cos(a) * (r - sag * .5f), Tip - 1.9f * MathF.Pow(v, 1.15f) - sag, MathF.Sin(a) * (r - sag * .5f)); }
        void Paper(Look look, float a, float b, int rows) => m.Sheet(look, (u, v) => Skin(u, float.Lerp(a, b, v)), m.Coarse ? Ribs * 3 : Ribs * 4, rows, Vector3.UnitY, (u, v) => new(u * 14, float.Lerp(a, b, v) * 4), (_, v) => new(Vector3.One * (.85f + .15f * v), 1), (_, _, n) => n.Y < 0 ? -n : n);
        Paper(Wayside.Oiled, .03f, .50f, 3); Paper(Wayside.Band, .50f, .68f, 1); Paper(Wayside.Oiled, .68f, 1, 3); m.Turned(Looks.Black, new(0, Tip - .16f, 0), [new(.22f, 0), new(.26f, .10f), new(.16f, .32f), new(.06f, .46f), new(0, .48f)], null, 12);
        for (int i = 0; i < Ribs; i++) { float u = i / (float)Ribs, a = u * MathF.Tau; var maker = i % 2 == 0 ? m : fine; maker.Tube(Looks.Bamboo, [Skin(u, .05f) - new Vector3(0, .05f, 0), Skin(u, .5f) - new Vector3(0, .05f, 0), Skin(u, 1.02f) - new Vector3(0, .03f, 0)], _ => .035f, null, 4); maker.Tube(Looks.Bamboo, [new(MathF.Cos(a) * .2f, Tip - 2.9f, MathF.Sin(a) * .2f), Skin(u, .55f) - new Vector3(0, .07f, 0)], _ => .028f, null, 4); }
        m.Log(Looks.Cedar, new(0, -1, 0), new(0, Tip - .1f, 0), .19f, .12f, default, new(.62f, .50f, .40f), .03f, 10); m.Turned(Looks.Black, new(0, Tip - 3.05f, 0), [new(.13f, 0), new(.26f, .04f), new(.26f, .22f), new(.13f, .28f)], null, 12);
        for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 2 + .6f; Vector3 low = new(MathF.Cos(a) * 1.5f, -.4f, MathF.Sin(a) * 1.5f); m.Log(Looks.Cedar, low, new(MathF.Cos(a) * .15f, 2.7f, MathF.Sin(a) * .15f), .10f, .08f, default, new(.60f, .52f, .44f), .05f, 7); m.Stone(Looks.Field, new(low.X * 1.1f, .05f, low.Z * 1.1f), new(.7f, .45f, .6f), a, .5f, null, 9); } m.Lash(Looks.Rope, new(0, 2.55f, 0), Vector3.UnitY, .22f, .025f, 6);
    }, 5) { Plain = 70, Casts = 0b0111 };

    /// <summary>A lantern of paper, as long as an arm, for the branches and the mast.</summary>
    internal static readonly House Lantern = new("afar-lantern", (m, _, _) =>
    {
        m.Turned(Looks.Glow, new(0, -.95f, 0), [new(.20f, 0), new(.30f, .10f), new(.36f, .30f), new(.36f, .50f), new(.30f, .70f), new(.20f, .80f)], null, 14); m.Turned(Looks.Black, new(0, -.17f, 0), [new(.21f, 0), new(.21f, .06f), new(0, .07f)], null, 12); m.Turned(Looks.Black, new(0, -1.0f, 0), [new(0, 0), new(.21f, 0), new(.21f, .06f)], null, 12); m.Tube(Looks.Rope, [new(0, -.12f, 0), new(0, 1.2f, 0)], _ => .012f, null, 3);
    }, .6f) { Throws = false };

    public static IEnumerable<Action> Parts() { foreach (var house in (House[])[Finger, Strips, Great, Lantern]) yield return () => { while (house.Ahead()) { } }; }

    // ---------------------------------------------------------------- the picture

    /// <summary>Where lanterns hang, from the foot of what carries them.</summary>
    private static readonly Vector3[] Cherry = Hung(11, 9, 5.5f, 21), Maple = Hung(9, 10, 7.5f, 41), Low = Hung(8, 7, 5.2f, 51), Under = [new(0, 12.1f, 1.7f)], Bare_ = [new(2.9f, 10.6f, .9f)];
    private static Vector3[] Hung(int many, float round, float high, uint row) => [.. Enumerable.Range(0, many).Select(i => { float a = i * 2.4f + Dice(i, row), r = round * (.45f + .55f * Dice(i, row + 1)); return new Vector3(MathF.Cos(a) * r, high + 2.4f * Dice(i, row + 2), MathF.Sin(a) * r); })];

    /// <summary>Beside the road from Amagaura to the umbrella maker.</summary>
    private static readonly Lazy<Vector3[]> Row = new(() =>
    {
        var bed = Isle.Beds.First(b => Far(b[0], Isle.Of("amagaura").At) < 1 && Far(b[^1], Isle.Of("tokowa").At) < 1); var all = new Vector3[7]; float s = 0; int next = 0;
        for (int i = 0; i + 1 < bed.Count && next < all.Length; i++)
        {
            float long_ = Far(bed[i], bed[i + 1]); var on = Unit(Flat(bed[i + 1] - bed[i]));
            while (next < all.Length && s + long_ >= 74 + next * 11.5f) { all[next] = Ground.On(Mix(bed[i], bed[i + 1], (74 + next * 11.5f - s) / long_) + Scale(Right(on), (next % 2 * 2 - 1) * (3.4f + .5f * Dice(next, 62)))); next++; } s += long_;
        }
        return all[..next];
    });

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float hour = w.Hour, t = canvas.Time, dark = Math.Clamp(MathF.Max(6.6f - hour, hour - 17.4f) * 1.5f, 0, 1); var lit = new List<Instance>();
        bool Seen(Vector3 at, float high, float reach) => canvas.Sees(at + new Vector3(0, high / 2, 0), high * .7f, reach);
        // From afar one sees what a light falls on, not the light, so it grows with the distance.
        void Shine(Vector3 at, Vector3 color, float strong, float round) { if (dark <= 0) return; float wide = Math.Clamp((Vector3.Distance(canvas.Eye, at) - 40) / 120, 0, 1); canvas.Lights.Add(LocalLight.Point(at, color * (strong * dark * (.35f + 1.4f * wide)), round * (1 + .5f * wide), false) with { Falloff = 1.4f, Scatter = .3f + .5f * wide }); }
        void Hang(Vector3 foot, Vector3[] all, float reach, int copy) { for (int i = 0; i < all.Length; i++) { var at = foot + all[i]; if (Vector3.Distance(canvas.Eye, at) < reach) Lantern.Draw(canvas, Matrix4x4.CreateRotationX(.05f * MathF.Sin(t * .8f + i * 1.7f)) * Matrix4x4.CreateRotationZ(.05f * MathF.Sin(t * .7f + i)) * Matrix4x4.CreateTranslation(at), RenderPass.Color, false, copy + i, .3f + 1.5f * dark); if (dark > 0 && Wayside.Burning(canvas, at - new Vector3(0, .55f, 0), .42f, .010f, 1.5f * dark, i) is { } one) lit.Add(one); } }
        var warm = new Vector3(1, .55f, .24f);
        if (Seen(Needle.Value, 40, 700)) { Finger.Draw(canvas, Matrix4x4.CreateScale(Sharp) * Matrix4x4.CreateTranslation(Needle.Value)); float breath = .85f + .15f * MathF.Sin(t * .5f); Shine(Needle.Value + new Vector3(-6.5f, 9, -7.5f), new(.16f, .58f, 1), 13 * breath, 26); Shine(Needle.Value + new Vector3(-4.5f, 25, -6.5f), new(.16f, .58f, 1), 13 * breath, 26); }
        if (Seen(Dead.Value, 42, 700)) { Strips.Draw(canvas, Matrix4x4.CreateTranslation(Dead.Value)); Hang(Dead.Value, Bare_, 260, 40); Shine(Dead.Value + new Vector3(4.6f, 9.5f, 1.8f), warm, 26, 32); }
        if (Seen(Kasa.Value, 18, 520))
        {
            Great.Draw(canvas, Matrix4x4.CreateScale(Spread) * Matrix4x4.CreateTranslation(Kasa.Value)); Hang(Kasa.Value, Under, 260, 41); Shine(Kasa.Value + new Vector3(0, 11.8f, 1.7f), warm, 9, 18);
            // Small ones lead there from the town, one behind the other along the road.
            for (int i = 0; i < Row.Value.Length; i++) { var at = Row.Value[i]; if (!canvas.Sees(at + new Vector3(0, 2, 0), 3, 260)) continue; Great.Draw(canvas, Matrix4x4.CreateScale(.36f) * Matrix4x4.CreateRotationX(.10f * (Dice(i, 60) - .5f)) * Matrix4x4.CreateRotationZ(.12f * (Dice(i, 61) - .5f)) * Matrix4x4.CreateRotationY(i * 1.9f) * Matrix4x4.CreateTranslation(at), copy: 1 + i); if (dark > 0) { var lamp = at + new Vector3(0, 2.75f, .35f); if (Wayside.Burning(canvas, lamp, .30f, .012f, 1.6f * dark, i) is { } one) lit.Add(one); if (Vector3.Distance(canvas.Eye, at) < 90) canvas.Lights.Add(LocalLight.Point(lamp, warm * (1.7f * dark), 7, false)); } }
        }
        if (Seen(White.Value, 34, 700)) { Hang(White.Value, Cherry, 260, 0); Shine(White.Value + new Vector3(-7, 6.5f, 6), new(1, .70f, .48f), 16, 30); Shine(White.Value + new Vector3(5, 8, 7), new(1, .70f, .48f), 10, 26); }
        if (Seen(Red.Value, 42, 900)) { Hang(Red.Value, Maple, 260, 20); Shine(Red.Value + new Vector3(8, 10, 5), warm, 24, 42); Shine(Red.Value + new Vector3(2, 9, -8), warm, 13, 34); }
        if (Seen(Lone.Value, 30, 700)) { Hang(Lone.Value, Low, 260, 60); Shine(Lone.Value + new Vector3(6, 6.5f, 4), warm, 14, 30); }
        Wayside.Flames(canvas, lit, "afar-flames");
    }

    // ---------------------------------------------------------------- what one finds there

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; var from = w.Hunter.Feet;
        Handle Once(string id, Vector3 at, string text, string sound, string says) => new("afar." + id, at, text, g => { g.Facts["afar." + id] = "1"; g.Cue(sound, at, .5f); g.Tell(says, 320); }) { Reach = 3.4f };
        bool Fresh(string id, Vector3 at, float far) => Far(from, at) < far && w.Fact("afar." + id) == "";
        Vector3 Beside(Vector3 foot, float off) { var to = Flat(from - foot); if (to.X * to.X + to.Z * to.Z < .01f) to = new(1, 0, 0); return foot + Scale(Unit(to), off) + new Vector3(0, 1.25f, 0); }
        if (Fresh("ice", Needle.Value, 7.5f)) yield return Once("ice", Beside(Needle.Value, 3.7f), "Lay a hand on the ice", "ice", "It is warmer than the snow. Deep inside something shines, and it moves a little when you breathe.");
        if (Fresh("cloth", Dead.Value, 4.5f)) yield return Once("cloth", Beside(Dead.Value, 1.1f), "Read the oldest cloth", "cloth", "“Through.” On each of them stands the same word, and on each in another hand.");
        if (Fresh("umbrella", Kasa.Value, 4)) yield return Once("umbrella", Beside(Kasa.Value, .45f), "Look at the mast", "wood", "Somebody has cut lines into it, one for each year that it stood through a storm. There are thirty-one.");
        if (Fresh("white", White.Value, 5)) yield return Once("white", Beside(White.Value, 1.3f), "Put an ear to the bark", "leaves", "It drinks. One hears it all the way up.");
        if (Fresh("red", Red.Value, 7)) yield return Once("red", Beside(Red.Value, 2.5f), "Sit down between the roots", "leaves", "From here one sees every road that leads to Momiji. Somebody has sat here often: the bark is polished.");
    }

    /// <summary>afar:ice, afar:cloth, afar:umbrella, afar:white afar:red and afar:lone, before each of them.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var (foot, off) = (words.Length > 1 ? words[1] : "red") switch { "ice" => (Needle.Value, new Vector3(-12, 0, -16)), "cloth" => (Dead.Value, new Vector3(16, 0, 17)), "umbrella" => (Kasa.Value, new Vector3(9, 0, 13)), "white" => (White.Value, new Vector3(-26, 0, 22)), "lone" => (Lone.Value, new Vector3(20, 0, 16)), _ => (Red.Value, new Vector3(18, 0, 19)) };
        return (Ground.On(foot + off), Math.Atan2(off.X, off.Z));
    }
}
