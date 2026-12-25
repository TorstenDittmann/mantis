using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Three walls of snow and not enough time. Blocks are cut from a bank beside each wall, carried in both arms and set on it. The men build where the player builds, one block for each of his. When a gust comes,
/// every course that is not finished falls, and so do walls that are too low for it. How high the walls are when the storm is there decides the night.
/// </summary>
internal sealed class Works
{
    public const int Blocks = 3; public const string Text = "Build walls before the storm is here: the dogs, the tents, the planes";
    private sealed class Site(WallPlan plan, Vector3 quarry) { public WallPlan Plan { get; } = plan; public Vector3 Quarry { get; } = quarry; public int Laid; }
    private static readonly Sort Load = Sort.Block with { Half = new(.30f, .17f, .20f), Breaks = true };
    private static readonly (int At, int Needs)[] Gusts = [(34, 1), (70, 2), (108, 3), (145, 3)];
    private readonly World _world; private readonly CampGround _camp; private readonly Site[] _sites; private readonly Being[] _men; private readonly Air _calm; private int _tick, _gust, _site, _help, _loose = -1, _change, _due, _stare, _cut, _from; private bool _had, _loosed;

    public bool Carries => _world.Hero.Carries is { } load && load.Id.StartsWith("snow-", StringComparison.Ordinal);
    /// <summary>Seconds until the storm is here.</summary>
    public float Left => 150 - _tick / 60f;

    public Works(World world)
    {
        (_world, _camp, _calm) = (world, CampGround.Of(world), world.Coming); _men = [.. new[] { "moulton", "carroll", "atwood" }.Select(world.Find<Person>).Where(m => m != null)!];
        _sites = [.. WallPlan.All.Select(w => new Site(w, WallPlan.Quarry(w.Name)))];
        foreach (var site in _sites)
        {
            string name = site.Plan.Name;
            world.Level.Add(new Handle($"cut-{name}", _camp.Bank(name).Next, "Cut a block of snow", w => { Lift(name); Next(); }) { Hold = .8f, Again = true, Reach = 2.6f, Grip = "saw", When = w => w.Hero.Carries == null });
            // It lies where the player looks along the wall, see Point.
            world.Level.Add(new Handle($"set-{name}", world.Level.On(site.Plan.Middle.X, site.Plan.Middle.Z), "Set the block", w => { var at = w.Level.Handle($"set-{name}")!.At; Drop(); _due++; Lay(site, "hero", at); Next(); }) { Hold = .35f, Again = true, Reach = 2.6f, Grip = "take", When = _ => Carries && _camp.Courses(name) < WallPlan.Most });
        }
        Point(); Go(0, _sites[0].Plan.Path[7]); Next();
    }

    private void Lift(string name)
    {
        _from = Array.FindIndex(_sites, s => s.Plan.Name == name); var bank = _camp.Bank(name); var from = bank.Next; _camp.Cut(name); if (_world.Level.Handle($"cut-{name}") is { } next) next.At = bank.Next; _world.Say("saw", from, Vector3.UnitY, 1, "hero", "snow");
        var toys = _world.Level.Toys; var block = toys.Put($"snow-{++_cut}", Load, from); block.Shows = _camp.Carried; toys.Take(_world, block);
    }
    private void Drop() { if (Carries) { _world.Level.Toys.Lose(_world.Hero.Carries!); _world.Hero.Carries = null; } }

