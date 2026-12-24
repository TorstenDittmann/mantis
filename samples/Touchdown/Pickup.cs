namespace MantisProject;

/// <summary>Shot three. The core crosses the corner: it takes the shops apart and picks the truck up.</summary>
public sealed class Pickup : Set
{
    readonly Pieces.Body _truck;
    const float Road = 5.6f;
    public Pickup() : base(37, 24)
    {
        Pieces.Grade = 2.3f; Loose = 105; Roots = 9; Firm = new(.98f, 1.65f); Storm.Start = new(-6.325465f, 0, -48.829582f); Storm.Travel = new(-1.55686f, 0, -3.5719376f); Storm.Base = 150; Storm.Wall = 78; Storm.Core = 20.171986f; Storm.Speed = 108.18478f; Storm.DustHeight = 12; Storm.DustAmount = .8f; Storm.Lean = new(-16, -22); Storm.Clock = 7.871654f;
        Weather = new() { Sun = Vector3.Normalize(new(.65f, .5f, .4f)), Level = .72f, SunColor = new(.55f, .46f, .36f), Haze = new(.37f, .355f, .32f, .0018f), Rain = .5f, Puddles = .85f, Dust = new(.24f, .19f, .145f) };
        Pieces.Ground = static (x, z) => z < -Road ? .16f : .05f;
        // The street runs along x here. The shops stand behind it.
        Highway(true, 0, -900, -120, Road); Highway(true, 0, 120, 900, Road); Land(-120, -Road, 120, Road + 3, .9f, Asphalt(1), (_, _) => .05f, (x, z) => new(Forms.Noise(x * .4f, z * .4f, 3) > .66f ? .4f : 0, 0, 1, Smooth(3.4f, 5.4f, Abs(z))), (x, z) => new(z, x));
        Land(-700, -620, 700, -60, 14, Pavement(.4f), (_, _) => .12f, (_, _) => new(.4f, 0, 0, .2f)); Land(-120, -60, 120, -Road - .16f, 1.2f, Pavement(.6f), (_, _) => .16f, (_, _) => new(0, 0, 0, .3f)); Land(-120, Road + 3, 120, 60, 1.2f, Pavement(.6f), (_, _) => .16f, (_, _) => default);
        for (float x = -60; x < 60; x += 2.4f) Works.Block(new(x + 1.2f, .06f, -Road - .08f), new(2.392f, .25f, .17f), Quaternion.Identity, Stuff.Concrete, Works.Never, -1, new(1.05f, 1.05f, 1.05f, 1));
        (float W, int F, Stuff B, Vector3 Trim, Vector4 Sign, Vector3 Cloth, bool Awning, float Hold)[] shops =
        [
            (9, 2, Stuff.Buff, new(.28f, .34f, .30f), Sheet.Barber, new(.1f, .2f, .3f), true, 1.45f), (10, 2, Stuff.Brick, new(.75f, .72f, .62f), Sheet.Mercantile, new(.32f, .05f, .04f), true, 1.3f),
            (9.5f, 1, Stuff.PaintedBrick, new(.24f, .44f, .42f), Sheet.Bakery, new(.45f, .3f, .1f), true, 1.15f), (9, 2, Stuff.Brick, new(.24f, .20f, .17f), Sheet.Hardware, new(.12f, .24f, .14f), false, 1.6f), (11, 3, Stuff.Buff, new(.7f, .68f, .6f), Sheet.Music, new(.1f, .1f, .3f), false, 2.1f)
        ];
        // Fronts look toward +z, so they run along +x.
        float at = -29; int trade = 0; foreach (var s in shops) { Works.Shop(new(at, .16f, -9.6f), Vector3.UnitX, s.W, 12, s.F, s.B, s.Trim, s.Sign, s.Cloth, s.Hold, 0, s.Awning, "30102"[trade++] - '0'); at += s.W + .05f; }
        // The street on both sides, and the blocks behind it, one row after the other into the dust.
        Stuff[] bricks = [Stuff.Brick, Stuff.Buff, Stuff.PaintedBrick]; Vector3[] trims = [new(.72f, .70f, .62f), new(.3f, .36f, .32f), new(.75f, .2f, .15f), new(.22f, .27f, .36f)];
        for (int row = 0; row < 14; row++) for (float x = -170 - row * 34; x < 170 + row * 34;)
        {
            float w = Dice.In(10, 17), z = row == 0 ? -16.2f : row == 1 ? -45 : -45 - (row - 1) * 30; if ((row > 0 || x + w < -30 || x > 21) && Seen(x + w * .5f, z)) Backed(x + w * .5f, z, w, row); x += w + (Dice.Next() < .25f ? Dice.In(4, 10) : .2f);
        }
        void Backed(float x, float z, float w, int row)
        {
            int floors = 2 + Dice.Pick(row > 0 ? 3 : 2); var brick = bricks[Dice.Pick(3)]; var trim = trims[Dice.Pick(4)];
            // The neighbours of the five shops are built like them and go one after the other. Those on the right stand longer: their roofs would sail between the lens and the truck.
            if (row == 0 && Abs(x) < 62) { Works.Shop(new(x - w * .5f, .16f, -9.6f), Vector3.UnitX, w - .1f, 12, floors, brick, trim, default, new(.1f, .2f, .16f), Max(Hold(x, -14, 3300), .8f) * (x > 0 ? 1.7f : 1), 0, Dice.Next() < .5f, Dice.Pick(4)); return; }
            Far.Block(new(x, .1f, z), row == 1 ? PI : 0, w, 13, floors, brick, trim);
        }
        Woods(-1200, 1200, -470, 160, 420); Fields(-1500, 1500, -640, -1300, 240, 190);
        Far.Church(new(-34, 0, -96), .3f); Far.Tower(new(38, 0, -120)); for (int i = 0; i < 40; i++) Tree("sugar-maple.2", new(Dice.In(-130, 130), 0, -30 - Dice.Pick(4) * 30 + Dice.In(-2, 2)), Dice.In(.6f, .95f), new Vector3(.52f, .62f, .42f));
        Vector3[]? last = null; for (int i = 0; i < 4; i++) { var ties = UtilityPole(new(-46 + i * 30, .16f, -6.5f), Vector3.UnitX, 9.5f); if (last != null) Wires(last, ties); last = ties; }
        _truck = Car("pickup-lifted.0", new(1.8f, 0, -3.3f), -PI / 2 + .04f, new(.27f, .020f, .014f), 1900, 1.0f); _truck.Drag = .36f; Car("saloon.0", new(-11, 0, -3.6f), PI / 2, new(.5f, .51f, .5f), 1600, .5f); Car("offroad.0", new(10.5f, 0, -3.5f), PI / 2 + .03f, new(.20f, .24f, .26f), 2300, .3f);
        Props.Add("fire-hydrant.0", Turned(new(-4.6f, .16f, -6.5f), 0), Vector3.One, .5f); Props.Add("mailbox.0", Turned(new(3.6f, .16f, -6.6f), 0), Vector3.One, .5f); Props.Add("street-lamp.0", Turned(new(6.5f, .16f, -6.2f), -PI / 2), Vector3.One, .4f);
        for (int i = 0; i < 420; i++)
        {
            var p = new Vector3(Dice.In(-24, 20), .1f, Dice.In(-9, 7)); p.Y = Pieces.Ground(p.X, p.Z) + .05f; var turn = Quaternion.CreateFromYawPitchRoll(Dice.In(0, 6), 0, 0);
            int k = i % 4 == 0 || i % 9 > 3 ? Works.Rock(p, Dice.In(.05f, .2f), Stuff.Brick) : i % 4 == 1 ? Works.Block(p, new(Dice.In(.3f, 1), .03f, Dice.In(.2f, .6f)), turn, Stuff.Plywood, 1) : Works.Beam(p, p + Vector3.Transform(Vector3.UnitX, turn) * Dice.In(.5f, 2.4f), .09f, .04f, Stuff.Lumber, 1); Pieces.All[k].State = Pieces.Mode.Rest;
        }
        Puffs.Fill(new(0, 7, -3), new(24, 8, 20), 2600); Puffs.Rain(700);
        Ready();
    }

