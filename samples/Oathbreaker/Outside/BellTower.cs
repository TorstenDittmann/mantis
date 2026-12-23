using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The bell tower at the end of the west wall: a room at the height of the walkway, the bell above it, and the bridge to the chapel's gallery.</summary>
internal sealed class BellTower
{
    private const float Thick = .9f, DoorX = -23.25f, DoorHalf = .78f, DoorJamb = 1.75f, DoorRise = 1.05f, MidX = (TowerWest + TowerEast) / 2, MidZ = (TowerNorth + TowerSouth) / 2, Axle = 19.75f, HoleHalf = 1.25f;
    private const float Sill = 16.3f, Jamb = 4.1f, Rise = 1.35f, LightHalf = .66f, LightAt = 1.45f;
    // One beside the door shows the way from the ward and from the walkway, one inside shows the way to the roof bridge.
    private static readonly (Vector3 At, Vector3 Out)[] Torches = [(new(-21.72f, Walk + 2.2f, TowerSouth), Vector3.UnitZ), (new(TowerEast - Thick, Walk + 2.3f, RoofBridgeZ + 1.7f), -Vector3.UnitX)];
    private static readonly Vector3 Hearth = new(-27.4f, Walk, -13.6f), Rope = new(MidX + .98f, 0, MidZ + .1f), Fallen = new(-25.2f, Walk, -18.45f); private const float Lean = .13f;
    private float _angle, _speed, _before; private Mesh? _bell, _yoke, _clapper, _rope;

    public void Reset() => _angle = _speed = _before = 0;

    public static void Solids(Level level)
    {
        level.Box(TowerWest, TowerEast, -12, Walk, TowerNorth, TowerSouth); float door = Walk + DoorJamb + .75f;
        level.Box(TowerWest, TowerWest + Thick, Walk, TowerTop, TowerNorth, TowerSouth); level.Box(TowerWest, TowerEast, Walk, TowerTop, TowerNorth, TowerNorth + Thick);
        level.Box(TowerWest, DoorX - DoorHalf, Walk, TowerTop, TowerSouth - Thick, TowerSouth); level.Box(DoorX + DoorHalf, TowerEast, Walk, TowerTop, TowerSouth - Thick, TowerSouth); level.Box(DoorX - DoorHalf, DoorX + DoorHalf, door, TowerTop, TowerSouth - Thick, TowerSouth);
        level.Box(TowerEast - Thick, TowerEast, Walk, TowerTop, TowerNorth, RoofBridgeZ - DoorHalf); level.Box(TowerEast - Thick, TowerEast, Walk, TowerTop, RoofBridgeZ + DoorHalf, TowerSouth); level.Box(TowerEast - Thick, TowerEast, door, TowerTop, RoofBridgeZ - DoorHalf, RoofBridgeZ + DoorHalf);
        level.Box(TowerWest, TowerEast, BellFloor - .3f, BellFloor, TowerNorth, TowerSouth);
        level.Box(TowerEast, -ChapelHalf - 1, Walk - .6f, Walk, RoofBridgeZ - RoofBridgeHalf, RoofBridgeZ + RoofBridgeHalf);
    }

    public static void Things(Level level)
    {
        level.Box(Hearth.X - .3f, Hearth.X + .3f, Walk, Walk + 1, Hearth.Z - .3f, Hearth.Z + .3f); level.Box(Fallen.X - .5f, Fallen.X + .5f, Walk, Walk + .85f, Fallen.Z - .5f, Fallen.Z + .45f);
    }

    public void Tick(World world)
    {
        _before = _angle; foreach (var cue in world.Cues) if (cue.Name == "bell") _speed += (_angle < 0 ? -1 : 1) * 1.15f * Math.Clamp(cue.Strength, .1f, 2);
        // A heavy pendulum, 1/60 of a second at a time.
        _speed += (-6.2f * Sin(_angle) - .16f * _speed) / 60; _angle = Math.Clamp(_angle + _speed / 60, -1.3f, 1.3f);
    }

    private static bool AtRope(Vector3 feet) => Abs(feet.Y - Walk) < .5f && new Vector2(feet.X - Rope.X, feet.Z - Rope.Z).Length() < 1.25f;
    public static string? Offer(Vector3 feet) => AtRope(feet) ? "Ring the bell" : null;
    public static void Use(World world, Vector3 feet) { if (!AtRope(feet)) return; world.Say("bell", new(MidX, Axle - 1, MidZ), Vector3.UnitZ, 1.6f, "hero"); world.Facts.Add("bell-rang"); }

