partial class Film
{
    static float Grain(float x, float y)
    {
        static float Hash(int x, int y)
        {
            uint v = unchecked((uint)x * 1597334677u ^ (uint)y * 3812015801u);
            v = unchecked((v ^ (v >> 16)) * 2246822519u); v = unchecked((v ^ (v >> 13)) * 3266489917u);
            return ((v ^ (v >> 16)) & 65535) / 32767.5f - 1;
        }
        int i = (int)Floor(x), j = (int)Floor(y);
        x -= i; y -= j; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y);
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), x), float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), x), y);
    }
    // The same scanned fractures drive the mesh and the stone material.
    static readonly byte[] fracture = ReadRock();
    static byte[] ReadRock()
    {
        // Windows builds name embedded resources with backslashes.
        var assembly = typeof(Film).Assembly;
        string? resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.Replace('\\', '/') == "Assets/cliff.raw");
        using var stream = (resource is null ? null : assembly.GetManifestResourceStream(resource))
            ?? throw new InvalidDataException("Missing cliff height data");
        byte[] data = new byte[1024 * 1024]; stream.ReadExactly(data); return data;
    }
    static float Rock(float u, float v)
    {
        float x = u * 1024, y = v * 1024;
        int i = (int)Floor(x), j = (int)Floor(y);
        float D(int a, int b) => fracture[(a & 1023) + 1024 * (b & 1023)] / 255f;
        return float.Lerp(float.Lerp(D(i, j), D(i + 1, j), x - i), float.Lerp(D(i, j + 1), D(i + 1, j + 1), x - i), y - j) - .52f;
    }
    static float Bedding(float x, float y) => -y - .108f * x + .31f * Sin(.48f * x) + .09f * Sin(1.2f * x + .34f * y);
    static float Faults(float x, float y)
    {
        float v = Bedding(x, y);
        return 3.22f * Rock(x * .053f, v * .063f) + 1.36f * Rock(x * .123f + .41f, v * .151f) + .48f * Rock(x * .286f, v * .312f);
    }
    static float Lip(float x) => -48.62f + .031f * (x - 10) * (x - 10) + 2.64f * Sin(.31f * x + .29f) + .87f * Grain(x * .51f, 4) + .21f * Grain(x * 1.81f, 6);
    static float LipY(float x) => 1.16f + .12f * Grain(.89f * x, 7) + .07f * Grain(2.34f * x, 1);
    static float Rim(float x)
    {
        float bank = S(0, 12, Abs(x - 12) - 15);
        float top = .96f + bank * (6.9f + 2.63f * Grain(.17f * x, 4) + 1.6f * Grain(.51f * x, 31) + 1.25f * Grain(1.48f * x, 7) + .4f * Grain(x * 4, 18));
        return float.Lerp(top, 1.48f, S(5.9f, 3.2f, Abs(x + 13.3f)));
    }
    // The river cuts across a jointed bed. Long grooves follow the fractures,
    // while the harder, gently tilted beds interrupt them with narrow shelves.
    static Vector3 Escarpment(float x, float y)
    {
        float a = x + .112f * y + .62f * Grain(x * .29f, y * .16f);
        float b = y + .12f * x + .53f * Grain(.23f * x, .38f * y);
        float shelf = Grain(x * .128f, b * .49f);
        float fault = Grain(.41f * a, b * .071f);
        float cut = -1.46f * Exp(-27 * fault * fault) - .58f * Abs(Grain(1.25f * a, .23f * b));
        float relief = 2.69f * Grain(a * .16f, y * .114f) + 1.17f * fault + cut + .53f * Tanh(shelf * 5) + Faults(x, y);
        relief += .46f * Grain(a * 1.36f, b * .77f) + .22f * Grain(a * 3, b * 2.1f) + .12f * Grain(a * 6, b * 5);
        float reach = Max(0, Abs(x - 12) - 17);
        float behind = Max(0, -y - 21);
        float fan = behind * behind * .035f;
        float baseZ = Lip(Math.Clamp(x, -5, 29)) - 1.29f + Min(36, reach * 1.31f) + fan;
        float z = baseZ + relief;
        // In the river channels the rock follows the underside of the lip.
        float wet = S(17.5f, 15.5f, Abs(x - 12));
        z = float.Lerp(z, Lip(x) - .32f + (.24f + .5f * S(1, -4, y)) * relief - 1.93f * S(0, -8, y) + fan * .34f, wet);
        // Resistant dykes interrupt the curtain and form buttresses below the rim.
        float spine = 3.86f * Exp(-Pow((x - 4.8f + .085f * y) / 1.66f, 2))
            + 6.32f * Exp(-Pow((x - 19.64f - .068f * y) / 1.92f, 2))
            + 2.31f * Exp(-Pow((x - 11.62f + .75f * Sin(y * .4f)) / .88f, 2));
        z += spine * (.31f + .64f * S(1, -19, y));
        // The western branch deflects twice against a slanted exposed shelf.
        z += S(2, -1, y) * S(-21, -14, y) * 1.02f * Exp(-Pow((x + .45f + y * .12f) / 2.87f, 2));
        float west = S(6.28f, 2.32f, Abs(x + 13.3f));
        z = float.Lerp(z, -37.22f + .71f * relief + 4.89f * S(-10, -11.76f, y) + fan * .6f, west);
        // Keep undercut rock behind the free-falling water. Narrow openings
        // between outlets retain their natural projecting ribs.
        float spill = S(5.1f, 3.03f, Abs(x + .39f));
        float ceiling = Lip(x) - .76f + .084f * relief - .27f * S(0, -5, y);
        z = float.Lerp(z, Min(z, ceiling), spill);
        z += S(2, -6, y) * (.5f * Sin(.59f * x) + .35f * Cos(x * 2.8f));
        return V(x, y, z);
    }
    // Area-weighted normals from the actual tessellation, with local concavity
    // encoded at three radii so that crannies stay dark in the skylight.
    static Mesh Relief(int w, int h, Func<float, float, Vector3> fn, bool reverse = false)
    {
        var v = new Vertex[(w + 1) * (h + 1)];
        uint[] tri = new uint[w * h * 6];
        var p = new Vector3[v.Length];
        // Each row writes its own vertices and triangles, and fn depends on nothing else.
        Parallel.For(0, h + 1, j =>
        {
            for (int i = 0; i <= w; i++) p[j * (w + 1) + i] = fn((float)i / w, (float)j / h);
        });
        Parallel.For(0, h + 1, j =>
        {
            int k = j * w * 6;
            for (int i = 0; i <= w; i++) Finish(i, j, ref k);
        });
        return new(v, tri);
        void Finish(int i, int j, ref int k)
        {
            int idx = j * (w + 1) + i;
            Vector3 Dx(int n) => p[j * (w + 1) + Math.Clamp(i + n, 0, w)] - p[idx];
            Vector3 Dy(int n) => p[Math.Clamp(j + n, 0, h) * (w + 1) + i] - p[idx];
            var normal = Vector3.Normalize(Vector3.Cross(Dy(1) - Dy(-1), Dx(1) - Dx(-1)));
            if (reverse) normal = -normal;
            float Shade(int r)
            {
                float Q(Vector3 d) => Max(0, Vector3.Dot(d, normal) / Max(.00001f, d.Length()));
                return Q(Dx(-r)) + Q(Dx(r)) + Q(Dy(r)) + Q(Dy(-r));
            }
            float ambient = Exp(-.55f * Shade(2) - .31f * Shade(6) - .23f * Shade(18));
            v[idx] = new(p[idx], normal, Vector4.One, new(ambient, 0));
            if (i == w || j == h) return;
            uint a = (uint)idx, b = a + (uint)w + 1;
            tri[k++] = a; tri[k++] = b; tri[k++] = a + 1; tri[k++] = a + 1; tri[k++] = b; tri[k++] = b + 1;
        }
    }
    void Gorge(Dictionary<string, Mesh> wild, List<Instance> firs, List<Instance> stones)
    {
        var forestSeed = rand; rand = new Random(318);
        List<Instance> beds = [], gravel = [];
        void Fir(Vector3 p, float size)
        {
            firs.Add(new(CreateScale(size * R(.54f, .98f), size, size * .74f) * CreateRotationY(R(0, 6)) * CreateRotationZ(R(-.14f, .14f)) * CreateTranslation(p - .22f * size * Y), Vector4.One));
        }
        // Continuous bedrock curves towards the lens on both sides of the gorge.
        Add(Relief(814, 329, (u, v) =>
        {
            float x = -42 + 109 * u;
            return Escarpment(x, float.Lerp(Rim(x), -38, v));
        }), 18, [new(Identity, new(2, 1, 0, 1))]);
        Vector3 Plateau(float x, float d)
        {
            var p = Escarpment(x, Rim(x));
            float hills = S(0, 6, d) * (.98f * Grain(x * .34f, d * .29f) + 1.67f * Grain(x * .14f, d * .18f));
            float valley = S(15, 22, Abs(x - 12));
            // Smooth out the cliff creases inland. Carve a shallow tributary
            // which bends into the trees behind the first tier.
            float z = float.Lerp(p.Z, Inland(x), S(0, 20, d) * .65f) - d;
            float Inland(float a) => -47 + Min(36, Max(0, Abs(a - 12) - 17) * 1.31f);
            float channel = Abs(x + 13.58f - 2.6f * S(0, 12, -36.4f - z));
            float bank = S(1.37f, 3.22f, channel);
            float western = 1.02f + bank * (3.6f + hills + 1.52f * Grain(x * .45f, z * .33f) + .67f * Grain(x * 1.66f, z * 1.41f));
            float raised = float.Lerp(p.Y + hills * valley - .062f * d, western, S(11, 5, Abs(x + 13)) * S(0, 4, d));
            return V(x, raised, z);
        }
        Add(Relief(506, 62, (u, v) => Plateau(-42 + 109 * u, 40 * v), true), 18, [new(Identity, new(2, 1, 0, 1))]);
        for (int i = 0; i < 1760; i++)
        {
            float x = R(-37, 61), d = R(0, 29);
            if (x > -4 && x < 28 || Abs(x + 12) < 4.21f && d < 22) continue;
            float size = R(.12f, .85f) * (.94f + .39f * Grain(x * .4f, d * .31f));
            Fir(Plateau(x, d), size);
        }
        // Talus fans and ledge vegetation anchored on the sampled face.
        for (int i = 0; i < 1230; i++)
        {
            float x = R(-28, 49), y = R(-35, Rim(x));
            if (x > -4.5f && x < 28 || Abs(x + 13.3f) < 3.96f) continue;
            var p = Escarpment(x, y);
            if (Escarpment(x, y - .47f).Z - p.Z < .31f) continue;
            float w = R(.23f, 1.35f);
            gravel.Add(new(CreateScale(w, w * R(.51f, 1.31f), w) * CreateRotationY(R(0, Tau)) * CreateRotationZ(R(-.63f, .63f)) * CreateTranslation(p - Y * .54f * w), Vector4.One));
            if (y > -21 && R() < .51f) for (int j = 0; j < 3; j++) Fir(p + V(R(-.19f, .19f), .11f * w, 0), R(.1f, .41f));
        }
        for (int i = 0; i < 370; i++)
        {
            float x = R(-29, 44), z = R(-39, -12), w = R(.31f, 2.31f);
            if (Abs(x - 10) < 16 || z > -17) continue;
            gravel.Add(new(CreateScale(w, w * R(.51f, 1.36f), w) * CreateRotationY(R(0, Tau)) * CreateTranslation(x, -34.43f, z), Vector4.One));
        }
        foreach (float x in new[] { -4.2f, 4.8f, 19.52f, 28.4f })
        {
            for (int i = 0; i < 6; i++)
            {
                float w = R(.42f, 1.42f);
                beds.Add(new(CreateScale(w, 4.5f, w * 1.42f) * CreateRotationY(R(0, Tau)) * CreateTranslation(x + R(-.4f, .4f), R(-4, -2.62f), Lip(x) + R(-2, .45f)), Vector4.One));
            }
        }
        // Chipped talus and stepped ridges. Each ridge has its own foot, angle,
        // drainage creases and plant line and runs into the bedrock behind it.
        void Spur(float cx, float cy, float cz, float w, float d, float height, float lean, int seed)
        {
            Vector3 Surface(float u, float v)
            {
                float a = u * Tau;
                float lobe = Grain(1.7f * Cos(a) + seed, 1.7f * Sin(a) + v * 1.46f);
                float step = Grain(v * height * .66f, seed + Cos(a) * .49f);
                float h = height * v;
                float crack = .13f * Grain(7 * Cos(a) + seed, 7 * Sin(a) + .25f * h);
                float cut = Faults(cx + w * (Cos(a) + .61f * Sin(a)), cy - h);
                float scale = 1 + .29f * lobe + crack + .082f * Tanh(3 * step) + .54f * v * v + cut * .132f;
                scale *= 1 - .25f * Pow(Abs(Sin(2 * a + .31f * seed)), 4);
                scale *= .007f + .993f * Pow(S(0, .22f, v), .52f);
                return V(cx + lean * v + w * Cos(a) * scale, cy - h + (1.53f * lobe + .18f * step) * Min(1, v * 14), cz + d * Sin(a) * scale);
            }
            Add(Relief(106, 114, Surface, true), 18, [new(Identity, new(2, 1, 0, 1))]);
            for (int j = 0; j < 57; j++)
            {
                float u = R(), v = R(.007f, .076f);
                var p = Surface(u, v);
                float radius = R(.19f, 1.11f);
                gravel.Add(new(CreateScale(radius, radius * .81f, radius) * CreateRotationY(R(0, Tau)) * CreateTranslation(p - Y * .66f * radius), Vector4.One));
                if (j % 2 == 0 && cy > -17) Fir(p, R(.083f, .46f));
            }
        }
        Spur(-8.7f, -7, -35, 3.22f, 3.6f, 34, -1.9f, 19);
        Spur(-17.45f, -6, -31.4f, 3.09f, 3.79f, 34, 1.83f, 15);
        Spur(-13, -10.79f, -33.5f, 4.99f, 3.47f, 28, -.67f, 28);
        Spur(-6.76f, -18, -32, 5.72f, 4.22f, 23, -2.89f, 34);
        Spur(4.77f, .96f, Lip(4.77f) - .61f, 1.95f, 2.29f, 41, 1.8f, 22);
        Spur(19.48f, 1.61f, Lip(19.48f) - .78f, 1.89f, 2.89f, 39, -1.43f, 51);
        Spur(26.2f, -12, -37, 3.9f, 4.9f, 28, 5.1f, 6);
        Spur(31, 3.16f, -36, 5.7f, 5.8f, 43, -1.1f, 7);
        Spur(36, -8, -24, 7.1f, 6.5f, 34, -6.1f, 91);
        Spur(-27, -2, -18, 9, 8, 41, 4, 114);
        Spur(-19, -18, -12, 7, 7, 19, 1, 61);
        // A slanting sill intercepts part of the left channel. Two smaller
        // outcrops break up the inner and lower edges of the main cataract.
        var upstream = rand; rand = new Random(156);
        Spur(-1.81f, -9.63f, Lip(-1.72f) + 3.26f, 2.22f, 3.57f, 31, -1.72f, 37);
        Spur(7.43f, -15.41f, Lip(7.43f) + 6.58f, 2.84f, 4.6f, 24, -1.46f, 76);
        Spur(15.2f, -24.18f, Lip(15.2f) + 6.62f, 3.13f, 4.04f, 16, 2.4f, 77);
        Spur(10.91f, -29.63f, -36.17f, 2.67f, 3.1f, 9, 2.4f, 82);
        Spur(1.6f, -29.31f, -34.67f, 2.21f, 3.08f, 10, -1.38f, 201);
        // Triangular noses protrude through the whitewater at the toes
        // of the falls, with the spray free to travel past either side.
        Spur(5.91f, -17.8f, -34.72f, 2.63f, 3.26f, 22, -1.13f, 635);
        Spur(3.75f, -26.6f, -31.42f, 3.36f, 4.36f, 15, -2.11f, 127);
        Spur(16.34f, -28.7f, -35.81f, 3.34f, 3.32f, 12, 1.61f, 383);
        Spur(-10.68f, -13.02f, -26.4f, 1.74f, 2.34f, 29, 1.51f, 453);
        rand = upstream;
        // Steep side walls enclose the pool even at the oblique end of the crane.
        for (int side = -1; side <= 1; side += 2)
        {
            int sign = side;
            Add(Relief(290, 182, (u, v) =>
            {
                float z = -43 + 74 * u;
                float y = float.Lerp(4 + 4 * Grain(.11f * z, 9), -39, v);
                float q = 3.91f * Grain(.14f * z, .071f * y) + 1.54f * Grain(.46f * z, y * .21f) + .47f * Grain(z * 1.7f, y * 1.24f);
                float x = 7 + sign * (38 + .32f * z + q - 6 * v * v - Faults(z, y));
                return V(x, y, z);
            }, sign < 0), 18, [new(Identity, new(2, 1, 0, 1))]);
        }
        // Break the long sightline up-river with wooded peninsulas and a low spillway.
        for (int i = 0; i < 148; i++)
        {
            float x = R(-6, 31);
            float z = R(-78, -62) + .28f * Abs(x - 13);
            float w = R(.82f, 3.92f);
            float shoulder = S(2, 13, Abs(x - 15 + .16f * (z + 63)));
            float top = R(.49f, 1.28f) + shoulder * (1.76f + 1.14f * Grain(x * .21f, z * .18f));
            gravel.Add(new(CreateScale(w, 7, w) * CreateRotationY(R(0, Tau)) * CreateTranslation(x, top - 7, z), Vector4.One));
            if (shoulder > .37f) for (int j = 0; j < 3; j++) Fir(V(x + R(-.5f, .5f), top - .43f, z), R(.083f, .53f));
        }
        for (int i = 0; i < 106; i++)
        {
            float x = R(-4, 28);
            float z = Lip(x) - R(.16f, 8.7f);
            float w = R(.18f, .86f);
            gravel.Add(new(CreateScale(w, w * 1.81f, .88f * w) * CreateRotationY(R(0, Tau)) * CreateTranslation(x, R(.71f, 1.39f) - w * 1.81f, z), Vector4.One));
        }
        for (int j = 0; j < 21; j++)
        {
            float x = R(-14, 26), z = R(-29, -5);
            if (x > -3 && x < 16 && z < -17) continue;
            float r = R(.28f, 1.85f);
            for (int k = 0; k < 11; k++)
            {
                float w = k == 0 ? r : R(.14f, .54f) * r;
                float dx = k == 0 ? 0 : R(-1.84f, 1.84f) * r, dz = k == 0 ? 0 : R(-1, 1) * r;
                gravel.Add(new(CreateScale(w, w * 1.38f, w * .69f) * CreateRotationY(R(-1, 1)) * CreateRotationZ(R(-.4f, .4f)) * CreateTranslation(x + dx, -34 - .78f * w, z + dz), Vector4.One));
            }
        }
        for (int j = 0; j < 410; j++)
        {
            float x = R(-21, -6);
            var p = Plateau(x, R(.3f, 23));
            if (p.Y < 1.91f) continue;
            float w = R(.21f, 1.19f);
            gravel.Add(new(CreateScale(w, w * .91f, w) * CreateRotationY(R(0, Tau)) * CreateTranslation(p - Y * .52f * w), Vector4.One));
            if (j % 2 == 0) Fir(p, R(.09f, .53f));
        }
        // The upper river disappears around a wooded bend. Keep the low
        // saddle clear of the sunrise when viewed from the path.
        var oldRandom = rand; rand = new Random(9023);
        Vector3 Ridge(float x, float v)
        {
            float z = -70 - 32 * v + 4 * Sin(.21f * x);
            float bank = S(.04f, .46f, v + .13f * Grain(x * .23f, v * 4));
            float h = 1.8f + S(4, 28, Abs(x)) * (6 + 3 * Grain(x * .13f, v * 6) + 2 * Grain(.31f * x, v * 11));
            return V(x, -1 + bank * (2 + h), z);
        }
        Add(Relief(206, 62, (u, v) => Ridge(-24 + 94 * u, v), true), 18, [new(Identity, new(2, 1, 0, 1))]);
        for (int j = 0; j < 520; j++)
        {
            float x = R(-17, 55);
            var p = Ridge(x, R(.23f, .83f));
            if (p.Y > 1.3f) Fir(p, R(.13f, .65f) * (.31f + .69f * S(1, 16, Abs(x))));
        }
        // Broken strata around the tributary, with a shallow, foaming catch basin.
        for (int j = 0; j < 162; j++)
        {
            float side = j % 2 == 0 ? -1 : 1;
            float z = R(-35, -30.03f);
            float x = -13.42f + side * R(1.68f, 3.72f);
            float w = R(.23f, 1.18f);
            gravel.Add(new(CreateScale(w, 3 * w, w) * CreateRotationY(R(0, Tau)) * CreateTranslation(x, -10.53f - 2.95f * w + R(-.29f, .69f), z), Vector4.One));
        }
        for (int j = 0; j < 1240; j++)
        {
            float x = R(-27, 44), y = R(-28, 1);
            if (x > -4 && x < 28 || Abs(x + 13.3f) < 2.46f) continue;
            float w = R(.19f, 1.39f);
            var p = Escarpment(x, y);
            var m = CreateScale(w * .79f, w * R(.66f, 2.28f), w * .95f) * CreateRotationY(R(-.68f, .63f)) * CreateRotationX(R(-.28f, .21f)) * CreateRotationZ(R(-.36f, .26f)) * CreateTranslation(p - Z * .43f * w - Y * .83f * w);
            beds.Add(new(m, Vector4.One));
        }
        // The secondary fall breaks over an irregular apron of basalt.
        for (int j = 0; j < 135; j++)
        {
            float x = R(-17.6f, -9.5f);
            float z = -30.19f + .52f * Sin(x * 2.28f) + R(-1.09f, .44f);
            float radius = R(.26f, .93f);
            float top = -10.88f + S(.84f, 2.38f, Abs(x + 13.47f)) * R(.45f, 1.32f) + R(-.42f, .35f);
            gravel.Add(new(CreateScale(radius, 3.17f, radius) * CreateRotationY(R(0, Tau)) * CreateTranslation(x, top - 3.17f, z), Vector4.One));
        }
        for (int fan = 0; fan < 8; fan++)
        {
            float x = R(-5, 23);
            var center = V(x, -34, -40 + R(0, 4));
            for (int j = 0; j < 11; j++)
            {
                float w = R(.3f, 1.07f);
                var p = center + V(R(-1.51f, 1.51f), -w * R(.51f, 1.16f), R(-.98f, .98f));
                gravel.Add(new(CreateScale(w, w, w * .84f) * CreateRotationY(R(0, Tau)) * CreateTranslation(p), Vector4.One));
            }
        }
        // Angular talus, in localized rockfalls, with scree grading down into the water.
        for (int i = 0; i < 46; i++)
        {
            float x = R(-24, 43), y = R(-33, -3);
            if (x > -4 && x < 22 || Abs(x + 13) < 3) continue;
            var p = Escarpment(x, y);
            for (int k = 0; k < 19; k++)
            {
                float w = R(.14f, 1.41f);
                var vertex = p + V(R(-1.06f, 1.06f), R(-2.93f, .57f), R(-1.16f, .57f));
                gravel.Add(new(CreateScale(w * .63f, w * 1.42f, w * .84f) * CreateRotationY(R(-1, 1)) * CreateRotationZ(R(-.6f, .48f)) * CreateTranslation(vertex), Vector4.One));
            }
        }
        // The rock banks overhang the supply streams. Rapids form on the
        // submerged side of the lip rather than a flat shelf along its edge.
        for (int i = 0; i < 169; i++)
        {
            int sign = i % 2 == 0 ? 1 : -1;
            float z = R(-46, -36.12f);
            float x = -13.58f + 2.6f * S(0, 12, -36.4f - z) + sign * R(1.89f, 3.44f);
            float w = R(.29f, 1.06f);
            float y = 1.64f + R(-.29f, .77f) + .34f * Grain(x * .4f, z * .66f);
            gravel.Add(new(CreateScale(w, 3.16f * w, w * 1.24f) * CreateRotationY(R(-.59f, .59f)) * CreateTranslation(x, y - 3.16f * w, z), Vector4.One));
        }
        for (int i = 0; i < 620; i++)
        {
            float x = R(-4, 28);
            float d = R(-.18f, 4.67f);
            float w = R(.13f, .87f);
            float channel = Min(Min(Abs(x - .12f) - 2.24f, Abs(x - 11.6f) - 5.74f), Abs(x - 23) - 1.19f);
            float top = 1.06f + .49f * Grain(x * 1.19f, d * .64f) + .38f * S(.31f, 2.1f, channel);
            if (channel < 0) top -= .27f;
            gravel.Add(new(CreateScale(w, w * 1.62f, w * 1.1f) * CreateRotationY(R(-.94f, .91f)) * CreateTranslation(x, top - 1.62f * w, Lip(x) - d), Vector4.One));
        }
        rand = oldRandom;
        Add(wild["ledge"], 18, beds.ToArray());
        Add(wild["rubble"], 18, gravel.ToArray());
        // Water above the brink, with the same silhouette as the falling lips.
        Add(Grid(279, 40, (u, v) =>
        {
            float x = -4 + 32 * u;
            return V(x, LipY(x) + .12f * v, Lip(x) + .126f - v * 39);
        }), 19, [one]);
        bed = Basin();
        Discharge(-3.81f, -2.48f, 3.8f, .33f, 2, 0);
        Discharge(-2.46f, 1.94f, 7.46f, 1.34f, 3, 0);
        Discharge(2.01f, 3.48f, 6.63f, 1.89f, 4, 0);
        Discharge(5.27f, 6.65f, 6.71f, -.63f, 5, 0);
        Discharge(6.77f, 12.73f, 10.31f, .96f, 6, 0);
        Discharge(12.68f, 16.24f, 8.17f, -.79f, 7, 0);
        Discharge(16.25f, 17.44f, 7.74f, 1.24f, 8, 0);
        Discharge(17.52f, 18.47f, 6.42f, 1.81f, 9, 0);
        Discharge(21.16f, 23.61f, 6.43f, -1.63f, 10, 0);
        Discharge(23.64f, 24.36f, 4.19f, -1.07f, 11, 0);
        Discharge(25.73f, 26.26f, 3.94f, -.94f, 12, 0);
        Add(Grid(72, 52, (u, v) =>
        {
            float x = -13.58f + (u - .5f) * (4.18f - v) + 2.6f * S(0, 12, 19 * v);
            return V(x, 1.56f + .093f * Sin(x * 3.31f) + .14f * v, -36.35f + .32f * Cos(x * 3.32f) - v * 19);
        }), 19, [one]);
        Discharge(-15.67f, -12.89f, 4.14f, .58f, 13, 1);
        Discharge(-12.78f, -11.53f, 3.08f, -.49f, 14, 1);
        Add(Grid(72, 23, (u, v) =>
        {
            float x = -15.21f + u * 4.08f;
            return V(x, -10.47f + .093f * Sin(x * 3.31f), Shelf(x) + .11f - v * 5.61f);
        }), 19, [one]);
        Discharge(-15.21f, -14.48f, 4.42f, 1.84f, 15, 2);
        Discharge(-14.32f, -12.32f, 5.96f, 3.89f, 16, 2);
        Discharge(-12.18f, -11.22f, 3.76f, 1.85f, 17, 2);
        // Crosswind carries loose fine spray away from the heavy impact jets.
        Cloud(V(3, -26, -30), V(12, 7, 9), 2, .67f);
        Cloud(V(-4, -28, -25), V(11, 5, 8), 2, .55f);
        Cloud(V(14, -28, -29), V(15, 6, 11), 2, .57f);
        Cloud(V(-15, -9, -33), V(6, 4, 6), 2, .61f);
        Cloud(V(-12, -24, -24), V(8, 9, 6), 2, .48f);
        PlungePool();
        // Preserve the forest's original random sequence while allowing arbitrary
        // future changes to the number of rock and spray instances.
        rand = forestSeed;
        for (int j = 0; j < 22833; j++) rand.NextSingle();
    }
}
