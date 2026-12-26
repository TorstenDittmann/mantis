using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Along a rope through a storm in which nobody sees his own hand. The gusts have a rhythm that one learns: two short ones, which only slow a man who walks and
/// throw one who runs, and then the great one. Then both hands belong on the rope, or it is gone and has to be found again. Before each of them the wind holds
/// its breath, a pale wall comes over the snow, and the rope begins to sing. After the great one there is time to run.
/// Then somebody else holds the same rope, further along, where nobody can see. It pulls twice.
/// </summary>
/// <param name="way">Where the rope runs, from the tent to the end.</param>
internal sealed class StormRope(Vector3[] way) : Role
{
    public override bool Stands => true;
    private const float High = 1.30f;
    /// <summary>Metres along the rope, and beside it to the right.</summary>
    public float Along { get; private set; }
    public float Aside { get; private set; }
    public bool Holds { get; private set; } = true;
    /// <summary>A gust is on its way or here: from 0 to 1.</summary>
    public float Gust { get; private set; }
    /// <summary>Where somebody else holds the rope, or null. Nobody ever sees who.</summary>
    public float? Other { get; private set; }
    public bool Met { get; private set; }
    public float Whole { get; private set; }
    // One round of the wind, in ticks: when each gust arrives, how strong it is and how long it lasts.
    private const int Round = 1180, Ahead = 210; private static readonly (int At, float Strong, int Lasts)[] Beats = [(270, .5f, 45), (570, .5f, 45), (890, 1, 150)];
    /// <summary>How the rope sings under the hands, from 0 to 1. It begins before the gust is there.</summary>
    public float Sings { get; private set; }
    /// <summary>The great one is less than a second and a half away, or here.</summary>
    public bool Great { get; private set; }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private void Blow(World world, Vector3 ahead, Vector3 right)
    {
        var eye = world.Hero.Eye; (Gust, Sings, Great) = (0, 0, false);
        // While somebody else is on the rope the wind does not breathe. It is one standing white, and only the rope and what the lantern reaches are left.
        if (Other != null) { if (_white++ == 0) Gale.Strike(world, eye, .9f, 60, .9f, right - Scale(ahead, .8f)); Gust = .45f * Ease(_white / 70f); Sings = .3f * Ease(_white / 70f); }
        // It lets go when he has passed, and the round begins again.
        else if (_white > 0) { (_white, _beat) = (0, 60); if (world.Squall is { } q) world.Squall = q with { Deep = MathF.Max(1, q.Front(world.Tick / 60.0) - q.Along(eye) + 4) }; }
        else if (Light != null && Holds && Along > Whole - .6f && (Last > 0 || Gale.Within(world, world.Tick / 60.0, eye) < .02f)) { End(world, ahead, right); if (Sings > .02f && _tick % 20 == 0) world.Say("sings", eye, strength: Sings, who: "rope"); return; }
        // At the end of the rope no new gust begins.
        else if (Along < Whole - 6 || Array.Exists(Beats, b => _beat % Round > b.At - Ahead && _beat % Round < b.At + b.Lasts + 50)) _beat++;
        int beat = Other != null ? -1000 : _beat % Round;
        foreach (var (at, strong, lasts) in Beats)
        {
            int since = beat - at; if (since == -Ahead) Gale.Strike(world, eye, Ahead / 60f, lasts / 60f, strong, right - Scale(ahead, .8f));
            if (since == -110 && strong >= 1) world.Say("hush", eye, strength: 1.5f); if (since == -72) world.Say("gust", eye - Scale(right, 6) + Scale(ahead, 5), new(.3f, 0, 1), strong * .9f + .1f * strong * strong);
            Gust = MathF.Max(Gust, strong * Ease((since + 8) / 28f) * (1 - Ease((since - lasts) / 50f))); Sings = MathF.Max(Sings, strong * Ease((since + 90) / 90f) * (1 - Ease((since - lasts) / 40f))); if (strong >= 1 && since > -85 && since < lasts) Great = true;
        }
        if (Sings > .02f && _tick % 20 == 0) world.Say("sings", eye, strength: Sings, who: "rope");
    }
    /// <summary>A light at the end of the rope. Who has one to look at stays there with both hands on the rope, until <see cref="Free"/>.</summary>
    public Vector3? Light { get; init; }
    /// <summary>Ticks since he came to the end, from the moment the air was clear.</summary>
    public int Last { get; private set; }
    public bool Free { get; set; }
    // The last gust: it is here after 102 ticks, stays for about four seconds, and blows the lantern out.
    private void End(World world, Vector3 ahead, Vector3 right)
    {
        if (Last++ == 0) { world.Say("hush", world.Hero.Eye, strength: 1.5f); Gale.Strike(world, world.Hero.Eye, 1.7f, 4.2f, 1, right - Scale(ahead, .5f)); } if (Last == 40) world.Say("gust", world.Hero.Eye - Scale(right, 6), right, 1);
        Gust = Ease((Last - 96) / 30f) * (1 - Ease((Last - 370) / 60f)); Sings = Ease((Last - 20) / 90f) * (1 - Ease((Last - 360) / 60f)); Great = Last is > 15 and < 370; if (Last == 112) world.Say("out", world.Hero.Eye, who: "lamp");
    }
    private int _slips, _torn, _beat, _white; private int _tick, _silent, _lost, _still; private float _pace, _drift, _leans; private bool _braced; private Vector3 _eye;

