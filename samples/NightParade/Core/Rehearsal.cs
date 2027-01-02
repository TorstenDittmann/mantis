using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Behind the loading bar somebody else runs ahead over the island. First every shape is made that the first hour shows, and then the graphics card gets its programs,
/// meshes and images. Without it every new place, person, beast and effect stops the picture. Art/hitches.cs names what is still made too late, and Art/looks.cs the programs.
/// Whoever adds a contract or a beast adds a stage here.
/// </summary>
public sealed partial class ProjectGame
{
    /// <summary>A stage as in <see cref="Show.Stage"/>, whether the hands of the recorded player move in it, and at which of its ticks a picture is taken.</summary>
    private static readonly (string Stage, bool Plays, int[] Ticks)[] Firsts =
    [
        ("at:-80,-295,-100@5.9", false, [20]),
        ("at:-101,-70,-45@7.5", false, [20]),
        ("at:-498,-362,180@9", false, [20]),
        ("at:-433,8,-145@6.2", false, [20]),
        ("at:-90,262,180@10", false, [20]),
        ("at:-84,344,180@10@hermit.sign=1", false, [20]),
        ("at:-262,593,-62@21@hermit.sign=1", false, [20]),
        ("at:-85,-376,0@9", false, [20]),
        ("at:2,-284,90@9", false, [20]),
        ("at:90,-290,90@9", false, [20]),
        ("at:-747,-303,250@9", false, [20]),
        ("at:-243,-549,30@18.9", false, [20]),
        ("mikoshi:up@6.6", true, [520, 690]),
        ("beans:still@10", true, [1000]),
        ("place:momiji@9", false, [20]),
        ("place:northshore@9", false, [20]),
        ("hunt:mill:evening@16.9", true, [40, 1500]),
        ("hunt:mill:dusk@20.1", true, [40, 700]),
        ("hunt:mill:fight@20.6", true, [60, 400]),
        ("hunt:tengu:fight@21", true, [60]),
        ("back@20.9", true, [120]),
        ("hunt:wake@7", true, [60, 300, 460, 600]),
        ("hunt:roads@6.4", true, [30, 300]),
    ];

    /// <summary>Places after the first hour that need a program of their own. Only the graphics card sees them ahead: their shapes would make the loading longer for something that is hours away.</summary>
    private static readonly (string Stage, bool Plays, int[] Ticks)[] Afterwards = [
        // One line for each, so that two who add one do not meet. Only what Art/looks.cs shows to bring a program: each stage costs everybody a quarter of a second at the first start.
        ("argued@10", false, [20]),
        ("argued:settled@10", false, [20]),
        ("morning:helm:mat@21.5", false, [20]),
        ("morning:pail:both@8", false, [20]),
        ("millhouse:bound@18.2", false, [30]),
        ("prints:rain@15", false, [30]),
        ("wetwoman:offers@20", false, [90]),
        ("nozuchi:near@11", false, [20]),
        ("underdam:goes:given@20.5", true, [90, 230, 1460, 2700]),
        ("cave:hall@9", false, [20]),
        ("cave:twin@21", false, [36, 60, 250]),
        ("marsh:fight@12", true, [60]),
        ("hunt:bath:pool@17.6", true, [120, 200]),
        ("roots:half:hall@12", false, [20]),
        ("roads:wind@10", false, [20]),
        ("guidepost:board@9", false, [20]),
        ("hunt:parade:row:wet@23.4", true, [200]),
        ("hunt:parade:place@23.4", true, [200, 700]),
        ("tower:head@20", false, [30]),
        ("hunt:parade:dark:large@4.1", true, [328]),
        ("left:shed@15", false, [20]),
        ("hunt:bath:knock@21.8", true, [60, 330]),
        ("at:-275,560,149@20.5", false, [20, 300]),
        ("skiff:wet@15", false, [20]),
        ("wary:owl:1@21", false, [20]),
        ("homing:hut@19", false, [40]),
        ("monkeys:rich:sits@11", false, [20, 620]),
        ("temple:down@20.5", false, [20]),
        ("temple:sing@20.5", false, [20]),
        ("ladle:rain@20", true, [120]),
        ("row:goes@13", true, [60, 200]),
        ("place:yunomori@17.4", false, [20]),
        ("hares:snow:door@10", false, [20]),
        ("hunt:temple:fight@12", true, [10, 330]),
        ("hunt:sarugami:fight@22.2", true, [10]),
        ("hunt:tengu:fight@22.2", true, [10, 345]),
        ("hunt:satori:fight@22.2", true, [10]),
        ("hunt:roots:fight@22.2", true, [10]),
        ("hunt:lord:wakes@21", true, [300]),
        ("hunt:lord:fight@21", true, [230, 760]),
        ("roots:mouth@12", false, [20]),
        ("ferry:deep@19.8", false, [20]),
        ("at:-1146,-309,250@8", false, [20]),
        ("at:-268,687,90:whale-near@22", false, [60, 420]),
        ("silk:six@20", true, [30]),
        ("let:board@20", true, [30]),
        ("silk:free@20", true, [40]),
    ];