    public void Draw(Scene scene, in Sight sight, float blend)
    {
        var axle = new Vector3(MidX, Axle, MidZ); if (Vector3.DistanceSquared(sight.Eye, axle) > 160 * 160) return;
        if (_bell == null) { Shape bell = new(), yoke = new(), clapper = new(), rope = new(); Cast(bell, .92f, 1.62f, 96, new(0, -.42f - 1.62f, 0)); Yoke(yoke); Timber.Round(clapper, 0, [new(0, 0, 0), new(0, -1.35f, 0)], .025f, .03f, 5); Crag.Boulder(clapper, new(0, -1.42f, 0), new(.17f, .20f, .17f), 6, 1); Timber.Round(rope, 0, [new(0, 0, 0), new(.01f, -3.6f, .02f), new(0, -9.1f, 0)], .017f, .017f, 8, cell: .5f); for (int k = 0; k < 9; k++) Timber.Ring(rope, 0, new(0, -9.1f - k * .035f, 0), Vector3.UnitY, .018f, .034f, .034f, 9, round: 1); _bell = bell.Finish(StoneLook.Bronze); _yoke = yoke.Finish(StoneLook.Wood); _clapper = clapper.Finish(StoneLook.Iron); _rope = rope.Finish(StoneLook.Rope); }
        float a = float.Lerp(_before, _angle, blend); var turn = Matrix4x4.CreateRotationX(a) * Matrix4x4.CreateTranslation(axle); void Add(Mesh mesh, Matrix4x4 at) => scene.Batches.Add(new(mesh, [new(at, new(0, .85f, 1, .1f))]));
        Add(_bell!, turn); Add(_yoke!, turn); Add(_clapper!, Matrix4x4.CreateRotationX(a * 1.25f) * Matrix4x4.CreateTranslation(axle - Vector3.Transform(new Vector3(0, .55f, 0), Matrix4x4.CreateRotationX(a)))); Add(_rope!, Matrix4x4.CreateTranslation(Rope.X, Axle - 1.1f - .95f * Sin(a), Rope.Z + 1.02f));
        sight.Fires.Add(new(Flame.Brazier, Hearth + new Vector3(0, Kit.BrazierFire, 0), .70f, Light: 1.9f)); foreach (var (at, outward) in Torches) sight.Fires.Add(new(Flame.Torch, at + Kit.TorchFire(outward)));
    }

    // From the lip to the crown: how far from the axis, how high, how sharp, how green. Three pairs of raised lines divide it, and the words stand between the lowest two.
    private static readonly (float R, float Y, float Edge, float Green)[] Profile = Turned(
        [(.855f, .030f, .5f, .3f), (.925f, .004f, .7f, .2f), (.975f, 0, .85f, .1f), (1, .018f, .9f, .1f), (.996f, .045f, .75f, .2f), (.965f, .085f, .5f, .4f), (.925f, .130f, .5f, .5f), (.893f, .172f, .45f, .6f), (.842f, .235f, .5f, .5f), (.795f, .300f, .45f, .6f), (.745f, .390f, .5f, .4f), (.704f, .480f, .5f, .4f), (.672f, .570f, .5f, .5f), (.652f, .640f, .45f, .6f), (.638f, .700f, .5f, .5f), (.626f, .760f, .45f, .7f), (.612f, .815f, .55f, .8f), (.585f, .862f, .6f, 1), (.530f, .905f, .6f, 1), (.440f, .935f, .5f, 1), (.250f, .955f, .5f, 1), (.100f, .962f, .5f, 1)],
        [(.172f, .013f, .007f), (.192f, .006f, .004f), (.300f, .013f, .007f), (.280f, .006f, .004f), (.632f, .010f, .006f), (.650f, .013f, .008f), (.668f, .010f, .006f), (.758f, .012f, .007f), (.776f, .006f, .004f)]);

