using System.Numerics;
using Mantis.Rendering;
using Mantis.Core;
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
        if (Shows) Pose(Now is Does.Seen or Does.Held or Does.Eats ? h.Eyes : null);
    }
    private Vector3 Side(Hunter h, float far) => h.Feet - Scale(h.Ahead, 3) + Scale(Right(h.Ahead), _side * far);
    private void Off(ProjectGame w) { var on = Yokai.Walker.On(Feet); var a = Yokai.Walker.At(on.S); var o = Flat(Feet - a); if (o.LengthSquared() < .1f) o = Right(w.Hunter.Ahead) * _side; _to = Ground.On(Feet + Scale(Unit(o - Scale(w.Hunter.Ahead, .5f)), 9)); w.Cue("brush", Feet, .6f); Go(Does.Runs); }
    /// <summary>At night it comes out of the grass with a light and goes ahead.</summary>
    public void Light(Vector3 at, Vector3 to) { Feet = Before = Ground.On(at); Face = Unit(Flat(to - Feet)); Go(Does.Leads); }
    public void Lead(ProjectGame w, Vector3? to, float pace)
    {
        Before = Feet; Ticks++; (_act, _since) = (OtterAct.Leads, 0); var way = to is { } t ? Flat(t - Feet) : default; if (way.Length() < .05f) { Face = Unit(Face + Scale(Unit(Flat(w.Hunter.Feet - Feet)), .06f)); Pose(w.Hunter.Eyes); return; }
        way = Unit(way); Face = Unit(Face + Scale(way, .14f)); Feet = Ground.On(Feet + Scale(way, pace / 60)); _steps += pace / 60 / .19f; if ((int)(_steps / 3) != (int)((_steps - pace / 60 / .19f) / 3)) w.Cue("foot-wet", Feet, .14f); Pose(null);
    }
    /// <summary>The light stays, and it is gone.</summary>
    public void Go(ProjectGame w) => Off(w);
    /// <summary>It stands and looks at something. What it does there, and since when.</summary>
    public void Stand(Vector3 at, OtterAct act = OtterAct.Leads, int since = 0) { (_act, _since) = (act, since); Before = Feet; Ticks++; Face = Unit(Face + Scale(Unit(Flat(at - Feet)), .08f)); Pose(at + new Vector3(0, 1.0f, 0)); }
    private OtterAct _act; private int _since;
    /// <summary>Whether the light is out of its hand and stands on the ground.</summary>
    private bool Put => _act == OtterAct.Sets && _since >= OtterMotion.Down;
    /// <summary>Where it has just put the stick into the earth, as a fact keeps it.</summary>
    public string Place() { var at = _body.Hand(1, 1).Translation; return FormattableString.Invariant($"{at.X:0.00},{at.Z:0.00},{MathF.Atan2(Face.X, Face.Z):0.00}"); }
    /// <summary>The stick stands where the otter put it, and the small light hangs a hand above the ground.</summary>
    public static void Left(Canvas canvas, string place, bool lit)
    {
        var p = place.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); if (p.Length < 2) return;
        var at = Matrix4x4.CreateRotationY(p.Length > 2 ? p[2] : 0) * Matrix4x4.CreateTranslation(Ground.On(new(p[0], 0, p[1])) + new Vector3(0, .085f, 0)); Stick.Draw(canvas, at); Lamp(canvas, Vector3.Transform(new Vector3(0, .17f, .236f), at) - new Vector3(0, .115f, 0), lit);
    }
    /// <summary>Whether it has put its light down and eats what it has.</summary>
    public bool Chews;
    public void Sets() { Ticks = 0; Chews = true; }
    private float _steps;
    public void Grab(ProjectGame w) { Go(Does.Held); var side = Right(w.Hunter.Ahead); w.Dog.Visit(Ground.On(Feet + Scale(side, .85f) + Scale(Unit(Flat(Feet - w.Hunter.Feet)), .65f)), Feet); w.Cue("yelp", Feet, .35f); w.Hush(); w.Speak("“Not me,” it says.", 170); }

    // ---------------------------------------------------------------- the picture

    internal const float Piece = .085f; internal static readonly House End = new("cucumber-end", (m, _, _) => Cucumber.Grow(m, Piece, 5, .2f), 1);
    private readonly OtterMotion _body = new(); private OtterSight? _sight;
    private void Pose(Vector3? watch) => _body.Tick(Feet, Face, Now switch { Does.Eats => OtterAct.Eats, Does.Seen => OtterAct.Seen, Does.Held => OtterAct.Held, Does.Leads => Chews ? OtterAct.Eats : _act is OtterAct.Bows or OtterAct.Sets ? _act : OtterAct.Leads, _ => OtterAct.Runs }, Now == Does.Leads && _since > 0 ? _since : Ticks, p => Ground.On(p), watch);

    private static readonly House Stick = new("kawauso-stick", (m, _, _) => { m.Tube(Looks.Bamboo, [new(0, -.10f, -.06f), new(0, .03f, .03f), new(0, .15f, .17f), new(0, .17f, .24f)], t => .0055f - .002f * t, null, 8, null, 0, true); m.Cord(Looks.Hemp, .0016f, new Vector3(0, .17f, .235f), new Vector3(0, .12f, .236f)); }, 1), Small = new("kawauso-lamp", (m, _, _) => Dress.Lantern(m, default, .060f, Looks.Lit, .05f), 1), Rush = new("kawauso-hat", (m, _, _) => Things.Hat(m), 1);
    /// <summary>Its small light, hanging or put down.</summary>
    public static void Lamp(Canvas canvas, Vector3 at, bool lit = true, float burns = 1)
    {
        if (!canvas.Sees(at, 1, 110)) return; float glow = Homestead.Glow(canvas), t = canvas.Time + at.Y; Small.Draw(canvas, Matrix4x4.CreateRotationY(t * .3f) * Matrix4x4.CreateTranslation(at), RenderPass.Color, true, 3, lit ? glow * 1.3f * burns : 0); if (!lit) return;
        // The light hangs a finger below it, or its own paper would keep the light in.
        canvas.Lights.Add(LocalLight.Point(at - new Vector3(0, .095f, 0), new Vector3(1, .54f, .22f) * .52f * burns * (1 + .06f * MathF.Sin(t * 9) + .04f * MathF.Sin(t * 21)), 13, true) with { Scatter = .22f, Falloff = 1.3f }); canvas.Scene.LocalLights = [.. canvas.Lights]; // The town is drawn after the lights have been handed over.
    }

    public void Draw(Canvas canvas)
    {
        if (!Shows) return; float blend = canvas.Blend; (_sight ??= new(_body)).Draw(canvas.Scene, canvas.Eye, blend);
        // Every bite takes a piece off it.
        if (Now is Does.Eats or Does.Seen) End.Draw(canvas, _body.Food(blend, Piece, Now == Does.Seen ? .55f : 1 - .24f * OtterMotion.Bites.Count(b => Ticks > b + 5)));
        if (Now != Does.Leads) return;
        if (Chews) Trap.Rest.Draw(canvas, _body.Food(blend, .10f, 1 - .7f * Math.Clamp(Ticks / 210f, 0, 1)));
        Rush.Draw(canvas, Matrix4x4.CreateScale(.72f) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + .10f) * Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, -.022f, .004f) * _body.Crown(blend));
        if (Chews) { Lamp(canvas, Ground.On(Feet + Scale(Face, .22f) + Scale(Right(Face), .26f)) + new Vector3(0, .110f, 0)); return; }
        if (Put) return;
        var hand = Matrix4x4.CreateRotationY(MathF.Atan2(Face.X, Face.Z)) * Matrix4x4.CreateTranslation(_body.Hand(1, blend).Translation); Stick.Draw(canvas, hand);
        Lamp(canvas, Vector3.Transform(new Vector3(0, .17f, .236f), hand) - new Vector3(0, .115f, 0) + Scale(Right(Face), .02f * MathF.Sin((Ticks + blend) * .17f)));
    }
}
