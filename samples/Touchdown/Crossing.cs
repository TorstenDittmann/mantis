namespace MantisProject;

/// <summary>Shot five. The railway: bells, red lamps, a freight train, and the vortex on the line.</summary>
public sealed class Crossing : Set
{
    const float Rail = -9; readonly List<Pieces.Body> _cars = []; readonly List<Vector3> _lamps = [];
    public Crossing() : base(67, 150)
    {
        Pieces.Grade = 1.9f; Loose = 190; Firm = new(1.25f, 2.4f); Storm.Start = new(8, 0, -188); Storm.Travel = new(4.9f, 0, 22); Storm.Base = 165; Storm.Wall = 88; Storm.Core = 27; Storm.Speed = 118; Storm.DustHeight = 17; Storm.DustAmount = 1.1f; Storm.Lean = new(20, -26); Storm.Clock = 330;
        Weather = new() { Sun = Vector3.Normalize(new(-.85f, .36f, .25f)), Level = .76f, SunColor = new(.50f, .46f, .40f), Haze = new(.29f, .33f, .35f, .0012f), Rain = .7f, Puddles = .85f };
        Pieces.Ground = Height;
        // Road along z over the track along x, fields on both sides.
        Highway(false, 0, -2600, -300); Land(-4.2f, -300, 4.2f, 90, 1.1f, Asphalt(.6f), Height, (x, z) => new(Abs(z - Rail) < 2 ? .5f : 0, 0, Abs(z - Rail) < 5 ? 0 : 1, .35f * Smooth(2.4f, 4.2f, Abs(x))), (x, z) => new(x, z));
        for (int s = -1; s <= 1; s += 2)
        {
            Land(s < 0 ? -6 : 4.2f, -300, s < 0 ? -4.2f : 6, 90, 1.8f, Gravel(.6f), Height, (_, _) => new(.4f, 0, 0, 0));
            Land(s < 0 ? -420 : 6, -300, s < 0 ? -6 : 420, 90, 4, Lawn(.5f), Height, (x, z) => new(.15f + Forms.Noise(x * .08f, z * .08f, 3) * .75f, 0, 0, 0));
        }
        for (int i = -14; i < 60; i++) Props.Add("rail-track-straight.0", Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(i * TrackLength(), .22f, Rail), Vector3.One, .6f);
        // The train stands: the engine has dropped its load of power. Box cars, a tank car.
        float x = -10.5f; float top = 1.05f;
        x = 12; Vector3[] paints = [new(.95f, .95f, .95f), new(.55f, .62f, .80f), new(1.0f, .75f, .42f), new(.95f, .9f, .85f), new(.55f, .7f, .5f)];
        for (int i = 0; i < 6; i++) { _cars.Add(BoxCar(new(x + 7.6f, top, Rail), paints[i % 5], i % 2 == 0)); x += 16.4f; }
        Engine(new(-6.5f - 9, 0, Rail)); Tank(new(-6.5f - 28, 0, Rail)); Tank(new(-6.5f - 43, 0, Rail));
        Elevator(new(30, .1f, -36)); Props.Add("grain-silos.1", Turned(new(-46, 0, -52), .3f), Vector3.One, .4f); Props.Add("hay-barn.0", Turned(new(-78, 0, -84), .6f), Vector3.One, .4f);
        // One gate on each side of the line, its arm over the lane that comes toward it.
        for (int s = -1; s <= 1; s += 2)
        {
            var post = (Props.Find("railway-crossing.0", "lamp_L") + Props.Find("railway-crossing.0", "lamp_R")) * .5f; var turn = Matrix4x4.CreateRotationY(s > 0 ? 0 : PI); var foot = new Vector3(s * 5.1f, .04f, Rail + s * 4.6f) - Vector3.TransformNormal(post with { Y = 0, Z = 0 }, turn);
            Props.Add("railway-crossing.0", turn * Matrix4x4.CreateTranslation(foot), Vector3.One, .4f);
            foreach (var m in (string[])["lamp_L", "lamp_R"]) _lamps.Add(foot + Vector3.TransformNormal(Props.Find("railway-crossing.0", m) + new Vector3(0, 0, .02f), turn));
        }
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 7; i++) { float w = Props.Size("guardrail-section.1").Max.X * 2; Props.Add("guardrail-section.1", Turned(new(s * 5.4f, .02f, 6 + i * w), PI / 2), Vector3.One, .4f); }
        Vector3[]? last = null; for (int i = 0; i < 8; i++) { var ties = UtilityPole(new(-120 + i * 34, 0, Rail + 9.5f), Vector3.UnitX, 9); if (last != null) Wires(last, ties, 14); last = ties; }
        for (int i = 0; i < 26; i++) Far.Mast(new(118 + i * 34, -.5f, Rail + 9.5f), Vector3.UnitX, 34);
        // The field: maize and long grass that lean with the wind.
        for (int i = 0; i < 2600; i++)
        {
            float gx = (i % 2 == 0 ? -1 : 1) * (6.4f + 34 * Pow(Dice.Next(), 1.5f)), gz = Dice.In(-4, 30); if (i % 7 == 0) { gz = Dice.In(-60, -14); gx *= 1.6f; } string name = i % 3 == 0 ? "grass-clump.1" : "meadow-grass-patch.1"; float size = Dice.In(.8f, 1.5f), tall = Props.Size(name).Max.Y * size;
            if (gx > 11.5f && gz is > 0 and < 21) continue;
            Props.Add(name, Turned(new(gx, Height(gx, gz) - .03f, gz), Dice.In(0, 6), size), new Vector3(1.0f, .88f, .58f) * Dice.In(.75f, 1.2f), 0, "", 0, null, new(tall, .0002f, .78f, .05f));
        }
        for (int r = 0; r < 18; r++) for (int i = 0; i < 9; i++) { float w = Props.Size("corn-row.1").Max.X * 2, gx = 15 + i * w * .96f, gz = 1.5f + r * 1.05f; Props.Add("corn-row.1", Turned(new(gx, Height(gx, gz) - .05f, gz), Dice.Pick(2) * PI + Dice.In(-.05f, .05f), Dice.In(.85f, 1.1f)), new Vector3(.80f, .68f, .48f) * Dice.In(.55f, .95f), 0, "", 0, null, new(2.4f, .0002f, .75f, .06f)); }
        // The maize goes on to the end of the farm: wider rows further out, where only their tops show.
        for (int r = 0; r < 24; r++) for (int i = 0; i < 64; i++)
        {
            float w = Props.Size("corn-row.1").Max.X * 2 * 1.5f, gx = 15 + i * w * .96f, gz = (r < 7 ? 1.5f + r * 2.8f : 24 + (r - 7) * 2.8f); if (gx < 15 + 9 * w / 1.5f && gz < 21 || gx + gz * .9f < 52 || !Seen(gx, gz, 6)) continue;
            Props.Add("corn-row.1", Turned(new(gx, Height(gx, gz) - .05f, gz), Dice.Pick(2) * PI + Dice.In(-.05f, .05f), Dice.In(1.3f, 1.6f)), new Vector3(.80f, .68f, .48f) * Dice.In(.55f, .95f), 0, "", 0, null, new(3.4f, .0002f, .75f, .06f));
        }
        for (int i = 0; i < 46; i++) { float tx = Dice.In(-190, 190), tz = Dice.In(-240, -70); if (Abs(tx) < 9) tx += 20; Tree(i % 3 == 0 ? "plane-tree.2" : "sugar-maple.2", new(tx, 0, tz), Dice.In(.7f, 1.15f), new Vector3(.52f, .64f, .42f) * Dice.In(.8f, 1.1f)); }
        // A village on the far side of the line: sheds and yards by the rails, homes along the road, farms, woods.
        for (int i = 0; i < 7; i++) { float sx = -128 + i * 34; if (Abs(sx) > 18 && Abs(sx - 30) > 24) Far.Shed(new(sx, 0, -34 - i % 2 * 6), i % 3 * .03f, Dice.In(20, 28), Dice.In(11, 14), i % 2 == 0 ? new(.95f, .97f, 1) : new(.75f, .42f, .34f)); }
        for (int k = -1; k <= 1; k += 2) for (float hz = -62; hz > -290; hz -= Dice.In(19, 25)) { Far.House(new(k * Dice.In(18, 22), -.05f, hz), -k * PI / 2); if (Dice.Next() < .7f) Far.House(new(k * Dice.In(48, 54), -.05f, hz + 5), k * PI / 2); }
        Free = static (hx, _) => Abs(hx) > 66; Homes(-640, 640, -120, -640, [0, -170, 170, 290, -290, 410, 530, -410, -530]); Free = static (_, _) => true;
        Far.Church(new(-33, 0, -110), .4f); Far.Tower(new(-74, 0, -190)); Far.Elevator(new(-150, 0, -150), .1f, 6); Centre(new(0, 0, -330), 10, 190); Free = static (hx, _) => Abs(hx) > 12; Woods(-900, 1100, -680, 260, 420); Fields(-1500, 2300, -940, -1900, 240, 190); Woods(-1800, 2900, -1900, 260, 500); Free = static (hx, hz) => hx > 424 && !(hz < -90 && hx < 650); Fields(420, 2600, 250, -940, 200, 150); Free = static (_, _) => true;
        for (int i = 0; i < 60; i++) { float fx = (i % 2 == 0 ? -1 : 1) * Dice.In(9, 60); Tree(i % 3 == 0 ? "plane-tree.2" : "sugar-maple.2", new(fx, 0, Dice.In(-280, -58)), Dice.In(.55f, 1), new Vector3(.52f, .64f, .42f) * Dice.In(.8f, 1.1f)); }
        for (int i = 0; i < 4; i++) Works.House(new(-26 - i * 22, .05f, -128), .1f * i, 12, 8.5f, 1 + i % 2, Stuff.Siding, new(.9f, .92f, .9f), new(.56f, .55f, .55f), Min(1, Hold(-26 - i * 22, -128, 2700)), false);
        for (int i = 0; i < 3; i++) Works.House(new(22 + i * 22, .05f, -96), .2f * i, 12, 8.5f, 1 + i % 2, Stuff.Clapboard, new(.9f, .86f, .78f), new(.6f, .55f, .52f), Min(.9f, Hold(22 + i * 22, -96, 2700)), false);
        Props.Add("pickup.0", Turned(new(-2.0f, Height(-2, 14), 14), PI), new(.05f, .08f, .12f), .8f, "stop", 9); Props.Add("sedan.0", Turned(new(-2.0f, Height(-2, 22), 22.5f), PI + .05f), new(.5f, .5f, .5f), .7f, "stop", 9);
        Puffs.Fill(new(8, 16, -12), new(55, 18, 45), 2800); Puffs.Rain(1700); Strike(new(-260, 0, -620), 520, 1.6f); Strike(new(-90, 0, -900), 620, 4.9f);
        Rings = new(5.1f, 3, Rail + 4.6f); Score.Add(("horn", new(-7, 4, Rail), .8f, .7f)); Ready();
    }

    float TrackLength() { var s = Props.Size("rail-track-straight.0"); return (s.Max.Z - s.Min.Z) * .995f; }
    static float Height(float x, float z) { float bank = .42f * Smooth(6.5f, 2.2f, Abs(z - Rail)); float side = Abs(x) < 6 ? .04f : -.12f * Smooth(6, 9, Abs(x)) + .35f * Forms.Noise(x * .05f, z * .05f, 5) * Smooth(9, 30, Abs(x)); return Max(bank, side); }

    Pieces.Body BoxCar(Vector3 at, Vector3 paint, bool open)
    {
        const float L = 14.6f, W = 2.9f, H = 3.1f; int first = Pieces.Count; Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ; var tint = new Vector4(paint, 1); float strong = 9000;
        Vector3 P(float x, float y, float z) => at + new Vector3(x, y, z);
        Works.Skin(P(-L / 2, 0, W / 2), X * L, Y * H, .05f, Stuff.Car, tint, strong, 2400, null, 1.62f, 2, 1); Works.Skin(P(L / 2, 0, -W / 2), -X * L, Y * H, .05f, Stuff.Car, tint, strong, 2400, null, 1.62f, 2, 1);
        Works.Skin(P(L / 2, 0, W / 2), -Z * W, Y * H, .05f, Stuff.Car, tint, strong, 2400, null, 1.5f, 2, 1); Works.Skin(P(-L / 2, 0, -W / 2), Z * W, Y * H, .05f, Stuff.Car, tint, strong, 2400, null, 1.5f, 2, 1);
        for (int s = -1; s <= 1; s += 2) Works.Skin(P(-L / 2 * s, H, W / 2 * s), X * s * L, Vector3.Normalize(new Vector3(0, .28f, -W / 2 * s)) * 1.49f, .05f, Stuff.Corrugated, new(.8f, .8f, .8f, 1), strong, 2000, null, 1.8f, 2, 1);
        Works.Block(P(0, -.12f, 0), new(L, .24f, W), Quaternion.Identity, Stuff.Steel, Works.Never, -1, new(.5f, .5f, .5f, 1), 900);
        for (int s = -1; s <= 1; s += 2)
        {
            Works.Sign(P(-3.9f, 1.95f, W / 2 * s + .035f * s), X * s * 5.0f, Y * .92f, .02f, Sheet.Rail, false, strong); Works.Sign(P(4.2f, 1.2f, W / 2 * s + .035f * s), X * s * 2.6f, Y * .62f, .02f, Sheet.Number, false, strong);
            Works.Block(P(.3f, H * .48f, (W / 2 + .07f) * s), new(2.7f, H * .92f, .06f), Quaternion.Identity, Stuff.Car, strong, -1, tint * new Vector4(.85f, .85f, .85f, 1), 900);
            for (int k = 0; k < 2; k++) Works.Beam(P(-1.5f, .02f + k * (H - .05f), (W / 2 + .1f) * s), P(3.4f, .02f + k * (H - .05f), (W / 2 + .1f) * s), .1f, .06f, Stuff.Steel, strong, -1, Y, null, false);
            for (int k = 0; k <= 9; k++) Works.Beam(P(-L / 2 + L * k / 9, 0, (W / 2 + .025f) * s), P(-L / 2 + L * k / 9, H, (W / 2 + .025f) * s), .07f, .06f, Stuff.Car, strong, -1, X, tint * new Vector4(.8f, .8f, .8f, 1), false);
            // Bogies.
            float bx = s * (L / 2 - 2.1f); for (int e = -1; e <= 1; e += 2) { Works.Block(P(bx, -.56f, e * .98f), new(2.5f, .34f, .16f), Quaternion.Identity, Stuff.Steel, strong, -1, new(.35f, .33f, .32f, 1), 2000); for (int a = -1; a <= 1; a += 2) Works.Pole(P(bx + a * .85f, -.62f, e * .74f - .06f), P(bx + a * .85f, -.62f, e * .74f + .06f), .84f, Stuff.Steel, strong, -1, new(.6f, .58f, .56f, 1), 1500); }
        }
        var middle = at + new Vector3(0, H * .5f - .4f, 0); var body = new Pieces.Body { At = middle, Was = middle, Half = new(L / 2, H / 2 + .62f, W / 2), Mass = 23000, Lift = .75f, Drag = 1.3f, Tough = 5.5f, Grip = .55f, Free = false };
        Pieces.Bodies.Add(body); for (int i = first; i < Pieces.Count; i++) Pieces.Ride(body, i); return body;
    }

    void Engine(Vector3 at) => Props.Add("diesel-locomotive.1", Turned(at + new Vector3(0, .52f, 0), PI / 2), Vector3.One, .5f, "lit", 10);
    void Tank(Vector3 at) => Props.Add("rail-tank-wagon.1", Turned(at + new Vector3(0, .52f, 0), PI / 2), Vector3.One, .7f);

    /// <summary>A wooden grain elevator in metal cladding: a tall leg house over bins, and a drive shed.</summary>
    void Elevator(Vector3 at)
    {
        int first = Pieces.Count, id = Works.Building = Pieces.NewBuilding(); Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ; float w = 11, d = 10, h = 19, hw = 5, hh = 8; var tint = new Vector4(1.05f, 1.1f, 1.12f, 1);
        Vector3 P(float x, float y, float z) => at + new Vector3(x, y, z); var post = new List<(Vector3 At, int I)>();
        int Near(Vector3 p) { int best = -1; float m = 1e9f; foreach (var (a, i) in post) { float e = Vector3.DistanceSquared(a, p); if (e < m) (m, best) = (e, i); } return best; }
        void Box(float x0, float z0, float bw, float bd, float y0, float bh, float hold)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector3 c = side switch { 0 => P(x0, y0, z0 + bd), 1 => P(x0 + bw, y0, z0 + bd), 2 => P(x0 + bw, y0, z0), _ => P(x0, y0, z0) }, x = side switch { 0 => X, 1 => -Z, 2 => -X, _ => Z }; float len = side % 2 == 0 ? bw : bd; var n = Vector3.Cross(x, Y);
                int floors = (int)Round(bh / 3.2f), studs = (int)(len / 1.3f);
                for (int f = 0; f < floors; f++) for (int i = 0; i <= studs; i++) { var a = c + x * (len * i / studs) - n * .1f + Y * (bh * f / floors); int k = Works.Beam(a, a + Y * (bh / floors), .14f, .1f, Stuff.Lumber, hold * 1.45f, f > 0 ? Near(a) : -1, x); post.Add((a + Y * (bh / floors) * .6f, k)); }
                for (int f = 0; f < floors; f++) Works.Beam(c + Y * (bh * f / floors) - n * .16f, c + x * len + Y * (bh * f / floors) - n * .16f, .16f, .06f, Stuff.Lumber, hold * 1.5f, -1, Y);
                Works.Skin(c, x * len, Y * bh, .025f, Stuff.Corrugated, tint, hold, 1400, Steps(len, 1.05f), Steps(bh, 3.1f), null, 1, 1, (u, v) => Near(c + x * u + Y * v));
            }
        }
        float[] Steps(float a, float b) { int n = Math.Max(1, (int)Round(a / b)); return [.. Enumerable.Range(0, n + 1).Select(i => a * i / n)]; }
        void Roof(float x0, float z0, float bw, float bd, float y, float rise, float hold)
        {
            for (int s = -1; s <= 1; s += 2) { Vector3 up = Vector3.Normalize(new Vector3(0, rise, -bd / 2 * s)); float len = Sqrt(bd * bd / 4 + rise * rise) + .4f; Works.Skin(P(x0 + bw / 2 - (bw / 2 + .3f) * s, y, z0 + bd / 2 + bd / 2 * s) - up * .4f, X * s * (bw + .6f), up * len, .03f, Stuff.Corrugated, new(.75f, .76f, .78f, 1), hold, 1400, Steps(bw + .6f, 1.05f), Steps(len, 3), null, 1, 1, (u, _) => Near(P(x0 + u, y, z0 + bd / 2))); }
            for (int e = 0; e < 2; e++) for (int r = 0; r < 4; r++) { float half = bd / 2 * (1 - (r + .5f) / 4); Works.Skin(P(x0 + bw * e, y + rise * r / 4, z0 + bd / 2 + (e == 0 ? -half : half)), (e == 0 ? Z : -Z) * half * 2, Y * (rise / 4), .025f, Stuff.Corrugated, tint, hold, 1400, null, 1.7f, 1, 1, (_, _) => Near(P(x0 + bw * e, y, z0 + bd / 2))); }
        }
        Box(-w / 2, -d / 2, w, d, 0, h, 6600); Roof(-w / 2, -d / 2, w, d, h, 2.6f, 4700); Box(-hw / 2, -2.4f, hw, 4.8f, h + .8f, hh, 5600); Roof(-hw / 2, -2.4f, hw, 4.8f, h + .8f + hh, 1.8f, 4200);
        Box(w / 2, -4, 7, 8, 0, 6, 3000); Roof(w / 2, -4, 7, 8, 6, 1.6f, 2500);
        Works.Sign(P(0, h - 2.6f, d / 2 + .05f), X * 9.6f, Y * 1.75f, .06f, Sheet.Feed, false, 3300); Works.Sign(P(0, h - 7, d / 2 + .05f), X * 5, Y * 1.07f, .05f, Sheet.Farm, false, 3000);
        // The head house goes first, then the bins lean over their foundation. The shed only loses its skin.
        var bins = Works.Topple(first, Pieces.Count, id, at, 5200, p => p.Y < at.Y + h + .5f && p.X < at.X + w / 2 + .2f); var head = Works.Topple(first, Pieces.Count, id, at + Y * (h + .8f), 3900, p => p.Y > at.Y + h && p.X < at.X + w / 2); head.Under.Add(bins);
        Works.Building = 0;
    }

    protected override void Act(float t)
    {
        // Couplers and brakes hold a car until the wind lifts it off its bogies.
        foreach (var c in _cars)
        {
            if (c.Free) continue; var w = Storm.Wind(c.At + new Vector3(0, 1, 0), t); float side = .6f * w.Z * w.Z * 14.6f * 4 * 1.3f * 2.1f, lift = .6f * w.LengthSquared() * 14.6f * 2.9f * .75f + w.Y * 900;
            if (side + lift * 1.45f > c.Mass * 9.81f * 1.45f && t > -.6f) { if (!_cars.Any(o => o.Free)) Score.Add(("haul", c.At, 1, t)); c.Free = true; c.Speed = new(0, .4f, 0); Puffs.Sparks(c.At - new Vector3(0, 1.6f, 0), w * .1f, 9, 60, 1); }
        }
        foreach (var c in _cars) if (c.Hit > 3) { Puffs.Sparks(c.At - new Vector3(0, 1.5f, 0), c.Speed * .5f, 11, 45, 1.1f); for (int i = 0; i < 6; i++) Puffs.Add(c.At + Dice.Ball() * new Vector3(6, 1, 1.5f), c.Speed * .4f + Dice.Ball() * 3, 1.2f, 4, 2, new(.35f, .30f, .24f), .5f); }
        Bolt = t < 3.5f ? new(-260, -620, 0, Flash(t, 1.6f)) : new(-90, -900, 0, Flash(t, 4.9f)); Power = 1;
    }

    protected override void Lamps(float t, List<LocalLight> lights)
    {
        for (int i = 0; i < _lamps.Count; i++) { float on = Smooth(-.25f, .25f, Sin(t * 5.6f + (i % 2) * PI)); if (on > .03f) lights.Add(LocalLight.Point(_lamps[i] + new Vector3(0, 0, i < 2 ? -.35f : .35f), new Vector3(1, .05f, .03f) * 13 * on, 15)); }
    }

    public override void Extra(Scene scene, float t)
    {
        _lens ??= new(Forms.Tube(16).Item1, Forms.Tube(16).Item2) { Shading = Look.Of(Stuff.Lamp) };
        scene.Batches.Add(new(_lens, [.. _lamps.Select((p, i) => new Instance(Matrix4x4.CreateScale(.21f, .05f, .21f) * Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(p), new(1, .035f, .02f, 26 * Smooth(-.25f, .25f, Sin(t * 5.6f + (i % 2) * PI)))))]));
    }
    Mesh? _lens;

    public override (Vector3, Vector3, float) Camera(float t)
    {
        // Up and back from the gate, then after the cars as they leave the rails.
        float k = Smooth(0, 7, t), chase = Smooth(3.0f, 6.2f, t) * .85f;
        return (Vector3.Lerp(new(1.4f, 2.0f, 5.5f), new(-9, 11, 62), k), Vector3.Lerp(Vector3.Lerp(new(14, 9, -20), new(20, 24, -20), k), new(30, 34, -20), chase), 60);
    }
}
