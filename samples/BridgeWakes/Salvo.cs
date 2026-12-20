using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal static partial class Stunt
{
    // Film cues are ticks, so a shot, its ignition and its sound start on the
    // same frame on both hosts. A pair of housings opens beside the fairing.
    public const int Arm=1818;
    public static readonly int[] Ignition=[1836,1845,1854,1863,1872,1881,1890,1899];
    public static readonly int[] Detonation=[1980,1991,2012,2024,2049,2059,2081,2093];
    public static readonly string[] ArmorZones = [
        "starboard wing", "starboard femur", "starboard thorax", "starboard cheek",
        "port cheek", "port thorax", "port femur", "port wing"
    ];
    public static float Deploy(float t)=>Pulse(Arm/60f,30.58f,31.78f,32.28f,t);
    public static Vector3 Jolt(float t)
    {
        var jolt=Vector3.Zero;
        for(int i=0;i<Detonation.Length;i++)
        {
            float dt=t-Detonation[i]/60f;
            if(dt<=0||dt>1.2f)continue;
            float impulse=Pulse(0,.171f,.179f,.449f,dt)*.55f-.11f*Pulse(.35f,.51f,.54f,.72f,dt);
            float weight=i is 3 or 4?1.23f:i is 0 or 7?.56f:.86f;
            jolt+=impulse*weight*V(2.02f,-1.11f,(i<4?-1:1)*2.37f);
        }
        return jolt;
    }
    public static float FlightFraction(int index,float t)
    {
        float u=Math.Clamp((t*60-Ignition[index])/(Detonation[index]-Ignition[index]),0,1);
        // The following darts gain on the lead pair before spreading out
        // for their individual attack runs. Keep the speed positive throughout.
        float gain=index switch {0=>0,1=>.063f,2=>.158f,3=>.215f,4=>.239f,_=>.25f};
        return u+gain*Sin(PI*u);
    }
    public static float Progress(float u)=>u*(.104f+.896f*u);
    // A high, lofted route clears the train, overhead signs and suspension wires.
    public static Vector3 PlumeArc(int index,float u)
    {
        float fan=Sin(PI*u);
        float roll=Tau*u+index;
        return fan*V(0,63+5.3f*(index/2)+4*Cos(roll),
            float.Lerp((index%2==0?1:-1)*(17+3*(index/2)+3.1f*Sin(roll)),
                (index<4?1:-1)*(41+8*Math.Min(index,7-index)),S(.56f,.96f,u)));
    }
    public static int FiredAt(int tick)=>Ignition.Count(i=>i<=tick);
    public static int HitsAt(int tick)=>Detonation.Count(i=>i<=tick);
}

internal sealed partial class Stage
{
    private readonly Rig bays, stays, fireballs, splinters;
    private readonly Rocket[] rockets;
    private static Vector3 Chamber(int slot)=>V(.14f,slot<2?.038f:-.038f,(slot%2==0?1:-1)*.038f);
    private static Matrix4x4 Launcher(Ride p,int side)
    {
        float open=Deploy(p.T);
        return CreateScale(1,1,side)*CreateRotationY(-side*.27f*open)
            *CreateRotationZ(.13f+.24f*open)
            *CreateTranslation(1.29f,.356f+.079f*open,side*(.289f+.213f*open))*p.Chassis;
    }

