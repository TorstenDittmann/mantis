using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class ParticleBoundsTests
{
    [Fact]
    public void LargePoolKeepsUnchangedBlocksUntilTheirFirstDeath()
    {
        var effect = new ParticleEffect
        {
            Capacity = 1025, Lifetime = 1, Bursts = [new(0, 512), new(.25f, 512), new(.5f, 2)]
        };
        var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
        Check(0, 0, 512, 512);
        Check(.25f, -30, 1024, 512);
        // The final partial block and slot zero change, with a live block between them.
        Check(.5f, 30, 1025, 257);
        Check(.75f, 0, 1025, 0);
        Check(1, 0, 514, 512);
        Check(1.25f, 0, 2, 512);
        Check(1.5f, 0, 0, 257);
        Check(0, 100, 512, 512);

        void Check(float time, float x, int count, int visited)
        {
            emitter.Position = new(x, 0, 0);
            emitter.Advance(time);
            var bounds = emitter.Batch.Bounds!.Value;
            Assert.Equal(visited, emitter.BoundsSlotsVisited);
            var particles = emitter.Particles(time).ToArray();
            Assert.Equal(count, particles.Length);
            foreach (var p in particles)
                Assert.Equal(p.Position, Vector3.Clamp(p.Position, bounds.Min, bounds.Max));
            if (count == 0) Assert.Equal(new BatchBounds(Vector3.Zero, Vector3.Zero), bounds);
            if (time == 1.25f) Assert.True(bounds.Min.X > 20);
        }
    }

    [Fact]
    public void OneNewParticleExtendsTheScanAndChangesOnlyItsOwnSlot()
    {
        var effect = new ParticleEffect { Capacity = 65536, Rate = 60, Lifetime = 1 };
        var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
        emitter.Advance(.0167f);
        ulong first = emitter.Batch.InstanceRevision;
        Assert.Equal(1, emitter.BoundsSlotsVisited);
        emitter.Advance(.0334f);
        ulong second = emitter.Batch.InstanceRevision;
        Assert.Equal(2, emitter.BoundsSlotsVisited);
        Span<InstanceRange> ranges = stackalloc InstanceRange[2];
        Assert.Equal(0, emitter.Pool.ChangesSince(second, ranges));
        Assert.Equal(1, emitter.Pool.ChangesSince(first, ranges));
        Assert.Equal(new InstanceRange(1, 1), ranges[0]);
        _ = emitter.Batch;
        Assert.Equal(0, emitter.BoundsSlotsVisited);
    }

    [Fact]
    public void BoundsCoverLivingParticlesAfterWrapExpiryAndRewind()
    {
        var effect = new ParticleEffect
        {
            Capacity = 256, Lifetime = 1, Bursts = [new(0, 255), new(.25f, 2), new(.5f, 1)]
        };
        var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
        Check(0, 0, 255);
        Check(.25f, 20, 256);
        Check(.5f, -20, 256);
        Check(1, 0, 3);
        Check(1.25f, 0, 1);
        Check(0, 0, 255);

        void Check(float time, float x, int living)
        {
            emitter.Position = new(x, 0, 0);
            emitter.Advance(time);
            var bounds = emitter.Batch.Bounds!.Value;
            Assert.Equal(Math.Min(emitter.Spawned, effect.Capacity), emitter.BoundsSlotsVisited);
            var particles = emitter.Particles(time).ToArray();
            Assert.Equal(living, particles.Length);
            foreach (var p in particles)
                Assert.Equal(p.Position, Vector3.Clamp(p.Position, bounds.Min, bounds.Max));
        }
    }
}
