using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A line on the ground plan: the place at height zero and the way out of the wall, for metres along it.</summary>
internal delegate (Vector3 At, Vector3 Out) Course(float along);

/// <summary>Parts that castles are made of, laid with <see cref="Masonry"/>: rows, corners, battlements, slits, slates and floors.</summary>
internal static class Kit
{
    public static Course Line(Vector2 a, Vector2 b)
    {
        var d = Vector2.Normalize(b - a); var n = new Vector3(-d.Y, 0, d.X); return u => (new(a.X + d.X * u, 0, a.Y + d.Y * u), n);
    }
    public static Course Circle(Vector3 centre, float r, float from = 0) => u => { float a = from + u / r; return (new(centre.X + Sin(a) * r, 0, centre.Z + Cos(a) * r), new(Sin(a), 0, Cos(a))); };

    /// <summary>
    /// A row of hewn blocks along a wall. They reach from <paramref name="inside"/> metres behind its face to <paramref name="outside"/> before it, and
    /// bend with it. <paramref name="cut"/> may carve them: it gets a point with X along the block, Y up and Z out, and the block's size.
    /// </summary>
    public static void Row(Masonry st, Course path, float from, float to, float low, float tall, float inside, float outside, float length, uint seed, ShaderMaterial? look = null, float sky = 1, float bevel = .022f, float rough = .008f, float chips = .3f, Func<Vector3, Vector3, Vector3>? cut = null, Func<Vector3, bool>? gone = null, float cell = .18f, float gap = 0)
    {
        var dice = new Dice((int)seed, 33); int count = Math.Max(1, (int)Round((to - from) / length)); float u = from; var cuts = new float[count + 1]; for (int k = 0; k <= count; k++) cuts[k] = from + (to - from) * (k + (k == 0 || k == count ? 0 : dice.Swing(gap > 0 ? .03f : .22f))) / count;
        for (int k = 0; k < count; k++)
        {
            float a = cuts[k] + gap / 2, b = cuts[k + 1] - gap / 2, m = (a + b) / 2, proud = dice.Swing(.006f), tone = dice.Next(); var (at, o) = path(m); at.Y = low + tall / 2; uint s = seed * 977 + (uint)k; if (gone != null && gone(at)) continue;
            var size = new Vector3(b - a - .012f, tall - .010f, inside + outside); float mid = (outside - inside) / 2;
            Vector3 Place(Vector3 p) { if (cut != null) p = cut(p, size); var (q, n) = path(m + p.X); return new Vector3(q.X, at.Y + p.Y, q.Z) + n * (mid + p.Z + proud); }
            st.Work(at + o * mid, (shape, level) => shape.Hew(size, Place, new(1, .5f, tone, sky), s, level, bevel, rough, chips, cell), look);
        }
    }

    /// <summary>A course that stands out of the wall and sheds the rain, with a slope on top and a throat below.</summary>
    public static void String(Masonry st, Course path, float from, float to, float y, uint seed, float outside = .16f, float tall = .26f, ShaderMaterial? look = null, float sky = 1) =>
        Row(st, path, from, to, y, tall, .10f, outside, .95f, seed, look, sky, .02f, .006f, .35f, (p, size) => { float t = Relief.Smooth(-.05f, .5f, p.Z / size.Z + .1f); if (p.Y > 0) p.Y -= tall * .42f * t; else p.Z -= .35f * outside * Max(0, -p.Y / size.Y - .1f) * (p.Z > 0 ? 1 : 0); return p; });

    /// <summary>The corner of a building: long and short blocks in the courses of its walls. The two signs say on which sides of the corner the building lies.</summary>
    public static void Corner(Masonry st, float x, float z, int insideX, int insideZ, float bottom, float top, uint seed, ShaderMaterial? look = null, float sky = 1, Func<Vector3, bool>? gone = null)
    {
        for (int k = Masonry.CourseAt(bottom + .001f); Masonry.Joint(k) < top - .001f; k++)
        {
            float low = Max(bottom, Masonry.Joint(k)), high = Min(top, Masonry.Joint(k + 1)); if (high - low < .07f) continue; var dice = new Dice((int)seed, k, 3); bool even = (k & 1) == 0;
            float a = even ? dice.Range(.58f, .74f) : dice.Range(.30f, .38f), b = even ? dice.Range(.30f, .38f) : dice.Range(.58f, .74f); const float proud = .012f; var at = new Vector3(x + insideX * (a / 2 - proud), (low + high) / 2, z + insideZ * (b / 2 - proud)); if (gone != null && gone(at)) continue;
            st.Block(at, new Vector3(a, high - low - .012f, b), Quaternion.Identity, seed * 71 + (uint)(k + 500), .024f, .010f, .4f, sky, look);
        }
    }

