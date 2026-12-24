using System.Numerics;
using System.Text;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ImpactTests
{
    private static readonly TextureMap Sheet = new(new Atlas(2, 2, [20, 16, 12, 255, 10, 8, 6, 220, 10, 8, 6, 220, 20, 16, 12, 255]));
    private static readonly DecalMaterial Scorch = new(new PbrMaterial(new(1, 1, 1, .9f), 0, .95f),
        new SurfaceMaps(Sheet, Alpha: AlphaMode.Blend)) { FadeIn = 6 };

    // A shell that flies in from the upper right and hits the face of a wall at z = 0 that stands on the floor y = 0.
    private static readonly ImpactEffect Shell = new()
    {
        Trail = new ImpactTrail { Lead = .4f, Length = .08f },
        Ribbons = new ImpactRibbons { Count = 24 },
        Particles =
        [
            new(new ParticleEffect
            {
                Capacity = 200, Bursts = [new(0, 120)], Lifetime = new(.3f, .6f), Spread = 1, Speed = new(2, 5),
                Size = new(.1f, .2f), StartColor = new(3, 2, 1)
            }),
            new(new ParticleEffect
            {
                Capacity = 300, Rate = 200, Duration = .6f, Lifetime = new(1.5f, 2.5f), Spread = .8f, Speed = new(.5f, 1.5f),
                Gravity = new(0, .6f, 0), Drag = 1.2f, Size = new(.4f, .8f), Look = ParticleLook.Lit
            }, Delay: .05f, Lift: .3f)
        ],
        Decal = new ImpactDecal(Scorch, "wall", new(1.4f, 1.4f)),
        Debris = new ImpactDebris(Geometry.Cube) { Count = 30, Floor = 0, Colors = [new(.5f, .45f, .4f, 1), new(.3f, .28f, .25f, 1)] },
        Distortion = new ImpactDistortion { Radius = 2.5f },
        Flash = new ImpactFlash(4, .5f)
    };

    private const float Impact = 13;
    private static readonly ImpactEvent Hit = new(780, Impact, new(0, 1.25f, .4f), Vector3.UnitZ, new(7, -31, 3), Seed: 7);

    private static readonly Mesh WallMesh = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(new(.6f, .6f, .6f, 1), 0, .8f) };
    private static readonly Batch Wall = new(WallMesh, [new(Matrix4x4.CreateScale(10, 2.8f, .8f) * Matrix4x4.CreateTranslation(0, 1.4f, 0), Vector4.One)])
        { Id = "wall" };

    private static Scene Frame(ImpactEffects effects, float time, Vector3 eye)
    {
        var view = Matrix4x4.CreateLookAt(eye, new(0, 1.2f, 0), Vector3.UnitY);
        var scene = new Scene
        {
            ViewProjection = view * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 16 / 9f, .1f, 100),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, time), new(Vector3.UnitY, 1), default, default)
        };
        scene.Batches.Add(Wall);
        effects.Advance(time);
        effects.Draw(scene);
        return scene;
    }

    private static readonly Vector3 Front = new(1.5f, 1.6f, 6), Side = new(-7, 2.5f, 3.5f);

    // Everything the set draws at one time: its counts, every vertex of its strips, every debris and ring instance,
    // every decal and every live particle, rounded so a seek and continuous playback compare equal.
    private static string Signature(ImpactEffects effects, Scene scene)
    {
        var text = new StringBuilder();
        text.Append(effects.Stats()).Append('\n');
        static string V(Vector3 v) => $"{v.X:0.0000},{v.Y:0.0000},{v.Z:0.0000}";
        static string C(Vector4 v) => $"{v.X:0.0000},{v.Y:0.0000},{v.Z:0.0000},{v.W:0.0000}";
        foreach (var batch in scene.Batches.Skip(1))
        {
            if (batch.Mesh.Shading?.Shader == ParticleEmitter.Shader) continue;
            if (DecalProjector.IsDecal(batch.Mesh))
            {
                text.Append($"decal {batch.Mesh.Vertices.Length} {C(batch.Instances[0].Color)}\n");
                continue;
            }
            if (batch.Mesh.Shading?.Shader == ImpactEffects.RibbonShader)
            {
                text.Append("strips");
                foreach (var v in batch.Mesh.Vertices) text.Append(' ').Append(V(v.Position)).Append(';').Append(C(v.Color));
                text.Append('\n');
                continue;
            }
            text.Append("instances");
            foreach (var instance in batch.Instances)
                text.Append(' ').Append(V(instance.Model.Translation)).Append(';').Append(V(new(instance.Model.M11, instance.Model.M22, instance.Model.M33)))
                    .Append(';').Append(C(instance.Color));
            text.Append('\n');
        }
        var particles = effects.Emitters(Hit.Id).SelectMany(e => e.Particles(effects.Time))
            .Select(p => $"{V(p.Position)};{p.Size:0.0000};{p.Opacity:0.0000}").Order(StringComparer.Ordinal);
        text.AppendJoin('|', particles);
        return text.ToString();
    }

    private static string Fresh(float time, Vector3 eye)
    {
        var effects = new ImpactEffects();
        effects.Record(Hit, Shell);
        return Signature(effects, Frame(effects, time, eye));
    }

    [Fact]
    public void RecordingTheSameEventAgainChangesNothing()
    {
        var effects = new ImpactEffects();
        Assert.True(effects.Record(Hit, Shell));
        Assert.False(effects.Record(Hit, Shell));
        Assert.False(effects.Record(Hit with { }, Shell));
        Assert.Equal(1, effects.Count);
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Position = new(1, 1, .4f) }, Shell));
        Assert.Throws<ArgumentException>(() => effects.Record(Hit, Shell with { }));
        Assert.True(effects.Remove(Hit.Id));
        Assert.Equal(0, effects.Count);
    }

    [Fact]
    public void WallImpactPhasesDrawTheirLayers()
    {
        var effects = new ImpactEffects();
        effects.Record(Hit, Shell);

        // Before the shell appears nothing draws.
        var before = Frame(effects, Impact - 1, Front);
        Assert.Single(before.Batches);
        Assert.Equal(new ImpactStats(1, 0, 0, 0, 0, 0, 0, 0, 0), effects.Stats());

        // On approach only the trail draws, and it ends at the impact point.
        var approach = Frame(effects, Impact - .2f, Front);
        Assert.Equal(new ImpactStats(1, 1, 1, 0, 0, 0, 0, 0, 0), effects.Stats());
        var trail = approach.Batches[1];
        Assert.Same(ImpactEffects.RibbonShader, trail.Mesh.Shading!.Shader);
        var head = Vector3.Lerp(trail.Mesh.Vertices[^1].Position, trail.Mesh.Vertices[^2].Position, .5f);
        Assert.True(Vector3.Distance(head, Hit.Position - Hit.Velocity * .2f) < 1e-3f, head.ToString());

        // During the destruction every layer is running, with one decal on the wall.
        Frame(effects, Impact + .03f, Front);
        var during = effects.Stats();
        Assert.Equal(1, during.Trails);
        Assert.Equal(24, during.Ribbons);
        Assert.Equal(1, during.Emitters);
        Assert.True(during.Particles > 100, during.ToString());
        Assert.Equal(30, during.Debris);
        Assert.Equal(1, during.Decals);
        Assert.Equal(1, during.Distortions);
        Assert.True(effects.Flash().W > 3, effects.Flash().ToString());

        Frame(effects, Impact + .5f, Front);
        var settling = effects.Stats();
        Assert.Equal((0, 2, 30, 1, 0), (settling.Trails, settling.Emitters, settling.Debris, settling.Decals, settling.Distortions));
        Assert.InRange(settling.Ribbons, 1, 23);
        Assert.Equal(Vector4.Zero, effects.Flash());

        // Long after, only the scorch remains.
        var after = Frame(effects, Impact + 10, Front);
        Assert.Equal(new ImpactStats(1, 0, 0, 0, 0, 0, 0, 1, 0), effects.Stats());
        Assert.Equal(2, after.Batches.Count);
        Assert.True(DecalProjector.IsDecal(after.Batches[0].Mesh) || DecalProjector.IsDecal(after.Batches[1].Mesh));
    }

    [Fact]
    public void SeeksAndRepeatedRecordsNeverDuplicateTheImpact()
    {
        // Continuous playback through the impact, then the seeks a reviewer makes: back before the shot, forward past
        // the destruction, back into it, and a step at a time again. Gameplay records the event again on every frame,
        // as a replay that resets and runs forward would.
        float[] times =
        [
            12, 12.5f, 12.7f, 12.9f, 13, 13.02f, 13.1f, 13.3f, 13.6f, 14, 15, 18, 25,
            12.8f, 13.05f, 20, 12, 13.4f, 13.4f, 12.95f, 13.2f, 13.21f, 13.22f, 40, 13.01f
        ];
        var effects = new ImpactEffects();
        foreach (float time in times)
        {
            effects.Record(Hit, Shell);
            var scene = Frame(effects, time, Front);
            Assert.Equal(Fresh(time, Front), Signature(effects, scene));
            Assert.True(effects.Decals.Decals.Count == (time >= Impact ? 1 : 0), $"{time}: {effects.Decals.Decals.Count} decals");
            Assert.True(effects.Stats().Emitters <= Shell.Particles.Count);
            Assert.Equal(1, effects.Count);
        }
    }

    [Fact]
    public void CameraCutsChangeOnlyTheFacingOfTheStrips()
    {
        var effects = new ImpactEffects();
        effects.Record(Hit, Shell);
        float time = Impact + .04f;
        var first = Signature(effects, Frame(effects, time, Front));
        var cut = Frame(effects, time, Side);
        var other = Signature(effects, cut);
        Assert.Equal(Fresh(time, Side), other);
        Assert.NotEqual(first, other);
        Assert.Equal(first.Split('\n')[0], other.Split('\n')[0]);
        // Cutting back draws the first frame again: the camera leaves nothing behind.
        Assert.Equal(first, Signature(effects, Frame(effects, time, Front)));
        Assert.Single(effects.Decals.Decals);
    }

    [Fact]
    public void DebrisLandsOnTheFloorAndRests()
    {
        var debris = Shell.Debris!;
        for (int k = 0; k < debris.Count; k++)
        {
            var settled = ImpactEffects.DebrisAt(Hit, debris, k, Impact + 2.5f)!.Value.Model;
            var later = ImpactEffects.DebrisAt(Hit, debris, k, Impact + 3.3f)!.Value.Model;
            float size = new Vector3(settled.M11, settled.M12, settled.M13).Length();
            Assert.Equal(size * .5f, settled.Translation.Y, 3);
            Assert.Equal(settled, later);
            Assert.Null(ImpactEffects.DebrisAt(Hit, debris, k, Impact - .01f));
            Assert.Null(ImpactEffects.DebrisAt(Hit, debris, k, Impact + 6.01f));
        }
    }

    [Fact]
    public void ReviewDetailKeepsASubset()
    {
        var full = new ImpactEffects();
        var review = new ImpactEffects(detail: .25f);
        full.Record(Hit, Shell);
        review.Record(Hit, Shell);
        Frame(full, Impact + .05f, Front);
        Frame(review, Impact + .05f, Front);
        var (a, b) = (full.Stats(), review.Stats());
        Assert.InRange(b.Ribbons, 1, a.Ribbons / 2);
        Assert.InRange(b.Debris, 1, a.Debris / 2);
        Assert.InRange(b.Particles, 1, a.Particles / 2);
    }

    [Fact]
    public void AStepBackBringsAFadedDecalBack()
    {
        var effects = new ImpactEffects();
        effects.Record(Hit, Shell with { Decal = Shell.Decal! with { Material = Scorch with { Lifetime = 120 } } });
        foreach (var (time, decals) in ((float, int)[])[(Impact + 1, 1), (Impact + 3, 0), (Impact + 1.5f, 1), (Impact - 1, 0), (Impact + 1, 1)])
        {
            Frame(effects, time, Front);
            Assert.Equal(decals, effects.Decals.Decals.Count);
        }
    }

    [Fact]
    public void ALongFightDrawsTheSameAfterEverySeek()
    {
        // Overlapping hits recorded out of order, some onto a wall that is only drawn later.
        var random = new SeededRandom(5);
        var brief = new ImpactEffect { Flash = new ImpactFlash(3, .2f), Light = new ImpactLight(new(1, .8f, .5f), 20, 8, .3f), Decal = new ImpactDecal(Scorch, "wall", new(1, 1)) };
        var hidden = Shell with { Decal = new ImpactDecal(Scorch, "door", new(1, 1)) };
        var hits = Enumerable.Range(0, 200).Select(i => (Event: Hit with { Id = (ulong)i, Time = random.Range(0, 60), Position = new(random.Range(-4, 4), random.Range(.5f, 2), .4f) },
            Effect: (i % 3) switch { 0 => Shell, 1 => brief, _ => hidden })).ToArray();
        ImpactEffects Set()
        {
            var set = new ImpactEffects();
            foreach (var (e, effect) in hits) set.Record(e, effect);
            return set;
        }
        var played = Set();
        foreach (float time in (float[])[5, 5.02f, 5.04f, 31, 31.5f, 30.9f, 12, 59, 70, 200, 20, 20.3f])
        {
            var fresh = Set();
            Assert.Equal(Signature(fresh, Frame(fresh, time, Front)), Signature(played, Frame(played, time, Front)));
            Assert.Equal(fresh.Flash(), played.Flash());
            Assert.Equal(fresh.Lights(), played.Lights());
        }
        // The door comes into view, so the marks on it appear as well.
        int before = played.Decals.Decals.Count;
        var scene = Frame(played, 20.3f, Front);
        scene.Batches.Add(new(WallMesh, Wall.Instances) { Id = "door" });
        played.Draw(scene);
        Assert.True(played.Decals.Decals.Count > before);
        Assert.True(played.Decals.Decals.All(d => d.Placed <= 20.3f * 60));
        Assert.Equal(200 - hits.Count(h => h.Event.Time > 30), played.Count - played.RemoveWhere(e => e.Time > 30));
    }

    [Fact]
    public void InvalidEffectsAndEventsAreRejected()
    {
        var effects = new ImpactEffects();
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Id = 1, Normal = Vector3.Zero }, Shell));
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Id = 2 }, Shell with { Ribbons = new() { Count = 0 } }));
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Id = 3 },
            Shell with { Debris = new ImpactDebris(Geometry.Cube) { Floor = 0, Gravity = new(1, -9, 0) } }));
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Id = 4 },
            Shell with { Particles = [new(new ParticleEffect { Rate = 10 })] }));
        Assert.Throws<ArgumentException>(() => effects.Record(Hit with { Id = 5 }, Shell with { Trail = new() { Length = 0 } }));
        Assert.Equal(0, effects.Count);
        Assert.Throws<InvalidOperationException>(() => effects.Draw(new Scene { Lighting = new Lighting() }));
    }
}
