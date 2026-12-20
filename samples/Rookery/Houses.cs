using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace Rookery;

/// <summary>How much of a house to build: every frame, sill and shingle, a shell with flat windows, or walls and roof alone.</summary>
public enum Detail { Full, Shell, Proxy }

/// <summary>
/// One house type. Built in local space with its front facing +Z, its width along X and its
/// ground floor on y = 0. <see cref="Walls"/> is the plastered box, which is also its occluder.
/// </summary>
public sealed record HouseType(float Width, float Depth, int Storeys, float Pitch, bool Timbered, int Plaster, int Roof, int Shutter)
{
    public const float StoreyHeight = 2.9f, Plinth = .45f;
    public float WallHeight => Plinth + Storeys * StoreyHeight;
    public float RidgeHeight => WallHeight + Pitch;

    static readonly Vector4[] Plasters =
        [C(.78f, .72f, .6f), C(.86f, .82f, .74f), C(.7f, .55f, .42f), C(.83f, .78f, .62f), C(.62f, .6f, .56f), C(.8f, .66f, .52f)];
    static readonly Vector4[] Roofs = [C(.45f, .2f, .14f), C(.3f, .3f, .33f), C(.52f, .28f, .17f), C(.24f, .22f, .22f)];
    static readonly Vector4[] Shutters = [C(.18f, .32f, .22f), C(.2f, .27f, .4f), C(.45f, .16f, .13f), C(.3f, .22f, .15f)];
    static readonly Vector4 Timber = C(.22f, .15f, .1f), Stone = C(.42f, .4f, .38f), Glass = C(.08f, .1f, .13f), Frame = C(.85f, .83f, .78f);
    static Vector4 C(float r, float g, float b) => new(r, g, b, 1);

    /// <summary>The window positions along a wall of the given length.</summary>
    static IEnumerable<float> Openings(float length, float spacing)
    {
        int n = Math.Max(1, (int)(length / spacing));
        for (int i = 0; i < n; i++) yield return -length / 2 + length * (i + .5f) / n;
    }

    public Mesh Build(Detail detail, PbrMaterial material)
    {
        var s = new Shapes();
        Add(s, Matrix4x4.Identity, detail);
        return s.Build(material);
    }

    /// <summary>Add this house to a mesh under a placement, so a block's proxy can merge many houses.</summary>
    public void Add(Shapes s, Matrix4x4 place, Detail detail)
    {
        float w = Width, d = Depth, h = WallHeight;
        var plaster = Plasters[Plaster % Plasters.Length];
        var roof = Roofs[Roof % Roofs.Length];
        void Box(Vector3 c, Vector3 size, Vector4 color, bool bottom = false) =>
            s.Box(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(c) * place, color, bottom);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Vector3 inside, Vector4 color) =>
            s.Face([T(a), T(b), T(c), T(e)], T(inside), color);
        Vector3 T(Vector3 p) => Vector3.Transform(p, place);

        // Walls from the ground to the eaves, a stone plinth, gables and a pitched roof with overhangs.
        Box(new(0, h / 2, 0), new(w, h, d), plaster);
        if (detail != Detail.Proxy) Box(new(0, Plinth / 2, 0), new(w + .12f, Plinth, d + .12f), Stone);
        var inside = new Vector3(0, h + Pitch / 3, 0);
        foreach (float x in new[] { -w / 2, w / 2 })
            s.Face([T(new(x, h, -d / 2)), T(new(x, h, d / 2)), T(new(x, h + Pitch, 0))], T(inside), plaster);
        float over = detail == Detail.Proxy ? 0 : .45f, ox = w / 2 + over;
        foreach (int side in new[] { -1, 1 })
        {
            var eave = new Vector3(0, h - over * Pitch / (d / 2), side * (d / 2 + over));
            var ridge = new Vector3(0, h + Pitch, 0);
            Quad(new(-ox, eave.Y, eave.Z), new(ox, eave.Y, eave.Z), new(ox, ridge.Y, 0), new(-ox, ridge.Y, 0), inside, roof);
            if (detail == Detail.Proxy) continue;
            // The underside of the overhang, so the eaves have thickness from below.
            Quad(new(-ox, eave.Y - .12f, eave.Z), new(ox, eave.Y - .12f, eave.Z), new(ox, h - .12f, side * d / 2),
                new(-ox, h - .12f, side * d / 2), new(0, h + 2, side * d / 2), roof * .6f);
            if (detail != Detail.Full) continue;
            // Courses of tiles or slates lie on the roof plane, each a slanted strip.
            int courses = (int)(Sqrt(Pitch * Pitch + d * d / 4) / .55f);
            var slope = ridge - eave;
            float angle = Atan2(slope.Y, -side * slope.Z);
            for (int i = 0; i < courses; i++)
            {
                var at = eave + slope * ((i + .5f) / courses) + new Vector3(0, .12f, 0);
                s.Box(Matrix4x4.CreateScale(2 * ox, .06f, slope.Length() / courses * 1.05f)
                    * Matrix4x4.CreateRotationX(side * angle) * Matrix4x4.CreateTranslation(at) * place, roof * (i % 2 == 0 ? .92f : 1));
            }
        }
        // A ridge beam and a chimney.
        Box(new(0, h + Pitch + .06f, 0), new(2 * ox, .16f, .22f), roof * .7f);
        float cx = w * .28f * (Plaster % 2 == 0 ? 1 : -1);
        Box(new(cx, h + Pitch * .7f, -d * .12f), new(.6f, Pitch * .6f + 1.2f, .6f), Stone);
        if (detail == Detail.Proxy) return;
        if (detail == Detail.Full) Box(new(cx, h + Pitch + .7f, -d * .12f), new(.75f, .12f, .75f), Stone * .8f);

