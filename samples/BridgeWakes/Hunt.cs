using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal static partial class Stunt
{
    // At full extension each foot covers 24 m in 1.5 seconds. The
    // body moves continuously, but each foot only advances during swing.
    public const float Runway = 144;
    public static float Approach(float t) => Runway-16*(EaseIntegral(t-37.5f)-EaseIntegral(t-46.5f));
    public static float Running(float t) => Pulse(37.5f,38.5f,46.5f,47.5f,t);
    public static float Stride(float t) => Tau*(t-38.75f)/1.5f;
    // Front foot feels for the next rail. Its trailing foot leaves shortly
    // after it. Half a cycle later the same wave travels down the other side.
    public static int Footfall(int leg,int cycle) => 2315+90*cycle+45*(leg/2)+15*(leg%2);
    public static int Clasp(int side)=>side>0?1509:1551;
    public static int Board(int leg)=>leg switch {2=>1665,3=>1701,0=>1744,_=>1785};
    public static Vector3 Hook(int side)=>V(Runway+(side>0?-3:-15),3.29f,side>0?-8.33f:-9.6f);
    public static float HookRelease(float t,int side)=>S(side>0?27.17f:28.61f,side>0?29.35f:30.13f,t);
    public static float Crossing(float t)=>S(27.11f,29.69f,t);
    // The inner pair already have their hooks on the two maintenance
    // brackets. The outer pair take those same footholds as each clears.
    public static int Regrip(int leg)=>leg==0?1597:1644;
    public static Vector3 Foothold(int leg)=>leg%2==0 ?
        V(Runway+11,-6.5f,-14.8f) : V(Runway+38,-10.7f,-14.8f);
    public static Vector3 StepBeam(int leg)=>Foothold(leg)+V(leg==0?-5.03f:5.03f,-2.83f,0);
    public static float PushOff(int leg)=>leg switch
    {
        2=>Clasp(-1)/60f-.13f, 3=>Regrip(0)/60f+.04f,
        0=>Board(2)/60f+.11f, _=>Board(3)/60f+.06f
    };
    private static float Transfer(float t,int leg)
    {
        float dt=t-Board(leg)/60f;
        return S(0,.123f,dt)-S(.151f,.53f,dt);
    }
    public static Vector3 Climb(float t)
    {
        // The claw closes before the first pull. The rear haunch drops
        // under load, then the next planted foot can push against the rail.
        if(t>=31.03f)return Vector3.Zero;
        float grip=Clasp(1)/60f, second=Clasp(-1)/60f;
        float pull=S(grip+.07f,second+.15f,t);
        float drive=S(second+.24f,Regrip(0)/60f+.29f,t);
        float rear=S(Regrip(0)/60f+.21f,Regrip(1)/60f+.11f,t);
        float heave=S(Board(2)/60f+.03f,Board(3)/60f+.2f,t);
        float over=S(Board(3)/60f+.09f,Board(0)/60f+.35f,t);
        float sway=.72f*Transfer(t,2)+Transfer(t,3)+.53f*Transfer(t,0)+.78f*Transfer(t,1);
        float lean=Pulse(grip,second,second+.24f,26.96f,t);
        return V(3*(1-over)+2.34f*lean-2.51f*Pulse(26.2f,27.1f,27.37f,28.61f,t)
            +2.17f*Pulse(27.54f,28.14f,28.45f,29.73f,t),
            -35.4f+7.5f*pull+13.62f*drive+3.51f*rear+6.9f*heave+3.87f*over
            -1.23f*lean-1.18f*sway-1.58f*Pulse(28.7f,29.83f,30.1f,31.03f,t),
            -27.8f+3*pull+2.1f*drive+1.91f*rear+10.8f*heave+9.99f*over
            +.78f*(Transfer(t,2)-Transfer(t,1)));
    }

    // Flexion travels down the eight abdominal joints. The closed covers
    // stay rigid at the hinges and lift clear of the bending tip.
    public static float HaunchPitch(float t)=>-.19f*Pulse(25.11f,25.68f,25.77f,26.31f,t)
        -.20f*Pulse(26.13f,26.83f,26.98f,27.59f,t)-.16f*Pulse(27.42f,27.9f,27.99f,28.49f,t)
        +.102f*Pulse(28.31f,28.79f,29.02f,29.72f,t)-.073f*Transfer(t-.06f,1);
    public static float Trail(float t)=>.16f*Pulse(25.08f,25.8f,26.05f,26.88f,t)
        +.36f*Pulse(27.01f,28.43f,28.51f,29.58f,t)-.105f*Pulse(29.1f,29.71f,29.8f,30.29f,t);
    public static float HoistRoll(float t)=>.19f*Pulse(25.23f,26.02f,26.15f,26.81f,t)
        -.15f*Pulse(26.54f,27.34f,27.48f,28.09f,t)+.146f*Pulse(27.74f,28.21f,28.31f,28.83f,t)
        -.108f*Pulse(28.27f,28.8f,28.95f,29.48f,t)+.062f*(Transfer(t,0)-Transfer(t,1));

    private static float StepFlex(float t,int leg)
    {
        float dt=t-Regrip(leg)/60f;
        return .056f*Recoil(dt,0,5)*(1-S(.48f,.84f,dt));
    }
    public static float StepBend(float t,int leg)
    {
        float dt=t-PushOff(leg);
        return StepFlex(t,leg)+.47f*S(0,.45f,dt)+.18f*Recoil(dt,0,2.4f);
    }

    private static Vector3 BoardingFoot(float t,int leg)
    {
        var shoe=Foothold(leg);
        if(leg<2)
        {
            float into=Regrip(leg)/60f;
            // The steel gives under the new foot. Follow its point of
            // contact 6.5 m from the collar until the vibration dies out.
            float flex=StepFlex(t,leg);
            shoe+=6.5f*V(0,-Sin(flex),1-Cos(flex));
            float seek=S(into-1.32f,into,t);
            var trailing=leg==0?V(146,-22.8f,-32.2f):V(189,-29.2f,-32.1f);
            return Vector3.Lerp(trailing,shoe,seek)
                +V(leg==0?-3:3,6.4f,-1.2f)*Sin(PI*seek)
                +(1-seek)*V(2.7f*Sin(3*t+leg),3.1f*Cos(3*t+leg),1.76f*Sin(4*t));
        }
        return shoe;
    }

    public static Vector3 Paw(float t,int leg)
    {
        int side=leg<2?-1:1;
        bool front=leg%2==0;
        // The track damage table also samples Paw during static initialization.
        var rest=Seat(leg)+Runway*Vector3.UnitX;
        if(t<30)
        {
            float release=PushOff(leg), touch=Board(leg)/60f;
            if(t<=release)return BoardingFoot(t,leg);
            float u=(t-release)/(touch-release);
            // First retract away from the bracket. Cross the deck only
            // after clearing the parapet. Spend the last beat setting down.
            float peel=Pulse(0,.21f,.28f,.7f,u);
            float reach=S(.28f,.93f,u);
            float height=(front?12.64f:14.41f)+(side<0?-3.4f:0);
            var start=Foothold(leg);
            return V(float.Lerp(start.X,rest.X,reach)+(front?-2.9f:2.9f)*peel,
                float.Lerp(start.Y,height,S(0,.52f,u))-(height-rest.Y)*S(.63f,1,u),
                float.Lerp(start.Z,rest.Z,reach)-3.71f*peel);
        }
        for(int j=0;j<6;j++)
        {
            // A bent tarsus peels off, reaches outboard, then drops quickly
            // onto the next rib. Once planted its world position stays fixed.
            float u=Math.Clamp((t*60-Footfall(leg,j)+44)/44,0,1);
            float lift=Pulse(0,.32f,.59f,1,u);
            rest+=V(-24*S(.06f,.92f,u),lift*(front?5.34f:4.17f),
                side*lift*(front?3.74f:2.27f));
        }
        return rest+Setback(t,leg);
    }

    // Two overloaded hangers tear ahead of the running legs. Gravity
    // sets the fall from the gantry, then the damaged fixtures skid.
    public readonly record struct Fixture(string Id,int Side,int Shock,int Release,int Ground,int Pass,
        Vector3 Base,Vector3 Hit,float Radius,float Skid)
    {
        public float FallsAt => Release/60f;
        public float LandAt => Ground/60f;
        private float FlightTime => LandAt-FallsAt;
        public Vector3 Velocity => (Hit-Base)/FlightTime+.5f*Gravity*FlightTime*Y;
        public Vector3 Position(float t)
        {
            if(t<=FallsAt)return Base;
            float elapsed=t-FallsAt;
            if(t<LandAt)return Base+Velocity*elapsed-Y*(.5f*Gravity*elapsed*elapsed);
            float age=t-LandAt;
            float u=Min(1,age/.94f);
            float bounce=age<.43f ? age*(.43f-age) : age<.65f ? (age-.43f)*(.65f-age) : 0;
            return Hit+V(-Skid*u*(2-u),.5f*Gravity*bounce,Side*.47f*u);
        }
        public float Clearance(Ride p)
        {
            var d=Position(p.T);
            float dx=Max(0,Max(p.Rear.X-.44f-d.X,d.X-p.Front.X-.47f));
            float dz=Max(0,Abs(d.Z-p.Lane)-.43f-1.54f*Abs(Sin(p.Bank))-1.96f*Abs(Sin(p.Yaw)));
            return Sqrt(dx*dx+dz*dz)-Radius;
        }
        // The front of the buckle follows the suspension line from the
        // loaded rail to the broken hanger. End it just above the fixture.
        public float Delay(float x)
        {
            float source=Side>0?127.84f:79.84f;
            return float.Lerp(Shock/60f,FallsAt,Math.Clamp((source-x)/(source-Base.X),0,1));
        }
    }
    public static readonly Fixture Drum=new("drum",1,Footfall(2,0),2577,2648,2667,
        V(-400.64f,8.01f,2.01f),V(-404.71f,1.09f,.62f),1.26f,2.36f);
    public static readonly Fixture Shield=new("deflector",-1,Footfall(0,2),2735,2810,2830,
        V(-285.46f,8.55f,-2.86f),V(-289.46f,.90f,-.81f),1.58f,1.89f);
    public static readonly Fixture[] Hangers=[Drum,Shield];
}

