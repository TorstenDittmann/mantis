using static MantisProject.Foundry.Finish;

namespace MantisProject;

internal static partial class Stunt
{
    public const int UnlockTick=3435, RuptureTick=BurstTick+30, ReactorTick=BurstTick+62, FallTick=BurstTick+108;
    public const float RuptureTime=RuptureTick/60f, Reactor=ReactorTick/60f;
    public static Vector3 RuptureCentre=>SkullCenter(At(RuptureTime));
    // The neck breaks first. The weight of the torso dives into the
    // unsupported span, carrying the wing roots and the abdominal rings.
    public static Vector3 HullDrop(float age)
    {
        float fall=Max(0,age);
        return V(-10.7f,-4.09f,-4.61f)*(1-Exp(-fall*fall*2.2f)) - Y*(4.905f*fall*fall);
    }
}

internal sealed partial class Stage
{
    // Store one authoritative pose. Even a seek straight to the wreck uses
    // exactly the geometry of the last live frame, including damaged armour.
    private sealed record WreckSection(Rig Rig,RenderPass Pass,Instance[] Parts,FlightPath[] Motion,bool Fixed);
    private readonly record struct FlightPath(Vector3 Pivot, Vector3 Axis,Vector3 Velocity,
        float Spin,float Start,float Weight)
    {
        public Matrix4x4 Pose(float age)
        {
            float s=Max(0,age-Start);
            float travel=(1-Exp(-s*.83f))/.83f;
            var delta=Velocity*travel + HullDrop(age)*Weight-Y*(4.905f*s*s*(1-Weight));
            return CreateTranslation(-Pivot)*CreateFromAxisAngle(Axis,Spin*travel)*CreateTranslation(Pivot+delta);
        }
    }

    private static FlightPath BreakJoint(string id,int piece,Vector3 p,int seed)
    {
        float a=Grain(139*seed+41),b=Grain(1039*seed+11),c=Grain(seed*seed+143);
        var axis=Unit(V(a-.49f,b-.46f,c-.53f));
        var v=V(-4+13*a,-2+11*b,(c-.5f)*27);
        float delay=.18f*b, speed=1.1f+a*3, weight=.58f;
        switch(id)
        {
            case "head":
                v=V(-4+6*b,2+8*c,(piece%2==0?-1:1)*(5+8*a));
                speed=2.3f+3*c; delay=0;weight=0;break;
            case "mandibles": case "antennae": case "tips": case "jaw": case "impeller":
                delay=.02f;weight=0;v*=1.21f;break;
            case "thorax": case "intakes": case "elytra":
                delay=Reactor-RuptureTime+.08f*a;weight=1;
                if(id=="elytra"){speed=.77f;v=V(-16,6.6f,piece==0?-19:-9);}
                break;
            case "segments":
                delay=piece<5?.034f*(4-piece):.49f+.068f*(piece-5);
                weight=piece<5?.71f:1;
                v=piece<5?v+V(-4,-4,0):V(-6-8*b,-5-4*a,-14-9*c);break;
            case "blades": case "cuttingEdge": case "forefeet":
                // A severed tibia keeps its incandescent cutting strip.
                return new(p,Unit(V(-.36f,.57f,piece==0?1:-1)),
                    V(-5,-3,piece==0?-5:5),1.08f,.037f,.23f);
            case "coxae": case "tibiae": case "talons": case "knees":
                v=V(-5-4*b,-6-3*c,Sign(p.Z)*(7+5*a));weight=.56f;
                delay=.19f+c*.4f;speed=1.21f;
                if(id=="tibiae") {axis=Unit(V(-Sign(p.Z),.21f,.13f));speed=.84f;}
                break;
            case "pylons": case "pivots": case "femora":
                v=V(-8-3*b,-3-5*c,Sign(p.Z)*(3+5*a));speed=.94f;break;
        }
        return new(p,axis,v,speed,delay,weight);
    }

