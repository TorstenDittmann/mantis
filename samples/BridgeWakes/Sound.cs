namespace MantisProject;

public sealed partial class ProjectGame
{
    // SoundDesign.cs prints the stereo stems. Keep the game in charge of
    // gear changes, wet passes, headroom and every individual contact.
    public ProjectGame() => Audio.MasterVolume=.68f;
    internal readonly record struct Shift(float At, float Drop, float Recovery, float Seconds);
    internal static readonly Shift[] Shifts =
    [
        new(4.31f, 3460, 3240, 6.16f), new(10.72f, 2990, 2910, 5.03f),
        new(15.92f, 2630, 2040, 6.21f), new(41.78f, 2540, 2410, 6.14f),
        new(52.44f, -1730, 0, 1), new(68.41f, 3150, 2780, 4.57f)
    ];
    // Preparation owns the art manifest. The printed audio travels as separate
    // assembly resources, with one shared clip per stem across replays.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string,SoundClip> Clips=new();
    private static SoundClip Cue(string name) => Clips.GetOrAdd(name,static id=>
    {
        var assembly=typeof(ProjectGame).Assembly;
        var path=$"Assets/Audio/{id}.ogg";
        var resource=assembly.GetManifestResourceNames().Single(n=>n.Replace('\\','/')==path);
        using var stream=assembly.GetManifestResourceStream(resource)!;
        return SoundClip.Load(stream);
    });
    private static readonly string[] Steps=["step0","step1","step2","step3"];
    private static readonly string[] Launches=["launch0","launch1","launch2","launch3"];
    private static readonly string[] Blasts=["blast0","blast1","blast2","blast3"];
    private (string Id,float Volume,float Pitch,float Pan) MixCue(GameEvent item)
    {
        int pick=(Tick/3+Tick/7)%4;
        float side=item.ObjectId is "left" or "deflector" or "front"?-.46f:.46f;
        return item.Kind switch
        {
            "blink" => ("lock",.13f,.5f,.31f),
            "release" => ("strain",.76f,.68f,.27f),
            "thunder" => ("storm",.72f,.84f+.082f*pick,0),
            "fold" => ("collapse",.38f,.53f,-.47f),
            "break" => ("collapse",.79f,.71f+.103f*pick,.24f*(pick-1)),
            "charge" => ("intake",.47f,1.25f,0),
            "grip" => (Steps[pick],.48f,.69f+.08f*pick,-.24f),
            "foot" => (Steps[pick],.56f,.78f,.24f*(pick-1)),
            "stumble" => ("collapse",.63f,.81f,side),
            "stride" => (Steps[pick],.49f+.052f*pick,.79f+.063f*pick,side),
            "shear" => ("strain",.64f,1.34f,side),
            "grapple" => ("clang",.79f,.57f+.12f*pick,-.41f),
            "ricochet" => ("clang",.82f,side>0?.8f:1.14f,side),
            "arm" => ("lock",.72f,1.1f,0),
            "rocket" => (Launches[(Tick/9)%4],.36f,1.07f,Tick%2==0?.45f:-.45f),
            "detonation" => (Blasts[Array.IndexOf(ArmorZones,item.ObjectId)&3],.52f,1+.047f*pick,
                .55f*Cos((Tick-1980)*.034f)),
            "roar" => ("bellow",1,.79f,0),
            "scrape" => ("strain",.71f,.92f,-.42f),
            "snag" => ("clang",.94f,.73f,.36f),
            "impact" => ("step1",.87f,.85f,-.42f),
            "dodge" => ("pass",.58f,1.18f+.076f*pick,item.ObjectId=="rider"?-.64f:side),
            "launch" => ("float",.94f,.82f,0),
            "unlock" => ("lock",.82f,1.18f,-.11f),
            "eject" => ("launch1",.83f,1.42f,-.29f),
            "snap" => ("clang",.69f,.83f,-.12f),
            "implode" => ("infall",.81f,.46f,0),
            "tear" => ("collapse",.42f,item.ObjectId=="nearDeck"?.77f:.94f,item.ObjectId=="nearDeck"?-.52f:.47f),
            "wrench" => ("collapse",.66f,item.ObjectId=="nearPier"?.55f:.85f,.38f),
            "unseat" => ("clang",.49f,item.ObjectId=="nearPier"?.71f:.89f,.19f),
            "shock" => ("backwash",1,1,0),
            "engulf" => ("strain",.74f,.71f,-.2f),
            "consumed" => ("infall",.77f,1.93f,-.32f),
            "land" => ("land",.96f,.9f,0),
            _ => ("",0,1,0)
        };
    }
    public override SoundClip? SoundFor(GameEvent item) =>
        MixCue(item).Id is {Length:>0} name ? Cue(name) : null;

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        var (name,gain,pitch,pan)=MixCue(item);
        if(name.Length==0)return null;
        Vector3? pos=pan==0?null:X*pan;
        return new(Cue(name),pos,Volume:gain,Pitch:pitch);
    }

    // The engine recording has been resampled to a fixed 12,000 RPM.
    // Reapply the climb between gears here, with a short ignition cut and
    // an unloaded snap back onto the chain. At the ramp the rider blips down.
    private static float EngineSpeed(Ride p)
    {
        float t=p.T;
        static float Pull(float u)
        {
            u=Math.Clamp(u,0,1);
            return u*(1.48f-.48f*u);
        }
        float rpm=9130 + 5140*Pull(t/Shifts[0].At);
        foreach(var change in Shifts)
        {
            float age=t-change.At;
            if(age<-.08f) break;
            if(change.Drop<0)
            {
                // Rev match with the clutch open. The blip peaks just beyond
                // the new gear's speed, then settles under engine braking.
                rpm-=change.Drop*S(-.08f,.11f,age);
                rpm+=510*Pulse(-.04f,.12f,.14f,.39f,age);
            }
            else
            {
                rpm-=change.Drop*S(-.028f,.102f,age);
                rpm+=change.Recovery*Pull((age-.102f)/change.Seconds);
                rpm-=105*Pulse(.045f,.101f,.106f,.23f,age);
            }
        }
        // Trail the throttle through the traffic and roll it back on as
        // the bike clears each obstruction. Brake, float, then hook up.
        rpm-=880*Pulse(16.61f,17.34f,17.49f,18.87f,t)
            +990*Pulse(19.1f,19.67f,19.81f,21.56f,t)
            +1230*Pulse(26.1f,29.31f,30.15f,32.25f,t)
            +830*Pulse(43.59f,44.46f,44.59f,45.57f,t)
            +1010*Pulse(46.34f,47.18f,47.31f,48.74f,t)
            +4800*S(48.2f,53,t)+1750*S(53.13f,55.86f,t);
        rpm+=1660*Pulse(55.81f,57.16f,57.52f,64.8f,t)
            +4710*Pull((t-65.53f)/2.86f);
        return rpm+41*Sin(12.4f*t)+19*Cos(24.1f*t)-356*Load(p.Bank);
    }

    public override void Loops(AudioLoops loops)
    {
        if(IsComplete)return;
        float t=bike.T;
        float hush=Pulse(WaveTime-.58f,WaveTime-.21f,WaveTime+.11f,WaveTime+1.56f,t);
        float outGain=(1-S(72.8f,75,t))*(1-.97f*hush);
        float flight=Pulse(56.33f,57.34f,65.08f,65.61f,t);
        float close=1-.87f*Pulse(22.86f,24.61f,29.73f,30.46f,t)
            -.91f*Pulse(31.03f,32.38f,41.76f,42.63f,t)
            -.84f*Pulse(47.51f,48.1f,50.74f,51.23f,t);
        // Stay on the same playback cursor. An upshift briefly unloads
        // the motor. A downshift opens the intake instead of cutting it.
        float cut=0, blip=0;
        foreach(var gear in Shifts)
        {
            float age=t-gear.At;
            if(gear.Drop<0) blip=Pulse(-.075f,.079f,.109f,.38f,age);
            else cut+=Pulse(-.054f,-.003f,.026f,.147f,age);
        }
        float rpm=EngineSpeed(bike);
        float throttle=1-.34f*Pulse(17.2f,21.77f,28.71f,30.8f,t)-.29f*Pulse(47,49,54.73f,55.97f,t);
        float motor=.39f*close*throttle*(1-.56f*cut+.18f*blip)*(1-.87f*flight)*outGain;
        loops.Add("throttle",new(Cue("motor"),Volume:motor,Pitch:rpm/12000*(1-.46f*flight))
            { StartOffset=t,LowPass=1850+11400*close*(1-flight)*(1-.36f*cut+.09f*blip) });
        float rush=Traffic.Rush(bike);
        float water=(.155f+.081f*close+.25f*rush)*(1-.87f*flight)*outGain;
        loops.Add("wet road",new(Cue("asphalt"),Volume:water,Pitch:1+.08f*rush,Group:AudioGroup.Ambience)
            { StartOffset=t,LowPass=17600-16500*flight });
        float music=(.77f+.19f*S(9,19,t)-.43f*Pulse(30.32f,32.77f,37.19f,38.7f,t)
            -.13f*Pulse(47.71f,48.68f,52.79f,54.8f,t))*outGain;
        loops.Add("score",new(Cue("score"),Volume:music,Group:AudioGroup.Music) {StartOffset=t});
        if(t>33 && t<Consumed)
        {
            float shorting=(.22f-.12f*close)*S(33,34.8f,t)*outGain*(1-.74f*flight)*(1-S(Engulf,Consumed,t));
            loops.Add("arcing",new(Cue("fault"),Volume:shorting,Pitch:.87f+.14f*Running(t))
                {StartOffset=t-33,LowPass=12100-10600*close});
        }
    }
}
