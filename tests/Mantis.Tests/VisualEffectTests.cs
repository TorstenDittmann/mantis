using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class VisualEffectTests
{
    private static readonly Vector3 Eye = new(0, 1.7f, 6);

    private static Scene View(Vector3 eye) => new()
    {
        ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100),
        Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default)
    };

    private static ImpactEvent Hit(ulong id, float time) => new(id, time, new(1, 0, 0), Vector3.UnitY, Seed: (uint)id);

    [Theory]
    [InlineData(.01f)]
    [InlineData(.25f)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(100)]
    public void EveryEffectOfTheLibraryIsValidAtEverySize(float size)
    {
        EffectLibrary.Fire(size).Validate();
        EffectLibrary.Fire(size, shadows: true).Brighten(3).Validate();
        EffectLibrary.Smoke(size, 0).Validate();
        EffectLibrary.Smoke(size, 1).Validate();
        foreach (float? floor in (float?[])[null, 0, -12.5f])
        {
            EffectLibrary.Explosion(size, floor).Validate();
            EffectLibrary.Explosion(size, floor).Brighten(20).Validate();
            EffectLibrary.Sparks(size, floor).Validate();
            EffectLibrary.Dust(size, floor: floor).Validate();
        }
        foreach (var effect in (ParticleEffect[])[EffectLibrary.Flames(size), EffectLibrary.Embers(size), EffectLibrary.Haze(size),
            EffectLibrary.Motes(new(size)), EffectLibrary.Ash(new(size), 1)])
        {
            effect.Validate();
            Assert.Equal(effect, ParticleEffect.Parse(effect.ToJson()));
        }
    }

    [Fact]
    public void BadSizesAndShadesAreRejected()
    {
        foreach (float size in (float[])[0, -1, 101, float.NaN])
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EffectLibrary.Fire(size));
            Assert.Throws<ArgumentOutOfRangeException>(() => EffectLibrary.Explosion(size));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => EffectLibrary.Smoke(1, 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => EffectLibrary.Haze().Brighten(-1));
        Assert.Throws<ArgumentException>(() => new VisualEffect().Validate());
        var fire = EffectLibrary.Fire();
        Assert.Throws<ArgumentException>(() => (fire with { Light = fire.Light! with { Flicker = 2 } }).Validate());
        Assert.Throws<ArgumentException>(() => (fire with { Layers = [new(EffectLibrary.Haze(), Delay: -1)] }).Validate());
    }

    [Fact]
    public void SustainedEffectsNeverReplaceALivingParticle()
    {
        // A pool that is too small cuts particles off while they still show.
        foreach (var effect in (ParticleEffect[])[.. EffectLibrary.Fire().Layers.Select(l => l.Effect), EffectLibrary.Smoke().Layers[0].Effect,
            EffectLibrary.Motes(new(4)), EffectLibrary.Ash(new(4))])
            Assert.True(effect.Rate * effect.MaxLifetime <= effect.Capacity, $"{effect.Rate} per second for {effect.MaxLifetime} s in {effect.Capacity} slots");
    }

    [Fact]
    public void PuffSettingsRoundTripAndBadOnesAreNamed()
    {
        var effect = new ParticleEffect
        {
            Rate = 1, Look = ParticleLook.Puff, Heat = new(1, .5f, .25f, 0), HeatColor = new(4, 3, 2), Erosion = .3f, Billows = 3, Translucency = .9f
        };
        Assert.Equal(effect, ParticleEffect.Parse(effect.ToJson()));
        Assert.NotEqual(effect, effect with { Heat = 1 });
        // Effects that use none of the settings keep the file they had.
        Assert.DoesNotContain("erosion", new ParticleEffect { Rate = 1 }.ToJson());
        void Bad(ParticleEffect bad, string name) => Assert.Equal(name, Assert.Throws<ArgumentException>(bad.Validate).ParamName);
        Bad(effect with { Heat = 1.5f }, nameof(ParticleEffect.Heat));
        Bad(effect with { HeatColor = new(-1, 0, 0) }, nameof(ParticleEffect.HeatColor));
        Bad(effect with { Erosion = 2 }, nameof(ParticleEffect.Erosion));
        Bad(effect with { Billows = 0 }, nameof(ParticleEffect.Billows));
        Bad(effect with { Translucency = float.NaN }, nameof(ParticleEffect.Translucency));
        Bad(effect with { Bend = 1.1f }, nameof(ParticleEffect.Bend));
        Assert.Equal(63 + (32 << 6) + (0 << 12) + (63 << 18), ParticleEmitter.PackHeat(new(1, .5f, 0, 1)));
    }

    [Fact]
    public void PuffsDrawFromTheFarthestToTheNearest()
    {
        var emitter = new ParticleEmitter(EffectLibrary.Smoke().Layers[0].Effect, 4, Vector3.Zero, 0);
        emitter.Advance(5);
        foreach (var eye in (Vector3[])[Eye, new(-5, 3, -2)])
        {
            var scene = View(eye);
            emitter.Draw(scene);
            var batch = Assert.Single(scene.Batches);
            var live = batch.Instances.Where(i => i.Color != default).ToArray();
            Assert.Equal(emitter.Alive(5), live.Length);
            // The launch data names the particle. The CPU model says where it is now.
            var places = emitter.Particles(5).ToDictionary(p => p.Age);
            float last = float.PositiveInfinity;
            for (int i = 0; i < live.Length; i++)
            {
                float age = 5 - live[i].Model.M14;
                var place = places.Values.MinBy(p => MathF.Abs(p.Age - age));
                float distance = Vector3.Distance(place.Position, eye);
                Assert.True(distance <= last + 1e-3f, $"particle {i} at {distance} after {last}");
                last = distance;
                Assert.Equal(live[i].Model.M14, batch.Data![i].X);
            }
        }
    }

    [Fact]
    public void SeekingBackRebuildsAFireAndItsFlicker()
    {
        var effect = EffectLibrary.Fire();
        VisualEmitter live = new(effect, 7, Vector3.One, 2), cold = new(effect, 7, Vector3.One, 2), other = new(effect, 8, Vector3.One, 2);
        live.Advance(1);
        Assert.Null(live.Light());
        for (float t = 2; t < 9; t += .1f) live.Advance(t);
        live.Advance(5);
        cold.Advance(5);
        other.Advance(5);
        Assert.Equal(cold.Light(), live.Light());
        Assert.NotEqual(cold.Light(), other.Light());
        Assert.Equal(cold.Alive(5), live.Alive(5));
        for (int i = 0; i < effect.Layers.Count; i++)
            Assert.Equal(cold.Emitters[i].Particles(5).OrderBy(p => p.Age), live.Emitters[i].Particles(5).OrderBy(p => p.Age));
        // The flicker stays within its share.
        var most = effect.Light!.Intensity;
        for (float t = 5; t < 9; t += .05f)
        {
            live.Advance(t);
            float share = live.Light()!.Value.Intensity.X / most.X;
            Assert.InRange(share, 1 - effect.Light.Flicker - 1e-4f, 1.0001f);
        }
    }

    [Fact]
    public void AStoppedFireGoesOutAndItsSmokeDriftsAway()
    {
        var fire = new VisualEmitter(EffectLibrary.Fire(), 1, Vector3.Zero, 0);
        fire.Advance(4);
        float before = fire.Light()!.Value.Intensity.X;
        fire.Stop(4);
        fire.Advance(4 + VisualEmitter.LightFade * .9f);
        Assert.True(fire.Light()!.Value.Intensity.X < before * .1f);
        fire.Advance(5);
        Assert.Null(fire.Light());
        Assert.True(fire.Alive(5) > 0 && !fire.Finished(5));
        fire.Advance(12);
        Assert.True(fire.Finished(12));
        var scene = View(Eye);
        fire.Draw(scene);
        Assert.Empty(scene.Batches);
    }

    [Fact]
    public void HazeDrawsBeforeEveryOtherTransparentLayer()
    {
        var fire = new VisualEmitter(EffectLibrary.Fire() with { Layers = [.. EffectLibrary.Fire().Layers.Reverse()] }, 1, Vector3.Zero, 0);
        fire.Advance(3);
        var blast = new ImpactEffects();
        blast.Record(Hit(1, 2.6f), EffectLibrary.Explosion(1, 0));
        blast.Advance(3);
        foreach (var scene in (Scene[])[View(Eye), View(new(0, 3, -6))])
        {
            fire.Draw(scene);
            blast.Draw(scene);
            TransparentOrder.Sort(scene.Batches, Eye);
            var particles = scene.Batches.Where(b => b.Mesh.Shading is { } m
                && (m.Shader == ParticleEmitter.Shader || m.Shader == ParticleEmitter.PuffShader || m.Shader == ParticleEmitter.HazeShader)).ToList();
            Assert.Equal(2, particles.TakeWhile(b => b.Mesh.Shading!.Shader == ParticleEmitter.HazeShader).Count());
            Assert.Equal(2, particles.Count(b => b.Mesh.Shading!.Shader == ParticleEmitter.HazeShader));
        }
    }

    [Fact]
    public void ParticleBatchesSortByWhereTheyAre()
    {
        // The first cloud was launched near the eye's side of the world but stands far away.
        ParticleEmitter Cloud(Vector3 at)
        {
            var emitter = new ParticleEmitter(EffectLibrary.Smoke().Layers[0].Effect, 1, at, 0);
            emitter.Advance(3);
            return emitter;
        }
        var scene = View(Eye);
        ParticleEmitter near = Cloud(new(0, 0, 3)), far = Cloud(new(0, 0, -9)), middle = Cloud(new(0, 0, -2));
        near.Draw(scene);
        far.Draw(scene);
        middle.Draw(scene);
        TransparentOrder.Sort(scene.Batches, Eye);
        Assert.Equal([-9f, -2f, 3f], scene.Batches.Select(b => MathF.Round((b.Bounds!.Value.Min.Z + b.Bounds.Value.Max.Z) / 2)).ToArray());
    }

    [Fact]
    public void BlastsLightTheWorldWhileTheyGlow()
    {
        var blast = EffectLibrary.Explosion(2, 0);
        var set = new ImpactEffects();
        set.Record(Hit(1, 1), blast);
        set.Record(Hit(2, 1.2f), EffectLibrary.Sparks());
        set.Record(Hit(3, 1.2f), EffectLibrary.Dust());
        set.Advance(.9f);
        Assert.Empty(set.Lights());
        set.Advance(1);
        var first = Assert.Single(set.Lights());
        Assert.Equal(blast.Light!.Intensity, first.Intensity);
        Assert.Equal(new Vector3(1, blast.Light.Lift, 0), first.Position);
        set.Advance(1.25f);
        var lights = set.Lights();
        Assert.Equal(2, lights.Count);
        Assert.True(lights.Max(l => l.Intensity.X) < first.Intensity.X);
        set.Advance(1 + blast.Light.Duration);
        Assert.DoesNotContain(set.Lights(), l => l.Range == blast.Light.Range);
        set.Advance(1);
        Assert.Equal([first], set.Lights());
    }

    [Fact]
    public void BrightenScalesOnlyWhatGlows()
    {
        var fire = EffectLibrary.Fire();
        var bright = fire.Brighten(2);
        Assert.Equal(fire.Light!.Intensity * 2, bright.Light!.Intensity);
        for (int i = 0; i < fire.Layers.Count; i++)
        {
            ParticleEffect a = fire.Layers[i].Effect, b = bright.Layers[i].Effect;
            if (a.Look == ParticleLook.Glow) Assert.Equal(a.StartColor * 2, b.StartColor);
            else Assert.Equal((a.StartColor, a.HeatColor * 2), (b.StartColor, b.HeatColor));
        }
        var blast = EffectLibrary.Explosion();
        var dim = blast.Brighten(.5f);
        Assert.Equal(blast.Ribbons!.HeadColor * .5f, dim.Ribbons!.HeadColor);
        Assert.Equal(blast.Light!.Intensity * .5f, dim.Light!.Intensity);
        Assert.Equal(blast.Flash!.Intensity * .5f, dim.Flash!.Intensity);
        Assert.Equal(blast.Debris, dim.Debris);
    }

    [Fact]
    public void TheEmbeddedProgramsDeclareTheirInputs()
    {
        foreach (var shader in (SurfaceShader[])[ParticleEmitter.PuffShader, ParticleEmitter.HazeShader])
        {
            Assert.Equal(["drift", "ground", "grow", "wane"], shader.Parameters);
            Assert.NotNull(shader.Vertex);
            Assert.True(shader.ReadsSceneDepth || shader.ReadsSceneColor);
            Assert.Contains("billow", shader.Textures.Select(t => t.Name));
        }
    }
}
