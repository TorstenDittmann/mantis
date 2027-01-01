using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Opening;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// The village where nobody has died for forty years, and none was born. Eight houses round a kettle that is tied shut. They look fifty and move like people of ninety, everything
/// is swept, mended and stacked, and there is no child, no toy and no grave. X is east and Z is south, in metres from the middle of the village.
/// </summary>
internal static class Tokowa
{
    private static Place Place => Isle.Of("tokowa");
    private static Vector3 On(float x, float z, float up = 0) => Yard.On(x, z, up);
    private static float Dice(int k) => Maker.Dice(k, 1320);

    // ---------------------------------------------------------------- the houses

    private static readonly Lazy<Dwelling[]> Made = new(() =>
    [
        House(151, [Bars, Shop, Door], -20.5f, 3.2f, PI / 2, through: Glass.Bay), House(152, [Door, Shop, Bars], 8.2f, -19.5f, -.10f), House(153, [Shop, Bars, Door, Wall], -22.5f, -17.5f, .92f, lime: true), House(154, [Bars, Bars, Door, Bars, Bars], -9.5f, 24.5f, PI - .22f, tall: true, lime: true),
        House(155, [Door, Bars, Wall], 22.5f, -14.5f, -.72f), House(156, [Bars, Door, Bars], 9.5f, 23.5f, PI + .14f, lime: true), House(157, [Wall, Door, Bars], -26.0f, 18.0f, 2.02f), House(158, [Bars, Door, Bars], 33.5f, 13.5f, -PI / 2 - .12f, tall: true)
    ]);
    internal static Dwelling[] Village => Made.Value;
    private static readonly Lazy<Dwelling.Row> Row = new(() => new("all", Village));
    private static Dwelling House(int seed, Opening[] front, float x, float z, float turn, bool tall = false, bool lime = false, int through = -1) => new(new(seed, front) { Tall = tall, Deep = 4, Wall = lime ? Looks.Lime : Looks.Clay, Boards = seed % 2 == 0 ? Looks.Sootboard : Looks.Damp, Worn = true, Through = through, Sturdy = true, Old = true, Opens = seed == 155, Rear = true, Outline = seed is 153 or 154 or 157 ? Homes.Outline.Irises : Homes.Outline.None }, Place.At + new Vector3(x, 0, z), turn, Dressed);

    /// <summary>What stands before a house here: things in rows, by size, each at the place where it stood yesterday.</summary>
    private static void Dressed(Townhouse h, Maker shell, Maker fine)
    {
        float x = h.X, z = h.Z; int seed = h.Seed;
        for (int i = 0; i < h.Front.Length; i++)
        {
            float a = -x + i * Townhouse.Ken; int k = seed * 23 + i; switch (h.Front[i])
            {
                case Bars: if (seed == 153) break; if (Dice(k) < .5f) for (int j = 0; j < 4; j++) { int at = j; Put(shell, new(a + .28f + j * .42f, 0, z + .42f), 0, m => Jar(m, .62f - at * .11f)); } else for (int j = 0; j < 3; j++) { int at = j; Put(shell, new(a + .36f + j * .52f, 0, z + .40f), 0, m => Plain.Tub(m, .22f - .025f * at, .34f - .04f * at, .8f)); } break;
                case Wall: Put(shell, new(a + .15f, 0, z + .27f), 0, m => Plain.Rick(m, 1.5f, 1.12f, .38f, seed)); break;
                case Door:
                    // Two pairs of sandals, side by side to a hair. Beside the door hangs a mirror, and it shows its back.
                    for (int j = 0; j < 4; j++) Put(fine, new(a + .52f + j * .10f + j / 2 * .16f, .225f, z + .60f), PI / 2, m => { var one = new Maker(); Sandal(one, .24f); m.Take(one.Less(.22f)); }); Put(shell, new(a + Townhouse.Ken - .10f, 0, z + .32f), .2f, Broom, -.10f); break;
            }
        }
        // Along the side the wood of one winter, which was not cold.
        foreach (int s in (int[])[-1, 1]) Put(shell, new(s * (x + .30f), 0, s > 0 ? z - .9f : z - 3.5f), s * PI / 2, m => Plain.Rick(m, 2.6f, 1.45f, .40f, seed + s));
        if (seed == 151) Glass.Room(h, shell, fine); if (seed == 152) Sewing(h, shell, fine); if (seed == 153) Spoons(h, shell, fine); if (seed == 155) Brooms(h, fine); if (seed == 154) Marks(h, shell);
    }

