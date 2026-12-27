using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// What happened in the firefly marsh, and how it ends. A drum sends soldiers forward, and a gong calls them back. Before the battle both generals tied a stone to their gong and sank it, so that nobody could call the men back.
/// The generals are long dead, and so is everybody else, but nobody has ever told them that it is over. By night they stand in their ranks as lights. Whoever walks between them is nothing to them. Whoever runs, or draws a blade,
/// belongs to the other side. One can break a line. Or one finds what lies in the mud, hangs it up, and strikes it.
/// </summary>
internal sealed class Truce
{
    private static readonly ConditionalWeakTable<ProjectGame, Truce> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    public static Truce Of(ProjectGame w) => Games.GetValue(w, g => new(g));

    private readonly ProjectGame _w; public Host[] Hosts { get; private set; } = []; private long _tick = -1; private int _warned; private bool _on;
    /// <summary>How sure they are that you belong to the others, from 0 to 1.</summary>
    public float Alarm { get; private set; }
    /// <summary>When each gong was last struck, or lifted out of the mud.</summary>
    public readonly long[] Rung = [-99999, -99999];
    private Truce(ProjectGame w) { _w = w; Reset(); }

    public static string Name(int side) => side < 0 ? "north" : "south";
    private static int Index(int side) => side < 0 ? 0 : 1;
    public Host this[int side] => Hosts[Index(side)];
    public string Gong(int side) => _w.Fact("marsh.gong." + Name(side));
    public string End(int side) => _w.Fact("marsh." + Name(side));

    private void Reset()
    {
        foreach (var host in Hosts) foreach (var m in host.Men) _w.Foes.Remove(m); Hosts = [new(_w, -1, 41 + _w.Falls * 7), new(_w, 1, 43 + _w.Falls * 7)]; Alarm = 0; _warned = 0; Array.Fill(Rung, -99999);
        for (int s = -1; s <= 1; s += 2) if (End(s) is { Length: > 0 } how) this[s].Ended(how == "called");
    }
    /// <summary>By night it does not rain over the marsh.</summary>
    public static float Dry(ProjectGame w, Vector3 at) { float edge = Marsh.Edge(at.X, at.Z); return edge > 14 || !Air.Dark(w) ? 0 : Easing.Smooth(MathF.Min(1, (14 - edge) / 10)); }

    public static void Step(ProjectGame w) { if (Far(w.Hunter.Feet, Marsh.Middle) < 90) Of(w).Tick(); }
    private void Tick()
    {
        // A fall or a loaded game begins again with whatever has been done until then.
        if (_w.Tick < _tick || _w.Tick > _tick + 30 || Hosts.Any(o => o.Fights && !_w.Foes.Contains(o.Men[0]))) Reset(); _tick = _w.Tick; var h = _w.Hunter; bool dark = Air.Dark(_w); float edge = Marsh.Edge(h.Feet.X, h.Feet.Z);
        if (edge < 0 && h.Deck == null) h.Wade(Marsh.Depth(h.Feet));
        // Whoever treads on it hears it.
        for (int s = -1; s <= 1; s += 2) { bool on = Gong(s) == "" && Far(h.Feet, Marsh.Hole(s)) < .75f; if (on && !_on) { _w.Cue("marsh-dull", Ground.On(Marsh.Hole(s)), .8f); _w.Once("Something under your foot has rung.", 150); } if (Far(h.Feet, Marsh.Hole(s)) < 6) _on = on; }
        // They stand still, but somebody in so many always shifts his weight, and iron knocks against iron.
        if (dark && _w.Tick % 430 == 97 && edge < 25) { var quiet = this[_w.Tick % 860 < 430 ? -1 : 1]; if (quiet.Order == Orders.Stands) _w.Cue("geta", quiet.Post + new Vector3((float)(_w.Tick / 430 * 7 % 34) - 17, 1, 0), .4f); }
        var awake = Hosts.FirstOrDefault(o => o.Fights);
        if (awake == null && dark && edge < 3 && _w.Rival == null)
        {
            bool drawn = h.Act is Act.Draw or Act.Cut || h.Guarding || h.Bow.Drawn > 0; float gain = 0; Host? near = null; float best = 15;
            foreach (var host in Hosts) if (host.Order == Orders.Stands && MathF.Abs(h.Feet.Z - host.Post.Z) is var off && off < best) (near, best) = (host, off);
            if (near != null) { if (drawn) gain = .5f; else if (h.Noise > .75f && best < 10) gain = .011f; }
            Alarm = Math.Clamp(Alarm + (gain > 0 ? gain : -.005f), 0, 1); if (Alarm > .35f && _warned == 0 && near != null) { _warned = 1; _w.Cue("marsh-drum", near.Post, .5f); _w.Once("One beat of a drum. They look at you.", 160); } if (Alarm < .05f) _warned = 0;
            if (Alarm >= 1 && near != null) { Alarm = 0; near.Wake(); _w.Once("They take you for one of the others.", 150); }
        }
        foreach (var host in Hosts)
        {
            if (host.Fights && !dark) host.Stand(); host.Tick();
            if (host.Order == Orders.Broken && End(host.Side) == "") { _w.Facts["marsh." + Name(host.Side)] = "broken"; Closes(host.Side); _w.Tell("Nobody stands there any more. It has become dark on that side.", 260); }
        }
    }

