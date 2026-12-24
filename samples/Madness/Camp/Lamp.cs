using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Hold the lamp for Lake while he opens one of them. He cuts only where he has light. The rest of it lies in the dark, and it is not dead: whoever
/// hears something and turns the lamp there quickly sees what Lake does not want to see.
/// </summary>
internal sealed class Lamp(OldOne body) : Role
{
    /// <summary>How far Lake is, from 0 to 1.</summary>
    public float Share { get; private set; }
    /// <summary>How often the player saw it move.</summary>
    public int Seen { get; private set; }
    public int Moves { get; private set; }
    /// <summary>How much oil the flame has. It has to be pumped up again, and that needs the hand that shades it.</summary>
    public float Flame { get; private set; } = 1;
    /// <summary>Which part moves now, or -1, and for how many ticks.</summary>
    public int Stirs { get; private set; } = -1;
    public int Since { get; private set; }
    /// <summary>The place Lake works at.</summary>
    public Vector3 Cut => On(.15f + MathF.Min(1, Share * 1.02f) * -.5f + .28f * SinCos(Share * 16).Sin, .22f * SinCos(Share * 23 + 1).Sin);

    private int _next = 60 * 7, _idle, _calls, _light; private Vector3 _hand;
    // The table runs north to south. Its own frame: X along it, from the foot to the head, and Z across.
    private static readonly Vector2[] Parts = [new(1.05f, .3f), new(-1.05f, -.35f), new(.7f, -.5f), new(-.75f, .5f), new(1.15f, -.2f)];
    private Vector3 On(float along, float across) => body.Feet + new Vector3(across, 1.72f - across * across * .6f, -along);
    public Vector3 Part(int i) => On(Parts[i].X, Parts[i].Y);

    public override void Begin(World world) { var at = body.Feet + new Vector3(1.38f, 2.13f, .35f); world.Hero.Eye = at; world.Hero.Pitch = -.6; world.Hero.Yaw = -Math.PI / 2; _hand = at; }
    /// <summary>How well a place is lit, from 0 to 1.</summary>
    public float Light(World world, Vector3 at) { var way = at - world.Hero.Eye; float n = Length(way), fit = Dot(way, world.Hero.Forward) / n; return Math.Clamp((fit - .952f) / .03f, 0, 1) * Math.Clamp(Flame * 2.2f, 0, 1); }

    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command, -1.2f, -.12f, -MathF.PI / 2, 1.25f); bool pumps = (command.Held & PlayerButtons.Interact) != 0; float before = Flame; Flame = Math.Clamp(Flame + (pumps ? 1 / 2.2f : -1 / 26f * (Share > .5f ? 1.5f : 1)) * World.Dt, 0, 1); if (pumps && world.Tick % 26 == 0) world.Say("pump", world.Hero.Eye, who: "hero");
        if (before > .25f && Flame <= .25f) world.Say("gutter", world.Hero.Eye, who: "lamp"); float light = pumps ? 0 : Light(world, Cut);
        if (light > .35f) { Share += World.Dt / 62 * light; _idle = 0; if (++_light % 34 == 0) world.Say("cut", Cut, Vector3.UnitY, .4f + Share * .6f, "lake", "flesh"); } else if (++_idle == 60 * 5) { _idle = 0; if (_calls++ % 2 == 0) world.Say("tap", Cut, who: "lake", what: "steel"); }

        // Something stirs where the light is not. It is heard first.
        body.Target = Stirs >= 0 ? Part(Stirs) + new Vector3(0, .15f * SinCos(Since * .12).Sin, 0) : null;
        if (Stirs >= 0)
        {
            Since++; if (Since == 1) world.Say("stir", Part(Stirs), Vector3.UnitY, .5f + Share * .5f, body.Id, "flesh"); if (Since > 14 && !pumps && Light(world, Part(Stirs)) > .3f) { Seen++; world.Say("seen", Part(Stirs), Vector3.UnitY, 1, body.Id); if (Seen == 1) world.Speak(Lines04.Flinch); Still(world); } else if (Since > 120) Still(world);
        }
        else if (--_next <= 0 && Share < .93f) { int part = (Moves * 2 + 1) % Parts.Length; for (int i = 0; i < Parts.Length && Light(world, Part(part)) > 0; i++) part = (part + 1) % Parts.Length; (Stirs, Since) = (part, 0); Moves++; }
        // While he looks away or down at the pump, something leans on the roof. The player only ever finds the mark.
        if (Share > .5f && CampGround.Of(world) is { Marked: false } camp && new Vector3(Plan.Lab.X - 1.3f, body.Feet.Y + 2.5f, Plan.Lab.Z - .95f) - world.Hero.Eye is var there && (pumps && Flame > .3f || Dot(there, world.Hero.Forward) < .74f * Length(there))) { camp.Marked = true; world.Say("creak", world.Hero.Eye + there, who: "tent", what: "cloth"); }
        Hands(world, pumps); if (Share >= 1) world.Be(new Walk());
    }
    // The left hand carries it by its ring, a little higher when Lake needs it. The right one shades the eyes from it, or works the pump.
    private void Hands(World world, bool pumps)
    {
        var limbs = world.Hero.Limbs; float t = world.Tick / 60f, tired = .012f * SinCos(t * 1.9).Sin + .02f * (1 - Flame); limbs.Grip(true, new(-.255f, .035f - tired, -.60f), new(1, 0, -.15f), new(-.1f, .85f, .5f), "bar");
        if (pumps) limbs.Reach(false, new(-.195f, -.190f + .028f * SinCos(world.Tick * Math.Tau / 26).Sin, -.55f), new(-.9f, -.1f, -.4f), new(.3f, .9f, .2f), "pinch", 3); else if (Stirs >= 0 && Since > 14) limbs.Reach(false, new(.20f, -.21f, -.34f), new(-.5f, .6f, -.6f), new(.4f, .1f, .9f), "open", 2);
    }
    private void Still(World world) { Stirs = -1; _next = (int)(60 * (9.5f - 4 * Share)); }

    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, 1.0f, 0); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float beat = 1 + .06f * MathF.Sin(sight.Seconds * 11) + .05f * MathF.Sin(sight.Seconds * 27), power = MathF.Min(1, Flame * 2.2f) * beat; var ahead = sight.Forward; var ring = Vector3.Transform(new(0, -.02f, 0), world.Hero.Limbs.Hand(world, true, sight)); Lantern.Draw(scene, ring, power); _hand = Lantern.Mantle(ring) + ahead * .09f; world.Hero.Limbs.Draw(scene, world, sight);
        sight.Lights.Add(LocalLight.Spot(_hand, new Vector3(1, .66f, .34f) * (10 * power), 7, ahead, .03f, .52f, shadows: true));
    }
    public override IEnumerable<(string, string)> Prompts(World world) { if (Flame < .4f) yield return ("interact", "Pump the lamp"); else if (Share < .06f) yield return ("look", "Hold the light where Lake cuts"); }
    public override PlayerCommand Guide(World world) => Walk.Toward(world, Stirs >= 0 && Since > 25 && Seen < 3 ? Part(Stirs) : Cut) with { Held = Flame < .2f || _pumps && Flame < .95f ? Pump(true) : Pump(false) };
    private bool _pumps; private PlayerButtons Pump(bool on) { _pumps = on; return on ? PlayerButtons.Interact : 0; }
}
