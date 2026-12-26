using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The second face of the vixen, one night later. Beside the pass road somebody sits at a fire that you know. It is Oyuki, if you killed the ape, or else the bearer who ran away.
/// The fire makes no smoke, it warms nobody, and the snow lies whole up to the wood. You are asked one thing: what was in the den. You say what you look at, and it is kept.
/// </summary>
internal sealed class Coldfire
{
    private static readonly ConditionalWeakTable<ProjectGame, Coldfire> Games = [];
    public static Coldfire Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Away, Sits, Asks, Hears, Goes, Gone }
    public Does Now { get; private set; } public string Told { get; private set; } = "";
    private int _since, _sat = -1, _out = -1; private string _says = ""; private long _saysAt; private bool _greeted, _drawn; private Vector3 _ahead; private readonly Slips _slips = new();

    // ---------------------------------------------------------------- the place

    public static readonly Vector3 Fire = new(-1073.2f, 0, -441.0f); private const float High = -1.75f;
    private static Vector3 Away => field == default ? field = Unit(Flat(Fire - new Vector3(-1071.3f, 0, -435.9f))) : field;
    public static Vector3 Her => Ground.On(Fire + Scale(Away, 1.30f) + Scale(Right(Away), .62f)); public static Vector3 Seat => Ground.On(Fire - Scale(Away, 1.45f));
    /// <summary>The snow lies flat there. The island asks for it.</summary>
    public static float Level(float x, float z, float land) { float dx = x - Fire.X, dz = z - Fire.Z, far = dx * dx + dz * dz; if (far > 49) return land; return Mix(High, land, Mantis.Core.Easing.Smooth(Math.Clamp((MathF.Sqrt(far) - 2.6f) / 4.2f, 0, 1))); }
    public static float Outside(float x, float z) { float dx = x - Fire.X, dz = z - Fire.Z, far = dx * dx + dz * dz; return far > 225 ? 99 : MathF.Sqrt(far) - 2.9f; }

    // ---------------------------------------------------------------- the rules

    /// <summary>Whose face it is. Oyuki lived in the den for forty-nine years. She does not have to ask.</summary>
    public static string Face(ProjectGame w) => w.Fact("hunt.ape") == "killed" ? "oyuki" : "jinbei";
    private bool Ready(ProjectGame w) => !Tale.Quiet.Here(w) && Snowed.Lies(w, Fire) && w.Fact("fox.day") != "" && w.Fact("fox.told") == "" && w.Hour is < 5 or > 18.6f && w.Rival == null && w.Running == null && Far(w.Hunter.Feet, Fire) is > 22 and < 90 && Kuzuha.Of(w).Now is Kuzuha.Does.Away or Kuzuha.Does.Gone;

    public void Tick(ProjectGame w)
    {
        if (w.Tick % 30 == 0 && w.Fact("fox.first") != "" && w.Hour is > 8 and < 17) w.Facts["fox.day"] = "1";
        if (_out >= 0) _out++; if (Now == Does.Gone) { _slips.Tick(w); if (_out > 700 && w.Fact("fox.told") == "" && w.Fact("fox.day") == "") Reset(); return; }
        var h = w.Hunter; if (Now == Does.Away) { if (w.Tick % 20 == 0 && Ready(w)) Come(w); return; }
        _since++; float far = Far(h.Feet, Her); if (Now != Does.Goes) { if (far > 95) { Reset(); return; } }
        if (Now != Does.Goes && (h.Act == Blade.Act.Cut && far < 14 || h.Bow.Drawn > 30 && far < 26 && Dot(Unit(Her - h.Eyes), h.Sight) > .9f)) { _drawn = true; Tell(w, "blade"); End(w); return; }
        if (!_greeted && far < 11) { _greeted = true; Say(w, "“Sit,” somebody says. “One does not ask at a fire who made it.”", 240); w.Dog.Lies = true; w.Dog.Visit(Ground.On(Seat - Scale(Away, 1.6f) + Scale(Right(Away), .7f)), Her); }
        if (_sat < 0 && Now is not (Does.Hears or Does.Goes)) return; if (_sat > 0 && h.Wants && _sat > 60) { Stand(w); if (Now is Does.Sits or Does.Asks) { Tell(w, "silent"); Say(w, "“You have cold hands. Go home.”", 200); To(Does.Hears); } }
        if (_sat >= 0) { _sat++; h.Feet = h.FeetBefore = Seat; }
        switch (Now)
        {
            case Does.Sits:
                if (_sat == 110) Say(w, w.Fact("fox.first") switch { "ice" => "“Your sleeves are still wet from the lake.”", "drawn" => "“You draw quickly. That is what one hears on the road.”", "asked" or "read" => "“You are somebody who looks at the ground.”", _ => "“You have been on this road before.”" }, 230);
                if (_sat == 400) Say(w, "“It does not get any warmer. It is the wood.”", 220);
                if (_sat == 700) { To(Does.Asks); Say(w, "“You were up there. What was in the den?”", 100000); if (w.Fact("fox.asked") == "") w.Tell("You say what you look at.", 240); w.Facts["fox.asked"] = "1"; } break;
            case Does.Hears: if (_since > (Told == "lie" ? 330 : 520)) To(Does.Goes); break;
            case Does.Goes: End(w); break;
        }
    }
    private void To(Does now) => (Now, _since) = (now, 0);
    /// <summary>Whether these are her words, for the ear.</summary>
    internal bool Says(string text) => _says == text;
    private void Say(ProjectGame w, string text, int ticks) { (_says, _saysAt) = (text, w.Tick); w.Speak(text, ticks); }
    private void Stand(ProjectGame w) { if (_sat < 0) return; _sat = -1; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; }
    private void Reset() { (Now, Told, _since, _sat, _out, _greeted, _drawn) = (Does.Away, "", 0, -1, -1, false, false); }
    private void Tell(ProjectGame w, string what) { Told = what; if (what == "unseen") w.Facts["fox.day"] = ""; else w.Facts["fox.told"] = what; }

    private void Come(ProjectGame w)
    {
        Reset(); To(Does.Sits); _ahead = Away * -1; var h = w.Hunter;
        // Whoever goes round the fire finds how somebody came to it: from the road, on four feet.
        var her = Her; var way = Unit(Scale(Away, -.62f) + Right(Away)); var side = Right(way); for (float d = 24; d > .5f; d -= FoxMotion.Stride) { Vector3 P(float q) => her + Scale(way, q) + Scale(side, .10f * MathF.Sin(q * .23f) * q); Snowed.Of(w).Paw(w, P(d), Unit(P(d - .3f) - P(d)), .088f, .70f); }
    }
    private void Answer(ProjectGame w, string what)
    {
        Tell(w, what); w.Hush(); To(Does.Hears); Say(w, what switch
        {
            "truth" => "“Silk,” says the face across the fire, and for a while nothing else. “Then somebody sewed for her.”",
            "bowls" => "“Eight,” says the voice slowly. “And nobody had set out a ninth, a small one?”",
            "unseen" => "“Then look,” says the voice. “I can wait. I have practice.”",
            _ => "“Bones,” says the face across the fire. “Small ones?”"
        }, 300);
    }
    private void End(ProjectGame w)
    {
        Stand(w); To(Does.Gone); _out = 0; w.Hush(); w.Cue("lamp-out", Fire, .7f); w.Cue("cloth", Her, .4f); if (w.Dog.Lies) { w.Dog.Lies = false; w.Dog.Leave(); }
        _slips.Start(Her, Away + Scale(Right(Away), .25f)); 
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Now is Does.Away or Does.Gone or Does.Goes) yield break;
        if (n._sat < 0) { if (n.Now == Does.Sits) yield return new("coldfire.sit", Seat + new Vector3(0, .2f, 0), "Sit down at the fire", g => Of(g).Sit(g)) { Reach = 2.6f }; yield break; }
        if (n.Now != Does.Asks) yield break; var her = Her;
        var hers = Unit(Flat(Seat - her)); Handle At(string id, Vector3 at, string text) => new("coldfire." + id, at, text, g => Of(g).Answer(g, id)) { Reach = 4.5f };
        // To the face one says what one knows. To the hands what is true and not enough. To the fire one says what is easy.
        yield return w.Fact("fox.sling") != "" ? At("truth", her + new Vector3(0, .86f, 0), "“A sling of silk. For something small.”") : At("unseen", her + new Vector3(0, .86f, 0), "“I did not look closely.”");
        yield return At("bowls", her + new Vector3(0, .22f, 0) + Scale(hers, .2f), "“Eight bowls.”"); yield return At("lie", Ground.On(Fire), "“Only bones.”");
    }
    private void Sit(ProjectGame w)
    {
        _sat = 0; var h = w.Hunter; h.Seated = true; h.Low = .96f; h.Feet = h.FeetBefore = Seat; h.Yaw = h.YawBefore = Math.Atan2(-Away.X, -Away.Z); h.Pitch = h.PitchBefore = -.12; w.Cue("cloth", h.Feet, .5f);
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>Four branches, laid crosswise by somebody who has seen it done. Nothing on them is black.</summary>
    private static readonly House Wood = new("cold-fire", (m, _, _) =>
    {
        for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5 + .3f * Maker.Dice(i, 731), l = .40f + .16f * Maker.Dice(i, 732), up = .30f + .06f * Maker.Dice(i, 733); var out_ = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); m.Log(Looks.Cedar, out_ * l + new Vector3(0, .015f, 0), out_ * -.07f + new Vector3(0, up, 0), .030f + .010f * Maker.Dice(i, 734), .020f, new(.02f * Maker.Dice(i, 735), .01f, 0), new Vector3(.75f, .66f, .56f), .06f, 14); }
        for (int i = 0; i < 7; i++) { float a = i * 2.4f, l = .20f + .28f * Maker.Dice(i, 736); var from = new Vector3(MathF.Cos(a) * l, .012f, MathF.Sin(a) * l); m.Stalk(Looks.Cedar, from, from + new Vector3(MathF.Cos(a + 1.9f), .10f, MathF.Sin(a + 1.9f)) * .22f, .008f, new Vector3(.6f, .5f, .4f), new(0, .01f, 0)); }
    }, 1f) { Casts = 0b0011, Plain = 14 };
    private static ParticleEmitter? _flames;

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (n.Now == Does.Gone) n._slips.Draw(canvas, .95f); var fire = Ground.On(Fire); if (n.Now == Does.Away && w.Fact("fox.told") == "" || !canvas.Sees(fire, 3, 120)) return;
        Wood.Draw(canvas, Matrix4x4.CreateTranslation(fire)); if (n.Now == Does.Away) return;
        float burns = n.Now == Does.Gone ? MathF.Max(0, 1 - (n._out + canvas.Blend) / 16) : 1, t = canvas.Time;
        if (burns > 0)
        {
            var flames = _flames ??= new(EffectLibrary.Flames(.25f), 23, fire + new Vector3(0, .07f, 0), 0); flames.Advance(t); if (burns == 1) flames.Draw(canvas.Scene);
            canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .42f, 0), new Vector3(1, .56f, .25f) * .42f * burns * (1 + .07f * MathF.Sin(t * 9.1f) + .05f * MathF.Sin(t * 23)), 14, true) with { Scatter = .10f, Falloff = 1.2f }); canvas.Scene.LocalLights = [.. canvas.Lights];
        }
        if (n.Now is Does.Gone) return; var her = Her; bool looks = n._greeted;
        Folk.People.Draw(canvas, new(Face(w), her, Unit(Flat(Seat - her)), looks ? canvas.Eye : fire + new Vector3(0, .3f, 0), true, w.VoiceTicks > 0 && w.Voice == n._says ? Sounds.Voices.Worn(w, n._says) : null, (w.Tick - n._saysAt) / 60f, Still: n.Now == Does.Hears ? .8f : 0));
        Slips.Breath(canvas, her, Unit(Flat(Seat - her)), .34f, .22f);
    }
}

