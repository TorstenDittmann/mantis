using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Orders { Stands, Rises, Forward, Wheels, Volley, Turns, Back, Lost, Home, Broken }
internal enum Soldiers { Lies, Rises, Ranks, Thrusts, Shoves, Reels, Bitten, Falls, Goes }

/// <summary>
/// One of the armies of the marsh, as far as it fights: six spears, and one behind them who gives the orders. It is one opponent with seven bodies. It keeps its line, goes forward to the beat of a drum, thrusts together,
/// falls back to close its gaps, and turns when somebody comes round its side. One gets into it by turning a point aside, by hewing through a shaft, or from the side. Without an order it does not know what to do.
/// </summary>
internal sealed class Host
{
    /// <summary>Ticks from one beat of the drum to the next.</summary>
    public const int Beat = 34;
    public const int Many = 6;
    /// <summary>How far apart they stand, and how far the second rank is behind the first.</summary>
    private const float Apart = .84f, Deep = 1.25f;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; public readonly int Side;
    public readonly Soldier[] Men; public Soldier? Chief { get; private set; }
    public Orders Order { get; private set; } = Orders.Stands; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The middle of the front rank, and where it looks.</summary>
    public Vector3 Middle, Face;
    /// <summary>What the drum has said, for the pictures and the tests: the tick of the last beat, and how loud it was.</summary>
    public (int Age, float Loud) Beaten { get; private set; } = (-999, 0);
    private int _long, _turned, _volleys, _fell, _lost, _away; private bool _second, _met; private Vector3 _to;
    public int Volleys { get; private set; } public int Fallbacks { get; private set; } public int Closed { get; private set; }

    public Host(ProjectGame w, int side, int seed)
    {
        _w = w; Side = side; _dice = new(seed, 61); Men = [.. Enumerable.Range(0, Many + 1).Select(i => new Soldier(w, this, i, i == Many))]; Chief = Men[Many];
        Middle = Post; Face = new(0, 0, -side);
        for (int i = 0; i < Men.Length; i++) Men[i].Place(Slot(i), Face);
    }
    /// <summary>Where it stands when nobody comes.</summary>
    public Vector3 Post => Marsh.Middle + new Vector3(0, 0, Side * Marsh.Front);
    public bool Fights => Order is not (Orders.Stands or Orders.Home or Orders.Broken);
    public IEnumerable<Soldier> Up => Men.Where(m => m.Stands);
    /// <summary>Who carries a spear and still stands, from the left of the front to the right of the rear.</summary>
    private readonly List<Soldier> _line = [];
    private static int Fronts(int all) => all >= 6 ? 4 : all >= 3 ? 3 : all;
    private Vector3 Slot(int i) { if (i == Many) return Middle - Scale(Face, 4.4f); int n = Math.Max(1, _line.Count == 0 ? Many : _line.Count), front = Fronts(n); return i < front ? Middle + Scale(Right(Face), (i - (front - 1) / 2f) * Apart) : Middle - Scale(Face, Deep) + Scale(Right(Face), (i - front - (n - front - 1) / 2f) * Apart); }

    private void Go(Orders order, int beats) { (Order, Ticks, _long, _met) = (order, 0, beats * Beat, false); }
    /// <summary>Somebody with a drawn blade is between the lines.</summary>
    public void Wake()
    {
        if (Order != Orders.Stands) return; _line.Clear(); _line.AddRange(Men.Where(m => m != Chief)); Middle = Post with { X = Math.Clamp(_w.Hunter.Feet.X, Marsh.Middle.X - 22, Marsh.Middle.X + 22) }; Face = new(0, 0, -Side); Go(Orders.Rises, 3);
        for (int i = 0; i < Men.Length; i++) { Men[i].Place(Slot(i), Face); Men[i].Go(Soldiers.Rises); if (!_w.Foes.Contains(Men[i])) _w.Foes.Add(Men[i]); }
    }
    /// <summary>How it was when somebody saved the game: they have gone home, or nobody is left.</summary>
    public void Ended(bool home) { Go(home ? Orders.Home : Orders.Broken, 0); Ticks = 99999; foreach (var m in Men) m.Go(Soldiers.Lies); }
    /// <summary>Somebody has struck the gong. That is the order they have waited for.</summary>
    public void Home() { if (Order is Orders.Home or Orders.Broken) return; Go(Orders.Home, 99); foreach (var m in Men) if (m.Stands) m.Go(Soldiers.Goes); }

