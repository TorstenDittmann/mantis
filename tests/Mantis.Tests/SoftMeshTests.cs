using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SoftMeshTests
{
    // A sphere with much more detail than the body inside it.
    private static Mesh Sphere(float radius, int rings = 24)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        int around = 2 * rings;
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= around; s++)
            {
                float down = MathF.PI * r / rings, turn = 2 * MathF.PI * (s % around) / around;
                var n = r == 0 ? Vector3.UnitY : r == rings ? -Vector3.UnitY : new Vector3(MathF.Sin(down) * MathF.Cos(turn), MathF.Cos(down), -MathF.Sin(down) * MathF.Sin(turn));
                vertices.Add(new(n * radius, n, Vector4.One, new((float)s / around, (float)r / rings)));
            }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < around; s++)
            {
                uint a = (uint)(r * (around + 1) + s), b = a + (uint)around + 1;
                if (r > 0) indices.AddRange([a, b, a + 1]);
                if (r < rings - 1) indices.AddRange([a + 1, b, b + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

    [Fact]
    public void ADetailedMeshFollowsTheBody()
    {
        var source = Sphere(.5f);
        var look = new SoftMesh(source, .25f);
        var rigid = new RigidWorld();
        rigid.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
        var soft = new SoftWorld(rigid);
        var turn = Quaternion.CreateFromYawPitchRoll(.4f, .3f, .2f);
        int id = soft.Add(look.Design, new(1, 3, 2), turn, new() { Firmness = 3 });

        // At rest it is the mesh it was made from.
        var drawn = look.Draw(soft, id).Mesh.Vertices;
        for (int i = 0; i < drawn.Length; i++)
        {
            Assert.True(Vector3.Distance(drawn[i].Position, Vector3.Transform(source.Vertices[i].Position, turn) + new Vector3(1, 3, 2)) < 1e-4f);
            Assert.True(Vector3.Distance(drawn[i].Normal, Vector3.Transform(source.Vertices[i].Normal, turn)) < 1e-3f);
            Assert.Equal(source.Vertices[i].UV, drawn[i].UV);
        }

        float least = 1;
        for (int tick = 0; tick < 400; tick++)
        {
            soft.Step();
            rigid.Step();
            look.Draw(soft, id);
            float low = drawn.Min(v => v.Position.Y);
            Assert.InRange(low, -.07f, 3);
            least = MathF.Min(least, drawn.Max(v => v.Position.Y) - low);
        }
        // It was squashed, and the drawn volume stayed.
        Assert.InRange(least, .4f, .85f);
        Assert.InRange(Volume(look.Mesh) / Volume(source), .95f, 1.05f);
        // The normals fit the bent surface.
        float total = 0, off = 0;
        var indices = source.Indices;
        for (int i = 0; i < indices.Length; i += 3)
        {
            var across = Vector3.Cross(drawn[indices[i + 1]].Position - drawn[indices[i]].Position, drawn[indices[i + 2]].Position - drawn[indices[i]].Position);
            var normal = Vector3.Normalize(drawn[indices[i]].Normal + drawn[indices[i + 1]].Normal + drawn[indices[i + 2]].Normal);
            float area = across.Length();
            total += area;
            if (Vector3.Dot(across, normal) < .9f * area) off += area;
        }
        Assert.True(off / total < .04f, $"{off / total}");
    }

    [Fact]
    public void CopiesShareTheShapeAndBlendBetweenTicks()
    {
        var look = new SoftMesh(Sphere(.5f, 8), SoftDesign.Ball(.5f, .25f));
        var other = look.Copy();
        var soft = new SoftWorld(new RigidWorld());
        int a = soft.Add(look.Design, Vector3.Zero), b = soft.Add(look.Design, new(5, 0, 0));
        soft.SetVelocity(b, new(6, 0, 0));
        soft.Step();
        look.Draw(soft, a);
        Assert.Same(look.Design, other.Design);
        Assert.Same(look.Mesh.Indices, other.Mesh.Indices);
        ulong before = other.Mesh.VertexRevision;
        float from = other.Draw(soft, b, 0).Mesh.Vertices[0].Position.X, half = other.Draw(soft, b, .5f).Mesh.Vertices[0].Position.X, to = other.Draw(soft, b).Mesh.Vertices[0].Position.X;
        Assert.True(other.Mesh.VertexRevision > before);
        Assert.Equal(.1f, to - from, 1e-3f);
        Assert.Equal((from + to) / 2, half, 1e-4f);
        Assert.True(look.Mesh.Vertices[0].Position.X < 1);
        int box = soft.Add(SoftDesign.Box(new(.5f), .5f), new(0, 5, 0));
        Assert.Throws<ArgumentException>(() => look.Draw(soft, box));
    }

    private static float Volume(Mesh mesh)
    {
        float sum = 0;
        for (int i = 0; i < mesh.Indices.Length; i += 3)
            sum += Vector3.Dot(mesh.Vertices[mesh.Indices[i]].Position, Vector3.Cross(mesh.Vertices[mesh.Indices[i + 1]].Position, mesh.Vertices[mesh.Indices[i + 2]].Position)) / 6;
        return sum;
    }
}
