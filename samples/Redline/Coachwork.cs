using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    readonly LiveReflection garage = new(new(0, 1.31f, 0), new(3.6f, 2.4f, 4), .65f, 128) { Layers = 1 };
    TextureMap? enamel, weave;
    static TextureMap Detail(string file)
    {
        using var stream = Assets.Open(typeof(ProjectGame).Assembly, file + ".jpg")!;
        var atlas = Assets.ReadJpeg(stream);
        if (atlas.Width != 4096 || atlas.Height != 4096) throw new InvalidDataException(file);
        return new(atlas, TexCoord: 1, Anisotropy: 8);
    }

    static Vector3 Crumple(Vector3 p, Structure? cage) => cage?.Skin(p) ?? p;
    Mesh[]? panels;
    Mesh? deposit;
    TextureMap? silt;
    static TextureMap SprayMask()
    {
        using var input = Assets.Open(typeof(ProjectGame).Assembly, "spray.png")!;
        return new(Assets.ReadPng(input), Anisotropy: 4);
    }

    // Use the original panel layout for texture projection, then move each
    // speck with its underlying vertex after the structure deforms.
    Mesh Deposit(Mesh[] parts)
    {
        List<Vertex> vertices = [];
        List<uint> triangles = [];
        foreach (var part in parts)
        {
            uint first = (uint)vertices.Count;
            foreach (var vertex in part.Vertices)
            {
                var p = vertex.Position;
                var n = vertex.Normal;
                float top = 1 - Math.Clamp((p.Y - .77f) * 1.12f, 0, .96f);
                float arch = Math.Clamp(1 - Abs(Abs(p.Z) - 1.26f) * 1.2f, 0, 1);
                float exposed = .49f + .36f * arch + .15f * Abs(n.Z);
                var uv = new Vector2(.5f + p.X * .49f + p.Z * .413f, Math.Clamp(1 - p.Y / 1.58f, .025f, .983f));
                vertices.Add(new(p + n * .0024f, n, new(1, 1, 1, top * exposed), uv));
            }
            foreach (uint k in part.Indices) triangles.Add(first + k);
        }
        return new([.. vertices], [.. triangles])
        {
            Maps = new SurfaceMaps(silt ??= SprayMask(), Alpha: AlphaMode.Blend),
            Material = new PbrMaterial(Vector4.One, 0, .94f),
            Uv1 = new Vector2[vertices.Count]
        };
    }
    Vertex[]? cleanDeposit;
    Vertex[][]? originals;
    int revision;
    Structure? panelCage;
    ModelScene? panelSource;
    void Shell(Scene scene, Matrix4x4 frame)
    {
        var source = car.Coupe ? coupe : body;
        var cage = car.Cage is { Peak: > .001f } ? car.Cage : null;
        if (panels == null || panelCage != cage || panelSource != source)
        {
            panelSource = source;
            panelCage = cage;
            var parts = source.Primitives.Where(p => p.MeshName is not ("Flash" or "Pinstripe" or "RacePlate" or "Lower" or "SpeedLine" or "Roundel")).ToArray();
            panels = [.. parts.Select(p => Panel(p, cage != null))];
            deposit = Deposit([..panels.Where((_,i)=>parts[i].MeshName is
                "Body" or "Hull" or "Flares" or "Fenders" or "Liners" or "Sill" or "Sills" or "Flaps" or
                "Diffuser" or "RearLip" or "BackRubber" or "Buffer" or "Tail" or "Panel" or "Plate" or "Intake" or "Grille")]);
            cleanDeposit = cage == null ? null : deposit.Vertices.ToArray();
            originals = cage == null ? null : [.. panels.Select(p => p.Vertices.ToArray())];
            revision = -1;
        }
        if (cage != null && revision != cage.Revision)
        {
            revision = cage.Revision;
            BendPanel(deposit!, cleanDeposit!, cage);
            for (int i = 0; i < panels.Length; i++) BendPanel(panels[i], originals![i], cage);
        }
        if (car.Soiling > .005f)
        {
            Vector3 pigment = car.Stage switch { 1 => new(1.58f, 1.81f, 2.24f), 2 => new(.41f, .21f, .095f), _ => new(.93f, .77f, .60f) };
            float opacity = .89f * Sqrt(car.Soiling);
            scene.Batches.Add(new Batch(deposit!, [new(frame, new Vector4(pigment, opacity))]) { Layers = 2, Passes = RenderPass.Transparent });
        }
        foreach (var panel in panels) scene.Batches.Add(new Batch(panel, [new(frame, Vector4.One)]) { Layers = 2, Passes = panel.Maps?.Alpha == AlphaMode.Blend ? RenderPass.Transparent : RenderPass.Both });
    }

    // Sculta exports these parts at a shared origin. Split long edges of
    // the flat panels before bending them. Reuse buffers between impacts.
    TextureMap? ocean, scarlet;
    static TextureMap Film(string name)
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, name + ".jpg")!;
        return new(Assets.ReadJpeg(file), Anisotropy: 8);
    }

    // Separate atlas rows keep lettering legible on both flanks. Split shared
    // vertices at the centreline so no triangle samples the opposite row.
    static Mesh Wrap(Mesh m, TextureMap film)
    {
        List<Vertex> points = [];
        List<Vector2> detail = [];
        var lookup = new Dictionary<(uint, int), uint>();
        uint[] triangles = new uint[m.Indices.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            float X(int j) => m.Vertices[m.Indices[i + j]].Position.X;
            int side = X(0) + X(1) + X(2) > 0 ? 1 : 0;
            for (int j = i; j < i + 3; j++)
            {
                uint index = m.Indices[j];
                if (!lookup.TryGetValue((index, side), out uint id))
                {
                    lookup[(index, side)] = id = (uint)points.Count;
                    var v = m.Vertices[index];
                    var p = v.Position;
                    float y = Math.Clamp((1.12f - p.Y) / 1.15f, .01f, .99f);
                    points.Add(v with { Color = Vector4.One, UV = new(.5f + p.Z / 4.6f, .5f * (y + side)) });
                    detail.Add(m.Uv1?[index] ?? default);
                }
                triangles[j] = id;
            }
        }
        return new([.. points], triangles) { Maps = new SurfaceMaps(film, m.Maps?.Normal), Uv1 = [.. detail], Surface = m.Surface };
    }

    Mesh Panel(ModelPrimitive part, bool flexible)
    {
        var mesh = Geometry.RemoveDegenerateTriangles(part.Mesh);
        var mat = mesh.Material!.Value;
        mat = part.MaterialName switch
        {
            "Smoke" => mat with { BaseColor = new(.025f, .063f, .081f, .703f), Metallic = .46f, Roughness = .109f },
            "Lens" => mat with { Emissive = new(.63f, .76f, 1) },
            "Graphite" => mat with { Roughness = .49f, NormalScale = .28f },
            "Ruby" => mat with { Emissive = new(.49f, .008f, .003f) },
            "Atlantic" or "Rosso" => mat with { Metallic = .37f, Roughness = .195f, NormalScale = .18f },
            "Pearl" => mat with { NormalScale = .24f },
            _ => mat
        };
        if (part.MaterialName == "Smoke")
            mesh = new Mesh(mesh.Vertices, mesh.Indices) { Maps = new SurfaceMaps(Alpha: AlphaMode.Blend), Uv1 = new Vector2[mesh.Vertices.Length] };
        if (part.MeshName is "Body" or "Hull" or "Flares" or "Fenders")
        {
            mesh = Wrap(mesh, car.Coupe ? scarlet ??= Film("scarlet") : ocean ??= Film("ocean"));
            mat = mat with { BaseColor = Vector4.One, Roughness = .225f, Metallic = .25f };
        }
        if (!flexible) return new(mesh.Vertices, mesh.Indices) { Material = mat, Maps = mesh.Maps, Uv1 = mesh.Uv1, Surface = mesh.Surface };
        List<Vertex> verts = [.. mesh.Vertices];
        List<Vector2> uv = mesh.Uv1 == null ? new(new Vector2[verts.Count]) : [.. mesh.Uv1];
        List<uint> indices = [];
        Dictionary<(int, int), int> middle = [];
        float Distance(int i, int j) => Vector3.DistanceSquared(verts[i].Position, verts[j].Position);
        void Split(int a, int b, int c, int level)
        {
            float ab = Distance(a, b), bc = Distance(b, c), ca = Distance(c, a);
            if (level >= 7 || Max(ab, Max(bc, ca)) < .038f)
            { indices.Add((uint)a); indices.Add((uint)b); indices.Add((uint)c); return; }
            if (bc > ab && bc >= ca) (a, b, c) = (b, c, a);
            else if (ca > ab) (a, b, c) = (c, a, b);
            var key = (Math.Min(a, b), Math.Max(a, b));
            if (!middle.TryGetValue(key, out int m))
            {
                m = verts.Count;
                middle[key] = m;
                var x = verts[a]; var y = verts[b];
                verts.Add(new((x.Position + y.Position) * .5f, Vector3.Normalize(x.Normal + y.Normal), (x.Color + y.Color) * .5f, (x.UV + y.UV) * .5f));
                uv.Add((uv[a] + uv[b]) * .5f);
            }
            Split(a, m, c, level + 1); Split(m, b, c, level + 1);
        }
        for (int j = 0; j < mesh.Indices.Length; j += 3) Split((int)mesh.Indices[j], (int)mesh.Indices[j + 1], (int)mesh.Indices[j + 2], 0);
        return new([.. verts], [.. indices]) { Material = mat, Maps = mesh.Maps, Uv1 = [.. uv], Surface = mesh.Surface };
    }
    static void BendPanel(Mesh panel, Vertex[] rest, Structure dents)
    {
        var verts = panel.Vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            var vertex = rest[i]; var p = vertex.Position;
            var q = Crumple(p, dents);
            var n = vertex.Normal;
            var t = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) < .94f ? Vector3.UnitY : Vector3.UnitX));
            var b = Vector3.Cross(n, t);
            var normal = Vector3.Normalize(Vector3.Cross(Crumple(p + .002f * t, dents) - q, Crumple(p + .002f * b, dents) - q));
            float scuff = Math.Clamp((Vector3.Distance(p, q) - .05f) * 3, 0, .72f);
            verts[i] = vertex with { Position = q, Normal = normal, Color = vertex.Color * new Vector4(1 - scuff, 1 - scuff, 1 - scuff, 1) };
        }
        panel.MarkVerticesChanged();
    }

    void Fragments(Scene scene, Matrix4x4 frame)
    {
        if (car.Crashes == 0 || car.Impact < .001f) return;
        float t = -Log(car.Impact / Max(.001f, initialHit)) / 10.46f;
        if (t < 0 || t > .69f) return;
        for (int i = 0; i < 24; i++)
        {
            var dir = new Vector3(Sin(i * 13), .5f + 1.4f * Abs(Cos(i * 7)), Cos(i * 17));
            var p = car.ContactPoint + dir * t * (1 + initialHit * 3) + new Vector3(0, -4.905f * t * t, car.Speed * t);
            if (p.Y < 0) continue;
            scene.Add(trim, CreateScale(.013f, .009f, .031f + .041f * initialHit) * CreateRotationX(i + t * 24) * CreateTranslation(p) * frame,
                i % 4 == 0 ? new(3.5f, 1.4f, .08f, 1) : Coal);
        }
    }
    float initialHit;
}
