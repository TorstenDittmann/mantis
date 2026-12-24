namespace MantisProject;

/// <summary>Shot four. The water tower: one leg buckles, the tank comes down whole and bursts on the street.</summary>
public sealed class Tower : Set
{
    const float High = 25, Radius = 5.6f; const int Legs = 6;
    readonly Pieces.Body _tank; readonly List<(int Piece, float Height)> _frame = [];
    float _angle, _rate; Vector3 _axis = Vector3.UnitZ, _pivot; bool _falling, _burst; readonly int _shell; float _wet; readonly Flood _flood; readonly List<Pieces.Body> _cars = [];
    static readonly Vector3 Foot = new(0, .1f, 0);

    public Tower() : base(51, 170)
    {
        Storm.Start = new(-74, 0, -176); Storm.Travel = new(7, 0, 14); Storm.Base = 175; Storm.Wall = 94; Storm.Core = 27; Storm.Speed = 104; Storm.DustHeight = 17; Storm.DustAmount = 1; Storm.Lean = new(-26, -20); Storm.Clock = 200;
        Weather = new() { Sun = Vector3.Normalize(new(.8f, .5f, .25f)), Level = .74f, SunColor = new(.56f, .49f, .40f), Haze = new(.32f, .335f, .33f, .0015f), Rain = .5f, Puddles = .85f };
        Pieces.Ground = static (_, _) => .05f;
        Highway(true, 18.2f, -900, -160); Highway(true, 18.2f, 160, 900); Land(-160, 14, 160, 22.4f, 1.2f, Asphalt(1), (_, _) => .05f, (x, z) => new(0, 0, 1, .3f * Smooth(2.5f, 4.2f, Abs(z - 18.2f))), (x, z) => new(z - 18.2f, x));
        Land(-160, 12, 160, 14, 1, Pavement(.5f), (_, _) => .14f, (_, _) => default); Land(-160, 22.4f, 160, 24.4f, 1, Pavement(.5f), (_, _) => .14f, (_, _) => default);
        Land(-13, -14, 15, 12, 1.2f, Gravel(.7f), (_, _) => .07f, (x, z) => new(Forms.Noise(x * .3f, z * .3f, 3) * .6f, 0, 0, 0));
        Land(-900, -780, 700, 12, 10, Lawn(.3f), (_, _) => .05f, (x, z) => new(Forms.Noise(x * .1f, z * .1f, 4) * .8f, 0, 0, 0)); Land(-260, 24.4f, 260, 110, 5, Lawn(.3f), (_, _) => .05f, (x, z) => new(.3f, 0, 0, 0));

        _tank = new() { At = new(0, High + 4.2f, 0), Was = new(0, High + 4.2f, 0), Half = new(4.9f, 4.4f, 4.9f), Mass = 260000, Free = false, Tough = 3, Lift = .05f, Grip = .8f };
        Pieces.Bodies.Add(_tank); int first = Pieces.Count; float base0 = High;
        Vector3 On(float a, float r, float y) => new(Cos(a) * r, y, Sin(a) * r);
        // Shell: rings of plates. The name is painted on the ring in the middle, toward the camera.
        const int N = 36; float w = 2 * PI * Radius / N * 1.012f;
        for (int i = 0; i < N; i++)
        {
            float a = i * 2 * PI / N; var o = On(a, 1, 0); var x = new Vector3(o.Z, 0, -o.X); // cross(x, up) faces out
            for (int ring = 0; ring < 3; ring++)
            {
                float y = base0 + 1.2f + ring * 2.05f; int letters = 18, k = (int)Round((a - (PI / 2 - PI * .06f)) / (2 * PI / N)); // The middle of the name.
                if (ring == 1 && Math.Abs(k + .5f) < letters / 2f + .01f)
                {
                    int slot = letters / 2 - 1 - k; var s = Sheet.Tank; Works.Sign(On(a, Radius, y + 1.02f), x * w, Vector3.UnitY * 2.06f, .03f, new(s.X + s.Z * slot / letters, s.Y, s.Z / letters, s.W), false, 5000); continue;
                }
                Works.Skin(On(a, Radius + .015f, y) - x * (w * .5f), x * w, Vector3.UnitY * 2.06f, .03f, Stuff.Tank, new(.82f, .87f, .88f, 1), 5000, 1100, null, 3, 1, 1, (_, _) => -1);
            }
            // Walkway and railing.
            Works.Block(On(a, Radius + .55f, base0 + 1.1f), new(1.13f, .05f, 1.0f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -a + PI / 2), Stuff.Steel, 5000, -1, new(.7f, .72f, .74f, 1), 300);
            Works.Beam(On(a, Radius + 1, base0 + 1.1f), On(a, Radius + 1, base0 + 2.2f), .05f, .05f, Stuff.Steel, 5000, -1, Vector3.UnitX, null, false);
            foreach (float y in (float[])[1.65f, 2.2f]) Works.Beam(On(a, Radius + 1, base0 + y), On(a + 2 * PI / N, Radius + 1, base0 + y), .045f, .045f, Stuff.Steel, 5000, -1, Vector3.UnitY, null, false);
        }
        Works.Disc(new(0, base0 + 8.55f, 0), Radius * 2 + .2f, 2.5f, Stuff.Tank, new(.60f, .66f, .68f, 1), 5000); Works.Disc(new(0, base0 + .1f, 0), Radius * 2, -2.4f, Stuff.Tank, new(.72f, .77f, .78f, 1), 5000);
        Works.Pole(new(0, base0 + 9.7f, 0), new(0, base0 + 10.6f, 0), .5f, Stuff.Tank, 5000);
        int tank = _shell = Pieces.Count;
        // Legs lean outward toward the ground. Struts at three heights, rods crosswise between them.
        float Lean(float y) => 7.4f - 2.0f * y / High;
        for (int l = 0; l < Legs; l++)
        {
            float a = l * 2 * PI / Legs + .26f, b = a + 2 * PI / Legs;
            for (int s = 0; s < 4; s++)
            {
                float y0 = s * High / 4, y1 = (s + 1) * High / 4 + (s == 3 ? 1.3f : 0);
                void Frame(int piece) => _frame.Add((piece, (y0 + y1) * .5f)); var steel = new Vector4(.95f, .98f, 1, 1);
                Frame(Works.Pole(On(a, Lean(y0), y0), On(a, Lean(y1), y1), .46f, Stuff.Steel, Works.Never, -1, steel, 900));
                Frame(Works.Pole(On(a, Lean(y1), y1 - (s == 3 ? 1.3f : 0)), On(b, Lean(y1), y1 - (s == 3 ? 1.3f : 0)), .22f, Stuff.Steel, Works.Never, -1, steel, 900));
                Frame(Works.Pole(On(a, Lean(y0), y0), On(b, Lean(y1), y1), .05f, Stuff.Steel, Works.Never, -1, steel, 3000)); Frame(Works.Pole(On(b, Lean(y0), y0), On(a, Lean(y1), y1), .05f, Stuff.Steel, Works.Never, -1, steel, 3000));
            }
            Works.Block(On(a, Lean(0), .25f), new(1.3f, .7f, 1.3f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -a), Stuff.Concrete, Works.Never);
        }
        for (int s = 0; s < 4; s++) _frame.Add((Works.Pole(new(0, s * High / 4, 0), new(0, (s + 1) * High / 4 + (s == 3 ? 1 : 0), 0), 1.1f, Stuff.Tank, Works.Never, -1, new(.80f, .84f, .85f, 1), 500), (s + .5f) * High / 4));
        for (int i = first; i < Pieces.Count; i++) if (i < tank) Pieces.Ride(_tank, i);
        foreach (var (p, _) in _frame) Pieces.Ride(_tank, p);

        // Around it: pump house, tanks, a fence, homes, trees, cars.
        Works.House(new(-9.5f, .06f, 6), PI / 2, 5.5f, 4.2f, 1, Stuff.Siding, new(.72f, .22f, .16f), new(.5f, .5f, .52f), 1.0f, true);
        for (int i = 0; i < 9; i++) Works.Block(new(3 + i * 1.25f, .6f, 9.8f), new(1.1f, 1.0f, 1.0f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, Dice.In(-.1f, .1f)), Stuff.Board, 2600, -1, null, 220);
        for (float x = -13; x <= 15; x += 2.4f) { Works.Pole(new(x, 0, 11.4f), new(x, 2, 11.4f), .06f, Stuff.Steel, 6500); if (x < 14) foreach (float y in (float[])[.3f, 1.1f, 1.95f]) Works.Pole(new(x, y, 11.4f), new(x + 2.4f, y, 11.4f), .035f, Stuff.Steel, 5500, Pieces.Count - 1); }
        Vector3[] paints = [new(1.2f, 1.25f, 1.25f), new(.55f, .70f, .78f), new(1.18f, 1.06f, .8f), new(.68f, .8f, .66f)];
        for (int i = 0; i < 10; i++) { float x = i < 5 ? -34 - (i % 5) * 20 : 30 + (i % 5) * 20; Works.House(new(x, .05f, 1.5f), 0, 12, 8.5f, 1 + i % 2, i % 2 == 0 ? Stuff.Siding : Stuff.Clapboard, paints[i % 4], new(.55f + .1f * (i % 2), .54f, .54f), Min(Dice.In(.85f, 1.1f), Hold(x, 1.5f, 2700)), i is 0 or 5); }
        for (int i = 0; i < 12; i++) Works.House(new(-120 + i * 20, .05f, -46), i % 2 * PI, 11, 8, 1 + i % 3 / 2, Stuff.Siding, paints[(i * 3) % 4], new(.6f, .56f, .54f), Min(.85f, Hold(-120 + i * 20, -46, 2700)), false);
        string[] cars = ["wagon.2", "saloon.0", "van.2"];
        for (int i = 0; i < 6; i++) Park(cars[i % 3], new(-38 + i * 13 + Dice.In(-2, 2), .05f, i % 2 == 0 ? 15.6f : 20.8f), i % 2 == 0 ? PI / 2 : -PI / 2, i % 3 == 0 ? new(.05f, .06f, .08f) : i % 3 == 1 ? new(.52f, .53f, .53f) : new(.32f, .03f, .02f));
        for (int i = 0; i < 130; i++) { float x = Dice.In(-130, 130), z = i < 26 ? Dice.In(26, 40) : Dice.In(-120, -10); if (Abs(x) < 17 && z > -20) x += 34 * MathF.Sign(x + .01f); if (z > 25 && Abs(x - 22) < 22) z += 40; if (z > 40 && Abs(x - 25) < 34) continue; Tree(z > -45 && Abs(x) < 70 ? "sugar-maple.0" : i % 4 == 0 ? "plane-tree.2" : "sugar-maple.2", new(x, 0, z), Dice.In(.5f, 1), new Vector3(.55f, .68f, .42f) * Dice.In(.8f, 1.1f)); }
        for (int i = 0; i < 26; i++) Tree("hazel-shrub.0", new(Dice.In(-12, 52), 0, i < 20 ? Dice.In(70, 90) : Dice.In(26, 34)), Dice.In(.4f, .95f), new Vector3(.55f, .66f, .42f) * Dice.In(.8f, 1.1f));
        Tree("sugar-maple.0", new(41, 0, 27.5f), .75f, new(.56f, .68f, .42f));
        for (int i = 0; i < 14; i++) { float x = -150 + i * 21; if (Abs(x) > 20) Far.House(new(x, .05f, -22), PI); }
        Free = static (x, z) => z < -62 || Abs(x) > 135; Homes(-1100, 620, -88, -760, [-914, -808, -702, -596, -490, -384, -278, -172, -66, 40, 146, 252, 358, 464], 74, .94f); Homes(138, 460, 18.2f, -70, [252, 360]); Homes(-560, -138, 18.2f, -70, [-280, -386]);
        Free = static (_, _) => true; Far.Church(new(66, 0, -140), -.2f); Far.Elevator(new(170, 0, -420), .2f); Centre(new(40, 0, -300), 14, 230); Woods(-1500, 900, -780, 200, 420); Fields(-2300, 1300, -770, -1700, 240, 190); Woods(-2800, 1600, -1700, 260, 420);
        Vector3[]? last = null; for (int i = 0; i < 10; i++) { var ties = UtilityPole(new(-130 + i * 30, .05f, 24.9f), Vector3.UnitX, 10); if (last != null) Wires(last, ties, 14); last = ties; }
        // Where the water can run: over road and lawn, along the kerbs and around the houses.
        _flood = new(Look, -34, -10, 62, 70, (x, z) => z is > 12 and < 14 or > 22.4f and < 24.4f ? .14f : z < 5.8f && (x is > 23.5f and < 36.5f or < -27.5f || x > 43.5f && x < 56.5f) || x is > -12 and < -7 && z is > 2.5f and < 9 ? 6 : z > 24.4f ? .05f + .10f * Forms.Noise(x * .16f, z * .16f, 6) + .06f * Forms.Noise(x * .6f, z * .6f, 7) : .05f + .05f * Forms.Noise(x * .3f, z * .3f, 8), (x, z) => (z is > 12 and < 24.4f ? .004f : .009f) * (.3f + 2 * Forms.Noise(x * .5f, z * .5f, 12)));
        Puffs.Fill(new(5, 20, 0), new(55, 22, 50), 2600); Puffs.Rain(800);
        Score.Add(("groan", new(0, 14, 0), 1, .15f)); Score.Add(("groan", new(6, 12, 0), .9f, 1.4f)); Ready();
        _pivot = Foot;
    }

