using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The ravens of the castle. They sit on stakes, walls and the gallows and look about, fly up when the knight comes near or steel rings, and join
/// the others that circle over the chapel. The bell of the tower startles all of them. No rule of the game depends on them.
/// </summary>
internal sealed class Ravens
{
    private const float Step = 1 / 60f, Large = 1.2f;
    // How near the knight may come, how far steel is heard, and how far the bell.
    private const float Shy = 7.5f, Steel = 13, Bell = 75;
    // They circle here.
    private static readonly Vector3 Ring = new(-6, 37, -21);

    // Where they sit in the pass, on the bridge, in the ward and in the windows of the belfry. The height is found from the solids below unless it is given.
    private static readonly (float X, float Z, float High, float Turn)[] Seats =
    [
        (Pass.RoadEast, 160.8f, float.NaN, -2.2f), (Pass.RoadEast, 144.6f, float.NaN, -1.1f), (Pass.RoadEast, 129.4f, float.NaN, -2.0f), (Pass.RoadEast, 128.7f, float.NaN, -.7f), (Pass.RoadEast, 104.2f, float.NaN, -1.9f),
        (BridgeHalf + .22f, 78.0f, float.NaN, -1.2f), (-BridgeHalf - .22f, 60.8f, float.NaN, 1.0f), (-BridgeHalf - .22f, 60.1f, float.NaN, 2.1f),
        (11.4f, 25.62f, 4.13f, .3f), (12.0f, 25.62f, 4.13f, -.5f), (15.3f, 25.62f, 4.14f, .1f), (Well.X - .5f, Well.Z, 3.20f, .8f), (Well.X + .15f, Well.Z, 3.20f, -.6f), (-19.6f, 12.4f, Stable.Roof(-19.6f) + .05f, 1.9f),
        (-26.45f, TowerSouth - .22f, 16.32f, .2f), (-23.7f, TowerSouth - .22f, 16.32f, -.4f), (-23.4f, TowerSouth - .24f, 16.32f, .5f), (TowerEast - .22f, -17.4f, 16.32f, 1.4f), (TowerEast - .22f, -14.7f, 16.32f, 1.9f),
    ];

    private sealed class Bird
    {
        public int Number, Alarm = -1, Since; public bool Up; public float Turn; public Vector3 Seat;
        public Vector3 At, Speed; public float Phase, Effort; public Pose Now, Was;
    }
    /// <summary>What the picture needs of a bird: where it is, where it flies to, and the angles of its joints.</summary>
    private readonly record struct Pose(Vector3 At, Vector3 Ahead, float Bank, float Arm, float Hand, float Fold)
    {
        public static Pose Mix(in Pose a, in Pose b, float t) => new(Vector3.Lerp(a.At, b.At, t), Vector3.Lerp(a.Ahead, b.Ahead, t), float.Lerp(a.Bank, b.Bank, t), float.Lerp(a.Arm, b.Arm, t), float.Lerp(a.Hand, b.Hand, t), float.Lerp(a.Fold, b.Fold, t));
    }

    private readonly List<Bird> _birds = []; private int _tick;

    /// <summary>Put them back on their seats after the solids have been laid.</summary>
    private void Settle(Level level)
    {
        _birds.Clear(); foreach (var (x, z, high, turn) in Seats)
        {
            var seat = new Vector3(x, high, z); if (float.IsNaN(high)) { if (!level.Ground(seat with { Y = 0 }, 4, 16, out var hit)) continue; seat.Y = hit.Height; }
            _birds.Add(new() { Number = _birds.Count, Seat = seat, Turn = turn });
        }
        foreach (var (seat, turn) in Stakes.Seats()) _birds.Add(new() { Number = _birds.Count, Seat = seat, Turn = turn });
        // Fourteen are in the air from the beginning.
        for (int k = 0; k < 14; k++)
        {
            var bird = new Bird { Number = _birds.Count, Up = true, Since = 900 + k * 131, Phase = k * 2.1f }; bird.At = Goal(bird); bird.Since++; bird.Speed = (Goal(bird) - bird.At) * 60; _birds.Add(bird); bird.Now = bird.Was = Fly(bird);
        }
        foreach (var bird in _birds) if (!bird.Up) bird.Now = bird.Was = Sit(bird);
    }