    Pieces.Body Car(string name, Vector3 at, float yaw, Vector3 paint, float mass, float lift)
    {
        var size = Props.Size(name); var half = (size.Max - size.Min) * .5f; at.Y = .05f + half.Y; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        var body = new Pieces.Body { At = at, Was = at, Turn = turn, Turned = turn, Half = half * new Vector3(.92f, 1, .96f), Mass = mass, Lift = lift, Free = false };
        Pieces.Bodies.Add(body); var offset = Matrix4x4.CreateTranslation(0, -half.Y, 0); Carried.Add((body, Props.Add(name, offset * body.Pose(1), paint, .8f, name.StartsWith("pickup") ? "lit" : "", name.StartsWith("pickup") ? 9 : 0), offset)); return body;
    }

    protected override void Act(float t)
    {
        // Until the cut the tyres hold. After it the wind decides.
        foreach (var b in Pieces.Bodies) if (b.Kind == null && t > (b == _truck ? 1.46f : .8f)) b.Free = true;
        if (_truck.Hit > 6) for (int i = 0; i < 34; i++) { float a = Dice.In(0, 6.28f); var d = new Vector3(Cos(a), 0, Sin(a)); if (i % 2 == 0) Puffs.Add(_truck.At with { Y = .4f } + d * 1.6f, d * Dice.In(4, 9) + new Vector3(0, 1, 0), .6f, 2.6f, 1.6f, new(.36f, .31f, .25f), .5f); else Puffs.Spray(_truck.At with { Y = .2f } + d * 1.4f, d * Dice.In(3, 8) + new Vector3(0, Dice.In(2, 6), 0), .25f, 14); }
        if (_truck.Hit > 2.5f) { Puffs.Sparks(_truck.At - new Vector3(0, .7f, 0), _truck.Speed * .5f, 8, 60, .9f); for (int i = 0; i < 5; i++) Puffs.Add(_truck.At + Dice.Ball(), _truck.Speed * .4f + Dice.Ball() * 2, .7f, 2.4f, 1.5f, new(.36f, .30f, .23f), .5f); }
        if (t > .2f && Tick % 3 == 0) Puffs.Add(new(Dice.In(-22, 8), Dice.In(.3f, 2), Dice.In(-9, 0)), new(4, 2, 0), 1.6f, 4.5f, 2.2f, new(.37f, .29f, .21f), .34f);
        if (t is > .9f and < 1.5f && Tick % 5 == 0) Puffs.Sparks(new(14, 8.6f, -6.5f), new(3, 1, 1), 9, 26, 1.3f);
        Bolt = new(200, -500, 0, Flash(t, 3.1f) * .5f); Power = 0;
    }