    protected override void Act(float t)
    {
        Bolt = new(-300, -700, 0, Flash(t, 1.1f)); Power = 0;
        var top = new Vector3(0, High + 4, 0); const float dt = 1f / 60;
        if (!_falling && t > -1.3f)
        {
            // Wind on tank and frame, against what the windward legs can hold back: anchor bolts in old concrete.
            var w = Storm.Wind(top, t); float moment = .6f * w.LengthSquared() * .7f * (2 * Radius * 8 + 60) * High, holds = 2600000 * 5.5f * .82f;
            if (moment > holds || t > -.6f)
            {
                _falling = true; var d = Vector3.Normalize(new(w.X, 0, w.Z)); d = Vector3.Normalize(Vector3.Lerp(d, Vector3.Normalize(new(.42f, 0, .9f)), .88f)); _axis = Vector3.Cross(Vector3.UnitY, d); _pivot = d * 5.5f; _rate = .13f; Puffs.Sparks(_pivot + new Vector3(0, 6, 0), Vector3.Zero, 9, 90, 1);
                // The knee of the leeward legs folds first.
                foreach (var (p, h) in _frame) if (h < 7 && Vector3.Dot(Pieces.All[p].At, d) > 2.5f) { Pieces.Release(_tank, p, Storm, t); Pieces.All[p].Speed *= .2f; }
            }
        }
        if (_falling && !_tank.Free)
        {
            // An inverted pendulum on the leeward feet. The frame folds, so the tank also sinks.
            _rate += (9.81f / 24 * Sin(_angle + .10f) + .02f) * dt; _angle += _rate * dt; var turn = Quaternion.CreateFromAxisAngle(_axis, _angle); float sink = 1 - .24f * Smooth(.1f, 1.1f, _angle);
            var was = _tank.At; _tank.Turn = turn; _tank.At = _pivot * (1 - sink * 0) + Vector3.Transform(new Vector3(0, (High + 4.2f) * sink, 0) - _pivot, turn); if (_tank.At == was) return; _tank.Speed = (_tank.At - was) / dt; _tank.Spin = _axis * _rate;
            foreach (var (p, h) in _frame) if (h < 9 && _angle > .12f + .4f * Forms.Noise(p * .77f, 3, 8)) Pieces.Release(_tank, p, Storm, t);
            if (_tank.At.Y < 7.2f) _tank.Free = true;
        }
        if (_tank.Free && !_burst && _tank.Hit > 1) { _burst = true; Score.Add(("burst", _tank.At, 1, t)); Pieces.Shake(_tank, Storm, t, 9); Pieces.Split(_tank, 7, Storm, t, i => i < _shell); for (int i = 0; i < 70; i++) { var a = Dice.In(0, 2 * PI); Puffs.Add(new Vector3(_tank.At.X, .6f, _tank.At.Z) + new Vector3(Cos(a), 0, Sin(a)) * 6, new Vector3(Cos(a), .3f, Sin(a)) * Dice.In(6, 16), 1.5f, 5, Dice.In(1, 2.2f), new(.52f, .50f, .46f), .6f); } }
        // The load sloshes out and the steel crumples: both take the swing out of the wreck, and the frame comes apart.
        if (_burst) { _wet += dt; _tank.Spin *= .82f; _tank.Speed *= .94f; _tank.Lift = 0; foreach (var (p, h) in _frame) if (Forms.Noise(p * 1.37f, 5, 2) < _wet * .9f) Pieces.Release(_tank, p, Storm, t); }
        // Water: from the split seams while it falls, over the rim once the roof has gone, then the whole load at once.
        if (_falling && !_burst && _angle > .30f) for (int i = 0; i < 9; i++)
        {
            float a = Dice.In(0, 2 * PI); var side = new Vector3(Cos(a), 0, Sin(a)); bool rim = _angle > .62f && i < 7; var o = Vector3.Transform(rim ? new Vector3(side.X, 0, side.Z) * Radius * Sqrt(Dice.Next()) * .95f + new Vector3(0, 4.2f, 0) : side * Radius + new Vector3(0, Dice.In(-3.4f, -2.2f), 0), _tank.Turn);
            if (rim && o.Y > 2.4f) continue; var up = Vector3.Transform(Vector3.UnitY, _tank.Turn);
            _flood.Throw(_tank.At + o, _tank.Speed * .92f + (rim ? up * Dice.In(2, 6) : Vector3.Normalize(o) * Dice.In(2, 5)) + Dice.Ball(), rim ? Dice.In(1.0f, 2.2f) : Dice.In(.3f, .7f), Dice.In(1.0f, 1.8f));
        }
        if (_burst && _wet < .22f)
        {
            // 620 cubic metres. The heap collapses under its own weight; the solver does the rest.
            var go = new Vector3(_tank.Speed.X, 0, _tank.Speed.Z); go *= 11 / Max(go.Length(), 1); _flood.Pour(new(_tank.At.X, 0, _tank.At.Z), 6.2f, 620 * dt / .22f, go, 11);
        }
        if (_burst && _wet < .8f) for (int i = 0; i < 60 * (1 - _wet / .85f); i++)
        {
            float a = Dice.In(0, 2 * PI), steep = Dice.Next(); var d = new Vector3(Cos(a), 0, Sin(a)); float fast = Dice.In(8, 21) * (1 - .35f * steep);
            _flood.Throw(new Vector3(_tank.At.X, Dice.In(.3f, 3.5f), _tank.At.Z) + d * Dice.In(3, 6.4f), d * fast + new Vector3(0, 2.5f + 15 * steep * steep, 0) + new Vector3(_tank.Speed.X, 0, _tank.Speed.Z) * .35f, Dice.In(.9f, 2.4f), Dice.In(.9f, 1.4f));
            if (i % 9 == 0) Puffs.Spray(new Vector3(_tank.At.X, 2, _tank.At.Z) + d * 5, d * fast * .9f + new Vector3(0, 4 + 9 * steep, 0), Dice.In(.5f, .9f), 16);
        }
        foreach (var car in _cars) _flood.Carry(car, dt);
        _flood.Step(Storm, t);
    }

    void Park(string name, Vector3 at, float yaw, Vector3 paint)
    {
        var (min, max) = Props.Size(name); var half = (max - min) * .5f; var body = new Pieces.Body { At = at + new Vector3(0, half.Y, 0), Half = half, Mass = 1500, Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), Asleep = true, Lift = .05f, Grip = .55f }; body.Was = body.At; body.Turned = body.Turn;
        Pieces.Bodies.Add(body); _cars.Add(body); var offset = Matrix4x4.CreateTranslation(0, -half.Y, 0); Carried.Add((body, Props.Add(name, offset * body.Pose(1), paint, .6f), offset));
    }

    public override void Extra(Scene scene, float t) => _flood.Draw(scene, Clamp(t * 60 + Before - Tick + 1, 0, 1));

    protected override void Lamps(float t, List<LocalLight> lights) { }

    public override (Vector3, Vector3, float) Camera(float t)
    {
        float k = Smooth(0, 6, t), fall = Smooth(.9f, 3.1f, t); return (Vector3.Lerp(new(24, 5.2f, 70), new(27, 3.6f, 64), k), Vector3.Lerp(new(-5, 25, 0), new(6, 15, 10), fall), 60);
    }
}
