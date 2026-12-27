using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// Who lives in Amagaura, and where everybody is. While it rains they sit together, mend and talk. When the rain stops at night they get up and make noise, each at a place of
/// their own, with their backs to the sea. Two do not take part: Genpachi, who says that he is deaf, and Nami, who goes out to the end of the pier.
/// </summary>
internal sealed class Neighbours
{
    /// <summary>What the village does: work by day, sit together in the rain, make noise against the calm, and be quiet at first light. On a dry evening the nets come in, and they eat on the beach, see <see cref="Supper"/>.</summary>
    internal enum Hours { Day, Rain, Calm, Dawn, Nets, Supper }

    /// <summary>A place where somebody is. Way leads to it from the place in the middle that all places of one person have in common, and Face is whom they look at.</summary>
    internal sealed record Post(Vector3 At, Vector3 Toward, bool Sits, Work Does = Work.None, string? Face = null, Vector3? Sees = null, params Vector3[] Way);

    /// <summary>What their hands sound like in this step. Calm takes it.</summary>
    public readonly List<(string Cue, Vector3 At, float Strength)> Heard = [];
    internal sealed class One(string id)
    {
        public readonly string Id = id; public Vector3 Feet, Before, Ahead = new(0, 0, 1); public bool Here; internal Post? At, Goes; internal readonly Queue<Vector3> Road = []; public int Waits;
        /// <summary>Whether they are where they want to be, and settled.</summary>
        public bool Settled => Here && Goes == At && Road.Count == 0 && Waits == 0;
        internal float Beat, Turns, Beaten;
        /// <summary>The beat between two ticks, so that the hands do not tremble on a fast screen.</summary>
        internal float Beats(float blend) => MathF.Abs(Beat - Beaten) < .5f ? float.Lerp(Beaten, Beat, blend) : Beat;
        /// <summary>Nobody gets up at the same moment as the others.</summary>
        internal int Late => Id switch { "haru" => 0, "tome" => 75, "heita" => 38, "umi" => 30, "nami" => 90, _ => 0 };
    }

    private static readonly ConditionalWeakTable<ProjectGame, Neighbours> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    public static Neighbours Of(ProjectGame w) => Games.GetValue(w, _ => new());

    public readonly One[] All = [new("isa"), new("sango"), new("umi"), new("haru"), new("heita"), new("tome"), new("nami"), new("genpachi")];
    /// <summary>Whoever tells a story here keeps them at one of their hours with this, and gives them free with null. The weather goes on as it likes.</summary>
    public Hours? Held;
    public Hours Now { get; private set; } private bool _here, _wet;
    public One this[string id] => All.First(a => a.Id == id);

    // ---------------------------------------------------------------- the places