    // Split on irregular seams, assigning each original triangle to one
    // shell. The surface shaders, UVs and vertex normals stay on the pieces.
    private static Mesh? Shell(Mesh source,int part)
    {
        var ix=new List<uint>();
        var index=source.Indices;
        for(int j=0;j<index.Length;j+=3)
        {
            var p=(source.Vertices[index[j]].Position+source.Vertices[index[j+1]].Position+
                source.Vertices[index[j+2]].Position)/3;
            float seam=p.X+.23f*p.Y+.31f*Sin(2.1f*p.Z+3*p.Y);
            int section=(seam>1.02f?4:seam< -1.3f?2:0)+(p.Z>.21f*Sin(1.76f*p.X+4*p.Y)?1:0);
            if(section!=part)continue;
            ix.Add(index[j]);ix.Add(index[j+1]);ix.Add(index[j+2]);
        }
        return ix.Count==0?null:new Mesh(source.Vertices,ix.ToArray()){
            Surface=source.Surface,Material=source.Material,Shading=source.Shading,Maps=source.Maps,Uv1=source.Uv1
        };
    }

    private readonly List<WreckSection> wreckage=[];
    private void CaptureWreck()
    {
        int start=scene.Batches.Count,seed=0;
        TransformBridge(At(RuptureTime));
        foreach(var group in scene.Batches.Skip(start).GroupBy(b=>b.Instances))
        {
            string id=group.First().Id!;
            if(id is "beacons" or "throat" or "arc") continue;
            var surfaces=group.Select(b=>b.Mesh).ToArray();
            void Keep(Mesh[] meshes,Instance[] parts,int first,bool anchored)
            {
                if(meshes.Length==0 || parts.Length==0)return;
                var paths=new FlightPath[parts.Length];
                for(int i=0;i<parts.Length;i++)
                    paths[i]=BreakJoint(id,i+first,parts[i].Model.Translation,++seed);
                var rig=new Rig(anchored?"bridgeSupports":"broken-"+id,meshes,parts.Length);
                wreckage.Add(new(rig,group.First().Passes,parts,paths,anchored));
            }
            if(id is "head" or "thorax")
            {
                for(int piece=0;piece<6;piece++)
                    Keep(surfaces.Select(m=>Shell(m,piece)).OfType<Mesh>().ToArray(),[..group.Key],piece,false);
            }
            else if(id is "pylons" or "pivots")
            {
                // These two batches also contain the four permanent piers.
                bool Fixed(int i)=>id=="pylons"?i%5<2:i%4==3;
                Keep(surfaces,group.Key.Where((_,i)=>Fixed(i)).ToArray(),0,true);
                Keep(surfaces,group.Key.Where((_,i)=>!Fixed(i)).ToArray(),0,false);
            }
            else Keep(surfaces,[..group.Key],0,false);
        }
        scene.Batches.RemoveRange(start,scene.Batches.Count-start);
    }

    private void Wreck(Ride p,Camera cam)
    {
        if(wreckage.Count==0)CaptureWreck();
        pressure=default;
        var off=LocalLight.Point(Vector3.Zero,Vector3.Zero,1);
        lights[8]=lights[9]=off;
        for(int i=1;i<=20;i++)if(i is <4 or >6)lights[^i]=off;
        float age=p.T-RuptureTime;
        foreach(var section in wreckage)
        {
            if(age>4.48f && !section.Fixed)continue;
            for(int i=0;i<section.Parts.Length;i++)
            {
                var part=section.Parts[i];
                var pose=section.Fixed?part.Model:part.Model*section.Motion[i].Pose(age);
                section.Rig.Put(pose,part.Color,i);
            }
            section.Rig.Draw(scene,section.Pass);
        }
        if(age<4.48f)Meltdown(p.T,cam);
    }

    // A detonation at the face, then failures down the neck, at both
    // shoulders and through the reactor. Trails keep their birth positions.
    private readonly record struct Failure(Vector3 Centre,float Delay,float Size);
    private static Failure[] Failures()
    {
        var head=RuptureCentre;
        var basePose=BodyPose(At(RuptureTime),0);
        var spine=Vector3.Transform(V(-4.9f,.92f,0),basePose);
        var neck=Vector3.Lerp(head,spine,.49f);
        const float when=Reactor-RuptureTime;
        return [
            new(head,0,4.4f),new(head+V(-1.4f,1.6f,-2),.137f,3.46f),
            new(neck+V(-1.3f,-1.9f,-1.7f),.28f,3.28f),
            new(neck+V(1,.31f,2.26f),.39f,3.21f),
            new(spine+HullDrop(when),when,4.17f),
            new(basePose.Translation+HullDrop(.74f),.74f,4.8f),
            new(basePose.Translation+HullDrop(.98f)+V(-1,0,-3.7f),.98f,3.29f),
            new(V(9.64f,2.2f,-1.64f),FallTick/60f-RuptureTime,4.91f)
        ];
    }
    private readonly Failure[] ruptures=Failures();