internal sealed partial class Stage
{
    private readonly Rig drum, deflector, outriggers, edges;
    private readonly ParticleEmitter[] pursuit;
    private static Model DrumMesh()
    {
        var m=new Model();
        m.Tube(Alloy,Gun,-.47f*X,.47f*X,.86f,32);
        for(int j=0;j<8;j++)
        {
            float d=-.36f+j*.102f;
            m.Sleeve(Steel,j==4?Copper:Iron,Vector3.Zero,X,d,.878f,d+.081f,.896f,0,1,32);
        }
        foreach(int s in Sides)
        {
            var n=s*X;
            m.Tube(Plate,Slate,n*.397f,n*.493f,1.09f,32);
            m.Tube(Alloy,Dark,n*.494f,n*.525f,.89f,32);
            m.Tube(Chitin,Copper,n*.52f,n*.58f,.31f,12);
            m.Tube(Amber,Brass,n*.583f,n*.59f,.207f,12);
            for(int j=0;j<16;j++)
            {
                float a=j*PI/8;
                var r=Cos(a)*Y+Sin(a)*Z;
                var v=Vector3.Cross(r,X);
                m.Beam(Plate,j%2==0?Copper:Iron,n*.523f+r*.325f,n*.523f+r*.86f+v*.21f,.095f,.082f);
                m.Beam(j%4==0?Ice:Amber,Ivory,n*.52f+r*.977f-v*.161f,n*.52f+r*.977f+v*.161f,.079f,.072f);
                m.Tube(Steel,Edge,n*.54f+r*.783f,n*.589f+r*.783f,.051f,6);
            }
        }
        return m;
    }

