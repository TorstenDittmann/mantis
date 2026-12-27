using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>What a house in the street lives from.</summary>
internal enum Trade { None, Dye, Paper, Tea, Combs, Pots }
/// <summary>What a bay of a front is.</summary>
internal enum Opening { Wall, Bars, Shop, Door }

/// <summary>
/// A house in a town: narrow bays toward the street, bars before paper, a low roof of split shingles that stones hold down. All are cut from one plan,
/// as carpenters do, and none is like its neighbour. X runs along its front, Z out to the street, and Y up from the street.
/// </summary>
internal sealed partial class Townhouse(int seed, Opening[] front)
{
    public const float Ken = Farmhouse.Ken, Raised = .45f, First = 2.72f;
    /// <summary>What they live from. It lies in the open bays and hangs beside the door.</summary>
    public Trade Trade;
    public int Seed => seed;
    public Opening[] Front => front;
    /// <summary>Bays toward the back, and whether there is a low upper floor.</summary>
    public int Deep = 4; public bool Tall;
    public Look Wall = Looks.Clay, Boards = Looks.Damp; public Look? Curtain; public Vector3 CurtainTint = Vector3.One; public int Mark;
    public float X => front.Length * Ken / 2; public float Z => Deep * Ken / 2;
    public float Plate => First + (Tall ? 1.95f : .35f) + .22f * Dice(1);
    /// <summary>An open bay whose back wall and what is behind it somebody else builds.</summary>
    public int Through = -1;
    private const float Over = 1.02f, Side = .62f, Pitch = .40f;
    public float Ridge => Plate + (Z + Over) * Pitch;
    /// <summary>From far off: broad shingles, every second bar.</summary>
    public bool Coarse;
    /// <summary>The step before the door has been stood on for years, on its left.</summary>
    public bool Worn;
    /// <summary>Somebody can live under its roof, at the left end toward the street. <see cref="Homes.Loft"/> builds that room.</summary>
    public bool Loft;
    private float Dice(int k) => Maker.Dice(seed * 37 + k, 401);

