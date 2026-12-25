using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The helicopter of the coast guard, with its searchlight, its line and its basket.</summary>
internal sealed class Flight
{
    private readonly Mesh[] _body = [.. Models.Part("way", "heli"), .. Models.Part("way", "heli-glass")], _rotor = Models.Part("way", "rotor"), _tail = Models.Part("way", "tail"), _basket = Models.Part("way", "basket"), _case = Models.Part("way", "case");
    private readonly (string Material, Mesh Mesh)[] _lamps = [.. Models.Split("way", "heli-lamps").Select(p => (p.Material, Models.With(p.Mesh, Models.Shader("glow"))))];
    private readonly Mesh _line = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.05f, .05f, .05f, 1), .4f, .5f) };

    /// <summary>Where the helicopter is, and where it looks to.</summary>
    public readonly record struct Pose(Vector3 At, float Yaw, float Nose, float Bank)
    {
        public Matrix4x4 Matrix => CreateRotationX(Bank) * CreateRotationZ(Nose) * CreateRotationY(-Yaw) * CreateTranslation(At);
    }

    public static bool Here(in Crossing now) => now.CalmAt > 0;

    /// <param name="ship">Where the ship is in this picture.</param>
    public static Pose At(in Crossing now, float clock, Vector3 ship, Vector2 way)
    {
        float t = clock / 60;
        var hang = new Vector3(.5f * Sin(t * .7f), .5f * Sin(t * .9f + 1), .6f * Sin(t * .53f + 2));
        if (now.HomeAt > 0 && clock > now.HomeAt + Rescue.Island)
        {
            // Over the breakwaters to the town.
            float s = (clock - now.HomeAt - Rescue.Island) / 60, slow = Exp(-s / 10);
            return new(new Vector3(4640 - 520 * slow, 58 - 22 * (1 - slow), 24 - 112 * slow) + hang, .20f * slow, -.12f * slow, .05f * Sin(t * .6f));
        }
        Vector3 ahead = new(way.X, 0, way.Y), side = new(-way.Y, 0, way.X), over = ship with { Y = 0 } + ahead * 95.4f - side * .4f + new Vector3(0, 41, 0);
        float near = Sea.Smooth(0, Rescue.Arrives, clock - now.CalmAt), far = 1 - near;
        float gone = now.HomeAt > 0 ? Max(0, clock - now.HomeAt - Rescue.Leaves + 90) / 60 : 0, climb = gone * gone;
        var at = over + ahead * (430 * far + 3.1f * climb) + side * (170 * far * far - .9f * climb) + new Vector3(0, 46 * far + 1.1f * Min(climb, 40), 0) + hang;
        return new(at, Atan2(way.Y, way.X) + far * 2.6f, .10f * Sin(far * PI) - .14f * Clamp01(gone / 2), .16f * Sin(far * PI));
    }

    /// <summary>The hook at the end of the line.</summary>
    public static Vector3 Hook(in Crossing now, float clock, in Pose pose, Matrix4x4 ship)
    {
        var up = Vector3.Transform(new Vector3(.6f, .55f, 1.7f), pose.Matrix);
        float down = Sea.Smooth(now.CalmAt + Rescue.Arrives - 40, now.CalmAt + Rescue.Down, clock);
        if (now.HomeAt > 0) down *= 1 - Sea.Smooth(now.HomeAt + 50, now.HomeAt + Rescue.Leaves - 10, clock);
        var deck = Vector3.Transform(Route.Circle + new Vector3(.9f, 1.62f, .2f), ship);
        // It swings on its way.
        float t = clock / 60, swing = 2.4f * down * (1 - down);
        return Vector3.Lerp(up, deck, down) + new Vector3(swing * Sin(t * 1.9f), 0, swing * Sin(t * 1.4f + 1));
    }

    public void Append(Scene scene, List<LocalLight> lamps, ProjectGame game, Matrix4x4 ship, Vector2 way, float clock)
    {
        ref readonly var now = ref game.Now;
        if (!Here(now)) return;
        var pose = At(now, clock, ship.Translation, way);
        var at = pose.Matrix;
        float t = clock / 60;
        void Put(Mesh[] meshes, Matrix4x4 m)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m, Vector4.One)]) { Passes = RenderPass.Color });
        }
        Put(_body, at);
        Put(_rotor, CreateRotationY(t * 27) * CreateTranslation(-.6f, 2.35f, 0) * at);
        Put(_tail, CreateRotationZ(t * 61) * CreateTranslation(-9.4f, 1.9f, .30f) * at);
        bool blink = t % 1.1f < .12f;
        foreach (var (material, mesh) in _lamps) scene.Batches.Add(new(mesh, [new(at, material == "beacon" ? blink ? new(24, 1.2f, .5f, 1) : new(.2f, .01f, .01f, 1) : new(40, 38, 33, 1))]) { Passes = RenderPass.Color });
        if (blink) lamps.Add(LocalLight.Point(Vector3.Transform(new Vector3(-6, 3.4f, 0), at), new Vector3(1, .06f, .03f) * 60, 30));
        var hook = Hook(now, clock, pose, ship);
        var up = Vector3.Transform(new Vector3(.6f, .85f, 1.7f), at);
        var lamp = Vector3.Transform(new Vector3(2.6f, -1.6f, .35f), at);
        bool island = now.HomeAt > 0 && clock > now.HomeAt + Rescue.Island;
        // Its light follows the basket. On the way to the island it looks ahead.
        var aim = island ? at.Translation + new Vector3(90, -36, 0) : Vector3.Lerp(Vector3.Transform(Route.Circle, ship), hook, .3f);
        if (now.HomeAt > 0 && !island) aim = Vector3.Lerp(aim, lamp + new Vector3(way.X * 60, -40, way.Y * 60), Sea.Smooth(Rescue.Leaves - 60, Rescue.Leaves + 60, clock - now.HomeAt));
        lamps.Add(LocalLight.Spot(lamp, new Vector3(.92f, .96f, 1) * 2300, 170, Vector3.Normalize(aim - lamp), .085f, .15f, shadows: true) with { Scatter = 2.6f });
        lamps.Add(LocalLight.Point(Vector3.Transform(new Vector3(.4f, .2f, 1.5f), at), new Vector3(1, .72f, .40f) * 5, 9));
        // Lamps on the skids light the crew's side of the machine and its belly.
        foreach (int side in new[] { -1, 1 }) lamps.Add(LocalLight.Point(Vector3.Transform(new Vector3(-.8f, -.4f, 3.6f * side), at), new Vector3(1, .93f, .80f) * 26, 13));
        if (island) return;
        // The basket hangs on a steel line.
        var wire = hook - up;
        float length = wire.Length();
        if (length > 2)
        {
            var z = wire / length;
            var x = Vector3.Normalize(Vector3.Cross(z, Vector3.UnitX));
            var y = Vector3.Cross(z, x);
            const float Wide = .022f;
            var middle = (hook + up) / 2;
            scene.Batches.Add(new(_line, [new(new(x.X * Wide, x.Y * Wide, x.Z * Wide, 0, y.X * Wide, y.Y * Wide, y.Z * Wide, 0, wire.X, wire.Y, wire.Z, 0, middle.X, middle.Y, middle.Z, 1), Vector4.One)]) { Passes = RenderPass.Color });
        }
        var hang = CreateRotationY(.4f + .25f * Sin(t * .5f)) * CreateTranslation(hook);
        Put(_basket, hang);
        if (now.HomeAt > 0) Put(_case, CreateTranslation(0, -1.06f, 0) * hang);
    }

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);
}