    /// <summary>The room of Umeno: a chest of small clothes, folded, and a mirror on the wall with its back to the room.</summary>
    private static void Sewing(Townhouse h, Maker m, Maker fine)
    {
        float a = -h.X + Townhouse.Ken, y = Townhouse.Raised + .015f, z = h.Z; m.Box(Looks.Tatami, new(1.62f, .035f, 1.40f), new Vector3(a + .9f, y, z - .92f), null, .004f); Put(m, new(a + .38f, y + .02f, z - 1.42f), 0, q => Chest(q, .52f, .50f, .34f)); Put(m, new(a + 1.45f, y + .02f, z - 1.40f), 0, Things.Lamp); Put(m, new(a + .92f, y + .02f, z - .80f), 0, Seat);
        Vector3[] dyes = [new(.60f, .08f, .06f), new(.86f, .80f, .70f), new(.20f, .28f, .42f), new(.80f, .42f, .30f), new(.50f, .50f, .24f), new(.62f, .34f, .46f)]; for (int c = 0; c < 2; c++) for (int i = 0; i < 9 - c * 3; i++) fine.Box(Looks.Hemp, new(.21f, .020f, .15f), new Vector3(a + .27f + c * .235f, y + .54f + i * .0215f, z - 1.42f), dyes[(i * 5 + c * 2) % 6], .008f, .06f * (Dice(i + c * 20) - .5f));
        var was = fine.At; fine.At = Matrix4x4.CreateTranslation(a + .95f, 1.62f, z - 1.655f) * was; Glass.Back(fine, .15f, 90); fine.At = was;
    }

    /// <summary>One spoon for each day. They hang before the house in strings of seven, and when a string is full he begins another.</summary>
    private static void Spoons(Townhouse h, Maker m, Maker fine)
    {
        float a = -h.X, y = Townhouse.Raised + .015f, z = h.Z; m.Box(Looks.Mat, new(1.60f, .02f, 1.40f), new Vector3(a + .9f, y, z - .90f), null, .004f); Put(m, new(a + .92f, y + .01f, z - .82f), 0, Seat); Put(m, new(a + 1.42f, y + .01f, z - .50f), 0, q => Plain.Basket(q, .20f, .20f)); Put(m, new(a + .34f, y + .01f, z - 1.35f), .3f, Things.Lamp);
        for (int i = 0; i < 60; i++) { var c = new Vector3(a + .55f + .75f * Dice(i + 120), y + .014f, z - .62f + .40f * Dice(i + 180)); var d = new Vector3(Cos(i * 2.4f), .2f * Dice(i), Sin(i * 2.4f)) * (.011f + .010f * Dice(i + 60)); fine.Timber(Looks.Clean, c - d, c + d, .008f, .003f, null, new(1.2f, .98f, .72f), 0); }
        void Spoon(Maker q, Vector3 at, float turn, float age, int k)
        {
            var tone = Vector3.Lerp(new(1.05f, .82f, .58f), new(.46f, .42f, .38f), age) * (.85f + .3f * Dice(k)); Put(q, at, turn, s => { s.Tube(Looks.Clean, [new(0, 0, 0), new(0, -.085f, .003f), new(0, -.150f, -.002f)], t => .0050f - .0012f * t, tone, 5); s.Sheet(Looks.Clean, (u, v) => { float b = u * Tau, r = Sin(v * PI / 2); return new(Cos(b) * r * .026f, -.180f + Sin(b) * r * .036f, .012f * (1 - r * r)); }, 10, 3, Vector3.UnitZ, (u, v) => new(u * .1f, v * .03f), (_, v) => new(tone * (.7f + .3f * v), 1)); s.Sheet(Looks.Clean, (u, v) => { float b = u * Tau, r = Sin(v * PI / 2); return new(Cos(b) * r * .026f, -.180f + Sin(b) * r * .036f, .010f * (1 - r * r) - .002f); }, 10, 3, -Vector3.UnitZ, (u, v) => new(u * .1f, v * .03f), (_, _) => new(tone, 1)); });
        }
        int n = 0; for (int row = 0; row < 2; row++) for (float q = a + Townhouse.Ken + .12f; q < h.X - .05f; q += .105f)
        {
            if (q > a + 2 * Townhouse.Ken + .15f && q < a + 3 * Townhouse.Ken - .1f) continue; n++; float zz = z + .36f + row * .20f + .03f * (Dice(n + 300) - .5f), top = Townhouse.First - .14f; fine.Tube(Looks.Rope, [new(q, top + .2f, zz), new(q, top - .72f, zz)], _ => .0022f, null, 4); int hung = row == 1 && q > h.X - .6f ? 3 : 7; for (int k = 0; k < hung; k++) Spoon(fine, new(q + .004f, top - .02f - k * .115f, zz + .006f), .9f * (Dice(n * 7 + k) - .5f) + (k % 2) * .5f, Math.Clamp(1.1f - q / h.X * .6f - row * .3f, 0, 1), n * 7 + k);
        }
    }