    private void Lay(Site site, string by, Vector3 at)
    {
        string name = site.Plan.Name; int high = _camp.Courses(name); if (high >= WallPlan.Most) return; _camp.Lay(name, at, _world.Tick); if (by == "hero") { Go(Array.IndexOf(_sites, site), at); _help = 150; } _world.Say("block", _world.Level.On(site.Plan.Middle.X, site.Plan.Middle.Z), Vector3.UnitY, by == "hero" ? 1 : .5f, by, "snow");
        if (++site.Laid < Blocks) return; site.Laid = 0; _camp.Build(name, high + 1); _world.Say("course", site.Plan.Middle, Vector3.UnitY, 1, by, "snow");
    }
    /// <summary>The men go where the player works, one to each side of his place.</summary>
    private void Go(int site, Vector3 place)
    {
        _site = site; var plan = _sites[site].Plan; float middle = plan.Along(place); for (int i = 0; i < _men.Length; i++) { var spot = plan.At(middle + (i % 2 == 0 ? -1 : 1) * (2.3f + i / 2 * 2)); var way = _sites[site].Quarry - spot; way.Y = 0; var at = spot + Scale(way, 1 / MathF.Max(1, Length(way))); _men[i].Go(2.6f, _world.Level.On(at.X, at.Z)).Act("lift"); }
    }
    // Nobody stands between the player and the place that he looks at.
    private void Aside()
    {
        if (!Carries || _tick % 15 != 0) return; var site = _sites.MinBy(s => Flat(s.Plan.At(s.Plan.Along(_world.Hero.Feet)) - _world.Hero.Feet))!; var place = _world.Level.Handle($"set-{site.Plan.Name}")!.At; if (Flat(place - _world.Hero.Feet) < 7 && _men.Any(m => Flat(m.Feet - place) < 1.9f)) Go(Array.IndexOf(_sites, site), place);
    }
    // The next block goes to the place on the wall that lies before the player.
    private void Point()
    {
        var hero = _world.Hero; var ahead = hero.Forward with { Y = 0 }; var before = hero.Feet + Scale(ahead, 1.4f / MathF.Max(.2f, Length(ahead)));
        foreach (var site in _sites) if (_world.Level.Handle($"set-{site.Plan.Name}") is { } set) { var at = site.Plan.At(site.Plan.Along(before)); set.At = _world.Level.On(at.X, at.Z) + new Vector3(0, .5f + WallPlan.Course * _camp.Courses(site.Plan.Name), 0); }
    }

    /// <summary>One tick. Returns true when the storm is here.</summary>
    public bool Tick()
    {
        Row(); Point(); Aside(); if (Carries != _had) { _had = Carries; Next(); }
        _tick++; if (_help > 0 && --_help == 0) { if (_men.Length > 0 && Flat(_men[0].Feet - _sites[_site].Quarry) < 14) { var help = _sites[_site]; _camp.Cut(help.Plan.Name); if (_world.Level.Handle($"cut-{help.Plan.Name}") is { } next) next.At = _camp.Bank(help.Plan.Name).Next; Lay(help, "moulton", _men[0].Feet); } }
        if (_gust < Gusts.Length)
        {
            var (at, needs) = Gusts[_gust]; int to = at * 60 - _tick; if (to == 60 * 7) { _world.Say("gust", _world.Hero.Eye, new(0, 0, 1), .5f + .15f * _gust); _world.Blow(_calm with { Wind = new(20 + 3 * _gust, 12), Gusts = 1, Drift = 1, Snow = .35f + .15f * _gust, Cloud = .95f, Dark = .24f + .08f * _gust }, 6); }
            if (to == 0)
            {
                foreach (var site in _sites)
                {
                    int high = _camp.Courses(site.Plan.Name); if (high < needs && high > 0 || site.Laid > 0) _world.Say("collapse", _world.Level.On(site.Plan.Middle.X, site.Plan.Middle.Z), new(0, 0, 1), site.Laid > 0 && high >= needs ? .5f : 1, site.Plan.Name, "snow");
                    site.Laid = 0; _camp.Blown(site.Plan.Name); if (high < needs && high > 0) { _camp.Build(site.Plan.Name, high - 1); }
                }
                _gust++; _world.Blow(_calm with { Wind = new(16 + 2 * _gust, 9), Gusts = .8f, Drift = .8f, Snow = .2f + .12f * _gust, Cloud = .9f, Dark = .12f + .07f * _gust }, 9); if (_gust == 2) Loosen(); if (_gust == 1) _world.Speak(Lines04.Looking); Next();
            }
        }
        if (_loose > 0 && --_loose == 0) { _world.Know("night.uncovered"); _world.Say("flap", Cloth, default, 1, "tarpaulin", "cloth"); _world.Level.Handles.RemoveAll(h => h.Id == "tarpaulin"); Next(); }
        return _tick > 150 * 60;
    }

