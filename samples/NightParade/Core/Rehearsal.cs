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
        // One line for each, so that two who add one do not meet.
        ("own:roof@13@own.roof=5", false, [20]),
        ("morning:helm:mat@21.5", false, [20]),
        ("morning:helm:both@8", false, [20]),
        ("morning:broom:both@8", false, [20]),
        ("morning:pail:both@8", false, [20]),
        ("at:-359.4,-292.5,-68@19.5@lantern.side=open", false, [20]),
        ("own:alcove@20@own.alcove=6,own.hearth=lit,own.roof=12,own.wood=in,own.post=in,hunt.ape=settled,own.has.ape=1", false, [40]),
        ("own:offer@11", false, [20]),
        ("own:shade@22@own.hearth=lit,own.wood=in,own.roof=12", false, [40]),
        ("own:soak@20@own.hearth=lit,own.wood=in", false, [40]),
        ("own:rack@20@own.hearth=lit,own.wood=in,own.plank=1,own.rack=5", false, [20]),
        ("own:den@10@own.den=3", false, [20]),
        ("own:road@9@own.door=8,own.garden=7,own.days=4,own.sown=0,own.hearth=lit", false, [20]),
        ("millhouse:free@21", false, [30]),
        ("millhouse:bound@18.2", false, [30]),
        ("prints:rain@15", false, [30]),
        ("wetwoman:offers@20", false, [90]),
        ("wetwoman:holds@20", true, [60]),
        ("nozuchi:near@11", false, [20]),
        ("nozuchi:heard@11", false, [900]),
        ("silk:six@20", true, [30]),
        ("let:board@20", true, [30]),
        ("tanuki:seven@19", false, [20]),
        ("tanuki:kappa@19", false, [20]),
        ("tanuki:both@19", false, [20]),
        ("count:room@20", false, [20]),
        ("count:plays@20", false, [20]),
        ("underdam:goes:given@20.5", true, [90, 230, 1460, 2700]),
        ("underdam:way:given@12", false, [30]),
        ("silk:pulls@20", true, [120]),
        ("silk:free@20", true, [40]),
        ("place:terraces@9", false, [20]),
        ("place:bamboo@9", false, [20]),
        ("place:graves@9", false, [20]),
        ("ropeway:landing@13", false, [20]),
        ("ropeway:one@21", false, [20]),
        ("wreck:ship@13", false, [20]),
        ("cave:hall@9", false, [20]),
        ("cave:twin@21", false, [36, 60, 250]),
        ("wreck:shop@20.5", false, [20]),
        ("hermit:tidy@16", false, [20]),
        ("hermit:door@21", false, [20]),
        ("at:-745,363,280@16", false, [20]),
        ("hunt:roads:forty@8", true, [700]),
        ("hunt:roads:marsh@17.6", true, [20]),
        ("marsh:fight@12", true, [60]),
        ("hunt:bath:pool@17.6", true, [120, 200]),
        ("roots:half:hall@12", false, [20]),
        ("roots:mouth@12", false, [20]),
        ("wayside:nine@10", false, [20]),
        ("wayside:shoes@10", false, [20]),
        ("wayside:more@10", false, [20]),
        ("roads:sledge@15", false, [20]),
        ("roads:wolves@8", false, [20]),
        ("roads:wind@10", false, [20]),
        ("sticks:high@10", false, [20]),
        ("waited:last@10", false, [20]),
        ("stall:close@10", false, [20]),
        ("beacons:smoke@10", false, [20]),
        ("beacons:fire@21", false, [20]),
        ("guidepost:momiji@10", false, [20]),
        ("guidepost:tokowa@10", false, [20]),
        ("guidepost:board@9", false, [20]),
        ("guidepost:map@9", false, [20]),
        ("tablet:second@10", false, [20]),
        ("hunt:parade:row@23.4", true, [150]),
        ("at:-366.19,-292.36,286:door.34=open@10", false, [20]),
        ("at:-358.33,-263.99,260:door.35=open@10", false, [20]),
        ("at:-336.58,-282.77,206:door.25=open@10", false, [20]),
        ("at:-303.13,-292.59,257@18.7", false, [20]),
        ("hunt:parade:row:wet@23.4", true, [200]),
        ("hunt:parade:row:breath@23.4", true, [200]),
        ("hunt:parade:row:dolls@23.4", true, [200]),
        ("hunt:parade:place@23.4", true, [200, 700]),
        ("hunt:parade:lead@3.7", true, [200, 700]),
        ("hunt:parade:street@4", true, [215, 2200]),
        ("hunt:parade:dark@4.1", true, [330, 1500, 3400]),
        ("hunt:parade:dark:large@4.1", true, [328]),
        ("quiet:litter", true, [60, 700]), ("quiet:mine", true, [120]), ("quiet:out", false, [60]),
        ("at:-88,-290,69:parade.end=led+hunt.mill=settled@7.2", false, [20]),
        ("left:gate@17", false, [20]),
        ("left:shed@15", false, [20]),
        ("hunt:bath:knock@21.8", true, [60, 330]),
        ("at:36,-57.5,90@11", false, [20]),
         ("place:amagaura@15", false, [20]),
        ("at:-275,560,149@20.5", false, [20, 300]),
        ("skiff:wet@15", false, [20]),
        ("ferry:deep@19.8", false, [20]),
        ("wary:cranes@9", false, [20]),
        ("wary:crows@11", false, [20]),
        ("wary:hares:close@10", false, [20]),
        ("wary:boars:close@10", false, [20]),
        ("wary:frogs@19", false, [40]),
        ("wary:owl:1@21", false, [20]),
        ("wary:lookout:5@10", false, [20]),
        ("wary:tanuki:4:close@21", false, [20]),
        ("wary:fox:1:close@17", false, [20]),
        ("wary:hare:1:close@21", false, [20]),
        ("snare:close@10", false, [20]), ("refuge:in@15", false, [40]), ("homing:hut@19", false, [40]), ("shelter@20", false, [20]),
        ("crossers:-179,138,157:fox@17", false, [40]), ("fort:court@10", false, [200]), ("well:hands@10", false, [40]), ("knots:join@10", false, [40]), ("bees:smoke@10", false, [40]), ("five:close@10", false, [40]), ("slats:close@10", false, [40]),
        ("child:close@15", false, [20]),
        ("grave:close@16", false, [20]), ("monkeys:rich:sits@11", false, [20, 620]),
        ("grave:dusk@18.2", false, [40]),
        ("paper:before@9", false, [20]),
        ("salt:day@20", false, [20]),
        ("umbrellas:shake@12.6", false, [20]),
        ("umbrellas:see@14.5", false, [20]),
        ("stones:silk:answer@11", false, [40]), ("stones:gatehouse@21", false, [40]), ("stones:hermit:won@16", false, [40]),
        ("temple:down@20.5", false, [20]),
        ("temple:sing@20.5", false, [20]),
        ("skiff:out:pours@20.2", true, [100]),
        ("ladle:rain@20", true, [120]),
        ("ladle:asks@20", true, [210]),
        ("ladle:settled@20", true, [90, 1900]),
        ("row:goes@13", true, [60, 200]),
        ("dry:gate@8.3", true, [60]),
        ("dry:step:two@8.3", true, [60]),
        ("keel:road@20.5", false, [20]),
        ("coldfire:truth@21", false, [20]),
        ("at:-587,-418,-10:smithy.end=fire+smithy.later=1@19", false, [20]),
        ("at:-446,-198,45:bell.stand=in+bell.name.ape=1+bell.name.mill=1+bell.name.lantern=1+bell.name.water=1@12", false, [20]),
        ("at:-497.1,-141.1,215@12", false, [20]), ("at:-507,-127,215:wind.stage=sits@20.5", false, [20]), ("at:-511,-133,250@17.9", false, [20]),
        ("place:yunomori@17.4", false, [20]),
        ("hares:snow:door@10", false, [20]),
        ("at:-1479.6,-268.5,125@10", false, [20]),
        ("at:-890,-483,-85@9.5", false, [20]),
        ("at:-1375.5,-206.8,-143@17.5", false, [20]),
        ("at:-1378.6,-202.6,-143:come@20.5", false, [20]),
        ("at:-1361.5,-339,0:wind@9.5", false, [20, 200]),
        ("at:-1361.5,-339,0:after@9.5", false, [20]),
        ("at:-1581,-76.5,-120:strike@21", false, [20, 140]),
        ("at:-1628,-74,-95:gone@21", false, [20]),
        ("at:-1287,-105.2,40:breath@12", false, [20, 90]),
        ("at:-1277.5,-108.5,0:thaw@9", false, [20]),
        ("at:-1263,-132.5,0:hall@12", false, [20]),
        ("at:-1263,-132.5,0:hall:fires@22", false, [20]),
        ("at:-1263,-132.5,0:hall:thaw@10", false, [20]),
        ("at:-1263,-122,0:open@14", false, [20]),
        ("hunt:water:fight@21", true, [150, 1200]),
        ("hunt:water:after:settled@21", true, [60]),
        ("hunt:lord:wakes@21", true, [300]),
        ("hunt:lord:fight@21", true, [230, 760]),
        ("at:-1146,-309,250@8", false, [20]),
        ("at:-268,598,146@20", false, [20]),
        ("at:-262.8,582.5,20@20", false, [20]),
        ("at:-265.2,576.4,20@13", false, [20]),
        ("at:-374,648,150@10", false, [20]),
        ("at:-268,687,90:whale-near@22", false, [60, 420]),
        ("at:-268,687,90:whale-sea@17.3", false, [60, 420]),
    ];

    /// <summary>The first hunt from the litter to the page, played by the recorded hands: a chapter, and at which of its ticks a picture is taken.</summary>
    private static readonly Dictionary<Chapter, int[]> Hunted = new() { [Chapter.Litter] = [60], [Chapter.Clearing] = [5, 90, 300], [Chapter.Trail] = [30, 240, 480, 900], [Chapter.Ambush] = [60, 300], [Chapter.Den] = [30, 400, 1000, 1800, 2600, 2700, 3600], [Chapter.Judge] = [60], [Chapter.Page] = [40] };
    private IEnumerable<ProjectGame> Hunts()
    {
        var scout = Scout("litter"); var hands = new Pilot(scout, 11, .8f);
        while (scout.Tick < 60 * 60 * 12 && (scout.Chapter != Chapter.Page || scout.Since < 45)) { scout.StepCommand(hands.Think()); if (scout.Since > 0 && !scout.Frozen && Hunted.GetValueOrDefault(scout.Chapter)?.Contains(scout.Since) == true || scout.Deep == 12) yield return scout; }
    }

    private bool _ahead;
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

    /// <summary>The road from the ridge to the town, the street by day and by night, and the people in it.</summary>
    private IEnumerable<ProjectGame> Walk()
    {
        var day = Scout("at:-80,-295,-100@9"); var road = Isle.Beds.First(); Vector3 last = new(1e6f);
        IEnumerable<ProjectGame> Along(IEnumerable<Vector3> way)
        {
            foreach (var p in way) { if (Far(p, last) < 9) continue; var h = day.Hunter; h.Feet = h.FeetBefore = Ground.On(p); if (last.X < 1e5f) h.Face(p + p - last); last = p; day.StepCommand(default); yield return day; }
        }
        foreach (var g in Along(road.Where(p => p.X < -78))) yield return g; foreach (var g in Along(Enumerable.Range(0, 9).Select(i => Tale.Wake.On(-30 + i * 9.5f, 0)))) yield return g;
        for (int i = 0; i < 60; i++) day.StepCommand(default); foreach (string _ in Meet(day)) yield return day;
        day.Hour = 20.5f; last = new(1e6f); foreach (var g in Along(Enumerable.Range(0, 9).Select(i => Tale.Wake.On(46 - i * 9.5f, 0)))) yield return g;
    }

    public override IEnumerable<float> Loading()
    {
        if (!Rehearses) yield break; var view = _view ??= new(this); int all = 126, at = 0; float Done() => MathF.Min(1, ++at / (float)all);
        foreach (int _ in Ready.Make()) yield return Done();
        try
        {
            foreach (var g in Walk()) { view.Turn(g); view.Draw(16 / 9f, 1, g.Tick / 60f); yield return Done(); }
            foreach (var g in Hunts()) { view.Turn(g); view.Draw(16 / 9f, 1, g.Tick / 60f); yield return Done(); }
            foreach (var (stage, plays, ticks) in Firsts)
            {
                var scout = Scout(stage); var hands = new Pilot(scout, 11, .8f); view.Turn(scout);
                foreach (int tick in ticks) { while (scout.Tick < 32 + tick) scout.StepCommand(plays ? hands.Think() : default); view.Draw(16 / 9f, 1, scout.Tick / 60f); yield return Done(); }
            }
        }
        finally { view.Turn(this); }
        Sweep(); yield return 1;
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

    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        if (!Rehearses) yield break; var view = _view ??= new(this); _looks = true;
        try
        {
            foreach (var (stage, plays, ticks) in Firsts.Concat(Afterwards))
            {
                var scout = Scout(stage); var hands = new Pilot(scout, 11, .8f); view.Turn(scout);
                foreach (int tick in ticks) { while (scout.Tick < 32 + tick) scout.StepCommand(plays ? hands.Think() : default); yield return view.Draw(aspect, 1, scout.Tick / 60f); }
                if (stage == Firsts[0].Stage) { foreach (var g in Hunts()) { view.Turn(g); var scene = view.Draw(aspect, 1, g.Tick / 60f); /* At night with a lamp, whose programs also draw a clear dawn. */ if (g.Chapter == Chapter.Clearing) Ready.Show(scene, g.Hunter.Eyes); yield return scene; } view.Turn(scout); }
                if (stage.StartsWith("place:momiji")) foreach (string _ in Meet(scout)) yield return view.Draw(aspect, 1, scout.Tick / 60f);
            }
        }
        finally { _looks = false; view.Turn(this); view.Draw(aspect, 1, 0); /* What the scouts leave behind is more than a gigabyte. It goes back now, while the bar still stands. */ Sweep(); }
    }
}
