using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// Two who have not reckoned with you between the litter and the false trail. One of the bearers ran the wrong way and sits in a cedar, and says so himself.
/// And at the brook the beast washes the wound that you gave it. By lantern it sees you from afar and goes. Whoever puts the light away and creeps sees what it does
/// when it thinks that nobody is there, or cuts it a second time. Whoever only watches lets it wash itself clean, and it is stronger for it.
/// </summary>
internal sealed class Asides(ProjectGame game)
{
    // ---------------------------------------------------------------- the bearer

    /// <summary>His cedar stands beside the first bend of the way.</summary>
    private static readonly Lazy<Pillar> Cedar = new(() => Ground.In(-1, -2).Pillars.Concat(Ground.In(0, -2).Pillars).Where(p => p.Kind == Pillar.Trunk && p.Height > 9).MinBy(p => Far(p.Foot, new(-1, 0, -22))));
    private static Vector3 Out => Unit(new(1, 0, .55f));
    private const float High = 3.35f;
    /// <summary>He stands on the stump of a branch, with his back at the bark.</summary>
    internal static Vector3 Stands => Cedar.Value.Foot + Scale(Out, Cedar.Value.Radius * .82f + .16f) + new Vector3(0, High, 0);
    private static Vector3 Face => Stands + new Vector3(0, 1.45f, 0);
    private static Vector3 Knocks => Cedar.Value.Foot + Scale(Out, Cedar.Value.Radius) + new Vector3(0, 1.35f, 0);
    /// <summary>How long he has known that somebody is below, or -1. When he said the last thing, and how often one has knocked.</summary>
    public int Heard { get; private set; } = -1;
    private int _said, _knocks; private bool _told; private string _says = "";
    public bool Up => game.Chapter is Chapter.Trail or Chapter.Ambush or Chapter.Clearing;

    private void Says(string text, int ticks) { (_said, _says) = (Heard, text); game.Speak(text, ticks); }
    /// <summary>Where a voice comes from that belongs to him.</summary>
    public Vector3? Voice(string text) => Up && text == _says && text != "" ? Face : null;

    private void Bearer()
    {
        if (Heard < 0)
        {
            if (Far(game.Hunter.Feet, Cedar.Value.Foot) > 9.5f || game.Since < 110 || game.Trail.Reached > 60) return;
            // First something falls that he stood on.
            Heard = 0; game.Cue("twig", Stands, .9f); game.Cue("acorn", Ground.On(Stands), 1); Look(Stands, 130); return;
        }
        if (++Heard == 46) Says("“I ran the wrong way,” says the tree.", 230);
    }

    // ---------------------------------------------------------------- the beast at the brook

    public enum Does { Waits, Washes, Sees, Sees2, Goes, Gone }
    public Does Now { get; private set; }
    private Ape? _ape; private int _ticks, _seen, _near; private bool _cut;
    private const float East = 16;
    internal static Vector3 Bank => Ground.On(new(East, 0, Valley.Stream(East) - 1.7f - Valley.Wide(East) - .55f));
    /// <summary>How often it lifts water to its wound before that is clean.</summary>
    private const int Scoop = 170, Clean = 9;