    /// <summary>The brooms of Kume. She keeps each one when it is done, and hangs it beside the last.</summary>
    private static void Brooms(Townhouse h, Maker m)
    {
        float a = -h.X + 2 * Townhouse.Ken; m.Bamboo(Looks.Bamboo, new(a - 1.7f, 2.30f, h.Z + .19f), new(a + 1.75f, 2.30f, h.Z + .19f), .014f); for (int i = 0; i < 13; i++) { float s = .46f + .034f * i; Put(m, new(a - 1.55f + i * .26f, 2.27f - 1.28f * s, h.Z + .20f), 1.3f * i, q => Broom(q), 0, 0, s); m.Cord(Looks.Rope, .003f, new Vector3(a - 1.55f + i * .26f, 2.27f, h.Z + .20f), new Vector3(a - 1.55f + i * .26f, 2.32f, h.Z + .20f)); }
    }

    /// <summary>Beside the door of the headman somebody has taken the plane to the post, from the knee to the height of a child of ten.</summary>
    private static void Marks(Townhouse h, Maker m)
    {
        m.Sheet(Looks.Clean, (u, v) => h.Face(2, .42f + .88f * v) + new Vector3((u - .5f) * .118f * (1 - .4f * Pow(Abs(v * 2 - 1), 8)), 0, .0010f - .003f * Sin(v * PI)), 6, 40, Vector3.UnitZ, (u, v) => new(v * .9f, u * .12f), (_, v) => new(new Vector3(1.25f, 1.0f, .74f) * (.92f + .10f * Sin(v * 60)), 1));
        // Where the knife had gone too deep one still sees a line. There are nine, and the last is no higher than the others would have grown.
        for (int i = 0; i < 9; i++) { float y = .58f + i * .072f + .014f * Dice(i + 400), w = .030f + .030f * Dice(i + 420); m.Box(Looks.Dark, new(w, .0022f, .0012f), h.Face(2, y) + new Vector3(-.054f + w / 2, 0, .0010f), null, .0002f); }
    }
    public static Vector3 Post => Village[3].At.On(Village[3].House.Face(2, .95f).X, .95f, Village[3].House.Face(2, .95f).Z);

    // ---------------------------------------------------------------- the ground and the small things

    private static readonly Lazy<(Mesh[] Near, Mesh[] Fine, Mesh Casts)> Yard_ = new(() =>
    {
        Maker m = new() { Spare = true }, fine = new() { Spare = true }, ground = new() { Spare = true }; Yard.Ground_(ground, Village); Yard.Prints(ground); Yard.Petals(m, fine); Yard.Props(m); Yard.Beds(m, fine); Hedges.Make(m, ground);
        var casts = Lean.Shadow(m.Shapes(), .16f, .02f); ground.Take(m); return (ground.Done(casts: false), fine.Done(casts: false), casts);
    });

    // ---------------------------------------------------------------- who lives here

    private static bool Killed(ProjectGame w) => w.Fact("hunt.roots") is not ("" or null);
    /// <summary>Everybody stops when the bells ring, and looks at the place, at the height of a child. After a while they look at who it really was.</summary>
    internal static Vector3? Startled(ProjectGame w) => Cords.Rang(w) is var (at, since) && since < 260 ? since < 190 ? at + new Vector3(0, .78f, 0) : w.Hunter.Eyes : null;

