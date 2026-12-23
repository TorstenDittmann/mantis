using System.Numerics;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What came down when the east wall broke: pieces that still hold together, dressed blocks that rolled out into the ward, and the rubble
/// between them. The stones fall one after another, and each comes to rest on those that are already there.
/// </summary>
internal static class Breach
{
    private enum Kind { Dressed, Broken, Bit }
    private readonly record struct Stone(Vector3 At, Vector3 Size, Quaternion Turn, uint Seed, Kind Kind);
    /// <summary>A piece of the wall that came down whole. Its face looks along +Z of its own frame.</summary>
    private readonly record struct Piece(Vector3 At, Quaternion Turn, float Wide, float Tall, uint Seed);

    private const float West = 15.6f, North = Curtain.BreachZ - 6.6f, Cell = .1f, Thick = .62f, Course = .40f; private const int Across = 150, Along = 132;
    // Where the pieces lie: the place, the size, the way the face looks, and how far it leans back from upright.
    private static readonly (float X, float Z, float Wide, float Tall, float Yaw, float Lean)[] Whole =
        [(20.9f, 15.6f, 1.9f, 1.5f, -1.75f, 1.02f), (19.5f, 19.7f, 1.5f, 1.15f, -1.05f, 1.22f), (22.1f, 18.9f, 1.3f, 1.1f, -2.0f, .72f)];
    private static readonly (Stone[] Stones, Piece[] Pieces) Lie = Drop();

    /// <summary>Height of the snow over the heap, before any stone lies on it.</summary>
    private static float Bed(float x, float z)
    {
        float h = Curtain.Heap(x, z) * .92f; return h + Relief.Smooth(0, .4f, h) * (.10f * Relief.Noise(new(x * 1.15f, 3, z * 1.15f), 15) + .045f * Relief.Noise(new(x * 2.9f, 4, z * 2.9f), 16));
    }

    /// <summary>Height of the snow in the ward around the breach. It has blown up against whatever lies there.</summary>
    public static float Snow(float x, float z)
    {
        float high = Bed(x, z), drift = 0;
        foreach (var s in Lie.Stones) { if (s.Kind == Kind.Bit) continue; float dx = x - s.At.X, dz = z - s.At.Z, r = .5f * Max(s.Size.X, s.Size.Z) + .16f, d = (dx * dx + dz * dz) / (r * r); if (d < 4) drift = Max(drift, .30f * s.Size.Y * Exp(-1.3f * d)); }
        foreach (var p in Lie.Pieces) { float dx = x - p.At.X, dz = z - p.At.Z, r = .5f * p.Wide + .25f, d = (dx * dx + dz * dz) / (r * r); if (d < 4) drift = Max(drift, .20f * Exp(-1.3f * d)); }
        return high + drift;
    }

