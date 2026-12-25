using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Frost in the corners of a room: a thin skin of feathers that grow out of the lines where the walls meet the floor and the roof.</summary>
internal static class Hoar
{
    private const float Wide = 1.15f, Off = .028f;
    public static Batch Of(IEnumerable<Room> rooms)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); float start = 0;
        // From a corner that runs along U out over a surface. The first two points lie in the corner.
        void Strip(Vector3 a, Vector3 b, Vector3 away, Vector3 out_, float long_)
        {
            uint o = (uint)points.Count; var lift = out_ * Off; start += 17.3f; points.AddRange([new(a + lift, out_, Vector4.One, new(start, 0)), new(b + lift, out_, Vector4.One, new(start + long_, 0)), new(b + away * Wide + lift, out_, Vector4.One, new(start + long_, Wide)), new(a + away * Wide + lift, out_, Vector4.One, new(start, Wide))]);
            order.AddRange(Vector3.Dot(Vector3.Cross(b - a, away), out_) > 0 ? [o, o + 1, o + 2, o, o + 2, o + 3] : [o, o + 2, o + 1, o, o + 3, o + 2]);
        }
        foreach (var room in rooms) for (int i = 0; i < room.Floor.Length; i++)
            {
                float long_ = room.Length(i), top = room.High - (room.Roofed ? room.Corbel * .9f : 0); if (long_ < 3) continue; var face = room.Wall(i); var inward = Vector3.Normalize(Vector3.Cross(Room.Flat(face.Right), Vector3.UnitY)); Vector3 At(float u, float y) => face.At + face.Right * u + new Vector3(0, y, 0);
                Strip(At(0, top), At(long_, top), -Vector3.UnitY, inward, long_);
                // Along the floor, but not over a door.
                float from = 0; foreach (var gap in room.Gaps.Where(g => g.Wall == i).OrderBy(g => g.Rows[0].Item2).Append(new(i, [(0, long_, long_)], true))) { var (_, low, high) = gap.Rows[0]; if (low - from > .4f) { Strip(At(from, 0), At(low, 0), Vector3.UnitY, inward, low - from); if (!room.Floorless && !room.Ribbed) Strip(At(from, 0), At(low, 0), inward, Vector3.UnitY, low - from); } from = MathF.Max(from, high); }
            }
        var look = Stock.Of("deep").Surface("deep_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { Blend = MaterialBlend.Mix, DepthWrite = false });
        return new(new Mesh([.. points], [.. order]) { Shading = look }, [new(Matrix4x4.Identity, new Vector4(4, .6f, 0, 1))]) { Id = "hoar", Passes = RenderPass.Transparent };
    }
}
