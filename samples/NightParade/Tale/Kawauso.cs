using System.Numerics;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What goes behind the basket. It comes out of the grass when one stands still or looks ahead, takes the end of a cucumber and is gone. Whoever turns round just then
/// sees it freeze for half a second, and has that long to take hold of it.
/// </summary>
internal sealed class Kawauso
{
    public enum Does { Away, Out, Eats, Seen, Runs, Held }
    public Does Now { get; private set; }
    /// <summary>From 0 to 1: how far the basket is moved to the hip, so that one sees what is there.</summary>
    public float Hip, HipBefore; public Vector3 Feet, Before, Face = Vector3.UnitZ; public int Ticks, Ends, Still; private int _side = 1; private Vector3 _to;
    public bool Shows => Now != Does.Away; public bool Within(Vector3 p) => Now is Does.Seen or Does.Eats && Far(p, Feet) < 2.5f;
    private void Go(Does to) { Now = to; Ticks = 0; }

    public void Tick(ProjectGame w, bool may)
    {
        var h = w.Hunter; Before = Feet; Ticks++; HipBefore = Hip; Hip = Math.Clamp(Hip + (Now is Does.Seen or Does.Held ? .07f : -.03f), 0, 1); Still = Far(h.Feet, h.FeetBefore) < .004f ? Still + 1 : 0; var back = Flat(h.Feet - Scale(h.Ahead, 1.4f)); bool seen = Dot(Unit(Flat(Feet - h.Feet)), h.Ahead) > .35f;
        void Move(Vector3 to, float pace) { var way = Flat(to - Feet); float far = way.Length(); if (far < .02f) return; way /= far; Face = Unit(Face + Scale(way, .22f)); Feet = Ground.On(Feet + Scale(way, MathF.Min(far, pace / 60))); }
        switch (Now)
        {
            case Does.Away:
                if (!may || Ends > 2) { Ticks = 0; return; }
                if (Ticks == 170) w.Cue("brush", Side(h, 2.4f), .35f);
                if (Ticks < (Still > 50 ? 230 : 400)) return;
                Feet = Before = Ground.On(Side(h, 2.6f)); Face = Unit(Flat(h.Feet - Feet)); w.Cue("brush", Feet, .5f); Go(Does.Out); break;
            case Does.Out:
                if (seen) { Go(Does.Seen); break; }
                Move(back, 4.4f); if (Ticks % 13 == 0) w.Cue("foot-wet", Feet, .16f); if (Far(Feet, back) < .25f) { Ends++; w.Cue("twig", Feet, .5f); Go(Does.Eats); } else if (Ticks > 260) Off(w); break;
            case Does.Eats:
                Face = Unit(Flat(h.Feet - Feet)); if (seen && Ticks > 4) { Go(Does.Seen); break; }
                if (Ticks is 26 or 47) w.Cue("twig", Feet, .3f); if (Ticks > 78) Off(w); break;
            case Does.Seen: Face = Unit(Flat(h.Eyes - Feet)); if (Ticks > 46) Off(w); break;
            case Does.Held: Face = Unit(Flat(h.Eyes - Feet)); if (Ticks > 170) { w.Dog.Leave(); Off(w); } break;
            case Does.Runs: Move(_to, 5.4f); if (Ticks % 17 == 3) w.Cue("brush", Feet, .25f); if (Ticks > 130 || Far(Feet, _to) < .3f) { _side = -_side; Go(Does.Away); } break;
        }
        if (Shows) _body.Tick(Feet, Face, Act, Ticks, p => Ground.On(p), Now is Does.Seen or Does.Held or Does.Eats ? h.Eyes : null);
    }
    private Vector3 Side(Hunter h, float far) => h.Feet - Scale(h.Ahead, 3) + Scale(Right(h.Ahead), _side * far);
    private void Off(ProjectGame w) { var on = Yokai.Walker.On(Feet); var a = Yokai.Walker.At(on.S); var o = Flat(Feet - a); if (o.LengthSquared() < .1f) o = Right(w.Hunter.Ahead) * _side; _to = Ground.On(Feet + Scale(Unit(o - Scale(w.Hunter.Ahead, .5f)), 9)); w.Cue("brush", Feet, .6f); Go(Does.Runs); }
    public void Grab(ProjectGame w) { Go(Does.Held); var side = Right(w.Hunter.Ahead); w.Dog.Visit(Ground.On(Feet + Scale(side, .85f) + Scale(Unit(Flat(Feet - w.Hunter.Feet)), .65f)), Feet); w.Cue("yelp", Feet, .35f); w.Speak("“Not me,” it says.", 170); }

    // ---------------------------------------------------------------- the picture

    internal const float Piece = .085f; internal static readonly House End = new("cucumber-end", (m, _, _) =>
    {
        // The end of a cucumber: dark green, with paler stripes and rows of small warts, a dried flower in front, and pale flesh where a tooth was.
        const float thick = .0135f; Vector3 Along(float t) => new(0, .003f * MathF.Sin(t * MathF.PI), (.5f - t) * Piece); float Round(float t) => thick * MathF.Pow(MathF.Min(1, (1 - t) * 5.5f + .05f), .45f); float Stripe(float a) => MathF.Pow(.5f + .5f * MathF.Sin(a * 9), 3);
        m.Sheet(Looks.Leafy, (u, v) => { float a = u * MathF.Tau; return Along(v) + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * Round(v) * (1 + .03f * MathF.Sin(a * 9)); }, 54, 24, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.20f, .48f, .24f), new(.62f, 1.02f, .52f), Stripe(u * MathF.Tau) * (.35f + .65f * v)), 1), (u, v, n) => Vector3.Dot(n, new(MathF.Cos(u * MathF.Tau), MathF.Sin(u * MathF.Tau), 0)) < 0 ? -n : n);
        for (int i = 0; i < 44; i++) { float t = .06f + .84f * Maker.Dice(i, 871), a = (i % 9 + .5f + .3f * Maker.Dice(i, 872)) / 9 * MathF.Tau; var o = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); var p = Along(t) + o * Round(t) * .99f; m.Stalk(Looks.Leafy, p, p + o * .0016f, .0013f, new(.75f, 1.05f, .62f)); }
        m.Sheet(Looks.Cake, (u, v) => { float a = u * MathF.Tau; return Along(0) + new Vector3(MathF.Cos(a) * thick * v * .97f, MathF.Sin(a) * thick * v * .97f, -.0022f * (1 - v * v) + .0012f * MathF.Sin(a * 5) * v); }, 24, 5, Vector3.UnitZ, (u, v) => new(u, v), (_, v) => new(Vector3.Lerp(new(.80f, .92f, .60f), new(.55f, .85f, .38f), v * v), 1));
        for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7; var p = Along(1); m.Stalk(Looks.Leafy, p, p + new Vector3(MathF.Cos(a) * .005f, MathF.Sin(a) * .005f, -.006f), .0011f, new(1.3f, .75f, .30f)); }
    }, 1);
    private readonly OtterMotion _body = new(); private OtterSight? _sight;
    private OtterAct Act => Now switch { Does.Eats => OtterAct.Eats, Does.Seen => OtterAct.Seen, Does.Held => OtterAct.Held, _ => OtterAct.Runs };

    public void Draw(Canvas canvas)
    {
        if (!Shows) return; (_sight ??= new(_body)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); if (Now is not (Does.Eats or Does.Seen)) return;
        // Every bite takes a piece off it.
        float left = Now == Does.Seen ? .55f : 1 - .24f * OtterMotion.Bites.Count(b => Ticks > b + 5); End.Draw(canvas, _body.Food(canvas.Blend, Piece, left));
    }
}