    Matrix4x4 Drawn(float t) => _truck.Pose(Clamp(t * 60 + Before - Tick + 1, 0, 1));

    protected override void Lamps(float t, List<LocalLight> lights)
    {
        for (int s = -1; s <= 1; s += 2) { var p = Vector3.Transform(new Vector3(s * .72f, 0, 2.75f), Drawn(t)); lights.Add(LocalLight.Spot(p, new Vector3(1, .9f, .74f) * 34, 36, Vector3.TransformNormal(new(0, -.06f, 1), Drawn(t)), .10f, .42f)); }
    }

    protected override (Vector3 Eye, Vector3 Aim, float Fov) Framing(float t) => (new(-5, 1.8f, 20), new(-2.5f + t * 2, 17, -40), 66);

    public override (Vector3, Vector3, float) Camera(float t)
    {
        // Hand-held and low. The whole column stands behind the shops, and the look rises with the truck, drawn between ticks.
        var truck = Vector3.Transform(Vector3.Zero, Drawn(t)); float k = Smooth(0, 5.5f, t), up = Smooth(1.9f, 4.8f, t);
        var look = Vector3.Lerp(new(-2.5f, 17, -40), new(Clamp(truck.X, 0, 16) * .7f, 17 + 11 * up, -40), up); return (Vector3.Lerp(new(-3, 1.6f, 17.5f), new(-7, 2.1f, 23), k), look, 63);
    }
}
