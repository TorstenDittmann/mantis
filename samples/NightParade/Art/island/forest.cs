using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>The skin of the island: bark, what lies on the ground, moss and river stone.</summary>
static class ForestWorks
{
    public static readonly Recipe[] All = [new("cedarbark", "forest.cs", .9f, 1.8f, 2048, Bark), new("litter", "forest.cs", 1.6f, 1.6f, 2048, Litter), new("moss", "forest.cs", .8f, .8f, 2048, Moss), new("shingle", "forest.cs", 1.8f, 1.8f, 2048, Shingle), new("riverstone", "forest.cs", 1.5f, 1.5f, 2048, Stone)];

    /// <summary>
    /// Bark of an old cedar. It grows in long fibres that tear into strips. Each strip hangs on one side and has come loose on the other, so it lies like a shingle on its neighbor. The trunk runs along V.
    /// </summary>
    private static void Bark(Matter m)
    {
        // Strips in three sizes. Each is a cell drawn out along the trunk, bent by the same slow waves as the fibres.
        static float Bend(float u, float v) => u + .020f * Wave(u, v, 2, 2, 1) + .009f * Wave(u, v, 6, 5, 2) + .0026f * Wave(u, v, 26, 14, 3);
        var plate = new Field(m.Size); var gap = new Field(m.Size); var tone = new Field(m.Size);
        m.Each((u, v, at) =>
        {
            float b = Bend(u, v), h = 0, open = 0, t = 0;
            for (int k = 0; k < 3; k++)
            {
                int nx = 13 << k, ny = 2 + 2 * k; var (_, _, border, id, to) = Cells(b, v, nx, ny, 11 + k * 9, .85f); float part = k == 0 ? 1 : k == 1 ? .55f : .28f, lean = Of(id, 1) < .5f ? -1 : 1;
                // The tilt lifts one long edge. The far end curls out.
                float across = to.X * lean, end = Abs(to.Y); h += part * (.42f * Of(id, 2) + .34f * across + .30f * Smooth(.30f, .55f, end) * Of(id, 3));
                open += part * (1 - Smooth(.02f, .16f, border)); t += part * (Of(id, 4) - .5f);
            }
            plate.V[at] = h; gap.V[at] = Math.Clamp(open, 0, 1.4f); tone.V[at] = t;
        });
        var fibre = m.Grow((u, v) => { float b = Bend(u, v); return .6f * Ridge(b, v, 90, 5, 3, 40, .6f) + .4f * Fbm(b, v, 300, 9, 2, 44, .6f); });
        var fine = m.Grow((u, v) => Fbm(u, v, 90, 60, 3, 50)); var broad = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 5, 4, 60));
        m.Each((u, v, at) => m.Height.V[at] = .0052f * plate.V[at] - .0075f * gap.V[at] + .0021f * fibre.V[at] + .0004f * fine.V[at]);
        var deep = m.Hollow(.016f); var crest = m.Crest(.010f); Vector3 red = Matter.Hex(0x7a4b33), brown = Matter.Hex(0x5d3f2e), grey = Matter.Hex(0x90827a), dark = Matter.Hex(0x20130d), fresh = Matter.Hex(0x9a5a39);
        m.Each((u, v, at) =>
        {
            float d = deep.V[at], c = crest.V[at], f = fibre.V[at]; var col = Vector3.Lerp(brown, red, Math.Clamp(.45f + tone.V[at] * .9f + .3f * f, 0, 1)); col = Vector3.Lerp(col, fresh, .55f * Smooth(.30f, .65f, tone.V[at]));
            col = Vector3.Lerp(col, grey, Math.Clamp(.10f + 1.5f * c + .55f * (broad.V[at] - .4f), 0, .78f)); col *= .80f + .45f * f + .12f * fine.V[at]; col = Vector3.Lerp(col, dark, Math.Clamp(1.5f * d + .55f * gap.V[at], 0, .93f));
            m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(.86f + .08f * d - .10f * c, .5f, 1);
        });
    }

    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    /// <summary>The forest floor below cedars: brown sprays that fell with all their needles, single needles, bits of bark, on dark earth.</summary>
    private static void Litter(Matter m)
    {
        float wide = m.Recipe.Wide; var sheet = new Sheet(m.Size, wide, true); var dice = new Random(5); float R() => dice.NextSingle();
        Vector3 old = Matter.Hex(0x4b382a), rust = Matter.Hex(0x755038), pale = Matter.Hex(0x9a8061), black = Matter.Hex(0x261c15), wood = Matter.Hex(0x4c3a2d), straw = Matter.Hex(0x7d6a4c);
        Vector3 Dead(float age) => age < .5f ? Vector3.Lerp(rust, old, age * 2) : Vector3.Lerp(old, black, age * 2 - 1);
        var ground = m.Grow((u, v) => .0060f * Fbm(u, v, 3, 5, 7) + .0014f * Fbm(u, v, 40, 3, 8));
        // Oldest first, so the rusty ones that fell last lie on top.
        for (int k = 0; k < 13000; k++)
        {
            float late = k / 13000f; Vector2 at = new(R() * wide, R() * wide); float turn = R() * Tau, z = .001f + .0085f * late + .003f * R(), age = Math.Clamp(1.1f - late * .95f + .35f * (R() - .5f), 0, 1);
            var tint = Vector3.Lerp(Dead(age), pale, R() < .10f ? .55f : 0) * (.8f + .45f * R()); int joints = 5 + dice.Next(12); float step = .0052f + .002f * R(), curl = (R() - .5f) * .16f; var way = Turned(new(1, 0), turn);
            for (int j = 0; j < joints; j++)
            {
                var next = at + way * step; float t = (float)j / joints; sheet.Add(new(new(at, z), new(next, z), .0010f, .0009f, tint * .8f, tint * .8f));
                // Awl-shaped needles stand around the twig, and point forward.
                for (int q = 0; q < 3; q++) { float s = q == 1 ? .1f : q - 1, l = (.0065f + .005f * R()) * (1 - .45f * t); var to = Turned(way, s * (.62f + .25f * R())); var bend = Turned(way, s * .30f); Vector2 mid = at + to * l * .6f, tip = mid + bend * l * .5f; float up = z + .0006f + (q == 1 ? .0014f : 0); sheet.Add(new(new(at, up), new(mid, up + .0008f), .00085f, .00072f, tint, tint * 1.08f) { Rough = .7f }); sheet.Add(new(new(mid, up + .0008f), new(tip, up + .0003f), .00072f, .0002f, tint * 1.08f, tint * 1.25f) { Rough = .7f }); }
                at = next; way = Turned(way, curl);
            }
        }
        for (int k = 0; k < 60000; k++) { Vector2 at = new(R() * wide, R() * wide), way = Turned(new(.006f + .008f * R(), 0), R() * Tau); float z = .0008f + .0095f * R() * R(); var c = Vector3.Lerp(Dead(R()), straw, R() * .4f) * (.7f + .5f * R()); sheet.Add(new(new(at, z), new(at + way, z + .001f * (R() - .5f)), .0007f, .0003f, c, c)); }
        // Twigs without needles, and strips of bark.
        for (int k = 0; k < 90; k++) { Vector2 at = new(R() * wide, R() * wide); float a = R() * Tau, z = .006f + .006f * R(), r = .0013f + .0022f * R() * R(); var c = Vector3.Lerp(wood, straw, R() * .5f) * (.7f + .5f * R()); for (int j = 0; j < 4 + dice.Next(6); j++) { var to = at + Turned(new(.018f, 0), a); sheet.Add(new(new(at, z), new(to, z), r, r * .94f, c, c) { Rough = .85f }); at = to; a += (R() - .5f) * .5f; r *= .94f; } }
        sheet.Draw(); var soil = m.Grow((u, v) => Fbm(u, v, 22, 5, 21, .6f));
        m.Each((u, v, at) =>
        {
            float g = ground.V[at], z = sheet.Z[at]; if (z > 0) { m.Height.V[at] = g + z; m.Color[at] = sheet.Color[at] * (.92f + .16f * soil.V[at]); m.Rough.V[at] = sheet.Rough[at] + .12f; }
            else { m.Height.V[at] = g + .0008f * soil.V[at]; m.Color[at] = Matter.Hex(0x1d140d) * (1 + .5f * soil.V[at]); m.Rough.V[at] = .95f; }
        });
        var deep = m.Hollow(.012f); m.Each((_, _, at) => m.Color[at] *= 1 - .72f * deep.V[at]);
    }

    /// <summary>Moss in cushions. Every cushion is hundreds of small shoots, and every shoot a star of leaves.</summary>
    private static void Moss(Matter m)
    {
        float wide = m.Recipe.Wide; var sheet = new Sheet(m.Size, wide, true); var dice = new Random(9); float R() => dice.NextSingle();
        var bed = m.Grow((u, v) => { var (near, _, border, id, _) = Cells(u + .012f * Wave(u, v, 7, 7, 1), v + .012f * Wave(u, v, 7, 7, 2), 7, 7, 3, .9f); var (_, _, border2, id2, _) = Cells(u + .02f * Wave(u, v, 5, 5, 6), v + .02f * Wave(u, v, 5, 5, 7), 13, 13, 8, 1f); return .008f * Sqrt(Smooth(0, .45f, border)) * (.3f + Of(id, 1)) + .006f * Sqrt(Smooth(0, .5f, border2)) * (.2f + 1.2f * Of(id2, 1)) + .010f * Fbm(u, v, 4, 4, 5); });
        Vector3 deep = Matter.Hex(0x1c2810), green = Matter.Hex(0x3b4a22), light = Matter.Hex(0x67703a), rust = Matter.Hex(0x7a5a24);
        for (int k = 0; k < 64000; k++)
        {
            Vector2 at = new(R() * wide, R() * wide); float h = bed.Sample(at.X / wide, at.Y / wide), z = h + .0022f * R(), size = .0026f + .0026f * R(), patch = .5f + .5f * Fbm(at.X / wide, at.Y / wide, 4, 3, 15); var tint = Vector3.Lerp(green, light, Math.Clamp(.65f * patch + .5f * (R() - .4f), 0, 1)); if (R() < .03f) tint = rust;
            int leaves = 6 + dice.Next(3); float turn = R() * Tau; for (int q = 0; q < leaves; q++) { var to = at + Turned(new(size, 0), turn + q * Tau / leaves + .3f * R()); sheet.Add(new(new(at, z + .0008f), new(to, z - .0002f), size * .22f, size * .05f, tint * 1.15f, tint * .75f) { Flat = .6f, Rough = .75f }); }
        }
        sheet.Draw(); m.Each((u, v, at) => { float z = sheet.Z[at], b = bed.V[at]; bool on = z > b - .001f; m.Height.V[at] = on ? z : b - .002f; m.Color[at] = on ? sheet.Color[at] : deep * .5f; m.Rough.V[at] = .9f; });
        var hollow = m.Hollow(.010f); var wider = m.Hollow(.05f); m.Each((_, _, at) => { var c = m.Color[at]; c = Vector3.Lerp(c, deep * .4f, Math.Clamp(.60f * hollow.V[at] + .30f * wider.V[at], 0, .8f)); m.Color[at] = c; });
    }

    /// <summary>The bed of a stream: stones that the water has rounded, from a fist to a grain, in sand.</summary>
    private static void Shingle(Matter m)
    {
        var sand = m.Grow((u, v) => .003f * Fbm(u, v, 6, 4, 2) + .0007f * Wave(u, v, 300, 300, 3)); var top = new Field(m.Size); var hue = new Field(m.Size); var kind = new Field(m.Size);
        m.Each((u, v, at) =>
        {
            float best = sand.V[at], tone = -1, which = 0; float wu = u + .004f * Wave(u, v, 11, 11, 30), wv = v + .004f * Wave(u, v, 11, 11, 31);
            foreach (var (n, chance, lift, seed) in ((int, float, float, int)[])[(96, .95f, .5f, 81), (58, .95f, .6f, 71), (34, .88f, .7f, 61), (19, .80f, .75f, 51), (10, .66f, .8f, 41)])
            {
                var (_, _, border, id, to) = Cells(wu, wv, n, n, seed, .35f); if (Of(id, 1) > chance) continue; float r = .5f * m.Recipe.Wide / n, turn = Of(id, 2) * Tau, stretch = 1.1f + .7f * Of(id, 3); var p = Turned(to, turn); p.X *= stretch; float d = p.Length() / (.40f + .10f * Of(id, 4));  if (d >= 1) continue;
                float h = sand.V[at] + r * lift * .9f * Pow(1 - Pow(d, 2.6f), .55f) - r * .12f + .0006f * Fbm(u, v, 40, 3, 8); if (h > best) { best = h; tone = Of(id, 5); which = Of(id, 6); }
            }
            top.V[at] = best; hue.V[at] = tone; kind.V[at] = which;
        });
        var grain = m.Grow((u, v) => Fbm(u, v, 120, 3, 80, .7f)); var vein = m.Grow((u, v) => Ridge(u, v, 7, 9, 3, 90)); m.Each((_, _, at) => m.Height.V[at] = top.V[at]); var deep = m.Hollow(.02f);
        Vector3[] tones = [Matter.Hex(0x4d5254), Matter.Hex(0x6c6a62), Matter.Hex(0x3a3d40), Matter.Hex(0x7d746a), Matter.Hex(0x565f58), Matter.Hex(0x6a5a50)]; var earth = Matter.Hex(0x4b4134);
        m.Each((u, v, at) =>
        {
            float t = hue.V[at]; Vector3 c; if (t < 0) { c = earth * (.8f + .5f * grain.V[at]); m.Rough.V[at] = .9f; }
            else { c = tones[(int)(t * 5.99f)] * (.72f + .6f * kind.V[at]); c *= 1 + .30f * grain.V[at]; if (kind.V[at] > .72f) c = Vector3.Lerp(c, Matter.Hex(0xa8a399), .55f * Smooth(.80f, .95f, vein.V[at])); m.Rough.V[at] = .55f + .15f * grain.V[at]; }
            m.Color[at] = Vector3.Max(c * (1 - .78f * deep.V[at]), new(.004f));
        });
    }

    /// <summary>Boulders of the valley: a hard grey stone with crystals, worn round, split along a few old joints, with lichen on it.</summary>
    private static void Stone(Matter m)
    {
        var mass = m.Grow((u, v) => .62f * Fbm(u, v, 3, 5, 1, .52f) + .38f * Facets(u, v, 6, 6, 9, .9f)); var joint = m.Grow((u, v) => { float a = u + .03f * Wave(u, v, 5, 5, 20) + .008f * Wave(u, v, 21, 21, 21), b = v + .03f * Wave(u, v, 5, 5, 22) + .008f * Wave(u, v, 21, 21, 23); var (_, _, border, id, _) = Cells(a, b, 3, 4, 24, .9f); return (1 - Smooth(0, .010f + .006f * Wave(u, v, 40, 40, 26), border)) * Smooth(.35f, .6f, Of(id, 2)) * Smooth(-.05f, .35f, Wave(u, v, 7, 7, 25)); });
        var crystal = m.Grow((u, v) => { var (_, _, _, id, _) = Cells(u, v, 420, 420, 30); return Of(id, 1); }); var pit = m.Grow((u, v) => Smooth(.35f, .75f, Fbm(u, v, 46, 3, 33, .6f))); var spot = m.Grow((u, v) => { var (near, _, _, id, _) = Cells(u + .022f * Fbm(u, v, 34, 4, 41, .65f), v + .022f * Fbm(u, v, 34, 4, 42, .65f), 17, 17, 40); return Of(id, 1) < .30f ? (1 - Smooth(.10f + .22f * Of(id, 2), .16f + .26f * Of(id, 2), near)) * (.45f + .55f * Smooth(-.3f, .3f, Wave(u, v, 130, 130, 43))) : 0; });
        m.Each((u, v, at) => m.Height.V[at] = .020f * mass.V[at] - .010f * joint.V[at] - .0016f * pit.V[at] + .0005f * crystal.V[at] + .0005f * spot.V[at]); var deep = m.Hollow(.03f); var crest = m.Crest(.02f);
        Vector3 grey = Matter.Hex(0x65676a), dark = Matter.Hex(0x35373a), white = Matter.Hex(0x9d9b95), lichen = Matter.Hex(0x98a08a), brown = Matter.Hex(0x5a4c3c);
        m.Each((u, v, at) =>
        {
            float k = crystal.V[at]; var c = Vector3.Lerp(grey, k > .72f ? white : dark, k > .72f ? .28f : k < .3f ? .30f : .08f); c = Vector3.Lerp(c, brown, .35f * Smooth(.05f, .5f, Fbm(u, v, 4, 4, 50))); c *= .85f + .35f * mass.V[at] + .3f * crest.V[at]; c = Vector3.Lerp(c, lichen * (.75f + .4f * k), .42f * spot.V[at]); c *= 1 - .75f * Math.Clamp(deep.V[at] + .6f * joint.V[at] + .3f * pit.V[at], 0, 1);
            m.Color[at] = Vector3.Max(c, new(.004f)); m.Rough.V[at] = Math.Clamp(.78f - .12f * (k > .72f ? 1 : 0) + .15f * spot.V[at], .4f, 1);
        });
    }
}
