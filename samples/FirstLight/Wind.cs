// Motion the original Metal vertex shader added on the GPU. The engine's surface functions
// cannot move vertices, so the same formulas run on the CPU at presentation time and update
// instance transforms or small dynamic meshes. Nothing here touches the simulation.
partial class Film
{
    readonly List<Cell> swaying = [];
    DynamicInstances? leafFall, motes, spray;
    Instance[] leafRest = [], moteRest = [], parcels = [];
    Mesh? flock, flockRest;
    Instance[] flockAt = [];

    void PrepareMotion(List<Batch> fixedOut)
    {
        foreach (var b in place)
        {
            int kind = kinds[b.Mesh];
            if (kind is 2 or 3 or 4 or 15 or 16 or 17 or 18 or 22 && b.Instances.Length > 1) BuildCells(b, kind);
            else if (kind == 20) { leafRest = b.Instances; leafFall = new(b.Instances); fixedOut.Add(leafFall.Bind(Dress(b.Mesh), RenderPass.Color)); }
            else if (kind == 7) { moteRest = b.Instances; motes = new(b.Instances); }
            else if (kind == 21) { flockRest = b.Mesh; flockAt = b.Instances; }
            else if (kind == 8) parcels = b.Instances;
        }
        var quad = place.First(b => kinds[b.Mesh] == 7).Mesh;
        var glow = assets.Surface("spray").CreateMaterial(Pbr(0, 0, 0, 0, 1))
            .With("shine", 0).With("tint", new Vector4(2.3f, 1.11f, .32f, 0));
        moteMesh = new(quad.Vertices, quad.Indices) { Shading = glow };
        sprayMesh = new(quad.Vertices, quad.Indices) { Shading = assets.Surface("spray").CreateMaterial(Pbr(1, 1, 1, 0, .6f)) };
        // One parcel in Thin stands for the others. Each draws longer and more opaque.
        var kept = new List<Instance>();
        for (int i = 0; i < parcels.Length; i += Thin) kept.Add(parcels[i]);
        parcels = kept.ToArray();
        spray = new(new Instance[parcels.Length]);
        sprayFar = new(new Instance[parcels.Length / 2]);
        sprayed = new Instance[parcels.Length];
        if (flockRest != null)
        {
            var src = flockRest;
            var vs = new Vertex[src.Vertices.Length * flockAt.Length];
            var ids = new uint[src.Indices.Length * flockAt.Length];
            for (int k = 0; k < flockAt.Length; k++)
            for (int j = 0; j < src.Indices.Length; j++) ids[k * src.Indices.Length + j] = src.Indices[j] + (uint)(k * src.Vertices.Length);
            flock = new(vs, ids) { Material = MaterialOf(21) };
        }
    }
    const int Thin = 6;
    Instance[] sprayed = [];
    Mesh? moteMesh, sprayMesh;

    void Animate(Vector3 from)
    {
        float t = time;
        // Grass, rushes, sorrel and leaves bend from the root with the gusts. The original
        // displacement grows with the blade's own height, which is a shear of the instance.
        bool forest = Forest;
        if (forest) foreach (var group in swaying)
        {
            for (int i = 0; i < group.Half.Length; i++)
            {
                var m = group.Half[i].Model;
                var o = m.Translation;
                float size = V(m.M21, m.M22, m.M23).Length();
                Vector3 d;
                if (group.Kind == 3)
                {
                    float g = t * 1.45f + o.X * .8f + o.Z * .35f;
                    d = V(.114f * Sin(g) + .048f * Cos(t * 3.1f + o.Z * 3), .042f * Sin(g * 2), .052f * Cos(g)) * size;
                }
                else d = V(.5f * .031f * Sin(t * 1.98f + o.Z), 0, 0);
                m.M21 += d.X; m.M22 += d.Y; m.M23 += d.Z;
                group.Live![i] = group.Half[i] with { Model = m };
            }
        }
        // Copper beech leaves tumble down through the light.
        if (leafFall != null && forest)
            for (int i = 0; i < leafRest.Length; i++)
            {
                var (m, c) = (leafRest[i].Model, leafRest[i].Color);
                var o = m.Translation;
                float a = Frac(o.Y + t * (.055f + .046f * c.X));
                float gust = 2.86f * t + o.Z + c.Z * 18;
                float twist = 3.4f * Sin(gust * .61f) + 2.3f * t;
                var spin = new Matrix4x4(Cos(twist), -Sin(twist), 0, 0, Sin(twist), Cos(twist), 0, 0, 0, 0, 1, 0, 0, 0, 0, 1)
                    * new Matrix4x4(1, 0, 0, 0, 0, Cos(gust), Sin(gust), 0, 0, -Sin(gust), Cos(gust), 0, 0, 0, 0, 1);
                var linear = m; linear.Translation = Vector3.Zero;
                var at = V(o.X, 8.3f - 9.2f * a + .15f * Cos(gust), o.Z) + V(2.8f * a + .54f * Sin(gust * .49f), 0, .41f * Cos(twist * .58f));
                var model = linear * spin; model.Translation = at;
                leafFall[i] = leafRest[i] with { Model = model };
            }
        BillboardAxes(out var right, out var up, out var forward);
        if (motes != null && forest)
            for (int j = 0; j < moteRest.Length; j++)
            {
                var m = moteRest[j].Model;
                var q = m.Translation + V(.55f * Sin(t * .53f + j), .38f * Cos(t * .69f + j), Sin(t * .43f + j));
                float size = Min(m.M11, .0035f * Max(.1f, Vector3.Distance(q, from))) * 1.8f;
                var model = new Matrix4x4(
                    right.X * size * 1.1f, right.Y * size * 1.1f, right.Z * size * 1.1f, 0,
                    up.X * size * 1.1f, up.Y * size * 1.1f, up.Z * size * 1.1f, 0,
                    forward.X, forward.Y, forward.Z, 0, q.X, q.Y, q.Z, 1);
                motes[j] = new(model, new(1, 0, Sin(t * 2 + j) * .4f + .6f, 0));
            }
        if (flock != null && t > 27) Fly(t);
        if (spray != null && t > 17) Spray(t, from, forward);
    }