    /// <summary>When the work is put away, and when it begins. In between they walk to the bench at the north road, slowly, and sit there until morning.</summary>
    private const float Dusk = 18.2f, Dawn = 5.4f, Pace = .52f;
    internal readonly record struct Stand(Vector3 Feet, Vector3 Ahead, bool Sits, Work Does, float Speed, float Shuts = -1) { public Days.Deed Deed { get; init; } public float Since { get; init; } }
    /// <summary>How far the door of Kume stands open: from when she is back in the morning until she shuts it.</summary>
    internal static float Opened(ProjectGame w) => Kume.Pushed(w) ? 1 : Hers(w);
    internal static float Hers(ProjectGame w) { if (Killed(w)) return 0; if (Kume.Waits(w) || w.Hour is > 8 and < 16) return 1; var s = Where(w, "kume"); if (s.Shuts >= 0) return EarlyDoor.Open(s.Shuts); return s.Does == Work.Sweeps || !s.Sits && Exact.Far(s.Feet, Posts["kume"].Place) < Exact.Far(EarlyDoor.Before, Posts["kume"].Place) && s.Feet.Z > EarlyDoor.Before.Z && Vector3.Dot(s.Ahead, EarlyDoor.Before - s.Feet) * (w.Hour < 12 ? -1 : 1) > 0 ? 1 : 0; }
    private static Vector3 Off(int house, float x, float z) { var h = Village[house]; return h.At.On(-h.House.X + x, 0, h.House.Z + z); }
    private static readonly Dictionary<string, (Vector3 Place, Vector3 Ahead, Work Does, Vector3[] Way, int Seat, float After)> Posts = new()
    {
        ["umeno"] = (Off(1, 2.72f, -.80f) + new Vector3(0, Townhouse.Raised + .05f, 0), Ahead(1), Work.Sews, [Off(1, 2.72f, .75f), On(1.5f, -13.5f), On(-6.4f, -22), On(-12.0f, -33.6f)], 0, 0),
        ["kyubei"] = (Off(2, .92f, -.82f) + new Vector3(0, Townhouse.Raised + .045f, 0), Ahead(2), Work.Carves, [Off(2, .92f, .75f), On(-9.5f, -16.5f), On(-9.2f, -25), On(-13.6f, -33.4f)], 1, .06f),
        ["kume"] = (On(4.4f, -7.2f), Vector3.Normalize(new Vector3(1, 0, .22f)), Work.Sweeps, [EarlyDoor.Before, On(17.0f, -9.6f), On(6.0f, -11.8f), On(-1.0f, -11.5f), On(-6.8f, -21), On(-10.6f, -33.8f)], 2, -1.45f)
    };
    private static Vector3 Ahead(int house) { var (s, c) = MathF.SinCos(Village[house].At.Turn); return new(s, 0, c); }

    /// <summary>How far a point is from the ways that they walk in the evening and in the morning.</summary>
    internal static float Trodden(Vector2 p) { float best = 99; var o = On(0, 0); foreach (var post in Posts.Values) { var line = post.Way.Prepend(post.Place).ToArray(); for (int i = 0; i + 1 < line.Length; i++) best = Min(best, Ground.SegmentFar(new(o.X + p.X, 0, o.Z + p.Y), line[i] with { Y = 0 }, line[i + 1] with { Y = 0 })); } return best; }

    /// <summary>Up and down along the houses. She goes one foot further while the broom is in the air.</summary>
    internal static (Vector3 Place, Vector3 Ahead) Sweeping(ProjectGame w)
    {
        var (place, ahead, _, _, _, _) = Posts["kume"]; float beat = w.Tick / 60f * .42f, whole = Floor(beat), step = whole + Math.Clamp((beat - whole - .52f) / .42f, 0, 1), along = step * .17f % 26; bool back = along > 13; float d = back ? 26 - along : along; return (Ground.On(place + ahead * d), back ? -ahead : ahead);
    }

