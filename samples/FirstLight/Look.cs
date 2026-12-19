// How First Light appears on the standard Mantis hosts (SDL3/Vulkan, Metal through SDL, WebGL 2).
// Each scene kind from the build gets an engine material; the frame sets the sun, sky, fog and grade.
partial class Film
{
    readonly Dictionary<Mesh, Mesh> dressed = new();
    List<Batch>? fixedBatches;
    Batch ground;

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

    readonly Dictionary<int, ShaderMaterial?> shading = new();
    ShaderMaterial? ShadingOf(int kind)
    {
        if (shading.TryGetValue(kind, out var done)) return done;
        ShaderMaterial Make(string id, params (string Name, float Value)[] values)
        {
            var material = assets.Surface(id).CreateMaterial(MaterialOf(kind));
            foreach (var (name, value) in values) material = material.With(name, value);
            return material;
        }
        return shading[kind] = kind switch
        {
            1 => Make("ground"),
            2 => Make("bark"),
            3 => Make("foliage"),
            4 => Make("rock", ("pick", 0)),
            18 => Make("rock", ("pick", 1)),
            6 => Make("water", ("pick", 0)),
            19 => Make("water", ("pick", 1)),
            9 => Make("steel", ("pick", 0)),
            10 => Make("steel", ("pick", 1)),
            11 => Make("wool", ("pick", 0)),
            13 => Make("wool", ("pick", 1)),
            12 => Make("lining"),
            14 => Make("hair"),
            15 => Make("conifer"),
            16 => Make("bloom", ("pick", 0)),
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

    Mesh Dress(Mesh mesh)
    {
        if (dressed.TryGetValue(mesh, out var done)) return done;
        int kind = kinds[mesh];
        var shader = ShadingOf(kind);
        var look = shader == null
            ? new Mesh(mesh.Vertices, mesh.Indices) { Material = MaterialOf(kind) }
            : new Mesh(Baked(mesh, kind), mesh.Indices) { Shading = shader };
        kinds[look] = kind;
        return dressed[mesh] = look;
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

    // Misty pines around the gorge: a pale overcast above dark ridges and forest. Metal and
    // wet rock reflect it, and it fills the shadows. Baked once from linear radiance.
    static EnvironmentMap? panorama;
    static EnvironmentMap Panorama()
    {
        const int width = 128, height = 64;
        var sky = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float up = Cos(PI * (y + .5f) / height), az = Tau * (x + .5f) / width;
            float crest = .05f + .035f * Sin(az * 3.1f) + .02f * Sin(az * 11.3f + 1.7f) + .012f * Sin(az * 37f);
            Vector3 color = up > crest
                ? L(V(.62f, .7f, .78f), V(.36f, .48f, .63f), S(0, .8f, up)) * 1.35f
                : L(V(.07f, .095f, .085f), V(.035f, .04f, .035f), S(0, -.6f, up));
            // A brighter patch of overcast where the dawn breaks.
            var dir = V(Cos(az) * Sqrt(1 - up * up), up, Sin(az) * Sqrt(1 - up * up));
            color += V(.9f, .62f, .38f) * .55f * Max(0, Vector3.Dot(dir, Vector3.Normalize(V(-.1f, .15f, -1)))) * S(-.05f, .3f, up);
            sky[y * width + x] = color;
        }
        return EnvironmentMap.Bake(width, height, sky, size: 32, samples: 96);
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
                if (kind == 1) { ground = b with { Mesh = Dress(b.Mesh) }; continue; }
                fixedBatches.Add(b with { Mesh = Dress(b.Mesh) });
            }
        }
        // The boots darken the earth where they press into it.
        var trail = ground.Mesh.Shading!.With("feet", new Vector4(feet.X, feet.Z, 0, 0)).With("left", leftSole).With("right", rightSole);
        scene.Batches.Clear();
        dome ??= Dome();
        var sky = dome.Shading!.With("tone", new Vector4(dawn, 1, 0, 0));
        scene.Batches.Add(new(new Mesh(dome.Vertices, dome.Indices) { Shading = sky }, [new(CreateScale(320) * CreateTranslation(from), Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(ground with { Mesh = new(ground.Mesh.Vertices, ground.Mesh.Indices) { Shading = trail } });
        scene.Batches.AddRange(fixedBatches);
        swaying.Clear();
        Cull(from, swaying);
        Animate(from);
        if (time < 21 || time > 26.5f) scene.Batches.Add(motes!.Bind(moteMesh!, RenderPass.Transparent) with { SoftDistance = .2f });
        if (time > 27 && flock != null) scene.Batches.Add(new(flock, [one]) { Passes = RenderPass.Color });
        if (time > 17 && sprayNow != null) scene.Batches.Add(sprayNow.Bind(sprayMesh!, RenderPass.Transparent) with { SoftDistance = .6f });
        var light = Lighting.DirectionalShadow(L(V(0, 5, 12), V(0, -3, -16), S(17, 25, time)), sun, 44 + 58 * S(17, 25, time), 2048);
        var haze = L(V(.33f, .45f, .58f), V(.78f, .52f, .36f), dawn);
        // The low sun is warm but dim. Exposure rises with it.
        float key = float.Lerp(.95f, 1.35f, dawn);
        scene.Lighting = new(light, new(from, time), new(sun, key), new(feet, 0), new(haze, 0));
        scene.SunShadows = new() { Cascades = 3, Distance = 64, Resolution = 2048 };
        scene.Environment = new(panorama ??= Panorama(), Intensity: float.Lerp(.55f, .75f, dawn));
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
        scene.SortTransparent(from);
        scene.CameraShot = time < 10 ? 0 : time < 20 ? 1 : time < 27 ? 2 : 3;
        grade ??= assets.Screen("grade").CreateEffect();
        // White balance moves from blue hour to amber as the sun clears the ridge.
        var balance = L(V(.9f, .98f, 1.08f), V(1.1f, .98f, .84f), dawn);
        var onScreen = Vector4.Transform(new Vector4(sun, 0), scene.ViewProjection);
        Vector3 flare = onScreen.W > 0 ? V(.5f + .5f * onScreen.X / onScreen.W, .5f - .5f * onScreen.Y / onScreen.W, dawn) : Vector3.Zero;
        scene.Lens = new Lens
        {
            Screen = grade.With("balance", new Vector4(balance, 1)).With("flare", new Vector4(flare, 0)),
            Time = time
        };
    }
}