    private void Drum(float loud) { Beaten = (Age, loud); _w.Cue("marsh-drum", Middle - Scale(Face, 9) + new Vector3(0, 1, 0), loud); }

    public void Tick()
    {
        Ticks++; Age++; var h = _w.Hunter; foreach (var m in Men) if (!_w.Foes.Contains(m)) m.Tick(); if (Order is Orders.Stands or Orders.Broken) return; if (Order == Orders.Home) { if (Ticks > 420) foreach (var m in Men) _w.Foes.Remove(m); return; }
        // Who has fallen leaves a gap until the next time they close up.
        if (Chief is { Stands: false }) { Chief = null; Go(Orders.Lost, 9); _w.Cue("breath", Middle, .8f); _w.Once("Nobody gives them an order now.", 110); }
        if (_line.RemoveAll(m => !m.Stands) is > 0 and var fell) _fell += fell;
        if (_line.Count == 0 && Chief == null) { Go(Orders.Broken, 1); _w.Hush(); return; }
        float far = Far(h.Feet, Middle); _away = far > 26 || h.Act == Act.Down ? _away + 1 : 0; if (_away > 300) { Stand(); return; }
        var to = Flat(h.Feet - Middle); float ahead = Dot(to, Face), aside = Dot(to, Right(Face)); int beat = Ticks % Beat;
        switch (Order)
        {
            case Orders.Rises: if (Ticks is 1 or Beat or 2 * Beat) Drum(.5f + .25f * (Ticks / Beat)); break;
            case Orders.Forward:
                // One pace on every beat, all with the same foot.
                if (beat == 1) Drum(.8f); if (beat < 22 && ahead > 3.0f) { float pace = (ahead > 8 ? 1.7f : .95f) / 22; Middle += Scale(Unit(Scale(Face, 1) + Scale(Right(Face), Math.Clamp(aside * .16f, -.4f, .4f))), pace); } Turn_(.007f); break;
            case Orders.Wheels: if (beat == 1) Drum(.65f); Turn_(.008f); break;
            case Orders.Volley:
                // Two strokes: the points go back, and the points go forward. Sometimes the second rank waits for half a beat.
                if (Ticks == 1) { Drum(.7f); _to = h.Feet; foreach (var m in _line) { bool rear = _line.IndexOf(m) >= Fronts(_line.Count); m.Thrusts(_second && rear ? Beat / 2 + 4 : 0, !rear || _line.Count > 3); } } if (Ticks == Soldier.Winds) Drum(1); Turn_(.004f); break;
            case Orders.Turns: Turn_(.012f); if (beat == 1) Drum(.9f); break;
            case Orders.Back:
                if (beat is 1 or 12) Drum(.55f); { var back = Scale(Face, -1.55f / 60); if (Marsh.Edge(Middle.X + back.X * 90, Middle.Z + back.Z * 90) < -3.5f) Middle += back; } Turn_(.012f); break;
            case Orders.Lost:
                // The nearest one takes up the fan, if they get the time for it.
                if (Ticks >= _long && _line.Count > 1) { Chief = _line[^1]; _line.RemoveAt(_line.Count - 1); Chief.Takes(); _lost++; Middle -= Scale(Face, .5f); Drum(1); Go(Orders.Back, 2); } else if (Ticks >= _long) Go(Orders.Lost, 9); break;
        }
        for (int i = 0; i < _line.Count; i++) _line[i].To = Slot(i); if (Chief != null) { var post = Middle - Scale(Face, 4.4f) + Scale(Right(Face), 1.2f * SinCos(Age * .013).Sin); if (Far(Chief.Feet, h.Feet) < 3.4f && Chief.Mood == Soldiers.Ranks) post = Chief.Feet + Scale(Unit(Flat(Chief.Feet - h.Feet)), 1.5f); if (_line.Count == 0)
            {
                // Nobody is left to whom he could give an order. He comes himself.
                var to_ = Flat(h.Feet - Chief.Feet); post = Length(to_) > 1.5f ? h.Feet - Scale(Unit(to_), 1.3f) : Chief.Feet; Middle = Chief.Feet; Turn_(.05f);
            }
            Chief.To = Marsh.Edge(post.X, post.Z) < -1.5f ? post : Chief.Feet; }
        if (Ticks >= _long && Order != Orders.Lost) Decide(h, ahead, aside);
    }