    private (Vector3 At, Vector3 Ahead) On(float along) { for (int i = 0; ; i++) { var step = way[i + 1] - way[i]; step.Y = 0; float far = Length(step); if (along <= far || i + 2 >= way.Length) { var ahead = Scale(step, 1 / far); return (way[i] + Scale(ahead, along), ahead); } along -= far; } }
    public override void Begin(World world) { Whole = 0; for (int i = 0; i + 1 < way.Length; i++) { var s = way[i + 1] - way[i]; s.Y = 0; Whole += Length(s); } var (at, ahead) = On(0); world.Hero.Yaw = Math.Atan2(ahead.X, -ahead.Z); _eye = world.Level.Floor(at + Scale(new Vector3(-ahead.Z, 0, ahead.X), .30f), 3, 8) + new Vector3(0, 1.62f, 0); }

    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); _tick++; var hero = world.Hero; var (at, ahead) = On(Along); var right = new Vector3(-ahead.Z, 0, ahead.X); float dt = World.Dt;
        Blow(world, ahead, right);
        _braced = Holds && (command.Held & PlayerButtons.Interact) != 0; float x = (float)command.MoveX, y = (float)command.MoveY; var (s, c) = SinCos(hero.Yaw); var wish = new Vector3(s * y + c * x, 0, -c * y + s * x); float forth = Dot(wish, ahead), beside = Dot(wish, right);
        if (Gust < .9f || _braced) _torn = 0;
        if (Holds)
        {
            Aside += -Aside * .1f; bool runs = (command.Held & PlayerButtons.Sprint) != 0; float want = _braced || _slips > 0 ? 0 : forth * (runs ? 2.7f : 1.6f) * (1 - .75f * Gust); if (_slips > 0) _slips--; if (Last > 0) want = 0;
            // Whoever runs into a gust loses his feet, but not the rope.
            if (runs && _pace > 1.7f && Gust > .3f && !_braced) { _slips = 55; hero.Stumble(.8f, .8f); world.Say("slip", hero.Feet, right, .8f, "hero", "snow"); }
             _pace += (want - _pace) * .12f; Along = Math.Clamp(Along + _pace * dt, 0, Whole); if (MathF.Abs(_pace) > .3f && _tick % 34 == 0) world.Say("rope", at + new Vector3(0, High, 0), ahead, .5f, "hero", "rope");
            if (Last == 0 && Gust >= .98f && !_braced && (_torn += 1) > 24) { Holds = false; _drift = 15; world.Wound(.12f, hero.Eye - right); world.Say("torn", hero.Eye, right, 1, "hero", "rope"); _lost = _torn = 0; } else if (Last == 0 && !_braced && MathF.Abs(beside) > .75f) { Holds = false; Aside = MathF.Sign(beside) * .5f; world.Say("release", hero.Eye, who: "hero", what: "rope"); }
        }
        else
        {
            _lost++; _drift *= .93f; float speed = 1.3f * (1 - .5f * Gust); Aside += (beside * speed + _drift) * dt; Along = Math.Clamp(Along + forth * speed * dt, 0, Whole); _still = Dot(wish, wish) < .02f ? _still + 1 : 0; if (Gust >= .98f && _still < 20) Aside += .5f * dt; _pace = Length(wish) * speed;
            if (MathF.Abs(Aside) < .35f && _lost > 80 ) { Holds = true; world.Say("grip", hero.Eye, who: "hero", what: "rope"); } if (MathF.Abs(Aside) > 13) { world.Lose("the storm"); return; } if (_lost % 60 == 0 && MathF.Abs(Aside) > 1) world.Needs.Warmth = MathF.Max(.1f, world.Needs.Warmth - .035f);
        }
        // It hums, and louder the nearer he is to it.
        if (!Holds && _tick % 20 == 0 && MathF.Abs(Aside) < 9) world.Say("sings", at + new Vector3(0, High, 0), strength: MathF.Max(Sings, .25f + .55f * (1 - MathF.Abs(Aside) / 9)), who: "rope");
        if (_pace > .4f && _tick % 40 == 0) world.Say("step", hero.Feet, Vector3.UnitY, .6f, "hero", "snow");
        Dogs(world); Come(world);
        (at, _) = On(Along); hero.Feet = world.Level.Floor(at + Scale(right, Aside + .30f), 3, 8); var eye = hero.Feet + new Vector3(0, _braced ? 1.46f : 1.62f, 0); _eye += (eye - _eye) * .2f; _out = On(Along).Ahead; _load += ((!Holds ? 0 : _braced ? .35f + .65f * Gust : .3f * Gust) - _load) * .11f; hero.Eye = _eye + Scale(right, (.07f + .03f * SinCos(_tick * .31).Sin) * _load); hero.Speed = _pace;
        // The body leans against it, and is let go again when it stops.
        _leans += (Gust - _leans) * .07f; hero.Roll = -.065f * _leans + Gust * .03f * SinCos(_tick * .13).Sin;
        Hands(world);
        if (Along > Whole - .6f && Holds && (Light == null || Free)) { hero.Roll = 0; world.Be(new Walk()); }
    }

    // Hand over hand. One hand always holds, and in a gust both do, with the weight of the body on them.
    private float _left, _right, _load; private int _held;
    private void Hands(World world)
    {
        if (!Holds) { _left = _right = 0; return; } var limbs = world.Hero.Limbs; float t = world.Tick / 60f; var (_, ahead) = On(Along); var out_ = new Vector3(-ahead.Z, 0, ahead.X); if (_left == 0) (_left, _right) = (Along + .70f, Along + .42f);
        // A hand lets go when the body has passed it, and reaches over the other one for a new place. In a gust none does.
        if (!_braced) { if (_left < Along + .34f && _held++ > 9) (_left, _held) = (Along + .76f, 0); else if (_right < Along + .18f && _held++ > 9) (_right, _held) = (Along + .58f, 0); } else { _left += (Along + .70f - _left) * .12f; _right += (Along + .47f - _right) * .12f; }
        float quick = _braced ? 3 : 2; limbs.GripWorld(world, true, Line(world, _left, t), -ahead, out_ * -.35f + Vector3.UnitY * .8f - ahead * .3f, "stick", quick); limbs.GripWorld(world, false, Line(world, _right, t), ahead, out_ * .7f + Vector3.UnitY * .6f, "stick", quick);
    }
    private Vector3 Line(World world, float along, float time) { along = Math.Clamp(along, 0, Whole); var (at, _) = On(along); float sway = (.05f + .07f * Gust) * (1 - .9f * _taut), taut = Holds ? Math.Clamp(MathF.Abs(along - Along - .35f) / 1.4f, 0, 1) : 1, shake = Other is { } o ? (.05f * MathF.Max(0, 1 - MathF.Abs(o - along) / 8) + .035f * _taut) * MathF.Sin(time * 31 + along * 3) : 0; // It trembles long before the gust, and then its whole length lies on the wind.
        float hum = Sings * (.006f + .016f * taut) * MathF.Sin(time * 67 + along * 9) * (.6f + .4f * MathF.Sin(time * 11)), belly = Holds ? .55f * Gust * (1 - MathF.Exp(-MathF.Abs(along - Along - .35f) / 5)) : .4f * Gust;
        return world.Level.On(at.X, at.Z) + new Vector3(-_out.Z, .35f, _out.X) * belly + new Vector3(0, High + hum + sway * taut * MathF.Sin(along * .33f + time * 5) + shake - .05f * Bend(along), 0) + new Vector3(-_out.Z, 0, _out.X) * (.24f * Bend(along)); }
    // The weight of a man who hangs on it with his whole body pulls it out of its line.
    private float Bend(float along) => _load * MathF.Max(0, 1 - MathF.Abs(along - Along - .35f) / 2.6f); private Vector3 _out;

    // One dog after another is silent.
    private void Dogs(World world)
    {
        int now = (int)(Along / Whole * 9.5f); var there = way[^1] + new Vector3(0, .6f, 0); if (now > _silent) { _silent = now; world.Say(now % 3 == 0 ? "yelp" : "hush", there, default, 1, $"dog-{now}"); if (now == 4) world.Speak(Lines04.Fewer); }
        int left = Math.Max(0, 8 - _silent); if (left > 0 && _tick % (26 + 90 / left) == 0) world.Say(_tick % 3 == 0 ? "howl" : "bark", there, default, .4f + .07f * left, $"dog-{_silent + _tick % left}");
    }

    // The two pulls, in ticks since it took hold. Before each the rope goes taut, and whoever has only one hand on it is dragged along.
    private static readonly int[] Pulls = [230, 430]; private const int Tauter = 60;
    private void Come(World world)
    {
        if (Other == null && !Met && Along > Whole * .46f && Along < Whole * .8f && Gust < .02f && Sings < .02f) Other = Along + 9; if (Other == null) return; int since = _white; var (_, ahead) = On(Along); var hand = On(Along + .5f).At + new Vector3(0, High, 0); Other = MathF.Max(Other.Value, Along + 7);
        if (since is > 40 and < 520 && since % 52 == 0) world.Say("thrum", On(Other.Value).At + new Vector3(0, High, 0), who: "walker", what: "rope", strength: .9f);
        _taut = 0; foreach (int at in Pulls)
        {
            float comes = Ease((since - at + Tauter) / (float)Tauter), hard = at == Pulls[1] ? 1 : .7f; if (since < at + 26) _taut = MathF.Max(_taut, hard * comes); if (since > at - Tauter - 25 && since < at) Great = true;
            if (since == at) { world.Say("haul", hand, ahead, 1, "hero"); world.Say("rope", hand, ahead, 1, "hero", "creak"); if (Holds) world.Hero.Feel.Push(new(0, -.02f, .10f * hard), new(-.10f * hard, 0, 0)); if (Holds && !_braced) { world.Hero.Stumble(.9f, .8f); world.Say("slip", world.Hero.Feet, ahead, .8f, "hero", "snow"); } }
            // Both hands and the whole weight, and it gives him a foot. One hand, and he goes two metres.
            if (Holds && since >= at && since < at + 22) Along = MathF.Min(Whole, Along + (_braced ? .4f : 2.1f) * hard / 22);
        }
        if (since > Pulls[^1] + 110) { Other = null; Met = true; _taut = 0; world.Know("night.passed"); }
    }
    private float _taut;

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Holds && Great && !_braced && Last < 200) yield return ("interact", "Both hands on the rope"); else if (!Holds && _lost % 900 is > 60 and < 300) yield return ("move", "Find the rope"); else if (_tick < 300) yield return ("move", "Follow the rope");
    }
    public override PlayerCommand Guide(World world)
    {
        var (at, ahead) = On(Along); var look = Walk.Toward(world, Last > 0 && Light is { } light ? light : world.Hero.Eye + Scale(ahead, 5)); if (Math.Abs(look.LookX) > .05) return look; if (!Holds) return look with { MoveX = Aside > 0 ? -1 : 1 }; return look with { MoveY = 1, Held = Great || Gust > .6f ? PlayerButtons.Interact : 0 };
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // Only a few metres of it are seen.
        var maker = new Maker(); float from = MathF.Max(0, Along - 3), to = MathF.Min(Whole, Along + 9), sway = .06f + .1f * Gust, time = sight.Seconds; var last = Point(from); for (float at = from + .2f; at <= to; at += .2f) { var next = Point(at); maker.Beam(Finish.Rope, last, next, .022f, .022f, Maker.Tone(0xb8a070)); last = next; }
        foreach (var (finish, mesh) in maker.Done(true)) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = $"rope-{finish}" });
        world.Hero.Limbs.Draw(scene, world, sight);
        // A lantern at the belt is all the warmth there is. The wind throws it about, and in a gust the flame sinks.
        var ahead = Vector3.Normalize(sight.Forward with { Y = 0 }); var right = new Vector3(-ahead.Z, 0, ahead.X); float throws = .10f + .30f * Gust, flame = (1 + .07f * MathF.Sin(time * 11) + .06f * MathF.Sin(time * 27)) * (1 - .45f * MathF.Min(1, Gust)) * (1 - Ease((Last - 104) / 12f));
        var ring = sight.Eye - new Vector3(0, .62f, 0) + ahead * (.40f + .02f * MathF.Sin(time * 3.1f)) + right * (.27f + .03f * MathF.Sin(time * 2.3f)); Lantern.Draw(scene, ring, flame, MathF.Atan2(ahead.X, -ahead.Z), new(throws * MathF.Sin(time * 4.1f), throws * MathF.Sin(time * 5.3f + 1)), .5f);
        if (flame > .01f) sight.Lights.Add(LocalLight.Point(Lantern.Mantle(ring) + ahead * .12f, new Vector3(1, .60f, .27f) * (7 * flame), 7, shadows: false));
        Vector3 Point(float along) => Line(world, along, time);
    }
}
