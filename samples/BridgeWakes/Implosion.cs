using static MantisProject.Foundry.Finish;

namespace MantisProject;

internal static partial class Stunt
{
    public const int EjectTick=3492, CrushTick=3654, BurstTick=3756;
    public const float Eject=EjectTick/60f, Snare=60.1f, Infall=CrushTick/60f, WaveTime=BurstTick/60f;
    public static readonly Vector3 Trap = V(9.26f,4.68f,0);
    public static readonly Vector3 TailSocket = V(-.156f,.803f,0);
    public const float Stroke=.192f;
    public static float Breech(float t) => Pulse(Eject-.96f,Eject-.31f,Eject+.77f,Eject+1.31f,t);
    // Accelerating ram, with a hard stop and a slower hydraulic return.
    public static float RamTravel(float t)
    {
        float a=Math.Clamp((t-Eject+.21f)/.21f,0,1);
        return Stroke*a*a*(1-S(Eject+.035f,Eject+.54f,t));
    }

    // The fins brake the launch impulse. Integrate the decaying rearward
    // component and solve the forward speed to hit the tips at Snare.
    public static Vector3 Cell(Ride p)
    {
        if(p.T<Eject) return p.World(TailSocket-X*RamTravel(p.T));
        if(p.T>=Snare)return Trap;
        var release=At(Eject);
        float dt=Clock(Snare)-release.Seconds;
        float u=Math.Clamp((p.Seconds-release.Seconds)/dt,0,1);
        float kick=1-Exp(-7.3f*u)-u*(1-Exp(-7.3f));
        var muzzle=release.World(TailSocket-Stroke*X);
        var jet=Vector3.TransformNormal(V(-.75f,-.07f,0),release.Chassis);
        return Vector3.Lerp(muzzle,Trap,u)+jet*kick+.5f*Gravity*dt*dt*u*(1-u)*Y;
    }

    public static Vector3 TrappedTip(float t,int side,Vector3 reach)
    {
        if(t<Snare || t>65.42f) return reach;
        float trapped=Pulse(Snare,Snare+.09f,WaveTime,WaveTime+.71f,t);
        float squeeze=S(Snare+.18f,WaveTime-.19f,t);
        var contact=Trap+V(0,-.12f+.08f*squeeze,side*(.07f-.04f*squeeze));
        float stagger=t-WaveTime-(side<0?.061f:0);
        float blow=Pulse(0,.57f,.6f,2.68f,stagger);
        float rebound=Pulse(.69f,1.38f,1.53f,3.38f,stagger);
        return Vector3.Lerp(reach,contact,trapped)
            +V(-9.13f,5.94f+side*2.93f,6.84f*side)*blow
            +V(-3.73f,-3.38f,1.43f*side)*rebound;
    }

    // The upper chassis follows with a delay. The claws cannot reopen
    // until the field breaks. The neck then whips back past its rest stop.
    public static Vector3 HeadImpulse(float t)
    {
        if(t<60.16f || t>66.4f)return default;
        float u=t-WaveTime;
        return V(3.42f,-3.37f,.71f)*Pulse(60.16f,61.51f,61.83f,62.48f,t)
            +V(-6.34f,3.46f,-3.32f)*Pulse(.09f,.79f,.83f,2.54f,u)
            +V(1.91f,-4.97f,1.83f)*Pulse(1.01f,2.02f,2.31f,4.59f,u);
    }
}

internal sealed partial class Stage
{
    private static Rig Capacitor()
    {
        var body=new Model();
        var o=Vector3.Zero;
        body.Oval(Alloy,Gun,o,V(.143f,.126f,.126f),24);
        body.Sleeve(Plasma,Blue,o,X,-.043f,.132f,.043f,.132f,0,1,36);
        foreach(int side in Sides)
        {
            var v=side*X;
            body.Sleeve(Steel,Edge,o,v,.043f,.14f,.078f,.132f,0,1,36);
            body.Sleeve(Alloy,Gun,o,v,.078f,.132f,.143f,.083f,0,1,36);
            body.Sleeve(Steel,Brass,o,v,.143f,.083f,.15f,.064f,0,1,36);
            body.Sleeve(Ice,Ivory,o,v,.15f,.064f,.148f,.032f,0,1,36);
            body.Tube(Alloy,Dark,v*.142f,v*.151f,.031f);
            body.Oval(Plasma,Blue,v*.15f,V(.015f,.022f,.022f),12);
        }
        return new("capacitor",body.Build([]));
    }

    private static Rig Inductor()
    {
        var fin=new Model();
        fin.Beam(Steel,Gun,V(-.119f,.104f,0),V(-.063f,.149f,0),.021f,.048f);
        fin.Beam(Steel,Edge,V(-.063f,.149f,0),V(.096f,.149f,0),.017f,.048f);
        fin.Box(Enamel,Dark,V(.015f,.163f,0),V(.148f,.015f,.042f));
        fin.Box(Ice,Ivory,V(.012f,.173f,0),V(.052f,.005f,.016f));
        fin.Box(Alloy,Brass,V(.076f,.17f,0),V(.025f,.009f,.043f));
        return new("inductors",fin.Build([]),8);
    }

