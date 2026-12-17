sealed partial class Film
{
    // One instance per parcel. The Metal pass integrates projected thickness
    // after depth testing against the opaque gorge. No fall surface is drawn.
    readonly List<Instance> water = [];
    readonly Random sprayRandom = new(9593);
    readonly List<Vector3> strikes = [];
    float[] bed = [];
    float Bed(Vector3 p)
    {
        int x = (int)((p.X + 26) * 8), z = (int)((p.Z + 56) * 8);
        return (uint)x < MapWidth && (uint)z < MapWidth ? bed[x + MapWidth * z] : -44;
    }
    static Vector3 Arc(Vector3 start, Vector3 speed, float t) => start + t * (speed - Y * (4.905f * t));
    // Intersect a ballistic arc with the actual top-down rock raster. Ignore
    // the face behind the nozzle until the jet has cleared its own shelf.
    float Contact(Vector3 p, Vector3 v, float level, float grace, out bool rock)
    {
        float last = (v.Y + Sqrt(v.Y * v.Y + 19.62f * Max(0, p.Y - level))) / 9.81f;
        float step = Min(.042f, .109f / Sqrt(.1f + v.X * v.X + v.Z * v.Z));
        rock = false;
        for (float t = grace; t < last; t += step)
        {
            var q = Arc(p, v, t);
            float h = Bed(q);
            if (h <= level + .06f || h > p.Y + .29f || q.Y > h + .04f) continue;
            if (h - q.Y > 1.2f) continue;
            float a = t - step, b = t;
            for (int i = 0; i < 4; i++)
            {
                float m = (a + b) * .5f;
                var s = Arc(p, v, m);
                if (s.Y > Bed(s) + .04f) a = m; else b = m;
            }
            rock = true; return Max(.02f, b);
        }
        return last;
    }
    float J(float lo = 0, float hi = 1) => float.Lerp(lo, hi, sprayRandom.NextSingle());
    void Parcel(Vector3 start, Vector3 speed, float duration, float radius, float density, int mode, float key)
    {
        // Matrix rows hold launch, velocity, appearance and a random phase.
        var state = new Matrix4x4(start.X, start.Y, start.Z, duration,
            speed.X, speed.Y, speed.Z, J(), radius, density, mode, key,
            J(), J(), J(), 1);
        water.Add(new(state, Vector4.One));
    }
    void Discharge(float left, float right, float reach, float drift, float seed, int tier)
    {
        float level = tier == 1 ? -10.49f : -34f;
        float top = tier == 2 ? -10.47f : tier == 1 ? 1.56f : 1.16f;
        float transit = Sqrt((top - level) / 4.905f);
        int count = (int)((right - left) * 1980 * transit);
        int interval = Math.Max(1, (int)(99 * transit));
        for (int i = 0; i < count; i++)
        {
            float u = J(), x = float.Lerp(left, right, u);
            float y = tier == 0 ? LipY(x) : top + .093f * Sin(x * 3.31f);
            float z = tier == 0 ? Lip(x) : tier == 1 ? -36.46f + .32f * Cos(x * 3.32f) : Shelf(x);
            float head = .96f + .17f * Grain(x * 1.17f, seed) + .11f * Grain(x * 4.26f, seed);
            float streak = Grain(x * 2.21f, seed + 3.2f);
            float width = right - left;
            float flux = .76f + .26f * Grain(x * 1.4f, seed + 4) + .17f * streak;
            bool spray = J() < .166f;
            float fan = spray ? J(.33f, 1.05f) : J(.05f, .26f);
            float vx = (drift + (.72f + .26f * width) * (u - .5f)) / transit + .53f * streak + .23f * Grain(x * 5.7f, seed) + fan * J(-1, 1);
            float vz = Max(.81f, reach / transit * head + J(-1, 1) * fan * 1.42f);
            var p = V(x, y + J(-.23f, .049f), z + J(-.061f, .131f));
            var v = V(vx, J(-.56f, spray ? .93f : .23f), vz);
            float dt = Contact(p, v, level, .31f, out bool rock);
            if (dt < .08f) continue;
            var hit = Arc(p, v, dt);
            float size = spray ? J(.012f, .050f) : J(.045f, .127f);
            Parcel(p, v, dt, size, flux * J(.53f, 1.4f), 0, x);
            bool sample = i % interval == 0;
            if (sample)
            {
                int n = (int)((p.Y - hit.Y) / 1.64f) + 2;
                for (int j = 0; j < n; j++)
                {
                    float a = Sqrt((j + .41f) / n);
                    float r = .35f + 1.49f * a * a;
                    Cloud(Arc(p, v, dt * a), V(r, 2.59f, r * 1.24f), 0, .46f / (1 + r * .55f));
                }
            }
            // Split the flow at a strike. Carry some horizontal momentum
            // down the shelf and kick finer aerated water back into the air.
            float incident = Max(1, 9.81f * dt - v.Y);
            if (sample) Impact(hit, incident, rock);
            if (rock && hit.Y > level + .54f)
            {
                float dx = Bed(hit - X * .23f) - Bed(hit + X * .23f);
                float side = 1.58f * Tanh(dx * 1.8f);
                var outgoing = V(v.X * .43f + side + J(-2.06f, 2.06f), J(.21f, 1.85f) + J() * .137f * incident,
                    .64f * v.Z + J(.51f, 3.54f));
                var q = hit + Y * .09f;
                float t = Contact(q, outgoing, level, .22f, out bool second);
                if (t > .08f)
                {
                    Parcel(q, outgoing, t, J(.041f, .133f), J(.44f, 1.02f), 1, hit.X);
                    var lower = Arc(q, outgoing, t);
                    if (sample) Impact(lower, Max(2, t * 9.81f), second);
                    if (second && lower.Y > level + .28f)
                    {
                        var spill = V(.58f * outgoing.X + J(-1.2f, 1.2f), J(.05f, 1.61f), J(1.36f, 4.51f));
                        float end = (spill.Y + Sqrt(spill.Y * spill.Y + 19.62f * (lower.Y - level))) / 9.81f;
                        Parcel(lower, spill, end, J(.041f, .136f), J(.29f, .83f), 1, lower.X);
                        if (sample) Impact(Arc(lower, spill, end), end * 9.81f, false);
                    }
                }
            }
            if (J() < (rock ? .78f : .49f))
            {
                float angle = J(0, Tau);
                float kick = Min(10.6f, incident * J(.12f, .47f));
                var splash = radial(angle) * J(1.1f, 6.2f) + Y * kick + Z * .46f * v.Z;
                Parcel(hit, splash, 2 * kick / 9.81f, J(.011f, .073f), J(.21f, .94f), 2, hit.X);
            }
        }
    }
    void Impact(Vector3 p, float velocity, bool rock)
    {
        float s = Math.Clamp(velocity * .042f, .19f, .91f);
        Cloud(p + Y * .98f * s, V(1.72f, 2.73f, 1.87f) * s, 1, .84f);
        Cloud(p + V(-.36f, 2.57f, 1.19f) * s, V(2.69f, 4.21f, 2.93f) * s, 1, .32f);
        Cloud(p + V(-1.72f, 4.16f, 2.45f) * s, V(5.16f, 7.76f, 5.76f) * s, 2, .118f);
        if (!rock && p.Y < -33.8f) strikes.Add(p);
    }
    static float Shelf(float x) => -29.73f + .62f * Sin(x * 2.28f) + .38f * Grain(x * 3, 12);
    public void CheckWater()
    {
        int[] groups = new int[3];
        foreach (var parcel in water)
        {
            var q = parcel.Model;
            if (!float.IsFinite(q.M11 + q.M12 + q.M13 + q.M14 + q.M21 + q.M22 + q.M23 + q.M24 + q.M31 + q.M32)
                || q.M14 <= 0 || q.M31 <= 0 || q.M32 <= 0) throw new Exception("Invalid parcel");
            groups[(int)q.M33]++;
            if (q.M33 == 2 && Abs(q.M22 * q.M14 - 4.905f * q.M14 * q.M14) > .001f)
                throw new Exception("Spray fell short of its impact surface");
        }
        if (groups.Min() < 1000 || strikes.Count < 40 || strikes.Any(p => Abs(p.Y + 34) > .002f))
            throw new Exception("Missing impacts");
        Console.WriteLine($"Water: {groups[0]} falling, {groups[1]} deflected, {groups[2]} splash, {strikes.Count} pool wave sources");
    }
    void PlungePool()
    {
        // Concentrate vertices around the impact zone. Project momentum into
        // the water plane so waves and foam expand from the same strikes.
        var mesh = Grid(342, 255, (u, v) =>
        {
            float a = 2 * u - 1, b = 1 - 2 * v;
            return V(5 + 24 * a + 43 * a * a * a, -34, -32 + 16 * b + 47 * b * b * b);
        });
        Parallel.For(0, mesh.Vertices.Length, i =>
        {
            var v = mesh.Vertices[i]; var q = v.Position;
            float sum = 0, d = 0; Vector3 velocity = Vector3.Zero;
            if (q.Z < -4 && q.Z > -60 && Abs(q.X - 6) < 42) foreach (var hit in strikes)
            {
                var diff = q - hit;
                float dd = diff.LengthSquared();
                if (dd > 484) continue;
                float len = Sqrt(.012f + dd);
                float w = 1 / (1 + .33f * dd * dd) * S(22, 13, len);
                velocity += diff * (w / len);
                sum += w; d += len * w;
            }
            float radius = d / (sum + .000001f);
            var dir = velocity / (sum + .000001f);
            mesh.Vertices[i] = new(q, Y, new(dir.X, dir.Z, Min(1, sum * .17f), radius), v.UV);
        });
        Add(mesh, 6, [one]);
    }
}
