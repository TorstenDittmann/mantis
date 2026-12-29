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
    static TextureMap FabricMap(string file) => Film(file) with { TexCoord = 1 };

    static Vector3 Crumple(Vector3 p, Structure? cage) => cage?.Skin(p) ?? p;
    TextureMap? silt;
    static readonly Lazy<Dictionary<string, string>> surfaceFiles = new(() =>
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, "surfaces.txt")!;
        using var reader = new StreamReader(file);
        Dictionary<string, string> paths = [];
        while (reader.ReadLine() is { } line)
        {
            int at = line.IndexOf(' ');
            paths.Add(line[..at], "Surfaces/" + line[(at + 1)..] + ".mtex");
        }
        return paths;
    });

    static TextureMap SprayMask() =>
        new(Assets.StreamedImage(typeof(ProjectGame).Assembly, surfaceFiles.Value["spray"], 2.4f, 256), Anisotropy: 4);

    // Use the original panel layout for texture projection, then move each
    // speck with its underlying vertex after the structure deforms.
    Mesh Deposit(Mesh[] parts)
    {
        var vertices = new Vertex[parts.Sum(part => part.VertexCount)];
        var triangles = new uint[parts.Sum(part => part.IndexCount)];
        int vertexAt = 0, indexAt = 0;
        foreach (var part in parts)
        {
            uint first = (uint)vertexAt;
            foreach (var vertex in part.Vertices)
            {
                var p = vertex.Position;
                var n = vertex.Normal;
                float top = 1 - Math.Clamp((p.Y - .77f) * 1.12f, 0, .96f);
                float arch = Math.Clamp(1 - Abs(Abs(p.Z) - 1.26f) * 1.2f, 0, 1);
                float exposed = .49f + .36f * arch + .15f * Abs(n.Z);
                var uv = new Vector2(.5f + p.X * .49f + p.Z * .413f, Math.Clamp(1 - p.Y / 1.58f, .025f, .983f));
                vertices[vertexAt++] = new(p + n * .0024f, n, new(1, 1, 1, top * exposed), uv);
            }
            foreach (uint k in part.Indices) triangles[indexAt++] = first + k;
        }
        return new(vertices, triangles)
        {
            Maps = new SurfaceMaps(silt ??= SprayMask(), Alpha: AlphaMode.Blend),
            Material = new PbrMaterial(Vector4.One, 0, .94f),
            Uv1 = new Vector2[vertices.Length]
        };
    }
    // Sculta writes every named part at the vehicle origin. Keep its authoring
    // hierarchy in the GLB, but submit one mesh for each material and finish.
    static Mesh[] Assemble(IEnumerable<Mesh> parts)
    {
        return [.. parts.GroupBy(m => (m.Material, m.Maps, m.Surface)).Select(group =>
        {
            var pieces = group.ToArray();
            if (pieces.Length == 1) return pieces[0];
            var vertices = new Vertex[pieces.Sum(p => p.VertexCount)];
            var indices = new uint[pieces.Sum(p => p.IndexCount)];
            var detail = new Vector2[vertices.Length];
            int offset = 0, at = 0;
            foreach (var piece in pieces)
            {
                piece.Vertices.CopyTo(vertices, offset);
                piece.Uv1?.CopyTo(detail, offset);
                foreach (uint index in piece.Indices) indices[at++] = index + (uint)offset;
                offset += piece.VertexCount;
            }
            return new Mesh(vertices, indices) { Material = group.Key.Material, Maps = group.Key.Maps,
                Surface = group.Key.Surface, Uv1 = detail };
        })];
    }

    readonly DynamicInstances bodyPose = new(1), dirtPose = new(1), wheelPoses = new(4), carriers = new(4);
    readonly DynamicInstances forgedPoses = new(4);
    readonly DynamicInstances platePose = new(1), logoPose = new(1);
    Mesh[]? rims, wheelDetail;
    Mesh caliper = null!, lettering = null!;
    ModelScene? wheelSource;

    void Badges(Scene scene, Matrix4x4 frame)
    {
        // The newer shells have lettering integrated into the deformable skin.
        if (car.Model >= 2) return;
        // The backing panels already cast the silhouette of these raised letters.
        var mount = Crumple(car.Coupe ? new(0, .639f, 2.20f) : new(0, .708f, 2.021f), car.Cage);
        platePose[0] = new(CreateTranslation(mount) * frame, Coal);
        scene.Batches.Add(platePose.Bind(plate, RenderPass.Color));
        if (car.Coupe) return;
        logoPose[0] = new(CreateRotationX(-.69f) * CreateTranslation(Crumple(new(0, 1.084f, 1.733f), car.Cage)) * frame, Snow);
        scene.Batches.Add(logoPose.Bind(logo, RenderPass.Color));
    }

    Mesh Sidewall()
    {
        var letters = Paint(Solid.Text("NORTHLINE", library!.Font("race"), .045f, .002f, true));
        var points = letters.Vertices;
        List<uint> front = [];
        for (int i = 0; i < letters.IndexCount; i += 3)
        {
            uint a = letters.Indices[i], b = letters.Indices[i + 1], c = letters.Indices[i + 2];
            if (points[a].Normal.Z > .99f) { front.Add(a); front.Add(b); front.Add(c); }
        }
        // Make the printed face follow the rolling radius. Local +Y faces
        // out of the rim after Sculta's Z-up to Y-up conversion.
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i].Position;
            float a = p.X / .282f, r = p.Y + .266f;
            points[i] = new(new(r * Sin(a), .135f + p.Z, -r * Cos(a)), Vector3.UnitY, Vector4.One, default);
        }
        // Opposing prints with the same curvature and rolling axis.
        var both = new Vertex[2 * points.Length];
        points.CopyTo(both, 0);
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i].Position;
            both[points.Length + i] = points[i] with { Position = new(-p.X, p.Y, -p.Z) };
        }
        int n = front.Count;
        for (int i = 0; i < n; i++) front.Add(front[i] + (uint)points.Length);
        return new(both, [.. front]) { Material = new PbrMaterial(new(.76f, .636f, .39f, 1), 0, .72f) };
    }

    void Wheels(Scene scene, Matrix4x4 frame, Matrix4x4 chassis, in Car before, in Car current, float blend)
    {
        if (wheelSource != wheel)
        {
            wheelSource = wheel;
            static bool Basic(ModelPrimitive part) => part.MeshName is "Tyre" or "Rim" or "Spokes" or "Boss" or "Disc";
            rims = Assemble(wheel.Primitives.Where(Basic).Select(WheelFinish));
            wheelDetail = Assemble(wheel.Primitives.Where(p => !Basic(p) && p.MeshName != "Caliper").Select(WheelFinish));
            caliper = wheel.Primitives.Single(p => p.MeshName == "Caliper").Mesh;
            lettering = Sidewall();
        }
        // Multiply out the shared alloy tint for silver, graphite and steel.
        Vector4 finish = current.Model switch
        {
            2 => new Vector4(.934f, .857f, .72f, 1) / ForgedGold,
            3 => new Vector4(.112f, .119f, .126f, 1) / ForgedGold,
            4 => new Vector4(.43f, .475f, .535f, 1) / ForgedGold,
            _ => Vector4.One
        };
        for (int i = 0; i < 4; i++)
        {
            int side = (i & 1) == 0 ? -1 : 1;
            float hub = current.Tumbling ? 0 : float.Lerp(before.Hubs[i], current.Hubs[i], blend);
            float yaw = (i < 2 ? -current.WheelAngle : 0) - current.Toe[i];
            var mount = CreateRotationY(yaw) * CreateTranslation(side * .861f, .36f + hub, i < 2 ? -1.26f : 1.26f)
                * (current.Tumbling ? frame : chassis);
            var axis = CreateRotationZ(-side * PI / 2);
            carriers[i] = new(axis * mount, Vector4.One);
            wheelPoses[i] = new(axis * CreateRotationX(-float.Lerp(before.WheelSpin[i], current.WheelSpin[i], blend))
                * mount, Vector4.One);
            forgedPoses[i] = wheelPoses[i] with { Color = finish };
        }
        foreach (var part in rims!)
            scene.Batches.Add((part.Material?.BaseColor == ForgedGold ? forgedPoses : wheelPoses).Bind(part));
        bool close = countdown < 0 && !cameraChosen || car.Camera == 6 || car.Tumbling;
        if (!close && (_detail == Detail.Low || car.Camera is 1 or 2 or 3 or 4)) return;
        // Keep the tyre, rim, hub, spokes and disc in the sun maps. The fine
        // tread, fasteners and drilled holes fit inside their projected depth.
        var passes = close || _detail == Detail.Ultra ? RenderPass.Both : RenderPass.Color;
        scene.Batches.Add(carriers.Bind(caliper, passes));
        foreach (var part in wheelDetail!) scene.Batches.Add(wheelPoses.Bind(part, passes));
        if (close || _detail == Detail.Ultra) scene.Batches.Add(wheelPoses.Bind(lettering, RenderPass.Color));
    }

    static readonly Vector3 RunningLight = new(.55f, .003f, .0008f);
    sealed record Skin(Mesh[] Panels, Mesh Deposit, Mesh Stop, Mesh BrightStop)
    {
        public readonly Vertex[] Clean = [.. Deposit.Vertices];
        public readonly Vertex[][] Rest = [.. Panels.Select(p => p.Vertices.ToArray())];
        public int Revision = -1;
        public Structure? Cage;
        DamageBuffer? damage;

        public void Deform(Structure? cage, int revision, bool coupe, bool settling)
        {
            // Cancel partial work on reset. A second strike on the same cage
            // queues its latest shape once the current snapshot is visible.
            if (cage != Cage) damage?.Cancel();
            if (damage?.Pending == true)
            {
                damage.Advance(this);
                return;
            }
            if (settling || Cage == cage && Revision == revision) return;
            Cage = cage;
            Revision = revision;
            if (OperatingSystem.IsBrowser() && cage != null)
            {
                damage ??= new DamageBuffer(coupe);
                damage.Start(cage);
                damage.Advance(this);
                return;
            }
            BendPanel(Deposit, Clean, cage);
            for (int i = 0; i < Panels.Length; i++) BendPanel(Panels[i], Rest[i], cage);
        }
    }

    // The browser submits sound and graphics on one thread. Bending every
    // vertex on impact can starve the mixer for hundreds of milliseconds.
    // Freeze the 45 offsets and stage complete panels off-screen so body,
    // lamps and dirt all receive the same deformation on the same frame.
    sealed class DamageBuffer(bool coupe)
    {
        // Grow the scratch space inside the draw budget. One contiguous
        // allocation would clear about 4 MiB on the first hit. Retain these
        // blocks for later impacts without allocating them at startup.
        const int Block = 1024;
        readonly List<Vertex[]> next = [];
        readonly Vector3[] frozen = new Vector3[Structure.Count];
        readonly float half = Structure.Half(coupe);
        int part, vertex, written;
        public bool Pending { get; private set; }
        public void Cancel() => Pending = false;
        public void Start(Structure cage)
        {
            cage.Offset.CopyTo(frozen, 0);
            part = vertex = written = 0;
            Pending = true;
        }

        public void Advance(Skin target)
        {
            if (part <= target.Rest.Length)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                while (part <= target.Rest.Length)
                {
                    var rest = part == 0 ? target.Clean : target.Rest[part - 1];
                    while (vertex < rest.Length)
                    {
                        int block = written / Block, index = written % Block;
                        if (block == next.Count) next.Add(new Vertex[Block]);
                        var output = next[block];
                        int count = Math.Min(rest.Length - vertex, 128 - written % 128);
                        for (int i = 0; i < count; i++)
                            output[index + i] = Structure.Bend(rest[vertex + i], frozen, half);
                        vertex += count;
                        written += count;
                        if (System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 4)
                            return;
                    }
                    vertex = 0;
                    part++;
                }
                // Updating all bounds and uploading the mesh consumes its
                // own draw. Keep the last vertex slice off that frame.
                return;
            }
            int offset = 0;
            void Publish(Mesh mesh)
            {
                var vertices = mesh.Vertices;
                for (int at = 0; at < vertices.Length;)
                {
                    int count = Math.Min(vertices.Length - at, Block - offset % Block);
                    Array.Copy(next[offset / Block], offset % Block, vertices, at, count);
                    offset += count;
                    at += count;
                }
                mesh.MarkVerticesChanged();
            }
            Publish(target.Deposit);
            foreach (var mesh in target.Panels) Publish(mesh);
            Pending = false;
        }
    }
    readonly Skin?[] skins = new Skin?[Garage.Length];

    Skin Coachwork(int model)
    {
        ref var cached = ref skins[model];
        if (cached == null)
        {
            bool gt = model == 1;
            var source = gt ? coupe : body;
            // Prepare long edges once on selection. A first contact can now
            // update the same vertex buffers without rebuilding any topology.
            var parts = model >= 2 ? NewShell(model) :
                source.Primitives.Select(part => (part.MeshName, Mesh: Panel(part, gt))).ToArray();
            var deposit = Deposit([.. parts.Where(p => p.MeshName is
                "Body" or "Hull" or "Flares" or "Fenders" or "Liners" or "Sill" or "Sills" or "Flaps" or "FlareFoot" or
                "Diffuser" or "RearLip" or "BackRubber" or "Buffer" or "Tail" or "Panel" or "Plate" or "Intake" or "Grille")
                .Select(p => p.Mesh)]);
            var panels = Assemble(parts.Select(p => p.Mesh));
            var stop = panels.Single(p => p.Material!.Value.Emissive == RunningLight);
            Mesh brightStop = new(stop.Vertices, stop.Indices)
            {
                Material = stop.Material!.Value with { Emissive = new(4.8f, .034f, .006f) },
                Maps = stop.Maps, Uv1 = stop.Uv1
            };
            cached = new(panels, deposit, stop, brightStop);
        }
        return cached;
    }

    void Shell(Scene scene, Matrix4x4 frame)
    {
        var skin = Coachwork(car.Model);
        var (panels, deposit, stop, brightStop) = skin;
        var cage = car.Cage is { Peak: > .001f } ? car.Cage : null;
        // In Casual web play, let the initial impact settle for eight ticks
        // and skin the car once per collision. The full cage keeps solving
        // every step. A fresh vehicle must also restore the straight panels.
        bool quick = car.Casual && OperatingSystem.IsBrowser();
        if (quick && car.Crashes == 0) cage = null;
        int shape = cage == null ? -1 : quick ? car.Crashes : cage.Revision;
        skin.Deform(cage, shape, car.Coupe, quick && cage != null && car.ContactDelay > 3);
        if (car.Soiling > .005f)
        {
            Vector3 pigment = car.Stage switch { 1 => new(1.58f, 1.81f, 2.24f), 2 => new(.41f, .21f, .095f), _ => new(.93f, .77f, .60f) };
            dirtPose[0] = new(frame, new Vector4(pigment, .89f * Sqrt(car.Soiling)));
            scene.Batches.Add(dirtPose.Bind(deposit, RenderPass.Transparent));
        }
        bodyPose[0] = new(frame, Vector4.One);
        foreach (var panel in panels)
        {
            var mesh = car.Brake && panel == stop ? brightStop : panel;
            scene.Batches.Add(bodyPose.Bind(mesh, mesh.Maps?.Translucent == true ? RenderPass.Transparent : RenderPass.Both));
        }
    }

    TextureMap? ocean, scarlet;
    static TextureMap Film(string name)
    {
        float span = name switch
        {
            "ocean" or "scarlet" => 4.6f,
            "forest-track" or "forest-normal" => 9.1f,
            "flake" or "twill" => .35f,
            _ when name.StartsWith("fan-", StringComparison.Ordinal) => 2,
            _ => 4
        };
        return new(Assets.StreamedImage(typeof(ProjectGame).Assembly, surfaceFiles.Value[name], span, 256), Anisotropy: 8);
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
            var a = m.Vertices[m.Indices[i]];
            var b = m.Vertices[m.Indices[i + 1]];
            var c = m.Vertices[m.Indices[i + 2]];
            // Side sponsors cannot run across the horizontal bonnet.
            // Pick a plain patch of the very same vinyl for the top faces.
            bool top = a.Normal.Y + b.Normal.Y + c.Normal.Y > 2 && a.Position.Z + b.Position.Z + c.Position.Z < -1.5f;
            int side = top ? 2 : a.Position.X + b.Position.X + c.Position.X > 0 ? 1 : 0;
            for (int j = i; j < i + 3; j++)
            {
                uint index = m.Indices[j];
                if (!lookup.TryGetValue((index, side), out uint id))
                {
                    lookup[(index, side)] = id = (uint)points.Count;
                    var v = m.Vertices[index];
                    var p = v.Position;
                    float y = Math.Clamp((1.12f - p.Y) / 1.15f, .01f, .99f);
                    points.Add(v with { Color = Vector4.One, UV = top ? new(.04f, .025f) : new(.5f + p.Z / 4.6f, .5f * (y + side)) });
                    detail.Add(m.Uv1?[index] ?? default);
                }
                triangles[j] = id;
            }
        }
        return new([.. points], triangles) { Maps = new SurfaceMaps(film, m.Maps?.Normal), Uv1 = [.. detail], Surface = m.Surface };
    }

    Mesh Panel(ModelPrimitive part, bool gt)
    {
        var mesh = Geometry.RemoveDegenerateTriangles(part.Mesh);
        var mat = mesh.Material!.Value;
        mat = part.MaterialName switch
        {
            "Smoke" => mat with { BaseColor = new(.017f, .036f, .047f, .63f), Metallic = .36f, Roughness = .073f },
            "Lens" => mat with { Emissive = new(.62f, .76f, .97f), Roughness = .075f, NormalScale = .014f },
            "Graphite" => mat with { Roughness = .395f, NormalScale = .18f },
            "Signal" => mat with { Emissive = RunningLight },
            "Silvered" => mat with { NormalScale = 0 },
            "Garnet" => mat with { BaseColor = new(.098f, .0014f, .0026f, 1), Metallic = .39f, Roughness = .13f, NormalScale = .013f },
            "Ruby" => mat with { Roughness = .31f },
            "Atlantic" or "Rosso" => mat with { Metallic = .31f, Roughness = .166f, NormalScale = .058f },
            "Pearl" => mat with { NormalScale = .075f },
            _ => mat
        };
        if (part.MaterialName == "Smoke")
            mesh = new Mesh(mesh.Vertices, mesh.Indices) { Maps = new SurfaceMaps(Alpha: AlphaMode.Blend), Uv1 = new Vector2[mesh.Vertices.Length] };
        if (part.MeshName is "Body" or "Hull" or "Flares" or "Fenders")
        {
            mesh = Wrap(mesh, gt ? scarlet ??= Film("scarlet") : ocean ??= Film("ocean"));
            mat = mat with { BaseColor = Vector4.One, Roughness = .205f, Metallic = .39f, NormalScale = .032f };
        }
        List<Vertex> verts = [.. mesh.Vertices];
        List<Vector2> uv = mesh.Uv1 == null ? new(new Vector2[verts.Count]) : [.. mesh.Uv1];
        List<uint> indices = [];
        Dictionary<(int, int), int> middle = [];
        float Distance(int i, int j) => Vector3.DistanceSquared(verts[i].Position, verts[j].Position);
        void Split(int a, int b, int c, int level)
        {
            float ab = Distance(a, b), bc = Distance(b, c), ca = Distance(c, a);
            if (level >= 6 || Max(ab, Max(bc, ca)) < .095f)
            { indices.Add((uint)a); indices.Add((uint)b); indices.Add((uint)c); return; }
            if (bc > ab && bc >= ca) (a, b, c) = (b, c, a);
            else if (ca > ab) (a, b, c) = (c, a, b);
            var key = (Math.Min(a, b), Math.Max(a, b));
            if (!middle.TryGetValue(key, out int m))
            {
                m = verts.Count;
                middle[key] = m;
                var x = verts[a]; var y = verts[b];
                verts.Add(new((x.Position + y.Position) * .5f, x.Normal == -y.Normal ? x.Normal : Vector3.Normalize(x.Normal + y.Normal), (x.Color + y.Color) * .5f, (x.UV + y.UV) * .5f));
                uv.Add((uv[a] + uv[b]) * .5f);
            }
            Split(a, m, c, level + 1); Split(m, b, c, level + 1);
        }
        for (int j = 0; j < mesh.Indices.Length; j += 3) Split((int)mesh.Indices[j], (int)mesh.Indices[j + 1], (int)mesh.Indices[j + 2], 0);
        FinishPanel(part, gt, verts, indices, uv);
        return new([.. verts], [.. indices]) { Material = mat, Maps = mesh.Maps, Uv1 = [.. uv], Surface = mesh.Surface };
    }
    sealed partial class Structure
    {
        // Evaluate the same trilinear cage and crease as Skin, with their
        // spatial derivatives. One lookup per vertex replaces three finite
        // difference samples and keeps the pressed flanks smooth after impact.
        public Vertex Bend(in Vertex vertex) => Bend(vertex, Offset, half);

        public static Vertex Bend(in Vertex vertex, Vector3[] offsets, float half)
        {
            var p = vertex.Position;
            float u = Math.Clamp(1 + p.X / .76f, 0, 2);
            float v = Math.Clamp(2 + 2 * p.Z / half, 0, 4);
            float w = Math.Clamp((p.Y - .31f) / .48f, 0, 2);
            int x = Math.Min(1, (int)u), z = Math.Min(3, (int)v), y = Math.Min(1, (int)w);
            int i = x + 3 * z + y * 15;
            float a = u - x, b = v - z, c = w - y;
            Vector3 Row(int k) => Vector3.Lerp(offsets[k], offsets[k + 1], a);
            Vector3 SpanX(int k) => offsets[k + 1] - offsets[k];
            var r0 = Row(i); var r1 = Row(i + 3); var r2 = Row(i + 15); var r3 = Row(i + 18);
            var low = Vector3.Lerp(r0, r1, b);
            var high = Vector3.Lerp(r2, r3, b);
            var d = Vector3.Lerp(low, high, c);
            Vector3 dx = u is > 0 and < 2 ? Vector3.Lerp(Vector3.Lerp(SpanX(i), SpanX(i + 3), b),
                Vector3.Lerp(SpanX(i + 15), SpanX(i + 18), b), c) / .76f : default;
            Vector3 dy = w is > 0 and < 2 ? (high - low) / .48f : default;
            Vector3 dz = v is > 0 and < 4 ? Vector3.Lerp(r1 - r0, r3 - r2, c) * (2 / half) : default;
            var (sa, ca) = SinCos(20 * p.Z + 12 * p.X);
            var (sb, cb) = SinCos(17 * p.Y);
            float e = d.LengthSquared(), crease = e * sa * cb;
            var fold = new Vector3(.13f * p.X, .32f, -.09f * p.Z);
            var q = p + d + fold * crease;
            dx += Vector3.UnitX * (1 + .13f * crease) + fold * (2 * Vector3.Dot(d, dx) * sa * cb + e * 12 * ca * cb);
            dy += Vector3.UnitY + fold * (2 * Vector3.Dot(d, dy) * sa * cb - e * 17 * sa * sb);
            dz += Vector3.UnitZ * (1 - .09f * crease) + fold * (2 * Vector3.Dot(d, dz) * sa * cb + e * 20 * ca * cb);
            var n = vertex.Normal;
            var normal = n.X * Vector3.Cross(dy, dz) + n.Y * Vector3.Cross(dz, dx) + n.Z * Vector3.Cross(dx, dy);
            float shade = 1 - Math.Clamp((Vector3.Distance(p, q) - .05f) * 3, 0, .72f);
            return vertex with { Position = q, Normal = normal.LengthSquared() > 1e-12f ? Vector3.Normalize(normal) : n,
                Color = vertex.Color * new Vector4(shade, shade, shade, 1) };
        }
    }

    static void BendPanel(Mesh panel, Vertex[] rest, Structure? dents)
    {
        var verts = panel.Vertices;
        if (dents == null) rest.CopyTo(verts, 0);
        else for (int i = 0; i < verts.Length; i++) verts[i] = dents.Bend(rest[i]);
        panel.MarkVerticesChanged();
    }

    readonly DynamicInstances?[] shards = new DynamicInstances?[25];
    void Fragments(Scene scene, Matrix4x4 frame)
    {
        if (car.Crashes == 0 || car.Impact < .001f) return;
        float t = -Log(car.Impact / Max(.001f, initialHit)) / 10.46f;
        if (t < 0 || t > .69f) return;
        Span<Instance> visible = stackalloc Instance[24];
        int count = 0;
        for (int i = 0; i < visible.Length; i++)
        {
            var dir = new Vector3(Sin(i * 13), .5f + 1.4f * Abs(Cos(i * 7)), Cos(i * 17));
            var p = car.ContactPoint + dir * t * (1 + initialHit * 3) + new Vector3(0, -4.905f * t * t, car.Speed * t);
            if (p.Y < 0) continue;
            visible[count++] = new(CreateScale(.013f, .009f, .031f + .041f * initialHit) * CreateRotationX(i + t * 24) * CreateTranslation(p) * frame,
                i % 4 == 0 ? new(3.5f, 1.4f, .08f, 1) : Coal);
        }
        if (count == 0) return;
        var debris = shards[count] ??= new DynamicInstances(count);
        for (int i = 0; i < count; i++) debris[i] = visible[i];
        scene.Batches.Add(debris.Bind(trim, RenderPass.Color));
    }
    float initialHit;
}