    private static (float R, float Y, float Edge, float Green)[] Turned((float R, float Y, float Edge, float Green)[] line, (float Y, float Out, float Half)[] rings)
    {
        (float R, float Y, float Edge, float Green) At(float y) { int k = 1; while (k < line.Length - 1 && line[k].Y < y) k++; var (a, b) = (line[k - 1], line[k]); float t = Math.Clamp((y - a.Y) / (b.Y - a.Y), 0, 1); return (float.Lerp(a.R, b.R, t), y, float.Lerp(a.Edge, b.Edge, t), float.Lerp(a.Green, b.Green, t)); }
        var all = line.Where(p => p.Y < .1f || rings.All(r => Abs(r.Y - p.Y) > r.Half * 1.3f)).ToList();
        foreach (var (y, bulge, half) in rings) foreach (var (up, over, edge, green) in (ReadOnlySpan<(float, float, float, float)>)[(-1.15f, 0, .40f, 1), (-.95f, .10f, .5f, .9f), (-.62f, .78f, .7f, .4f), (0, 1, .85f, .2f), (.62f, .78f, .8f, .5f), (.95f, .10f, .5f, .9f), (1.15f, 0, .42f, .9f)]) { var p = At(y + up * half); all.Add((p.R + over * bulge, p.Y, edge, Max(green, p.Green))); }
        return [.. all.Take(6), .. all.Skip(6).OrderBy(p => p.Y)];
    }

    /// <summary>A bell with its mouth at the origin's height, thick at the lip. <see cref="Lettering.Bell"/> goes around it, with its beginning toward +Z.</summary>
    private static void Cast(Shape s, float r, float tall, int sides, Vector3 at)
    {
        var line = sides > 30 ? Profile : [.. Profile.Where((p, k) => k < 6 || k % 3 == 0 || k > Profile.Length - 4)];
        for (int face = 0; face < 2; face++)
        {
            bool outside = face == 0; int first = s.Vertices.Count, start = s.Indices.Count, n = line.Length;
            for (int k = 0; k < n; k++) for (int j = 0; j <= sides; j++) { float t = j * Tau / sides, q = line[k].R * r * (outside ? 1 : .92f) - (outside ? 0 : .012f), y = line[k].Y * tall - (outside ? 0 : .03f * line[k].Y * tall); s.Add(at + new Vector3(Sin(t) * q, y, Cos(t) * q), Vector3.UnitY, new Vector4(outside ? 1 : .35f, outside ? line[k].Edge : .5f, line[k].Green, 0), new(j / (float)sides, line[k].Y + (outside ? 0 : 10))); }
            for (int k = 0; k + 1 < n; k++) for (int j = 0; j < sides; j++) { uint a = (uint)(first + k * (sides + 1) + j), b = a + 1, d = a + (uint)sides + 1, c = d + 1; if (outside) s.Quad(a, b, c, d); else s.Quad(b, a, d, c); }
            s.Soften(first, start); for (int k = 0; k < n; k++) { int a = first + k * (sides + 1), b = a + sides; var m = Vector3.Normalize(s.Vertices[a].Normal + s.Vertices[b].Normal); s.Vertices[a] = s.Vertices[a] with { Normal = m }; s.Vertices[b] = s.Vertices[b] with { Normal = m }; }
        }
        // Three loops at the crown, by which it hung.
        int loops = s.Vertices.Count; for (int k = 0; k < 3; k++) { float t = k * PI / 3; var o = new Vector3(Sin(t), 0, Cos(t)); var top = at + new Vector3(0, tall * .945f, 0); var bow = new Vector3[sides > 30 ? 17 : 7]; for (int j = 0; j < bow.Length; j++) { float a = PI * j / (bow.Length - 1); bow[j] = top + (o * Cos(a) * .15f + new Vector3(0, .30f * Pow(Max(0, Sin(a)), .7f), 0)) * r; } Timber.Round(s, sides > 30 ? 0 : 2, bow, .038f * r, .038f * r, 4, new Skin(1, .6f, .8f, 0), .06f, 0); }
        for (int k = loops; k < s.Vertices.Count; k++) s.Vertices[k] = s.Vertices[k] with { UV = s.Vertices[k].UV + new Vector2(0, 10) };
    }