    public void Reset() { _birds.Clear(); _tick = 0; }

    public void Tick(World world)
    {
        if (_birds.Count == 0) Settle(world.Level); _tick++; var hero = world.Hero.Feet + Vector3.UnitY;
        foreach (var bird in _birds)
        {
            bird.Was = bird.Now; if (bird.Up) { bird.Since++; Move(bird, world.Level); bird.Now = Fly(bird); continue; }
            if (bird.Alarm < 0)
            {
                float roll = Relief.Hash(bird.Number, 5, 0, 71); if (Vector3.Distance(bird.Seat, hero) < Shy) bird.Alarm = 1 + (int)(9 * roll);
                foreach (var cue in world.Cues) if (cue.Name is "bell" && Vector3.Distance(cue.At, bird.Seat) < Bell) bird.Alarm = 3 + (int)(34 * roll); else if (cue.Name is "clash" or "parry" or "break" or "land" or "gate" or "clang" && Vector3.Distance(cue.At, bird.Seat) < Steel) bird.Alarm = 3 + (int)(14 * roll);
                // One that flies up takes its neighbours along.
                foreach (var other in _birds) if (other is { Up: true, Since: 7 } && Vector3.Distance(other.Seat, bird.Seat) < 4) bird.Alarm = 2 + (int)(8 * roll);
            }
            else if (bird.Alarm-- == 0)
            {
                var away = bird.Seat - hero; away = Vector3.Normalize(new Vector3(away.X, 0, away.Z) + new Vector3(.01f, 0, 0));
                bird.Turn = Free(world.Level, bird.Seat, Atan2(away.X, away.Z) + (Relief.Hash(bird.Number, 9, 0, 72) - .5f) * 1.1f); (bird.Up, bird.Since, bird.At, bird.Speed) = (true, 0, bird.Seat + new Vector3(0, .15f, 0), new(Sin(bird.Turn) * 1.6f, 3.4f, Cos(bird.Turn) * 1.6f)); bird.Effort = 1; bird.Phase = PI / 2; bird.Now = Fly(bird); bird.Was = bird.Now; world.Say("flutter", bird.At, away, .8f); continue;
            }
            bird.Now = Sit(bird);
        }
    }

    // The way nearest to the wanted one that does not lead into a wall.
    private static float Free(Level level, Vector3 seat, float turn)
    {
        for (int k = 0; k < 9; k++)
        {
            float a = turn + (k + 1) / 2 * (k % 2 == 0 ? .7f : -.7f); bool free = true; foreach (var solid in level.Solids) for (int j = 1; j < 4 && free; j++) { var d = Vector3.Abs(seat + new Vector3(Sin(a) * j, .3f + .8f * j, Cos(a) * j) - solid.Center) - solid.HalfSize; free = d.X > .2f || d.Y > .2f || d.Z > .2f; }
            if (free) return a;
        }
        return turn;
    }

    // ---------------------------------------------------------------- how they move

    private static Vector3 Goal(Bird bird)
    {
        float n = bird.Number, t = bird.Since * Step, r = 15 + 15 * Relief.Hash(bird.Number, 1, 0, 73) + 3 * Sin(t * .13f + n), way = bird.Number % 5 == 0 ? -1 : 1, a = n * 2.399f + way * t * 8.6f / 25;
        return Ring + new Vector3(Cos(a) * r, 7 * (Relief.Hash(bird.Number, 2, 0, 74) - .5f) * 2 + 1.6f * Sin(t * .31f + n * 1.7f), Sin(a) * r * .85f);
    }

