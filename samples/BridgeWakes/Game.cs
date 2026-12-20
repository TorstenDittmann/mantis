global using System.Numerics;
global using Mantis.Game;
global using Mantis.Rendering;
global using static System.MathF;
global using static System.Numerics.Matrix4x4;
global using static MantisProject.Stunt;
using Mantis.Core;
using System.Text.Json.Nodes;

namespace MantisProject;

public sealed partial class ProjectGame : Game
{
    public override string Title => "The Bridge Wakes";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool Interpolates => true;
    public override bool IsComplete => Tick >= End;
    public override Replay<GameInput> Replay { get; } = new([new(End, GameInput.None)]);
    private Stage? stage;
    private Ride bike;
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

    public override Scene Draw(bool is3D, float aspect, float yaw) => Draw(is3D, aspect, yaw, 1);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (stage ??= new()).Draw(At(Max(0, Tick - (1 - blend)) / 60), aspect);
}

internal readonly record struct Ride(float T, float Seconds, Vector3 Rear, float Pitch, float Compression,
    float Fold, float Jaw, float Lane, bool Air, float Yaw, float Bank)
{
    public Matrix4x4 Axles => CreateRotationX(Bank) * CreateRotationZ(Pitch) * CreateRotationY(Yaw) * CreateTranslation(Rear);
    public Matrix4x4 Chassis => CreateTranslation(0, -Compression, 0) * Axles;
    public Vector3 Front => Vector3.Transform(new Vector3(Wheelbase, 0, 0), Axles);
    public Vector3 World(Vector3 v) => Vector3.Transform(v, Chassis);
    public Vector3 Tip(int side)
    {
        float hunt=S(.23f,.57f,Seconds), chase=S(.57f,1.13f,Seconds);
        float lunge=hunt-S(1.13f,2.74f,Seconds);
        var reach = V(8+1.26f*lunge+6.4f*chase,4.1f+.46f*lunge-2.62f*chase,
            side*(9.8f-Jaw*9.73f));
        return TrappedTip(T, side, reach);
    }
    public float BraceClearance
    {
        get
        {
            // Bound the rotating steel and the bike's tilted body in plan view.
            var d=Brace(T);
            float dx=Max(0,Max(Rear.X-.44f-d.X,d.X-Front.X-.47f));
            float dz=Max(0,Abs(d.Z-Lane)-.43f-1.54f*Abs(Sin(Bank))-1.96f*Abs(Sin(Yaw)));
            return Sqrt(dx*dx+dz*dz)-1.92f;
        }
    }
    // A conservative capsule encloses the rider, machine and rear overhang at the pincer plane.
    public float Clearance
    {
        get
        {
            var d = Tip(1);
            float dx = Max(Max(Rear.X - .38f - d.X, d.X - Front.X - .38f), 0);
            float dz = Max(d.Z - Abs(Lane) - .45f, 0);
            return Sqrt(dx * dx + dz * dz) - .23f;
        }
    }
}

internal static partial class Stunt
{
    public const int End = 4500;
    public const float Radius = .318f, Wheelbase = 1.445f, Gap = 26, Launch = 57;
    public const float Speed = 19.2f, Gravity = 9.81f, Rise = 2.7f, Up = Speed * .3f;
    public static readonly float Flight = (Up + Sqrt(Up * Up + 2 * Gravity * Rise)) / Gravity;
    public static readonly Vector3 Grip = new(1.102f, .634f, .331f), Peg = new(.412f, .074f, .202f);
    public static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    public static Vector3 V(float x, float y, float z) => new(x, y, z);
    public static float S(float lo, float hi, float x)
    {
        float u = Math.Clamp((x - lo) / (hi - lo), 0, 1);
        return u * u * (3 - 2 * u);
    }
    public static float Ramp(float x) => Rise * Pow(Math.Clamp(1 + x / 18, 0, 1), 2);
    // Integrate playback speed, including the two smooth speed transitions, before evaluating gravity.
    private static float EaseIntegral(float x)
    {
        float u = Math.Clamp(x, 0, 1);
        return u * u * u * (1 - u / 2) + Max(0, x - 1);
    }
    public static float Clock(float t)
    {
        float delta = t - Launch;
        return .18f * delta + .82f * (EaseIntegral(delta - 8.5f) - EaseIntegral(-delta));
    }
    // Extra approach travel integrates a 30.2 to 42.2 m/s run and an eight-second
    // braking arc. Its value and derivative vanish before the original jump.
    private static float Integral(float t, float width) => width * EaseIntegral(t / width);
    public static float DistanceAt(float t)
    {
        float extra = t >= 56 ? 0 : 11*(t-52) + 12*(Integral(t-3,14)-42) - 23*Integral(t-48,8);
        return Speed * Clock(t) + extra + 19*Integral(t-66,3);
    }
    public static float RoadSpeed(float t) => Speed + 11 + 12*S(3,17,t) - 23*S(48,56,t) + 19*S(66,69,t);