    /// <summary>Where somebody is at an hour. It follows from the hour alone, so that nobody has to be watched while nobody is there.</summary>
    internal static Stand Where(ProjectGame w, string id)
    {
        float hour = w.Hour; if (id == "denzo" && Answers.Digs(w)) return new(Answers.Digger, Answers.Into, false, Work.None, 0); if (id == "denzo" && Baskets.Guards(w) is var (by, over)) return new(by, over, false, Work.Leans, 0); if (!Killed(w) && hour is > 6.2f and < 17.9f && Days.Where(w, id) is { } day) return day; if (id == "denzo") return new(On(Yard.Kettle.X + 2.35f, Yard.Kettle.Y + .55f), Vector3.Normalize(new Vector3(1, 0, -.25f)), false, Work.Leans, 0);
        var (place, ahead, does, way, seat, after) = Posts[id]; const float Seconds = 150;
        if (id == "kume") (place, ahead) = Sweeping(w);
        // The bench has its back to the village. Whoever sits there looks up the road.
        var end = Yard.Sits(seat, out var north); Span<Vector3> path = stackalloc Vector3[way.Length + 3]; path[0] = place; way.CopyTo(path[1..]); path[^2] = Yard.On(0, 0) + (Yard.BenchAt.Translation - Yard.On(0, 0)) - north * .95f + new Vector3(north.Z, 0, -north.X) * (-1.45f + seat * 1.05f); path[^1] = end;
        float all = 0; for (int i = 1; i < path.Length; i++) all += Exact.Far(path[i], path[i - 1]); float stands = id == "kume" && !Kume.Waits(w) ? Pace * EarlyDoor.Stays : 0; all += stands; float lasts = all / Pace / Seconds, leave = Dusk + after, home = Dawn + after, gone = hour >= leave ? (hour - leave) / lasts : hour < home ? 1 : 1 - (hour - home) / lasts; if (gone <= 0) return new(place, ahead, does != Work.Sweeps, does, 0); if (gone >= 1) return new(end, north, true, Work.None, 0);
        float go = gone * all; if (stands > 0)
        {
            // At her door she stops, with the face to the wood.
            float door = Exact.Far(path[1], path[0]); if (go > door + stands) go -= stands; else if (go > door) return new(Ground.On(path[1]), -EarlyDoor.Out, false, Work.None, 0, (go - door) / Pace);
        }
        int k = 1; while (k < path.Length - 1 && go > Exact.Far(path[k], path[k - 1])) { go -= Exact.Far(path[k], path[k - 1]); k++; } float leg = Exact.Far(path[k], path[k - 1]), t = Math.Clamp(go / leg, 0, 1); var at = Vector3.Lerp(path[k - 1], path[k], t); var on = Vector3.Normalize((path[k] - path[k - 1]) with { Y = 0 }); if (hour < home + lasts) on = -on;
        // Up and down one step at the edge of the boards.
        float floor = Ground.Height(at.X, at.Z), high = k == 1 ? path[0].Y - floor : k == path.Length - 1 ? end.Y - floor : 0, edge = k == 1 ? 1 - Math.Clamp((t * leg - .75f) / .35f, 0, 1) : k == path.Length - 1 ? Math.Clamp((t * leg - .35f) / .35f, 0, 1) : 0; at.Y = floor + Max(0, high) * edge; return new(at, on, false, Work.None, Pace);
    }
    internal static readonly string[] Folk_ = ["sen", "umeno", "kyubei", "kume", "denzo"];
    /// <summary>Who is here now. After the hunt two have gone away, and one has died after forty years of waiting for it.</summary>
    internal static IEnumerable<string> Here(ProjectGame w) => Killed(w) ? ["sen", "denzo"] : Folk_;
    internal static readonly (string, Likeness.Kind, bool)[] Bodies = [("sen", Likeness.Kind.Out, true), ("aged", Likeness.Kind.Out, true), ("umeno", Likeness.Kind.Out, true), ("umeno", Likeness.Kind.Out, false), ("denzo", Likeness.Kind.Out, true), ("kyubei", Likeness.Kind.Out, true), ("kyubei", Likeness.Kind.Out, false), ("kume", Likeness.Kind.Out, false), ("kume", Likeness.Kind.Out, true), ("denzo", Likeness.Kind.Out, false)];

