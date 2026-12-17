using Mantis.Rendering;
using System.Numerics;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Reef
{
    // Light curtains have a soft transverse profile and fade into the sea bed.
    private static readonly Mesh Shaft = Grid(14, 8, (u, v) => new((u * 2 - 1) * (1 - v * .45f), v, 0),
        p => new(1, 1, 1, Sqrt(p.Y) * Min(1,(1-p.Y)*4) * Pow(Max(0, 1 - Abs(p.X) / (1 - p.Y * .45f)), 1.6f)));
    private static readonly Mesh Dust = Grid(6, 6, (u, v) => new(2 * u - 1, v * 2 - 1, 0),
        p => new(1, 1, 1, Pow(Max(0, 1 - p.Length()), 1.7f)));
    private static readonly Mesh Fish = Silverside();
    private readonly List<Instance> _moving = new(640);

    private static Mesh Silverside()
    {
        var body = Grid(9, 7, (u, v) =>
        {
            float r = Pow(Max(0, Sin(u * PI)), .7f) * (.53f + u);
            return new(u - .39f, .215f * Sin(v * Tau) * r, .117f * r * Cos(v * Tau));
        }, p =>
        {
            if (p.X > .36f && p.X < .43f && p.Y > .025f && p.Y < .16f) return Color(0x213043);
            float light = .84f + .26f * Sin(15 * p.Y) + .39f * Exp(-430 * p.Y * p.Y);
            return new(light, light, light, 1);
        });
        List<Vertex> vertices = [.. body.Vertices];
        List<uint> indices = [.. body.Indices];
        void Fin(Vector3 a, Vector3 b, Vector3 c)
        {
            uint k = (uint)vertices.Count;
            vertices.Add(new(a, default, Color(0xffc55b), default));
            vertices.Add(new(b, default, Color(0xffffbb), default));
            vertices.Add(new(c, default, Color(0xffcb6b), default));
            indices.AddRange([k, k+1, k+2]);
        }
        Fin(new(-.28f, 0, 0), new(-.61f, .21f, .07f), new(-.51f, 0, .029f));
        Fin(new(-.28f, 0, 0), new(-.61f, -.18f, .07f), new(-.51f, 0, .029f));
        Fin(new(-.24f, .065f, 0), new(-.21f, .29f, 0), new(.21f, .154f, 0));
        return new(vertices.ToArray(), indices.ToArray());
    }

    private void Shoals(Scene scene, Shot shot)
    {
        _moving.Clear();
        for (int j = 0; j < 14; j++)
        {
            int side = j % 3 == 1 ? -1 : 1;
            float radius = j % 4 == 3 ? 4.8f : 12 + 3.14f * (j % 3);
            float heading = 2.399f * j + shot.Angle * side;
            float level = 3.05f + j * 3.32f % 6.12f + .45f * Cos(3 * shot.Angle + j);
            var tint = Color((j % 3) switch { 0 => 0xffb644, 1 => 0xff7866, _ => 0x9cf9fa });
            int count = 18 + j % 3 * 10;
            for (int i = 0; i < count; i++)
            {
                float offset = i * .3713f % 1;
                float a = heading + (offset - .5f) * .74f;
                float t = i * 2.4f + j + .42f * Sin(shot.Angle * 4 + i);
                float w = .38f + .93f * Sin(offset * PI);
                float r = radius + w * Sin(t);
                var p = new Vector3(r * Cos(a), level + w * Cos(t) + .24f * Sin(i * 1.17f), r * Sin(a));
                if (!Geometry.Visible(p - Vector3.One, p + Vector3.One, scene.ViewProjection)) continue;
                float dist = Vector3.Distance(shot.Eye, p);
                float size = (.17f + .22f * (i * .219f % 1)) * Math.Clamp((dist - 2) / 2, 0, 1);
                float beat = Sin(shot.Angle * 45 + 3 * i);
                float yaw = -a - side * PI / 2 + .147f * beat;
                var model = CreateScale(size) * CreateFromYawPitchRoll(yaw, .27f * beat, .179f * Cos(t))
                    * CreateTranslation(p);
                var color = Vector4.Lerp(tint, Color(0x126683), Math.Clamp((dist - 6) / 13, 0, 1));
                if (size > 0) _moving.Add(new(model, color));
            }
        }
        if (_moving.Count > 0) scene.Add(Fish, _moving.ToArray());
    }

    private void Water(Scene scene, Shot shot)
    {
        var forward = Vector3.Normalize(shot.Center - shot.Eye);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        float time = shot.Angle;
        _moving.Clear();
        // The planes are ordered far to near along -Z. Opaque silhouettes interrupt the shafts.
        for (int i = 0; i < 175; i++)
        {
            float z = -27 + i * .225f;
            float x = (i * 17.7291f % 43) - 14 + .35f * Sin(time * 3 + i * .84f);
            float w = i % 4 == 0 ? 3.78f : .38f + 1.08f * (i * .167f % 1);
            float light = .118f + .08f * Cos(2 * time + i);
            float d = Vector3.Dot(shot.Eye - new Vector3(x - 4.5f, 5, z), -forward);
            if (d < 2) continue;
            Vector3 ray = new(-16 + .47f * Sin(time * 2 + i), 22, -3);
            var m = Basis(right * w, ray, Vector3.UnitZ, new(x, -.4f, z));
            _moving.Add(new(m, Color(i % 2 == 0 ? 0x78fff4 : 0x47dbf3, light * Min(1, (d - 2) / 4))));
        }
        if (_moving.Count > 0) scene.Add(Shaft, _moving.ToArray());
        _moving.Clear();
        // Plankton drift with the current in a periodic world-space volume.
        for (int i = 1; i < 3400; i++)
        {
            float x = i * 13.6171f % 38 - 19 + .47f * Sin(i + time * 2);
            float y = (i * 5.8778f + time * (13 / Tau)) % 13;
            float z = i * 21.5729f % 38 - 19 + .57f * Cos(i + time * 3);
            var p = new Vector3(x, y, z);
            var delta = p - shot.Eye;
            float d = Vector3.Dot(forward, delta);
            if (d < .75f || d > 19 || Abs(Vector3.Dot(right, delta)) > d || Abs(Vector3.Dot(up, delta)) > d * .61f) continue;
            float flicker = .64f + .35f * Sin(i * .741f + time * 8);
            float r = (i % 17 == 0 ? .088f : .032f) * flicker;
            float alpha = Math.Clamp((d - .75f) / 1.5f, 0, 1) * Min(1, (19 - d) / 7) * flicker;
            _moving.Add(new(Basis(right * r, up * r, forward, p), Color(0x94faff, alpha)));
        }
        if (_moving.Count > 0) scene.Add(Dust, _moving.ToArray());
    }

    private static Matrix4x4 Basis(Vector3 x, Vector3 y, Vector3 z, Vector3 position) => new(
        x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, position.X, position.Y, position.Z, 1);
}