    public const float Roar=36.25f, Rip=48.4f, Punch=50.4f, Hit=52.55f;
    public static readonly Vector3 Buckle=V(16.2f,.12f,-4.16f), Mount=V(3,1.06f,4.1f), Impact=V(-78,.83f,-1.58f);
    private static readonly Vector3 Kick=(Impact-Mount)/(Hit-Punch)+Y*(.5f*Gravity*(Hit-Punch));
    public static float Pulse(float a,float b,float c,float d,float t)=>S(a,b,t)-S(c,d,t);
    public static float Bellow(float t)=>Pulse(Roar-.15f,Roar+.12f,Roar+.96f,Roar+1.83f,t)*(.9f+.1f*Sin((t-Roar)*18));
    public static float Recoil(float t,float at,float rate=5) =>
        t<at ? 0 : Sin((t-at)*17)*Exp(-rate*(t-at));

    public static Vector3 Brace(float t)
    {
        if(t<Punch)return Mount;
        float dt=t-Punch;
        if(t<Hit)return Mount+dt*Kick-Y*(.5f*Gravity*dt*dt);
        float age=t-Hit, a=Min(1,age/.93f);
        float y=age<.46f ? .5f*Gravity*age*(.46f-age)
            : age<.65f ? .5f*Gravity*(age-.46f)*(.65f-age) : 0;
        return Impact+V(-13.7f*a*(2-a),y,-.97f*a);
    }

    // A driven upstroke, a short blow with finite speed at contact, then
    // overtravel. The projectile separates on impact, with its own momentum.
    private static Vector3 Blow(float t,Vector3 ready,Vector3 start,Vector3 hit,Vector3 speed,
        float wind,float cock,float contact,float follow,float settle)
    {
        if(t<cock)return Vector3.Lerp(ready,start,S(wind,cock,t));
        if(t<contact)
        {
            float u=(t-cock)/(contact-cock);
            return Vector3.Lerp(start,hit,u*u*(3-2*u))-speed*((contact-cock)*u*u*(1-u));
        }
        float dt=t-contact;
        var end=hit+speed*(dt*Exp(-follow*dt));
        return Vector3.Lerp(end,ready,S(contact+.21f,settle,t));
    }
    public static Vector3 StrikeTip(Ride p,int k)
    {
        float t=p.T;
        float beat=t*1.83f+k;
        float alert=Pulse(31.6f,34.9f,35.73f,36.43f,t);
        float motion=1-S(53.89f,56.8f,t);
        float open=Pulse(36.05f,36.87f,37.43f,38.96f,t);
        var ready=p.Tip(k)+motion*V(2.71f*Sin(beat)-8.13f*alert-9*open,
            2.89f+2.03f*Cos(beat)-1.39f*alert+6*open,k*(1.95f*Sin(beat*.73f)+6.32f*open));
        var tip=k<0
            ? Blow(t,ready,V(18.57f,10.4f,-6.53f),Buckle,V(-11,-23,2.39f),45.42f,47.41f,Rip,17,51.38f)
            : Blow(t,ready,V(19.71f,2.44f,4.63f),Mount+.86f*X,V(-20.8f,-.83f,-1.55f),46.4f,49.13f,Punch,3.21f,53.94f);
        float hook=Clasp(k)/60f;
        float catchRail=S(hook-1.27f,hook,t);
        var grasp=Hook(k)+V(1,-15,k>0?-6:-21)*(1-catchRail)
            +V(2,8.8f,-3)*Sin(PI*catchRail);
        float free=HookRelease(t,k);
        return Vector3.Lerp(grasp,X*Approach(t)+tip,free)+Y*(13*Sin(PI*free));
    }
    // The forelegs hang from the front of the raised prothorax. Keep them
    // folded until the eye has acquired the next object.
    public const float Sickle=14.6f;
    public static float Guard(float t,int k)
    {
        float grab=HookRelease(t,k);
        float attack=k<0?Pulse(45.87f,47.55f,49.15f,51.45f,t):Pulse(46.49f,48.93f,51.05f,53.12f,t);
        return grab*(1-attack)*(1-S(54.37f,56.87f,t));
    }

