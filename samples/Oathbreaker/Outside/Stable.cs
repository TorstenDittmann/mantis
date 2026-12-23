using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>A stable of rough posts that leans on the west wall of the ward. Its roof has come down at one end, and of the horses only their halters are left.</summary>
internal static class Stable
{
    private const float Back = -WardHalf, Front = -18.95f, North = 11.1f, South = 18.7f, Eaves = 2.66f, High = 3.86f, Post = -19.12f, Broken = 16.6f;
    private static readonly float[] Posts = [11.35f, 13.05f, 15.55f, 18.4f];

    /// <summary>Height of the roof's upper side at a place.</summary>
    public static float Roof(float x) => float.Lerp(Eaves, High, (Front - x) / (Front - Back));

    /// <summary>How well the roof keeps snow off the ground, 0 to 1.</summary>
    public static float Dry(float x, float z) => Relief.Smooth(Front + .5f, Front - .7f, x + .25f * Relief.Noise(new(z * 1.3f, 0, 2), 84)) * Relief.Smooth(North - .2f, North + .8f, z) * Relief.Smooth(Broken + .2f, Broken - 1.2f, z);

    public static void Solids(Level level)
    {
        for (int k = 0; k < Posts.Length - 1; k++) level.Box(Post - .10f, Post + .10f, 0, 2.5f, Posts[k] - .10f, Posts[k] + .10f);
        // The roof rises in steps too low to notice. Nothing can be stood on where it came down.
        const int steps = 10; const float wide = (Front - Back) / steps; for (int k = 0; k < steps; k++) { float x = Back + k * wide, top = Roof(x + wide / 2) + .03f; level.Box(x, x + wide, top - .22f, top, North, Broken - .5f); }
        level.Box(Back, Back + .52f, .3f, .92f, 11.55f, 13.0f); level.Box(Back, Back + .42f, 1.25f, 2.0f, 15.95f, 17.6f);
        level.Box(-20.75f, -19.0f, 0, .42f, 17.0f, 18.5f);
    }