    private void Brook()
    {
        var h = game.Hunter; if (Now == Does.Gone) return;
        if (Now == Does.Waits)
        {
            // Who has gone past the brook some other way has missed it.
            if (game.Trail.Reached > 84) { Now = Does.Gone; return; }
            if (Far(h.Feet, Bank) > 52 || h.Feet.Z > -44 && !game.Trail.Signs.Any(x => x is { Telling: true, Read: true })) return;
            _ape = new(game, game.Nature, 9); for (int i = 0; i < _ape.Hurt.Length; i++) _ape.Hurt[i] = game.Ape.Hurt[i];
            _ape.Place(Bank, new(-.35f, 0, 1), Mood.Washes); (Now, _ticks) = (Does.Washes, 0); return;
        }
        var ape = _ape!; ape.Tick(); float far = Far(h.Feet, ape.Feet); if (Now != Does.Washes || far < 34) _ticks++;
        switch (Now)
        {
            case Does.Washes:
                int beat = ape.Ticks % Scoop; if (beat == 34) game.Cue("splash", ape.Hand(true), .35f); if (beat is 84 or 100) game.Cue("splash", ape.Hand(true), .16f);
                if (far < 30 && _near++ == 0) Look(ape.Heart, 220);
                bool lit = h.Lamp is { Lit: true, Yours: true }, held = h.Lamp.Where == LampAt.Hand;
                // Cold water hurts, and for as long as it holds its breath it hears less.
                float hears = 5.5f + 13 * h.Noise * (beat is > 40 and < 100 ? .6f : 1), sees = held && lit ? 21 : lit ? 13 : h.Crouched ? 3.6f : 7;
                _seen = far < MathF.Max(hears * (h.Noise > .05f ? 1 : .5f), sees) && !Ground.Hidden(h.Feet, ape.Feet) ? _seen + 1 : Math.Max(0, _seen - 1);
                if (h.Act == Act.Cut && far < 3.2f && Dot(h.Ahead, Unit(Flat(ape.Feet - h.Feet))) > .6f) { Cut(ape); return; }
                if (_seen > 24) { Start(Does.Sees); return; }
                if (_ticks > Scoop * Clean) { game.Ape.Heal(30); Start(Does.Sees2); }
                break;
            // It has you. For a moment neither of you moves.
            case Does.Sees: ape.Ahead = Turn(ape.Ahead, Unit(Flat(h.Feet - ape.Feet)), .07f); if (_ticks == 2) game.Cue("grunt", ape.Head, .8f); if (_ticks > 74) { if (game.Nature.Laughs && !_cut) { ape.Laugh(); (Now, _ticks) = (Does.Sees2, 0); } else Leaves(ape); } break;
            // It has seen a face: yours, or its own in the water.
            case Does.Sees2: if (_ticks == 1 && ape.Mood == Mood.Washes) { if (game.Nature.Laughs) ape.Laugh(); else game.Cue("grunt", ape.Head, .7f); } if (_ticks > 100) Leaves(ape); break;
            case Does.Goes: if (ape.Mood == Mood.Gone || _ticks > 420) { (Now, _ape) = (Does.Gone, null); if (game.Dog.Mood == Dogs.Warn) game.Dog.Go(Dogs.Lead); } break;
        }
        void Start(Does what) { (Now, _ticks) = (what, 0); if (what == Does.Sees) ape.Go(Mood.Prowl); }
    }

    private void Leaves(Ape ape) { ape.Goal = Ground.On(new(38, 0, -84)); ape.Go(Mood.Flee); game.Cue("splash", ape.Feet, .5f); (Now, _ticks) = (Does.Goes, 0); }
    /// <summary>The blade was there before it knew. What it loses here it does not have in its den.</summary>
    private void Cut(Ape ape)
    {
        _cut = true; var at = ape.Heart; ape.Wound(Part.Chest, 26, at, "blade"); game.Ape.Hurt[(int)Part.Chest] += 26; game.Ape.Health = MathF.Max(Ape.Turns + 20, game.Ape.Health - 34);
        game.Cue("flesh", at, 1.2f); game.Cue("scream", ape.Head, 1.1f); game.Quake(at, .7f); game.Stop(9); Leaves(ape);
    }

    // ---------------------------------------------------------------- both

    private int _looks; private Vector3 _eye;
    /// <summary>The dog has noticed it before you.</summary>
    private void Look(Vector3 at, int ticks) { if (game.Dog.Mood is not (Dogs.Lead or Dogs.Heel or Dogs.Lost or Dogs.Point)) return; (_looks, _eye) = (ticks, at); game.Dog.Eye = at; game.Dog.Go(Dogs.Warn); }

