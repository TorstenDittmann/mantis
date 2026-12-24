namespace MantisProject;

/// <summary>Shot one. Dusk-dark main street after the hail: the power goes, and the funnel stands at its end.</summary>
public sealed class MainStreet : Set
{
    const float Road = 5.6f, Walk = 9.4f;
    readonly List<(Rope Rope, int Node, int[] Parts)> _signals = [];
    readonly Pieces.Body _pickup;
    const float Blast = 1.35f, Out = 1.62f;
    static readonly Vector3 Transformer = new(6.5f, 8.1f, -13.5f);

    public MainStreet() : base(11, 150)
    {
        Storm.Start = new(-28, 0, -500); Storm.Travel = new(3, 0, 15); Storm.Base = 290; Storm.Wall = 135; Storm.Core = 44; Storm.Speed = 92; Storm.DustHeight = 30; Storm.Lean = new(40, -30); Storm.Clock = 40;
        Weather = new() { Sun = Vector3.Normalize(new(.75f, .5f, -.62f)), Level = .62f, SunColor = new(.34f, .36f, .38f), Haze = new(.27f, .33f, .37f, .0009f), Rain = .8f, Puddles = 1 };
        Pieces.Ground = Height;
        // Ground: road with a crown, pavement behind stone kerbs, fields after the last house.
        var asphalt = Asphalt(1); var walk = Pavement(.6f); var lawn = Lawn();
        Land(-Road, -190, Road, 40, .9f, asphalt, Height, (x, z) => new(0, Abs(z + 24) < 1.6f ? 1 : 0, Abs(z + 31) < 7 ? 0 : 1, Smooth(3.6f, 5.5f, Abs(x))), (x, z) => new(x, z));
        Land(-70, -37, -Road, -25.6f, .9f, asphalt, Height, (x, z) => new(0, 0, 0, 0), (x, z) => new(z + 31.3f, x)); Land(Road, -37, 70, -25.6f, .9f, asphalt, Height, (_, _) => default, (x, z) => new(z + 31.3f, x));
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (var (a, b) in ((float, float)[])[(-104, -37), (-25.6f, 40)])
            {
                float x0 = s < 0 ? -Walk - 14 : Road + .16f, x1 = s < 0 ? -Road - .16f : Walk + 14;
                Land(x0, a, x1, b, 1.1f, walk, Height, (x, z) => new(Forms.Noise(x * .3f, z * .3f, 2) > .8f ? .5f : 0, 0, 0, .3f), null);
                for (float z = a; z < b - .1f; z += 2.4f) Works.Block(new(s * (Road + .08f), .05f, z + 1.2f), new(.17f, .24f, 2.392f), Quaternion.Identity, Stuff.Concrete, Works.Never, -1, new(1.05f, 1.05f, 1.05f, 1));
            }
            Land(s < 0 ? -700 : Road, -760, s < 0 ? -Road : 700, -104, 10, lawn, (_, _) => .02f, (x, z) => new(Forms.Noise(x * .05f, z * .05f, 6) * .7f, 0, 0, 0));
            Land(s < 0 ? -260 : Walk + 13.9f, -104, s < 0 ? -Walk - 13.9f : 260, 40, 6, lawn, (_, _) => .05f, (_, _) => new(.3f, 0, 0, 0));
        }
        Highway(false, 0, -2600, -420, Road, .03f); Land(-Road, -420, Road, -190, 4, asphalt, (_, _) => .03f, (_, _) => new(0, 0, 1, 0), (x, z) => new(x, z));

