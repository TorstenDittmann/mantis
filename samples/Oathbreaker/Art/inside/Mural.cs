using System.Numerics;
using static System.MathF;
using MantisProject;
using static Shape;

/// <summary>
/// The wall paintings on the stairs to the great hall, as a painter of the fifteenth century would have laid them on wet lime: flat earth colors, dark
/// outlines, a little gold. Both climb from left to right with the steps. The left wall tells how the lord took death prisoner. On the right wall
/// his knights go up to drink, and one goes down into the snow. Somebody has scratched out the faces of all who drank.
/// Color is stored as in a picture. Alpha is one half on paint, more on gold, and less where a blade has gone into the plaster.
/// </summary>
static class Mural
{
    const float Tall = ChapelPlan.PaintTall;
    static float Stair(float x) => ChapelPlan.Climb(x);

    static readonly Vector3 Ink = new(.020f, .014f, .012f), Lime = new(.60f, .54f, .43f), Blue = new(.028f, .070f, .125f), Night = new(.012f, .026f, .050f), Red = new(.250f, .036f, .020f), Rust = new(.260f, .092f, .040f), Ochre = new(.430f, .245f, .070f), Earth = new(.095f, .120f, .058f), Moss = new(.050f, .070f, .034f), Mail = new(.165f, .185f, .205f), Steel = new(.330f, .350f, .360f), Bone = new(.640f, .560f, .400f), Leaf = new(.560f, .345f, .095f), Black = new(.026f, .022f, .024f), Snow = new(.560f, .570f, .560f);