    private void Closes(int side)
    {
        string a = End(-1), b = End(1); if (a == "" || b == "") return; _w.Facts["marsh.end"] = a == b ? a : "half";
    }
    private void Strike(int side)
    {
        Rung[Index(side)] = _w.Tick; _w.Cue("marsh-gong", Bell(side), 1); _w.Hunter.Shake = MathF.Max(_w.Hunter.Shake, .15f);
        if (!Air.Dark(_w)) { _w.Tell("It carries far over the water. By day nobody is here to hear it.", 240); return; }
        if (End(side) != "" || this[side].Order == Orders.Broken) return; this[side].Home(); _w.Facts["marsh." + Name(side)] = "called"; _w.Hush(); Closes(side);
        _w.Tell(End(-side) == "" ? "They turn round. The others still stand, and nobody has told them." : End(-side) == "called" ? "Now the others put down their spears as well. There is nobody left who has to stay." : "They turn round. Nobody goes home from the other side.", 330); if (_w.Fact("marsh.end") == "called") _w.Charms += 2;
    }
    /// <summary>The last of the women who come here. By day she is at the stone. When everybody has been called home, she stays for an evening.</summary>
    public static Vector3? Mourns(ProjectGame w) => w.Hour is > 7.5f and < 17.6f || w.Fact("marsh.end") == "called" && w.Hour is >= 17.6f and < 23 ? Ground.On(Marsh.Mound + new Vector3(.75f, 0, 1.15f)) : null;
    public static string Fuki(ProjectGame w) => w.Fact("marsh.end") switch
    {
        "called" when Air.Dark(w) => "“They fly all mixed up,” says Fuki. “I cannot tell which ones are ours.” She does not try for long.",
        "called" => "“I stayed last night,” says Fuki. “For the first time I did not have to count them.”",
        "broken" => "“It was dark here last night,” says Fuki. “Forty years I have asked for them to rest. I did not ask for that.”",
        "half" => "“One side is gone,” says Fuki. “Which one? No. Do not tell me.”",
        _ when w.Fact("marsh.north") != "" || w.Fact("marsh.south") != "" => "“Now one side stands there alone,” says Fuki. “Somebody has to tell them too.”",
        _ when w.Fact("marsh.gong.north") is "held" or "used" || w.Fact("marsh.gong.south") is "held" or "used" => "“So that is where it was,” says Fuki. “Hang it up. But wait for the night. By day there is nobody here who could hear it.”",
        _ when w.Fact("marsh.seen") != "" => "“Both generals did the same thing on the same morning,” says Fuki. “They cut the gong down and sank it. A man who cannot be called back fights better.”",
        _ when w.Fact("met.fuki") != "" => "“Walk slowly when it is dark,” says Fuki. “They look at your hand, not at your face.”",
        _ => "“Five here and three there,” says Fuki. “We used to come on two different days. Now I set up the lanterns for both sides.”"
    };
    /// <summary>The middle of the gong when it hangs.</summary>
    public static Vector3 Bell(int side) => Ground.On(Marsh.Frame(side), 1.12f);

    public static void Solids(Plan plan)
    {
        for (int k = -1; k <= 1; k += 2)
        {
            int s = k; var foot = Ground.On(Marsh.Frame(s)); foreach (int x in (int[])[-1, 1]) plan.Post(foot + new Vector3(x * .52f, 0, 0), .07f, 1.7f);
            plan.Handles.Add(new("marsh.lift." + Name(s), Ground.On(Marsh.Hole(s), .10f), "Reach into the mud", g => { g.Facts["marsh.gong." + Name(s)] = "held"; g.Cue("marsh-dull", Ground.On(Marsh.Hole(s)), 1); g.Cue("splash", Ground.On(Marsh.Hole(s)), .6f); g.Tell("A gong of bronze, with a stone tied to it.", 280); }) { Reach = 2.35f, Fights = true, When = g => g.Fact("marsh.gong." + Name(s)) == "" });
            plan.Handles.Add(new("marsh.hang." + Name(s), Bell(s), "Hang the gong up", g => { g.Facts["marsh.gong." + Name(g.Fact("marsh.gong." + Name(s)) == "held" ? s : -s)] = "used"; g.Facts["marsh.frame." + Name(s)] = "1"; g.Cue("marsh-dull", Bell(s), .7f); }) { Reach = 2.4f, Fights = true, When = g => g.Fact("marsh.frame." + Name(s)) == "" && (g.Fact("marsh.gong.north") == "held" || g.Fact("marsh.gong.south") == "held") });
            plan.Handles.Add(new("marsh.strike." + Name(s), Bell(s), "Strike the gong", g => Of(g).Strike(s)) { Reach = 2.4f, Fights = true, When = g => g.Fact("marsh.frame." + Name(s)) != "" && g.Tick - Of(g).Rung[Index(s)] > 90 });
            plan.Handles.Add(new("marsh.frame." + Name(s), Bell(s), "Look at the empty frame", g => { g.Facts["marsh.seen"] = "1"; g.Tell("The rope is not torn. It has been cut.", 240); }) { Reach = 2.2f, When = g => g.Fact("marsh.frame." + Name(s)) == "" && g.Fact("marsh.seen") == "" && g.Fact("marsh.gong.north") != "held" && g.Fact("marsh.gong.south") != "held" });
        }
        var stone = Ground.On(Marsh.Mound); plan.Post(stone, .42f, 1.5f); plan.Handles.Add(new("marsh.stone", stone + new Vector3(.3f, 1.0f, 0), "Read the stone", g => { g.Facts["marsh.read"] = "1"; g.Tell("“A drum means forward. A gong means home. We heard only the drum.”", 380); }) { Reach = 2.5f, When = g => !Air.Dark(g) || g.Hunter.Lamp.Lit });
    }
}
