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
    private static readonly Mesh Dust = Grid(4, 4, (u, v) => new(2 * u - 1, v * 2 - 1, 0),
        p => new(1, 1, 1, Pow(Max(0, 1 - p.Length()), 1.7f)));
    private readonly List<Instance> _moving = new(640);
    private readonly Swarm _shafts = new(), _plankton = new();

    // A school can gain or lose a few members at the edge of the frame. Share the
    // large buffer across those views and keep a small tail of exactly the right size.
    private sealed class Swarm
    {
        private const int Block = 32;
        private readonly DynamicInstances?[] _tails = new DynamicInstances[Block];
        private DynamicInstances? _body;

        public void Draw(Scene scene, Mesh mesh, List<Instance> visible)
        {
            int tail = visible.Count % Block, count = visible.Count - tail;
            if (count > 0)
            {
                if (_body?.Count != count) _body = new(count);
                for (int i = 0; i < count; i++) _body[i] = visible[i];
                scene.Batches.Add(_body.Bind(mesh));
            }
            if (tail == 0) return;
            var last = _tails[tail] ??= new(tail);
            for (int i = 0; i < tail; i++) last[i] = visible[count + i];
            scene.Batches.Add(last.Bind(mesh));
        }
    }

    // Share four stroke phases across the schools. A travelling wave starts
    // behind the gill and reaches the tail and the tip of the dorsal streamer.
    private sealed class Shoal(Mesh rest)
    {
        private readonly Mesh _mesh = new(rest.Vertices.ToArray(), rest.Indices);
        private readonly Swarm _swarm = new();
        public readonly List<Instance> Members = [];

        public void Draw(Scene scene, float phase)
        {
            if (Members.Count == 0) return;
            var source = rest.Vertices;
            var posed = _mesh.Vertices;
            for (int i = 0; i < source.Length; i++)
            {
                var (p, n, tint, uv) = source[i];
                float t = Max(0, .15f - p.X);
                var (s, c) = SinCos(phase - 4 * t);
                p.Z += .29f * t * t * s;
                n.X += n.Z * .58f * t * (s - 2 * t * c);
                posed[i] = new(p, n == default ? n : Vector3.Normalize(n), tint, uv);
            }
            _mesh.MarkVerticesChanged();
            _swarm.Draw(scene, _mesh, Members);
        }
    }

    private void Shoals(Scene scene, Shot shot)
    {
        foreach (var group in _fish) group.Members.Clear();
        for (int j = 0; j < 14; j++)
        {
            int side = j % 3 == 1 ? -1 : 1;
            float radius = j % 4 == 3 ? 4.8f : 12 + 3.14f * (j % 3);
            float heading = 2.399f * j + shot.Angle * side;
            float level = 3.05f + j * 3.32f % 6.12f + .45f * Cos(3 * shot.Angle + j);
            var tint = Color((j % 3) switch { 0 => 0xffda75, 1 => 0xff9887, _ => 0xb5f9fa });
            int count = 16 + j % 3 * 8;
            for (int i = 0; i < count; i++)
            {
                float offset = i * .3713f % 1;
                float a = heading + (offset - .5f) * .74f;
                float t = i * 2.4f + j + .42f * Sin(shot.Angle * 4 + i);
                float w = .38f + .93f * Sin(offset * PI);
                float r = radius + w * Sin(t);
                var p = new Vector3(r * Cos(a), level + w * Cos(t) + .24f * Sin(i * 1.17f), r * Sin(a));
                var margin = new Vector3(.52f); // Include the bent streamer.
                if (!Geometry.Visible(p - margin, p + margin, scene.ViewProjection)) continue;
                float dist = Vector3.Distance(shot.Eye, p);
                float size = (.205f + .271f * (i * .219f % 1)) * Math.Clamp((dist - 2) / 2, 0, 1);
                int group = (i + j) % _fish.Length;
                float beat = Sin(shot.Angle * 45 + Tau * group / _fish.Length);
                float yaw = -a - side * PI / 2 + .038f * beat;
                var model = CreateScale(size) * CreateFromYawPitchRoll(yaw, .08f * Cos(t), .12f * Sin(t))
                    * CreateTranslation(p);
                var color = Vector4.Lerp(tint, Color(0x2897aa), Math.Clamp((dist - 6) / 13, 0, 1));
                color *= new Vector4(1.46f, 1.49f, 1.56f, 1);
                if (size > 0) _fish[group].Members.Add(new(model, color));
            }
        }
        for (int i = 0; i < _fish.Length; i++)
            _fish[i].Draw(scene, shot.Angle * 45 + Tau * i / _fish.Length);
    }

    private void Water(Scene scene, Shot shot, CameraPose camera, float aspect)
    {
        var forward = Vector3.Normalize(camera.Target - shot.Eye);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        (float s, float c) = SinCos(camera.Roll);
        (right, up) = (c * right - s * up, c * up + s * right);
        float height = Tan(camera.FieldOfView / 2), width = height * aspect;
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
            var basePoint = new Vector3(x, -.4f, z);
            var middle = basePoint + ray * .5f;
            var extent = Vector3.Abs(ray) * .5f + Vector3.Abs(right) * w;
            if (!Geometry.Visible(middle - extent, middle + extent, scene.ViewProjection)) continue;
            var m = Basis(right * w, ray, Vector3.UnitZ, basePoint);
            _moving.Add(new(m, Color(i % 2 == 0 ? 0x78fff4 : 0x47dbf3, light * Min(1, (d - 2) / 4))));
        }
        _shafts.Draw(scene, Shaft, _moving);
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
            if (d < .75f || d > 19 || Abs(Vector3.Dot(right, delta)) > d * width + .09f ||
                Abs(Vector3.Dot(up, delta)) > d * height + .09f) continue;
            float flicker = .64f + .35f * Sin(i * .741f + time * 8);
            float r = (i % 17 == 0 ? .088f : .032f) * flicker;
            float alpha = Math.Clamp((d - .75f) / 1.5f, 0, 1) * Min(1, (19 - d) / 7) * flicker;
            alpha *= Min(1, Min(y, 13 - y));
            _moving.Add(new(Basis(right * r, up * r, forward, p), Color(0x94faff, alpha)));
        }
        _plankton.Draw(scene, Dust, _moving);
    }

    private static Matrix4x4 Basis(Vector3 x, Vector3 y, Vector3 z, Vector3 position) => new(
        x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, position.X, position.Y, position.Z, 1);
}
