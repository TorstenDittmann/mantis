using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What the nine do by day in the yard of the monastery, before and after the one on the roof. Before: they sweep with their heads down, and two times two stand together and whisper until somebody comes.
/// Killed: nothing is asked any more. They look up, sit where they like, and the leaves stay. Bound: still in rows, with their heads up, and the question does not come. Settled: they argue two at a time, and one shows the opposite of the other.
/// X and Z are metres in the yard, as in <see cref="LongWind"/>, which draws them. The evening meal, the night on the mats and the fight are not touched.
/// </summary>
internal static class Argued
{
    private const int Broom = 0, Cook = 1, Old = 2, Boy = 3;
    private const string Before = "before", Killed = "killed", Bound = "bound", Settled = "settled";
    /// <summary>"before", how it ended, or nothing when the yard is as it always was.</summary>
    private static string Mood(ProjectGame w) => w.Fact("hunt.tengu") is not ("killed" or "bound" or "settled") ? Before : Answers.How(w, "tengu");
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static Vector3 To(Vector3 from, Vector3 to) => Vector3.Normalize((to - from) with { Y = 0 });
    private static readonly Vector3 Ridge = new(0, LongHall.Ridge + .4f, LongHall.M);

    // Who stands with whom, by number, and where.
    private static readonly (int One, int Other, Vector3 At, Vector3 Across)[] Whisper = [(4, 5, new(-3.5f, 0, 14.2f), new(.50f, 0, .16f)), (7, 8, new(4.3f, 0, 11.6f), new(.48f, 0, -.20f))], Quarrel = [(4, 5, new(-3.3f, 0, 15.0f), new(.66f, 0, .20f)), (Old, Boy, new(3.7f, 0, 14.2f), new(.62f, 0, -.18f)), (Broom, 6, new(.3f, 0, 8.6f), new(.55f, 0, 1.05f))];
    /// <summary>The mats of two who sit and argue, and the place of the fire is left alone.</summary>
    private static readonly (int Who, int Mat, int With)[] Seated = [(7, 5, 6), (8, 6, 5)];

    private static readonly int[] Rows = [4, 5, Old, 7, 8, Boy];

    /// <summary>Where one of the nine is by day, or nothing for whoever does what he always did.</summary>
    public static (Vector3 Feet, Vector3 Ahead, bool Sits, Work Work)? Where(ProjectGame w, int who)
    {
        if (who == Cook) return null; string mood = Mood(w);
        foreach (var (one, other, at, across) in mood == Before ? Whisper : mood == Settled ? Quarrel : []) if (who == one || who == other) { float s = who == one ? -1 : 1; return (at + across * s, To(default, across * -s), false, mood == Before || one == Broom ? Work.Broom : Work.None); }
        if (mood == Settled) { foreach (var (sits, mat, with) in Seated) if (sits == who) return (LongYard.Mats[mat] with { Y = .05f }, To(LongYard.Mats[mat], LongYard.Mats[with]), true, Work.None); return null; }
        // Two rows along the stones, with the brooms at rest, and two who still sweep.
        if (mood == Bound) { int row = Array.IndexOf(Rows, who); return row < 0 ? null : (new(row < 3 ? -3.2f : 3.5f, 0, 16.2f - row % 3 * 2.5f), new(0, 0, -1), false, who == Old ? Work.None : who == Boy ? Work.Beads : Work.Broom); }
        if (mood != Killed) return null;
        return who switch
        {
            // His broom stands beside him, see Answers.Monastery.
            Broom => (new(2.9f, 0, 6.6f), new(-.15f, 0, -1), false, Work.None), Old => (LongYard.Mats[9] with { Y = .05f }, To(default, new(.35f, 0, 1)), true, Work.Heels), Boy => (new(-3.0f, .02f, 16.0f), To(default, new(.8f, 0, .5f)), true, Work.None),
            4 => (new(-4.6f, LongHall.F, LongHall.Front + LongHall.Out), new(0, 0, 1), true, Work.Edge), 5 => (new(4.7f, .02f, 11.4f), To(default, new(-1, 0, .25f)), true, Work.None), 6 => (new(3.0f, 0, 17.0f), To(default, new(-.3f, 0, 1)), false, Work.None),
            8 => (LongYard.Mats[4] with { Y = .05f }, To(default, new(1, 0, .8f)), true, Work.None), _ => null
        };
    }

    /// <summary>Whether the broom of somebody can be heard, if he has one: not while he whispers, and not while he waits in a row.</summary>
    public static bool Sweeps(ProjectGame w, int who)
    {
        string mood = Mood(w); if (mood == Bound) return Array.IndexOf(Rows, who) < 0; if (mood != Before) return true;
        foreach (var (one, other, at, _) in Whisper) if (who == one || who == other) return Exact.Far(w.Hunter.Feet, LongWind.Home.On(at.X, at.Y, at.Z)) < 7.5f; return true;
    }