    private static Model Bay()
    {
        var m=new Model();
        m.Loft(Alloy,Dark,Y,8,(V(-.224f,0,0),.049f,.046f),(V(-.135f,0,0),.102f,.096f),
            (V(.102f,0,0),.099f,.097f),(V(.147f,0,0),.084f,.085f));
        // Milled side panel, reflector strip and louvres on the aft duct.
        m.Loft(Paint,V(.57f,.021f,.017f),Y,8,(V(-.219f,.019f,.039f),.017f,.013f),
            (V(-.072f,.037f,.058f),.081f,.046f),(V(.101f,.042f,.068f),.066f,.034f),
            (V(.14f,.064f,.051f),.024f,.029f));
        m.Beam(Plasma,Blue,V(-.143f,.02f,.091f),V(.128f,.044f,.103f),.007f,.005f);
        m.Beam(Steel,Edge,V(-.16f,-.059f,.063f),V(.11f,-.074f,.081f),.012f,.015f);
        for(int j=0;j<7;j++)
        {
            var a=V(-.124f+.028f*j,.071f,.096f);
            m.Beam(Brushed,Gun,a,a+V(.021f,.04f,-.029f),.014f,.012f);
            m.Tube(Alloy,Iron,a-.089f*Y,a-.089f*Y+Z*.012f,.006f,6);
        }
        for(int i=0;i<4;i++)
        {
            var q=Chamber(i);
            m.Tube(Brushed,Iron,q-.055f*X,q+.036f*X,.038f,16);
            m.Sleeve(Amber,Brass,q,X,.024f,.0386f,.029f,.0386f,0,1,14);
            m.Tube(Enamel,Dark,q+.036f*X,q+.037f*X,.029f,18);
            m.Tube(Brushed,Iron,q-.345f*X,q-.283f*X,.031f,12);
            m.Tube(Alloy,Dark,q-.346f*X,q-.345f*X,.025f,12);
        }
        return m;
    }

    private static Model Dart()
    {
        var m=new Model();
        m.Loft(Brushed,Ivory,Y,12,(-X*.197f,.018f,.018f),(-X*.15f,.025f,.025f),
            (.076f*X,.025f,.025f),(.134f*X,.004f,.004f));
        m.Tube(Enamel,Fire,.032f*X,.072f*X,.026f,12);
        m.Tube(Ice,Ivory,-.21f*X,-.196f*X,.028f,12);
        for(int i=0;i<4;i++)
        {
            var v=i switch{0=>Y,1=>Z,2=>-Y,_=>-Z};
            m.Beam(Alloy,Gun,-.074f*X,-.18f*X+.059f*v,.013f,.013f);
        }
        return m;
    }

    private sealed class Rocket(int index,Rig dart,Rig exhaust,Vector3 origin,Vector3 aim)
    {
        public readonly float Start=Ignition[index]/60f, End=Detonation[index]/60f;
        public Vector3 Target => aim;
        private readonly int side=index%2==0?1:-1;
        public Vector3 Path(float t)
        {
            float u=FlightFraction(index,t);

            // Alternating arcs split out to both sides, then converge on
            // the eight moving armour mounts. No steering state to reset.
            var outward=Vector3.Lerp(origin,Target,Progress(u))+PlumeArc(index,u);
            float age=t-Start;
            if(age<=0)return origin;
            if(age>=.143f)return outward;
            var mount=Launcher(At(t),side);
            var eject=Vector3.Transform(Chamber(index/2)+X*(.044f+age*(12.5f+92*age)),mount);
            return Vector3.Lerp(eject,outward,S(.041f,.143f,age));
        }
        private readonly List<ParticleEmitter> bursts=[];
        private ParticleEmitter? trail;
        private float sampled;
        public void Prepare()
        {
            uint seed=(uint)(9103+index);
            trail=new(new ParticleEffect
            {
                Capacity=685,Rate=760,Duration=End-Start,Shape=ParticleShape.Sphere,ShapeSize=new(.046f),
                Speed=new(.05f,1.15f),Spread=2.86f,Gravity=V(-.33f,1.61f,.72f),
                Lifetime=new(.44f,.97f),Look=ParticleLook.Glow,SoftDistance=.19f,Size=new(.37f,.71f),
                SizeCurve=new(.39f,1.08f,1.63f,2.91f),Opacity=new(.36f,.21f,.054f,0),
                StartColor=V(1.7f,1.48f,1.26f),EndColor=V(.14f,.26f,.41f)
            },seed,origin,Start);
            sampled=Start;
            bursts.Add(new(new ParticleEffect
            {
                Capacity=90,Bursts=[new(0,82)],Shape=ParticleShape.Sphere,ShapeSize=new(.047f),
                Speed=new(28,38),Direction=Unit(V(1,.13f,.112f*side)),Spread=.129f,Gravity=-Y,Lifetime=new(.014f,.059f),
                Size=new(.004f,.021f),Stretch=.004f,StartColor=V(14,7,1.39f),EndColor=V(2,.26f,.06f)
            },seed+31,origin,Start));
            // A brief flash, expanding incandescent fuel, fast metallic
            // fragments and a much slower plume of backlit soot.
            bursts.Add(new(new ParticleEffect
            {
                Capacity=124,Bursts=[new(0,61),new(.074f,38),new(.139f,21)],
                Shape=ParticleShape.Sphere,ShapeSize=new(.63f),Direction=Unit(Breaks[index].Normal+Y*.57f),
                Spread=2.03f,Speed=new(2,14),Drag=2.73f,Gravity=Y*7,
                Size=new(.45f,1.85f),Lifetime=new(.116f,.42f),
                SizeCurve=new(.74f,1.93f,1.34f,.37f),Opacity=new(.38f,.19f,.081f,0),
                StartColor=V(8,2.05f,.29f),EndColor=V(.94f,.031f,.003f),SoftDistance=.43f
            },seed+71,aim,End));
            bursts.Add(new(new ParticleEffect
            {
                Capacity=370,Bursts=[new(0,291),new(.091f,74)],Shape=ParticleShape.Sphere,ShapeSize=new(.51f),
                Direction=Breaks[index].Normal,Spread=1.98f,Speed=new(8,44),Lifetime=new(.19f,1.03f),Size=new(.029f,.116f),
                Gravity=-Y*15,Drag=1.74f,Stretch=.029f,StartColor=V(15,7.21f,1.18f),EndColor=V(.84f,.05f,.02f)
            },seed+100,aim,End));
            bursts.Add(new(new ParticleEffect
            {
                Capacity=92,Bursts=[new(.043f,54),new(.16f,33)],Shape=ParticleShape.Sphere,ShapeSize=new(1.23f),
                Direction=Unit(Breaks[index].Normal*.69f+Y),Spread=1.71f,Speed=new(3,12),
                Lifetime=new(.54f,2.31f),Gravity=V(-1.8f,6.75f,2.9f),Drag=.96f,
                Look=ParticleLook.Lit,SoftDistance=1.29f,Size=new(.74f,2.47f),
                StartColor=V(.139f,.075f,.045f),EndColor=V(.041f,.056f,.069f),
                Opacity=new(.15f,.42f,.18f,0),SizeCurve=new(.49f,1.74f,2.31f,2.91f)
            },seed+187,aim,End));
        }

