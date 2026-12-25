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
    private const float High = 2.95f;
    /// <summary>He clings to the side of the trunk, so that whoever comes along the way sees his back, his bare foot and half of his face.</summary>
    private static Vector3 Side => Unit(Scale(Out, .42f) + Scale(Right(Out), -.91f));
    private static float Trunk => Cedar.Value.Radius * .82f;
    internal static Vector3 Stands => Cedar.Value.Foot + Scale(Side, Folk.People.Off(Trunk)) + new Vector3(0, High, 0);
    private Vector3 Face => (_down < Lands ? Stands with { Y = Cedar.Value.Foot.Y + Coming(_down).High } : _feet) + new Vector3(0, 1.45f, 0);

    /// <summary>When he comes down: foot by foot at first, and the last two metres all at once. Then he stands there with one sandal, bows, and goes home.</summary>
    internal const int Slips = 200, Lands = Slips + 38, Turns = Lands + 50, Bows = Turns + 45, Leaves_ = Bows + 90;
    private int _down; private Vector3 _feet, _ahead;
    /// <summary>How high his feet are after so many ticks, how far he has let go of the tree, and how far he goes down in his knees.</summary>
    internal static (float High, float Lets, float Knees, float Feels) Coming(int t)
    {
        if (t >= Slips) { float s = MathF.Min(1, (t - Slips) / (float)(Lands - Slips)), low = Math.Clamp(1 - MathF.Abs(t - Lands - 9) / 24f, 0, 1); return (2 * (1 - s * s), Math.Clamp((t - Lands + 6) / 22f, 0, 1), low * low * (3 - 2 * low), 0); }
        // Four times he feels for a hold, lets himself down a little and presses himself to the bark again.
        int step = t / 50; float on = Math.Clamp((t % 50 - 18) / 22f, 0, 1); return (High - (High - 2) * (step + on * on * (3 - 2 * on)) / 4, 0, 0, MathF.Min(1, t % 50 / 16f) * (1 - on));
    }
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
        // He does not come down before he knows that it is far away, and has thought about it.
        if (!_told || Heard < _said + 330) return;
        if (++_down < Lands) { if (_down < Slips && _down % 50 == 30) game.Cue("twig", Stands, .4f); if (_down == Slips) { game.Cue("claws-bark", Stands, .9f); game.Cue("leaves", Stands, .5f); } (_feet, _ahead) = (Ground.On(Stands), Scale(Side, -1)); return; }
        if (_down == Lands) { game.Cue("fall", _feet, .6f); return; }
        if (_down == Turns) _ahead = Unit(Flat(game.Hunter.Feet - _feet));
        if (_down < Leaves_ || _down > Leaves_ + 900) return;
        // Back to the road by which he came, past whoever stands there.
        var way = Unit(Flat(Scale(Flat(_feet), -1))); _feet = Ground.Walk(_feet, Scale(way, .032f), .3f); _ahead = way;
    }
    private bool Away => _down > Leaves_ + 900;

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
        if (_knocks < 2 && !_told) yield return new("bearer.knock", Knocks, "Knock on the tree", _ => { game.Cue("trunk", Knocks, .8f); game.Cue("twig", Stands, .6f); game.Facts.TryAdd("bearer", "knocked"); Says(_knocks++ == 0 ? "“Nobody lives here,” says the tree." : "“Still nobody,” says the tree.", 200); }) { Reach = 1.9f };
    }

    /// <summary>The bearer was in the tree, and dreams of it.</summary>
    public static string? Dreams(ProjectGame w) => w.Fact("bearer") switch { "told" => "“I was a tree,” says one of the bearers in his sleep. “A hunter spoke to me.”", "knocked" => "“Nobody lives here,” says one of the bearers in his sleep.", _ => null };

    // ---------------------------------------------------------------- the picture

    public void Draw(Canvas canvas)
    {
        if (Up && !Away && Vector3.Distance(canvas.Eye, Stands) < 60)
        {
            bool talks = game.VoiceTicks > 0 && game.Voice == _says && _says != ""; float since = talks ? (Heard - _said) / 60f : 0; var (high, lets, knees, feels) = Coming(_down);
            var at = _down < Lands ? Stands with { Y = Cedar.Value.Foot.Y + high } : _feet; float bow = Math.Clamp(1 - MathF.Abs(_down - Bows - 30) / 30f, 0, 1) * .55f;
            // What comes through the crown from the moon, just enough for a face and for blue cloth.
            if (Vector3.Distance(canvas.Eye, at) < 20) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, 1.75f, 0) + Out * 1.3f + Side * .35f, new Vector3(.45f, .60f, .85f) * (_down < Lands ? 1.15f : .45f), 3.6f) with { Scatter = 0 });
            Folk.People.Draw(canvas, _down < Turns ? new("jinbei/tree", at, Scale(Side, -1), canvas.Eye, Says: talks ? _says : null, Since: since, Clings: Trunk, Cheek: 1, Lets: lets, Feels: feels, Bow: knees * .5f, Ragged: true) : new("jinbei/tree", _feet, _ahead, _down < Leaves_ ? canvas.Eye : null, Bow: bow, Ragged: true));
        }
        if (_ape is { } ape && Now is not (Does.Waits or Does.Gone))
        {
            ape.Draw(canvas);
            // The brook throws the moon up at whoever bends over it, and it never holds still.
            if (Vector3.Distance(canvas.Eye, Bank) < 45) canvas.Lights.Add(LocalLight.Point(Bank + new Vector3(-.5f, .25f, 1.9f), new Vector3(.42f, .60f, .86f) * (.85f + .14f * MathF.Sin(canvas.Time * 2.3f) + .09f * MathF.Sin(canvas.Time * 5.1f)), 5.5f) with { Scatter = 0, Specular = .3f, Layers = 2 });
        }
    }
}
