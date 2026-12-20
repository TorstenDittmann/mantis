// How First Light appears on the standard Mantis hosts (Vulkan or Metal through WebGPU on the desktop, WebGPU in browsers).
// Each scene kind from the build gets an engine material; the frame sets the sun, sky, fog and grade.
partial class Film
{
    readonly Dictionary<Mesh, Mesh> dressed = new();
    List<Batch>? fixedBatches;
    readonly List<Batch> floor = [];

    static PbrMaterial Pbr(float r, float g, float b, float metallic, float roughness, Vector3 emission = default) =>
        new(new(r, g, b, 1), metallic, roughness, emission);

    // The material of each kind. Kinds are listed in Film.Add calls and Knight.cs.
    static PbrMaterial MaterialOf(int kind) => kind switch
    {
        1 => Pbr(.16f, .12f, .08f, 0, .92f),
        2 => Pbr(.2f, .16f, .11f, 0, .86f),
        3 => Pbr(.05f, .12f, .03f, 0, .6f),
        4 => Pbr(.3f, .31f, .3f, 0, .82f),
        6 => Pbr(.01f, .04f, .045f, 0, .08f),
        7 => Pbr(0, 0, 0, 0, 1, new(2.3f, 1.11f, .32f)),
        9 => Pbr(.62f, .64f, .68f, 1, .3f),
        10 => Pbr(1, .7f, .3f, 1, .3f),
        11 or 13 => Pbr(.39f, .014f, .023f, 0, .9f),
        12 => Pbr(.08f, .05f, .03f, 0, .7f),
        14 => Pbr(.1f, .035f, .012f, 0, .45f),
        15 => Pbr(.03f, .06f, .03f, 0, .75f),
        16 => Pbr(.3f, .25f, .6f, 0, .6f),
        17 => Pbr(.5f, .35f, .2f, 0, .7f),
        18 => Pbr(.3f, .3f, .29f, 0, .85f),
        19 => Pbr(.02f, .05f, .05f, 0, .1f),
        20 or 22 => Pbr(.25f, .1f, .02f, 0, .7f),
        21 => Pbr(.026f, .019f, .014f, 0, .8f),
        _ => Pbr(.5f, .5f, .5f, 0, .8f),
    };

    // Measurement only: MANTIS_ROCK=plain swaps in the rock surface without its noise lookups, fast the cheaper noise.
    static readonly string RockSurface = Environment.GetEnvironmentVariable("MANTIS_ROCK") switch
    {
        "plain" => "rock-plain",
        "fast" => "rock-fast",
        "lattice" => "rock-lattice",
        _ => "rock"
    };

    readonly Dictionary<int, ShaderMaterial?> shading = new();
    ShaderMaterial? ShadingOf(int kind)
    {
        if (shading.TryGetValue(kind, out var done)) return done;
        ShaderMaterial Make(string id, params (string Name, float Value)[] values)
        {
            // Textured kinds start from the maps alone: white, and metallic as far as the map says.
            var material = assets.Surface(id).CreateMaterial(SetOf(kind) == null ? MaterialOf(kind) : Pbr(1, 1, 1, 1, 1));
            foreach (var (name, value) in values) material = material.With(name, value);
            return material;
        }
        return shading[kind] = kind switch
        {
            1 => Make("ground"),
            2 => Make("bark"),
            3 => Make("foliage", ("sway", 1)),
            4 => Make(RockSurface, ("pick", 0)),
            18 => Make(RockSurface, ("pick", 1)),
            6 => Make("water", ("pick", 0)),
            19 => Make("water", ("pick", 1)),
            9 => Make("steel", ("pick", 0)),
            10 => Make("steel", ("pick", 1)),
            11 => Make("wool", ("pick", 0)),
            13 => Make("wool", ("pick", 1)),
            12 => Make("lining"),
            14 => Make("hair"),
            15 => Make("conifer"),
            16 => Make("bloom", ("pick", 0), ("sway", 2)),
            17 => Make("bloom", ("pick", 1)),
            20 => Make("litter", ("pick", .4f)),
            22 => Make("litter", ("pick", .02f)),
            _ => null,
        };
    }