    public static float Posture(float t)
    {
        float stoop=.39f*ChargeLean(t)+.61f*Pulse(47.22f,48.68f,50.56f,53.29f,t);
        return S(26.16f,29.89f,t)*(1-stoop)*(1-.96f*S(54.25f,58.1f,t)+.81f*S(63.4f,69,t));
    }

    public static Vector3 SkullCenter(Ride p)
    {
        float t=p.T;
        float intake=Pulse(35.11f,35.74f,35.83f,36.38f,t);
        float launch=Pulse(35.83f,36.49f,37.18f,38.7f,t);
        float cock=Pulse(47.07f,48.52f,49.23f,50.52f,t);
        float swing=Pulse(49.85f,50.61f,50.65f,52.85f,t);
        float shock=Recoil(t,Punch)+Recoil(t,Rip);
        float peer=Peer(t);
        float run=Running(t), pace=Stride(t);
        float thrust=Pulse(55.14f,58.81f,60.35f,63.91f,t);
        float pull=.44f*S(Clasp(1)/60f-.04f,26.02f,t)+.56f*S(Clasp(-1)/60f+.17f,27.47f,t);
        float turn=S(26.87f,29.59f,t);
        var climb=V(5*(1-turn),-30*(1-pull)+3.2f*Sin(PI*turn),(-25+5*pull)*(1-turn));
        var head=HeadImpulse(t)+climb+V(-1.32f*(1-peer*peer)*Pulse(29,30,53.9f,55.6f,t),-.73f*peer*peer,5.87f*peer)+X*Approach(t)+Posture(t)*V(1.36f,17.3f,0)
            +Stagger(t-.047f)*V(5.05f,-8.49f,0)-Z*4.13f*BraceRoll(t-.08f)+Jolt(t)
            -Y*(CompressionAt(t-.067f)*.81f+1.75f*Pulse(29.07f,29.88f,29.94f,31.11f,t))+
            run*V(-1.57f-.58f*Sin(2*pace),-.72f+.31f*Cos(2*pace-.31f),1.49f*Sin(pace-.82f))
            +V(-5.2f*ChargeLean(t)+3.52f*thrust,-3.71f*thrust,0)
            +V(-.5f+2.1f*intake-5.1f*launch+1.51f*cock-7.34f*swing-2.15f*p.Jaw+1.18f*Sin(t*1.61f),
            16+1.04f*Sin(t*1.88f)-1.09f*intake-3.71f*launch+.52f*cock-2.83f*swing+shock-3.72f*p.Jaw,
            -2.78f*cock+2.7f*swing);
        if(t<=Engulf)return head;
        var body=Resistance(t);
        float tuck=Pulse(Engulf,61.91f,62.31f,63.34f,t);
        var neck=Unit(V(-1,-.25f*tuck,.14f*tuck));
        var braced=Vector3.Transform(V(-4.9f,.92f,0)+12.8f*neck,body);
        return Vector3.Lerp(head,braced,S(Engulf,61.96f,t));
    }