    private void Decide(Hunter h, float ahead, float aside)
    {
        float half = (Fronts(_line.Count) - 1) / 2f * Apart + .7f, side = MathF.Abs(aside); bool flank = ahead < 1.4f * side; bool among = ahead < 1.7f && MathF.Abs(aside) < half && ahead > -2.6f; if (_line.Count == 0) { Go(Orders.Forward, 1); return; }
        // After every loss, and after some volleys, they go back three paces and close up. With their backs to the reeds they stay.
        if (_fell > 0 && _line.Count > 1 || _volleys >= 3 + _dice.Next(0, 2)) { if (_fell > 0) Closed++; (_fell, _volleys) = (0, 0); Fallbacks++; Go(Orders.Back, 3); Sort(h); return; }
        if (among) { Go(Orders.Back, 2); Fallbacks++; return; }
        // Whoever only runs round them drives them back to the reeds, and there is no other side.
        if (flank) { if (++_turned > 4) { _turned = 0; Fallbacks++; Go(Orders.Back, 4); return; } Go(ahead < 2 ? Orders.Turns : Orders.Wheels, 2); return; } _turned = 0;
        if (ahead > 3.75f) { Go(Orders.Forward, ahead > 7 ? 3 : 1); return; }
        _second = _line.Count >= 5 && _dice.Chance(.45f); _volleys++; Volleys++; Go(Orders.Volley, _dice.Chance(.35f) ? 3 : 2); if (_second) _long += 20;
    }
    /// <summary>Whoever still has a whole spear goes to the front.</summary>
    private void Sort(Hunter h) { var sorted = _line.OrderBy(m => m.Short ? 1 : 0).ThenBy(m => Dot(m.Feet - Middle, Right(Face))).ToArray(); int front = Fronts(sorted.Length); _line.Clear(); _line.AddRange(sorted.Take(front).OrderBy(m => Dot(m.Feet - Middle, Right(Face)))); _line.AddRange(sorted.Skip(front).OrderBy(m => Dot(m.Feet - Middle, Right(Face)))); }
    private void Turn_(float fast) { var to = Flat(_w.Hunter.Feet - Middle); if (Length(to) > .8f) Face = Turn(Face, Unit(to), fast); }
    /// <summary>He has gone away. They go back to where they have always stood.</summary>
    public void Stand() { foreach (var m in Men) { m.Go(m.Stands ? Soldiers.Falls : Soldiers.Lies); _w.Foes.Remove(m); m.Mend(); } Chief = Men[Many]; Men[Many].Takes(); (_away, _fell, _volleys, _lost) = (0, 0, 0, 0); Go(Orders.Stands, 0); }

