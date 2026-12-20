namespace MantisProject;

internal static partial class Stunt
{
    public const int UnlockTick=3435, EngulfTick=3696, GoneTick=3822;
    public const float Engulf=EngulfTick/60f, Consumed=GoneTick/60f;
    public static readonly Vector3 Sink=V(5.8f,8.95f,-.23f);
    public static Vector3 Centre(float t)=>Vector3.Lerp(Trap,Sink,S(Engulf,Consumed,t));
}

// CPU counterpart of Art/tidal.glsl for socket lights and framing checks.
// Evaluate from the unwarped pose each time, including after a direct seek.
public readonly struct TidalField(float time)
{
    private readonly float phase=Math.Clamp((time-Engulf)/(Consumed-Engulf),0,1);
    public readonly Vector3 Origin=Centre(time);

    public Vector3 Map(Vector3 point)=>Map(point,out _);

    internal Vector3 Map(Vector3 point,out float remaining)
    {
        var d=point-Trap;
        float delay=Min(.6f,.012f*d.Length());
        float h=S(delay,delay+.4f,phase);
        remaining=1-h;
        float twist=1.17f*h+2.62f*h*h+.085f*S(0,.61f,phase);
        var spin=CreateRotationX(1.15f*h)*CreateRotationZ(twist);
        return Origin+Vector3.TransformNormal(d,spin)*(remaining*(1+.025f*S(.13f,.58f,phase)));
    }
}

internal sealed partial class Stage
{
    private readonly Rig columns, bearings;
    private readonly SurfaceShader tidalSteel, tidalShell, tidalEyes, tidalSmoke;
    private readonly Dictionary<Mesh,Mesh> tidalMeshes=[];

    // Long spars were two triangles across an entire wing. Split long
    // edges once in model space so the GPU can bend them around the rim.
    private static Mesh Refine(Mesh mesh,string id,ShaderMaterial material)
    {
        var scale=id switch
        {
            "pylons" or "prothorax"=>V(19,2,2),
            "blades"=>V(Sickle,2.74f,1.74f),
            "segments"=>V(4,3.4f,4.52f),
            "elytra"=>V(1.17f,.73f,.52f),
            "coxae" or "tibiae" or "thorax" or "femora" or "cuttingEdge"=>Vector3.One,
            _=>Vector3.Zero
        };
        if(scale==Vector3.Zero)
            return new Mesh(mesh.Vertices,mesh.Indices){Shading=material,Maps=mesh.Maps,Uv1=mesh.Uv1};
        var vertices=new List<Vertex>(mesh.Vertices);
        var uv=mesh.Uv1==null?null:new List<Vector2>(mesh.Uv1);
        var triangles=new List<uint>(mesh.Indices.Length);
        var mids=new Dictionary<(int,int),int>();
        float Length2(int a,int b)=>((vertices[a].Position-vertices[b].Position)*scale).LengthSquared();
        void Split(int a,int b,int c)
        {
            float ab=Length2(a,b),bc=Length2(b,c),ca=Length2(c,a);
            if(Max(ab,Max(bc,ca))<1.65f)
            {
                triangles.Add((uint)a); triangles.Add((uint)b); triangles.Add((uint)c);
                return;
            }
            if(bc>ab && bc>=ca)(a,b,c)=(b,c,a);
            else if(ca>ab)(a,b,c)=(c,a,b);
            var key=a<b?(a,b):(b,a);
            if(!mids.TryGetValue(key,out int mid))
            {
                var x=vertices[a]; var y=vertices[b];
                mids[key]=mid=vertices.Count;
                vertices.Add(new((x.Position+y.Position)*.5f,(x.Normal+y.Normal)*.5f,
                    (x.Color+y.Color)*.5f,(x.UV+y.UV)*.5f));
                if(uv!=null)uv.Add((uv[a]+uv[b])*.5f);
            }
            Split(a,mid,c); Split(mid,b,c);
        }
        var ix=mesh.Indices;
        for(int j=0;j<ix.Length;j+=3)Split((int)ix[j],(int)ix[j+1],(int)ix[j+2]);
        return new Mesh(vertices.ToArray(),triangles.ToArray())
            {Shading=material,Maps=mesh.Maps,Uv1=uv?.ToArray()};
    }

    private Mesh TidalMesh(Mesh mesh,string id)
    {
        if(tidalMeshes.TryGetValue(mesh,out var warped))return warped;
        var shader=mesh.Shading?.Shader.Name switch
        {
            "carapace"=>tidalShell, "ommatidia"=>tidalEyes, "soot"=>tidalSmoke,
            null=>tidalSteel,
            var other=>throw new InvalidOperationException($"Missing tidal vertex stage for {other}")
        };
        var material=shader.CreateMaterial(mesh.Material!.Value)
            .With("sourcePoint",new Vector4(Trap,Engulf))
            .With("sinkPoint",new Vector4(Sink,Consumed));
        return tidalMeshes[mesh]=Refine(mesh,id,material);
    }

    private void Mantis(Ride p,Camera cam)
    {
        float t=p.T;
        // The four fixed supports share the arm truss design, but only
        // the machine and its damaged vents lie inside the moving field.
        columns.Draw(scene);
        Bearings(t);
        int start=scene.Batches.Count;
        if(t<Consumed)
        {
            TransformBridge(p);
            Afterburn(cam,t);
            if(t<=Engulf)return;
            // The vertex program moves points outside the bind-pose boxes.
            var bounds=new BatchBounds(Trap-new Vector3(80),Trap+new Vector3(80));
            for(int j=start;j<scene.Batches.Count;j++)
            {
                var batch=scene.Batches[j];
                scene.Batches[j]=batch with {Mesh=TidalMesh(batch.Mesh,batch.Id!),Bounds=bounds};
            }
        }
        pressure=default;
        var field=new TidalField(t);
        LocalLight PullLight(LocalLight light)
        {
            if(t>=Consumed)return LocalLight.Point(Vector3.Zero,Vector3.Zero,1);
            var point=field.Map(light.Position,out float size);
            return LocalLight.Point(point,light.Intensity*(size*size),Max(.1f,light.Range*size));
        }
        for(int i=8;i<=11;i++)lights[i]=PullLight(lights[i]);
        // Skip the deck and loose obstacles, which have their own lamps.
        for(int i=1;i<=20;i++)
            if(i is <=3 or >=7 and <=10 or >=13)lights[^i]=PullLight(lights[^i]);
        // Raking light travels down the two spars into the last coil.
        float flare=Pulse(61.89f,62.58f,63.21f,63.64f,t);
        if(flare>0)
        {
            var wingsPose=WingPose(p,BodyPose(p,origin),1);
            var streak=field.Map(Vector3.Transform(V(29,-1,1),wingsPose));
            LocalLight Rim(LocalLight previous,Vector3 offset,Vector3 color,float radius) =>
                LocalLight.Point(Vector3.Lerp(previous.Position,streak+offset,flare),
                    Vector3.Lerp(previous.Intensity,color,flare),float.Lerp(previous.Range,radius,flare));
            lights[^1]=Rim(lights[^1],V(-5,3,5),V(3211,697,211),29);
            lights[^3]=Rim(lights[^3],V(8,4,-2),V(389,1784,2637),24);
        }
        float rim=S(Engulf,Engulf+.64f,t);
        lights[^9]=lights[^9] with {Intensity=lights[^9].Intensity*(1+5*rim)};
        lights[^7]=lights[^7] with {Intensity=lights[^7].Intensity*(1+2*rim)};
    }
}