    /// <summary>What light does with it: day paper is only paper, by night a lamp is behind it.</summary>
    public void Build(Maker shell, Maker fine, Maker day, Maker night)
    {
        foreach (var m in (Maker[])[shell, day, night]) m.Coarse = Coarse; if (Outline != Outline.None || Sturdy) { Strong(shell, fine, day, night); return; }
        float x = X, z = Z, plate = Plate; int n = front.Length;
        // Stones under a sill, posts, plates.
        for (int i = 0; i <= n; i++) foreach (int s in (int[])[-1, 1]) { float px = -x + i * Ken; shell.Stone(Looks.Field, new(px, .04f, s * z), new(.42f, .34f, .38f), px + s, .7f, null, 12); shell.Timber(Looks.Cedar, new(px, .16f, s * z), new(px, plate, s * z), .135f, .135f, Vector3.UnitX, new(.62f, .56f, .50f), .004f, default, .010f); }
        for (int i = 1; i < Deep; i++) foreach (int s in (int[])[-1, 1]) { float pz = -z + i * Ken; shell.Timber(Looks.Cedar, new(s * x, .16f, pz), new(s * x, Under(pz) - .05f, pz), .13f, .13f, Vector3.UnitX, new(.62f, .56f, .50f), .004f, default, .010f); }
        foreach (int s in (int[])[-1, 1]) { shell.Timber(Looks.Damp, new(-x - .1f, .24f, s * z), new(x + .1f, .24f, s * z), .15f, .15f, Vector3.UnitZ, null, .004f); shell.Timber(Looks.Damp, new(s * x, .25f, -z), new(s * x, .25f, z), .15f, .15f, Vector3.UnitX, null, .004f); shell.Timber(Looks.Smoked, new(-x - Side, plate, s * z), new(x + Side, plate, s * z), .16f, .20f, Vector3.UnitZ, null, .005f); shell.Timber(Looks.Smoked, new(s * x, plate - .06f, -z - .2f), new(s * x, plate - .06f, z + .2f), .13f, .18f, Vector3.UnitX, null, .005f); }
        // Sides and back: boards below, loam or lime above, and a triangle under the roof.
        foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < Deep; i++) { var b = s < 0 ? Farmhouse.Left(-z + i * Ken, -x) : Farmhouse.Right(z - i * Ken, x); float board = Dice(3) > .5f ? 1.05f : 1.62f; Farmhouse.Boarding(shell, b, board, Boards); Farmhouse.Fill(shell, b, board - .03f, Loft && s < 0 && i >= Deep - 2 ? Dress.Rise + .02f : plate - .1f, Wall == Looks.Lime, false, false); shell.Timber(Looks.Cedar, b.On(.05f, First, .036f), b.On(Ken - .05f, First, .036f), .11f, .04f, Vector3.UnitY, new(.6f, .55f, .5f), .002f); }
            shell.Sheet(Wall, (u, v) => { float q = float.Lerp(-z, z, u); return new(s * (x + .028f), float.Lerp(plate, Under(q) - .02f, v), q); }, 12, 4, new(s, 0, 0), (u, v) => new(u * z * 2, -v), (_, v) => new(Vector3.One * (.8f - .25f * v), 1));
            shell.Timber(Looks.Cedar, new(s * (x + .03f), plate, 0), new(s * (x + .03f), Ridge - .16f, 0), .12f, .05f, Vector3.UnitZ, new(.6f, .55f, .5f), .002f);
        }
        for (int i = 0; i < n; i++) { var b = Farmhouse.Back(x - i * Ken, -z); if (Loft && i == Kitchen.Bay) { Kitchen.Back(shell, b, plate, Wall == Looks.Lime, Boards); continue; } Farmhouse.Boarding(shell, b, 1.62f, Boards); Farmhouse.Fill(shell, b, 1.59f, plate - .1f, Wall == Looks.Lime, false, false); }
        for (int i = 0; i < n; i++) Bay(shell, fine, day, night, i);
        shell.Timber(Looks.Smoked, new(-x, First - .10f, z), new(x, First - .10f, z), .17f, .12f, Vector3.UnitY, null, .004f);
        Pent(shell); if (Tall) Upper(shell, day, night); else for (int i = 0; i < n; i++) Farmhouse.Fill(shell, Farmhouse.Front(-x + i * Ken, z), First - .02f, plate - .06f, Wall == Looks.Lime, false, false);
        Top(shell);
    }

    private float Under(float z) => Plate + .06f + Rise(z);

    // ---------------------------------------------------------------- the front

    private void Bay(Maker m, Maker fine, Maker day, Maker night, int i)
    {
        var b = Farmhouse.Front(-X + i * Ken, Z); int own = seed * 17 + i; var bay = front[i]; const float lintel = Lintel; var wood = new Vector3(.50f, .42f, .36f) * (.85f + .3f * Dice(7));
        m.Timber(Looks.Smoked, b.On(0, lintel + .045f, .01f), b.On(Ken, lintel + .045f, .01f), .11f, .12f, Vector3.UnitY, null, .003f);
        if (bay != Opening.Wall)
        {
            // Over the lintel small bars and paper, so that light comes in when the shutters are closed.
            Glow(day, night, b, .06f, lintel + .11f, Ken - .12f, First - .20f - lintel - .10f, -.02f, .75f); for (float q = .10f; q < Ken - .05f; q += Coarse ? .128f : .064f) m.Timber(Looks.Smoked, b.On(q, lintel + .10f, .012f), b.On(q, First - .16f, .012f), .020f, .022f, b.Along, null, .0006f);
        }
        switch (bay)
        {
            case Opening.Wall: Farmhouse.Boarding(m, b, 1.05f, Boards); Farmhouse.Fill(m, b, 1.02f, First - .1f, Wall == Looks.Lime, false, false); break;
            case Opening.Bars:
                // The front stands out by a hand: a box of bars, with a sill on which cats sleep.
                Farmhouse.Boarding(m, b, .62f, Boards); const float o = .13f; foreach (float y in (float[])[.66f, 1.40f, lintel - .04f]) m.Timber(Looks.Smoked, b.On(.02f, y, o), b.On(Ken - .02f, y, o), y < 1 ? .09f : .05f, y < 1 ? .16f : .05f, Vector3.UnitY, wood * 1.5f, .003f);
                bool pairs = Dice(9) > .5f; int k = 0; for (float q = .075f; q < Ken - .05f; q += Coarse ? .174f : .058f, k += Coarse ? 3 : 1) { if (pairs && k % 3 == 2) continue; m.Timber(Looks.Smoked, b.On(q, .68f, o + .026f), b.On(q, lintel - .05f, o + .026f), Coarse ? .06f : pairs && k % 3 == 0 ? .034f : .024f, .030f, b.Along, wood * 1.7f, .0008f); }
                Glow(day, night, b, .05f, .68f, Ken - .10f, lintel - .72f, .02f, .55f + .45f * Maker.Dice(own, 402)); foreach (float q in (float[])[.62f, 1.18f]) m.Timber(Looks.Hinoki, b.On(q, .68f, .03f), b.On(q, lintel - .05f, .03f), .035f, .02f, b.Along, null, .0008f); break;
            case Opening.Door:
                m.Slab(Looks.Granite, b.On(Ken / 2, .06f, .62f), new(1.05f, .34f, .52f), Atan2(b.Along.Z, b.Along.X), new(.95f, .93f, .9f), 5, Worn ? p => .42f * Exp(-Pow((p.X + .48f) * 2.4f, 2) - Pow((p.Z - .25f) * 1.7f, 2)) : null); m.Timber(Looks.Floor, b.On(.05f, .30f, 0), b.On(Ken - .05f, .30f, 0), .16f, .10f, b.Out, new(1.2f, 1.1f, 1), .003f);
                for (int s = Opens && !Coarse ? 1 : 0; s < 2; s++) Leaf(m, day, night, i, s);
                break;
            case Opening.Shop:
                // Boards at sitting height, wares on them, and the room behind.
                Farmhouse.Boarding(m, b, .40f, Boards); if (i != Through) { m.Flat(Looks.Dark, b.On(.05f, Raised + .02f, -1.74f), b.Along * (Ken - .1f), new(0, First - Raised - .1f, 0), b.Out); Glow(day, night, b, .07f, Raised + .06f, Ken - .14f, 1.68f, -1.72f, 1); foreach (float q in (float[])[.09f, .9f, 1.71f]) m.Timber(Looks.Smoked, b.On(q, Raised, -1.70f), b.On(q, First - .1f, -1.70f), .05f, .04f, b.Along, null, .001f); for (int r = 0; r < 6; r++) m.Timber(Looks.Smoked, b.On(.05f, Raised + .08f + r * .29f, -1.70f), b.On(Ken - .05f, Raised + .08f + r * .29f, -1.70f), .018f, .018f, Vector3.UnitY, null, .0005f); }
                for (int r = 0; r < 9; r++) m.Timber(Looks.Cedar, b.On(0, Raised - .02f, .10f - r * .205f), b.On(Ken, Raised - .02f, .10f - r * .205f), .202f, .035f, b.Out, new Vector3(.92f, .78f, .66f) * (.8f + .3f * Maker.Dice(own + r, 403)), .0015f); m.Flat(Looks.Dark, b.On(0, First - .05f, -1.75f), b.Along * Ken, b.Out * 1.75f, -Vector3.UnitY);
                foreach (int s in (int[])[0, 1]) { bool wall = s == 0 ? i == 0 || front[i - 1] != Opening.Shop : i == front.Length - 1 || front[i + 1] != Opening.Shop; if (wall) m.Flat(Looks.Sooty, b.On(s == 0 ? .07f : Ken - .07f, Raised, -1.74f), b.Out * 1.72f, new(0, First - Raised - .08f, 0), s == 0 ? b.Along : -b.Along, new(.9f, .85f, .8f), 6, 6, .008f); }
                m.Timber(Looks.Smoked, b.On(0, Raised + .015f, .20f), b.On(Ken, Raised + .015f, .20f), .10f, .07f, b.Out, null, .003f); break;
        }
        if (Curtain != null && bay is (Opening.Shop or Opening.Door)) Cloth(fine, b, lintel - .02f, bay == Opening.Shop ? .62f : .78f, own);
    }

    /// <summary>Its left leaf slides, and is drawn by itself.</summary>
    public bool Opens;
    /// <summary>One can go in: <see cref="Dwelling"/> has what is behind the door.</summary>
    public bool Room;
    /// <summary>The channel runs along its front.</summary>
    public bool Channel;
    private const float Lintel = 2.18f;
    /// <summary>One of the two leaves of the door in bay <paramref name="i"/>.</summary>
    public void Leaf(Maker m, Maker day, Maker night, int i, int s)
    {
        const float lintel = Lintel; var b = Farmhouse.Front(-X + i * Ken, Z); var wood = new Vector3(.50f, .42f, .36f) * (.85f + .3f * Dice(7));
        float q = .07f + s * .82f, w = .85f, t = s == 0 ? .02f : -.02f; m.Timber(Looks.Hinoki, b.On(q + .02f, .36f, t), b.On(q + .02f, lintel, t), .045f, .03f, b.Along, wood * 1.8f, .001f); m.Timber(Looks.Hinoki, b.On(q + w - .02f, .36f, t), b.On(q + w - .02f, lintel, t), .045f, .03f, b.Along, wood * 1.8f, .001f); foreach (float y in (float[])[.39f, .86f, 1.52f, lintel - .02f]) m.Timber(Looks.Hinoki, b.On(q, y, t), b.On(q + w, y, t), .05f, .028f, Vector3.UnitY, wood * 1.8f, .001f); m.Timber(Looks.Hinoki, b.On(q + w / 2, .40f, t), b.On(q + w / 2, .86f, t), w - .06f, .012f, b.Along, wood * 1.5f, .001f); for (float r = .095f; r < w - .05f; r += .092f) m.Timber(Looks.Hinoki, b.On(q + r, .86f, t + .004f), b.On(q + r, lintel, t + .004f), .016f, .02f, b.Along, wood * 1.8f, .0005f); Glow(day, night, b, q + .03f, .88f, w - .06f, lintel - .92f, t - .012f, Lamp); m.Turned(Looks.Iron, b.On(s == 0 ? q + w - .10f : q + .10f, 1.12f, t + .02f), [new(0, .0005f), new(.020f, .0005f), new(.025f, .003f), new(.027f, 0)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
    }

    private const float Lamp = .74f;
    /// <summary>The shadow of somebody who sits behind the shut leaf of the door, larger than he is because the lamp stands low.</summary>
    public void Sitter(Maker night, int i)
    {
        var b = Farmhouse.Front(-X + i * Ken, Z); const float x0 = .92f, y0 = .88f, wide = .79f, high = Lintel - .92f, middle = 1.38f, top = 1.66f;
        // From the shoulders up: how wide he is at each height, bent a little over what he does.
        ReadOnlySpan<Vector3> way = [new(y0 + .004f, .27f, 0), new(1.02f, .262f, 0), new(1.12f, .20f, .005f), new(1.19f, .085f, .018f), new(1.23f, .066f, .028f), new(1.29f, .095f, .036f), new(1.37f, .118f, .040f), new(1.46f, .108f, .036f), new(1.53f, .070f, .028f), new(1.56f, .034f, .012f), new(1.60f, .046f, .002f), new(top - .02f, .030f, -.008f), new(top, .004f, -.010f)]; var line = way.ToArray();
        Vector3 Row(float y) { int k = 0; while (k < line.Length - 2 && y > line[k + 1].X) k++; float t = Math.Clamp((y - line[k].X) / (line[k + 1].X - line[k].X), 0, 1); t = t * t * (3 - 2 * t); return Vector3.Lerp(line[k], line[k + 1], t); }
        // At its rim it is as bright as the paper, so that it has no edge.
        night.Sheet(Looks.Lit, (u, v) => { float y = float.Lerp(line[0].X, top, v); var r = Row(y); return b.On(middle + r.Z + (u * 2 - 1) * (r.Y + .022f), y, -.0295f); }, 24, 44, b.Out, (u, v) => new(u * .5f, v * .8f), (u, v) =>
        {
            float y = float.Lerp(line[0].X, top, v); var r = Row(y); float x = middle + r.Z + (u * 2 - 1) * (r.Y + .022f), p = (x - x0) / wide - .5f, q = (y - y0) / high - .35f, paper = Lamp * Lamp * (.30f + .75f * Exp(-(p * p * 2.2f + q * q * 1.6f) * 3)), inside = Math.Clamp((r.Y + .022f - Abs(u * 2 - 1) * (r.Y + .022f)) / .030f, 0, 1) * Math.Clamp((1 - v) * 30, 0, 1); inside = inside * inside * (3 - 2 * inside);
            return new(new Vector3(1, .92f, .84f) * paper * (1 - .84f * inside), 1);
        });
    }

    /// <summary>The bay behind which somebody always sits up late, or none.</summary>
    public int Awake = -1;
    /// <summary>In a third of the rooms nobody sits. Lamp oil is dear.</summary>
    private bool Dark(Farmhouse.Bay b) { var at = b.On(0, 0, 0); if (Awake >= 0 && Abs(at.X + X - Awake * Ken) < .3f) return false; return Dice((int)Round(at.X * 10) + 57) < .36f; }
    /// <summary>Whether bay <paramref name="i"/> is a window with bars and a lamp behind it.</summary>
    public bool Shines(int i) => Front[i] == Opening.Bars && !Dark(Farmhouse.Front(-X + i * Ken, Z));
    /// <summary>Paper that has a lamp behind it at night.</summary>
    private void Glow(Maker day, Maker night, Farmhouse.Bay b, float x, float y, float wide, float high, float z, float bright)
    {
        bright = Dark(b) && !(Opens && bright == Lamp) ? .045f : bright < .30f ? .035f : bright * bright;
        day.Flat(Looks.Pane, b.On(x, y, z), b.Along * wide, new(0, high, 0), b.Out, new(.82f, .77f, .68f), 2, 3, .001f);
        // A lamp stands low in the room: brighter in the middle, darker at the edge.
        night.Sheet(Looks.Lit, (u, v) => b.On(x + u * wide, y + v * high, z), 6, 6, b.Out, (u, v) => new(u * wide, v * high), (u, v) => { float d = (u - .5f) * (u - .5f) * 2.2f + (v - .35f) * (v - .35f) * 1.6f; return new(new Vector3(1, .92f, .84f) * bright * (.30f + .75f * Exp(-d * 3)), 1); });
    }

    /// <summary>A curtain of hemp in panels on a rod, dyed, with the mark of the house left white.</summary>
    private void Cloth(Maker m, Farmhouse.Bay b, float y, float drop, int own)
    {
        m.Bamboo(Looks.Bamboo, b.On(.02f, y, .16f), b.On(Ken - .02f, y, .16f), .013f); int panels = 4; float w = (Ken - .16f) / panels;
        for (int p = 0; p < panels; p++)
        {
            int k = p; float lift = .03f * (Maker.Dice(own * 5 + p, 404) - .5f), wind = .10f * (Maker.Dice(own * 5 + p, 405) - .3f);
            m.Sheet(Curtain!, (u, v) => b.On(.08f + k * w + u * (w - .006f) + .012f * Sin(v * 3 + k), y + .018f - v * (drop + lift), .16f + wind * v * v + .018f * Sin(u * 7 + k * 2) * v), 20, 32, b.Out, (u, v) => new(u * w, v * drop), (u, v) =>
            {
                float px = ((k + u) / panels - .5f) * (Ken - .16f), py = (.52f - v) * drop, r = Sqrt(px * px + py * py); bool white = Mark switch
                {
                    0 => r is > .135f and < .165f || r < .09f && Abs(px) + Abs(py) < .10f, 1 => r is > .15f and < .175f || Abs(py + .10f - .9f * Abs(px)) < .018f && r < .14f, 2 => Enumerable.Range(0, 5).Any(q => { float a = q * Tau / 5 + PI / 2; return Pow(px - .078f * Cos(a), 2) + Pow(py - .078f * Sin(a), 2) < .0022f; }), 3 => Abs(px) < .15f && py < .085f && py > .045f || Abs(px) < .15f && py <= .045f && py > -.10f && (Abs(px * 30 % 1) < .5f || Abs(px) > .135f), _ => r < .16f && r > .02f && Sin(r * 88) > .1f
                };
                return white ? new(Curtain == Looks.Plum ? new Vector3(3.3f, 8.2f, 4.9f) : Curtain == Looks.Persimmon ? new(1.4f, 4.4f, 15) : new(6.6f, 4.2f, 1.9f), 1) : new(CurtainTint * (1.05f - .35f * v), 1);
            });
        }
    }

    // ---------------------------------------------------------------- upper floor and roofs

    private void Upper(Maker m, Maker day, Maker night)
    {
        float low = First + .62f, high = Plate - .16f;
        for (int i = 0; i < front.Length; i++)
        {
            var b = Farmhouse.Front(-X + i * Ken, Z); Farmhouse.Fill(m, b, First - .02f, low, Wall == Looks.Lime, false, false); Farmhouse.Fill(m, b, high, Plate - .04f, Wall == Looks.Lime, false, false); foreach (float y in (float[])[low, high]) m.Timber(Looks.Cedar, b.On(0, y, .03f), b.On(Ken, y, .03f), .08f, .14f, Vector3.UnitY, new(.55f, .5f, .45f), .002f);
            if (Maker.Dice(seed * 9 + i, 406) < .22f) { for (int k = 0; k < 7; k++) m.Timber(Looks.Cedar, b.On(.19f + k * .238f, low, .03f), b.On(.19f + k * .238f, high, .03f), .232f, .02f, b.Along, new(.7f, .64f, .58f), .001f); continue; }
            Glow(day, night, b, .06f, low + .03f, Ken - .12f, high - low - .06f, -.01f, Maker.Dice(seed * 9 + i, 407)); for (float q = .11f; q < Ken - .06f; q += Coarse ? .168f : .084f) m.Timber(Looks.Cedar, b.On(q, low, .05f), b.On(q, high, .05f), Coarse ? .08f : .040f, .036f, b.Along, new(.52f, .46f, .40f), .001f);
        }
    }

    /// <summary>The small roof over the ground floor, on arms that stand out of the posts.</summary>
    private void Pent(Maker m)
    {
        float y = First + .30f, reach = 1.10f; for (int i = 0; i <= front.Length; i++) { float px = -X + i * Ken; m.Timber(Looks.Cedar, new(px, First + .06f, Z), new(px, First - .02f, Z + reach - .1f), .09f, .11f, Vector3.UnitX, new(.55f, .5f, .45f), .003f); m.Timber(Looks.Cedar, new(px, First - .42f, Z + .06f), new(px, First - .06f, Z + .62f), .07f, .07f, Vector3.UnitX, new(.55f, .5f, .45f), .003f); }
        m.Timber(Looks.Cedar, new(-X - .3f, First + .02f, Z + reach - .16f), new(X + .3f, First + .02f, Z + reach - .16f), .09f, .09f, Vector3.UnitZ, new(.55f, .5f, .45f), .003f);
        Shingles(m, new(-X - .34f, y, Z + .02f), Vector3.UnitX * (X * 2 + .68f), new(0, -.25f, reach), 1); for (int i = 0; i < 2; i++) { float t = .30f + i * .52f; var a = new Vector3(-X - .3f, y - .25f * t + .055f, Z + .02f + reach * t); m.Bamboo(Looks.Bamboo, a, a + Vector3.UnitX * (X * 2 + .6f), .020f, null, 7); for (int k = 0; k < front.Length * 2; k++) Rock(m, a + new Vector3(.4f + k * .9f + .4f * Maker.Dice(seed + k + i * 40, 408), .02f, -.06f), seed + k + i * 9); }
    }

    private void Top(Maker m)
    {
        float wide = X * 2 + Side * 2, run = Z + Over, fall = run * Pitch, y = Plate + .16f + Z * Pitch;
        foreach (int s in (int[])[-1, 1])
        {
            // Rafters, then boards, then four layers of split cedar.
            for (float q = -X - Side + .1f; q <= X + Side; q += .60f) m.Timber(Looks.Cedar, new(q, y - .10f, s * .05f), new(q, y - .10f - (run - .06f) * Pitch, s * (run - .06f)), Room ? .075f : .055f, .075f, Vector3.UnitX, Room ? new(.24f, .20f, .17f) : new(.58f, .52f, .46f), .0009f);
            m.Flat(Looks.Reed, new(-X - Side, y - .055f, 0), Vector3.UnitX * wide, new(0, -fall, s * run), new(0, -1, 0), new(2.2f, 2.0f, 1.8f), 6, 4);
            // Nobody walks behind the houses for long: the back of the roof is always laid in broad pieces.
            bool all = Coarse; Coarse |= s < 0; Shingles(m, new(-X - Side, y, 0), Vector3.UnitX * wide, new(0, -fall, s * run), 2); Coarse = all;
            foreach (int e in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(e * (X + Side), y - .03f, 0), new(e * (X + Side), y - .03f - fall, s * run), .13f, .035f, new(0, 1, s * Pitch), new(.6f, .55f, .5f), .003f);
            for (int i = 0; i < 4; i++) { float t = .10f + i * .26f; var a = new Vector3(-X - Side + .1f, y - fall * t + .06f, s * run * t); m.Timber(Looks.Cedar, a, a + Vector3.UnitX * (wide - .2f), .05f, .035f, new Vector3(0, -Pitch, s), new(.7f, .66f, .6f), .004f); for (float q = .35f; q < wide - .3f; q += s < 0 ? 1.7f : .85f) Rock(m, a + new Vector3(q + .3f * Maker.Dice(seed * 3 + (int)(q * 9) + i * 50 + s, 409), .035f, -s * .10f), seed + (int)(q * 11) + i); }
        }
        m.Timber(Looks.Cedar, new(-X - Side - .05f, y + .05f, .11f), new(X + Side + .05f, y + .05f, .11f), .24f, .035f, new(0, -.42f, 1), new(.62f, .58f, .54f), .004f); m.Timber(Looks.Cedar, new(-X - Side - .05f, y + .05f, -.11f), new(X + Side + .05f, y + .05f, -.11f), .24f, .035f, new(0, -.42f, -1), new(.62f, .58f, .54f), .004f); m.Log(Looks.Bamboo, new(-X - Side, y + .12f, 0), new(X + Side, y + .12f, 0), .045f, .042f, default, null, .02f, 8);
    }

    private void Rock(Maker m, Vector3 at, int k) { if (Coarse && k % 2 == 0) return; float r = .10f + .09f * Maker.Dice(k, 410); m.Stone(Looks.Field, at + new Vector3(0, r * .22f, 0), new(r * 1.5f, r * .85f, r * 1.2f), k, .4f, null, Coarse ? 5 : 8); }

    /// <summary>Split cedar, each piece by itself: silver, some curled up, a new one here and there.</summary>
    internal void Shingles(Maker m, Vector3 top, Vector3 along, Vector3 down, int part)
    {
        float wide = along.Length(), run = down.Length(); var x = along / wide; var d = down / run; var up = Vector3.Normalize(Vector3.Cross(d, x)); if (up.Y < 0) up = -up; float show = Coarse ? .37f : .185f; int rows = (int)(run / show), k = seed * 1000 + part * 377 + (down.Z < 0 ? 191 : 0);
        for (int r = 0; r < rows; r++) for (float q = -.05f * Maker.Dice(k + r, 411); q < wide - .02f;)
        {
            k++; float w = Min((.10f + .11f * Maker.Dice(k, 412)) * (Coarse ? 5 : 1), wide - q), low = (r + 1) * run / rows + .018f * (Maker.Dice(k, 413) - .5f), high = Max(0, low - show * 1.6f), curl = Maker.Dice(k, 414) > .93f ? .028f : .004f * Maker.Dice(k, 415); bool fresh = Maker.Dice(k, 416) > .985f;
            var tone = fresh ? new(1.7f, 1.25f, .85f) : new Vector3(.86f, .84f, .82f) * (.62f + .62f * Maker.Dice(k, 417)); if (Maker.Dice(k, 418) > .9f) tone *= new Vector3(.75f, .82f, .66f);
            Shingle(m, top + x * Max(q, 0) + d * high + up * .012f, top + x * Max(q, 0) + d * low + up * (.034f + curl), x * (w - .005f - Min(q, 0) * -1), up, tone, k); q += w;
        }
    }
    private void Shingle(Maker m, Vector3 a, Vector3 b, Vector3 w, Vector3 up, Vector3 tone, int k)
    {
        float shift = Maker.Dice(k, 419) * 6, side = Maker.Dice(k, 420) * 4, l = Vector3.Distance(a, b), wide = w.Length(); var c = new Vector4(tone, 1); var dark = new Vector4(tone * .5f, 1); var way = Vector3.Normalize(b - a); var lip = -up * .016f;
        m.Quad(Looks.Shingle, a, a + w, b + w, b, up, c, new(shift, side), new(shift, side + wide), new(shift + l, side + wide), new(shift + l, side)); if (Coarse) return; m.Quad(Looks.Shingle, b, b + w, b + w + lip, b + lip, way, dark, new(shift, side), new(shift, side + wide), new(shift + .016f, side + wide), new(shift + .016f, side));
    }

    /// <summary>The same house for the shadow it throws: walls, posts and roofs, and nothing that is smaller than a hand.</summary>
    public void Shade(Maker m)
    {
        float x = X, z = Z, low = -.1f, y = Plate + .16f + Z * Pitch, run = Z + Over, fall = run * Pitch, open = front.Contains(Opening.Shop) ? z - 1.72f : z - .09f; var up = new Vector3(0, Plate + .1f - low, 0); var all = Looks.Dark;
        if (!Loft) m.Flat(all, new(-x, low, -z), new(x * 2, 0, 0), up, -Vector3.UnitZ); else { m.Flat(all, new(-x, low, -z), new(x + Kitchen.DoorFrom, 0, 0), up, -Vector3.UnitZ); m.Flat(all, new(Kitchen.DoorTo, low, -z), new(x - Kitchen.DoorTo, 0, 0), up, -Vector3.UnitZ); m.Flat(all, new(Kitchen.DoorFrom, Kitchen.Lintel, -z), new(Kitchen.DoorTo - Kitchen.DoorFrom, 0, 0), up - new Vector3(0, Kitchen.Lintel - low, 0), -Vector3.UnitZ); }
        if (!Room) m.Flat(all, new(-x, low, open), new(x * 2, 0, 0), up, Vector3.UnitZ); else m.Flat(all, new(-x, Lintel + .06f, z - .09f), new(x * 2, 0, 0), up - new Vector3(0, Lintel + .06f - low, 0), Vector3.UnitZ); foreach (int s in (int[])[-1, 1]) {
            // Through the window of the room the evening sun comes in.
            if (Loft && s < 0) { float sill = Dress.Rise + Homes.Loft.Sill - low, top = Dress.Rise + Homes.Loft.Head; m.Flat(all, new(-x, low, -z), new(0, 0, z * 2), new(0, sill, 0), -Vector3.UnitX); m.Flat(all, new(-x, low + sill, -z), new(0, 0, z + Homes.Loft.WindowFrom), up - new Vector3(0, sill, 0), -Vector3.UnitX); m.Flat(all, new(-x, low + sill, Homes.Loft.WindowTo), new(0, 0, z - Homes.Loft.WindowTo), up - new Vector3(0, sill, 0), -Vector3.UnitX); m.Flat(all, new(-x, top, Homes.Loft.WindowFrom), new(0, 0, Homes.Loft.WindowTo - Homes.Loft.WindowFrom), new(0, low + up.Y - top, 0), -Vector3.UnitX); }
            else m.Flat(all, new(s * x, low, -z), new(0, 0, z * 2), up, new(s, 0, 0)); if (Outline == Outline.None && Steep == Pitch) m.Flat(all, new(-x - Side, y, 0), new(x * 2 + Side * 2, 0, 0), new(0, -fall, s * run), Vector3.UnitY); else if (Outline == Outline.None) m.Sheet(all, (u, v) => new((u * 2 - 1) * (x + Side), Plate + .16f + Rise(run * v), s * run * v), 1, 5, Vector3.UnitY, (_, _) => default); }
        for (int i = 0; i < front.Length; i++) if (Room && front[i] == Opening.Door) continue; else if (front[i] != Opening.Shop) m.Flat(all, new(-x + i * Ken, low, z - .09f), new(Ken, 0, 0), up, Vector3.UnitZ); else { m.Flat(all, new(-x + i * Ken, First - .1f, z), new(Ken, 0, 0), new(0, Plate - First, 0), Vector3.UnitZ); m.Flat(all, new(-x + i * Ken, Raised, z), new(Ken, 0, 0), new(0, 0, -1.7f), Vector3.UnitY); }
        for (int i = 0; i <= front.Length; i++) m.Timber(all, new(-x + i * Ken, 0, z), new(-x + i * Ken, First, z), .135f, .135f, null, null, 0); if (Outline == Outline.None || Tall) m.Flat(all, new(-x - .34f, First + .30f, z), new(x * 2 + .68f, 0, 0), new(0, -.25f, 1.10f), Vector3.UnitY); if (Outline != Outline.None) Covers(m); if (Old && Sturdy) m.Bend(Leans);
    }

    // ---------------------------------------------------------------- what one bumps into

    public void Solids(Homestead at, Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => at.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); float back = front.Contains(Opening.Shop) ? Z - 1.75f : Z; if (Loft) Kitchen.Solids(this, plan); else Box(-X - .05f, X + .05f, -Z - .05f, back, -.3f, Loft ? Dress.Rise : Plate); if (Rear && Behind is var (_, from, to) && to - from > .5f) Box(from, to, -Z - Reach + .05f, -Z, -.3f, 2.5f);
        if (back == Z) return; for (int i = 0; i < front.Length; i++) { float a = -X + i * Ken; if (front[i] == Opening.Shop) Box(a, a + Ken, back, Z + .2f, -.3f, Raised); else Box(a, a + Ken, back, Z + (Trade == Trade.Tea && i == 0 ? .42f : .1f), -.3f, Loft && i < 2 ? Dress.Rise : Plate); }
    }
}