    // Some shaders read the model-space position, which the engine does not pass to a surface
    // function. Bake it into the free UV and colour channels of a copy of the vertices.
    static Vertex[] Baked(Mesh mesh, int kind)
    {
        var source = mesh.Vertices;
        Func<Vertex, Vertex>? bake = kind switch
        {
            2 => v => v with { UV = new(Atan2(v.Position.Z, v.Position.X) * .63662f, v.Position.Y * .54f) },
            3 or 20 or 22 => v => v with { UV = new(v.Position.X, v.Position.Y) },
            9 or 10 => v => v with { UV = new Vector2(v.Position.X + .78f * v.Position.Z, v.Position.Y - .27f * v.Position.Z) + new Vector2(.34f, .27f) * v.Color.Z },
            12 => v => v with { UV = new(v.Position.X * .51f - v.Position.Z, v.Position.Y + .27f * v.Position.Z), Color = new(v.Color.X, v.Position.Y, 0, 1) },
            16 or 17 => v => v with { UV = new(v.Position.X, v.Position.Y), Color = new(v.Position.Z, 0, 0, 1) },
            _ => null,
        };
        return bake == null ? source : source.Select(bake).ToArray();
    }

    // The scanned Poly Haven sets from Art/maps.glb: colour, normal, and occlusion-roughness-metal.
    static string? SetOf(int kind) => kind switch
    {
        1 => "ground", 2 => "bark", 4 => "moss", 18 => "cliff", 9 or 10 => "plate",
        11 or 13 => "linen", 12 => "leather", _ => null,
    };
    Dictionary<string, SurfaceMaps>? sets;
    // Both sides draw, as they do for the untextured shaders: the cape and scarf are single sheets.
    SurfaceMaps Set(string name) =>
        (sets ??= assets.Scene("maps").Primitives.ToDictionary(p => p.MeshName, p => p.Mesh.Maps! with { DoubleSided = true }))[name];

    Mesh Dress(Mesh mesh)
    {
        if (dressed.TryGetValue(mesh, out var done)) return done;
        int kind = kinds[mesh];
        var shader = ShadingOf(kind);
        Mesh look;
        if (shader == null) look = new Mesh(mesh.Vertices, mesh.Indices) { Material = MaterialOf(kind) };
        else if (SetOf(kind) is not { } set) look = new Mesh(Baked(mesh, kind), mesh.Indices) { Shading = shader };
        else
        {
            var (vertices, indices, uv1) = Mapped(mesh, kind);
            look = new Mesh(vertices, indices) { Shading = shader, Maps = Set(set), Uv1 = uv1 };
        }
        kinds[look] = kind;
        return dressed[mesh] = look;
    }

    // Texture coordinates in UV1, projected the way the original film shader placed each set.
    // The colour channel multiplies the sampled base colour, so any data it carried for the
    // shader moves into UV and the colour becomes white.
    static (Vertex[] Vertices, uint[] Indices, Vector2[] Uv1) Mapped(Mesh mesh, int kind)
    {
        var white = Vector4.One;
        Vertex[] Each(Func<Vertex, Vertex> f) => mesh.Vertices.Select(f).ToArray();
        switch (kind)
        {
            case 1:
                return (Each(v => v with { Color = white }), mesh.Indices, mesh.Vertices.Select(v => new Vector2(v.Position.X, v.Position.Z) * .53f).ToArray());
            case 2:
                return Wrapped(Baked(mesh, kind).Select(v => v with { Color = white }).ToArray(), mesh.Indices);
            case 4:
                return Planar(mesh, (p, axis) => (axis == 0 ? new Vector2(p.Z, p.Y) : axis == 1 ? new Vector2(p.X, p.Z) : new Vector2(p.X, p.Y)) * .71f);
            case 18:
                return Planar(mesh, (p, axis) =>
                {
                    if (axis == 1) return new Vector2(p.X, p.Z) * .07f;
                    float x = axis == 2 ? p.X : p.Z;
                    return new Vector2(x, -p.Y - .108f * x + .31f * Sin(.48f * x) + .09f * Sin(1.2f * x + .34f * p.Y)) * new Vector2(.053f, .063f);
                });
            case 9 or 10:
            {
                var baked = Baked(mesh, kind);
                return (baked.Select(v => v with { UV = new(v.Color.X, v.Color.Y), Color = white }).ToArray(), mesh.Indices, baked.Select(v => v.UV * 2.56f).ToArray());
            }
            case 12:
            {
                var baked = Baked(mesh, kind);
                return (baked.Select(v => v with { UV = new(v.Color.X, v.Color.Y), Color = white }).ToArray(), mesh.Indices, baked.Select(v => v.UV * 2.62f).ToArray());
            }
            case 13:
                // The cape is rewritten in place every frame, so it keeps its own vertex array.
                return (mesh.Vertices, mesh.Indices, mesh.Vertices.Select(v => v.UV * new Vector2(4, 5)).ToArray());
            default:
                return (Each(v => v with { Color = white }), mesh.Indices, mesh.Vertices.Select(v => v.UV * new Vector2(4, 5)).ToArray());
        }
    }