    static float Frac(float x) => x - Floor(x);

    void BillboardAxes(out Vector3 right, out Vector3 up, out Vector3 forward)
    {
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        Vector3 At(float x, float y, float z) { var p = Vector4.Transform(new Vector4(x, y, z, 1), inverse); return V(p.X, p.Y, p.Z) / p.W; }
        var center = At(0, 0, .5f);
        right = Vector3.Normalize(At(.01f, 0, .5f) - center);
        up = Vector3.Normalize(At(0, .01f, .5f) - center);
        forward = Vector3.Normalize(Vector3.Cross(right, up));
    }

    // Rooks glide out over the gorge in the last shot, flexing and banking their wings.
    void Fly(float t)
    {
        var src = flockRest!.Vertices;
        var dst = flock!.Vertices;
        for (int k = 0; k < flockAt.Length; k++)
        {
            var (m, c) = (flockAt[k].Model, flockAt[k].Color);
            var o = m.Translation;
            float scale = m.M11;
            for (int j = 0; j < src.Length; j++)
            {
                var v = src[j];
                var b = v.Position * scale;
                float a = Abs(v.Position.Z), phase = t * (13.6f + c.X * 3) + c.Z * 31;
                float glide = S(-.46f, .49f, Sin(t * 1.73f + c.Y * 18));
                float flex = .14f + .076f * Sin(phase * .21f) + glide * .97f * Sin(phase - 1.72f * a);
                float bank = .44f * Sin(t * .81f + o.X * .07f) + .35f * glide;
                b.Y += Abs(b.Z) * Sin(flex); b.Z *= Cos(flex);
                b = V(b.X, b.Y * Cos(bank) + b.Z * Sin(bank), b.Z * Cos(bank) - b.Y * Sin(bank));
                float flight = t - 29;
                b.X += flight * (5.8f + c.Y * .63f);
                b.Y += .61f * flight + .61f * Cos(o.Z + flight * .72f) + .061f * glide * Sin(phase);
                b.Z += 3.7f * Sin(flight * .53f + o.X * .07f);
                dst[k * src.Length + j] = new(o + b, Y, Vector4.One, v.UV);
            }
        }
        flock.MarkVerticesChanged();
    }