        // Shops, left then right. Left fronts look toward +x.
        (float W, int F, Stuff B, Vector3 Trim, Vector4 Sign, Vector3 Cloth, bool Awning)[] left =
        [
            (9.5f, 2, Stuff.Buff, new(.30f, .36f, .32f), Sheet.Mercantile, new(.10f, .22f, .16f), true),
            (8, 2, Stuff.Brick, new(.80f, .78f, .70f), default, new(.35f, .05f, .05f), false),
            (10, 1, Stuff.PaintedBrick, new(.75f, .20f, .15f), default, new(.4f, .06f, .06f), true),
            (9, 2, Stuff.Brick, new(.22f, .27f, .36f), Sheet.Barber, new(.08f, .12f, .3f), true),
        ];
        (float W, int F, Stuff B, Vector3 Trim, Vector4 Sign, Vector3 Cloth, bool Awning)[] right =
        [
            (9, 2, Stuff.Brick, new(.72f, .70f, .62f), Sheet.Hardware, new(.12f, .24f, .14f), true),
            (10.5f, 3, Stuff.Buff, new(.26f, .20f, .16f), default, new(.30f, .1f, .06f), false),
            (8.5f, 1, Stuff.PaintedBrick, new(.24f, .42f, .40f), Sheet.Bakery, new(.45f, .3f, .1f), true),
            (9, 2, Stuff.Brick, new(.8f, .8f, .78f), Sheet.Bank, new(.1f, .1f, .3f), false),
        ];
        float zl = 13; int kind = 0; foreach (var s in left.Take(3)) { Works.Shop(new(-Walk, .14f, zl), -Vector3.UnitZ, s.W, 13, s.F, s.B, s.Trim, s.Sign, s.Cloth, 1.35f, 1, s.Awning, "032"[kind++] - '0'); zl -= s.W + .05f; }
        zl = -38; kind = 0; foreach (var s in left.Skip(3).Concat(left).Take(6)) { Works.Shop(new(-Walk, .14f, zl), -Vector3.UnitZ, s.W, 12, s.F, s.B, s.Trim * .9f, s.Sign, s.Cloth, 1.2f, 1, s.Awning, "303232"[kind++] - '0'); zl -= s.W + .05f; }
        float zr = 12; kind = 0; foreach (var s in right.Take(4)) { Works.Shop(new(Walk, .14f, zr - s.W), Vector3.UnitZ, s.W, 13, s.F, s.B, s.Trim, s.Sign, s.Cloth, 1.35f, 1, s.Awning, "0313"[kind++] - '0'); zr -= s.W + .05f; }
        zr = -38; kind = 0; foreach (var s in right.Reverse().Concat(right).Take(6)) { Works.Shop(new(Walk, .14f, zr - s.W), Vector3.UnitZ, s.W, 12, s.F, s.B, s.Trim * 1.1f, s.Sign, s.Cloth, 1.2f, 1, s.Awning, "313003"[kind++] - '0'); zr -= s.W + .05f; }

        // Neon, hung out over the pavement on brackets so that it reads along the street.
        Neon(new(Walk - 1.3f, 5.6f, -5.6f), 1.35f, 5.4f, Sheet.Hotel, 3100); Neon(new(-Walk + 1.55f, 4.55f, -8.2f), 2.6f, 1.33f, Sheet.Diner, 2300);
        Neon(new(Walk - 1.6f, 4.3f, -20), 2.9f, .92f, Sheet.Pharmacy, 9000); Neon(new(-Walk + 1.3f, 4.2f, -43), 2, 1.3f, Sheet.Cafe, 3000); Neon(new(Walk - 1.2f, 4.3f, -52), 1.9f, 1.2f, Sheet.Bar, 3000);