    private static void People_(Canvas canvas, ProjectGame w)
    {
        var bells = Startled(w); foreach (string id in Here(w))
        {
            if (id == "sen") continue; var s = Where(w, id); var (says, since) = Neighbours.Says(w, id); float near = Vector3.Distance(canvas.Eye, s.Feet); Vector3? look = says != null ? canvas.Eye : bells ?? (s.Does is Work.None or Work.Leans ? s.Speed > 0 ? null : near < 5 ? canvas.Eye : s.Feet + s.Ahead * 9 + new Vector3(1.6f * Sin(canvas.Time * .21f + id.Length), 1.0f, 0) : null);
            float? beat = s.Does == Work.Sweeps ? (w.Tick + canvas.Blend) / 60f * .42f : s.Does == Work.Rakes ? Days.Strokes(w, canvas.Blend) : null; Folk.People.Draw(canvas, new(id, s.Feet, s.Ahead, look, s.Sits, says, since, Does: s.Does, Beat: beat, Speed: s.Speed, Years: 1, Bow: s.Speed > 0 ? .10f : 0, Stance: id == "denzo" && says == null && Answers.Digs(w) ? Answers.Swings(Answers.Turn(w, canvas.Blend)) : s.Shuts >= 0 ? EarlyDoor.Pushes(s.Shuts) : Days.Stance(w, s, canvas.Blend), Idles: s.Shuts < 0 && s.Deed == Days.Deed.None && !(id == "denzo" && Answers.Digs(w))));
        }
    }

    // ---------------------------------------------------------------- drawing