    /// <summary>One volley is one blow, however many points it has. True for the first that arrives.</summary>
    /// <summary>One of this row has met the hunter already. The others do not run their points into the same place.</summary>
    public bool Met => _met;
    public bool First() { if (_met) return false; _met = true; return true; }
    /// <summary>A shaft that is beaten aside takes the ones beside it along.</summary>
    public void Aside(Soldier from) { foreach (var m in _line) if (m != from && m.Mood == Soldiers.Thrusts && Far(m.Feet, from.Feet) < 1.3f) m.Go(Soldiers.Reels, 34); }
    public bool Loose => Order is Orders.Lost or Orders.Back;
    public override string ToString() => $"{Order} {Ticks} men {_line.Count}{(Chief != null ? "+1" : "")} volleys {Volleys} back {Fallbacks}";
}

/// <summary>One of them. He has no blood. What a blade meets is rust, rotten cloth and light.</summary>
internal sealed class Soldier(ProjectGame w, Host host, int number, bool chief) : Foe(5)
{
    public const int Skull = 0, Chest = 1, Skirt = 2, Legs = 3, Shaft = 4;
    /// <summary>When the thrust leaves, when it has arrived, and when he stands again.</summary>
    public const int Winds = Host.Beat, Arrives = Winds + 7, Ends = Arrives + 26, Shove = 24;
    public Host Host => host; public int Number => number; public bool Leads { get; private set; } = chief;
    public Soldiers Mood { get; private set; } = Soldiers.Lies; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>His spear is cut in two.</summary>
    public bool Short { get; private set; } private float _shaft; private int _wait, _rests, _near; private bool _hit; private float _past; private Vector3 _aim = new(0, 0, 1), _way;
    /// <summary>Where he belongs in the line.</summary>
    public Vector3 To;
    public RankPose Pose, Was;
    /// <summary>When he was last hurt, and where, for the light that flies out.</summary>
    public (int Age, Vector3 At) Struck_ = (-999, default); public int FellAt { get; private set; } = -999;

    public bool Stands => Mood is not (Soldiers.Lies or Soldiers.Falls or Soldiers.Goes);
    public override Vector3 Ink => new(.22f, .56f, .30f); public override bool Here => Mood is not (Soldiers.Lies or Soldiers.Falls or Soldiers.Goes); public override bool Hostile => Stands;
    public override bool Open => Mood is Soldiers.Reels or Soldiers.Bitten or Soldiers.Rises || host.Loose || Unguarded > 0;
    public override bool Dry => true; public override bool Bitten => Mood == Soldiers.Bitten; public override bool Hard(int part) => part == Shaft && !Short || part == Skull;
    public override Vector3 Head => Body[Skull].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    public override string ToString() => $"{number}{(Leads ? "!" : "")} {Mood} {Ticks} health {Health:F0}{(Short ? " cut" : "")}";