        // Power line on the right, with the transformer, and the span wire with the signals over the crossing.
        var along = -Vector3.UnitZ; Vector3[]? last = null;
        for (int i = 0; i < 7; i++) { var at = new Vector3(6.35f, .12f, 22 - i * 35.5f + (i == 1 ? 0 : Dice.In(-1, 1))); if (i > 3) at.X = 7.5f; var ties = UtilityPole(at, along); if (last != null) Wires(last, ties); last = ties; }
        Works.Pole(Transformer - new Vector3(-.22f, .55f, .28f), Transformer + new Vector3(.22f, .5f, -.28f), .52f, Stuff.Tank, Works.Never, -1, new(.55f, .58f, .58f, 1));
        for (int s = -1; s <= 1; s += 2) Works.Pole(Transformer + new Vector3(.2f + s * .14f, .5f, -.28f), Transformer + new Vector3(.2f + s * .14f, .82f, -.28f), .07f, Stuff.Trim, Works.Never, -1, new(.42f, .3f, .24f, 1));
        for (int s = 0; s < 2; s++)
        {
            var a = new Vector3(-6.4f, 0, s == 0 ? -25 : -38); var b = new Vector3(6.6f, 0, s == 0 ? -25 : -38);
            foreach (var p in new[] { a, b }) Works.Pole(p - Vector3.UnitY, p + new Vector3(0, 7.6f, 0), .24f, Stuff.Steel, Works.Never);
            var rope = new Rope(Works, a + new Vector3(0, 7.4f, 0), b + new Vector3(0, 7.4f, 0), .012f, 24, .03f); Ropes.Add(rope);
            foreach (int k in (int[])[8, 15]) Signal(rope, k);
        }
        // Parked and left: headlamps still on.
        Props.Add("pickup-lifted.0", Turned(new(-2.05f, .06f, -9.5f), .02f), new(.27f, .020f, .014f), .75f, "hero", 9);
        _pickup = new() { At = new(0, -90, 0), Free = false };
        Props.Add("wagon.0", Turned(new(4.35f, .02f, -4.5f), PI), new(.055f, .10f, .105f), .9f); Props.Add("saloon.0", Turned(new(-4.45f, .02f, -19.5f), .03f), new(.42f, .43f, .43f), .8f);
        Props.Add("van.0", Turned(new(4.4f, .02f, -17.5f), PI - .04f), new(.20f, .23f, .20f), .8f); Props.Add("box-truck.2", Turned(new(-4.4f, .02f, -48), .05f), new(.72f, .72f, .70f), .9f);
        Props.Add("police.2", Turned(new(2.0f, .06f, -58), PI + .5f), new(.30f, .29f, .27f), .7f, "lit", 9); Props.Add("coupe.2", Turned(new(4.5f, .02f, -66), PI), new(.06f, .10f, .08f), .8f);
        // Street furniture.
        Props.Add("fire-hydrant.0", Turned(new(-6.35f, .14f, -1.5f), 1.4f), Vector3.One, .5f); Props.Add("mailbox.0", Turned(new(6.7f, .14f, 2.6f), -PI / 2), Vector3.One, .5f);
        Props.Add("dumpster.1", Turned(new(12, .02f, -31), .3f), Vector3.One, .8f);
        for (int i = 0; i < 6; i++) for (int s = -1; s <= 1; s += 2) Props.Add("street-lamp.0", Turned(new(s * 6.3f, .14f, 8 - i * 21 + (s > 0 ? 9 : 0)), s > 0 ? PI : 0), Vector3.One, .4f);
        // The street goes on: brick fronts to the edge of the centre, homes and trees after them, roofs and steeples above.
        Stuff[] bricks = [Stuff.Brick, Stuff.Buff, Stuff.PaintedBrick]; Vector3[] trims = [new(.72f, .70f, .62f), new(.3f, .36f, .32f), new(.75f, .2f, .15f), new(.22f, .27f, .36f)];
        for (int k = -1; k <= 1; k += 2)
        {
            for (float z = -98; z > -215;) { float w = Dice.In(8, 13); Far.Block(new(k * (Walk + 6.5f), .05f, z - w * .5f), -k * PI / 2, w, 13, 1 + Dice.Pick(3), bricks[Dice.Pick(3)], trims[Dice.Pick(4)], 1); z -= w + (Dice.Next() < .15f ? 9 : .2f); }
            // A second and a third row behind the shops, each higher than the one before it.
            for (float z = 20; z > -210;) { float w = Dice.In(12, 19); if ((z - w > -25 || z < -38) && !(z is < -60 and > -185)) Far.Block(new(k * Dice.In(39, 43), .05f, z - w * .5f), -k * PI / 2, w, 15, 3 + Dice.Pick(3), bricks[Dice.Pick(3)], trims[Dice.Pick(4)], 1); z -= w + Dice.In(1, 9); }
            for (float z = -40; z > -260; z -= Dice.In(22, 34)) Far.Block(new(k * Dice.In(68, 80), .05f, z), -k * PI / 2, Dice.In(15, 24), 18, 4 + Dice.Pick(3), bricks[Dice.Pick(3)], trims[Dice.Pick(4)], 1);
            for (float z = -228; z > -440; z -= Dice.In(17, 22)) { Far.House(new(k * Dice.In(17, 20), .05f, z), -k * PI / 2, 1); Far.House(new(k * Dice.In(46, 52), .05f, z + 6), k * PI / 2, 1); }
            for (int i = 0; i < 34; i++) { float z = Dice.In(-450, -60); Tree(i % 3 == 0 ? "plane-tree.far" : "sugar-maple.2", new(k * (z < -225 ? Dice.In(9.5f, 11.5f) : Dice.In(28, 31)), 0, z), Dice.In(.6f, 1), new Vector3(.55f, .64f, .46f) * Dice.In(.8f, 1.1f)); }
            // What stands in the side street, on both sides of it.
            for (int i = 0; i < 4; i++) foreach (var (z, yaw) in ((float, float)[])[(-46, 0), (-17, PI)]) if (i > 0 || z < -40) Far.Block(new(k * (32 + i * 16), .05f, z), yaw, 15, 14, 2 + Dice.Pick(2), bricks[Dice.Pick(3)], trims[Dice.Pick(4)], 1);
            // Windows, a downpipe and a painted advertisement on the bare side wall over the crossing.
            for (int i = 0; i < 4; i++) { Far.Window(new(k * (Walk + 1.6f + i * 2.7f), 5.6f, -37.99f), Quaternion.Identity, 1, 1.8f, trims[3], 1); if (i != 1) Far.Window(new(k * (Walk + 1.6f + i * 2.7f), 2.3f, -37.99f), Quaternion.Identity, 1, 1.6f, trims[3], 1); }
            Far.Pole(new(k * (Walk + .4f), .1f, -37.9f), 7, .12f, Stuff.Steel, new(.6f));
        }
        Far.Church(new(-37, 0, -104), .5f); Far.Tower(new(37, 0, -158)); Far.Elevator(new(-120, 0, -330), 1.2f); Free = static (x, _) => Abs(x) > 13; Woods(-500, 500, -470, 260, 300); Fields(-900, 900, -760, -1800, 220, 170); Woods(-1400, 1400, -1850, 200, 200); Free = static (_, _) => true;
        for (int i = 0; i < 90; i++)
        {
            // Litter that already lies about: splinters, leaves of siding, bricks.
            var at = new Vector3(Dice.In(-9, 9), 0, Dice.In(-90, 12)); at.Y = Height(at.X, at.Z) + .04f; var turn = Quaternion.CreateFromYawPitchRoll(Dice.In(0, 6), Dice.In(-.05f, .05f), 0); int k = i % 5;
            int p = k == 0 ? Works.Block(at, new(Dice.In(.3f, 1.1f), .03f, Dice.In(.2f, .6f)), turn, Stuff.Siding, 1, -1, new(.8f, .82f, .8f, 1)) : k < 4 ? Works.Beam(at, at + Vector3.Transform(Vector3.UnitX, turn) * Dice.In(.4f, 2.2f), .09f, .035f, Stuff.Lumber, 1) : Works.Rock(at, Dice.In(.08f, .2f), Stuff.Brick);
            Pieces.All[p].State = Pieces.Mode.Rest;
        }
        Puffs.Fill(new(0, 7, -40), new(16, 8, 60), 1500); Puffs.Rain(2600);
        Strike(new(-210, 0, -760), 560, 2.3f); Strike(new(330, 0, -1300), 700, 4.55f);
        Hums = new(-7, 4, -2); Score.Add(("arc", Transformer, .5f, Blast - .42f)); Score.Add(("arc", Transformer, 1, Blast)); Score.Add(("bang", Transformer, .5f, Out)); Ready();
    }

    static Vector3 Paint(int i) => (i % 6) switch { 0 => new(1.2f, 1.25f, 1.25f), 1 => new(.62f, .78f, .84f), 2 => new(1.15f, 1.02f, .72f), 3 => new(.72f, .84f, .68f), 4 => new(.95f, .62f, .52f), _ => new(.85f, .88f, .9f) };

    static float Height(float x, float z)
    {
        bool cross = z < -25.6f && z > -37; float a = Abs(x);
        if (a < Road || cross) return .05f * (1 - Clamp(a / Road, 0, 1) * Clamp(a / Road, 0, 1));
        return z < -104 ? .03f : .14f + (a - Road) * .008f;
    }

    void Neon(Vector3 at, float w, float h, Vector4 sheet, float strength)
    {
        // The board stands across the pavement and faces both ways along the street.
        Works.Building = Pieces.NewBuilding(); int board = Works.Sign(at, Vector3.UnitX * w, Vector3.UnitY * h, .22f, sheet, true, strength, 1); Works.Building = 0; float s = MathF.Sign(at.X);
        foreach (float y in (float[])[at.Y + h * .36f, at.Y - h * .36f]) Works.Beam(new(at.X + s * w * .5f, y, at.Z), new(s * (Walk + .1f), y, at.Z), .05f, .05f, Stuff.Steel, Works.Never, -1, Vector3.UnitY, null, false);
        Pieces.All[board].Mass = w * h * 26;
    }

    void Signal(Rope rope, int k)
    {
        rope.Weigh(k, 26); var at = rope.At[k]; var parts = new List<int>(); var yellow = new Vector4(.62f, .40f, .05f, 1);
        int First(int p) { Pieces.All[p].State = Pieces.Mode.Rides; parts.Add(p); return p; }
        First(Works.Block(at - new Vector3(0, .85f, 0), new(.36f, 1.12f, .26f), Quaternion.Identity, Stuff.Tank, Works.Never, -1, yellow));
        First(Works.Block(at - new Vector3(0, .15f, 0), new(.04f, .32f, .04f), Quaternion.Identity, Stuff.Steel, Works.Never));
        for (int i = 0; i < 3; i++)
        {
            float y = -.5f - i * .35f; var c = i == 0 ? new Vector3(1, .03f, .02f) : i == 1 ? new Vector3(1, .5f, .03f) : new(.03f, .9f, .3f);
            First(Works.Lamp(at + new Vector3(0, y, .135f), Quaternion.Identity, new(.21f, .21f, .03f), c, i == 0 ? 14 : .05f));
            for (int s = -1; s <= 1; s++) First(Works.Block(at + new Vector3(s * .115f, y + (s == 0 ? .115f : .03f), .22f), s == 0 ? new(.25f, .012f, .2f) : new(.012f, .18f, .2f), Quaternion.Identity, Stuff.Tank, Works.Never, -1, yellow));
        }
        _signals.Add((rope, k, [.. parts]));
        _rest.Add([.. parts.Select(p => Pieces.All[p].At - at)]); _swing.Add((Vector3.Zero, Vector3.Zero));
    }
    readonly List<Vector3[]> _rest = []; readonly List<(Vector3 Angle, Vector3 Speed)> _swing = [];

    protected override void Act(float t)
    {
        // The signals are pendulums below the cable: gusts push them up, and they swing back.
        for (int i = 0; i < _signals.Count; i++)
        {
            var (rope, k, parts) = _signals[i]; var hang = rope.At[k]; var w = Storm.Wind(hang, t); var (angle, speed) = _swing[i];
            var push = .6f * w.Length() * w * .42f * 1.2f / 26; // Newtons per kilogram on the housing.
            speed += (new Vector3(push.Z, 0, -push.X) * new Vector3(Cos(angle.X), 1, Cos(angle.Z)) - 9.81f * new Vector3(Sin(angle.X), 0, Sin(angle.Z))) * (-1f / 60 / .9f) * new Vector3(1, 1, 1);
            speed *= .995f; angle += speed / 60; _swing[i] = (angle, speed);
            var turn = Quaternion.CreateFromYawPitchRoll(.25f * Sin(t * 2.1f + i), -angle.X * -1, -angle.Z * -1);
            for (int j = 0; j < parts.Length; j++) { ref var p = ref Pieces.All[parts[j]]; p.Was = p.At; p.Turned = p.Turn; p.At = hang + Vector3.Transform(_rest[i][j], turn); p.Turn = turn; }
        }
        // The transformer arcs, blows, and takes the street with it.
        int tick = (int)Round((t - Blast) * 60);
        if (tick is > -40 and < 0 && tick % 7 == 0) Puffs.Sparks(Transformer + new Vector3(0, .8f, .1f), new(-1, 1, 1), 5, 14, .7f);
        if (tick == 0) { Puffs.Sparks(Transformer + new Vector3(-.2f, .5f, .3f), new(-2, 3, 2), 15, 420, 2.3f); for (int i = 0; i < 12; i++) Puffs.Add(Transformer + Dice.Ball() * .4f, Dice.Ball() * 3 + new Vector3(0, 2, 0), .5f, 2.4f, Dice.In(1.2f, 2.6f), new(.16f, .15f, .145f), .75f); }
        if (tick is > 0 and < 75 && tick % 4 == 0) Puffs.Sparks(Transformer + new Vector3(-.2f, .6f, .3f), new(-1, 1, 1), 6, (75 - tick) / 5, 1.5f);
        if (tick == 21) Ropes[4].Cut = 0;
        Power = t < Blast - .4f ? 1 : t < Out ? (Sin(t * 91) + Sin(t * 57) > -.5f ? 1 : .15f) : t < Out + .5f && Sin(t * 70) > .82f ? .5f : 0;
        float bolt = Flash(t, 2.3f) + .7f * Flash(t, 4.55f); Bolt = new(-240, -900, 0, bolt);
    }


    protected override void Lamps(float t, List<LocalLight> lights)
    {
        void Glow(Vector3 at, Vector3 c, float range) { if (Power > .02f) lights.Add(LocalLight.Point(at, c * Power, range)); }
        Glow(new(Walk - 2.6f, 5.4f, -5.2f), new Vector3(1, .30f, .08f) * 9, 13); Glow(new(-Walk + 3, 4.4f, -7.4f), new Vector3(1, .13f, .08f) * 9, 12); Glow(new(Walk - 3.2f, 4.2f, -19.4f), new Vector3(.12f, 1, .45f) * 7, 11);
        if (Power > .02f) foreach (var at in Works.Rooms.Where(r => r.Z < 4).OrderByDescending(r => r.Z).Take(12)) lights.Add(LocalLight.Spot(at, new Vector3(1, .80f, .58f) * 190 * Power, 14, Vector3.Normalize(new(MathF.Sign(at.X), -.22f, 0)), 1.0f, 1.5f));
        float burst = t < Blast - .6f ? 0 : t < Blast ? 6 * Max(0, Sin(t * 130)) : 170 * Exp(-(t - Blast) * 7) + 12 * Exp(-(t - Blast) * 1.4f) * (.6f + .4f * Sin(t * 77));
        if (burst > .2f) lights.Add(LocalLight.Point(Transformer + new Vector3(-.5f, .4f, .6f), new Vector3(.75f, .88f, 1) * burst * 2, 60, true));
        for (int s = -1; s <= 1; s += 2) lights.Add(LocalLight.Spot(new(-2.05f + s * .72f, .95f, -6.9f), new Vector3(1, .92f, .78f) * 11, 42, new(s * .02f, -.03f, 1), .02f, .5f));
    }

    public override (Vector3, Vector3, float) Camera(float t)
    {
        float k = Smooth(0, 6, t); var eye = Vector3.Lerp(new(1.0f, .62f, 6.4f), new(.55f, .95f, 1.6f), k); return (eye, new Vector3(-.4f, 5.8f + 1.2f * k, -40), 54 - 3 * k);
    }
}
