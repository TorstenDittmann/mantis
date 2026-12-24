namespace MantisProject;

/// <summary>Shot two. From above: the vortex takes a street of wooden houses, one after the other.</summary>
public sealed class Suburb : Set
{
    const float R = 24, W = 4.2f;
    static readonly Vector3 Spark = new(17.2f, 9.6f, -31);
    public Suburb() : base(23, 260)
    {
        Pieces.Grade = 2; Storm.Start = new(-34, 0, -160); Storm.Travel = new(3.4f, 0, 17.5f); Storm.Base = 165; Storm.Core = 27; Storm.Speed = 100; Storm.DustHeight = 17; Storm.DustAmount = 1.05f; Storm.Wall = 88; Storm.Lean = new(-18, -26); Storm.Clock = 90;
        Loose = 300; Weather = new() { Sun = Vector3.Normalize(new(-.8f, .45f, -.35f)), Level = .72f, SunColor = new(.50f, .44f, .36f), Haze = new(.31f, .34f, .35f, .0013f), Rain = .45f, Puddles = .85f };
        Pieces.Ground = static (x, z) => .05f;
        var road = Asphalt(.95f); var walk = Pavement(.5f); var lawn = Lawn(.35f);
        // Streets: one along x in front, one along z on the right, and one more behind.
        float[] cross = [10, -64, -138];
        Land(R - W, -212, R + W, 70, 1.4f, road, (_, _) => .05f, (x, z) => new(0, 0, cross.Any(c => Abs(z - c) < 6) ? 0 : 1, .4f * Smooth(2.5f, W, Abs(x - R))), (x, z) => new(x - R, z));
        foreach (float c in cross) foreach (var (a, b) in ((float, float)[])[(-190, R - W), (R + W, 230)]) Land(a, c - W, b, c + W, 1.4f, road, (_, _) => .05f, (x, z) => new(0, 0, 1, .4f * Smooth(2.5f, W, Abs(z - c))), (x, z) => new(z - c, x));
        float edge = 70;
        for (int k = 0; k <= cross.Length; k++)
        {
            float to = k < cross.Length ? cross[k] + W : -212;
            foreach (var (a, b) in ((float, float)[])[(-190, R - W), (R + W, 230)])
            {
                Land(a < 0 ? -340 : a, to, a < 0 ? b : 340, edge, 4, lawn, (_, _) => .06f, (x, z) => new(Forms.Noise(x * .12f, z * .12f, 3) * .8f, 0, 0, 0));
                // Pavements around the block.
                float side = a < 0 ? b - 2.6f : a + 1; Land(side, to, side + 1.6f, edge, 1.6f, walk, (_, _) => .13f, (_, _) => default);
                if (k < cross.Length) Land(a, to + 1, b, to + 2.6f, 1.6f, walk, (_, _) => .13f, (_, _) => default);
                if (k > 0) Land(a, edge - 2.6f, b, edge - 1, 1.6f, walk, (_, _) => .13f, (_, _) => default);
            }
            edge = to - 2 * W;
        }
        Vector3[] paints = [new(1.2f, 1.26f, 1.28f), new(.50f, .66f, .74f), new(1.18f, 1.06f, .78f), new(.66f, .78f, .64f), new(1.0f, .60f, .50f), new(.42f, .47f, .55f), new(1.25f, 1.2f, 1.1f), new(.80f, .74f, .66f)];
        Vector3[] roofs = [new(.52f, .52f, .56f), new(.62f, .52f, .46f), new(.42f, .43f, .46f), new(.7f, .62f, .56f)];
        // The row in front loses its roofs one by one while the core is still a street away, and not all in the last second.
        float[] early = [.72f, .50f, .90f, .60f, .45f];
        int n = 0;
        void Home(float x, float z, float yaw, bool fine)
        {
            int i = n++; float l = Dice.In(10.5f, 13.5f), d = Dice.In(7.6f, 9.4f); Works.House(new(x + Dice.In(-1, 1), .05f, z), yaw, l, d, i % 5 is 1 or 4 ? 2 : 1, i % 3 == 0 ? Stuff.Clapboard : Stuff.Siding, paints[(i * 5 + 2) % paints.Length], roofs[i % 4], Min(Dice.In(.9f, 1.25f), Hold(x, z, 2700)) * (z > -20 ? early[i % 5] : 1), fine, i % 6 == 2);
            var ahead = Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw)); var side = Vector3.Cross(Vector3.UnitY, ahead); var drive = new Vector3(x, 0, z) + side * (l * .5f + 2.2f) + ahead * (d * .5f - 1);
            float reach = 11; if (Abs(ahead.Z) > .5f) Land(drive.X - 1.6f, Min(drive.Z, drive.Z + ahead.Z * reach), drive.X + 1.6f, Max(drive.Z, drive.Z + ahead.Z * reach), 1.5f, walk, (_, _) => .085f, (_, _) => new(.35f, 0, 0, .2f));
            string[] cars = ["offroad.2", "coupe.2", "van.2", "pickup.2", "sedan.2", "wagon.2"]; if (Dice.Next() < .8f) Car(cars[Dice.Pick(6)], drive + ahead * Dice.In(1.5f, 6), yaw + Dice.In(-.08f, .08f));
            // Foundation shrubs, and a path to the porch.
            for (int k = 0; k < (fine ? 5 : 2); k++) Tree("hazel-shrub.0", new Vector3(x, .05f, z) + side * Dice.In(-l * .5f, l * .5f) + ahead * (d * .5f + Dice.In(.7f, 1.2f)), Dice.In(.35f, .7f), new Vector3(.6f, .72f, .45f));
        }
        for (int i = 0; i < 6; i++) Home(5 - i * 21, -8.5f, 0, i < 4);
        for (int i = 0; i < 7; i++) Home(5 - i * 21, -45.5f, PI, i < 3);
        for (int i = 0; i < 7; i++) Home(4 - i * 21, -83, 0, false);
        for (int i = 0; i < 5; i++) Home(4 - i * 21, -119, PI, false);
        for (int i = 0; i < 4; i++) { Home(44 + i * 21, -8.5f, 0, i < 1); Home(44 + i * 21, -45.5f, PI, false); if (i < 3) Home(44 + i * 21, -83, 0, false); }
        for (int i = 0; i < 120; i++)
        {
            float x = Dice.In(-120, 125), z = Dice.In(-142, 2); if (Abs(x - R) < 6.5f) x += 13; foreach (float c in cross) if (Abs(z - c) < 7) z = c - 8.5f;
            foreach (float row in (float[])[-8.5f, -45.5f, -83, -119]) if (Abs(z - row) < 7) z = row - Dice.In(8, 11);
            Tree(z > -75 && x > -75 && x < 75 ? "sugar-maple.0" : i % 4 == 0 ? "plane-tree.2" : "sugar-maple.2", new(x, 0, z), Dice.In(.45f, .85f), new Vector3(.55f, .68f, .42f) * Dice.In(.75f, 1.1f));
        }
        foreach (var (x, z) in ((float, float)[])[(-6.5f, 1.4f), (-49, 1.4f)]) Tree("sugar-maple.0", new(x, 0, z), Dice.In(.5f, .62f), new(.56f, .68f, .42f));
        // The town goes on: more streets behind and on both sides, the old centre on the right, woods at the end.
        Free = static (x, z) => z < -140 || x is < -150 or > 128;
        Homes(-1000, 1000, -212, -1020, [R, -82, -188, -294, -400, -506, -612, 130, 236, 342, 448, 554, 660], 74, .92f); Homes(134, 460, 10, -150, [236, 342]); Homes(-420, -154, 10, -150, [-188, -294]);
        Far.Church(new(96, 0, -232), .2f); Far.Tower(new(176, 0, -330)); Far.Elevator(new(300, 0, -560), .3f); Free = static (_, _) => true; Centre(new(210, 0, -400), 12, 190); Free = static (x, _) => Abs(x - R) > 12; Fields(-1500, 1500, -1030, -1900, 240, 190); Woods(-1300, 1300, -1040, 200, 420); Woods(-2200, 2200, -1900, 260, 420); Highway(false, R, -2600, -1000); Free = static (_, _) => true;
        Vector3[]? last = null; for (int i = 0; i < 6; i++) { var ties = UtilityPole(new(R - W - 2.9f, .05f, 34 - i * 32.4f), -Vector3.UnitZ); if (last != null) Wires(last, ties, 14); last = ties; }
        Works.Pole(Spark - new Vector3(-.2f, 1.1f, .3f), Spark - new Vector3(-.2f, .15f, .3f), .5f, Stuff.Tank, Works.Never, -1, new(.55f, .58f, .58f, 1));
        Car("wagon.2", new(R + 1.9f, .05f, -24), PI); Car("sedan.2", new(R + 1.9f, .05f, -36), PI); Car("pickup.2", new(R - 1.7f, .05f, -2), 0); Car("sedan.2", new(-22, .05f, 11.8f), PI / 2);
        // Picket fences between the gardens.
        for (int i = 0; i < 5; i++) for (float z = -13; z > -26; z -= .22f) { float x = -5.6f - i * 21; if (i < 2 || Dice.Next() < .5f) Works.Beam(new(x, .05f, z), new(x, 1.15f, z), .09f, .02f, Stuff.Trim, 1500, -1, Vector3.UnitZ, null, false); }
        Puffs.Fill(new(0, 22, -40), new(80, 24, 80), 2600); Puffs.Rain(900);
        Strike(new(190, 0, -620), 520, 3.4f);
        Score.Add(("arc", Spark, 1, 1.5f)); Ready();
    }

    void Car(string name, Vector3 at, float yaw)
    {
        Vector3[] paints = [new(.36f, .02f, .015f), new(.55f, .56f, .56f), new(.03f, .035f, .04f), new(.06f, .09f, .15f), new(.62f, .60f, .55f), new(.10f, .13f, .10f)];
        var size = Props.Size(name); var half = (size.Max - size.Min) * .5f; at.Y = .05f + half.Y;
        var body = new Pieces.Body { At = at, Was = at, Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), Turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), Half = half * new Vector3(.92f, 1, .96f), Mass = 1750, Lift = .12f, Grip = 1.1f };
        Pieces.Bodies.Add(body); var offset = Matrix4x4.CreateTranslation(0, -half.Y, 0); Carried.Add((body, Props.Add(name, offset * body.Pose(1), paints[Dice.Pick(6)], .6f), offset));
    }

    protected override void Act(float t)
    {
        int tick = (int)Round((t - 1.5f) * 60);
        if (tick == 0) { Puffs.Sparks(Spark, new(3, 2, 2), 17, 330, 1.9f); Ropes[4].Cut = 1; Ropes[6].Cut = 12; }
        if (tick is > 0 and < 150 && tick % 9 < 4) Puffs.Sparks(Spark, new(4, 1, 2), 9, 9, 1.4f);
        Bolt = new(190, -620, 0, Flash(t, 3.4f) * .8f);
        Power = .0f;
    }

    protected override void Lamps(float t, List<LocalLight> lights)
    {
        float k = t - 1.5f; if (k is > 0 and < 2.6f) lights.Add(LocalLight.Point(Spark + new Vector3(0, .3f, .8f), new Vector3(1, .82f, .6f) * (300 * Exp(-k * 5) + 46 * (.5f + .5f * Sin(t * 83)) * (Sin(t * 41) > -.3f ? 1 : .1f)), 38, true));
    }

    public override (Vector3, Vector3, float) Camera(float t)
    {
        float k = Smooth(-1.5f, 7, t); return (Vector3.Lerp(new(6, 31, 88), new(-2, 20, 82), k), Vector3.Lerp(new(-14, 45, -80), new(-10, 42, -60), k), 58);
    }
}