    private static void Move(Bird bird, Level level)
    {
        float t = bird.Since * Step; var to = Goal(bird) - bird.At; float far = to.Length(); var want = to / Max(1, far) * (8.6f + Min(2.5f, far * .05f)); want.Y = Math.Clamp(want.Y, -2.2f, 3.3f);
        // First straight up and away, then in a wide turn toward the others.
        float first = 1 - Relief.Smooth(1.0f, 2.8f, t); want = Vector3.Lerp(want, new Vector3(Sin(bird.Turn) * 5.4f, 4.6f, Cos(bird.Turn) * 5.4f), first); var push = (want - bird.Speed) * 2.3f;
        // They rise before a wall.
        if (bird.Since > 30 && bird.At.Y < 34) for (int k = 1; k < 4; k++)
        {
            var ahead = bird.At + bird.Speed * (.30f * k); bool wall = false; foreach (var solid in level.Solids) { var d = Vector3.Abs(ahead - solid.Center) - solid.HalfSize; if (wall = d.X < .8f && d.Y < .8f && d.Z < .8f) break; }
            if (!wall) continue; float near = 1.4f - .3f * k; push += new Vector3(-3.4f * bird.Speed.X, 19, -3.4f * bird.Speed.Z) * near; break;
        }
        bird.Speed += push * Step; bird.At += bird.Speed * Step;
        float effort = Math.Clamp(.38f + .20f * bird.Speed.Y + first, 0, 1); if (first == 0 && effort < .62f && Sin(t * 1.27f + bird.Number * 2.1f) > .05f) effort = 0; bird.Effort += (effort - bird.Effort) * .07f; bird.Phase += (2.7f + 1.9f * Max(effort, first)) * Tau * Step;
    }

    private static Pose Fly(Bird bird)
    {
        float open = Relief.Smooth(0, .16f, bird.Since * Step), e = bird.Effort, s = Sin(bird.Phase), c = Cos(bird.Phase); var level = new Vector3(bird.Speed.X, 0, bird.Speed.Z); var to = Goal(bird) - bird.At; float turn = bird.Since < 100 ? 0 : (level.Z * to.X - level.X * to.Z) / Max(1, level.Length() * to.Length());
        return new(bird.At - new Vector3(0, .035f * s * e, 0), Vector3.Normalize(bird.Speed + new Vector3(0, .6f, 0) + new Vector3(Sin(bird.Turn), 0, Cos(bird.Turn)) * .01f), bird.Since < 100 ? 0 : -.75f * turn, .09f + e * (.78f * s + .06f), -.10f * (1 - e) + e * .62f * Sin(bird.Phase - 1.15f), Max(1 - open, .42f * e * Max(0, c)));
    }

    // It holds its head still and then jerks it round.
    private Pose Sit(Bird bird)
    {
        float t = _tick * Step + bird.Number * 3.7f, span = 1.1f + 1.7f * Relief.Hash(bird.Number, 3, 0, 75); int k = (int)(t / span); float into = Relief.Smooth(0, .09f, t - k * span); float Look(int j, int what) => Relief.Hash(bird.Number * 57 + j, what, 0, 76) - .5f;
        float turn = float.Lerp(Look(k - 1, 1), Look(k, 1), into) * 2.1f, nod = float.Lerp(Look(k - 1, 2), Look(k, 2), into) * .5f; if (bird.Alarm >= 0) nod = -.25f;
        return new(bird.Seat - new Vector3(0, bird.Alarm >= 0 ? .035f : 0, 0), new(Sin(bird.Turn), 0, Cos(bird.Turn)), 0, turn, nod, 0);
    }

    // ---------------------------------------------------------------- picture

    private Mesh? _sitting, _flying; private readonly List<Instance> _seated = [], _soaring = [], _near = [], _low = [];