    /// <summary>What the head, the hands and the broom of somebody do by day. Look is a place in the yard.</summary>
    public readonly record struct Does(Vector3? Look, float Bow = 0, float? Beat = null, Vector3? Ahead = null, string? Says = null, float Since = 0, Action<Stance>? Stance = null, bool Own = false);
    private static readonly float[] _near = new float[2], _beat = new float[2]; private static float _time = -1;
    /// <summary>Two who whisper stop as soon as somebody comes, turn their backs on each other, and sweep. The picture remembers how far that has gone, and the game reads nothing of it.</summary>
    public static void Moves(Canvas canvas, ProjectGame w, Func<Vector3, Vector3> on)
    {
        float t = canvas.Time, dt = _time < 0 || t < _time || t - _time > 1 ? -1 : t - _time; _time = t;
        for (int i = 0; i < 2; i++) { float want = 1 - Smooth(6.5f, 8.5f, Exact.Far(w.Hunter.Feet, on(Whisper[i].At))); _near[i] = dt < 0 ? want : _near[i] + Math.Clamp(want - _near[i], -dt * .25f, dt * 1.6f); _beat[i] = (dt < 0 ? t : _beat[i] + dt) % 1000; if (dt >= 0) _beat[i] -= dt * (1 - _near[i]); }
    }
    public static Does? How(Canvas canvas, ProjectGame w, int who, Vector3 feet, Vector3 ahead)
    {
        if (who == Cook) return null; string mood = Mood(w); float t = canvas.Time; var eye = feet + new Vector3(0, 1.4f, 0);
        switch (mood)
        {
            case Before:
                for (int i = 0; i < 2; i++)
                {
                    var (one, other, at, across) = Whisper[i]; if (who != one && who != other) continue; float s = who == one ? -1 : 1, near = _near[i], turn = near * 2.3f * s, nod = Smooth(.2f, .9f, Sin(t * 1.1f + i * 2 + (s > 0 ? PI : 0))); var way = Vector3.Transform(ahead, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
                    return near < .5f ? new(at - across * s * .9f + new Vector3(0, 1.26f, 0), .16f + .03f * nod, _beat[i] * .30f + i * .4f, way) : new(feet + way * .8f, .12f, _beat[i] * .30f + i * .4f, way);
                }
                return new(feet + ahead * (who == Old ? .9f : .75f) + new Vector3(0, who == Boy ? .9f : 0, 0), who == Old ? .10f : .12f);
            case Killed:
                // Up to where nobody is, and now and then away from it.
                var sky = Ridge + new Vector3(3 * Sin(t * .13f + who), 2.5f + 2 * Sin(t * .09f + who * 2), 0); bool faces = Vector3.Dot(ahead, To(feet, Ridge)) > 0; return new(faces ? sky : eye + ahead * 6 + new Vector3(0, 3.2f + Sin(t * .11f + who), 0), 0);
            case Bound: return new(Ridge, -.06f, Array.IndexOf(Rows, who) >= 0 && who != Boy ? 0 : null);
            case Settled:
                foreach (var (one, other, _, across) in Quarrel) if (who == one || who == other) return Argues(t, one, who == one, feet, ahead, one == Broom, false);
                foreach (var (sits, _, _) in Seated) if (sits == who) return Argues(t, 7, sits == 7, feet, ahead, false, true);
                return new(null);
            default: return null;
        }
    }

    // ---------------------------------------------------------------- one says it, and the other says the opposite

    private const float Round = 5.2f;
    private static Does Argues(float t, int pair, bool first, Vector3 feet, Vector3 ahead, bool broom, bool sits)
    {
        float mine = (t + pair * 1.7f + (first ? 0 : Round / 2)) % Round, talks = Smooth(0, .35f, mine) * (1 - Smooth(Round * .56f, Round * .68f, mine)); int which = (int)((t + pair * 1.7f + (first ? 0 : Round / 2)) / Round) % 3; var other = feet + ahead * 1.2f + new Vector3(0, sits ? .85f : 1.42f, 0);
        // Whoever listens shakes his head before the other has finished.
        float no = (1 - talks) * Smooth(Round * .72f, Round * .78f, mine) * Sin(t * 8.5f) * .28f; var side = new Vector3(ahead.Z, 0, -ahead.X); string line = first ? "No! It is the flag, and only the flag." : "The wind, I say. The wind, and never the flag!";
        // The brooms go against each other, over the same leaves.
        if (broom) return new(other + side * no, .05f + .07f * talks, t * .52f + (first ? 0 : .5f), null, talks > .3f ? line : null, mine, null, true);
        float stress = Exp(-3.5f * (mine * 1.6f % 1)) * talks; return new(other + side * no, (sits ? .10f : .07f) * talks + .05f * stress - .05f * (1 - talks), null, null, talks > .3f ? line : null, mine, s => Hands(s, talks, stress, which, first, sits), true);
    }
    /// <summary>One points up and the other points down, one counts it into his palm and the other wipes it away.</summary>
    private static void Hands(Stance s, float talks, float stress, int which, bool first, bool sits)
    {
        float y = sits ? -.52f : 0; if (!sits) s.Part(1 - talks, q => q.Arm(true, new(-.070f, 1.010f, .165f), new(-.96f, .10f, .15f), new(.1f, -.3f, -1), .3f).Arm(false, new(.075f, 1.035f, .185f), new(.96f, .05f, .10f), new(.1f, -.3f, -1), .3f));
        s.Part(talks, q =>
        {
            q.Bend("chest", first ? .12f : -.12f); bool left = !first;  float m = left ? 1 : -1; Vector3 M(float x, float a, float z) => new(m * x, a, z);
            switch (which) {
                case 0 when first: q.Arm(left, M(.235f, 1.400f + y - .05f * stress, .215f), M(.05f, .97f, .20f), M(-.3f, .1f, .95f), .55f); break;
                case 0: q.Arm(left, M(.215f, .900f + y * .4f - .06f * stress, .330f), M(.05f, -.85f, .50f), M(-.2f, -.4f, -.9f), .55f); break;
                case 1: foreach (bool l in (bool[])[true, false]) { float k = l ? 1 : -1; q.Arm(l, new(k * .270f, 1.080f + y + .05f * stress, .250f), new(k * .45f, .35f, .82f), new(-k * .15f, .92f, -.35f), .1f); } break;
                default: q.Arm(left, M(.120f + .16f * stress, 1.180f + y, .330f), M(-.1f, .75f, .65f), M(-.10f, -.55f, .85f), .05f); break;
            }
        });
    }

    // ---------------------------------------------------------------- what lies there

    // They stick in the snow at a slant, or it would lie on them as on everything that is flat.
    private static readonly House Leaf = new("argued-leaves", (m, _, _) => { for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .19f * Sqrt(i); m.At = Matrix4x4.CreateRotationX(.80f + .35f * Dice(i + 30)) * Matrix4x4.CreateRotationY(i * 2.1f) * Matrix4x4.CreateTranslation(Cos(a) * r, .035f, Sin(a) * r); Ruin.Leaf(m, default, i * 1.9f, .072f + .022f * Dice(i), i * 3); } m.At = Matrix4x4.Identity; }, 1) { Throws = false };
    private static float Dice(int k) => Maker.Dice(k, 2811);
    /// <summary>Nobody has been after the leaves for some days. They lie where the wind has left them: round the feet of things, and along the walls.</summary>
    public static void Draw(Canvas canvas, ProjectGame w, Matrix4x4 place)
    {
        // What two brooms cannot agree about.
        if (Mood(w) == Settled && w.Hour is > LongWind.Dawn and < LongWind.Meal) { var heap = Quarrel[2].At; Leaf.Many(canvas, [.. Enumerable.Range(0, 5).Select(i => new Instance(Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(heap.X + .22f * Cos(i * 2.4f) * i * .4f, .03f + (i == 0 ? .06f : 0), heap.Z + .22f * Sin(i * 2.4f) * i * .4f) * place, Vector4.One))], "between"); }
        if (Mood(w) != Killed) return; const int many = 230; var all = new Instance[many]; Vector2[] round = [new(-7, 5), new(7, 5), new(-1.9f, 12), new(13.4f, 16.4f), new(-3.2f, 16.2f), new(4.9f, 11.6f), new(.6f, 17.5f)];
        for (int i = 0; i < many; i++)
        {
            float x, z; if (i % 3 == 0) { var at = round[i / 3 % round.Length]; float a = Dice(i) * Tau, r = .5f + 1.7f * Pow(Dice(i + 200), 1.5f); (x, z) = (at.X + Cos(a) * r, at.Y + Sin(a) * r); } else (x, z) = ((Dice(i + 400) * 2 - 1) * 17, float.Lerp(21, -8, Pow(Dice(i + 600), 1.3f)));
            all[i] = new(Matrix4x4.CreateScale(.9f + .5f * Dice(i + 800)) * Matrix4x4.CreateRotationY(Dice(i + 1000) * Tau) * Matrix4x4.CreateTranslation(x, .045f, z) * place, Vector4.One);
        }
        Leaf.Many(canvas, all, "lie");
    }

    /// <summary>argued, argued:killed, argued:bound and argued:settled: inside the gate with the yard and the hall before one. With :left, :right and :middle close to those who stand there.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains(Killed) ? Killed : words.Contains(Bound) ? Bound : words.Contains(Settled) ? Settled : ""; (w.Facts["hunt.wake"], w.Facts["hunt.home"]) = ("none", "none"); if (how != "") w.Facts["hunt.tengu"] = how;
        var (from, sees) = words.Contains("left") ? (new Vector3(-1.9f, 0, 17.6f), new Vector3(-3.4f, 0, 14.8f)) : words.Contains("right") ? (new(3.6f, 0, 17.6f), new(3.9f, 0, 14)) : words.Contains("middle") ? (new(-2.0f, 0, 10.6f), new(.3f, 0, 8.5f)) : (new(.4f, 0, 22.6f), default);
        var at = LongWind.Home.On(from.X, 0, from.Z); var to = LongWind.Home.On(sees.X, 0, sees.Z) - at; return (Ground.On(at), Math.Atan2(-to.X, -to.Z));
    }
}
