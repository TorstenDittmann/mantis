using System.Numerics;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// She has fed nineteen people, and none of them was ever to see where it came from. Now and then she takes the hunter for one of them: she holds out her hand and asks them not to look.
/// For that long her one rule is turned round. She comes although she is seen, and what is looked at grows. Whoever keeps their eyes away until she stands beside them is fed, and she has less. Whoever looks is taken by the chin.
/// </summary>
internal sealed class NurseGift(ProjectGame w)
{
    /// <summary>How long she only stands and holds out her hand, after how many ticks she gives up, and for how long a look is remembered.</summary>
    public const int Asks = 84, Tires = 460, Minds = 34; private const float Near = 1.15f, Slow = 1.75f, Fast = 2.9f;
    private Vector3 _home, _homeAhead; private int _night = 1; private long _tick;
    /// <summary>Ticks since she was last looked at.</summary>
    public int Unseen { get; private set; } = 999; public float Walked { get; private set; }
    /// <summary>For the tests.</summary>
    public int Times, Fed, Caught, Refused;

    /// <summary>Whether she would ask now: in the light, some darknesses after the last time, with a little way between them.</summary>
    public bool Now(Nurse her) => !her.Dark && !her.Spent && her.Nights - _night >= 2 && her.Turns is > 60 and < 240 && Far(w.Hunter.Feet, her.Feet) > 2.7f && w.Hunter.Act is not (Act.Down or Act.Thrown) && !her.Roots_.Any(r => r.Mood is Creeps.Holds or Creeps.Rises);

    public void Begins(Nurse her)
    {
        (_home, _homeAhead, _night, Unseen, Walked) = (her.Feet, her.Ahead, her.Nights, 999, 0); Times++; _tick = w.Tick; w.Speak("“Do not look,” she says. “Eat.”", 260); w.Cue("nurse-hums", her.Head, 1); if (Times == 1) w.Once("Nobody was ever to see where it came from.", 260);
    }

    /// <summary>One tick of it. True while it goes on.</summary>
    public bool Tick(Nurse her, int ticks, bool seen)
    {
        var h = w.Hunter; Unseen = seen ? 0 : Unseen + 1; var to = Flat(h.Feet - her.Feet); float far = Length(to); if (far > .2f) her.Ahead = Unit(Mix(her.Ahead, Unit(to), .12f));
        if (ticks > 20 && h.JustSwung) { Refused++; w.Speak("“Then not,” she says.", 200); foreach (var r in her.Roots_) r.Begins(); return Leaves(her); }
        if (ticks < Asks) return true; if ((w.Tick - _tick) % 190 == 0) w.Cue("nurse-hums", her.Head, 1);
        if (ticks > Tires || h.Act is Act.Down or Act.Thrown) return Leaves(her);
        if (far > Near)
        {
            // Round the grave, never through it.
            var way = Unit(to); var o = her.Feet - Roots.Middle; var e = new Vector3(o.X / 1.6f, 0, o.Z / 2.4f); if (Length(e) < 1.15f && Dot(way, Unit(Flat(o))) < .25f) { var side = Right(Unit(new Vector3(o.X / 2.6f, 0, o.Z / 5.8f))); way = Unit((Dot(side, way) < 0 ? Scale(side, -1) : side) + Scale(Unit(Flat(o)), .4f)); }
            float step = MathF.Min((seen ? Fast : Slow) / 60, far - Near + .01f); o += Scale(way, step); foreach (var p in Roots.Pillars) { var q = Flat(o) - new Vector3(p.X, 0, p.Z); float d = Length(q); if (d < p.Y + .35f) o += Scale(Unit(q), p.Y + .35f - d); }
            her.Feet = Roots.Bed(o.X, o.Z); Walked += step; if (ticks % 27 == 0) w.Cue("roots-step", her.Feet, 1.1f); return true;
        }
        if (Unseen < Minds)
        {
            var answer = h.Struck(24, her.Feet, false, "nurse.feed"); if (answer != Answer.Miss) { Caught++; her.Blows++; w.Speak("“I said, do not look.”", 240); w.Cue("roots-cut", h.Eyes, .8f); }
            return Leaves(her);
        }
        Fed++; h.Health = MathF.Min(100, h.Health + 8); w.Cue("chew", h.Eyes, .8f); w.Once("Something warm lies in your hand, as large as a palm. Behind you nobody is standing any more.", 340); her.Gives(4); return Leaves(her);
    }
    /// <summary>The light goes out, and she stands again where she stood.</summary>
    private bool Leaves(Nurse her) { her.Feet = _home; her.Ahead = _homeAhead; return false; }

    /// <summary>What lies in her hand: a piece of the root, broken off, and still warm.</summary>
    internal static readonly House Piece = new("great-nurse-piece", (m, _, _) => { m.Tube(RootsPicture.Bark, [new(-.075f, 0, 0), new(-.03f, .010f, .004f), new(.025f, .014f, 0), new(.08f, 0, -.006f)], t => .036f + .014f * MathF.Sin(t * 3), new(1.2f, .8f, 0), m.Coarse ? 6 : 12, (t, a) => 1 + .10f * MathF.Sin(a * 3 + 5 * t), 3, true); }, .1f);
    public static void Draw(Canvas canvas, Matrix4x4 hand, bool here) { if (here) Piece.Many(canvas, [new(hand, new Vector4(.9f, 0, 1.7f, 0))], "all", RenderPass.Color); }
}
