using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Hooks { Rests, Thrusts, Pulls }

/// <summary>
/// The boat hook. It lies across the beams of the boat, and it stays there: whoever climbs out has laid it down. It reaches further than anything else you have, it thrusts and it pulls,
/// and it does not cut or guard. It takes both hands, so the lantern hangs at the bow meanwhile, where it lights the water ahead and nothing beside you.
/// </summary>
internal sealed class Hook(ProjectGame game)
{
    /// <summary>Ticks to take it up or lay it down, of a thrust and of a pull, and when each of them arrives.</summary>
    public const int Takes = 28, Thrust = 34, Pull = 54, Meets = 13, Catches = 15, Home = 42;
    /// <summary>Metres from the right hand to the point, and from there back to the end.</summary>
    public const float Fore = 2.05f, Aft = .58f;
    public bool Out { get; private set; } public int Change { get; private set; }
    public Hooks Does { get; private set; } public int Ticks { get; private set; }
    /// <summary>What it has caught, for as long as the arms pull at it.</summary>
    public string Has { get; private set; } = ""; private Action<ProjectGame>? _then;
    /// <summary>How far away the iron goes in this stroke. For something near the hands slide forward along the pole.</summary>
    public float To { get; private set; } = Most; private const float Most = 2.54f, Least = 1.0f;