    public void Go(Soldiers mood, int rests = 60) { (Mood, Ticks, _hit, _rests) = (mood, 0, false, rests); if (mood == Soldiers.Falls) FellAt = Age; if (mood == Soldiers.Ranks) CutAt = -999; }
    /// <summary>When the last cut fell. His hat floats from then on until he stands again.</summary>
    public int CutAt { get; private set; } = -999;
    public void Place(Vector3 at, Vector3 ahead) { Feet = To = Ground.On(at); Ahead = _aim = Unit(Flat(ahead)); Mend(); Pose = Was = new(Feet, Ahead, 0, 0, 0, 0, 0, 0, Ahead); Bones(); Array.Copy(Body, Before, Body.Length); }
    public void Mend() { Health = Leads ? 26 : 13; Short = false; _shaft = 0; Array.Clear(Hurt); }
    public void Takes() { Leads = true; Health = MathF.Max(Health, 13); }
    /// <summary>The order to thrust: after how many ticks he begins, and whether he reaches over the shoulders of those before him.</summary>
    public void Thrusts(int wait, bool may) { if (Mood != Soldiers.Ranks || !may) return; Go(Soldiers.Thrusts); _wait = wait; }

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Was = Pose; Ticks++; Age++; if (Age - CutAt == 58) w.Cue("hat-water", Feet, 1); if (Mood == Soldiers.Lies) return; var h = w.Hunter; var to = Flat(h.Feet - Feet); float far = Length(to), level = Pose.Level, reach = 0, lean = 0, sway = 0, up = 1, speed = 0; var look = host.Face; var toward = far > .01f ? Unit(to) : Ahead;
        switch (Mood)
        {
            case Soldiers.Rises: up = Math.Clamp((Ticks - number % 4 * 5) / 70f, 0, 1); level = Mix(level, 0, .1f); if (Ticks == 4 + number % 4 * 5) { w.Cue("wade", Feet, .7f); Marsh.Splash(Feet, .3f, .15f); } if (Ticks > 92) Go(Soldiers.Ranks); break;
            case Soldiers.Ranks:
                speed = host.Order is Orders.Back ? 2.3f : 1.9f; bool down = !Leads && host.Order is not (Orders.Rises or Orders.Lost) && !(host.Order == Orders.Back && host.Ticks < Host.Beat * 2); level = Mix(level, Leads ? host.Order == Orders.Lost ? 0 : .75f + .25f * SinCos(MathF.Min(1, (host.Age - host.Beaten.Age) / 16f) * 3.14).Sin : down ? 1 : host.Order == Orders.Lost ? .25f + .2f * SinCos(Age * .05 + number).Sin : .18f, .12f);
                if (host.Order == Orders.Lost) look = Turn(Ahead, Around(number * 2.1 + Age * .01), .5f);
                // He may point a little to the side, but he does not leave his place for it.
                else if (Raised.On(w, this) > .3f) look = toward;
                else if (far < 6) look = Dot(toward, host.Face) > .80f ? toward : Unit(host.Face + Scale(toward, .5f));
                // Who comes under the point gets the shaft.
                _near = far < (Leads ? 1.9f : 1.35f) && Dot(toward, Ahead) > .1f ? _near + 1 : Math.Max(0, _near - 1); if (_near > (Leads ? 26 : 34) && h.Act != Act.Down && host.Order != Orders.Lost) { _near = 0; Go(Soldiers.Shoves); } break;
            case Soldiers.Thrusts:
                int t = Ticks - _wait; level = Mix(level, 1, .2f); if (t < Winds - 9) _aim = Aims(h); look = Flat(_aim); reach = t < 0 ? 0 : t < Winds ? -.30f * Easing.Smooth(t / 20f) : t < Arrives ? Mix(-.30f, .78f, Easing.OutQuad((t - Winds) / 7f)) : .78f * (1 - Easing.Smooth((t - Arrives - 7) / 19f)); if (host.Met && t >= Winds) { Slides(h); reach = MathF.Min(reach, Mix(.78f, .28f, MathF.Abs(_past))); } lean = .22f * MathF.Max(0, reach); if (t == Winds) w.Cue("whoosh", Feet + Scale(Ahead, 1.5f), .5f); if (t > Ends) Go(Soldiers.Ranks); break;
            case Soldiers.Shoves: look = Ticks < 15 ? toward : Ahead; level = Leads ? Ticks < Shove - 5 ? 1 : .6f : Mix(level, .45f, .15f); reach = Ticks < Shove - 5 ? -.25f * Ticks / 19f : Ticks < Shove + 3 ? .55f : .55f * (1 - (Ticks - Shove - 3) / 20f); lean = reach * .3f; if (Ticks == Shove - 5) w.Cue("whoosh", Head, .6f); if (Ticks > Shove + 24) Go(Soldiers.Ranks); break;
            case Soldiers.Reels: look = Ahead; if (Ticks < 30 && !Leads) Slides(h); level = Mix(level, .25f, .14f); sway = .30f * SinCos(Ticks * .20).Sin * MathF.Max(0, 1 - Ticks / 50f); lean = -.18f * MathF.Max(0, 1 - Ticks / 44f); if (Ticks < 12) Feet = Walk(Scale(_way == default ? Scale(Ahead, -1) : _way, .022f)); if (Ticks > _rests) { _way = default; Go(Soldiers.Ranks); } break;
            case Soldiers.Bitten: look = Ahead; level = Mix(level, 0, .1f); sway = .20f * SinCos(Ticks * .5).Sin; lean = .25f; if (Ticks > 110) Go(Soldiers.Reels, 40); break;
            case Soldiers.Falls: up = Math.Clamp(1 - Ticks / 34f, 0, 1); level = Pose.Level; look = Ahead; lean = .5f * (1 - up); if (Ticks == 20) { w.Cue("wade", Feet, 1); w.Cue("geta", Feet, .5f); Marsh.Splash(Feet, .5f, .25f); } if (Ticks > 36) { Go(Soldiers.Lies); up = 0; } break;
            case Soldiers.Goes:
                // He lowers the point, stands for a while, turns round, and goes. After a few steps nobody is in it any more.
                level = Mix(level, 0, .05f); if (Leads) level = Mix(Pose.Level, 0, .03f); look = Ticks < 110 + number * 7 ? Ahead : new(0, 0, host.Side); if (Ticks > 130 + number * 7 && Ticks < 300) { speed = .9f; To = Feet + new Vector3(0, 0, host.Side); } up = Math.Clamp(1 - (Ticks - 250 - number * 9) / 60f, 0, 1); if (up <= 0) { Go(Soldiers.Lies); } break;
        }
        var old = Feet; var way = Flat(To - Feet); float left = Length(way); bool moves = speed > 0 && left > .04f; if (moves) Feet = Walk(Scale(way, MathF.Min(speed / 60, left * .2f) / left)); else Feet.Y = Ground.Floor(Feet);
        if (Stands && far < .55f && far > .01f) Feet = Walk(Scale(toward, -(.58f - far) * .5f)); if (Length(look) > .1f) Ahead = Turn(Ahead, Unit(Flat(look)), Mood == Soldiers.Goes ? .03f : .09f);
        float went = Far(old, Feet), step = Pose.Step; if (went > .003f) step = (step == 0 ? number * 1.0f + .01f : step) + went * 4.2f; else step = Mix(step, 0, .2f) is var s && s < .05f ? 0 : s; if (went > .003f && MathF.Floor(step / 3.1416f) != MathF.Floor(Pose.Step / 3.1416f)) { w.Cue("wade", Feet, .28f); Marsh.Splash(Feet, .16f, .06f); }
        if (Mood is not (Soldiers.Thrusts or Soldiers.Reels) || Mood == Soldiers.Reels && Ticks >= 30 || !host.Met && Mood == Soldiers.Thrusts) _past = MathF.Abs(_past) < .02f ? 0 : _past * .85f; var aim = Mood == Soldiers.Thrusts ? _aim : Unit(Flat(Ahead) + new Vector3(0, -.03f, 0)); if (_past != 0) aim = Unit(aim + Scale(Right(Ahead), 1.1f * _past) + new Vector3(0, -.10f * MathF.Abs(_past), 0)); Pose = new(Feet, Ahead, up, level, reach, Mix(Pose.Lean, lean, .35f), Mix(Pose.Sway, sway, .4f), step, aim); Bones();
    }
    /// <summary>A point that has missed goes past the hunter, out of the picture on the side where it already is, and not through the middle of it.</summary>
    private void Slides(Hunter h) { float side = Dot(Flat(Spear(Pose).Tip - h.Eyes), Right(Ahead)); if (_past == 0) _past = (MathF.Abs(side) < .02f ? number % 2 * 2 - 1 : MathF.Sign(side)) * .01f; _past = Mix(_past, MathF.Sign(_past), .36f); }
    private static Vector3 Around(double a) { var (s, c) = SinCos(a); return new(s, 0, c); }
    private Vector3 Walk(Vector3 by) => Ground.Walk(Feet, by, .24f);
    /// <summary>At the breast of whoever stands there, as far as the line lets him turn.</summary>
    private Vector3 Aims(Hunter h) { var hand = Feet + new Vector3(0, .9f, 0); var to = h.Eyes - new Vector3(0, .42f, 0) - hand; var flat = Unit(Flat(to)); if (Dot(flat, host.Face) < .87f) { float side = Dot(flat, Right(host.Face)) < 0 ? -1 : 1; flat = Unit(Scale(host.Face, .87f) + Scale(Right(host.Face), .49f * side)); } return Unit(flat + new Vector3(0, Math.Clamp(to.Y / MathF.Max(1, Length(Flat(to))), -.25f, .25f), 0)); }

    private void Bones() => Bones(Pose, Leads, Short, Body);
    private (Vector3 Hand, Vector3 Tip) Spear(in RankPose p) => Spear(p, Leads, Short);
    /// <summary>The same places as in the picture: see <see cref="RankShape.Add"/>.</summary>
    internal static void Bones(in RankPose p, bool leads, bool cut, Bone[] body)
    {
        var feet = p.Feet; var ahead = p.Ahead; var r = Right(ahead); Vector3 P(float x, float y, float z) => feet + Scale(r, x) + new Vector3(0, y, 0) + Scale(ahead, z); float hip = Mix(.10f, .84f - .10f * p.Level, p.Up), lean = p.Lean + .12f * p.Level;
        body[Skirt] = new(P(0, hip - .20f, 0), P(0, hip + .05f, .02f), .19f); body[Chest] = new(P(p.Sway * .2f, hip + .12f, lean * .2f), P(p.Sway * .4f, hip + .40f, lean * .4f), .19f); body[Skull] = new(P(p.Sway * .7f, hip + .68f, lean * .7f), P(p.Sway * .7f, hip + .76f, lean * .7f), .15f); body[Legs] = new(P(0, .08f, .05f), P(0, MathF.Max(.1f, hip - .25f), 0), .13f);
        var (hand, tip) = Spear(p, leads, cut); body[Shaft] = leads ? new(hand, hand + Scale(Unit(tip - hand), .4f), .03f) : new(Mix(hand, tip, .22f), tip, .022f);
    }
    internal static (Vector3 Hand, Vector3 Tip) Spear(in RankPose p, bool leads, bool cut) { var r = Right(p.Ahead); float k = Easing.Smooth(p.Level); var hand = Mix(p.Feet + Scale(r, .27f) + new Vector3(0, 1.02f, 0) + Scale(p.Ahead, .16f), p.Feet + Scale(r, .20f) + new Vector3(0, .90f, 0) + Scale(p.Ahead, -.02f) + Scale(p.Aim, p.Reach), p.Level); var way = Unit(Mix(new Vector3(0, 1, 0) + Scale(r, .04f), p.Aim + new Vector3(0, -.06f, 0), k)); return (hand, hand + Scale(way, leads ? .45f : cut ? RankShape.Short : RankShape.Fore)); }

    /// <summary>Ticks until the blow is there.</summary>
    public override string NowComes => Mood == Soldiers.Thrusts ? "spear" : "shaft";
    public override Vector3 Striker => Spear(Pose).Hand;
    public override int Soon => Mood == Soldiers.Thrusts && !_hit && Ticks - _wait is >= 0 and <= Winds + 4 and var t ? Winds + 4 - t : Mood == Soldiers.Shoves && !_hit && Ticks <= Shove ? Shove - Ticks : -1;
    public override void Touch()
    {
        var h = w.Hunter; if (h.Act is Act.Down or Act.Held || _hit) return; int t = Ticks - _wait;
        if (Mood == Soldiers.Thrusts && t is > Winds and <= Arrives + 2)
        {
            var (hand, tip) = Spear(Pose); var (_, _, d) = Closest(Mix(hand, tip, .5f), tip, h.Feet + new Vector3(0, .35f, 0), h.Feet + new Vector3(0, 1.45f, 0)); if (d > .30f || Far(h.Feet, Feet) < 1.15f) return; _hit = true; if (!host.First()) return;
            var answer = h.Struck(Short ? 8 : 15, Feet, true, "spear"); if (answer == Answer.Parried) { Slides(h); _way = Scale(Right(Ahead), MathF.Sign(_past)); Go(Soldiers.Reels, 74); host.Aside(this); w.Cue("wood", tip, 1); } else if (answer == Answer.Hit) w.Cue("flesh", h.Feet, .8f); else if (answer == Answer.Blocked) w.Cue("wood", tip, .8f); else if (answer == Answer.Miss) w.Once("Past the points they cannot reach you.", 130);
        }
        if (Mood == Soldiers.Shoves && Ticks is >= Shove - 2 and <= Shove + 3)
        {
            var to = Flat(h.Feet - Feet); if (Length(to) > (Leads ? 1.85f : 1.45f) || Dot(Unit(to), Ahead) < .35f) return; _hit = true; var answer = h.Struck(Leads ? 15 : 7, Feet, true, Leads ? "fan" : "shaft"); if (answer == Answer.Parried) { _way = Scale(Ahead, -1); Go(Soldiers.Reels, 80); } else if (answer == Answer.Hit) { w.Cue("wood", h.Eyes, .9f); h.Shove(Scale(Ahead, .25f)); }
        }
    }

    public override Blade.Coat Wears(int part) => part == Shaft ? Blade.Coat.Wood : Blade.Coat.Plate;
    public override void Topples(Vector3 at) { Startles(at); Ticks = 0; Go(Soldiers.Reels, 110); }
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Stands) return 0; Struck_ = (Age, at); w.Cue("wood", at, .7f);
        if (part == Shaft && !Leads)
        {
            if (Short) { w.Cue("wood", at, .5f); return 0; } _shaft += force * (how is "blade" ? 1 : .3f); if (_shaft < 8) return force * .1f; Short = true; w.Cue("branch", at, 1); if (Mood is Soldiers.Thrusts or Soldiers.Ranks) Go(Soldiers.Reels, 50); w.Once("The shaft is through.", 90); return force * .2f;
        }
        float cost = force * (part == Skull ? 1.35f : part >= Skirt ? .75f : 1) * (Open ? 1.45f : 1); Hurt[part] += cost; Health -= cost; w.Cue("cut", at, .5f); w.Cue("geta", at, .5f);
        if (Health <= 0) { Health = 0; w.Cue("breath", at, .8f); w.Cue("hat-struck", at, 1); Go(Soldiers.Falls); CutAt = Age; return cost; }
        _way = Unit(Flat(Feet - w.Hunter.Feet)); if (Mood != Soldiers.Thrusts || force > 8) Go(Soldiers.Reels, force > 8 ? 46 : 26); return cost;
    }
    /// <summary>What lives in them are fireflies. They know a light when they see one, and every helmet turns to it.</summary>
    public override Minds Minds => Minds.Stares; public override void Lit() => w.Once("Every helmet turns to your light.", 200);
    public override bool Worries => true; public override bool Heeds => Soon > 0; public override void Startles(Vector3 at) { Ahead = Turn(Ahead, Unit(Flat(at - Feet)), .8f); _way = Scale(Unit(Flat(at - Feet)), -1); Go(Soldiers.Reels, 52); }
    public override bool Reachable => Stands && host.Order != Orders.Rises; public override bool Bite() { if (!Stands || Leads && number == Host.Many) return false; Go(Soldiers.Bitten); return true; } public override void Gnaw() { Health = MathF.Max(1, Health - .05f); }
    /// <summary>Somebody calls a name. For a moment each of them thinks that it is his.</summary>
    public override void Named(bool right) { foreach (var m in host.Up) m.Go(Soldiers.Reels, right ? 200 : 110); }
}
