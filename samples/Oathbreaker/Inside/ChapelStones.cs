using System.Numerics;
using static MantisProject.Layout;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Where every stone, beam, pew and candle of the chapel is.</summary>
internal static class ChapelStones
{
    public readonly record struct Piece(int Cell, string Name, Matrix4x4 Place, Vector4 Tint);
    /// <summary>The chapel, and the stairs behind its northern door.</summary>
    public static readonly List<Piece> All = [], Stairs = [];
    public static readonly List<Fire> Flames = [], StairFlames = [];
    private static bool _stairs;
    /// <summary>The columns of the arcades. The first and the last stand half in the walls, and four of the eastern ones have fallen.</summary>
    public static readonly List<(int Side, float Z)> Columns = [];
    /// <summary>Pews: the middle of the foot, the turn, whether one end has burnt away, and whether it lies on its back.</summary>
    public static readonly (Vector3 At, float Turn, bool Burnt, bool Over)[] Pews =
    [
        (new(-3.55f, 0, -14.9f), .04f, false, false), (new(-3.70f, 0, -16.6f), -.10f, true, false), (new(3.45f, 0, -15.0f), -.05f, true, false), (new(3.75f, 0, -16.9f), .16f, false, false), (new(-3.30f, 0, -19.4f), .42f, true, false),
        (new(4.15f, 0, -19.3f), -.38f, false, true), (new(4.60f, 0, -22.0f), 1.25f, true, false), (new(-3.95f, 0, -22.6f), PI + .30f, true, true), (new(4.9f, 0, -25.4f), 1.02f, true, false),
    ];
    /// <summary>The same pews as pieces of <see cref="All"/>.</summary>
    public static readonly Piece[] Benches = new Piece[Pews.Length];
    /// <summary>The pews as things that break: two ends, the halves of the seat and of the back, and the rail to kneel on.</summary>
    public static Wreck.Thing[] Brittle => [.. Pews.Select((p, i) => new Wreck.Thing(p.At, p.Turn, new(p.Burnt ? 1.0f : 1.3f, p.Over ? .6f : .95f, .36f), "timber", [.. Enumerable.Range(0, 7).Where(k => !p.Burnt || k != 1).Select(k => new Wreck.Part($"pew{(p.Burnt ? 1 : 0)}_{k}", Benches[i].Place, Benches[i].Tint))], p.Burnt ? [0] : [0, 1]))];
    /// <summary>The saint that stands on the ground, between two columns of the eastern arcade.</summary>
    public static readonly Vector3 Fallen = new(7.75f, 0, -20.75f);

    public static float Any(float a, float b = 0, float c = 0) { float s = Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f; return s - Floor(s); }
    private static int Cell(float x, float z) => (x < 0 ? 0 : 1) + 2 * Math.Clamp((int)((ChapelSouth - z) / 7), 0, 3);
    /// <summary>Set a stone. Soot lies thicker the higher it stands.</summary>
    private static void Stone(string name, Matrix4x4 place, float soot = 0, float dust = .35f, float wet = 0) => (_stairs ? Stairs : All).Add(new(Cell(place.M41, place.M43), name, place, new(Any(place.M41, place.M42, place.M43), soot + .30f * Math.Clamp((place.M42 - 3) / 12, 0, 1), dust, wet)));
    private static void Thing(string name, Matrix4x4 place, float burnt = 0, float dust = .4f, float lit = 0) => (_stairs ? Stairs : All).Add(new(Cell(place.M41, place.M43), name, place, new(Any(place.M43, place.M41, place.M42), burnt, dust, lit)));
    private static void Light(string name, Matrix4x4 place, float bright = 1.5f) { Thing(name, place, 0, .1f, 1); foreach (var fire in Candlelight.Of(name, place)) (_stairs ? StairFlames : Flames).Add(fire with { Light = fire.Light * bright }); }
    /// <summary>A piece that runs along a wall: side -1 is the western wall, looking east, 1 the eastern.</summary>
    private static Matrix4x4 Beside(int side, float x, float y, float z) => CreateRotationY(side < 0 ? PI / 2 : -PI / 2) * CreateTranslation(side * x, y, z);
    private static readonly Matrix4x4 Mirror = CreateScale(-1, 1, 1);