    private static Model Deflector()
    {
        var m=new Model();
        m.Box(Chitin,Gun,Vector3.Zero,V(.36f,1.49f,2.38f));
        foreach(int k in Sides)
        {
            float x=.22f*k;
            m.Beam(Steel,Iron,V(x,-.75f,-1.22f),V(x,-.75f,1.22f),.26f,.19f);
            m.Beam(Plate,Edge,V(x,.71f,-1.22f),V(x,.71f,1.22f),.17f,.22f);
            for(int i=0;i<3;i++)
            {
                float z=-.81f+i*.73f;
                foreach(int s in Sides)
                {
                    m.Beam(Enamel,Fire,V(x,.53f*s,z-.21f),V(x,0,z+.16f),.12f,.37f);
                    m.Beam(Pink,Ivory,V(x*1.39f,.52f*s,z-.21f),V(x*1.39f,0,z+.16f),.065f,.13f);
                }
            }
            for(int j=-3;j<=3;j++)m.Tube(Alloy,Iron,V(x,.48f,k*j*.316f),V(k*.39f,.48f,k*j*.316f),.078f,6);
        }
        return m;
    }

    // A pair of reinforced tracks runs outside the road deck. The front and
    // rear feet finish on the original bearing towers at x=13 and x=36.
    private static Model ShoulderTrack()
    {
        var m=new Model();
        for(int j=1;j<7;j++)
        {
            float x=38+24*j;
            m.Box(Plate,Iron,V(x,2.61f,0),V(23.98f,.36f,2.31f));
            m.Box(Alloy,Gun,V(x,1.72f,0),V(24,2.36f,1.23f));
            m.Tube(Chitin,Blacksteel,V(x,0,0),V(x,-22,0),1.62f,10);
            // The inner rail stays attached to the spine. The outer
            // diagonal bracing is fitted in sections by Damage().
            for(int k=-1;k<=1;k+=2)
            {
                var v=.97f*k*Z;
                m.Beam(Chitin,Oxide,V(x-12,-1,0)+v,V(x+12,-1,0)+v,.52f,.52f);
                for(int b=0;b<6;b++)
                {
                    var p=V(x-12+4*b,2.78f,0)+v;
                    m.Beam(Chitin,Iron,p,p+V(2,-3.76f,0),.39f,.47f);
                    m.Beam(Chitin,Iron,p+X*4,p+V(2,-3.76f,0),.39f,.47f);
                    m.Beam(b%3==0?Amber:Plasma,Ivory,p+Z*k*.44f,p+Z*k*.44f+X*2.94f,.07f,.068f);
                }
            }
        }
        return m;
    }
    // A braced ledge on each existing west-side pier, wide enough for
    // the two successive talons. Coordinates are relative to the shoe.
    private static Model PierStep(bool front)
    {
        var m=new Model();
        int k=front?1:-1;
        float reach=front?7.03f:6.03f;
        var pier=V(k*reach,0,6.5f);
        m.Box(Plate,Gun,V(0,-.34f,0),V(5.3f,.68f,5.08f));
        m.Box(Alloy,Iron,pier,V(3.52f,2.3f,3.54f));
        foreach(int side in Sides)
        {
            var toe=V(side*1.91f,-.64f,.03f);
            var basePin=pier+V(side*.7f,-.44f,0);
            m.Beam(Plate,Iron,basePin,toe,.65f,1.03f);
            m.Beam(Alloy,Copper,basePin-Y*6.05f,toe-Z*1.76f,.64f,.6f);
            m.Beam(Chitin,Iron,basePin-Y*5.9f,basePin,.58f,.58f);
            m.Beam(Plate,Iron,toe+2.42f*Z,toe-2.42f*Z,.47f,.78f);
            m.Box(Enamel,Fire,V(2.55f*side,-.4f,0),V(.27f,.95f,5.2f));
            m.Box(Amber,Brass,V(2.61f*side,-.38f,-2.61f),V(.21f,.14f,.13f));
        }
        for(int i=0;i<7;i++)
            m.Box(i%2==0?Enamel:Steel,i%2==0?Fire:Iron,V(i*.72f-2.16f,-.4f,-2.56f),V(.68f,.64f,.12f));
        return m;
    }
    private readonly Rig[] ledges;
    private void ClimbSupports(float t)
    {
        for(int i=0;i<2;i++){
            float bend=StepBend(t,i);
            // Bend over the collar after the last foot has left the step.
            var pivot=V(i==0?7.03f:-6.03f,0,6.5f);
            ledges[i].Put(CreateTranslation(-pivot)*CreateRotationX(-bend)
                *CreateTranslation(pivot+StepBeam(i)-X*origin));
            ledges[i].Draw(scene);
        }
    }
    private static Model HotEdge()
    {
        var m=new Model();
        foreach(int k in Sides)
        {
            m.Beam(Amber,Ivory,V(12,-.97f,k*.77f),V(17.22f,-.45f,k*.28f),.078f,.098f);
            m.Beam(Lantern,Brass,V(17.22f,-.45f,k*.28f),V(19.55f,-.041f,k*.01f),.087f,.079f);
        }
        return m;
    }