    /// <summary>The first hunt from the litter to the page, played by the recorded hands: a chapter, and at which of its ticks a picture is taken.</summary>
    private static readonly Dictionary<Chapter, int[]> Hunted = new() { [Chapter.Litter] = [60], [Chapter.Clearing] = [5, 90, 300], [Chapter.Trail] = [30, 240, 480, 900], [Chapter.Ambush] = [60, 300], [Chapter.Den] = [30, 400, 1000, 1800, 2600, 2700, 3600], [Chapter.Judge] = [60], [Chapter.Page] = [40] };
    private IEnumerable<ProjectGame> Hunts()
    {
        var scout = Scout("litter"); var hands = new Pilot(scout, 11, .8f);
        while (scout.Tick < 60 * 60 * 12 && (scout.Chapter != Chapter.Page || scout.Since < 45)) { scout.StepCommand(hands.Think()); if (scout.Since > 0 && !scout.Frozen && Hunted.GetValueOrDefault(scout.Chapter)?.Contains(scout.Since) == true || scout.Deep == 12) yield return scout; }
    }

    private bool _ahead;
    /// <summary>How much of a place somebody who runs ahead lets stand. Who plays comes there on foot, and the woods grow then. Only where the game begins is everything made at once.</summary>
    internal bool Hasty => _ahead && _hasty; private bool _hasty = true;
    /// <summary>True while the graphics card gets its programs. Every picture has some rain then: a program that knows weather also draws a dry day, and not the other way round.</summary>
    internal bool Wetted => _ahead && _looks; private static bool _looks; internal static bool Looking => _looks;
    private ProjectGame Scout(string stage) { var scout = new ProjectGame { Staged = stage, _ahead = true, Output = Output }; scout.Reset(); while (scout.Tick < 32) scout.StepCommand(scout.Tick == 29 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); return scout; }
    // A browser has one thread and fetches the people while one plays (Later), so it would only wait longer here.
    private bool Rehearses => !OperatingSystem.IsBrowser() && !_ahead && Tick == 0 && Show.Stage == null;

    /// <summary>Everybody who stands in the town by day, from as close as in a talk.</summary>
    private static IEnumerable<string> Meet(ProjectGame scout)
    {
        foreach (var soul in scout.Souls.Where(s => s.Here && Far(s.Feet, Isle.Of("momiji").At) < 80).ToArray())
            foreach (float far in (float[])[1.7f, 6]) { var h = scout.Hunter; h.Feet = h.FeetBefore = Ground.On(soul.Feet + Scale(soul.Ahead, far)); h.Face(soul.Feet); scout.StepCommand(default); yield return soul.Id; }
    }

    /// <summary>The road from the ridge to the town, the street by day and by night, and the people in it. After the first steps it gives this game itself: the first hunt goes before the rest.</summary>
    private IEnumerable<ProjectGame> Walk()
    {
        var day = Scout("at:-80,-295,-100@9"); var road = Isle.Beds.First(); Vector3 last = new(1e6f);
        IEnumerable<ProjectGame> Along(IEnumerable<Vector3> way)
        {
            foreach (var p in way) { if (Far(p, last) < 9) continue; var h = day.Hunter; h.Feet = h.FeetBefore = Ground.On(p); if (last.X < 1e5f) h.Face(p + p - last); last = p; day.StepCommand(default); yield return day; }
        }
        int seen = 0; foreach (var g in Along(road.Where(p => p.X < -78))) { yield return g; if (++seen == 4) yield return this; } foreach (var g in Along(Enumerable.Range(0, 9).Select(i => Tale.Wake.On(-30 + i * 9.5f, 0)))) yield return g;
        for (int i = 0; i < 60; i++) day.StepCommand(default); foreach (string _ in Meet(day)) yield return day;
        day.Hour = 20.5f; last = new(1e6f); foreach (var g in Along(Enumerable.Range(0, 9).Select(i => Tale.Wake.On(46 - i * 9.5f, 0)))) yield return g;
    }

