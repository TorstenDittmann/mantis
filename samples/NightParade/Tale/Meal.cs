using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using static MantisProject.Exact;
using static System.MathF;

namespace MantisProject.Tale;

/// <summary>
/// What the one with the persimmon cloth brings in the morning, on the edge of the floor of the teahouse. One sits, she goes in and comes back with a tray, bends down, and the cloth slips.
/// One can eat, and one can ask for salt. She stays where she is, and then there is salt. Nothing in it is said by anybody.
/// </summary>
internal sealed class Meal
{
    internal enum Does { Stands, Goes, Within, Brings, Sets, Rests, Takes, Leaves, Gone }
    public Does Now; public int Ticks, Bites, Bite = 999, Broke = -1, Salt = -1, Asked; public bool Sat; private Vector3 _from;
    /// <summary>For the picture: the ticks of the one who sits here, and whether the leaf of the door stands wide.</summary>
    public bool Open => Now is Does.Goes && Ticks > 60 || Now is Does.Brings && Ticks < 90 || Now is Does.Within && Ticks is < 25 or > 150 || Now == Does.Leaves;
    public const int Bowls = 3, Bitten = 105;

    // ---------------------------------------------------------------- places

    // On the edge of the open floor of the teahouse, between the kettle and the pillar.
    private const float High = .47f;
    private static Vector3 Out => Unit(Flat(Momiji.On(13, 0) - Momiji.On(13, -2)));
    private static Vector3 Seat => Momiji.On(12.95f, -2.74f);
    private static Vector3 Hers => Momiji.On(13.90f, -3.66f, High + .022f);
    private static Vector3 Tray => Momiji.On(13.38f, -3.55f, High);
    private static Vector3 Step => Momiji.On(13.62f, -2.45f);
    /// <summary>Where the cup lies that she had in her hand.</summary>
    public static Vector3 Fell => Momiji.On(13.76f, -3.13f, High + .003f);
    private static Vector3 Door => Momiji.On(16.8f, -3.05f);
    private static Vector3 Before => Momiji.On(16.6f, -1.9f);

    // ---------------------------------------------------------------- the rules