    // The bark angle runs from -2 to 2. Triangles across the seam get copies of their low
    // corners one turn on, so the texture does not squeeze a whole turn into one face.
    static (Vertex[], uint[], Vector2[]) Wrapped(Vertex[] source, uint[] indices)
    {
        var vertices = source.ToList();
        var copies = new Dictionary<uint, uint>();
        var result = (uint[])indices.Clone();
        for (int i = 0; i < result.Length; i += 3)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 3; k++) { float u = source[result[i + k]].UV.X; lo = Min(lo, u); hi = Max(hi, u); }
            if (hi - lo < 2) continue;
            for (int k = 0; k < 3; k++)
            {
                uint at = result[i + k];
                if (source[at].UV.X >= 0) continue;
                if (!copies.TryGetValue(at, out uint copy))
                {
                    copies[at] = copy = (uint)vertices.Count;
                    vertices.Add(source[at] with { UV = source[at].UV + new Vector2(4, 0) });
                }
                result[i + k] = copy;
            }
        }
        var all = vertices.ToArray();
        return (all, result, all.Select(v => new Vector2(v.UV.X, v.UV.Y / .54f)).ToArray());
    }

    // Each triangle takes the plane its face looks along most: 0 for x, 1 for y, 2 for z.
    // A corner shared by faces on different planes is copied once per plane.
    static (Vertex[], uint[], Vector2[]) Planar(Mesh mesh, Func<Vector3, int, Vector2> project)
    {
        var source = mesh.Vertices;
        var vertices = new List<Vertex>(source.Length);
        var uv1 = new List<Vector2>(source.Length);
        var copies = new Dictionary<long, uint>();
        var indices = new uint[mesh.Indices.Length];
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = source[mesh.Indices[i]].Position, b = source[mesh.Indices[i + 1]].Position, c = source[mesh.Indices[i + 2]].Position;
            int axis = Facing(Vector3.Cross(b - a, c - a));
            for (int k = 0; k < 3; k++)
            {
                uint at = mesh.Indices[i + k];
                long key = at * 3L + axis;
                if (!copies.TryGetValue(key, out uint copy))
                {
                    copies[key] = copy = (uint)vertices.Count;
                    vertices.Add(source[at] with { Color = Vector4.One });
                    uv1.Add(project(source[at].Position, axis));
                }
                indices[i + k] = copy;
            }
        }
        return (vertices.ToArray(), indices, uv1.ToArray());
    }

    static int Facing(Vector3 n)
    {
        var m = Vector3.Abs(n);
        return m.X >= m.Y && m.X >= m.Z ? 0 : m.Y >= m.Z ? 1 : 2;
    }

    // The forest floor takes two scans: trampled earth along the trail and leaf litter on the
    // banks. Each triangle goes to one of them by a noisy distance from the trail's middle.
    void LayFloor(Batch b)
    {
        var mesh = b.Mesh;
        var vertices = mesh.Vertices.Select(v => v with { Color = Vector4.One }).ToArray();
        var trail = new List<uint>(); var banks = new List<uint>();
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            var c = (vertices[mesh.Indices[i]].Position + vertices[mesh.Indices[i + 1]].Position + vertices[mesh.Indices[i + 2]].Position) / 3;
            float edge = Abs(c.X) + .34f * Grain(c.X * 2.6f, c.Z * 2.6f) + .13f * Grain(c.X * 7, c.Z * 7);
            (edge < .45f ? trail : banks).AddRange(mesh.Indices.AsSpan(i, 3));
        }
        var earth = vertices.Select(v => new Vector2(v.Position.X, v.Position.Z) * .53f).ToArray();
        var litter = vertices.Select(v => new Vector2(v.Position.Z + v.Position.X * .53f, v.Position.X - v.Position.Z * .53f) * .43f).ToArray();
        var shader = ShadingOf(1)!;
        foreach (var (indices, pick, set, uv1) in new[] { (trail, 0f, "ground", earth), (banks, 1f, "leaves", litter) })
        {
            var part = new Mesh(vertices, indices.ToArray()) { Shading = shader.With("pick", pick), Maps = Set(set), Uv1 = uv1 };
            kinds[part] = 1;
            floor.Add(b with { Mesh = part });
        }
    }

    // A dome seen from inside. It follows the camera and draws only in the colour pass.
    Mesh? dome;
    Mesh Dome()
    {
        // Stop just short of the poles, so every triangle has area and a finite normal.
        var sphere = Grid(64, 32, (u, v) =>
        {
            float a = (.004f + .992f * v) * PI;
            return V(Sin(u * Tau) * Sin(a), Cos(a), Cos(u * Tau) * Sin(a));
        });
        return new(sphere.Vertices, sphere.Indices) { Shading = assets.Surface("sky").CreateMaterial(Pbr(0, 0, 0, 0, 1)) };
    }

    // The original film filled the shadows with a cool sky term, (.57 + .56 n.y) times a blue that
    // greys toward the sunrise, and lit everything else with a strong key. A sky whose radiance
    // rises linearly toward the zenith gives exactly that irradiance. Dark ridges below the
    // horizon give metal something to reflect. Baked once per step of the sunrise.
    readonly EnvironmentMap?[] fills = new EnvironmentMap?[9];
    EnvironmentMap Fill(int step)
    {
        if (fills[step] is { } done) return done;
        float warm = step / (fills.Length - 1f);
        // The grade warms the whole frame at dawn. The fill stays cool, as in the film.
        var tint = L(V(.143f, .246f, .377f), V(.154f, .15f, .19f) / V(1.1f, .98f, .84f), warm);
        const int width = 128, height = 64;
        var sky = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float up = Cos(PI * (y + .5f) / height), az = Tau * (x + .5f) / width;
            float crest = .04f + .03f * Sin(az * 3.1f) + .015f * Sin(az * 11.3f + 1.7f);
            float shade = 1.2f * Max(0, .57f + .84f * up) * (up > crest ? 1 : .55f);
            sky[y * width + x] = tint * shade;
        }
        return fills[step] = EnvironmentMap.Bake(width, height, sky, size: 32, samples: 96);
    }

    // Spray hangs where the falls strike the ledge and the pool, thin enough to see the rock through it.
    static readonly FogVolume[] mist =
    [
        new(V(-13.5f, -9.6f, -40.5f), 3.2f, .12f, V(.82f, .88f, .92f)) { Drift = V(.2f, .5f, .3f) },
        new(V(-1, -32.5f, -35), 6, .07f, V(.85f, .9f, .94f)) { Drift = V(.3f, .7f, .5f) },
        new(V(9, -32, -34), 7, .07f, V(.85f, .9f, .94f)) { Drift = V(-.2f, .8f, .6f) },
        new(V(19, -32.5f, -35), 6, .09f, V(.85f, .9f, .94f)) { Drift = V(.3f, .6f, .4f) },
        new(V(7, -27, -30), 11, .025f, V(.85f, .9f, .94f)) { Drift = V(.2f, 1.1f, .9f) },
    ];
    ScreenEffect? grade;
    ResolveEffect? falls;
    static Vector3 BalanceOf(float dawn) => L(V(.9f, .98f, 1.08f), V(1.1f, .98f, .84f), dawn);

    void Present(Vector3 from, float aspect)
    {
        if (fixedBatches == null)
        {
            fixedBatches = [];
            PrepareMotion(fixedBatches);
            foreach (var b in place)
            {
                int kind = kinds[b.Mesh];
                if (kind is 7 or 8 or 20 or 21) continue;
                if (kind is 2 or 3 or 4 or 15 or 16 or 17 or 18 or 22 && b.Instances.Length > 1) continue;
                if (kind == 1) { LayFloor(b); continue; }
                fixedBatches.Add(b with { Mesh = Dress(b.Mesh) });
            }
        }
        // The boots darken the earth where they press into it.
        scene.Batches.Clear();
        dome ??= Dome();
        var sky = dome.Shading!.With("tone", new Vector4(dawn, 1, 0, 0));
        scene.Batches.Add(new(new Mesh(dome.Vertices, dome.Indices) { Shading = sky }, [new(CreateScale(320) * CreateTranslation(from), Vector4.One)]) { Passes = RenderPass.Color });
        foreach (var part in floor)
        {
            var trail = part.Mesh.Shading!.With("feet", new Vector4(feet.X, feet.Z, 0, 0)).With("left", leftSole).With("right", rightSole);
            scene.Batches.Add(part with { Mesh = new(part.Mesh.Vertices, part.Mesh.Indices) { Shading = trail, Maps = part.Mesh.Maps, Uv1 = part.Mesh.Uv1 } });
        }
        scene.Batches.AddRange(fixedBatches);
        Cull(from);
        Animate(from);
        if (time < 21 || time > 26.5f) scene.Batches.Add(motes!.Bind(moteMesh!, RenderPass.Transparent) with { SoftDistance = .2f });
        if (time > 27 && flock != null) scene.Batches.Add(new(flock, [one]) { Passes = RenderPass.Color });
        if (time > 17) scene.Batches.Add(new(sprayMesh!, parcels) { Passes = RenderPass.Accumulate, SoftDistance = .6f });
        var light = Lighting.DirectionalShadow(L(V(0, 5, 12), V(0, -3, -16), S(17, 25, time)), sun, 44 + 58 * S(17, 25, time), 2048);
        var haze = L(V(.33f, .45f, .58f), V(.78f, .52f, .36f), dawn);
        // The low sun is warm but dim. Exposure rises with it.
        // The film's key ran from 1.22 to 3.09 times a blue, then amber, light. Exposure carries its
        // strength; the grade's white balance carries its colour.
        float key = float.Lerp(1.22f * .78f, 3.09f * .58f, dawn);
        scene.Lighting = new(light, new(from, time), new(sun, key), new(feet, 0), new(haze, 0));
        scene.SunShadows = new() { Cascades = 3, Distance = 64, Resolution = 2048 };
        // Exposure scales every light, so the fill is divided by it to keep the film's key-to-fill ratio.
        scene.Environment = new(Fill((int)MathF.Round(dawn * (fills.Length - 1))), Intensity: 1 / key);
        // The film darkened creases, roots and the ground under stones with screen-space occlusion.
        scene.AmbientOcclusion = new AmbientOcclusion(.6f, 1.6f);
        scene.Atmosphere = new Atmosphere
        {
            Density = float.Lerp(.009f, .005f, dawn), Height = .3f, Falloff = .09f, Anisotropy = .5f,
            Albedo = V(.88f, .92f, .96f),
            SunIntensity = float.Lerp(.8f, .6f, dawn),
            Ambient = L(V(.05f, .075f, .1f), V(.05f, .042f, .036f), dawn),
            Distance = 90, Volumes = mist
        };
        scene.HdrExposure = .2f;
        scene.Bloom = new Bloom(1.1f, .35f, .72f, .5f);
        // No temporal anti-aliasing: its motion pass would draw the forest a third time, and
        // multisampling already smooths the edges without the smear TAA leaves on swaying grass.
        scene.Temporal = null;
        // The falls: the parcels' layer becomes water. Brightness follows the key, as the film's did.
        falls ??= assets.Resolve("falls").CreateEffect();
        var amber = V(1, .49f, .151f);
        scene.Resolve = falls.With("key", new Vector4(L(V(.62f, .81f, 1), amber, dawn) / BalanceOf(dawn), dawn))
            .With("flow", new Vector4(WaterRate, float.Lerp(.78f, .58f, dawn), 0, 0));
        scene.SortTransparent(from);
        scene.CameraShot = time < 10 ? 0 : time < 20 ? 1 : time < 27 ? 2 : 3;
        grade ??= assets.Screen("grade").CreateEffect();
        // White balance moves from blue hour to amber as the sun clears the ridge.
        var balance = BalanceOf(dawn);
        var onScreen = Vector4.Transform(new Vector4(sun, 0), scene.ViewProjection);
        Vector3 flare = onScreen.W > 0 ? V(.5f + .5f * onScreen.X / onScreen.W, .5f - .5f * onScreen.Y / onScreen.W, dawn) : Vector3.Zero;
        scene.Lens = new Lens
        {
            Screen = grade.With("balance", new Vector4(balance, 1)).With("flare", new Vector4(flare, 0)),
            Time = time
        };
    }
}