    /// <summary>What every picture needs. The rest is made by <see cref="Looks"/>, which shows each picture to the graphics card in the same go.</summary>
    public override IEnumerable<float> Loading()
    {
        if (!Rehearses) yield break; int all = 32, at = 0;
        // What takes longest is begun first, on every processor. Whoever comes to it earlier waits for it.
        Backstage.Everybody = true; Hounds.Snag.Ahead(); foreach (string name in Tale.Written.Names) Backstage.Run(() => { CharmShape.Both(name); }); foreach (var place in Isle.Places) Backstage.Run(() => _ = place.Plan);
        foreach (int _ in Ready.Make()) yield return MathF.Min(1, ++at / (float)all); yield return 1;
    }

    /// <summary>
    /// Loading makes eleven gigabytes of things and keeps one. The runtime holds on to much of the room between them, because it expects that a program goes on as it began.
    /// This gives it back to the machine, about 800 MB, in a third of a second behind the loading bar.
    /// </summary>
    private static void Sweep()
    {
        if (OperatingSystem.IsBrowser()) return;
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(2, GCCollectionMode.Aggressive, true, true);
    }

    /// <summary>Goes on with what somebody else has seen behind the loading bar, as the player does in a host. For tools that let another game play.</summary>
    internal void Inherit(ProjectGame other) { if (_view == other._view) return; _view = other._view; _view!.Turn(this); }

    private float _shown; private bool _enough;
    public override float LooksDone => _shown;
    public override bool LooksEnough => _enough;

    /// <summary>The stage that is being looked at, for Art/looks.cs.</summary>
    internal static string LookedAt { get; private set; } = "";

    /// <summary>What a host does behind the loading bar, without a graphics card. For tools that measure how the game plays afterwards.</summary>
    internal void Rehearse(bool everything = false) { foreach (float _ in Loading()) { } DrawFrame(true, 16 / 9f, 0); foreach (var _ in Looks(true, 16 / 9f)) if (LooksEnough && !everything) break; }

    private const string Night = "hunt:mill:fight@20.6";
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // A start whose programs are known ends after the first hunt. Whatever comes later is made on the way there, as Art/hitches.cs shows.
        if (!Rehearses) yield break; var view = _view ??= new(this); _looks = Backstage.Everybody = true; _enough = false; int at = 0; const float All = 165; Scene Of(ProjectGame g) { _shown = MathF.Min(1, ++at / All); return view.Draw(aspect, 1, g.Tick / 60f); }
        IEnumerable<Scene> At(string stage, bool plays, int[] ticks)
        {
            LookedAt = stage; var scout = Scout(stage); var hands = new Pilot(scout, 11, .8f); view.Turn(scout);
            foreach (int tick in ticks) { while (scout.Tick < 32 + tick) scout.StepCommand(plays ? hands.Think() : default); var scene = Of(scout); /* Everything of the first hours at once, at night with a lamp, whose programs also draw a clear dawn. */ if (stage == Night) Ready.Show(scene, scout.Hunter.Eyes); yield return scene; }
        }
        try
        {
            LookedAt = "walk"; using var walk = Walk().GetEnumerator(); while (walk.MoveNext() && walk.Current != this) { view.Turn(walk.Current); yield return Of(walk.Current); }
            LookedAt = "hunts"; foreach (var g in Hunts()) { view.Turn(g); var scene = Of(g); _enough = g.Chapter == Chapter.Page; yield return scene; }
            LookedAt = "town"; while (walk.MoveNext()) { view.Turn(walk.Current); yield return Of(walk.Current); }
            foreach (var (stage, plays, ticks) in Firsts) foreach (var scene in At(stage, plays, ticks)) yield return scene;
            Yokai.SilkPicture.Early(); foreach (var (stage, plays, ticks) in Afterwards) foreach (var scene in At(stage, plays, ticks)) yield return scene;
        }
        finally { _looks = Backstage.Everybody = false; foreach (var part in Pass.Yunomori.Parts()) Backstage.Run(part, later: true); /* Yunomori is large and far away. It is made while one plays. */ view.Turn(this); view.Draw(aspect, 1, 0); /* What the scouts leave behind is more than a gigabyte. It goes back now, while the bar still stands. */ Sweep(); }
    }
}
