using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Penguins that belong together. They stand close, change places and talk all the time, make way for whoever goes slowly, run from whoever runs, and fall
/// silent at once when something comes that they fear. Whoever stands still among them is hidden. Whoever hurts one has all of them against him.
/// It has no body of its own: bring it into the world and it brings its birds.
/// </summary>
internal sealed class Flock(string id, Vector3 home, int count, bool blind = true) : Being(id, home)
{
    /// <summary>The middle that they stand around. Move it and they waddle after it.</summary>
    public Vector3 Home { get; set; } = home;
    /// <summary>Metres to which they hear what they fear.</summary>
    public float Ears { get; set; } = 34;
    /// <summary>What else frightens them, for chapters: a place, or null.</summary>
    public Vector3? Dread { get; set; }
    public List<Penguin> Birds { get; } = [];
    /// <summary>How well the player is hidden among them, from 0 to 1. It takes three birds around him, and he must neither run nor shine.</summary>
    public float Cover { get; private set; }
    /// <summary>They have fallen silent, because something is near.</summary>
    public bool Hushed => _hush > 0;
    /// <summary>They are after the player.</summary>
    public bool Angry => _anger > 0;

    private int _hush, _anger, _talk, _turn, _bite; private readonly Dictionary<Penguin, (int Fright, int Next, float Life, int Idle)> _state = [];
    private Vector3 _where; private uint _seed = 2166136261;
    /// <summary>A number from 0 to 1. The same game gives the same numbers.</summary>
    private float Dice() { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; return (_seed >> 8) / 16777216f; }
    private float Room => blind ? .98f : .48f;

    public override float Girth => 0;
    public override bool Fair => false;
    public override bool Meets(Vector3 from, Vector3 way, float far, float wide, out float along, out string part) { along = 0; part = ""; return false; }
    public override float Hurt(World world, in Hit hit) => 0;
    public override void Draw(Scene scene, World world, in Sight sight) { }

    /// <summary>Where one of them belongs: on a spiral, as close as seeds in a flower, that turns slowly because those outside want to come in.</summary>
    private Vector3 Spot(int i) { double angle = i * 2.39996 + _turn * .00022; float out_ = Room * MathF.Sqrt(i + .4f); return Home + Scale(Direction(angle, 0), out_); }

    /// <summary>Bring the birds. Call it once, right after the flock itself was brought.</summary>
    public Flock Gather(World world)
    {
        foreach (char c in Id) _seed = (_seed ^ c) * 16777619; if (_seed == 0) _seed = 1;
        for (int i = 0; i < count; i++) { var bird = (Penguin)world.Bring(new Penguin($"{Id}-{i}", world.Level.Floor(Spot(i) + new Vector3(0, .5f, 0)), Dice() * 6.283f, blind) { Flocks = true }); Birds.Add(bird); _state[bird] = (0, (int)(Dice() * 200), bird.Life, 0); }
        return this;
    }

    public override void Tick(World world)
    {
        Mark(); _turn++; if (_hush > 0) _hush--; if (_anger > 0) _anger--; if (_bite > 0) _bite--; if (_talk > 0) _talk--;
        var hero = world.Hero; bool dread = Fears(world, out var where); if (dread) { _where = where; if (_hush == 0) world.Say("hush", Home, default, 5, null, "birds"); _hush = 240; }
        // A shot or a blast sends them all running, and a torch says nothing to them.
        Vector3? noise = null; foreach (var cue in world.Cues) if (cue.Name is "shot" or "blast" or "impact" && Length(cue.At - Home) < 25) noise = cue.At;
        bool loud = hero.Speed > 2.6f && !hero.Crouched; int around = 0;
        for (int i = 0; i < Birds.Count; i++)
        {
            var bird = Birds[i]; var state = _state[bird]; if (bird.Dead) { if (state.Life > 0) Hit(world, bird); _state[bird] = state with { Life = 0 }; continue; }
            if (bird.Life < state.Life) { Hit(world, bird); state.Life = bird.Life; }
            bird.Highest = Length(bird.Feet - Home) < 6 ? Home.Y + .5f : float.MaxValue; var gap = bird.Feet - hero.Feet; gap.Y = 0; float far = Length(gap); if (far < Room * 1.9f) around++;
            if (noise is { } n) { state.Fright = 150; bird.Hark = n; }
            else if (loud && far < 3.2f && _anger == 0) { if (state.Fright == 0) Cry(world, bird, .8f); state.Fright = 90; }
            if (state.Fright > 0) state.Fright--; if (state.Next > 0) state.Next--;

            if (_anger > 0 && state.Fright == 0) Attack(world, bird, i, far);
            else if (state.Fright > 0) Flee(world, bird, noise ?? hero.Feet, i);
            else if (_hush > 0) { bird.Stop(); bird.Hark = _where; if (Length(_where - bird.Feet) <= 15) bird.Face(null).Act("fear"); else if (bird.Doing != "hark") bird.Face(() => _where).Act("hark"); }
            else Live(world, bird, ref state, i, far);
            _state[bird] = state; Part(world, bird, i, gap, far);
        }
        float cover = around < 3 || hero.Lit || _anger > 0 || hero.Speed > 1.4f ? 0 : MathF.Min(1, (around - 2) / 3f); Cover += Math.Clamp(cover - Cover, -.05f, .012f);
    }