    static ChapelStones() { Walls(); Arcades(); Ground(); Roof(); Furniture(); Lights(); _stairs = true; Climb(); }

    private static void Walls()
    {
        foreach (int side in (int[])[-1, 1])
        {
            foreach (float z in ChapelPlan.Windows)
            {
                Stone("wall_foot", CreateScale(.875f, 1, 1) * Beside(side, ChapelHalf, 0, z), .05f); Stone("wall_plain", CreateScale(.875f, 1, 1) * Beside(side, ChapelHalf, -4.2f, z), .12f);
                if (side < 0 && z > -16) { Stone("chapel_bridge", Mirror * Beside(side, ChapelHalf, 0, z)); continue; }
                Stone("chapel_window", Beside(side, ChapelHalf, 0, z)); Stone("chapel_window", Mirror * Beside(side, ChapelHalf, 0, z)); Stone($"chapel_net{Broken(side, z)}", CreateTranslation(0, 0, -.55f) * Beside(side, ChapelHalf, 0, z));
            }
            // Shafts stand on the gallery against the wall and carry the beams of the roof.
            foreach (float z in (float[])[-19, -26, -33]) Shaft(new(side * (ChapelHalf - .02f), Gallery, z), .36f, .40f, 10, 6.9f, .20f);
            var half = CreateScale(side, 1, 1); Matrix4x4 south = CreateRotationY(PI) * CreateTranslation(0, 0, ChapelSouth), north = CreateTranslation(0, 0, ChapelNorth);
            foreach (string name in (string[])["chapel_door", "chapel_great", "chapel_gable"]) Stone(name, half * south, name == "chapel_gable" ? .5f : .1f); foreach (string name in (string[])["chapel_north", "chapel_plain", "chapel_gable"]) Stone(name, half * north, name == "chapel_gable" ? .5f : .1f);
        }
        Stone("chapel_wreck", CreateTranslation(0, 0, -.55f) * CreateRotationY(PI) * CreateTranslation(0, 0, ChapelSouth));
    }
    /// <summary>One for the windows that were hit, zero for those that only lost panes.</summary>
    public static int Broken(int side, float z) => side < 0 ? z < -30 ? 0 : 1 : z > -20 || z < -34 ? 0 : 1;

    // The hall's pillars at a smaller scale: base, drums and capital up to a height.
    private static void Shaft(Vector3 foot, float wide, float flat, int drums, float tall, float soot = 0)
    {
        int id = (int)(Any(foot.X, foot.Z) * 97); float y = 0, drum = (tall - (HallPlan.Base + HallPlan.Capital) * flat) / drums / HallPlan.Drum; void Lay(string name, float high, float turn) { Stone(name, CreateScale(wide, high, wide) * CreateRotationY(turn) * CreateTranslation(foot + new Vector3(0, y, 0)), soot); }
        Lay("base", flat, PI / 2 * (id % 4)); y += HallPlan.Base * flat; for (int k = 0; k < drums; k++) { Lay($"course{(id + k * 2) % 5}", drum, PI / 2 * ((id + k * 3) % 4)); y += HallPlan.Drum * drum; } Lay("capital", flat, 0);
    }

