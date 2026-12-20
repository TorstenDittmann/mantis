using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private readonly Rig core, haunch, shins, talons, feet, spineRings, wings, exhaustFlaps;
    private readonly Rig heelLocks, rods, whiskers, fan, tongue, throatLight, shockSpray, feelers;
    private readonly ParticleEmitter concussion, hiss, hammer, shockDust;

    private readonly Rig guards, pronotum, comb, tarsi;

    private static Model GuardPlate()
    {
        var m=new Model();
        m.Loft(Chitin,Iron,Y,7,(V(-.61f,.27f,0),.29f,1.41f),(V(1.2f,.97f,0),.56f,1.84f),
            (V(3.31f,1.33f,0),.29f,1.57f),(V(5.56f,1.98f,0),.046f,.13f));
        foreach(int k in Sides)
        {
            var p=Z*(k*1.61f);
            ScalePlate(m,Oxide,p,p+V(1.39f,.86f,.22f*k),p+V(4.57f,1.88f,.11f*k),V(.04f,.54f,.29f*k),.31f);
            m.Beam(Chitin,Gun,p+.43f*Y,p+V(2.31f,1.46f,0),.24f,.23f);
            m.Beam(Lantern,Brass,p+V(.43f,.79f,.19f*k),p+V(1.93f,1.43f,.19f*k),.093f,.081f);
            m.Tube(Chitin,Copper,p,p+.42f*k*Z,.29f,9);
        }
        return m;
    }

    private static Model Breastplate()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,12,(V(-7,-1,0),2,2),(V(-4,0,0),4.9f,5.6f),
            (V(.3f,.51f,0),5.61f,6.3f),(V(5,0,0),4.51f,4.87f),(V(10,0,0),2,2.2f));
        foreach(int k in Sides)
        {
            Vector3 A(float x,float y,float z)=>V(x,y,z*k);
            for(int i=0;i<8;i++)
            {
                float x=-5+i*1.57f;
                float span=6.7f-.108f*x*x;
                var root=A(x,4.8f-.06f*x*x,1.68f);
                var end=A(x-1.88f,-4.37f+.034f*x*x,1.54f);
                var side=A(x+.46f,.62f,span);
                m.Loft(Chitin,i%4==3?Iron:Oxide,Z,8,(root,.44f,.55f),(Vector3.Lerp(root,side,.56f)+Y*1.34f,.57f,.93f),
                    (side,.61f,.86f),(side+A(-.61f,-2.71f,-.71f),.42f,.74f),(end,.25f,.48f));
                m.Tube(Chitin,i%3==0?Copper:Blacksteel,side+A(.65f,.4f,.13f),side+A(.21f,-2.19f,-.31f),.23f);
                ScalePlate(m,i%3==0?Iron:Oxide,root-X,side+Y*2+X,side+A(5,4,2.61f),A(.91f,-.74f,-.2f),.86f);
                var l=side+A(.4f,-.45f,.51f);
                m.Beam(Lantern,Brass,l,l+A(.56f,-.74f,-.08f),.067f,.068f);
            }
            for(int i=0;i<6;i++)
            {
                var a=A(-7+.31f*i,1.74f-.64f*i,2.46f);
                ScalePlate(m,i%3==0?Iron:Oxide,a+X*3,a+A(-.67f,-1.7f,1.6f),a+A(-2.67f,-3.88f,1.1f),A(.88f,.04f,.37f),.37f);
            }
        }
        return m;
    }

    private static Model Segment()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,10,(V(-.71f,0,0),.64f,.66f),(V(0,0,0),.92f,.94f),(V(.57f,0,0),.71f,.66f));
        for(int i=0;i<12;i++)
        {
            float a=i*Tau/12;
            var r=Y*Cos(a)+Z*Sin(a);
            var cross=Vector3.Cross(r,X);
            m.Loft(Chitin,i%4==0?Iron:Oxide,r,7,(-.4f*X+.81f*r,.084f,.17f),(-.06f*X+1.013f*r,.123f,.29f),
                (.38f*X+1.14f*r,.103f,.24f),(.77f*X+1.27f*r,.019f,.036f));
            m.Tube(Chitin,Gun,r*1.14f-.09f*X,r*1.21f+.31f*X,.052f,8);
            if(i is 3 or 9)m.Tube(Lantern,Brass,1.143f*r-.021f*X-.11f*cross,1.143f*r-.021f*X+.11f*cross,.019f);
        }
        return m;
    }

    // The leading spar, pressure pipes and feathered radiator vanes share a root hinge.
    private static Model WingCase()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,8,(V(0,0,0),.64f,.77f),(V(6,1,0),1.36f,3.87f),
            (V(16,.7f,.65f),.97f,4.62f),(V(29,-1.23f,.95f),.31f,1.57f),(V(33,-2.69f,1),.08f,.086f));
        for(int j=0;j<11;j++)
        {
            float u=j/10f;
            var p=V(.36f+u*20,.91f+1.48f*Sin(u*PI),-2.16f+u);
            var end=V(16.7f+15.84f*u,-1.24f-.55f*u,7.2f-5.13f*u);
            m.Beam(Lantern,Brass,p-.34f*Y,end,.068f,.16f);
            ScalePlate(m,j%4==0?Iron:Oxide,p,Vector3.Lerp(p,end,.42f)+Y*.96f,end,V(-.37f,.59f,1.78f),.64f);
            var q=p+V(.33f,-.63f,-1.07f);
            m.Tube(Chitin,Blacksteel,q,q+V(2.31f,.04f,0),.248f,8);
            m.Tube(Chitin,Copper,q+X*.21f,q+X*.35f,.29f,8);
            m.Beam(Steel,Iron,p+Y*.18f,Vector3.Lerp(p,end,.43f)+Y*1.44f,.095f,.17f);
        }
        m.Tube(Chitin,Iron,Z*-2,Z*2,1.73f,20);
        return m;
    }

    private static Model Link(bool tibia)
    {
        var m=new Model();
        float len=tibia ? 22 : 16;
        var axis=X*len;
        m.Loft(Chitin,Blacksteel,Y,8,(Vector3.Zero,.91f,.85f),(V(.27f*len,0,0),1.32f,1.11f),(V(.82f*len,.04f,0),.61f,.68f),(axis,.49f,.47f));
        foreach(int k in Sides)
        {
            var v=k*.69f*Z;
            m.Tube(Chitin,Gun,v,.64f*axis+v,.45f,10);
            m.Tube(Steel,Iron,.63f*axis+v,axis+v*.54f,.277f,10);
            m.Tube(Chitin,Copper,.61f*axis+v,.66f*axis+v,.51f,10);
            for(int i=0;i<(tibia?6:4);i++)
            {
                float x=.02f+i*(tibia?.132f:.165f);
                var p=axis*x+v+Y*(1-x);
                m.Loft(Chitin,i%3==2?Iron:Oxide,Y,7,(p,.35f,.34f),(p+V(.072f*len,.51f,.35f*k),.71f,.77f),
                    (p+V(.195f*len,.76f,.52f*k),.52f,.51f),(p+V(.27f*len,1.38f,.82f*k),.02f,.046f));
                m.Tube(Lantern,Brass,p+Y*.94f+axis*.069f,p+Y*.96f+axis*.136f,.064f,6);
                m.Tube(Chitin,Blacksteel,p+.012f*axis,p+.043f*axis,.47f,8);
            }
            for(int i=0;i<5;i++)
            {
                var p=V((.14f+.132f*i)*len,-.69f,.32f*k);
                m.Loft(Chitin,Iron,Z,6,(p,.37f,.55f),(p-.05f*axis-Y*.91f,.19f,.33f),
                    (p-axis*.11f-Y*1.71f,.021f,.041f));
            }
        }
        return m;
    }

    private static Model Heel()
    {
        var m=new Model();
        m.Tube(Chitin,Gun,-Z*.79f,Z*.79f,.68f,16);
        for(int j=-1;j<=1;j++)
        {
            var p=Z*(j*.47f);
            m.Loft(Chitin,Oxide,Y,7,(p,.43f,.29f),(p+V(-1.32f,-.42f,.29f*j),.34f,.29f),
                (p+V(-2.71f,-1.72f,.49f*j),.24f,.18f),(p+V(-3.76f,-1.96f,.62f*j),.056f,.074f));
            m.Tube(Steel,Iron,p+.21f*Y,p+V(-2.28f,-1.13f,.45f*j),.12f);
            // A hooked shoe keeps its heel on the bearing after the cap gives way.
            var pad=p+V(-3.38f,-1.96f,.55f*j);
            m.Loft(Chitin,Blacksteel,Y,7,(pad+V(.64f,.21f,0),.19f,.15f),(pad,.172f,.18f),
                (pad+V(-.41f,-.117f,0),.094f,.13f),(pad+V(-.48f,-.207f,0),.03f,.084f));
        }
        return m;
    }

    // Opposed hooks rotate about the ankle pin and catch the underside
    // of the track. The outside toes already bear on its top surface.
    private static Model HeelLock()
    {
        var m=new Model();
        m.Tube(Steel,Iron,-1.22f*Z,1.22f*Z,.36f,14);
        foreach(int k in Sides)
        {
            var a=1.04f*k*Z;
            var b=V(1.86f,-.64f,1.31f*k);
            var c=V(2.48f,-2.18f,1.34f*k);
            var d=V(1.7f,-2.57f,1.06f*k);
            m.Loft(Chitin,Iron,Y,8,(a,.44f,.29f),(b,.41f,.26f),(c,.26f,.23f),(d,.05f,.14f));
            m.Tube(Steel,Edge,a+.33f*Y,b+.34f*Y,.112f,9);
            m.Tube(Alloy,Copper,b-.36f*Z,b+.36f*Z,.29f,10);
            m.Beam(Amber,Brass,b+.27f*k*Z,c+.23f*k*Z,.062f,.07f);
        }
        return m;
    }

    private static Model Vent()
    {
        var m=new Model();
        ScalePlate(m,Iron,Vector3.Zero,V(-1.56f,.52f,.34f),V(-4.63f,1.79f,1.44f),Z*.74f,.27f);
        m.Beam(Chitin,Copper,Vector3.Zero,V(-2.96f,1.08f,.77f),.134f,.23f);
        m.Beam(Lantern,Brass,V(-.58f,.01f,.22f),V(-2.91f,.93f,.83f),.072f,.07f);
        return m;
    }

    private static Model Impeller()
    {
        var m=new Model();
        for(int i=0;i<21;i++)
        {
            float a=Tau*i/21;
            var r=Y*Cos(a)+Z*Sin(a);
            var b=Vector3.Cross(X,r);
            m.Beam(Chitin,i%3==1?Copper:Iron,.24f*r-.23f*X,.94f*r+.41f*b,.143f,.13f);
            m.Tube(Compound,V(.93f,.28f,.049f),r*.48f-X*.31f,r*.95f+b*.26f-X*.13f,.046f,7);
        }
        m.Tube(Chitin,Blacksteel,X*-.27f,X*.31f,.34f,12);
        m.Tube(Compound,V(1,.864f,.54f),X*-.32f,X*-.28f,.21f,10);
        return m;
    }

    private static Model Chin()
    {
        var m=new Model();
        foreach(int k in Sides)
        {
            var h=V(-1,-.61f,1.04f*k);
            m.Loft(Chitin,Oxide,Z,7,(Z*.97f*k,.35f,.39f),(h,.67f,.61f),
                (V(-2.46f,-.72f,.57f*k),.45f,.37f),(V(-3.11f,.16f,.24f*k),.039f,.054f));
            for(int i=0;i<6;i++)
            {
                var a=h+V(-.21f*i,.24f,-k*.086f*i);
                m.Loft(Chitin,Bone,Z,5,(a,.135f,.091f),(a+V(-.26f,.62f+.08f*i,.01f),.024f,.031f));
            }
        }
        return m;
    }
    private static Model Whip()
    {
        var m=new Model();
        m.Tube(Chitin,Blacksteel,Vector3.Zero,X,.91f,8);
        m.Tube(Steel,Iron,Vector3.Zero,X*.16f,1.13f,8);
        return m;
    }

    // Solve the intersection of the two reach spheres in the requested bend plane.
    private static Vector3 HingeAt(Vector3 basePin,Vector3 endPin,float upper,float lower,Vector3 pole)
    {
        var d=endPin-basePin;
        float length=d.Length();
        var axis=d/length;
        var offset=Unit(pole-axis*Vector3.Dot(pole,axis));
        float along=(upper*upper-lower*lower+length*length)/(2*length);
        return basePin+along*axis+Sqrt(Max(0,upper*upper-along*along))*offset;
    }

    private static Matrix4x4 LegBasis(Vector3 root,Vector3 end,Vector3 knee,float distance,float width,float depth)
    {
        var x=Unit(end-root);
        var z=Unit(Vector3.Cross(x,knee-root));
        var y=Vector3.Cross(z,x)*width;
        z*=depth;
        x*=Vector3.Distance(root,end)/distance;
        return new(x.X,x.Y,x.Z,0,y.X,y.Y,y.Z,0,z.X,z.Y,z.Z,0,root.X,root.Y,root.Z,1);
    }

    private static Matrix4x4 BodyPose(Ride p,float origin)
    {
        float t=p.T;
        float panic=Pulse(35.87f,36.39f,37.14f,39.85f,t);
        float draw=Pulse(47.57f,49.68f,49.72f,50.47f,t);
        float lunge=Pulse(49.82f,50.56f,50.94f,53.89f,t);
        float crouch=Pulse(47.83f,48.5f,48.66f,49.51f,t);
        float launch=Pulse(55,59,60,63,t);
        float time=p.Seconds;
        float running=Running(t), stride=Stride(t);
        float roll=BraceRoll(t), stagger=Stagger(t);
        float drive=ChargeLean(t), load=CompressionAt(t);
        var shock=Jolt(t-.04f);
        float climb=Crossing(t);
        float weight=Sin(stride-.39f);
        float lean=Peer(t-.142f);
        var centre=V(.84f*lean,-.46f*lean*lean,2.28f*lean)+X*Approach(t)+Climb(t)+running*V(-1.08f-.74f*Sin(2*stride),.27f*Cos(2*stride),2.18f*weight)
            +V(3.92f*stagger-2.4f*drive,-3.48f*stagger-.94f*load-2.11f*drive-1.29f*panic,-3.07f*roll)
            +shock*.62f+HeadImpulse(t-.142f)*.43f
            +V(20-origin+.8f*draw-4.23f*lunge-2.65f*panic-3.81f*launch,
            21.39f-3.43f*climb+.69f*Sin(time*1.89f)-2.96f*lunge-2*crouch-2.3f*launch+1.21f*Recoil(t,Punch),
            .66f*Sin(time*1.26f)-2.91f*crouch+3.44f*lunge-1.65f*draw);
        var pose=CreateRotationX(HoistRoll(t)+.144f*lean+.049f*Sin(time*2.17f)-.29f*lunge+.22f*crouch+.149f*running*weight+.31f*roll-.063f*shock.Z-.27f*(1-climb))
            *CreateRotationY(Trail(t)+.121f*Peer(t-.07f)+.081f*Sin(time*1.64f)+.15f*draw-.31f*lunge-.17f*roll+.131f*running*Cos(stride))
            *CreateRotationZ(HaunchPitch(t)-.081f-.11f*(1-climb)+.093f*panic-.06f*draw+.113f*lunge+.038f*running*Cos(2*stride)+.157f*stagger+.074f*drive+.029f*load)*CreateTranslation(centre);
        if(t<=Engulf)return pose;
        var braced=Resistance(t);
        float force=S(Engulf,61.96f,t);
        return CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(pose),
            Quaternion.CreateFromRotationMatrix(braced),force))
            *CreateTranslation(Vector3.Lerp(centre,braced.Translation,force));
    }

    private static Vector3 Saddle(Vector3 socketBase,Vector3 head) =>
        head-4.26f*Unit(head-socketBase);

    private static Matrix4x4 WingPose(Ride p, Matrix4x4 body,int i)
    {
        float t=p.T, time=p.Seconds;
        float panic=Pulse(35.87f,36.39f,37.14f,39.85f,t);
        float lunge=Pulse(49.82f,50.56f,50.94f,53.89f,t);
        float launch=Pulse(55,59,60,63,t);
        float running=Running(t), stagger=Stagger(t-.16f);
        int k=Sides[i];
        float spread=.21f*Pulse(27.26f+.34f*i,28.3f+.15f*i,28.38f,29.47f,t)+.61f*panic
            + .23f*Pulse(46,47.67f,48.12f,49.6f,t)+.21f*lunge+.22f*launch+.21f*stagger+.113f*running;
        float hit=Recoil(t,Detonation[k>0?0:7]/60f,3.91f);
        spread+=.14f*Pulse(25.53f+.18f*i,26.39f+.26f*i,26.47f+.23f*i,27.41f+.17f*i,t)+.068f*k*HoistRoll(t-.18f);
        spread+=.39f*hit+.11f*k*BraceRoll(t-.15f)+.039f*running*Sin(2*Stride(t)-.7f*i);
        spread+=.43f*Pulse(60.72f+.13f*i,61.46f+.14f*i,61.78f,63.17f,t);
        spread*=1-.79f*S(Engulf,62.19f,t);
        float yaw=-.04f+.59f*spread+.046f*k*(Peer(t-.38f)-Peer(t))+.012f*Sin(time*3.54f+i);
        var socket=Vector3.Transform(V(.28f,2.98f,2.42f*k),body);
        return CreateScale(1.17f,.73f,.52f*k)*CreateRotationX(-.27f*k+.31f*k*spread)
            *CreateRotationZ(.026f+.68f*spread+.036f*Sin(2.12f*time+i))
            *CreateRotationY(-k*yaw)*(body with { Translation=Vector3.Zero })*CreateTranslation(socket);
    }

    private Vector3 Anatomy(Ride p,Vector3 head,Matrix4x4 body)
    {
        float t=p.T, time=p.Seconds;
        float panic=Pulse(35.87f,36.39f,37.14f,39.85f,t);
        float draw=Pulse(47.57f,49.68f,49.72f,50.47f,t);
        float lunge=Pulse(49.82f,50.56f,50.94f,53.89f,t);
        float running=Running(t), stride=Stride(t), climb=Crossing(t);
        var centre=body.Translation;
        Vector3 On(float x,float y,float z)=>Vector3.Transform(V(x,y,z),body);
        lights[^7]=LocalLight.Point(centre+V(6,14,-13),V(741,1305,1795),48);
        lights[^8]=LocalLight.Point(centre+V(-7,-4,12),V(2120,473,89),42);
        lights[^9]=LocalLight.Point(centre+V(17,2,13),V(136,698,968),45);
        lights[^10]=LocalLight.Point(centre+V(-5,-9,-9),V(1108,245,31),39);
        core.Put(CreateScale(.88f,.66f,.61f)*body);
        core.Draw(scene);
        // The first thoracic segment carries the forelegs just behind the
        // head. The two short segments at its base carry the walking legs.
        var socketBase=On(-4.9f,.92f,0);
        var shoulder=Saddle(socketBase,head);
        pronotum.Put(Span(socketBase,shoulder,1,1));
        pronotum.Draw(scene);
        for(int i=0;i<5;i++)
        {
            float u=i*.21f;
            var a=Vector3.Lerp(socketBase,head,u);
            var b=Vector3.Lerp(socketBase,head,u+.24f);
            spineRings.Put(Span(a,b,1.88f-.41f*u,1.94f-.51f*u),i);
        }
        var tail=On(5.4f,0,0);
        for(int i=0;i<8;i++)
        {
            float u=i/7f;
            float flex=time*1.73f-u*2.1f;
            float lag=.081f+.61f*u;
            float curl=HaunchPitch(t-lag)-HaunchPitch(t)
                -.157f*Pulse(24.3f,25,25.37f,27.34f,t-lag)
                -.096f*Pulse(26.9f,27.65f,27.84f,28.59f,t-lag)
                +.058f*Pulse(28.18f,28.6f,28.83f,29.67f,t-lag);
            curl+=.21f*Pulse(60.98f+.32f*u,61.76f+.29f*u,62.09f+.36f*u,63.12f+.22f*u,t);
            float sweep=Trail(t)-Trail(t-lag)-.15f*Pulse(26.6f,27.6f,28.18f,29.28f,t-lag);
            var v=Unit(Vector3.TransformNormal(V(1, curl+climb*(.049f-.126f*u+.067f*Sin(flex))+.068f*panic,
                sweep+climb*.081f*Cos(.81f*flex)-.08f*lunge+.083f*(Peer(t-.18f-.39f*u)-Peer(t))),body));
            float radius=(2.93f+1.07f*Sin(PI*u))*(1-.74f*Pow(u,3));
            var next=tail+4.02f*v;
            spineRings.Put(Span(tail,next,radius*.85f,radius*1.13f),i+5);
            tail=next;
        }
        spineRings.Draw(scene);
        for(int i=0;i<2;i++)
        {
            int k=Sides[i];
            for(int n=0;n<6;n++)
            {
                float lift=S(34.98f+.11f*n,35.7f+.08f*n,t)-S(37.43f+.087f*n,38.42f+.092f*n,t);
                exhaustFlaps.Put(CreateScale(.68f,.63f,.6f*k)*CreateRotationZ(-.62f*lift-.36f*draw+.05f*Sin(t*2+n))
                    *CreateTranslation(On(-3.27f+1.37f*n,2.61f,2.54f*k)),i*6+n);
            }
            for(int j=0;j<2;j++)
            {
                int z=2*i+j;
                var hip=On(j==0?-3:5,-.94f,2.78f*k);
                var grip=GripMotion(t,z);
                var foot=Vector3.Transform(Paw(t,z)-X*origin,grip);
                float rock=running*.48f*(foot.Y-6)/6.4f*Sin(stride+(k<0?0:PI));
                float peel=Pulse(0,.14f,.21f,.57f,t-PushOff(z));
                rock+=(j==0?1:-1)*.39f*peel;
                var bend=V(j==0 ? -.21f : 1.84f,.77f,k*(j==0?1.74f:1.29f));
                float resist=Pulse(61.34f,61.93f,ShearTick(z)/60f,ShearTick(z)/60f+.45f,t);
                bend+=V(j==0?-.71f:1.13f,-.39f,.46f*k)*resist;
                var fold=V(j==0?-1.1f:1.32f,.74f,k<0?-1:.17f);
                var knee=HingeAt(hip,foot,16,22,Vector3.Lerp(fold,bend,climb));
                haunch.Put(LegBasis(hip,knee,foot,16,.81f,.78f),z);
                shins.Put(LegBasis(knee,foot,hip,22,.54f,.61f),z);
                var ankle=CreateScale(1.39f)*CreateRotationZ(rock)*CreateRotationY(j==0?.15f*k:PI-.15f*k)*(grip with { Translation=foot });
                talons.Put(ankle,z);
                float bite=S(60.98f+.069f*z,61.49f+.07f*z,t);
                heelLocks.Put(CreateRotationZ(.97f*(1-bite))*ankle,z);
                feet.Put(CreateScale(.88f)*CreateRotationY(-.74f*k)*CreateTranslation(knee),z);
                feet.Put(CreateScale(.94f)*CreateTranslation(hip),z+4);
            }
        }
        exhaustFlaps.Draw(scene);
        haunch.Draw(scene); shins.Draw(scene); talons.Draw(scene); heelLocks.Draw(scene); feet.Draw(scene);
        return shoulder;
    }

    private void Face(Ride p,Matrix4x4 pose)
    {
        float t=p.T,wake=S(24.41f,26.87f,t), cry=Bellow(t), air=Pulse(35.06f,36.14f,37.44f,38.87f,t);
        float snarl=.61f*Anger(t)+.55f*Pulse(28.61f,29.22f,29.55f,30.86f,t)+.57f*Pulse(47.1f,48.11f,48.5f,49.5f,t)+.42f*p.Jaw;
        float power=.03f+.31f*snarl+.65f*air+3.3f*cry;
        float blink=1-Pulse(26.54f,26.66f,26.75f,26.99f,t)-Pulse(28,28.14f,28.23f,28.53f,t);
        // The damaged optics fade at the low point, then flare on reacquisition.
        blink*=1-.84f*Pulse(34.91f,35.26f,35.46f,35.72f,t);
        float rage=Anger(t)+1.64f*Pulse(35.52f,35.84f,36.18f,36.97f,t);
        float glow=(.69f+.46f*wake+1.39f*cry+.39f*snarl+1.71f*rage)*blink;
        // Store damage on the mask in its own material coordinates. Each
        // hit adds fresh incandescent edges which cool to a permanent scar.
        float damage=0, heat=0;
        foreach(int tick in Detonation.AsSpan(3,2))
        {
            float dt=t-tick/60f;
            damage+=.35f*S(0,.09f,dt);
            if(dt>0)heat+=.55f*Exp(-.72f*dt);
        }
        mask.Put(pose,new Vector4(1,1+damage,1+heat,1)); mask.Draw(scene);
        eyes.Put(pose,new Vector4(glow,glow*(1-.61f*Anger(t)),glow*(1-.71f*Anger(t)),1)); eyes.Draw(scene);
        var mouth=Vector3.Transform(Throat,pose);
        var drive=CreateRotationX(p.Seconds*3+58*S(34.72f,38.46f,t))*CreateTranslation(Throat)*pose;
        fan.Put(drive,new Vector4(power,power,power,1));fan.Draw(scene);
        throatLight.Put(CreateTranslation(Throat)*pose,new Vector4(power,power,power,1));throatLight.Draw(scene);
        // The lip rotates about the lower edge of the intake. It cannot
        // close past its stop or cross the compressor as the rotor turns.
        tongue.Put(CreateRotationZ(.29f+.18f*snarl+.52f*cry+.13f*air+.028f*Sin(4.72f*t))
            *CreateTranslation(-1.39f,-3.07f,0)*pose);
        tongue.Draw(scene);
        for(int j=0;j<2;j++)
        {
            int k=Sides[j];
            float angle=.63f+.063f*Sin(5.03f*p.Seconds+.54f*k)*wake+.16f*snarl+.42f*cry+.11f*air;
            jaws.Put(CreateScale(1,1,k)*CreateRotationX(-angle*k)*CreateRotationY((.038f+.16f*angle)*k)
                *CreateTranslation(Mirror(Socket,k))*pose,j);
            lights[8+j]=LocalLight.Point(Vector3.Transform(V(-4.1f,.92f,k*2.54f),pose),V(28+41*rage,1.97f,.35f)*glow,7);
            var a=Vector3.Transform(V(.08f,3.21f,2.86f*k),pose);
            for(int n=0;n<22;n++)
            {
                float u=n/21f;
                float delay=p.Seconds-.48f*u;
                float bend=Sin(3.41f*delay+k+.72f*u)*.48f*wake;
                float lag=.64f*(Peer(t-.31f*u)-Peer(t))+.27f*Jolt(t-.23f*u).Z+.59f*(BraceRoll(t)-BraceRoll(t-.31f*u));
                float sweep=Bellow(t-.31f*u)+.59f*ChargeLean(t-.24f*u);
                var d=Unit(V(-1.07f-u*.92f+bend*u+1.45f*u*sweep,2.13f-u*1.61f+.11f*bend,k*(.31f+.9f*u+.13f*Sin(2.36f*delay))+lag*u));
                var b=a+.96f*Vector3.TransformNormal(d,pose);
                float w=.153f-.122f*u;
                whiskers.Put(Span(a,b,w,w),j*22+n);
                a=b;
            }
            feelers.Put(CreateTranslation(a),j);
        }
        jaws.Draw(scene);whiskers.Draw(scene);feelers.Draw(scene);
        lights[10]=LocalLight.Point(mouth-2.24f*X,V(116,26,2.1f)*power,12+cry*14);
        lights[11]=LocalLight.Point(mouth-5.2f*X,V(73,153,223)*cry,17);
        if(t is <35 or >39)return;
        float age=t-Roar;
        var q=Vector4.Transform(new Vector4(mouth,1),scene.ViewProjection);
        float front=Max(0,age)*1.14f;
        pressure=new(.5f+.5f*q.X/q.W,.5f-.5f*q.Y/q.W,front,
            Pulse(0,.067f,.68f,1.31f,age)+.57f*Pulse(1.33f,1.41f,1.64f,2.07f,age));
        if(age>1.33f)pressure.Z-=1.5162f;
        for(int n=0;n<18;n++)
        {
            float a=n*Tau/18+t*.67f;
            var v=Y*Cos(a)+Z*Sin(a);
            var flow=Unit(v-X*.812f);
            shockSpray.Put(Span(mouth+v*1.12f,mouth+flow*(3+12*cry),.18f,1),
                new Vector4(new Vector3(.39f,.72f,.97f)*(.63f+.37f*Cos(7*n+t*9)),cry),n);
        }
        if(cry>.012f)shockSpray.Draw(scene,RenderPass.Transparent);
    }
    private Vector4 pressure;
}
