using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Great;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Hot water comes up in the snow above Yunomori, and nine monkeys have found it before anybody else. Whoever comes slowly may sit down with them, and it warms and heals. One combs your hair. A young one looks at your purse: it cannot
/// bear to be looked at, so whoever keeps an eye on it keeps the purse too. If it has it, it does what you do. Crouch, and it puts both hands on the ground as you do, and the purse with them. Come upright, and it throws it into the water.
/// Whoever cuts sits alone afterwards.
/// Facts: "astray.monkeys" is stared, back or pool. "monkeys.has" is how much is in the purse that the young one holds, "monkeys.lies" how many handfuls lie in the pool, and "monkeys.each" how much one of them is.
/// </summary>
internal sealed class Monkeys
{
    private static readonly ConditionalWeakTable<ProjectGame, Monkeys> Games = [];
    public static Monkeys Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    // ---------------------------------------------------------------- the pool. It looks east, to the road.

    private const float Base = 15.02f, Wide = 2.25f, Deep = 1.75f, Floor = -.44f, Water = -.02f;
    private static readonly Vector3 Middle = new(-1624, Base, -145);
    /// <summary>Where the hot water stands, for the ear.</summary>
    internal static Vector3 Pool => Middle; internal static Vector3 Beyond => On(0, 1.2f, -7); internal static Vector3 Stone => On(Rock.X, Rock.Y + .3f, Rock.Z);
    private static readonly Matrix4x4 Its = Matrix4x4.CreateRotationY(MathF.PI / 2 - .035f) * Matrix4x4.CreateTranslation(Middle), Back = Invert(Its);
    private static Matrix4x4 Invert(Matrix4x4 m) { Matrix4x4.Invert(m, out var i); return i; }
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Its);
    private static Vector3 In(Vector3 p) => Vector3.Transform(p, Back);
    private static float Edge(float a) => 1 + .09f * MathF.Sin(a * 3 + .6f) + .05f * MathF.Sin(a * 5 + 2);
    /// <summary>Metres from the edge of the water, below zero in it.</summary>
    private static float Off(float x, float z) { float a = MathF.Atan2(z / Deep, x / Wide), r = MathF.Sqrt(x * x / Wide / Wide + z * z / Deep / Deep); return (r - Edge(a)) * (Wide + Deep) / 2; }
    private static Vector2 Rim(float a, float out_ = 0) => new(MathF.Cos(a) * (Wide * Edge(a) + out_), MathF.Sin(a) * (Deep * Edge(a) + out_));
    public static float Dig(float x, float z, float land)
    {
        float dx = x - Middle.X, dz = z - Middle.Z; if (dx * dx + dz * dz > 64) return land; var p = In(new(x, Base, z)); float off = Off(p.X, p.Z); if (off < 0) return Base + Floor * Easing.Smooth(MathF.Min(1, -off / .45f)); return Mix(Base, land, Easing.Smooth(Math.Clamp((off - 1.3f) / 3.2f, 0, 1)));
    }
    public static bool Warm(ProjectGame w, Vector3 at) { if (Far(at, Middle) > 6) return false; var p = In(at); return Off(p.X, p.Z) < 1.1f; }
    private static float High(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - Base; }

    private static Vector3 Seat => On(.05f, Floor, 1.02f); private static readonly Vector3 Rock = new(1.98f, .33f, -1.42f), Throne = new(-.55f, .62f, -2.18f), Slab = new(-2.72f, .20f, .62f);

    // ---------------------------------------------------------------- the monkeys

    private enum Does { Soaks, Combs, Holds, Watches, Stands, Mocks }
    private sealed class Ape
    {
        public readonly SatoriMotion Body = new(MacaqueBody.Body); public SatoriPose Pose = Sitting; public Vector3 At, Before, Home, Goal; public float Yaw, YawBefore, Size, Phase, Pace; public Does Act, Own; public bool Gone, Begun; public float Wet; public readonly MacaqueLook Look = new();
        public Matrix4x4 Place(float t) { float turn = Yaw - YawBefore; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; return Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(YawBefore + turn * t) * Matrix4x4.CreateTranslation(Vector3.Lerp(Before, At, t)); }
    }
    private const int Old = 0, Comber = 1, Thief = 2;
    private readonly Ape[] _all = [
        One(Throne, Does.Watches, 1.12f), One(new(1.30f, 0, -.15f), Does.Soaks, .98f), One(new(1.45f, 0, .72f), Does.Soaks, .74f), One(new(-1.18f, 0, -.22f), Does.Soaks, 1.14f), One(new(-.40f, 0, -.72f), Does.Soaks, 1.0f), One(new(.55f, 0, -.52f), Does.Soaks, 1.10f),
        One(new(-1.55f, 0, .42f), Does.Soaks, .66f), One(Slab + new Vector3(.30f, 0, .06f), Does.Combs, 1), One(Slab + new Vector3(-.12f, 0, -.10f), Does.Holds, .90f)];
    private static Ape One(Vector3 home, Does act, float size) => new() { Home = home, Goal = home, At = home, Before = home, Act = act, Own = act, Size = MacaqueBody.Size * size };

    private int _sat = -1, _fear, _stare, _stared, _near, _took = -1; private Vector3 _stood; private float _down; private bool _begun;
    public bool Sits => _sat >= 0; public bool Frightened => _fear > 0;
    /// <summary>Where one of them is, for tests.</summary>
    public Vector3 Where(int i) => On(_all[i].At.X, _all[i].At.Y, _all[i].At.Z);
    internal static bool Has(ProjectGame w) => w.Fact("monkeys.has") != "";
    private static int Lies(ProjectGame w) => int.TryParse(w.Fact("monkeys.lies"), out int n) ? n : 0;

    /// <summary>What it stands or sits on at a point, seen from the middle of the pool.</summary>
    private static float Under(Ape a)
    {
        foreach (var stone in (ReadOnlySpan<Vector3>)[Rock, Throne, Slab]) if (MathF.Abs(a.At.X - stone.X) + MathF.Abs(a.At.Z - stone.Z) < .55f) return stone.Y;
        float off = Off(a.At.X, a.At.Z); return off < 0 ? Mix(0, a.Act == Does.Soaks && a.Pace < .05f ? -.22f : -.20f, MathF.Min(1, -off / .3f)) : off < .75f ? .10f : High(a.At.X, a.At.Z);
    }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); float far = Far(w.Hunter.Feet, Middle); if (far > 95 && n._begun) { if (n._fear > 0) n._fear = Math.Max(0, n._fear - 4); return; }
        n._begun = true; n.Rest(w); n.Troop(w, far);
    }

    // ---------------------------------------------------------------- in the water

    private const int Combs = 260, Comes = 760, Near = 150, Takes = 330;
    private void Rest(ProjectGame w)
    {
        if (_sat < 0) return; var h = w.Hunter; if (_sat++ == 0) { h.Seated = true; h.Low = .90f; h.Face(On(0, .35f, -1.6f)); w.Cue("splash", Seat, .35f); w.Cue("cloth", Seat, .5f); }
        h.Feet = h.FeetBefore = Seat; h.Health = MathF.Min(100, h.Health + .030f);
        if (_sat % 330 == 200) w.Cue("water", On(.8f, 0, .3f), .25f); if (_sat > Combs + 200 && _sat % 210 == 60 && _fear == 0) w.Cue("comb", h.Eyes, .35f);
        if (w.Rival != null || _sat > 50 && h.Wants) { _sat = -1; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = _stood; w.Cue("splash", Seat, .4f); }
    }

    private void Scare(ProjectGame w)
    {
        if (_fear <= 0) { w.Cue("monkey-cry", On(0, .4f, 0), 1); w.Cue("splash", On(-.5f, 0, 0), .8f); if (Has(w)) Throws(w); } _fear = 60 * 150;
    }
    /// <summary>The purse opens in the air. Three handfuls of four can be found again.</summary>
    private void Throws(ProjectGame w)
    {
        int has = int.TryParse(w.Fact("monkeys.has"), out int m) ? m : 0; w.Facts.Remove("monkeys.has"); w.Facts["astray.monkeys"] = "pool"; w.Cue("splash", On(.4f, 0, -.3f), .45f); w.Cue("monkey-cry", _all[Thief].At is var p ? On(p.X, p.Y + .4f, p.Z) : Middle, .8f); _took = -1;
        if (has >= 4) { w.Facts["monkeys.lies"] = "3"; w.Facts["monkeys.each"] = (has / 4).ToString(); w.Cue("bell", On(.4f, 0, -.3f), .3f); } else if (has > 0) { w.Facts["monkeys.lies"] = "1"; w.Facts["monkeys.each"] = has.ToString(); }
    }

    private void Troop(ProjectGame w, float far)
    {
        var h = w.Hunter; var you = In(h.Feet); var eyes = In(h.Eyes); float speed = Roadside.Speed(w); bool cuts = h.Act is Blade.Act.Draw or Blade.Act.Cut || w.Rival != null;
        if (far < 9 && (cuts || speed > 4.2f && !Sits) || far < 22 && cuts && w.Rival != null) Scare(w); else if (_fear > 0) _fear = Math.Max(0, _fear - (Sits ? 8 : 1)); // Whoever sits in the water and does nothing is soon forgiven.
        var thief = _all[Thief]; var comber = _all[Comber]; bool ended = w.Fact("astray.monkeys") != "", has = Has(w);

        // The one who combs comes when you have sat for a while, and goes back when you get up.
        bool combs = Sits && _sat > Combs; comber.Goal = combs ? new(.37f, 0, .72f) : comber.Home; comber.Act = combs ? Does.Combs : Does.Soaks;

        // The young one.
        if (has) { thief.Goal = Rock; thief.Act = Does.Mocks; Mocks(w, you, speed); }
        else
        {
            bool comes = Sits && !ended && _stared < 2 && _sat > Comes + _stare; thief.Goal = comes ? new(-.42f, 0, .46f) : Sits && ended ? new(-.55f, 0, .55f) : thief.Home; thief.Act = comes ? Does.Stands : Does.Soaks; _took = -1; _down = 0;
            if (!comes || Far(thief.At, thief.Goal) > .12f) _near = 0;
            else if (_fear == 0)
            {
                var to = Unit(Vector3.Transform(thief.Body.Now[SatoriBones.Skull].Translation, thief.Place(1) * Its) - h.Eyes); bool sees = Dot(to, h.Sight) > .93f; _near++;
                // Nobody likes to be watched with his hand in somebody else's sleeve.
                if (_near > 40 && sees) { _looked++; if (_looked == 45) w.Cue("monkey", h.Eyes, .5f); if (_looked > 100) { _looked = 0; _stared++; _stare = _sat - Comes + 620; if (_stared == 2) w.Facts["astray.monkeys"] = "stared"; } } else _looked = Math.Max(0, _looked - 1);
                if (_near == Near) w.Cue("sniff", h.Eyes, .3f);
                if (_near > Takes && _looked < 20) { int mon = Math.Max(0, Tale.Town.Mon(w)); w.Facts["monkeys.has"] = mon.ToString(); if (mon > 0) w.Facts["mon"] = "0"; _took = 0; w.Cue("cloth", h.Eyes, .7f); w.Cue("bell", h.Eyes, .16f); w.Cue("monkey", On(thief.At.X, .3f, thief.At.Z), .6f); }
            }
        }
        if (_took >= 0) _took++;

        for (int i = 0; i < _all.Length; i++) Step(w, _all[i], i, you, eyes, far);
    }
    private int _looked;

    /// <summary>It does what you do. That is all it knows, and all it takes to get the purse back.</summary>
    private void Mocks(ProjectGame w, Vector3 you, float speed)
    {
        var h = w.Hunter; var thief = _all[Thief]; if (Far(thief.At, Rock) > .1f) { _down = 0; return; } float gap = Far(you, Rock); bool low = h.Crouched && !h.Guarding;
        _down = Math.Clamp(_down + (low ? .012f : -.035f), 0, 1); if (_took > 0 && _took % 460 == 200) w.Cue("monkey", On(Rock.X, Rock.Y + .3f, Rock.Z), .5f);
        if (_fear == 0 && !Sits && (gap < 2.5f && !low || gap < 4.5f && speed > 2.7f)) { Throws(w); thief.Goal = Throne + new Vector3(.45f, 0, .1f); }
    }

    private void Step(ProjectGame w, Ape a, int i, Vector3 you, Vector3 eyes, float far)
    {
        a.Before = a.At; a.YawBefore = a.Yaw; float t = w.Tick / 60f + i * 1.7f; bool runs = _fear > 0; var goal = a.Goal;
        if (runs) { var out_ = Flat(a.Home); if (Length(out_) < .3f || Dot(Unit(out_), Unit(Flat(you))) > .3f) out_ = new(-1, 0, (i % 3) - 1); goal = Scale(Unit(out_), 26); }
        // Away, one does not see them until it has been quiet for a long time and nobody stands there.
        if (a.Gone) { if (!runs && (far > 14 || Sits)) { a.Gone = false; a.At = a.Before = a.Home + Scale(Unit(Flat(a.Home) + new Vector3(.01f, 0, 0)), 9); } else return; }
        var way = Flat(goal - a.At); float left = Length(way), most = runs ? 4.4f : i == Thief && _took >= 0 ? 1.7f : Off(a.At.X, a.At.Z) < 0 ? .62f : .95f; a.Pace = Mix(a.Pace, left > .05f ? MathF.Min(most, .15f + left * 2.2f) : 0, .15f); if (left > .01f) a.At += Scale(Unit(way), MathF.Min(left, a.Pace / 60)); a.At.Y = Mix(a.At.Y, Under(a), a.Begun ? .16f : 1);
        if (runs && far + Length(a.At) > 24 && Length(a.At) > 21) { a.Gone = true; return; }
        a.Wet = Off(a.At.X, a.At.Z) < 0 ? 1 : a.Begun ? MathF.Max(0, a.Wet - .0006f) : 0;
        a.Phase += a.Pace / 60 / (runs ? 1.1f : .42f);
        var looks = Flat(eyes - a.At); bool minds = i is Old or Comber or Thief || Length(looks) < 3.4f && Wander(t, i) > .35f; Vector3 face = a.Pace > .25f ? way : a.Act switch { Does.Combs when i != Comber => new(-1, 0, -.25f), Does.Holds => new(-.35f, 0, -1), Does.Watches or Does.Stands or Does.Mocks => looks, Does.Combs => looks, _ => minds && Dot(Unit(looks), Unit(Flat(a.At) + new Vector3(0, 0, .01f))) < .2f ? looks : Scale(Flat(a.At), -1) + new Vector3(.3f, 0, .2f) };
        if (Length(face) > .02f) { float want = MathF.Atan2(-face.X, -face.Z), turn = want - a.Yaw; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; a.Yaw += a.Begun ? Math.Clamp(turn, -.09f, .09f) : turn; }
        // Where your eyes are, as it sees them.
        var (sn, cs) = MathF.SinCos(-a.Yaw); var to = eyes - a.At - new Vector3(0, .90f * a.Size, 0); var seen = new Vector3(to.X * cs + to.Z * sn, to.Y, -to.X * sn + to.Z * cs); seen = seen.Z > -.1f ? new(0, 0, -1) : Vector3.Normalize(seen);
        var pose = a.Pace > .12f ? Walk(a.Phase, runs || Off(a.At.X, a.At.Z) > .1f, a.Pace) : Holds(w, a, i, t, minds ? seen : new Vector3(.25f * MathF.Sin(t * .31f), -.12f, -1), Scale(new(to.X * cs + to.Z * sn, to.Y + .90f * a.Size, -to.X * sn + to.Z * cs), 1 / a.Size)); Mien(a, i, runs, doze: a.Pose.Lids < .4f); a.Pose = a.Begun ? SatoriPose.Mix(a.Pose, pose, a.Pace > .12f ? .30f : .11f) : pose; a.Body.Tick(a.Pose, !a.Begun); a.Begun = true;
    }
    /// <summary>What the face says. In the warm water all of them smile a little.</summary>
    private static void Mien(Ape a, int i, bool runs, bool doze)
    {
        var f = a.Body.Want; Array.Clear(f); const int Brow = 0, Lift = 1, Smile = 3, Sulk = 4, Squint = 5, Purse = 6, Bare = 7;
        if (runs) (f[Bare], f[Lift]) = (1, .8f); else if (i == Old) (f[Brow], f[Sulk]) = (.7f, .5f); else if (a.Act == Does.Mocks) (f[Lift], f[Bare]) = (.8f, .45f); else if (a.Act == Does.Stands) (f[Lift], f[Purse]) = (.7f, .6f); else if (a.Act == Does.Combs) (f[Purse], f[Brow]) = (.7f, .35f); else (f[Smile], f[Squint]) = (.55f, doze ? .5f : .15f);
    }
    private static float Wander(float t, int i) => SeededNoise.Value(new Vector2(t * .13f, i * 7.7f), 4501);

    // ---------------------------------------------------------------- how they hold themselves, as large as Satori is

    internal static readonly SatoriPose Sitting = SatoriPose.Squat with { Hips = new(0, .150f, .14f), Waist = new(0, 1, -.12f), Spine = new(0, 1, -.24f), Front = new(0, -.02f, -1), Tilt = 0, Lids = 1, WristL = new(-.17f, .50f, -.34f), WristR = new(.17f, .50f, -.34f), AlongL = new(.1f, -.7f, -.7f), AlongR = new(-.1f, -.7f, -.7f), PalmL = new(.2f, -.6f, .8f), PalmR = new(-.2f, -.6f, .8f), KneeL = new(-.62f, .75f, -1), KneeR = new(.62f, .75f, -1), FootL = new(-.17f, 0, -.16f), FootR = new(.17f, 0, -.16f) },
        Upright = SatoriPose.Stand with { Hips = new(0, .68f, .10f), Waist = new(0, 1, -.16f), Spine = new(0, 1, -.30f), Front = new(0, 0, -1), Tilt = 0, Lids = 1, WristL = new(-.24f, .66f, -.24f), WristR = new(.24f, .66f, -.24f), KneeL = new(-.4f, .1f, -1), KneeR = new(.4f, .1f, -1), FootL = new(-.13f, 0, -.02f), FootR = new(.13f, 0, -.02f), TurnL = .3f, TurnR = .3f };

    private SatoriPose Holds(ProjectGame w, Ape a, int i, float t, Vector3 seen, Vector3 hair)
    {
        var p = Sitting; p.Mouth = 0; p.Lids = 1; p.Front = seen; p.Tilt = .10f * MathF.Sin(t * .4f); float S(float every, float off = 0) => MathF.Sin(t * every + off);
        switch (a.Act)
        {
            // Up to the shoulders in it, with a face that is red from the heat, and eyes that fall shut.
            case Does.Soaks:
                float doze = Math.Clamp(Wander(t, i + 20) * 2.6f - .8f, 0, 1); p.Lids = 1 - .92f * doze; p.Front = Vector3.Lerp(seen, new(.1f, -.42f + .05f * S(.7f), -1), doze); p.Tilt = .20f * doze * S(.2f); p.Waist = new(.04f * S(.33f), 1, -.10f); p.Spine = new(.05f * S(.33f), 1, -.22f);
                p.WristL = new(-.20f, .40f, -.38f); p.WristR = new(.20f, .40f, -.38f); return p;
            // Both hands in the hair of somebody, one parts it and the other one finds something, and that goes into the mouth.
            case Does.Combs:
                float bite = Math.Clamp(S(.62f) * 6 - 4.6f, 0, 1), pick = S(5.2f); bool mine = i == Comber; float up = mine ? .34f : 0; if (mine) { p.Hips = new(0, .44f, .10f); p.Waist = new(0, 1, -.20f); p.Spine = new(0, 1, -.34f); } else p.Spine = new(0, 1, -.40f);
                p.Front = mine ? Vector3.Normalize(new Vector3(.05f * S(.8f), .04f + .06f * S(.5f), -1)) : new(.06f * S(.9f), -.34f, -1); p.Tilt = .16f * S(.9f); p.WristL = new(-.10f + .02f * S(1.3f), .80f + up + .025f * S(1.7f), -.52f); var finds = new Vector3(.09f + .02f * S(2.1f), .82f + up + .030f * pick, -.52f - .02f * pick); p.WristR = Vector3.Lerp(finds, new(.05f, .84f + up * .85f, -.26f), bite);
                p.AlongL = new(.3f, .25f, -1); p.AlongR = Vector3.Lerp(new(-.3f, .25f, -1), new(-.5f, .6f, .2f), bite); p.PalmL = new(.5f, -.8f, 0); p.PalmR = new(-.5f, -.8f, .1f); p.CurlL = .35f; p.CurlR = .55f + .25f * pick; p.Mouth = .25f * bite * (.5f + .5f * S(14));
                // Yours is above your eyes, so one sees two sleeves of wet fur and now and then a thumb.
                if (mine) { p.WristL = hair + new Vector3(-.22f + .03f * S(1.3f), .10f + .03f * S(1.7f), .16f); p.WristR = Vector3.Lerp(hair + new Vector3(.16f + .03f * S(2.1f), .14f + .05f * pick, .14f), new(.05f, 1.02f, -.40f), bite); p.ElbowL = new(-1, -.9f, .1f); p.ElbowR = new(1, -.9f, .1f); p.Spine = new(0, 1, -.30f); }
                return p;
            case Does.Holds: p.Front = new(0, -.75f, -1); p.Tilt = .32f + .05f * S(.5f); p.Lids = .12f; p.Spine = new(.10f, 1, -.80f); p.WristL = new(-.16f, .42f, -.30f); p.WristR = new(.18f, .40f, -.28f); return p;
            // The old one. It has seen many who came for the water.
            case Does.Watches: p.Hips = new(0, .128f, .17f); p.Waist = new(0, 1, -.16f); p.Spine = new(0, 1, -.30f); p.WristL = new(-.25f, .40f, -.34f); p.WristR = new(.25f, .40f, -.34f); p.AlongL = new(0, -.75f, -.7f); p.AlongR = new(0, -.75f, -.7f); p.PalmL = p.PalmR = new(0, -.6f, .8f); p.CurlL = p.CurlR = .30f; p.Lids = .62f; p.Tilt = 0; return p;
            // It looks into your face from very near, first with the head on one side and then on the other, and one hand goes its own way.
            case Does.Stands: float reach = Easing.Smooth(Math.Clamp((_near - Near) / 120f, 0, 1)) * (1 - Math.Clamp(_looked / 50f, 0, 1)); p.Hips = new(0, .50f, .10f); p.Waist = new(0, 1, -.20f); p.Spine = new(0, 1, -.36f); p.Tilt = .42f * S(1.5f) * (1 - reach); if (_looked > 40) { p.Front = new(1, .25f, -.5f); p.Tilt = 0; } else if (reach > .5f) p.Front = new(-.55f, .1f, -1);
                p.WristL = new(-.17f, .72f, -.26f); p.WristR = Vector3.Lerp(new(.17f, .72f, -.26f), new(.20f, .55f, -.62f), reach); p.AlongR = new(-.1f, -.1f, -1); p.PalmR = new(0, -1, 0); p.CurlR = .4f; return p;
            default: return Mirrors(w, t, seen);
        }
    }

    private SatoriPose Mirrors(ProjectGame w, float t, Vector3 seen)
    {
        var h = w.Hunter; float S(float every) => MathF.Sin(t * every); var p = Upright; p.Lids = 1; p.Front = seen; p.Tilt = .18f * S(.9f); p.Hips = new(0, .70f, .07f); p.Waist = new(0, 1, -.08f); p.Spine = new(0, 1, -.26f);
        // The purse in both hands, before the belly.
        p.WristL = new(-.07f, .72f + .02f * S(3), -.33f); p.WristR = new(.07f, .72f + .02f * S(3), -.33f); p.AlongL = new(.5f, .15f, -1); p.AlongR = new(-.5f, .15f, -1); p.PalmL = new(.9f, .3f, .2f); p.PalmR = new(-.9f, .3f, .2f); p.CurlL = p.CurlR = .5f;
        if (h.Guarding) { p.WristL = new(-.06f, 1.42f, -.34f); p.WristR = new(.06f, 1.42f, -.34f); p.AlongL = p.AlongR = new(0, 1, -.3f); }
        else if (Sits) { var q = Sitting; q.Lids = 1; q.Front = new(.1f * S(.7f), -.55f, -1); q.WristL = new(-.07f, .56f + .03f * S(4), -.30f); q.WristR = new(.07f, .56f - .03f * S(4), -.30f); q.CurlL = q.CurlR = .5f; return q; }
        float d = Easing.Smooth(_down); if (d <= 0) return p; var low = Sitting; low.Lids = 1; low.Mouth = 0; low.Front = seen; low.Tilt = .12f * S(.9f); low.Waist = new(0, 1, -.55f); low.Spine = new(0, 1, -.95f); low.WristL = new(-.17f, .09f, -.46f); low.WristR = new(.17f, .09f, -.46f); low.AlongL = low.AlongR = new(0, -.35f, -1); low.PalmL = low.PalmR = new(0, -1, .2f); low.CurlL = low.CurlR = .08f; return SatoriPose.Mix(p, low, d);
    }
    internal static SatoriPose Walk(float phase, bool land, float pace)
    {
        float a = phase * MathF.Tau, l = MathF.Sin(a), up = MathF.Cos(a); var p = Upright; p.Lids = 1; p.Mouth = 0; p.Tilt = .05f * l;
        if (!land)
        {
            // Through the water it goes upright, with its arms held out of it.
            p.Hips = new(.03f * l, .72f, .06f); p.Waist = new(.05f * l, 1, -.14f); p.Spine = new(.07f * l, 1, -.30f); p.Front = new(0, -.10f, -1); p.WristL = new(-.30f, .96f + .03f * up, -.22f); p.WristR = new(.30f, .96f - .03f * up, -.22f); p.AlongL = new(-.4f, .2f, -1); p.AlongR = new(.4f, .2f, -1); p.PalmL = p.PalmR = new(0, -1, 0); p.CurlL = p.CurlR = .2f;
            p.FootL = new(-.12f, .06f * MathF.Max(0, up), .02f - .16f * l); p.FootR = new(.12f, .06f * MathF.Max(0, -up), .02f + .16f * l); return p;
        }
        // On all fours: a hand and the foot across from it together, and in flight both hands and then both feet.
        float leap = Math.Clamp((pace - 1.8f) / 1.6f, 0, 1), b = Mix(l, -l, leap), reach = Mix(.20f, .34f, leap); p.Hips = new(0, .60f + .07f * leap * up, .30f); p.Waist = new(0, .42f - .20f * leap * l, -1); p.Spine = new(0, .20f + .24f * leap * l, -1); p.Front = new(0, -.18f, -1); p.CurlL = p.CurlR = .15f; p.PalmL = p.PalmR = new(0, -.9f, .4f); p.AlongL = p.AlongR = new(0, -.5f, -1); p.ElbowL = new(-.3f, 0, 1); p.ElbowR = new(.3f, 0, 1);
        p.WristL = new(-.15f, .09f + .12f * MathF.Max(0, up), -.48f - reach * l); p.WristR = new(.15f, .09f + .12f * MathF.Max(0, Mix(-up, up, leap)), -.48f + reach * b); p.FootL = new(-.13f, .12f * MathF.Max(0, -up), .22f + reach * l); p.FootR = new(.13f, .12f * MathF.Max(0, Mix(up, -up, leap)), .22f - reach * b); p.KneeL = new(-.5f, .2f, -1); p.KneeR = new(.5f, .2f, -1); return p;
    }

    // ---------------------------------------------------------------- what the hands can do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, Middle) > 6) yield break; var n = Of(w);
        if (!n.Sits && w.Rival == null) yield return new("monkeys.sit", On(.05f, .05f, 1.55f), "Sit down in the water", g => { var m = Of(g); (m._sat, m._stood, m._stare, m._near, m._looked) = (0, On(.1f, 0, 2.75f) is var p ? Ground.On(p) : default, 0, 0, 0); }) { Reach = 2.5f };
        if (Has(w) && n._down > .85f) yield return new("monkeys.purse", On(Rock.X - .22f, Rock.Y + .06f, Rock.Z + .20f), "Take the purse", g =>
        {
            int has = int.TryParse(g.Fact("monkeys.has"), out int m) ? m : 0; g.Facts.Remove("monkeys.has"); g.Facts["astray.monkeys"] = "back"; g.Cue("cloth", On(Rock.X, .4f, Rock.Z), .6f); if (has > 0) Tale.Town.Pay(g, has); else { g.Charms++; g.Cue("paper", On(Rock.X, .4f, Rock.Z), .6f); g.Tell("There was nothing in it before.", 240); }
        }) { Reach = 2.0f };
        int left = Lies(w); for (int i = 0; i < left; i++) { int k = i; yield return new("monkeys.coins" + k, Coins(k), "Reach into the water", g => { int one = int.TryParse(g.Fact("monkeys.each"), out int e) ? e : 0; g.Facts["monkeys.lies"] = (Lies(g) - 1).ToString(); g.Cue("splash", Coins(k), .3f); Tale.Town.Pay(g, one); }) { Reach = 2.4f }; }
    }
    private static Vector3 Coins(int k) => k switch { 0 => On(1.25f, Water, .55f), 1 => On(-.95f, Water, .75f), _ => On(.85f, Water, -.85f) };

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 4601 + row);
    private static readonly Look Gravel = new("fieldstone", new Wear(.3f, .3f, .1f, .8f) { Tint = new(.34f, .32f, .30f, 1) }, .45f, true), Indigo = new("lacquer", default) { Plain = new(new(.030f, .040f, .085f, 1), 0, .9f) }, Red = new("lacquer", default) { Plain = new(new(.52f, .050f, .035f, 1), 0, .75f) };
    private static readonly House Set_ = new("monkey-pool", (m, fine, _) =>
    {
        Few.Steps(m);
        // The warmth keeps a ring of wet gravel free of snow, wider to the side where the water runs off.
        m.Sheet(Gravel, (u, v) => { float a = u * MathF.Tau; var q = Rim(a, Mix(-.25f, .62f + .30f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 71) + .12f * Maker.Wave(MathF.Cos(a) * 7, MathF.Sin(a) * 7, 72), v)); return new(q.X, High(q.X, q.Y) + .035f + .02f * Maker.Wave(q.X * 4, q.Y * 4, 73) - .06f * v * v, q.Y); }, 60, 6, Vector3.UnitY, (u, v) => { var q = Rim(u * MathF.Tau, v); return q; }, null, (_, _, n) => Snow.Aside(n));
        const int many = 21; for (int i = 0; i < many; i++)
        {
            float a = (i + .5f * (Dice(i, 1) - .5f)) * MathF.Tau / many, back = -MathF.Sin(a), big = .40f + .34f * Dice(i, 2), tall = .26f + .22f * MathF.Pow(Dice(i, 3), 2) + .16f * MathF.Max(0, back); if (MathF.Abs(a - MathF.PI / 2) < .28f) continue; var at = Rim(a, .16f + .08f * Dice(i, 4));
            m.Stone(BathYard.Wet, new(at.X, .02f + tall * .10f, at.Y), new(big, tall, big * (.7f + .3f * Dice(i, 5))), -a + MathF.PI / 2, .7f, null, 30); if (Dice(i, 6) > .35f) { var q = Rim(a + .13f, .50f + .25f * Dice(i, 7)); m.Stone(BathYard.Wet, new(q.X, High(q.X, q.Y) + .03f, q.Y), new Vector3(.24f, .15f, .20f) * (.6f + .7f * Dice(i, 8)), i, .6f, null, 18); }
        }
        // Three that are large enough to sit on, and one flat one at the side from which one comes.
        m.Stone(Looks.Field, new(Rock.X, .04f, Rock.Z), new(.92f, .60f, .80f), .4f, .55f, new(.72f, .70f, .68f), 40); m.Stone(Looks.Field, new(Throne.X, .14f, Throne.Z), new(1.15f, 1.0f, .95f), -.3f, .6f, new(.70f, .69f, .68f), 44); m.Slab(Looks.Field, new(Slab.X, .10f, Slab.Z), new(1.25f, .22f, .85f), 1.35f, new(.74f, .73f, .71f), 9); m.Slab(BathYard.Grey, new(.05f, .02f, 1.98f), new(1.05f, .16f, .52f), .06f, null, 5);
    }, 4.2f) { Casts = 0b0011, Plain = 16 };
    private static readonly Lazy<(Mesh Water, Mesh Snow)> Made = new(() =>
    {
        var v = new List<Vertex>(); var ix = new List<uint>(); var aside = new Vector3(.96f, .28f, 0); const int round = 60, rings = 8;
        for (int r = 0; r <= rings; r++) for (int i = 0; i <= round; i++) { float a = i * MathF.Tau / round, q = r / (float)rings; var at = Rim(a, .10f) * q; v.Add(new(new(at.X, Water, at.Y), aside, new(.26f + .74f * MathF.Pow(q, 5), 1, 0, 1), new(.02f, .03f))); }
        for (uint r = 0; r < rings; r++) for (uint i = 0; i < round; i++) { uint q = r * (round + 1) + i, n = q + round + 1; ix.AddRange([q, q + 1, n, q + 1, n + 1, n]); }
        for (int i = 0; i < ix.Count; i += 3) { var (a, b, c) = (v[(int)ix[i]].Position, v[(int)ix[i + 1]].Position, v[(int)ix[i + 2]].Position); if (Vector3.Cross(b - a, c - a).Y < 0) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); }
        // What stands back from the water carries snow, with an edge that the steam has eaten.
        var s = new Snow(); for (int i = 0; i < 7; i++) { float a = 3.5f + i * .42f; var q = Rim(a, .95f + .25f * Dice(i, 11)); s.Cap(new(q.X, High(q.X, q.Y) + .02f, q.Y), .28f + .16f * Dice(i, 12), .10f + .09f * Dice(i, 13), i, .24f + .1f * Dice(i, 14)); }
        s.Cap(new(Throne.X - .33f, .47f, Throne.Z - .16f), .22f, .10f, 31, .26f); return (new([.. v], [.. ix]) { Shading = Snow.Spring }, s.Done());
    });
    private static readonly House Purse = new("hunter-purse", (m, fine, _) =>
    {
        m.Turned(Indigo, default, [new(0, 0), new(.034f, .003f), new(.047f, .022f), new(.044f, .045f), new(.026f, .062f), new(.017f, .069f), new(.027f, .083f), new(.031f, .090f), new(.020f, .086f), new(0, .070f)], null, 22); fine.Lash(Red, new(0, .069f, 0), Vector3.UnitY, .018f, .0032f, 2); fine.Cord(Red, .0028f, new(.018f, .069f, 0), new(.040f, .055f, .010f), new(.052f, .020f, .016f));
    }, .15f);
    private static readonly PuffField Steam = new(220, new PuffStyle { Erosion = .55f, Translucency = .75f, Billows = 1.6f, Strokes = 1 });

    public static IEnumerable<Action> Parts() { yield return () => { while (Set_.Ahead()) { } while (Purse.Ahead()) { } }; yield return () => _ = Made.Value; yield return () => _ = MacaqueLook.Model(1); yield return () => _ = MacaqueLook.Model(0); yield return () => _ = MacaqueLook.Model(2); }
    public static IEnumerable<Pillar> Solids() => [new(On(Throne.X, 0, Throne.Z), .52f, 1, Pillar.Post), new(On(Rock.X, 0, Rock.Z), .36f, .6f, Pillar.Post)];

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Middle) > 260) return; Steams(canvas); Moon(canvas, w); if (!canvas.Sees(Middle, 5, 130)) return;
        var n = Of(w); Set_.Draw(canvas, Its); var (water, snow) = Made.Value; canvas.Scene.Batches.Add(new(water, [new(Its, Vector4.One)]) { Id = "monkey-water", Passes = RenderPass.Color, StaticTransforms = true }); canvas.Scene.Batches.Add(new(snow, [new(Its, Vector4.One)]) { Id = "monkey-snow", Passes = RenderPass.Both, StaticTransforms = true });
        if (!n._begun) return; foreach (var a in n._all) if (!a.Gone && a.Begun) a.Look.Draw(canvas, a.Body, a.Place(canvas.Blend) * Its, a.Wet, .012f, a == n._all[Old] ? .10f : 0);
        if (!Has(w) || n._fear > 0) return; var thief = n._all[Thief]; var its = thief.Place(canvas.Blend) * Its; var hand = Vector3.Lerp(thief.Body.Now[SatoriBones.Hand].Translation, thief.Body.Now[SatoriBones.Hand + 1].Translation, .5f) + new Vector3(0, -.05f, -.10f);
        var held = Vector3.Transform(hand, its); var lies = On(Rock.X - .22f, Rock.Y + .01f, Rock.Z + .20f); float d = Easing.Smooth(Math.Clamp((n._down - .45f) / .4f, 0, 1)); Purse.Draw(canvas, Matrix4x4.CreateScale(.85f) * Matrix4x4.CreateRotationX(.35f * (1 - d)) * Matrix4x4.CreateTranslation(Vector3.Lerp(held - new Vector3(0, .04f, 0), lies, d)));
    }

    /// <summary>At night the moon comes down through the clearing, and the steam holds it.</summary>
    private static void Moon(Canvas canvas, ProjectGame w)
    {
        if (!Wary.Dark(w.Hour) || !canvas.Sees(Middle, 6, 90)) return; var from = Middle + new Vector3(6, 14, 5); canvas.Lights.Add(LocalLight.Spot(from, new Vector3(.50f, .68f, 1) * 400, 26, Vector3.Normalize(Middle - from), .15f, .34f));
    }
    private static void Steams(Canvas canvas)
    {
        Steam.Clear(); float time = canvas.Time; var pale = new Vector3(.44f, .50f, .58f); var wind = new Vector3(.13f, 0, .07f);
        for (int i = 0; i < 60; i++)
        {
            float a = Dice(i, 21) * MathF.Tau, r = MathF.Sqrt(Dice(i, 22)), life = 6 + 4 * Dice(i, 23), clock = time / life + Dice(i, 24); int turn = (int)MathF.Floor(clock); float age = clock - turn, high = .8f + 2.6f * MathF.Pow(Dice(i, 25), 2), one = Dice(i * 31 + turn * 17, 26);
            var p = On(MathF.Cos(a) * r * Wide * .9f, .05f, MathF.Sin(a) * r * Deep * .9f) + new Vector3(0, high * (1 - MathF.Pow(1 - age, 1.6f)), 0) + wind * (age * age * life) + new Vector3(one - .5f, 0, Dice(i * 37 + turn * 13, 27) - .5f) * .6f; float size = Mix(.40f, 1.5f, MathF.Pow(age, .7f));
            // It never lies over the whole water: a window goes round, and through it one sees who sits there.
            float open = .10f + .90f * Easing.Smooth(Math.Clamp(1.1f - 1.7f * MathF.Cos((a - time * .11f) * .5f) * MathF.Cos((a - time * .11f) * .5f), 0, 1)), seen = (.07f + .08f * Dice(i, 28)) * open * Easing.Smooth(MathF.Min(1, age * 5)) * Easing.Smooth(MathF.Min(1, (1 - age) * 1.7f)) * Easing.Smooth(Math.Clamp((Vector3.Distance(p, canvas.Eye) - size * .5f - .5f) / 2.4f, 0, 1)); if (seen > .01f) Steam.Add(new Puff(p, size, pale, seen, one, 0, .25f + .75f * age, time - age * life, size * (1 + .5f * age)));
        }
        if (Steam.Count > 0) Steam.Draw(canvas.Scene);
    }

    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("rich")) w.Facts["mon"] = "20"; if (words.Contains("has")) w.Facts["monkeys.has"] = "20"; if (words.Contains("pool")) { w.Facts["astray.monkeys"] = "pool"; w.Facts["monkeys.lies"] = "3"; w.Facts["monkeys.each"] = "5"; }
        if (!words.Contains("sits")) return Astray.Stage(w, Astray.Monkeys, words);
        Astray.Eager = true; w.Facts["seen.ridge"] = "1"; var n = Of(w); (n._sat, n._stood) = (0, Ground.On(On(.1f, 0, 2.75f))); var d = On(0, 0, -1) - On(0, 0, 1); return (Seat, Math.Atan2(-d.X, -d.Z));
    }
}