    public void Tick(ProjectGame w, Wake.Guest she)
    {
        var h = w.Hunter; Ticks++; Bite++; void To(Does now) => (Now, Ticks) = (now, 0);
        if (Sat) { if (h.Wants && Bite > Bitten || w.Rival != null) Up(w); else { h.Feet = h.FeetBefore = Ground.On(Seat); } }
        bool here = Far(h.Feet, Seat) < 14; if (Bite == 46) w.Cue("chew", h.Eyes - new Vector3(0, .1f, 0), .6f); if (Bite == 84) { w.Cue("chew", h.Eyes - new Vector3(0, .1f, 0), .4f); if (Bites == Bowls) w.Cue("cup", Tray, .4f); }
        she.Slip += (Now is Does.Rests or Does.Takes ? Broke >= 0 ? 0 : .75f : Now == Does.Sets && Ticks > 55 ? 1 : 0) is var slips ? Math.Clamp(slips - she.Slip, -.012f, .05f) : 0;
        if (Broke >= 0) Broke++;
        switch (Now)
        {
            case Does.Goes: she.Goal = Ticks < 20 ? null : Far(she.Feet, Before) < .5f || Ticks > 400 ? Door : she.Goal ?? Before; if (Ticks == 60) w.Cue("door", Door, .8f); if (Far(she.Feet, Door) < .55f || Ticks > 700) { she.Goal = null; To(Does.Within); } break;
            case Does.Within: if (Ticks == 24) w.Cue("wood", Door, .5f); if (Ticks == 95) w.Cue("cup", Door, .5f); if (Ticks == 150) w.Cue("door", Door, .7f); if (Ticks > 185) { she.Feet = she.Before = Door; she.Ahead = Out; she.Holds = true; To(Does.Brings); } break;
            case Does.Brings: she.Goal = she.Goal is { } g && g == Step || Far(she.Feet, Before) < .5f ? Step : Before; if (Far(she.Feet, Step) < .4f || Ticks > 600) { she.Goal = null; _from = she.Feet; To(Does.Sets); } break;
            case Does.Sets:
                // She turns to the floor, bends deep, and puts it down beside you. The cloth is not tied as well as it is in the evening.
                she.Look = Tray; she.Bow = .62f * Easing.Smooth(Math.Clamp(Math.Min(Ticks - 18, 128 - Ticks) / 34f, 0, 1)); if (Ticks == 58) { she.Holds = false; w.Cue("tray", Tray, .9f); } if (Ticks == 66) w.Cue("cloth", she.Feet + new Vector3(0, 1.2f, 0), .5f);
                if (Ticks > 140) { _from = she.Feet; To(Does.Rests); w.Cue("cloth", Hers, .4f); } break;
            case Does.Rests:
                if (Ticks <= 60) { float t = Easing.Smooth(Ticks / 60f); she.Feet = Vector3.Lerp(_from, Hers, t) + new Vector3(0, .16f * Sin(t * PI), 0); she.Sits = Ticks > 24; }
                // She looks at the street, and at you only when you look at her.
                var face = Hers + new Vector3(0, .80f, 0); bool seen = here && Dot(Unit(face - h.Eyes), h.Sight) > .93f; she.Look = seen || Ticks < 90 && here ? h.Feet : Hers + Scale(Out, 9) + new Vector3(0, -High, 0);
                she.Ahead = Unit(Out + Scale(Unit(Flat(h.Feet - Hers)), seen ? 1.0f : .35f));
                // Nobody gets up for the salt.
                if (Salt == 0 && (++Asked > 45 && Dot(Unit(Tray - h.Eyes), h.Sight) < .93f || Asked > 260)) { Salt = 1; w.Cue("cup", Tray, .30f); } break;
            case Does.Takes: she.Look = Tray; if (Ticks == 1) _from = she.Feet; if (Ticks <= 60) { float t = Easing.Smooth(Ticks / 60f); she.Sits = false; she.Feet = Vector3.Lerp(_from, Step, t); } she.Bow = .62f * Easing.Smooth(Math.Clamp(Math.Min(Ticks - 60, 140 - Ticks) / 30f, 0, 1)); if (Ticks == 98) { she.Holds = true; w.Cue("cup", Tray, .6f); } if (Ticks > 145) { she.Bow = 0; To(Does.Leaves); w.Cue("door", Door, .7f); } break;
            case Does.Leaves: she.Goal = Far(she.Feet, Before) < .5f || she.Goal == Door ? Door : Before; if (Far(she.Feet, Door) < .55f || Ticks > 700) { she.Goal = null; To(Does.Gone); } break;
            case Does.Gone: if (Ticks == 30) w.Cue("wood", Door, .5f); break;
        }
        she.Before = Now is Does.Rests && Ticks <= 60 || Now is Does.Takes && Ticks <= 60 ? she.Before : she.Feet is var at && she.Goal == null ? at : she.Before;
    }
    private void Sit(ProjectGame w) { var h = w.Hunter; Sat = true; h.Feet = h.FeetBefore = Ground.On(Seat); h.Seated = true; h.Low = 1.16f; w.Cue("bench", Seat, .5f); w.Dog.Visit(Momiji.On(12.55f, -1.75f), Tray); if (Now == Does.Stands) (Now, Ticks) = (Does.Goes, 0); }
    public void Up(ProjectGame w) { if (!Sat) return; var h = w.Hunter; Sat = false; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Momiji.On(12.95f, -2.2f); w.Dog.Leave(); w.Cue("cloth", h.Feet, .4f); }
    /// <summary>She takes the tray and goes in, and the morning is over.</summary>
    public void End() { if (Now == Does.Rests) (Now, Ticks) = (Does.Takes, 0); }
    public bool Over => Now is Does.Stands or Does.Gone;
    /// <summary>The cup that she had in her hand.</summary>
    public void Break(ProjectGame w) { Broke = 0; var at = Fell; w.Hush(); w.Cue("cup-break", at); }