    private static ParticleEmitter[] Footprints()
    {
        var trail=new List<ParticleEmitter>();
        foreach(var m in Hangers)
        {
            trail.Add(Burst(m.FallsAt,m.Base));
            trail.Add(Burst(m.LandAt,m.Hit-Y*.72f));
            trail.Add(Pulverize(m.LandAt,m.Hit-Y*.61f,true));
        }
        foreach(var contact in Contacts.Concat(Handovers))
        {
            float when=contact.Tick/60f;
            var where=contact.Point;
            if(contact.Blade)trail.Add(Pulverize(when,where,false));
            trail.Add(new(new ParticleEffect
            {
                Capacity=280,Bursts=[new(0,215), new(.09f,62)],Shape=ParticleShape.Box,
                ShapeSize=V(1.49f,.28f,.66f),Speed=new(5,24),Direction=Unit(V(-.31f,.33f,contact.Side)),
                Spread=1.72f,Lifetime=new(.24f,1.39f),Size=new(.045f,.185f),Stretch=.036f,
                StartColor=V(18,7.9f,1.36f),EndColor=V(.93f,.097f,.016f),Gravity=-15*Y,Drag=1.23f
            },(uint)(contact.Tick+873),where+Z*contact.Side*1.49f,when));
            trail.Add(new(new ParticleEffect
            {
                Capacity=190,Bursts=[new(0,154)],Shape=ParticleShape.Box,ShapeSize=V(1.8f,.23f,1.47f),
                Direction=Y,Spread=1.44f,Speed=new(3,16),Lifetime=new(.18f,.91f),Size=new(.13f,.5f),
                StartColor=V(.73f,.84f,.95f),EndColor=V(.24f,.41f,.58f),Look=ParticleLook.Lit,
                Opacity=new(.54f,.32f,.11f,0),SizeCurve=new(.54f,1.1f,1.81f,2.19f),Stretch=.041f,Drag=1.31f
            },(uint)contact.Tick,where,when));
        }
        return trail.ToArray();
    }