    private static void Yoke(Shape s)
    {
        Timber.Beam(s, 0, new(-1.42f, -.04f, 0), new(1.42f, -.04f, 0), .26f, .34f, 21, rough: .01f); Timber.Beam(s, 0, new(-.62f, .22f, 0), new(.62f, .22f, 0), .22f, .2f, 22); foreach (int e in (int[])[-1, 1]) Timber.Beam(s, 0, new(e * .24f, .12f, .14f), new(e * .24f, -.42f, .14f), .07f, .03f, 23, Vector3.UnitZ);
        Timber.Ring(s, 0, new(.98f, 0, 0), Vector3.UnitX, 1.02f, .05f, .11f, 25); for (int k = 0; k < 8; k++) { float t = k * PI / 4; Timber.Beam(s, 0, new Vector3(.98f, Sin(t) * .1f, Cos(t) * .1f), new Vector3(.98f, Sin(t) * .97f, Cos(t) * .97f), .05f, .07f, (uint)(26 + k), Vector3.UnitX); }
    }

    public static void Build(Masonry st)
    {
        var outer = new Masonry.Way(71, p => p.Y < 1 ? .7f : .09f, p => p.Y > 22 ? .05f : .006f, p => Relief.Smooth(1.5f, -1, p.Y) * .6f); var inner = new Masonry.Way(72, null, null, p => .3f * Relief.Smooth(9.2f, 8, p.Y), 0, StoneLook.Sheltered); uint seed = 3500; const float side = TowerEast - TowerWest, top = TowerTop - 1.4f;
        // Each face with its windows: a point of its left end seen from outside, the way along, and the door if it has one.
        (Vector3 Middle, Vector3 Out, float Door)[] faces = [(new(MidX, 0, TowerSouth), Vector3.UnitZ, DoorX - MidX), (new(TowerEast, 0, MidZ), Vector3.UnitX, 0), (new(MidX, 0, TowerNorth), -Vector3.UnitZ, 99), (new(TowerWest, 0, MidZ), -Vector3.UnitX, 99)];
        foreach (var (m, o, door) in faces)
        {
            seed += 40; var along = Vector3.Cross(Vector3.UnitY, o); Vector2 P(float u, float back) { var p = m + along * u - o * back; return new(p.X, p.Z); } List<Gap> gaps = [], back = []; const float room = side - 2 * Thick;
            foreach (int e in (int[])[-1, 1]) { Kit.Opening(gaps, side / 2 + e * LightAt, Sill, LightHalf, Jamb, Rise); Kit.Opening(back, room / 2 + e * LightAt, Sill, LightHalf, Jamb, Rise, .02f); Kit.Pointed(st, m + along * e * LightAt + new Vector3(0, Sill, 0), o, LightHalf, Jamb, Rise, seed + (uint)(e + 1), Thick + .04f); }
            if (door < 50) { Kit.Opening(gaps, side / 2 + door, Walk, DoorHalf, DoorJamb, DoorRise); Kit.Opening(back, room / 2 - door, Walk, DoorHalf, DoorJamb, DoorRise, .02f); Kit.Pointed(st, m + along * door + new Vector3(0, Walk, 0), o, DoorHalf, DoorJamb, DoorRise, seed + 5, Thick + .04f, false); }
            else { var g = Kit.Slit(st, Kit.Line(P(-side / 2, 0), P(side / 2, 0)), side / 2, 10.4f, seed + 6); gaps.Add(g); }
            // Below the walkway the south face is hidden behind the curtain wall for the most part.
            st.Wall(P(-side / 2, 0), P(side / 2, 0), o.Z > .5f ? -.3f : o.X > .5f ? -2.5f : -12, top, outer with { Seed = 71 + (int)seed }, [.. gaps]); st.Wall(P(room / 2, Thick), P(-room / 2, Thick), Walk - .1f, TowerTop - 1, inner with { Seed = 72 + (int)seed }, [.. back]);
            foreach (float y in (float[])[Walk - .3f, BellFloor - .1f, Sill + Jamb + Rise + .75f]) if (y > 9 || o.Z < .5f) Kit.String(st, Kit.Line(P(-side / 2, 0), P(side / 2, 0)), 0, side, y, seed + 10 + (uint)y, .17f, .28f);
            Kit.Battlement(st, Kit.Line(P(-side / 2, 0), P(side / 2, 0)), -.3f, side + .3f, top + .75f, seed + 30, over: .42f, loss: .3f, pitch: 1.75f);
            // The dark inside of the wall, in posts between the openings.
            void Post(float a, float b, float low, float high) { var p = P(a, .13f); var q = P(b, Thick - .13f); st.Core(new(Min(p.X, q.X), low, Min(p.Y, q.Y)), new(Max(p.X, q.X), high, Max(p.Y, q.Y))); }
            float l = LightAt - LightHalf - .2f, r = LightAt + LightHalf + .2f; Post(-side / 2 + .13f, -r, Sill - .2f, top); Post(-l, l, Sill - .2f, top); Post(r, side / 2 - .13f, Sill - .2f, top); Post(-side / 2 + .13f, side / 2 - .13f, Sill + Jamb + Rise + .1f, top);
            if (door < 50) { Post(-side / 2 + .13f, door - DoorHalf - .2f, Walk, Sill - .1f); Post(door + DoorHalf + .2f, side / 2 - .13f, Walk, Sill - .1f); Post(door - DoorHalf - .3f, door + DoorHalf + .3f, Walk + DoorJamb + DoorRise + .1f, Sill - .1f); } else Post(-side / 2 + .13f, side / 2 - .13f, Walk, Sill - .1f);
        }
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) Kit.Corner(st, MidX + a * side / 2, MidZ + b * side / 2, -a, -b, b > 0 && a < 0 ? -10 : -2.5f, top, (uint)(3700 + a + b * 3));
        st.Core(new(TowerWest + .13f, -12, TowerNorth + .13f), new(TowerEast - .13f, Walk - .05f, TowerSouth - .13f));
        // A spire of slates over the crown, bent by the wind.
        st.Core(new(TowerWest + .5f, top + .55f, TowerNorth + .5f), new(TowerEast - .5f, top + .72f, TowerSouth - .5f)); Kit.Cone(st, new(MidX, top + .75f, MidZ), 3.75f, 12.5f, 3720, (a, h) => a > .4f && a < 1.9f && h > .08f && h < .62f - .22f * Abs(a - 1.15f) && Relief.Noise(new(a * 3, h * 9, 1), 4) > -.55f, .7f);
        BuildRoom(st); BuildFrame(st); BuildBridge(st);
    }

    private static void BuildRoom(Masonry st)
    {
        Kit.Brazier(st, Hearth, 3750, .3f); foreach (var (t, o) in Torches) Kit.Torch(st, t, o, 3760 + (uint)Abs(t.Z)); var at = new Vector3(MidX, BellFloor, MidZ);
        // The bell floor: joists, boards and a hole that shows the bell.
        st.Work(at, (s, level) =>
        {
            const float low = BellFloor - .06f; for (int k = 0; k < 6; k++) { float z = TowerNorth + 1.2f + k * 1.12f; foreach (var (a, b) in Abs(z - MidZ) < HoleHalf ? [(TowerWest + .6f, MidX - HoleHalf), (MidX + HoleHalf, TowerEast - .6f)] : new (float, float)[] { (TowerWest + .6f, TowerEast - .6f) }) Timber.Beam(s, level, new(a, low - .17f, z), new(b, low - .17f, z), .20f, .24f, (uint)(3760 + k), skin: new Skin(1, .5f, 0, .1f), sag: .02f, rough: .012f); }
            foreach (int e in (int[])[-1, 1]) Timber.Beam(s, level, new(MidX + e * (HoleHalf + .1f), low - .16f, MidZ - 1.7f), new(MidX + e * (HoleHalf + .1f), low - .16f, MidZ + 1.7f), .2f, .25f, (uint)(3770 + e), skin: new Skin(1, .5f, 0, .1f));
            for (int k = 0; k < 22; k++) { float x = TowerWest + Thick + .14f + k * .285f; if (x > TowerEast - Thick - .1f) break; bool cut = Abs(x - MidX) < HoleHalf; var dice = new Dice(k, 3780); foreach (var (a, b) in cut ? [(TowerNorth + Thick, MidZ - HoleHalf - dice.Range(-.05f, .1f)), (MidZ + HoleHalf + dice.Range(-.05f, .1f), TowerSouth - Thick)] : new (float, float)[] { (TowerNorth + Thick, TowerSouth - Thick) }) if (!dice.Chance(.06f)) Timber.Beam(s, level, new(x, low, a + .02f), new(x, low, b - .02f), .27f, .045f, (uint)(3790 + k), skin: new Skin(1, .5f, 0, .25f), rough: .004f); }
            // A ladder against the west wall. Three rungs are gone.
            foreach (int e in (int[])[-1, 1]) Timber.Round(s, level, [new(TowerWest + 1.55f, Walk, -17.6f + e * .26f), new(TowerWest + 1.0f, BellFloor + .5f, -17.6f + e * .24f)], .038f, .032f, (uint)(3830 + e), new Skin(1, .5f, 0, 0)); for (int k = 0; k < 22; k++) { if (k is 5 or 6 or 13) continue; float t = (k + 1) / 23f; Timber.Round(s, level, [new(TowerWest + 1.55f - .55f * t, Walk + 7.4f * t, -17.92f), new(TowerWest + 1.55f - .55f * t, Walk + 7.4f * t, -17.28f)], .019f, .019f, (uint)(3840 + k), new Skin(1, .5f, 0, 0)); }
        }, StoneLook.Wood);
        // An older bell came down through that floor and cracked. It still stands on its lip, propped up by what fell with it, and shows its words to whoever comes in.
        st.Work(Fallen + new Vector3(0, .4f, 0), (s, level) => { var bell = new Shape(); Cast(bell, .47f, .80f, level == 0 ? 80 : level == 1 ? 32 : 12, default); s.Append(bell, Matrix4x4.CreateRotationY(.22f) * Matrix4x4.CreateRotationX(-Lean) * Matrix4x4.CreateRotationZ(.05f) * Matrix4x4.CreateTranslation(Fallen + new Vector3(0, .46f * Sin(Lean) + .012f, 0))); }, StoneLook.Cracked);
        st.Block(Fallen + new Vector3(.16f, .035f, .37f), new(.26f, .12f, .20f), Quaternion.CreateFromYawPitchRoll(.5f, -.08f, .04f), 3879, .02f, .01f, .8f, 0, StoneLook.Sheltered);
        var dice = new Dice(3870); for (int k = 0; k < 9; k++) { var size = new Vector3(dice.Range(.1f, .3f), dice.Range(.07f, .16f), dice.Range(.1f, .24f)); st.Block(new Vector3(Fallen.X + dice.Swing(1.1f), Walk + size.Y * .4f, Fallen.Z + dice.Swing(.45f)), size, Quaternion.CreateFromYawPitchRoll(dice.Range(0, 6), dice.Swing(.2f), dice.Swing(.2f)), 3880 + (uint)k, .02f, .01f, .8f, 0, StoneLook.Sheltered); }
    }

    // Two trestles carry the axle.
    private static void BuildFrame(Masonry st) => st.Work(new(MidX, 17.5f, MidZ), (s, level) =>
    {
        var skin = new Skin(1, .5f, 0, .3f); foreach (int e in (int[])[-1, 1])
        {
            float x = MidX + e * 1.62f; uint n = (uint)(3900 + e * 20); Timber.Beam(s, level, new(x, BellFloor + .12f, MidZ - 2.0f), new(x, BellFloor + .12f, MidZ + 2.0f), .26f, .24f, n, skin: skin, rough: .012f); Timber.Beam(s, level, new(x, BellFloor + .2f, MidZ), new(x, Axle - .12f, MidZ), .26f, .26f, n + 1, skin: skin, rough: .012f);
            foreach (int f in (int[])[-1, 1]) Timber.Beam(s, level, new(x, BellFloor + .2f, MidZ + f * 1.75f), new(x, Axle - .35f, MidZ + f * .16f), .2f, .2f, n + 5 + (uint)f, skin: skin, rough: .012f); Timber.Beam(s, level, new(x, BellFloor + 2.1f, MidZ - 1.05f), new(x, BellFloor + 2.1f, MidZ + 1.05f), .16f, .18f, n + 9, skin: skin);
        }
        Timber.Beam(s, level, new(MidX - 1.62f, BellFloor + .16f, MidZ + 1.75f), new(MidX + 1.62f, BellFloor + .16f, MidZ + 1.75f), .2f, .22f, 3950, skin: skin); Timber.Beam(s, level, new(MidX - 1.62f, BellFloor + .16f, MidZ - 1.75f), new(MidX + 1.62f, BellFloor + .16f, MidZ - 1.75f), .2f, .22f, 3951, skin: skin);
    }, StoneLook.Wood);

    // The roof bridge: one wide arch, a row of slabs, and what is left of its rails outside the walking width.
    private static void BuildBridge(Masonry st)
    {
        const float west = TowerEast, east = -ChapelHalf - 1, half = (east - west) / 2, wide = RoofBridgeHalf + .16f, rise = 2.9f, ring = .46f, crown = Walk - .34f - .12f - ring; float middle = (west + east) / 2, radius = (half * half + rise * rise) / (2 * rise), low = crown - rise;
        // A flat round arch: its centre lies below the springing.
        var centre = new Vector3(middle, crown - radius, RoofBridgeZ); float from = PI / 2 - Asin(half / radius); st.Arch(centre, Vector3.UnitX, Vector3.UnitZ, radius, ring, 2 * wide, 4, 3960, fromLeft: from, fromRight: from, stone: .5f, bevel: .03f, chips: .4f);
        foreach (int s in (int[])[-1, 1])
        {
            float Under(float u) { float x = u - half; return crown - radius + Sqrt(Max(0, (radius + ring) * (radius + ring) - x * x)); } var a = new Vector2(s > 0 ? west : east, RoofBridgeZ + s * (wide - .03f)); var b = new Vector2(s > 0 ? east : west, RoofBridgeZ + s * (wide - .03f)); st.Wall(a, b, low, Walk - .34f, new Masonry.Way(80 + s, null, p => p.Y < Under(p.X - west) - .05f ? 1 : .01f));
            var track = Kit.Line(a, b); Kit.Row(st, track, 0, 2 * half, Walk - .34f, .32f, .55f, .12f, .85f, (uint)(3980 + s), chips: .45f);
            foreach (var (u0, u1, tall) in s > 0 ? new (float, float, int)[] { (0, 1.9f, 2), (2.2f, 3.4f, 1), (8.6f, 11, 2) } : [(0, 1.1f, 1), (6.2f, 7.4f, 1), (9.2f, 11, 2)]) for (int k = 0; k < tall; k++) Kit.Row(st, track, u0 + k * .2f, u1 - k * .1f, Walk - .02f + k * .34f, .34f, 0, .20f, .6f, (uint)(3990 + s * 5 + u0 * 3 + k), chips: .5f);
        }
        st.Core(new(west, Walk - .75f, RoofBridgeZ - wide + .2f), new(east, Walk - .1f, RoofBridgeZ + wide - .2f));
    }

    public static void Ground(Shape s)
    {
        Kit.Floor(s, TowerWest + Thick - .1f, TowerEast - Thick + .1f, TowerNorth + Thick - .1f, TowerSouth - Thick + .1f, .25f, (x, z) => Walk + .004f, (x, z) => new(.55f, .3f * Relief.Smooth(1.8f, .3f, Vector2.Distance(new(x, z), new(DoorX, TowerSouth - Thick))) + .3f * Relief.Smooth(1.6f, .3f, Vector2.Distance(new(x, z), new(TowerEast - Thick, RoofBridgeZ))), 1, Relief.Smooth(2.4f, .4f, Min(Vector2.Distance(new(x, z), new(DoorX, TowerSouth - Thick)), Vector2.Distance(new(x, z), new(TowerEast - Thick, RoofBridgeZ))))));
        foreach (var (w, e, n, so) in (ReadOnlySpan<(float, float, float, float)>)[(DoorX - DoorHalf, DoorX + DoorHalf, TowerSouth - Thick, TowerSouth + .05f), (TowerEast - Thick, TowerEast + .02f, RoofBridgeZ - DoorHalf, RoofBridgeZ + DoorHalf)]) Kit.Floor(s, w, e, n, so, .2f, (_, _) => Walk + .006f, (_, _) => new(.7f, .4f, 1, .8f));
        Kit.Floor(s, TowerEast, -ChapelHalf - 1, RoofBridgeZ - RoofBridgeHalf - .1f, RoofBridgeZ + RoofBridgeHalf + .1f, .2f, (x, z) => Walk + .008f + .012f * Relief.Cloud(new(x * 1.6f, 1, z * 1.6f), 2, 5), (x, z) => new(1, .45f + .3f * Relief.Cloud(new(x * .6f, 4, z * .5f), 2, 6), 1, 1));
    }
}
