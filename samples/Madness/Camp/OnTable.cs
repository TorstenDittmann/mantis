using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The end of the last night. Gedney lies where the thing lay, and one of them holds the lamp. It asks for light in the same four places as Lake did, in the same
/// order, and somebody else does the cutting. The player can only turn his head.
/// </summary>
internal sealed class OnTable : Role
{
    public const float Whole = 27;
    /// <summary>What the lamp looks for: the chest, the head, the arm, and what he is lying on.</summary>
    internal static readonly Vector3[] Places = [new(.05f, 1.02f, .30f), new(.10f, 1.10f, -.62f), new(.50f, .98f, -.05f), new(.46f, .72f, .25f)];
    private Vector3 _table, _light; private OldOne? _holds, _cuts; private int _tick, _place = -1;
    /// <summary>From 1 down to 0 while the lamp goes out.</summary>
    public float Burns => Math.Clamp((Whole - 1.6f - _tick / 60f) / .5f, 0, 1);

    public override void Begin(World world)
    {
        _table = world.Level.On(Plan.Lab.X, Plan.Lab.Z); world.Beings.RemoveAll(b => b is OldOne or Person); _light = _table + Places[0] + new Vector3(.2f, .8f, 0);
        _holds = (OldOne)world.Bring(new OldOne("lamp-bearer", _table + new Vector3(1.22f, 0, .15f), -MathF.PI / 2).Act("lamp")); _cuts = (OldOne)world.Bring(new OldOne("cutter", _table + new Vector3(-1.26f, 0, .75f), MathF.PI / 2).Act("examine")); world.Bring(new OldOne("watcher", _table + new Vector3(.1f, 0, 2.25f), 0).Act("listen"));
        var hero = world.Hero; hero.Feet = _table; hero.Eye = _table + new Vector3(0, .90f, -.98f); hero.Yaw = Math.PI; hero.Pitch = .42; hero.Roll = .06f; hero.Speed = 0;
    }
    public override void Tick(World world, in PlayerCommand command)
    {
        _tick++; Turn(world, command, -.35f, 1.35f, MathF.PI, .8f); int place = Math.Min(3, (int)(_tick / 60f / 6.2f)); if (place != _place) { _place = place; world.Say("tap", _table + Places[place], who: "cutter", what: "steel"); }
        var to = _table + Places[place] + new Vector3(.16f, place switch { 1 => .50f, 3 => .34f, _ => .62f }, place == 1 ? .16f : 0); _light += (to - _light) * .02f; if (_holds != null) _holds.Target = _light + new Vector3(0, .15f, 0); if (_cuts != null) _cuts.Target = _table + Places[place] + new Vector3(place == 1 ? -.24f : 0, .12f + .05f * SinCos(_tick * .06).Sin, 0);
        if (_tick % 74 == 0) world.Say("drip", _table + new Vector3(.62f, .33f, .52f), who: "cut"); if (_tick > 60 * 14 && _tick % 34 == 0 && Burns > 0) world.Say("cut", _table + Places[place], Vector3.UnitY, .6f, "cutter", "cloth");
        world.Hero.Eye = _table + new Vector3(0, .90f + .008f * SinCos(_tick * .05).Sin, -.98f); if (_tick == (int)((Whole - 1.6f) * 60)) world.Say("dark", world.Hero.Eye, who: "tent"); CampGround.Of(world).Glow = .10f * Burns; if (_tick >= Whole * 60) { world.Hero.Roll = 0; world.Be(new Look()); }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float beat = 1 + .06f * MathF.Sin(sight.Seconds * 11) + .05f * MathF.Sin(sight.Seconds * 27); sight.Lights.Add(LocalLight.Point(_light, new Vector3(1, .64f, .32f) * (4.2f * beat * Burns), 6, shadows: true));
        _cover ??= Cover(); foreach (var (finish, mesh) in _cover) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(_table), Vector4.One)]) { Id = $"on-table-{finish}" });
        _lamp ??= LabTent.Held().Done(true, inside: true); foreach (var (finish, mesh) in _lamp) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateRotationZ(.08f * MathF.Sin(sight.Seconds * 2.1f)) * Matrix4x4.CreateTranslation(_light + new Vector3(0, .02f, 0)), Vector4.One)]) { Id = $"held-lamp-{finish}", Passes = Maker.Clear(finish) ? RenderPass.Transparent : RenderPass.Color });
    }
    private (Finish Finish, Mesh Mesh)[]? _cover, _lamp;
    // His own body under a blanket, with two ropes around it. It is long, and the feet stand up at the end.
    internal static (Finish, Mesh)[] Cover()
    {
        const float top = .636f; var m = new Maker(); float High(float x, float z)
        {
            float t = (z + .55f) / 1.75f, chest = .23f * MathF.Exp(-MathF.Pow((t - .12f) / .26f, 2)), legs = .13f * MathF.Exp(-MathF.Pow(MathF.Abs(x) / .11f - 1, 2) * 1.6f) * Math.Clamp((t - .3f) * 5, 0, 1), feet = .15f * MathF.Exp(-MathF.Pow((t - .93f) / .05f, 2)) * MathF.Exp(-MathF.Pow(MathF.Abs(x) / .10f - 1, 2) * 2), across = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(x / .36f, 2)));
            return top + .02f + (chest + .05f) * across + legs + feet + .012f * MathF.Sin(x * 31 + z * 17) * across + .008f * MathF.Sin(z * 43 - x * 9);
        }
        m.Sheet(Finish.Fur, (u, v) => { float x = (u - .5f) * 1.24f, z = -.55f + v * 1.85f, over = MathF.Max(0, MathF.Abs(x) - .53f); return new(x - MathF.Sign(x) * over * .82f, (over > 0 ? High(.53f, z) : High(x, z)) - over * 1.1f, z); }, new(1.24f, 1.85f), 48, 64, Maker.Tone(0x6a6458));
        foreach (float z in (ReadOnlySpan<float>)[-.18f, .48f]) for (int i = 0; i < 24; i++) { Vector3 P(int n) { float x = -.545f + n * 1.09f / 24; return new(x, High(x, z) + .012f, z + .02f * MathF.Sin(n * .5f)); } m.Beam(Finish.Rope, P(i), P(i + 1), .016f, .016f, Maker.Tone(0xb8a070)); }
        return m.Done(true, inside: true);
    }
    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, 1.05f, hero.Roll); }
    public override PlayerCommand Guide(World world) => default;
}

