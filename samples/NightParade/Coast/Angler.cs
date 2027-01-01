using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// A line on a spool lies in one's own boat. Where the boat stands still over deep water one can let it down, wait, and pull when it knocks. Mostly it is a fish, and Isa cooks it. Four times it is something else, and the fourth is another line, tied to this one.
/// Facts: "line.fish" is how many lie in the boat, "line.odd" how many of the other things have come up, "line.isa" that Isa has cooked one.
/// </summary>
internal sealed class Angler
{
    private static readonly ConditionalWeakTable<ProjectGame, Angler> Games = [];
    public static Angler Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0;

    // ---------------------------------------------------------------- waiting

    /// <summary>Whether the line is out, and on which side of the boat.</summary>
    public bool Held { get; private set; } public int Side { get; private set; } = 1;
    private const int Bites = 80, Shows = 230; private const float Stands = -2.05f; private static readonly Vector3 Reel = new(-.26f, .30f, -1.55f);
    private float _in, _inWas, _tug, _tugWas, _reach, _reachWas, _ran; private int _wait, _bite, _shown, _still, _kind; private uint _dice; private bool _held, _on;
    private Vector3 Goes => new(Side * 2.45f, .12f, Stands + .75f);
    private float Dice(int k) => SeededNoise.At((int)_dice, k, 0, 4730);

    private void Drops(ProjectGame w, Mine boat, int side) { Side = side; Held = true; _on = false; (_in, _inWas, _tug, _ran, _bite, _shown, _still) = (0, 0, 0, 0, 0, 0, 0); _dice = (uint)(w.Tick % 1000003); _wait = 420 + (int)(700 * Dice(1)); w.Cue("wade", boat.To(Goes), .12f); w.Once("[look] Pull when it knocks", 300); }
    private void Ends() { Held = _on = false; _shown = _bite = 0; }