    private static (Stone[], Piece[]) Drop()
    {
        var top = new float[Across * Along]; for (int j = 0; j < Along; j++) for (int i = 0; i < Across; i++) { float x = West + i * Cell; top[j * Across + i] = Bed(x, North + j * Cell) - Lower(x); }
        var dice = new Dice(2100); List<Piece> pieces = []; List<Stone> stones = []; uint seed = 2200;
        foreach (var (x, z, wide, tall, yaw, lean) in Whole)
        {
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -lean) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, dice.Swing(.22f)); float rest = Rest(new(x, 0, z), new(wide, 1, tall), yaw, .5f, out _);
            // Its lower edge has dug itself in.
            var at = new Vector3(x, rest + .5f * tall * Cos(lean) - .16f, z); pieces.Add(new(at, turn, wide, tall, seed += 40)); var up = Vector3.Transform(Vector3.UnitZ, turn); Raise(at + up * Thick * .3f, new(wide * .9f, .1f, tall * Max(.4f, Sin(lean)) * .9f), yaw, up);
        }
        // The heavy ones roll farthest. The small ones stay in between, close to something larger.
        for (int k = 0; k < 34; k++) { var size = new Vector3(dice.Range(.40f, .76f), dice.Range(.28f, .38f), dice.Range(.30f, .44f)); Let(Spot(.30f, 1.22f), size, Kind.Dressed); }
        for (int k = 0; k < 120; k++) { float big = dice.Range(.24f, .56f); Let(Spot(.05f, 1.05f), new(big, big * dice.Range(.5f, .8f), big * dice.Range(.6f, .95f)), Kind.Broken); }
        int large = stones.Count; for (int k = 0; k < 210; k++)
        {
            var by = stones[dice.Pick(large)]; float a = dice.Range(0, Tau), far = .5f * by.Size.X + dice.Range(.02f, .34f), big = dice.Range(.09f, .22f); Let(new(by.At.X + Sin(a) * far, by.At.Z + Cos(a) * far), new(big, big * dice.Range(.5f, .85f), big * dice.Range(.6f, 1)), Kind.Bit);
        }
        return ([.. stones], [.. pieces]);

        // A place on the slope, by its share of the way down. Every sixth fell out over the gorge.
        Vector2 Spot(float near, float far)
        {
            float r = near + (far - near) * Pow(dice.Next(), .8f), a = dice.Swing(1.32f); return dice.Chance(.16f) ? new(East + .4f + r * 3.4f, Curtain.BreachZ + Sin(a) * r * 3.2f) : new(WardHalf - .25f - Cos(a) * r * 6.0f, Curtain.BreachZ + Sin(a) * r * 5.0f);
        }
        void Let(Vector2 at, Vector3 size, Kind kind)
        {
            if (at.X < 16.4f || at.X > WardHalf - .5f * size.X && at.X < East + .3f && Abs(at.Y - Curtain.BreachZ) > 1.2f) return;
            float yaw = dice.Range(0, Tau), rest = Rest(new(at.X, 0, at.Y), size, yaw, kind == Kind.Dressed ? .7f : .6f, out var up);
            // Nothing stands stacked where the ground is flat.
            if (kind != Kind.Bit && rest - Bed(at.X, at.Y) + Lower(at.X) > .12f + .5f * Curtain.Heap(at.X, at.Y)) return;
            up = Vector3.Normalize(Vector3.Lerp(Vector3.UnitY, up, .85f) + new Vector3(dice.Swing(.2f), 0, dice.Swing(.2f)));
            var axis = Vector3.Cross(Vector3.UnitY, up); float bend = Asin(Min(1, axis.Length())); var turn = (bend > 1e-4f ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), bend) : Quaternion.Identity) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
            var middle = new Vector3(at.X, rest + size.Y * (kind == Kind.Dressed ? .40f : .34f), at.Y); stones.Add(new(middle, size, turn, ++seed, kind)); Raise(middle, size, yaw, up);
        }
        // The height that something lies at, and the way it leans there.
        float Rest(Vector3 at, Vector3 size, float yaw, float share, out Vector3 up)
        {
            List<float> found = []; float sx = 0, sz = 0, sxx = 0, szz = 0; Over(at, size, yaw, (i, dx, dz) => { float h = top[i]; found.Add(h); sx += h * dx; sz += h * dz; sxx += dx * dx; szz += dz * dz; });
            if (found.Count == 0) { up = Vector3.UnitY; return Bed(at.X, at.Z) - Lower(at.X); }
            var slope = new Vector2(sxx > 1e-4f ? sx / sxx : 0, szz > 1e-4f ? sz / szz : 0); if (slope.Length() > .8f) slope *= .8f / slope.Length(); up = Vector3.Normalize(new(-slope.X, 1, -slope.Y)); found.Sort(); return found[Math.Min(found.Count - 1, (int)(found.Count * share))];
        }
        void Raise(Vector3 at, Vector3 size, float yaw, Vector3 up) => Over(at, size, yaw, (i, dx, dz) => top[i] = Max(top[i], at.Y + size.Y * .5f - (up.X * dx + up.Z * dz) / Max(.35f, up.Y)));
        void Over(Vector3 at, Vector3 size, float yaw, Action<int, float, float> each)
        {
            float r = .5f * Sqrt(size.X * size.X + size.Z * size.Z), s = Sin(yaw), c = Cos(yaw);
            for (int j = Math.Max(0, (int)((at.Z - r - North) / Cell)); j < Along && North + j * Cell <= at.Z + r; j++) for (int i = Math.Max(0, (int)((at.X - r - West) / Cell)); i < Across && West + i * Cell <= at.X + r; i++)
            {
                float dx = West + i * Cell - at.X, dz = North + j * Cell - at.Z; if (Abs(dx * c - dz * s) <= size.X * .5f && Abs(dx * s + dz * c) <= size.Z * .5f) each(j * Across + i, dx, dz);
            }
        }
    }

    private const float East = WardHalf + WallThick;
    // The ground outside the wall drops away.
    private static float Lower(float x) => x > WardHalf ? 2.4f * Relief.Smooth(25, 29, x) + .2f : 0;

    /// <summary>The heap and every stone at its foot that is too high to step over.</summary>
    public static void Solids(Level level)
    {
        for (float z = Curtain.BreachZ - 5; z < Curtain.BreachZ + 5; z++) for (float x = 16.5f; x < WardHalf; x++) { float h = Curtain.Heap(x + .5f, z + .5f); if (h > .12f) level.Box(x, x + 1, -.5f, h, z, z + 1); }
        foreach (var s in Lie.Stones)
        {
            float ground = Curtain.Heap(s.At.X, s.At.Z), high = s.At.Y + s.Size.Y * .46f; if (s.Kind == Kind.Bit || s.At.X > WardHalf || ground > .9f || high - ground < .26f) continue;
            var x = Vector3.Transform(Vector3.UnitX, s.Turn); var z = Vector3.Transform(Vector3.UnitZ, s.Turn); float wide = .43f * (Abs(x.X) * s.Size.X + Abs(z.X) * s.Size.Z), deep = .43f * (Abs(x.Z) * s.Size.X + Abs(z.Z) * s.Size.Z); level.Box(s.At.X - wide, s.At.X + wide, -.5f, high, s.At.Z - deep, s.At.Z + deep);
        }
        foreach (var p in Lie.Pieces) level.Box(p.At.X - .5f, p.At.X + .5f, -.5f, p.At.Y + .3f, p.At.Z - .55f, p.At.Z + .55f);
    }

    public static void Build(Masonry st)
    {
        foreach (var s in Lie.Stones)
        {
            var dice = new Dice(s.Seed); float number = dice.Next(); var skin = new Skin(1, .5f, number);
            if (s.Kind == Kind.Dressed) { bool split = dice.Chance(.35f); var cut = Cut(ref dice, s.Size, split ? .10f : .42f, split); st.Work(s.At, (shape, level) => shape.Hew(s.Size, p => s.At + Vector3.Transform(cut(p), s.Turn), skin, s.Seed, level, .028f, .014f, .45f), dice.Chance(.72f) ? null : StoneLook.Rubble); }
            else
            {
                // Two or three breaks across, and no two sides of the same length.
                var one = Cut(ref dice, s.Size, .24f, false); var two = Cut(ref dice, s.Size, .30f, false); var three = Cut(ref dice, s.Size, .34f, true); float slant = dice.Swing(.5f), narrow = dice.Range(0, .5f); bool small = s.Kind == Kind.Bit;
                Vector3 Break(Vector3 p) { p.X *= 1 - narrow * (p.Z / s.Size.Z + .5f); p.Z += slant * p.Y; return s.At + Vector3.Transform(three(two(one(p))), s.Turn); }
                st.Work(s.At, (shape, level) => { if (small && level == 2) return; shape.Hew(s.Size, Break, skin, s.Seed, small ? Math.Max(1, level) : level, .022f, .03f, .7f, .10f); }, dice.Chance(.6f) ? StoneLook.Rubble : null);
            }
        }
        foreach (var p in Lie.Pieces) Build(st, p);
    }

    // A break: whatever sticks out beyond a slanted plane is gone.
    private static Func<Vector3, Vector3> Cut(ref Dice dice, Vector3 size, float inside, bool end)
    {
        float a = dice.Range(0, Tau); var n = Vector3.Normalize(end ? new Vector3(dice.Chance(.5f) ? 1 : -1, dice.Swing(.5f), dice.Swing(.5f)) : new Vector3(Sin(a), dice.Swing(.8f) + .3f, Cos(a))); float reach = inside * (Abs(n.X) * size.X + Abs(n.Y) * size.Y + Abs(n.Z) * size.Z), shift = dice.Range(0, 50);
        return p => { float over = Vector3.Dot(p, n) - reach - .022f * Relief.Noise(p * 7 + new Vector3(shift), 17); return over > 0 ? p - n * over : p; };
    }

    // Courses of dressed stone in front, and behind them the field stones that filled the wall. Its outline is torn.
    private static void Build(Masonry st, Piece piece)
    {
        var dice = new Dice(piece.Seed); int rows = (int)Round(piece.Tall / Course); uint seed = piece.Seed * 100;
        for (int layer = 0; layer < 2; layer++) for (int row = 0; row < rows; row++)
        {
            float y = (row + .5f - rows * .5f) * Course, bulge = 1 - .34f * Pow(Abs(y) / (piece.Tall * .5f), 2), end = piece.Wide * .5f * bulge * (layer == 0 ? 1 : .9f), u = -end - dice.Range(0, .22f);
            while (u < end - .1f)
            {
                float wide = layer == 0 ? dice.Range(.42f, .80f) : dice.Range(.24f, .42f); if (u + wide > end + .28f) wide = Max(.24f, end + .1f - u); var size = layer == 0 ? new Vector3(wide - .016f, Course - .016f, .34f) : new Vector3(wide * 1.05f, Course * dice.Range(.85f, 1.02f), .36f);
                bool edge = u <= -end || u + wide >= end; var middle = new Vector3(u + wide / 2, y + (layer == 0 ? 0 : dice.Swing(.05f)), layer == 0 ? Thick * .5f - .17f : -Thick * .5f + .15f); var lean = layer == 0 ? Quaternion.CreateFromYawPitchRoll(dice.Swing(.02f), dice.Swing(.02f), dice.Swing(.012f)) : Quaternion.CreateFromYawPitchRoll(dice.Swing(.3f), dice.Swing(.2f), dice.Swing(.3f)); u += wide;
                var at = piece.At + Vector3.Transform(middle, piece.Turn); var turn = piece.Turn * lean; uint s = ++seed; var cut = Cut(ref dice, size, layer == 0 && !edge ? .47f : .28f, edge); st.Work(at, (shape, level) => shape.Hew(size, p => at + Vector3.Transform(cut(p), turn), new(1, .5f, new Dice(s).Next()), s, level, .026f, .014f, .4f), layer == 0 ? null : StoneLook.Rubble);
            }
        }
        // The mortar that holds it together shows as a dark bed in the joints.
        var place = Matrix4x4.CreateFromQuaternion(piece.Turn) * Matrix4x4.CreateTranslation(piece.At); var bed = new Vector3(piece.Wide * .72f, piece.Tall * .84f, Thick * .55f); st.Work(piece.At, (shape, level) => shape.Hew(bed, p => Vector3.Transform(p, place), new(.45f, .4f, .3f, 0), piece.Seed, Math.Max(1, level), .05f, .03f, .5f), StoneLook.Rubble);
    }
}