    private const int Filaments=588, Splinters=144;
    private static Rig PulledMatter(bool spark)
    {
        var fragment=new Model();
        if(spark)fragment.Tube(Ice,Ivory,Vector3.Zero,X,1,5);
        else
        {
            fragment.Beam(Alloy,Gun,-.49f*X,.52f*X,.74f,1);
            fragment.Beam(Steel,Edge,V(-.48f,.41f,0),V(.19f,.41f,0),.08f,1);
            fragment.Box(Amber,Brass,V(-.5f,.1f,0),V(.04f,.31f,.99f));
        }
        return new(spark?"fluxTrails":"spall",fragment.Build([]),spark?Filaments:Splinters);
    }

    private readonly Rig capacitor=Capacitor(), inductors=Inductor(),
        fluxTrails=PulledMatter(true), spall=PulledMatter(false);

    private static float Grain(int i) => (i*16807L%2147483647*48271%2147483647)/2147483647f;
    // Tilted spiral trajectories, sampled by film time. No transient state to
    // rebuild when scrubbing or switching the player between 60 and 120 Hz.
    private void Accretion(float t)
    {
        float age=t-WaveTime, charge=S(Infall,WaveTime-.37f,t);
        for(int i=0;i<Filaments+Splinters;i++)
        {
            bool metal=i>=Filaments;
            float h=Grain(i*i+247), k=Grain(i*57+21), w=Grain(i*i*39+753);
            float phi=Tau*w;
            float length, r, light, pitch;
            if(age<0)
            {
                float cycle=charge*(1.87f+.93f*h)+k;
                float f=cycle-Floor(cycle);
                float swirl=f*f*(3.31f+4.7f*w);
                phi+=swirl;
                float pull=1-S(WaveTime-.49f,WaveTime-.097f,t);
                r=(1.21f+(1-f*f)*(5.81f+9.75f*h))*pull+.035f;
                pitch=(k-.49f)*(1.6f-f);
                length=(.21f+1.44f*f)*(.4f+.75f*k);
                light=S(0,.28f,f)*(1-S(.88f,1,f))*charge*pull;
            }
            else
            {
                float release=Max(0,age-.163f*h*h);
                r=.04f+(12.52f+25*h)*(1-Exp(-1.32f*release));
                phi+=.18f*release;
                pitch=1.71f*(k-.41f);
                light=S(0,.039f,release)*(1-S(.13f+1.31f*w,1.37f+1.34f*w,release));
                length=(.41f+1.81f*k)*Exp(-1.68f*release);
            }
            var radial=V(Cos(phi)*Cos(pitch),Sin(pitch),Sin(phi)*Cos(pitch));
            var tangent=V(-Sin(phi),.17f,Cos(phi));
            var drift=age<0 ? -radial+.92f*tangent : radial-Y*age*.47f;
            var a=Trap+radial*r-Y*(age>0?2.93f*age*age:0);
            if(metal)
            {
                var size=V(.51f,.097f,.21f)*(.001f+light*(.43f+h));
                spall.Put(CreateScale(size)*CreateRotationY(phi+t*5.21f)*CreateRotationZ(t*(1.32f+7*h))*CreateTranslation(a),
                    new Vector4(Vector3.One*(.3f+light),1),i-Filaments);
            }
            else
            {
                float width=.00001f+(.0031f+.012f*w)*light;
                var tint=(i%7==0?V(1.92f,.177f,.018f):V(.13f,.67f,.92f))*(.27f+1.41f*h)*light;
                fluxTrails.Put(Span(a,a+length*drift,width,width),new Vector4(tint,1),i);
            }
        }
        fluxTrails.Draw(scene,RenderPass.Color);
        spall.Draw(scene,RenderPass.Color);
    }

    private Vector4 Implosion(Ride p,Camera cam)
    {
        float t=p.T, age=t-WaveTime;
        if(age>2.76f || Vector3.DistanceSquared(cam.Eye,p.Rear)>180*180)return default;
        Ejector(p);
        var cell=Cell(p);
        if(age<-.075f)
        {
            float u=S(Eject+.082f,Eject+.67f,t);
            float size=1-S(Infall+.03f,Infall+.29f,t);
            if(size>.001f)
            {
                var basis=t<Eject?p.Chassis:At(Eject).Chassis;
                var pivot=CreateScale(size)*CreateRotationX(4.23f*(t-Eject)*u)
                    *CreateRotationZ(-2.74f*(t-Eject)*u)*CreateRotationY(1.4f*u)
                    *(basis with { Translation=cell });
                float energy=.085f+.915f*S(Eject-.67f,Eject-.16f,t);
                capacitor.Put(pivot,new Vector4(energy,energy,energy,1));
                for(int n=0;n<8;n++)
                    inductors.Put(CreateTranslation(X*.12f)*CreateRotationZ(u*.78f)*CreateTranslation(-X*.12f)
                        *CreateRotationX(n*Tau/8)*pivot,new Vector4(energy,energy,energy,1),n);
                capacitor.Draw(scene);
                inductors.Draw(scene);
            }
        }
        if(t<=Infall)return default;
        Accretion(t);
        var q=Vector4.Transform(new Vector4(cell,1),scene.ViewProjection);
        if(q.W<.15f || age>1.57f)return default;
        return new(.5f+.5f*q.X/q.W,.5f-.5f*q.Y/q.W,.5f/(q.W*Tan(cam.Degrees*PI/360)),age);
    }
}