    public void Reset() { (Out, Change, Does, Ticks, Has, _then) = (false, 0, Hooks.Rests, 0, "", null); }
    public void Take() { if (!Out && Change == 0) { Change = 1; game.Cue("wood", game.Hunter.Eyes, .5f); } }
    /// <summary>Lay it down, and do something else as soon as the hands are free.</summary>
    public void Lay(Action<ProjectGame>? then = null) { if (!Out && Change == 0) { then?.Invoke(game); return; } _then = then; if (Change == 0) { Change = 1; (Does, Ticks, Has) = (Hooks.Rests, 0, ""); } }
    /// <summary>For the studio: it does the same thing over and over.</summary>
    internal void Shown(string what) { if (!Out) { Take(); return; } var h = game.Hunter; var boat = Skiff.Of(game); var up = Knocks.Of(game).Up(Catches + 1).Select(boat.To).OrderBy(p => Far(p, h.Feet)).FirstOrDefault(); if (Knocks.Of(game).Now == Knocks.Part.Pours && up == default) return;
        if (up != default && Does == Hooks.Rests) { var d = up - h.Eyes; h.Yaw = Math.Atan2(-d.X, -d.Z); h.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)); }
        if (Change == 0 && Does == Hooks.Rests && what != "hook") { (Does, Ticks, Has) = (what == "thrust" ? Hooks.Thrusts : Hooks.Pulls, 0, ""); To = Reaches(what != "thrust"); }
    }
    private float Reaches(bool pulls) { var h = game.Hunter; return Math.Clamp(Knocks.Of(game).Aimed(Skiff.Of(game), h.Eyes, h.Sight, pulls ? Catches : Meets) ?? Most, Least, Most); }
    private void Gone() { var then = _then; Reset(); if (Knocks.Of(game).Fight == null) game.Hunter.Lamp.Unhook(); if (Skiff.Of(game).Aboard) then?.Invoke(game); }

    /// <summary>Takes from the buttons what belongs to the hook, and gives back the rest.</summary>
    public PlayerCommand Tick(PlayerCommand input)
    {
        if (!Out && Change == 0) return input; var h = game.Hunter; var boat = Skiff.Of(game);
        if (!boat.Aboard || h.Act is Act.Down or Act.Held or Act.Thrown) { _then = null; Gone(); return input; }
        // While somebody waits for an answer the pole only rests in the hands.
        if (game.Choosing && Change == 0) { (Does, Ticks, Has) = (Hooks.Rests, 0, ""); return input; }
        if (Out && Change == 0 && (input.Pressed & Bow.Key) != 0) Lay(); bool fire = (input.Pressed & Fire) != 0, aim = (input.Pressed & Aim) != 0;
        const PlayerButtons mine = Fire | Aim | Bow.Key | HandLamp.Key | Sprint; input = input with { Held = input.Held & ~mine, Pressed = input.Pressed & ~mine };
        if (Change > 0)
        {
            if (++Change == Takes / 2) { Out = !Out; bool own = Knocks.Of(game).Fight != null; if (Out) { if (!own) h.Lamp.Hang(boat.To(Skiff.Stem)); } else { game.Cue("wood", boat.To(Skiff.Beam), .6f); var then = _then; if (!own) h.Lamp.Unhook(); _then = null; then?.Invoke(game); } }
            if (Change > Takes) Change = 0; return input;
        }
        if (Knocks.Of(game).Fight == null) h.Lamp.Carry(boat.To(Skiff.Stem)); game.Once("[fire] Thrust   [guard] Reach out and pull", 260);
        if (Does == Hooks.Rests) { if (fire || aim) { (Does, Ticks, Has) = (aim ? Hooks.Pulls : Hooks.Thrusts, 0, ""); To = Reaches(aim); game.Cue("cloth", h.Eyes, .5f); } return input; }
        Ticks++; var (from, tip) = Pole(Ticks);
        if (Does == Hooks.Thrusts)
        {
            if (Ticks == 8) game.Cue("whoosh", tip, .5f); if (Ticks == Meets) Meet(from, tip, false); if (Ticks >= Thrust) (Does, Ticks) = (Hooks.Rests, 0);
        }
        else
        {
            if (Ticks == Catches) Meet(from, tip, true);
            if (Has != "" && Ticks is > Catches and <= Home) boat.Hauled(Has, h.Eyes, MathF.Sin(MathF.PI * (Ticks - Catches) / (Home - Catches)));
            if (Ticks == Home && Has == "ladle") { game.Cue("wood", boat.To(new(0, .3f, boat.Where.Z + .4f)), .8f); Has = ""; }
            if (Ticks >= Pull) (Does, Ticks, Has) = (Hooks.Rests, 0, "");
        }
        return input;
    }

    private void Meet(Vector3 from, Vector3 tip, bool pulls)
    {
        var boat = Skiff.Of(game); foreach (var foe in game.Foes)
        {
            if (!foe.Here) continue; for (int i = 0; i < foe.Body.Length; i++) { var b = foe.Body[i]; var (s, _, far) = Closest(from, tip, b.A, b.B); if (far > b.Radius + .03f) continue; game.Shot(foe, i, pulls ? 4 : 8, Mix(from, tip, s)); return; }
        }
        Has = boat.Hooked(from, tip, pulls); if (Has != "") { game.Cue("wood", tip, 1); game.Hunter.Shake = MathF.Max(game.Hunter.Shake, .25f); return; }
        if (tip.Y < Isle.Sea && boat.Inside(tip) == null) game.Cue("splash", tip, .4f);
    }

    /// <summary>Where the pole is in the world: the right hand and the point.</summary>
    public (Vector3 Hand, Vector3 Tip) Pole(float ticks) { var (hand, way, _, fore) = Pose(Does, ticks, Has != "", To); return (game.Hunter.World(hand), game.Hunter.World(hand + way * fore)); }

    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));
    /// <summary>The right hand, which way the pole goes from it, and how far in front of it the left hand is. In the space of the eyes, with Z ahead.</summary>
    public static (Vector3 Hand, Vector3 Way, float Left, float Fore) Pose(Hooks does, float t, bool holds, float to)
    {
        (Vector3 Hand, Vector3 To, float Left) rest = (new(.205f, -.275f, .33f), new(-.40f, .02f, 2.15f), .44f), wind = (new(.27f, -.29f, .10f), new(-.10f, -.02f, 2.10f), .52f), far = (new(.12f, -.25f, Mix(.24f, .50f, (to - Least) / (Most - Least))), new(.01f, -.03f, to), .25f), near = (new(.27f, -.37f, .10f), new(.05f, -.30f, 2.10f), .50f);
        static (Vector3, Vector3, float) Between((Vector3 Hand, Vector3 To, float Left) a, (Vector3 Hand, Vector3 To, float Left) b, float k) => (Mix(a.Hand, b.Hand, k), Mix(a.To, b.To, k), Mix(a.Left, b.Left, k));
        var p = rest; if (does == Hooks.Thrusts) { p = Between(p, wind, Ease(0, 7, t)); p = Between(p, far, Ease(7, 13, t)); p = Between(p, rest, Ease(17, Thrust, t)); }
        // What holds on to it is heavy, so the arms come back later than one wants them to.
        else if (does == Hooks.Pulls) { p = Between(p, far, Ease(0, Catches - 1, t)); p = Between(p, near, holds ? Ease(Catches + 3, Home, t) : Ease(Catches + 2, Catches + 16, t)); p = Between(p, rest, Ease(Home, Pull, t)); }
        float slides = does == Hooks.Rests ? 0 : Ease(2, does == Hooks.Thrusts ? Meets : Catches - 1, t) * (1 - Ease(does == Hooks.Thrusts ? 18 : Home - 6, does == Hooks.Thrusts ? Thrust : Pull, t));
        return (p.Hand, Unit(p.To - p.Hand), p.Left, Mix(Fore, MathF.Min(Fore, Length(far.To - far.Hand)), slides));
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Shaft = new("bamboo", new Wear(.25f, .75f, .02f, .35f) { Uneven = .8f, Tint = new(.60f, .50f, .37f, 1) }), Rust = new("castiron", new Wear(.25f, .75f) { Uneven = .8f, Tint = new(.80f, .74f, .70f, 1) });
    private static readonly Lazy<Mesh[]> Made = new(() =>
    {
        // A pole of bamboo, dark from hands, with an iron that is bound on: a point, and a beak that looks back.
        var m = new Maker(); var path = new Vector3[100]; for (int i = 0; i < 100; i++) { float z = float.Lerp(-Aft, Fore - .20f, i / 99f); path[i] = new(.0035f * MathF.Sin(z * 2.1f), .004f * MathF.Sin(z * 1.3f + 1), z); }
        m.Tube(Shaft, path, t => .0160f - .0022f * t + .0022f * MathF.Exp(-MathF.Pow(((t * 9 + .3f) % 1 - .5f) * 20, 2)), new(1, .95f, .88f), 12, null, 0, true);
        m.Tube(Rust, [new(0, 0, Fore - .30f), new(0, 0, Fore - .17f), new(0, 0, Fore - .10f)], t => .0185f - .006f * t, null, 10, null, 0, true); m.Tube(Rust, [new(0, 0, Fore - .13f), new(0, 0, Fore - .05f), new(0, .001f, Fore)], t => .0095f - .0085f * t, null, 8, null, 0, true);
        m.Tube(Rust, [new(0, -.004f, Fore - .115f), new(0, -.048f, Fore - .070f), new(0, -.094f, Fore - .080f), new(0, -.122f, Fore - .125f), new(0, -.116f, Fore - .185f)], t => .0105f - .0080f * t, null, 8, null, 0, true);
        foreach (float z in (float[])[-.31f, -.52f]) m.Lash(Looks.Rope, new(0, 0, Fore + z), Vector3.UnitZ, .0165f, .0028f, 7, z < -.4f); m.Lash(Looks.Rope, new(0, 0, -Aft + .04f), Vector3.UnitZ, .0165f, .0028f, 4); return m.Done();
    });
    public static void Make() { _ = Made.Value; Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, .0155f); }
    public static IEnumerable<Mesh> Meshes => Made.Value;
    /// <summary>It lies on two beams while nobody has it.</summary>
    internal static void Lies(Canvas canvas, Matrix4x4 boat) { var at = Matrix4x4.CreateRotationY(.035f) * Matrix4x4.CreateTranslation(Skiff.Beam) * boat; foreach (var part in Made.Value) canvas.Scene.Batches.Add(new(part, [new(at, Vector4.One)]) { Id = "hook-lies" }); }

    public void Draw(Canvas canvas, Limbs limbs, Vector3 move, in Matrix4x4 eyes)
    {
        float t = Ticks - 1 + canvas.Blend, low = Change == 0 ? 0 : 1 - Easing.Smooth(MathF.Abs(Change + canvas.Blend - Takes / 2f) / (Takes / 2f)); var (hand, way, left, fore) = Pose(Does, MathF.Max(0, t), Has != "", To); hand += move + new Vector3(.04f, -.50f, -.04f) * low; way = Unit(way + new Vector3(0, -.35f * low, 0));
        if (Has != "" && Ticks is > Catches and < Home) hand += new Vector3(MathF.Sin(canvas.Time * 61), MathF.Sin(canvas.Time * 73), 0) * .0016f;
        static Vector3 Eye(Vector3 v) => new(v.X, v.Y, -v.Z); static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z); var on = Eye(hand); var line = Eye(way); var side = Unit(Vector3.Cross(Vector3.UnitY, -line)); var up = Vector3.Cross(-line, side);
        // The model looks along Z, and the beak hangs down.
        var pole = new Matrix4x4(-side.X, -side.Y, -side.Z, 0, up.X, up.Y, up.Z, 0, line.X, line.Y, line.Z, 0, on.X, on.Y, on.Z, 1); pole = Matrix4x4.CreateTranslation(0, 0, fore - Fore) * pole; foreach (var part in Made.Value) canvas.Scene.Batches.Add(new(part, [new(pole * eyes, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = "hook" });
        // A ladle hangs from the beak by its cup, until it falls between the boards.
        if (Has == "ladle" && Ticks > Catches) { var hang = Matrix4x4.CreateRotationX(-1.05f + .12f * MathF.Sin(canvas.Time * 5)) * Matrix4x4.CreateRotationY(1.0f) * Matrix4x4.CreateTranslation(Eye(hand + way * (fore - .12f)) + new Vector3(0, -.05f, 0)); Pier.Whole.Draw(canvas, hang * eyes, moves: true, copy: 9, light: .42f); }
        // The right hand holds the end from above, the left one carries from below and lets the pole slide.
        var (at, turn, curl) = Limbs.Around(on, line, Unit(up * .75f + new Vector3(.65f, 0, 0)), .0155f); limbs.Right = (at, turn, curl, 1); (at, turn, curl) = Limbs.Around(Flip(on + line * left), Flip(line), Flip(Unit(up * -.55f + new Vector3(-.80f, 0, 0))), .0155f); limbs.Hand = (at, turn, curl, 1);
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = new(0, -.29f, .04f); limbs.Wide = .06f; limbs.Wring = limbs.Off = limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0);
    }
}
