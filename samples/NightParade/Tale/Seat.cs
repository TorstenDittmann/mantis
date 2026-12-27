using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The evening in Amagaura, where the road along the marsh ends. It rains, and in Isa's house everybody laughs and mends. Beside the fire one place is free, with a bowl before it that is full to the
/// brim, and nobody says that it is taken. Then the rain stops, and they all begin to make noise. One can clap with them, or keep still and hear why. At the end of the pier a child hangs up a ladle.
/// Facts, which the contract of Coast remembers: "coast.seat" = sat or door, "coast.clap" = clapped or still, "coast.nami" = held, took or in. Nobody says who it is that knocks, or what they want.
/// </summary>
internal sealed class Seat : Hunt
{
    public override string Id => "seat";
    public override string Title => "One seat more";
    public override Place Where => Isle.Of("amagaura");
    public override Step[] Steps { get; } = [new("rain", Rain), new("calm", Stops), new("night", Night), new("light", Light)];
    public override bool Ready(ProjectGame w) => w.Hour is > 15.5f and < 21.5f && Far(w.Hunter.Feet, Hearth) < 17;

    // ---------------------------------------------------------------- the places

    private const float F = Isa.Floor; private static Vector3 H(float x, float y, float z) => Isa.Home.On(x, y, z);
    internal static Vector3 Hearth => H(.9f, F, -.1f); private static Vector3 Spare => H(.88f, F + .05f, 1.02f);
    /// <summary>In the draught beside the door, and the door itself. The third is the ground before the steps.</summary>
    private static Vector3 Draught => H(2.2f, F, 1.72f); private static Vector3 Sill => H(.9f, F, 2.35f); private static Vector3 Eaves => H(.9f, F, 3.35f); private static Vector3 Foot => Ground.On(H(.9f, 0, 5.4f));
    private static Vector3 Taken(ProjectGame w) => w.Fact("coast.seat") == "sat" ? Spare : Draught;
    private static Vector3 End => Amagaura.On(0, 0, -1.2f); private static Vector3 Out(float far) => Amagaura.On(-6, -1, far);
    private static Neighbours.One One(ProjectGame w, string id) => Neighbours.Of(w)[id];

    // ---------------------------------------------------------------- what one game remembers

    internal sealed class Now
    {
        public bool Asks, Bed, Shuts, Up; public string Said = ""; public int Ticks, Heard, Claps, Well; public float Lid, LidBefore, Last; public (string Id, string Text, int From)? Says;
        public int Pick = -1, Stuck, Aside, Wait; public Vector3 Was;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    private sealed class Sky { public float Falls, Dry; public long Tick; public bool Rains = true; }
    private static readonly ConditionalWeakTable<ProjectGame, Sky> Skies_ = [];
    internal static void Forget(ProjectGame w) { Games.Remove(w); Skies_.Remove(w); }
    public override void Clear(ProjectGame w)
    {
        base.Clear(w); if (w.Hunter.Seated) Up(w, Sill); float lid = Of(w).Lid; int pick = Of(w).Pick; Games.Remove(w); var n = Of(w); (n.Lid, n.LidBefore, n.Pick) = (lid, lid, pick); w.Dog.Naps = false; w.Dog.Leave();
    }

    /// <summary>Its own weather, so that the rain stops when the evening needs it and not when the hour does. Afterwards the sky goes back to what it was, slowly. Over is how much of it holds, Dry how much of the rain has stopped.</summary>
    internal static (float Over, float Dry) Weather(ProjectGame w)
    {
        if (!Skies_.TryGetValue(w, out var s)) { if (!Own(w)) return default; s = Skies_.GetValue(w, _ => new() { Tick = w.Tick }); }
        int gone = (int)Math.Clamp(w.Tick - s.Tick, 0, 600); s.Tick = w.Tick; if (gone > 0) { bool on = Own(w); s.Falls = Math.Clamp(s.Falls + (on ? gone : -gone) / 420f, 0, 1); s.Dry = Math.Clamp(s.Dry + (on && !s.Rains ? gone : -gone) / 300f, 0, 1); if (!on && s.Falls <= 0) Skies_.Remove(w); }
        return (Easing.Smooth(s.Falls), Easing.Smooth(s.Dry));
    }
    private static bool Own(ProjectGame w) => w.Running is Seat || Lend.Weathers(w);
    internal static void Rains(ProjectGame w, bool rains, bool atOnce = false) { Weather(w); var s = Skies_.GetValue(w, _ => new() { Tick = w.Tick }); s.Rains = rains; if (atOnce) (s.Falls, s.Dry) = (1, rains ? 0 : 1); }

