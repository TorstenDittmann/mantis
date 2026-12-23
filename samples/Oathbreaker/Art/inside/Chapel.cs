using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>
/// The chapel's own stones: arcades with a gallery on top, walls with narrow windows, and saints whose faces somebody has chiselled off.
/// Walls run along X with their face at zero, looking along +Z. Heights count from the chapel's floor unless a piece says otherwise.
/// </summary>
static class Chapel
{
    static float Length(float x, float y, float z = 0) => Sqrt(x * x + y * y + z * z);
    static float Coarse(float d, float joint, int stone, Vector3 p, uint s, int seed)
    {
        if (Abs(d) > .1f) return d; var u = p + new Vector3(stone * 3.7f, 0, seed); float full = d; d += .005f * (Hash(stone, seed) - .5f); d = Min(Meet(d, HallWall.Joint - joint, .014f), full + .013f);
        return d + Dressing(u, s, .0014f) + Chips(u, joint, .034f, .48f, s) + 1.2f * Chips(u, joint + .015f, .10f, .22f, s + 3);
    }

    // ---- walls with openings
    /// <summary>An opening with a pointed arch, open below its foot unless it has a sill.</summary>
    record Hole(float X, float Half, float Foot, float Spring, float Bend, bool Sill, float Ring = .72f);
    static (Field, Func<Vector3, int>) Wall(int seed, Vector2 low, Vector2 high, Hole? hole, Func<float, float>? top = null, Func<Vector3, float, float>? more = null)
    {
        uint s = (uint)seed * 173 + 9;
        (float Joint, int Stone) Lines(Vector3 p)
        {
            var (joint, stone) = HallWall.Courses(p.X, p.Y, s); if (hole == null) return (joint, stone); var at = new Vector2(p.X - hole.X, p.Y); float q = Tracery.Pointed(at, hole.Half, hole.Spring, hole.Bend); if (p.Y < hole.Foot - .4f) return (joint, stone);
            var (edge, own, ring) = HallWall.Quoins(at, q, hole.Half, hole.Spring, hole.Bend, hole.Ring, s); if (own == 0) return (joint, stone); if (!ring) return (Min(joint, edge), stone); float bed = Abs(p.Y - HallWall.Row * Round(p.Y / HallWall.Row)); return (p.Y > hole.Spring ? edge : Min(edge, bed), own);
        }
        return (p =>
        {
            float box = Max(Max(low.X - p.X, p.X - high.X), Max(low.Y - p.Y, p.Y - (top == null ? high.Y : top(p.X)))); if (box > .1f) return box; float d = Max(p.Z, -.55f - p.Z);
            if (hole != null)
            {
                float q = Tracery.Pointed(new(p.X - hole.X, p.Y), hole.Half, hole.Spring, hole.Bend); if (q < .75f) d = HallWall.Jamb.At(q, p.Z);
                if (p.Y < hole.Spring + .02f && p.Y > hole.Foot - .3f && q > -.2f && q < .6f) d = Min(d, HallWall.Column(new(q - .295f, p.Y, p.Z + .20f), hole.Sill ? hole.Foot + .08f : hole.Foot, hole.Spring, .062f));
                if (hole.Sill) { float slope = (p.Y - hole.Foot - .02f + .92f * (p.Z + .5f)) * .736f, sill = Max(Max(slope, Max(p.Z - .055f, p.Y - hole.Foot - .1f)), q - .62f); d = Min(d, Max(sill, -1.2f - p.Z)); d = Min(d, Max(Max(Abs(p.Y - hole.Foot + .52f) - .055f, p.Z - .095f), q - .70f)); }
            }
            if (more != null) d = more(p, d); if (d > .1f) return Max(d, box); var (joint, stone) = Lines(p); return Max(Coarse(d, joint, stone, p, s, seed), box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0033f ? 0 : stone; });
    }

    // ---- the arcade
    static readonly Mould ArchEdge = new Mould(0, -1).To(9, -1).To(9, .24f).To(.275f, .24f).To(.275f, .275f).Arc(.205f, .275f, .9f).To(.205f, .24f).To(.18f, .24f).Arc(.10f, .155f, -.7f).To(.09f, .15f).Arc(.02f, .075f, 1.15f).To(.012f, .06f).To(0, .05f).Close();
    static readonly Mould Ledge = new Mould(-1, 7.42f).To(0, 7.42f).Arc(.045f, 7.47f, -.41f).To(.045f, 7.50f).Arc(.045f, 7.57f, .9f).To(.02f, 7.58f).Arc(.115f, 7.80f, -.35f).To(.135f, 7.815f).To(.135f, 7.90f).Arc(.10f, 7.98f, .5f).To(.08f, 8.0f).To(-1, 8.0f).Close();
    /// <summary>
    /// The wall over half an arch, from the middle of a column at zero to the arch's crown. It carries the gallery. A broken one ends in the air.
    /// </summary>
    static (Field, Func<Vector3, int>) Arch(int seed, bool broken)
    {
        uint s = (uint)seed * 181 + 3; const float bay = ChapelPlan.Bay / 2;
        (float Joint, int Stone) Lines(Vector3 p)
        {
            var at = new Vector2(bay - p.X, p.Y); float q = Tracery.Pointed(at, ChapelPlan.ArchHalf, ChapelPlan.Spring, ChapelPlan.ArchBend); var (joint, stone) = HallWall.Courses(p.X, p.Y - 7.42f, s, .7f);
            if (p.Y > 7.42f) return (Min(joint, 9), stone); if (q < .29f) { float a = Atan2(p.Y - ChapelPlan.Spring, Abs(at.X) + ChapelPlan.ArchBend - ChapelPlan.ArchHalf) * ChapelPlan.ArchBend / .30f; return (Min(Abs(a - Round(a)) * .30f, .29f - q), 20 + (int)Floor(a) + (p.Z > 0 ? 40 : 0)); } return (Min(joint, q - .29f), stone);
        }
        return (p =>
        {
            float box = Max(Max(-p.X, p.X - bay), Max(ChapelPlan.Spring - p.Y, p.Y - 8)); if (box > .1f) return box; float z = Abs(p.Z), q = Tracery.Pointed(new(bay - p.X, p.Y), ChapelPlan.ArchHalf, ChapelPlan.Spring, ChapelPlan.ArchBend), d = q < .4f ? ArchEdge.At(q, z) : z - ChapelPlan.Thick;
            // A wheel of four petals over every column.
            var c = new Vector2(p.X, p.Y - 6.62f); float r = c.Length(); if (r < .6f) { float foil = 9; for (int k = 0; k < 4; k++) foil = Min(foil, Circle(Turn(c, k * PI / 2), new(.165f, 0), .155f)); foil = Max(foil, -(r - .035f)); d = Carve(d, Max(foil, ChapelPlan.Thick - .085f - z), .012f); d = Blend(d, Length(r - .37f, z - ChapelPlan.Thick) - .030f, .012f); d = Blend(d, Sphere(new(c.X, c.Y, z), new(0, 0, ChapelPlan.Thick - .02f), .055f), .01f); }
            float ledge = Ledge.At(z - ChapelPlan.Thick, p.Y); d = Min(d, ledge);
            // Buds ride in the hollow under the gallery.
            if (p.Y is > 7.5f and < 7.9f) { float u = (p.X - .125f) / .25f; var b = new Vector3((u - Round(u)) * .25f, p.Y - 7.70f, z - ChapelPlan.Thick - .070f); float bud = Ellipsoid(b, new(.048f, .050f, .042f)); bud = Max(bud, -Max(Abs(b.X * .7f + b.Y * .7f) - .006f, .02f - b.Z)); if (Hash((int)Round(u), seed, 3, s) > .1f) d = Blend(d, bud, .010f); }
            float cut = 9; if (broken) { cut = p.X - .95f - .35f * (p.Y - 6.6f) + .16f * Noise(p * 3.1f, s + 4) + .05f * Noise(p * 11, s + 5); if (cut > .1f) return Max(box, cut); }
            if (Abs(d) < .1f || broken) { var (joint, stone) = Lines(p); if (ledge < .03f) joint = p.Y > 7.42f ? Min(joint, 9) : joint; d = Coarse(d, joint, stone, p, s, seed); } if (broken) d = Max(d, cut); return Max(d, box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0033f ? 0 : stone; });
    }

    /// <summary>The gallery's floor for one bay, seen from the wall at zero to the arcade. Its top is at zero.</summary>
    static (Field, Func<Vector3, int>) Deck(int seed, bool broken)
    {
        uint s = (uint)seed * 191 + 5; const float half = ChapelPlan.Bay / 2, deep = 1.78f;
        (float Joint, int Stone) Lines(Vector3 p) { if (p.Y < -.10f && Abs(p.X) > half - .16f) { float v = p.Z / .45f; return (Abs(v - Round(v)) * .45f, 60 + (int)Floor(v)); } int row = p.Z > .9f ? 1 : 0; float at = -half; for (int i = 0; ; i++) { float next = at + .62f + .5f * Hash(i, row, 5, s); if (next > half - .35f) next = half; if (p.X < next || next >= half) return (Min(Abs(p.Z - .9f), Min(p.X - at, next - p.X)), 10 + row * 20 + i); at = next; } }
        return (p =>
        {
            float box = Max(Abs(p.X) - half, Max(-p.Z, p.Z - deep)); if (box > .1f) return box; float d = Max(p.Y, -.26f - p.Y), rib = Abs(Abs(p.X) - half) - .15f; float hang = -.52f - .42f * Pow(Math.Clamp(1 - p.Z / .8f, 0, 1), 2) - .20f * Pow(Math.Clamp(1 - (deep - p.Z) / .6f, 0, 1), 2); rib = Meet(rib, hang - p.Y, .11f); d = Blend(d, Max(rib, p.Y + .02f), .02f);
            if (broken) { float cut = p.X + .50f + .25f * Noise(p * 2.7f, s + 4) + .06f * Noise(p * 10, s + 5); if (cut > .1f) return Max(box, cut); d = Max(d, cut); }
            if (Abs(d) > .1f) return Max(d, box); var (joint, stone) = Lines(p); d += .008f * (Hash(stone, seed) - .6f) * Smooth(0, .1f, joint); return Max(Coarse(d, joint, stone, p, s, seed), box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0035f ? 0 : stone; });
    }

    /// <summary>A strip of floor slabs, two metres by one, for the edges that whole tiles do not reach.</summary>
    static (Field, Func<Vector3, int>) Strip(int seed)
    {
        uint s = (uint)seed * 131 + 78; (float, int) Lines(Vector3 p) { float a = -.30f + .02f * p.Z, b = .42f; float joint = Min(Abs(p.X - a), Abs(p.X - b)); return (joint, p.X < a ? 1 : p.X < b ? 2 : 3); }
        return (p => { float box = Max(Max(Abs(p.X) - 1.004f, Abs(p.Z) - .504f), -.12f - p.Y); if (Max(box, p.Y) > .1f) return Max(box, p.Y); var (joint, stone) = Lines(p); float rim = Min(1 - Abs(p.X), .5f - Abs(p.Z)), d = p.Y + .006f * Smooth(0, .1f, rim) * Hash(stone, seed); return Max(Coarse(d, Min(joint, Max(rim, 0) + .002f), stone, p, s, seed), box); }, p => { var (joint, stone) = Lines(p); return joint < .0035f && p.Y > -.03f ? 0 : stone; });
    }

    /// <summary>A pierced rail, knee to hip high, for one bay of the gallery or a shorter run. Some have lost a part.</summary>
    static (Field, Func<Vector3, int>) Rail(int seed, float half, int lights, float broken = 99)
    {
        uint s = (uint)seed * 193 + 7; const float tall = 1.02f; float pitch = (2 * half - .20f) / lights;
        float Shape(Vector3 p, out int stone)
        {
            float z = Abs(p.Z), y = p.Y; stone = 5; float u = (p.X + half - .10f) / pitch, i = Math.Clamp(Floor(u), 0, lights - 1), x = (u - i - .5f) * pitch, w = pitch / 2 - .035f; var at = new Vector2(x, y);
            // A light with a cusped head, and a drop in every corner between two of them.
            float bend = w * 1.32f, spring = .58f, q = Tracery.Pointed(at, w, spring, bend); var l = new Vector2(Abs(x), y - spring); float foil = Min(Circle(l, new(0, w * .72f), w * .50f), Min(Circle(l, new(w * .42f, w * .06f), w * .54f), l.Y < 0 ? l.X - w * .92f : 9)), hole = Max(Max(q, foil), .175f - y);
            var c = new Vector2(Abs(x) - pitch / 2, y - .815f); hole = Min(hole, Max(Circle(c, default, .036f), .77f - y)); float web = Meet(z - .050f, -hole - .35f * Max(0, z - .012f), .014f); web = Max(web, y - .9f);
            float foot = Max(Meet(z - .088f, (y - .145f) + .6f * Max(0, z - .055f), .02f), -y), cap = Mitre(z, y - .875f); float d = Min(Min(web, foot), cap); if (cap < Min(web, foot)) stone = 30 + (int)Floor(p.X / .8f + 9);
            float post = Max(Max(Abs(Abs(p.X) - half) - .10f, z - .105f), y - tall - .045f); post = Meet(post, (Max(Abs(Abs(p.X) - half) - .10f, z - .105f) + y - tall - .02f) * .7f, .01f); float recess = Max(Tracery.Pointed(new(p.Z, y), .055f, .70f, .08f), .2f - y); if (p.X != 0) post = Max(post, Min(-recess, .085f - z) - .0f > 0 ? post : post); if (post < d) { d = post; stone = p.X < 0 ? 60 : 61; } else if (web < Min(foot, cap)) stone = 8 + (int)i / 2; return d;
        }
        static float Mitre(float z, float y) => Max(Meet(Max(Abs(y - .0725f) - .0725f, z - .125f), (z - .125f) + (.04f - y) * .9f, .02f), z - .125f + Max(0, y - .115f) * 1.1f) * .8f;
        return (p =>
        {
            float box = Max(Abs(p.X) - half, Max(-p.Y, p.Y - tall - .06f)); if (box > .1f) return box; float d = Shape(p, out int stone); if (d > .1f) return Max(d, box); if (p.X > broken - .5f && p.Y > .10f) d = Max(d, p.X - broken - .5f * (.75f - p.Y) + .10f * Noise(p * 6, s + 5) + .03f * Noise(p * 19, s + 6)); if (Abs(d) > .1f) return Max(d, box);
            return Max(d + Dressing(p + new Vector3(stone, 0, 0), s, .0012f) + Chips(p, .012f, .038f, .42f, s) + Chips(p, .02f, .09f, .10f, s + 3), box);
        }, p => { Shape(p, out int stone); return stone; });
    }

    // ---- saints
    static float Table(float y, ReadOnlySpan<(float Y, float V)> at) { for (int i = 1; i < at.Length; i++) if (y < at[i].Y) { float t = Math.Clamp((y - at[i - 1].Y) / (at[i].Y - at[i - 1].Y), 0, 1); t = t * t * (3 - 2 * t); return at[i - 1].V + (at[i].V - at[i - 1].V) * t; } return at[^1].V; }
    static float Hand(Vector3 p, Vector3 wrist, Vector3 tip, Vector3 across)
    {
        var along = Vector3.Normalize(tip - wrist); var palm = Vector3.Lerp(wrist, tip, .42f); float d = Capsule(p, wrist, palm, .022f, .027f); for (int i = 0; i < 4; i++) { var o = across * ((i - 1.5f) * .0155f); d = Blend(d, Capsule(p, palm + o * .9f, tip + o - along * (i is 0 or 3 ? .018f : 0), .0112f, .0085f), .008f); } return d;
    }
    /// <summary>
    /// A saint of 1.95 m in a long robe and a mantle, standing with the weight on one leg. 0 leans on a sword, 1 carries his own head, and
    /// 2 is a woman under a veil with a lamp. Their faces are gone: a flat scar with the marks of the chisel.
    /// </summary>
    static (Field, Func<Vector3, int>) Saint(int which)
    {
        uint s = (uint)which * 311 + 21; float lean = which == 1 ? -1 : 1;
        float Shape(Vector3 p)
        {
            if (Length(p.X, 0, p.Z) > .62f) return Length(p.X, 0, p.Z) - .5f; float y = p.Y - .06f, sway = lean * (.045f * Sin(y * 2.0f - .35f)); var q = new Vector3(p.X - sway, y, p.Z);
            float rx = Table(y, [(0, .265f), (.45f, .215f), (.95f, .195f), (1.14f, .160f), (1.33f, .198f), (1.43f, .190f), (1.50f, .150f), (1.555f, .095f), (1.61f, .060f), (1.7f, .055f)]), rz = Table(y, [(0, .215f), (.45f, .175f), (.95f, .150f), (1.14f, .120f), (1.33f, .135f), (1.45f, .112f), (1.555f, .078f), (1.61f, .058f), (1.7f, .055f)]);
            float a = Atan2(q.X / rx, q.Z / rz), l = Length(q.X / rx, q.Z / rz), body = (l - 1) * Min(rx, rz) * .92f;
            // The robe falls in long pipes that gather at the belt and break on the ground.
            float bend = .35f * Noise(new(Sin(a) * 1.6f, y * 1.7f, Cos(a) * 1.6f), s), fold = 1 - Abs(Sin(a * 6.5f + 1.4f * bend + which)); float falls = Smooth(1.12f, .55f, y) * (.024f + .014f * Smooth(.3f, 0, y)); body += falls * (fold * fold * 1.5f - .4f) - .030f * Smooth(.10f, 0, y) * (.5f + .5f * Noise(new(a * 3, 0, which), s));
            float knee = Ellipsoid(q - new Vector3(-lean * .075f, .60f, .115f), new(.085f, .20f, .075f)); body = Blend(body, knee, .09f); float d = Max(body, y - 1.62f);
            float belt = Max(Length(body, y - 1.125f) - .018f, -9); d = Blend(d, belt, .008f); if (y < 1.12f) d = Min(d, Max(Box(new Vector2(q.X - lean * .035f, y - .93f), new(.013f, .20f), .004f), Abs(q.Z - .155f - .02f * (1.1f - y)) - .012f));
            // The mantle hangs from the shoulders and leaves the front open. A clasp holds it.
            float open = .80f - .42f * Smooth(1.0f, 1.5f, y), side = Abs(a), mantle = body + falls * .4f * fold - .034f - .020f * Smooth(1.0f, .3f, y) + (.010f + .030f * Smooth(1.40f, .5f, y)) * (Pow(1 - Abs(Sin(a * 5 + 2.2f * bend + 2.1f + .5f * Sin(y * 2.1f))), 1.4f) - .25f) + .012f * (1 - Abs(Sin(a * 11 + 3 * bend))) * Smooth(1.2f, .3f, y); float hem = y - .16f - .05f * Sin(a * 3), gap = (open - side) * .16f;
            mantle = Meet(Max(mantle, Max(-hem, y - 1.575f)), gap, .022f); if (body < .2f) mantle = Max(mantle, -(body + .004f) - .02f); d = Min(d, mantle); d = Blend(d, Length(mantle + .004f, gap) - .011f, .006f);
            // One side of it is pulled across the body, in folds like a bow's string.
            float x = q.X * lean, drape = Max(Max(x - .20f, -x - .22f), Max(y - 1.10f + .42f * (x + .2f), .36f + .55f * (x + .2f) - y)); float v = (y + 1.35f * (x - .17f) * (x - .17f) + .34f * x + .02f * Noise(q * 5, s + 9)) * 25, string_ = Pow(1 - Abs(Sin(v)), .8f); if (q.Z > 0) { float cloth = Meet(body - .030f - .026f * string_, (drape + .012f * Sin(x * 40)) * .7f, .03f); d = Blend(d, cloth, .012f); }
            // Arms in wide sleeves.
            Vector3 left, right; (left, right) = which switch { 0 => (new Vector3(-.028f, 1.215f, .245f), new Vector3(.030f, 1.20f, .25f)), 1 => (new(-.105f, 1.06f, .235f), new(.105f, 1.06f, .235f)), _ => (new(-.115f, 1.20f, .225f), new(.12f, 1.16f, .235f)) };
            foreach (int k in (int[])[-1, 1])
            {
                var hand = k < 0 ? left : right; var shoulder = new Vector3(k * .165f, 1.435f, .0f); var elbow = new Vector3(k * .255f, 1.14f, .045f); d = Blend(d, Capsule(q, shoulder, elbow, .072f, .062f), .03f); var wrist = Vector3.Lerp(elbow, hand, .80f); float sleeve = Capsule(q, elbow, wrist, .058f, .056f); var hang = q - Vector3.Lerp(elbow, wrist, .72f); float bag = Ellipsoid(hang + new Vector3(0, .075f, 0), new(.050f, .115f, .062f)); sleeve = Blend(sleeve, bag, .04f) - .010f * (1 - Abs(Sin((q.Y * .8f + q.X * k + .4f * q.Z) * 42))); d = Blend(d, sleeve, .014f);
                var tip = which switch { 0 => hand + new Vector3(-k * .035f, -.055f, .012f), 1 => hand + new Vector3(-k * .035f, .035f, .055f), _ => k < 0 ? hand + new Vector3(.02f, .075f, .015f) : hand + new Vector3(-.045f, -.01f, .045f) }; d = Min(d, Hand(q, wrist, tip, which == 1 ? Vector3.UnitY : which == 0 ? new Vector3(.3f, 0, .95f) : k < 0 ? Vector3.UnitX : Vector3.UnitZ));
            }
            // What they carry.
            if (which == 0)
            {
                var w = q - new Vector3(0, 0, .262f); float blade = Max((Abs(w.X) * .5f + Abs(w.Z) - .017f) * .85f, Max(y - 1.09f, .02f - y)); blade = Max(blade, Abs(w.X) - .030f + .012f * Smooth(.25f, .02f, y)); float hilt = Min(Box(w - new Vector3(0, 1.10f, 0), new(.125f, .018f, .020f), .008f), Capsule(w, new(0, 1.10f, 0), new(0, 1.25f, 0), .015f, .014f)); hilt = Min(hilt, Ellipsoid(w - new Vector3(0, 1.275f, 0), new(.034f, .034f, .022f))); d = Min(d, Min(blade, hilt));
            }
            else if (which == 1) d = Min(d, Head(q - new Vector3(0, 1.155f, .285f), true));
            else
            {
                // A lamp of clay with a broken flame, and a book held to the side.
                var w = q - new Vector3(.07f, 1.215f, .285f); float lamp = Ellipsoid(w, new(.060f, .034f, .046f)); lamp = Blend(lamp, Capsule(w, new(-.04f, .005f, .012f), new(-.10f, .020f, .02f), .017f, .012f), .015f); lamp = Max(lamp, -Sphere(w, new(0, .036f, 0), .022f)); d = Min(d, lamp); var b = q - new Vector3(-.135f, 1.25f, .195f); var t = Turn(new(b.X, b.Y), .32f); float book = Box(new Vector3(t.X, t.Y, b.Z), new(.066f, .092f, .026f), .004f); book = Max(book, -Max(Abs(b.Z) - .019f, .060f - t.X)); d = Min(d, book);
            }
            if (which != 1) d = Blend(d, Min(Head(q - new Vector3(0, 1.735f, .012f), false), Capsule(q, new(0, 1.52f, -.005f), new(0, 1.66f, .0f), .056f, .050f)), .018f);
            else { float neck = Max(Capsule(q, new(0, 1.50f, 0), new(0, 1.70f, 0), .058f, .052f), y - 1.605f - .02f * Noise(q * 30, s)); d = Blend(d, neck, .015f); }
            if (which == 2) { float veil = Ellipsoid(q - new Vector3(0, 1.72f, -.012f), new(.115f, .150f, .120f)), cape = (Length(q.X / Table(y, [(1.36f, .235f), (1.5f, .195f), (1.62f, .105f), (1.7f, .112f)]), (q.Z + .01f) / Table(y, [(1.36f, .165f), (1.5f, .14f), (1.62f, .10f), (1.7f, .115f)])) - 1) * .10f; cape = Max(cape, Max(1.36f + .03f * Sin(a * 4) - y, y - 1.72f)); veil = Blend(veil, cape, .03f) + .007f * Abs(Sin(a * 7 + y * 6)); veil = Max(veil, -Max(Length(q.X, (y - 1.715f) * .72f) - .077f, -q.Z + .02f)); d = Blend(d, Max(veil, -9), .006f); }
            // The halo: a plate with rays, broken where the hammer met it.
            var h = new Vector2(q.X, y - 1.76f); float ring = h.Length(); if (ring < .32f && Abs(q.Z + .075f) < .2f) { float ray = Cos(Atan2(h.Y, h.X) * 16), plate = Max(ring - .195f, Abs(q.Z + .078f) - .014f - .004f * ray * Smooth(.10f, .13f, ring) * Smooth(.19f, .17f, ring)); plate = Min(plate, Length(ring - .185f, q.Z + .068f) - .013f); plate = Max(plate, h.X * lean + h.Y * .6f - .20f - .02f * Noise(q * 26, s)); d = Blend(d, plate, .01f); }
            float foot = Extrude(Regular(new(p.X, p.Z), 8, .285f), p.Y, 0, .07f, .008f); foreach (int k in (int[])[-1, 1]) d = Min(d, Ellipsoid(q - new Vector3(k * .085f, .015f, .205f), new(.042f, .036f, .085f))); return Min(d, foot);
        }
        // Skull, hair, beard, and a plane where the face has been.
        float Head(Vector3 p, bool mitre)
        {
            float d = Ellipsoid(p, new(.080f, .115f, .096f)); d = Blend(d, Ellipsoid(p - new Vector3(0, -.055f, .025f), new(.060f, .068f, .066f)), .03f); float a = Atan2(p.X, p.Z), wave = .006f * Sin(a * 13 + 3 * Sin(p.Y * 34));
            if (which != 2) { float hair = Ellipsoid(p - new Vector3(0, .012f, -.014f), new(.098f, .118f, .108f)); hair = Blend(hair, Capsule(p with { X = Abs(p.X) }, new(.080f, -.01f, -.02f), new(.088f, -.125f, -.015f), .036f, .026f), .03f); hair = Max(hair, -Max(Length(p.X, (p.Y + .01f) * .8f) - .068f, -p.Z)); d = Blend(d, hair + wave, .008f); d = Blend(d, Ellipsoid(p - new Vector3(0, -.125f, .050f), new(.050f, .078f, .046f)) + wave, .015f); }
            if (mitre) { float cap = Max(Abs(p.X) * .62f + Max(0, p.Y - .10f) * .55f - .062f, Abs(p.Z + .004f) - .085f + (p.Y - .05f) * .34f); cap = Max(cap, .055f - p.Y); d = Blend(d, cap, .006f); d = Blend(d, Box(p - new Vector3(0, .068f, .0f), new(.088f, .015f, .096f), .01f), .004f); }
            float scar = p.Z - .046f + .18f * p.X - .10f * p.Y - .0055f * Abs(Sin(p.X * 95 + p.Y * 120 + 2 * Noise(p * 22, s))) - .010f * Noise(p * 17, s + 2); if (Abs(p.X) < .105f && p.Y is < .085f and > -.17f) d = Meet(d, Max(scar, -9), .004f); return d;
        }
        return (p => { float d = Shape(p); if (d > .06f) return d; return d * .8f + Dressing(p, s, .0010f) + Chips(p, .012f, .035f, .30f, s) + 1.4f * Chips(p, .02f, .09f, .05f, s + 3); }, _ => 40 + which);
    }

    /// <summary>What a saint stands on: leaves and a small crouching beast under a moulded slab. The top is at zero, the column behind it at -Z.</summary>
    static (Field, Func<Vector3, int>) Console(int seed)
    {
        uint s = (uint)seed * 197 + 9;
        return (p =>
        {
            float plan = Regular(new(p.X, p.Z), 8, .30f), y = p.Y; float slab = Extrude(plan, y, -.09f, 0, .012f); slab = Min(slab, Extrude(plan + .035f, y, -.13f, -.08f, .015f)); float t = Math.Clamp((y + .62f) / .50f, 0, 1), r = .05f + .215f * Pow(t, 1.7f); var c = new Vector2(p.X, p.Z + .12f * (1 - t)); float bell = Max(c.Length() - r, Max(-.62f - y, y + .10f)) * .8f, d = Min(slab, bell);
            // Two rows of leaves that curl forward at their tips.
            for (int row = 0; row < 2; row++) { var f = Fold(c, 9, out int k, row * Tau / 18); float at = row == 0 ? -.17f : -.34f, rr = .05f + .215f * Pow((at + .62f) / .50f, 1.7f); var q = new Vector3(f.X - rr, y - at, f.Y); float leaf = Ellipsoid(q - new Vector3(.010f, -.045f, 0), new(.022f, .085f, .044f)); leaf = Blend(leaf, Sphere(q, new(.036f, .018f, 0), .025f), .02f); leaf += .004f * Cos(q.Z * 130); d = Blend(d, leaf, .012f); _ = k; }
            d = Blend(d, Sphere(new(c.X, y, c.Y), new(0, -.62f, 0), .062f) - .006f * Cos(Atan2(c.Y, c.X) * 7), .02f); if (d > .06f) return d; return Max(d + Dressing(p, s, .0010f) + Chips(p, .01f, .035f, .42f, s), -p.Z - .42f);
        }, _ => 50);
    }
    /// <summary>The little stone house above a saint: three arches with gables and a spire. The underside is at zero.</summary>
    static (Field, Func<Vector3, int>) Canopy(int seed)
    {
        uint s = (uint)seed * 199 + 9; const float r = .265f;
        return (p =>
        {
            var f = Fold(new(p.X, p.Z), 6, out int _, PI / 2); float side = f.X - r, u = f.Y, y = p.Y; float hall = Max(Abs(side + .02f) - .020f, Max(-y, y - .36f)); hall = Max(hall, -Max(Tracery.Pointed(new(u, y), .098f, .10f, .13f), -9)); float vault = Max(Max(side + .02f, .24f - y), y - .36f); hall = Min(hall, vault);
            float gable = Max(Abs(side - .008f) - .016f, Max(Abs(u) * 1.9f + y - .43f, .16f - y) * .47f); gable = Max(gable, -Circle(new(u, y - .275f), default, .026f)); hall = Min(hall, gable); hall = Min(hall, Max(Abs(Abs(u) * 1.9f + y - .44f) * .47f - .013f, Max(Abs(side - .012f) - .026f, .17f - y)));
            // Pinnacles at the corners, and the spire with its buds.
            var g = Fold(new(p.X, p.Z), 6, out int _, PI / 2 + PI / 6); var c = new Vector3(g.X - r * 1.13f, y, g.Y); float post = Max(Max(Abs(c.X), Abs(c.Z)) - .024f, Max(-.03f - y, y - .40f)); post = Min(post, (Max(Abs(c.X), Abs(c.Z)) + (y - .53f) * .26f) < 9 ? Max((Max(Abs(c.X), Abs(c.Z)) + (y - .53f) * .24f) * .95f, .38f - y) : 9); hall = Min(hall, post); hall = Min(hall, Sphere(c, new(0, .535f, 0), .015f)); hall = Blend(hall, Sphere(c, new(0, -.045f, 0), .030f), .01f);
            float spire = Max((Regular(new(p.X, p.Z), 6, .165f) + (y - .36f) * .235f) * .96f, .34f - y); hall = Min(hall, spire); float k = Round((y - .46f) / .13f); if (k >= 0 && k < 5) { float at = .46f + k * .13f, rr = .165f - (at - .36f) * .235f; hall = Blend(hall, Sphere(new(g.X, y, g.Y), new(rr * 1.10f, at, 0), .024f), .015f); } hall = Blend(hall, Sphere(p, new(0, 1.08f, 0), .036f), .02f);
            if (hall > .06f) return hall; return Max(hall + Dressing(p, s, .0009f) + Chips(p, .008f, .030f, .42f, s), -p.Z - .36f);
        }, _ => 52);
    }

    /// <summary>The bars of a narrow window. A broken one has lost its middle.</summary>
    static (Field, Func<Vector3, int>) Net(int seed, bool broken)
    {
        // The hall's bars at the size of these windows, so that the same painted glass fits both.
        const float k = Tracery.Half / ChapelPlan.WindowHalf; Vector3 Big(Vector3 p) => new(p.X * k, Tracery.Spring + (p.Y - ChapelPlan.WindowSpring) * k, p.Z * k); uint s = (uint)seed * 61 + 7; float low = Tracery.Spring + (ChapelPlan.WindowSill - .1f - ChapelPlan.WindowSpring) * k;
        var (field, id) = HallWall.Net(Tracery.Lancet, p => Tracery.Pointed(p, Tracery.Half + .04f, Tracery.Spring, Tracery.Bend), .115f, seed, low);
        return (p => { float d = field(Big(p)) / k; if (!broken) return d; var c = new Vector2(p.X - .22f, p.Y - 11.0f); float hit = Length(c.X / .62f, c.Y / 1.55f) - 1 + .35f * Noise(p * 2.6f, s) + .10f * Noise(p * 9, s + 1); return Max(d, -hit * .5f); }, p => id(Big(p)));
    }
    /// <summary>What is left of the great window over the south door.</summary>
    static (Field, Func<Vector3, int>) Wreck(int seed)
    {
        const float k = Tracery.Half / ChapelPlan.GreatHalf; Vector3 Big(Vector3 p) => new(p.X * k, Tracery.Spring + (p.Y - ChapelPlan.GreatSpring) * k, p.Z * k); uint s = (uint)seed * 61 + 7; float low = Tracery.Spring + (ChapelPlan.GreatSill - .1f - ChapelPlan.GreatSpring) * k;
        var (field, id) = HallWall.Net(Tracery.Lancet, p => Tracery.Pointed(p, Tracery.Half + .04f, Tracery.Spring, Tracery.Bend), .10f, seed, low);
        return (p => { float d = field(Big(p)) / k; var c = new Vector2(p.X + .10f, p.Y - 9.4f); float hit = Length(c.X / 1.35f, c.Y / 2.5f) - 1 + .30f * Noise(p * 1.6f, s) + .10f * Noise(p * 6, s + 1); return Max(d, -hit * .8f); }, p => id(Big(p)));
    }

    public static void Stones(Yard yard)
    {
        float[] wall = [9000, 2400, 500], fine = [16000, 4200, 900], figure = [26000, 7000, 1600]; bool Back(Vector3 p, Vector3 n) => p.Z < -.5f && n.Z < -.5f;
        var window = new Hole(0, ChapelPlan.WindowHalf, ChapelPlan.WindowSill, ChapelPlan.WindowSpring, ChapelPlan.WindowBend, true);
        yard.Cut("chapel_window", Wall(21, new(0, 8), new(3.5f, 15.5f), window), new(0, 8, -.9f), new(3.5f, 15.5f, .12f), .0145f, [14000, 3600, 800], hidden: (p, n) => Back(p, n) && p.X > .9f);
        yard.Cut("chapel_bridge", Wall(22, new(-3.5f, 8), new(3.5f, 15.5f), new(-.5f, ChapelPlan.BridgeHalf, 8, ChapelPlan.BridgeSpring, ChapelPlan.BridgeBend, false)), new(-3.5f, 8, -1), new(3.5f, 15.5f, .12f), .0165f, [18000, 4600, 1000], hidden: (p, n) => Back(p, n) && Abs(p.X + .5f) > 1.4f);
        yard.Cut("chapel_door", Wall(23, new(0, 0), new(9, 6.3f), new(0, ChapelPlan.DoorHalf, 0, ChapelPlan.DoorSpring, ChapelPlan.DoorBend, false)), new(0, 0, -.9f), new(9, 6.3f, .12f), .0165f, [22000, 5600, 1200], hidden: (p, n) => Back(p, n) && p.X > 1.7f);
        yard.Cut("chapel_great", Wall(24, new(0, 6.3f), new(9, 15.5f), new(0, ChapelPlan.GreatHalf, ChapelPlan.GreatSill + .15f, ChapelPlan.GreatSpring, ChapelPlan.GreatBend, true)), new(0, 6.3f, -.9f), new(9, 15.5f, .12f), .0175f, [22000, 5600, 1200], hidden: (p, n) => Back(p, n) && p.X > 2);
        yard.Cut("chapel_north", Wall(25, new(0, 0), new(9, 8), new(0, ChapelPlan.NorthHalf, 0, ChapelPlan.NorthSpring, ChapelPlan.NorthBend, false)), new(0, 0, -.9f), new(9, 8, .12f), .0165f, [22000, 5600, 1200], hidden: (p, n) => Back(p, n) && p.X > 1.7f);
        yard.Cut("chapel_plain", Wall(26, new(0, 8), new(9, 15.5f), null), new(0, 8, -.56f), new(9, 15.5f, .02f), .0165f, [12000, 3200, 700], hidden: Back);
        float Roof(float x) => ChapelPlan.Eaves + (ChapelPlan.Ridge - ChapelPlan.Eaves) * (1 - Abs(x) / 9.6f); yard.Cut("chapel_gable", Wall(27, new(0, 15.5f), new(9, 27), null, Roof), new(0, 15.5f, -.56f), new(9, 26.5f, .02f), .0215f, [9000, 2400, 500], hidden: Back);
        for (int i = 0; i < 3; i++) yard.Cut($"chapel_arch{i}", Arch(i + 1, i == 2), new(0, ChapelPlan.Spring, -.40f), new(1.75f, 8, .40f), .0115f, fine);
        for (int i = 0; i < 3; i++) yard.Cut($"chapel_deck{i}", Deck(i + 1, i == 2), new(-1.75f, -1.0f, 0), new(1.75f, .02f, 1.78f), .0145f, wall);
        yard.Cut("chapel_rail0", Rail(1, 1.75f, 6), new(-1.75f, 0, -.13f), new(1.75f, 1.08f, .13f), .0098f, [15000, 4000, 900]); yard.Cut("chapel_rail1", Rail(2, 1.75f, 6, .35f), new(-1.75f, 0, -.13f), new(1.75f, 1.08f, .13f), .0098f, [12000, 3200, 700]); yard.Cut("chapel_curb", Rail(3, 1, 3), new(-1, 0, -.13f), new(1, 1.08f, .13f), .0098f, [9000, 2400, 600]);
        for (int i = 0; i < 2; i++) yard.Cut($"chapel_floor{i}", Strip(i + 1), new(-1, -.13f, -.5f), new(1, .02f, .5f), .0105f, [2600, 700, 160], hidden: (p, n) => p.Y < -.05f);
        for (int i = 0; i < 3; i++) yard.Cut($"saint{i}", Saint(i), new(-.40f, 0, -.32f), new(.40f, 2.05f, .42f), .0062f, figure, far: .35f, edge: .010f);
        yard.Cut("console", Console(1), new(-.36f, -.70f, -.42f), new(.36f, 0, .36f), .0062f, [9000, 2400, 600], far: .3f, edge: .010f); yard.Cut("canopy", Canopy(1), new(-.36f, -.08f, -.36f), new(.36f, 1.13f, .36f), .0062f, [16000, 4200, 900], far: .3f, edge: .010f);
        yard.Cut("chapel_net0", Net(1, false), new(-.86f, 9.5f, -.075f), new(.86f, 13.8f, .075f), .0072f, [15000, 4000, 900]); yard.Cut("chapel_net1", Net(2, true), new(-.86f, 9.5f, -.075f), new(.86f, 13.8f, .075f), .0072f, [11000, 3000, 700]); yard.Cut("chapel_wreck", Wreck(3), new(-2.0f, 6.1f, -.16f), new(2.0f, 14.0f, .16f), .0125f, [15000, 4000, 900]);
        yard.Pack("chapel"); yard.Show();
    }

    /// <summary>The two ends of the stairs between the chapel and the great hall, seen from the stairs.</summary>
    public static void Stairs(Yard yard)
    {
        bool Back(Vector3 p, Vector3 n) => p.Z < -.5f && n.Z < -.5f;
        yard.Cut("ante_door", Wall(28, new(0, 0), new(5, 9), new(0, ChapelPlan.NorthHalf, 0, ChapelPlan.NorthSpring, ChapelPlan.NorthBend, false)), new(0, 0, -.6f), new(5, 9, .12f), .0165f, [14000, 3600, 800], hidden: (p, n) => Back(p, n) && p.X > 1.7f);
        yard.Cut("ante_gate", Wall(29, new(0, 0), new(5, 7), new(0, 2.5f, 0, 3.6f, 3.6f, false)), new(0, 0, -.6f), new(5, 7, .12f), .0165f, [12000, 3200, 700], hidden: (p, n) => Back(p, n) && p.X > 2.7f);
        // The side walls run from the chapel on the left to the hall on the right. A rail of stone climbs with the steps, a third of a metre for each metre.
        float Stair(float x) => ChapelPlan.Climb(x);
        yard.Cut("ante_wall", Wall(30, new(-3.7f, 0), new(3.7f, 8.8f), null, more: (p, d) =>
        {
            float y = p.Y - Stair(p.X); d = Min(d, Max(p.Z - .075f + .05f * Smooth(.26f, .34f, y), y - .34f)); d = Blend(d, Length((y - 1.02f) * .95f, p.Z - .035f) - .046f, .02f);
            return Min(d, Max(Abs(p.Y - 5.62f) - .055f, p.Z - .085f + .5f * Max(0, 5.62f - p.Y)));
        }), new(-3.7f, 0, -.56f), new(3.7f, 8.8f, .10f), .0165f, [34000, 9000, 1800], hidden: Back);
        yard.Pack("ante"); yard.Show();
    }

    /// <summary>
    /// What still holds of the painted plaster on the walls of the stairs: a skin two centimetres thick that stands on the rail and bulges where it has come
    /// loose. The picture comes from Mural.cs.
    /// </summary>
    public static void Plaster(Yard yard)
    {
        for (int k = 0; k < 2; k++)
        {
            uint s = 700 + 31 * (uint)k; var holes = k == 0 ? Bargain : Procession; float Lost(float x, float h)
            {
                float y = h + ChapelPlan.Climb(x), d = Max(Max(Max(ChapelPlan.PaintFrom + .01f - x, x - ChapelPlan.PaintTo + .01f), -h + .02f), y - 4.36f); foreach (var (at, r) in holes) { var q = new Vector2(x, y) - at; float l = Length(q.X, q.Y); if (l < r * 2) d = Max(d, .8f * (r + r * .55f * Noise(new(q * (1.1f / r), s), s) + .13f * Noise(new(q * 7, s), s + 1) + .045f * Noise(new(q * 21, s), s + 2) + .018f * Noise(new(q * 60, s), s + 3) - l)); }
                float edge = Min(Min(Min(x - ChapelPlan.PaintFrom, ChapelPlan.PaintTo - x), h), 4.38f - y); return Max(d, .5f * (.055f + .13f * Noise(new(x * 1.9f, y * 1.9f, s), s + 4) + .05f * Noise(new(x * 9, y * 9, s), s + 5) + .02f * Noise(new(x * 33, y * 33, s), s + 6) - edge));
            }
            int own = k; yard.Lay($"mural{k}", () => Cloth.Cut($"mural{own}", new(ChapelPlan.PaintFrom, ChapelPlan.PaintTo, 0, ChapelPlan.PaintTall, (x, h) =>
            {
                float y = h + ChapelPlan.Climb(x), lost = Lost(x, h), loose = Smooth(-.02f, -.12f, lost) * Smooth(-.75f, -.10f, lost); return new(x, y + ChapelPlan.PaintFoot, .010f + .024f * Smooth(.004f, -.012f, lost) + .008f * Noise(new(x * .9f, y * .9f, 3), s) + .013f * loose * Smooth(-.1f, .6f, Noise(new(x * 1.6f, y * 1.6f, 9), s)));
            }, Lost), .014f), [18000, 5000, 1100], .5f);
        }
        yard.Pack("mural"); yard.Show();
    }
    /// <summary>Where whole pieces have come down: the place on the wall and how far they reached.</summary>
    static readonly (Vector2 At, float R)[] Bargain = [(new(-2.85f, 1.75f), .28f), (new(-.42f, 4.05f), .50f), (new(1.60f, 4.25f), .30f), (new(-.62f, .62f), .15f), (new(1.75f, 1.55f), .24f)], Procession = [(new(-2.80f, 4.30f), .50f), (new(.62f, 4.10f), .55f), (new(.72f, 1.62f), .17f), (new(-1.95f, .30f), .16f), (new(1.72f, 2.0f), .20f)];
}
