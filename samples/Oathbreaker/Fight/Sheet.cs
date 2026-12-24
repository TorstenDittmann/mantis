using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Contact sheets for judging movement. OATH_STAGE=sheet and OATH_MOVE=name draw one movement of the player's kind as a row of
/// bodies at even times, seen from the front quarter above and from the right side below. Several names, separated by commas, show one after the
/// other, one for each tick, so that <c>mantis sequence</c> draws them all in one go. OATH_MOVE may also be
/// "walk", "run", "sprint", "strafe", "back", "reel", "crush", "broken", "guard", "stand", "turn", "death", "launch", "deathside", "deathback", "crumple", "fell", "fellfront" or a kind and a move, as in "brother/heavy".
/// "story/kneel" shows a gesture of the cutscenes, and "story/brother/kneel" the same with another body.
/// OATH_SIDE turns all bodies by degrees, to see them from the other sides. OATH_SPAN=from,to limits the ticks, and OATH_POSES sets how many bodies there are.
/// </summary>
internal sealed class Sheet
{
    private static readonly string[] Names = (Environment.GetEnvironmentVariable("OATH_MOVE") ?? "cut1").Split(',');
    // OATH_PLAIN=1 shows the jointed figure instead of the model.
    private static readonly float Side = float.TryParse(Environment.GetEnvironmentVariable("OATH_SIDE"), System.Globalization.CultureInfo.InvariantCulture, out float side) ? side : 0;
    private static readonly bool Plain = Environment.GetEnvironmentVariable("OATH_PLAIN") == "1"; private static readonly Dictionary<string, Sheet> Drawn = [];
    public static Scene At(int tick, float aspect)
    {
        string name = Names[Math.Clamp(tick - 1, 0, Names.Length - 1)]; if (!Drawn.TryGetValue(name, out var sheet)) Drawn[name] = sheet = new(name);
        return sheet.Draw(aspect);
    }
    private readonly List<(SkinPose Pose, Matrix4x4 Place, int Column)> _bodies = []; private readonly float _wide, _gap = 1.55f;
    private static readonly Mesh Box = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };

    /// <summary>All kinds that a sheet can show. A piece adds its own.</summary>
    public static readonly Dictionary<string, Func<Kind>> Kinds = new() { ["knight"] = () => Swordsman.Kind, ["partner"] = Spar.Partner, ["strigoi"] = () => Strigoi.Kind, ["thrall-hook"] = () => Thralls.Hook, ["thrall-fork"] = () => Thralls.Fork, ["thrall-torch"] = () => Thralls.Torch, ["ilie"] = () => Brothers.Gate, ["matei"] = () => Brothers.Tower, ["toma"] = () => Brothers.Office, ["radu"] = () => Radu.Duel, ["fury"] = () => Radu.Fury, ["dawn"] = () => Radu.Burning };

    private Sheet(string whole)
    {
        bool acted = whole.StartsWith("story/"); if (acted) whole = whole[6..]; var parts = whole.Split('/'); var row = acted ? Gestures.Row(parts[^1]) : null; var kind = Kinds[parts.Length > 1 ? parts[0] : "knight"](); string name = parts[^1];
        var level = new Level([new Floor()]); level.Reset(); var world = new World(level); world.Hero = new("hero", default, 0, kind) { Ready = !acted && name is not ("calm" or "walk" or "run" or "sprint") };
        var self = world.Hero; var move = kind.Moves.GetValueOrDefault(name) ?? (name == "run_through" ? Swordsman.Run_Through : null); int length = row?.Length ?? move?.Length ?? 60, settle = name is "walk" or "run" or "sprint" or "strafe" or "back" or "turn" ? 90 : 20;
        Intent will = name switch
        {
            "walk" => new(new(0, 1), Pace.Walk), "run" => new(new(0, 1), Pace.Run), "sprint" => new(new(0, 1), Pace.Sprint), "strafe" => new(new(1, 0), Pace.Run, new Vector3(0, 0, 900)), "back" => new(new(0, -1), Pace.Run, new Vector3(0, 0, 900)),
            "start" => new(new(0, 1), Pace.Run), "guard" => new(Guard: true), "guardwalk" => new(new(.7f, .7f), Pace.Run, new Vector3(0, 0, 900), Guard: true), _ => default
        };
        if (name is "start" or "guard" or "turn") settle = 0;
        for (int i = 0; i < settle; i++) self.Step(world, will);
        if (name == "stop") { for (int i = 0; i < 80; i++) self.Step(world, new(new(0, 1), Pace.Run)); }
        if (move != null) self.Start(move); if (name is "walk" or "run" or "sprint" or "strafe" or "back") length = (int)(2 * Feet.StepLength(self.Soles.Speed, kind.Heavy) / self.Soles.Speed * 60);
        if (name is "reel" or "crush" or "broken") length = name == "reel" ? 26 : name == "crush" ? 50 : 170;
        var blow = name switch { "death" => -Vector3.UnitZ * 2, "launch" => new(-.6f, .6f, -4.2f), "deathside" => new(2.4f, 0, -.4f), "deathback" => new(0, 0, 2.4f), "crumple" => new(0, 0, -.3f), "fell" => -Vector3.UnitZ, "fellfront" => Vector3.UnitZ, _ => default(Vector3) }; bool falls = blow != default; if (falls) length = name.StartsWith("fell") ? 170 : 90;
        var span = Environment.GetEnvironmentVariable("OATH_SPAN")?.Split(',').Select(int.Parse).ToArray(); int from = span?[0] ?? 0, to = span?[1] ?? length, count = int.TryParse(Environment.GetEnvironmentVariable("OATH_POSES"), out int n) ? n : 10;
        var start = self.Feet; bool travels = name is "walk" or "run" or "sprint" or "strafe" or "back" or "start" or "stop" or "guardwalk"; int next = 0;
        for (int t = 0; t <= to; t++)
        {
            if (t == 0 && name is "reel" or "crush" or "broken") { if (t == 0) self.Knock(world, name == "reel" ? Heft.Light : Heft.Heavy, -Vector3.UnitZ, Vector3.UnitX, name == "broken"); }
            if (t == 0 && falls) { if (name.StartsWith("fell")) self.Knock(world, Heft.Fell, blow, Vector3.UnitX); else self.Die(world, blow); }
            row?.Play(self, t); var push = name == "turn" ? new Intent(Face: new Vector3(-20, 0, -20)) : will; self.Step(world, push); if (t < from) continue;
            if (t < from + (to - from) * next / (float)Math.Max(1, count - 1) || next >= count) continue;
            next++; var place = self.PlacementAt(1) * Matrix4x4.CreateTranslation(travels ? -self.Feet : -start);
            foreach (var pose in Plain ? [Dummy.Model(!kind.Paired).CreatePose()] : Bodies.Of(kind, SkinningMode.Gpu, count <= 4)) { pose.SetLocal(self.Bones); _bodies.Add((pose, place, next - 1)); }
        }
        _wide = (count - 1) * _gap;
    }

    private sealed class Floor : Place { public override void Lay(Level level) => level.Box(-500, 500, -1, 0, -500, 500); public override void Draw(Scene scene, World world, in Sight sight) { } }

    private static EnvironmentMap? _room;
    public Scene Draw(float aspect)
    {
        var scene = new Scene { HdrExposure = .8f, ClearColor = new(.10f, .11f, .13f, 1) }; float width = _wide + 1.9f, height = width / aspect; const float Row = 2.25f;
        for (int row = 0; row < 2; row++)
        {
            // Every body turns on its own spot, because a row seen from the side would hide itself.
            var turn = Matrix4x4.CreateRotationY((Side + (row == 0 ? 28 : 90)) * PI / 180); float y = row == 0 ? Row : 0;
            foreach (var (pose, place, column) in _bodies) pose.AddTo(scene, place * turn * Matrix4x4.CreateTranslation(column * _gap, y, 0), Vector4.One);
            scene.Add(Box, Matrix4x4.CreateScale(60, .06f, 1.1f) * Matrix4x4.CreateTranslation(_wide / 2, y - .03f, 0), new(.24f, .24f, .26f, 1));
        }
        var middle = new Vector3(_wide / 2, Row * .98f, 0); var eye = middle + new Vector3(0, 1.6f, 30);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, middle, Vector3.UnitY) * Matrix4x4.CreateOrthographic(width, height, 1, 60);
        var sun = Vector3.Normalize(new(-.45f, .8f, .75f)); scene.Lighting = new(Lighting.DirectionalShadow(middle, sun, 24), new(eye, 0), new(sun, 1), default, default); scene.SunLight = new(1.5f, 1.42f, 1.3f); scene.Environment = new EnvironmentLighting(_room ??= Armoury.Room(), 0, 1);
        return scene;
    }
}
