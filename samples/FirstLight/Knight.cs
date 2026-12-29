partial class Film
{
    const int W = 49, N = 46, Guides = 112, Fibres = 6, Strands = Guides * Fibres, Steps = 24;
    Vector3[] cloth = new Vector3[W * N + Guides * Steps], old = new Vector3[W * N + Guides * Steps];
    Mesh cape;
    Mesh hair;
    readonly Vector3[] fibreAxes = new Vector3[Strands * Steps];
    ModelScene knight;
    ModelPrimitive[] parts;
    Matrix4x4[] bones;
    Matrix4x4 chest;
    enum Joint { Chest, Head, Belt, Sword, Arm, Wrist, Palm, Fingers, Thigh, Kneecap, Shin, Boot }
    record struct Binding(Joint Joint, int Side);
    Binding[] bindings = [];
    Vector2[] outsole;
    readonly List<(Mesh mesh, int index)> armour = [];
    static Binding Bind(string n)
    {
        if (n == "leatherbaldric" || n.StartsWith("goldpommel") || n.StartsWith("goldshoe") || n.StartsWith("goldgrip") || n.StartsWith("goldguard") || n.StartsWith("leatherhandle") || n.StartsWith("leathersheath")) return new(Joint.Sword, 0);
        if (n.StartsWith("arm")) return new(Joint.Arm, n[3] == 'L' ? -1 : 1);
        if (n.StartsWith("wrist"))
        {
            int side = n[5] == 'L' ? -1 : 1;
            if (n.Contains("finger") && !n.Contains("plate") && !n.EndsWith("thumb")) return new(Joint.Fingers, side);
            return new(n.Contains("finger") || n.Contains("mail") ? Joint.Palm : Joint.Wrist, side);
        }
        if (n.StartsWith("hip")) return new(Joint.Thigh, n[3] == 'L' ? -1 : 1);
        if (n.StartsWith("knee")) return new(n.Contains("leather") || n.Contains("toe") ? Joint.Boot : n.Contains("cop") ? Joint.Kneecap : Joint.Shin, n[4] == 'L' ? -1 : 1);
        if (n.StartsWith("helm") || n.StartsWith("rubypin") || n.StartsWith("goldw") || n.StartsWith("goldp") || n.StartsWith("goldk") || n.StartsWith("goldb") || n is "skull" or "mask" || n.StartsWith("slit")) return new(Joint.Head, 0);
        if (n.StartsWith("fauld") || n.StartsWith("goldrim") || n.Contains("belt") || n.StartsWith("goldstud")) return new(Joint.Belt, 0);
        return new(Joint.Chest, 0);
    }
    // Retain individual solids for contacts. The renderer draws all pieces
    // fixed to a common joint and material in a single indexed draw.
    void BatchArmour()
    {
        bindings = parts.Select(p => Bind(p.MeshName)).ToArray();
        foreach (var g in Enumerable.Range(0, parts.Length).GroupBy(i => (bindings[i], kind: kinds[parts[i].Mesh])))
        {
            List<Vertex> vs = []; List<uint> ids = [];
            foreach (int i in g)
            {
                var mesh = parts[i].Mesh;
                uint offset = (uint)vs.Count;
                foreach (uint index in mesh.Indices) ids.Add(offset + index);
                vs.AddRange(mesh.Vertices);
            }
            Mesh merged = new(vs.ToArray(), ids.ToArray());
            kinds[merged] = g.Key.kind; armour.Add((merged, g.First()));
        }
    }
    // Surface identifiers for the non-metallic parts share the same animated batch.
    static int Lining(string n) =>
        n.Contains("mail") ? 1 :
        n.Contains("toesole") || n.Contains("toeheel") ? 2 :
        n.Contains("toewelt") || n.Contains("toethread") ? 3 :
        n.Contains("toestrap") || n.Contains("toecounter") || n.Contains("strapcuff") || n.Contains("leathersheath") ? 7 :
        n.Contains("strap") || n.Contains("leather") ? 4 :
        n.Contains("ruby") ? 5 : n.Contains("black") || n.Contains("slit") || n == "skull" ? 6 : 0;

    // Fit each pair of scales and its rivet to the same bent finger. The
    // shorter outside fingers fold further in. The thumb opposes them from
    // the palm and stays there when the fingers close.
    static void Gauntlet(Mesh mesh, string name)
    {
        int side = name[5] == 'R' ? 1 : -1;
        if (name.EndsWith("thumb"))
        {
            var turn = CreateRotationZ(.53f * side, V(.251f * side, .73f, -.065f));
            foreach (ref var v in mesh.Vertices.AsSpan())
                v = v with { Position = Vector3.Transform(v.Position, turn), Normal = Vector3.TransformNormal(v.Normal, turn) };
            return;
        }
        // The model names each solid by digit, then by joint.
        int digit = name[name.IndexOfAny(['0', '1', '2', '3'])] - '0';
        float length = digit switch { 0 => 1.12f, 1 => 1.25f, 2 => 1.15f, _ => .94f };
        var scale = V(.87f, length, .84f);
        var knuckle = V(.322f * side, .705f, .034f * digit - .059f);
        var hinge = knuckle - Y * (.026f * length);
        foreach (ref var v in mesh.Vertices.AsSpan())
        {
            var p = knuckle + (v.Position - knuckle) * scale;
            float bend = (.37f + .089f * digit) * S(.696f, .64f, v.Position.Y);
            var curl = CreateRotationZ(-side * bend, hinge);
            v = v with
            {
                Position = Vector3.Transform(p, curl),
                Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal / scale, curl))
            };
        }
    }
    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(parts), nameof(bones), nameof(outsole), nameof(hair), nameof(cape), nameof(knight))]
    void Hero()
    {
        knight = assets.Scene("pilgrim");
        parts = knight.Primitives.ToArray();
        bones = new Matrix4x4[parts.Length];
        foreach (var p in parts)
        {
            var n = p.MeshName;
            // The fluted shoulder shells turn flat against the ribs on the inside.
            // Apply the same profile to inlaid trim and to the mail foundation.
            if (n == "cuirass")
            {
                // Scallop the breastplate out under the moving arm, keeping
                // the full depth of the central breastbone and flutes.
                var vs = p.Mesh.Vertices;
                for (int j = 0; j < vs.Length; j++)
                {
                    var v = vs[j]; var q = v.Position;
                    q.X *= 1 - .194f * S(1.13f, 1.31f, q.Y) * S(.084f, .211f, Abs(q.X));
                    vs[j] = v with { Position = q };
                }
            }
            if (n.StartsWith("arm"))
            {
                float side = n[3] == 'R' ? 1 : -1;
                var vertices = p.Mesh.Vertices;
                for (int j = 0; j < vertices.Length; j++)
                {
                    var v = vertices[j]; var q = v.Position;
                    // Narrow spaulders preserve the inner clearance while fitting the mailed arm.
                    float inward = .286f - side * q.X;
                    float k = n.Contains("strap") || n.Contains("buckle") || n.EndsWith("mail") ? 1 : .736f;
                    float sx = inward < 0 ? k : (side > 0 ? .39f : .37f);
                    float sy = k == 1 ? 1 : .89f;
                    float sz = k == 1 ? 1 : .76f;
                    q.X = side * (.286f - inward * sx);
                    q.Y = 1.249f + (q.Y - 1.249f) * sy;
                    q.Z *= sz;
                    vertices[j] = v with { Position = q, Normal = Vector3.Normalize(v.Normal / V(sx, sy, sz)) };
                }
            }
            if (n.StartsWith("wrist") && n.Contains("finger") && !n.Contains("plate")) Gauntlet(p.Mesh, n);
            int finish = Lining(n);
            int kind = n.Contains("gold") ? 10 : n.Contains("red") ? 11 : finish > 0 ? 12 : 9;
            if (kind == 12)
            {
                var vs = p.Mesh.Vertices;
                for (int j = 0; j < vs.Length; j++) vs[j] = vs[j] with { Color = new(finish, 0, 0, 1) };
            }
            else Distress(p.Mesh, n);
            Fit(p.Mesh);
            kinds[p.Mesh] = kind;
        }
        // Only the lowest vertex at each fore/aft station can bear weight.
        outsole = parts.Where(p => p.MeshName is "kneeRtoesole" or "kneeRtoeheel")
           .SelectMany(p => p.Mesh.Vertices).GroupBy(v => MathF.Round(v.Position.Z, 5))
           .Select(g => new Vector2(g.Key, g.Min(v => v.Position.Y))).ToArray();
        BatchArmour();
        cape = Grid(W - 1, N - 1, (u, v) => V(u, v, 0)); kinds[cape] = 13;
        var strip = Grid(1, Steps - 1, (u, v) => V(u, v, 0));
        hair = new(new Vertex[Strands * Steps * 2], Enumerable.Range(0, Strands).SelectMany(j => strip.Indices.Select(i => i + (uint)(j * Steps * 2))).ToArray());
        kinds[hair] = 14;
        for (int i = 0; i < fibreAxes.Length; i++)
            fibreAxes[i] = radial(i / Steps * 2.4f + i % Steps / (Steps - 1f) * .61f);
    }
    static Vector3 Anchor(int x)
    {
        float u = x / (W - 1f) - .5f;
        return V(.342f * u, 1.476f - .137f * u * u, .193f + .009f * Cos(u * 31));
    }
    Matrix4x4 hairline;
    Vector3 Root(int s)
    {
        float angle = 1.17f * Sin(9.87f * s);
        return Vector3.Transform(V(.112f * Sin(angle), 1.715f + .019f * Cos(s), .135f * Cos(angle) + .013f * Sin(s * 1.17f)), hairline);
    }
    static readonly float[] lengths = Enumerable.Range(0, Guides).Select(s => .032f + .006f * Sin(.64f * s) + .002f * Cos(3.7f * s)).ToArray();
    Matrix4x4 lastChest, olderChest;
    void ResetInertia() => lastChest = olderChest = chest;
    void ResetCloth()
    {
        ResetInertia();
        for (int j = 0; j < N; j++) for (int x = 0; x < W; x++)
        {
            float v = j / (N - 1f);
            cloth[j * W + x] = old[j * W + x] = Anchor(x) + V((x - 24) * .013f * S(0, .4f, v), -1.19f * v, .31f * v + .048f * Sin(.61f * x) * S(0, .21f, v));
        }
        for (int s = 0; s < Guides; s++) for (int j = 0; j < Steps; j++)
        {
            int i = W * N + s * Steps + j;
            cloth[i] = old[i] = Root(s) + V(0, -.024f * j, .26f * S(0, 10, j) + .008f * j);
        }
        for (int i = 0; i < 42; i++) StepCloth();
    }
    static Vector3 Limited(Vector3 f, float limit) => f * Min(1, limit / Max(1e-8f, f.Length()));
    void StepCloth()
    {
        // Current local coordinates of one step of inertial follow-through.
        Matrix4x4.Invert(chest, out var inverse);
        var lag = (lastChest * 2 - olderChest) * inverse - Identity;
        olderChest = lastChest; lastChest = chest;
        float ridge = S(17, 23, time), gust = .69f * Sin(1.58f * time) + .57f * Cos(2.71f * time + .76f * Sin(time)) + .34f * Cos(5.43f * time);
        float breeze = .55f + 1.26f * ridge;
        float cross = breeze + gust * (1.83f + .72f * ridge);
        float pressure = .94f + 2.34f * walking + ridge * .86f + 2.16f * Sin(time * 1.71f);
        for (int i = 0; i < W * N; i++)
        {
            int x = i % W;
            if (i < W) { cloth[i] = Anchor(x); continue; }
            float v = (i / W) / (N - 1f), u = (x - 24) / 24f;
            var p = cloth[i];
            float flap = Sin(time * 4.41f - 10.4f * v + u * 3.6f + .63f * Sin(time * 2.91f + u));
            float billow = Sin(time * 2.47f - 5.67f * v + u * 4.31f + .62f * Sin(.43f * x));
            float curl = Sin(time * 5.46f - 14 * v - 5 * u);
            float fringe = v * v * (.4f + u * u);
            float eddy = Sin(.645f * x + 2.3f * billow - 4 * v + time * 1.61f);
            float fold = Sin(.734f * x + .94f * Sin(time * 2.7f - 4 * v + 1.7f * u) + .56f * v * billow);
            var air = V(cross + 1.84f * billow + fringe * (3.4f * curl + 1.9f * u),
                -9.81f + 1.72f * flap + fringe * (2.34f * billow + 1.91f * curl),
                pressure + 3.54f * billow + 3.41f * flap + fringe * 5.89f * curl + 3.78f * fold + 1.64f * eddy);
            // A weak crosswise tension spreads the cloth. Its depth and pleats are free.
            // Dense wool catches less wind per unit mass than the loose hair.
            air = V(air.X * .31f, -9.81f + (air.Y + 9.81f) * .15f, air.Z * .123f);
            air.X += 12.8f * (u * (.18f + .31f * S(0, .39f, v)) + .034f * cross * v - p.X);
            // Air drag acts normal to the back. Let gravity pull the weave down
            // behind the harness and use the local contact depth as its resting support.
            float support = bias[CellY(p.Y) * NX + CellX(p.X)];
            float rest = Max(.13f, support) + .025f + .022f * fold;
            air.Z -= Max(0, p.Z - rest) * (62 - 34 * v);
            air.Z -= .68f * walking;
            var inertia = Limited(Vector3.Transform(p, lag), .0042f);
            cloth[i] = p + Limited((p - old[i]) * .957f, .031f) + air / 3600 + inertia * .27f;
            old[i] = p;
        }
        Weave();
        Constrain();
        FlowHair(lag, cross, pressure);
    }
    // One row of the weave: the spans its links pull towards.
    readonly record struct Course(float Span, float Diagonal);
    static readonly Course[] courses = Enumerable.Range(0, N).Select(j =>
    {
        float v = j / (N - 1f);
        float span = .0091f + .0109f * S(0, .34f, v) + .0053f * v;
        return new Course(span, Sqrt(.0273f * .0273f + span * span));
    }).ToArray();
    // Structural, shear and bend constraints. Alternate direction to avoid a preferred curl.
    // A stitch pulls on the stitches before it in its row and above it, and on none more than two columns
    // back. So a row can follow three columns behind the one above and still see the values it would see
    // after that row finished. Working on four rows at once keeps four chains of dependent arithmetic in
    // flight instead of one. The cloth is the same to the last bit.
    void Weave()
    {
        const int Rows = 4, Lag = 3;
        for (int pass = 0; pass < 6; pass++)
        {
            int dx = (pass & 1) == 0 ? 1 : -1;
            for (int first = 1; first < N; first += Rows)
            {
                int rows = Math.Min(Rows, N - first);
                for (int step = 0; step < W + (rows - 1) * Lag; step++)
                    for (int row = 0; row < rows; row++)
                    {
                        int c = step - row * Lag;
                        if ((uint)c < W) Stitch(cloth, bias, first + row, c, dx);
                    }
            }
        }
    }
    static void Stitch(Vector3[] cloth, float[] bias, int j, int c, int dx)
    {
        var (span, diagonal) = courses[j];
        int i = j * W + (dx > 0 ? c : W - 1 - c);
        var p = cloth[i];
        Pull(ref cloth[i - W], ref p, .0273f, j == 1);
        if (c > 0)
        {
            Pull(ref cloth[i - dx], ref p, span, false, .87f);
            Pull(ref cloth[i - W - dx], ref p, diagonal, j == 1, .29f);
        }
        if (c > 1) Pull(ref cloth[i - 2 * dx], ref p, span * 1.934f, false, .33f);
        if (j > 1) Pull(ref cloth[i - 2 * W], ref p, .0544f, j == 2, .53f);
        // Prevent long-chain stretch without straightening compressed folds.
        if (j >= 7 && Vector3.DistanceSquared(p, cloth[i - 7 * W]) > .0377f)
            Pull(ref cloth[i - 7 * W], ref p, .1941f, j == 7, .74f);
        p.Z = Max(p.Z, bias[CellY(p.Y) * NX + CellX(p.X)] + .011f);
        p.Y = Max(.067f, p.Y);
        cloth[i] = p;
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    static void Pull(ref Vector3 a, ref Vector3 b, float span, bool fixedRoot, float strength = 1)
    {
        var from = a;
        var d = b - from;
        var offset = d * ((1 - span / Max(1e-6f, d.Length())) * strength * (fixedRoot ? 1 : .5f));
        b -= offset;
        if (!fixedRoot) a = from + offset;
    }
    readonly float[] fall = new float[NX * NY];
    void FlowHair(Matrix4x4 lag, float cross, float pressure)
    {
        // Local contact with the cloth beneath each lock, independent of the far hem.
        Array.Clear(fall);
        for (int i = 0; i < W * N; i++)
        {
            var p = cloth[i]; int x = CellX(p.X), y = CellY(p.Y);
            fall[y * NX + x] = Max(fall[y * NX + x], p.Z + .026f);
        }
        for (int y = 0; y < NY; y++)
        {
            int k = y * NX;
            for (int i = k + 1; i < k + NX; i++) fall[i] = Max(fall[i], fall[i - 1] - .019f);
            for (int i = k + NX - 2; i >= k; i--) fall[i] = Max(fall[i], fall[i + 1] - .019f);
        }
        for (int i = NX; i < fall.Length; i++) fall[i] = Max(fall[i], fall[i - NX] - .022f);
        for (int i = fall.Length - NX - 1; i >= 0; i--) fall[i] = Max(fall[i], fall[i + NX] - .022f);
        for (int s = 0; s < Guides; s++)
        {
            int start = W * N + s * Steps;
            cloth[start] = Root(s);
            float side = Sin(9.87f * s), twist = twists[s];
            float phase0 = time * 5.6f + side * 1.55f + 1.25f * twist;
            float lift = Sin(phase0 * .68f + time * .63f);
            for (int j = 1; j < Steps; j++)
            {
                int i = start + j; float v = j / (Steps - 1f);
                var p = cloth[i];
                float ripple = Sin(phase0 - 7.3f * v + twist * Sin(time * 3.24f - v * 4));
                float flick = Cos(time * 8.1f - 11 * v + s * 1.739f);
                var air = V(cross * 1.24f + side * .95f + 4.26f * ripple + 5.92f * flick * v,
                    -10.8f + v * (3.27f * lift + 2.11f * flick),
                    pressure * 1.07f + 4.24f * lift + v * (5.77f * flick - 3.94f * ripple));
                cloth[i] = p + Limited((p - old[i]) * .949f, .041f) + Limited(Vector3.Transform(p, lag), .0048f) * .87f + air / 3600;
                old[i] = p;
            }
        }
        // Guides never touch each other. Settle four together, for the same reason as in Weave.
        for (int first = 0; first < Guides; first += 4)
            for (int it = 0; it < 5; it++) for (int j = 1; j < Steps; j++)
                for (int s = first; s < Math.Min(first + 4, Guides); s++) Settle(s, j);
    }
    static readonly float[] twists = Enumerable.Range(0, Guides).Select(s => Sin(s * 5.32f)).ToArray();
    void Settle(int s, int j)
    {
        int start = W * N + s * Steps, i = start + j;
        float len = lengths[s], twist = twists[s];
        var p = cloth[i];
        Pull(ref cloth[i - 1], ref p, len, j == 1);
        if (j > 1) Pull(ref cloth[i - 2], ref p, 1.983f * len, j == 2, .4f);
        float r = (p.Y - 1.46f) * 8.48f;
        float cowl = .294f * sqrtSafe(1 - r * r - p.X * p.X * 12);
        float local = fall[CellY(p.Y) * NX + CellX(p.X)];
        float edge = Max(local, cowl) + .014f + .013f * twist;
        if (j < 8)
        {
            float arc = j * .19635f;
            edge = Max(edge, cloth[start].Z + (.194f + .018f * twist) * Sin(arc));
        }
        if (p.Z < edge)
        {
            p.Z = edge; old[i].Z = Max(old[i].Z, edge - .003f);
        }
        cloth[i] = p;
        static float sqrtSafe(float x) => Sqrt(Max(0, x));
    }
    // All attachments, the render pose and the collision map share these matrices.
    public Vector4 leftSole, rightSole;
    void Rig()
    {
        float weight = walking;
        float breath = Sin(2.12f * time + .32f * Sin(.73f * time));
        float shift = S(19, 21, time) - .55f * S(27, 31, time);
        float stride = Sin(phase), sway = -Cos(phase - .072f) * weight;
        // A boot takes the load before the pelvis settles, followed by a slower rise.
        float compress = Exp(-10 * Pow(Cos(phase - .123f), 2)) * weight;
        float recoil = Exp(-6 * Pow(Cos(phase - .49f), 2)) * weight;
        float settle = Exp(-Max(0, time - 18.6f) * 3.1f) * Sin(Max(0, time - 18.6f) * 7.1f);
        float bob = -.009f + weight * (.019f * Cos(phase * 2 - .067f) - .032f) - .01f * compress + .0016f * breath - .014f * settle;
        float lateral = .049f * sway - .026f * shift;
        var basePose = CreateRotationY(-angle) * CreateTranslation(feet);
        var rPlant = Foot(1, lateral);
        var lPlant = Foot(-1, lateral);
        // Lower the pelvis as the leading leg reaches out. A smooth minimum keeps
        // the knee clear of the straight-leg singularity and avoids a snap on release.
        static float SoftMin(float a, float b)
        {
            float h = Max(.029f - Abs(a - b), 0);
            return Min(a, b) - h * h / .116f;
        }
        bob = SoftMin(bob, SoftMin(lPlant.HeightLimit, rPlant.HeightLimit));
        var pelvis = CreateRotationY(-.042f * stride * weight, Y * .91f) * CreateRotationZ(-.024f * sway, Y * .94f) * CreateTranslation(lateral, bob, 0);
        var root = pelvis * basePose;
        var lean = CreateRotationX(-.079f * weight + .011f * breath - .046f * settle - .025f * recoil, Y * 1.01f);
        chest = lean * CreateRotationZ(-.024f * sway - .021f * shift, Y * .95f) * CreateRotationY(.102f * Sin(phase - .34f) * weight + .092f * shift) * CreateTranslation(lateral, bob, 0) * basePose;
        float glance = .23f * (S(11, 12.8f, time) - S(13.7f, 15.3f, time)) - .35f * S(16.8f, 19.8f, time) + .23f * S(24, 31, time);
        float nod = -.124f * (S(15, 16.2f, time) - S(17.4f, 18.6f, time)) - .196f * S(19, 21, time) + .34f * S(24.2f, 29.8f, time);
        var pivot = Y * 1.575f;
        hairline = CreateRotationY(glance + .038f * Sin(time * .9f) - .073f * stride * weight, pivot) * CreateRotationX(nod + .016f * breath + .016f * weight * Sin(phase * 2 - .43f) - .028f * recoil, pivot) * CreateRotationZ(-.022f * Sin(1.35f * time), pivot);
        var head = hairline * chest;
        var sword = CreateRotationX(0.564f + .012f * Sin(phase - .65f) * weight + .007f * breath, V(.206f, .975f, -.021f)) * CreateRotationZ(0.183f, V(.206f, .975f, -.021f)) * CreateTranslation(0.055f, -0.045f, -0.086f) * root;
        var right = Leg(1, bob, lateral, basePose, rPlant);
        var left = Leg(-1, bob, lateral, basePose, lPlant);
        for (int i = 0; i < bindings.Length; i++)
        {
            var (joint, s) = bindings[i];
            float a = phase + (s < 0 ? PI : 0), swing = Sin(a - .33f) * weight;
            var m = chest;
            if (joint == Joint.Sword) m = sword;
            else if (joint is Joint.Arm or Joint.Wrist or Joint.Palm or Joint.Fingers)
            {
                var shoulder = V(.269f * s, 1.396f, 0);
                float reach = s == 1 ? .17f * shift : 0;
                m = CreateRotationX((-swing * .288f - .067f + .018f * breath + reach + .021f * recoil), shoulder) * CreateRotationZ(s * ((s > 0 ? .249f : .146f) + .024f * Cos(a) * weight + .027f * shift), shoulder) * CreateTranslation((s > 0 ? -.009f : -.017f) * s, -.023f + .009f * Cos(a - .53f) * weight + .005f * breath - .009f * recoil, 0) * chest;
                if (joint != Joint.Arm)
                {
                    float flex = .214f + .186f * Max(0, -Sin(a - .69f)) * weight + .034f * breath;
                    m = CreateRotationY(s * .135f * Sin(a - .4f) * weight, V(s * .286f, 1.084f, 0)) * CreateRotationX(flex, Y * 1.084f) * m;
                    if (joint is Joint.Fingers or Joint.Palm)
                    {
                        m = CreateRotationX(-.11f + .073f * Sin(a - .63f) * weight, Y * .78f) * m;
                        if (joint == Joint.Fingers)
                        {
                            float clench = .15f + .16f * shift + .074f * Sin(time * 2.4f + s);
                            m = CreateRotationZ(-s * clench, V(.286f * s, .725f, 0)) * m;
                        }
                    }
                }
            }
            else if (joint == Joint.Thigh) m = s == 1 ? right.Thigh : left.Thigh;
            else if (joint == Joint.Kneecap) m = s == 1 ? right.Cap : left.Cap;
            else if (joint == Joint.Shin) m = s == 1 ? right.Shin : left.Shin;
            else if (joint == Joint.Boot) m = s == 1 ? right.Boot : left.Boot;
            else if (joint == Joint.Head) m = head;
            else if (joint == Joint.Belt)
                m = CreateRotationX(.034f * weight * (1 + Cos(phase * 2)), Y * 1.05f) * root;
            bones[i] = m;
        }
        UpdateBarrier();
    }
    // Evaluate successive footprints in world space. During the 52.2% support
    // phase the boot stays on its mark while the body moves over it.
    record struct Landing(float Forward, float Dx, float Drop, float HeightLimit, Matrix4x4 Boot);
    Landing Foot(int side, float lateral)
    {
        const float cycle = 2 / Cadence, release = .261f, contact = 1 - release;
        float f = (time - StopAt) / cycle + (side > 0 ? .5f : 0);
        f -= Floor(f);
        float t0 = time - f * cycle;
        Vector3 Plant(float t, out float yaw)
        {
            var center = PathAt(t, out yaw);
            float stance = S(17.7f, 19.13f, t);
            return center + Vector3.Transform(V(side * (.132f + .021f * stance), 0, -.064f * side * stance), CreateRotationY(-yaw));
        }
        var p0 = Plant(t0, out float a0);
        var p1 = Plant(t0 + cycle, out float a1);
        float v = Math.Clamp((f - release) / (contact - release), 0, 1);
        float blend = S(0, 1, v);
        var mark = L(p0, p1, blend);
        // Follow the curved trail during swing instead of cutting across the planted leg.
        mark += PathAt(t0 + cycle * blend, out _) - L(PathAt(t0, out _), PathAt(t0 + cycle, out _), blend);
        float motion = S(.003f, .39f, Vector3.Distance(p0, p1));
        mark += Vector3.Transform(X, CreateRotationY(-angle)) * side * (.019f * Sin(PI * v) * motion);
        float toe = S(.157f, release, f) * (1 - S(release, .51f, f));
        float heel = S(.526f, contact, f) * (1 - S(contact, .806f, f));
        float pitch = motion * (.188f * heel - .43f * toe);
        // Rotate the boot onto its actual heel or toe envelope before leaving the ground.
        float c = Cos(pitch), sn = Sin(pitch), lowest = float.PositiveInfinity;
        foreach (var q in outsole) lowest = Min(lowest, .085f + (q.Y - .085f) * c - q.X * sn);
        float lift = motion * .051f * Pow(Max(0, Sin(PI * v)), 2f) + .003f - lowest;
        float yaw = float.Lerp(a0, a1, blend);
        // Roll the ankle around the heel or the ball of the boot in stance.
        float pivotZ = pitch < 0 ? -.186f : .083f;
        float shiftZ = pivotZ * (1 - Cos(pitch)) - .085f * Sin(pitch);
        mark += Vector3.Transform(Z * shiftZ, CreateRotationY(-yaw));
        float ground = H(mark.X, mark.Z);
        var world = CreateRotationX(pitch, Y * .085f) * CreateRotationY(-yaw, V(.118f * side, 0, 0)) * CreateTranslation(mark + V(-.118f * side, ground + lift - .003f, 0));
        var contactPose = new Vector4(mark, yaw);
        contactPose.Y = motion * .051f * Pow(Max(0, Sin(PI * v)), 2f);
        if (side > 0) rightSole = contactPose; else leftSole = contactPose;
        var local = Vector3.Transform(mark - feet, CreateRotationY(angle));
        float forward = -local.Z, dx = local.X - lateral - .126f * side;
        float drop = .828f - lift - ground;
        float bound = Sqrt(Max(.1f, .822f * .822f - forward * forward - dx * dx)) - drop;
        return new(forward, dx, drop, bound, world);
    }
    (Matrix4x4 Thigh, Matrix4x4 Shin, Matrix4x4 Boot, Matrix4x4 Cap) Leg(int side, float bob, float lateral, Matrix4x4 body, Landing target)
    {
        float forward = target.Forward, dx = target.Dx, drop = target.Drop + bob;
        float reach = Sqrt(drop * drop + forward * forward + dx * dx);
        float upper = Atan2(forward, Sqrt(drop * drop + dx * dx)) + Acos(Math.Clamp((.42f * .42f + reach * reach - .405f * .405f) / (.84f * reach), -1, 1));
        float bend = Acos(Math.Clamp((reach * reach - .42f * .42f - .405f * .405f) / (2 * .42f * .405f), -1, 1));
        if (side > 0) kneeAngles.X = bend; else kneeAngles.Y = bend;
        var thigh = CreateRotationX(upper, Y * .91f) * CreateRotationZ(Atan2(dx, Max(.4f, drop)), V(side * .118f, .91f, 0)) * CreateTranslation(lateral + .008f * side, bob, 0) * body;
        var shin = CreateRotationX(-bend, Y * .49f) * thigh;
        var cap = CreateRotationX(-.52f * bend, Y * .49f) * thigh;
        return (thigh, shin, target.Boot, cap);
    }
    void Pose()
    {
        foreach (var (mesh, i) in armour) AddArmour(mesh, bones[i]);
        for (int i = 0; i < W * N; i++)
        {
            int x = i % W, j = i / W;
            Vector3 dx = cloth[i + (x < W - 1 ? 1 : 0)] - cloth[i - (x > 0 ? 1 : 0)], dy = cloth[i + (j < N - 1 ? W : 0)] - cloth[i - (j > 0 ? W : 0)];
            cape.Vertices[i] = new(Vector3.Transform(cloth[i], chest), Vector3.TransformNormal(Vector3.Normalize(Vector3.Cross(dx, dy)), chest), Vector4.One, new(x / (W - 1f), j / (N - 1f)));
        }
        // The six fibres of a lock share the simulated tangent and lateral sway.
        for (int guide = 0; guide < Guides; guide++)
        for (int j = 0; j < Steps; j++)
        {
            float v = j / (Steps - 1f);
            int knot = W * N + guide * Steps + j;
            var tangent = Vector3.Normalize(cloth[knot + (j < Steps - 1 ? 1 : 0)] - cloth[knot - (j > 0 ? 1 : 0)] + Y * .00001f);
            var direction = new Vector4(Vector3.TransformNormal(tangent, chest), 1);
            var sway = X * (.009f * v * Sin(12 * v + guide * .34f - time * 3.8f));
            float w = .0023f * (1 - .89f * v);
            for (int fibre = 0; fibre < Fibres; fibre++)
            {
                int strand = guide * Fibres + fibre, i = strand * Steps + j;
                var axis = fibreAxes[i];
                var center = cloth[knot] + axis * (.0053f + .007f * v + .004f * Sin(strand * 2.2f + v * 14 - time * 3.41f)) + sway;
                var normal = Vector3.TransformNormal(Vector3.Normalize(Vector3.Cross(axis, tangent) + Y * 1e-7f), chest);
                hair.Vertices[i * 2] = new(Vector3.Transform(center - axis * w, chest), normal, direction, new(strand, v));
                hair.Vertices[i * 2 + 1] = new(Vector3.Transform(center + axis * w, chest), normal, direction, new(strand, v));
            }
        }
        cape.MarkVerticesChanged(); hair.MarkVerticesChanged();
        scene.Add(Dress(cape), Identity, Vector4.One); scene.Add(Dress(hair), Identity, Vector4.One);
    }
}
