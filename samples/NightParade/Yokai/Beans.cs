using System.Globalization;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

internal enum BeanMood { None, Washes, Hushed, Creeps, Counts, Seen, Rolls }

/// <summary>
/// Somebody washes beans beside the road to the mill, and there is no water. Known all over the country, and printed in the Hundred Tales of 1841: one hears him and never sees him, and he can count anything at a glance.
/// Who goes to the sound hears it stop, and go on elsewhere. Who stands still and looks away hears it come, until it is right behind. Who turns round slowly then sees him, and is told a number that is true.
/// </summary>
internal sealed class Beans
{
    public BeanMood Mood { get; private set; } public int Ticks { get; private set; }
    public Vector3 Feet, Before, Ahead = new(0, 0, -1);
    public bool Here => Mood != BeanMood.None;
    /// <summary>How often it has gone to another place.</summary>
    public int Moves { get; private set; }
    private int _still, _rest, _side = 1; private float _turned; private Vector3 _roll;

    /// <summary>The part of the road where one hears him, in metres from Momiji. Behind the stone of the border, and before the mill.</summary>
    public const float From = 86, To = 122;

    public void Reset() { Go(BeanMood.None); (_still, _rest, _side, _turned, Moves) = (0, 0, 1, 0, 0); }
    private void Go(BeanMood mood) => (Mood, Ticks) = (mood, 0);

    private static Vector3 Beside(float s, float off) { var a = Walker.At(s); return Ground.On(a + Scale(Right(Unit(Flat(Walker.At(s + 1) - a))), off)); }

    public void Tick(ProjectGame w)
    {
        Before = Feet; Ticks++; if (_rest > 0) _rest--;
        if (Mood == BeanMood.None && (_rest > 0 || w.Fact("beans") != "" || Air.Dark(w) || w.Rival != null || w.Running != null)) return;
        var h = w.Hunter; float moved = Far(h.Feet, h.FeetBefore); var (s, off) = Walker.On(h.Feet);
        if (Mood == BeanMood.None) { if (s is > From and < To && off < 9 && moved < 1) { Moves = 0; _side = 1; Settle(h, s); } return; }
        _still = moved < .006f ? _still + 1 : 0; _turned = Mix(_turned, (float)Math.Abs(h.Yaw - h.YawBefore), .25f);
        var to = Flat(Feet - h.Feet); float far = Length(to); bool sees = Dot(h.Ahead, Unit(to)) > .45f;
        if (Mood is not (BeanMood.Seen or BeanMood.Rolls) && (far > 45 || w.Rival != null || w.Running != null || Air.Dark(w))) { Reset(); _rest = 1200; return; }
        switch (Mood)
        {
            case BeanMood.Washes:
                Wash(w, 34, far); if (far < 4.6f || h.JustSwung) { Hush(w); break; }
                if (_still > 75 && !sees) Go(BeanMood.Creeps);
                break;
            case BeanMood.Hushed:
                if (Ticks == 28) w.Cue("leaves", Feet, .35f);
                if (Ticks > 120) { Moves++; _side = -_side; Settle(h, s); if (Moves == 3) w.Once("It is wherever you are not looking.", 220); }
                break;
            case BeanMood.Creeps:
                // A few steps, a wash, a few steps. It stops where the shadow of the hunter would lie if the sun stood before him.
                Wash(w, 34, far); if (moved > .02f || sees) { Hush(w); break; }
                var goal = h.Feet + Scale(h.Ahead, -1.25f) + Scale(Right(h.Ahead), .35f); float gap = Far(goal, Feet);
                if (Ticks % 60 > 18) Feet = Ground.On(Feet + Scale(Unit(Flat(goal - Feet)), MathF.Min(gap, 2.1f / 60))); if (gap < .08f) { Go(BeanMood.Counts); _turned = 0; }
                break;
            case BeanMood.Counts:
                Ahead = Unit(Flat(h.Feet - Feet)); Wash(w, 34, far); if (Ticks == 45) w.Speak("“Two hundred and six,” whispers somebody behind you. “Two hundred and seven.”", 260);
                if (_turned > .042f || moved > .03f || h.JustSwung) { _roll = Unit(Flat(Feet - h.Feet)); w.Cue("cloth", Feet, .8f); w.Cue("wood", Feet, .8f); w.Cue("beans-fall", Feet, 1); w.Tell("Too quick.", 150); Go(BeanMood.Rolls); break; }
                if (Dot(h.Ahead, Unit(to)) > .60f) { w.Facts["beans"] = "seen"; w.Facts["beans.at"] = string.Create(CultureInfo.InvariantCulture, $"{Feet.X:F2},{Feet.Z:F2}"); Go(BeanMood.Seen); }
                else if (Ticks > 900) Hush(w);
                break;
            case BeanMood.Seen:
                Ahead = Turn(Ahead, Unit(Flat(h.Feet - Feet)), .04f); if (Ticks == Speaks) w.Speak("“Seven went up the mountain,” he says. “Eight bowls. I have counted them again and again.”", 330);
                if (Ticks == Covers + 34) w.Cue("wood", Feet, .6f); if (Ticks > Covers + 40) Go(BeanMood.None);
                break;
            case BeanMood.Rolls:
                float pace = 3.4f * MathF.Max(0, 1 - Ticks / 130f) / 60; Feet = Ground.On(Feet + Scale(_roll, pace)); if (Ticks % 22 == 1 && Ticks < 110) w.Cue("wood", Feet, .45f * (1 - Ticks / 130f)); if (Ticks > 60 * 6) { Reset(); _rest = 60 * 25; }
                break;
        }
    }
    /// <summary>When he speaks to you, and when he pulls the basket over himself.</summary>
    public const int Speaks = 55, Covers = 400;
    private void Wash(ProjectGame w, int every, float far) { if (Ticks % every == 1) w.Cue("beans", Feet + new Vector3(0, .25f, 0), far < 3 ? .8f : 1.2f); }
    private void Hush(ProjectGame w) => Go(BeanMood.Hushed);
    private void Settle(Hunter h, float s)
    {
        // Always on the other side of the road, and never where it could be seen to arrive.
        float way = Dot(h.Ahead, Unit(Flat(Walker.At(s + 1) - Walker.At(s)))) > 0 ? 1 : -1; Feet = Before = Beside(Math.Clamp(s + way * (Moves % 2 == 0 ? 5 : -3), From - 6, To + 6), _side * 7.5f); Ahead = Unit(Flat(h.Feet - Feet)); Go(BeanMood.Washes);
    }