    public IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Sat && Now is not (Does.Takes or Does.Leaves or Does.Gone)) yield return new("meal.sit", Seat + new Vector3(0, High, 0), "Sit down", Sit) { Reach = 2.4f };
        if (Now != Does.Rests || Ticks < 70 || !Sat || Bite < Bitten) yield break;
        if (Bites < Bowls) yield return new("meal.eat", Tray + new Vector3(0, .12f, 0), "Eat", _ => { Bites++; Bite = 0; }) { Reach = 2 };
        if (Salt < 0 && Bites is > 0 and < Bowls) yield return new("meal.salt", Hers + new Vector3(0, .42f, 0), "Ask for salt", _ => { Salt = 0; w.Facts["otama.salt"] = "1"; }) { Reach = 2.4f };
    }
    /// <summary>Where the words are that end it: at the cup on the tray, and in her face.</summary>
    public (Vector3 Quiet, Vector3 Tell)? Ends => Now == Does.Rests && Ticks > 70 && Bite >= Bitten ? (Tray + new Vector3(0, .12f, 0), Hers + new Vector3(0, .84f, 0)) : null;
    public bool Eaten => Bites >= Bowls;

    // ---------------------------------------------------------------- somebody who plays

    /// <summary>What to look at and what to press, for somebody who takes the time. Null when it is over.</summary>
    public (string Id, Vector3 At)? Next(int pick) => !Sat ? Now is Does.Stands ? ("meal.sit", Seat + new Vector3(0, High, 0)) : null
        : Now != Does.Rests || Ticks < 70 ? ("", Ticks < 400 && Now is Does.Brings or Does.Sets ? Step + new Vector3(0, 1.2f, 0) : Momiji.On(13.4f, 3, .9f)) : Salt == 0 ? ("", Hers + new Vector3(0, .75f, 0)) : Bite < Bitten + 25 ? ("", Tray) : Bites == 1 && Salt < 0 && pick % 2 == 0 ? ("meal.salt", Hers + new Vector3(0, .42f, 0)) : Bites < Bowls ? ("meal.eat", Tray + new Vector3(0, .12f, 0)) : null;

    // ---------------------------------------------------------------- the picture

    private static readonly Vector3 AtRice = new(-.075f, 0, .070f), AtSoup = new(.080f, 0, .066f), AtDish = new(-.02f, 0, -.085f), AtCup = new(.115f, 0, -.075f), AtSalt = new(-.225f, 0, .02f);
    private const float Board = .030f;
    private static readonly House Tray_ = new("tea-tray", (m, _, _) =>
    {
        const float a = .200f, b = .150f; m.Box(Looks.Black, new(a * 2, .012f, b * 2), new Vector3(0, Board - .006f, 0)); foreach (int i in (int[])[-1, 1]) { m.Box(Looks.Red, new(a * 2 + .008f, .024f, .009f), new Vector3(0, Board + .004f, i * b)); m.Box(Looks.Red, new(.009f, .024f, b * 2 + .008f), new Vector3(i * a, Board + .004f, 0)); m.Box(Looks.Black, new(.020f, .022f, b * 1.7f), new Vector3(i * a * .7f, .011f, 0)); }
        // Soup with the green of a leek on it, and four slices of radish that has lain in bran since last winter.
        Things.Put(m, AtSoup + new Vector3(0, Board, 0), 0, q => { Things.Bowl(q, Looks.Red, .056f, .055f); q.Turned(Looks.Water, default, [new(0, .036f), new(.044f, .036f), new(.043f, .032f)], new(.9f, .5f, .25f), 28); for (int i = 0; i < 9; i++) { float t = i * 2.4f, r = .010f + .0033f * i; q.Turned(Looks.Leafy, new(Cos(t) * r, .0365f, Sin(t) * r), [new(.0020f, 0), new(.0030f, .0014f), new(.0044f, 0)], new(1.6f, 2.0f, 1.0f), 10); } });
        Things.Put(m, AtDish + new Vector3(0, Board, 0), 0, q => { q.Turned(Looks.Celadon, default, [new(0, 0), new(.026f, 0), new(.052f, .012f), new(.054f, .015f), new(.028f, .005f), new(0, .004f)]); for (int i = 0; i < 5; i++) q.Turned(Looks.Cake, new(-.022f + i * .011f, .009f + .003f * i, .004f * (i % 2)), [new(0, .0022f), new(.0165f, .0022f), new(.0185f, 0), new(.0165f, -.0022f), new(0, -.0022f)], new(1.05f, .62f, .06f), 24, Quaternion.CreateFromYawPitchRoll(i * .2f, .10f, .55f)); });
    }, .4f), Cup_ = new("tea-cup", (m, _, _) => { m.Turned(Looks.Jar, default, [new(0, 0), new(.022f, 0), new(.030f, .012f), new(.033f, .040f), new(.034f, .068f), new(.031f, .068f), new(.029f, .040f), new(.020f, .010f), new(0, .008f)], null, 32); m.Turned(Looks.Water, default, [new(0, .054f), new(.030f, .054f), new(.029f, .050f)], new(.8f, .75f, .3f), 24); }, .2f),
    // A little heap on a dish as large as a coin, as it stands beside a door.
    Salt_ = new("tea-salt", (m, _, _) => { m.Turned(Looks.Black, default, [new(0, .002f), new(.018f, 0), new(.034f, .008f), new(.035f, .011f), new(.020f, .005f), new(0, .004f)], null, 28); m.Sheet(Looks.Cake, (u, v) => { float t = u * Tau, r = .023f * v; return new(Cos(t) * r, .005f + .046f * (1 - v) * (1 - .15f * Sin(v * PI)) + .0009f * Maker.Wave(Cos(t) * r * 900, Sin(t) * r * 900, 771), Sin(t) * r); }, 40, 20, Vector3.UnitY, (u, v) => new(u * .1f, v * .04f), (u, v) => new(1.35f, 1.35f, 1.4f, 1)); }, .2f),
    Shards_ = new("tea-shards", (m, _, _) => { for (int i = 0; i < 11; i++) { float turn = i * 2.4f, r = .02f + .013f * i * Maker.Dice(i, 772), wide = .35f + .5f * Maker.Dice(i, 773), high = .024f + .036f * Maker.Dice(i, 774); var was = m.At; m.At = Matrix4x4.CreateRotationZ(1.2f + .5f * Maker.Dice(i, 775)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Cos(turn) * r, .012f, Sin(turn) * r) * was; foreach (float o in (float[])[0, .003f]) m.Sheet(Looks.Bowl, (u, v) => { float t = (u - .5f) * wide * 2; return new Vector3(Sin(t) * (.033f - o), (v - .5f) * high * (1 + .5f * Sin(u * 7 + i)), Cos(t) * (.033f - o) - .033f); }, 8, 4, o == 0 ? Vector3.UnitZ : -Vector3.UnitZ, (u, v) => new(u * .05f, v * .04f)); m.At = was; } m.Sheet(Looks.Floor, (u, v) => { float t = u * Tau, r = v * (.085f + .022f * Sin(t * 3) + .012f * Sin(t * 5 + 1)); return new(Cos(t) * r, .0016f - .0022f * v * v, Sin(t) * r); }, 40, 6, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (u, v) => new(.30f, .24f, .20f, 1)); }, .4f);
    private static readonly House Eel_ = new("tea-eel", (m, _, _) =>
    {
        // Split, on two skewers, and dark from the coals.
        m.Turned(Looks.Black, default, [new(0, .002f), new(.030f, 0), new(.046f, .007f), new(.048f, .010f), new(.028f, .005f), new(0, .004f)], null, 28);
        for (int i = 0; i < 3; i++) { float x = (i - 1) * .023f; m.Sheet(Looks.Clay, (u, v) => new(x + (v - .5f) * .020f, .012f + .0045f * Sin(v * PI) + .0012f * Sin(u * 40 + i), (u - .5f) * .058f), 30, 8, Vector3.UnitY, (u, v) => new(u * .06f, v * .02f), (u, v) => new(new Vector3(.62f, .27f, .09f) * (.55f + .6f * Maker.Wave(u * 9, v * 5 + i * 7, 797)), 1)); }
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Bamboo, [new(-.052f, .0135f, s * .014f), new(.050f, .0135f, s * .014f)], _ => .0014f, new(.9f, .8f, .6f), 6, null, 0, true);
    }, .2f);
    private static readonly House[] Rice_ = [.. Enumerable.Range(0, Bowls + 1).Select(i => new House("tea-rice" + i, (m, _, _) => Rice(m, i), .2f))];
    private static readonly Lazy<Mesh[]>[] Near = [.. Enumerable.Range(0, Bowls + 1).Select(i => new Lazy<Mesh[]>(() => { var m = new Maker(); Rice(m, i); return m.Done(); }))];
    private static readonly Lazy<Mesh[]> Stick = new(() => { var m = new Maker(); m.Tube(Looks.Hinoki, [new(0, -.085f, 0), new(0, .04f, 0), new(0, .175f, 0)], t => .0036f - .0018f * t, new(.50f, .20f, .15f), 8, null, 0, true); return m.Done(); }), Lump = new(() => { var m = new Maker(); Grains(m, .010f, .004f, .009f, 12, 9); return m.Done(); });
    internal static House[] Shown => [Rice_[0], Rice_[1]];
    private static void Rice(Maker m, int gone)
    {
        Things.Bowl(m, Looks.Jar, .060f, .058f); if (gone >= Bowls) { Grains(m, .026f, .012f, .002f, 9, 3); return; } float level = gone switch { 0 => .046f, 1 => .036f, _ => .024f }, r = gone switch { 0 => .056f, 1 => .050f, _ => .042f }, heap = gone == 0 ? .030f : .008f;
        m.Turned(Looks.Cake, default, [new(0, level + heap * .85f), new(r * .5f, level + heap * .62f), new(r * .85f, level + heap * .15f), new(r, level - .003f)], new(1.0f, .97f, .90f), 28); Grains(m, r, level, heap, 130, gone);
    }
    // A heap with some larger grains on it, for one looks at it from very near.
    private static void Grains(Maker m, float r, float level, float heap, int count, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            float t = i * 2.39996f, far = Sqrt((i + .5f) / count) * .97f; var at = new Vector3(Cos(t) * r * far, level - .0007f + heap * (1 - far * far) * (.95f + .1f * Maker.Dice(i, (uint)(776 + seed))), Sin(t) * r * far); float turn = Maker.Dice(i, (uint)(780 + seed)) * Tau, lean = (Maker.Dice(i, (uint)(784 + seed)) - .5f) * .9f; var way = new Vector3(Cos(turn) * Cos(lean), Sin(lean), Sin(turn) * Cos(lean));
            m.Tube(Looks.Cake, [at - way * .0050f, at - way * .0030f, at + way * .0030f, at + way * .0050f], v => .0031f * Sqrt(MathF.Max(.06f, 1 - (2 * v - 1) * (2 * v - 1))), new Vector3(1.10f, 1.04f, .90f) * (.86f + .2f * Maker.Dice(i, (uint)(788 + seed))), 5);
        }
    }
    private static Matrix4x4 Along => Matrix4x4.CreateRotationY(Atan2(Out.X, Out.Z));
    private static Matrix4x4 On(Vector3 at, Vector3 on) => Matrix4x4.CreateTranslation(at) * Along * Matrix4x4.CreateTranslation(on);
    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));

    public void Draw(ProjectGame w, Canvas canvas, Wake.Guest she)
    {
        if (Now is Does.Stands or Does.Goes or Does.Within or Does.Gone || !canvas.Sees(Tray, 6, 40)) return;
        var at = On(default, Tray); if (she.Holds) { if (!Folk.People.Has("otama")) return; at = Matrix4x4.CreateTranslation(0, -.004f, .055f) * Folk.People.Held("otama"); }
        Tray_.Draw(canvas, at); var up = new Vector3(0, Board, 0); void Put(House what, Vector3 on) => what.Draw(canvas, Matrix4x4.CreateTranslation(on + up) * at);
        Put(Cup_, AtCup); if (w.Fact("trap.eel") == "mine") Put(Eel_, new(-.130f, 0, -.085f)); if (!InHand(canvas.Blend)) Put(Rice_[Math.Min(Bites, Bowls)], AtRice); if (Salt > 0) { var salt = AtSalt - up + new Vector3(0, -.001f, 0); if (she.Holds || Now != Does.Rests) salt = new(-.12f, 0, -.09f); Put(Salt_, salt); }
        if (Broke >= 0) Shards_.Draw(canvas, On(default, Fell));
    }

    private bool InHand(float blend) => Sat && Bite + blend < Bitten - 6;
    /// <summary>Your own hands: the bowl in the left, two sticks in the right. True when there is nothing else in them.</summary>
    public bool Hands(Canvas canvas, Limbs limbs, in Matrix4x4 eyes)
    {
        if (!Sat) return false; float t = Bite + canvas.Blend; if (t >= Bitten) return true;
        // The bowl comes from the tray before the breast, the sticks go into it and to the mouth, and it goes back.
        float holds = Ease(0, 22, t) * (1 - Ease(80, Bitten - 4, t)), mouth = Ease(38, 52, t) * (1 - Ease(58, 72, t)), dips = Ease(20, 34, t) * (1 - Ease(36, 44, t));
        var bowl = Vector3.Lerp(new(-.42f, -.62f, -.34f), new(-.045f, -.255f + .030f * mouth, -.355f + .02f * mouth), holds); var tilt = Matrix4x4.CreateRotationX(.10f + .22f * mouth) * Matrix4x4.CreateRotationZ(-.06f); var eyes_ = eyes;
        void Add(Mesh[] parts, Matrix4x4 at, string id) { foreach (var mesh in parts) canvas.Scene.Batches.Add(new(mesh, [new(at * eyes_, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = id }); }
        Add(Near[Math.Min(t < 40 ? Bites - 1 : Bites, Bowls)].Value, tilt * Matrix4x4.CreateTranslation(bowl), "bowl");
        // The palm is under the bowl, and the thumb at its rim.
        var under = bowl + new Vector3(-.004f, -.004f, .012f); limbs.Hand = (new Vector3(-under.X, under.Y, under.Z), Limbs.Facing(new(-.42f, .10f, -1), new(.10f, -1, -.10f)), Cupped, 1);
        var tip = Vector3.Lerp(Vector3.Lerp(new(.30f, -.60f, -.30f), bowl + new Vector3(.030f, .105f, .010f), holds), Vector3.Lerp(bowl + new Vector3(.006f, .062f - .012f * dips, 0), new(.004f, -.110f, -.205f), mouth), Math.Clamp(Ease(16, 30, t) * holds, 0, 1));
        var way = Vector3.Normalize(Vector3.Lerp(new Vector3(-.62f, -.62f, -.18f), new Vector3(-.80f, .05f, .42f), mouth)); var on = tip - way * .150f; var (hand, turn, curl) = Limbs.Around(on, way, new(.55f, .80f, .30f), .0066f); limbs.Right = (hand, turn, curl, 1); limbs.Bare = true;
        var across = Vector3.Normalize(Vector3.Cross(way, new(.55f, .80f, .30f))); foreach (int s in (int[])[-1, 1]) Add(Stick.Value, Canvas.Upright(Vector3.Normalize(way - across * (s * .016f))) * Matrix4x4.CreateTranslation(on + across * (s * .0042f)), "sticks");
        if (t is > 34 and < 57) Add(Lump.Value, Matrix4x4.CreateTranslation(tip), "lump");
        limbs.Twist = 0; limbs.Shoulders = new(0, -.235f, .10f); limbs.Wring = 0; limbs.Off = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); limbs.Right = null; limbs.Bare = false; limbs.Hand = null; return true;
    }
    private static readonly float[] Cupped = [.16f, -.12f, .22f, .10f, .28f, .36f, .22f, .30f, .40f, .26f, .32f, .42f, .28f, .34f, .44f, .30f, .32f];
}