    // Signed offsets from the centre stripe, measured at the rear hub.
    private static readonly (float Time, float Z)[] Line =
    [
        (0,-.36f), (2.75f,.45f), (4.45f,-.55f), (6.96f,1.06f), (8.95f,-.38f),
        (12.55f,.59f), (14.82f,1.2f), (17.14f,-1.95f), (19.54f,1.83f), (21.73f,-1.08f),
        (24.23f,1.8f), (26.75f,-.4f), (34,.58f), (39.4f,-1.69f), (41.65f,1.91f),
        (44.18f,-2.14f), (47.09f,2.18f), (48.92f,1.48f), (51.09f,-1.04f), (53.01f,2.04f), (55,0),
        (67,0), (69.9f,1.28f), (72.3f,-.86f), (75,0)
    ];
    // A seventh-degree Bezier arc shares position, speed, acceleration and jerk
    // with its neighbours. The lean follows lateral acceleration, so the bike
    // holds a bank through a reversal instead of standing up at each lane mark.
    private static (float Rate, float Accel) Knot(int i)
    {
        if (i <= 0 || i >= Line.Length-1) return default;
        var a = Line[i-1]; var b = Line[i]; var c = Line[i+1];
        float l = b.Time - a.Time, r = c.Time - b.Time;
        float incoming = (b.Z - a.Z)/l, outgoing = (c.Z - b.Z)/r;
        if (incoming*outgoing > 0) return (2*incoming*outgoing/(incoming+outgoing), 0);
        float scale = Min(Abs(incoming)/l, Abs(outgoing)/r);
        return (0, CopySign(Min(3.55f, 4.55f*scale),outgoing));
    }

    private static (float Lane, float Yaw, float Bank) Steer(float t)
    {
        for (int i = 1; i < Line.Length; i++)
        {
            var a = Line[i-1]; var b = Line[i];
            if (t > b.Time) continue;
            if (a.Z == b.Z) return (a.Z,0,0);
            float width = b.Time-a.Time, u = Math.Clamp((t-a.Time)/width,0,1);
            var l = Knot(i-1); var r = Knot(i);
            float vl = l.Rate*width/7, vr = r.Rate*width/7;
            float al = l.Accel*width*width/42, ar = r.Accel*width*width/42;
            Span<float> p = stackalloc float[8]
            {
                a.Z, a.Z+vl, a.Z+2*vl+al, a.Z+3*(vl+al),
                b.Z-3*(vr-ar), b.Z-2*vr+ar, b.Z-vr, b.Z
            };
            // De Casteljau gives the derivatives from the final two rows.
            for (int n=7;n>2;n--)
                for (int j=0;j<n;j++) p[j] = float.Lerp(p[j],p[j+1],u);
            float left = float.Lerp(p[0],p[1],u), right = float.Lerp(p[1],p[2],u);
            float velocity = 7*(right-left)/width;
            float acceleration = 42*(p[0]-2*p[1]+p[2])/(width*width);
            return (float.Lerp(left,right,u), -Atan(velocity/RoadSpeed(t)), .92f*Atan(acceleration/Gravity));
        }
        return default;
    }

    // Rounded absolute value avoids a sharp nod as the roll crosses zero.
    public static float Load(float bank) => Sqrt(bank*bank+.0036f)-.06f;
    public static Ride At(float t)
    {
        float s = Clock(t), x = DistanceAt(t);
        var (lane, yaw, bank) = Steer(t);
        float elapsed = s - Flight;
        bool air = s >= 0 && elapsed < 0;
        float height = s < 0 ? Ramp(x) : air ? Rise + Up * s - Gravity * s * s * .5f : 0;
        float pitch = s < 0 ? Atan(.3f * Math.Clamp(1 + x / 18, 0, 1))
            : air ? Atan(.3f) * (1 - S(0, Flight, s)) : 0;
        // The rider throws the tail across the gap, counters with the bars,
        // then squares both wheels to the deck ahead of the compression.
        float whip=Pulse(.02f,.53f,.57f,1.31f,s);
        float counter=Pulse(.73f,1.13f,1.15f,1.48f,s);
        yaw+=.54f*whip-.127f*counter;
        bank+=-.52f*whip+.14f*counter;
        pitch+=.12f*Pulse(0,.37f,.39f,.87f,s)-.143f*Pulse(.51f,.97f,1.03f,1.51f,s);
        // Underdamped fork response to the vertical impact impulse. The hubs stay on the road.
        float fork = elapsed < 0 ? 0 : .154f * Sin(18 * elapsed) * Exp(-7.6f * elapsed);
        float road = 1-S(53,55,t)+S(67,68,t);
        fork += road*(.008f+.0021f*Sin(14.3f*t)+.0012f*Sin(22*t)+.015f*Load(bank));
        if(!air)height -= .20f*(1-Cos(bank));
        float close = S(.353f, .556f, s) * (1 - S(.58f, 1.22f, s));
        return new(t, s, new(x, height + Radius, lane), pitch, fork, S(24.94f, 30, t), close, lane, air, yaw, bank);
    }
}

