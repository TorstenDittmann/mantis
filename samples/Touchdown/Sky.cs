namespace MantisProject;

/// <summary>The sky, the funnel and the light that both give the world.</summary>
public sealed class Sky
{
    readonly Assets _assets = Assets.Load(typeof(Sky).Assembly);
    readonly MaterialGlobals _globals;
    readonly Mesh _dome, _air;
    static VolumeTexture? _gas;
    static Atlas? _photo;

    public Sky()
    {
        _globals = _assets.CreateGlobals();
        _photo ??= Picture("sky.jpg");
        _ = Noise;
        var box = Shapes.Box();
        _dome = new(box.Vertices, box.Indices)
        {
            Surface = Surface.Sky,
            Shading = _assets.Surface("sky").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Fog = false })
                .With("photograph", new TextureMap(_photo, WrapT: 33071))
        };
        _air = new(box.Vertices, box.Indices)
        {
            Shading = _assets.Surface("air").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
                new MaterialState { Blend = MaterialBlend.Premultiplied, DepthTest = false, Fog = false, Order = -10 }).With("gas", Noise)
        };
    }

    /// <summary>The noise that clouds, dust and spray share.</summary>
    public static VolumeTexture Noise { get { lock (typeof(Gas)) return _gas ??= Gas.Make(128); } }

    public static Atlas Picture(string name)
    {
        using var file = typeof(Sky).Assembly.GetManifestResourceStream("Assets/" + name) ?? throw new FileNotFoundException(name);
        return name.EndsWith(".png") ? Assets.ReadPng(file) : Assets.ReadJpeg(file);
    }

    /// <summary>What a shot asks of the light.</summary>
    public sealed record Weather
    {
        /// <summary>Toward the bright gap in the clouds.</summary>
        public Vector3 Sun { get; init; } = Vector3.Normalize(new(-.7f, .42f, .5f));
        public Vector3 SunColor { get; init; } = new(.52f, .50f, .46f);
        public Vector4 Haze { get; init; } = new(.30f, .345f, .37f, .00035f);
        public Vector3 Dust { get; init; } = new(.29f, .235f, .185f);
        public float Rain { get; init; } = 1;
        public float Puddles { get; init; } = 1;
        public float Level { get; init; } = 1;
    }

    static readonly Dictionary<Weather, EnvironmentMap> Baked = [];

    /// <summary>The light of the sky as the shader draws it, without the funnel, for every direction.</summary>
    static EnvironmentMap Around(Weather w)
    {
        lock (Baked) if (Baked.TryGetValue(w, out var done)) return done;
        const int W = 192, H = 96; var sky = new Vector3[W * H]; var photo = _photo!;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float lat = (.5f - (y + .5f) / H) * PI, lon = ((x + .5f) / W - .5f) * 2 * PI;
                var d = new Vector3(Cos(lat) * Cos(lon), Sin(lat), Cos(lat) * Sin(lon));
                var side = Vector2.Normalize(new(d.X, d.Z)); float facing = .5f + .5f * Vector2.Dot(side, Vector2.Normalize(new(w.Sun.X, w.Sun.Z)));
                var haze = new Vector3(w.Haze.X, w.Haze.Y, w.Haze.Z); Vector3 c;
                if (d.Y < 0) c = haze * .20f * (1 + d.Y * .5f);
                else
                {
                    int px = (int)((Atan2(d.X, -d.Z) / (2 * PI) + .5f) * photo.Width) % photo.Width, py = Math.Min((int)(Acos(d.Y) / (PI / 2) * photo.Height * .95f), photo.Height - 1), at = 4 * (py * photo.Width + px);
                    float grey = Pow((photo.Pixels[at] * .3f + photo.Pixels[at + 1] * .6f + photo.Pixels[at + 2] * .1f) / 255, 2.2f) * 6;
                    float relief = Pow(Max(grey, .01f) / 1.35f, 1.75f), low = Exp(-d.Y * 5.2f);
                    c = Vector3.Lerp(new(.62f, .80f, .92f), new(1.02f, 1, .96f), Math.Clamp(relief, 0, 1)) * relief * (.36f + 1.09f * low * (.35f + .65f * facing));
                    c += new Vector3(.62f, .60f, .52f) * (low * low * facing * facing * facing * .55f * Math.Clamp(relief + .25f, 0, 1.4f));
                    c = Vector3.Lerp(c, haze * (.8f + .4f * facing), Exp(-d.Y * 26) * .85f);
                }
                sky[y * W + x] = Vector3.Max(c, Vector3.Zero) * w.Level;
            }
        });
        var map = EnvironmentMap.Bake(W, H, sky, 64, 96);
        lock (Baked) return Baked[w] = map;
    }

    public static void Prepare(Weather w) => Around(w);

    public void Apply(Scene scene, Vector3 eye, float seconds, Storm storm, float now, Weather w, Vector4 bolt, float power)
    {
        var at = storm.At(now); float clock = now + storm.Clock;
        _globals["vortex"] = new(at.X, at.Z, storm.Lean.X, storm.Lean.Y);
        _globals["storm"] = new(storm.Core, storm.Wall, storm.Speed, storm.Base);
        _globals["windclock"] = new(clock, seconds * 60, 0, 0);
        _globals["dust"] = new(storm.DustHeight, storm.DustAmount, 0, 0);
        _globals["sunward"] = new(w.Sun, w.Level); _globals["suncolor"] = new(w.SunColor, 0); _globals["hazecolor"] = w.Haze; _globals["dustcolor"] = new(w.Dust, 0);
        _globals["bolt"] = bolt; _globals["soaked"] = new(Min(1, w.Rain * 1.5f), w.Puddles, w.Rain, power);
        _globals.SetTexture("grunge", _grunge ??= new TextureMap(Picture("scans/grunge.png")));
        scene.Globals = _globals;
        scene.Lighting = new(Lighting.DirectionalShadow(eye, w.Sun, 100), new(eye, seconds), new(w.Sun, 1), Vector4.Zero, Vector4.Zero);
        scene.SunLight = w.SunColor * w.Level * (1 + bolt.W * .6f);
        scene.Environment = new(Around(w), 0, 1 + bolt.W * 1.3f);
        scene.Batches.Add(new(_dome, [new(Matrix4x4.CreateScale(5000) * Matrix4x4.CreateTranslation(eye), Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(new(_air, [new(Matrix4x4.CreateScale(4) * Matrix4x4.CreateTranslation(eye), Vector4.One)]) { Passes = RenderPass.Transparent });
    }
    TextureMap? _grunge;
}

/// <summary>Tileable cloud noise. Red holds billows, green finer cells, blue wisps, alpha a soft second field.</summary>
static class Gas
{
    public static VolumeTexture Make(int n)
    {
        var data = new byte[n * n * n * 4];
        Parallel.For(0, n, z =>
        {
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector3(x + .5f, y + .5f, z + .5f) / n;
                float soft = Fbm(p, 4, 4, 11), cells = 1 - Cells(p, 4, 3) * .62f - Cells(p, 8, 5) * .26f - Cells(p, 16, 7) * .12f;
                float fine = 1 - Cells(p, 8, 13) * .6f - Cells(p, 16, 17) * .28f - Cells(p, 32, 19) * .12f;
                float wisps = Fbm(p, 8, 4, 23);
                int at = 4 * (x + n * (y + n * z));
                data[at] = Pack(.55f * soft + .45f * Stretch(cells, .25f, .85f));
                data[at + 1] = Pack(Stretch(fine, .25f, .85f));
                data[at + 2] = Pack(wisps);
                data[at + 3] = Pack(Fbm(p, 2, 5, 31));
            }
        });
        return new(n, n, n, data);
    }

    static byte Pack(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
    static float Stretch(float v, float a, float b) => Math.Clamp((v - a) / (b - a), 0, 1);

    static uint Hash(int x, int y, int z, int seed)
    {
        uint h = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ seed * 1640531527);
        h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; h *= 0x297a2d39; return h ^ h >> 15;
    }

    static float Gradient(uint h, float x, float y, float z)
    {
        uint g = h & 15; float u = g < 8 ? x : y, v = g < 4 ? y : g is 12 or 14 ? x : z;
        return ((g & 1) == 0 ? u : -u) + ((g & 2) == 0 ? v : -v);
    }

    static float Fbm(Vector3 p, int period, int octaves, int seed)
    {
        float sum = 0, amount = .5f, total = 0;
        for (int i = 0; i < octaves; i++, period *= 2, amount *= .52f) { sum += amount * Noise(p * period, period, seed + i); total += amount; }
        return Math.Clamp(.5f + .78f * sum / total, 0, 1);
    }

    static float Noise(Vector3 p, int n, int seed)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z);
        float a = p.X - x, b = p.Y - y, c = p.Z - z;
        float u = a * a * a * (a * (a * 6 - 15) + 10), v = b * b * b * (b * (b * 6 - 15) + 10), w = c * c * c * (c * (c * 6 - 15) + 10);
        float At(int i, int j, int k) => Gradient(Hash((x + i) % n, (y + j) % n, (z + k) % n, seed), a - i, b - j, c - k);
        float L(float f, float g, float t) => f + (g - f) * t;
        return L(L(L(At(0, 0, 0), At(1, 0, 0), u), L(At(0, 1, 0), At(1, 1, 0), u), v), L(L(At(0, 0, 1), At(1, 0, 1), u), L(At(0, 1, 1), At(1, 1, 1), u), v), w);
    }

    static float Cells(Vector3 p, int n, int seed)
    {
        p *= n; int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float best = 9;
        for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
        {
            uint h = Hash((x + i + n) % n, (y + j + n) % n, (z + k + n) % n, seed);
            var c = new Vector3(x + i + (h & 1023) / 1023f, y + j + (h >> 10 & 1023) / 1023f, z + k + (h >> 20 & 1023) / 1023f);
            best = Min(best, Vector3.DistanceSquared(p, c));
        }
        return Min(Sqrt(best), 1);
    }
}

static class Shapes
{
    /// <summary>A unit cube around the origin.</summary>
    public static (Vertex[] Vertices, uint[] Indices) Box()
    {
        var v = new List<Vertex>(); var ids = new List<uint>();
        foreach (var n in (Vector3[])[Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ])
        {
            var a = Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY; var b = Vector3.Cross(n, a); uint at = (uint)v.Count;
            foreach (var (s, t) in ((float, float)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)]) v.Add(new((n + a * s + b * t) * .5f, n, Vector4.One, new(s * .5f + .5f, .5f - t * .5f)));
            ids.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]);
        }
        return ([.. v], [.. ids]);
    }
}
