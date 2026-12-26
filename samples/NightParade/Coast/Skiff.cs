using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The boat that one can stand in. It floats as a real one does: it tips toward the side where one stands, water comes in over a rail that dips too low, and with water
/// in it it lies deeper and tips more. A long rope ties it to the last post of the pier. The tide carries it out as far as the rope reaches, and whoever pulls on the rope comes back.
/// Points in it are in the numbers of <see cref="Boat"/>: Z to the bow, Y from its bottom up.
/// </summary>
internal sealed class Skiff
{
    /// <summary>Metres of rope, and how close to the pier one can step over.</summary>
    public const float Rope = 21, Close = 2.6f;
    private const float Boards = .235f, Weighs = .52f, Hunter = .078f, G = 9.81f; private const int Steps = 34; internal const int Pulls = 40, Bails = 46;

    private static readonly ConditionalWeakTable<ProjectGame, Skiff> Games = [];
    public static Skiff Of(ProjectGame w) => Games.GetValue(w, _ => new());

    // ---------------------------------------------------------------- the pier

    /// <summary>The post it is tied to, and where one stands who has just climbed out.</summary>
    public static readonly Vector3 Post = Amagaura.On(1.55f, .12f, -.12f), Landing = Amagaura.On(.2f, 0, -.75f);
    private static readonly Vector3 Lies = Amagaura.On(.1f, -Pier.High - .15f, 1.22f); private static readonly float Heads = Amagaura.Turn + MathF.PI / 2;
    // The rope is tied to a ring in the bow.
    private static readonly Vector3 Ring = new(0, .92f, 2.95f), Scoop = new(.24f, .42f, -.42f);

    // ---------------------------------------------------------------- how it floats

