using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The room behind the harp of ice (briefs/hands.md). The fall has frozen shut in front of a hollow in the rock, and a red cord goes into the ice at the height of a hand. Whoever has the warm breath opens it.
/// Inside sits the sister of the player, who went ahead to see whether the road was free. Her hair has gone up through the rock, and it is the last string. In her lap lies a comb.
/// If somebody has struck the last string, nobody is there any more, and only the ice has kept her shape.
/// Points are those of <see cref="Harp"/>: metres east and south of the middle of the strings.
/// Facts: "sister" = open, "sister.ice" counts breaths, "sister.cord", "sister.seen", "sister.comb" = taken, given or laid.
/// </summary>
internal static class Sister
{
    // ---------------------------------------------------------------- the hollow

    private const float X = 6.1f, Wide = 1.28f, Back = -3.75f, Mouth = -.62f, Floor_ = .44f, Tall = 2.15f, Gap = .50f, High = 1.78f;
    private static Vector3 Middle => new(-1362, Level, -344.6f);
    public static Vector3 Door => In(X, Mouth, 1.15f);
    private static Vector3 In(float x, float z, float up = 0) => new(Middle.X + x, Middle.Y + Floor_ + up, Middle.Z + z);
    private static float Smooth(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
    private static (float X, float Z) Here(Vector3 p) => (p.X - Middle.X, p.Z - Middle.Z);
    public static float Dig(float x, float z, float land)
    {
        // Asked while the harp finds its own height, so nothing here may ask the harp.
        var at = Island.Isle.Of("icefall").At; float a = x - (at.X - 2), b = z - (at.Z - 14.6f); if (MathF.Abs(a - X) > 3.2f || b is < -5 or > .5f) return land;
        float much = (1 - Smooth(Wide + 1.0f, Wide + 1.8f, MathF.Abs(a - X))) * Smooth(Back - .9f, Back - .3f, b) * (1 - Smooth(-.35f, .4f, b)); return Mix(land, Level + Floor_ - .06f, much);
    }
    private const float Level = 31.364f;
    /// <summary>How far the face of the rock goes back here, for the harp, which makes it.</summary>
    public static float Recess(float x, float y) => 4.6f * (1 - Smooth(Wide + .10f, Wide + .25f, MathF.Abs(x - X))) * (1 - Smooth(Tall + .35f, Tall + .5f, y - Floor_));
    /// <summary>Whether the rock is left out here. The hollow has walls of its own.</summary>
    public static bool Hollow(float x, float z) => x is > 4.4f and < 8.5f && z is > -5 and < -.6f;
    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1) => plan.Box(In((x0 + x1) / 2, (z0 + z1) / 2, -1), new(x1 - x0, 6, z1 - z0), 0, default);
        Box(4.4f, X - Wide, -4.7f, Mouth + .3f); Box(X + Wide, 8.5f, -4.7f, Mouth + .3f); Box(X - Wide, X + Wide, -4.7f, Back); Box(X - Wide, X - Gap, Mouth - .3f, Mouth + .3f); Box(X + Gap, X + Wide, Mouth - .3f, Mouth + .3f);
        plan.Box(In(X, Back + .62f), new(.8f, 1.0f, .7f), 0, default); plan.Blocks.Add(new(new(Middle.X + X, Middle.Y + Floor_ + 3.4f, Middle.Z - 2.2f), new(1.4f, 1.0f, 1.9f), Vector3.UnitZ, default));
    }
    public static bool Bare(Vector3 p) { var (x, z) = Here(p); return MathF.Abs(x - X) < 2.2f && z is > -5 and < .3f; }
    /// <summary>Whether somebody stands in it.</summary>
    public static bool Within(Vector3 p) { var (x, z) = Here(p); return MathF.Abs(x - X) < Wide + .1f && z > Back && z < Mouth && MathF.Abs(p.Y - Middle.Y - Floor_) < 1; }

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now { public int Rest, Since = 999; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => Games.Remove(w);
    public static bool Open(ProjectGame w) => w.Fact("sister") == "open";
    private static int Breaths(ProjectGame w) => int.TryParse(w.Fact("sister.ice"), out int n) ? n : 0;
    /// <summary>How much of the ice is gone, from 0 to 1.</summary>
    private static float Melted(ProjectGame w) => Open(w) ? 1 : Breaths(w) / (float)WarmBreath.Many(w);
    private static bool There(ProjectGame w) => w.Fact("harp.end") != "heard";
    private const int Freezes = 1500;

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); n.Since++; if (Open(w)) return; var h = w.Hunter; var (x, z) = Here(h.Feet);
        // It is shut, and nobody goes through it. What is left open freezes again.
        if (MathF.Abs(x - X) < Wide && z < Mouth + .42f && z > Back && h.Feet.Y < Middle.Y + 3) h.Feet = h.Feet with { Z = Middle.Z + Mouth + .42f };
        if (Breaths(w) > 0 && ++n.Rest > Freezes) { n.Rest = 0; w.Facts["sister.ice"] = $"{Breaths(w) - 1}"; w.Cue("ice-crack", Door, .3f); }
    }
    private static void Melts(ProjectGame w)
    {
        var n = Of(w); int now = Breaths(w) + 1; n.Rest = 0; n.Since = 0; w.Facts["sister.ice"] = $"{now}"; w.Cue("ice-crack", Door, .35f + .1f * now); w.Cue("hiss", Door, .25f);
        if (now == 1) w.Tell("Behind the ice it is dark, and it is not rock.", 260); if (now < WarmBreath.Many(w)) return; w.Facts["sister"] = "open"; w.Cue("ice-burst", Door, .7f);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Door) > 7) yield break; bool cord = w.Fact("sister.cord") != "";
        if (!Open(w))
        {
            if (!cord) yield return new("sister.cord", Door + new Vector3(.12f, -.25f, .12f), "Look at the red cord", g => { g.Facts["sister.cord"] = "1"; g.Tell("A red cord goes into the ice, at the height of a hand. It is worn smooth, as by somebody who has held on to it for years.", 420); }) { Reach = 2.2f };
            else if (WarmBreath.Has(w)) { if (!WarmBreath.Blows(w)) yield return new("sister.ice", Door + new Vector3(0, .10f, .05f), "Breathe on the ice", g => WarmBreath.On(g, Door, Melts)) { Reach = 1.9f }; }
            else yield return new("sister.shut", Door, "Lay your hand on the ice", g => { Cold.Add(g, .15f); g.Cue("rub", Door, .4f); g.Tell("It is as thick as an arm. It would take a fire, and there is no room for one.", 300); }) { Reach = 1.9f };
            yield break;
        }
        if (!Within(w.Hunter.Feet) && Far(w.Hunter.Feet, Door) > 1.6f) yield break; var her = In(X, Back + .75f, .95f); string comb = w.Fact("sister.comb");
        if (There(w))
        {
            if (w.Fact("sister.seen") == "") yield return new("sister.look", her, "Look at her", g => { g.Facts["sister.seen"] = "1"; g.Tell("She has sat down to wait for somebody slower. The cord is round her wrist, and her hair goes up into the rock.", 460); }) { Reach = 2.6f };
            else if (comb == "") yield return new("sister.comb", her - new Vector3(0, .35f, -.25f), "Take the comb from her lap", g => { g.Facts["sister.comb"] = "taken"; g.Cue("rub", her, .3f); g.Tell("A comb of boxwood. One tooth is missing.", 260); }) { Reach = 2.6f };
        }
        else if (comb == "taken") yield return new("sister.lay", her - new Vector3(0, .5f, -.2f), "Lay the comb where she sat", g => { g.Facts["sister.comb"] = "laid"; g.Cue("rub", her, .3f); }) { Reach = 2.6f };
        else if (w.Fact("sister.empty") == "") yield return new("sister.empty", her - new Vector3(0, .3f, 0), "Look at the ice", g => { g.Facts["sister.empty"] = "1"; g.Tell("The ice has kept the shape of somebody who sat here. The cord lies on the ground, with a loop in it for a wrist.", 420); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- how it is made

    private static float Dice(int k, uint row) => Maker.Dice(k, 3600 + row);
    private static Vector3 L(float x, float z, float up = 0) => new(x, Floor_ + up, z);
    /// <summary>The hollow itself: washed out by the water, and then lined with ice.</summary>
    private static readonly Look Rock = new("granite", new Wear(.45f, .30f, .10f) { Uneven = 1, Relief = 1.3f, Tint = new(.30f, .315f, .37f, .6f) }, 1, true);
    private static readonly House Room = new("sister-room", (m, fine, _) =>
    {
        // Round from one side of the mouth over the back to the other one, and up to the middle of the roof.
        Vector3 Wall(float u, float v)
        {
            float a = float.Lerp(-.30f, MathF.PI + .30f, u), c = MathF.Cos(a), s = MathF.Sin(a), q = 1 - v; float round = MathF.Pow(MathF.Pow(MathF.Abs(c), 3) + MathF.Pow(MathF.Abs(s), 3), -1 / 3f), rise = MathF.Sin(v * MathF.PI / 2), r = MathF.Pow(MathF.Max(0, 1 - MathF.Pow(rise, 3.2f)), 1 / 2.6f), rough = .10f * Maker.Wave(u * 9, v * 5, 3601) + .05f * Maker.Wave(u * 23, v * 13, 3602) * q;
            float deep = (Mouth - Back) / 2; return L(X + c * round * (Wide + .06f) * r * (1 + rough), (Mouth + Back) / 2 - s * round * (deep + .06f) * r * (1 + rough), -.15f + (Tall + .15f) * rise + rough * .5f);
        }
        m.Sheet(Harp.Cliff, Wall, 74, 26, Vector3.UnitZ, (u, v) => new(u * 6, v * 2.4f), (u, v) => new(new Vector3(.42f + .10f * Maker.Wave(u * 6, v * 4, 3603)), 1), (u, v, _) => Vector3.Normalize(L(X, (Mouth + Back) / 2, .9f) - Wall(u, v)));
        m.Sheet(Snow.Ice, (u, v) => L(X + (u * 2 - 1) * (Wide + .95f), float.Lerp(Back - .45f, Mouth + .5f, v), .015f + .02f * Maker.Wave(u * 4, v * 5, 3604) + .16f * MathF.Pow(MathF.Abs(u * 2 - 1), 4)), 18, 22, Vector3.UnitY, (u, v) => new(u * 2.6f, v * 3), (u, v) => new(.45f + .2f * Maker.Wave(u * 5, v * 6, 3605), 0, 0, 1));
        // Ice has run down the walls and stands in thick feet.
        // Before it the rock stands in great broken faces, broad ones and narrow ones, and the upper ones hang a little over the lower ones.
        for (int row = 0; row < 3; row++) for (int i = 0; i < 9 - row; i++)
        {
            int id = 900 + row * 20 + i; float u = (i + .5f + .35f * (Dice(id, 1) - .5f)) / (9 - row), v = row switch { 0 => .13f, 1 => .40f, _ => .66f } + .07f * (Dice(id, 2) - .5f); var at = Wall(u, v); var across = Vector3.Normalize(Wall(u + .02f, v) - Wall(u - .02f, v)); var up = Vector3.Normalize(Wall(u, v + .02f) - Wall(u, v - .02f)); var out_ = Vector3.Normalize(Vector3.Cross(across, up)); if (Vector3.Dot(out_, L(X, (Mouth + Back) / 2, .9f) - at) < 0) out_ = -out_;
            float tone = .55f + .75f * Dice(id, 3); Island.Chasm.Block(m, Rock, at + out_ * (.10f * Dice(id, 4) - .03f), across, up, out_, new(.24f + .20f * Dice(id, 5), .28f + .16f * Dice(id, 6), .17f), id, new Vector3(tone, tone, tone * 1.06f));
        }
        // They stand in groups: one great one, and two or three small ones that lean to it.
        for (int i = 0; i < 21; i++)
        {
            int group = i / 3, place = i % 3; float middle = (group + .5f + .5f * (Dice(group, 1) - .5f)) / 7, u = middle + (place == 0 ? 0 : (place * 2 - 3) * (.022f + .022f * Dice(i, 2))); if (MathF.Abs(u - .5f) < .13f) continue;
            float thick = place == 0 ? .17f + .09f * Dice(group, 3) : .05f + .05f * Dice(i, 3), high = place == 0 ? .52f + .34f * Dice(group, 9) : .13f + .17f * Dice(i, 9); var path = Enumerable.Range(0, 11).Select(k => { float t = k / 10f; var p = Wall(float.Lerp(middle, u, MathF.Min(1, .4f + t)), high * (1 - t)); return Vector3.Lerp(p, L(X, -2.1f, p.Y - Floor_), .17f - .04f * t); }).ToArray();
            m.Tube(Snow.Ice, path, t => thick * (.75f * MathF.Pow(t, place == 0 ? .8f : 1.1f) + .015f + .6f * MathF.Pow(t, 6)) * (1 + .18f * Maker.Wave(t * 5, i, 3606)), new(place == 0 ? .55f + .2f * Dice(i, 3) : .22f + .2f * Dice(i, 3), 0, 0), 9);
        }
        // The mouth is closed by one frozen fall: smooth ice behind, and before it a few heavy curtains of unequal length. The door is what they leave open.
        void Fall(float x0, float x1, float low, float high, int seed) => m.Sheet(Snow.Ice, (u, v) => { float y = float.Lerp(high, low, v), over = MathF.Max(0, y - 2); return L(float.Lerp(x0, x1, u) + .05f * Maker.Wave(v * 4, seed, 3607), Mouth - .02f - .05f * over * over + .12f * MathF.Sin(u * MathF.PI) + .05f * Maker.Wave(u * 2, v * 3 + seed, 3608), y); }, 8, 16, Vector3.UnitZ, (u, v) => new(u * (x1 - x0), v * (high - low)), (u, v) => new(.42f + .15f * Maker.Wave(u * 2, v * 3, 3609), 0, 0, 1));
        Fall(X - Gap - 1.15f, X - Gap + .04f, -.45f, 4.9f, 1); Fall(X + Gap - .04f, X + Gap + 1.15f, -.45f, 4.3f, 2); Fall(X - Gap - .25f, X + Gap + .25f, High - .04f, 4.7f, 3);
        void Hang(float x0, float x1, float high, float down, float flare, int seed) => Pass.Castle.Curtain(m, L(x0, Mouth + .14f - .05f * (high - 2) * (high - 2), high), L(x1, Mouth + .14f - .05f * (high - 2) * (high - 2), high), Vector3.UnitZ, down, flare, seed, Floor_ - .45f, .8f);
        Hang(X - Gap - 1.05f, X - Gap - .30f, 4.7f, 5.2f, .25f, 62); Hang(X + Gap + .30f, X + Gap + 1.05f, 4.3f, 4.7f, .3f, 64); Hang(X - .95f, X + .80f, 4.6f, 2.85f, .42f, 70);
        for (int i = 0; i < 12; i++) { float x = X - .55f + 1.1f * i / 11, l = .10f + .26f * Dice(i, 8) * (.4f + MathF.Abs(x - X) * 1.6f); fine.Tube(Snow.Ice, [L(x, Mouth + .13f, High + .02f), L(x, Mouth + .14f, High - l * .5f), L(x + .01f, Mouth + .14f, High - l)], t => .024f * (1 - t) + .002f, new(.3f, 0, 0), 6); }
        // Where she sits: a stone that somebody has turned over, her stick, and a bundle like the one of the player.
        m.Slab(Looks.Field, L(X, Back + .55f, .13f), new(.95f, .28f, .62f), .1f, new(.75f), 5, null, 22); m.Log(Looks.Clean, L(X - .62f, Back + .75f, .02f), L(X - .95f, Back + .42f, 1.42f), .013f, .011f, new(.02f, 0, 0), new(.62f, .52f, .42f), .05f, 8);
    }, 3) { Casts = 0b0001 };
    /// <summary>The ice in the door after each part of the breaths: a sheet between the frame and a hole that grows from where one breathes.</summary>
    private static readonly House[] Ices = [.. Enumerable.Range(0, 6).Select(k => new House("sister-ice-" + k, (m, _, _) =>
    {
        float hole = k / 5f; Vector2 mouth = new(0, 1.18f);
        Vector2 Edge(float a) { float c = MathF.Cos(a), s = MathF.Sin(a), x = Gap + .12f, y = s > 0 ? High + .12f - mouth.Y : mouth.Y + .1f, r = 1 / MathF.Max(MathF.Abs(c) / x, MathF.Abs(s) / y); return mouth + new Vector2(c, s) * r; }
        Vector2 Lip(float a) => k == 0 ? mouth : Vector2.Lerp(mouth, Edge(a), hole * (.86f + .22f * Maker.Wave(MathF.Cos(a) * 1.7f + k, MathF.Sin(a) * 1.7f, 3610)));
        float Bulge(Vector2 p) => .05f * Maker.Wave(p.X * 3, p.Y * 2.2f, 3611) + .02f * Maker.Wave(p.X * 11, p.Y * 5, 3612);
        foreach (float face in (float[])[1, -1]) m.Sheet(Snow.Ice, (u, v) => { float a = u * MathF.Tau; var p = Vector2.Lerp(Lip(a), Edge(a), v); float thick = .07f * MathF.Sqrt(k == 0 ? 1 : MathF.Min(1, v * 3)); return L(X + p.X, Mouth + .04f + face * thick + Bulge(p), p.Y); }, 44, 14, Vector3.UnitZ * face, (u, v) => { var p = Vector2.Lerp(Lip(u * MathF.Tau), Edge(u * MathF.Tau), v); return p; }, (u, v) => new(k == 0 ? .34f : .20f + .22f * v, 0, 0, 1));
    }, 1.4f) { Casts = 0b0001 })];
    /// <summary>The cord, from the snow outside through the ice to her wrist.</summary>
    private static readonly House Cord = new("sister-cord", (m, _, _) => m.Tube(Looks.Red, [L(X + .55f, .75f, .10f), L(X + .42f, .42f, .16f), L(X + .22f, .05f, .55f), L(X + .13f, -.35f, .88f), L(X + .12f, Mouth, .90f), L(X + .10f, -1.1f, .74f), L(X + .14f, -1.9f, .50f), L(X + .17f, -2.35f, .48f), L(X + .06f, Back + 1.02f, .60f)], _ => .007f, null, 6), 2);
    private static readonly House Fallen = new("sister-cord-fallen", (m, _, _) => m.Tube(Looks.Red, [L(X + .55f, .75f, .10f), L(X + .42f, .42f, .10f), L(X + .22f, .05f, .06f), L(X + .13f, Mouth, .05f), L(X - .05f, -1.2f, .05f), L(X + .16f, -1.9f, .05f), L(X + .05f, -2.4f, .05f), .. Enumerable.Range(0, 9).Select(i => L(X + .05f + .07f * MathF.Sin(i * .75f), -2.45f - .06f * (1 - MathF.Cos(i * .75f)), .05f))], _ => .007f, null, 6), 2);
    private static readonly House Comb = new("sister-comb", (m, _, _) =>
    {
        m.Sheet(Looks.Clean, (u, v) => new((u * 2 - 1) * .055f, .004f * MathF.Cos(v * MathF.Tau), .018f * MathF.Sin(v * MathF.Tau) - .014f * (u * 2 - 1) * (u * 2 - 1)), 14, 8, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (_, _) => new(.95f, .72f, .45f, 1));
        for (int i = 0; i < 19; i++) if (i != 12) { float x = -.048f + .096f * i / 18; m.Cord(Looks.Clean, .0017f, new(x, 0, .008f), new(x, 0, .046f)); }
    }, .1f);
    /// <summary>Her hair, from the back of her head up into the rock, and over to the harp.</summary>
    private static readonly House Hair = new("sister-hair", (m, _, _) =>
    {
        for (int i = 0; i < 60; i++) { float a = Dice(i, 20) * MathF.Tau, q = MathF.Sqrt(Dice(i, 21)); m.Tube(Harp.Strands, [.. Enumerable.Range(0, 17).Select(k => { float t = k / 16f, wide = .055f * (1 - .5f * Smooth(0, .4f, t)) + .13f * MathF.Pow(t, 4); var p = Vector3.Lerp(L(X - .02f, Back + .54f, 1.05f), L(X - .45f, Back + .45f, 2.2f), t) + new Vector3(0, 0, -.10f * MathF.Sin(t * MathF.PI)); return p + new Vector3(MathF.Cos(a + t * 2) * q * wide, .02f * MathF.Sin(t * 9 + i), MathF.Sin(a + t * 2) * q * wide); })], _ => .0045f, null, 4); }
    }, 1.5f) { Casts = 0b0001 };
    /// <summary>What is left of her: the ice that had grown round her shoulders and knees.</summary>
    private static readonly House Shape = new("sister-shape", (m, _, _) => { foreach (float face in (float[])[1, -1]) m.Sheet(Snow.Ice, (u, v) => { float a = float.Lerp(-.35f, MathF.PI + .35f, u), wide = v < .35f ? .42f : float.Lerp(.36f, .19f, Smooth(.35f, .72f, v)) * MathF.Sqrt(MathF.Max(.02f, 1 - MathF.Pow(MathF.Max(0, v - .72f) / .28f, 2))), y = .28f + 1.02f * v; return L(X + MathF.Cos(a) * wide * (1 + .07f * Maker.Wave(u * 4, v * 3, 3613)), Back + .52f - MathF.Sin(a) * .28f + (v < .35f ? .22f * (1 - v / .35f) : 0), y); }, 34, 22, Vector3.UnitZ * face, (u, v) => new(u * 1.4f, v), (u, v) => new(.12f + .14f * v + .3f * MathF.Pow(MathF.Abs(u * 2 - 1), 6), 0, 0, 1), (u, v, _) => Vector3.Normalize(new Vector3(-MathF.Cos(float.Lerp(-.35f, MathF.PI + .35f, u)), .25f - .6f * v, .35f + MathF.Max(0, MathF.Sin(float.Lerp(-.35f, MathF.PI + .35f, u)))))); }, 1) { Casts = 0 };
    public static IEnumerable<Action> Parts() { yield return () => { while (Room.Ahead()) { } }; yield return () => { foreach (var h in (House[])[.. Ices, Cord, Fallen, Comb, Hair, Shape]) while (h.Ahead()) { } }; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Door); if (far > 90) return; var here = Matrix4x4.CreateTranslation(Middle); Room.Draw(canvas, here); float gone = Melted(w); int k = (int)MathF.Round(gone * 5); if (k < 5) Ices[k].Draw(canvas, here); bool there = There(w); (there ? Cord : Fallen).Draw(canvas, here); if (k == 0 || far > 40) return;
        string comb = w.Fact("sister.comb"); var lap = Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(In(X - .04f, Back + .98f, .63f));
        if (there) { var seat = In(X, Back + .62f, .27f); Folk.People.Draw(canvas, new("setsu/sister", seat, Vector3.UnitZ, null, true, Still: 1, Bow: .16f, Within: true)); Hair.Draw(canvas, here); if (comb == "") Comb.Draw(canvas, lap); }
        else { Shape.Draw(canvas, here); if (comb == "laid") Comb.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(In(X, Back + .66f, .29f))); }
        // What comes in through the door lies on the ice of the floor, and from there, low and from the left, it draws her face.
        if (gone > 0) canvas.Lights.Add(LocalLight.Point(In(X - .62f, Back + 1.30f, .42f), new Vector3(.72f, .80f, .95f) * (.60f * gone), 2.4f) with { Falloff = 1.3f, Specular = .2f });
        // The snow outside is bright, and a little of it comes in, blue from the ice.
        canvas.Lights.Add(LocalLight.Point(In(X, -1.4f, 1.6f), new Vector3(.55f, .72f, .95f) * (.05f + .10f * gone), 3.4f) with { Falloff = 1.2f, Specular = .2f });
    }

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : words.Contains("none") ? "" : "given"; if (how != "") { w.Facts["hands.warm"] = how; w.Facts["hunt.water"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound"; }
        if (words.Contains("heard") || words.Contains("hair")) { w.Facts["harp.end"] = words.Contains("heard") ? "heard" : "hair"; w.Facts["harp.wind"] = w.Facts["harp.hair"] = "1"; } if (words.Contains("half")) (w.Facts["sister.cord"], w.Facts["sister.ice"]) = ("1", how == "taken" ? "2" : "3"); if (words.Contains("open") || words.Contains("in")) (w.Facts["sister.cord"], w.Facts["sister"]) = ("1", "open"); if (words.Contains("comb")) w.Facts["sister.comb"] = "taken";
        var at = words.Contains("in") ? In(X, -1.35f) : words.Contains("road") ? Harp.On(5, 8) : In(X, .95f); at = Ground.On(at with { Y = Middle.Y + 1.2f }); var to = In(X, Back, 0) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}

/// <summary>Somebody who looks at the cord, breathes on the ice until it is open, goes in, looks at her and takes the comb.</summary>
internal sealed class SisterGuide
{
    private int _t;
    public PlayerCommand Press(ProjectGame w)
    {
        _t++; var h = w.Hunter; bool open = Sister.Open(w), inside = Sister.Within(h.Feet); var next = Sister.Handles(w).FirstOrDefault(); var goal = inside && next == null ? Sister.Door + new Vector3(0, .15f, -2.4f) : open && !inside || next == null ? Sister.Door + new Vector3(0, 0, -1) : next.At;
        var way = goal - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-way.X, -way.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)) - h.Pitch; bool near = next != null && Far(h.Eyes, next.At) < next.Reach - .15f, ready = Math.Abs(yaw) < .06 && Math.Abs(pitch) < .1;
        bool walks = open && Exact.Dot(Flat(Sister.Door + new Vector3(0, 0, -1.0f) - h.Feet), -Vector3.UnitZ) > 0 || !near && next != null && !inside; return new(MoveY: walks && Math.Abs(yaw) < .5 ? .7 : 0, LookX: -Math.Clamp(yaw * .12, -.05, .05), LookY: Math.Clamp(pitch * .1, -.04, .04), Pressed: near && ready && _t % 50 == 0 && (!open || inside) ? PlayerButtons.Interact : 0);
    }
}
