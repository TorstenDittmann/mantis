using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Dyer's folding camera with a frame of wire as its finder. There are six plates, one for each thing that nobody will believe. Wind shakes the hands, and a
/// breath that is held steadies them. What the frame holds when the shutter falls is what stays, see <see cref="Album"/>.
/// </summary>
/// <param name="name">What is to be on it, by its name in <see cref="Album.Plates"/>.</param>
/// <param name="on">The middle of it.</param>
/// <param name="size">How wide it is, in metres.</param>
internal sealed class Kodak(string name, Vector3 on, float size) : Role
{
    /// <summary>The angle of its lens from top to bottom.</summary>
    public const float Lens = .62f;
    public override bool Stands => true;
    /// <summary>How well the plate came out, from 0 to 1, or below zero until it is taken.</summary>
    public float Good { get; private set; } = -1;
    private int _age, _after; private float _up, _was, _shake; private bool _holds, _held, _dark; private static (Finish Finish, Mesh Mesh)[]? _camera;
    public override void Begin(World world) { world.Hero.Pace = default; world.Hero.Speed = 0; world.Say("begin", world.Hero.Eye, default, 1, "hero", "kodak"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; _age++; _was = _up; _dark = world.Air.Deep > .3f; _up += ((_after > 34 ? 0 : 1) - _up) * .13f; Turn(world, command); bool pressed = (command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact)) != 0;
        // The wind has its hands on the camera too.
        _holds = (command.Held & PlayerButtons.Aim) != 0 && world.Needs.Breath > .05f; if (_holds) world.Needs.Breath = MathF.Max(0, world.Needs.Breath - World.Dt * .25f); float wind = MathF.Min(1, MathF.Sqrt(world.Air.Wind.X * world.Air.Wind.X + world.Air.Wind.Y * world.Air.Wind.Y) / 18) * (1 - (world.Level.Room(hero.Feet)?.Shelter ?? 0)); _shake += ((_holds ? .08f : .30f + wind) - _shake) * .08f;
        float t = world.Tick / 60f; hero.Yaw += SeededNoise.Gradient(t * 1.1f, 51) * .0042f * _shake; hero.Pitch += SeededNoise.Gradient(t * 1.3f, 52) * .0036f * _shake;
        if (_after == 0 && _age > 26 && pressed)
        {
            _after = 1; if (_dark) world.Say("ignite", hero.Eye, default, .6f, "hero", "flash"); var way = on - hero.Eye; float far = Length(way), off = Length(Scale(way, 1 / far) - hero.Forward), wide = far * .72f; float fills = Math.Clamp(1.7f - MathF.Max(wide / (size * 1.5f), size * .8f / wide) * .7f, 0, 1); Good = Math.Clamp(1.15f - off / .24f, 0, 1) * (.45f + .55f * fills) * (1 - .30f * MathF.Min(1, _shake));
            world.Say("plate", hero.Eye, hero.Forward, Good, "hero", name); world.Know("graves.plate"); hero.Feel.Push(new(0, 0, .012f), new(.012f, 0, 0));
        }
        if (_after > 0 && ++_after > 62) world.Be(new Walk());
        var limbs = hero.Limbs; float low = -.19f - .20f * (1 - _up), press = _after is > 0 and < 12 ? .012f : 0; foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Reach(left, new(m * .112f, low - .005f - (left ? 0 : press), -.315f), new(-.34f * m, .52f, -.78f), new(.93f * m, -.10f, .34f), "cup", 2); }
    }
    public override CameraPose Eyes(World world) { var pose = base.Eyes(world); return pose with { FieldOfView = float.Lerp(world.Settings.Field, 1.0f, _up) }; }

    private static readonly Vector3 Hide = Maker.Tone(0x17130f), Brass = Maker.Tone(0xa8863e), Red = Maker.Tone(0x5c2018), Steel = Maker.Tone(0xc0c2c4);
    // Seen from behind: the back with its shutter for the plate, the bellows before it, and over all the frame that the eye looks through.
    private static Maker Build()
    {
        var m = new Maker(); static Matrix4x4 At(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z); m.Add(Finish.Leather, Solid.RoundedBox(new(.150f, .100f, .036f), .006f, 4), At(0, 0, 0), Hide); m.Add(Finish.Brass, Solid.RoundedBox(new(.128f, .080f, .003f), .0012f, 2), At(0, 0, .0185f), Brass * .55f).Add(Finish.Enamel, Solid.RoundedBox(new(.120f, .072f, .003f), .001f, 2), At(0, 0, .0196f), Hide).Add(Finish.Brass, Solid.RoundedBox(new(.030f, .006f, .004f), .001f, 2), At(.040f, .043f, .0205f), Brass);
        for (int i = 0; i < 9; i++) { float t = i / 8f, w = .118f - .052f * t, h = .080f - .034f * t; m.Add(Finish.Leather, Solid.RoundedBox(new(w, h, .0055f), .0025f, 2), At(0, .002f, -.024f - i * .0088f), i % 2 == 0 ? Red : Red * .55f); }
        m.Add(Finish.Brass, Solid.RoundedBox(new(.078f, .066f, .005f), .002f, 2), At(0, .002f, -.104f), Brass).Add(Finish.Iron, Solid.Cylinder(.022f, .016f, 40), Matrix4x4.CreateRotationX(MathF.PI / 2) * At(0, .002f, -.112f), Hide).Add(Finish.Leather, Solid.RoundedBox(new(.110f, .005f, .092f), .002f, 2), At(0, -.045f, -.062f), Hide);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Steel, Solid.Tube(Curve.Line(new(s * .046f, -.040f, -.020f), new(s * .036f, -.030f, -.104f)), .0014f, sides: 6), Matrix4x4.Identity, Steel);
        return m;
    }
    private static Maker Finder()
    {
        // Its opening is as wide as the plate will be, for an eye 36 centimetres behind it.
        float y = .36f * MathF.Tan(Lens / 2), x = y * 1.5f; var m = new Maker(); Vector3[] rim = [new(-x, -y, 0), new(-x, y, 0), new(x, y, 0), new(x, -y, 0)]; for (int i = 0; i < 4; i++) m.Add(Finish.Steel, Solid.Tube(Curve.Line(rim[i], rim[(i + 1) % 4]), .0019f, sides: 8), Matrix4x4.Identity, Steel * .35f); foreach (var at in rim) m.Add(Finish.Steel, Solid.Sphere(.0022f), Matrix4x4.CreateTranslation(at), Steel);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Steel, Solid.Tube(Curve.Line(new(s * .060f, -y, 0), new(s * .055f, -.155f, .02f)), .0015f, sides: 8), Matrix4x4.Identity, Steel); m.Add(Finish.Steel, Solid.Tube(Curve.Line(new(-.006f, 0, 0), new(.006f, 0, 0)), .0005f, sides: 4), Matrix4x4.Identity, Steel).Add(Finish.Steel, Solid.Tube(Curve.Line(new(0, -.006f, 0), new(0, .006f, 0)), .0005f, sides: 4), Matrix4x4.Identity, Steel); return m;
    }
    private static (Finish Finish, Mesh Mesh)[]? _finder;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); _camera ??= Build().Done(false, inside: true); _finder ??= Finder().Done(false, inside: true); float down = .20f * (1 - float.Lerp(_was, _up, sight.Blend)); var view = world.Hero.Sway(sight);
        // Where there is no daylight, a pinch of magnesium burns for as long as an eye needs to close.
        if (_after is > 0 and < 16 && _dark) { float burns = (_after < 4 ? 1 : MathF.Exp(-(_after - 4 + sight.Blend) * .42f)); sight.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(-.28f, .16f, -.32f), view), new Vector3(1, .97f, .90f) * (150 * burns), 16, shadows: true)); }
        foreach (var (finish, mesh) in _camera) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(0, -.168f - down, -.345f) * view, Vector4.One)]) { Id = "kodak", FirstPerson = true }); foreach (var (finish, mesh) in _finder) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(0, -down * 2, -.36f) * view, Vector4.One)]) { Id = "kodak", FirstPerson = true });
    }
    public override IEnumerable<(string, string)> Prompts(World world) { if (_after == 0) { yield return ("fire", "Take the photograph"); yield return ("aim", "Hold your breath"); } }
    public override PlayerCommand Guide(World world)
    {
        var way = on - world.Hero.Eye; float far = Length(way); bool still = Length(Scale(way, 1 / far) - world.Hero.Forward) < .03f; _held |= _age > 40; return Walk.Toward(world, on) with { MoveX = 0, MoveY = 0, Held = _held ? PlayerButtons.Aim : 0, Pressed = _age > 80 && still && _after == 0 ? PlayerButtons.Fire : 0 };
    }
}