    /// <summary>What one of them says, for their lips, and from where one hears it.</summary>
    internal static (string Text, float Since)? Lips(ProjectGame w, string id) => w.Running is Seat && Of(w).Says is { } s && s.Id == id ? (s.Text, (Of(w).Ticks - s.From) / 60f) : null;
    internal static Vector3? Voice(ProjectGame w, string text) => w.Running is Seat && Of(w).Says is { } s && s.Text == text ? One(w, s.Id).Feet + new Vector3(0, s.Id == "nami" ? 1.2f : .85f, 0) : null;
    internal static float Lid(ProjectGame w, float blend) => w.Running is Seat ? Easing.Smooth(float.Lerp(Of(w).LidBefore, Of(w).Lid, blend)) : 0;

    private static void Speak(ProjectGame w, string id, string text, int ticks) { Of(w).Says = (id, text, Of(w).Ticks); w.Speak(text, ticks); }
    private static void Down(ProjectGame w, Vector3 at, float low, Vector3 to) { var h = w.Hunter; h.Feet = h.FeetBefore = at; h.Seated = true; h.Low = low; h.Face(to); h.Pitch = -.05; }
    private static void Up(ProjectGame w, Vector3 at) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = at; }
    private static IEnumerable<Func<bool>> Shut(ProjectGame w, Action then, int dark = 25) { var n = Of(w); n.Shuts = true; yield return () => n.Lid >= 1; then(); int t = 0; yield return () => ++t > dark; n.Shuts = false; }
    private static Func<bool> For(int ticks) { int t = 0; return () => ++t > ticks; }

    // ---------------------------------------------------------------- the rain

    private static IEnumerable<Func<bool>> Rain(ProjectGame w)
    {
        var n = Of(w); Rains(w, true); w.Facts.Remove("coast.seat"); bool called = false;
        yield return () =>
        {
            if (!called && Far(w.Hunter.Feet, Hearth) < 9) { called = true; Speak(w, "isa", "“Come in as long as it rains,” says Isa.", 240); }
            if (called) w.Dog.Visit(Eaves, Hearth); return w.Fact("coast.seat") != "" || Away(w);
        };
        if (w.Fact("coast.seat") == "") yield break;
        foreach (var part in Shut(w, () => Down(w, Taken(w), .80f, Hearth))) yield return part; yield return For(150);
        // Whoever sits down there is not sent away. They only stop, and the child is not allowed to finish the sentence.
        if (w.Fact("coast.seat") == "sat") { Speak(w, "umi", "“But that is—” says Umi.", 130); yield return For(120); Speak(w, "isa", "“Eat,” says Isa.", 170); }
        else { Speak(w, "sango", "“There is a place by the fire,” says Sango.", 190); yield return For(190); Speak(w, "isa", "“No,” says Isa. “There is not.”", 210); }
        yield return For(420); foreach (var part in Shut(w, () => w.Hour = MathF.Max(w.Hour, 19), 50)) yield return part;
    }

    // ---------------------------------------------------------------- the calm