    /// <summary>The thing that they fear, if it is near enough to be heard.</summary>
    private bool Fears(World world, out Vector3 where)
    {
        if (Dread is { } dread && Length(dread - Home) < Ears) { where = dread; return true; }
        foreach (var being in world.Beings) if (being is Shoggoth or Shed && !being.Dead && Length(being.Feet - Home) < Ears) { where = being.Feet; return true; }
        where = default; return false;
    }
    private void Hit(World world, Penguin bird) { Cry(world, bird, 1.4f); if (_anger == 0) world.Say("anger", bird.Head, default, 1, Id, "birds"); _anger = 60 * 9; _hush = 0; _state[bird] = _state[bird] with { Fright = 40 }; }
    private void Cry(World world, Penguin bird, float strength) { if (_talk > 0 && strength < 1) return; _talk = 18; bird.Act(null).Act("call"); world.Say("squawk", bird.Head, default, strength, bird.Id); }

    /// <summary>What they do when nothing happens: stand in their place, talk, sleep, preen, and go to another place now and then.</summary>
    private void Live(World world, Penguin bird, ref (int Fright, int Next, float Life, int Idle) state, int i, float far)
    {
        bird.Hark = null; if (bird.Doing is "hark" or "fear") bird.Face(null).Act(null); var spot = Spot(i); var way = spot - bird.Feet; way.Y = 0; float off = Length(way);
        if (off > Room * .75f && bird.Arrived) { bird.Act(null).Go(.35f + MathF.Min(.75f, off * .2f), world.Level.Floor(spot + new Vector3(0, .5f, 0))); state.Next = 120; }
        if (!bird.Arrived || state.Next > 0) return;
        float dice = Dice(); state.Next = 150 + (int)(Dice() * 420);
        if (dice < .26f) { Cry(world, bird, .5f); state.Next = 110; }
        else if (dice < .46f) bird.Act("preen"); else if (dice < .60f && far > 6) bird.Act("sleep"); else if (dice < .68f) bird.Act("peck");
        else { var look = Birds[(int)(Dice() * Birds.Count) % Birds.Count]; bird.Act(null).Face(() => look.Feet); }
    }

    private void Flee(World world, Penguin bird, Vector3 from, int i)
    {
        var away = bird.Feet - from; away.Y = 0;
        // Out of the way of whoever runs at it, and not along the same way before his feet.
        var ahead = world.Hero.Forward; ahead.Y = 0; if (_anger == 0 && Dot(away, ahead) > 0 && Length(from - world.Hero.Feet) < .1f) { var side = new Vector3(-ahead.Z, 0, ahead.X); float over = Dot(away, side); away = Scale(side, over + (over < 0 ? -.8f : .8f)) + Scale(ahead, .2f); }
        float far = MathF.Max(.1f, Length(away)); var to = bird.Feet + Scale(away, 2.2f / far) + Scale(Direction(i * 2.4, 0), .8f);
        // Never far from where they belong: they have only this place.
        var off = to - Home; off.Y = 0; float edge = Room * MathF.Sqrt(Birds.Count) + 3.5f; to = Home + Shorten(off, edge); bird.Act(null).Face(null).Go(2.3f, world.Level.Floor(to + new Vector3(0, .5f, 0)));
    }

    private void Attack(World world, Penguin bird, int i, float far)
    {
        var hero = world.Hero; bird.Hark = hero.Eye; bird.Face(() => hero.Feet); if (bird.Doing == "bite" && bird.Since < 45) { if (bird.Since == 14 && far < 1.35f) world.Wound(.045f, bird.Head, 1.2f); bird.Stop(); return; }
        // A third of them stand close enough to bite, the others behind them, and they change.
        bool front = (i + _anger / 90) % 3 == 0; var place = hero.Feet + Scale(Direction(i * 2.39996, 0), front ? 1.0f : 2.1f); var gap = place - bird.Feet; gap.Y = 0;
        if (far > 1.2f || !front) { if (Length(gap) > .25f) bird.Act(null).Go(2.5f, world.Level.Floor(place + new Vector3(0, .5f, 0))); else bird.Stop(); return; }
        // One after the other, so that there is always a gap to get out.
        bird.Stop(); if (_bite > 0) { bird.Act(null); return; } _bite = 26; bird.Act(null).Act("bite"); world.Say("snap", bird.Head, hero.Eye - bird.Head, 1, bird.Id);
    }

    /// <summary>No two stand in the same place, and all give way to somebody who comes slowly.</summary>
    private void Part(World world, Penguin bird, int i, Vector3 gap, float far)
    {
        var push = Vector3.Zero; for (int k = 0; k < Birds.Count; k++) if (k != i && !Birds[k].Dead) { var d = bird.Feet - Birds[k].Feet; d.Y = 0; float near = Length(d), room = Room * .74f; if (near < room && near > .001f) push += Scale(d, (room - near) / near * .8f); }
        const float Wide = .74f; float space = _anger > 0 ? .6f : blind ? Wide : .5f; if (far < space && far > .001f) push += Scale(gap, (space - far) / far);
        float step = Length(push); if (step < .002f) return; push = Shorten(push, _anger > 0 || _state[bird].Fright > 0 ? .045f : .02f); bird.Step(bird.Tread(world, bird.Feet + push), bird.Speed);
    }
}