        public void Draw(Stage stage,float t)
        {
            var scene=stage.scene;
            int lamp=13+index;
            float age=t-Start;
            float hit=t-End;
            var pos=Path(t);
            if(age<0 || hit>2.7f)
            {
                stage.lights[^lamp]=LocalLight.Point(pos,Vector3.Zero,1);
                return;
            }
            if(hit<0)
            {
                var dir=Unit(Path(t+.001f)-Path(t-.001f));
                dart.Put(Span(pos,pos+dir,1,1));
                dart.Draw(scene);
                float size=S(0,.09f,age);
                var jet=pos-dir*(.019f+.192f*size);
                float jetLength=Min(.014f+age*8.31f,.021f+size*(1.31f+14*S(.21f,.96f,age)+.27f*Cos(84*t)));
                float width=.16f+.43f*size+4.19f*S(.18f,.92f,age);
                // Keep the hot core visible on the crane over the viaduct.
                float climb=Pulse(31.48f,31.83f,32.35f,32.74f,t);
                width*=1+1.07f*climb;
                jetLength*=1+1.37f*climb;
                exhaust.Put(Span(jet,jet-dir*jetLength,width,width),
                    new Vector4(3.6f,2.1f,1.36f,1));
                exhaust.Draw(scene,RenderPass.Transparent);
                stage.lights[^lamp]=LocalLight.Point(pos-dir*.37f,V(24,8.71f,2.8f)*(.49f+size*2),5+size*3);
            }
            else
            {
                float blast=Exp(-6.1f*hit)*(1+.17f*Sin(45*hit));
                stage.lights[^lamp]=LocalLight.Point(Target+Breaks[index].Normal,V(974,233,33)*blast,21);
            }
            // Resample the curved trail even if the renderer skips an update.
            var smoke=trail!;
            if(sampled>t)
            {
                sampled=Start;
                smoke.Position=Path(Start);
                smoke.Advance(Start);
            }
            while(sampled<Min(t,End))
            {
                sampled=Min(t,sampled+1/120f);
                smoke.Position=Path(sampled);
                smoke.Advance(sampled);
            }
            smoke.Advance(t);
            smoke.Draw(scene);
            foreach(var e in bursts){e.Advance(t);e.Draw(scene);}
        }
    }