    public void Tick()
    {
        if (game.Chapter != Chapter.Trail) { if (game.Chapter > Chapter.Trail) (Now, _ape) = (Does.Gone, null); return; }
        if (_looks > 0 && --_looks == 0 && game.Dog.Mood == Dogs.Warn && game.Dog.Eye == _eye) game.Dog.Go(Dogs.Lead);
        Bearer(); Brook();
    }

    public IEnumerable<Handle> Handles()
    {
        if (game.Chapter != Chapter.Trail || Heard < 60 || Heard < _said + 100) yield break;
        if (!_told) yield return new("bearer.gone", Face, "Tell him that it is gone", _ => { _told = true; game.Facts["bearer"] = "told"; Says("“It is at the brook,” says the tree. “It washes itself. Like somebody.”", 290); }) { Reach = 5.5f };
        if (_knocks < 2) yield return new("bearer.knock", Knocks, "Knock on the tree", _ => { game.Cue("trunk", Knocks, .8f); game.Cue("twig", Stands, .6f); game.Facts.TryAdd("bearer", "knocked"); Says(_knocks++ == 0 ? "“Nobody lives here,” says the tree." : "“Still nobody,” says the tree.", 200); }) { Reach = 1.9f };
    }

    /// <summary>The bearer was in the tree, and dreams of it.</summary>
    public static string? Dreams(ProjectGame w) => w.Fact("bearer") switch { "told" => "“I was a tree,” says one of the bearers in his sleep. “A hunter spoke to me.”", "knocked" => "“Nobody lives here,” says one of the bearers in his sleep.", _ => null };

    // ---------------------------------------------------------------- the picture

    // Two stumps of dead branches, a foot apart and not at one height, and one above, for a hand.
    private static readonly House Stump = new("bearer-branch", (m, _, _) => { foreach (int k in (int[])[-1, 1]) m.Log(Looks.Damp, new(k * .13f, -.12f, -.34f), new(k * .19f, -.045f, .16f + .13f * (k + 1)), .046f, .030f, new(0, .015f, 0), new(.62f), .14f, 14); m.Log(Looks.Damp, new(.02f, -.10f, -.30f), new(.62f, 1.05f, .10f), .028f, .012f, new(.02f, 0, .03f), new(.62f), .1f, 10); }, 1);

    public void Draw(Canvas canvas)
    {
        if (Up && Vector3.Distance(canvas.Eye, Stands) < 60)
        {
            var at = Stands; float turn = MathF.Atan2(Out.X, Out.Z), shakes = Heard < 0 ? 0 : .006f * MathF.Sin(canvas.Time * 31); Stump.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at));
            // What comes through the crown from the moon, just enough for a face.
            if (Vector3.Distance(canvas.Eye, at) < 20) canvas.Lights.Add(LocalLight.Point(Face + Out * 1.5f + new Vector3(.5f, -.5f, 0), new Vector3(.45f, .60f, .85f) * .42f, 3.4f) with { Scatter = 0 });
            bool talks = game.VoiceTicks > 0 && game.Voice == _says && _says != "";
            Folk.People.Draw(canvas, new("jinbei", at + new Vector3(shakes, 0, 0), Out, canvas.Eye, Says: talks ? _says : null, Since: talks ? (Heard - _said) / 60f : 0, Bow: .16f, Still: .8f, Barefoot: true));
        }
        if (_ape is { } ape && Now is not (Does.Waits or Does.Gone))
        {
            ape.Draw(canvas);
            // The brook throws the moon up at whoever bends over it, and it never holds still.
            if (Vector3.Distance(canvas.Eye, Bank) < 45) canvas.Lights.Add(LocalLight.Point(Bank + new Vector3(-.5f, .25f, 1.9f), new Vector3(.42f, .60f, .86f) * (.85f + .14f * MathF.Sin(canvas.Time * 2.3f) + .09f * MathF.Sin(canvas.Time * 5.1f)), 5.5f) with { Scatter = 0, Specular = .3f, Layers = 2 });
        }
    }
}
