using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The reed ferry. A man poles whoever stands on the landing through the reeds and back, and takes no money from the wet. By day the boat lies as deep on the way back as on the way there.
/// After dark something gets in on the other shore. Nobody sees it: the boat dips on one side, lies deeper, and rises again at the landing. He never looks at that seat.
/// One can lay the fare there, and then he rows on with a light boat. Or one tells him, he looks, and it was his last crossing.
/// Facts: ferry ("paid", "told", "gone"), ferry.at ("east" while the boat lies there), ferry.met, ferry.fare.
/// </summary>
internal sealed class Ferry
{
    private const float Weighs = .66f, Man = .072f, Hunter = .078f, Water_ = .34f, G = 9.81f, Lies = 4.35f, Stern = 2.98f; private const int Steps = 38;
    private static readonly ConditionalWeakTable<ProjectGame, Ferry> Games = [];
    public static Ferry Of(ProjectGame w) => Games.GetValue(w, _ => new());

    private static readonly Curve Lane = Curve.Through([.. Lagoon.Way.Select(p => p with { Y = Lagoon.Level })]); private static readonly float Last = Lane.Length - Lies;
    private static readonly Vector3 Middle = new(-120, Lagoon.Level, 356);
    private static Landings.End Shore(bool east) => east ? Landings.East : Landings.West;
    public static Vector3 Landing(bool east) => Shore(east).On(Landings.Near + .45f, Landings.High, Lies);

    // ---------------------------------------------------------------- how it floats