    // Eight stand behind the tent. For each block that the player has set the row is a little different, but only ever while nobody looks. Nobody says so.
    // Which one, how far it turns, how far it walks toward the tents. The last one is not there any more.
    private static readonly (int Who, float Turn, float Nearer)[] Changes = [(2, .9f, 0), (5, .5f, 1.3f), (6, -.8f, 0), (3, .3f, 1.6f), (0, 1.1f, 0), (7, -.6f, 2.2f), (5, .4f, 1.1f), (4, 0, 0)];
    /// <summary>How often the player has looked at the row after it changed.</summary>
    public int Counted { get; private set; }
    private void Row()
    {
        var hero = _world.Hero; var row = _world.Level.On(Plan.Specimen(2).X, Plan.Specimen(5).Z) + new Vector3(0, 1, 0); var way = row - hero.Eye; float far = Length(way), seen = Dot(way, hero.Forward) / MathF.Max(.1f, far);
        if (seen > .9f && far < 26) { if (_stare++ == 25 && _change > Counted) Counted++; return; }
        _stare = 0; if (seen > .45f && far < 60 || _change >= Changes.Length) return; bool last = _change == Changes.Length - 1; if (!(last ? Left < 22 : _due > _change)) return;
        var (who, turn, nearer) = Changes[_change++]; if (_world.Find<OldOne>($"old-{who}") is not { } old) return;
        if (last) { _world.Beings.Remove(old); _world.Know("night.seven"); if (Counted < 3) _world.Say("howl", _world.Level.On(Plan.Corral.X, Plan.Corral.Z), default, 1, "juno"); return; }
        var to = Plan.Lab - old.Feet; to.Y = 0; var at = old.Feet + Scale(to, nearer / MathF.Max(1, Length(to))); old.Put(_world.Level.On(at.X, at.Z), (float)old.Turned + turn);
    }

    private Vector3 Cloth { get { var a = Plan.Specimen(1); return _world.Level.On(a.X + 1.1f, a.Z + 1.8f) + new Vector3(0, .9f, 0); } }
    // The wind lifts the tarpaulin from the eight. What lay with folded arms does not lie like that now.
    private void Loosen()
    {
        if (_loosed) return; _loosed = true; _loose = 60 * 28; _world.Say("flap", Cloth, default, 1, "tarpaulin", "cloth"); if (_world.Find<OldOne>("old-1") is { } old) old.Act("listen");
        _world.Level.Add(new Handle("tarpaulin", Cloth, "Weigh the tarpaulin down", w => { _loose = -1; w.Know("night.covered"); w.Say("cloth", Cloth, default, 1, "hero", "cloth"); Next(); }) { Hold = 2, Reach = 3, Grip = "pull", When = w => w.Hero.Carries == null });
    }

    // For the one who plays by itself: to the wall that the next gust would throw down first.
    private void Next()
    {
        if (_loose > 0 && !Carries) { _world.Aim(Text, handle: "tarpaulin"); return; } var hero = _world.Hero.Feet; var site = _sites.OrderBy(s => (_camp.Courses(s.Plan.Name) >= 3 ? 90 + _camp.Courses(s.Plan.Name) * 40 : 0) + (s.Laid > 0 ? -45 : 0) + Flat(s.Quarry - hero)).First(); if (Carries && _camp.Courses(_sites[_from].Plan.Name) < WallPlan.Most) site = _sites[_from];
        if (!Carries) _world.Aim(Text, handle: $"cut-{site.Plan.Name}"); else _world.Aim(Text, handle: $"set-{site.Plan.Name}");
    }
    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);

    /// <summary>Remember how high they stand.</summary>
    public void End() { Drop(); if (Counted >= 3 && _change == Changes.Length) _world.Know("night.counted"); foreach (var site in _sites) { _world.Know($"walls.{site.Plan.Name}.{_camp.Courses(site.Plan.Name)}"); } _world.Level.Handles.RemoveAll(h => h.Id.StartsWith("cut-") || h.Id.StartsWith("set-") || h.Id == "tarpaulin"); foreach (var man in _men) man.Act(null); }
}
