using Mantis.Core;
using System.Text.Json.Nodes;

namespace MantisProject;

public sealed partial class ProjectGame : Game
{
    public override string Title => "The Bridge Wakes";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= End;
    public override Replay<GameInput> Replay { get; } = new([new(End, GameInput.None)]);
    private Stage? stage;
    private Ride bike;
    public override IEnumerable<float> Loading()
    {
        // The set asks for the same files again.
        Assets.Load(typeof(ProjectGame).Assembly);
        yield return 0;
        foreach (float done in (stage ??= new()).Steps()) yield return done;
    }
    private float nearest;
    protected override void OnReset()
    {
        bike = At(0);
        nearest = bike.Clearance;
    }

    protected override void OnTick(GameInput input)
    {
        var last = bike;
        bike = At(Tick / 60f);
        nearest = Min(nearest, Min(bike.Clearance, Min(bike.BraceClearance,Min(Drum.Clearance(bike),Shield.Clearance(bike)))));
        foreach(var shift in Shifts)
            if(Tick==(int)Round(60*shift.At)) Emit(new("shift",shift.Drop<0?"down":"up"));
        if(Tick==Regrip(0) || Tick==Regrip(1)) Emit(new("grip","bracket"));
        if (Tick == 1597 || Tick == 1685) Emit(new("blink", "beacons"));
        if (Tick == 1812) Emit(new("release", "cable"));
        if (Tick==Clasp(1) || Tick==Clasp(-1)) Emit(new("grapple","track"));
        if (Tick == 1842 || Tick == 2754) Emit(new("thunder", "sky"));
        if (Tick == 1974) Emit(new("fold", "pylons"));
        for(int leg=0;leg<4;leg++)
            if(Tick==Board(leg)) Emit(new("foot","pier"));
        if (Tick is 2904 or 2991 or 3105) Emit(new("break", "deck"));
        if (Tick is CatchRear or CatchFront) Emit(new("stumble",Tick==CatchFront?"front":"rear"));
        if (Tick == 2124) Emit(new("charge", "intakes"));
        if (Tick == 2175) Emit(new("roar", "throat"));
        for(int j=0;j<6;j++)
            for(int leg=0;leg<4;leg++)
                if (Tick == Footfall(leg,j)) Emit(new("stride", leg<2?"left":"right"));
        foreach(var fixture in Hangers)
        {
            if(Tick==fixture.Release) Emit(new("shear",fixture.Id));
            if(Tick==fixture.Ground) Emit(new("ricochet",fixture.Id));
            if(Tick==fixture.Pass) Emit(new("dodge",fixture.Id));
        }
        if (Tick == 2964) Emit(new("scrape", "girder"));
        if (Tick == 3024) Emit(new("snag", "brace"));
        if (Tick == 3153) Emit(new("impact", "brace"));
        if (Tick == 3164) Emit(new("dodge", "rider"));
        if(Tick==Arm) Emit(new("arm","fairing"));
        if(Array.IndexOf(Ignition,Tick)>=0) Emit(new("rocket","fairing"));
        int hit = Array.IndexOf(Detonation,Tick);
        if(hit>=0) Emit(new("detonation", ArmorZones[hit]));
        if (!last.Air && bike.Air) Emit(new("launch", "rear"));
        if (Tick == UnlockTick) Emit(new("unlock","tail"));
        if (Tick == EjectTick) Emit(new("eject", "tail"));
        if (last.Jaw < 1 && bike.Jaw >= 1) Emit(new("snap", "claws"));
        if (Tick == CrushTick) Emit(new("implode", "cell"));
        if (Tick == EngulfTick) Emit(new("engulf","mantis"));
        if (Tick is PryNear or PryFar) Emit(new("tear",Tick==PryNear?"nearDeck":"farDeck"));
        for(int leg=0;leg<4;leg++)
            if(Tick==ShearTick(leg))Emit(new(leg%2==0?"unseat":"wrench",leg<2?"farPier":"nearPier"));
        if (Tick == GoneTick) Emit(new("consumed","mantis"));
        if (Tick == BurstTick) Emit(new("shock", "cell"));
        if (last.Air && !bike.Air) Emit(new("land", "tires"));
        if (IsComplete) Emit(new("escaped", "rider"));
    }

    public override bool Succeeded => IsComplete && bike.Rear.X > Gap && nearest > 0;
    public override JsonObject State => new()
    {
        ["tick"] = Tick,
        ["shot"] = Camera.For(bike).Cut,
        ["fold"] = bike.Fold,
        ["wrecks"] = LostPanels(Tick),
        ["destroyed"] = Tick>=GoneTick?1:0,
        ["gazePitch"] = Stage.Sight(bike).Pitch,
        ["gazeYaw"] = Stage.Sight(bike).Yaw,
        ["headY"] = SkullCenter(bike).Y,
        ["headZ"] = SkullCenter(bike).Z,
        ["rearX"] = bike.Rear.X,
        ["rearY"] = bike.Rear.Y,
        ["frontY"] = bike.Front.Y,
        ["contact"] = !bike.Air,
        ["fork"] = bike.Compression,
        ["pitch"] = bike.Pitch,
        ["jaw"] = bike.Jaw,
        ["clearance"] = bike.Clearance,
        ["nearest"] = nearest,
        ["lane"] = bike.Lane,
        ["roar"] = Bellow(bike.T),
        ["braceX"] = Brace(bike.T).X,
        ["braceY"] = Brace(bike.T).Y,
        ["braceZ"] = Brace(bike.T).Z,
        ["braceClearance"] = bike.BraceClearance,
        ["approach"] = Approach(bike.T),
        ["stagger"] = Stagger(bike.T),
        ["load"] = CompressionAt(bike.T),
        ["anger"] = Anger(bike.T),
        ["rockets"] = FiredAt(Tick),
        ["hits"] = HitsAt(Tick),
        ["drumClearance"] = Drum.Clearance(bike),
        ["shieldClearance"] = Shield.Clearance(bike),
        ["bank"] = bike.Bank,
        ["speed"] = RoadSpeed(bike.T),
        ["trafficGap"] = Traffic.Clearance(bike),
        ["gripX"] = bike.World(Grip).X,
        ["pegY"] = bike.World(Peg).Y
    };

    // Ticks that show something for the first time. tests/late-shaders.cs finds what is missing.
    private static readonly int[] Firsts = [10, 470, 900, 1470, 1840, 1980, 2540];

    /// <summary>Hosts prepare these while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect) => Firsts.Select(tick => (stage ??= new()).Draw(At(tick / 60f), aspect));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (stage ??= new()).Draw(At(Max(0, Tick - (1 - blend)) / 60), aspect);
}