    /// <summary>What takes long to make here, one piece after the other.</summary>
    internal static IEnumerable<Action> Parts()
    {
        yield return () => _ = Village; yield return () => Row.Value.Ahead(); foreach (var h in Village) foreach (var part in h.Parts()) yield return part; yield return () => _ = Yard_.Value; foreach (var part in EarlyDoor.Parts()) yield return part; foreach (var part in Kume.Parts()) yield return part; foreach (var part in Answers.Ahead()) yield return part;
        foreach (var thing in (House[])[.. Yard.Wood, Yard.Shrine, Yard.Bowls, Yard.Boards, .. Yard.Wash, Yard.Stub, .. Days.Pieces, .. Cords.Pieces, .. Glass.Pieces, Lamp, Out]) yield return () => { while (thing.Ahead()) { } }; foreach (var part in Folk.People.Ahead(Bodies)) yield return part;
    }
    private const float Far = 420; private static IEnumerator<Action>? _parts; private static Task? _coming; private static bool _asked, _ready; private static int _pictures;
    /// <summary>All of it is made while one is still on the road, beside the game, or one part in every few pictures in a browser. See <see cref="Pass.Coming"/>.</summary>
    private static bool Come(float far)
    {
        if (_ready) return true; if (!_asked) { if (far > Far) return false; _asked = true; if (!OperatingSystem.IsBrowser()) _coming = Backstage.Run(() => { foreach (var part in Parts()) part(); }); else _parts = Parts().GetEnumerator(); }
        if (_coming != null) { if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); _ready = _coming.IsCompleted; } else if (_parts != null && ++_pictures % 4 == 0 && !_parts.MoveNext()) (_parts, _ready) = (null, true); else if (_pictures % 4 == 0) _parts?.Current(); return _ready || far < 130;
    }

    public static void Solids(Plan plan)
    {
        for (int i = 0; i < Village.Length; i++) if (i != EarlyDoor.House_) Village[i].House.Solids(Village[i].At, plan); Kume.Solids(plan); Yard.Solids(plan); Hedges.Solids(plan); Cords.Solids(plan);
    }
    public static void Tick(ProjectGame w) { if (Exact.Far(w.Hunter.Feet, Place.At) > 140) return; Cords.Tick(w); Glass.Tick(w); Kume.Tick(w); }

    private static readonly House Lamp = new("tokowa-lamp", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Lit, .30f), 1), Out = new("tokowa-lamp-out", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Pane, .30f), 1);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = On(0, 0); float far = Vector3.Distance(canvas.Eye, middle); if (far > 760 || !Come(far)) return; float hour = w.Hour, glow = Homestead.Glow(canvas), t = canvas.Time; bool lit = hour is > 17.6f or < 6.2f, killed = Killed(w);
        bool joined = Row.Value.Far(canvas.Eye); if (joined && canvas.Sees(middle, 60, 760)) Row.Value.Draw(canvas); for (int i = 0; i < Village.Length; i++) { bool lamp = lit && !(killed && i is not (0 or 3)); Village[i].Draw(canvas, lamp, lamp ? glow * .62f : glow, joined); }
        for (int i = 0; i < Yard.Stacks.Length; i++) { var s = Yard.Stacks[i]; Yard.Wood[i].Draw(canvas, Matrix4x4.CreateRotationY(i == 4 ? 0 : i * 1.3f) * Matrix4x4.CreateTranslation(On(s.X, s.Z))); } Yard.Shrine.Draw(canvas, Matrix4x4.CreateTranslation(On(Yard.Kettle.X, Yard.Kettle.Y))); if (far > 190) return;
        var here = Matrix4x4.CreateTranslation(middle); var (near, fine, casts) = Yard_.Value; void Add(Mesh mesh, string id, RenderPass passes, int maps = Batch.AllCascades) => canvas.Scene.Batches.Add(new(mesh, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "tokowa-" + id, Passes = passes, ShadowCascades = maps, Layers = Shades.Fine });
        for (int i = 0; i < near.Length; i++) Add(near[i], "yard" + i, RenderPass.Color); Add(casts, "casts", RenderPass.Shadow, 0b0011); if (far < 75) for (int i = 0; i < fine.Length; i++) Add(fine[i], "fine" + i, RenderPass.Color);
        Yard.Bowls.Draw(canvas, Yard.BowlsAt); Yard.Boards.Draw(canvas, Yard.BenchAt); if (!killed) Days.Wash(canvas, w); Cords.Draw(canvas); if (far < 90) Yard.Baskets(canvas);
        // Beside every door a mirror that shows its back.
        for (int i = 0; i < Village.Length; i++) { var h = Village[i]; int bay = Array.IndexOf(h.House.Front, Door); var nail = h.House.Face(bay, 1.62f); var at = h.At.On(nail.X, nail.Y, nail.Z + .004f); if (Vector3.Distance(canvas.Eye, at) < 26) Glass.Charm.Draw(canvas, Matrix4x4.CreateRotationY(h.At.Turn) * Matrix4x4.CreateTranslation(at), RenderPass.Color, copy: i); }
        Lights(canvas, lit, glow); People_(canvas, w); Days.Draw(canvas, w, killed); EarlyDoor.Draw(canvas, Kume.Slid(canvas, w)); Kume.Draw(canvas, w); Answers.Tokowa(canvas, w); if (far < 90) Glass.Draw(canvas, w, lit, glow);
    }

    private static void Lights(Canvas canvas, bool lit, float glow)
    {
        float t = canvas.Time, strong = Math.Clamp(glow * 1.6f, .30f, 1); var hook = On(Yard.Kettle.X + 1.25f, Yard.Kettle.Y + 1.36f, 1.78f); (lit ? Lamp : Out).Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(t * 1.3f)) * Matrix4x4.CreateTranslation(hook), RenderPass.Color, true, 0, lit ? glow * .5f : 1); if (!lit) return;
        canvas.Lights.Add(LocalLight.Point(hook, new Vector3(1, .56f, .24f) * .20f * strong * (1 + .04f * Sin(t * 9) + .03f * Sin(t * 21)), 10, true) with { Scatter = .25f, Falloff = 1.2f });
        var watch = Vector3.Transform(new Vector3(1.62f, Yard.Seat + .55f, .02f), Yard.BenchAt); canvas.Lights.Add(LocalLight.Point(watch + new Vector3(0, .12f, 0), new Vector3(1, .57f, .25f) * .15f * strong * (1 + .05f * Sin(t * 7.1f) + .04f * Sin(t * 17)), 9, false) with { Scatter = .22f, Falloff = 1.2f });
        // The open rooms of Umeno and Kyubei have a lamp in them, whether somebody sits there or not.
        foreach (var (house, x, z) in ((int, float, float)[])[(1, 3.25f, -1.30f), (2, .34f, -1.30f)]) canvas.Lights.Add(LocalLight.Point(Off(house, x, z) + new Vector3(0, 1.05f, 0), new Vector3(1, .58f, .26f) * .10f * strong * (1 + .05f * Sin(t * 8.3f + house)), 5.5f, false) with { Scatter = .08f, Falloff = 1.3f });
    }
}