    /// <summary>Corbels, a parapet and merlons along a wall. The walkway behind them lies at <paramref name="floor"/>.</summary>
    /// <param name="over">How far the parapet stands out before the wall. Zero leaves the corbels away.</param>
    /// <param name="loss">Share of merlons that are broken.</param>
    public static void Battlement(Masonry st, Course path, float from, float to, float floor, uint seed, float over = .42f, float parapet = 1.05f, float merlon = .95f, float thick = .46f, float loss = .16f, float pitch = 1.95f, Func<Vector3, bool>? gone = null, float sky = 1)
    {
        float length = to - from;
        if (over > .05f)
        {
            Row(st, path, from, to, floor - 1.0f, .62f, .22f, over, .98f, seed + 1, null, sky, .03f, .01f, .3f, (p, size) => { float t = p.Y / size.Y + .5f; if (p.Z > -size.Z * .3f) p.Z = -size.Z * .3f + (p.Z + size.Z * .3f) * (.28f + .72f * Pow(Max(0, t), .55f)); return p; }, gone, .12f, .62f);
            Row(st, path, from, to, floor - .38f, .30f, .30f, over + .05f, .92f, seed + 2, null, sky, .022f, .008f, .35f, gone: gone);
        }
        float back = thick - over, half = parapet / 2;
        Row(st, path, from, to, floor - .08f, half + .08f, back, over, .78f, seed + 3, null, sky, gone: gone); Row(st, path, from, to, floor + half, half, back, over, .86f, seed + 4, null, sky, gone: p => gone != null && gone(p));
        int teeth = Math.Max(1, (int)Round(length / pitch)); var dice = new Dice((int)seed, 5);
        for (int k = 0; k < teeth; k++)
        {
            float a = from + length * (k + .20f) / teeth, b = from + length * (k + .80f) / teeth; int left = dice.Chance(loss) ? dice.Pick(2) : 3; var spot = path((a + b) / 2).At with { Y = floor + parapet }; if (gone != null && gone(spot)) continue; uint s = seed + 100 + (uint)k * 7;
            if (left > 0) Row(st, path, a, b, floor + parapet, merlon * .42f, back, over, .62f, s, null, sky, chips: .4f); if (left > 1) Row(st, path, a, b, floor + parapet + merlon * .42f, merlon * .40f, back, over, .75f, s + 1, null, sky, chips: .4f);
            if (left > 2) Row(st, path, a - .05f, b + .05f, floor + parapet + merlon * .82f, merlon * .26f, back + .06f, over + .06f, 1.4f, s + 2, null, sky, .03f, .01f, .5f, (p, size) => { if (p.Y > 0) p.Y *= 1 - .75f * Abs(p.Z) / (size.Z / 2); return p; });
        }
    }