    public static void Build(Masonry st, Func<float, float, float> ground)
    {
        bool Lost(float u, float v) { float z = South + (North - South) * u, tear = Broken + .55f * Relief.Noise(new(v * 3.1f, 0, 4), 81) + .30f * Relief.Noise(new(v * 9, z, 1), 82); return z > tear - .5f || Relief.Cloud(new(u * 4.6f, v * 2.6f, 9), 2, 83) > .72f; }
        Kit.Pitch(st, new(Front, Eaves, South), new(Front, Eaves, North), new(Back + .04f, High, South), new(Back + .04f, High, North), 8800, Lost, .27f, .85f);
        var middle = new Vector3(-20.4f, 1.8f, 14.9f); st.Work(middle, (s, level) =>
        {
            uint seed = 8840; for (int k = 0; k < Posts.Length; k++)
            {
                float z = Posts[k]; bool fallen = k == Posts.Length - 1; Vector3 foot = new(Post, ground(Post, z) - .15f, z), head = fallen ? new(Post + .42f, 1.35f, z + .10f) : new(Post + .02f, Eaves - .30f, z);
                Timber.Beam(s, level, foot, head, .19f, .19f, ++seed, rough: .013f, jagB: fallen ? .22f : 0, twist: .06f); if (fallen) continue;
                foreach (int e in (int[])[-1, 1]) if (z + e * .5f > North && z + e * .5f < Broken) Timber.Beam(s, level, new(Post + .02f, Eaves - .92f, z + e * .06f), new(Post + .02f, Eaves - .34f, z + e * .58f), .09f, .11f, ++seed);
            }
            // The beam over the posts broke where the roof came down, and its other end lies in the snow.
            Timber.Beam(s, level, new(Post + .02f, Eaves - .22f, North - .12f), new(Post + .03f, Eaves - .27f, Broken - .15f), .19f, .19f, ++seed, sag: .05f, jagB: .34f, rough: .013f); Timber.Beam(s, level, new(Post + .05f, .30f, 16.75f), new(Post - .28f, .15f, 18.95f), .18f, .18f, ++seed, jagA: .30f, rough: .013f);
            Timber.Beam(s, level, new(Back + .07f, High - .26f, North), new(Back + .07f, High - .27f, South), .15f, .17f, ++seed, sag: .02f);
            // Rafters and boards that fell stand and lie across each other.
            Timber.Beam(s, level, new(Back + .12f, High - .5f, 17.75f), new(-19.55f, .22f, 17.35f), .13f, .15f, ++seed, jagB: .2f, rough: .012f); Timber.Beam(s, level, new(-21.5f, .24f, 18.25f), new(-19.1f, .40f, 17.15f), .13f, .15f, ++seed, jagA: .25f, rough: .012f); Timber.Beam(s, level, new(-20.8f, .10f, 17.0f), new(-19.4f, .36f, 18.5f), .12f, .14f, ++seed, jagB: .18f, rough: .012f);
            var dice = new Dice(8870); for (int k = 0; k < 13; k++) { float x = dice.Range(-21.2f, -19.1f), z = dice.Range(16.9f, 18.7f), a = dice.Range(0, PI), half = dice.Range(.28f, .62f), y = dice.Range(.06f, .42f); var way = new Vector3(Sin(a), dice.Swing(.35f), Cos(a)) * half; Timber.Beam(s, Math.Max(level, 1), new Vector3(x, y, z) - way, new Vector3(x, y, z) + way, .14f, .024f, ++seed, new Vector3(dice.Swing(.5f), 1, dice.Swing(.5f)), jagB: .06f); }
            // A manger, and a rack for hay above the fallen end.
            foreach (var (y, x, tall) in (ReadOnlySpan<(float, float, float)>)[(.46f, .04f, .05f), (.46f, .24f, .05f)]) Timber.Beam(s, level, new(Back + x + .13f, y, 11.6f), new(Back + x + .13f, y, 12.95f), .24f, tall, ++seed);
            foreach (float x in (float[])[.05f, .47f]) Timber.Beam(s, level, new(Back + x, .70f, 11.55f), new(Back + x + (x > .1f ? .03f : 0), .70f, 13.0f), .045f, .42f, ++seed); foreach (float z in (float[])[11.57f, 12.98f]) { Timber.Beam(s, level, new(Back + .04f, .68f, z), new(Back + .48f, .68f, z), .045f, .44f, ++seed); Timber.Beam(s, level, new(Back + .40f, 0, z), new(Back + .44f, .9f, z), .10f, .09f, ++seed); }
            foreach (float y in (float[])[1.28f, 1.96f]) Timber.Beam(s, level, new(Back + (y > 1.5f ? .40f : .10f), y, 15.95f), new(Back + (y > 1.5f ? .40f : .10f), y, 17.6f), .07f, .08f, ++seed);
            for (int k = 0; k < 11; k++) { if (k is 4 or 7) continue; float z = 16.03f + k * .15f; Timber.Round(s, level, [new(Back + .10f, 1.29f, z), new(Back + .40f, 1.95f, z + .01f)], .016f, .016f, ++seed, cell: .4f); }
            // Pegs in the wall.
            foreach (float z in Pegs) Timber.Round(s, level, [new(Back - .02f, 2.02f, z), new(Back + .17f, 2.07f, z)], .020f, .016f, ++seed);
        }, StoneLook.Wood);
        // Halters, a collar and a coil of rope.
        st.Work(new(Back + .2f, 1.6f, 13.6f), (s, level) =>
        {
            Halter(s, level, Pegs[0], 8900, false); Halter(s, level, Pegs[1], 8910, true); Halter(s, level, Pegs[2], 8920, false);
            for (int k = 0; k < 4; k++) Timber.Ring(s, level, new(Back + .10f + k * .028f, 1.83f - k * .012f, Pegs[3]), new(1, .1f, 0), .20f + .012f * (k % 2), .026f, .026f, 8930 + (uint)k, round: 1);
        }, StoneLook.Rope);
        st.Work(new(Back + .2f, 1.5f, 13.5f), (s, level) => { foreach (int k in (int[])[0, 1, 2]) { Timber.Ring(s, level, new(Back + .115f, 1.47f, Pegs[k] + .10f), Vector3.UnitX, .030f, .008f, .008f, 8940, round: 1); Timber.Ring(s, level, new(Back + .115f, 1.47f, Pegs[k] - .10f), Vector3.UnitX, .030f, .008f, .008f, 8941, round: 1); } Timber.Ring(s, level, new(Back + .30f, .62f, 11.50f), Vector3.UnitZ, .05f, .012f, .012f, 8942, round: 1); }, StoneLook.Iron);
        // Hay that nobody ate, in the manger, in the rack and on the ground.
        foreach (var (centre, spread, count, seed) in (ReadOnlySpan<(Vector3, Vector3, int, int)>)[(new(Back + .27f, .80f, 12.28f), new(.19f, .13f, .62f), 260, 8950), (new(Back + .24f, 1.52f, 16.35f), new(.13f, .22f, .30f), 150, 8960), (new(-21.1f, .05f, 12.5f), new(.75f, .05f, 1.0f), 420, 8970), (new(-20.6f, .05f, 15.7f), new(.9f, .05f, .8f), 260, 8980)])
            st.Work(centre, (s, level) =>
            {
                var dice = new Dice(seed); int all = level == 0 ? count : level == 1 ? count / 2 : 0; for (int k = 0; k < all; k++)
                {
                    float r = Sqrt(dice.Next()), a = dice.Range(0, Tau); var at = centre + new Vector3(Cos(a) * r * spread.X, dice.Swing(spread.Y) * (1.1f - r), Sin(a) * r * spread.Z); if (spread.Y < .1f) at.Y = ground(at.X, at.Z) + dice.Range(.004f, .05f) * (1.2f - r);
                    float turn = dice.Range(0, Tau), half = dice.Range(.08f, .19f), wide = level == 0 ? .0042f : .008f; var way = Vector3.Normalize(new Vector3(Cos(turn), dice.Swing(.5f), Sin(turn))) * half; var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * wide; var bend = new Vector3(0, dice.Range(.004f, .03f), 0); var c = new Skin(.45f + .5f * dice.Next(), .5f, dice.Next(), .25f).Color;
                    s.Face(at - way - side, at + side + bend, at - side + bend, at - way + side, c); s.Face(at + side + bend, at + way + side * .4f, at + way - side * .4f, at - side + bend, c); s.Face(at - way + side, at - side + bend, at + side + bend, at - way - side, c); s.Face(at - side + bend, at + way - side * .4f, at + way + side * .4f, at + side + bend, c);
                }
            }, StoneLook.Hay);
    }

