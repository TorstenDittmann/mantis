using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The boat that Isa gives away after the ladle. One stands at the stern, looks over the bow, and one long oar goes from side to side behind one and never leaves the water.
/// Forward sculls, left and right lean on the oar, back holds the water. It glides on when one stops, runs onto the sand where it is shallow, and lies tomorrow where one left it today.
/// Points in it are in the numbers of <see cref="Boat"/>: Z to the bow, Y from its bottom up. Facts: "boat.mine", "boat.at" is where it lies: x, z and where the bow looks, "boat.sailed" and "boat.conch" for what happened once.
/// </summary>
internal sealed class Mine
{
    private const float Weighs = .52f, Hunter = .078f, G = 9.81f, Boards = .345f; private const int Steps = 34, Leap = 30;
    // What the oar gives, what the water takes along the boat, across it and when it turns, and how often the oar goes to and fro in a second.
    private const float Push = 1.05f, Along = -.10f, Across = 1.15f, Ends = .24f, Leans = .46f, Beats = .62f, Rights = 9;
    private static readonly ConditionalWeakTable<ProjectGame, Mine> Games = [];
    public static Mine Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) { if (Games.TryGetValue(w, out var n)) n.Reset(); Cave.Forget(w); }
    public static bool Owned(ProjectGame w) => w.Fact("boat.mine") != "";

    /// <summary>Where it lies when it is given away, and every morning after somebody has lost it: beside the pier, with the bow to the open water.</summary>
    private static readonly Vector3 Berth = Amagaura.On(2.35f, -Pier.High - .17f, -9.5f);
    /// <summary>Where one stands who sculls, and where the dog sits.</summary>
    private static readonly Vector3 Stern = new(-.12f, 0, -2.18f), Seat = new(0, .74f, 1.95f), Peg = new(.30f, .82f, -3.02f);

    // ---------------------------------------------------------------- how it floats

    private RigidWorld? _world; private Buoyancy? _float; private Water? _sea; private FloodedHull? _hull; private int _body; private Vector3 _was; private Quaternion _turned = Quaternion.Identity;
    private void Launch(ProjectGame w)
    {
        var (at, heads) = Lies(w); var hull = Skiff.Space(0, 0, .70f); var world = new RigidWorld { AngularDamping = .5f, LinearDamping = .04f }; _body = world.Add(RigidMotion.Dynamic, [RigidShape.Convex(hull, density: Weighs / hull.Volume)], at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, heads), .2f);
        _float = new(world, _sea = new Water(Isle.Sea, Tides.Waves(0))); _hull = _float.AddHull(_body, [Skiff.Space(.035f, .05f, .62f)], []); _hull.Pour(0, .02f); _world = world; (_was, _turned) = (world[_body].Position, world[_body].Orientation);
    }
    private static (Vector3 At, float Heads) Lies(ProjectGame w)
    {
        var said = w.Fact("boat.at").Split(' '); if (said.Length != 3) return (Berth, Amagaura.Turn); float N(int i) => float.Parse(said[i], CultureInfo.InvariantCulture); return (new(N(0), Berth.Y, N(1)), N(2));
    }
    /// <summary>Where one steps into it, also while nobody is near.</summary>
    internal Vector3 Waits(ProjectGame w) { if (_world != null) return To(new(0, .55f, -1.2f)); var (at, heads) = Lies(w); return at + Vector3.Transform(new(0, .55f, -1.2f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, heads)); }
    private void Keeps(ProjectGame w) { var p = _world![_body].Position; w.Facts["boat.at"] = string.Create(CultureInfo.InvariantCulture, $"{p.X:0.00} {p.Z:0.00} {Heading:0.000}"); }
    /// <summary>For hands that pull it along a rope: it lies there and looks there, as far as they already have it, from 0 to 1.</summary>
    internal void Put(Vector3 at, float heading, float held) { var b = _world![_body]; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, heading); _world.SetPose(_body, at, Quaternion.Slerp(b.Orientation, turn, .15f + .85f * held * held)); _world.SetVelocity(_body, new(0, b.Velocity.Y, 0), default); }
    internal float Turned => Heading;
    internal bool Busy(ProjectGame w) => _world == null || _steps > 0 || Caught.Of(w).Held || Angler.Of(w).Held;
    public Vector3 To(Vector3 p) { var b = _world![_body]; return b.Position + Vector3.Transform(p, b.Orientation); }
    private Vector3 Ahead => Unit(Flat(Vector3.Transform(Vector3.UnitZ, _world![_body].Orientation)));
    private float Heading { get { var f = Ahead; return (float)Math.Atan2(f.X, f.Z); } }
    /// <summary>How fast it goes to where the bow looks, in metres in a second.</summary>
    public float Speed => _world == null ? 0 : Dot(_world[_body].Velocity, Ahead);
    public bool Here => _world != null;
    /// <summary>Somebody pulls at it from outside.</summary>
    internal void Tugs(Vector3 force, Vector3 at) => _world?.ApplyForce(_body, force, at);

    // ---------------------------------------------------------------- the oar

    /// <summary>The mast, the sail and the lantern.</summary>
    internal readonly Rig Rig = new(); private int _blown = -1;
    // Where the oar is on its way from side to side, how much is pulled at it, and how much one leans on it.
    private float _beat, _beatWas, _pull, _pullWas, _lean, _leanWas; private int _side, _time, _touch, _hops; private bool _dog; private Vector3 _leapt;
    /// <summary>Where the oar is between its two sides, from -1 to 1, how it is turned, and how much one leans on it.</summary>
    internal (float Side, float Turn, float Lean) Oar(float blend)
    {
        float beat = float.Lerp(_beatWas, _beat, blend), pull = float.Lerp(_pullWas, _pull, blend), lean = float.Lerp(_leanWas, _lean, blend), a = beat * MathF.Tau; return (MathF.Sin(a) * MathF.Min(1, MathF.Abs(pull) * 1.6f), MathF.Cos(a) * MathF.Min(1, MathF.Abs(pull) * 1.6f), lean);
    }

    /// <summary>The boat moves first, and whoever stands in it afterwards.</summary>
    public PlayerCommand Tick(ProjectGame w, PlayerCommand input)
    {
        var h = w.Hunter; if (!Owned(w) || w.Chapter != Chapter.Free || Lend.Night(w)) { if (_world != null) Leave(w); return input; }
        // Whoever has saved in the boat is in it again after loading, wherever it was.
        bool within = w.Fact("boat.aboard") != "";
        if (_world == null) { if (!within && Far(h.Feet, Lies(w).At) > 150) return input; Launch(w); if (within && w.Fact("boat.shown") == "") { Board(w); _steps = 0; h.Feet = h.FeetBefore = Stands; h.Yaw = h.YawBefore = Heading + Math.PI; } if (w.Fact("boat.shown") is { Length: > 0 } how) { w.Facts.Remove("boat.shown"); Board(w); _steps = 0; h.Feet = h.FeetBefore = Stands; h.Yaw = h.YawBefore = Heading + Math.PI; if (how is "sails" or "sea") { Rig.Stands(); _world!.SetVelocity(_body, Scale(Ahead, 3)); } if (how.StartsWith("line:")) Angler.Of(w).Shown(w, this, how[5..]); if (how.StartsWith("net:")) Caught.Of(w).Shown(w, this, how[4..]); if (how == "goes") { _pull = 1; _beat = .1f; _world!.SetVelocity(_body, Scale(Ahead, 2.4f)); } } } else if (!Aboard && Far(h.Feet, _world[_body].Position) > 190) { Keeps(w); Leave(w); return input; }
        var world = _world!; var b = world[_body]; (_was, _turned) = (b.Position, b.Orientation); (_beatWas, _pullWas, _leanWas) = (_beat, _pull, _lean); float heads = Heading; _time++;
        bool rows = Aboard && _steps == 0 && h.Act == Act.Ready && !h.Seated; float pull = rows ? Math.Clamp((float)input.MoveY, -1, 1) : 0, lean = rows ? Math.Clamp((float)input.MoveX, -1, 1) : 0;
        // Whoever has the net in the hands does not scull.
        input = Caught.Of(w).Hauls(w, this, input); if (Caught.Of(w).Held) pull = lean = 0; input = Angler.Of(w).Fishes(w, this, input); if (Angler.Of(w).Held) pull = lean = 0; var lies = input; if (Cave.Of(w).Lies) { pull = lean = 0; input = input with { MoveX = 0, MoveY = 0 }; }
        // The first stroke comes at once, and nobody stops in the middle of one.
        _pull = Mix(_pull, pull, MathF.Abs(pull) > MathF.Abs(_pull) ? .10f : .045f); _lean = Mix(_lean, lean, .09f); if (MathF.Abs(_pull) < .004f) _pull = 0;
        if (_pull == 0) _beat = _beatWas = 0; else _beat += Beats / 60 * (.72f + .28f * MathF.Abs(_pull)) * MathF.Sign(_pull);
        var ahead = Ahead; var right = Right(ahead); float sin = MathF.Sin(_beat * MathF.Tau), cos = MathF.Cos(_beat * MathF.Tau);
        if (_pull != 0)
        {
            // It pushes most in the middle of its way and lets go for a moment where it turns round. The stern swings a little with it.
            float hard = (.34f + 1.32f * cos * cos) * _pull; world.ApplyForce(_body, Scale(ahead, Push * hard * (hard < 0 ? .55f : 1)), To(new(0, .12f, -1.2f))); world.ApplyForce(_body, Scale(right, -.13f * cos * MathF.Abs(_pull)), To(new(0, .15f, -3)));
            int side = cos >= 0 ? 1 : -1; if (side != _side) { _side = side; w.Cue("scull", To(Peg), .7f); w.Cue("wade", To(new(.2f * side, .1f, -4.6f)), .20f); }
        }
        // Whoever leans on the oar turns the boat, better when it goes.
        // Going backwards between the posts of the red gate the oar only holds it straight: whoever leans there lays it across between them.
        float leans = _pull < 0 && DryStep.Lane(b.Position) ? .15f * _lean : _lean;
        world.ApplyForce(_body, Scale(right, -Leans * leans * (.62f + .38f * MathF.Min(1, MathF.Abs(Speed) / 2))), To(new(0, .12f, -3)));
        // The wind takes the sail, and leans on the mast a little.
        if (_out || !Aboard) Rig.Set(w, false, To(Rig.Cleat)); var (blows, aside) = Rig.Step(w, ahead, Skies.Air.Over(w, b.Position).Wind, To(new(0, 2.6f, .5f))); if (blows != 0) { world.ApplyForce(_body, Scale(ahead, blows), To(new(0, .30f, .4f))); world.ApplyForce(_body, Scale(right, aside), To(new(0, .75f, -.12f))); }
        // The water lets it go along, and hardly across.
        var v = Flat(b.Velocity); float runs = Dot(v, ahead), slips = Dot(v, right); world.ApplyForce(_body, Scale(ahead, -Along * runs - .07f * runs / (MathF.Abs(runs) + .25f)) + Scale(right, -Across * slips), To(new(0, .15f, 0)));
        foreach (float z in (float[])[-2.4f, 2.4f]) { var at = To(new(0, .15f, z)); var goes = v + Vector3.Cross(b.AngularVelocity, at - b.Position); world.ApplyForce(_body, Scale(right, -Ends * Dot(Flat(goes), right)), at); }
        // Far out a current runs along the coast and brings every boat back.
        float past = MathF.Max(b.Position.Z - 1180, MathF.Max(b.Position.X - 420, -500 - b.Position.X)); if (past > 0) world.ApplyForce(_body, Scale(Unit(Flat(DryStep.Middle - b.Position)), Push * MathF.Min(5, past / 30)), b.Position);
        if (!Aboard) Rests(w, v); else world.ApplyForce(_body, new(0, -Hunter * G, 0), Stands);
        // Whoever stands in it leans against the sea, so it never goes over.
        var up = Vector3.Transform(Vector3.UnitY, b.Orientation); float over = MathF.Acos(Math.Clamp(up.Y, -1, 1)) - .17f; if (over > 0) { var rights = Vector3.Cross(up, Vector3.UnitY); world.ApplyTorque(_body, Scale(rights.Length() > .01f ? Vector3.Normalize(rights) : ahead, Rights * MathF.Min(over, .6f)) - Scale(b.AngularVelocity, .12f * Rights * MathF.Min(1, over * 5))); }
        world.ApplyForce(_body, new(0, -1.1f * b.Velocity.Y, 0), b.Position);
        Bumps(w, b); _sea!.Waves = Tides.Waves(Tides.Swell(b.Position)); _sea.Tick = w.Tick - 1; Tides.Lift(_sea!, world, _body, w); _float!.Step(); world.Step();
        Cave.Of(w).Tick(w, this, lies);
        if (_time % 30 == 0 && Aboard && !Cave.Of(w).Lies) { Keeps(w); w.Facts["boat.aboard"] = "1"; } Calls(w); Rides(w); if (!Aboard) return input;
        // Whoever stands in it turns with it. Both hands hold the oar.
        h.Yaw += Math.IEEERemainder(Heading - heads, 2 * Math.PI); return input with { MoveX = 0, MoveY = 0, Held = input.Held & ~(PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Jump), Pressed = input.Pressed & ~(PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Jump) };
    }
    /// <summary>Isa stands on the pier after dark and blows the conch for whoever is still out, until one has gone ashore. Once in an evening somebody says what it is.</summary>
    private void Calls(ProjectGame w)
    {
        if (!Aboard || w.Hour is < 18.9f and > 4.5f) { _blown = -1; return; } if (Far(To(default), Amagaura.On(0, 0, -20)) < 25) return; if (_blown < 0) _blown = 0; if (_blown++ % (95 * 60) != 300) return;
        w.Cue("coast-conch", Amagaura.On(0, 1, -34), 1); if (w.Fact("boat.conch") == "") { w.Facts["boat.conch"] = "1"; w.Speak("A conch, from the pier. Isa counts the boats.", 420); }
    }
    /// <summary>When nobody is in it, it stays where it is: at the pier, or with its anchor stone in the ground.</summary>
    private void Rests(ProjectGame w, Vector3 v)
    {
        var (at, heads) = Lies(w); var p = _world![_body].Position; _world.ApplyForce(_body, Scale(Flat(at - p), .8f) - Scale(v, .6f), To(new(0, .15f, 0))); float off = (float)Math.IEEERemainder(heads - Heading, 2 * Math.PI); _world.ApplyForce(_body, Scale(Right(Ahead), -.10f * off), To(new(0, .15f, 2.4f)));
    }
    /// <summary>Sand under the keel lifts it and holds it. Rocks, piles and posts push it away.</summary>
    private void Bumps(ProjectGame w, RigidBodyState b)
    {
        var world = _world!; float most = 0; Vector3 Goes(Vector3 at) => b.Velocity + Vector3.Cross(b.AngularVelocity, at - b.Position);
        if (Cave.Within(b.Position)) { if (!Cave.Of(w).Lies) foreach (float z in (float[])[-2.9f, -1.5f, 0, 1.5f, 3.0f]) { var at = To(new(0, .35f, z)); var (way, deep) = Cave.Rock(at); if (deep > 0) Off(at, way, MathF.Min(deep, .6f)); } return; }
        foreach (float z in (float[])[-2.9f, -1.5f, 0, 1.5f, 2.7f])
        {
            var keel = To(new(0, Boat.Line((z / Boat.Half + 1) / 2, 0).Y, z)); float under = (Cave.Floor(keel.X, keel.Z) ?? Ground.Height(keel.X, keel.Z)) - keel.Y; if (under <= 0) continue; most = MathF.Max(most, under);
            var falls = new Vector3(Ground.Height(keel.X - .7f, keel.Z) - Ground.Height(keel.X + .7f, keel.Z), 0, Ground.Height(keel.X, keel.Z - .7f) - Ground.Height(keel.X, keel.Z + .7f)); 
            // A beach carries the keel. A steep shore only holds it off, or the wind would drive the boat up the hill.
            float steep = Easing.Smooth((falls.Length() / 1.4f - .45f) / .35f), dry = Easing.Smooth((keel.Y - Tides.Level(w) - .05f) / .25f), lifts = (1 - steep) * (1 - dry); world.ApplyForce(_body, new Vector3(0, MathF.Min(2.2f, 11 * under) * lifts, 0) + Scale(falls, 2.4f * MathF.Min(.5f, under) * (1 + 2 * (1 - lifts))) - Scale(Goes(keel), 1.5f), keel);
        }
        foreach (float t in (float[])[.03f, .25f, .5f, .74f, .97f]) foreach (int s in (int[])[-1, 1])
        {
            var rim = To(new(s * Boat.Line(t, 2).X, .35f, Boat.Half * (2 * t - 1))); int x = (int)MathF.Floor(rim.X / 16), z = (int)MathF.Floor(rim.Z / 16); var (_, blocks) = Ground.In(x, z);
            bool rock = Far(rim, DryStep.Middle) < 9; if (rock && DryStep.Holds(rim, b.Position) is { Deep: > 0 } held) Off(rim, held.Way, MathF.Min(held.Deep, .8f));
            foreach (var block in blocks)
            {
                if (rock) break;
                if (block.Top < rim.Y - .25f || block.Bottom > rim.Y + .5f) continue; var (a, c) = block.Inside(rim); float outX = block.Half.X + .06f - MathF.Abs(a), outZ = block.Half.Z + .06f - MathF.Abs(c); if (outX <= 0 || outZ <= 0) continue;
                var way = outX < outZ ? Scale(Right(block.Front), a < 0 ? -1 : 1) : Scale(block.Front, c < 0 ? -1 : 1); Off(rim, way, MathF.Min(outX, outZ));
            }
        }
        Posts(b.Position, Off);
        if (_touch > 0) _touch--; if (most > .04f && _touch == 0 && Length(Flat(b.Velocity)) > .35f) { _touch = 90; w.Cue("wade", To(new(0, 0, 2.5f)), .5f); }
        void Off(Vector3 at, Vector3 way, float deep) { float into = -Dot(Goes(at), way); world.ApplyForce(_body, Scale(way, MathF.Min(6, 26 * deep) + 2.4f * MathF.Max(0, into)), at); if (into > .5f && _touch == 0) { _touch = 50; w.Cue("knock", at, MathF.Min(1, into * .5f)); } }
    }

    private readonly List<Vector3> _posts = [];
    /// <summary>A post is thinner than the way between two points of the rim, so here the hull is asked and not the rim: a post in it pushes it aside, and near its ends also back to where it came from.</summary>
    private void Posts(Vector3 middle, Action<Vector3, Vector3, float> off)
    {
        _posts.Clear(); var right = Unit(Flat(To(Vector3.UnitX) - middle)); var ahead = Ahead; bool gate = Far(middle, DryStep.Middle) < 22; if (gate) foreach (var foot in DryStep.Rows) One(foot, .27f);
        for (int i = -1; i <= 1; i += 2) for (int k = -1; k <= 1; k += 2) foreach (var post in Ground.In((int)MathF.Floor((middle.X + 5 * i) / 16), (int)MathF.Floor((middle.Z + 5 * k) / 16)).Pillars)
        {
            if (gate || Far(post.Foot, middle) > Boat.Half + post.Radius || post.Foot.Y + post.Height < middle.Y + .15f || post.Foot.Y > middle.Y + .8f || _posts.Contains(post.Foot)) continue; _posts.Add(post.Foot); One(post.Foot, post.Radius);
        }
        void One(Vector3 foot, float wide)
        {
            var to = Flat(foot - middle); float x = Dot(to, right), z = Dot(to, ahead), t = z / (2 * Boat.Half) + .5f; if (t is <= 0 or >= 1) return; float deep = Boat.Line(t, 2).X + wide + .04f - MathF.Abs(x); if (deep <= 0) return; float end = z / Boat.Half;
            off(middle + to + new Vector3(0, .35f, 0), Unit(Scale(right, x < 0 ? 1 : -1) + Scale(ahead, -1.2f * end)), MathF.Min(deep, .5f));
        }
    }

    // ---------------------------------------------------------------- who is in it

    public bool Aboard { get; private set; } private bool _out; private int _steps; private Vector3 _from, _to; private Vector3 Stands => To(Stern with { Y = Boards });
    private Vector3 Stays(Vector3 by) => Stands;
    /// <summary>After the hunter has moved, the feet are where the boat is.</summary>
    public void Carry(ProjectGame w)
    {
        if (!Aboard) return; var h = w.Hunter; if (_steps == 0) { h.Feet = Stands; return; } _steps--; float u = Easing.Smooth(1 - _steps / (float)Steps); h.Feet = Mix(_from, _out ? _to : Stands, u) + new Vector3(0, .30f * 4 * u * (1 - u), 0);
        if (_steps > 0) return; w.Cue("step", h.Feet, .8f); if (_out) { Aboard = _out = false; h.Deck = null; h.Feet = _to; Keeps(w); w.Facts.Remove("boat.aboard"); }
    }
    private void Board(ProjectGame w) { (Aboard, _out, _from, _steps, _pull, _lean, _beat) = (true, false, w.Hunter.Feet, Steps, 0, 0, 0); w.Hunter.Deck = Stays; w.Cue("wood", To(default), .5f); Teaches(w); }
    private static void Teaches(ProjectGame w) => w.Once("[move] Lean on the oar", 260);
    private void Off(ProjectGame w, Vector3 to) { (_out, _from, _to, _steps) = (true, w.Hunter.Feet, to, Steps); w.Cue("wood", To(default), .5f); }
    private void Leave(ProjectGame w) { w.Facts.Remove("boat.aboard"); if (Aboard) w.Hunter.Deck = null; if (_dog) w.Dog.Rides = null; Reset(); }
    public void Reset() { _world = null; Aboard = _out = _dog = false; (_steps, _hops, _pull, _lean) = (0, 0, 0, 0); Rig.Reset(); }
    /// <summary>Where somebody begins again who stopped playing in the boat: the land beside it, or the pier.</summary>
    public Vector3 Back(ProjectGame w) => Shore(w) ?? Amagaura.On(0, 0, -9);

    /// <summary>Where one could step out: dry or shallow ground, or a landing, close to the rail. The one that lies in the view comes first.</summary>
    /// <summary>Where one would step out of it now, for the marker: beside it, and nearest to where one wants to go. Null while nothing is in reach.</summary>
    internal Vector3? Lands(ProjectGame w, Vector3 to) => _world == null || Busy(w) ? null : Shore(w, Flat(to - To(Stern)));
    private Vector3? Shore(ProjectGame w) => Shore(w, w.Hunter.Sight);
    private Vector3? Shore(ProjectGame w, Vector3 sight)
    {
        Vector3? best = null; float most = -9; void Try(Vector3 p) { p.Y = Ground.Floor(To(default) with { X = p.X, Z = p.Z, Y = Tides.Level(w) + 1.9f }); if (p.Y < MathF.Max(Tides.Level(w) - .42f, Isle.Sea - 1) || p.Y > Tides.Level(w) + 2.3f) return; /* Below that the sea takes one back to where one stood before. */ if (!Ground.Free(p, .36f)) return; float how = Dot(Unit(Flat(p - To(Stern))), Unit(Flat(sight))) + .3f * MathF.Min(1, p.Y - Tides.Level(w)); if (how > most && Leads(p)) (most, best) = (how, p); }
        foreach (int s in (int[])[-1, 1]) foreach (float z in (float[])[-1.9f, -.4f, 1.2f]) foreach (float x in (float[])[1.35f, 1.9f]) Try(To(new(s * x, 0, z))); foreach (float x in (float[])[-.7f, 0, .7f]) Try(To(new(x, 0, 4.3f))); return best;
    }

    /// <summary>Whether one gets anywhere from there, and does not stand between a rack and the edge of the pier for ever.</summary>
    private static bool Leads(Vector3 p)
    {
        int ways = 0; for (int k = 0; k < 8; k++) { var by = new Vector3(MathF.Sin(k * MathF.PI / 4), 0, MathF.Cos(k * MathF.PI / 4)) * .12f; var q = p; for (int i = 0; i < 6; i++) q = Ground.Walk(q, by, .34f); if (Far(q, p) > .5f && q.Y > p.Y - .6f) ways++; }
        return ways >= 3;
    }

    /// <summary>The dog jumps in after the hunter and sits in the bow, where the wind is. He is the first on land again.</summary>
    private void Rides(ProjectGame w)
    {
        var dog = w.Dog; Vector3 seat = To(Seat), front = To(Seat + new Vector3(0, .25f, 9)); bool calm = dog is { Lent: null } && dog.Mood is Dogs.Heel or Dogs.Sit or Dogs.Lead or Dogs.Point;
        if (!_dog) { if (Aboard && !_out && _steps == 0 && calm && Far(dog.Feet, To(default)) < 14) { (_dog, _hops, _leapt) = (true, Leap, dog.Feet); w.Cue("bell", dog.Feet, .12f); } return; }
        if (!calm) { dog.Rides = null; _dog = false; return; }
        if (_hops > 0) { _hops--; float u = 1 - _hops / (float)Leap; dog.Rides = (Mix(_leapt, seat, Easing.Smooth(u)) + new Vector3(0, 1.4f * u * (1 - u), 0), seat); if (_hops == 0) w.Cue("wood", seat, .35f); return; }
        if (_hops < 0) { _hops++; float u = 1 + _hops / (float)Leap; dog.Rides = (Mix(_leapt, _to, Easing.Smooth(u)) + new Vector3(0, 1.4f * u * (1 - u), 0), _to); if (_hops == 0) { dog.Rides = null; dog.Feet = Ground.On(_to); _dog = false; dog.Go(Dogs.Heel); } return; }
        if ((!Aboard || _out) && Ground.Height((_out ? _to : w.Hunter.Feet).X, (_out ? _to : w.Hunter.Feet).Z) < Tides.Level(w) - .30f)
        {
            // On the rock and on the pier there is no way for him. He keeps the boat and looks after the hunter.
            dog.Rides = (seat, w.Hunter.Feet); return;
        }
        if (!Aboard && Far(w.Hunter.Feet, To(default)) > 7)
        {
            // Whoever has gone ashore over the pier is followed through the water.
            for (float t = 0; t <= 1; t += .02f) { var p = Ground.On(Vector3.Lerp(To(default), w.Hunter.Feet, t)); if (p.Y < Tides.Level(w) - .15f) continue; dog.Rides = null; dog.Feet = p; _dog = false; dog.Go(Dogs.Heel); w.Cue("splash", p, .5f); return; }
        }
        if (!Aboard || _out) { (_hops, _leapt) = (-Leap, seat); if (!_out) _to = w.Hunter.Feet; } else dog.Rides = (seat, front);
    }

    // ---------------------------------------------------------------- what the hands can do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; var n = Of(w);
        if (!Owned(w)) { if (Lend.Done(w) != "" && w.Running == null && Neighbours.Of(w)["isa"] is { Settled: true } isa && Far(isa.Feet, w.Hunter.Feet) < 5) yield return new("boat.ask", isa.Feet + new Vector3(0, .8f, 0), "Ask Isa whose boat lies at the pier", g => { g.Facts["boat.mine"] = "1"; g.Speak("“Yours,” says Isa. “Genpachi has closed the holes. It leaks less than you do.” She thinks. “Low water is in the morning and before the evening. Look at the water before you go.”", 560); }) { Reach = 4.2f }; yield break; }
        if (n.Busy(w) || Cave.Of(w).Lies) yield break;
        if (!n.Aboard) { yield return new("boat.in", n.To(new(0, .55f, -1.2f)), "Step into your boat", g => Of(g).Board(g)) { Reach = 6 }; yield break; }
        if (Cave.Within(n.To(default))) yield break; bool lands = MathF.Abs(n.Speed) < .9f && n.Shore(w) != null;
        if (lands && n.Shore(w) is { } land) yield return new("boat.out", land + new Vector3(0, .3f, 0), Far(land, Amagaura.On(0, 0, 0)) < 40 && land.Y > Isle.Sea + .9f ? "Climb onto the pier" : "Step ashore", g => { var m = Of(g); if (m.Shore(g) is { } to) m.Off(g, to); }) { Reach = 7.4f };
        // Who has done it once finds the rope again by looking at it, and otherwise nothing stands in the view over the bow.
        var cleat = n.To(Rig.Cleat); if ((n.Rig.Up || !lands) && (w.Fact("boat.sailed") == "" || Dot(Unit(cleat - w.Hunter.Eyes), w.Hunter.Sight) > .972f)) yield return new("boat.sail", cleat, n.Rig.Up ? "Take the sail down" : "Set the sail", g => { var m = Of(g); g.Facts["boat.sailed"] = "1"; m.Rig.Set(g, !m.Rig.Up, m.To(Rig.Cleat)); }) { Reach = 3.4f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly House Made = new("coast-mine", (m, fine, _) => { Boat.Build(m, fine, 0, false, scoop: false); Boat.Floor(m); }, 3.6f) { Plain = 40 };
    private static readonly House Blade_ = new("coast-ro", (m, _, _) => Boat.Oar(m), 3) { Plain = 60 };
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Made, Blade_]) yield return () => { while (house.Ahead()) { } }; foreach (var part in Rig.Parts()) yield return part; }
    private (Vector3 At, Quaternion Turn) Shown(float blend) { var b = _world![_body]; return (Vector3.Lerp(_was, b.Position, blend), Quaternion.Slerp(_turned, b.Orientation, blend)); }
    private Matrix4x4 At(float blend) { var (at, turn) = Shown(blend); return Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); }
    /// <summary>The oar in the numbers of the boat. Its handle comes in over the stern to the breast of whoever sculls, and the blade goes down behind.</summary>
    private Matrix4x4 Lever(float blend) { var (side, turn, lean) = Oar(blend); return Matrix4x4.CreateRotationZ(MathF.PI + .55f * turn) * Matrix4x4.CreateRotationX(-.62f) * Matrix4x4.CreateRotationY(-.23f + .155f * side + .20f * lean) * Matrix4x4.CreateTranslation(Peg); }
    /// <summary>A point of the handle in the world, that many metres from the peg.</summary>
    internal Vector3 Grip(float along, float blend) => Vector3.Transform(Vector3.Transform(new Vector3(.01f, .09f + .064f * (along + .1f), along), Lever(blend)), At(blend));
    /// <summary>The hands at the net: where the left one and the right one have it, and which way it goes from them.</summary>
    internal (Vector3 Line, Vector3 Way, Vector3 Spool, Vector3 Axis)? Fishes(ProjectGame w, Canvas canvas) { if (_world == null) return null; var at = At(canvas.Blend); if (Angler.Of(w).Grips(canvas, at) is not { } g) return null; return (Vector3.Transform(g.Line, at), Vector3.TransformNormal(g.Way, at), Vector3.Transform(g.Spool, at), Vector3.TransformNormal(g.Axis, at)); }
    internal (Vector3 Left, Vector3 Right, Vector3 Way)? Net(ProjectGame w, Canvas canvas) { if (_world == null) return null; if (Cave.Of(w).Grips(w, canvas) is { } rope) return rope; var at = At(canvas.Blend); if (Caught.Of(w).Grips(canvas, at) is not { } g) return null; return (Vector3.Transform(g.Left, at), Vector3.Transform(g.Right, at), Vector3.TransformNormal(g.Way, at)); }
    public void Draw(Canvas canvas, ProjectGame w)
    {
        if (_world == null) return; var at = At(canvas.Blend); if (!canvas.Sees(at.Translation, 6, 320)) return; Made.Draw(canvas, at, moves: true); Blade_.Draw(canvas, (Aboard && !Caught.Of(w).Held && !Angler.Of(w).Held && !Cave.Of(w).Lies ? Lever(canvas.Blend) : Matrix4x4.CreateRotationY(.05f) * Matrix4x4.CreateTranslation(Caught.Of(w) is { Held: true, Side: < 0 } ? .42f : -.42f, .66f, -.35f)) * at, moves: true); Angler.Of(w).Draw(canvas, w, at); Rig.Draw(canvas, w, at); Caught.Of(w).Pulled(canvas, w, at);
    }
    /// <summary>The water in it, and none of the sea.</summary>
    public void Pour(Canvas canvas, WaterGeometry sea) { if (_world == null) return; var (at, turn) = Shown(canvas.Blend); var look = sea.Sea; sea.Sea = look with { Foam = 0 }; sea.AppendHull(canvas.Scene, _hull!, at, turn, canvas.Blend); sea.Sea = look; }
    /// <summary>Where the water is pushed aside in this step: at the bow, along both sides, and where the oar goes.</summary>
    public void Wakes(WaterRipples rings)
    {
        if (_world == null || !Aboard) return; var p = To(new(0, 0, 1.2f)); rings.Focus = new(p.X, p.Z); float speed = MathF.Abs(Speed); if (_time % 5 == 0 && speed > .25f) foreach (int s in (int[])[-1, 1]) { var bow = To(new(.22f * s, 0, 2.75f)); rings.Splash(new(bow.X, bow.Z), .34f, .013f * speed); }
        if (_time % 9 == 0 && MathF.Abs(_pull) > .15f) { var foot = To(new(-MathF.Sin(_beat * MathF.Tau) * .55f, 0, -4.9f)); rings.Splash(new(foot.X, foot.Z), .36f, .045f * MathF.Abs(_pull)); }
    }
    /// <summary>row:pier lies at the pier, row:out is on the bay with the hunter in it, row:goes is already on its way, row:sails has the wind, row:sea has it outside in the swell, and row:birds lies before the island of birds.</summary>
    internal static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        w.Facts["boat.mine"] = "1"; w.Facts["ladle.end"] = w.Facts["hunt.ladle"] = "settled"; if (words[1] == "pier") { var from = Amagaura.On(0, 0, -14); var to = Berth - from; return (from, Math.Atan2(-to.X, -to.Z)); }
        bool sea = words[1] == "sea"; bool rope = words[1] == "rope"; bool birds = words[1] == "birds"; var at = birds ? new Vector3(-216, 0, 686) : sea ? new Vector3(20, 0, 905) : rope ? new(-62, 0, 818) : new(-236, 0, 646); var goes = birds ? Birds.Middle + new Vector3(-1, 0, 0) - at : sea ? new(60, 0, 52) : (rope ? Wedded.Middle : new Vector3(-186, 0, 694)) - at; w.Facts["boat.at"] = string.Create(CultureInfo.InvariantCulture, $"{at.X} {at.Z} {Math.Atan2(goes.X, goes.Z):0.000}"); w.Facts["boat.shown"] = words[1]; return (at, Math.Atan2(-goes.X, -goes.Z));
    }
}
