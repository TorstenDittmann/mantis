using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal static partial class Stunt
{
    // The same strike drives the armature, sound, dust and failure of the
    // adjacent sections. A later step can hit an already torn bearing.
    public readonly record struct TrackHit(int Tick,int Side,Vector3 Point,bool Blade);
    public static readonly TrackHit[] Handovers=[
        new(Regrip(0),-1,StepBeam(0),false),new(Regrip(1),-1,StepBeam(1),false)];
    public static readonly TrackHit[] Contacts=BuildContacts();
    private static TrackHit[] BuildContacts()
    {
        var hits=new List<TrackHit>();
        foreach(int side in Sides)hits.Add(new(Clasp(side),-1,Hook(side),true));
        for(int leg=0;leg<4;leg++)
        for(int cycle=-2;cycle<6;cycle++)
        {
            int tick=cycle==-2?Slip(leg):cycle<0?Board(leg):Footfall(leg,cycle);
            if(tick==0)continue;
            int side=leg<2?-1:1;
            float reach=leg%2==0?-5.16f:5.16f;
            hits.Add(new(tick,side,Paw(tick/60f,leg)+V(reach,-2.72f,.78f*side),false));
        }
        return hits.OrderBy(h=>h.Tick).ToArray();
    }

    public const int Bays=94;
    public readonly record struct BearingPlate(Vector3 Centre,int Side,int Tear,float Torque,bool Loose);
    public static readonly BearingPlate[] Plates=Track();
    private static BearingPlate[] Track()
    {
        var panels=new List<BearingPlate>();
        var rng=new Random(67);
        foreach(int side in Sides)
        for(int i=0;i<Bays;i++)
        {
            float x=7+2*i;
            int tear=int.MaxValue;
            foreach(var h in Contacts)
            {
                if(h.Side!=side)continue;
                float d=Abs(h.Point.X-x);
                if(d>(h.Blade?4.08f:2.91f))continue;
                tear=h.Tick+(int)Max(0,(d-1)*3);
                break;
            }
            panels.Add(new(V(x,3.05f,8.3f*side),side,tear,.81f+.98f*rng.NextSingle(),rng.Next(5)<3));
        }
        return panels.ToArray();
    }

    public static int LostPanels(int tick) => Plates.Count(p=>p.Tear<=tick);
}

internal sealed partial class Stage
{
    private readonly Rig fascia, teeth, flinders, torn, carriage, bracing;
    // Split at the joints between four-metre braces. The treads at each
    // seat leave as a unit. Only the two unsupported bays tumble freely.
    private static Matrix4x4 PeelWalkway(int index,float t)
    {
        int slot=index%Bays;
        if(t<Engulf || slot>=22)return Identity;
        if(t>=Consumed)return CreateScale(.0001f)*CreateTranslation(Sink);
        if(slot<6 || slot>=10)
            return GripMotion(t,2*(index/Bays)+(slot<6?0:1));
        int pair=slot/2-3, side=index<Bays?-1:1;
        float start=Engulf+.32f+.19f*pair;
        float u=S(start,start+.99f+.064f*pair,t);
        if(u<=0)return Identity;
        if(u>=1)return CreateScale(.0001f)*CreateTranslation(Centre(t));
        var root=V(20+4*pair,2.32f,8.3f*side);
        var target=Vector3.Lerp(root,Centre(t),u);
        target+=V(2.1f+pair,6.67f+pair*1.76f,4.35f*side)*Sin(PI*u);
        return CreateTranslation(-root)*CreateRotationX(-u*(1.71f+1.13f*pair))*CreateRotationZ(u*(4.24f-.68f*pair))
            *CreateScale(1-.9f*S(.83f,1,u))*CreateTranslation(target);
    }