/// <summary>One step into the tent, and then no further: the legs do not obey. Only the head turns.</summary>
internal sealed class Doorway(Vector3 at) : Role
{
    private int _tick, _turn;
    /// <summary>Something calls the eyes to another place for a second, such as the hole in the wall.</summary>
    public Vector3? Calls { get; set { field = value; _turn = 80; } }
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); var hero = world.Hero; var step = at - hero.Feet; hero.Feet += Scale(step, .045f); hero.Eye = hero.Feet + new Vector3(0, 1.66f, 0); hero.Speed = Length(step) * 2;
        // For the first second the eyes go to the table by themselves.
        if (++_tick < 70) { hero.Yaw -= Math.Round(Math.IEEERemainder(hero.Yaw, Math.Tau) * .07, 5); hero.Pitch += (-.18 - hero.Pitch) * .07; }
        if (_turn > 0 && Calls is { } there) { _turn--; var way = there - hero.Eye; hero.Yaw += Math.Round(Math.IEEERemainder(Math.Atan2(way.X, -way.Z) - hero.Yaw, Math.Tau) * .08, 5); hero.Pitch += Math.Round((Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)) - hero.Pitch) * .08, 5); }
    }
    public override void Draw(Scene scene, World world, in Sight sight) => world.Hero.Limbs.Draw(scene, world, sight);
}
