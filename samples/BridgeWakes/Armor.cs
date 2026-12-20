using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private readonly Rig carapace, gearbox, turbine, plungers, fins, filaments, runners, plumbing;
    private const float Crown = 1.32f;

    // A mount follows its joint. Local X runs down the casing and Z points
    // out of the machine. Both the projectile and the departing shell use it.
    private static Matrix4x4 Housing(int slot,Matrix4x4 body,Matrix4x4 head,Matrix4x4 wing,Matrix4x4 fore)
    {
        int k=slot<4?1:-1;
        static Matrix4x4 Seat(Vector3 pivot,Vector3 run,Vector3 normal,float length,float width,float height)
            => CreateScale(length,width,height)*LinkBasis(pivot,run,normal);

        switch(Math.Min(slot,7-slot))
        {
            case 0:
            {
                // Long, shallow pressure fairing just aft of the wing hinge.
                var root=Vector3.Transform(V(10.2f,1.47f,4.34f),wing);
                return Seat(root,Vector3.TransformNormal(X,wing),
                    Vector3.TransformNormal(V(0,.52f,1),wing),2.16f,1.54f,1.51f);
            }
            case 1:
            {
                var attach=V(9.65f,-.48f,-1.57f*k);
                return Seat(attach,X,V(0,-.37f,-k),1.64f,1.46f,1.23f)*fore;
            }
            case 2:
            {
                var foot=Vector3.Transform(V(-4.9f,.92f,0),body);
                var neck=Saddle(foot,head.Translation)-foot;
                var outside=Unit(Vector3.Cross(neck,Z))*(-.72f)+Z*k;
                // Offset opposing fan housings along the spine to clear the main ram.
                var root=foot+neck*(.44f-.052f*k)+2.19f*Unit(outside);
                return Seat(root,neck,outside,1.63f,1.51f,1.28f);
            }
            default:
                return Seat(V(-2.34f,-.69f,3.89f*k),V(.45f,.42f,k),
                    V(-1,-.14f,.49f*k),.648f,.625f,.72f)*head;
        }
    }

    private static Matrix4x4 AtContact(int slot,float t)
    {
        var p=At(t);
        var body=BodyPose(p,0);
        var head=SkullCenter(p);
        int j=slot<4?1:0;
        var shoulder=Saddle(Vector3.Transform(V(-4.9f,.92f,0),body),head);
        var fore=ArmPose(p,shoulder,Sides[j],0).Lower;
        return Housing(slot,body,HeadPose(p,head),WingPose(p,body,j),fore);
    }

    // Raised keel, folded bevels, inset fasteners and a dark ribbed underside.
    // This same geometry leaves the mount at the moment of impact.
    private static Model Cuirass()
    {
        var m=new Model();
        (float x,float w,float z)[] sections=[
            (-3.23f,.13f,.43f),(-2.51f,.84f,.95f),(-.86f,1.38f,1.24f),
            (0,1.46f,Crown),(1.23f,1.29f,1.13f),(2.64f,.62f,.67f),(3.46f,.063f,.32f)
        ];
        Vector3 paint=V(.16f,.265f,.296f);
        foreach(int side in Sides)
        {
            Vector3 P(int i,float u)
            {
                var (x,w,z)=sections[i];
                return V(x+.28f*u*w,u*side*w,z-u*(z-.27f)*.88f);
            }
            for(int j=0;j<sections.Length-1;j++)
            {
                var a=P(j,0);var b=P(j+1,0);
                var c=P(j,.79f);var d=P(j+1,.79f);
                var e=P(j,1);var f=P(j+1,1);
                m.Quad(Chitin,j==1?Iron:paint,a,b,d,c);
                m.Quad(Chitin,Blacksteel,c,d,f,e);
                m.Quad(Chitin,Bone*.76f,e,f,f-.169f*Z,e-.169f*Z);
                m.Quad(Chitin,Gun,e-.169f*Z,f-.169f*Z,b-.17f*Z,a-.17f*Z);
                m.Beam(Steel,Edge,c,d,.054f,.053f);
                if(j==1||j==3)m.Beam(Lantern,Brass,c+Z*.048f,d+Z*.048f,.064f,.074f);
                if(j>0&&j<5)
                {
                    var stud=P(j,.57f);
                    m.Tube(Chitin,Dark,stud-.058f*Z,stud+.073f*Z,.12f,9);
                    m.Tube(Steel,Copper,stud+.07f*Z,stud+.11f*Z,.081f,6);
                    m.Beam(Chitin,Iron,c-.17f*Z,a-.24f*Z,.105f,.143f);
                }
            }
            for(int j=0;j<3;j++)
            {
                var a=Vector3.Lerp(P(3,.12f),P(4,.12f),.075f+.23f*j);
                var b=Vector3.Lerp(P(3,.64f),P(4,.64f),.31f+.23f*j);
                m.Beam(Chitin,Oxide,a,b,.126f,.11f);
            }
        }
        for(int i=1;i<sections.Length-1;i++)
        {
            var a=sections[i];var b=sections[i+1];
            m.Beam(Chitin,Gun,V(a.x,0,a.z),V(b.x,0,b.z),.121f,.141f);
        }
        return m;
    }

    private static Model Drive()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,8,(V(-2.63f,0,-.22f),.42f,.29f),
            (V(-1,0,-.27f),1.04f,.47f),(V(.94f,0,-.29f),1.12f,.49f),(V(2.66f,0,-.31f),.28f,.23f));
        // The drum sits in a fixed annular race. The two crossheads move in
        // guides along its flanks. Each one has its own pair of oil lines.
        m.Tube(Chitin,Gun,-.34f*Z,.09f*Z,.94f,28);
        foreach(int s in Sides)
        {
            for(int n=0;n<3;n++)
            {
                var a=V(2.54f*s,(n-1)*.35f,.006f);
                var b=V(.79f*s,.61f*(n-1),.187f);
                m.Tube(Chitin,Gun,a,b,.204f,10);
                m.Tube(Steel,Copper,Vector3.Lerp(a,b,.18f),Vector3.Lerp(a,b,.48f),.217f,10);
                m.Tube(Steel,Edge,Vector3.Lerp(a,b,.41f),Vector3.Lerp(a,b,.88f),.128f,10);
            }
            for(int j=0;j<5;j++)
            {
                float x=1.19f+.27f*j;
                var a=V(x*s,.85f-.078f*j,.09f);
                m.Beam(Chitin,Bone,a,a-Y*a.Y*2,.112f,.17f);
            }
            for(int j=0;j<2;j++)
            {
                float k=j==0?-1:1;
                var a=V(2.61f*s,.31f*k,.039f);
                var b=V(1.36f*s,.93f*k,.22f);
                var c=V(.46f*s,k,.29f);
                m.Tube(Steel,Copper,a,b,.084f);
                m.Tube(Chitin,Iron,b,c,.108f);
                m.Tube(Steel,Edge,b,Vector3.Lerp(b,c,.39f),.116f);
                m.Tube(Chitin,Gun,b,b+.25f*Z,.13f);
                m.Tube(Steel,Bone,b+.251f*Z,b+.32f*Z,.09f,6);
            }
        }
        // Torn pockets on the fixed rim leave a jagged, heat-blued edge.
        for(int j=0;j<17;j++)
        {
            float a=Tau*j/17;
            var d=V(1.17f*Cos(a),.98f*Sin(a),.14f);
            var v=Vector3.Cross(d,Z);
            m.Loft(Chitin,j%4==0?Copper:Iron,v,5,(d,.21f,.083f),
                (d+Z*.13f,.157f,.073f),(d+.11f*v+Z*(.34f+.25f*Cos(7.71f*j)),.018f,.012f));
        }
        return m;
    }

    private static Model Dynamo()
    {
        var m=new Model();
        m.Tube(Chitin,Dark,Z*.119f,.345f*Z,.95f,24);
        m.Ring(Chitin,Iron,.35f*Z,.917f,.081f,.11f,32);
        m.Ring(Lantern,Brass,.42f*Z,.79f,.041f,.035f,28);
        m.Tube(Compound,V(.34f,.071f,.007f),.354f*Z,.367f*Z,.727f,24);
        m.Tube(Steel,Iron,.35f*Z,.65f*Z,.325f,14);
        m.Tube(Steel,Copper,.654f*Z,.704f*Z,.193f,10);
        for(int i=0;i<11;i++)
        {
            float a=i*Tau/11;
            var r=V(Cos(a),Sin(a),0);
            var b=Vector3.Cross(r,Z);
            var from=r*.255f+Z*.57f;
            var to=r*.695f+.32f*b+Z*.49f;
            m.Beam(Chitin,i%3==0?Copper:Iron,from,to,.156f,.138f);
            if(i%3==0)m.Tube(Lantern,Ivory,from+.091f*Z,to+.13f*Z,.055f,6);
        }
        return m;
    }

    private static Model Rails()
    {
        var m=new Model();
        // The femurs carry paired hydraulic pumps instead of cooling fans.
        // A fractured conduit does not move with the sliding rods.
        for(int j=-1;j<=1;j++)
        {
            var basePoint=V(-.71f,j*.443f,.328f);
            var end=basePoint+X*1.65f;
            m.Tube(Steel,Bone,basePoint,end,.136f,10);
            m.Tube(Chitin,Blacksteel,basePoint-.47f*X,basePoint+.18f*X,.224f,12);
            m.Tube(Chitin,Copper,end-.36f*X,end+.19f*X,.196f,12);
            m.Tube(Compound,V(.62f,.149f,.04f),end-.41f*X,end-.31f*X,.207f,10);
        }
        foreach(int k in Sides)
        {
            var a=V(1.83f*k,.37f,.21f);
            for(int i=0;i<11;i++)
            {
                float u=(i+1)/11f;
                var b=V(k*(1.83f-1.2f*u),.37f-.91f*u,.21f+.46f*Sin(PI*u)+u*.52f);
                m.Tube(Alloy,i%3==0?Iron:Dark,a,b,.096f,7);
                a=b;
            }
            m.Tube(Amber,Brass,a,a+Z*.12f,.071f,6);
        }
        return m;
    }

    private static Model Rod()
    {
        var m=new Model();
        for(int j=-1;j<=1;j++)
        {
            var a=V(0,j*.443f,.328f);
            m.Tube(Chitin,Iron,a-.22f*X,a+.17f*X,.21f,10);
            m.Tube(Steel,Copper,a+.08f*X,a+.21f*X,.232f,10);
            m.Tube(Lantern,Brass,a-.29f*X,a-.225f*X,.202f,10);
        }
        return m;
    }

    private static Model Shuttle()
    {
        var m=new Model();
        var v=.275f*Z;
        m.Tube(Steel,Edge,v-.52f*X,v+.41f*X,.12f,9);
        m.Tube(Chitin,Blacksteel,v-.34f*X,v+.07f*X,.19f,10);
        m.Tube(Lantern,Brass,v+.01f*X,v+.14f*X,.201f,10);
        m.Tube(Steel,Iron,v-.48f*X,v-.39f*X,.207f,10);
        return m;
    }

    private static Model Skirt()
    {
        var m=new Model();
        ScalePlate(m,Oxide,V(-1.83f,0,0),V(-.26f,.16f,.19f),V(2.21f,-.06f,.02f),Y*.353f,.24f);
        m.Beam(Chitin,Iron,V(-1.42f,0,0),V(1.34f,.19f,0),.22f,.14f);
        m.Tube(Steel,Copper,V(-1.15f,0,.12f),V(.94f,.17f,.11f),.081f);
        return m;
    }

    private static Model Wire()
    {
        var m=new Model();
        m.Tube(Compound,V(.17f,.49f,.81f),Vector3.Zero,X,.024f,6);
        return m;
    }

    // Resolve the impact once in world space. A loose plate inherits part of
    // the mount's velocity, then travels independently even as the joint folds.
    private readonly record struct PlateRelease(Matrix4x4 Rest,Vector3 Aim,Vector3 Normal,Vector3 Carry)
    {
        public static PlateRelease AtTick(int slot)
        {
            float t=Detonation[slot]/60f;
            var seat=AtContact(slot,t);
            var tip=Vector3.Transform(Crown*Z,seat);
            var before=Vector3.Transform(Crown*Z,AtContact(slot,t-1/120f));
            return new(seat,tip,Unit(Vector3.TransformNormal(Z,seat)),(tip-before)*120);
        }

        public Matrix4x4 Depart(int slot,float age,int piece)
        {
            int k=slot<4?1:-1;
            float r=Sin(21.71f*slot+7.71f*piece);
            float q=Cos(4.6f*slot+3.3f*piece);
            float a=Min(age,7);
            var release=Vector3.Transform(.51f*Z,Rest);
            var velocity=.6f*Carry+Normal*(13.84f+5.31f*q+3*Abs(piece))
                +V(-9.18f+6.74f*r,8.1f+4.5f*q+6.2f*piece,k*(8.13f+4.42f*r));
            var centre=release+velocity*((1-Exp(-.32f*a))/.32f)-.5f*Gravity*a*a*Y;
            var axis=Unit(V(.49f*q,.32f+.66f*r,k*.78f));
            return Rest*CreateTranslation(-release)
                *CreateFromAxisAngle(axis,(3.64f+3.1f*r+6*Abs(piece))*a*k)
                *CreateRotationY((1.6f+q)*a)*CreateTranslation(centre);
        }
    }

    private static readonly PlateRelease[] Breaks=Enumerable.Range(0,8).Select(PlateRelease.AtTick).ToArray();
    internal static Vector3 AimPoint(int slot) => Breaks[slot].Aim;

    private void Armor(Ride p,int slot,Matrix4x4 seat)
    {
        float t=p.T, age=t-Detonation[slot]/60f;
        var hit=Breaks[slot];
        float hot=age<0?0:Exp(-.96f*age);
        var plate=age<=0 ? seat : hit.Depart(slot,age,0);
        var tint=age<=0 ? Vector4.One : new Vector4(1,1.88f,1+1.71f*hot,1);
        carapace.Put(plate,tint,slot);
        gearbox.Put(seat,age<=0?Vector4.One:new Vector4(1,1.72f,1+.61f*hot,1),slot);
        // A high-speed overshoot followed by an uneven idle. The two
        // crossheads run out of phase as the exposed flywheel spins.
        float spin=slot*2.7f+t*(3.83f+.19f*slot)+(age<0?0:11.73f*(1-hot)+.134f*Sin(11*age));
        int drive=slot/2;
        if(slot is 0 or 2 or 5 or 7)
        {
            float size=slot is 0 or 7?.86f:1;
            turbine.Put(CreateScale(size)*CreateRotationZ(spin)*seat,
                new Vector4(new Vector3(age<0?.07f:.53f+1.31f*hot),1),drive);
        }
        else
        {
            float stroke=.33f*Sin(2.16f*spin);
            plumbing.Put(seat,new Vector4(new Vector3(age<0?.035f:.21f+.97f*hot),1),drive);
            runners.Put(CreateTranslation(stroke,0,0)*seat,drive);
        }
        for(int j=0;j<2;j++)
        {
            int k=j==0?-1:1;
            float stroke=Sin(spin+PI*j);
            int index=slot*2+j;
            plungers.Put(CreateTranslation(k*(1.73f+.283f*stroke),.215f*k,.053f)*seat,index);
            var skirt=CreateScale(1,k,k)*CreateRotationX(-k*.31f)*CreateTranslation(0,k*1.089f,.19f);
            fins.Put(skirt*(age<=0?seat:hit.Depart(slot,age,k)),tint,index);
        }
        // Live leads remain fastened to the broken lip. The arcs flicker
        // between moving bus bars and briefly relight as the machine runs.
        var start=V(-1.46f,.69f,.46f);
        var end=V(.96f,-.77f,.51f);
        float spark=age<=0?0:(.42f+hot*2.11f)*Pow(Max(0,Sin(13*t+9*slot)+.12f*Sin(61*t+slot)),8);
        var prev=start;
        for(int j=0;j<6;j++)
        {
            float u=(j+1)/6f;
            var to=Vector3.Lerp(start,end,u)+Sin(u*PI)*V(.31f*Cos(t*117+j),.47f*Sin(79*t+j*8+slot),.64f+.32f*Cos(j*2+t*91));
            filaments.Put(Span(prev,to,.91f,.91f)*seat,new Vector4(spark*.73f,spark*1.83f,spark*3.13f,1),slot*6+j);
            prev=to;
        }
        if(age>0)
        {
            var glow=Vector3.Transform(Z*1.75f,seat);
            float flash=Exp(-6.1f*age)*(1+.17f*Sin(45*age));
            lights[^(13+slot)] = LocalLight.Point(glow,
                V(990,251,46)*flash+(slot is 3 or 4?.21f:1)*(V(23,4.92f,.47f)*(.26f+hot)+V(4,9,14)*spark),8+13*flash);
        }
    }

    private void DrawArmor(float t)
    {
        gearbox.Draw(scene); turbine.Draw(scene); plungers.Draw(scene);
        plumbing.Draw(scene); runners.Draw(scene);
        if(t<Detonation[^1]/60f+6.5f)
        {
            carapace.Draw(scene);
            fins.Draw(scene);
        }
        if(t>Detonation[0]/60f)filaments.Draw(scene,RenderPass.Color);
    }
}