    private static Model Fascia()
    {
        // The cap carries the outside catwalk, reflectors and rail uprights.
        // The I beam and exposed reinforcement stay under the claw.
        var m=new Model();
        m.Box(Plate,Iron,V(0,.03f,1.41f),V(1.98f,.378f,1.32f));
        m.Box(Chitin,Gun,V(0,-.66f,1.74f),V(1.97f,1.17f,.48f));
        m.Beam(Alloy,Iron,V(-.92f,-1.35f,2),V(.94f,.13f,2),.245f,.21f);
        m.Box(Enamel,Fire,V(0,-1.41f,1.78f),V(1.88f,.32f,.52f));
        m.Box(Amber,Brass,V(0,-1.4f,2.06f),V(1.63f,.073f,.07f));
        m.Box(Steel,Iron,V(-.65f,.57f,1.9f),V(.17f,.92f,.16f));
        m.Box(Alloy,Iron,V(0,1.02f,1.9f),V(1.97f,.13f,.19f));
        m.Box(Teal,Blue,V(0,1.024f,2.01f),V(1.77f,.067f,.054f));
        return m;
    }
    private static Model Bracing()
    {
        var m=new Model();
        m.Beam(Chitin,Iron,V(-1.96f,-.28f,1.46f),V(0,-4.03f,1.46f),.39f,.47f);
        m.Beam(Chitin,Iron,V(1.96f,-.28f,1.46f),V(0,-4.03f,1.46f),.39f,.47f);
        m.Box(Plate,Slate,V(0,-4.05f,1.46f),V(3.98f,.53f,.52f));
        m.Box(Teal,Blue,V(0,-4.13f,1.75f),V(3.81f,.105f,.1f));
        m.Box(Alloy,Copper,V(0,-3.66f,1.75f),V(.82f,.97f,.17f));
        return m;
    }

    private static Model Teeth()
    {
        var m=new Model();
        m.Box(Plate,Iron,V(0,0,-.65f),V(1.98f,.44f,2.8f));
        m.Box(Alloy,Dark,V(0,.13f,-.61f),V(1.73f,.2f,1.16f));
        for(int j=-1;j<=1;j++)
        {
            float d=j*.63f;
            m.Beam(Steel,Copper,V(d,-.28f,.45f),V(d+.16f,-.27f,1.83f+.25f*j),.101f,.137f);
        }
        return m;
    }
    private static Model BoltPlate()
    {
        var m=new Model();
        m.Box(Chitin,Iron,V(0,-.23f,0),V(1.18f,.39f,.97f));
        m.Beam(Steel,Edge,V(-.4f,-.23f,-.47f),V(.23f,.71f,.22f),.13f,.14f);
        m.Box(Enamel,Fire,V(.3f,.54f,.27f),V(.73f,.18f,.24f));
        return m;
    }
    private static Model Shred()
    {
        var m=new Model();
        m.Loft(Plate,Iron,Y,5,(V(-.95f,.28f,0),.041f,.078f),(V(-.21f,.01f,0),.113f,.45f),
            (V(.58f,.09f,0),.13f,.37f),(V(.95f,-.12f,.1f),.081f,.04f));
        m.Beam(Enamel,Fire,V(-.41f,-.11f,.22f),V(.57f,-.06f,.23f),.08f,.17f);
        return m;
    }

