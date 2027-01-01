using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ParticleTests
{
    [Fact]
    public void SparsePuffsClearSortedSlotsAfterWrapAndRewind()
    {
        var effect = new ParticleEffect { Capacity = 64, Rate = 32, Lifetime = 4, Look = ParticleLook.Puff };
        var emitter = new ParticleEmitter(effect, 7, Vector3.Zero, 0);
        foreach (float time in new[] { 3f, .125f, .25f, 2f })
        {
            emitter.Advance(time);
            var scene = new Scene { Lighting = new Lighting() };
            emitter.Draw(scene);
            var batch = Assert.Single(scene.Batches);
            int alive = Math.Min(64, (int)(time * 32));
            Assert.Equal(alive, emitter.Alive(time));
            Assert.Equal(alive, emitter.Particles(time).Count());
            Assert.All(batch.Instances.Take(alive), instance => Assert.NotEqual(default, instance));
            Assert.All(batch.Instances.Skip(alive), instance => Assert.Equal(default, instance));
            Assert.All(batch.Data!.Skip(alive), value => Assert.Equal(Vector4.Zero, value));
        }
    }

    private static readonly ParticleEffect Sparks = new()
    {
        Capacity = 512, Rate = 200, Duration = 1, Bursts = [new(0, 64)], Lifetime = new(.6f, 1.2f),
        Shape = ParticleShape.Sphere, ShapeSize = new(.2f), Direction = Vector3.UnitY, Spread = .7f, Speed = new(2, 5),
        Gravity = new(0, -9.81f, 0), Drag = .8f, Size = new(.05f, .1f), SizeCurve = ParticleCurve.Line(1, .4f),
        Opacity = new(1, 1, .6f, 0), StartColor = new(4, 2.5f, 1), EndColor = new(.8f, .1f, 0), Stretch = .02f,
        Collision = ParticleCollision.Floor(0, .4f, .3f)
    };

    private static readonly ParticleEffect Smoke = new()
    {
        Capacity = 128, Rate = 40, Lifetime = new(2, 3), Shape = ParticleShape.Disc, ShapeSize = new(.5f, 0, 0),
        Speed = new(.5f, 1), Gravity = new(0, .4f, 0), Drag = 1.5f, Size = new(.6f, 1), SizeCurve = new(.4f, .9f, 1.3f, 1.6f),
        Opacity = new(0, .5f, .3f, 0), StartColor = new(.3f), EndColor = new(.6f), Look = ParticleLook.Lit, SoftDistance = .5f
    };

    [Fact]
    public void TheSameSeedSpawnsTheSameParticlesWhateverTheStepSize()
    {
        var a = new ParticleEmitter(Sparks, 7, new(1, .5f, 2), 10);
        var b = new ParticleEmitter(Sparks, 7, new(1, .5f, 2), 10);
        var c = new ParticleEmitter(Sparks, 8, new(1, .5f, 2), 10);
        for (int i = 1; i <= 60; i++) a.Advance(10 + i / 60f);
        b.Advance(11);
        c.Advance(11);
        // 64 burst particles and 200 per second for one second. Particles that died before an Advance never enter the pool.
        Assert.Equal(64 + 200, a.Spawned);
        Assert.True(b.Spawned < a.Spawned);
        static (float, Vector3)[] Live(ParticleEmitter e, float t) =>
            [.. e.Particles(t).Select(p => (p.Age, p.Position)).OrderBy(p => p.Age).ThenBy(p => p.Position.X)];
        for (float t = 11; t < 12.3f; t += .1f)
        {
            Assert.Equal(Live(a, t), Live(b, t));
            Assert.NotEqual(Live(a, t).Length == 0 ? [(0f, Vector3.One)] : Live(a, t), Live(c, t));
        }
        Assert.Equal(a.Alive(11), b.Alive(11));
    }

    [Fact]
    public void SeekingBackRebuildsAStationaryEmitterExactly()
    {
        var emitter = new ParticleEmitter(Smoke, 3, Vector3.Zero, 0);
        emitter.Advance(5);
        var first = emitter.Batch.Instances.ToArray();
        emitter.Advance(9);
        emitter.Advance(5);
        Assert.Equal(first, emitter.Batch.Instances);
    }

    [Fact]
    public void ThePoolIsBoundedAndReplacesTheOldestParticle()
    {
        var effect = Smoke with { Capacity = 16, Rate = 100, Lifetime = 1 };
        var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
        emitter.Advance(.5f);
        Assert.Equal(16, emitter.Capacity);
        Assert.Equal(16, emitter.Alive(.5f));
        Assert.Equal(50, emitter.Spawned);
        Assert.Equal(34, emitter.Overwritten);
        // Every live particle is one of the 16 newest.
        foreach (var instance in emitter.Batch.Instances) Assert.True(instance.Model.M14 > .5f - 16 / 100f - 1e-4f);
    }

    [Fact]
    public void EmittersFinishAfterTheirLastParticleDies()
    {
        var emitter = new ParticleEmitter(Sparks with { Collision = null }, 2, Vector3.Zero, 0);
        emitter.Advance(.5f);
        Assert.False(emitter.Finished(.5f));
        emitter.Advance(1.1f);
        float last = emitter.Batch.Instances.Max(i => i.Model.M14 + i.Model.M24);
        Assert.InRange(last, 1.5f, 2.2f);
        Assert.False(emitter.Finished(last - .01f));
        emitter.Advance(last + .01f);
        Assert.True(emitter.Finished(last + .01f));
        Assert.Equal(0, emitter.Alive(last + .01f));
        var scene = new Scene();
        emitter.Draw(scene);
        Assert.Empty(scene.Batches);

        var endless = new ParticleEmitter(Smoke, 2, Vector3.Zero, 0);
        endless.Advance(30);
        Assert.False(endless.Finished(100));
        endless.Stop(30);
        Assert.False(endless.Finished(30));
        Assert.True(endless.Finished(33.01f));
    }

    [Fact]
    public void TheCpuSampleMatchesTheClosedFormAndStaysAboveTheFloor()
    {
        var effect = Sparks with { Rate = 0, Bursts = [new(0, 200)], Lifetime = 3, Drag = .5f };
        var emitter = new ParticleEmitter(effect, 11, new(0, 1, 0), 0) { Wind = new(2, 0, 0) };
        emitter.Advance(0);
        int bounced = 0;
        for (int slot = 0; slot < 200; slot++)
        {
            var m = emitter.Batch.Instances[slot].Model;
            if (m.M34 < m.M24) bounced++;
            for (float t = 0; t < 3; t += .05f)
            {
                var sample = emitter.Sample(slot, t)!.Value;
                Assert.True(sample.Position.Y >= -1e-3f, $"slot {slot} at {t}: {sample.Position}");
                Assert.InRange(sample.Opacity, 0, 1);
                // Before the contact the position is the drag integral of the launch.
                if (t < m.M34)
                {
                    var (e, f) = ParticleEmitter.DragFactors(.5f, t);
                    var expected = new Vector3(m.M11, m.M12, m.M13) + new Vector3(m.M21, m.M22, m.M23) * e
                        + (effect.Gravity + .5f * new Vector3(2, 0, 0)) * f;
                    Assert.True(Vector3.Distance(expected, sample.Position) < 1e-4f, $"{expected} {sample.Position}");
                }
            }
        }
        Assert.True(bounced > 150, $"{bounced} of 200 particles bounced");
        // Drag pulls particles downwind.
        var late = emitter.Particles(2.5f).ToArray();
        Assert.True(late.Average(p => p.Position.X) > .3f);
    }

    [Fact]
    public void KilledParticlesDieAtTheirFirstContact()
    {
        var effect = Sparks with { Rate = 0, Bursts = [new(0, 100)], Lifetime = 4, Collision = new(Vector3.UnitY, 0, Kill: true) };
        var emitter = new ParticleEmitter(effect, 5, new(0, 1, 0), 0);
        emitter.Advance(0);
        Assert.Equal(0, emitter.Alive(3.9f));
        for (int slot = 0; slot < 100; slot++)
        {
            var m = emitter.Batch.Instances[slot].Model;
            Assert.True(m.M24 < 4 && m.M34 == m.M24);
            Assert.True(emitter.Sample(slot, m.M24 * .99f)!.Value.Position.Y > -1e-3f);
        }
    }

    [Fact]
    public void BoundsHoldEveryParticleQuadForItsWholeLife()
    {
        var emitter = new ParticleEmitter(Sparks with { Drag = 1.3f }, 9, new(0, .2f, 0), 0) { Wind = new(-1, 0, 3) };
        for (float t = 0; t < 2.5f; t += 1 / 30f)
        {
            emitter.Advance(t);
            var bounds = emitter.Batch.Bounds!.Value;
            foreach (var p in emitter.Particles(t))
            {
                float reach = p.Size * 2.5f;
                Assert.True(p.Position.X - reach >= bounds.Min.X && p.Position.X + reach <= bounds.Max.X &&
                    p.Position.Y - reach >= bounds.Min.Y && p.Position.Y + reach <= bounds.Max.Y &&
                    p.Position.Z - reach >= bounds.Min.Z && p.Position.Z + reach <= bounds.Max.Z, $"{t}: {p} {bounds}");
            }
        }
    }

    [Fact]
    public void DetailKeepsASubsetAndRaisesOpacity()
    {
        var full = new ParticleEmitter(Smoke, 4, Vector3.Zero, 0);
        var thin = new ParticleEmitter(Smoke, 4, Vector3.Zero, 0, detail: .25f);
        full.Advance(2);
        thin.Advance(2);
        Assert.InRange(thin.Spawned, full.Spawned * .15, full.Spawned * .35);
        var kept = full.Batch.Instances.Where(i => i.Model.M24 > 0).Select(i => i.Model.M14).ToHashSet();
        foreach (var instance in thin.Batch.Instances.Where(i => i.Model.M24 > 0)) Assert.Contains(instance.Model.M14, kept);
        var a = full.Particles(1.9f).First(p => thin.Particles(1.9f).Any(q => q.Age == p.Age));
        var b = thin.Particles(1.9f).First(q => q.Age == a.Age);
        Assert.Equal(a.Position, b.Position);
        Assert.True(b.Opacity > a.Opacity || a.Opacity == 0);
    }

    [Fact]
    public void DetailShrinksThePoolAndTheSetReservesTheSmallerPool()
    {
        Assert.Equal(64, ParticleEmitter.CapacityFor(Smoke with { Capacity = 256 }, .25f));
        Assert.Equal(1, ParticleEmitter.CapacityFor(Smoke with { Capacity = 3 }, .01f));
        Assert.Equal(256, ParticleEmitter.CapacityFor(Smoke with { Capacity = 256 }, 1));
        var set = new ParticleSet(budget: 100) { Detail = .25f };
        for (int i = 0; i < 4; i++) Assert.NotNull(set.Start(Smoke with { Capacity = 100 }, (uint)i, Vector3.Zero, 0));
        Assert.Equal(100, set.Reserved);
        Assert.Null(set.Start(Smoke with { Capacity = 100 }, 9, Vector3.Zero, 0));
        Assert.Equal(25, set.Emitters[0].Capacity);
        Assert.Throws<ArgumentOutOfRangeException>(() => set.Detail = 0);
    }

    [Fact]
    public void AMovingEmitterLeavesAnEvenTrail()
    {
        var effect = Smoke with { Speed = 0, Shape = ParticleShape.Point, Rate = 100, Gravity = Vector3.Zero, Drag = 0 };
        var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
        emitter.Position = new(10, 0, 0);
        emitter.Advance(1);
        var xs = emitter.Particles(1).Select(p => p.Position.X).Order().ToArray();
        Assert.Equal(100, xs.Length);
        for (int i = 1; i < xs.Length; i++) Assert.InRange(xs[i] - xs[i - 1], .09f, .11f);
    }

    [Fact]
    public void CurvesAndColorsMatchTheirKeys()
    {
        var curve = new ParticleCurve(0, 3, 6, 3);
        Assert.Equal(0, curve.Evaluate(0));
        Assert.Equal(1.5f, curve.Evaluate(1 / 6f), 5);
        Assert.Equal(6, curve.Evaluate(2 / 3f), 5);
        Assert.Equal(3, curve.Evaluate(1));
        Assert.Equal(3, curve.Evaluate(2));
        foreach (var color in new[] { Vector3.Zero, Vector3.One, new(16, .5f, 4), new(.01f, .2f, 9) })
        {
            var back = ParticleEmitter.UnpackColor(ParticleEmitter.PackColor(color));
            Assert.True(Vector3.Distance(back, color) < .02f + .01f * color.Length(), $"{color} {back}");
        }
    }

    [Fact]
    public void EffectsRoundTripThroughJsonAndNameBadSettings()
    {
        Assert.Equal(Sparks, ParticleEffect.Parse(Sparks.ToJson()));
        Assert.Equal(Smoke, ParticleEffect.Parse(Smoke.ToJson()));
        var data = ParticleEffect.Parse("""
            { "capacity": 64, "bursts": [{ "time": 0, "count": 32 }], "lifetime": [1, 2], "shape": "box",
              "shapeSize": 0.5, "speed": 2, "opacity": [1, 0], "look": "accumulate",
              "collision": { "normal": [0, 1, 0], "offset": -1, "kill": true }, "license": "test" }
            """);
        Assert.Equal(ParticleLook.Accumulate, data.Look);
        Assert.Equal(new Vector3(.5f), data.ShapeSize);
        Assert.Equal(ParticleCurve.Line(1, 0), data.Opacity);
        Assert.True(data.Collision!.Value.Kill);
        Assert.Contains("Unknown particle setting 'colour'", Assert.Throws<InvalidDataException>(() =>
            ParticleEffect.Parse("""{ "rate": 1, "colour": 1 }""")).Message);
        Assert.Contains("Capacity", Assert.Throws<InvalidDataException>(() =>
            ParticleEffect.Parse("""{ "rate": 1, "capacity": 0 }""")).Message);
        Assert.Contains("glow, lit, accumulate", Assert.Throws<InvalidDataException>(() =>
            ParticleEffect.Parse("""{ "rate": 1, "look": "fire" }""")).Message);
        Assert.Contains("rate or at least one burst", Assert.Throws<InvalidDataException>(() =>
            ParticleEffect.Parse("""{ "lifetime": 1 }""")).Message);
        Assert.Throws<ArgumentException>(() => (Sparks with { EndColor = new(17) }).Validate());
        Assert.Throws<ArgumentException>(() => (Sparks with { Collision = new(new(0, 2, 0), 0) }).Validate());
    }

    [Fact]
    public void TheEmbeddedProgramDeclaresItsParametersAndEveryVertexProgram()
    {
        var shader = ParticleEmitter.Shader;
        Assert.Equal(["drift", "ground", "grow", "wane"], shader.Parameters);
        Assert.NotNull(shader.Vertex);
        Assert.Contains("fn main(", shader.Vertex!.Accumulate);
        var emitter = new ParticleEmitter(Smoke, 1, Vector3.Zero, 0, detail: .5f);
        emitter.Advance(1);
        var batch = emitter.Batch;
        Assert.Equal(RenderPass.Transparent, batch.Passes);
        Assert.Equal(.5f, batch.SoftDistance);
        var material = batch.Mesh.Shading!;
        Assert.Equal(new Vector4(1.5f, 2, 0, 1), material["drift"]);
        Assert.Equal(Smoke.SizeCurve.Keys, material["grow"]);
        Assert.Equal(Vector4.Zero, material["ground"]);
        var sparks = new ParticleEmitter(Sparks, 1, Vector3.Zero, 0);
        Assert.Equal(new Vector4(0, 1, 0, 0), sparks.Batch.Mesh.Shading!["ground"]);
        Assert.Equal(RenderPass.Accumulate, new ParticleEmitter(Smoke with { Look = ParticleLook.Accumulate }, 1, Vector3.Zero, 0).Batch.Passes);
    }

    [Fact]
    public void ASetRefusesEmittersOverBudgetAndReusesFinishedPools()
    {
        var burst = Sparks with { Capacity = 100, Rate = 0, Bursts = [new(0, 50)], Lifetime = .5f, Collision = null };
        var set = new ParticleSet(budget: 350);
        for (int i = 0; i < 4; i++) set.Start(burst, (uint)i, new(i, 0, 0), 0);
        Assert.Equal(3, set.Emitters.Count);
        Assert.Equal(1, set.Rejected);
        Assert.Equal(300, set.Reserved);
        set.Advance(.25f);
        Assert.Equal(150, set.Alive(.25f));
        var scene = new Scene();
        set.Draw(scene);
        Assert.Equal(3, scene.Batches.Count);
        set.Advance(.6f);
        Assert.Empty(set.Emitters);
        Assert.Equal(0, set.Reserved);
        Assert.Equal(3, set.Released);
        Assert.Equal(300, set.Pooled);
        // A new emitter takes a pool back, cleared.
        var again = set.Start(burst, 9, Vector3.Zero, 1)!;
        Assert.Equal(1, set.Reused);
        Assert.Equal(200, set.Pooled);
        Assert.All(again.Batch.Instances, instance => Assert.Equal(default, instance));
        again.Advance(1);
        Assert.Equal(50, again.Alive(1));
    }

    [Fact]
    public void HostsTestTheBatchBoundsInsteadOfTheInstanceTransforms()
    {
        var emitter = new ParticleEmitter(Smoke, 2, new(0, 0, -5), 0);
        emitter.Advance(1);
        var bounds = emitter.Batch.Bounds!.Value;
        var camera = Matrix4x4.CreateLookAt(new(0, 1, 3), new(0, 1, -5), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100);
        var away = Matrix4x4.CreateLookAt(new(0, 1, 3), new(0, 1, 10), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100);
        Assert.True(Geometry.Visible(bounds.Min, bounds.Max, camera));
        Assert.False(Geometry.Visible(bounds.Min, bounds.Max, away));
    }

    [Fact]
    public void PrepareCopiesParticleEffectsIntoTheManifest()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-particles-");
        try
        {
            dir.CreateSubdirectory("Art");
            File.WriteAllText(Path.Combine(dir.FullName, "Game.csproj"), "<Project/>");
            File.WriteAllText(Path.Combine(dir.FullName, "Art", "prepare.json"),
                """{ "particles": { "smoke": "smoke.json" }, "license": "test" }""");
            File.WriteAllText(Path.Combine(dir.FullName, "Art", "smoke.json"), Smoke.ToJson());
            using var output = new StringWriter();
            using var error = new StringWriter();
            Assert.True(Command.Execute(["prepare", "--project", dir.FullName], output, error) == 0, $"{output} {error}");
            Assert.Equal(1, (int)JsonNode.Parse(output.ToString())!["particles"]!);
            string Assets(string path) => Path.Combine(dir.FullName, "Assets", path);
            using var manifest = File.OpenRead(Assets("manifest.json"));
            var assets = Game.Assets.Load(manifest, path => File.OpenRead(Assets(path)));
            Assert.Equal(Smoke, assets.Particles("smoke"));
            Assert.Contains(assets.Metadata, m => m.Kind == "particles" && m.Id == "smoke");

            File.WriteAllText(Path.Combine(dir.FullName, "Art", "smoke.json"), """{ "rate": 1, "look": "fire" }""");
            using var failure = new StringWriter();
            Assert.NotEqual(0, Command.Execute(["prepare", "--project", dir.FullName], new StringWriter(), failure));
            Assert.Contains("glow, lit, accumulate", failure.ToString());
        }
        finally { dir.Delete(recursive: true); }
    }
}