    private RigidWorld? _world; private Buoyancy? _float; private FloodedHull? _hull; private int _body; private Vector3 _was; private Quaternion _turned = Quaternion.Identity;
    private static ConvexHull Space(float inward, float low, float high)
    {
        var all = new List<Vector3>(); foreach (float e in (float[])[-1, -.85f, -.6f, 0, .6f, .85f, 1]) foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 2; k++) { var p = Punt.Line(e, k); all.Add(new(s * (p.X - inward), k == 0 ? p.Y + low : MathF.Min(p.Y, high), e * (Punt.Half - inward))); } return ConvexHull.FromPoints([.. all]);
    }
    private void Launch(ProjectGame w)
    {
        _s = w.Fact("ferry.at") == "east" ? Last : Lies; _to = 0; _v = 0; _beat = 0; bool east = _s > 50; (_z, _x) = Place(east ? -1 : 1); _faces = east ? -1 : 1;
        var hull = Space(0, 0, .5f); var world = new RigidWorld { AngularDamping = .7f, LinearDamping = .08f }; var (at, heads) = Where(_s); _body = world.Add(RigidMotion.Dynamic, [RigidShape.Convex(hull, density: Weighs / hull.Volume)], at - new Vector3(0, .11f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, heads), .2f);
        _float = new(world, new Water(Lagoon.Level, new WaterWaves(new(.6f, .4f), 4, .008f))); _hull = _float.AddHull(_body, [Space(.035f, .04f, .5f)], []); _hull.Pour(0, .045f); _world = world; (_was, _turned) = (world[_body].Position, world[_body].Orientation);
    }
    private static (Vector3 At, float Turn) Where(float s) { Vector3 a = Lane.At(s - 2.2f).Position, b = Lane.At(s + 2.2f).Position; return (Mix(a, b, .5f), (float)Math.Atan2(b.X - a.X, b.Z - a.Z)); }
    /// <summary>The ferryman speaks from where he stands with his pole.</summary>
    internal static Vector3? Voice(ProjectGame w, string text) => text.Contains("says the ferryman") && Of(w) is { _world: not null } n ? n.To(new(n._x, 1.45f, n._z)) : null;
    public Vector3 To(Vector3 p) { var b = _world![_body]; return b.Position + Vector3.Transform(p, b.Orientation); }
    private float Heading { get { var f = Vector3.Transform(Vector3.UnitZ, _world![_body].Orientation); return (float)Math.Atan2(f.X, f.Z); } }
    /// <summary>How far it lies from the first landing, how deep its middle lies in the water, and how far it leans to the side of the seat.</summary>
    public float Along => _s; public float Depth => _world == null ? 0 : Lagoon.Level - _world[_body].Position.Y; public float Leans => _world == null ? 0 : -Vector3.Transform(Vector3.UnitX, _world[_body].Orientation).Y;

    // ---------------------------------------------------------------- the crossing

    // Where it is on its way and how fast, where it goes: 1 east, -1 west, 0 when it waits. The stroke of the pole, and how much of the one who got in is there.
    private float _s = Lies, _v, _beat, _weight; private int _to, _time, _goes, _feet, _stops; private bool _deep, _heavy, _hunts;
    public int Goes => _to; public float Beat => _beat; public float Weight => _weight; public bool Deep => _deep;
    internal bool East => _s > Lane.Length / 2; internal bool Heavy => _heavy; internal bool Crosses => !Waits; internal Vector3 Pole => To(new(_x, 1.45f, _z)); private bool Waits => _to == 0 && _goes == 0; private static bool Gone(ProjectGame w) => w.Fact("ferry") == "gone";
    internal static bool Dark(ProjectGame w) => w.Hour is > 17.8f or < 5;

    private static (float Z, float X) Place(int to) => (-Stern * to, -.36f * to);
    private float _z, _x, _zWas, _xWas, _faces = 1, _facesWas = 1; private bool _walks;
    /// <summary>He goes to the other end instead of turning the boat, past whoever stands in the way.</summary>
    private bool Changes(int to)
    {
        var (z, x) = Place(to); (_zWas, _xWas, _facesWas) = (_z, _x, _faces); float left = z - _z; _walks = MathF.Abs(left) > .02f || MathF.Abs(x - _x) > .02f;
        float side = Aboard && MathF.Abs(_z) < 2.4f ? _at.X > 0 ? -.34f : .34f : MathF.Abs(left) > .5f ? 0 : x; _z += Math.Clamp(left, -.0125f, .0125f); _x += Math.Clamp(side - _x, -.008f, .008f); float want = MathF.Abs(left) > .3f ? MathF.Sign(left) : to; _faces += Math.Clamp(want - _faces, -.035f, .035f); return !_walks && MathF.Abs(_faces - to) < .01f;
    }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (w.Chapter != Chapter.Free || Far(h.Feet, Middle) > 135) { if (_world != null) Leave(w); if (w.Fact("ferry") == "told") { w.Facts["ferry"] = "gone"; w.Facts.Remove("ferry.at"); } return; }
        if (_world == null) { Launch(w); Staged(w); }
        var world = _world!; var b = world[_body]; (_was, _turned) = (b.Position, b.Orientation); float heads = Heading; int side = _to != 0 ? _to : _goes != 0 ? _goes : East ? -1 : 1; bool ready = Changes(side); _time++;
        if (_goes != 0 && ready) { (_to, _goes, _time, _hunts) = (_goes, 0, 0, Aboard); _deep = _to < 0 && Aboard && Dark(w) && w.Fact("ferry") == ""; w.Cue("wade", To(new(_x, 0, _z)), .4f); }
        Strokes(w); Boards(w);
        // It is led along its way, and floats, tips and turns by itself.
        foreach (float z in (float[])[-2.2f, 2.2f]) { var p = To(new(0, .12f, z)); var goal = Lane.At(_s + z); var flows = b.Velocity + Vector3.Cross(b.AngularVelocity, p - b.Position); world.ApplyForce(_body, Scale(Flat(goal.Position - p), 3) + Scale(Scale(Flat(goal.Tangent), _v) - Flat(flows), 2.2f), p); }
        if (!Gone(w)) world.ApplyForce(_body, new(0, -Man * G, 0), To(new(_x, .33f, _z))); if (Aboard) world.ApplyForce(_body, new(0, -Hunter * G, 0), Stands); if (_weight > 0) world.ApplyForce(_body, new(0, -Water_ * G * _weight, 0), To(Punt.Seat));
        // Weight goes onto the pole, and the end where he stands comes up a little.
        if (_to != 0) world.ApplyForce(_body, new(0, .16f * Stroke.Lean(_beat - MathF.Floor(_beat)), 0), To(new(_x, .33f, _z)));
        _float!.Step(); world.Step(); Hound(w); if (Aboard) h.Yaw += Math.IEEERemainder(Heading - heads, 2 * Math.PI);
    }

    private void Strokes(ProjectGame w)
    {
        if (_to == 0) { _v = 0; return; } if (_stops > 0) { _stops--; _v *= .985f; _s += _v / 60; return; } float left = _to > 0 ? Last - _s : _s - Lies, turn = _beat - MathF.Floor(_beat); bool glides = left < 3.1f;
        // The last metres it glides, with the pole out of the water.
        if (!glides || turn is < .84f or > .87f) { float was = MathF.Floor(_beat); _beat += 1 / 240f; if (MathF.Floor(_beat) > was) w.Cue("wade", To(new(_x - .6f * _to, -.1f, _z + .3f * _to)), .30f); }
        float push = turn is > .08f and < .60f && !(glides && left < 1) ? 1.05f * (float)Math.Sin((turn - .08f) / .52f * Math.PI) : 0, speed = MathF.Abs(_v); speed += (push - .35f * speed * (1 + .35f * _weight)) / 60; if (glides) speed = Math.Clamp(speed, MathF.Min(.30f, .04f + .4f * left), .06f + .46f * left);
        speed = MathF.Min(speed, left * 60); _s += speed / 60 * _to; _v = speed * _to; if (left > .012f) return;
        bool east = _to > 0; (_s, _to, _v, _time, _beat) = (east ? Last : Lies, 0, 0, 0, MathF.Ceiling(_beat)); w.Cue("wood", To(new(east ? -.7f : .7f, .4f, 0)), .7f); if (east) w.Facts["ferry.at"] = "east"; else w.Facts.Remove("ferry.at");
        if (_heavy) _feet = 200; else if (Aboard && !east && w.Fact("ferry") == "told") w.Speak("He puts the pole into the ground beside the boat and leaves his hand on it. “Thirty years,” says the ferryman. “I thought it was the wood.”", 420);
    }

    /// <summary>What gets in, how it lies in the boat, and how it leaves.</summary>
    private void Boards(ProjectGame w)
    {
        if (_deep && _to < 0)
        {
            var out_ = To(new(1.1f, -.1f, Punt.Seat.Z)); if (_time == 70) w.Cue("wade", out_, .55f); if (_time == 150) { w.Cue("splash", out_, .30f); w.Cue("wood", To(Punt.Seat), .6f); _heavy = true; if (_dog) w.Cue("whine", w.Dog.Feet + new Vector3(0, .5f, 0), .5f); }
            if (_heavy && _time % 170 == 20) w.Cue("lap", To(Punt.Seat), .5f); if (_heavy && _time == 1500 && Aboard) w.Speak("“It is an old boat,” says the ferryman. “It lies as it likes.”", 300);
        }
        // At the landing it gets out: the boat rises, and there are steps on the boards, and then on the grass.
        if (_feet > 0) { _feet--; if (_feet == 130) { _heavy = _deep = false; w.Cue("wood", To(Punt.Seat), .5f); } if (_feet < 130 && _feet % 26 == 4) w.Cue(_feet > 60 ? "step" : "wade", Landings.West.On(Landings.Middle, Landings.High, Lies - (130 - _feet) * .055f), .34f); }
        _weight += Math.Clamp((_heavy ? 1 : 0) - _weight, -1 / 50f, 1 / 75f);
    }
    private void Lightens(ProjectGame w) { _heavy = _deep = false; w.Cue("splash", To(new(1.0f, 0, Punt.Seat.Z)), .45f); }

    // The dog comes along. It jumps in when it is near, and it is the only one who looks at the seat when somebody sits there.
    private int _hops; private bool _dog; private Vector3 _leapt; private static readonly Vector3 Curled = new(-.24f, Punt.Boards, .42f);
    private void Hound(ProjectGame w)
    {
        var dog = w.Dog; if (dog.Mood is not (Hounds.Dogs.Heel or Hounds.Dogs.Sit or Hounds.Dogs.Lead or Hounds.Dogs.Point) || dog.Goes != null || dog.Lent != null) { if (_dog) { _dog = false; dog.Rides = null; } return; }
        if (!_dog)
        {
            if (Aboard && !_out && _to == 0 && _steps == 0 && Far(dog.Feet, Landing(East)) < 2.6f) { (_dog, _hops, _leapt) = (true, Leap, dog.Feet); w.Cue("bell", dog.Feet, .12f); } else return;
        }
        // It gets out after the hunter does, and first when somebody else is in there.
        if (_to == 0 && !Aboard && _hops == 0) { if (_leapt != default) { _leapt = default; _hops = -Leap; } }
        bool sees = _deep && _time > 130; var into = To(Curled); var front = sees ? To(Punt.Seat) + new Vector3(0, .5f, 0) : To(new(-.2f, .8f, _to != 0 ? 9 * _to : East ? -9 : 9)); var land = Landing(East) + Scale(Shore(East).Ahead, -1.1f);
        if (_hops > 0) { _hops--; float u = 1 - _hops / (float)Leap; dog.Rides = (Mix(_leapt, into, Easing.Smooth(u)) + new Vector3(0, 1.4f * u * (1 - u), 0), into); if (_hops == 0) w.Cue("wood", into, .35f); }
        else if (_hops < 0) { _hops++; float u = 1 + _hops / (float)Leap; dog.Rides = (Mix(into, land, Easing.Smooth(u)) + new Vector3(0, 1.4f * u * (1 - u), 0), land); if (_hops == 0) { dog.Rides = null; dog.Feet = land; _dog = false; dog.Go(Hounds.Dogs.Heel); w.Cue("bell", land, .12f); } }
        else { dog.Rides = (into, front); if (sees && _time % 400 == 300) w.Cue(_time % 800 == 300 ? "whine" : "growl", into + new Vector3(0, .4f, 0), .45f); }
    }
    private const int Leap = 30;

    // ---------------------------------------------------------------- who stands in it

    public bool Aboard { get; private set; } private bool _out; private int _steps; private Vector3 _at, _from; private Vector3 Stands => To(_at with { Y = Punt.Deck(_at.Z) });
    private Vector3 Walk(Vector3 by)
    {
        if (_steps > 0) return Stands; var (s, c) = SinCos(Heading); float x = _at.X + by.X * c - by.Z * s, z = _at.Z + by.X * s + by.Z * c, room = Punt.Room(z);
        // Nobody goes past him, and nobody sits on that seat: it is wet.
        int to = _faces < 0 ? -1 : 1; if (!_walks) z = to > 0 ? Math.Clamp(z, -2.05f, 2.9f) : Math.Clamp(z, -2.9f, 2.05f); else if (MathF.Abs(z - _z) < .7f) x = _x > 0 ? MathF.Min(x, -.22f) : MathF.Max(x, .22f); _at = new(Math.Clamp(x, -room, room), 0, Math.Clamp(z, -2.9f, 2.9f)); return Stands;
    }
    public void Carry(ProjectGame w)
    {
        if (!Aboard) return; var h = w.Hunter; if (_steps == 0) { h.Feet = Stands; return; } _steps--; float u = Easing.Smooth(1 - _steps / (float)Steps); h.Feet = Mix(_from, _out ? Landing(East) : Stands, u) + new Vector3(0, .26f * 4 * u * (1 - u), 0);
        if (_steps > 0) return; w.Cue("step", h.Feet, .8f); if (_out) { Aboard = _out = false; h.Deck = null; h.Feet = Landing(East); if (!_dog && w.Dog is { Goes: null, Lent: null, Mood: Hounds.Dogs.Heel or Hounds.Dogs.Sit } && Far(w.Dog.Feet, h.Feet) > 30) w.Dog.Place(Shore(East).On(Landings.Middle, 0, -9), Hounds.Dogs.Heel); }
    }
    private void Board(ProjectGame w) { (Aboard, _out, _at, _from, _steps) = (true, false, new(0, 0, East ? .3f : -.1f), w.Hunter.Feet, Steps); w.Hunter.Deck = Walk; w.Cue("wood", To(default), .5f); if (w.Fact("ferry.met") == "") { w.Facts["ferry.met"] = "1"; w.Speak("“Stand where you like,” says the ferryman. “Not on that seat. It is wet.”", 320); } }
    private void Off(ProjectGame w) { (_out, _from, _steps) = (true, w.Hunter.Feet, Steps); w.Cue("wood", To(default), .5f); }
    private void Leave(ProjectGame w) { if (Aboard) w.Hunter.Deck = null; if (_dog) w.Dog.Rides = null; Reset(); }
    public void Reset() { _world = null; _dog = false; _hops = 0; Aboard = _out = _deep = _heavy = false; (_steps, _to, _goes, _feet, _stops, _weight, _v) = (0, 0, 0, 0, 0, 0, 0); }
    /// <summary>Where somebody begins again who stopped playing in the boat.</summary>
    public Vector3 Back => Landing(_to < 0 || _to == 0 && East);

    // ---------------------------------------------------------------- what the hands can do

    private static bool Soaked(ProjectGame w) => w.Hunter.Wet > .1f || Air.Over(w, w.Hunter.Feet).Rain > .12f && Umbrellas.Shelter(w) < .9f;
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n._world == null || n._steps > 0) yield break; var eyes = w.Hunter.Feet; var man = n.To(new(n._x, 1.45f, n._z)); int j = n.East ? -1 : 1;
        yield return new("ferry.marks", Landings.Marks, "Look at the scratches", g => { g.Facts["ferry.marks"] = "1"; g.Tell(g.Fact("ferry") is "paid" ? "Two for each crossing, one for there and one for back. The newest are equal." : "Two for each crossing, one for there and one for back. Some of the second ones are a hand longer. The first one of all is only a dot.", 420); }) { Reach = 2.6f };
        if (Gone(w)) { if (!n.Aboard) yield return new("ferry.pole", Landings.West.On(.62f, 1.3f, 7.4f), "Look at the pole", g => g.Tell("It stands in the ground beside the boat. The wood is dry where his hands were. Nobody has come for it.", 320)) { Reach = 3.6f }; yield break; }
        if (!n.Aboard)
        {
            bool here = n.Waits && Far(eyes, Landing(n.East)) < 9; if (here && !n._walks) { yield return new("ferry.in", n.To(new(j * .45f, .45f, 0)), "Step into the boat", g => Of(g).Board(g)) { Reach = 3.0f }; if (w.Fact("ferry.fare") == "") yield return new("ferry.pay", man, "Hold out three mon", Pays) { Reach = 3.6f }; }
            foreach (bool east in (bool[])[false, true]) if (n.Waits && east != n.East) { var k = Landings.Knock; yield return new("ferry.call", Shore(east).On(k.X, k.Y, k.Z), "Knock for the boat", g => { var f = Of(g); f._goes = f.East ? -1 : 1; g.Cue("knock", Shore(east).On(k.X, k.Y, k.Z), 1); }) { Reach = 2.4f }; } yield break;
        }
        if (n._to == 0)
        {
            if (n._goes != 0) yield break; yield return new("ferry.out", Landing(n.East) + new Vector3(0, .25f, 0), "Step onto the landing", g => Of(g).Off(g)) { Reach = 3.4f };
            if (n._feet == 0 && w.Fact("ferry") != "told") yield return new("ferry.go", man, n.East ? "Ask him to take you back" : "Ask him to take you over", g => { var f = Of(g); f._goes = f.East ? -1 : 1; }) { Reach = 5.5f }; yield break;
        }
        if (n._weight < .98f) yield break;
        yield return new("ferry.lay", n.To(Punt.Seat), "Lay three mon on the wet seat", g => { var f = Of(g); int mon = Tale.Town.Mon(g); if (mon < 3) { g.Tell("You have nothing to lay there.", 200); return; } Tale.Town.Pay(g, -3); g.Facts["ferry"] = "paid"; f.Lightens(g); g.Speak("The boat comes up under you. “Three,” says the ferryman, and does not turn his head. “That is what it costs.”", 420); }) { Reach = 2.6f };
        yield return new("ferry.tell", man, "Tell him that somebody sits there", g => { g.Facts["ferry"] = "told"; var f = Of(g); f._stops = 260; f.Lightens(g); g.Speak("The pole stops. For the first time he looks at the seat. The boat comes up as if it had waited for that.", 420); }) { Reach = 5.5f };
    }
    private static void Pays(ProjectGame w)
    {
        if (Soaked(w)) { w.Speak("“Not from the wet,” says the ferryman. He does not look at your hand. He looks at your sleeves.", 340); return; }
        if (Tale.Town.Mon(w) < 3) { w.Speak("“Then with nothing,” says the ferryman. “The boat does not know.”", 280); return; } Tale.Town.Pay(w, -3); w.Facts["ferry.fare"] = "1"; w.Speak("He turns the coins over, one after the other. “Dry,” says the ferryman, as if that did not happen often.", 340);
    }

    /// <summary>ferry:here waits at the landing, ferry:far at the other one, ferry:mid is on the way there, ferry:deep on the way back with somebody in it, ferry:gone comes after him.</summary>
    private void Staged(ProjectGame w)
    {
        string how = w.Fact("ferry.stage"); w.Facts.Remove("ferry.stage"); if (how is not ("mid" or "deep")) return; bool deep = how == "deep"; int to = deep ? -1 : 1; _s = deep ? 66 : 34; _to = to; _time = deep ? 400 : 0; _beat = 0; _v = .8f * to; (_z, _x) = (_zWas, _xWas) = Place(to); _faces = _facesWas = to; _deep = _heavy = deep; _weight = deep ? 1 : 0;
        var (at, heads) = Where(_s); _world!.SetPose(_body, at - new Vector3(0, deep ? .17f : .12f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, heads)); Aboard = true; w.Hunter.Deck = Walk; _at = new(-.1f, 0, deep ? 1.62f : -.3f); w.Hunter.Feet = w.Hunter.FeetBefore = Stands; w.Hunter.Face(To(new(deep ? .3f : 0, .3f, 8 * to))); (_was, _turned) = (_world[_body].Position, _world[_body].Orientation); w.Facts["ferry.met"] = "1"; if (w.Dog.Mood is Hounds.Dogs.Heel or Hounds.Dogs.Sit) { (_dog, _leapt) = (true, w.Dog.Feet); w.Dog.Rides = (To(Curled), To(Punt.Seat)); }
    }

    // ---------------------------------------------------------------- the picture

    private static readonly House Made = new("ferry-punt", (m, fine, _) => Punt.Build(m, fine), 4) { Plain = 40 }, Crook = new("ferry-crook", (m, _, _) => Punt.Crook(m), 4) { Plain = 60 };
    private static bool _made; private const float Reach = 330, Late = 70;
    private static void Come() { if (_made || OperatingSystem.IsBrowser()) return; _made = true; Backstage.Run(() => { foreach (var piece in People.Ahead(("ferryman", Likeness.Kind.Out, false))) piece(); }); }
    private (Vector3 At, Quaternion Turn) Shown(float blend) { var b = _world![_body]; return (Vector3.Lerp(_was, b.Position, blend), Quaternion.Slerp(_turned, b.Orientation, blend)); }

    public void Draw(Canvas canvas, ProjectGame w)
    {
        float away = Vector3.Distance(canvas.Eye, Middle); if (away > Reach) return; if (away < 230) Come(); bool ready = !Landings.InWest.Beside() & !Landings.InEast.Beside() & !Made.Beside() & !Crook.Beside(); if (!ready && away > Late) return;
        foreach (bool east in (bool[])[false, true]) { var end = Shore(east); if (!canvas.Sees(end.On(3, 1, -2), 11, 260)) continue; (east ? Landings.InEast : Landings.InWest).Draw(canvas, end.Place); if (!Gone(w) || east) Lit(canvas, w, Matrix4x4.CreateTranslation(Landings.Lamp) * end.Place, .32f, 8.5f, east ? 3 : 0, true); }
        if (_world == null) return; var (at, turn) = Shown(canvas.Blend); var boat = Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); if (!canvas.Sees(at, 5, 220)) return; Made.Draw(canvas, boat, moves: true);
        if (Gone(w)) { Works.Staff(canvas, Matrix4x4.CreateRotationX(-MathF.PI / 2 + .05f) * Matrix4x4.CreateTranslation(Landings.West.On(.62f, -1.25f, 7.4f))); return; }
        // The lamp goes ahead of him.
        float faces = float.Lerp(_facesWas, _faces, canvas.Blend), t = canvas.Time; int first = (_to != 0 ? _to : _goes != 0 ? _goes : East ? -1 : 1); var front = Matrix4x4.CreateRotationY(first < 0 ? MathF.PI : 0) * boat; Crook.Draw(canvas, front, moves: true);
        Lit(canvas, w, Matrix4x4.CreateRotationX(.05f * MathF.Sin(t * 1.3f)) * Matrix4x4.CreateTranslation(Punt.Lamp) * front, .30f, 9, 7, false);
        float z = float.Lerp(_zWas, _z, canvas.Blend), x = float.Lerp(_xWas, _x, canvas.Blend); var feet = Vector3.Transform(new Vector3(x, Punt.Deck(z) + .010f, z), boat); var ahead = Vector3.TransformNormal(new Vector3(MathF.Cos(faces * MathF.PI / 2), 0, MathF.Sin(faces * MathF.PI / 2)), boat); ahead = Unit(Flat(ahead)); bool told = w.Fact("ferry") == "told";
        if (_walks) { var staff = feet + Scale(ahead, .30f); People.Draw(canvas, new("ferryman", feet, ahead, Holds: true, Speed: .75f, Takes: staff + new Vector3(0, 1.05f, 0), Took: 1)); Works.Staff(canvas, Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(staff + new Vector3(0, .02f, 0))); }
        else People.Draw(canvas, new("ferryman", feet, ahead, told ? Vector3.Transform(Punt.Seat, boat) : null, Does: Work.Poles, Beat: _beat, Speed: 0));
    }
    private static void Lit(Canvas canvas, ProjectGame w, Matrix4x4 at, float strong, float reach, float seed, bool shadow)
    {
        if (w.Hour is >= 6 and <= 17.2f) { Shed.Paper.Draw(canvas, at, RenderPass.Color, light: .03f); return; } var p = at.Translation; float t = canvas.Time + seed, flicker = 1 + .05f * MathF.Sin(t * 6.9f) + .04f * MathF.Sin(t * 16.3f), far = Vector3.Distance(canvas.Eye, p); if (far > 260) return;
        Shed.Paper.Draw(canvas, at, RenderPass.Color, light: Homestead.Glow(canvas) * flicker); canvas.Lights.Add(LocalLight.Point(p - new Vector3(0, .05f, 0), new Vector3(1, .56f, .24f) * strong * .75f * flicker, reach, shadow && far < 20) with { Scatter = .3f, Falloff = 1.0f, Specular = .10f });
    }
    /// <summary>The water in it, and none of the lake.</summary>
    public void Pour(Canvas canvas, WaterGeometry water) { if (_world == null) return; var (at, turn) = Shown(canvas.Blend); water.AppendHull(canvas.Scene, _hull!, at, turn, canvas.Blend); }
    /// <summary>Where the water is pushed aside in this step: at the end that goes first, and where the pole goes in.</summary>
    public void Wakes(WaterRipples ripples)
    {
        if (_world == null) return; var p = _world[_body].Position; ripples.Focus = new(p.X, p.Z); if (_to == 0) return; float speed = MathF.Abs(_v), turn = _beat - MathF.Floor(_beat); var bow = To(new(0, 0, 3.3f * _to)); if (_time % 6 == 0 && speed > .15f) ripples.Splash(new(bow.X, bow.Z), .55f, .020f * speed);
        if (turn < 1 / 240f) { var foot = To(new(_x - .55f * _to, 0, _z + .2f * _to)); ripples.Splash(new(foot.X, foot.Z), .4f, .06f); }
    }
}
