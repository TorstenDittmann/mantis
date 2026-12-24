using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The flooded hold: Art/way.py with its water, its door and what floats in it. Nothing outside can be seen from here.</summary>
internal sealed class Below
{
    private readonly Mesh[] _hold = Models.Part("way", "hold"), _door = Models.Part("way", "door"), _wheel = Models.Part("way", "wheel"), _drum = Models.Part("way", "drum"), _carton = Models.Part("way", "carton");
    private readonly (string Material, Mesh Mesh)[] _lamps = [.. Models.Split("way", "hold-lamps").Select(p => (p.Material, Models.With(p.Mesh, Models.Shader("glow"))))];
    private readonly Mesh _water = Ocean.Grid(96, Models.Assets.Surface("bilge").CreateMaterial(new PbrMaterial(new(.02f, .03f, .028f, 1), 0, .1f)).With("chop", Ocean.Chop).With("foam", Ocean.Foam));

    /// <summary>How the water leans, along X and Z. It lags behind the ship.</summary>
    private static Vector2 Lean(in Ship ship) => new(Math.Clamp(-ship.BowUp * .8f, -.05f, .05f), Math.Clamp(-Sea.Sin(ship.Heel) * .8f, -.06f, .06f));

    /// <summary>The height of the water at a place, as Art/bilge.glsl draws it.</summary>
    private static float Water(float x, float z, float level, float front, Vector2 lean, float t)
    {
        float behind = x - front, back = 56 - front;
        return level + lean.X * (x - 40.5f) + lean.Y * z + .035f * Sin(x * 1.3f + t * 2.1f) + .03f * Sin(z * 1.7f - t * 2.6f + x * .4f)
            + (behind > -.9f ? .95f * Sea.Smooth(-.9f, .3f, behind) * Exp(-Max(behind, 0) / 2.6f) : 0) + (front < 28 ? .42f * Exp(-Abs(x - back) / 2.4f) * Sea.Smooth(6, 28, front) : 0);
    }

    public void Append(Scene scene, List<LocalLight> lamps, ProjectGame game, Matrix4x4 at, float clock, float blend, float power)
    {
        ref readonly var now = ref game.Now;
        float t = clock / 60;
        Instance[] here = [new(at, Vector4.One)];
        void Put(Mesh[] meshes, Matrix4x4 m)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m * at, Vector4.One)]));
        }
        foreach (var mesh in _hold) scene.Batches.Add(new(mesh, here));
        float level = Bilge.Level(now), front = Bilge.Surge(now, clock);
        var lean = Vector2.Lerp(Lean(game.Before.Ship), Lean(now.Ship), blend);
        scene.Batches.Add(new(_water, [new(CreateScale(25, 1, 18) * CreateTranslation(28, 0, -9) * at, new(front, level, lean.X, lean.Y))]) { Passes = RenderPass.Color });

        // The wheel turns until the bolts are free, and then the water pushes the door open.
        float turned = float.Lerp(game.Before.Door, now.Door, blend), open = now.DoorAt > 0 ? 2.05f * Sea.Smooth(0, 70, clock - now.DoorAt) : 0;
        var hinge = CreateRotationY(-open) * CreateTranslation(42, 0, 3.8f);
        Put(_door, hinge);
        Put(_wheel, CreateRotationX(turned * 9) * CreateTranslation(-.12f, 1.15f, -.82f) * hinge);

        // Drums and cartons drift, and every surge carries them a little way.
        for (int i = 0; i < 9; i++)
        {
            float a = Plan.Chance(i, 201), b = Plan.Chance(i, 202), c = Plan.Chance(i, 203);
            float x = i < 6 ? 33.4f + 7 * a : 44.4f + 7 * a, z = -6.2f + 11.5f * b, since = (x - front) / Bilge.Speed;
            x += 1.1f * Sin(t * .31f + 6 * a) - (since > 0 ? 1.7f * since * Exp(1 - since) : 0) * .8f;
            z += .8f * Sin(t * .27f + 6 * b);
            float water = Water(x, z, level, front, lean, t);
            bool drum = i % 3 != 2;
            var turn = drum ? CreateTranslation(0, -.44f, 0) * CreateRotationZ(PI / 2 + .15f * Sin(t * 1.3f + i)) * CreateRotationX(t * .2f + 5 * c) : CreateRotationX(.2f * Sin(t * 1.1f + i)) * CreateRotationZ(.2f * Sin(t * .9f + 2 * i));
            Put(drum ? _drum : _carton, turn * CreateRotationY(6 * c + .3f * Sin(t * .4f + i)) * CreateTranslation(x, water + (drum ? .03f : -.12f), z));
        }

        // Before the lightning the hold has light. After it red beacons turn, and only the lamps at the doors have a battery.
        Vector3 L(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), at);
        float beat = 1 - power;
        foreach (var (material, mesh) in _lamps) scene.Batches.Add(new(mesh, [new(at, material == "beacon" ? new(5 * beat + .02f, .16f * beat, .06f * beat, 1) : new(3.4f, 3.6f, 2.6f, 1))]));
        for (int i = 0; i < Route.Columns.Length; i += 2)
        {
            var c = Route.Columns[i];
            if (beat <= 0) break;
            float turn = t * 3.4f + i * 1.3f;
            lamps.Add(LocalLight.Spot(L(c.X - .34f, 2.85f, c.Z), new Vector3(1, .045f, .02f) * (95 * beat), 22, Vector3.TransformNormal(Vector3.Normalize(new(Cos(turn), -.10f, Sin(turn))), at), .25f, .62f, shadows: false) with { Scatter = 2.2f });
            lamps.Add(LocalLight.Point(L(c.X - .5f, 2.8f, c.Z), new Vector3(1, .05f, .02f) * (1.5f * beat), 9));
        }
        if (power > 0) foreach (float x in new[] { 33f, 39, 46, 50.5f }) lamps.Add(LocalLight.Point(L(x, 7.6f, 0), new Vector3(1, .82f, .58f) * (22 * power), 16));
        lamps.Add(LocalLight.Point(L(28.6f, 6.9f, -7.6f), new Vector3(1, .80f, .52f) * 3.2f, 8));
        lamps.Add(LocalLight.Point(L(41.6f, 3.0f, 3), new Vector3(.62f, 1, .55f) * (now.Door < 1 ? 5.5f : 2), 8));
        lamps.Add(LocalLight.Point(L(52.4f, 6.9f, 7.6f), new Vector3(.62f, 1, .55f) * 6, 11));
    }
}