    // Smooth, tileable value noise in three channels: a CPU stand-in for the baked eddy volume.
    static float Hash(int x, int y, int z, int c)
    {
        uint h = unchecked((uint)(x * 19349663 ^ y * 73856093 ^ z * 83492791 ^ c * 39916801));
        h = (h ^ (h >> 16)) * 0x7feb352du; h = (h ^ (h >> 15)) * 0x846ca68bu; h ^= h >> 16;
        return h * 2.3283064e-10f;
    }
    // All three channels at once: they share the lattice cell and the fade.
    static Vector3 Value3(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z);
        var f = p - V(x, y, z); f = f * f * (V(3, 3, 3) - 2 * f);
        Vector3 Corner(int i, int j, int k) => V(Hash(x + i, y + j, z + k, 0), Hash(x + i, y + j, z + k, 1), Hash(x + i, y + j, z + k, 2));
        var a = Vector3.Lerp(Corner(0, 0, 0), Corner(1, 0, 0), f.X);
        var b = Vector3.Lerp(Corner(0, 1, 0), Corner(1, 1, 0), f.X);
        var c = Vector3.Lerp(Corner(0, 0, 1), Corner(1, 0, 1), f.X);
        var d = Vector3.Lerp(Corner(0, 1, 1), Corner(1, 1, 1), f.X);
        return Vector3.Lerp(Vector3.Lerp(a, b, f.Y), Vector3.Lerp(c, d, f.Y), f.Z);
    }
    static Vector3 Eddy(Vector3 p)
    {
        p *= 8;
        var sum = .51f * Value3(p) + .278f * Value3(p * 2) + .142f * Value3(p * 4);
        return (sum / .93f - V(.5f, .5f, .5f)) * 1.47f;
    }

    // Ballistic water parcels: the same launch, deflection and pulse model as Water.cs baked,
    // evaluated at the current water clock and drawn as soft discs facing the camera.
    void Spray(float clock, Vector3 eyePosition, Vector3 forward)
    {
        float t = clock * .435f;
        // From afar every other parcel, drawn more opaque, carries the same sheet.
        int step = Vector3.Distance(eyePosition, Falls) > FarFalls ? 2 : 1;
        var target = step == 1 ? spray! : sprayFar!;
        if (eddyBirth == null)
        {
            eddyBirth = new float[parcels.Length]; Array.Fill(eddyBirth, float.NaN);
            eddySurge = new Vector3[parcels.Length]; eddyCurl = new Vector3[parcels.Length];
        }
        // Parcels are independent, so evaluate them on every core and hand the results over in order.
        Parallel.For(0, parcels.Length / step, k =>
        {
            int j = k * step;
            var s = parcels[j].Model;
            var inlet = parcels[j].Color;
            float life = Max(.01f, s.M14);
            float a = Frac(t / life + s.M24), age = a * life, birth = t - age;
            var start = V(s.M11, s.M12, s.M13);
            var v = V(s.M21, s.M22, s.M23);
            float size = s.M31, mode = s.M33;
            var field = V(.042f * inlet.X, .156f * (birth - inlet.W), .039f * inlet.Z);
            // The eddies depend only on where and when the parcel set out, so each one is
            // evaluated once per flight rather than every frame.
            if (!(Abs(birth - eddyBirth[j]) < 1e-3f))
            {
                eddySurge![j] = Eddy(field);
                eddyCurl![j] = Eddy(field * 3.67f + .074f * eddySurge[j]);
                eddyBirth[j] = birth;
            }
            var surge = eddySurge![j];
            var curl = eddyCurl![j];
            float inletWave = Sin(3.36f * (birth - inlet.W) - .43f * inlet.X);
            float pulse = S(-.32f, .35f, surge.Z + .46f * curl.X + .145f * inletWave);
            var impulse = (2.69f * surge + 1.05f * curl) * V(.91f, .55f, 1.19f);
            float gain = mode == 0 ? 1 : .64f;
            float deflect = age * (1 - a * a) * gain;
            if (mode == 3) { v.X *= .68f + .52f * pulse; v.Z *= .68f + .52f * pulse; }
            var p = start + v * age + impulse * deflect;
            p.Y -= 4.905f * age * age;
            v += impulse * (1 - 3 * a * a) * gain;
            v.Y -= 9.81f * age;
            float aeration = mode > 0 ? .99f : S(.06f, 1.33f, age + .42f * surge.X + .19f * curl.X);
            float radius = size * (.72f + .32f * aeration + .17f * pulse);
            if (mode == 3) radius *= .83f + .25f * pulse - .33f * a;
            float charge = s.M32 * (.33f + .46f * pulse + .11f * curl.X);
            if (mode == 1) charge *= .71f - .17f * a;
            if (mode == 2) charge *= .27f;
            if (mode == 3) charge *= (.095f + 1.65f * pulse * pulse) * (1 - S(.53f, .99f, a) * .76f);
            charge *= float.Lerp(.61f, 1.03f, s.M42) * S(0, .072f, life - age);
            float glow = .56f + .38f * s.M43 + .63f * surge.Y + .35f * curl.Y;
            // Stretch along the motion seen from the camera, as the projected parcel did.
            var across = v - Vector3.Dot(v, forward) * forward;
            float speed = across.Length();
            var major = speed > .0001f ? across / speed : Y;
            var minor = Vector3.Cross(forward, major);
            float stretch = mode >= 2 ? .009f : float.Lerp(.014f, .026f, s.M41);
            // Narrow streaks along the fall read as a sheet of water rather than a pile of discs.
            float r = radius * 1.25f, length = r + Min(r * 5, speed * stretch * 9);
            var model = new Matrix4x4(
                minor.X * 2 * r, minor.Y * 2 * r, minor.Z * 2 * r, 0,
                major.X * 2 * length, major.Y * 2 * length, major.Z * 2 * length, 0,
                forward.X, forward.Y, forward.Z, 0, p.X, p.Y, p.Z, 1);
            sprayed[k] = new(model, new(Max(0, charge) * .62f * step, aeration, Max(0, glow) * .5f, 0));
        });
        for (int k = 0; k < target.Count; k++) target[k] = sprayed[k];
        sprayNow = target;
    }
    static readonly Vector3 Falls = V(4, -20, -36);
    const float FarFalls = 34;
    DynamicInstances? sprayFar, sprayNow;
    float[]? eddyBirth;
    Vector3[]? eddySurge, eddyCurl;
}