    private static readonly float[] Pegs = [13.55f, 14.35f, 15.2f, 11.3f];

    // A halter hangs from its peg by the crown: two cheek straps, a noseband and a lead that ends in the snow. One is torn through.
    private static void Halter(Shape s, int level, float z, uint seed, bool torn)
    {
        const float x = Back + .115f; void Strap(ReadOnlySpan<Vector3> line, uint n, float jag = 0) => Timber.Round(s, Math.Max(level, 1), line, .013f, .011f, seed + n, cell: .07f, rough: .001f, jag: jag);
        Strap([new(x, 2.085f, z), new(x + .01f, 1.95f, z + .085f), new(x, 1.70f, z + .11f), new(x, 1.47f, z + .10f)], 1); if (!torn) Strap([new(x, 2.085f, z), new(x + .01f, 1.95f, z - .085f), new(x, 1.70f, z - .11f), new(x, 1.47f, z - .10f)], 2); else Strap([new(x, 2.085f, z), new(x + .01f, 1.95f, z - .075f), new(x + .03f, 1.80f, z - .09f)], 2, .03f);
        Strap([new(x, 1.47f, z + .10f), new(x + .10f, 1.42f, z + .05f), new(x + .10f, 1.41f, z - .05f), new(x, torn ? 1.28f : 1.47f, z - (torn ? .06f : .10f))], 3, torn ? .02f : 0); Strap([new(x, 1.70f, z + .11f), new(x + .08f, 1.66f, z), new(x, torn ? 1.60f : 1.70f, z - .10f)], 4);
        Strap([new(x + .10f, 1.41f, z), new(x + .08f, 1.05f, z + .03f), new(x + .10f, .55f, z + .02f), new(x + .16f, .10f, z + .06f), new(x + .34f, .05f, z + .20f), new(x + .52f, .045f, z + .08f)], 5, torn ? .04f : 0);
    }
}