    private void Chase(Ride p)
    {
        float t=p.T;
        for(int j=0;j<2;j++)
        {
            int side=Sides[j];
            outriggers.Put(CreateTranslation(-origin,0,8.3f*side),j);
            var m=Hangers[j];
            var mesh=j==0?drum:deflector;
            var pos=m.Position(t)-X*origin;
            float age=Max(0,t-m.FallsAt);
            float u=S(m.FallsAt,m.LandAt,t);
            float spin=(j==0?2.84f:-.31f)*age;
            float roll=Max(0,t-m.LandAt);
            float skid=Min(roll,.94f);
            float kick=Sin(18*roll)*Exp(-5*roll);
            float angle=j==0?spin-2.84f*roll+2.17f*skid*(2-skid):-.116f*u+.12f*kick;
            mesh.Put(CreateRotationX(angle)*CreateRotationZ(.32f*Sin(PI*u)+.13f*kick)
                *CreateRotationY((j==0?.42f:-.6f)*u+.29f*skid)*CreateTranslation(pos));
            mesh.Draw(scene);
            float impact=t<m.LandAt ? 0 : Exp(-7*roll);
            float flare=t<m.FallsAt ? 0 : Exp(-7*age)+impact;
            lights[^(11+j)]=LocalLight.Point(pos-X+Y,V(551,114,18)*flare+V(37,11,2)*Pulse(m.FallsAt,m.FallsAt+.1f,m.LandAt,m.LandAt+.45f,t),12);
        }
        outriggers.Draw(scene);
        ClimbSupports(t);
        Supports(t);
        Damage(p);
        foreach(var e in pursuit){e.Advance(t);e.Draw(scene);}
    }
}
