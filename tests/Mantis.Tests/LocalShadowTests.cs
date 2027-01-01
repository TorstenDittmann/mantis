using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LocalShadowTests
{
    private static Scene View(Vector3 eye, Vector3 target, params LocalLight[] lights) => new()
    {
        ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1.1f, 16f / 9, .1f, 300),
        Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Vector3.UnitY, 1), default, default),
        LocalLights = lights
    };

    private static LocalLight Lamp(float x, float z, float power = 1, float range = 6) =>
        LocalLight.Point(new(x, 2, z), new(power), range, shadows: true);

    private static LocalLight Torch(float x, float z, float power = 1) =>
        LocalLight.Spot(new(x, 4, z), new(power), 8, -Vector3.UnitY, .3f, .6f, shadows: true);

    [Fact]
    public void TheBudgetGoesToTheLightsThatMatterMostOnScreen()
    {
        var eye = new Vector3(0, 3, 14);
        var buffer = new LocalLightBuffer();
        // Of equal lights the nearest wins, and a much brighter one beats it.
        var scene = View(eye, new(0, 2, 0), Lamp(3, -30), Lamp(-1, 2), Torch(0, 0), Lamp(0, 12) with { Shadows = false });
        foreach (var (budget, faces, dropped, shown) in new[]
            { (24, 13, 0, new[] { 0, 1, 2 }), (7, 7, 1, [1, 2]), (1, 1, 2, [2]), (0, 0, 3, []) })
        {
            scene.LocalShadowBudget = budget;
            RenderGraph.ForScene(scene);
            buffer.Update(scene);
            Assert.Equal(faces, buffer.ShadowFaces);
            Assert.Equal(dropped, buffer.ShadowsDropped);
            Assert.Equal(shown, Enumerable.Range(0, 4).Where(i => buffer.ShadowStrength(i) > 0));
        }
        scene.LocalShadowBudget = 6;
        scene.LocalLights = [Lamp(3, -30, 5000), Lamp(-1, 2)];
        buffer.Update(scene);
        Assert.True(buffer.ShadowStrength(0) > 0 && buffer.ShadowStrength(1) == 0);
        // A nearer light behind the camera neither wins nor counts as dropped, and takes no tiles when all fit.
        scene.LocalLights = [Lamp(0, 36), Lamp(3, -10)];
        foreach (int budget in new[] { 6, 12 })
        {
            scene.LocalShadowBudget = budget;
            buffer.Update(scene);
            Assert.Equal((0f, 1f, 6, 0), (buffer.ShadowStrength(0), buffer.ShadowStrength(1), buffer.ShadowFaces, buffer.ShadowsDropped));
        }

        scene.LocalShadowBudget = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        scene.LocalShadowBudget = 24;
        foreach (int size in new[] { 0, 128, 256, 512 }) { scene.LocalShadowSize = size; RenderGraph.ForScene(scene); }
        foreach (int size in new[] { -1, 64, 300, 1024 })
        {
            scene.LocalShadowSize = size;
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
        scene.LocalShadowSize = 0;
        // More than the atlas can hold is the same as all of it.
        scene.LocalShadowBudget = int.MaxValue;
        scene.LocalLights = [.. Enumerable.Range(0, 40).Select(i => Lamp(i % 5 - 2, -2 * i))];
        buffer.Update(scene);
        Assert.Equal(LocalLightBuffer.MaxRows, buffer.ShadowRows);
        Assert.InRange(buffer.ShadowFaces, 1, LocalLight.ShadowFaceLimit);
    }

    [Fact]
    public void EachShadowFadesAgainstTheFirstRequestItCannotFitBeside()
    {
        LocalLight[] lights = [Lamp(0, -5), Lamp(0, -5), Torch(1, 3), Torch(1, 3), Lamp(0, 26, 1000),
            LocalLight.Area(new(1, 2, 4), new(3), 6, -Vector3.UnitY, 2, 1, shadows: true),
            Torch(-1, -6), Lamp(0, -7), Torch(0, -9), Lamp(0, 0, 0)];
        var scene = View(new(0, 3, 14), new(0, 2, 0), lights);
        var slots = new LocalShadowSlots();
        var ranked = lights.Select((light, i) =>
        {
            float score = LocalShadowSlots.Score(scene, light, out bool seen);
            return (i, score, seen, cost: light.IsSpot ? 1 : 6);
        }).Where(x => x.score > 0).OrderByDescending(x => x.score).ToArray();
        for (int budget = 0; budget <= ranked.Sum(x => x.cost); budget++)
        {
            scene.LocalShadowBudget = budget;
            slots.Update(scene);
            var expected = new float[lights.Length];
            foreach (var item in ranked.Where(x => x.seen))
            {
                // Count the faces ahead of this light, then fill the remaining space with competitors.
                int remaining = budget - item.cost;
                if (remaining < 0) continue;
                float strength = 1;
                foreach (var other in ranked)
                {
                    if (other.i == item.i) continue;
                    if ((remaining -= other.cost) >= 0) continue;
                    strength = other.score >= item.score ? 0 : ScreenWeight.Fade(-item.score, -other.score);
                    break;
                }
                if (strength > 1e-3f) expected[item.i] = strength;
            }
            Assert.Equal(expected, Enumerable.Range(0, lights.Length).Select(slots.Strength));
        }
    }

    // Walk and turn along a street of mixed lights. No shadow may jump, and the choice must not remember the way here.
    [Theory]
    [InlineData(12)]
    [InlineData(25)]
    [InlineData(48)]
    public void ShadowsFadeWithoutJumpsAndASeekShowsTheSame(int budget)
    {
        var lights = Enumerable.Range(0, 30).Select(i =>
            i % 3 == 0 ? Torch(i % 2 * 8 - 4, -4 * i, 2 + i % 7) : Lamp(i % 2 * 8 - 4, -4 * i, 1 + i % 5)).ToArray();
        var buffer = new LocalLightBuffer();
        var last = new float[lights.Length];
        float largest = 0;
        int changes = 0;
        for (int step = 0; step < 4000; step++)
        {
            float t = step / 4000f, turn = MathF.Sin(t * 20) * 2.5f;
            var eye = new Vector3(MathF.Sin(t * 9) * 3, 2, 10 - 120 * t);
            var scene = View(eye, eye + new Vector3(MathF.Sin(turn), 0, -MathF.Cos(turn)), lights);
            scene.LocalShadowBudget = budget;
            buffer.Update(scene);
            Assert.InRange(buffer.ShadowFaces, 0, budget);
            Assert.Equal(buffer.ShadowFaces, buffer.Tiles[..buffer.ShadowFaces].Distinct().Count());
            var now = Enumerable.Range(0, lights.Length).Select(buffer.ShadowStrength).ToArray();
            // A light outside the view has no shadow to jump.
            // The turn reaches 43 degrees a second, and a full fade then takes several frames.
            for (int i = 0; step > 0 && i < now.Length; i++)
                if (Reaches(scene, lights[i])) largest = MathF.Max(largest, MathF.Abs(now[i] - last[i]));
            if (!now.Select(s => s > 0).SequenceEqual(last.Select(s => s > 0))) changes++;
            last = now;
            if (step % 97 != 0) continue;
            var seek = new LocalLightBuffer();
            seek.Update(scene);
            Assert.Equal(now, Enumerable.Range(0, lights.Length).Select(seek.ShadowStrength));
        }
        Assert.True(changes > 10, $"{changes} changes");
        Assert.True(largest < .25f, $"A shadow jumped by {largest}.");

        static bool Reaches(Scene scene, in LocalLight light)
        {
            // A box inside the light's sphere.
            float inner = light.Range * .57f;
            return Geometry.Visible(light.Position - new Vector3(inner), light.Position + new Vector3(inner), scene.ViewProjection);
        }
    }

    [Fact]
    public void AStillLightKeepsItsTilesWhileOthersComeAndGo()
    {
        var random = new Random(5);
        var buffer = new LocalLightBuffer();
        var still = Torch(0, 5, 50);
        int home = -1, moves = 0;
        for (int step = 0; step < 500; step++)
        {
            var others = Enumerable.Range(0, random.Next(0, 12)).Select(i => random.Next(2) == 0
                ? Lamp(random.Next(-6, 6), random.Next(-20, 5)) : Torch(random.Next(-6, 6), random.Next(-20, 5)));
            var scene = View(new(0, 3, 14), new(0, 2, 0), [still, .. others]);
            scene.LocalShadowBudget = 30;
            buffer.Update(scene);
            Assert.Equal(1, buffer.ShadowStrength(0));
            Assert.Equal(5, buffer.ShadowRows);
            Assert.Equal(buffer.ShadowFaces, buffer.Tiles[..buffer.ShadowFaces].Distinct().Count());
            Assert.All(buffer.Tiles[..buffer.ShadowFaces], tile => Assert.InRange(tile, 0, 29));
            if (home >= 0 && buffer.Tiles[0] != home) moves++;
            home = buffer.Tiles[0];
        }
        // It moves only when lone spotlights leave no whole row for a point light.
        Assert.InRange(moves, 0, 250);
    }

    [Fact]
    public void ACameraViewReadsTheMainCamerasShadows()
    {
        var scene = View(new(0, 3, 14), new(0, 2, 0), Lamp(0, 0), Lamp(0, 60));
        var main = new LocalLightBuffer();
        main.Update(scene);
        Assert.Equal((1f, 0f), (main.ShadowStrength(0), main.ShadowStrength(1)));
        // A light only the second camera sees asks too.
        var back = Matrix4x4.CreateLookAt(new(0, 3, 40), new(0, 2, 60), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 100);
        scene.Views.Add(new CameraView(new RenderTexture(64, 64), back, new(0, 3, 40)));
        main.Update(scene);
        Assert.Equal(12, main.ShadowFaces);
        var view = new LocalLightBuffer(main);
        view.Update(scene, back, new(0, 3, 40));
        Assert.Equal(12, view.ShadowFaces);
        Assert.Equal(main.Texels[..(16 * 2 + 16 * 24)], view.Texels[..(16 * 2 + 16 * 24)]);
    }
}
