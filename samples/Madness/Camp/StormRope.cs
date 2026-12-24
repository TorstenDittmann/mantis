using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Along a rope through a storm in which nobody sees his own hand. In a gust both hands belong on the rope, or it is gone and has to be found again.
/// Then somebody else is on the same rope, and comes nearer, hand over hand.
/// </summary>
/// <param name="way">Where the rope runs, from the tent to the end.</param>
internal sealed class StormRope(Vector3[] way, OldOne? other = null) : Role
{
    public override bool Stands => true;
    private const float High = 1.30f;
    /// <summary>Metres along the rope, and beside it to the right.</summary>
    public float Along { get; private set; }
    public float Aside { get; private set; }
    public bool Holds { get; private set; } = true;
    /// <summary>A gust is on its way or here: from 0 to 1.</summary>
    public float Gust { get; private set; }
    /// <summary>Where the other one is on the rope, or null.</summary>
    public float? Other { get; private set; }
    public bool Met { get; private set; }
    public float Whole { get; private set; }
    private int _tick, _silent, _lost, _still; private float _pace, _drift, _was; private bool _braced, _hurt; private Vector3 _eye;

    private (Vector3 At, Vector3 Ahead) On(float along) { for (int i = 0; ; i++) { var step = way[i + 1] - way[i]; step.Y = 0; float far = Length(step); if (along <= far || i + 2 >= way.Length) { var ahead = Scale(step, 1 / far); return (way[i] + Scale(ahead, along), ahead); } along -= far; } }
    public override void Begin(World world) { Whole = 0; for (int i = 0; i + 1 < way.Length; i++) { var s = way[i + 1] - way[i]; s.Y = 0; Whole += Length(s); } var (_, ahead) = On(0); world.Hero.Yaw = Math.Atan2(ahead.X, -ahead.Z); _eye = world.Hero.Eye; }

    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); _tick++; var hero = world.Hero; var (at, ahead) = On(Along); var right = new Vector3(-ahead.Z, 0, ahead.X); float dt = World.Dt;
        // One gust every ten seconds, and it is heard before it is there.
        int beat = (_tick + 200) % 620; if (beat == 330) Gale.Strike(world, hero.Eye, 170 / 60f, 1.9f, toward: right - Scale(ahead, .8f)); if (beat == 430) world.Say("gust", hero.Eye, new(.3f, 0, 1), 1); Gust = beat > 500 ? 1 : beat > 430 ? (beat - 430) / 70f : MathF.Max(0, 1 - beat / 40f);
        _braced = Holds && (command.Held & PlayerButtons.Interact) != 0; float x = (float)command.MoveX, y = (float)command.MoveY; var (s, c) = SinCos(hero.Yaw); var wish = new Vector3(s * y + c * x, 0, -c * y + s * x); float forth = Dot(wish, ahead), beside = Dot(wish, right);
        if (Holds)
        {
            Aside += -Aside * .1f; float want = _braced ? 0 : forth * ((command.Held & PlayerButtons.Sprint) != 0 ? 2.5f : 1.6f) * (1 - .6f * Gust); _pace += (want - _pace) * .12f; Along = Math.Clamp(Along + _pace * dt, 0, Whole); if (MathF.Abs(_pace) > .3f && _tick % 34 == 0) world.Say("rope", at + new Vector3(0, High, 0), ahead, .5f, "hero", "rope");
            if (Gust >= 1 && !_braced && beat > 520) { Holds = false; _drift = 15; world.Wound(.12f, hero.Eye - right); world.Say("torn", hero.Eye, right, 1, "hero", "rope"); _lost = 0; } else if (!_braced && MathF.Abs(beside) > .75f) { Holds = false; Aside = MathF.Sign(beside) * .5f; world.Say("release", hero.Eye, who: "hero", what: "rope"); }
        }
        else
        {
            _lost++; _drift *= .93f; float speed = 1.3f * (1 - .5f * Gust); Aside += (beside * speed + _drift) * dt; Along = Math.Clamp(Along + forth * speed * dt, 0, Whole); _still = Dot(wish, wish) < .02f ? _still + 1 : 0; if (Gust >= 1 && _still < 20) Aside += .5f * dt; _pace = Length(wish) * speed;
            if (MathF.Abs(Aside) < .35f && _lost > 80 && (Other is not { } o || MathF.Abs(o - Along) > 2)) { Holds = true; world.Say("grip", hero.Eye, who: "hero", what: "rope"); } if (MathF.Abs(Aside) > 13) { world.Lose("the storm"); return; } if (_lost % 60 == 0 && MathF.Abs(Aside) > 1) world.Needs.Warmth = MathF.Max(.1f, world.Needs.Warmth - .035f);
        }
        if (_pace > .4f && _tick % 40 == 0) world.Say("step", hero.Feet, Vector3.UnitY, .6f, "hero", "snow");
        Dogs(world); Come(world);
        (at, _) = On(Along); hero.Feet = world.Level.Floor(at + Scale(right, Aside + .30f), 3, 8); var eye = hero.Feet + new Vector3(0, _braced ? 1.46f : 1.62f, 0); _eye += (eye - _eye) * .2f; _out = On(Along).Ahead; _load += ((!Holds ? 0 : _braced ? .35f + .65f * Gust : .3f * Gust) - _load) * .11f; hero.Eye = _eye + Scale(right, (.07f + .03f * SinCos(_tick * .31).Sin) * _load); hero.Speed = _pace; hero.Roll = Gust * .05f * SinCos(_tick * .13).Sin;
        Hands(world);
        if (Along > Whole - .6f && Holds) { hero.Roll = 0; world.Be(new Walk()); }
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
    private Vector3 Line(World world, float along, float time) { along = Math.Clamp(along, 0, Whole); var (at, _) = On(along); float sway = .05f + .07f * Gust, taut = Holds ? Math.Clamp(MathF.Abs(along - Along - .35f) / 1.4f, 0, 1) : 1, shake = Other is { } o ? .05f * MathF.Max(0, 1 - MathF.Abs(o - along) / 8) * MathF.Sin(time * 31 + along * 3) : 0; return world.Level.On(at.X, at.Z) + new Vector3(0, High + sway * taut * MathF.Sin(along * .8f + time * 5) + shake - .05f * Bend(along), 0) + new Vector3(-_out.Z, 0, _out.X) * (.24f * Bend(along)); }
    // The weight of a man who hangs on it with his whole body pulls it out of its line.
    private float Bend(float along) => _load * MathF.Max(0, 1 - MathF.Abs(along - Along - .35f) / 2.6f); private Vector3 _out;

    // One dog after another is silent.
    private void Dogs(World world)
    {
        int now = (int)(Along / Whole * 9.5f); var there = way[^1] + new Vector3(0, .6f, 0); if (now > _silent) { _silent = now; world.Say(now % 3 == 0 ? "yelp" : "hush", there, default, 1, $"dog-{now}"); if (now == 4) world.Speak(Lines04.Fewer); }
        int left = Math.Max(0, 8 - _silent); if (left > 0 && _tick % (26 + 90 / left) == 0) world.Say(_tick % 3 == 0 ? "howl" : "bark", there, default, .4f + .07f * left, $"dog-{_silent + _tick % left}");
    }

    private void Come(World world)
    {
        if (other == null || _hurt) return;
        if (Other == null && !Met && Along > Whole * .46f) { Other = MathF.Min(Whole, Along + 13); world.Say("thrum", world.Hero.Eye, who: other.Id, what: "rope"); }
        if (Other is not { } o) return; float far = MathF.Abs(o - Along), beside = MathF.Abs(Aside); bool seen = far < 1.7f && beside < 1.25f, heard = far < 3 && _pace > .5f && beside < 3; _was = o;
        o -= (far < 4 && !Holds && _still > 30 ? .75f : 1.05f) * World.Dt * (_tick % 70 < 45 ? 1.4f : .1f); if (_tick % 70 == 0) world.Say("thrum", On(MathF.Max(0, o)).At + new Vector3(0, High, 0), who: other.Id, what: "rope", strength: Math.Clamp(1.3f - far / 13, .2f, 1));
        var (at, ahead) = On(MathF.Max(0, o)); 
        // First only the rope moves. Then something dark stands on it that could be a man. Its arms open when it is close, and it is never quite seen before it lets go and passes.
        if (o - Along > 6.5f) other.Put(world.Level.On(-60, -60), 0); else { other.Put(world.Level.Floor(at, 3, 8), MathF.Atan2(-ahead.X, ahead.Z)); other.Act(MathF.Abs(o - Along) < 3 ? "examine" : "stand"); other.Target = at - Scale(ahead, .55f * MathF.Sign(o - Along)) + new Vector3(0, High, 0); }
        if (seen || heard) { _hurt = true; other.Act("grab"); world.Say("claw", other.Head, default, 1, other.Id); world.Wound(.6f, other.Head); if (Holds) { Holds = false; _lost = 0; } _drift = 16; Along = MathF.Max(0, Along - 2); }
        Other = o; if (o < Along - 7 || o <= 0 || _hurt) { Other = null; Met = true; other.Target = null; other.Act("frozen"); other.Put(world.Level.On(-60, -60), 0); if (!_hurt) world.Know("night.passed"); }
    }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Holds && Gust > .1f) yield return ("interact", "Both hands on the rope"); else if (!Holds && _lost > 60) yield return ("move", "Find the rope"); else if (_tick < 300) yield return ("move", "Follow the rope");
    }
    public override PlayerCommand Guide(World world)
    {
        var (at, ahead) = On(Along); var look = Walk.Toward(world, world.Hero.Eye + Scale(ahead, 5)); if (Math.Abs(look.LookX) > .05) return look; bool near = Other is { } o && o - Along is < 5 and > -3;
        if (near) return look with { MoveX = Holds ? 1 : Aside < 2.4f && Other - Along > 3.2f ? 1 : 0 }; if (!Holds) return look with { MoveX = Aside > 0 ? -1 : 1 }; return look with { MoveY = 1, Held = Gust > .3f ? PlayerButtons.Interact : 0 };
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // Only a few metres of it are seen.
        var maker = new Maker(); float from = MathF.Max(0, Along - 3), to = MathF.Min(Whole, Along + 9), sway = .06f + .1f * Gust, time = sight.Seconds; var last = Point(from); for (float at = from + .2f; at <= to; at += .2f) { var next = Point(at); maker.Beam(Finish.Rope, last, next, .022f, .022f, Maker.Tone(0xb8a070)); last = next; }
        foreach (var (finish, mesh) in maker.Done(true)) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = $"rope-{finish}" });
        world.Hero.Limbs.Draw(scene, world, sight);
        // A lantern at the belt is all the warmth there is. The wind throws it about, and in a gust the flame sinks.
        var ahead = Vector3.Normalize(sight.Forward with { Y = 0 }); var right = new Vector3(-ahead.Z, 0, ahead.X); float throws = .10f + .30f * Gust, flame = (1 + .07f * MathF.Sin(time * 11) + .06f * MathF.Sin(time * 27)) * (1 - .45f * MathF.Min(1, Gust));
        var ring = sight.Eye - new Vector3(0, .62f, 0) + ahead * (.40f + .02f * MathF.Sin(time * 3.1f)) + right * (.27f + .03f * MathF.Sin(time * 2.3f)); Lantern.Draw(scene, ring, flame, (float)world.Hero.Yaw, new(throws * MathF.Sin(time * 4.1f), throws * MathF.Sin(time * 5.3f + 1)), .5f);
        sight.Lights.Add(LocalLight.Point(Lantern.Mantle(ring) + ahead * .12f, new Vector3(1, .60f, .27f) * (7 * flame), 7, shadows: false));
        Vector3 Point(float along) => Line(world, along, time);
    }
}