/// <summary>Somebody who comes to that fire: "truth" has looked into the sling, "unseen" has not, "bowls" and "lie" say so, "silent" gets up, "blade" draws.</summary>
internal sealed class ColdfireGuide(string how)
{
    public static Vector3 Start => Vixen.On(-14);
    public static double Yaw { get { var d = Flat(Vixen.On(4) - Start); return Math.Atan2(-d.X, -d.Z); } }
    public static void Facts(ProjectGame w, string how) { (w.Facts["fox"], w.Facts["fox.first"], w.Facts["fox.day"], w.Facts["hunt.ape"]) = ("met", how == "blade" ? "drawn" : "ice", "1", how is "bowls" or "silent" ? "settled" : "killed"); if (how is "truth" or "lie") w.Facts["fox.sling"] = "1"; }
    private bool _held;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var n = Coldfire.Of(w); bool sits = h.Seated; var to = sits ? Coldfire.Her : Coldfire.Seat; double y = 0, pitch = -.12; PlayerButtons press = 0; float far = Far(h.Feet, Coldfire.Seat);
        if (n.Now is Coldfire.Does.Gone) return default; if (!sits) { y = far > 1.3f ? .7 : 0; pitch = far < 3 ? -.75 : -.08; if (n.Told != "") y = 0; }
        if (n.Now == Coldfire.Does.Asks) { pitch = how switch { "bowls" => -.29, "lie" => -.62, _ => -.04 }; if (how == "silent") y = -1; }
        if (how == "blade" && far < 9 && w.Tick % 40 < 6) press = PlayerButtons.Fire; if (w.Tick % 45 == 0 && w.Offer?.Id is { } id && (id == "coldfire.sit" || id == "coldfire." + how)) press = PlayerButtons.Interact;
        double turn = Math.IEEERemainder(Math.Atan2(-(to.X - h.Feet.X), -(to.Z - h.Feet.Z)) - h.Yaw, Math.Tau); var given = new PlayerCommand(MoveY: y, LookX: -Math.Clamp(turn * .1, -.08, .08), LookY: Math.Clamp((pitch - h.Pitch) * .1, -.08, .08), Held: press, Pressed: _held ? 0 : press); _held = press != 0; return given;
    }
}