    /// <summary>The basket that he has left behind, and whether somebody has looked under it.</summary>
    public static (Vector3 At, bool Lifted)? Left(ProjectGame w)
    {
        if (w.Fact("beans.at") is not { Length: > 0 } at) return null; var p = at.Split(','); return (Ground.On(new(float.Parse(p[0], CultureInfo.InvariantCulture), 0, float.Parse(p[1], CultureInfo.InvariantCulture))), w.Fact("beans") == "lifted");
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Fact("beans") != "seen" || w.Beans.Here || Left(w) is not { } left || Far(left.At, w.Hunter.Feet) > 4) yield break;
        yield return new("road.beans", left.At + new Vector3(0, .15f, 0), "Lift the basket", g => { g.Facts["beans"] = "lifted"; g.Cue("wood", left.At, .7f); g.Tell("Eight beans in a row. One is much larger.", 240); }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- the picture

    private static void Bean(Maker m, Vector3 at, float size, float turn, float tone)
    {
        var rot = Matrix4x4.CreateRotationY(turn); m.Sheet(Looks.Red, (u, v) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; return at + Vector3.Transform(new Vector3(MathF.Cos(a) * MathF.Cos(b) * .72f, MathF.Sin(b) * .68f + .68f, MathF.Sin(a) * MathF.Cos(b)) * size, rot); }, 8, 5, Vector3.UnitY, (u, v) => new(u * .02f, v * .02f), (_, _) => new(new Vector3(1.5f, 1.9f, 2.1f) * tone, 1), (_, v, n) => n.Y < 0 && v > .5f || n.Y > 0 && v < .5f ? -n : n);
    }
    private static readonly House Woven = new("beans-basket", (m, _, _) => Things.Basket(m, .20f, .15f), 1) { Casts = 0b0001 };
    private static readonly House Heap = new("beans-heap", (m, _, _) =>
    {
        m.Sheet(Looks.Red, (u, v) => { float a = u * MathF.Tau; return new(MathF.Cos(a) * v * .165f, .062f - .020f * v * v, MathF.Sin(a) * v * .165f); }, 20, 4, Vector3.UnitY, (u, v) => new(u, v * .2f), (_, _) => new(new Vector3(.45f, .5f, .5f), .5f));
        for (int i = 0; i < 210; i++) { float a = i * 2.39996f, r = .158f * MathF.Sqrt((i + .5f) / 210); Bean(m, new(MathF.Cos(a) * r, .058f - .7f * r * r + .006f * Maker.Dice(i, 901), MathF.Sin(a) * r), .0062f, i * 1.7f, .7f + .6f * Maker.Dice(i, 902)); }
    }, 1) { Casts = 0 };
    private static readonly House Eight = new("beans-eight", (m, _, _) => { for (int i = 0; i < 8; i++) Bean(m, new((i - 3.5f) * .026f + (i == 7 ? .012f : 0), 0, .004f * MathF.Sin(i * 2)), i == 7 ? .015f : .0075f, i * .4f, 1); }, 1) { Casts = 0 };

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var b = w.Beans; float t = b.Ticks + canvas.Blend;
        if (Left(w) is { } left && !b.Here && canvas.Sees(left.At, 1, 50))
        {
            // Upside down where he sat, and later on its side.
            if (left.Lifted) { Woven.Draw(canvas, Matrix4x4.CreateRotationX(1.45f) * Matrix4x4.CreateTranslation(left.At + new Vector3(.02f, .17f, -.34f))); Eight.Draw(canvas, Matrix4x4.CreateScale(1.6f) * Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(left.At)); }
            else Woven.Draw(canvas, Matrix4x4.CreateRotationX(MathF.PI) * Matrix4x4.CreateTranslation(left.At + new Vector3(0, .155f, 0)));
        }
        if (b.Mood is not (BeanMood.Counts or BeanMood.Seen or BeanMood.Rolls or BeanMood.Creeps)) return; var feet = canvas.Between(b.Before, b.Feet); if (!canvas.Sees(feet, 1, 50)) return;
        if (b.Mood == BeanMood.Rolls)
        {
            float far = 3.4f / 60 * (MathF.Min(t, 130) - MathF.Min(t, 130) * MathF.Min(t, 130) / 260); var way = b._roll; var over = Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateRotationX(far / .20f) * Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z));
            Woven.Draw(canvas, Matrix4x4.CreateTranslation(0, -.075f, 0) * over * Matrix4x4.CreateTranslation(feet + new Vector3(0, .20f, 0)), moves: true); return;
        }
        // One hand goes round and round in the beans. When he is seen it stops.
        var seen = b.Mood == BeanMood.Seen; float hide = seen ? Clay.Smooth(Covers, Covers + 34, t) : 0; var ahead = b.Ahead; float turn = MathF.Atan2(ahead.X, ahead.Z);
        var set = Matrix4x4.CreateRotationY(turn); var lap = feet + Scale(ahead, .33f);
        if (hide < .8f) Folk.People.Draw(canvas, new("washer", feet, ahead, canvas.Eye, true, seen && t > Speaks && t < Speaks + 330 ? "“Seven went up the mountain,” he says. “Eight bowls. I have counted them again and again.”" : null, (t - Speaks) / 60, Bow: (seen ? .10f : .42f) + .5f * hide, One: !seen, Lift: seen ? .05f : .12f + .06f * MathF.Sin(canvas.Turns * MathF.Tau / 34)));
        if (hide == 0) { Woven.Draw(canvas, set * Matrix4x4.CreateTranslation(lap)); Heap.Draw(canvas, set * Matrix4x4.CreateTranslation(lap)); return; }
        // He lifts the basket, turns it over, and pulls it down over his head.
        float up = Clay.Smooth(0, .45f, hide), down = Clay.Smooth(.5f, 1, hide); var at = Vector3.Lerp(lap, feet, up) + new Vector3(0, .62f * up - (.62f - .155f) * down, 0); Woven.Draw(canvas, Matrix4x4.CreateRotationX(MathF.PI * up) * set * Matrix4x4.CreateTranslation(at), moves: true);
    }
}