    public void Draw(Scene scene, in Sight sight)
    {
        if (_sitting == null) { Shape sitting = new(), flying = new(); Sitting(sitting); Flying(flying); _sitting = sitting.Finish(StoneLook.Plumage); _flying = flying.Finish(StoneLook.Plumage); }
        _seated.Clear(); _soaring.Clear(); _near.Clear(); _low.Clear(); foreach (var bird in _birds)
        {
            var p = Pose.Mix(bird.Was, bird.Now, sight.Blend); float away = Vector3.Distance(p.At, sight.Eye); if (away > (bird.Up ? 420 : 90)) continue;
            var z = Vector3.Normalize(p.Ahead); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)); var y = Vector3.Cross(z, x); (x, y) = (x * Cos(p.Bank) + y * Sin(p.Bank), y * Cos(p.Bank) - x * Sin(p.Bank));
            // Far away they are a little larger, or they would flicker between the pixels.
            float k = Large * (1 + .7f * Relief.Smooth(35, 200, away)); x *= k; y *= k; z *= k; var one = new Instance(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.At.X, p.At.Y, p.At.Z, 1), new(p.Arm, p.Hand, p.Fold, 1));
            (bird.Up ? _soaring : _seated).Add(one); // A bird that moves makes every lamp near it draw its shadows anew, so only the ones close by have one.
            if (away < (bird.Up ? 22 : 12)) (bird.Up ? _low : _near).Add(one);
        }
        void Add(Mesh mesh, List<Instance> all, RenderPass pass) { if (all.Count > 0) scene.Batches.Add(new(mesh, [.. all]) { Passes = pass }); }
        Add(_sitting, _seated, RenderPass.Color); Add(_flying!, _soaring, RenderPass.Color); Add(_sitting, _near, RenderPass.Shadow); Add(_flying!, _low, RenderPass.Shadow);
    }

    private static Skin Tone(float tone, float part = 0) => new(1, part, tone, 0);

    /// <summary>One feather: narrow at its quill, round at the end and bent up a little in the middle.</summary>
    private static void Quill(Shape s, Vector3 root, Vector3 tip, Vector3 up, float width, float part, float tone, float bend = .006f)
    {
        ReadOnlySpan<(float T, float W)> line = [(0, .30f), (.22f, .82f), (.60f, 1), (.86f, .84f), (1, .20f)]; var side = Vector3.Normalize(Vector3.Cross(up, tip - root)) * width / 2;
        for (int face = 0; face < 2; face++)
        {
            float sign = face == 0 ? 1 : -1; uint first = (uint)s.Vertices.Count; foreach (var (t, w) in line) for (int j = -1; j <= 1; j++)
                s.Add(Vector3.Lerp(root, tip, t) + side * w * j + up * (bend * 4 * t * (1 - t) + (j == 0 ? width * .07f : 0) + sign * .0004f), Vector3.Normalize(up * sign + side / width * j * .7f * sign), new(1, part, tone, 0), new(j, t));
            for (uint k = 0; k < line.Length - 1; k++) for (uint j = 0; j < 2; j++) { uint a = first + k * 3 + j, b = a + 1, c = b + 3, d = a + 3; if (face == 0) s.Quad(a, d, c, b); else s.Quad(a, b, c, d); }
        }
    }

    // Beak, eyes and head are the same on both. The head sits where its spine ends.
    private static void Head(Shape s, Vector3 at, float part)
    {
        Timber.Sweep(s, 0, 31, .075f, t => at + new Vector3(0, -.004f - .016f * t * t, .020f + .070f * t), _ => Vector3.UnitY, t => new Vector2(.030f, .034f) * (1 - .82f * Pow(t, 1.5f)), 1, Tone(.97f, part), .02f, 0);
        foreach (int e in (int[])[-1, 1]) Timber.Sweep(s, 1, 32, .008f, t => at + new Vector3(e * (.026f + .006f * t), .008f, .012f), _ => Vector3.UnitY, t => new Vector2(.011f, .011f) * (1 - .6f * t), 1, Tone(.97f, part), .02f, 0);
        for (int k = 0; k < 7; k++) { float a = (k - 3) * .5f; Quill(s, at + new Vector3(Sin(a) * .030f, -.024f, .008f * Cos(a) - .002f), at + new Vector3(Sin(a) * .046f, -.075f, .022f * Cos(a) - .010f), new Vector3(Sin(a), .1f, Cos(a)), .022f, part * .5f, .5f + .04f * k); }
    }

    private static void Sitting(Shape s)
    {
        Vector3[] spine = [new(0, .098f, -.16f), new(0, .125f, -.07f), new(0, .155f, .01f), new(0, .198f, .068f), new(0, .246f, .092f), new(0, .278f, .108f), new(0, .282f, .150f)]; Vector2[] span = [new(.050f, .030f), new(.108f, .088f), new(.136f, .124f), new(.126f, .122f), new(.082f, .084f), new(.072f, .070f), new(.034f, .036f)];
        int first = s.Vertices.Count; Timber.Sweep(s, 0, 41, .40f, t => Along(spine, t), _ => Vector3.UnitY, t => Along(span, t), 1, Tone(.45f), .018f, .0016f);
        for (int k = first; k < s.Vertices.Count; k++) { var v = s.Vertices[k]; s.Vertices[k] = v with { Color = v.Color with { Y = Relief.Smooth(.215f, .258f, v.Position.Y + .25f * (v.Position.Z - .09f)) } }; } Head(s, new(0, .280f, .128f), 1);
        for (int k = 0; k < 7; k++) { float a = (k - 3) / 3f; Quill(s, new(a * .012f, .108f + .003f * k, -.10f), new(a * .042f, .052f - .008f * a * a, -.335f + .018f * a * a), Vector3.UnitY, .046f, 0, .30f + .05f * k); }
        foreach (int e in (int[])[-1, 1])
        {
            // The folded wing: long feathers that cross over the tail, and short ones that cover the shoulder like slates.
            for (int k = 0; k < 7; k++) Quill(s, new(e * (.066f + .0016f * k), .176f - .011f * k, .036f - .016f * k), new(e * (.022f + .004f * k), .098f - .010f * k, -.285f + .022f * k), Vector3.Normalize(new(e, .75f - .14f * k, 0)), .050f, 0, .22f + .07f * k, .012f);
            for (int row = 0; row < 3; row++) for (int k = 0; k < 5; k++) { float u = k / 4f, y = .205f - .075f * u, z = .066f - .034f * row - .012f * u; Quill(s, new(e * (.058f + .018f * Sin(PI * (.25f + .6f * u)) + .003f * (3 - row)), y, z), new(e * (.062f + .014f * Sin(PI * (.25f + .6f * u)) + .002f * (3 - row)), y - .022f, z - .066f), Vector3.Normalize(new(e, .7f - 1.1f * u, .1f)), .036f, 0, .35f + .08f * ((k + row) % 4), .004f); }
            Timber.Round(s, 0, [new(e * .030f, .105f, .015f), new(e * .032f, .050f, .000f), new(e * .032f, .006f, .012f)], .0085f, .0055f, 43, Tone(.96f), .04f, 0);
            foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(-.020f, .040f), (0, .050f), (.020f, .040f), (0, -.030f)]) Timber.Round(s, 1, [new(e * .032f, .008f, .012f), new(e * .032f + x * .6f, .008f, .012f + z * .6f), new(e * .032f + x, -.002f, .012f + z)], .0050f, .0022f, 44, Tone(.96f), .03f, 0);
        }
    }

    private static void Flying(Shape s)
    {
        Vector3[] spine = [new(0, .004f, -.17f), new(0, .004f, -.09f), new(0, 0, .02f), new(0, .004f, .10f), new(0, .012f, .155f), new(0, .014f, .195f), new(0, .008f, .220f)]; Vector2[] span = [new(.040f, .020f), new(.088f, .066f), new(.122f, .102f), new(.112f, .098f), new(.078f, .074f), new(.068f, .066f), new(.034f, .036f)];
        Timber.Sweep(s, 0, 51, .40f, t => Along(spine, t), _ => Vector3.UnitY, t => Along(span, t), 1, Tone(.45f), .02f, .0016f); Head(s, new(0, .014f, .200f), 0);
        // The tail is a wedge.
        for (int k = 0; k < 9; k++) { float a = (k - 4) / 4f, turn = a * .40f, long_ = .235f - .050f * a * a; Quill(s, new(a * .016f, .006f - .002f * Abs(k - 4), -.12f), new(a * .016f + Sin(turn) * long_, .002f - .002f * Abs(k - 4), -.12f - Cos(turn) * long_), Vector3.UnitY, .044f, 0, .30f + .04f * k); }
        var wing = new Shape(); const float part = 2;
        Vector3[] bone = [new(.030f, .012f, .055f), new(.10f, .020f, .070f), new(.18f, .018f, .078f), new(.27f, .012f, .092f), new(.35f, .006f, .082f), new(.43f, .002f, .050f)];
        Timber.Sweep(wing, 0, 61, .42f, t => Along(bone, t), _ => Vector3.UnitY, t => new(float.Lerp(.070f, .010f, Pow(t, .8f)), float.Lerp(.034f, .006f, t)), 1, Tone(.40f, part), .03f, 0);
        // Ten long feathers on the hand, whose ends stand apart like fingers, and ten broad ones on the arm.
        for (int k = 0; k < 10; k++) { float u = k / 9f, turn = float.Lerp(.10f, 1.42f, Pow(u, .85f)), long_ = .195f + .085f * Sin(PI * (.18f + .62f * u)); var root = Along(bone, .60f + .38f * u) + new Vector3(0, -.0016f * k, -.004f); Quill(wing, root, root + new Vector3(Sin(turn), 0, -Cos(turn)) * long_, Vector3.UnitY, .062f - .018f * u, part, .18f + .05f * k, .010f); }
        for (int k = 0; k < 10; k++) { float u = k / 9f; var root = Along(bone, .06f + .54f * u) + new Vector3(0, .0016f * (10 - k), -.006f); Quill(wing, root, root + new Vector3(.004f + .022f * u, -.004f, -.178f - .012f * Sin(PI * u)), Vector3.UnitY, .048f, part, .25f + .06f * (k % 6), .010f); }
        for (int row = 0; row < 2; row++) for (int k = 0; k < 12; k++) { float u = k / 11f; var root = Along(bone, .05f + .82f * u) + new Vector3(0, .012f + .005f * row, -.004f); Quill(wing, root, root + new Vector3(.010f + .05f * u * u, -.006f, -(.100f - .044f * row) * (1 - .25f * u)), Vector3.UnitY, .046f, part, .35f + .07f * ((k + row) % 5), .005f); }
        s.Append(wing, Matrix4x4.Identity); uint start = (uint)s.Vertices.Count; foreach (var v in wing.Vertices) s.Vertices.Add(v with { Position = v.Position * new Vector3(-1, 1, 1), Normal = v.Normal * new Vector3(-1, 1, 1) });
        for (int k = 0; k < wing.Indices.Count; k += 3) s.Triangle(start + wing.Indices[k], start + wing.Indices[k + 2], start + wing.Indices[k + 1]);
    }

    private static Vector3 Along(Vector3[] line, float t) { float x = Math.Clamp(t, 0, 1) * (line.Length - 1); int i = Math.Min((int)x, line.Length - 2); return Vector3.Lerp(line[i], line[i + 1], x - i); }
    private static Vector2 Along(Vector2[] line, float t) { float x = Math.Clamp(t, 0, 1) * (line.Length - 1); int i = Math.Min((int)x, line.Length - 2); return Vector2.Lerp(line[i], line[i + 1], Relief.Smooth(0, 1, x - i)); }
}
