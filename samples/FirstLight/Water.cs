partial class Film
{
    // One instance per parcel. Wind.cs moves each kept parcel along its arc
    // and draws it as a soft disc. No fall surface is drawn.
    readonly List<Instance> water = [];
    readonly Random sprayRandom = new(9593);
    readonly List<(Vector3 point, float power, float phase)> strikes = [];
    // Phase constants match the inlet oscillation in Wind.cs and water.glsl (radians).
    const float PulseFrequency = 3.36f, PhasePerMetre = .43f, WaveSpeed = 2.15f;
    readonly Random crownRandom = new(1927);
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
    // The instance colour carries the upstream origin and elapsed flight time.
    // A rebound inherits the same pulse that launched the descending water.
    void Parcel(Vector3 start, Vector3 speed, float duration, float radius, float density,
        int mode, Vector4 inlet, float? phase = null)
    {
        var random = mode == 3 ? crownRandom : sprayRandom;
        float F() => random.NextSingle();
        var state = new Matrix4x4(start.X, start.Y, start.Z, duration,
            speed.X, speed.Y, speed.Z, phase ?? F(), radius, density, mode, 0,
            F(), F(), F(), 1);
        water.Add(new(state, inlet));
    }
    void Discharge(float left, float right, float reach, float drift, float seed, int tier)
    {
        float level = tier == 1 ? -10.49f : -34f;
        float top = tier == 2 ? -10.47f : tier == 1 ? 1.56f : 1.16f;
        float transit = Sqrt((top - level) / 4.905f);
        int count = (int)((right - left) * 915 * transit);
        int interval = Math.Max(1, (int)(50 * transit));
        for (int i = 0; i < count; i++)
        {
            float u = J(), x = float.Lerp(left, right, u);
            float y = tier == 0 ? LipY(x) : top + .093f * Sin(x * 3.31f);
            float z = tier == 0 ? Lip(x) : tier == 1 ? -36.46f + .32f * Cos(x * 3.32f) : Shelf(x);
            float head = .96f + .17f * Grain(x * 1.17f, seed) + .11f * Grain(x * 4.26f, seed);
            float streak = Grain(x * 2.21f, seed + 3.2f);
            float width = right - left;
            float flux = .82f + .26f * Grain(x * 1.4f, seed + 4) + .17f * streak;
            bool spray = J() < .09f;
            float fan = spray ? J(.29f, .85f) : J(.022f, .165f);
            float vx = (drift + (.72f + .26f * width) * (u - .5f)) / transit + .36f * streak + .14f * Grain(x * 5.7f, seed) + fan * J(-1, 1);
            float vz = Max(.81f, reach / transit * head + J(-1, 1) * fan * 1.42f);
            var p = V(x, y + J(-.39f, .071f), z + J(-.061f, .131f));
            var v = V(vx, J(-.56f, spray ? .93f : .23f), vz);
            float dt = Contact(p, v, level, .31f, out bool rock);
            if (dt < .08f) continue;
            var hit = Arc(p, v, dt);
            var origin = new Vector4(p, 0);
            float size = spray ? J(.035f, .082f) : J(.172f, .276f);
            Parcel(p, v, dt, size, flux * J(.53f, 1.4f), 0, origin);
            origin.W = dt;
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
            if (sample) Impact(hit, incident, rock, origin);
            if (rock && hit.Y > level + .54f)
            {
                float dx = Bed(hit - X * .23f) - Bed(hit + X * .23f);
                float side = 1.58f * Tanh(dx * 1.8f);
                var outgoing = V(v.X * .43f + side + J(-1.36f, 1.36f), J(.21f, 1.85f) + J() * .137f * incident,
                    .64f * v.Z + J(.68f, 3.18f));
                var q = hit + Y * .09f;
                float t = Contact(q, outgoing, level, .22f, out bool second);
                if (t > .08f)
                {
                    Parcel(q, outgoing, t, J(.169f, .281f), J(.44f, 1.02f), 1, origin);
                    var lower = Arc(q, outgoing, t);
                    origin.W += t;
                    if (sample) Impact(lower, Max(2, t * 9.81f - outgoing.Y), second, origin);
                    if (second && lower.Y > level + .28f)
                    {
                        var spill = V(.58f * outgoing.X + J(-1.2f, 1.2f), J(.05f, 1.61f), J(1.36f, 4.51f));
                        float end = (spill.Y + Sqrt(spill.Y * spill.Y + 19.62f * (lower.Y - level))) / 9.81f;
                        Parcel(lower, spill, end, J(.165f, .267f), J(.29f, .83f), 1, origin);
                        if (sample)
                        {
                            origin.W += end;
                            Impact(Arc(lower, spill, end), end * 9.81f - spill.Y, false, origin);
                        }
                    }
                }
            }
            origin.W = dt;
            if (J() < (rock ? .54f : .33f))
            {
                float angle = J(0, Tau);
                float kick = Min(10.6f, incident * J(.12f, .47f));
                var splash = radial(angle) * J(1.1f, 6.2f) + Y * kick + Z * .46f * v.Z;
                Parcel(hit, splash, 2 * kick / 9.81f, J(.021f, .096f), J(.16f, .43f), 2, origin);
            }
        }
    }
    void Impact(Vector3 p, float velocity, bool rock, Vector4 origin)
    {
        float s = Math.Clamp(velocity * .051f, .21f, 1.19f);
        // A plunging jet ejects a fan of foamy water. Each cluster shares
        // an axis, a launch speed and the pressure pulse of its source.
        // Stratify the age along each arc so it reads as a continuous surge.
        if (velocity > 6)
        {
            float R(float low, float high) => float.Lerp(low, high, crownRandom.NextSingle());
            float angle = R(-1.87f, 1.87f);
            float lift = Math.Clamp(velocity * R(.27f, .48f), 2.2f, 10.8f);
            float reach = s * R(2.25f, 5.7f);
            int n = (int)(32 + 61 * s);
            float offset = R(0, 1);
            for (int j = 0; j < n; j++)
            {
                var q = p + V(R(-.22f, .22f), .04f, R(-.18f, .18f));
                float up = lift * R(.79f, 1.08f);
                var v = radial(angle + R(-.27f, .27f)) * reach * R(.79f, 1.19f) + Y * up;
                float radius = R(.12f, .31f) * s;
                float phase = (j + offset) / n;
                Parcel(q, v, 2 * up / 9.81f, radius, R(.27f, .64f), 3, origin, phase);
            }
            var crest = p + radial(angle) * (reach * lift / 9.81f) + Y * (lift * lift / 19.62f);
            Cloud(crest, V(1.83f, 2.21f, 1.87f) * s, 1, .29f);
        }
        Cloud(p + Y * .98f * s, V(2.35f, 3.42f, 2.41f) * s, 1, .93f);
        Cloud(p + V(-.36f, 2.57f, 1.19f) * s, V(3.13f, 4.85f, 3.37f) * s, 1, .36f);
        Cloud(p + V(-1.72f, 4.16f, 2.45f) * s, V(5.16f, 7.76f, 5.76f) * s, 2, .068f);
        if (!rock && p.Y < -33.8f) strikes.Add((p, s * s, PhasePerMetre * origin.X + PulseFrequency * origin.W));
    }
    static float Shelf(float x) => -29.73f + .62f * Sin(x * 2.28f) + .38f * Grain(x * 3, 12);
    public void CheckWater()
    {
        int[] groups = new int[4];
        foreach (var parcel in water)
        {
            var q = parcel.Model;
            if (!float.IsFinite(q.M11 + q.M12 + q.M13 + q.M14 + q.M21 + q.M22 + q.M23 + q.M24 + q.M31 + q.M32)
                || q.M14 <= 0 || q.M31 <= 0 || q.M32 <= 0) throw new Exception("Invalid parcel");
            groups[(int)q.M33]++;
            if (!float.IsFinite(parcel.Color.LengthSquared()) || parcel.Color.W < 0 || (q.M33 == 0) != (parcel.Color.W == 0))
                throw new Exception("Invalid upstream flight time");
            if (q.M33 >= 2 && Abs(q.M22 * q.M14 - 4.905f * q.M14 * q.M14) > .001f)
                throw new Exception("Spray fell short of its impact surface");
        }
        var pool = place.Single(b => kinds[b.Mesh] == 6).Mesh.Vertices;
        if (pool.Any(v => !float.IsFinite(v.UV.LengthSquared()) || v.UV.LengthSquared() > 1.001f) ||
            !pool.Any(v => v.Color.Z > .5f && v.UV.LengthSquared() > .1f))
            throw new Exception("Invalid impact wave field");
        if (groups.Min() < 1000 || strikes.Count < 40 || strikes.Any(p => Abs(p.point.Y + 34) > .002f || !float.IsFinite(p.power + p.phase) || p.power <= 0))
            throw new Exception("Missing impacts");
        Console.WriteLine($"Water: {groups[0]} falling, {groups[1]} deflected, {groups[2]} spray, {groups[3]} crown, {strikes.Count} pool wave sources");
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
        const int Row = 343;
        var hits = strikes.ToArray();
        Parallel.For(0, mesh.Vertices.Length / Row, row =>
        {
            for (int i = row * Row; i < (row + 1) * Row; i++) Ripple(i);
        });
        Add(mesh, 6, [one]);

        void Ripple(int i)
        {
            var v = mesh.Vertices[i]; var q = v.Position;
            float sum = 0, d = 0; Vector3 velocity = Vector3.Zero;
            Vector2 harmonic = Vector2.Zero;
            if (q.Z < -4 && q.Z > -60 && Abs(q.X - 6) < 42) foreach (ref readonly var strike in hits.AsSpan())
            {
                var diff = q - strike.point;
                float dd = diff.LengthSquared();
                if (dd > 484) continue;
                float len = Sqrt(.012f + dd);
                float w = strike.power / (1 + .095f * dd * dd) * S(22, 13, len);
                // Superpose time-delayed waves. Store the sine/cosine pair
                // so interference from hundreds of impacts costs one dot
                // product per vertex at runtime, with no angle wrapping.
                float lag = strike.phase + PulseFrequency * len / WaveSpeed;
                var (sine, cosine) = SinCos(lag);
                harmonic += w * new Vector2(cosine, sine);
                velocity += diff * (w / len);
                sum += w; d += len * w;
            }
            float radius = d / (sum + .000001f);
            var dir = velocity / (sum + .000001f);
            mesh.Vertices[i] = new(q, Y, new(dir.X, dir.Z, Min(1, sum * .121f), radius), harmonic / (sum + .000001f));
        }
    }
}