/// <summary>Somebody on the road to the mill who hears it: stands still, looks away and turns slowly ("still"), does the same and turns fast ("fast"), runs after the sound ("runs") or walks on ("by"). It knows only where the sound comes from.</summary>
internal sealed class BeansGuide(string how)
{
    public static Vector3 Start => Walker.At(Beans.From - 14); public static double Yaw { get { var to = Walker.At(Beans.From - 8) - Start; return Math.Atan2(-to.X, -to.Z); } }
    public int Behind { get; private set; } public int Moves { get; private set; }
    private Vector3? _heard;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var b = w.Beans; if (b.Mood is BeanMood.Washes or BeanMood.Creeps or BeanMood.Counts) _heard = b.Feet; else if (!b.Here) _heard = null; if (b.Mood == BeanMood.Counts) Behind++; Moves = Math.Max(Moves, b.Moves);
        float s = Walker.On(h.Feet).S; var at = Walker.At(s + 5); double y = 1, fast = .05; var left = Beans.Left(w); PlayerButtons held = 0, pressed = 0;
        if (how == "runs" && _heard is { } goal && Moves < 4 && b.Mood is BeanMood.Washes or BeanMood.Hushed && Moves < 4) at = _heard ?? at;
        else if (how is "still" or "fast" && (b.Mood is BeanMood.Washes or BeanMood.Creeps or BeanMood.Hushed) && w.Fact("beans") == "") { y = 0; at = h.Feet + Scale(Flat(h.Feet - b.Feet), 1); if (Far(h.Feet, b.Feet) < 2.5f || b.Mood == BeanMood.Creeps) at = h.Feet + h.Ahead; }
        else if (how is "still" or "fast" && b.Mood is BeanMood.Counts or BeanMood.Seen) { y = 0; at = Behind < 200 ? h.Feet + h.Ahead : b.Feet; fast = how == "still" ? .022 : .09; }
        else if (how == "still" && w.Fact("beans") == "seen" && left is { } l) { y = Far(l.At, h.Feet) > 1.1f ? .5 : 0; at = l.At; if (w.Offer?.Id == "road.beans") held = pressed = PlayerButtons.Interact; }
        var to = at - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau), pitch = (y == 0 && (Behind > 200 || w.Fact("beans") == "seen") ? Math.Atan2(b.Here ? .25 - 1.6 : -1.5, Math.Max(.8, Far(at, h.Feet))) : 0) - h.Pitch;
        return new(MoveY: y, LookX: -Math.Clamp(yaw * .2, -fast, fast), LookY: Math.Clamp(pitch * .06, -.02, .02), Held: held, Pressed: pressed);
    }
}