    private const float F = Isa.Floor, Sill = Isa.Floor - .03f; private static Vector3 H(float x, float y, float z) => Isa.Home.On(x, y, z);
    private static Vector3 Land(Vector3 p) => Ground.On(p); private static Vector3 Shore(float x, float z) => Land(Amagaura.On(x, 0, z)); private static Vector3 Hall(float x, float z) => Land(Amagaura.In(x, 0, z));
    private static readonly Vector3 Fire = H(.9f, F + .1f, -.1f), Spare = H(.88f, F + .05f, 1.02f), Door = H(.9f, F, 2.35f), Porch = H(.9f, Sill, 3.25f), Eaves = H(.9f, Sill, 3.55f), Foot = Land(H(.9f, 0, 5.3f)), Corner = Land(H(-5.5f, 0, 4.6f)), Yard = Shore(8.2f, -37.6f), Sea = Amagaura.On(-3, 1, 60);
    private static Vector3 Ring(float turn, float far = 1.25f) => Land(Yard + new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)) * far);

    private static readonly Dictionary<(string, Hours), Post?> Posts = new()
    {
        [("isa", Hours.Day)] = new(H(-2.35f, F, 1.10f), H(.5f, F, .2f), true, Work.Mends),
        [("isa", Hours.Rain)] = new(H(-2.35f, F, 1.10f), H(.5f, F, .2f), true, Work.Mends),
        [("isa", Hours.Calm)] = new(H(.95f, F, -1.08f), Fire, true, Work.Claps, "umi"),
        [("isa", Hours.Dawn)] = new(H(.95f, F, -1.08f), Fire, true, Sees: Spare),
        [("sango", Hours.Day)] = new(H(2.55f, Sill, 3.35f), Sea, true, Face: "umi", Way: [H(.2f, F, 1.75f), Door, Porch]),
        [("sango", Hours.Rain)] = new(H(-.12f, F, -.20f), Fire, true, Face: "umi"),
        [("sango", Hours.Calm)] = new(H(-.12f, F, -.20f), Fire, true, Work.Claps, "isa"),
        [("sango", Hours.Dawn)] = new(H(-.12f, F, -.20f), Fire, true),
        [("umi", Hours.Day)] = new(H(3.25f, Sill, 3.35f), Sea, true, Sees: Sea, Way: [H(1.95f, F, 1.45f), Door, Porch]),
        [("umi", Hours.Rain)] = new(H(1.90f, F, -.08f), Fire, true, Face: "sango"),
        [("umi", Hours.Calm)] = new(H(1.90f, F, -.08f), Fire, true, Work.Claps, "isa"),
        [("umi", Hours.Dawn)] = new(H(1.90f, F, -.08f), Fire, true),
        // Three from the houses behind sit on Isa's porch as long as it rains. At first light they go home.
        [("haru", Hours.Rain)] = new(H(2.65f, Sill, 3.35f), H(1.9f, Sill, 3.7f), true, Face: "heita", Way: [Corner, Foot, Eaves]),
        [("heita", Hours.Rain)] = new(H(-.75f, Sill, 3.35f), H(.6f, Sill, 3.7f), true, Face: "haru", Way: [Corner, Foot, Eaves]),
        [("tome", Hours.Rain)] = new(H(3.55f, Sill, 3.35f), H(2.4f, Sill, 3.7f), true, Face: "haru", Way: [Corner, Foot, Eaves]),
        [("haru", Hours.Calm)] = new(Ring(0), Yard, false, Work.Drums, "heita"),
        [("heita", Hours.Calm)] = new(Ring(2.3f), Yard, false, Work.Beats, "haru"),
        [("tome", Hours.Calm)] = new(Ring(-2.2f), Yard, false, Work.Claps, "haru"),
        [("nami", Hours.Day)] = new(Hall(.55f, 2.55f), Hall(2.6f, 1.9f), true, Work.Carves),
        [("nami", Hours.Rain)] = new(Hall(.55f, 2.55f), Hall(2.6f, 1.9f), true, Work.Carves),
        [("nami", Hours.Calm)] = new(Amagaura.On(-1.55f, 0, -.75f), Sea, false, Sees: Sea, Way: [Hall(1.35f, 4.7f), Shore(0, -32.5f), Amagaura.On(0, 0, -29), Amagaura.On(0, 0, -5)]),
        // Whoever hung something there looks after it in the morning.
        [("nami", Hours.Dawn)] = new(Amagaura.On(-1.55f, 0, -.75f), Sea, false, Sees: Amagaura.On(-2.35f, 1.1f, -.5f), Way: [Hall(1.35f, 4.7f), Shore(0, -32.5f), Amagaura.On(0, 0, -29), Amagaura.On(0, 0, -5)]),
        [("genpachi", Hours.Day)] = new(Hall(9.2f, 1.5f), Hall(9.6f, 9), true, Work.Mends),
        [("genpachi", Hours.Rain)] = new(Hall(9.2f, 1.5f), Hall(9.6f, 9), true, Work.Mends),
        [("genpachi", Hours.Calm)] = new(Hall(9.2f, 1.5f), Hall(9.6f, 9), true, Work.Mends),
    };
    private static Post Eats(float turn, params Vector3[] way) => new(Coast.Supper.Seat(turn), Coast.Supper.Fire, true, Work.Eats, "fire", null, way);
    private static readonly Vector3[] Steps_ = [H(.2f, F, 1.75f), Door, Porch, Eaves, Foot];
    /// <summary>The evening on the beach. Isa only comes when nothing knocks any more.</summary>
    private static readonly Dictionary<(string, Hours), Post> Evening = new()
    {
        [("haru", Hours.Nets)] = new(Coast.Supper.First, Coast.Supper.Inland, false, Way: [Shore(0, -32.5f), Amagaura.On(0, 0, -29), Amagaura.On(0, 0, -20)]), [("heita", Hours.Nets)] = new(Coast.Supper.Last, Coast.Supper.Inland, false, Way: [Shore(0, -32.5f), Amagaura.On(0, 0, -29), Amagaura.On(0, 0, -18)]),
        [("tome", Hours.Nets)] = Eats(MathF.PI) with { Does = Work.None }, [("tome", Hours.Supper)] = Eats(MathF.PI) with { Does = Work.None }, [("haru", Hours.Supper)] = Eats(1.95f), [("heita", Hours.Supper)] = Eats(-1.95f),
        [("isa", Hours.Supper)] = Eats(.95f, Steps_), [("sango", Hours.Supper)] = Eats(-.95f, Steps_), [("umi", Hours.Supper)] = Eats(-.38f, Steps_)
    };
    /// <summary>What they do by day since nothing takes the ladle any more: the pier gets its boards back, and somebody goes to the end of the beach alone, before anybody else is up there, and bows to the water.</summary>
    private static readonly Dictionary<string, Post> Mended = new() { ["heita"] = new(Coast.Supper.Works(.30f, .62f), Coast.Supper.Works(.30f, 0), true, Sees: Coast.Supper.Works(.30f, 0), Way: [Shore(0, -32.5f), Amagaura.On(0, 0, -29)]), ["nami"] = new(Coast.Supper.Works(-.45f, -1.05f), Coast.Supper.Works(-.1f, 0), true, Work.Carves, Way: [Hall(1.35f, 4.7f), Shore(0, -32.5f), Amagaura.On(0, 0, -29)]), ["tome"] = new(Shore(17.5f, -29.8f), Sea, false, Sees: Sea, Way: [Shore(0, -36), Shore(9, -31)]) };
    private static bool Mends(ProjectGame w, string id) => Mended.ContainsKey(id) && Folk.Answers.How(w, "ladle") != "" && w.Chapter == Chapter.Free && w.Running == null && !_rains(w) && (id == "tome" ? w.Hour < 9.5f : w.Hour is > 8 and < 16.4f);
    private static bool _rains(ProjectGame w) => Of(w)._wet;
    private readonly Supper _supper = new();
    private static bool Opens(ProjectGame w) => Lend.Done(w) != "" && w.Fact("coast.seat") != "" && w.Chapter == Chapter.Free;
    // The children come from the village behind the house and go round it, because the door looks at the sea.
    private static readonly Vector3 Homeward = Shore(3, -62);
    /// <summary>Whether Heita kneels at the new boards with the mallet, and does not speak.</summary>
    public bool Nails(ProjectGame w) => this["heita"] is { Settled: true } a && Now == Hours.Day && a.At is { } its && Mended["heita"] == its && Tale.Seat.Lips(w, "heita") == null;
    /// <summary>Since nobody has to bail any more, the children do it for fun, see <see cref="Folk.Bailed"/>.</summary>
    private static readonly Dictionary<string, Post> Bails = new[] { "sango", "umi" }.ToDictionary(id => id, id => { var (at, to) = Folk.Bailed.Bench(id == "sango"); return new Post(at, to, false, Work.Wets, Way: [.. Steps_, Shore(11.5f, -35.4f)]); });
    private static Post? Place(ProjectGame w, string id, Hours now) => now == Hours.Day && Bails.TryGetValue(id, out var bails) && Folk.Bailed.Plays(w) ? bails : now is Hours.Day or Hours.Nets && Mends(w, id) && !(now == Hours.Nets && Evening.ContainsKey((id, now))) ? Mended[id] : now is not (Hours.Nets or Hours.Supper) ? Posts.GetValueOrDefault((id, now)) : Evening.TryGetValue((id, now), out var post) && (id is not ("isa" or "sango" or "umi") || Opens(w)) ? post : Posts.GetValueOrDefault((id, now == Hours.Nets ? Hours.Day : Hours.Rain));

    // ---------------------------------------------------------------- how they get there

    private static bool _made;
    /// <summary>Their bodies are made beside the game while one is still on the road.</summary>
    public static void Come()
    {
        if (_made || OperatingSystem.IsBrowser()) return; _made = true;
        (string, Folk.Likeness.Kind, bool)[] who = [.. new[] { "isa", "sango", "umi", "haru", "heita", "tome", "nami", "genpachi/coast" }.SelectMany(id => new[] { true, false }.Select(sits => (id, Folk.Likeness.Kind.Out, sits)))]; Backstage.Run(() => { foreach (var piece in People.Ahead(who)) piece(); foreach (var piece in Coast.Supper.Parts()) piece(); });
    }

    public void Tick(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Yard) > 150) { if (_here) { _here = false; foreach (var a in All) a.Here = false; } return; }
        float rain = Air.Over(w, Bay.Village).Rain; if (rain > .16f) _wet = true; else if (rain < .05f) _wet = false; else if (!_here) _wet = true;
        var was_ = Now; Now = Held is { } held ? held : Dry(w) is { } dry ? dry : w.Hour is >= 6.6f and < 17.6f ? Hours.Day : w.Hour is >= 4.6f and < 6.6f ? Hours.Dawn : _wet || w.Hour is >= 17.6f and <= 18.6f ? Hours.Rain : Lend.Done(w) != "" ? Hours.Rain : Hours.Calm;
        foreach (var a in All) { a.Beaten = a.Beat; a.Before = a.Feet; Go(a, a.Id == "genpachi" && Tale.Remains.Away(w) || a.Id == "nami" && Lend.Night(w) || a.Id is "sango" or "umi" && Hounds.WhaleShrine.Morning(w) ? null : Place(w, a.Id, Now), _here); } _here = true; Whales(w); Greets(w);
        if (Now == Hours.Nets) { if (was_ != Hours.Nets) _supper.Morning(); _supper.Haul(this["haru"], this["heita"]); } else if (Now is Hours.Day) _supper.Morning(); else if (Now != Hours.Dawn) _supper.Rests(true);
        // Isa keeps the time in the house, and the children are never quite with her. Tome claps to the drum, see Calm.
        foreach (var a in All)
        {
            if (a is not { Settled: true, At.Does: Work.Claps } || a.Id == "tome") continue; float was = MathF.Floor(a.Beat); a.Beat = this["isa"].Turns + (a.Id == "isa" ? 0 : a.Id == "sango" ? -.045f : .06f * MathF.Sin(this["isa"].Turns * .9f)); if (a.Id == "isa") { a.Turns += 1.7f / 60; a.Beat = a.Turns; }
            if (MathF.Floor(a.Beat) > was) Heard.Add((a.Id == "isa" ? "coast-clap" : "coast-clap-child", a.Feet + new Vector3(0, .5f, 0) + Scale(a.Ahead, .25f), .8f + .2f * MathF.Abs(MathF.Sin(a.Beat * 7.3f + a.Id.Length))));
        }
    }

    /// <summary>What a dry evening is for, as long as no story needs the village. A net that is on their shoulders is carried to its place first.</summary>
    private Hours? Dry(ProjectGame w) => _wet || w.Running != null || w.Chapter != Chapter.Free || Tale.Quiet.Here(w) ? null : w.Hour is >= 16.4f and < 17.7f || Now == Hours.Nets && _supper.Carries && w.Hour is >= 17.7f and < 18.4f ? Hours.Nets : w.Hour >= 17.7f && w.Hour < (Lend.Done(w) != "" ? 20.4f : 18.6f) ? Hours.Supper : null;

    /// <summary>When the mother and her calf have gone back into the sea, one hears of it here the next time by day, from the man who says that he hears nothing.</summary>
    private void Whales(ProjectGame w)
    {
        if (w.Tick % 20 != 0 || Now != Hours.Day || w.Chapter != Chapter.Free || w.Running != null || w.VoiceTicks > 0 || w.Fact("whale.end") != "sea" || w.Fact("coast.whales") != "" || this["genpachi"] is not { Settled: true } old || Far(w.Hunter.Feet, old.Feet) > 4.5f) return;
        w.Facts["coast.whales"] = "1"; w.Speak("“Two,” says Genpachi, who is deaf, and does not look up from his net. “A large one and a small one. I have heard them since the morning.”", 440);
    }

    /// <summary>When it is quiet in front of the pier, Isa speaks first the next time one comes to her. The words are in Tale/Givers.</summary>
    private void Greets(ProjectGame w)
    {
        if (w.Tick % 20 == 0 && Now is not (Hours.Calm or Hours.Dawn) && w.Chapter == Chapter.Free && w.VoiceTicks <= 0 && this["isa"] is { Settled: true } isa && Far(w.Hunter.Feet, isa.Feet) < 4.5f && Tale.Givers.First(w, "isa") is { } says) w.Speak(says, 300);
    }

    private static void Go(One a, Post? goal, bool walks)
    {
        if (!walks) { a.Road.Clear(); a.Waits = 0; a.At = a.Goes = goal; a.Here = goal != null; if (goal != null) { a.Feet = a.Before = goal.At; a.Ahead = Unit(Flat(goal.Toward - goal.At)); } return; }
        if (!a.Here) { if (goal == null) return; (a.Feet, a.Before, a.Here, a.At, a.Goes) = (Homeward, Homeward, true, null, null); a.Waits = a.Late * 2; }
        if (goal != a.Goes)
        {
            var was = a.Goes; a.Goes = goal;
            if (goal != null && was != null && was.At == goal.At) { if (a.Road.Count == 0) a.At = goal; }
            else
            {
                // The same way back to the middle, and from there the new one. Whoever sits gets up first.
                if (a.Road.Count == 0 && a.At is { Sits: true }) a.Waits = 50 + a.Late;
                // Whoever is still on the way goes back only as far as they have come.
                var old = was?.Way ?? []; int left = a.Road.Count, back = left - old.Length - 1; var road = a.Road.ToArray(); a.Road.Clear();
                if (back > 0) foreach (var p in road[..back]) a.Road.Enqueue(p); else foreach (var p in old[..Math.Clamp(old.Length - Math.Max(0, left - 1), 0, old.Length)].Reverse()) a.Road.Enqueue(p); if (a.Id is "sango" or "umi" && (goal == null) != (was == null)) foreach (var p in goal == null ? Steps_.Append(Corner) : Steps_.Append(Corner).Reverse()) a.Road.Enqueue(p); foreach (var p in goal?.Way ?? []) a.Road.Enqueue(p); a.Road.Enqueue(goal?.At ?? Homeward);
            }
        }
        if (a.Waits > 0) { a.Waits--; return; }
        if (a.Road.TryPeek(out var to))
        {
            var way = Flat(to - a.Feet); bool last = a.Road.Count == 1;
            if (Length(way) < (last && a.Goes != null ? .05f : .35f)) { a.Road.Dequeue(); if (last) { a.At = a.Goes; if (a.Goes == null) a.Here = false; } return; }
            float pace = MathF.Min(1.35f / 60, Length(way)); a.Ahead = Turn(a.Ahead, Unit(way), .10f); a.Feet = Ground.Walk(a.Feet, Scale(Unit(way), pace), .12f); return;
        }
        if (a.At is { } here) a.Ahead = Turn(a.Ahead, Unit(Flat(here.Toward - here.At)), .06f);
    }

    /// <summary>Calm lets the hands do what one hears. Left is how many ticks it is until the next hit.</summary>
    public void Hits(string id, int count, int left, int quick) => this[id].Beat = count + 1 - MathF.Min(1, left / (float)quick);

    // ---------------------------------------------------------------- the picture

    /// <summary>Somebody put a lamp on a pole into the stones, so that they see each other.</summary>
    private static readonly Vector3 Beside = Hall(1.22f, 3.0f) + new Vector3(0, .15f, 0), Eave = H(1.95f, F + 1.62f, 3.62f);
    private static readonly Vector3 Pole = Ring(1.15f, 1.55f); private const float Hangs = 1.72f;
    public static readonly House Stake = new("coast-stake", (m, _, _) =>
    {
        m.Bamboo(Looks.Cane, new(0, -.35f, 0), new(.03f, Hangs + .34f, 0), .019f, new(.75f, .66f, .54f)); m.Tube(Looks.Smoked, [new(.02f, Hangs + .28f, -.02f), new(.02f, Hangs + .30f, .14f), new(.02f, Hangs + .27f, .23f)], _ => .008f, null, 6); m.Cord(Looks.Rope, .003f, new Vector3(.02f, Hangs + .28f, .21f), new Vector3(.02f, Hangs + .16f, .21f));
        for (int i = 0; i < 9; i++) { float a = i * .7f, r = .10f + .05f * Maker.Dice(i, 990); m.Stone(Looks.Field, new(MathF.Cos(a) * r, .03f, MathF.Sin(a) * r), new Vector3(.15f, .11f, .13f) * (.8f + .5f * Maker.Dice(i, 991)), a, .7f, new(.6f, .6f, .58f), 8); }
    }, 1) { Plain = 14 };
    /// <summary>What Genpachi kneels on. It follows the stones.</summary>
    public static readonly House Mat = new("coast-mat", (m, _, _) =>
    {
        float Low(float x, float z) => Ground.Height(Seat.X + x, Seat.Z + z) - Seat.Y + .035f + .010f * Maker.Wave(x * 4, z * 4, 992); m.Sheet(Looks.Mat, (u, v) => { float x = (u - .5f) * 1.5f, z = (v - .5f) * 1.9f; return new(x, Low(x, z), z); }, 24, 30, Vector3.UnitY, (u, v) => new(v * 1.9f, u * 1.5f), (u, v) => new(.40f, .385f, .36f, 1));
    }, 1.4f) { Plain = 20 };
    private static readonly Vector3 Seat = Hall(9.2f, 1.5f) + Scale(Unit(Flat(Hall(9.6f, 9) - Hall(9.2f, 1.5f))), .45f);

    public void Draw(Canvas canvas, ProjectGame w)
    {
        if (!_here) return; var at = Matrix4x4.CreateRotationY(MathF.Atan2(Yard.X - Pole.X, Yard.Z - Pole.Z)) * Matrix4x4.CreateTranslation(Pole);
        if (canvas.Sees(Pole, 3, 160)) Stake.Draw(canvas, at); if (canvas.Sees(Seat, 2, 120)) Mat.Draw(canvas, Matrix4x4.CreateTranslation(Seat));
        if (w.Hour is < 5.6f or > 17.6f && canvas.Sees(Pole, 9, 160))
        {
            float t = canvas.Time, flicker = 1 + .05f * MathF.Sin(t * 6.7f) + .04f * MathF.Sin(t * 15.3f); var hung = new Vector3(.02f, Hangs, .21f); Shed.Paper.Draw(canvas, Matrix4x4.CreateTranslation(hung) * at, RenderPass.Color, light: Homestead.Glow(canvas) * flicker);
            canvas.Lights.Add(LocalLight.Point(Vector3.Transform(hung - new Vector3(0, .05f, 0), at), new Vector3(1, .56f, .24f) * .34f * flicker, 9, Vector3.Distance(canvas.Eye, Pole) < 20) with { Scatter = .22f, Falloff = 1.4f });
        }
        bool late = w.Hour is > 21.5f or < 6.9f;
        // Nami has a small lamp of her own on the ground, because one cannot carve in one's own shadow. She leaves it burning when she goes. Another one hangs over those who sit on the porch.
        Small(Beside, .4f, .085f); if (Now is Hours.Rain or Hours.Calm or Hours.Supper) Small(Eave, Isa.Home.Turn, .13f);
        void Small(Vector3 place, float turn, float strong)
        {
            if (w.Hour is >= 5.6f and <= 17.6f || !canvas.Sees(place, 5, 90)) return; float low = 1 + .06f * MathF.Sin(canvas.Time * 5.9f + place.X) + .03f * MathF.Sin(canvas.Time * 13.7f); Shed.Paper.Draw(canvas, Matrix4x4.CreateScale(.85f) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(place), RenderPass.Color, light: Homestead.Glow(canvas) * low);
            canvas.Lights.Add(LocalLight.Point(place + new Vector3(0, place == Beside ? .16f : -.1f, 0), new Vector3(1, .56f, .24f) * strong * low, 4.5f, false) with { Scatter = .1f, Falloff = 1.4f });
        }
        // The net and the drum stay where they are when nobody is there who works with them.
        if (this["isa"] is not { Settled: true, At.Does: Work.Mends } && canvas.Sees(Isa.Home.On(-1.6f, F, 1), 1, 24)) Isa.Heap.Draw(canvas, Isa.Home.Place);
        if (this["haru"] is not { Settled: true, At.Does: Work.Drums } && canvas.Sees(Yard, 2, 120)) { var to = Unit(Flat(Yard - Ring(0))); Works.Alone(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(Ring(0))); }
        foreach (var a in All)
        {
            if (!a.Here) continue; var feet = canvas.Between(a.Before, a.Feet); if (!canvas.Sees(feet, 2, 120)) continue; bool there = a.Settled; var post = there ? a.At : null;
            // Who works does not look up. Everybody else looks at whoever comes close, and then back to where they looked before.
            if (a.At?.Face == "fire" && there && (canvas.Time * .4f + a.Id[0]) % 5 > 3.6f) post = post! with { Face = a.Id switch { "haru" => "heita", "heita" => "tome", "umi" => "sango", _ => "haru" } };
            bool small = a.Id is "sango" or "umi", sleeps = small && late && post is { Sits: true, Does: Work.None }; float far = Vector3.Distance(feet, canvas.Eye); int seed = a.Id.Sum(c => c);
            Vector3? look = post?.Sees ?? (post?.Face == "fire" ? Coast.Supper.Fire + new Vector3(0, .35f, 0) : post?.Face is { } face && this[face] is { Here: true } other ? canvas.Between(other.Before, other.Feet) + new Vector3(0, other.Settled && other.At?.Sits == true ? .78f : 1.35f, 0) : null);
            if (post?.Does is null or Work.None or Work.Claps && far < 4.5f && a.Id != "nami" && (canvas.Time + seed) % 9 < 4) look = canvas.Eye;
            var said = Tale.Seat.Lips(w, a.Id); if (said != null) look = canvas.Eye; var does = post?.Does ?? Work.None; if (does == Work.Eats && far < 3.4f && (canvas.Time + seed) % 9 < 3) look = canvas.Eye; bool mends = there && Now == Hours.Day && a.At is { } its && Mended.GetValueOrDefault(a.Id) == its, hits = a.Id == "heita" && Nails(w); float breath_ = canvas.Time % 17, bows = mends && a.Id == "tome" ? .80f * Mantis.Core.Easing.Smooth(Math.Clamp((breath_ - 4) / 2, 0, 1)) * Mantis.Core.Easing.Smooth(Math.Clamp((13 - breath_) / 2.2f, 0, 1)) : 0; if (bows > 0) look = null;
            bool stirs = a.Id == "tome" && there && Now is (Hours.Nets or Hours.Supper); if (stirs && look == null) look = Coast.Supper.Fire + new Vector3(0, .6f, 0);
            People.Draw(canvas, new(a.Id == "genpachi" ? "genpachi/coast" : a.Id, feet, a.Ahead, sleeps ? null : look, post?.Sits == true, Says: said?.Text, Since: said?.Since ?? 0, Asleep: sleeps, Barefoot: small || a.Id == "isa", Speed: Far(a.Before, a.Feet) * 60, Does: does, Beat: does is Work.Drums or Work.Beats or Work.Claps ? a.Beats(canvas.Blend) : null, Bow: bows, Stance: hits ? Coast.Supper.Nails(Coast.Supper.Nailed(w.Tick, canvas.Blend)) : stirs ? Coast.Supper.Stirs(canvas.Time) : _supper.Carries && a.Id is ("haru" or "heita") ? Coast.Supper.Bears : null, Idles: !stirs && !hits && bows == 0));
        }
        _supper.Draw(canvas, w, this);
    }
}