    private static Rocket[] BuildSalvo(Func<string,Model,int,Rig> part, ShaderMaterial flux)
    {
        var missiles=new Rocket[Ignition.Length];
        var jet=new Model();
        jet.Sleeve(Gas,Ivory,Vector3.Zero,X,0,.027f,.14f,.067f,0,.14f,14);
        jet.Sleeve(Gas,Ivory,Vector3.Zero,X,.14f,.067f,.68f,.08f,.14f,.68f,14);
        jet.Sleeve(Gas,Ivory,Vector3.Zero,X,.68f,.08f,1,.013f,.68f,1,14);
        var plume=jet.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
        {
            Shading=flux, Maps=new SurfaceMaps(Alpha:AlphaMode.Blend) {DoubleSided=true},
            Uv1=m.Vertices.Select(v=>v.UV).ToArray()
        });
        for(int j=0;j<missiles.Length;j++)
        {
            int side=j%2==0?1:-1;
            var muzzle=Vector3.Transform(Chamber(j/2)+.044f*X,Launcher(At(Ignition[j]/60f),side));
            var endpoint=AimPoint(j);
            var rocket=new Rocket(j,part("rocket",Dart(),1),new Rig("ignition",plume),muzzle,endpoint);
            rocket.Prepare();
            missiles[j]=rocket;
        }
        return missiles;
    }

    private void Salvo(Ride p,bool near)
    {
        if(near)
        {
            for(int j=0;j<2;j++)
            {
                int side=Sides[j];
                var rack=Launcher(p,side);
                bays.Put(rack,j);
                for(int n=0;n<2;n++)
                {
                    var a=V(1.17f+n*.15f,.34f,.19f*side);
                    stays.Put(Span(p.World(a),Vector3.Transform(V(-.11f+n*.138f,-.027f,-.043f),rack),1,1),2*j+n);
                }
            }
            stays.Draw(scene);
            bays.Draw(scene);
        }
        foreach(var rocket in rockets) rocket.Draw(this,p.T);
        if(p.T<rockets[0].End || p.T>rockets[^1].End+2)return;
        for(int i=0;i<rockets.Length;i++)
        {
            var shot=rockets[i];
            for(int j=0;j<7;j++)
            {
                int id=7*i+j;
                float age=p.T-shot.End-j*.013f;
                float phase=6.57f*id;
                var v=Breaks[i].Normal*.58f+V(-.47f-.73f*Sin(phase),.32f+Sin(id*17.5f),Cos(3.4f*id)*1.32f);
                float s=Max(0,age);
                float spread=(1-Exp(-3.9f*s))*2.62f;
                var pos=shot.Target+v*spread+Y*(3.46f*s*s);
                float size=(j==0?3.34f:1.96f+.92f*Sin(17.1f*id))*(1-Exp(-17*s))*(1+.49f*s);
                if(age<=0||age>.87f)size=.001f;
                fireballs.Put(CreateScale(size*1.29f,size*(1.04f+.42f*Cos(id*6.81f)),size)*CreateRotationZ(7.7f*id)*CreateTranslation(pos),
                    new Vector4(age<=0?1:age,pos.X,pos.Y,pos.Z),id);
            }
            for(int j=0;j<18;j++)
            {
                int id=18*i+j;
                float s=p.T-shot.End;
                var v=Breaks[i].Normal*11+V(-9-11*Sin(id*1.5f),6+13*Cos(4.51f*id),15*Sin(15.12f*id));
                var pos=shot.Target+v*((1-Exp(-1.26f*Max(0,s)))/1.26f)-4.905f*Y*Max(0,s)*Max(0,s);
                float h=s<=0?.001f:(.09f+.086f*(id%6))*(1-S(1.24f,1.93f,s))+.001f;
                splinters.Put(CreateScale(h,.59f*h,h)*CreateRotationY(s*8+id)*CreateRotationX(id+s*16)*CreateTranslation(pos),id);
            }
        }
        splinters.Draw(scene);
        fireballs.Draw(scene,RenderPass.Transparent);
    }
}