        // Windows on every storey of every wall, a door in the middle of the front.
        var shutter = Shutters[Shutter % Shutters.Length];
        for (int storey = 0; storey < Storeys; storey++)
        {
            float y = Plinth + storey * StoreyHeight + 1.45f;
            for (int wall = 0; wall < 4; wall++)
            {
                float length = wall < 2 ? w : d, half = wall < 2 ? d / 2 : w / 2;
                var openings = Openings(length, 1.9f).ToArray();
                for (int k = 0; k < openings.Length; k++)
                {
                    float u = openings[k];
                    bool door = storey == 0 && wall == 0 && k == openings.Length / 2;
                    // Local frame of the wall: out is the outward normal, along runs left to right seen from outside.
                    var (out_, along) = wall switch
                    {
                        0 => (Vector3.UnitZ, Vector3.UnitX), 1 => (-Vector3.UnitZ, -Vector3.UnitX),
                        2 => (Vector3.UnitX, -Vector3.UnitZ), _ => (-Vector3.UnitX, Vector3.UnitZ)
                    };
                    float cy = door ? Plinth + 1.05f : y, ow = door ? 1.1f : .8f, oh = door ? 2.1f : 1.2f;
                    var centre = out_ * half + along * u + Vector3.UnitY * cy;
                    if (detail == Detail.Shell)
                    {
                        var c = centre + out_ * .06f;
                        Quad(c - along * ow / 2 - Vector3.UnitY * oh / 2, c + along * ow / 2 - Vector3.UnitY * oh / 2,
                            c + along * ow / 2 + Vector3.UnitY * oh / 2, c - along * ow / 2 + Vector3.UnitY * oh / 2, c - out_, door ? Timber : Glass);
                        continue;
                    }
                    Vector3 Size(float a, float up, float o) => Vector3.Abs(along) * a + Vector3.UnitY * up + Vector3.Abs(out_) * o;
                    // The pane or door leaf sits in a reveal, framed on four sides and proud of the wall.
                    Box(centre + out_ * .01f, Size(ow, oh, .04f), door ? Timber : Glass);
                    var frame = door ? Timber : Frame;
                    Box(centre + out_ * .05f + Vector3.UnitY * (oh / 2 + .05f), Size(ow + .2f, .1f, .1f), frame);
                    Box(centre + out_ * .05f - along * (ow / 2 + .05f), Size(.1f, oh, .1f), frame);
                    Box(centre + out_ * .05f + along * (ow / 2 + .05f), Size(.1f, oh, .1f), frame);
                    if (door)
                    {
                        Box(centre + out_ * .35f - Vector3.UnitY * (oh / 2 + .1f), Size(ow + .6f, .2f, .6f), Stone, bottom: true);
                        continue;
                    }
                    // A sill, a pair of open shutters and, on the upper floors of some houses, a flower box.
                    Box(centre + out_ * .1f - Vector3.UnitY * (oh / 2 + .04f), Size(ow + .3f, .08f, .2f), Stone);
                    Box(centre + out_ * .04f - along * (ow / 2 + .5f), Size(.45f, oh, .04f), shutter);
                    Box(centre + out_ * .04f + along * (ow / 2 + .5f), Size(.45f, oh, .04f), shutter);
                    if (storey > 0 && (k + storey + Shutter) % 3 == 0)
                        Box(centre + out_ * .2f - Vector3.UnitY * (oh / 2 - .1f), Size(ow, .22f, .22f), new(.35f, .45f, .2f, 1));
                }
            }
            // Half-timbered houses show a beam at every floor and posts at the corners.
            if (!Timbered || detail != Detail.Full) continue;
            float beam = Plinth + storey * StoreyHeight;
            Box(new(0, beam + .1f, d / 2 + .03f), new(w + .06f, .18f, .08f), Timber);
            Box(new(0, beam + .1f, -d / 2 - .03f), new(w + .06f, .18f, .08f), Timber);
            Box(new(w / 2 + .03f, beam + .1f, 0), new(.08f, .18f, d + .06f), Timber);
            Box(new(-w / 2 - .03f, beam + .1f, 0), new(.08f, .18f, d + .06f), Timber);
        }
        if (Timbered && detail == Detail.Full)
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Box(new(sx * (w / 2 + .03f), h / 2, sz * (d / 2 + .03f)), new(.16f, h, .16f), Timber);
    }
}
