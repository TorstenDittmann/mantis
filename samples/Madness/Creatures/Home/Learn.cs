using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The same table as in chapter 4, and the same lamp. This time the player holds it for one of his own kind, who cuts only where there is light. It asks
/// for the four places that Lake asked for, in the same order, and nobody is angry. They want to know.
/// </summary>
internal sealed class Learn(OldOne cuts) : Elder
{
    private int _ties; private Vector3 _table, _ring, _ringed; private int _place = -1, _light, _idle; private Vector3 _stand;
    /// <summary>How far they are, from 0 to 1.</summary>
    public float Learnt { get; private set; }
    /// <summary>He lies under a blanket now, tied with two ropes.</summary>
    public bool Wrapped { get; private set; }
    public bool Done => _ties >= Ties; private const int Ties = 200;
    private Vector3 Spot => _table + OnTable.Places[Math.Min(3, (int)(Learnt * 4))] + new Vector3(0, .02f, 0);

    public override void Begin(World world)
    {
        _table = world.Level.On(Plan.Lab.X, Plan.Lab.Z); _stand = _table + new Vector3(1.30f, 0, .10f); var hero = world.Hero; hero.Feet = _stand; hero.Eye = _stand + new Vector3(0, Tall, 0); hero.Yaw = -Math.PI / 2; hero.Pitch = -.75; hero.Roll = 0; hero.Speed = 0; hero.Pace = default; hero.Lit = false; _ring = _ringed = hero.Eye + new Vector3(-.6f, -.2f, 0);
    }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; Turn(world, command, -1.35f, .1f, -MathF.PI / 2, 1.25f); float t = world.Tick / 60f; var (s, c) = SinCos(hero.Yaw); var spot = Spot; int place = Math.Min(3, (int)(Learnt * 4)); if (Learnt < 1 && place != _place) { _place = place; world.Say("tap", spot, who: cuts.Id, what: "steel"); }
        // It leans over him a little farther for each place.
        var lean = _stand + new Vector3(-.10f - .06f * place, Tall - .10f * place, place == 1 ? -.35f : place == 3 ? .15f : 0) + new Vector3(0, .014f * SinCos(t * 1.3).Sin, .02f * SinCos(t * .7).Sin); hero.Eye += Scale(lean - hero.Eye, .02f); hero.Feet = _stand;
        var ring = hero.Eye + Scale(hero.Forward, .62f) + new Vector3(-c, 0, -s) * .42f + new Vector3(0, .10f, 0); _ringed = _ring; _ring = Exact.Lerp(_ring, ring, .12f); Carries = _ring;
        var way = spot - hero.Eye; float n = Length(way), light = Math.Clamp((Dot(way, hero.Forward) / n - .945f) / .03f, 0, 1);
        if (Learnt < 1)
        {
            if (light > .35f) { Learnt = MathF.Min(1, Learnt + World.Dt / 40 * light); _idle = 0; if (++_light % 38 == 0) world.Say("cut", spot, Vector3.UnitY, .5f + Learnt * .4f, cuts.Id, _light < 38 * 4 ? "cloth" : "flesh"); } else if (++_idle % 300 == 299) world.Say("tap", spot, who: cuts.Id, what: "steel");
            cuts.Target = spot + new Vector3(place == 1 ? -.20f : -.04f, .10f + .05f * SinCos(world.Tick * .06).Sin, .02f * SinCos(world.Tick * .043).Sin);
        }
        else if (!Done && (command.Held & PlayerButtons.Interact) != 0)
        {
            // All eyes close for a moment, and then he lies under it. Two ropes, neither too tight.
            _ties++; if (_ties == 70) { Body.Blink(); world.Say("cloth", spot, Vector3.UnitY, 1, "hero", "fur"); } if (_ties == 76) Wrapped = true; if (_ties is 120 or 165) world.Say("grip", spot, Vector3.UnitY, .8f, "hero", "rope");
        }
        if (Learnt >= 1) cuts.Target = _table + new Vector3(-.2f, 1.0f, -.2f); if (world.Tick % 74 == 0) world.Say("drip", _table + new Vector3(.62f, .33f, .52f), who: "cut");
        Body.Tick(world, this);
    }
    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, 1.24f, hero.Roll); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var held = Vector3.Lerp(_ringed, _ring, sight.Blend); float beat = 1 + .06f * MathF.Sin(sight.Seconds * 11) + .05f * MathF.Sin(sight.Seconds * 27); Lantern.Draw(scene, held, beat, swing: new(.05f * MathF.Sin(sight.Seconds * 1.9f), .04f * MathF.Sin(sight.Seconds * 1.4f)), near: false); var heart = Lantern.Mantle(held) + sight.Forward * .09f;
        sight.Lights.Add(LocalLight.Spot(heart, new Vector3(1, .66f, .34f) * (11 * beat), 7, sight.Forward, .03f, .62f, shadows: true)); sight.Lights.Add(LocalLight.Point(heart, new Vector3(1, .62f, .30f) * (.55f * beat), 4));
        if (Wrapped) { _cover ??= OnTable.Cover(); foreach (var (finish, mesh) in _cover) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(_table), Vector4.One)]) { Id = $"wrapped-{finish}" }); }
        base.Draw(scene, world, sight);
    }
    private (Finish Finish, Mesh Mesh)[]? _cover;
    public override IEnumerable<(string, string)> Prompts(World world) { if (Learnt < .06f) yield return ("look", "Hold the light where it cuts"); else if (Learnt >= 1 && !Done) yield return ("interact", $"Wrap it up, carefully  {_ties * 100 / Ties} %"); }
    public override PlayerCommand Guide(World world) => Toward(world, Spot) with { MoveY = 0, MoveX = 0, Held = Learnt >= 1 ? PlayerButtons.Interact : 0 };
}
