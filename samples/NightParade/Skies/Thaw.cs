using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Skies;

/// <summary>
/// The village of the bath keepers once the winter has gone from it. The snow is still on its roofs, but water falls from every eave by day, and now and then
/// a load comes loose, creeps over the edge, falls, and lies before the wall until it has melted. All of it follows from the tick alone.
/// </summary>
internal sealed class Thaw
{
    /// <summary>In each span of this many ticks one roof lets go.</summary>
    private const int Span = 2400;
    private const int Across = 6, Pieces = 2 * Across, Whole = Pieces + 14, Kinds = 3, Points = 15, Lies = 5400;
    private const float Slope = .40f, Deep = .52f, Weight = 9.8f;

    private static float Dice(long n, int what) => SeededNoise.At((int)(n % 100_000), what, 4407);
    private static bool On(ProjectGame w) => Year.At(w, Region.Shut) != Region.Shut;
    private static bool Day(ProjectGame w) => w.Hour is > 7.5f and < 18.5f;
    /// <summary>Whether water falls from the eaves there now, for the ear.</summary>
    internal static bool Drips(ProjectGame w) => Near(w.Hunter.Feet, 110) && On(w) && Day(w);
    private static bool Near(Vector3 at, float far) => Vector3.DistanceSquared(at, Yunomori.On(0, 0)) < far * far;

    /// <summary>One load: which roof, which side of it, how far along, and its first tick.</summary>
    private readonly record struct Load(long Number, Cottage House, int Side, float Along, float Wide, long Begins)
    {
        private float Wall => House.House.Z;
        private float Eave => Wall + 1.10f;
        public static Load Of(long n)
        {
            var all = Yunomori.Houses; var house = all[(int)(Dice(n, 1) * all.Length) % all.Length]; float wide = 1.7f + 1.4f * Dice(n, 2);
            return new(n, house, Dice(n, 3) < .7f ? 1 : -1, (Dice(n, 4) * 2 - 1) * MathF.Max(0, house.House.X - wide / 2), wide, n * Span + (long)(Dice(n, 5) * 900));
        }
        /// <summary>When a piece has slid so far that nothing holds it, and how fast it is then. It lay under the snow above the eave, so that nobody sees it come into being.</summary>
        private float Late(int i) => .34f * Dice(Number * 31 + (i < Pieces ? i % Across : i), 6) + (i < Pieces ? 0 : .10f);
        private static float Slid(float t) => .07f * t + .16f * t * t * t;
        // Two rows of pieces, and after them the crumbs. The second row needs a little longer to the edge.
        public const float First = 2.05f, Second = 2.247f;
        private static float Loose(int i) => i >= Across && i < Pieces ? Second : First;
        private float X(int i) => Along + ((i < Pieces ? (i % Across + .5f) / Across + .05f * (Dice(Number * 31 + i, 14) - .5f) : Dice(Number * 31 + i, 14)) - .5f) * Wide;
        /// <summary>How large a piece is, and how it lies. No two break alike.</summary>
        public (Vector3 Size, Vector3 Turn) Shape(int i)
        {
            float a = Dice(Number * 31 + i, 15), b = Dice(Number * 31 + i, 16), c = Dice(Number * 31 + i, 17); if (i >= Pieces) return (new Vector3(.7f + .6f * a, 1, .7f + .5f * b) * (.14f + .24f * c * c), new(a * 5, b * 6, c * 4));
            return (new Vector3(Wide / Across / .50f * (.85f + .5f * a), .75f + .45f * b, .70f + .75f * c), new(0, (b - .5f) * .8f, (a - .5f) * .35f));
        }

        /// <summary>Where a piece is, and how far it has tipped. T is in seconds from the first tick.</summary>
        public (Vector3 At, float Tip, bool Down) Piece(int i, float t)
        {
            t -= Late(i); float loose = Loose(i), start = Eave - Slid(loose) + .02f, z, y, tip = Atan(Slope);
            if (t <= loose) { z = start + Slid(Max(0, t)); y = House.Roof(z) + .17f; }
            else
            {
                float fell = t - loose, fast = .07f + .48f * loose * loose, run = fast * Cos(tip); z = Eave + .02f + run * fell; y = House.Roof(Eave) + .17f - fast * Sin(tip) * fell - Weight * fell * fell / 2; tip += fell * (.6f + 3.4f * Dice(Number * 31 + i, 7));
            }
            var at = House.At.On(X(i), y, Side * z); return (at, tip, at.Y < Ground.Height(at.X, at.Z) + .10f);
        }
        /// <summary>When and where a piece reaches the ground.</summary>
        public (float When, Vector3 Where) Lands(int i) { for (float t = First; ; t += 1 / 60f) { var (at, _, down) = Piece(i, t); if (down || t > 6) return (t, at with { Y = Ground.Height(at.X, at.Z) }); } }
        public long Hits => Begins + (long)(Lands(Across / 2).When * 60);
        /// <summary>What is left of the snow at a place of this roof: nothing where the load lay, with a ragged edge around it.</summary>
        public float Left(float x, float z)
        {
            float s = Side * z, aside = Abs(x - Along) - Wide / 2 + .17f * Maker.Wave(z * 2.3f, Number % 97, 341) + .08f * Maker.Wave(z * 7.1f, Number % 89, 342), up = Eave - 1.0f + .22f * Maker.Wave(x * 1.9f, Number % 97, 343) + .09f * Maker.Wave(x * 6.3f, Number % 89, 344) - s;
            return Easing.Smooth(MathF.Max(aside, up) / .15f);
        }
        public Vector3 Middle => Piece(Across / 2, 0).At;
    }