    private static void Arcades()
    {
        foreach (int side in (int[])[-1, 1]) for (int k = 0; k <= 8; k++)
        {
            float z = ChapelSouth - ChapelPlan.Bay * k; bool fallen = side > 0 && k is > 4 and < 8; if (!fallen) { Columns.Add((side, z)); Shaft(new(side * ChapelPlan.ArcadeX, 0, z), .46f, .50f, 6, ChapelPlan.Spring); }
            if (k is > 0 and < 8 && !fallen) Saint(side, z, k);
            if (k == 8) continue; float middle = z - ChapelPlan.Bay / 2, north = z - ChapelPlan.Bay; Matrix4x4 There(float at, bool toNorth) => CreateRotationY(toNorth ? PI / 2 : -PI / 2) * CreateTranslation(side * ChapelPlan.ArcadeX, 0, at);
            if (side > 0 && k >= 4)
            {
                // The fire has brought four bays of the eastern gallery down. Its ends hang in the air.
                if (k == 4) { Stone("chapel_arch2", There(z, true), .3f); Stone("chapel_deck2", Mirror * Beside(1, ChapelHalf, Gallery, middle), .3f); } if (k == 7) { Stone("chapel_arch2", There(north, false), .3f); Stone("chapel_deck2", Beside(1, ChapelHalf, Gallery, middle), .3f); } continue;
            }
            Stone($"chapel_arch{(int)(Any(k, side) * 1.99f)}", There(z, true)); Stone($"chapel_arch{(int)(Any(side, k) * 1.99f)}", There(north, false)); Stone($"chapel_deck{(k + side + 1) / 2 % 2}", Beside(side, ChapelHalf, Gallery, middle), 0, .7f);
            // West of the slide the rail is broken on both sides of the gap.
            var rail = Beside(side, ChapelPlan.ArcadeX, Gallery, middle); if (side < 0 && k == 1) Stone("chapel_rail1", Mirror * rail); else if (side < 0 && k == 2) Stone("chapel_rail1", rail); else if (side > 0 && k == 3) Stone("chapel_rail1", rail); else Stone("chapel_rail0", Any(k, side, 3) > .5f ? Mirror * rail : rail);
        }
    }
    // Saints lean out from the columns toward the nave. Two consoles have lost theirs.
    private static void Saint(int side, float z, int k)
    {
        const float y = 2.65f; var place = Beside(side, 6.30f, y, z); Stone("console", place, 0, .3f); Stone("canopy", Beside(side, 6.37f, y + 2.10f, z), .15f, .5f); if (side < 0 && k == 3 || side > 0 && k == 4) return;
        int which = side < 0 ? (k * 2 + 1) % 3 : (k * 2) % 3; Stone($"saint{which}", (which != 0 && Any(k, side, 9) > .5f ? Mirror : Identity) * CreateRotationY((Any(k, 2, side) - .5f) * .3f) * place, .05f, .45f);
    }

