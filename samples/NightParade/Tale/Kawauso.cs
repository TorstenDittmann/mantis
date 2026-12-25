using System.Numerics;
using Mantis.Rendering;
using Mantis.Core;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What goes behind the basket. It comes out of the grass when one stands still or looks ahead, takes the end of a cucumber and is gone. Whoever turns round just then
/// sees it freeze for half a second, and has that long to take hold of it.
/// </summary>
internal sealed class Kawauso
{
    public enum Does { Away, Out, Eats, Seen, Runs, Held, Leads }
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
            case Does.Leads: break;
            case Does.Runs: Move(_to, 5.4f); if (Ticks % 17 == 3) w.Cue("brush", Feet, .25f); if (Ticks > 130 || Far(Feet, _to) < .3f) { _side = -_side; Go(Does.Away); } break;
        }
    }
    private Vector3 Side(Hunter h, float far) => h.Feet - Scale(h.Ahead, 3) + Scale(Right(h.Ahead), _side * far);
    private void Off(ProjectGame w) { var on = Yokai.Walker.On(Feet); var a = Yokai.Walker.At(on.S); var o = Flat(Feet - a); if (o.LengthSquared() < .1f) o = Right(w.Hunter.Ahead) * _side; _to = Ground.On(Feet + Scale(Unit(o - Scale(w.Hunter.Ahead, .5f)), 9)); w.Cue("brush", Feet, .6f); Go(Does.Runs); }
    /// <summary>At night it comes out of the grass with a light and goes ahead.</summary>
    public void Light(Vector3 at, Vector3 to) { Feet = Before = Ground.On(at); Face = Unit(Flat(to - Feet)); Go(Does.Leads); }
    public void Lead(ProjectGame w, Vector3? to, float pace)
    {
        Before = Feet; Ticks++; var way = to is { } t ? Flat(t - Feet) : default; if (way.Length() < .05f) { _gait *= .9f; Face = Unit(Face + Scale(Unit(Flat(w.Hunter.Feet - Feet)), .06f)); return; }
        way = Unit(way); Face = Unit(Face + Scale(way, .14f)); Feet = Ground.On(Feet + Scale(way, pace / 60)); _gait = MathF.Min(1, _gait + .1f); _steps += pace / 60 / .19f; if ((int)_steps != (int)(_steps - pace / 60 / .19f)) w.Cue("foot-wet", Feet, .10f);
    }
    /// <summary>The light stays, and it is gone.</summary>
    public void Go(ProjectGame w) => Off(w);
    /// <summary>It stands and looks at something. How deep it bows, and whether its light is out.</summary>
    public void Stand(Vector3 at) { Before = Feet; Ticks++; _gait *= .9f; Face = Unit(Face + Scale(Unit(Flat(at - Feet)), .08f)); }
    public float Bow; public bool Dark;
    private float _gait, _steps;
    public void Grab(ProjectGame w) { Go(Does.Held); var side = Right(w.Hunter.Ahead); w.Dog.Visit(Ground.On(Feet + Scale(side, .95f)), Feet); w.Cue("yelp", Feet, .35f); w.Speak("“Not me,” it says.", 170); }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Pelt = new("ash", default) { Plain = new(new(1, 1, 1, 1), 0, .72f, default) }, Wet = new("ash", default) { Plain = new(new(.012f, .010f, .009f, 1), 0, .10f, default) }, Skin = new("ash", default) { Plain = new(new(.045f, .030f, .026f, 1), 0, .38f, default) };
    private static readonly Vector3 Back = new(.046f, .025f, .013f), Pale = new(.23f, .165f, .105f), Black = new(.010f, .008f, .007f), Bare = new(.050f, .032f, .027f);
    private readonly record struct Ring(Vector3 At, float Wide, float High);

    /// <summary>A round body along a spine, with wet hair that lies back along it. What looks to <paramref name="under"/> is pale.</summary>
    private static void Body(Maker m, Ring[] rings, Vector3 under, float pale, int hairs, float length, uint seed)
    {
        Ring Along(float u) { float f = u * (rings.Length - 1); int i = Math.Clamp((int)f, 0, rings.Length - 2); float t = f - i; Ring P(int k) => rings[Math.Clamp(k, 0, rings.Length - 1)]; var (a, b, c, d) = (P(i - 1), P(i), P(i + 1), P(i + 2)); float C(float a, float b, float c, float d) => b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a))); return new(new(C(a.At.X, b.At.X, c.At.X, d.At.X), C(a.At.Y, b.At.Y, c.At.Y, d.At.Y), C(a.At.Z, b.At.Z, c.At.Z, d.At.Z)), MathF.Max(.0005f, C(a.Wide, b.Wide, c.Wide, d.Wide)), MathF.Max(.0005f, C(a.High, b.High, c.High, d.High))); }
        (Vector3 P, Vector3 N, Vector3 Way) On(float u, float v) { var r = Along(u); var way = Vector3.Normalize(Along(MathF.Min(1, u + .01f)).At - Along(MathF.Max(0, u - .01f)).At); var up = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitX)); float a = v * MathF.Tau; var n = Vector3.UnitX * MathF.Sin(a) + up * MathF.Cos(a); return (r.At + Vector3.UnitX * MathF.Sin(a) * r.Wide + up * MathF.Cos(a) * r.High, n, way); }
        Vector3 Tone(Vector3 n, float u) => Vector3.Lerp(Back, Pale, pale * Math.Clamp(Vector3.Dot(n, under) * 1.7f - .25f, 0, 1) * Math.Clamp((u - .30f) * 4, 0, 1));
        m.Sheet(Pelt, (u, v) => On(u, v).P, 72, 36, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Tone(On(u, v).N, u) * .75f, 1), (u, v, n) => Vector3.Dot(n, On(u, v).N) < 0 ? -n : n);
        for (int i = 0; i < hairs; i++) { float u = Maker.Dice(i, seed), v = Maker.Dice(i, seed + 1), d = Maker.Dice(i, seed + 2); var (p, n, way) = On(u, v); float l = length * (.6f + .8f * d); m.Stalk(Pelt, p - n * .001f, p - way * l + n * l * (.18f + .16f * Maker.Dice(i / 9, seed + 3)), .0008f, Tone(n, u) * (.7f + .9f * d)); }
    }
    private static void Drop(Maker m, Look look, Vector3 at, Vector3 size, float turn, float _, Vector3 tint)
    {
        var spin = Matrix4x4.CreateRotationY(turn); Vector3 Ball(float u, float v) { float a = u * MathF.Tau, b = v * MathF.PI; return new(MathF.Cos(a) * MathF.Sin(b), MathF.Cos(b), MathF.Sin(a) * MathF.Sin(b)); }
        m.Sheet(look, (u, v) => at + Vector3.Transform(Ball(u, v) * size * .62f, spin), 24, 16, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(tint, 1), (u, v, n) => Vector3.Dot(n, Vector3.TransformNormal(Ball(u, v), spin)) < 0 ? -n : n);
    }
    /// <summary>A flat broad head on its neck, looking along Z.</summary>
    private static void Head(Maker m, Vector3 at, float nod)
    {
        var was = m.At; m.At = Matrix4x4.CreateRotationX(nod) * Matrix4x4.CreateTranslation(at) * was;
        Body(m, [new(new(0, -.012f, -.075f), .030f, .030f), new(new(0, 0, -.045f), .050f, .043f), new(new(0, .006f, 0), .055f, .044f), new(new(0, 0, .040f), .046f, .034f), new(new(0, -.008f, .070f), .036f, .025f), new(new(0, -.011f, .091f), .026f, .018f), new(new(0, -.011f, .100f), .002f, .002f)], -Vector3.UnitY, 1, 7000, .0075f, 811);
        Drop(m, Wet, new(0, -.002f, .098f), new(.024f, .014f, .011f), 0, .1f, Black);
        foreach (int s in (int[])[-1, 1])
        {
            Drop(m, Wet, new(s * .0315f, .0185f, .046f), new(.0165f, .0165f, .0125f), s * .5f, 0, Black); Drop(m, Skin, new(s * .050f, .022f, -.018f), new(.010f, .020f, .018f), s * .3f, 0, Bare);
            for (int i = 0; i < 9; i++) { var p = new Vector3(s * (.022f + .002f * (i % 3)), -.014f + .005f * (i / 3), .082f - .004f * (i % 3)); m.Stalk(Looks.Linen, p, p + new Vector3(s * (.045f + .012f * Maker.Dice(i, 841)), -.012f + .010f * (i / 3), .006f - .010f * (i % 3)), .00035f, new(.8f, .75f, .65f), new(0, -.004f, 0)); }
        }
        m.At = was;
    }
    private static void Limb(Maker m, Vector3 a, Vector3 b, Vector3 c, float thick, Vector3 toes)
    {
        Body(m, [new(a + (a - b) * .25f, thick * .5f, thick * .5f), new(a, thick * 1.05f, thick * 1.05f), new(Vector3.Lerp(a, b, .7f), thick * .85f, thick * .85f), new(Vector3.Lerp(b, c, .25f), thick * .66f, thick * .66f), new(Vector3.Lerp(b, c, .8f), thick * .50f, thick * .50f), new(c, thick * .42f, thick * .42f)], Vector3.UnitY, 0, 1500, .008f, 821); var side = Vector3.Normalize(Vector3.Cross(toes, MathF.Abs(toes.Y) > .8f ? Vector3.UnitZ : Vector3.UnitY));
        Drop(m, Skin, c, new(thick * 1.15f, thick * .75f, thick * 1.15f), 0, 0, Bare); for (int i = -2; i <= 2; i++) m.Tube(Skin, [c, c + toes * thick * .7f + side * i * thick * .26f, c + toes * thick * 1.15f + side * i * thick * .40f - Vector3.UnitY * thick * .15f], t => thick * (.20f - .08f * t), Bare, 7);
    }
    private static readonly House Sits = new("kawauso", (m, _, _) =>
    {
        Body(m, [new(new(.10f, .014f, -.46f), .008f, .007f), new(new(.05f, .022f, -.32f), .020f, .017f), new(new(0, .042f, -.17f), .036f, .032f), new(new(0, .10f, -.055f), .074f, .066f), new(new(0, .20f, -.018f), .088f, .080f), new(new(0, .315f, -.004f), .074f, .068f), new(new(0, .415f, .006f), .060f, .056f), new(new(0, .490f, .008f), .046f, .046f), new(new(0, .535f, .014f), .036f, .038f)], Vector3.UnitZ, 1, 7000, .013f, 801); Head(m, new(0, .553f, .036f), .06f);
        foreach (int s in (int[])[-1, 1]) { Limb(m, new(s * .055f, .10f, .010f), new(s * .078f, .055f, .055f), new(s * .070f, .017f, .095f), .034f, new Vector3(s * .25f, 0, 1)); Limb(m, new(s * .050f, .400f, .022f), new(s * .074f, .325f, .066f), new(s * .027f, .340f, .118f), .021f, Vector3.Normalize(new(-s * .8f, .25f, .5f))); }
    }, 1), End = new("cucumber-end", (m, _, _) => Cucumber.Grow(m, .085f, 5, .2f), 1);
    private static House Running(string id, float arch, float reach) => new(id, (m, _, _) =>
    {
        Body(m, [new(new(0, .10f - arch * .3f, -.80f), .008f, .007f), new(new(0, .12f, -.62f), .020f, .018f), new(new(0, .145f, -.44f), .036f, .034f), new(new(0, .165f + arch * .5f, -.31f), .064f, .066f), new(new(0, .180f + arch, -.16f), .070f, .072f), new(new(0, .170f + arch * .5f, 0), .066f, .066f), new(new(0, .165f, .12f), .054f, .054f), new(new(0, .185f, .20f), .042f, .042f), new(new(0, .205f, .245f), .034f, .036f)], -Vector3.UnitY, 1, 7000, .013f, 801); Head(m, new(0, .212f, .275f), 0);
        foreach (int s in (int[])[-1, 1]) { Limb(m, new(s * .048f, .150f + arch * .5f, -.30f), new(s * .060f, .085f, -.30f - reach * .6f), new(s * .056f, .020f, -.28f - reach * 1.4f), .034f, Vector3.UnitZ); Limb(m, new(s * .044f, .150f, .07f), new(s * .056f, .080f, .07f + reach * .5f), new(s * .050f, .018f, .10f + reach), .025f, Vector3.UnitZ); }
    }, 1);
    private static readonly House Long = Running("kawauso-long", -.012f, .11f), Round = Running("kawauso-round", .075f, -.10f);

    private static readonly House Stick = new("kawauso-stick", (m, _, _) => { m.Tube(Looks.Bamboo, [new(0, -.10f, -.06f), new(0, .03f, .03f), new(0, .15f, .17f), new(0, .17f, .24f)], t => .0055f - .002f * t, null, 8, null, 0, true); m.Cord(Looks.Hemp, .0016f, new Vector3(0, .17f, .235f), new Vector3(0, .12f, .236f)); }, 1), Small = new("kawauso-lamp", (m, _, _) => Dress.Lantern(m, default, .060f, Looks.Lit, .05f), 1), Rush = new("kawauso-hat", (m, _, _) => Things.Hat(m), 1);
    /// <summary>Its small light, hanging or put down.</summary>
    public static void Lamp(Canvas canvas, Vector3 at)
    {
        if (!canvas.Sees(at, 1, 110)) return; float glow = Homestead.Glow(canvas), t = canvas.Time + at.Y; Small.Draw(canvas, Matrix4x4.CreateRotationY(t * .3f) * Matrix4x4.CreateTranslation(at), RenderPass.Color, true, 3, glow * 1.3f);
        // The light hangs a finger below it, or its own paper would keep the light in.
        canvas.Lights.Add(LocalLight.Point(at - new Vector3(0, .095f, 0), new Vector3(1, .54f, .22f) * .52f * (1 + .06f * MathF.Sin(t * 9) + .04f * MathF.Sin(t * 21)), 13, true) with { Scatter = .22f, Falloff = 1.3f }); canvas.Scene.LocalLights = [.. canvas.Lights]; // The town is drawn after the lights have been handed over.
    }

    public void Draw(Canvas canvas)
    {
        if (Now == Does.Leads)
        {
            // It waddles from one foot to the other, as somebody does who is not used to it.
            var feet = canvas.Between(Before, Feet); float beat = _steps * MathF.PI, roll = .11f * _gait * MathF.Sin(beat); var set = Matrix4x4.CreateRotationX(.62f * Bow) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationY(MathF.Atan2(Face.X, Face.Z) + .10f * _gait * MathF.Sin(beat + .6f)) * Matrix4x4.CreateTranslation(feet + new Vector3(0, .022f * _gait * MathF.Abs(MathF.Cos(beat)), 0));
            Sits.Draw(canvas, set); Rush.Draw(canvas, Matrix4x4.CreateScale(.72f) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + .10f) * Matrix4x4.CreateTranslation(0, .572f, .020f) * set); var hand = Matrix4x4.CreateRotationY(-.35f) * Matrix4x4.CreateTranslation(-.035f, .345f, .125f) * set; Stick.Draw(canvas, hand);
            if (Dark) return; Lamp(canvas, Vector3.Transform(new Vector3(0, .17f, .236f), hand) - new Vector3(0, .115f, 0) + Scale(Right(Face), .02f * MathF.Sin(beat))); return;
        }
        if (!Shows) return; var at = canvas.Between(Before, Feet); float turn = MathF.Atan2(Face.X, Face.Z); bool up = Now is Does.Eats or Does.Seen or Does.Held;
        if (!up) { float gait = Ticks * (Now == Does.Runs ? .40f : .33f); (MathF.Sin(gait) > 0 ? Long : Round).Draw(canvas, Matrix4x4.CreateRotationX(-.10f * MathF.Cos(gait)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at + new Vector3(0, .05f * MathF.Max(0, MathF.Sin(gait)), 0))); return; }
        float breath = 1 + .012f * MathF.Sin(canvas.Time * (Now == Does.Eats ? 24 : 9)); var place = Matrix4x4.CreateScale(1, breath, 1) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Sits.Draw(canvas, place);
        if (Now != Does.Held) End.Draw(canvas, Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(0, .345f, .130f) * place);
    }
    public static void Shows_()
    {
        Show.Add("kawauso", c => { Sits.Draw(c, Matrix4x4.Identity); End.Draw(c, Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(0, .345f, .130f)); }); Show.Add("kawauso-run", c => { Long.Draw(c, Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(0, 0, .3f)); Round.Draw(c, Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(0, 0, -.3f)); });
    }
}