    private RigidWorld? _world; private Buoyancy? _float; private Water? _sea; private int _body; private FloodedHull? _hull; private Vector3 _was; private Quaternion _turned = Quaternion.Identity;
    public FloodedHull? Hull => _hull;
    internal static ConvexHull Space(float inward, float low, float high)
    {
        var all = new List<Vector3>(); foreach (float t in (float[])[.03f, .16f, .32f, .48f, .62f, .75f, .88f, .97f]) foreach (int s in (int[])[-1, 1]) for (int k = 0; k <= 2; k++) { var p = Boat.Line(t, k); all.Add(new(s * MathF.Max(.02f, p.X - inward), k == 2 ? MathF.Min(p.Y, high) : p.Y + low, (Boat.Half - inward) * (2 * t - 1))); }
        return ConvexHull.FromPoints([.. all]);
    }
    private void Launch(ProjectGame w)
    {
        var hull = Space(0, 0, .70f); var world = new RigidWorld { AngularDamping = .5f, LinearDamping = .08f }; _body = world.Add(RigidMotion.Dynamic, [RigidShape.Convex(hull, density: Weighs / hull.Volume)], Lies, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Heads), .2f);
        // What it can knock against: the piles of the pier, and the other boat.
        void Stands(Vector3 at, Vector3 half) => world.Add(RigidMotion.Static, [RigidShape.Box(half)], at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Amagaura.Turn));
        Stands(Amagaura.On(0, -1.1f, -Pier.Head / 2 - .1f), new(Pier.Wide - .1f, 1.0f, Pier.Head / 2)); Stands(Amagaura.On(Pier.Moored.X, -1, Pier.Moored.Z), new(.85f, .9f, 3.3f));
        var rim = new List<HullOpening>(); foreach (int s in (int[])[-1, 1]) foreach (float t in (float[])[.16f, .30f, .44f, .58f, .70f]) { var p = Boat.Line(t, 2); rim.Add(new(new(s * p.X, p.Y + .10f, Boat.Half * (2 * t - 1)), .031f)); }
        _float = new(world, _sea = new Water(Tides.Level(w), new WaterWaves(new(.5f, 1), 9, .035f))); _hull = _float.AddHull(_body, [Space(.035f, .05f, .62f)], [.. rim]); _world = world; (_was, _turned) = (world[_body].Position, world[_body].Orientation);
    }

    public Vector3 To(Vector3 p) { var b = _world![_body]; return b.Position + Vector3.Transform(p, b.Orientation); }
    private float Heading { get { var f = Vector3.Transform(Vector3.UnitZ, _world![_body].Orientation); return (float)Math.Atan2(f.X, f.Z); } }
    /// <summary>How full it is, from 0 to 1, and how far it is from its post.</summary>
    public float Full => _hull == null ? 0 : _hull.Volume / _hull.Capacity;
    public float Out => _world == null ? 0 : Far(To(Ring), Post);

    // ---------------------------------------------------------------- who stands in it

    public bool Aboard { get; private set; } public bool Tied { get; private set; } = true; public static bool Lent(ProjectGame w) => w.Fact("coast.boat") != "";
    /// <summary>Where the hunter stands in it.</summary>
    public Vector3 Where => _at;
    public void Pour(float volume) => _hull?.Pour(0, volume);
    /// <summary>Somebody knocks on it or leans on it. Both are in the numbers of the boat.</summary>
    public void Pushed(Vector3 impulse, Vector3 at) => _world?.ApplyImpulse(_body, Vector3.Transform(impulse, _world[_body].Orientation), To(at));
    private Vector3 _at, _from; private int _steps, _pulls, _bails, _creaks, _held = 240; private bool _out, _low; private float _lean;
    /// <summary>What the hands of the player do: how far they are in one pull or one throw, from 0 to 1.</summary>
    public float Pulling => _pulls / (float)Pulls; public float Bailing => _bails / (float)Bails;
    public bool Busy => _pulls > 0 || _bails > 0 || _steps > 0;

    /// <summary>How high one stands at a point of it. Over a beam one steps.</summary>
    private static float Deck(float z)
    {
        float t = (z / Boat.Half + 1) / 2, y = Boards; y = Mix(y, .345f, Easing.Smooth(Math.Clamp((.21f - t) / .03f, 0, 1))); y = Mix(y, .60f, Easing.Smooth(Math.Clamp((t - .745f) / .035f, 0, 1)));
        foreach (float beam in (float[])[.17f, .47f, .74f]) y += .10f * MathF.Max(0, 1 - MathF.Abs(t - beam) * 40); return y;
    }
    private static float Room(float z) => MathF.Max(.04f, Boat.Line((z / Boat.Half + 1) / 2, 1).X - .24f);
    private Vector3 Stands => To(_at with { Y = Deck(_at.Z) });

    /// <summary>At once at the end of the rope, with the hunter in it and with so much water.</summary>
    internal void Cast(ProjectGame w, float water)
    {
        Reset(); w.Facts["coast.boat"] = w.Facts["coast.lent"] = "1"; w.Facts.Remove("coast.sunk"); w.Hunter.Hook.Reset(); w.Hunter.Place(Landing, Flat(Amagaura.On(0, 0, 9) - Landing)); Launch(w); _w = w; Tied = false; Thrown = 0;
        _world!.SetPose(_body, Amagaura.On(1.2f, -Pier.High - .16f, 19.5f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, Amagaura.Turn + MathF.PI + .25f)); if (water > 0) _hull!.Pour(0, _hull.Capacity * water); (_was, _turned) = (_world[_body].Position, _world[_body].Orientation); Board(w); _steps = 0; w.Hunter.Feet = w.Hunter.FeetBefore = Stands; w.Hunter.Yaw = w.Hunter.YawBefore = Heading + Math.PI;
    }
    /// <summary>The boat is at the pier again, and the hunter stands on it.</summary>
    internal void Lands(ProjectGame w) { Leave(w); w.Hunter.Hook.Reset(); w.Hunter.Feet = w.Hunter.FeetBefore = Landing; }
    /// <summary>How often somebody has thrown water out of it since it was cast off.</summary>
    internal int Thrown { get; private set; }

    public void Reset() { _world = null; Aboard = _out = _low = false; Tied = true; (_steps, _pulls, _bails, _held) = (0, 0, 0, 240); }

    /// <summary>The boat moves first, and whoever stands in it afterwards.</summary>
    public void Tick(ProjectGame w)
    {
        _w = w; Morning(w); Knocks.Of(w).Tick(w, this); Yokai.Drowned.Of(w).Tick(Knocks.Of(w)); var h = w.Hunter; if (!Lent(w) || w.Chapter != Chapter.Free || Far(h.Feet, Post) > 130) { if (_world != null) Leave(w); return; }
        if (_world == null) { Launch(w); Staged(w); }
        var world = _world!; var b = world[_body]; (_was, _turned) = (b.Position, b.Orientation); float heads = Heading; var ring = To(Ring);
        if (Aboard) world.ApplyForce(_body, new(0, -Hunter * G, 0), Stands);
        // The tide: slowly out, and a little to the side. Two lines hold it at the pier, and later only the long one does.
        var flat = Flat(b.Velocity); var away = Flat(ring - Post); float far = Length(away);
        if (Tied)
        {
            // Whoever has just caught the post pulls the boat round slowly.
            _held = Math.Min(240, _held + 1); float firm = Easing.Smooth(_held / 240f);
            foreach (float z in (float[])[-2.4f, 2.4f]) { var at = To(new(0, .4f, z)); var goal = Lies + new Vector3((float)Math.Sin(Heads), 0, (float)Math.Cos(Heads)) * z; world.ApplyForce(_body, Scale(Flat(goal - at), 1.6f * firm) - Scale(flat, .45f), at); }
        }
        else
        {
            var tide = Amagaura.On(3.5f, 0, 40) - Amagaura.On(0, 0, 0); world.ApplyForce(_body, Scale(Unit(tide), .15f * Easing.Smooth(Math.Clamp((Rope + 2 - far) / 6, 0, 1))) - Scale(flat, .05f + .40f * Knocks.Of(w).Holds), To(new(0, .3f, -.6f)));
            // A rope only pulls, and only when it is tight.
            if (far > Rope) world.ApplyForce(_body, Scale(Unit(away), -MathF.Min(.9f, (far - Rope) * 1.1f) - .5f * MathF.Max(0, Dot(flat, Unit(away)))), ring);
            if (_pulls > 0) { float u = 1 - Pulling, how = MathF.Max(0, (float)Math.Sin(u * Math.PI)); world.ApplyForce(_body, Scale(Unit(away), -.95f * how), ring); if (--_pulls == 0 && far < Close) Tie(w); }
        }
        Tides.Lift(_sea!, world, _body, w, false); _float!.Step(); world.Step();
        if (_bails > 0) { _bails--; if (_bails == Bails / 2) { _hull!.Pour(0, Knocks.Of(w).Fight != null ? -.040f : -.026f); Thrown++; w.Cue("bail-throws", To(new(1.1f, .5f, _at.Z)), 1); } }
        if (!Busy && _shows != "" && w.Since > 30) { if (_shows == "pull") Pull(w); else if (_shows == "bail") Bail(w); else w.Hunter.Hook.Shown(_shows); }
        Listens(w, b.AngularVelocity); if (!Aboard) return;
        // Whoever stands in it turns with it.
        h.Yaw += Math.IEEERemainder(Heading - heads, 2 * Math.PI); float wet = _hull!.LevelIn(0) - Stands.Y; if (Full > .01f && wet > 0) h.Wade(wet);
        if (Full > .93f || To(new(0, .62f, 0)).Y < Tides.Level(w)) Sinks(w);
    }

    // ---------------------------------------------------------------- the boat hook, see Blade/Hook.cs

    /// <summary>Where the hook lies on the beams, and where the lantern hangs before the stem meanwhile.</summary>
    internal static readonly Vector3 Beam = new(-.46f, .668f, -.35f), Stem = new(0, 1.62f, 3.98f);
    /// <summary>Where a lantern hangs over the water at one side, in the night of <see cref="Lend"/>.</summary>
    internal static Vector3 Pegs(int side) => new(side * 1.04f, 1.30f, .95f);
    /// <summary>What the point of the hook has met: the pier, or nothing. Whoever pulls holds on to it, and whoever thrusts pushes the boat away from it.</summary>
    internal string Hooked(Vector3 from, Vector3 tip, bool pulls)
    {
        if (Knocks.Of(_w!).Met(_w!, this, from, tip, pulls)) { _side = Dot(tip - from, Side) >= 0 ? 1 : -1; return pulls ? "ladle" : "hand"; } if (Tied || Far(tip, Post) > 1.1f || MathF.Abs(tip.Y - Post.Y) > 1.3f) return ""; if (!pulls) _world!.ApplyImpulse(_body, Scale(Unit(Flat(To(_at) - Post)), .30f), To(_at)); return "pier";
    }
    /// <summary>The arms pull at what the hook holds, and the boat comes.</summary>
    internal void Hauled(string what, Vector3 from, float how)
    {
        // A drowned hand does not let go at once. It leans the boat over, and a full boat takes water with that.
        if (what == "ladle") { float side = MathF.Sign(_side); _world!.ApplyForce(_body, new(0, -.95f * how, 0), To(new(side * .80f, .6f, _at.Z))); }
        if (what == "pier" && !Tied) { _world!.ApplyForce(_body, Scale(Unit(Flat(Post - from)), 1.5f * how), To(new(0, .3f, _at.Z))); if (Far(To(Ring), Post) < Close) { Tie(_w!); } } }
    private ProjectGame? _w; private float _side = 1;

    /// <summary>One step of the feet, in the boat. By is what they want in the world.</summary>
    public Vector3 Walk(Vector3 by)
    {
        if (_steps == 0 && !Busy) { var (s, c) = SinCos(Heading); var to = new Vector3(by.X * c - by.Z * s, 0, by.X * s + by.Z * c); _at.Z = Math.Clamp(_at.Z + to.Z, -2.45f, 2.25f); float room = Room(_at.Z); _at.X = Math.Clamp(_at.X + to.X, -room, room); }
        return Stands;
    }
    /// <summary>After the hunter has moved, or has been moved, the feet are where the boat is.</summary>
    public void Carry(ProjectGame w)
    {
        if (!Aboard) return; var h = w.Hunter; if (_steps == 0) { h.Feet = Stands; return; }
        // Over the rail, down or up. The eyes go in an arc, and nothing else happens in this half second.
        _steps--; float u = Easing.Smooth(1 - _steps / (float)Steps); var to = _out ? Landing : Stands; h.Feet = Mix(_from, to, u) + new Vector3(0, .34f * 4 * u * (1 - u), 0);
        if (_steps > 0) return; w.Cue("step", h.Feet, .8f); if (_out) { Aboard = _out = false; h.Deck = null; h.Feet = Landing; }
    }

    private void Board(ProjectGame w) { Aboard = true; _out = false; w.Hunter.Deck = Walk; _at = new(0, 0, -.62f); _from = w.Hunter.Feet; _steps = Steps; w.Cue("wood", To(Scoop), .5f); }
    private void Off(ProjectGame w) { _out = true; _from = w.Hunter.Feet; _steps = Steps; w.Cue("wood", To(Scoop), .5f); }
    private void Tie(ProjectGame w) { (Tied, _held) = (true, 0); w.Cue("wood", Post, .8f); }
    private void Leave(ProjectGame w) { if (Aboard) { Aboard = false; w.Hunter.Deck = null; } Reset(); }
    private void Sinks(ProjectGame w)
    {
        if (Lend.Fails(w, "The boat goes down under you. The rope is still in your hand.")) return;
        // The rope is still there, and whoever holds on to it comes ashore: wet, cold and without a boat for the moment.
        var h = w.Hunter; Leave(w); h.Feet = h.FeetBefore = Landing; h.Bitten(26, Amagaura.On(0, 0, 9), "sea"); w.Cue("boat-sinks", Landing, 1); w.Speak("The boat goes down under you. The rope is still in your hand.", 260); w.Facts.Remove("coast.boat"); w.Facts["coast.sunk"] = Night(w) ? "night" : "day"; Knocks.Of(w).Reset();
    }
    private static bool Night(ProjectGame w) => w.Hour is > 18.6f or < 4.6f;
    /// <summary>A sunk boat is gone until the next morning. Then they have found it and pulled it up, and nobody says anything about it.</summary>
    private static void Morning(ProjectGame w)
    {
        string sunk = w.Fact("coast.sunk"); if (sunk == "day" && Night(w)) w.Facts["coast.sunk"] = "night"; else if (sunk == "night" && w.Hour is >= 6 and < 18) { w.Facts.Remove("coast.sunk"); w.Facts["coast.boat"] = "lent"; }
    }
    private void Listens(ProjectGame w, Vector3 spins)
    {
        // The hull talks when it turns quickly, and one hears it when the rail goes under.
        float lean = Vector3.Transform(Vector3.UnitX, _world![_body].Orientation).Y; if (_creaks > 0) _creaks--; else if (MathF.Abs(lean - _lean) > .0022f && Aboard) { w.Cue("hull-creaks", To(new(0, .5f, 1.6f)), 1); _creaks = 70; }
        _lean = lean; bool low = _hull!.Inflow > .004f; if (low && !_low) w.Cue("rail-under", To(new(lean < 0 ? .8f : -.8f, .5f, 0)), 1); _low = low;
    }

    private string _shows = "";
    /// <summary>What a stage asks for: "pull" and "bail" do that over and over, for pictures of the hands, "out" stands in it at the end of the rope, "wet" also has water in it.</summary>
    private void Staged(ProjectGame w)
    {
        if (w.Fact("coast.boat") is not ("out" or "wet" or "pull" or "bail" or "hook" or "thrust" or "reach") || w.Hunter.Deck != null) return; _shows = w.Fact("coast.boat") is "pull" or "bail" or "hook" or "thrust" or "reach" ? w.Fact("coast.boat") : ""; bool wet = w.Fact("coast.boat") is "wet" or "bail"; w.Facts["coast.boat"] = "lent"; Tied = false; float heads = Amagaura.Turn + MathF.PI + .5f;
        _world!.SetPose(_body, Amagaura.On(2.6f, -Pier.High - .16f, 14), Quaternion.CreateFromAxisAngle(Vector3.UnitY, heads)); if (wet) _hull!.Pour(0, _hull.Capacity * .30f); if (Knocks.Staged(w)) Knocks.Of(w).Shown(w); Board(w); _steps = 0; w.Hunter.Feet = w.Hunter.FeetBefore = Stands; w.Hunter.Face(Post); (_was, _turned) = (_world[_body].Position, _world[_body].Orientation);
    }

    // ---------------------------------------------------------------- what the hands can do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        // Nami has the boat of her father to give away, and gives it as if it were nothing.
        if (w.Fact("coast.lent") == "" && w.Chapter == Chapter.Free && Neighbours.Of(w)["nami"] is { Settled: true } nami && Far(nami.Feet, w.Hunter.Feet) < 4)
            yield return new("skiff.ask", nami.Feet + new Vector3(0, nami.At!.Sits ? .75f : 1.2f, 0), "Ask Nami for a boat", g => { g.Facts["coast.lent"] = "1"; g.Facts["coast.boat"] = "lent"; g.Speak("“Take the small one,” says Nami. “It was my father’s spare. Tie the long rope. Nobody goes further than the rope.”", 420); }) { Reach = 3 };
        var n = Of(w); if (!Lent(w) || n._world == null || n._steps > 0) yield break;
        if (!n.Aboard) { if (n.Tied && n._held > 150) yield return new("skiff.in", n.To(new(0, .7f, -.3f)), "Step into the boat", g => Of(g).Board(g)) { Reach = 3.1f }; else if (n.Out > Close) yield return new("skiff.fetch", Post, "Pull the boat in", g => Of(g).Pull(g)); yield break; }
        if (n.Busy) yield break;
        if (n.Tied && n._held > 150) { yield return new("skiff.out", Amagaura.On(0, .1f, -.25f), "Climb onto the pier", g => Of(g).Off(g)) { Reach = 3.4f }; yield return new("skiff.go", n.To(Ring), "Let the rope run", g => Of(g).Loose(g)) { Reach = 5 }; }
        else if (!n.Tied && !Lend.Night(w)) yield return new("skiff.pull", n.To(Ring), "Pull on the rope", g => g.Hunter.Hook.Lay(Of(g).Pull)) { Reach = 5.5f, Fights = true };
        if (w.Hunter.Hook.Change == 0) yield return new("skiff.hook", n.To(Beam with { Z = n._at.Z + .5f }), w.Hunter.Hook.Out ? "Lay the hook down" : "Take the boat hook", g => { if (g.Hunter.Hook.Out) g.Hunter.Hook.Lay(); else g.Hunter.Hook.Take(); }) { Reach = 2.6f, Fights = true };
        if (n.Full > .012f) yield return new("skiff.bail", n.To(new(0, .25f, n._at.Z + .35f)), "Throw out the water", g => g.Hunter.Hook.Lay(Of(g).Bail)) { Reach = 2.6f, Fights = true };
    }
    private void Loose(ProjectGame w) { Tied = false; w.Cue("wood", To(Ring), .5f); if (w.Dog.Mood != Dogs.Away) w.Cue("whine", w.Dog.Feet + new Vector3(0, .5f, 0), .7f); }
    private void Pull(ProjectGame w) { if (_pulls > 0) return; _pulls = Pulls; w.Cue("cloth", w.Hunter.Eyes, .4f); }
    private void Bail(ProjectGame w) { if (_bails > 0) return; _bails = Bails; w.Cue("bail-fills", w.Hunter.Feet, 1); }

    // ---------------------------------------------------------------- the picture

    internal static House Shell => Made;
    private static readonly House Made = new("coast-skiff", (m, fine, _) => { Boat.Build(m, fine, 0, false, scoop: false); Boat.Floor(m); }, 3.6f) { Plain = 40 };
    public static Matrix4x4 At(Skiff n, float blend) { if (n._world == null) return Matrix4x4.Identity; var (at, turn) = n.Shown(blend); return Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); }
    private static readonly Lazy<Mesh> Strand = new(() =>
    {
        var at = new List<Vertex>(); var ix = new List<uint>(); for (int j = 0; j <= 6; j++) for (int i = 0; i <= 7; i++) { float a = i / 7f * MathF.Tau; var n = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); float twist = .72f + .28f * MathF.Sin(a * 2 + j * MathF.PI * 2 / 3); at.Add(new(n * (.0125f + .0015f * twist) + new Vector3(0, 0, j / 6f), n, new(new Vector3(.21f, .155f, .095f) * twist, 1), new(i / 7f, j))); }
        for (uint j = 0; j < 6; j++) for (uint i = 0; i < 7; i++) { uint q = j * 8 + i; ix.AddRange([q, q + 1, q + 9, q, q + 9, q + 8]); } return new([.. at], [.. ix]) { Material = new PbrMaterial(Vector4.One, 0, .9f) };
    });
    /// <summary>A point in the numbers of the boat when it is at or under its boards, or nothing. An arrow asks.</summary>
    internal Vector3? Under(Vector3 at) => Inside(at) is { } p && p.Y <= Deck(p.Z) ? p : null;
    /// <summary>A point in the numbers of the boat when it is between its sides, or nothing. In there one can be lower than the sea and dry.</summary>
    internal Vector3? Inside(Vector3 at)
    {
        if (_world == null) return null; var b = _world[_body]; var p = Vector3.Transform(at - b.Position, Quaternion.Conjugate(b.Orientation)); float t = (p.Z / Boat.Half + 1) / 2;
        return t is > .02f and < .98f && p.Y is > -.3f and < 1.2f && MathF.Abs(p.X) < Boat.Line(t, 1).X ? p : null;
    }
    internal static Mesh Twine => Strand.Value;
    /// <summary>The ring in the bow in the picture, and the side over which water is thrown.</summary>
    internal Vector3 Bow(float blend) { var (at, turn) = Shown(blend); return at + Vector3.Transform(Ring, turn); }
    internal Vector3 Side => Vector3.Transform(Vector3.UnitX, _world![_body].Orientation);
    public static bool Ahead() => Made.Beside() || Knocks.Ahead();

    private (Vector3 At, Quaternion Turn) Shown(float blend) { var b = _world![_body]; return (Vector3.Lerp(_was, b.Position, blend), Quaternion.Slerp(_turned, b.Orientation, blend)); }
    public void Draw(Canvas canvas, ProjectGame w)
    {
        if (_world == null) return; var (at, turn) = Shown(canvas.Blend); Made.Draw(canvas, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), moves: true); if (Bailing == 0 && !(w.Hunter.Scoops && w.Hunter.Hauls > 0)) Blade.Haul.Lies(canvas, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(.24f, .30f, -.42f) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at));
        if (!w.Hunter.Hook.Out) Blade.Hook.Lies(canvas, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at));
        // While somebody pulls, the rope lies in the hands: see Blade/Haul.cs.
        if (Pulling > 0) return;
        // The rope hangs from the post into the water and comes out of it again at the bow. A tight one is nearly straight.
        Vector3 a = Post, b = at + Vector3.Transform(Ring, turn); float far = Vector3.Distance(a, b), slack = Tied ? .25f : MathF.Max(.05f, 1.6f * (1 - far / (Rope + .6f)) + .10f) * (1 - .8f * MathF.Max(0, MathF.Sin(Pulling * MathF.PI))); const int n = 26; var line = new Instance[n];
        Vector3 Hang(float u) { var p = Vector3.Lerp(a, b, u) - new Vector3(0, 4 * slack * u * (1 - u), 0); return p with { Y = MathF.Max(p.Y, Tides.Level(w) - .05f) }; }
        for (int i = 0; i < n; i++) { Vector3 p = Hang(i / (float)n), q = Hang((i + 1) / (float)n), z = q - p, x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)), y = Vector3.Normalize(Vector3.Cross(z, x)); line[i] = new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1), Vector4.One); }
        canvas.Scene.Batches.Add(new(Strand.Value, line) { Passes = RenderPass.Both, Id = "skiff-rope" });
    }
    /// <summary>The water in it, and none of the sea. Call it right after the sea.</summary>
    public void Pour(Canvas canvas, WaterGeometry sea)
    {
        if (_world == null) return; var (at, turn) = Shown(canvas.Blend); // Foam belongs to a shore, and here everything is shallow.
        var look = sea.Sea; sea.Sea = look with { Foam = 0 }; sea.AppendHull(canvas.Scene, _hull!, at, turn, canvas.Blend); sea.Sea = look;
    }
}