    /// <summary>One step of the boat with the line in the hands. It takes the hands away from the oar.</summary>
    internal PlayerCommand Fishes(ProjectGame w, Mine boat, PlayerCommand input)
    {
        (_inWas, _tugWas, _reachWas) = (_in, _tug, _reach); if (!Held) { _tug *= .9f; _reach = MathF.Max(0, _reach - .05f); return input; }
        if (!boat.Aboard || w.Hunter.Act != Act.Ready) { Ends(); return input; }
        bool holds = (input.Held & PlayerButtons.Interact) != 0, pulls = holds && !_held && _still > 20; _held = holds; _still++; _reach = MathF.Min(1, _reach + .05f); var at = boat.To(Goes) with { Y = Tides.Level(w) };
        // Whoever takes the oar again has wound it up.
        if (Math.Abs(input.MoveX) + Math.Abs(input.MoveY) > .5) { _ran += .06f; if (_ran > 1) { Ends(); return input; } } else _ran = MathF.Max(0, _ran - .1f);
        float want = 0;
        if (_shown > 0) { _shown++; want = _in < 1 ? .5f : 0; if (_kind == 7) Tied(w, boat, at, ref want); else if (_shown > Shows) Again(w); }
        else if (_on)
        {
            // It comes up by itself, and gets heavy twice on the way. Whoever holds on is faster.
            float was = _in; _in = MathF.Min(1, _in + (holds ? 1f / 190 : 1f / 330)); want = .45f + .4f * MathF.Max(0, Sin(_in * 14)) * (.6f + .4f * Sin(_still * .7f)); if ((int)(was * 9) != (int)(_in * 9)) w.Cue("rope", boat.To(new(Side * .3f, 1.3f, Stands)), .14f); if (was < .82f && _in >= .82f) w.Cue("wade", at, .3f); if (_in >= 1) Comes(w, boat);
        }
        else if (_bite > 0)
        {
            // Three knocks, and then it is gone.
            int t = _bite++ % 26; want = t < 9 ? .5f + .5f * MathF.Min(1, _bite / 40f) : 0; if (t == 1) { w.Cue("knock", boat.To(new(Side * .72f, .62f, Stands)), .10f + .05f * (_bite / 26)); w.Cue("wade", at, .08f); }
            if (pulls) { _on = true; _bite = 0; _in = .001f; _kind = Kind(w); w.Cue("rope", at, .3f); } else if (_bite > Bites) { _bite = 0; _dice++; _wait = 300 + (int)(500 * Dice(2)); }
        }
        else if (--_wait <= 0) _bite = 1;
        _tug += (want - _tug) * (want > _tug ? .30f : .12f); if (_tug > .02f) boat.Tugs(new(0, -.10f * _tug, 0), boat.To(new(Side * .72f, .62f, Stands)));
        return input with { MoveX = 0, MoveY = 0 };
    }
    private void Again(ProjectGame w) { _shown = 0; _on = false; _in = _inWas = 0; _dice += 7; _wait = 360 + (int)(620 * Dice(1)); }
    /// <summary>0 to 2 are fish, 4 to 7 what is not one. The first two are always fish.</summary>
    private int Kind(ProjectGame w)
    {
        int all = Number(w, "line.all"), odd = Number(w, "line.odd"); if (odd < 4 && all >= 2 + odd * 4 && Dice(3) < .55f) return 4 + odd; return Tides.Ebb(w.Hour) > .5f && Dice(4) < .6f ? 2 : w.Hour is > 18.5f or < 5.5f && Dice(4) < .7f ? 1 : 0;
    }
    private static readonly string[] Says = ["A horse mackerel.", "A rockfish, all eyes.", "A flounder. It looks up with both of them.", "", "A child's sandal. The knot is new.", "A ladle without a bottom. The handle is worn thin.", "A mirror. The dog looks into it, and then behind you.", "Another line is tied to yours. It goes on down."];
    private void Comes(ProjectGame w, Mine boat)
    {
        _shown = 1; int fish = Number(w, "line.fish"); w.Facts["line.all"] = (Number(w, "line.all") + 1).ToString(); w.Cue("drip", boat.To(new(Side * .8f, .9f, Stands)), .4f); bool first = Number(w, "line.all") == 1;
        if (_kind < 4) { w.Facts["line.fish"] = Math.Min(9, fish + 1).ToString(); w.Tell(first ? Says[_kind] + " The dog gets the head." : Says[_kind], 200); } else { w.Facts["line.odd"] = (_kind - 3).ToString(); w.Speak(Says[_kind], 360); }
    }
    /// <summary>The other line: it hangs still, somebody takes hold of it, knocks twice, and lets go.</summary>
    private void Tied(ProjectGame w, Mine boat, Vector3 at, ref float want)
    {
        var rail = boat.To(new(Side * .72f, .62f, Stands)); want = .3f; if (_shown is > 260 and < 268 or > 292 and < 300) want = 1; if (_shown is 261 or 293) { w.Cue("knock", rail, .3f); w.Cue("rope", at, .5f); }
        if (_shown > 360) want = 0; if (_shown == 361) w.Cue("wade", at, .2f); if (_shown > 470) { Ends(); w.Tell("Your own end comes up, cut clean.", 260); }
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Number(w, "line.fish") > 0 && w.Running == null && Neighbours.Of(w)["isa"] is { Settled: true } isa && Exact.Far(isa.Feet, w.Hunter.Feet) < 5) yield return new("line.isa", isa.Feet + new Vector3(0, .8f, 0), "Give Isa the fish", g =>
        {
            int n = Number(g, "line.fish"); g.Facts.Remove("line.fish"); g.Hunter.Health = 100; if (g.Fact("line.isa") == "") { g.Facts["line.isa"] = "1"; g.Friends++; } g.Speak(n == 1 ? "“Too small,” says Isa, and puts on the rice." : n < 4 ? "“Too many bones,” says Isa, and puts on the rice." : "“And who is to clean them?” says Isa, and has the knife already.", 420);
        }) { Reach = 3 };
        var boat = Mine.Of(w); if (!boat.Here || !boat.Aboard || boat.Rig.Up || Caught.Of(w).Held) yield break; var n = Of(w);
        if (n.Held || Abs(boat.Speed) > .7f) yield break; var over = boat.To(new(0, 0, Stands)); if (Ground.Height(over.X, over.Z) > Tides.Level(w) - 2.6f || Exact.Far(over, Caught.Middle) < 30) yield break;
        yield return new("line.out", boat.To(Reel), "Let the line down", g => { var h = g.Hunter; var right = boat.To(Vector3.UnitX) - boat.To(default); Of(g).Drops(g, boat, Vector3.Dot(h.Ahead, right) >= 0 ? 1 : -1); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Hemp = new("ash", default) { Plain = new(new(.50f, .46f, .36f, 1), 0, .7f) }, Skin = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.62f, .64f, .62f, 1), .35f, .30f) }, Eye = new("ash", default) { Plain = new(new(.012f, .012f, .014f, 1), 0, .08f) }, Gold = new("ash", default) { Plain = new(new(.62f, .44f, .12f, 1), .5f, .3f) }, Bronze = new("ash", default) { Plain = new(new(.62f, .56f, .42f, 1), 1, .10f) }, Green = new("ash", default) { Plain = new(new(.10f, .19f, .14f, 1), .3f, .75f) };
    private static readonly House Thread = new("line-thread", (m, _, _) => m.Tube(Hemp, [default, new(0, 0, .5f), new(0, 0, 1)], _ => .0017f, null, 5), 1);
    /// <summary>The spool: a turned handle, and the line on it. Its axis is X, the handle to the left.</summary>
    private static readonly House Spool = new("line-spool", (m, _, _) =>
    {
        m.Log(Looks.Bamboo, new(-.115f, 0, 0), new(.075f, 0, 0), .0125f, .0120f, default, new(.8f, .7f, .55f), .01f, 12); foreach (float x in (float[])[-.012f, .066f]) m.Log(Looks.Bamboo, new(x - .004f, 0, 0), new(x + .004f, 0, 0), .036f, .036f, default, new(.55f, .45f, .33f), 0, 18);
        var wound = new Vector3[230]; for (int i = 0; i < wound.Length; i++) { float t = i / 229f, a = i * .60f; wound[i] = new(.027f + .031f * Sin(t * 23), (.026f + .003f * Sin(t * 9)) * Cos(a), (.026f + .003f * Sin(t * 9)) * Sin(a)); } m.Tube(Hemp, wound, _ => .0036f, null, 5);
    }, .2f);
    /// <summary>A fish with its head along Z: how long, how high, how thick, and its colours above and below.</summary>
    private static House Fish(string id, float length, float high, float thick, float full, float eye, Vector3 above, Vector3 below, bool spots) => new("line-" + id, (m, _, _) =>
    {
        float R(float t) => Pow(Sin(PI * Pow(Math.Clamp(t, .002f, .998f), full)), .75f) * (1 - .10f * t) + .10f * t; Vector3 At(float a, float t) => new(thick * R(t) * Cos(a), high * R(t) * Sin(a) * (Sin(a) > 0 ? 1 : .9f), length * (.46f - .84f * t));
        m.Sheet(Skin, (u, v) => At(u * Tau, v), 26, 34, Vector3.UnitY, (u, v) => new(u, v), (u, v) => { float up = Easing.Smooth((Sin(u * Tau) + .15f) / .7f), mark = spots ? .75f + .35f * Maker.Wave(u * 9 + v * 3, v * 13, 4740) : 1 - .35f * Easing.Smooth((v - .80f) / .1f); return new(Vector3.Lerp(below, above * mark, up), 1); }, (u, v, n) => { var o = new Vector3(Cos(u * Tau) / thick, Sin(u * Tau) / high, 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        // The gill, the eye in its ring, the fins with their rays.
        foreach (int s in (int[])[-1, 1])
        {
            var on = At(.35f, .13f) with { X = s * thick * R(.13f) * .93f }; m.Sheet(Gold, (u, v) => on + new Vector3(s * (.0010f + .0014f * (1 - v * v)), eye * v * Cos(u * Tau), eye * v * Sin(u * Tau)), 14, 3, Vector3.UnitX * s, (u, v) => new(u, v)); m.Sheet(Eye, (u, v) => on + new Vector3(s * (.0018f + .0024f * (1 - v * v)), .62f * eye * v * Cos(u * Tau), .62f * eye * v * Sin(u * Tau)), 12, 3, Vector3.UnitX * s, (u, v) => new(u, v));
            m.Tube(Eye, [.. Enumerable.Range(0, 11).Select(i => { float a = -1.25f + i * .24f, t = .235f + .045f * Cos(a * 1.15f); return At(a, t) with { X = s * thick * R(t) * Cos(a) * 1.02f }; })], _ => .0007f, new(.5f, .5f, .5f), 4); m.Tube(Eye, [.. Enumerable.Range(0, 5).Select(i => { float t = .012f + i * .016f, a = -.55f - .10f * i; return At(a, t) with { X = s * thick * R(t) * Cos(a) * 1.03f }; })], _ => .0008f, null, 4);
            m.Sheet(Skin, (u, v) => new(s * (thick * .95f + .007f * u), -high * .22f - .010f * u + (v - .5f) * .016f * (.35f + u), length * .165f - .034f * u * length / .24f), 5, 4, Vector3.UnitX * s, (u, v) => new(u, v), (_, v) => new(above * (.8f + .3f * Sin(v * 40)), 1));
            m.Sheet(Skin, (u, v) => new(.001f * s, s * (.004f + high * 1.15f * u) * v, length * (-.37f - .15f * u + .04f * (1 - v) * u)), 5, 8, Vector3.UnitX, (u, v) => new(u, v), (_, v) => new(above * (.75f + .35f * Sin(v * 50)), 1));
        }
        foreach (var (up, from, to, tall) in ((int, float, float, float)[])[(1, .28f, .86f, .42f), (-1, .55f, .86f, .32f)]) m.Sheet(Skin, (u, v) => { float t = float.Lerp(from, to, u); var root = At(up * PI / 2, t); return new(0, root.Y + up * high * tall * v * (.45f + .55f * Abs(Cos(u * 3.4f))) * (1 - .15f * Abs(Sin(u * 38))), root.Z - .02f * v); }, 34, 2, Vector3.UnitX, (u, v) => new(u, v), (u, _) => new(above * (.7f + .4f * Sin(u * 76)), 1));
    }, .2f);
    internal static readonly House[] Swims = [Fish("mackerel", .25f, .032f, .019f, .72f, .0075f, new(.20f, .33f, .36f), new(1.1f, 1.1f, 1.06f), false), Fish("rockfish", .22f, .044f, .028f, .66f, .0125f, new(.42f, .15f, .09f), new(.80f, .62f, .50f), true), Fish("flounder", .29f, .078f, .011f, .80f, .0070f, new(.30f, .22f, .13f), new(.36f, .28f, .17f), true)];
    private static readonly House Sandal = new("line-sandal", (m, _, _) =>
    {
        // Straw across, wound round four strings, and two cords for the foot.
        for (int i = 0; i < 24; i++) { float t = i / 23f, z = -.075f + .150f * t, wide = .036f * Pow(MathF.Max(.12f, 1 - Pow(Abs(2 * t - 1), 3.2f)), .55f) * (.92f + .12f * t); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 7).Select(k => { float x = k / 3f - 1; return new Vector3(x * wide, .0035f * Sin(k * PI + i * PI), z + .001f * Sin(k * 5 + i)); })], _ => .0042f, new Vector3(1.0f, .9f, .66f) * (.7f + .4f * Maker.Dice(i, 4741)), 6); }
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [new(0, .004f, .055f), new(s * .012f, .026f, .040f), new(s * .028f, .030f, .0f), new(s * .034f, .004f, -.030f)], _ => .0036f, new(.95f, .22f, .13f), 6);
        m.Tube(Looks.Rope, [.. Enumerable.Range(0, 26).Select(i => { float a = i * .5f; return new Vector3(.010f * Sin(a) + .002f * i / 25f, .028f + .006f * Sin(2 * a), .038f + .007f * Cos(a)); })], _ => .0024f, new(.95f, .22f, .13f), 5); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [new(0, .028f, .038f), new(s * .014f, .034f, .050f), new(s * .022f, .022f, .064f)], _ => .0022f, new(.95f, .22f, .13f), 5);
    }, .1f);
    private static readonly House Ladle = new("line-ladle", (m, _, _) =>
    {
        m.Sheet(new Look("hinoki", new Wear(.6f, .6f, .15f, .8f) { Both = true, Tint = new(.40f, .36f, .28f, .6f) }), (u, v) => { float r = v < .5f ? .046f : .041f, y = v < .5f ? v * 2 : 2 - v * 2; return new(r * Cos(u * Tau), -.035f + .070f * y, r * Sin(u * Tau)); }, 30, 8, Vector3.UnitY, (u, v) => new(u * .3f, v * .14f), null, (u, v, n) => { var o = new Vector3(Cos(u * Tau), 0, Sin(u * Tau)) * (v < .5f ? 1 : -1); return Vector3.Dot(n, o) < 0 ? -n : n; });
        m.Log(Looks.Bamboo, new(0, .012f, -.036f), new(.006f, .018f, .30f), .0075f, .0050f, default, new(.42f, .38f, .30f), .03f, 9); foreach (float y in (float[])[-.022f, .020f]) m.Lash(Looks.Rope, new(0, y, 0), Vector3.UnitY, .0470f, .0022f, 2);
    }, .25f);
    private static readonly House Mirror = new("line-mirror", (m, _, _) =>
    {
        m.Sheet(Bronze, (u, v) => new(.056f * v * Cos(u * Tau), .056f * v * Sin(u * Tau), .0045f + .0012f * (1 - v * v)), 40, 6, Vector3.UnitZ, (u, v) => new(u, v)); m.Sheet(Green, (u, v) => { float r = .056f + .005f * Sin(v * PI); return new(r * Cos(u * Tau), r * Sin(u * Tau), .006f - .012f * v); }, 40, 6, Vector3.UnitZ, (u, v) => new(u, v), null, (u, _, n) => { var o = new Vector3(Cos(u * Tau), Sin(u * Tau), 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        m.Sheet(Green, (u, v) => new(-.056f * v * Cos(u * Tau), .056f * v * Sin(u * Tau), -.004f - .003f * Maker.Wave(v * 9, u * 6, 4742) * Sin(v * PI)), 40, 12, -Vector3.UnitZ, (u, v) => new(u, v)); m.Tube(Green, [new(-.012f, .0f, -.005f), new(-.007f, 0, -.014f), new(.007f, 0, -.014f), new(.012f, 0, -.005f)], _ => .0035f, null, 7);
    }, .08f);
    private static readonly House Knot = new("line-knot", (m, _, _) => { m.Tube(Hemp, [.. Enumerable.Range(0, 60).Select(i => { float a = i * .85f, t = i / 59f, r = .0030f + .0012f * Sin(PI * t); return new Vector3(r * Sin(a), .011f - .022f * t, r * Cos(a)); })], _ => .0014f, null, 5); foreach (int s in (int[])[-1, 1]) m.Tube(Hemp, [new(0, .009f * s, 0), new(.007f, .013f * s, .003f), new(.013f, .010f * s, .005f)], _ => .0012f, null, 5); }, .05f);
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Thread, Spool, .. Swims, Sandal, Ladle, Mirror, Knot]) yield return () => { while (house.Ahead()) { } }; }

    /// <summary>In the numbers of the boat: where the right hand has the line, and the spool in the left one with the way of its axis.</summary>
    private (Vector3 Line, Vector3 Spool, Vector3 Axis) Holds(Canvas canvas, in Matrix4x4 boat)
    {
        Matrix4x4.Invert(boat, out var back); Vector3 eye = Vector3.Transform(canvas.Eye, back), looks = Vector3.Normalize(Vector3.TransformNormal(canvas.Front, back)), to = Vector3.Normalize((Goes - eye) with { Y = 0 }); float facing = Easing.Smooth((Vector3.Dot(Vector3.Normalize(looks with { Y = 0 }), to) - .25f) / .5f), tug = float.Lerp(_tugWas, _tug, canvas.Blend), come = float.Lerp(_inWas, _in, canvas.Blend);
        var up = Vector3.Normalize(Vector3.UnitY - looks * looks.Y); var right = Vector3.Normalize(Vector3.Cross(looks, up)); float draws = _on && _in < 1 ? .5f - .5f * Cos(come * 7 * Tau) : 0; var line = eye + looks * (.43f - .10f * draws) - up * (.20f + .03f * tug - .05f * draws) + right * .07f; line = Vector3.Lerp(line, eye + looks * .47f + up * .105f + right * .055f, Lifted(canvas.Blend)); var spool = eye + looks * .37f - up * .25f - right * .13f;
        var rest = new Vector3(Side * .30f, 1.30f, Stands); return (Vector3.Lerp(rest, line, facing), Vector3.Lerp(rest - new Vector3(0, .05f, .16f), spool, facing), Vector3.Normalize(right + .25f * up));
    }
    /// <summary>How far the hand has gone up with what came out of the water.</summary>
    private float Lifted(float blend) => _shown == 0 ? 0 : Easing.Smooth((_shown + blend - 12) / 55) * (_kind == 7 ? 1 : 1 - Easing.Smooth((_shown + blend - Shows + 50) / 45));
    internal (Vector3 Line, Vector3 Way, Vector3 Spool, Vector3 Axis)? Grips(Canvas canvas, in Matrix4x4 boat) { if (!Held || _reach < .2f) return null; var (line, spool, axis) = Holds(canvas, boat); return (line, Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Goes - line), new(Side * .15f, -1, .1f), Lifted(canvas.Blend))), spool, axis); }

    private static void Strand(Canvas canvas, Vector3 from, Vector3 to, float sag, ref int copy)
    {
        const int Parts = 8; var was = from; for (int i = 1; i <= Parts; i++) { float t = i / (float)Parts; var p = Vector3.Lerp(from, to, t) - new Vector3(0, 4 * sag * t * (1 - t), 0); var way = p - was; float far = way.Length(); if (far < 1e-4f) continue; float thick = Math.Clamp(Vector3.Distance(canvas.Eye, (p + was) / 2) / .8f, 1, 3); way /= far; Thread.Draw(canvas, Matrix4x4.CreateScale(thick, thick, far) * Matrix4x4.CreateWorld(was, -way, Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY), RenderPass.Color, moves: true, copy: copy++); was = p; }
    }
    /// <summary>What lies in the boat, and what hangs between the hands and the sea.</summary>
    internal void Draw(Canvas canvas, ProjectGame w, in Matrix4x4 boat)
    {
        if (Vector3.Distance(canvas.Eye, boat.Translation) > 30) return; int copy = 0, odd = Number(w, "line.odd"), fish = Number(w, "line.fish"); bool shows = Held && _shown > 0; if (shows) { if (_kind < 4) fish--; else odd--; }
        for (int i = 0; i < fish; i++) Swims[(i * 5 + 1) % 4 % 3].Draw(canvas, Matrix4x4.CreateRotationZ(PI / 2 + .1f * Sin(i * 3)) * Matrix4x4.CreateRotationY(1.3f + .3f * Sin(i * 5)) * Matrix4x4.CreateTranslation(.22f + .05f * Sin(i * 4), .262f + .018f * (i / 4), -.70f + .085f * (i % 4 * 2 + i / 4)) * boat, moves: true, copy: 20 + i);
        if (odd > 0) Sandal.Draw(canvas, Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(-.30f, .262f, -1.16f) * boat, moves: true, copy: 20); if (odd > 1) Ladle.Draw(canvas, Matrix4x4.CreateRotationX(.08f) * Matrix4x4.CreateRotationY(-.3f) * Matrix4x4.CreateTranslation(-.12f, .292f, -1.02f) * boat, moves: true, copy: 20); if (odd > 2) Mirror.Draw(canvas, Matrix4x4.CreateRotationX(-PI / 2) * Matrix4x4.CreateTranslation(-.32f, .262f, -.92f) * boat, moves: true, copy: 20);
        if (!Held) { Spool.Draw(canvas, Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(Reel) * boat, moves: true); return; }
        var (hand, spool, axis) = Holds(canvas, boat); float tug = float.Lerp(_tugWas, _tug, canvas.Blend), come = float.Lerp(_inWas, _in, canvas.Blend), t = canvas.Time, sea = Tides.Level(w); var a = Vector3.Normalize(Vector3.TransformNormal(axis, boat)); var up = Vector3.Normalize(Vector3.UnitY - a * a.Y); var wound = Matrix4x4.CreateRotationX(come * 44) * new Matrix4x4(a.X, a.Y, a.Z, 0, up.X, up.Y, up.Z, 0, Vector3.Cross(a, up).X, Vector3.Cross(a, up).Y, Vector3.Cross(a, up).Z, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(Vector3.Transform(spool, boat));
        Spool.Draw(canvas, wound, moves: true); var from = Vector3.Transform(hand, boat); var reel = Vector3.Transform(new Vector3(.03f, .026f, 0), wound); Strand(canvas, reel, from, .012f, ref copy);
        var goes = Vector3.Transform(Goes, boat) with { Y = sea }; goes += new Vector3(.03f * Sin(t * .7f), 0, .03f * Sin(t * .53f + 1)) + tug * .05f * new Vector3(Sin(t * 19), 0, Cos(t * 23));
        if (!shows) { Strand(canvas, from, goes, .10f * (1 - tug), ref copy); Strand(canvas, goes, goes - new Vector3(.1f, 1.6f, .05f), 0, ref copy); return; }
        // It comes out of the water, hangs before the eyes, turns and drips.
        float lifts = Easing.Smooth((_shown + canvas.Blend) / 62), lies = _kind == 7 ? 0 : Easing.Smooth((_shown + canvas.Blend - Shows + 45) / 45); var show = from - new Vector3(0, .12f, 0); var hangs = Vector3.Lerp(goes, show, lifts); hangs = Vector3.Lerp(hangs, Vector3.Transform(new Vector3(.2f, .45f, -.9f), boat), lies);
        Strand(canvas, from, hangs, .03f * (1 - tug), ref copy); float turn = .8f * Sin(t * .9f) + (_kind < 4 ? .5f * Sin(t * 17) * Max(0, Sin(t * 1.9f)) : 0), beat = _kind < 4 ? .16f * Sin(t * 21) * Max(0, Sin(t * 1.9f)) : 0; var look = Vector3.Normalize((canvas.Eye - hangs) with { Y = 0 }); float face = Atan2(look.X, look.Z);
        // Whatever it is hangs by its upper end, with its broad side to the eyes.
        void Hang(House house, float top, Matrix4x4 stands) => house.Draw(canvas, stands * Matrix4x4.CreateTranslation(0, -top, 0) * Matrix4x4.CreateRotationZ(beat) * Matrix4x4.CreateRotationY(face + turn) * Matrix4x4.CreateTranslation(hangs), moves: true);
        if (_kind < 4) Hang(Swims[_kind], .12f, Matrix4x4.CreateRotationX(-PI / 2) * Matrix4x4.CreateRotationY(PI / 2)); else if (_kind == 4) Hang(Sandal, .072f, Matrix4x4.CreateRotationX(-PI / 2 + .2f) * Matrix4x4.CreateRotationY(PI)); else if (_kind == 5) Hang(Ladle, .29f, Matrix4x4.CreateRotationX(-PI / 2 + .12f)); else if (_kind == 6) Hang(Mirror, .058f, Matrix4x4.Identity);
        else { Hang(Knot, 0, Matrix4x4.Identity); if (_shown < 362) Strand(canvas, hangs - new Vector3(0, .02f, 0), goes, .05f * (1 - tug), ref copy); if (_shown < 362) Strand(canvas, goes, goes - new Vector3(.05f, 1.6f, 0), 0, ref copy); }
    }

    /// <summary>line:out waits, line:0 to line:7 show what comes up: three fish, then the sandal at 4, the ladle, the mirror and the other line.</summary>
    internal static (Vector3, double) Stage(ProjectGame w, string[] words) { var stage = Mine.Stage(w, ["row", "out"]); w.Facts["boat.shown"] = "line:" + words[1]; return stage; }
    internal void Shown(ProjectGame w, Mine boat, string how) { Drops(w, boat, 1); _still = 60; _reach = _reachWas = 1; var to = boat.To(Goes with { Y = .9f }) - w.Hunter.Eyes; w.Hunter.Yaw = w.Hunter.YawBefore = Math.Atan2(-to.X, -to.Z); w.Hunter.Pitch = w.Hunter.PitchBefore = Math.Atan2(to.Y, Exact.Length(to with { Y = 0 })); if (int.TryParse(how, out int kind)) { _kind = kind; _on = true; _in = _inWas = .98f; if (kind > 3) w.Facts["line.odd"] = (kind - 4).ToString(); w.Facts["line.all"] = "3"; } }
}