    private static void Ground()
    {
        for (int row = 0; row < 8; row++) for (int column = 0; column < 5; column++)
        {
            float x = (column - 2) * 3.6f, z = ChapelSouth - 1.75f - row * 3.5f; if (column == 4 && row is >= 4 and <= 6) continue; int pick = (int)(Any(row, column, 6) * 3.4f); bool turned = Any(column, row) > .5f;
            Stone($"floor{pick}", CreateRotationY(turned ? PI : 0) * CreateScale(.9f, 1, .875f) * CreateTranslation(x, 0, z), 0, Abs(x) < 4 ? -.7f : .22f, .10f);
        }
        // Strips around the hole in which the crypt's stairs come up.
        void Strip(float west, float east, float south, float north, bool along) { float wide = east - west, deep = south - north, length = along ? deep : wide, over = along ? wide : deep; int n = Math.Max(1, (int)Round(length / 2)), m = Math.Max(1, (int)Round(over)); for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) Stone($"chapel_floor{(i + j) % 2}", CreateScale(length / n / 2, 1, over / m) * CreateRotationY(along ? PI / 2 : 0) * CreateTranslation(along ? west + (j + .5f) * over / m : west + (i + .5f) * length / n, 0, along ? south - (i + .5f) * length / n : south - (j + .5f) * over / m), 0, .3f, .1f); }
        Strip(5.4f, 6, -26, -36.5f, true); Strip(8, 9, -26, -36.5f, true); Strip(6, 8, -26, -28, false); Strip(6, 8, -36, -36.5f, false);
        // A low pierced wall keeps people from falling in.
        foreach (float x in (float[])[5.87f, 8.13f]) for (int i = 0; i < 4; i++) Stone("chapel_curb", CreateScale(1, .88f, 1) * CreateRotationY(PI / 2) * CreateTranslation(x, 0, -29 - 2 * i)); Stone("chapel_curb", CreateScale(1.13f, .88f, 1) * CreateTranslation(7, 0, -27.87f));
        // What fell from the gallery has been thrown against the wall and into the corner.
        for (int i = 0; i < 34; i++)
        {
            float a = Any(i, 1), b = Any(i, 2), size = .7f + .8f * Any(i, 3); var at = i < 20 ? new Vector3(8.45f + .45f * a, .12f, -28.3f - 9 * b) : i < 28 ? new(5.6f + 3 * a, .13f, -26.4f - .9f * b) : new(5.2f + .5f * a, .10f, -30 - 5 * b); string name = i % 9 == 4 ? "bit_slim" : i % 9 == 7 ? "bit_heavy" : i == 21 ? "quarter0" : $"shard{i % 6}";
            Stone(name, CreateScale(name.StartsWith("shard") ? size : .75f) * CreateFromYawPitchRoll(Any(i, 5) * 6, name.StartsWith("bit") ? 1.45f : Any(i, 6) * 3, Any(i, 7) * 3) * CreateTranslation(at), .25f, .5f);
        }
        for (int i = 0; i < 16; i++) { float a = Any(i, 11), b = Any(i, 12); Stone($"shard{i % 6}", CreateScale(.35f + .5f * Any(i, 13)) * CreateFromYawPitchRoll(a * 6, b * 3, a * 3) * CreateTranslation(-8.4f + 4.2f * a, .05f, -17 - 13 * b), .3f, .5f); }
    }

    private static void Between(string name, Vector3 from, Vector3 to, float natural, float burnt = .95f, float thick = 1, float roll = 0)
    {
        var along = Vector3.Normalize(to - from); var up = Abs(along.Y) > .98f ? Vector3.UnitZ : Vector3.UnitY; var side = Vector3.Normalize(Vector3.Cross(along, up)); up = Vector3.Cross(side, along);
        Thing(name, CreateScale(Vector3.Distance(from, to) / natural, thick, thick) * CreateRotationX(roll) * new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, side.X, side.Y, side.Z, 0, from.X, from.Y, from.Z, 1), burnt, .25f);
    }
    private static void Roof()
    {
        // Five trusses under the rafters. The middle one has burnt through, and its halves point at each other.
        foreach (float z in (float[])[-12.5f, -19, -26, -33, -39.5f])
        {
            bool broken = z == -26; const float tie = 15.12f; float Under(float x) => 25.55f - 1.038f * Abs(x);
            foreach (int s in (int[])[-1, 1])
            {
                if (!broken) { Between("beam0", new(s * 9, tie, z), new(s * 4.5f, tie, z), 4.5f, thick: 1.15f); Between("beam0", new(s * 4.5f, tie, z), new(0, tie, z), 4.5f, thick: 1.15f); } else Between(s < 0 ? "beam1" : "beam1", new(s * 9, tie, z), new(s * (s < 0 ? 4.6f : 5.9f), tie - .1f, z), 3.6f, thick: 1.15f);
                Between("beam0", new(s * 8.7f, Under(8.7f), z), new(s * 4.4f, Under(4.4f), z), 4.5f); if (!broken || s < 0) Between("beam0", new(s * 4.4f, Under(4.4f), z), new(0, Under(0), z), 4.5f); else Between("beam1", new(s * 4.4f, Under(4.4f), z), new(s * 1.6f, Under(1.6f), z), 3.6f);
                Between("beam2", new(s * 8.55f, tie, z), new(s * 8.55f, Under(8.55f), z), 2.2f); if (!broken) Between("beam0", new(s * .15f, 17.6f, z), new(s * 4.3f, Under(4.3f) - .1f, z), 4.5f, thick: .8f); if (!broken) Between("beam2", new(s * 4.6f, tie, z), new(s * 4.6f, Under(4.6f), z), 2.2f, thick: .8f);
            }
            if (!broken) { Between("beam0", new(0, tie, z), new(0, 20.3f, z), 4.5f, thick: 1.05f, roll: PI / 2); Between("beam0", new(0, 20.3f, z), new(0, 25.6f, z), 4.5f, thick: 1.05f, roll: PI / 2); }
        }
        // The slide: a piece of roof that lies between the broken rail and the floor, with beams beside and under it.
        Vector3 top = new((ChapelPlan.SlideWest + ChapelPlan.SlideEast) / 2, Gallery, ChapelPlan.SlideTop), foot = top with { Y = 0, Z = ChapelPlan.SlideFoot }; var way = foot - top; float length = way.Length(), tilt = Atan2(-way.Y, -way.Z); const int parts = 6;
        for (int i = 0; i < parts; i++) Thing($"slates{i % 2}", CreateScale(i is 2 or 5 ? -1 : 1, 1, length / parts / 2.4f) * CreateRotationY(PI) * CreateRotationX(-tilt) * CreateTranslation(Vector3.Lerp(top, foot, (i + .5f) / parts) + new Vector3(.02f * (i % 3 - 1), -.012f, 0)), .42f, .7f);
        Between("beam0", new(top.X - .95f, 8.15f, -17.4f), new(top.X - 1.02f, 1.9f, -26.5f), 4.5f, roll: .3f); Between("beam1", new(top.X + .98f, .16f, -30.4f), new(top.X + .85f, 4.9f, -22.4f), 3.6f, roll: .5f);
        Between("beam2", new(-7.2f, .18f, -27.7f), new(-5.1f, .20f, -28.9f), 2.2f); Between("beam1", new(8.5f, 7.6f, -27.5f), new(4.6f, .17f, -26.7f), 3.6f, roll: .2f); Between("beam1", new(8.6f, .20f, -37.6f), new(5.6f, .19f, -38.9f), 3.6f); Between("beam1", new(2.2f, .17f, -26.0f), new(5.9f, .18f, -23.6f), 3.6f, roll: .7f);
        Between("beam0", new(-8.6f, .2f, -14.2f), new(-8.1f, 4.6f, -13.0f), 4.5f, roll: .4f);
    }

    private static void Furniture()
    {
        foreach (var (at, turn, burnt, over) in Pews) Thing(burnt ? "pew1" : "pew0", (over ? CreateRotationX(PI / 2 - .06f) * CreateTranslation(0, .43f, 0) : Identity) * CreateRotationY(turn) * CreateTranslation(at), burnt ? .62f : .30f, .55f);
        for (int i = 0; i < Benches.Length; i++) Benches[i] = All[All.Count - Benches.Length + i];
        Thing("loft", CreateTranslation(0, ChapelPlan.Loft, ChapelNorth), .10f, .4f); Thing("organ", CreateScale(1.06f, 1, 1) * CreateTranslation(0, ChapelPlan.Loft, ChapelNorth + .06f), .06f, .35f);
        // The saint that the story reads from.
        Stone("base", CreateScale(.58f, .62f, .58f) * CreateTranslation(Fallen)); Stone("saint2", CreateScale(1.14f) * CreateRotationY(-PI / 2 - .12f) * CreateTranslation(Fallen + new Vector3(0, .69f, 0)), 0, .4f);
        // One came down from its console and broke on the floor.
        Stone("saint0", CreateRotationX(-PI / 2) * CreateRotationY(2.3f) * CreateTranslation(-7.7f, .27f, -21.4f), .1f, .6f);
    }

    private static void Lights()
    {
        void Hill(int which, float x, float y, float z, float bright = 1.25f) => Light($"hill{which}", CreateRotationY(Any(x, z) * 6) * CreateTranslation(x, y, z), bright);
        foreach (var (name, at, _) in Braziers) if (name == "chapel") Light("brazier", CreateTranslation(at), 1);
        // Two trees beside the northern door, and candles on the loft that light the ribs from below.
        foreach (int s in (int[])[-1, 1]) { Light("tree", CreateRotationY(s * .3f) * CreateTranslation(s * 2.75f, 0, -38.95f), 1.1f); Hill(s < 0 ? 1 : 0, s * 1.75f, ChapelPlan.Loft, -38.72f, 1.9f); }
        // At the feet of the saints.
        Hill(1, 6.95f, 0, -20.45f); Hill(2, 7.1f, 0, -21.3f); Hill(0, -6.15f, 0, -32.9f); Hill(2, -6.1f, 0, -36.3f); Hill(2, 6.2f, 0, -18.75f); Hill(0, -6.2f, 0, -15.2f); Hill(2, 6.15f, 0, -12.9f);
        // Around the way up from the crypt, and up on the gallery beside the way in.
        Hill(0, 5.45f, 0, -36.75f); Hill(2, 8.55f, 0, -36.4f); Hill(2, -8.55f, Gallery, -17.6f); Hill(0, -8.6f, Gallery, -13.6f); Hill(2, -8.6f, Gallery, -24.6f);
    }

    /// <summary>The stairs from the chapel to the great hall: twelve broad steps under one vault, a crown of candles in the middle.</summary>
    private static void Climb()
    {
        const float south = ChapelNorth - 1, north = HallSouth + 1.15f, steps = ChapelNorth - 2;
        for (int i = 0; i < 12; i++) for (int k = 0; k < 4; k++) Stone($"crypt_step{(i + k) & 1}", CreateScale(((i + k) / 2 & 1) == 0 ? .8333f : -.8333f, 1, 1.5f) * CreateTranslation((k - 1.5f) * 2.5f, (i + .5f) * CryptPlan.Riser, steps - i * .5f), .05f, .3f, .1f);
        for (int k = 0; k < 5; k++) Stone($"chapel_floor{k & 1}", CreateScale(1, 1, 2) * CreateTranslation(-4 + 2 * k, 0, steps + .98f), 0, .3f, .1f); for (int k = 0; k < 2; k++) Stone($"chapel_floor{k & 1}", CreateScale(.8f, 1, 1.1f) * CreateTranslation(k == 0 ? -.8f : .8f, 0, ChapelNorth - .5f), 0, .2f, .1f);
        foreach (int side in (int[])[-1, 1])
        {
            Stone("ante_wall", CreateScale(-side, 1, 1) * Beside(side, AnteHalf, 0, (south + HallSouth) / 2), .1f);
            Stone(side < 0 ? "mural0" : "mural1", CreateScale(-side, 1, 1) * Beside(side, AnteHalf, 0, (south + HallSouth) / 2), 0, 0);
            var half = CreateScale(side, 1, 1); Stone("ante_door", half * CreateRotationY(PI) * CreateTranslation(0, 0, south), .1f); Stone("ante_gate", CreateScale(side, 1.06f, 1) * CreateTranslation(0, 1.58f, north), .1f);
            foreach (float z in (float[])[south - .42f, north + .42f]) { Shaft(new(side * 4.66f, z < -44 ? 1.55f : 0, z), .34f, .38f, z < -44 ? 6 : 8, z < -44 ? 4.0f : 5.55f, .1f); Stone("crypt_band_short", CreateScale(side * 5 / 3f, 1.25f, 1) * CreateTranslation(0, 3.1f, z), .3f, 0); }
            foreach (int way in (int[])[-1, 1]) { Stone("crypt_vault_short", CreateScale(side * 5 / 3f, 1.25f, way * 1.02f) * CreateTranslation(0, 3.1f, (south + north) / 2), .3f, 0); Stone("crypt_band_short", CreateScale(way * 1.02f, 1.25f, 1) * CreateRotationY(PI / 2) * CreateTranslation(side * 4.95f, 3.1f, (south + north) / 2), .3f, 0); }
        }
        float middle = (south + north) / 2; Light("crown", CreateRotationY(.2f) * CreateTranslation(0, 5.5f, middle), 1.9f); for (float y = 7.47f; y < 8.7f; y += .5f) Thing("chain", CreateTranslation(0, y, middle), 0, .2f, 1);
        foreach (int side in (int[])[-1, 1]) foreach (var (which, step) in ((int, int)[])[(1, 1), (2, 5), (0, 9)]) Light($"hill{(which + (side > 0 ? 1 : 0)) % 3}", CreateRotationY(step * side) * CreateTranslation(side * 4.45f, (step + .5f) * CryptPlan.Riser, steps - .26f - step * .5f), .8f);
    }
}