    // ---- the brush
    /// <summary>One point of the wall while it is being painted: later strokes cover earlier ones.</summary>
    ref struct Brush(Vector2 at)
    {
        public readonly Vector2 At = at; public Vector3 Color; public float Gold, Cut; Vector2 _from; float _size = 1, _side = 1, _slope;
        /// <summary>The point as the figure that is being painted sees it: it looks along +X, stands at zero and is as tall as a man.</summary>
        public Vector2 Q;
        /// <summary>Begin a figure. False when it cannot reach this point.</summary>
        public bool Begin(Vector2 from, float size, float side = 1, float reach = 1.3f, float tall = 2.3f, float slope = 0)
        {
            (_from, _size, _side, _slope) = (from, size, side, slope); Q = (At - from) / size; Q.X *= side; if (Abs(Q.X) > reach || Q.Y < -1.4f || Q.Y > tall) return false;
            Q.Y -= slope * side * Q.X * Math.Clamp(1 - Q.Y / .95f, 0, 1); return true;
        }
        public void Lay(float d, Vector3 color, float gold = 0, float strength = 1) { float a = strength * Smooth(.0015f, -.0015f, d * _size); Color = Vector3.Lerp(Color, color, a); Gold = float.Lerp(Gold, gold, a); }
        /// <summary>A shape with a dark outline, darker toward its edge so that it looks round.</summary>
        public void Fill(float d, Vector3 color, float ink = .0065f, float round = .055f, float gold = 0) { Lay(d - ink, Ink); Lay(d, color * (.58f + .50f * Smooth(0, -round, d)), gold); }
        public void Line(float d, float width, Vector3 color, float strength = 1, float gold = 0) => Lay(d - width, color, gold, strength);
        public void Whole() { (_from, _size, _side, _slope) = (default, 1, 1, 0); Q = At; }
    }
    static float Length(float x, float y) => Sqrt(x * x + y * y);
    static float Limb(Vector2 p, Vector2 a, Vector2 b, float ra, float rb) { var d = b - a; float t = Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1); return Vector2.Distance(p, a + t * d) - ra - (rb - ra) * t; }
    static float Curve(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float d = 99; var last = a; for (int i = 1; i <= 9; i++) { float t = i / 9f; var next = Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t); d = Min(d, Segment(p, last, next)); last = next; } return d; }
    /// <summary>A closed outline that swings smoothly through its points.</summary>
    static Vector2[] Swing(params Vector2[] p)
    {
        var made = new List<Vector2>(); for (int i = 0; i < p.Length; i++)
        {
            Vector2 a = p[(i + p.Length - 1) % p.Length], b = p[i], c = p[(i + 1) % p.Length], d = p[(i + 2) % p.Length];
            for (int k = 0; k < 4; k++) { float t = k / 4f; made.Add(Vector2.Lerp(Vector2.Lerp(b, c, t), .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t), .75f)); }
        }
        return [.. made];
    }

    // ---- people
    record Pose(Vector2 Hip, Vector2 Chest, Vector2 Head, Vector2 KneeN, Vector2 FootN, Vector2 KneeF, Vector2 FootF, Vector2 ElbowN, Vector2 HandN, Vector2 ElbowF, Vector2 HandF, Vector2[] Skirt, Vector2[] Cloak, Vector2[] Coat);
    static readonly Vector2[] Upright = Swing(new(-.150f, .93f), new(-.165f, 1.20f), new(-.150f, 1.39f), new(-.05f, 1.45f), new(.10f, 1.43f), new(.170f, 1.33f), new(.165f, 1.14f), new(.135f, .93f));
    static readonly Pose Walks = new(new(0, .88f), new(.01f, 1.36f), new(.045f, 1.575f), new(.17f, .50f), new(.20f, .05f), new(-.08f, .47f), new(-.31f, .09f), new(.03f, 1.06f), new(.31f, 1.05f), new(.16f, 1.10f), new(.38f, 1.17f),
        Swing(new(-.150f, .97f), new(.140f, .97f), new(.205f, .72f), new(.300f, .50f), new(.12f, .455f), new(-.02f, .485f), new(-.15f, .440f), new(-.330f, .475f), new(-.215f, .74f)), Swing(new(-.02f, 1.45f), new(-.13f, 1.40f), new(-.24f, 1.12f), new(-.36f, .70f), new(-.56f, .20f), new(-.42f, .12f), new(-.28f, .17f), new(-.14f, .12f), new(-.10f, .60f), new(-.06f, 1.10f)), Upright);
    static readonly Pose Stands = Walks with { KneeN = new(.10f, .48f), FootN = new(.09f, .05f), KneeF = new(-.05f, .48f), FootF = new(-.10f, .05f), ElbowN = new(.06f, 1.08f), HandN = new(.27f, 1.24f), HandF = new(.30f, 1.27f) };
    static readonly Pose Kneels = new(new(-.05f, .50f), new(.01f, .96f), new(.055f, 1.175f), new(.31f, .49f), new(.27f, .05f), new(.02f, .07f), new(-.38f, .07f), new(.11f, .72f), new(.38f, .84f), new(.20f, .76f), new(.40f, .90f),
        Swing(new(-.185f, .57f), new(.115f, .59f), new(.36f, .53f), new(.385f, .40f), new(.20f, .30f), new(.13f, .03f), new(-.13f, .02f), new(-.23f, .25f)), Swing(new(-.02f, 1.06f), new(-.13f, 1.01f), new(-.26f, .74f), new(-.42f, .38f), new(-.68f, .03f), new(-.40f, .0f), new(-.16f, .02f), new(-.12f, .40f), new(-.06f, .80f)), [.. Upright.Select(p => p - new Vector2(0, .40f))]);

    enum Gear { None, Sword, Cup, Shoulder, Lantern }

    /// <summary>A knight of the house in mail, coat and cloak.</summary>
    static void Knight(ref Brush b, Pose o, Vector3 coat, Vector3 cloak, Gear gear, float pale = 0, bool rose = true)
    {
        var q = b.Q; Vector3 mail = Vector3.Lerp(Mail, Lime * .55f, pale * .5f); coat = Vector3.Lerp(coat, Lime * .62f, pale); cloak = Vector3.Lerp(cloak, Lime * .42f, pale);
        void Chain(ref Brush b, float d) { b.Fill(d, mail); if (d > 0) return; float row = Floor(q.Y / .017f), x = q.X / .019f + ((int)row & 1) * .5f; x -= Floor(x) + .5f; float y = q.Y / .017f - row - .35f; b.Line(Abs(Length(x * .019f, y * .017f) - .0075f), .0010f, Ink, .55f); }
        b.Fill(Polygon(q, o.Cloak) - .008f, cloak, round: .10f); { var top = o.Chest + new Vector2(-.12f, .02f); var foot = o.Cloak[16]; for (int i = 0; i < 4; i++) { var to = foot + new Vector2(.09f * i, -.03f); if (Polygon(q, o.Cloak) < -.004f) b.Line(Curve(q, top + new Vector2(.02f * i, -.10f), new((top.X + to.X) / 2 - .06f + .03f * i, (top.Y + to.Y) / 2 - .05f), to), .0032f, Ink, .6f); } }
        // The far leg and arm, then the near leg.
        Chain(ref b, Min(Limb(q, o.Hip + new Vector2(-.03f, 0), o.KneeF, .085f, .055f), Limb(q, o.KneeF, o.FootF, .055f, .036f))); b.Fill(Limb(q, o.FootF + new Vector2(-.01f, -.012f), o.FootF + new Vector2(.12f, -.035f), .034f, .012f), mail * .8f);
        Chain(ref b, Limb(q, o.Chest + new Vector2(.09f, -.04f), o.ElbowF, .055f, .046f)); Chain(ref b, Limb(q, o.ElbowF, o.HandF, .046f, .032f)); b.Fill(Vector2.Distance(q, o.HandF) - .036f, Steel * .8f);
        Chain(ref b, Min(Limb(q, o.Hip + new Vector2(.03f, 0), o.KneeN, .090f, .060f), Limb(q, o.KneeN, o.FootN, .060f, .038f))); b.Fill(Limb(q, o.FootN + new Vector2(-.01f, -.012f), o.FootN + new Vector2(.14f, -.035f), .036f, .012f), mail * .8f); b.Fill(Length((q.X - o.KneeN.X - .015f), (q.Y - o.KneeN.Y) * .85f) - .058f, Steel);
        // The coat: a skirt with deep folds, a body, a belt.
        float skirt = Polygon(q, o.Skirt) - .008f; b.Fill(skirt, coat, round: .08f); if (skirt < -.004f) for (int i = 0; i < 5; i++) { var hem = o.Skirt[12 + 4 * Math.Min(i, 4)]; var from = o.Hip + new Vector2(.09f - .045f * i, .07f); b.Line(Curve(q, from, Vector2.Lerp(from, hem, .5f) + new Vector2(.02f, 0), hem), .0034f, Ink, .65f); }
        if (skirt < 0) b.Line(Abs(skirt + .020f), .0045f, Leaf, 1 - pale, 1); float body = Polygon(q, o.Coat) - .006f; b.Fill(body, coat, round: .09f);
        if (rose && body < 0) { var c = o.Chest + new Vector2(.035f, -.16f); b.Line(Weave.Rose(q - c, .070f), .004f, Ink, .8f); b.Lay(Weave.Rose(q - c, .070f), Vector3.Lerp(Lime, coat, pale * .7f)); b.Lay(Vector2.Distance(q, c) - .018f, Leaf, 1 - pale); }
        b.Fill(Limb(q, o.Hip + new Vector2(-.13f, .055f), o.Hip + new Vector2(.125f, .045f), .020f, .020f), Rust * .5f, .004f, .02f); b.Lay(Vector2.Distance(q, o.Hip + new Vector2(.05f, .05f)) - .020f, Leaf, 1);
        if (gear != Gear.Sword) { var grip = o.Hip + new Vector2(.02f, .12f); var way = Vector2.Normalize(new Vector2(-.62f, -.78f)); var side = new Vector2(-way.Y, way.X); b.Fill(Limb(q, grip + way * .10f, grip + way * .86f, .022f, .012f), Black * 1.8f, round: .02f); b.Fill(Limb(q, grip + way * .07f + side * .085f, grip + way * .07f - side * .085f, .010f, .010f), Leaf, .004f, .01f, 1); b.Fill(Limb(q, grip, grip - way * .10f, .011f, .011f), Rust * .6f, .004f, .01f); b.Fill(Vector2.Distance(q, grip - way * .12f) - .022f, Leaf, .004f, .02f, 1); }
        // Collar of mail and helmet. Where the face was there is a hollow of ink, and later a scar.
        var h = q - o.Head; Chain(ref b, Max(Polygon(h, [new(-.105f, .02f), new(.095f, .02f), new(.140f, -.17f), new(.02f, -.215f), new(-.140f, -.17f)]) - .012f, -9)); float shell = Min(Length(h.X, (h.Y - .035f) * .88f) - .108f, Polygon(h, [new(-.100f, .05f), new(.095f, .05f), new(.015f, .195f), new(-.035f, .195f)]) - .010f); b.Fill(shell, Vector3.Lerp(Steel, Lime * .7f, pale * .6f)); b.Line(Curve(h, new(-.02f, .20f), new(-.05f, .10f), new(-.06f, -.04f)), .0028f, Ink, .7f); b.Line(Abs(shell + .012f), .002f, Lime, .25f);
        b.Fill(Length((h.X - .045f) * 1.15f, h.Y - .000f) - .066f, Lime * .75f, .008f, .03f); 
        switch (gear)
        {
            case Gear.Sword: // Held up by its blade, as one holds a cross.
                var s = q - o.HandN; b.Fill(Polygon(s, [new(-.020f, -.62f), new(.020f, -.62f), new(.026f, .02f), new(-.026f, .02f)]), Steel * 1.2f, .005f, .012f); b.Line(Segment(s, new(0, -.5f), new(0, .02f)), .003f, Ink, .6f); b.Fill(Limb(s, new(-.13f, .03f), new(.13f, .03f), .013f, .013f), Leaf, .005f, .01f, 1); b.Fill(Limb(s, new(0, .04f), new(0, .19f), .012f, .012f), Rust * .6f, .004f, .01f); b.Fill(Vector2.Distance(s, new(0, .215f)) - .028f, Leaf, .005f, .02f, 1); break;
            case Gear.Cup: Cup(ref b, q - o.HandN - new Vector2(.02f, .03f)); break;
            case Gear.Lantern: var l = q - o.HandN; b.Line(Segment(l, default, new(0, -.10f)), .004f, Ink); b.Lay(Length(l.X, l.Y + .19f) - .20f, Ochre, 0, .30f * Smooth(.20f, .05f, Length(l.X, l.Y + .19f))); b.Fill(Box(l + new Vector2(0, .18f), new(.045f, .070f), .01f), Leaf * 1.3f, .006f, .02f, .4f); b.Line(Abs(l.X), .004f, Ink, l.Y is < -.12f and > -.25f ? 1 : 0); b.Fill(Polygon(l, [new(-.060f, -.115f), new(.060f, -.115f), new(0, -.075f)]), Black, .004f); break;
        }
        // The near arm lies over everything.
        var hand = gear == Gear.Shoulder ? o.HandN + new Vector2(.14f, .22f) : o.HandN; var elbow = gear == Gear.Shoulder ? new Vector2(.16f, 1.12f) : o.ElbowN; Chain(ref b, Limb(q, o.Chest + new Vector2(-.02f, -.04f), elbow, .066f, .052f)); Chain(ref b, Limb(q, elbow, hand, .052f, .034f)); b.Fill(Vector2.Distance(q, o.Chest + new Vector2(-.02f, -.02f)) - .072f, Steel); b.Fill(Vector2.Distance(q, elbow) - .046f, Steel); b.Fill(Limb(q, hand, hand + Vector2.Normalize(hand - elbow) * .035f, .036f, .024f), Steel * .9f);
    }
    static void Cup(ref Brush b, Vector2 q)
    {
        float bowl = Max(Length(q.X, (q.Y - .115f) * .95f) - .072f, q.Y - .115f); b.Fill(Min(bowl, Min(Box(q - new Vector2(0, .03f), new(.010f, .040f)), Polygon(q, [new(-.055f, -.030f), new(.055f, -.030f), new(.012f, .010f), new(-.012f, .010f)]))), Leaf, .006f, .02f, 1); b.Lay(Length(q.X, (q.Y - .117f) * 3.6f) - .066f, Red * .9f); b.Lay(Length(q.X, q.Y - .025f) - .017f, Red, 0);
    }
    /// <summary>A few blades have gone over a face, back and forth, until nothing of it was left.</summary>
    static void Scar(ref Brush b, Vector2 at, float r, uint seed)
    {
        var q = b.At - at; if (q.Length() > r * 3) return; float d = q.Length() - r * .62f + r * .55f * Noise(new(q * 24, seed), seed) + r * .25f * Noise(new(q * 90, seed), seed + 1);
        for (int i = 0; i < 9; i++) { float a = -.75f + 1.5f * Hash(i, 1, 0, seed) + (i % 4 == 3 ? 1.5f : 0), l = r * (.9f + 1.3f * Hash(i, 2, 0, seed)); var way = new Vector2(Cos(a), Sin(a)); var c = r * .75f * new Vector2(Hash(i, 3, 0, seed) - .5f, 1.6f * (Hash(i, 4, 0, seed) - .5f)); float t = Math.Clamp(Vector2.Dot(q - c, way) / l, -1, 1); d = Min(d, Vector2.Distance(q, c + way * t * l) - .0052f * Sqrt(1 - .94f * t * t)); }
        float cut = Smooth(.0018f, -.0018f, d); b.Color = Vector3.Lerp(b.Color, new Vector3(.47f, .415f, .325f) * (.80f + .35f * Hash((int)(b.At.X * 300), (int)(b.At.Y * 300), 0, seed) * .4f + .10f * Smooth(0, -.02f, d)), cut); b.Gold *= 1 - cut; b.Cut = Max(b.Cut, cut);
    }

    static readonly Vector2[] Gown = Swing(new(-.16f, 1.38f), new(-.04f, 1.45f), new(.10f, 1.43f), new(.17f, 1.32f), new(.15f, 1.0f), new(.20f, .60f), new(.31f, .03f), new(.10f, .0f), new(-.12f, .02f), new(-.36f, .0f), new(-.26f, .55f), new(-.17f, 1.0f)), Mantle = Swing(new(.02f, 1.47f), new(-.16f, 1.44f), new(-.27f, 1.20f), new(-.36f, .75f), new(-.50f, .30f), new(-.80f, .02f), new(-.52f, -.01f), new(-.26f, .02f), new(-.17f, .40f), new(-.10f, .90f), new(-.06f, 1.20f));
    /// <summary>The lord, in black under his red cloak. His face was laid in silver, and silver turns black.</summary>
    static void Lord(ref Brush b, Vector2 hand, bool cup)
    {
        var q = b.Q; float mantle = Polygon(q, Mantle) - .008f; b.Fill(mantle, Red, round: .12f); if (mantle < 0) { for (int i = 0; i < 5; i++) b.Line(Curve(q, new(-.13f + .015f * i, 1.36f), new(-.30f + .05f * i, .70f), new(-.68f + .10f * i, .03f)), .0036f, Ink, .6f); b.Line(Abs(mantle + .026f), .008f, Leaf, 1, 1); }
        b.Fill(Limb(q, new(.07f, 1.32f), new(.17f, 1.10f), .058f, .062f), Black * 1.5f); b.Fill(Limb(q, new(.17f, 1.10f), hand + new Vector2(.02f, -.05f), .060f, .040f), Black * 1.5f);
        float gown = Polygon(q, Gown) - .006f; b.Fill(gown, Black * 2.1f, round: .10f); if (gown < 0)
        {
            var c = q; float row = Floor(c.Y / .15f), x = c.X / .13f + ((int)row & 1) * .5f; x -= Floor(x) + .5f; b.Lay(Weave.Rose(new(x * .13f, c.Y - (row + .5f) * .15f), .026f), Leaf * .7f, .8f); for (int i = 0; i < 4; i++) b.Line(Curve(q, new(-.08f + .055f * i, 1.0f), new(-.13f + .09f * i, .55f), new(-.24f + .15f * i, .03f)), .0040f, Ink, .8f); b.Line(Abs(gown + .024f), .009f, Leaf, q.Y < .35f ? 1 : 0, 1);
            b.Line(Abs(Curve(q, new(-.12f, 1.38f), new(.03f, 1.12f), new(.14f, 1.38f)) - .018f), .0045f, Leaf, 1, 1); b.Lay(Length(q.X - .03f, q.Y - 1.20f) - .030f, Leaf, 1); b.Lay(Length(q.X - .03f, q.Y - 1.20f) - .015f, Red);
        }
        b.Fill(Limb(q, new(.15f, .965f), new(-.15f, .975f), .016f, .016f), Leaf, .004f, .02f, 1); Crowned(ref b, q - new Vector2(.035f, 1.575f), 1);
        // The sleeve hangs wide from the near arm.
        var elbow = new Vector2(.10f, 1.07f); b.Fill(Min(Limb(q, new(-.03f, 1.33f), elbow, .072f, .070f), Polygon(q, [elbow + new Vector2(-.06f, .03f), hand + new Vector2(-.05f, .05f), hand + new Vector2(-.02f, -.09f), hand + new Vector2(-.10f, -.36f), elbow + new Vector2(-.02f, -.16f)]) - .012f), Black * 1.9f, round: .06f); b.Line(Segment(q, hand + new Vector2(-.035f, .05f), hand + new Vector2(-.09f, -.35f)), .008f, Leaf, 1, 1); if (cup) Cup(ref b, q - hand - new Vector2(.03f, .02f)); b.Fill(Limb(q, hand, hand + new Vector2(.055f, .02f), .026f, .016f), Lime * .8f, .005f, .02f);
    }
    static void Crowned(ref Brush b, Vector2 h, float side)
    {
        // Long black hair, the tarnished face, and a crown like a thorn hedge.
        b.Fill(Polygon(h, [new(-.10f, .08f), new(.10f, .08f), new(.115f * side, -.05f), new(.10f, -.17f), new(-.02f, -.13f), new(-.14f, -.24f), new(-.145f, -.04f)]) - .018f, Black, .005f); b.Fill(Length((h.X - .02f * side) * 1.22f, h.Y - .01f) - .093f, new(.050f, .052f, .060f), .006f, .03f, .35f); b.Lay(Polygon(h, [new(-.02f, -.055f), new(.075f, -.055f), new(.045f, -.17f)]) - .006f, Black);
        foreach (float x in (float[])[-.012f, .052f]) b.Lay(Length((h.X - x) * .7f, h.Y - .012f) - .0075f, Red * 1.6f);
        float crown = Box(h - new Vector2(0, .105f), new(.112f, .022f), .006f); for (int i = -2; i <= 2; i++) { float x = i * .052f, t = i % 2 == 0 ? .175f : .11f; crown = Min(crown, Polygon(h, [new(x - .022f, .115f), new(x + .022f, .115f), new(x + i * .008f, .115f + t)])); } b.Fill(crown, Leaf, .006f, .02f, 1); for (int i = -1; i <= 1; i++) b.Lay(Vector2.Distance(h, new(i * .07f, .105f)) - .011f, i == 0 ? Red : Blue * 2);
    }

    /// <summary>The lord on his throne, seen from the front, with a cup in one hand and death's chain in the other.</summary>
    static void Throned(ref Brush b)
    {
        var q = b.Q; float x = Abs(q.X); float back = Min(Box(q - new Vector2(0, .95f), new(.36f, .95f)), Polygon(new(x, q.Y), [new(0, 1.85f), new(.36f, 1.85f), new(0, 2.26f)])); foreach (float at in (float[])[.36f, .18f]) back = Min(back, Polygon(new(x, q.Y), [new(at - .035f, 1.70f), new(at + .035f, 1.70f), new(at, at > .3f ? 2.12f : 2.28f)])); b.Fill(back, Rust * .75f, round: .05f);
        if (back < -.02f) { b.Line(Abs(back + .045f), .006f, Leaf, 1, 1); float gx = q.X / .15f, gy = q.Y / .22f; gx -= Floor(gx) + .5f; gy -= Floor(gy) + .5f; b.Lay(Weave.Rose(new(gx * .15f, gy * .22f), .030f), Red * .6f); }
        b.Fill(Box(new Vector2(x, q.Y) - new Vector2(.40f, .42f), new(.060f, .42f), .01f), Rust); b.Fill(Vector2.Distance(new(x, q.Y), new(.40f, .88f)) - .055f, Leaf, .006f, .03f, 1); b.Fill(Box(q - new Vector2(0, .02f), new(.52f, .05f), .01f), Rust * .8f);
        // Cloak, gown, and the lap where the folds break over the knees.
        b.Fill(Polygon(new(x, q.Y), Seat) - .008f, Red, round: .10f); float gown = Polygon(new(x, q.Y), Lap) - .006f; b.Fill(gown, Black * 2.1f, round: .08f); if (gown < 0) { b.Line(Abs(gown + .022f), .007f, Leaf, q.Y < .55f ? 1 : 0, 1); for (int i = 0; i < 3; i++) b.Line(Curve(new(x, q.Y), new(.22f - .06f * i, .62f), new(.20f - .08f * i, .35f), new(.25f - .09f * i, .08f)), .0040f, Ink, .8f); b.Line(Curve(new(x, q.Y), new(0, .60f), new(.13f, .56f), new(.24f, .66f)), .0045f, Ink, .8f); b.Line(Abs(Curve(new(x, q.Y), new(0, 1.05f), new(.06f, 1.15f), new(.13f, 1.33f)) - .014f), .0045f, Leaf, 1, 1); float row = Floor(q.Y / .15f), u = q.X / .13f + ((int)row & 1) * .5f; u -= Floor(u) + .5f; b.Lay(Weave.Rose(new(u * .13f, q.Y - (row + .5f) * .15f), .026f), Leaf * .7f, .8f); }
        b.Fill(Limb(new(x, q.Y), new(.20f, 1.25f), new(.33f, 1.00f), .065f, .062f), Black * 1.9f); b.Fill(Limb(q, new(.33f, 1.0f), new(.37f, 1.14f), .060f, .042f), Black * 1.9f); b.Fill(Limb(q, new(-.33f, 1.0f), new(-.40f, .93f), .060f, .040f), Black * 1.9f);
        b.Fill(Limb(q, new(.37f, 1.15f), new(.375f, 1.20f), .026f, .022f), Lime * .8f, .005f, .02f); Cup(ref b, q - new Vector2(.38f, 1.24f)); b.Fill(Vector2.Distance(q, new(-.41f, .91f)) - .032f, Lime * .8f, .005f, .02f); Crowned(ref b, q - new Vector2(0, 1.52f), 0);
    }
    static readonly Vector2[] Seat = Swing(new(0, 1.42f), new(.20f, 1.37f), new(.31f, 1.10f), new(.36f, .70f), new(.40f, .30f), new(.50f, .07f), new(.20f, .06f), new(0, .06f)), Lap = Swing(new(0, 1.40f), new(.12f, 1.38f), new(.21f, 1.26f), new(.17f, .95f), new(.27f, .70f), new(.27f, .40f), new(.32f, .07f), new(.10f, .05f), new(0, .06f));

    // ---- death
    record Bones(Vector2 Hip, Vector2 Chest, Vector2 Head, Vector2 KneeN, Vector2 FootN, Vector2 KneeF, Vector2 FootF, Vector2 ElbowN, Vector2 HandN, Vector2 ElbowF, Vector2 HandF, float Tilt);
    static readonly Bones Strides = new(new(0, .86f), new(.05f, 1.30f), new(.10f, 1.52f), new(.22f, .52f), new(.20f, .06f), new(-.06f, .46f), new(-.34f, .10f), new(.20f, 1.08f), new(.40f, 1.24f), new(-.16f, 1.10f), new(-.34f, 1.24f), 0),
        Crouched = new(new(-.10f, .22f), new(.12f, .56f), new(.27f, .70f), new(.22f, .42f), new(.20f, .05f), new(.12f, .38f), new(.05f, .05f), new(.30f, .38f), new(.44f, .08f), new(.02f, .32f), new(-.02f, .05f), -.35f),
        Weeps = new(new(0, .40f), new(.10f, .80f), new(.21f, .98f), new(.36f, .46f), new(.32f, .05f), new(.27f, .42f), new(.20f, .05f), new(.34f, .62f), new(.24f, .89f), new(.10f, .55f), new(.40f, .44f), -.45f);
    /// <summary>Death is the only one on this wall who still has a face.</summary>
    static void Death(ref Brush b, Bones o, float shroud = 1)
    {
        var q = b.Q; void Bar(ref Brush b, Vector2 a, Vector2 c, float r = .014f) => b.Fill(Min(Limb(q, a, c, r, r), Min(Vector2.Distance(q, a) - r * 1.75f, Vector2.Distance(q, c) - r * 1.65f)), Bone, .006f, .02f);
        void Hand(ref Brush b, Vector2 at, Vector2 from) { var w = Vector2.Normalize(at - from); var s = new Vector2(-w.Y, w.X); float d = 9; for (int i = -1; i <= 2; i++) d = Min(d, Limb(q, at, at + w * .085f + s * .024f * i, .009f, .006f)); b.Fill(d, Bone, .005f, .01f); }
        void Foot(ref Brush b, Vector2 at) { float d = 9; for (int i = 0; i < 3; i++) d = Min(d, Limb(q, at + new Vector2(-.02f, -.02f), at + new Vector2(.12f - .012f * i, -.030f + .014f * i), .012f, .006f)); b.Fill(d, Bone, .005f, .01f); }
        var spine = o.Chest - o.Hip; if (shroud > 0) { var back = o.Chest + new Vector2(-.05f, .09f); b.Fill(Polygon(q, [back + new Vector2(.10f, .02f), back + new Vector2(-.05f, .01f), o.Hip + new Vector2(-.22f, .10f), o.Hip + new Vector2(-.38f, -.32f * shroud), o.Hip + new Vector2(-.30f, -.26f * shroud), o.Hip + new Vector2(-.26f, -.44f * shroud), o.Hip + new Vector2(-.18f, -.30f * shroud), o.Hip + new Vector2(-.12f, -.40f * shroud), o.Hip + new Vector2(-.04f, .10f)]) - .014f, Moss * 1.4f, round: .06f); }
        Bar(ref b, o.Hip + new Vector2(-.03f, -.02f), o.KneeF); Bar(ref b, o.KneeF, o.FootF); Foot(ref b, o.FootF); Bar(ref b, o.Chest + new Vector2(.05f, .06f), o.ElbowF, .012f); Bar(ref b, o.ElbowF, o.HandF, .011f); Hand(ref b, o.HandF, o.ElbowF);
        // Spine, hips, and the basket of the ribs with darkness between them.
        var up = Vector2.Normalize(spine); var fore = new Vector2(up.Y, -up.X); var r = new Vector2(Vector2.Dot(q - o.Hip, fore), Vector2.Dot(q - o.Hip, up)); float tall = spine.Length(); b.Fill(Length((r.X - .035f) / .095f, (r.Y - tall * .80f) / .185f) * .11f - .105f, Ink, .004f); for (float y = 0; y < tall + .12f; y += .034f) b.Fill(Box(r - new Vector2(-.045f + .03f * Sin(y * 6), y), new(.017f, .011f), .005f), Bone, .004f, .012f);
        for (int i = 0; i < 6; i++) { float y = tall + .070f - .050f * i, w = .115f - .010f * Abs(i - 2.5f); b.Fill(Curve(r, new(-.040f, y), new(.02f + w * .6f, y + .035f), new(.030f + w * .75f, y - .045f)) - .0085f, Bone, .0045f, .008f); } b.Fill(Limb(r, new(.105f, tall + .04f), new(.095f, tall - .12f), .010f, .008f), Bone, .004f, .01f);
        float hips = Length((r.X - .005f) / 1.35f, r.Y - .005f) - .075f; b.Fill(Max(hips, -(Length((r.X - .02f) / 1.1f, r.Y + .015f) - .034f)), Bone, .006f, .03f);
        Bar(ref b, o.Hip + new Vector2(.04f, -.01f), o.KneeN); Bar(ref b, o.KneeN, o.FootN); Foot(ref b, o.FootN); Bar(ref b, o.Chest + new Vector2(-.02f, .06f), o.ElbowN, .013f); Bar(ref b, o.ElbowN, o.HandN, .012f); Hand(ref b, o.HandN, o.ElbowN);
        // The skull looks out at you.
        var h = Turn(q - o.Head, o.Tilt); b.Fill(Min(Length(h.X * 1.02f, h.Y - .035f) - .098f, Box(h - new Vector2(.018f, -.065f), new(.052f, .045f), .022f)), Bone * 1.08f, .007f, .035f); foreach (float x in (float[])[-.022f, .058f]) b.Lay(Length(h.X - x, (h.Y - .008f) * .92f) - .0255f, Ink); b.Lay(Polygon(h, [new(.006f, -.045f), new(.032f, -.045f), new(.020f, -.015f)]) - .003f, Ink); b.Line(Segment(h, new(-.028f, -.072f), new(.062f, -.072f)), .003f, Ink); for (int i = 0; i < 6; i++) b.Line(Segment(h, new(-.024f + .0165f * i, -.060f), new(-.024f + .0165f * i, -.086f)), .0018f, Ink, .9f);
    }
    static void Scythe(ref Brush b, Vector2 low, Vector2 high, bool broken)
    {
        var q = b.Q; var way = Vector2.Normalize(high - low); var side = new Vector2(way.Y, -way.X); float pole = Limb(q, low, high, .014f, .013f); if (broken) { var m = Vector2.Lerp(low, high, .52f); pole = Max(pole, .02f - Abs(Vector2.Dot(q - m, way) + .5f * Vector2.Dot(q - m, side))); } b.Fill(pole, Rust * .8f, .005f, .012f);
        var c = q - high; var l = new Vector2(Vector2.Dot(c, side), Vector2.Dot(c, way)); float blade = Max(Length(l.X - .22f, l.Y + .42f) - .47f, -(Length(l.X - .28f, l.Y + .50f) - .505f)); blade = Max(blade, -l.X - .02f); b.Fill(blade, Steel * 1.15f, .006f, .03f);
    }
    /// <summary>A chain that hangs between two places.</summary>
    static void Chain(ref Brush b, Vector2 from, Vector2 to, float sag)
    {
        var q = b.Q; var c = (from + to) / 2 - new Vector2(0, sag * 2); float best = 99, along = 0, run = 0; var last = from; for (int i = 1; i <= 20; i++) { float t = i / 20f; var next = Vector2.Lerp(Vector2.Lerp(from, c, t), Vector2.Lerp(c, to, t), t); var d = next - last; float u = Math.Clamp(Vector2.Dot(q - last, d) / d.LengthSquared(), 0, 1), off = Vector2.Distance(q, last + u * d); if (off < best) (best, along) = (off, run + u * d.Length()); run += d.Length(); last = next; }
        const float link = .046f; float k = along / link; k -= Floor(k) + .5f; b.Line(Abs(Length(Max(Abs(k * link) - .013f, 0), best) - .015f), .009f, Ink); b.Line(Abs(Length(Max(Abs(k * link) - .013f, 0), best) - .015f), .0048f, Steel);
    }

    // ---- the world around them
    static readonly (Vector2 A, Vector2 B, float Ra, float Rb)[] Boughs = Grow();
    static (Vector2, Vector2, float, float)[] Grow()
    {
        var made = new List<(Vector2, Vector2, float, float)>(); void Go(Vector2 at, float a, float l, float r, int left, int seed)
        {
            var to = at + l * new Vector2(Sin(a), Cos(a)); made.Add((at, to, r, r * .68f)); if (left == 0) return; for (int i = 0; i < (left > 2 ? 2 : 3); i++) Go(to, a + (i == 0 ? -1 : i == 1 ? 1 : .1f) * (.35f + .45f * Hash(seed, i, 1)) + .12f, l * (.62f + .22f * Hash(seed, i, 2)), r * .66f, left - 1, seed * 3 + i + 1);
        }
        Go(default, .10f, .46f, .050f, 5, 1); return [.. made];
    }
    static void Tree(ref Brush b, bool snow) { var q = b.Q; if (Abs(q.X) > 1.1f || q.Y > 1.75f) return; float d = 9, top = 9; foreach (var (p, s, ra, rb) in Boughs) { d = Min(d, Limb(q, p, s, ra, rb)); if (snow) top = Min(top, Limb(q - new Vector2(-.004f, ra * .8f), p, s, ra * .45f, rb * .45f)); } b.Fill(d, Rust * .28f, .002f, .03f); if (snow) b.Lay(top, Snow); }
    static readonly (float X, float Base, float Wide, float High)[] Towers = [(-.02f, .30f, .085f, 1.02f), (-.22f, .22f, .060f, .66f), (.17f, .24f, .065f, .78f), (.34f, .10f, .055f, .46f), (-.40f, .06f, .050f, .44f), (.075f, .30f, .035f, .92f), (-.12f, .28f, .035f, .84f)];
    /// <summary>The castle on its needle of rock.</summary>
    static void Castle(ref Brush b)
    {
        var q = b.Q; if (Abs(q.X) > 1.3f || q.Y > 1.6f) return; float rock = Polygon(q, [new(-1.10f, -1.30f), new(-.80f, -.42f), new(-.52f, -.02f), new(-.42f, .06f), new(-.30f, .20f), new(-.12f, .30f), new(.12f, .30f), new(.24f, .22f), new(.36f, .10f), new(.50f, .02f), new(.72f, -.40f), new(.98f, -1.30f)]) + .035f * Noise(new(q * 7, 1), 5); b.Fill(rock, Vector3.Lerp(Moss * .75f, new(.150f, .140f, .100f), Smooth(-.25f, -1.0f, q.Y)), .006f, .2f); if (rock < 0) b.Line(Abs(Noise(new(q.X * 9 + q.Y * 3, q.Y * 2.5f, 3), 6)) * .05f, .003f, Ink, .5f);
        float d = Box(q - new Vector2(-.02f, .34f), new(.30f, .16f)); foreach (var t in Towers) { d = Min(d, Box(q - new Vector2(t.X, (t.Base + t.High) / 2), new(t.Wide, (t.High - t.Base) / 2))); d = Min(d, Polygon(q, [new(t.X - t.Wide * 1.35f, t.High), new(t.X + t.Wide * 1.35f, t.High), new(t.X, t.High + t.Wide * 4.2f)])); } b.Fill(d, Black * 1.25f, .004f, .05f);
        foreach (var t in Towers) for (float y = t.High - .06f; y > t.Base + .05f; y -= .13f) b.Lay(Max(Abs(q.X - t.X) - .009f, Abs(q.Y - y) - .020f), Hash((int)(y * 100), (int)(t.X * 100)) > .45f ? Ochre * 1.2f : Black * .6f, .3f);
    }
    static void Bat(ref Brush b, Vector2 at, float size, float tilt) { b.Whole(); var q = Turn(b.At - at, tilt) / size; if (q.Length() > 1.3f) return; float x = Abs(q.X), top = .22f * Sin(Min(x, 1) * PI * .9f), low = top - .30f * (1 - x) - .06f * Abs(Sin(x * 9.4f)); b.Lay(Max(Max(q.Y - top, low - q.Y), x - 1) * size, Black); b.Lay((Length(q.X * 1.4f, q.Y + .06f) - .13f) * size, Black); }

    static Brush Wall(Vector2 p, uint seed, bool winter, out float g)
    {
        // Seven metres of sky that pales toward the ground, with stars of gold in rows.
        g = Stair(p.X); float v = p.Y - g; var b = new Brush(p); float high = Smooth(.6f, 3.6f, v), cloud = Cloud(new(p * new Vector2(.9f, 2.1f), 2), 3, seed); b.Color = Vector3.Lerp(winter ? new(.150f, .185f, .195f) : new(.200f, .170f, .120f), Vector3.Lerp(Blue, Night, Smooth(2, 4.3f, v)), Smooth(.05f, .75f, high + .22f * cloud));
        var cell = p / .36f + new Vector2(0, .5f); float row = Floor(cell.Y), sx = cell.X + ((int)row & 1) * .5f; var star = new Vector2(sx - Floor(sx) - .5f, cell.Y - row - .5f) * .36f; { float a = Atan2(star.X, star.Y), l = star.Length(), k = Abs(((a / Tau * 6) % 1 + 1) % 1 - .5f) * 2; b.Lay(l - .010f - .020f * k * k * k, Leaf, 1, Smooth(1.55f, 2.1f, v)); }
        // Hills, one behind the other.
        for (int i = 0; i < 3; i++) { float line = .95f - .24f * i + .12f * Noise(new(p.X * (.7f + .3f * i), i * 5, 0), seed + 3) + .05f * Noise(new(p.X * 2.3f, i * 5, 1), seed + 4); var hill = winter ? Vector3.Lerp(new(.23f, .27f, .28f), Snow * .85f, i / 2f) : Vector3.Lerp(new(.120f, .125f, .085f), Earth, i / 2f); b.Lay(v - line - .006f, Ink); b.Lay(v - line, hill * (.72f + .34f * Smooth(-.35f, 0, v - line))); }
        return b;
    }
    static void Floor_(ref Brush b, float g, uint seed, bool winter)
    {
        // The ground they stand on, with tufts and small flowers, and the painted frames below and above.
        b.Whole(); var p = b.At; float v = p.Y - g, line = .40f + .012f * Noise(new(p.X * 6, 0, 0), seed); b.Lay(v - line - .006f, Ink); b.Lay(v - line, winter ? Snow * .8f : Moss * (.9f + .5f * Smooth(-.1f, 0, v - line))); if (!winter) { float cx = Round(p.X / .115f), off = Hash((int)cx + 90, 1, 0, seed); var f = new Vector2(p.X - (cx + .5f * (off - .5f)) * .115f, v - .28f - .09f * off); b.Line(Segment(f, new(0, -.06f), default), .0025f, Earth * 1.5f); b.Lay(Weave.Rose(f, .016f), off > .5f ? Lime * .8f : Red * 1.2f); }
        float foot = v - .235f; b.Lay(foot - .008f, Ink); b.Lay(foot, Leaf, .9f); b.Lay(foot + .022f, Red * .62f); if (v < .20f) { b.Line(Weave.Bramble(new(p.X * .55f, (v - .118f) * .55f), .40f, .022f) / .55f, .003f, Ink); b.Lay(Weave.Bramble(new(p.X * .55f, (v - .118f) * .55f), .40f, .022f) / .55f, Lime * .85f); } b.Line(Abs(v - .018f), .006f, Leaf, 1, .9f);
        float top = 4.36f - p.Y; b.Lay(top - .245f, Ink); b.Lay(top - .237f, Leaf, .9f); b.Lay(top - .215f, Red * .62f); if (top < .20f) b.Lay(Weave.Bramble(new(p.X * .55f, (top - .118f) * .55f), .40f, .022f) / .55f, Lime * .85f);
        foreach (float side in (float[])[p.X - ChapelPlan.PaintFrom, ChapelPlan.PaintTo - p.X]) { b.Lay(side - .085f, Ink); b.Lay(side - .078f, Leaf, .9f); b.Lay(side - .060f, Red * .62f); }
    }
    static byte[] Paint(int width, int height, Func<Vector2, Brush> draw)
    {
        var pixels = new byte[width * height * 4]; Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2(float.Lerp(ChapelPlan.PaintFrom, ChapelPlan.PaintTo, (x + .5f) / width), (1 - (y + .5f) / height) * Tall); p.Y += Stair(p.X); p += .0045f * new Vector2(Noise(new(p * 7, 1), 91), Noise(new(p * 7, 2), 92)); var b = draw(p); int at = (y * width + x) * 4;
                // Paint on lime is never even: every colour was mixed anew and rubbed on by hand.
                var c = b.Color * (1 + .13f * Noise(new(p * 3.1f, 4), 93) + .08f * Noise(new(p.X * 21, p.Y * 5, 4), 94));
                for (int i = 0; i < 3; i++) { float v = Math.Clamp(i == 0 ? c.X : i == 1 ? c.Y : c.Z, 0, 1); pixels[at + i] = (byte)(255 * (v <= .0031308f ? v * 12.92f : 1.055f * Pow(v, 1 / 2.4f) - .055f) + .5f); }
                pixels[at + 3] = (byte)Math.Clamp(128 + 127 * b.Gold * (1 - b.Cut) - 127 * b.Cut, 1, 255);
            }
        }); return pixels;
    }

    // ---- the two walls
    static Vector2 On(float x, float up = 0) => new(x, Stair(x) + .36f + up);
    const float Slope = .3f;

    /// <summary>The left wall. He swears on the lord's rose. The lord puts death in chains, and death lies under his throne.</summary>
    public static byte[] Bargain() => Paint(2048, 2002, p =>
    {
        var b = Wall(p, 11, false, out float g);
        // Above the oath stands the castle in a burning sky.
        { float d = Vector2.Distance(p, new(-1.95f, 2.95f)); b.Color = Vector3.Lerp(b.Color, Red * .9f, .75f * Smooth(1.25f, .25f, d + .15f * Noise(new(p * 2, 7), 12))); var moon = new Vector2(-1.02f, 3.42f); b.Lay(Vector2.Distance(p, moon) - .235f, Ink); b.Lay(Vector2.Distance(p, moon) - .228f, Lime * 1.05f, .25f); b.Lay(Vector2.Distance(p, moon + new Vector2(.06f, .04f)) - .18f, Lime * .85f, .2f); if (b.Begin(new(-2.02f, 2.10f), 1.08f)) Castle(ref b); foreach (var (x, y, s, t) in ((float, float, float, float)[])[(-.86f, 3.70f, .11f, .2f), (-.52f, 3.46f, .08f, -.3f), (-2.52f, 3.50f, .10f, .3f), (-1.22f, 3.86f, .07f, .1f), (-.30f, 3.78f, .06f, .4f)]) Bat(ref b, new(x, y), s, t); }
        if (b.Begin(On(-1.10f, .30f), .86f, -1)) Tree(ref b, false); if (b.Begin(On(.30f, .30f), .60f)) Tree(ref b, false);
        if (b.Begin(On(-2.30f, -.02f), .92f)) Knight(ref b, Kneels, Red * .9f, Moss, Gear.Sword); if (b.Begin(On(-1.55f), .96f, -1)) Lord(ref b, new(.33f, 1.16f), false); { var r = b.At - On(-1.55f) - .96f * new Vector2(-.40f, 1.31f); b.Whole(); b.Line(Segment(r, default, new(.02f, -.16f)), .005f, Earth * 1.4f); b.Line(Weave.Rose(r, .058f), .005f, Ink); b.Lay(Weave.Rose(r, .058f), Red * 1.7f); b.Lay(r.Length() - .015f, Leaf, 1); }
        // Death came with the siege. The lord takes the chain.
        if (b.Begin(On(-.80f, .02f), .96f, 1, slope: Slope)) { Scythe(ref b, new(-.50f, .30f), new(-.30f, 1.62f), true); Death(ref b, Strides); }
        if (b.Begin(On(-.02f), .98f, -1, slope: Slope)) Lord(ref b, new(.36f, 1.12f), false); if (b.Begin(On(-.80f, .02f), .96f, 1, slope: Slope)) { Chain(ref b, new(.10f, 1.39f), new(.46f, 1.38f), .10f); b.Fill(Abs(Length((b.Q.X - .075f) * .8f, (b.Q.Y - 1.405f) * 2.2f) - .055f) - .012f, Steel * .8f, .005f, .01f); }
        // The last picture is his throne, and what lies chained before it.
        if (b.Begin(On(1.08f, -.02f), .92f)) Throned(ref b); if (b.Begin(On(.46f, -.05f), 1.0f, 1, slope: .15f)) { Death(ref b, Crouched, .4f); Chain(ref b, new(.18f, .62f), new(.245f, .93f), .02f); }
        Floor_(ref b, g, 21, false); Scar(ref b, On(-2.30f, -.02f) + .92f * (Kneels.Head + new Vector2(.04f, .01f)), .095f, 1); return b;
    });

    static readonly float[] File = [-1.42f, -.83f, -.24f, .35f];
    /// <summary>The right wall. Hand on shoulder they climb to him, paler with every step. One has turned around and goes down into the snow.</summary>
    public static byte[] Procession() => Paint(2048, 2002, p =>
    {
        var b = Wall(p, 31, true, out float g); var moon = new Vector2(-.62f, 3.42f); b.Lay(Vector2.Distance(p, moon) - .205f, Ink); b.Lay(Vector2.Distance(p, moon) - .198f, Lime, .25f); b.Lay(Vector2.Distance(p, moon + new Vector2(.08f, .03f)) - .175f, Night * 1.4f);
        if (b.Begin(new(-2.50f, 1.02f), 1.30f)) Tree(ref b, true); if (b.Begin(new(.02f, 2.30f), .60f, -1)) Tree(ref b, true);
        // Death sits on a hill with a broken scythe and has nothing left to do.
        { var hill = p - new Vector2(-1.52f, 1.85f); float d = hill.Y + .34f * hill.X * hill.X - .10f + .03f * Noise(new(p.X * 4, 0, 0), 33); if (hill.X > -1.6f) { b.Lay(d - .006f, Ink); b.Lay(d, Snow * (.42f + .45f * Smooth(-.9f, 0, d))); } if (b.Begin(new(-1.60f, 1.92f), .94f, -1)) { Scythe(ref b, new(-.62f, .02f), new(.05f, .16f), true); Death(ref b, Weeps, .6f); } }
        for (int i = 0; i < File.Length; i++) { float pale = i / 4f; var coat = i switch { 0 => Red, 1 => Ochre * .85f, 2 => Blue * 2.2f, _ => Rust }; var cloak = i switch { 0 => Moss, 1 => Red * .6f, 2 => Rust * .8f, _ => Blue * 1.4f }; if (b.Begin(On(File[i]), .90f, 1, slope: Slope)) Knight(ref b, Walks, coat, cloak, i == 3 ? Gear.Cup : Gear.Shoulder, pale); }
        if (b.Begin(On(1.22f), .96f, -1, slope: Slope)) Lord(ref b, new(.42f, 1.20f), true); if (b.Begin(On(-2.22f, -.01f), .94f, -1)) Knight(ref b, Walks, Lime * .8f, Mail * .8f, Gear.Lantern, rose: false);
        b.Whole(); { var c = p / .135f; float row = Floor(c.Y), x = c.X + Hash((int)row, 7) * 3; int i = (int)Floor(x); var f = new Vector2(x - i - .25f - .5f * Hash(i, (int)row, 1), c.Y - row - .25f - .5f * Hash(i, (int)row, 2)) * .135f; b.Lay(f.Length() - .005f - .008f * Hash(i, (int)row, 3), Lime * 1.1f, 0, Smooth(-.3f, -1.1f, p.X) * (Hash(i, (int)row, 4) > .45f ? 1 : 0)); }
        Floor_(ref b, g, 41, true); for (int i = 0; i < File.Length; i++) Scar(ref b, On(File[i]) + .90f * (Walks.Head + new Vector2(.04f, .01f)), .088f + .006f * i, 50 + (uint)i); return b;
    });
}