    /// <summary>One hears it let go, and one hears it land.</summary>
    internal static void Tick(ProjectGame w)
    {
        if (w.Tick < Span || !Near(w.Hunter.Feet, 90) || !On(w) || !Day(w)) return; var load = Load.Of(w.Tick / Span);
        if (w.Tick == load.Begins) w.Cue("roof-slide", load.Middle, 1); else if (w.Tick == load.Hits) w.Cue("roof-snow", load.Lands(Across / 2).Where, 1);
    }

    // Each load has its places in turn, and each drop has its own, so that none is taken for another from picture to picture.
    private const int Loads = 5; private readonly Drift.Flight[] _lumps = [.. Enumerable.Range(0, Kinds).Select(_ => new Drift.Flight(Loads * Whole))]; private readonly Drift.Flight _heaps = new(Loads * Whole), _drops = new(24 * Points * 2);
    private readonly PuffField _powder = new(160, new PuffStyle { Erosion = .75f, Translucency = .7f, Billows = 1.2f, Strokes = 1 });
    private static readonly Lazy<Mesh[]> Lump = new(() => [.. Enumerable.Range(0, Kinds).Select(k => Broken((uint)k))]); private static readonly Lazy<Mesh> Heap = new(Mound);
    private static readonly Mesh Drop = Solid.Sphere(1, 6, 5).With(new PbrMaterial(new(.55f, .60f, .64f, 1), 0, .08f));

    /// <summary>A piece of a load, about as wide as it is long and half as thick, broken on all sides.</summary>
    private static Mesh Broken(uint seed)
    {
        static float Square(float v) => Sign(v) * Pow(Abs(v), .72f);
        return new Snow().Sheet(26, 16, (u, v) =>
        {
            float a = u * Tau, b = v * PI; var p = new Vector3(Square(Sin(b) * Cos(a)), Square(Cos(b)), Square(Sin(b) * Sin(a)));
            return p * new Vector3(.27f, .15f, Deep / 2) * (1 + .30f * Maker.Wave(p.X * 1.7f + p.Y * 2.3f, p.Z * 1.9f + p.Y, 300 + seed) + .16f * Maker.Wave(p.X * 4.1f + p.Y * 3, p.Z * 4.3f - p.Y * 2, 310 + seed) + .06f * Maker.Wave(p.X * 11 + p.Y * 7, p.Z * 11, 320 + seed));
        }, (_, _) => new(.10f, 0, 0, 1), heart: _ => default).Done();
    }
    /// <summary>What lies there afterwards: lumps that lean on each other, wet at the rim.</summary>
    private static Mesh Mound() => new Snow().Sheet(26, 26, (u, v) =>
    {
        float x = u * 2 - 1, z = v * 2 - 1, r = Sqrt(x * x + z * z), lump = .5f + .5f * Maker.Wave(x * 3.1f, z * 3.1f, 331), high = Max(0, 1 - r * r * (1.05f + .35f * Maker.Wave(x * 1.7f, z * 1.7f, 332)));
        return new(x * .62f, .52f * Sqrt(high) * (.40f + .80f * lump) - .05f, z * .58f);
    }, (u, v) => { float x = u * 2 - 1, z = v * 2 - 1; return new(Snow.Smooth(.45f, 1, Sqrt(x * x + z * z)) * .55f, 0, 0, 1); }).Done();

