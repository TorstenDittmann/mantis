using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private readonly record struct Fragment(Rig Shape, Vector3 Center, Vector3 Pivot, Vector3 Velocity,
        Vector3 Spin, float Release, bool Hinged, float Torque);

    // Adjacent cells use exactly the same edge vertices. Chip alternate corners
    // into independent triangular fragments. Every pivot is in road coordinates.
    private static Fragment[] Fracture(Func<string,Model,int,Rig> part)
    {
        const int N=7, M=4;
        var rng = new Random(4807);
        var pieces = new List<Fragment>();
        var points = new Vector3[N+1,M+1];
        float Noise()=>rng.NextSingle()*2-1;
        for(int i=0;i<=N;i++)for(int j=0;j<=M;j++)
        {
            float x=i*Gap/N+(i==0||i==N?0:1.01f*Noise());
            float z=j*3-6+(j==0||j==M?0:.84f*Noise());
            points[i,j]=V(x,0,z);
        }
        for(int i=0;i<N;i++)for(int j=0;j<M;j++)
        {
            Vector3 a=points[i,j], b=points[i,j+1], c=points[i+1,j+1], d=points[i+1,j];
            bool split=(i+2*j)%3==0;
            if(split && (i+j)%2==0){ Add([a,b,c]); Add([c,d,a]); }
            else if(split){ Add([a,b,d]); Add([b,c,d]); }
            else Add([a,b,c,d]);

            void Add(Vector3[] hull)
            {
                var m=new Model();
                Vector3 center=Vector3.Zero;
                foreach(var v in hull) center+=v;
                center/=hull.Length;
                float thick=.69f+.16f*Noise();
                var force=V(.8f*Noise(),1.92f+2.81f*Noise(),Noise()*2.82f);
                var omega=V(1.47f*Noise(),.76f*Noise(),1.48f*Noise());
                float start=Rip+.18f+.116f*Vector3.Distance(center,Buckle)+.43f*Noise();
                if(i==4 && j==0) { start=Rip; force+=V(2,-2,-1); }
                if(i==1 && j>=2)start+=.48f;
                if(i<2 && j>=2)start=Max(start,Punch+.04f+Noise()*.038f);
                if(i==5 && j>=2)start-=.42f;
                start=Max(start,Rip);
                var hold=center;
                bool hinged=false;
                float torque=1;
                for(int h=0;h<hull.Length;h++)
                {
                    var p=hull[h];var q=hull[(h+1)%hull.Length];
                    var u=p-thick*Y;
                    var v=q-thick*Y;
                    m.Triangle(Road,V(.49f,.56f,.63f),center,p,q);
                    m.Triangle(Stone,Slate,center-thick*Y,v,u);
                    var n=Unit(Vector3.Cross(q-p,Y));
                    m.Quad(Stone,Edge*.76f,p,u,v,q);
                    for(int r=0;r<3;r++)
                    {
                        var bar=Vector3.Lerp(p,q,(r+.57f)*.31f)-Y*(.32f+.17f*Noise());
                        var end=bar+.46f*n+Y*(.26f*Noise());
                        m.Tube(Steel,Gun,bar-.29f*n,end,.036f,6);
                        m.Tube(Steel,Gun,end,end+.251f*n-Y*.13f,.033f,6);
                    }
                    if(p.X==q.X && (p.X==0||p.X==Gap) && (j==0 || j==3 || i==N-1&&j==1))
                    {
                        hold=(p+q)*.5f;
                        hinged=true;
                        torque=p.X==0?-1:1;
                        start+=.32f;
                    }
                    if(Abs(p.Z)!=6 || p.Z!=q.Z)continue;
                    // Only the outside pieces carry crash barriers and rails.
                    float s=Sign(p.Z);
                    var post=p-.29f*Z*s;var last=q-.29f*Z*s;
                    m.Beam(Plate,Edge,post+.28f*Y,last+.28f*Y,.28f,.16f);
                    m.Beam(Steel,Edge,post+.88f*Y,last+.88f*Y,.11f,.17f);
                    m.Beam(s>0?Pink:Plasma,Blue,post+Y*.16f-.16f*s*Z,last+Y*.16f-.16f*s*Z,.052f,.06f);
                    m.Box(Alloy,Gun,post+.417f*Y,V(.14f,.98f,.16f));
                    m.Beam(Alloy,Gun,post-Y*.39f,(post+last)*.5f-Y*2.05f,.22f,.32f);
                    m.Beam(Alloy,Gun,last-Y*.39f,(post+last)*.5f-Y*2.05f,.22f,.32f);
                }
                // Clip each lane stripe to the fracture, including the double yellow line.
                foreach(float z in new[]{-4.83f,-.092f,.092f,4.83f})
                {
                    float lo=Gap,hi=0;
                    for(int k=0;k<hull.Length;k++)
                    {
                        var a=hull[k];var b=hull[(k+1)%hull.Length];
                        if((a.Z>z)==(b.Z>z))continue;
                        float x=float.Lerp(a.X,b.X,(z-a.Z)/(b.Z-a.Z));
                        lo=Min(lo,x);hi=Max(hi,x);
                    }
                    if(hi>lo+.05f)m.Box(Enamel,Abs(z)<1?Brass:Ivory,V((lo+hi)*.5f,.005f,z),V(hi-lo-.03f,.01f,Abs(z)<1?.08f:.125f));
                }
                pieces.Add(new(part("rupture",m,1),center,hold,force,omega,start,hinged,torque));
            }
        }
        return pieces.ToArray();
    }

    private static Model ParapetMount()
    {
        var m=new Model();
        m.Box(Plate,Slate,V(0,-.73f,.25f),V(2.48f,.31f,3.43f));
        foreach(int s in Sides)
        {
            m.Beam(Chitin,Iron,V(1.71f*s,-.75f,1),V(.65f*s,.13f,1.43f),.23f,.39f);
            m.Tube(Steel,Edge,V(.94f*s,-.63f,-.98f),V(.94f*s,-.44f,-.98f),.137f,6);
            m.Beam(Chitin,Oxide,V(.36f*s,-.34f,1.36f),V(4.96f,4.85f,3.6f+s*.51f),.44f,.46f);
            m.Tube(Alloy,Gun,V(.46f*s,-.41f,1.01f),V(2.21f,2.42f,2.46f+s*.49f),.183f,10);
        }
        return m;
    }

    private static Model TwistedSteel()
    {
        var m=new Model();
        // Reinforced shear block with a broken I beam still bolted through it.
        m.Loft(Stone,Edge,Z,7,(V(-.49f,-.53f,0),.86f,.53f),(V(.08f,.11f,0),1.21f,.69f),
            (V(.54f,.47f,.25f),.87f,.47f));
        m.Box(Chitin,Copper,V(0,.07f,0),V(.62f,.72f,3.05f));
        foreach(int s in Sides)
        {
            m.Box(Plate,Edge,V(0,s*.47f,0),V(1.32f,.27f,3.24f));
            m.Box(Chitin,Iron,V(.59f*s,0,0),V(.24f,1.52f,1.78f));
            m.Box(Amber,Brass,V(.72f*s,.21f,0),V(.061f,.117f,1.43f));
            for(int j=0;j<6;j++)
            {
                float v=-.72f+.24f*j;
                m.Beam(Chitin,j%2==0?Copper:Dark,V(s*.76f,-.62f,v),V(s*.76f,-.21f,v+.214f),.123f,.109f);
                m.Box(Alloy,Gun,V(.761f*s,.213f,v),V(.026f,.159f,.026f));
            }
            m.Tube(Chitin,Copper,V(.73f*s,.168f,-.91f),V(.96f*s,-.41f,-1.35f),.068f);
            m.Tube(Steel,Gun,V(.96f*s,-.41f,-1.35f),V(.69f*s,-.74f,-1.48f),.056f);
            for(int j=-2;j<=2;j++)
            {
                m.Box(Chitin,Oxide,V(.73f*s,-.32f,j*.31f),V(.08f,.46f,.23f));
                m.Tube(Steel,Edge,V(.69f*s,.53f,j*.32f),V(.84f*s,.53f,j*.32f),.091f,6);
            }
            m.Tube(Chitin,Iron,V(0,0,s*1.27f),V(0,0,s*1.65f),.61f,12);
            m.Tube(Lantern,Brass,V(0,0,s*1.652f),V(0,0,s*1.7f),.41f,12);
            m.Tube(Alloy,Dark,V(0,0,s*1.704f),V(0,0,s*1.73f),.32f,12);
        }
        return m;
    }

    private static Model Ruin()
    {
        var m=new Model();
        var rng=new Random(119);
        for(int j=0;j<45;j++)
        {
            float z=-5.95f+j*.27f;
            float d=rng.NextSingle();
            var a=V(-.4f,-.07f-.57f*rng.NextSingle(),z);
            var b=a+V(.52f+1.69f*d,-.45f*d,.24f*Sin(j));
            var c=b+V(.32f,-1.8f*rng.NextSingle(),.41f*Cos(j));
            m.Tube(Steel,Gun,a,b,.046f,6);
            m.Tube(Steel,Gun,b,c,.044f,6);
            if(j%3!=0)continue;
            m.Loft(Stone,Edge,Y,5,(a,.31f,.47f),(a+X*(.4f+d*.34f)-.15f*Y,.19f,.26f),(b,.04f,.12f));
        }
        return m;
    }

    // The five panels still hanging from the torn edges have a second
    // release. Lift them around the original pin before it shears. Keep
    // the rail, road markings and broken rebar on the same piece.
    private static bool DrawSlab(Fragment slab, float t, ref Matrix4x4 pose)
    {
        bool far=slab.Pivot.X>0;
        float side=Sign(slab.Pivot.Z);
        float start=(far?PryFar:PryNear)/60f+(side<0?.24f:0)+(Abs(slab.Pivot.Z)<3?.19f:0);
        float age=t-start;
        if(age<=0)return true;
        float u=Math.Clamp((age-.27f)/(far?1.03f:.94f),0,1);
        if(u>=1)return false;
        float tilt=S(0,.39f,age);
        pose*=CreateTranslation(-slab.Pivot)*CreateRotationZ(-slab.Torque*1.53f*tilt)*CreateTranslation(slab.Pivot);
        if(u<=0)return true;

        var center=Vector3.Transform(slab.Center-.33f*Y,pose);
        float a=S(0,1,u);
        var arc=V(far?1.69f:-4.6f,far?10.42f:9.47f,side*(far?4.21f:3.17f));
        var pos=Vector3.Lerp(center,Centre(t),a)+arc*Sin(PI*a);
        var tumble=CreateRotationX(side*a*3.37f)*CreateRotationZ(a*slab.Torque*5.24f);
        pose*=CreateTranslation(-center)*tumble*CreateScale(1-.81f*S(.79f,1,u))*CreateTranslation(pos);
        return true;
    }

    // One complete piece of the shoulder track, in ankle coordinates.
    // The front span sits over the gap. The longer one ends at the first
    // intact bay. Leave a ragged pier head and cage of exposed bars below.
    private static Model GripSpan(bool rear)
    {
        var m=new Model();
        float lo=rear?-10:-7, hi=rear?14:5, mid=(lo+hi)*.5f;
        float bottom=rear?-11:-10;
        m.Box(Plate,Iron,V(mid,-3.54f,0),V(hi-lo-.03f,.59f,3.14f));
        m.Box(Alloy,Gun,V(mid,-4.4f,0),V(hi-lo,1.37f,1.68f));
        m.Tube(Chitin,Blacksteel,Y*(bottom+.33f),Y*-.64f,1.52f,10);
        m.Tube(Steel,Iron,Y*-2.71f,Y*-.94f,1.87f,10);
        m.Tube(Enamel,Fire,Y*(bottom+1.21f),Y*(bottom+1.72f),1.79f,10);
        m.Tube(Amber,Brass,Y*(bottom+1.62f),Y*(bottom+1.72f),1.81f,10);
        foreach(int k in Sides)
        {
            var s=Z*k;
            m.Beam(Plate,Iron,V(lo,-7.32f,0)+s,V(hi,-7.32f,0)+s,.67f,.59f);
            m.Beam(Chitin,Oxide,V(lo,-4.12f,0)+s,V(hi,-4.12f,0)+s,.39f,.54f);
            m.Beam(Steel,Edge,V(0,-9,0)+s,V(k*4.51f,-7.17f,0)+s,.69f,.39f);
            for(float x=lo;x<hi;x+=4)
            {
                var a=V(x,-3.98f,0)+s;
                var b=a+V(2,-3.34f,0);
                m.Beam(Chitin,Edge,a,b,.42f,.31f);
                m.Beam(Chitin,Iron,a+4*X,b,.46f,.34f);
                m.Box(Enamel,Fire,b+.31f*s,V(1.03f,.75f,.17f));
                m.Box(Amber,Ivory,b+.42f*s,V(.63f,.12f,.08f));
                m.Box(Plasma,Blue,a+V(2,-3.72f,.28f*k),V(3.88f,.09f,.11f));
                m.Box(Steel,Gun,a+2*X,V(.31f,.69f,2.41f));
            }
        }
        for(int n=0;n<19;n++)
        {
            float a=n*Tau/19;
            var v=V(Cos(a),0,Sin(a));
            var start=Y*(bottom+1)+v*1.24f;
            var crack=start-Y*(.84f+.43f*Cos(n*3.27f));
            var end=crack+V(.49f*Sin(n*4),-.73f-.93f*Abs(Cos(7*n)),.34f*Cos(n*3));
            m.Loft(Stone,Iron,X,5,(start,.47f,.51f),(crack,.41f,.36f),
                (crack-.59f*Y+.11f*v,.08f,.11f));
            m.Tube(Steel,n%3==1?Copper:Edge,crack,end,.063f,6);
        }
        return m;
    }

    private static float BearingAge(int side,float t)=>t-ShearTick(side>0?2:0)/60f;
    private static Vector3 BearingPath(int side,float t)
    {
        int leg=side>0?2:0;
        return Vector3.Transform(Seat(leg),GripMotion(t,leg));
    }

    private void Bearings(float t)
    {
        for(int j=0;j<2;j++)
        {
            int front=2*j, rear=front+1;
            var pose=CreateTranslation(Seat(front))*GripMotion(t,front);
            bearings.Put(CreateScale(1.9f)*pose,j);
            frontSpan.Put(pose,j);
            rearSpan.Put(CreateTranslation(Seat(rear))*GripMotion(t,rear),j);
        }
        frontSpan.Draw(scene);
        rearSpan.Draw(scene);
        bearings.Draw(scene);
    }

    private readonly Rig rivets=RivetTrails(), chips=PierChips();

    private static Rig PierChips()
    {
        var m=new Model();
        m.Loft(Stone,Edge,Z,5,(-X,.17f,.23f),(.24f*Y,.62f,.73f),(X-.21f*Z,.32f,.17f));
        return new("pierChips",m.Build([]),4*32);
    }
    private static Rig RivetTrails()
    {
        var m=new Model();
        m.Tube(Ice,Vector3.One,Vector3.Zero,X,1,5);
        return new("shearSparks",m.Build([]),6*48);
    }

    // Hot welds mark the two edges of the road, then the failing track.
    // Follow the broken steel. Flashes on the piers fade in place.
    private void TornSteel(float t)
    {
        if(t is <PryNear/60f or >=Consumed)return;
        for(int site=0;site<6;site++)
        {
            int leg=site-2;
            float age=t-(site switch {0=>PryNear,1=>PryFar,_=>ShearTick(leg)})/60f;
            var root=site switch {0=>V(0,0,5),1=>V(Gap,.2f,5),_=>Seat(leg)-6*Y};
            float flash=Pulse(-.09f,.08f,.18f,.63f,age)*(.81f+.17f*Cos(age*43));
            if(site<2 || leg>=2)
            {
                var point=site<2?root:Vector3.Transform(root,GripMotion(t,leg));
                lights[site switch {0=>^4,1=>^5,4=>^21,_=>^22}]=LocalLight.Point(
                    point+V(.16f,2.37f,2.61f),V(1837,543,81)*flash,16);
            }
            if(leg>=0)
            {
                // Lumps of concrete clear the fracture before they are
                // swept sideways. Their launch points stay on the stump.
                for(int i=0;i<32;i++)
                {
                    float h=Grain(i*47+36*leg+17), a=Grain(i*i*721+161);
                    float dt=Max(0,age-h*.15f);
                    float s=Pulse(0,.041f,.66f,.92f,dt)*(.12f+.51f*a*a);
                    var p=root-Y*4+V(2*Cos(17*i),h,1.78f*Sin(i*7));
                    p+=V(13*Cos(17*i),3+16*h-11*dt,9*Sin(i*7))*dt;
                    p=Vector3.Lerp(p,Centre(t),S(.14f,.92f,dt));
                    chips.Put(CreateScale(.001f+s)*CreateRotationZ(i+8*dt)*CreateRotationY(leg+dt*(12*a-4))
                        *CreateTranslation(p),32*leg+i);
                }
            }
            for(int i=0;i<48;i++)
            {
                float h=Grain(137+i*i*346+site);
                float a=Math.Clamp((age-.28f*Grain(i*431+712))/.79f,0,1);
                var kick=V(7.31f*Sin(i*4),4.13f+13.63f*h,8.71f*Cos(17*i));
                Vector3 Position(float s)=>Vector3.Lerp(root+s*kick-6*s*s*Y,Centre(t),S(.23f,1,s));
                var p=Position(a);
                var q=Position(a+.027f);
                float power=Pulse(0,.03f,.63f,1,a);
                float w=.004f+.032f*power*h;
                rivets.Put(Span(p,q+.0002f*X,w,w),new Vector4(V(4.34f,2.38f,.31f)*power,1),48*site+i);
            }
        }
        chips.Draw(scene,RenderPass.Color);
        rivets.Draw(scene,RenderPass.Color);
    }

    private void Rupture(Ride p)
    {
        float t=p.T;
        foreach(var chunk in fractures)
        {
            float u=Max(0,t-chunk.Release);
            if(u>4.85f && !chunk.Hinged)continue;
            var angular=chunk.Spin*u;
            var position=chunk.Velocity*u-Y*(.5f*Gravity*u*u);
            if(chunk.Hinged)
            {
                float swing=1.36f*(1-Exp(-1.64f*u)*(Cos(3.26f*u)+.51f*Sin(3.26f*u)));
                angular=V(.046f*Sin(u*4)*swing,.061f*Sin(3*u)*swing,chunk.Torque*swing);
                position=Vector3.Zero;
            }
            var rotation=CreateRotationX(angular.X)*CreateRotationY(angular.Y)*CreateRotationZ(angular.Z);
            var pose=CreateTranslation(-chunk.Pivot)*rotation*CreateTranslation(chunk.Pivot+position);
            if(chunk.Hinged && !DrawSlab(chunk,t,ref pose))continue;
            chunk.Shape.Put(pose);
            chunk.Shape.Draw(scene);
        }
        float lift=S(49,54,t);
        float tilt=S(48.95f,50.41f,t);
        if(tilt>0)
        {
            tears.Put(CreateScale(tilt)*CreateRotationZ(lift*.29f)*CreateTranslation(0,lift*Rise,0),0);
            tears.Put(CreateScale(tilt)*CreateRotationY(PI)*CreateTranslation(Gap,0,0),1);
            tears.Draw(scene);
        }
        // Rebar, concrete and hardware leave the same fracture as their parent.
        if(t<Rip)return;
        for(int i=0;i<216;i++)
        {
            var chunk=fractures[i%fractures.Length];
            float age=Math.Clamp(t-chunk.Release-(i%7)*.034f,0,4.81f);
            var pos=chunk.Center+V(1.39f*Sin(i*41),-.46f,1.113f*Cos(i*3))
                +age*(chunk.Velocity+V(3.5f*Sin(i),3.72f+4.53f*Cos(i*4),3.4f*Cos(i)))
                -Y*(Gravity*age*age/2);
            shards.Put(CreateScale(.16f+.128f*(i%6),.23f+.07f*(i%5),.35f+.24f*(i%4))
                *CreateRotationX(i+3.79f*age)*CreateRotationZ(i+2*age)*CreateTranslation(pos),i);
        }
        shards.Draw(scene,RenderPass.Color);
    }
}