    private static IEnumerable<Func<bool>> Stops(ProjectGame w)
    {
        var n = Of(w); if (w.Hour is > 5 and < 18.8f) w.Hour = 19; w.Facts.Remove("coast.clap"); Rains(w, true, true); Down(w, Taken(w), .80f, Hearth); w.Dog.Visit(Eaves, Hearth); yield return For(420);
        Rains(w, false); var isa = One(w, "isa"); int t = 0; yield return () => isa is { Settled: true, At.Does: Folk.Work.Claps } || ++t > 1500;
        // Nobody asks. They look at one's hands.
        t = 0; yield return () => ++t > 330 || n.Claps > 0; if (n.Claps == 0) Speak(w, "isa", "“Clap,” says Isa, and does not look at you.", 210);
        t = 0; yield return () => ++t > 720 || n.Well >= 8; w.Facts["coast.clap"] = n.Well >= 5 ? "clapped" : "still";
        // Whoever keeps still hears it between two beats of the others. Those who clap hear nothing, and that is what it is for.
        if (n.Well < 5) for (int k = 0; k < 3; k++) { w.Cue("hull-knock", Out(38), .9f); if (k == 0 && w.Dog.Mood != Dogs.Away) w.Cue("whine", w.Dog.Feet, .7f); yield return For(41); }
        yield return () => n.Up;
    }

    // ---------------------------------------------------------------- the pier

    private static IEnumerable<Func<bool>> Night(ProjectGame w)
    {
        var n = Of(w); if (w.Hour is > 5 and < 18.8f) w.Hour = 19.2f; string kept = w.Fact("coast.nami"); Rains(w, kept == "in", true); if (kept == "") { Rains(w, false, true); } var nami = One(w, "nami"); int t = 0;
        yield return () => n.Bed || Away(w) || kept == "" && nami.Settled && Neighbours.Of(w).Now == Neighbours.Hours.Calm && Far(w.Hunter.Feet, nami.Feet) < 3.4f;
        if (w.Running == null) yield break;
        if (!n.Bed && kept == "")
        {
            Speak(w, "nami", "“Can you hold the light?” says Nami.", 100000); n.Asks = true; t = 0; yield return () => n.Said != "" || ++t > 1300 || Far(w.Hunter.Feet, nami.Feet) > 9; n.Asks = false; w.Speak("", 0); n.Says = null;
            if (n.Said != "") w.Facts["coast.nami"] = n.Said;
            if (n.Said == "held")
            {
                w.Hunter.Lamp.Lit = true; w.Cue("cloth", nami.Feet + new Vector3(0, 1, 0), .6f); yield return For(260); Speak(w, "nami", "“This one is good,” says Nami. “It took me nine evenings.”", 270); yield return For(330);
                for (int k = 0; k < 3; k++) { w.Cue("hull-knock", Out(24), 1); if (k == 0 && w.Dog.Mood != Dogs.Away) w.Cue("whine", w.Dog.Feet, .8f); yield return For(41); }
            }
            else if (n.Said == "took") { (w.Facts["coast.ladle"], w.Facts["coast.took"]) = ("whole", "1"); w.Cue("wood", nami.Feet + new Vector3(0, 1, 0), .6f); yield return For(120); Speak(w, "nami", "“Then I make another one,” says Nami. “I have wood.”", 260); }
            else if (n.Said == "in")
            {
                Speak(w, "nami", "“When it rains,” says Nami.", 200); yield return For(480);
                // The two of them stand there until it does. Behind them the noise stops, house by house.
                Rains(w, true); yield return For(240); Speak(w, "nami", "“Now,” says Nami.", 130);
            }
        }
        yield return () => n.Bed || Away(w); if (!n.Bed) yield break;
        foreach (var part in Shut(w, () => { Down(w, Draught, .36f, Hearth); w.Dog.Naps = true; }, 40)) yield return part; yield return For(260);
        foreach (var part in Shut(w, () => { w.Hour = 4.8f; w.Hunter.Health = 100; w.Facts["slept"] = "1"; w.Hunter.Lamp.Lit = false; }, 90)) yield return part;
    }

    // ---------------------------------------------------------------- the first light

    private static IEnumerable<Func<bool>> Light(ProjectGame w)
    {
        var n = Of(w); Rains(w, false, true); if (w.Hour is < 4.6f or > 6.1f) w.Hour = 4.8f; w.Facts.Remove("seat.seen"); Up(w, Draught); w.Hunter.Face(Spare); w.Dog.Visit(H(1.6f, F, 2.0f), Spare);
        yield return () => w.Fact("seat.seen") != "" || Away(w); if (w.Fact("seat.seen") == "") yield break;
        yield return For(290); Speak(w, "isa", "“It has rained in,” says Isa.", 240); yield return For(300); w.Finish(Verdict.None);
    }