    private void Damage(Ride p)
    {
        if(origin!=0)
        {
            lights[^21]=lights[^22]=LocalLight.Point(Vector3.Zero,Vector3.Zero,1);
            return;
        }
        float t=p.T;
        for(int j=0;j<Plates.Length;j++)
        {
            var a=Plates[j];
            float age=Max(0,t-a.Tear/60f);
            float crush=S(0,.153f,age);
            float move=Min(4.15f,age);
            var basePose=CreateRotationZ(-.11f*crush*Sin(j*4.3f))
                *CreateRotationX(-.21f*crush*a.Torque)
                *CreateTranslation(0,-.16f*crush+.19f*Recoil(age,0),0);
            // The shoulder buckles as the foot takes weight. Break either
            // the upper weld or both welds according to the individual panel.
            var motion=a.Loose
                ? CreateScale(1-.999f*S(3.82f,4.12f,move))
                    *CreateRotationY(move*Sin(j*13)*2.8f)*CreateRotationX(-move*a.Torque*4.32f)
                    *CreateRotationZ(move*2.31f*Cos(j*8))
                    *CreateTranslation(move*4.2f*Cos(j),move*(2.8f*Sin(j*2)-4.905f*move),move*(5+2*a.Torque))
                : CreateTranslation(0,.16f,-.79f)*CreateRotationX((1.13f*crush+.61f*Recoil(age,0,2))*a.Torque)
                    *CreateTranslation(0,-.16f,.79f);
            var baseFrame=CreateScale(1,1,a.Side)*CreateTranslation(a.Centre)*PeelWalkway(j,t);
            if((j&1)==0)
            {
                float elapsed=Math.Clamp(t-Min(a.Tear,Plates[j+1].Tear)/60f-.038f,0,3.9f);
                float fall=S(0,.51f,elapsed);
                var beam=CreateRotationX(.23f*fall*a.Torque)*CreateRotationZ((j%6==2?-1:1)*fall*a.Torque)
                    *CreateTranslation(1,-2.23f*fall,1.21f*fall);
                if(a.Loose)
                    beam=CreateScale(1-.999f*S(3.61f,3.9f,elapsed))
                        *CreateRotationX(elapsed*a.Torque)*CreateRotationZ(elapsed*2.19f)
                        *CreateTranslation(1,-elapsed*(3+4.905f*elapsed),elapsed*3.9f);
                bracing.Put(beam*baseFrame,j/2);
            }
            fascia.Put(motion*baseFrame,j);
            teeth.Put(basePose*baseFrame,j);
        }
        fascia.Draw(scene); teeth.Draw(scene); bracing.Draw(scene);
        for(int j=0;j<2;j++)
        {
            int k=Sides[j];
            Vector3 point=Vector3.Zero, color=Vector3.Zero;
            foreach(var h in Contacts)
            {
                float dt=t-h.Tick/60f;
                if(h.Side!=k || dt<0 || dt>1.24f)continue;
                point=h.Point+V(-.67f,1.61f,1.47f*k);
                color=(h.Blade?V(4600,1420,255):V(2380,930,288))*Exp(-5.4f*dt)*(.91f+.21f*Sin(81*dt));
            }
            if(k<0)foreach(var h in Handovers){
                float dt=t-h.Tick/60f;
                if(dt<0 || dt>.38f)continue;
                point=h.Point-Y-Z*1.81f;
                color=V(3150,962,191)*Exp(-8.8f*dt);
            }
            lights[^(21+j)]=LocalLight.Point(point,color,18);
        }

        // Each broken mount leaves a bent clamp over the roadway.
        for(int j=0;j<Hangers.Length;j++)
        {
            var m=Hangers[j];
            float age=Max(0,t-m.FallsAt);
            var at=m.Base+Y*(j==0?1.17f:1.02f)-X*origin;
            var frame=CreateTranslation(at+X*.64f);
            carriage.Put(CreateRotationZ(1.19f*S(0,.11f,age)+.46f*Recoil(age,0))*frame,j);
            float d=Min(age,4);
            torn.Put(CreateRotationY(j+d*5)*CreateRotationX(3*d)
                *CreateTranslation(at-X*.62f+V(-4*d,d*(3-4.905f*d),m.Side*5.8f*d)),j);
        }
        carriage.Draw(scene); torn.Draw(scene);

        if(t<Clasp(1)/60f || t>Punch+3.4f)return;
        int count=Contacts.Length+3;
        for(int i=0;i<count;i++)
        {
            var h=i<Contacts.Length ? Contacts[i] : i==count-1 ? new TrackHit(3024,1,Mount,true) :
                new TrackHit(Hangers[i-Contacts.Length].Release,Hangers[i-Contacts.Length].Side,Hangers[i-Contacts.Length].Base,true);
            for(int k=0;k<16;k++)
            {
                int id=i*16+k;
                float age=t-h.Tick/60f-.007f*(k%5);
                float d=Math.Clamp(age,0,3.29f);
                float intensity=h.Blade?1.47f:1;
                float size=age<=0?.001f:.001f+(.13f+.089f*(k%6))*intensity*(1-S(2.71f,3.28f,d));
                var velocity=V(8.6f*Cos(id*1.61f),4.16f+7.9f*Sin(id*1.69f),h.Side*(5.16f+4*Sin(53*id)));
                var pos=h.Point+Z*h.Side*1.37f+velocity*d*intensity-Y*(4.905f*d*d);
                flinders.Put(CreateScale(size,size*1.23f,size)*CreateRotationZ(id+6*d)*CreateRotationY(8*d-id)*CreateTranslation(pos),id);
            }
        }
        flinders.Draw(scene);
    }
}