internal readonly record struct Camera(Vector3 Eye, Vector3 Target, float Degrees, int Cut)
{
    public static Camera For(Ride p)
    {
        float t = p.T;
        Camera Track(Vector3 eye, Vector3 target, float degrees, int cut) =>
            new(p.Rear + eye + V(.008f*Sin(5.4f*t),.004f*Sin(9*t)+.0015f*Sin(18*t),-.11f*p.Bank),
                p.Rear + target + V(0,.002f*Cos(8*t),p.Bank*(cut == 1 ? .89f : cut == 0 ? .23f : .47f) - p.Yaw*target.X*.55f), degrees, cut);
        if (t < 5) return Track(V(-.79f - .6f * t, .12f + .09f * t, .43f + .26f * t), V(.08f, .105f + .079f*(1-S(.05f,1.28f,t)), 0), 37, 0);
        if (t < 10) return Track(V(1.77f + .34f * (t - 5), 1.01f, 1.06f), V(.97f, .814f, 0), 33, 1);
        if (t < 15) return Track(V(-.68f + .74f * (t - 10), .14f, 2.65f), V(.72f, .4f, 0), 38, 2);
        if (t < 22) return Track(V(-3.48f, .76f + (t - 15) * .185f, .76f - .23f * (t - 15)), V(2.83f, .845f, 0), 56, 3);
        if (t < 24.5f) return Track(V(-16, 10 + (t - 22) * 2.77f, 18.2f), V(5, 1.76f + (t-22)*1.53f, 0), 55, 4);
        if(t<27.43f)
        {
            float u=S(24.37f,27.91f,t), bump=Recoil(t,Clasp(1)/60f)+Recoil(t,Clasp(-1)/60f);
            var eye=V(129+10*u,-10+18*u+.43f*bump,-60+u);
            return new(eye,V(161+3*u,-9+19*u,-19-2*u),65+u,5);
        }
        if(t<29.57f)
        {
            float u=S(27.14f,29.96f,t);
            return new(V(152-17*u,33+5*u,-63+4*u),V(166-8*u,7+10*u,-12+10*u),59,15);
        }
        if(t<30.3f)
        {
            float u=S(28.84f,30.8f,t);
            return new(V(104+6*u,23+4*u,-10+14*u),V(145,25+2*u,0),52,20);
        }
        if(t<35.69f)
        {
            // A continuous crane from the open launcher into the lead
            // rocket's wake. Cross cable height before leaving the lane.
            float turn=S(30.45f,31.86f,t), lift=S(31.56f,32.08f,t);
            float chase=S(31.59f,32.42f,t), arc=S(32.50f,32.976f,t);
            var chaseEye=p.Rear+V(.12f-6.64f*turn,1.11f+2.93f*turn+18*lift,3.21f-2.15f*turn);
            var chaseAim=p.Rear+V(1.22f+3.32f*turn*turn,.49f+1.57f*turn*turn+19.8f*lift,.11f);
            float f=FlightFraction(0,t);
            var muzzle=At(Ignition[0]/60f).Rear+V(1.4f,.51f,.54f);
            var lead=Vector3.Lerp(muzzle,Stage.AimPoint(0),Progress(f))+PlumeArc(0,f);
            var pursuit=Vector3.Lerp(chaseEye,lead+V(-83,10,21),chase);
            var track=Vector3.Lerp(chaseAim,lead+V(-20,-5-3*f,-8),S(31.64f,32.18f,t));
            track+=Y*(.17f*Vector3.Distance(pursuit,track)*Pulse(31.5f,31.81f,32.1f,32.44f,t));
            // Circle the same way as the fan of impacts, from right to left.
            float u=S(32.46f,35.37f,t);
            float angle=1.24f-2.61f*u;
            float shake=Jolt(t).Z;
            float fall=S(34.16f,35.43f,t);
            float radius=52+9*fall;
            var centre=V(151+7.52f*u,21.6f-5.13f*fall,0);
            var orbit=centre+V(-radius*Cos(angle),12.21f-11*u+.27f*shake,radius*Sin(angle));
            return new(Vector3.Lerp(pursuit,orbit,arc),Vector3.Lerp(track,centre+V(0,.13f*shake,.19f*shake),arc),
                42+17*turn+9*Pulse(31.45f,31.81f,32.02f,32.44f,t)-9*arc,8);
        }
        if(t<37.9f)
        {
            float rush=S(34.51f,36.19f,t), recoil=S(36.19f,37.18f,t), slide=S(37,40,t);
            float kick=Recoil(t,Roar,2.6f);
            return new(V(102+5*rush-7*recoil-7*slide-1.52f*kick,23-2*rush-6*recoil,
                16-14*rush-13*recoil+.25f*kick),V(144,26.5f+1.3f*rush-3.6f*slide,0),
                48-4*rush+8*recoil,6);
        }
        if(t<40.35f)
        {
            float u=S(37.63f,40.73f,t), hit=Recoil(t,Footfall(2,0)/60f);
            var at=X*Approach(t);
            return new(at+V(-20+28*u,12.1f-2.8f*u+.31f*hit,57-6*u),at+V(13+2*u,16.1f,0),52+u,16);
        }
        if(t<42.29f)
        {
            float u=S(40.08f,42.64f,t), hit=Recoil(t,Footfall(0,2)/60f);
            var at=X*Approach(t);
            return new(at+V(-41+22*u,7.8f-2.87f*u+.24f*hit,-42+3.5f*u),at+V(10,14.16f-2.1f*u,0),57+5*u,17);
        }
        if(t<47.86f)
        {
            float first=Pulse(42.77f,44.29f,44.51f,45.69f,t);
            float next=Pulse(45.75f,47,47.27f,48.12f,t);
            float shake=Recoil(t,Drum.LandAt,9)+Recoil(t,Shield.LandAt,9);
            float pan=first-next;
            return Track(V(-4.01f-.83f*first-.19f*next,1.37f+first*.53f+.51f*next-.24f*shake,1.15f*pan),
                V(9.55f,2.36f+.16f*shake,2.52f*pan),54+5*first+4*next,7);
        }
        if(t<49.18f)
        {
            float u=S(47.8f,49.25f,t), hit=Recoil(t,Rip,5);
            return new(V(-18+6.1f*u,11.9f-4.27f*u-.32f*hit,1.1f-4.8f*u),
                Buckle+V(-4.5f*u,7.74f+.5f*hit,4),54+3*u,13);
        }
        if(t<50.98f)
        {
            float u=S(49.18f,50.39f,t), hit=Recoil(t,Punch,5);
            float follow=S(Punch,51,t);
            return new(V(-19+6*u-19*follow,10.4f-4.68f*u+.24f*hit+2.67f*follow,-3.91f+4.67f*u),
                V(11-5.21f*u-19*follow,6.4f-2.47f*u+.68f*hit,4),53+5*u-9*follow,14);
        }
        if (t < 53.05f)
        {
            float u=S(51.2f,52.54f,t)-S(52.88f,54.8f,t);
            float aim=S(51.69f,52.63f,t);
            float shake=t<Hit?0:Exp(-8*(t-Hit))*Sin(63*(t-Hit));
            return Track(V(-3.72f-u,1.03f+1.29f*u-.11f*shake,1.28f-2.47f*u),
                V(10,3.43f-2.55f*aim+.16f*shake,-2.37f*u),56+5*u,9);
        }
        if(t<54.09f)
        {
            float u=S(52.91f,54.37f,t);
            return Track(V(-4.2f-.73f*u,.83f+.22f*u,2.62f-.84f*u),V(10,3.46f+.71f*u,-.98f),51+3*u,22);
        }
        if(t<55.61f)
        {
            float u=S(53.84f,55.91f,t);
            return new(V(-37+17*u,22-9*u,52-12*u),V(-17+11*u,17.4f-3.53f*u,0),53+4*u,23);
        }
        if (t < 66.8f)
        {
            // Follow the charge off the tail. The pincers cross our line of
            // sight, then the camera backs through the shock front before
            // diving under the motorcycle for the suspension rebound.
            float swingOut=S(56.14f,60.39f,t), crane=S(58.51f,59.82f,t)-S(60.09f,61.74f,t);
            float pinch=Pulse(57.76f,59.71f,60.49f,61.58f,t);
            float reveal=S(60.15f,61.56f,t), dive=S(64.69f,65.54f,t);
            float settle=S(64.51f,66.8f,t), blast=Recoil(t,WaveTime+.16f,4.27f);
            float grip=Recoil(t,Snare,5), rebound=Recoil(t,65.54f,4.4f);
            float angle=.33f+1.96f*swingOut;
            float r=4.51f-1.47f*Pulse(56.89f,58.28f,58.39f,59.73f,t);
            var close=V(.52f-Cos(angle)*r,1.13f-.45f*Sin(PI*swingOut)+3.48f*crane+.15f*grip,Sin(angle)*r);
            var aim=V(.89f-1.41f*pinch,.60f-.35f*crane+.07f*grip,-.24f*pinch);
            // Keep the motorcycle on the right of the growing horizon.
            // Arc back toward the empty bridge after the last glint.
            float arc=S(64.02f,65.27f,t);
            float track=Pulse(60.81f,62.01f,64.13f,64.99f,t);
            var wide=V(2.67f+3.03f*arc,2.75f-1.45f*arc+.48f*blast,7.46f-4.08f*arc);
            var wideAim=V(-5.27f-.65f*arc,2.49f-.76f*arc+.43f*blast,-.84f*track);
            // Slip past the first lamp on the landing side of the break.
            float tuck=Pulse(63.48f,64.21f,64.52f,65.07f,t);
            wide+=V(-1.82f,-.51f,-1.84f)*tuck;
            wideAim+=V(1.94f,-.93f,0)*tuck;
            float shiver=Recoil(t,Consumed+.04f,6.5f);
            wide+=V(.16f*shiver,.11f*shiver,.12f*shiver);
            var low=V(3.61f-1.89f*settle,-.39f+.92f*settle-.14f*rebound,2.12f+1.19f*settle);
            var eye=Vector3.Lerp(Vector3.Lerp(close,wide,reveal),low,dive);
            var focus=Vector3.Lerp(Vector3.Lerp(aim,wideAim,reveal),V(.61f,.39f,.02f),dive);
            // Reframe in bridge coordinates while the charge pulls the
            // machine off the piers. Return to the moving bike for the pulse.
            float craneOut=S(60.12f,61.31f,t), returnIn=S(63.04f,63.97f,t);
            float drift=S(60.79f,63.97f,t), sweep=craneOut*(1-returnIn);
            eye=Vector3.Lerp(eye,V(-9+26*drift,19+11*drift,48.5f+10*drift)-p.Rear,sweep);
            focus=Vector3.Lerp(focus,V(14+6*drift-4*S(62.85f,63.48f,t),14.03f-3.5f*S(62.79f,63.34f,t),0)-p.Rear,sweep);
            float shock=Recoil(t,Unseat/60f,10)+.77f*Recoil(t,FarHind/60f,11)+1.43f*Recoil(t,LastHind/60f,8);
            eye+=V(.12f,.33f,-.15f)*shock;
            focus+=V(-.08f,-.27f,0)*shock;
            // Clear the near pier before swinging out around the first leg.
            eye+=V(-3.14f,2.8f,0)*Pulse(60.13f,60.43f,60.46f,60.98f,t);
            float rack=Pulse(56.52f,57.62f,58.29f,59.38f,t);
            float kick=Recoil(t,Eject,7);
            float eject=S(57.92f,58.84f,t);
            eye=Vector3.Lerp(eye,V(-.36f+.63f*eject,.93f+.056f*kick,2.42f+.44f*eject),rack);
            focus=Vector3.Lerp(focus,V(.32f-.61f*eject,.514f-.136f*eject-.026f*kick,-.074f),rack);
            float fov=51-6*pinch+7*reveal-13*dive-3.4f*track+2*settle+2.4f*blast-8.9f*rack+.96f*kick;
            fov+=13.8f*Pulse(63.65f,64.22f,64.76f,65.32f,t);
            return new(p.Rear+eye,p.Rear+focus,fov,10);
        }
        if (t < 71) return Track(V(3.5f, .24f, -1.3f - (t - 66.8f) * .54f), V(.41f, .39f, 0), 40, 11);
        float rise = S(71,75,t);
        // Clear the lamp heads before swinging out over the lower street.
        float swing = S(72.67f,75,t);
        return Track(V(-4 - 21*rise, 1.12f + 10.4f*rise, -1 - 9.6f*swing),
            V(6+19*rise, 1+6.88f*rise, 2.6f*rise), 46+13*rise, 12);
    }
}