    public void Draw(Canvas canvas, ProjectGame w)
    {
        if (!On(w) || !Near(canvas.Eye, 130)) return; double now = w.Tick - 1 + canvas.Blend; bool day = Day(w);
        Gaps(w, now); if (day) Drip(canvas, now); if (w.Tick < Span) return;
        _powder.Clear();
        for (long n = w.Tick / Span; n >= Math.Max(1, (w.Tick - Lies) / Span - 1); n--)
        {
            var load = Load.Of(n); if (now < load.Begins || !canvas.Sees(load.Middle, 5, 130)) continue; float t = (float)((now - load.Begins) / 60); if (!day && t < 8) continue;
            for (int i = 0; i < Whole; i++)
            {
                int own = (int)(n % Loads) * Whole + i; var (when, where) = load.Lands(i); float turn = load.House.At.Turn + (load.Side < 0 ? PI : 0);
                if (t < when) { var (at, tip, _) = load.Piece(i, t); var (size, lies) = load.Shape(i); _lumps[(i + (int)(n % Kinds)) % Kinds].Set(own, new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(lies.Y, lies.X, lies.Z) * Matrix4x4.CreateRotationX(tip) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), Vector4.One)); }
                else if (i < Pieces && i % 2 == 0)
                {
                    float since = t - when, left = 1 - Easing.Smooth((since * 60 - Lies * .35f) / (Lies * .65f)); if (left <= .01f) continue; float size = (.85f + .4f * Dice(n * 7 + i, 9)) * (.6f + .4f * left);
                    _heaps.Set(own, new(Matrix4x4.CreateScale(size * Easing.Smooth(.3f + since * 6), left * Easing.Smooth(.2f + since * 5), size) * Matrix4x4.CreateRotationY(Dice(n * 7 + i, 10) * Tau) * Matrix4x4.CreateTranslation(where), Vector4.One));
                }
                // The powder it throws up, and what trickles after it from the edge.
                for (int k = 0; k < (i < Pieces ? 9 : 0); k++)
                {
                    bool trail = k > 6; float from = trail ? Load.First + .25f * (k - 6) : when, life = .7f + .8f * Dice(n * 97 + i * 11 + k, 12), age = (t - from) / life; if (age is <= 0 or >= 1) continue; float a = Dice(n * 97 + i * 11 + k, 13) * Tau, go = age * life;
                    var at = trail ? load.Piece(i, Load.First).At + new Vector3(0, -2.2f * go * go, 0) : where + new Vector3(Cos(a) * .9f * Sqrt(age), .10f + .9f * go - .55f * go * go, Sin(a) * .9f * Sqrt(age)); float big = float.Lerp(.10f, trail ? .24f : .46f, Sqrt(age));
                    _powder.Add(new Puff(at, big, new(.80f, .85f, .90f), (trail ? .30f : .42f) * Easing.Smooth(age * 9) * Easing.Smooth((1 - age) * 1.5f), a / Tau, 0, .3f + .7f * age, (float)(now / 60) - go, big));
                }
            }
        }
        var scene = canvas.Scene; for (int k = 0; k < Kinds; k++) _lumps[k].Put(scene, Lump.Value[k], "thaw-lump-" + k, canvas.Eye, RenderPass.Both); _heaps.Put(scene, Heap.Value, "thaw-heap", canvas.Eye); _powder.Draw(scene);
    }

    /// <summary>Where a load has gone its gap stays until the evening. Only the last three of each roof count.</summary>
    private static void Gaps(ProjectGame w, double now)
    {
        // The day begins at half past seven, and nothing slides before it.
        long dawn = w.Tick - (long)(MathF.Max(0, w.Hour - 7.5f) * 9000), last = w.Tick / Span; bool lies = w.Hour is > 7.5f and < 20 && w.Tick >= Span;
        foreach (var house in Yunomori.Houses)
        {
            Load[] Gone(bool next) { var all = new List<Load>(3); for (long n = last; lies && n > 0 && n * Span > dawn && all.Count < 3; n--) { var l = Load.Of(n); if (l.House == house && l.Begins >= dawn && (next || now >= l.Begins + 75)) all.Add(l); } return [.. all]; }
            static long Key(Load[] all) { long key = 0; foreach (var l in all) key = key * 7919 + l.Number + 1; return key; } static Func<float, float, float> Left(Load[] all) => (x, z) => { float left = 1; foreach (var l in all) left = MathF.Min(left, l.Left(x, z)); return left; };
            var gone = Gone(false); house.Tear(Key(gone), gone.Length == 0 ? null : Left(gone)); var soon = Gone(true); if (soon.Length > 0) house.Tears(Key(soon), Left(soon));
        }
    }

    /// <summary>Drops swell at the eave, each at its own place and in its own time, and fall.</summary>
    private void Drip(Canvas canvas, double now)
    {
        int number = 0;
        foreach (var house in Yunomori.Houses)
        {
            number++; if (!canvas.Sees(house.Middle, 9, 34)) continue; var h = house.House; float eave = h.Z + 1.04f, top = house.Roof(eave) - .06f;
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < Points; i++)
            {
                int own = (number - 1) * Points * 2 + i * 2 + (side + 1) / 2; float every = 1.1f + 2.6f * Dice(own, 21), t = (float)((now / 60 + Dice(own, 22) * every) % every); const float swells = .55f;
                var edge = house.At.On(((i + Dice(own, 23)) / Points * 2 - 1) * (h.X + .5f), top, side * eave); float fell = Max(0, t - swells), y = edge.Y - Weight * fell * fell / 2; if (y < Ground.Height(edge.X, edge.Z)) continue;
                float big = .0075f * Min(1, t / swells) * (1 + .03f * Vector3.Distance(edge, canvas.Eye)); _drops.Set(own, new(Matrix4x4.CreateScale(big, big * (1 + 5 * Min(1, fell * 3)), big) * Matrix4x4.CreateTranslation(edge with { Y = y }), Vector4.One));
            }
        }
        _drops.Put(canvas.Scene, Drop, "thaw-drops", canvas.Eye);
    }
}
