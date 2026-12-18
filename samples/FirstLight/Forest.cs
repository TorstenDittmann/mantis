sealed partial class Film
{
    static float Trail(float x, float z)
    {
        const float radius = 2.26f;
        float start = Advance(10);
        if (z < start) return Abs(x);
        if (x < -radius) return Abs(z - start - radius);
        return Abs(Sqrt((x + radius) * (x + radius) + (z - start) * (z - start)) - radius);
    }
    static float H(float x, float z) => S(.49f, 2, Min(Abs(x), Trail(x, z))) * (.28f + .22f * Sin(x * 1.13f + z * .72f) + .09f * Cos(2 * x - z * 2) + .04f * Sin(6 * x + 4 * z));
    static float Edge(float x) => -1.42f + .63f * Abs(x) + .18f * Sin(2 * x);
    void BuildForest()
    {
        var wild = assets.Scene("wild").Primitives.ToDictionary(x => x.MeshName, x => x.Mesh);
        List<Instance> roots = [], trunks = [], limbs = [], leaves = [], stones = [], motes = [];
        Add(Grid(350, 350, (u, v) => { float x = 46 * (u - .5f), z = Edge(x) + v * 40; return V(x, H(x, z), z); }), 1, [one]);
        void rock(float x, float y, float z, float w, float h, float d)
        {
            stones.Add(new(CreateScale(w, h, d) * CreateRotationY(R(-.42f, .42f)) * CreateTranslation(x, y - h, z), Vector4.One * R(.52f, 1.18f)));
        }
        void leaf(Vector3 p, float a, float pitch, float len, float width)
        {
            leaves.Add(new(CreateScale(width, len, len) * CreateRotationY(R(-1, 1)) * CreateRotationX(pitch) * CreateRotationY(a) * CreateTranslation(p), C(R(.5f, 1.3f), R(.6f, 1.4f), R(.4f, 1))));
        }
        void tree(float x, float z, float size)
        {
            if (x < 0 && z < 10) x -= 1.58f;
            Vector3 p = V(x, H(x, z) - .24f, z);
            trunks.Add(new(CreateScale(size) * CreateRotationY(R(0, 6)) * CreateTranslation(p), Vector4.One));
            if (Abs(x) > 15 || z > 30) return;
            for (int j = 0; j < 18; j++)
            {
                float a = j * 2.4f + x, pitch = R(.78f, 1.43f);
                bool root = j < 6; if (x == 4.55f && !root && Cos(a) < .26f) continue; if (root && Abs(x) < 3.6f && x * Sin(a) < 0) continue;
                var start = p + Y * (root ? .64f : 4.12f + (.68f * (j - 6))) * size;
                float l = root ? .63f : R(.62f, 1.16f);
                var transform = CreateScale(size * (root ? 1.42f : 1), size * l, size) * CreateRotationX(root ? 1.89f : pitch) * CreateRotationY(a) * CreateTranslation(start);
                if (root) roots.Add(new(transform, Vector4.One)); else limbs.Add(new(transform, Vector4.One));
                if (root) continue;
                for (int k = 0; k < 6; k++)
                {
                    var q = Vector3.Transform(V(.23f, .9f + .51f * k, .13f), transform);
                    float b = a + R(.38f, 1.34f) * (k % 2 == 0 ? -1 : 1);
                    var twig = CreateScale(.27f * size, .43f * size, .27f * size) * CreateRotationX(pitch - .2f) * CreateRotationY(b) * CreateTranslation(q);
                    limbs.Add(new(twig, Vector4.One));
                    for (int r = 0; r < 22; r++)
                    {
                        var f = Vector3.Transform(V(.28f, R(1, 4.3f), .14f), twig);
                        leaf(f, R(0, Tau), R(.55f, 2.54f), size * R(.29f, .75f), size * R(.32f, .87f));
                    }
                }
            }
        }
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 115; i++)
        {
            float x = s * R(2.7f, 32), z = R(-3, 38);
            if (z < Edge(x) + .9f || x > 0 && x < 11 && z < 12 || x < 0 && x > -6 && z > 9 && z < 18) continue;
            tree(x, z, R(.54f, 1.43f));
        }
        tree(-2.8f, 20, 1.3f); tree(3.6f, 18, 1.18f); tree(-3.43f, 6.6f, 1.13f); tree(4.9f, 10.8f, .92f);
        for (int j = 0; j < 4600; j++)
        {
            float x = R(-12, 12), z = R(0, 26);
            if (z < Edge(x) || Abs(x) < R(.45f, 1.14f)) continue;
            Vector3 p = V(x, H(x, z) - .034f, z);
            float len = R(.125f, .55f);
            if (j % 7 == 0) rock(x, p.Y + len * .58f, z, len, len, len * .78f);
            for (int k = 0; k < 10; k++) leaf(p, 2.4f * k + j, R(.21f, 1.43f), len * R(.53f, 1.24f), len * R(.11f, .52f));
        }
        for (int j = 0; j < 900; j++)
        {
            float x = R(-3, 3), z = R(0, 25), r = R(.011f, .082f);
            rock(x, H(x, z) + .23f * r, Max(z, Edge(x) + .1f), r, r, r);
        }
        // Stitch an irregular edge directly to the trail without stretching boulders.
        Add(Relief(420, 110, (u, v) =>
        {
            float x = 46 * (u - .5f), z = Edge(x);
            float y = H(x, z);
            float n = Grain(x * .72f, v * 14) + .36f * Grain(x * 2.8f, v * 48);
            return V(x, y - 38 * v, z - S(0, .062f, v) * (.71f + n * .47f) - v * 2.75f);
        }), 18, [new(Identity, new(2, 1, 0, 1))]);
        for (float x = -28; x < 28; x += .75f) rock(x, H(x, Edge(x)) - .07f, Edge(x) + .19f, .68f, 1.32f, .49f);
        // Fern rosettes: pairs of leaflets follow an arched rachis.
        for (int i = 0; i < 175; i++)
        {
            float x = R(.87f, 4.8f) * (i % 2 == 0 ? -1 : 1), z = R(1.5f, 23);
            if (z < Edge(x) + .45f) continue;
            var p = V(x, H(x, z), z);
            float size = R(.46f, 1.04f);
            for (int j = 0; j < 6; j++)
            {
                float a = i + j * 2.4f, l = size * R(.58f, 1.03f);
                for (int k = 0; k < 13; k++)
                {
                    float u = k / 13f;
                    var basePos = p + l * (radial(a) * (.21f * u + .48f * u * u) + Y * (1.28f * u - .91f * u * u));
                    float g = (1 - u * u) * .15f + .025f;
                    leaf(basePos, a, Atan2(.21f + .96f * u, 1.28f - 1.82f * u), l * .134f, l * .031f);
                    if (k > 1) for (int sign = -1; sign <= 1; sign += 2) leaf(basePos, a + .93f * sign, .75f + 1.16f * u, l * g, l * g * .68f);
                }
            }
        }
        tree(4.55f, 6.24f, .94f);
        // A foreground trunk screens the approach until the path turns.
        var saveRng = rand; rand = new Random(791);
        tree(-2.68f, 13.43f, 1.09f);
        rand = saveRng;
        // Thin spires of forest line the distant rim.
        List<Instance> firs = [];
        Gorge(wild, firs, stones);
        // Small-scale silhouettes and colour variation at path level.
        List<Instance> fungi = [], bluebells = [], vines = [], grass = [];
        foreach (var item in trunks)
        {
            var m = item.Model;
            if (Abs(m.M41) > 9 || m.M43 > 26) continue;
            float a = Atan2(-m.M41, 9 - m.M43);
            for (int j = 0; j < 7; j++)
            {
                float y = R(.46f, 1.46f);
                fungi.Add(new(CreateScale(R(.22f, .62f)) * CreateRotationZ(R(-.19f, .19f)) * CreateTranslation(0, y, .84f + .86f * Exp(-y * 2)) * CreateRotationY(a + R(-.24f, .24f)) * CreateScale(m.M22) * CreateTranslation(m.Translation), Vector4.One));
            }
        }
        foreach (var b in limbs)
        {
            var m = b.Model;
            if (Abs(m.M41) > 11 || m.M42 < 4 || m.M42 > 8 || m.M43 > 25 || R() > .11f) continue;
            for (int j = 0; j < 3; j++)
            {
                float len = R(.51f, 1.4f);
                var tip = Vector3.Transform(V(.39f, R(2.68f, 3.26f), .11f), m);
                if (Abs(tip.X) < 1.65f || tip.Z < 2) continue;
                var vine = CreateScale(1, len, 1) * CreateTranslation(tip - Y * (2 * len));
                vines.Add(new(vine, Vector4.One));
                for (int g = 0; g < 27; g++)
                {
                    float u = R(.01f, 1.95f);
                    leaf(Vector3.Transform(V(.03f * Sin(4 * u), u, 0), vine), g * 2.4f, R(1.66f, 2.91f), R(.1f, .36f), R(.2f, .39f));
                }
            }
        }
        for (int j = 0; j < 1300; j++)
        {
            float x = R(.68f, 5.5f) * (j % 2 == 0 ? 1 : -1), z = R(0, 25);
            if (z < Edge(x) + .19f) continue;
            var p = V(x, H(x, z) - .016f, z);
            for (int k = 0; k < 10; k++)
            {
                float size = R(.08f, .33f);
                grass.Add(new(CreateScale(size) * CreateRotationX(R(-.35f, .85f)) * CreateRotationY(R(0, Tau)) * CreateTranslation(p), Vector4.One));
            }
            if (j % 9 == 0) for (int k = 0; k < 8; k++)
            {
                bluebells.Add(new(CreateScale(R(.108f, .314f)) * CreateRotationX(R(.12f, .56f)) * CreateRotationY(k * 2.4f) * CreateTranslation(p + radial(k * 2.4f) * .042f), C(R(.45f, 1), 1, 1)));
            }
        }
        bool OnTrail(Instance i) => i.Model.M42 < .31f && i.Model.M41 < -.35f && Trail(i.Model.M41, i.Model.M43) < .61f;
        leaves.RemoveAll(OnTrail);
        grass.RemoveAll(OnTrail);
        bluebells.RemoveAll(OnTrail);
        stones.RemoveAll(i => (OnTrail(i) || Trail(i.Model.M41, i.Model.M43) < .285f) && i.Model.M22 < 1);
        // Keep the low tracking path clear of foreground stems without
        // flattening the fern banks visible from the other cameras.
        bool NearLens(Instance i) => i.Model.M41 > 0 && i.Model.M41 < 1.24f && i.Model.M43 > 1.25f && i.Model.M43 < 8.96f && i.Model.M42 < 1.4f;
        leaves.RemoveAll(NearLens); bluebells.RemoveAll(NearLens); grass.RemoveAll(NearLens);
        var oldRand = rand; rand = new Random(480);
        List<Instance> mulch = [], sticks = [], reeds = [], understory = [];
        for (int j = 0; j < 3200; j++)
        {
            float x = R(-4.7f, 4.7f), z = R(.2f, 21);
            if (z < Edge(x) + .16f) continue;
            float distance = Trail(x, z);
            if (distance < .29f && R() < .9f) continue;
            float len = R(.044f, .145f), yaw = R(-PI, PI);
            float ax = Sin(yaw), az = Cos(yaw);
            float y = H(x, z);
            float slope = Atan2(H(x + len * ax, z + len * az) - y, len);
            var pose = CreateRotationX(PI * .5f - slope) * CreateRotationY(yaw) * CreateTranslation(x, y + .006f, z);
            if (j % 9 == 0) sticks.Add(new(CreateScale(len * 1.3f) * pose, Vector4.One));
            else mulch.Add(new(CreateScale(len * R(.86f, 1.7f), len, len) * pose, C(R(), R(), R())));
            if (distance < 1.28f || j % 3 != 0) continue;
            for (int a = 0; a < 7; a++)
            {
                float l = R(.08f, .32f), angle = a * 2.4f + yaw;
                var m = CreateRotationY(angle) * CreateTranslation(x, y - .008f, z);
                reeds.Add(new(CreateScale(l) * CreateRotationX(R(.12f, .65f)) * m, C(R(.4f, .92f), R(.72f, 1.29f), 1)));
                if (a < 4) understory.Add(new(CreateScale(l * 1.4f, l, l) * CreateRotationX(R(.67f, 1.43f)) * m, C(R(.55f, 1.16f), R(.67f, 1.05f), 1)));
            }
        }
        rand = oldRand;
        Add(wild["twig"], 2, sticks.ToArray()); Add(wild["rush"], 3, reeds.ToArray());
        Add(wild["sorrel"], 3, understory.ToArray());
        var dead = wild["leaf"]; Add(new(dead.Vertices, dead.Indices), 22, mulch.ToArray());
        Add(wild["bell"], 16, bluebells.ToArray());
        Add(wild["shelf"], 17, fungi.ToArray());
        Add(wild["vine"], 2, vines.ToArray());
        Add(wild["blade"], 3, grass.ToArray());
        // Offset the crown tiers to avoid identical silhouettes along the horizon.
        List<Instance> fans = [];
        var before = rand; rand = new Random(339);
        foreach (var conifer in firs)
        {
            var trunk = conifer.Model;
            if (trunk.M22 < .30f || trunk.M43 < -76) continue;
            for (int j = 0; j < 19; j++)
            {
                float h = R(1.31f, 5.61f), side = R(.82f, 1.57f) * (1.22f - .17f * h);
                var tr = CreateScale(side) * CreateRotationX(R(1.37f, 2.17f)) * CreateRotationY(j * 2.4f + h * .32f) * CreateTranslation(.115f * Sin(.81f * h), h, -.034f * h) * trunk;
                fans.Add(new(tr, Vector4.One));
            }
        }
        rand = before;
        Add(wild["frond"], 15, fans.ToArray());
        Add(wild["fir"], 15, firs.ToArray());
        Add(wild["root"], 2, roots.ToArray());
        // Reserve the deeply undercut bark silhouette for the dolly route.
        var close = trunks.Where(i => Abs(i.Model.M41) < 9 && i.Model.M43 < 27).ToArray();
        var far = trunks.Except(close).ToList();
        for (int j = 0; j < 96; j++)
        {
            float x = R(-8, -2.8f), z = R(2, 25);
            if (z < Edge(x) + 1 || z > 9 && z < 18 || Abs(z - 6) < 2) continue;
            far.Add(new(CreateScale(R(.24f, .45f), R(.55f, 1.11f), R(.25f, .59f)) * CreateTranslation(x, -.13f, z), Vector4.One));
        }
        Add(wild["sapling"], 2, far.ToArray());
        Add(wild["cedar"], 2, close); Add(wild["bough"], 2, limbs.ToArray());
        leaves.RemoveAll(item => item.Model.M42 > 3 && item.Model.M43 < 1 && item.Model.M41 > -16 && item.Model.M41 < 3);
        Add(wild["leaf"], 3, leaves.ToArray()); Add(wild["crag"], 4, stones.Where(i => i.Model.M22 > .14f).ToArray());
        Add(wild["shale"], 4, stones.Where(i => i.Model.M22 <= .14f).ToArray());
        // Copper beech leaves drift down in gusts, with rotating petioles.
        var blade = wild["leaf"];
        List<Instance> drifting = [];
        for (int j = 0; j < 145; j++)
        {
            float span = R(.064f, .162f);
            drifting.Add(new(CreateScale(span) * CreateRotationY(R(0, Tau)) * CreateTranslation(R(-8, 8), R(), R(-3, 25)), C(R(), R(), R())));
        }
        Add(new(blade.Vertices, blade.Indices), 20, drifting.ToArray());
        // A tapered planform with a fan tail, separated primaries and a bent wrist.
        var rook = Grid(72, 5, (u, v) =>
        {
            float across = u * 2 - 1, a = Abs(across);
            float lead = .14f * S(0, .49f, a) - .09f * S(.48f, 1, a) + .32f * (1 - S(0, .10f, a));
            float chord = (.36f - .19f * a + .061f * Sin(a * 4.1f)) * (1 - S(.74f, 1.04f, a)) + .56f * (1 - S(.05f, .16f, a));
            float tips = S(.57f, .89f, a) * .083f * Cos(92 * a) * v;
            return V(lead - v * chord + tips, .066f * Sin(PI * v) + .18f * a - .17f * a * a, across);
        });
        List<Instance> flight = [];
        for (int j = 0; j < 11; j++)
        {
            float x = -5.3f - 1.51f * j + R(-.9f, .9f);
            flight.Add(new(CreateScale(R(.62f, .94f)) * CreateTranslation(x, R(5.8f, 9.4f), -36 + R(-8, 8)), C(R(), R(), R())));
        }
        Add(rook, 21, flight.ToArray());
        var quad = Grid(1, 1, (u, v) => V(u - .5f, v - .5f, 0));
        for (int i = 0; i < 1900; i++) motes.Add(new(CreateScale(R(.006f, .023f)) * CreateTranslation(R(-10, 10), R(.15f, 9), R(-4, 28)), Vector4.One));
        Add(quad, 7, motes.ToArray()); Add(new(quad.Vertices, quad.Indices), 8, water.ToArray());
    }
}