    /// <summary>A slit for archers: a frame of four stones with a dark slot. Give the wall the gap that this returns, measured along the same track.</summary>
    public static Gap Slit(Masonry st, Course path, float u, float sill, uint seed, float tall = 1.5f, float sky = 1)
    {
        const float jamb = .30f, slot = .055f; uint s = seed * 13;
        foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 2; k++) Row(st, path, u + (e < 0 ? -slot - jamb : slot), u + (e < 0 ? -slot : slot + jamb), sill + k * tall / 2, tall / 2, .25f, .03f, jamb, s++, null, sky, .02f, .005f, .15f, (p, size) => { float into = e < 0 ? p.X / size.X + .5f : .5f - p.X / size.X; if (into > .6f) p.X += e * .10f * (into - .6f) / .4f * Relief.Smooth(-.1f, .5f, p.Z / size.Z) * (k == 1 ^ p.Y > 0 ? .5f : 1.2f); return p; });
        Row(st, path, u - slot - jamb - .05f, u + slot + jamb + .05f, sill - .26f, .26f, .25f, .07f, 1, s++, null, sky); Row(st, path, u - slot - jamb - .05f, u + slot + jamb + .05f, sill + tall, .30f, .25f, .07f, 1, s, null, sky);
        return new(u - slot - jamb, u + slot + jamb, sill - .24f, sill + tall + .28f);
    }

    /// <summary>A sheet of ground over a rectangle of the plan. The color carries what Art/outside/snow.glsl reads.</summary>
    public static void Floor(Shape shape, float west, float east, float north, float south, float step, Func<float, float, float> height, Func<float, float, Vector4> skin, Func<float, float, bool>? hole = null, bool trail = false)
    {
        int nx = Math.Max(1, (int)Round((east - west) / step)), nz = Math.Max(1, (int)Round((south - north) / step)), first = shape.Vertices.Count, firstIndex = shape.Indices.Count; var made = new Vertex[(nx + 1) * (nz + 1)];
        Parallel.For(0, nz + 1, j => { for (int i = 0; i <= nx; i++) { float x = west + (east - west) * i / nx, z = south + (north - south) * j / nz; made[j * (nx + 1) + i] = new(new(x, height(x, z), z), Vector3.UnitY, skin(x, z), trail ? Pass.Trail(x, z) : default); } });
        shape.Vertices.AddRange(made); for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { if (hole != null && hole(west + (east - west) * (i + .5f) / nx, south + (north - south) * (j + .5f) / nz)) continue; uint a = (uint)(first + j * (nx + 1) + i); shape.Quad(a, a + 1, a + 2 + (uint)nx, a + 1 + (uint)nx); }
        shape.Soften(first, firstIndex);
    }

    /// <summary>
    /// A round roof of slates over rafters. <paramref name="lost"/> says where the slates are gone, for an angle and a height from 0 to 1.
    /// </summary>
    public static void Cone(Masonry st, Vector3 centre, float r, float tall, uint seed, Func<float, float, bool>? lost = null, float lean = 0)
    {
        Vector3 On(float a, float h, float out_ = 0) { float q = h < .12f ? 1 - 1.55f * h : .814f * (1 - (h - .12f) / .88f); return centre + new Vector3(Sin(a) * (r * q + out_) + lean * h * h, h * tall, Cos(a) * (r * q + out_)); }
        st.Work(centre + new Vector3(0, tall * .4f, 0), (s, level) =>
        {
            int rows = level == 0 ? (int)(tall / .27f) : level == 1 ? (int)(tall / .5f) : 7;
            for (int k = 0; k < rows; k++)
            {
                float h0 = k / (float)rows, h1 = (k + 1.12f) / rows; int count = Math.Max(6, (int)(Tau * r * (1 - h0) / (level == 0 ? .30f : level == 1 ? .6f : 1.2f)));
                for (int j = 0; j < count; j++)
                {
                    float a = (j + (k & 1) * .5f) * Tau / count, w = Tau / count * .485f; var dice = new Dice((int)seed, level, k, j); if (lost != null && lost(a % Tau, h0) || dice.Chance(.025f)) continue; float lift = level == 0 ? dice.Range(.018f, .040f) : .03f, drop = level == 0 ? dice.Swing(.02f) : 0;
                    Vector3 p0 = On(a - w, h0, lift) - new Vector3(0, drop, 0), p1 = On(a + w, h0, lift + (level == 0 ? dice.Swing(.008f) : 0)) - new Vector3(0, drop, 0), p2 = On(a + w, Min(1, h1)), p3 = On(a - w, Min(1, h1)); var c = new Skin(1, .5f, dice.Next()).Color; var edge = new Skin(.5f, .8f, dice.Next()).Color; s.Face(p0, p1, p2, p3, c);
                    if (level == 0) { var down = On(a, h0, lift - .018f) - On(a, h0, lift) - new Vector3(0, .004f, 0); s.Face(p0 + down, p1 + down, p1, p0, edge); }
                }
            }
        }, StoneLook.Slate);
        st.Work(centre + new Vector3(0, tall * .4f, 0), (s, level) =>
        {
            int count = Math.Max(8, (int)(Tau * r / 1.1f)); var dice = new Dice((int)seed, 8); for (int k = 0; k < count; k++) { float a = k * Tau / count; bool cut = lost != null && lost(a, .35f) && dice.Chance(.6f); float end = cut ? dice.Range(.25f, .7f) : .97f; Timber.Beam(s, level, On(a, 0, -.12f), On(a, .12f, -.12f), .12f, .15f, seed + (uint)k); Timber.Beam(s, level, On(a, .115f, -.12f), On(a, end, -.10f), .12f, .15f, seed + (uint)k + 50, jagB: cut ? .25f : 0); }
            foreach (float h in (float[])[.12f, .38f, .62f]) { int n = Math.Max(6, (int)(count * (1 - h))); for (int k = 0; k < n; k++) { if (lost != null && lost((k + .5f) * Tau / n, h) && dice.Chance(.35f)) continue; Timber.Beam(s, level, On(k * Tau / n, h, -.24f), On((k + 1) * Tau / n, h, -.24f), .08f, .12f, seed + (uint)k + 90); } }
        }, StoneLook.Wood);
        // The finial: a knob and a bent spike.
        st.Work(centre + new Vector3(0, tall, 0), (s, level) => { var top = On(0, 1); Timber.Round(s, level, [top - new Vector3(0, .5f, 0), top + new Vector3(0, .5f, 0), top + new Vector3(.03f, 1.1f, 0), top + new Vector3(.12f, 1.8f, .04f)], .06f, .008f, seed, cell: .12f); Timber.Ring(s, level, top + new Vector3(0, .42f, 0), Vector3.UnitY, .07f, .10f, .10f, seed, round: 1); }, StoneLook.Iron);
    }

    /// <summary>
    /// One side of a steep roof: slates in rows from the eaves up to the ridge, on rafters. <paramref name="lost"/> says where they are gone, for a share of
    /// the length from <paramref name="a"/> to <paramref name="b"/> and of the height.
    /// </summary>
    public static void Pitch(Masonry st, Vector3 a, Vector3 b, Vector3 ridgeA, Vector3 ridgeB, uint seed, Func<float, float, bool> lost, float slate = .30f, float rafter = 1.15f)
    {
        float length = Vector3.Distance(a, b), high = Vector3.Distance(a, ridgeA); var n = Vector3.Normalize(Vector3.Cross(b - a, ridgeA - a)); int parts = Math.Max(1, (int)(length / 5)); Vector3 On(float u, float v, float lift) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(ridgeA, ridgeB, u), v) + n * lift;
        for (int part = 0; part < parts; part++)
        {
            float from = part / (float)parts, to = (part + 1f) / parts; int number = part; var at = On((from + to) / 2, .5f, 0);
            st.Work(at, (s, level) =>
            {
                float big = slate * (level == 0 ? 1 : level == 1 ? 2 : 5); int rows = Math.Max(2, (int)(high / big / .9f)), count = Math.Max(2, (int)((to - from) * length / big));
                for (int k = 0; k < rows; k++) for (int j = 0; j < count; j++)
                {
                    var dice = new Dice((int)seed, level, number, k, j); float v0 = k / (float)rows, v1 = Min(1, (k + 1.15f) / rows), w = (to - from) / count, u0 = from + (j + (k & 1) * .5f) * w; if (lost(u0 + w / 2, v0) || dice.Chance(.02f)) continue; float lift = level == 0 ? dice.Range(.022f, .045f) : .035f, slip = level == 0 && dice.Chance(.05f) ? dice.Range(.02f, .07f) : 0, g = w * .02f; v0 -= slip / high;
                    Vector3 p0 = On(u0 + g, v0, lift), p1 = On(u0 + w - g, v0, lift + (level == 0 ? dice.Swing(.008f) : 0)), p2 = On(u0 + w - g, v1, 0), p3 = On(u0 + g, v1, 0);
                    // Around a gap the slates are cracked and hang from one nail.
                    float m = u0 + w / 2, row = 1f / rows; if (level < 2 && (lost(m - w, v0) || lost(m + w, v0) || lost(m, v0 - row) || lost(m, v0 + row)))
                    {
                        if (dice.Chance(.2f)) continue; float hang = dice.Swing(.30f), wide = w * length * .48f, tall = (v1 - v0) * high; var (sin, cos) = SinCos(hang); Vector3 Turned(float x, float y, float up) => On(m + (x * cos - y * sin) / length, v1 + (x * sin + y * cos) / high, up);
                        (p0, p1, p2, p3) = (Turned(-wide * dice.Range(.35f, 1), -tall * dice.Range(.45f, 1.1f), lift + .015f), Turned(wide * dice.Range(.35f, 1), -tall * dice.Range(.45f, 1.1f), lift + .015f), Turned(wide, 0, .012f), Turned(-wide, 0, .012f));
                    }
                    var c = new Skin(1, .5f, dice.Next()).Color; s.Face(p0, p1, p2, p3, c); if (level == 0) s.Face(p0 - n * .02f, p1 - n * .02f, p1, p0, new Skin(.5f, .8f, .5f).Color);
                    if (level < 2) s.Face(p1 - n * .02f, p0 - n * .02f, p3 - n * .02f, p2 - n * .02f, new Skin(.15f, .5f, .5f, 0).Color);
                }
            }, StoneLook.Slate);
            st.Work(at, (s, level) =>
            {
                int count = Math.Max(1, (int)((to - from) * length / rafter)); for (int j = 0; j < count; j++)
                {
                    var dice = new Dice((int)seed, number, j, 5); float u = from + (to - from) * (j + .5f) / count; bool open = lost(u, .5f) || lost(u, .8f); if (open && dice.Chance(.18f)) continue; float end = open && dice.Chance(.45f) ? dice.Range(.35f, .85f) : .99f;
                    Timber.Beam(s, level, On(u, -.01f, -.14f), On(u + (open ? dice.Swing(.004f) : 0), end, -.14f), .13f, .18f, seed + (uint)(number * 20 + j), n, sag: open ? dice.Range(0, .12f) : 0, rough: .014f, jagB: end < .9f ? .3f : 0);
                }
                // The laths that carried the slates reach into the gaps and break off there.
                if (level < 2) for (int k = 1; k < (int)(high / slate / .9f); k++) for (int j = 0; j < count; j++)
                {
                    var dice = new Dice((int)seed, number, k, j, 7); float v = k / (high / slate / .9f), u0 = from + (to - from) * j / count, u1 = from + (to - from) * (j + 1) / count; bool one = lost(u0, v), two = lost(u1, v); if (one && two && dice.Chance(.62f)) continue;
                    if (one && !two) u0 = float.Lerp(u0, u1, dice.Range(-.3f, .8f)); else if (two && !one) u1 = float.Lerp(u1, u0, dice.Range(-.3f, .8f)); float sag = one || two ? dice.Swing(.05f) / high : 0; const float t = .022f; var c = new Skin(.6f, .5f, dice.Next()).Color;
                    Vector3 a0 = On(u0, v, -.006f), a1 = On(u1, v + sag, -.006f), b0 = On(u0, v + .045f / high, -.006f), b1 = On(u1, v + sag + .045f / high, -.006f); s.Face(b0 - n * t, b1 - n * t, a1 - n * t, a0 - n * t, c); s.Face(a0 - n * t, a1 - n * t, a1, a0, c); s.Face(b1 - n * t, b0 - n * t, b0, b1, c); if (one || two) s.Face(a0, a1, b1, b0, c);
                }
                foreach (float v in (float[])[.33f, .67f]) if (!lost((from + to) / 2, v) || new Dice((int)seed, number, 9).Chance(.4f)) Timber.Beam(s, level, On(from, v, -.30f), On(to, v, -.30f), .14f, .15f, seed + (uint)(number * 20 + 500), n);
            }, StoneLook.Charred);
        }
    }

    /// <summary>The gaps for a pointed opening with its frame, for <see cref="Masonry.Face"/>. Metres along the wall; the arch rises <paramref name="rise"/> above the jambs.</summary>
    public static void Opening(List<Gap> gaps, float middle, float sill, float half, float jamb, float rise, float frame = .27f)
    {
        float radius = (half * half + rise * rise) / (2 * half) + frame, wide = half + frame, top = sill + jamb; gaps.Add(new(middle - wide, middle + wide, sill, top)); gaps.Add(new(middle - wide, middle + wide, top, top + Sqrt(Max(0, radius * radius - (radius - wide) * (radius - wide))), top, true, radius));
    }

    /// <summary>A pointed opening's frame: wedge stones, jambs and a sill, <paramref name="deep"/> metres into the wall.</summary>
    public static void Pointed(Masonry st, Vector3 sill, Vector3 outward, float half, float jamb, float rise, uint seed, float deep = .55f, bool ledge = true, float proud = .05f, ShaderMaterial? look = null, float sky = 1)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); float radius = (half * half + rise * rise) / (2 * half); var turn = Quaternion.CreateFromRotationMatrix(new(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, outward.X, outward.Y, outward.Z, 0, 0, 0, 0, 1)); var middle = -outward * (deep / 2 - proud); int count = Math.Max(2, (int)(jamb / .42f));
        st.Arch(sill + new Vector3(0, jamb, 0) + middle, along, outward, half, .30f, deep, 1, seed, radius, Math.Clamp(radius * .16f, .3f, .5f), look: look, sky: sky);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < count; k++) { float h = jamb / count, w = (k & 1) == 0 ? .30f : .27f; st.Block(sill + along * s * (half + w / 2 - .005f) + new Vector3(0, (k + .5f) * h, 0) + middle, new(w, h - .01f, deep), turn, seed * 3 + (uint)(k + (s > 0 ? 40 : 0)), .022f, .008f, .3f, sky, look); }
        if (ledge) st.Block(sill - new Vector3(0, .13f, 0) - outward * (deep / 2 - proud - .08f), new(half * 2 + .9f, .26f, deep + .14f), turn, seed * 3 + 90, .026f, .01f, .4f, sky, look);
    }

    /// <summary>A pier against a wall that steps back twice.</summary>
    public static void Pier(Masonry st, Vector3 foot, Vector3 outward, float wide, float deep, float top, uint seed, float course = .52f)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); var turn = Quaternion.CreateFromRotationMatrix(new(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, outward.X, outward.Y, outward.Z, 0, 0, 0, 0, 1)); float tall = top - foot.Y; int rows = Math.Max(3, (int)(tall / course)); course = tall / rows;
        for (int k = 0; k < rows; k++)
        {
            float t = (k + .5f) / rows, d = deep * (t < .38f ? 1 : t < .74f ? .74f : .5f); bool step = k + 1 < rows && (t < .38f && t + 1f / rows >= .38f || t < .74f && t + 1f / rows >= .74f); var dice = new Dice((int)seed, k); float split = (k & 1) == 0 ? .5f : .36f + .28f * dice.Next();
            for (int half = 0; half < 2; half++) { float w = wide * (half == 0 ? split : 1 - split), x = half == 0 ? -wide / 2 + w / 2 : wide / 2 - w / 2; var at = foot + along * x + new Vector3(0, (k + .5f) * course, 0) + outward * (d / 2 - .1f); uint s = seed * 41 + (uint)(k * 2 + half); float tone = dice.Next(); var size = new Vector3(w - .012f, course - .012f, d + .2f); st.Work(at, (shape, level) => shape.Hew(size, p => { if (step && p.Y > 0 && p.Z > 0) p.Y -= course * .9f * p.Z / size.Z * 1.6f; return at + Vector3.Transform(p, turn); }, new(1, .5f, tone), s, level, .03f, .01f, .35f, .2f)); }
        }
    }

    /// <summary>
    /// Icicles in clusters under an edge. The path gives the edge, <paramref name="out_"/> metres before the wall, and they hang from <paramref name="low"/>.
    /// </summary>
    /// <param name="thick">Share of the edge that carries any.</param>
    public static void Icicles(Masonry st, Course path, float from, float to, Func<float, float> low, float out_, uint seed, float longest = .5f, float thick = .5f)
    {
        var dice = new Dice((int)seed, 51); for (float u = from + .05f; u < to; u += dice.Range(.05f, .13f))
        {
            float crowd = Relief.Noise(new(u * .55f, seed, 0), 52) * .5f + .5f; if (crowd > thick) { dice.Next(); dice.Next(); continue; }
            var (at, o) = path(u); float full = 1 - crowd / thick, tall = longest * (.18f + .82f * full) * Pow(dice.Next(), 1.6f) + .05f, wide = .010f + .030f * tall / Max(.3f, longest) * dice.Range(.7f, 1.2f) * Min(1, longest * 2), bend = dice.Swing(.02f), number = dice.Next(); at = at with { Y = low(u) + .01f } + o * (out_ - .02f + dice.Swing(.02f)); var side = Vector3.Cross(Vector3.UnitY, o); uint mine = seed * 57 + (uint)(u * 100);
            st.Work(at, (s, level) =>
            {
                if (level == 2 && tall < .16f) return; int sides = level == 0 ? 7 : level == 1 ? 5 : 3, rings = level == 0 ? 7 : level == 1 ? 3 : 1, first = s.Vertices.Count, start = s.Indices.Count; var own = new Dice(mine);
                for (int k = 0; k <= rings; k++) { float t = k / (float)rings, r = wide * Pow(1 - t, .72f) * (1 + (k == 0 ? .5f : own.Swing(.16f))) + .0012f; for (int j = 0; j < sides; j++) { float a = j * Tau / sides; s.Add(at + side * (Sin(a) * r + bend * t * t) + o * Cos(a) * r - new Vector3(0, tall * t, 0), Vector3.UnitY, new(1, .5f, number, t)); } }
                for (int k = 0; k < rings; k++) for (int j = 0; j < sides; j++) { uint a = (uint)(first + k * sides + j), b = (uint)(first + k * sides + (j + 1) % sides), c = b + (uint)sides, d = a + (uint)sides; s.Quad(a, d, c, b); } s.Soften(first, start);
            }, StoneLook.Ice);
        }
    }

    /// <summary>An iron basket on three legs with coals. Add its flame yourself, <see cref="BrazierFire"/> metres above the foot.</summary>
    public static void Brazier(Masonry st, Vector3 foot, uint seed, float sky = 1, Func<float, float, float>? ground = null)
    {
        st.Work(foot + new Vector3(0, .5f, 0), (s, level) =>
        {
            var skin = new Skin(1, .5f, 0, sky); for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + .4f; Vector3 P(float r, float y) => foot + new Vector3(Sin(a) * r, y, Cos(a) * r); Timber.Round(s, level, [P(.34f, 0), P(.27f, .06f), P(.15f, .42f), P(.24f, .74f), P(.33f, 1.02f)], .018f, .014f, seed + (uint)k, skin, .09f, .001f); }
        }, StoneLook.Kettle);
        st.Work(foot + new Vector3(0, .5f, 0), (s, level) =>
        {
            for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + .4f; Vector3 P(float r, float y) => foot + new Vector3(Sin(a) * r, y, Cos(a) * r); Timber.Round(s, 1, [P(.34f, 0), P(.27f, .06f), P(.15f, .42f)], .018f, .016f, seed); }
            Turned(s, foot, [new(0, .62f), new(.10f, .66f), new(.12f, .72f), new(0, .76f)], 26, default);
        }, StoneLook.Shade);
        st.Work(foot + new Vector3(0, .5f, 0), (s, level) =>
        {
            var skin = new Skin(1, .5f, 0, sky); Timber.Ring(s, level, foot + new Vector3(0, .40f, 0), Vector3.UnitY, .155f, .012f, .035f, seed, skin); foreach (var (y, r) in (ReadOnlySpan<(float, float)>)[(.66f, .20f), (.80f, .262f), (.95f, .315f)]) Timber.Ring(s, level, foot + new Vector3(0, y, 0), Vector3.UnitY, r, .010f, .032f, seed + 5, skin);
            for (int k = 0; k < 12; k++) { float a = k * Tau / 12; Vector3 P(float r, float y) => foot + new Vector3(Sin(a) * r, y, Cos(a) * r); Timber.Round(s, Math.Max(1, level), [P(.05f, .60f), P(.17f, .63f), P(.255f, .78f), P(.32f, .98f), P(.335f, 1.05f + (k % 3 == 0 ? .05f : 0))], .008f, .006f, seed + 20 + (uint)k, skin, .12f, 0); }
        }, StoneLook.Kettle);
        st.Work(foot + new Vector3(0, .5f, 0), (s, level) => { if (level == 2) return; var dice = new Dice((int)seed); for (int k = 0; k < 16; k++) { float a = dice.Range(0, Tau), r = .19f * Sqrt(dice.Next()); Crag.Boulder(s, foot + new Vector3(Sin(a) * r, .70f + .10f * dice.Next() + .04f * (1 - r * 5), Cos(a) * r), new(dice.Range(.08f, .13f), .07f, .09f), (int)seed + k, Math.Max(1, level)); } }, StoneLook.Coal);
        Gloom(st, foot, 1.35f, .78f, ground);
    }
    public const float BrazierFire = .86f;

    /// <summary>A great iron bowl with a crown of spikes on a foot of stone, tall as a man's chest. Add its flame yourself, <see cref="BowlFire"/> metres above the ground.</summary>
    public static void Bowl(Masonry st, Vector3 foot, uint seed, float sky = 1, Func<float, float, float>? ground = null)
    {
        // Three stones: a plinth, a waisted shaft and a cap, all with their corners cut to an octagon.
        foreach (var (low, tall, wide, waist, n) in (ReadOnlySpan<(float, float, float, float, uint)>)[(-.06f, .24f, 1.04f, 0, 0), (.17f, .56f, .66f, .12f, 1), (.72f, .15f, .90f, 0, 2)])
        {
            var at = foot + new Vector3(0, low + tall / 2, 0); float high = tall, half = wide / 2, thin = waist, tone = new Dice(seed + n).Next(); uint s0 = seed * 11 + n;
            st.Work(at, (s, level) => s.Hew(new(wide, high, wide), p => { float over = Abs(p.X) + Abs(p.Z) - half * 1.40f; if (over > 0) { p.X -= Sign(p.X) * over / 2; p.Z -= Sign(p.Z) * over / 2; } float t = p.Y / high, w = 1 - thin * (1 - 4 * t * t) * 1.6f; return at + new Vector3(p.X * w, p.Y, p.Z * w); }, new(1, .5f, tone, sky), s0, level, .022f, .007f, .45f, .09f));
        }
        st.Work(foot + new Vector3(0, 1.1f, 0), (s, level) =>
        {
            var skin = new Skin(1, .5f, .2f, sky);
            // The bowl itself, with an inside and an outside that meet at the rim.
            ReadOnlySpan<Vector2> line = [new(0, .885f), new(.15f, .888f), new(.27f, .92f), new(.40f, 1.0f), new(.50f, 1.12f), new(.545f, 1.25f), new(.58f, 1.265f), new(.58f, 1.295f), new(.53f, 1.30f), new(.51f, 1.27f), new(.45f, 1.13f), new(.35f, 1.05f), new(.20f, 1.0f), new(0, .985f)];
            Turned(s, foot, line, level == 0 ? 40 : level == 1 ? 20 : 10, skin); Timber.Ring(s, level, foot + new Vector3(0, .895f, 0), Vector3.UnitY, .17f, .03f, .05f, seed, skin); Timber.Ring(s, level, foot + new Vector3(0, 1.13f, 0), Vector3.UnitY, .512f, .016f, .036f, seed + 1, skin);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Tau / 12 + .2f, more = k % 2 == 0 ? 1 : .6f; Vector3 P(float r, float y) => foot + new Vector3(Sin(a) * r, y, Cos(a) * r); Timber.Round(s, level, [P(.555f, 1.27f), P(.60f, 1.36f), P(.62f, 1.36f + .12f * more), P(.585f, 1.36f + .25f * more)], .019f, .004f, seed + 3 + (uint)k, skin, .06f, 0);
                if (k % 3 == 0) Timber.Round(s, level, [P(.16f, .90f), P(.34f, .90f), P(.52f, 1.06f), P(.575f, 1.24f)], .022f, .016f, seed + 20 + (uint)k, skin, .07f, .001f);
            }
        }, StoneLook.Kettle);
        st.Work(foot + new Vector3(0, 1.1f, 0), (s, level) => { if (level == 2) return; var dice = new Dice((int)seed, 2); for (int k = 0; k < 30; k++) { float a = dice.Range(0, Tau), r = .42f * Sqrt(dice.Next()); Crag.Boulder(s, foot + new Vector3(Sin(a) * r, 1.10f + .12f * dice.Next() + .10f * (1 - r / .42f), Cos(a) * r), new(dice.Range(.10f, .17f), .09f, .12f), (int)seed + k, Math.Max(1, level)); } }, StoneLook.Coal);
        st.Work(foot + new Vector3(0, 1.1f, 0), (s, level) => { if (level == 2) return; for (int k = 0; k < 5; k++) { float a = k * Tau / 5 + .5f; var o = new Vector3(Sin(a), 0, Cos(a)); Timber.Round(s, level, [foot + o * .46f + new Vector3(0, 1.20f, 0), foot + o * .02f + new Vector3(o.Z * .1f, 1.56f + .05f * (k % 2), o.X * .1f)], .042f, .030f, seed + 40 + (uint)k, new Skin(.6f, .5f, .3f, 0), .12f, .008f, .05f); } }, StoneLook.Charred);
        Gloom(st, foot, 2.4f, .84f, ground);
    }
    public const float BowlFire = 1.28f;

    // The soft dark around the foot of a fire, laid on the ground like a cloth.
    private static void Gloom(Masonry st, Vector3 foot, float radius, float dark, Func<float, float, float>? ground) => st.Work(foot, (s, _) =>
    {
        const int sides = 28, rings = 7; int first = s.Vertices.Count;
        for (int j = 0; j <= rings; j++) for (int k = 0; k <= sides; k++) { float r = j / (float)rings, a = k * Tau / sides, x = foot.X + Sin(a) * r * radius, z = foot.Z + Cos(a) * r * radius; s.Vertices.Add(new(new(x, (ground?.Invoke(x, z) ?? foot.Y) + .03f, z), Vector3.UnitY, Vector4.One, new(r, dark))); }
        for (int j = 0; j < rings; j++) for (int k = 0; k < sides; k++) { uint a = (uint)(first + j * (sides + 1) + k), b = a + 1, d = a + sides + 1, c = d + 1; s.Quad(a, d, c, b); }
    }, StoneLook.Gloom);

    /// <summary>How tall a candle is that stands at a point, from its foot to the root of its flame.</summary>
    public static float Wick(Vector3 foot) => .055f + .085f * new Dice((int)(foot.X * 1000), (int)(foot.Z * 1000)).Next();
    /// <summary>The stump of a candle, slumped on the side that the wind keeps warm, on a pool of its own wax. Add its flame yourself, <see cref="Wick"/> metres above the foot.</summary>
    public static void Candle(Masonry st, Vector3 foot) => st.Work(foot, (s, level) =>
    {
        if (level == 2) return; float tall = Wick(foot), r = .017f + .10f * (.14f - tall) * .8f, turn = foot.X * 91; var skin = new Skin(1, .5f, .5f); int sides = level == 0 ? 18 : 9, first = s.Vertices.Count;
        Turned(s, foot, [new(0, 0), new(r * 2.5f, .001f), new(r * 2.1f, .007f), new(r * 1.25f, .013f), new(r, .030f), new(r * .97f, tall * .8f), new(r * 1.05f, tall - .001f), new(r * .86f, tall + .002f), new(r * .55f, tall - .007f), new(0, tall - .009f)], sides, skin);
        // Runs of wax make the outline uneven.
        for (int k = first; k < s.Vertices.Count; k++) { var v = s.Vertices[k]; var o = v.Position - foot; float a = Atan2(o.X, o.Z), run = 1 + .22f * Pow(Max(0, Sin(a * 3 + turn)), 3) * Relief.Smooth(tall, tall * .3f, o.Y) + .10f * Sin(a * 2 + turn * 1.7f); s.Vertices[k] = v with { Position = foot + new Vector3(o.X * run, o.Y, o.Z * run) }; }
    }, StoneLook.Wax);

    /// <summary>A body turned on a lathe around the vertical through <paramref name="foot"/>. The outline gives radius and height and has its outside on the right.</summary>
    public static void Turned(Shape s, Vector3 foot, ReadOnlySpan<Vector2> line, int sides, Skin skin)
    {
        int first = s.Vertices.Count, start = s.Indices.Count, w = sides + 1; float run = 0;
        for (int k = 0; k < line.Length; k++) { if (k > 0) run += Vector2.Distance(line[k], line[k - 1]); for (int j = 0; j <= sides; j++) { float a = j % sides * Tau / sides; s.Add(foot + new Vector3(Sin(a) * line[k].X, line[k].Y, Cos(a) * line[k].X), Vector3.UnitY, skin.Color, new(run, j * Tau / sides * .5f)); } }
        for (int k = 0; k + 1 < line.Length; k++) for (int j = 0; j < sides; j++) { uint a = (uint)(first + k * w + j), b = a + 1, d = a + (uint)w, c = d + 1; s.Quad(a, b, c, d); }
        s.Soften(first, start);
        // The seam and the two poles share their normals.
        for (int k = 0; k < line.Length; k++) { int a = first + k * w, b = a + sides; var m = s.Vertices[a].Normal + s.Vertices[b].Normal; if (line[k].X < .001f) { m = default; for (int j = 0; j <= sides; j++) m += s.Vertices[a + j].Normal; for (int j = 0; j <= sides; j++) s.Vertices[a + j] = s.Vertices[a + j] with { Normal = Vector3.Normalize(m + new Vector3(0, 1e-6f, 0)) }; continue; } m = Vector3.Normalize(m + new Vector3(0, 1e-6f, 0)); s.Vertices[a] = s.Vertices[a] with { Normal = m }; s.Vertices[b] = s.Vertices[b] with { Normal = m }; }
    }

    /// <summary>A pitch torch in an iron ring on a wall. Add its flame <see cref="TorchFire"/> from the same point.</summary>
    public static void Torch(Masonry st, Vector3 at, Vector3 outward, uint seed, float sky = 1)
    {
        var skin = new Skin(1, .5f, 0, sky); Vector3 P(float o, float y) => at + outward * o + new Vector3(0, y, 0);
        st.Work(at + outward * .2f, (s, level) => { Timber.Beam(s, level, P(.012f, -.22f), P(.012f, .12f), .09f, .014f, seed, outward, skin: skin); Timber.Round(s, level, [P(.01f, -.16f), P(.14f, -.20f), P(.22f, -.08f), P(.20f, -.02f)], .014f, .012f, seed + 1, skin, .07f, .001f); foreach (float y in (float[])[-.02f, .17f]) Timber.Ring(s, level, P(.195f + (y + .02f) * .3f, y), Vector3.Normalize(new Vector3(0, 1, 0) + outward * .3f), .062f, .01f, .03f, seed + 2, skin); Timber.Round(s, level, [P(.01f, .06f), P(.10f, .13f), P(.19f, .15f)], .010f, .010f, seed + 3, skin, .07f, .001f); }, StoneLook.Iron);
        st.Work(at + outward * .2f, (s, level) => { Timber.Round(s, level, [P(.12f, -.28f), P(.255f, .17f)], .024f, .034f, seed + 4, skin, .1f); Timber.Round(s, level, [P(.252f, .15f), P(.27f, .22f), P(.292f, .30f)], .05f, .036f, seed + 5, skin with { Open = .15f }, .05f, .008f); }, StoneLook.Rope);
    }
    public static Vector3 TorchFire(Vector3 outward) => outward * .29f + new Vector3(0, .30f, 0);
}