    private void Meltdown(float t,Camera cam)
    {
        var forward=Unit(cam.Target-cam.Eye);
        var right=Unit(Vector3.Cross(forward,Y));
        var up=Vector3.Cross(right,forward);
        var facing=new Matrix4x4(right.X,right.Y,right.Z,0, up.X,up.Y,up.Z,0,
            forward.X,forward.Y,forward.Z,0, 0,0,0,1);
        for(int i=0;i<ruptures.Length;i++)
        {
            var (centre,delay,radius)=ruptures[i];
            float elapsed=t-RuptureTime-delay;
            float beam=elapsed<0?0:Exp(-elapsed*5.13f)*(.96f+.14f*Sin(52*elapsed));
            lights[^(13+i)]=LocalLight.Point(centre+V(.3f,-1,1.4f),V(2350,438,57)*beam,28);
            for(int j=0;j<7;j++)
            {
                int id=i*7+j;
                float h=Grain(id*11+1321), k=Grain(id*71+47);
                float a=Max(0,elapsed-j*.019f);
                float u=a*(.74f+.13f*k);
                float angle=Tau*h;
                float spread=(1-Exp(-4.1f*a))*radius;
                var drift=V(Cos(angle),k+.08f,Sin(angle));
                var pos=centre+drift*spread*(j==0?.09f:1.09f)+Y*(a*a*2.39f);
                float size=radius*(j==0?1.14f:.41f+.43f*k)*(1-Exp(-a*18))*(1+.43f*a);
                size=u>.81f?.001f:Max(.001f,size);
                fireballs.Put(CreateScale(size*1.17f,size*(.78f+.54f*h),size)
                    *CreateRotationZ(angle)*CreateTranslation(pos),new Vector4(u<=0?1:u,pos.X,pos.Y,pos.Z),id);
            }
            for(int j=0;j<HotMetal;j++)
            {
                int id=i*HotMetal+j;
                float h=Grain(id*id+373), k=Grain(121*id+113), azimuth=Tau*Grain(id*31+93);
                float a=Max(0,elapsed-.26f*h*h);
                var v=V(1.3f+Cos(azimuth)*12,25*k-6,Sin(azimuth)*17)*(1.65f-h);
                float distance=(1-Exp(-a*1.21f))/.81f;
                var pos=centre+v*distance-4.905f*a*a*Y;
                float life=Pulse(0,.034f,.22f+1.09f*h,1.44f+1.34f*h,a);
                float w=.0001f+(.007f+.03f*k)*life;
                var flow=v*Exp(-1.21f*a)-9.81f*a*Y;
                var tint=j%6==0?V(.2f,.84f,1.5f):V(3.19f,.49f,.043f);
                embers.Put(Span(pos,pos-flow*(.021f+.083f*h),w,w),new Vector4(tint*life,1),id);
                if(j<18)
                {
                    float size=.001f+(.095f+.58f*k)*Pulse(0,.039f,1.44f,2.61f,a);
                    splinters.Put(CreateScale(size,.47f*size,size)*CreateRotationY(a*11+id)*CreateRotationX(k*17-h*17*a)
                        *CreateTranslation(pos),i*18+j);
                }
                if(j>=Plumes)continue;
                float s=Max(0,elapsed-.019f*j);
                float u=Min(s,.83f);
                float length=radius*(.51f+1.4f*k);
                var fog=centre+v*(.56f*u-.26f*u*u)+Y*s*(2.2f+3.1f*h);
                float thickness=1.26f*Pulse(.04f,.22f,.85f,2.84f,s);
                var pose=CreateScale(length*(.55f+s),length*(.67f+s),1)*CreateRotationZ(3*h+s*k)*facing;
                soot.Put(pose with{Translation=fog},new Vector4(s,id*.137f,4.6f,thickness),i*Plumes+j);
            }
        }
        embers.Draw(scene,RenderPass.Color);
        splinters.Draw(scene);
        soot.Draw(scene,RenderPass.Transparent);
        fireballs.Draw(scene,RenderPass.Transparent);
    }
}
