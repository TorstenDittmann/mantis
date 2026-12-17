using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using System.Numerics;
using System.Text;
using Xunit;

namespace Mantis.Tests;

public sealed class CinematicTests
{
    [Fact]
    public void MotorAcceleratesSlidesAndCannotJumpInMidair()
    {
        PhysicsBox[] solids = [
            new(new(0, -.5f, 0), new(50, .5f, 50)),
            new(new(1, 2, 0), new(.1f, 2, 10))
        ];
        var motor = new CharacterMotor(Vector3.Zero, new(.2f, .8f, .2f));
        Assert.True(motor.Step(Vector2.Zero, solids).Grounded);
        motor.Step(new(3, 4), solids, jumpSpeed: 4, acceleration: 6);
        Assert.Equal(.06f, motor.Velocity.X, 4);
        Assert.Equal(.08f, motor.Velocity.Z, 4);
        Assert.False(motor.Grounded);
        float up = motor.Velocity.Y;
        motor.Step(new(3, 4), solids, jumpSpeed: 20);
        Assert.True(motor.Velocity.Y < up);
        for (int i = 0; i < 90; i++) motor.Step(new(3, 4), solids);
        Assert.True(motor.Grounded);
        Assert.Equal(.7f, motor.Feet.X, 4);
        Assert.Equal(0, motor.Feet.Y, 4);
        Assert.True(motor.Feet.Z > 4);
        Assert.Throws<ArgumentOutOfRangeException>(() => motor.Step(Vector2.Zero, solids, acceleration: -1));
    }

    [Fact]
    public void CameraAndSunLookStraightDownWithoutASingularBasis()
    {
        var a = new CameraPose(new(0, 10, 0), Vector3.Zero, .7f);
        var b = new CameraPose(new(0, 20, 0), Vector3.Zero, 1.1f, .4f);
        var c = CameraPose.Lerp(a, b, .5f);
        Assert.Equal(new Vector3(0, 15, 0), c.Eye);
        Assert.Equal(.9f, c.FieldOfView, 5);
        var center = Vector4.Transform(Vector3.Zero, c.ViewProjection(1.6f));
        Assert.Equal(0, center.X, 5);
        Assert.Equal(0, center.Y, 5);
        Assert.InRange(center.Z / center.W, .9f, 1);
        var light = Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 40);
        Assert.True(Matrix4x4.Invert(light, out _));
        Assert.Equal(light, Lighting.DirectionalShadow(Vector3.UnitX * .001f, Vector3.UnitY, 40));
        Assert.Throws<ArgumentException>(() => Lighting.DirectionalShadow(Vector3.Zero, Vector3.Zero, 20));
        Assert.Throws<InvalidOperationException>(() => (a with { Eye = a.Target }).ViewProjection(1));
    }

    [Fact]
    public void VoxMergesOnlyAdjacentMatchingFacesAndKeepsPaletteIndexOne()
    {
        var mesh = Read(1, 1);
        Assert.Equal(24, mesh.Vertices.Length);
        Assert.Equal(36, mesh.Indices.Length);
        Assert.All(mesh.Vertices, v => Assert.Equal(new Vector4(1, 0, 0, 1), v.Color));
        Assert.Equal(-1, mesh.Vertices.Min(v => v.Position.X));
        Assert.Equal(1, mesh.Vertices.Max(v => v.Position.X));
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            var a = mesh.Vertices[mesh.Indices[i]];
            var b = mesh.Vertices[mesh.Indices[i + 1]];
            var c = mesh.Vertices[mesh.Indices[i + 2]];
            Assert.True(Vector3.Dot(a.Normal, Vector3.Cross(b.Position - a.Position, c.Position - a.Position)) > 0);
        }
        Assert.Equal(60, Read(1, 2).Indices.Length);
        Assert.Equal(36, Read(0, 1).Indices.Length);
        Assert.Throws<InvalidDataException>(() => Read(0, 0));
        Assert.Throws<InvalidDataException>(() => Read(1, 1, secondX: 0));
        Assert.Throws<InvalidDataException>(() => Read(1, 1, secondX: 2));
        Assert.Throws<InvalidDataException>(() => Read(1, 1, truncate: true));
    }

    private static Mesh Read(byte first, byte second, byte secondX = 1, bool truncate = false)
    {
        using var manifest = new MemoryStream("""{"meshes":{"block":"block.vox"}}"""u8.ToArray());
        using var vox = new MemoryStream();
        using var writer = new BinaryWriter(vox, Encoding.ASCII, true);
        void Chunk(string tag, int size, int children = 0)
        {
            writer.Write(Encoding.ASCII.GetBytes(tag));
            writer.Write(size);
            writer.Write(children);
        }
        writer.Write("VOX "u8);
        writer.Write(150);
        Chunk("MAIN", 0, 1084);
        Chunk("SIZE", 12);
        writer.Write(2);
        writer.Write(1);
        writer.Write(1);
        Chunk("XYZI", 12);
        writer.Write(2);
        writer.Write(new byte[] { 0, 0, 0, first, secondX, 0, 0, second });
        Chunk("RGBA", 1024);
        writer.Write(0xff0000ffu);
        writer.Write(new byte[truncate ? 1000 : 1020]);
        return Assets.Load(manifest, _ => new MemoryStream(vox.ToArray())).Mesh("block");
    }
}
