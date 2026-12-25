using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The first night in the room above the teahouse. The dog shows the way up. One hangs the scroll on its nail, gives the dog water, leaves the lamp burning or blows it out, and lies down.
/// In the middle of the night somebody small comes up the stair. With the lamp burning she knocks. Without it she stands there for a while and goes.
/// </summary>
internal sealed class Upstairs : Hunt
{
    public override string Id => "night";
    public override string Title => "The first night";
    public override Place Where => Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("stair", Stair), new("room", Room), new("night", Sleep)];
    private static bool Late(ProjectGame w) => w.Hour is > 18.4f or < 4;
    public override bool Ready(ProjectGame w) => w.Fact("hunt.mill") is "killed" or "bound" or "settled" && Late(w) && !(Face(w) && Woken(w)) && Far(w.Hunter.Feet, Loft.Foot) < (Face(w) ? 56 : 42);
    /// <summary>Whether one has promised to give the face at the windows a name. Then this night belongs to it, and one is woken when the lamps are out.</summary>
    private static bool Face(ProjectGame w) => w.Fact("otama") == "asked" && w.Fact("otama.night") == ""; private static bool Woken(ProjectGame w) => w.Hour is > 22.45f or < 12;

    internal sealed class Now { public Wake.Guest? Girl; public bool Lies, Opened, Asked, Again; public string Answer = ""; public int Halt, Heard; public int Pick = -1, Stuck, Aside, Wait; public Vector3 Was; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Dog.Leave(); w.Dog.Naps = false; w.Facts.Remove("room.door"); if (w.Hunter.Seated) Up(w); }

    /// <summary>Whether somebody is up there in the room, and not in the street below it.</summary>
    internal static bool Inside(ProjectGame w) => MathF.Abs(w.Hunter.Feet.Y - Loft.Middle.Y) < .6f && Far(w.Hunter.Feet, Loft.Middle) < 2.5f;
    private static Vector3 Bed => Loft.Pillow with { Y = Loft.Middle.Y };
    private static Vector3 Mat => Loft.Home.On(.35f, 0, .55f);

    // ---------------------------------------------------------------- the evening

    private static readonly Vector3 Halt = Ground.On(new(-311, 0, -372));
    /// <summary>On the way back from the pond the dog runs ahead, sits down in the road and looks up at the mountain. That is all that tells of the lights.</summary>
    internal static void Evening(ProjectGame w)
    {
        if (w.Running != null || !Late(w) || w.Fact("lights") == "seen" || w.Fact("hunt.mill") is not ("killed" or "bound" or "settled")) return;
        var n = Of(w); float far = Far(w.Hunter.Feet, Halt); if (n.Halt == 0) { if (far > 62 || w.Rival != null) return; n.Halt = 1; w.Dog.Visit(Halt, Lights.Middle); w.Cue("bark", w.Dog.Feet, .4f); return; }
        if (far < 7) { w.Facts["lights"] = "dog"; if (++n.Halt == 40) w.Cue("parade-far", w.Hunter.Eyes + Scale(Unit(Flat(Lights.Middle - w.Hunter.Eyes)), 30), 1); if (n.Halt == 170) w.Cue("whine", w.Dog.Feet, .5f); }
        // It does not wait for ever, and nobody has to stand still for it.
        if (n.Halt > 330 || far > 16 && Far(w.Hunter.Feet, Loft.Foot) < Far(Halt, Loft.Foot) - 8 || far > 90) { w.Facts["lights"] = "seen"; w.Dog.Leave(); }
    }

    private static IEnumerable<Func<bool>> Stair(ProjectGame w)
    {
        // It is there before you, as if it had lived here.
        // Whoever is still far away keeps it at his side, for by night it is the only one who knows the way. See Hounds.Onward.
        int t = 0; w.Facts.Remove("room.door"); yield return () => Inside(w) || Far(w.Hunter.Feet, Loft.Foot) < 20; w.Dog.Visit(Loft.Foot, Loft.Landing);
        yield return () => Inside(w) || Far(w.Hunter.Feet, Loft.Foot) < 5; w.Dog.Visit(Loft.Landing, Loft.Doorway);
        yield return () => Inside(w) || w.Dog.Visits || ++t > 400; w.Dog.Visit(Loft.Home.On(-.95f, 0, -.95f), Loft.Bowl);
        yield return () => Inside(w);
    }

    private static IEnumerable<Func<bool>> Room(ProjectGame w)
    {
        var n = Of(w); int t = 0; w.Facts.Remove("room.lamp"); w.Dog.Visit(Loft.Home.On(-.72f, 0, -.80f), Loft.Bowl);
        yield return () => n.Lies || !Late(w) || Far(w.Hunter.Feet, Loft.Foot) > 60 || w.Fact("night.water") != "" && ++t > 240;
        if (!n.Lies) { w.Dog.Naps = true; w.Dog.Visit(Loft.Feet + new Vector3(0, 0, 0), Loft.Window); }
        yield return () => n.Lies || !Late(w) || Far(w.Hunter.Feet, Loft.Foot) > 60;
        if (!n.Lies) { w.Finish(Verdict.None); yield break; }
    }

    // ---------------------------------------------------------------- the night

    private static void Down(ProjectGame w) { var h = w.Hunter; h.Feet = h.FeetBefore = Bed; h.Seated = true; h.Low = .36f; h.Face(Loft.Window); h.Pitch = .10; w.Cue("cloth", Bed, .5f); }
    private static void Up(ProjectGame w) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Bed; }

    private static IEnumerable<Func<bool>> Sleep(ProjectGame w)
    {
        var n = Of(w); n.Lies = true; Down(w); w.Facts["room.door"] = "shut"; w.Dog.Naps = true; w.Dog.Visit(Loft.Feet, Loft.Window); int t = 0; bool lamp = Loft.Burns(w);
        // The hours go by at the window: the stars, and the small lights under them.
        yield return () => ++t > 260;
        if (Face(w))
        {
            yield return () => { w.Hour += .0058f; return Woken(w); };
            // The dog hears it first. Then the roof creaks, slowly, from one end to the other, and nothing on it has feet.
            w.Dog.Naps = false; w.Dog.Visit(Loft.Home.On(-.6f, 0, .3f), Loft.Window); t = 0; yield return () => { if (++t == 70) w.Cue("growl", w.Dog.Feet, .5f); if (t is 130 or 205 or 290) w.Cue("litter-creak", Loft.Middle + new Vector3((t - 210) * .012f, 1.9f, 0), 1); return t > 350; };
            Up(w); w.Facts.Remove("room.door"); w.Finish(Verdict.None); w.Facts.Remove("hunt.night"); yield break;
        }
        yield return () => { w.Hour += .0058f; if (w.Hour >= 24) w.Hour -= 24; return w.Hour is > 2.2f and < 12; };
        t = 0; yield return () => ++t > 200;
        // Somebody comes up. Each step waits for the one before it, and the third one is always the loud one.
        var girl = n.Girl = new("suzu", 0, 0, false); girl.Feet = girl.Before = Loft.Foot; girl.Look = Loft.Landing; girl.Ahead = Unit(Flat(Loft.Landing - Loft.Foot)); girl.Hurry = .62f; girl.Goal = Loft.Landing; int step = 0;
        yield return () => { if (++t % 46 == 0) { step++; w.Cue(step % 3 == 0 ? "stair" : "foot-small", girl.Feet, step % 3 == 0 ? .8f : .35f); } if (t == 380) w.Dog.Naps = false; return Far(girl.Feet, Loft.Landing) < .45f || t > 200 + 700; };
        girl.Feet = girl.Before = Loft.Landing; girl.Goal = null; girl.Look = Loft.Doorway; w.Dog.Naps = false; w.Dog.Visit(Loft.Home.On(-.95f, 0, -1.2f), Loft.Landing); t = 0;
        if (lamp) { yield return () => n.Opened || ++t > 150; if (!n.Opened) w.Cue("knock", Loft.Doorway + new Vector3(0, .75f, 0), .45f); }
        t = 0; yield return () => { if (t == (lamp ? 720 : 360) && !n.Opened) { w.Cue("knock", Loft.Doorway + new Vector3(0, .75f, 0), .3f); w.Facts["night.knock"] = "2"; } return n.Opened || ++t > (lamp ? 1020 : 660); };
        string end = w.Fact("hunt.mill");
        if (!n.Opened)
        {
            // Nobody opens. A bowl is set down on the boards, slowly, because it is full.
            if (end == "settled") { w.Facts["night.bowl"] = "landing"; w.Cue("wood", Loft.Landing, .35f); t = 0; yield return () => ++t > 110; }
            girl.Hurry = .8f; girl.Goal = Loft.Foot; t = 0; step = 0; yield return () => { if (++t % 40 == 0) { step++; w.Cue(step % 3 == 0 ? "stair" : "foot-small", girl.Feet, step % 3 == 0 ? .7f : .3f); } return t > 420; };
            n.Girl = null; w.Facts["night"] = "slept"; w.Dog.Naps = true; w.Dog.Visit(Loft.Feet, Loft.Window);
        }
        else
        {
            girl.Look = w.Hunter.Feet; t = 0; yield return () => ++t > 90;
            w.Speak(end switch { "killed" => "“It does not knock any more,” she says. “I can not sleep when it does not knock.”", "bound" => "“Is it awake?” she asks.", _ => "“I am not to spill it,” she says." }, 100000); n.Asked = true;
            yield return () => { girl.Look = w.Hunter.Feet; return n.Answer != ""; }; n.Asked = false; w.Speak("", 0); w.Facts["night"] = n.Answer;
            if (n.Answer == "home")
            {
                // The dog has its own opinion about this.
                w.Dog.Visit(Loft.Foot, Isle.Of("mill").At); girl.Look = Loft.Foot; t = 0; yield return () => ++t > 130; girl.Hurry = .8f; girl.Goal = Loft.Foot; t = 0; yield return () => ++t > 420; n.Girl = null; w.Facts["night.dog"] = "gone";
            }
            else
            {
                if (n.Answer == "show") { w.Unroll(); w.Leafed = Leaves.Parade; t = 0; yield return () => !w.Reading || ++t > 900; }
                if (end == "settled") { w.Facts["night.bowl"] = "room"; w.Cue("wood", Loft.Bowl, .3f); }
                // Straight through the door first, or she goes past it and down again.
                girl.Hurry = .7f; girl.Goal = Loft.Doorway + Scale(Unit(Flat(Loft.Doorway - Loft.Landing)), .85f); t = 0; yield return () => Far(girl.Feet, girl.Goal!.Value) < .3f || ++t > 300;
                girl.Goal = Loft.Home.On(-.95f, 0, .55f); t = 0; yield return () => Far(girl.Feet, girl.Goal!.Value) < .4f || ++t > 500;
                // She has seen it at once. You have had it before your eyes all evening.
                girl.Goal = null; girl.Look = Loft.Window; t = 0; yield return () => ++t > 260; w.Speak("“There are more than yesterday,” she says.", 260); w.Cue("parade-far", Loft.Window, .6f); t = 0; yield return () => ++t > 330;
                // The mill has windows too.
                if (w.Fact("otama.night") != "") { girl.Look = w.Hunter.Feet; t = 0; yield return () => ++t > 60; w.Speak("“It came to ours, too.”", 230); t = 0; yield return () => ++t > 260; girl.Look = Loft.Window; }
                girl.Goal = Mat; t = 0; yield return () => Far(girl.Feet, Mat) < .4f || ++t > 300; girl.Goal = null; girl.Look = Loft.Window; girl.Sits = true; w.Dog.Naps = true; w.Dog.Visit(Mat + Scale(Unit(Loft.West), .7f), Mat);
            }
            // The door is not locked. Who does not want to lie down again can go.
            w.Cue("door", Loft.Doorway, .5f); n.Lies = false; n.Again = true; yield return () => n.Lies; n.Again = false;
            Down(w);
        }
        t = 0; yield return () => ++t > 200; yield return () => { w.Hour += .0058f; return w.Hour > (w.Fact("rest.otama") != "" ? 6.42f : 5.75f) && w.Hour < 12; };
        // Morning. Whoever slept here has gone, and has folded the blanket very small.
        n.Girl = null; if (w.Fact("night.bowl") == "landing") w.Facts["night.bowl"] = "empty"; t = 0; yield return () => ++t > (w.Fact("night") == "slept" ? 120 : 420); w.Dog.Naps = false; w.Dog.Leave(); w.Facts.Remove("room.door"); w.Facts.Remove("room.lamp"); w.Facts["slept"] = "1"; w.Hunter.Health = 100; Up(w); w.Finish(Verdict.None);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Girl?.Tick();
        // Who walks away from the town in the middle of it has had this night.
        if (w.Fact("hunt.night") == "night" && Far(w.Hunter.Feet, Loft.Foot) > 60) { w.Finish(Verdict.None); return; }
        // Nobody stays lying who wants to stand up.
        if (w.Hunter.Seated && n.Girl != null && !n.Opened && w.Hunter.Wants) { Up(w); n.Lies = false; }
    }

    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Says(w).Select(s => ($"{s.Key} {s.Text}", ""))];
    public override bool Asks(ProjectGame w) => Of(w).Asked;
    private static (PlayerButtons Press, string Key, string Text, string Does)[] Says(ProjectGame w) => w.Fact("hunt.mill") == "bound"
        ? [(Interact, "[look]", "“Come in.”", "in"), (Reload | Inventory, "[scroll]", "“Look for yourself.”", "show"), (Use, "[charm]", "“Go home.”", "home")]
        : [(Interact, "[look]", "“Come in.”", "in"), (Use, "[charm]", "“Go home.”", "home")];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (!n.Asked) { n.Heard = 0; return false; }
        // The hand that has just opened the door does not answer for you.
        if (++n.Heard < 45) return true;
        foreach (var (press, _, _, does) in Says(w)) if ((input.Pressed & press) != 0) { n.Answer = does; break; }
        return true;
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!Inside(w)) yield break; string step = w.Fact("hunt.night");
        if (step == "night" && n.Girl != null && !n.Opened && Far(n.Girl.Feet, Loft.Landing) < .6f) yield return new("night.open", Loft.Doorway + new Vector3(0, 1.0f, 0), "Open the door", g => { Of(g).Opened = true; g.Facts.Remove("room.door"); g.Cue("door", Loft.Doorway, .7f); }) { Reach = 2.4f };
        if (w.Hunter.Seated) yield break;
        if (w.Fact("night.scroll") == "") yield return new("night.scroll", Loft.Nail, "Hang the scroll on the nail", g => { g.Facts["night.scroll"] = "1"; g.Cue("paper", Loft.Nail, .9f); }) { Reach = 2.2f };
        if (w.Fact("night.water") == "") yield return new("night.water", Loft.Bowl + new Vector3(0, .1f, 0), "Water for the dog", g => { g.Facts["night.water"] = "1"; g.Cue("lap", Loft.Bowl, .7f); }) { Reach = 2.4f };
        bool out_ = w.Fact("room.lamp") == "out"; yield return new("night.lamp", Loft.Flame, out_ ? "Light the lamp" : "Blow out the lamp", g => { if (g.Fact("room.lamp") == "out") g.Facts.Remove("room.lamp"); else g.Facts["room.lamp"] = "out"; g.Cue(out_ ? "burn" : "breath", Loft.Flame, .3f); }) { Reach = 2.2f };
        if (step == "room" || step == "night" && n.Again) yield return new("night.bed", Loft.Pillow, "Lie down", g => { var m = Of(g); m.Lies = true; }) { Reach = 2.2f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly House Hung = new("hung-scroll", (m, _, _) =>
    {
        m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * .36f, -v * .80f, .010f + .012f * MathF.Sin(v * MathF.PI) + .003f * MathF.Sin(u * 5 + v * 7)), 8, 20, Vector3.UnitZ, (u, v) => new(u * .36f, v * .8f), (_, v) => new(new Vector3(.98f, .90f, .74f) * (1 - .10f * v), 1));
        foreach (float y in (float[])[0, -.80f]) m.Tube(Looks.Pole, [new(-.205f, y, .016f), new(.205f, y, .016f)], _ => .0125f, null, 12, null, 0, true); m.Cord(Looks.Rope, .003f, new Vector3(-.14f, .0f, .016f), new Vector3(0, .085f, .008f), new Vector3(.14f, .0f, .016f));
        Brushed.Write(m, "百鬼", new(-.075f, -.10f, .031f), new(.15f, 0, 0), new(0, -.15f, 0), .13f);
    }, 1);
    public static void Hang(ProjectGame w, Canvas canvas)
    {
        if (w.Fact("night.bowl") is { Length: > 0 } where && Vector3.Distance(canvas.Eye, Loft.Middle) < 14) WakePicture.Brimful(canvas, Matrix4x4.CreateTranslation(where == "room" ? Loft.Home.On(-1.14f, .006f, -.14f) : Loft.Landing + Scale(Unit(Flat(Loft.Landing - Loft.Doorway)), .22f) + new Vector3(0, .012f, 0)), where != "empty");
        if (w.Fact("night.scroll") == "" || Vector3.Distance(canvas.Eye, Loft.Nail) > 14) return; var out_ = Unit(Flat(Loft.Middle - Loft.Home.On(0, 0, -1)));
        Hung.Draw(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(out_.X, out_.Z)) * Matrix4x4.CreateTranslation(Loft.Nail - new Vector3(0, .09f, 0) - Scale(out_, .05f)));
    }
    public override void Draw(ProjectGame w, Canvas canvas)
    {
        // The moon stands in the window and draws an edge on the blanket and on the back of the dog.
        if (w.Hunter.Seated && Late(w) && Inside(w)) canvas.Lights.Add(LocalLight.Point(Loft.Window + Scale(Unit(Flat(Loft.Middle - Loft.Window)), .75f) + new Vector3(0, .02f, 0), new Vector3(.46f, .64f, 1) * .11f, 2.6f) with { Scatter = 0 });
        // She has not spilled a drop on the stair. Who stands before her sees by what the room gives back of the moon.
        bool bowl = w.Fact("hunt.mill") == "settled" && w.Fact("night.bowl") == "";
        if (Of(w).Girl is { } g)
        {
            WakePicture.Body(canvas, g, w); if (bowl && !g.Sits && Folk.People.Has("suzu") && canvas.Sees(g.Feet, 2, 120)) WakePicture.Brimful(canvas, Folk.People.Held("suzu"));
            if (Of(w).Opened) canvas.Lights.Add(LocalLight.Point(canvas.Between(g.Before, g.Feet) + Scale(Unit(Flat(canvas.Eye - g.Feet)), .60f) + new Vector3(0, 1.25f, 0), new Vector3(.66f, .74f, 1) * .026f, 1.25f) with { Scatter = 0 });
        }
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = (int)(random.Value() * 3.999f); if (n.Wait > 0) n.Wait--; string step = w.Fact("hunt.night");
        PlayerCommand Press(PlayerButtons b) { if (n.Wait > 0) return default; n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = (int)((random.Value() - .5f) * 120); } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .8f ? 1 : 0));
        }
        PlayerCommand Use_(string id, Vector3 at, float near = 1.1f) => Far(at, h.Feet) > near ? Walk(at) : Look(at, w.Offer?.Id == id ? Press(Interact) : default);
        if (n.Asked) return Press(Says(w)[n.Pick % Says(w).Length].Press & (Interact | Reload | Use));
        if (!Inside(w))
        {
            bool high = h.Feet.Y > Loft.Middle.Y - .5f; if (high) return Walk(Loft.Middle); bool on = h.Feet.Y > Loft.Foot.Y + .3f; return Walk(on || Far(h.Feet, Loft.Foot) < .45f ? Loft.Landing : Far(h.Feet, Loft.Foot) > 9 && Dot(h.Feet - Wake.On(0, 0), Wake.Along) is var u && Math.Abs(u - Dot(Loft.Foot - Wake.On(0, 0), Wake.Along)) > 3 ? Wake.On(Dot(Loft.Foot - Wake.On(0, 0), Wake.Along), 0) : Loft.Foot);
        }
        if (step == "room")
        {
            if (w.Fact("night.water") == "" && skill > .4f) return Use_("night.water", Loft.Bowl); if (w.Fact("night.scroll") == "") return Use_("night.scroll", Loft.Nail); if (n.Pick == 3 && w.Fact("room.lamp") == "") return Use_("night.lamp", Loft.Flame, 1.3f); return Use_("night.bed", Loft.Pillow, .9f);
        }
        if (n.Girl != null && !n.Opened && Far(n.Girl.Feet, Loft.Landing) < .6f && n.Pick != 2) return h.Seated ? new(MoveY: 1) : Use_("night.open", Loft.Doorway + new Vector3(0, 1.0f, 0), 1.2f);
        return n.Again ? Use_("night.bed", Loft.Pillow, .9f) : default;
    }
}
