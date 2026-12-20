namespace MantisProject;

internal static partial class Stunt
{
    public const int UnlockTick=3435, EngulfTick=3696, GoneTick=3822;
    public const float Engulf=EngulfTick/60f, Consumed=GoneTick/60f;
    public static readonly Vector3 Sink=V(5.8f,8.95f,-.23f);
    public static Vector3 Centre(float t)=>Vector3.Lerp(Trap,Sink,S(Engulf,Consumed,t));

    // Far front, far hind, near front, near hind. The last leg holds
    // while the other three piers are already off their foundations.
    public const int FarHind=3760, LastHind=3777;
    public static int ShearTick(int leg)=>leg switch {0=>Unseat-23,1=>FarHind,2=>Unseat,3=>LastHind,_=>throw new ArgumentOutOfRangeException(nameof(leg))};
    public static Vector3 Seat(int leg)=>V(leg%2==0?13:36,6,leg<2?-8.3f:8.3f);

    // Once the last anchor releases, carry the intact rig through the
    // opening and away from the camera, beyond the visible horizon.
    public static Vector3 DrawThrough(float t)=>V(-20,-4,-32)*S(63.28f,Consumed,t);

    // The ankle, load-bearing truss, pier cap and broken rail share this
    // rigid motion. Rotate about the clamp, including on a direct seek.
    public static Matrix4x4 GripMotion(float t,int leg)
    {
        float release=ShearTick(leg)/60f;
        if(t<=release)return Identity;
        var seat=Seat(leg);
        int k=leg<2?-1:1;
        bool rear=leg%2==1;
        float jerk=S(release,release+.29f,t);
        float lift=S(release,release+(rear?.51f:.62f),t);
        float pull=S(release+(rear?.21f:.34f),Consumed-.02f,t);
        float twist=lift-.47f*pull;
        var pivot=seat+V(-1.1f,2.76f,.6f*k)*jerk
            +(rear?V(-9,10.4f,1.7f*k):V(-2,6.31f,2.34f*k))*lift;
        var end=Centre(t)+(rear?V(1,1,5*k-3):V(-3,-1,6*k-2));
        pivot=Vector3.Lerp(pivot,end,pull)+DrawThrough(t);
        // Separate the far-side spans in depth as the hips turn between
        // them. This keeps both pairs of knees inside their working range.
        if(leg==3)pivot+=V(-1.1f,2.91f,2.51f)*Pulse(release,63.26f,63.38f,63.67f,t);
        if(leg==1)pivot+=V(6,2,1)*Pulse(release,63.07f,63.26f,63.63f,t);
        if(leg==0)pivot+=V(-1,-1.8f,-6)*S(release,63.31f,t);
        return CreateTranslation(-seat)
            *CreateRotationX(k*(rear?-.51f:.73f)*twist)
            *CreateRotationZ((rear?.83f:-.74f)*twist+.14f*jerk)
            *CreateRotationY(.21f*k*lift+2.32f*pull)
            *CreateTranslation(pivot);
    }

    // Plant, push back against the pull, then lose each corner in turn.
    // Turn the whole carapace into depth once the last foot gives way.
    public static Matrix4x4 Resistance(float t)
    {
        float heave=Pulse(61.91f,62.24f,62.25f,62.71f,t);
        float load=S(62.31f,62.96f,t);
        float fall=S(LastHind/60f,Consumed,t);
        float wrench=Recoil(t,Unseat/60f,6)-Recoil(t,FarHind/60f,6);
        float bank=.16f+.3f*load-.34f*heave+.14f*wrench;
        float yaw=.07f+.19f*load+2.14f*fall;
        var turn=CreateRotationX(.21f*heave-.36f*load+.28f*wrench+.97f*fall)
            *CreateRotationZ(bank*(1-fall))*CreateRotationY(yaw);
        var braced=V(16.3f,15.48f,1.7f)+V(5.65f,5.13f,-2.61f)*heave
            +V(-2.41f,2.18f,-5.56f)*load+V(-1.27f,-1.16f,1.31f)*wrench;
        var beyond=Centre(t)+Vector3.TransformNormal(X*17.7f,turn);
        return turn*CreateTranslation(Vector3.Lerp(braced,beyond,fall)+DrawThrough(t));
    }
}

internal sealed partial class Stage
{
    private readonly Rig columns, bearings, frontSpan, rearSpan;
    private void Mantis(Ride p,Camera cam)
    {
        float t=p.T;
        columns.Draw(scene);
        if(t<Consumed)
        {
            Bearings(t);
            TransformBridge(p);
            Afterburn(cam,t);
            if(t<=Engulf)return;
        }
        pressure=default;
        float rim=Pulse(Engulf,62.14f,63.18f,Consumed,t);
        lights[^9]=lights[^9] with {Intensity=lights[^9].Intensity*(1+4*rim)};
        lights[^7]=lights[^7] with {Intensity=lights[^7].Intensity*(1+2*rim)};
        if(t<63.31f)return;
        float fade=1-S(63.31f,Consumed,t);
        LocalLight Dim(LocalLight light)=>t>=Consumed?LocalLight.Point(Vector3.Zero,Vector3.Zero,1):
            light with {Intensity=light.Intensity*fade};
        for(int i=8;i<=11;i++)lights[i]=Dim(lights[i]);
        // Skip the deck and loose obstacles, which have their own lamps.
        for(int i=1;i<=20;i++)
            if(i is <=3 or >=7 and <=10 or >=13)lights[^i]=Dim(lights[^i]);
    }
}