    /// <summary>Whoever goes away in the middle of it has had this evening.</summary>
    private static bool Away(ProjectGame w) { if (Far(w.Hunter.Feet, Hearth) < 105) return false; w.Finish(Verdict.None); if (w.Fact("coast.seat") == "") w.Facts.Remove("hunt.seat"); return true; }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; n.LidBefore = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts ? 1 : -1) / 34f, 0, 1); if (n.Says is { } s && n.Ticks - s.From > 330 && !n.Asks) n.Says = null;
    }

    // ---------------------------------------------------------------- the hands

    /// <summary>One clap. It counts when it falls together with Isa's.</summary>
    private static void Clap(ProjectGame w) { var n = Of(w); var h = w.Hunter; n.Claps++; float beat = One(w, "isa").Beat; beat -= MathF.Floor(beat); if (beat is < .26f or > .74f) n.Well++; w.Cue("coast-clap", h.Eyes + Scale(h.Sight, .4f), .8f); }

    private static readonly (PlayerButtons Press, string Text, string Does)[] Sayings = [(Interact, "[look] Hold the light for her", "held"), (Reload | Inventory, "[scroll] Take the ladle from her", "took"), (Use, "[charm] “Come in with me.”", "in")];
    public override bool Asks(ProjectGame w) => Of(w).Asks;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Sayings.Select(s => (s.Text, ""))];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (!n.Asks) { n.Heard = 0; return false; } if (++n.Heard < 45) return true;
        foreach (var (press, _, does) in Sayings) if ((input.Pressed & press) != 0) { n.Said = does; break; }
        return true;
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); string step = w.Fact("hunt.seat"); if (n.Shuts || n.Asks) yield break;
        if (step == "rain" && !w.Hunter.Seated)
        {
            yield return new("seat.sit", Spare + new Vector3(0, .1f, 0), "Sit down by the fire", g => { g.Facts["coast.seat"] = "sat"; g.Cue("cloth", Spare, .6f); }) { Reach = 2.3f };
            yield return new("seat.door", Draught + new Vector3(0, .1f, 0), "Sit down by the door", g => { g.Facts["coast.seat"] = "door"; g.Cue("cloth", Draught, .6f); }) { Reach = 2.3f };
        }
        if (step == "calm" && w.Hunter.Seated && One(w, "isa") is { Settled: true, At.Does: Folk.Work.Claps })
        {
            if (w.Fact("coast.clap") == "") yield return new("seat.clap", Hearth + new Vector3(0, .5f, 0), "Clap", Clap) { Reach = 5 };
            else yield return new("seat.up", Sill + new Vector3(0, 1.0f, 0), "Get up", g => Of(g).Up = true) { Reach = 5 };
        }
        if (step == "night" && !w.Hunter.Seated && !n.Bed) yield return new("seat.bed", Draught + new Vector3(0, .1f, 0), "Lie down", g => Of(g).Bed = true) { Reach = 2.3f };
        if (step == "light" && w.Fact("seat.seen") == "") yield return new("seat.look", Spare + new Vector3(0, .05f, 0), "Look closely", g => { g.Facts["seat.seen"] = "1"; g.Tell(w.Fact("coast.seat") == "sat" ? "The mat is wet, and so is your back. The roof is whole." : "The mat is wet. The drops go as far as the door.", 270); }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>For the studio: where a step begins, and where one looks.</summary>
    internal static (Vector3 At, Vector3 To) From(string step) => step switch { "rain" => (Foot, Hearth), "pier" => (Amagaura.On(0, 0, -7), Amagaura.On(0, 0, 0)), _ => (Sill, Hearth) };
    /// <summary>The way in, for whoever tries the game without having seen it.</summary>
    internal static Vector3? Next(ProjectGame w) => w.Fact("roads.end") == "amagaura" && w.Fact("hunt.seat") == "" ? Foot : null;

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 3.999f); if (n.Wait > 0) n.Wait--; string step = w.Fact("hunt.seat"), id = w.Offer?.Id ?? "";
        PlayerCommand Press(PlayerButtons b) { if (n.Wait > 0) return default; n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = (int)((random.Value() - .5f) * 120); } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .8f ? 1 : 0)); }
        bool inside = Within(h.Feet, 2.55f), porch = Within(h.Feet, 4.9f);
        PlayerCommand Into(string what, Vector3 at) => inside ? id == what ? Look(at, Press(Interact)) : Far(Flat(at), Flat(h.Feet)) > 1.1f ? Walk(at) : Look(at, default) : Beside(h.Feet) ? Walk(Foot) : porch ? Walk(Sill) : Far(h.Feet, Foot) > 1 && Far(Flat(h.Feet), Flat(Foot)) > .8f && !Within(h.Feet, 6.2f) ? Walk(Foot) : Walk(Sill);
        // Zero sits by the fire, claps and holds the light. One sits by the door, keeps still and takes the ladle. Two sits by the fire, keeps still and waits for the rain. Three claps and goes to sleep.
        if (n.Shuts) return default; if (n.Asks) return Look(One(w, "nami").Feet + new Vector3(0, 1.1f, 0), Press(Sayings[n.Pick % 3].Press & (Interact | Reload | Use)));
        if (step == "rain") return h.Seated ? default : n.Pick % 2 == 0 ? Into("seat.sit", Spare) : Into("seat.door", Draught);
        if (step == "calm")
        {
            if (w.Fact("coast.clap") != "") return Look(Sill + new Vector3(0, 1, 0), id == "seat.up" ? Press(Interact) : default); if (n.Pick is not (0 or 3)) return Look(Hearth + new Vector3(0, .5f, 0), default);
            float beat = One(w, "isa").Beat, was = n.Last; n.Last = beat; return Look(Hearth + new Vector3(0, .5f, 0), id == "seat.clap" && MathF.Floor(beat) > MathF.Floor(was) ? new(Held: Interact, Pressed: Interact) : default);
        }
        if (step == "night")
        {
            if (h.Seated) return default; var nami = One(w, "nami"); if (n.Pick == 3 || w.Fact("coast.nami") != "" && n.Says == null && (n.Pick != 2 || Neighbours.Of(w).Now == Neighbours.Hours.Rain)) return On(h.Feet) is { } back && back.Z > -30 ? Walk(Amagaura.On(0, 0, back.Z - 3)) : Into("seat.bed", Draught);
            if (w.Fact("coast.nami") != "") return Look(Amagaura.On(0, 1, 40), default); if (inside) return Walk(Eaves); if (porch) return Walk(Foot); if (On(h.Feet) is { } on) return on.Z < -2.2f ? Walk(Amagaura.On(0, 0, MathF.Min(-1.2f, on.Z + 3))) : Look(nami.Feet + new Vector3(0, 1.1f, 0), default); return Walk(Amagaura.On(0, 0, -32));
        }
        if (step == "light" && w.Fact("seat.seen") == "") return Into("seat.look", Spare);
        return default;
    }
    /// <summary>Under this roof, as far out as this.</summary>
    /// <summary>On the ground, but not before the steps: from there the porch is only an edge that one runs against.</summary>
    private static bool Beside(Vector3 at) => at.Y < H(0, F - .2f, 0).Y && MathF.Abs(Dot(Flat(at - Foot), Unit(Flat(H(1, 0, 0) - H(0, 0, 0))))) > .4f;
    private static bool Within(Vector3 at, float out_) { var o = H(0, 0, 0); var x = Unit(Flat(H(1, 0, 0) - o)); var z = Unit(Flat(H(0, 0, 1) - o)); var p = Flat(at - o); return MathF.Abs(Dot(p, x)) < 4.5f && Dot(p, z) is > -2.7f && Dot(p, z) < out_; }
    /// <summary>Where one is on the pier, or nothing.</summary>
    private static Vector3? On(Vector3 at) { var o = Amagaura.On(0, 0, 0); var x = Unit(Flat(Amagaura.On(1, 0, 0) - o)); var z = Unit(Flat(Amagaura.On(0, 0, 1) - o)); var p = Flat(at - o); var q = new Vector3(Dot(p, x), 0, Dot(p, z)); return MathF.Abs(q.X) < 2.4f && q.Z > -33 ? q : null; }
}
