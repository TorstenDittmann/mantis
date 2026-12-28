using System.Buffers.Binary;
using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class CapsuleSnapshotTests
{
    [Fact]
    public void DamagedSnapshotDoesNotChangeCharacterState()
    {
        var world = new RigidWorld();
        var actor = new CharacterCapsule(world, new(7, 8, 9));
        actor.Launch(new(1, 2, 3));
        var before = actor.Save();
        var valid = new CharacterCapsule(world, default).Save();
        void Reject(byte[] bytes)
        {
            Assert.Throws<InvalidDataException>(() => actor.Restore(bytes));
            Assert.Equal(before, actor.Save());
        }
        Reject([.. valid, 0]);
        Reject(valid[..^1]);
        valid[8] = 2;
        Reject(valid);
        valid[8] = 0;
        foreach (var (offset, value) in new[] { (4, 99), (9, -2), (13, -1), (17 + 39 * 4, 1), (17 + 55 * 4, 0x7f800000) })
        {
            var bytes = valid.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);
            Reject(bytes);
        }
        actor.Restore(valid);
        Assert.Equal(valid, actor.Save());
    }

    [Fact]
    public void SnapshotPreservesTheOriginalLittleEndianLayoutAndDigest()
    {
        var actor = new CharacterCapsule(new(), new(1, -2, 3));
        actor.Launch(new(.25f, .5f, -1));
        var data = actor.Save();
        Assert.Equal(241, data.Length);
        Assert.Equal(0x3150434D, BinaryPrimitives.ReadInt32LittleEndian(data));
        Assert.Equal(-1, BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(9)));
        Assert.Equal(float.PositiveInfinity, BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(17)));
        Assert.Equal(-2f, BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(33)));
        Assert.Equal(.25f, BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(41)));
        // The original digest omits the magic and expands the ground flag to a whole word.
        var hash = new Fnv();
        foreach (byte b in data.AsSpan(4, 5)) hash.Add(b);
        for (int i = 0; i < 3; i++) hash.Add(0);
        foreach (byte b in data.AsSpan(9)) hash.Add(b);
        Assert.Equal(hash.Value, actor.Digest());
    }
}
