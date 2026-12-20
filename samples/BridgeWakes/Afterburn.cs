using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private const int Plumes=19, HotMetal=38;
    private readonly Rig soot, embers;
    private readonly record struct Leak(Vector3 Point,Vector3 Direction);
    // Sample each torn duct at the time of emission. Detached exhaust hangs in
    // world space while the limb swings away. The ring is a cache, so a cut,
    // skipped display frame or replay can reconstruct the exact same wake.
    private readonly (int Tick,Leak Leak)[,] vents=new (int,Leak)[8,128];
    private Leak VentAt(int slot,int tick)
    {
        ref var item=ref vents[slot,tick%128];
        if(item.Tick!=tick)
        {
            var basis=AtContact(slot,tick/60f);
            var lip=Vector3.Transform(V(-.59f,.52f,.73f),basis);
            item=(tick,new(lip,Unit(Vector3.TransformNormal(Z,basis))));
        }
        return item.Leak;
    }

    private static Rig PlumeMesh(Assets assets)
    {
        var m=new Model();
        m.Panel(Gas,Vector3.One,Vector3.Zero,X,Y);
        var shader=assets.Surface("soot").CreateMaterial(new(Vector4.One,0,1));
        return new("soot",m.Build([],(_,mesh)=>new Mesh(mesh.Vertices,mesh.Indices)
        {
            Shading=shader, Maps=new SurfaceMaps(Alpha:AlphaMode.Blend) {DoubleSided=true},
            Uv1=mesh.Vertices.Select(v=>v.UV).ToArray()
        }),8*Plumes);
    }

    private void Afterburn(Camera cam,float t)
    {
        if(t<Detonation[0]/60f)return;
        var forward=Unit(cam.Target-cam.Eye);
        var right=Unit(Vector3.Cross(forward,Y));
        var up=Vector3.Cross(right,forward);
        var facing=new Matrix4x4(right.X,right.Y,right.Z,0, up.X,up.Y,up.Z,0,
            forward.X,forward.Y,forward.Z,0, 0,0,0,1);
        int tick=(int)Floor(t*60+.0001f);
        for(int i=0;i<8;i++)
        {
            int when=Detonation[i];
            float scale=i is 3 or 4?.5f:i is 0 or 7?1.52f:1.13f;
            // Narrow copper core, shredded grey edges. The wing roots vent
            // more heavily than the cheek seals. Wind curls up out of the canyon.
            for(int n=0;n<Plumes;n++)
            {
                int birth=when+6*n;
                if(birth<=tick)birth+=((tick-birth)/(6*Plumes))*(6*Plumes);
                int id=i*Plumes+n;
                var leak=VentAt(i,birth);
                float a=Max(0,t-birth/60f);
                float phase=1.73f*i+.013f*(birth%533);
                float curl=Cos(17.3f*phase);
                float heat=.37f+1.3f*Exp(-.91f*Max(0,(birth-when)/60f));
                float size=scale*(1.48f+5.12f*S(0,1.71f,a)+1.95f*(1-Exp(-6.1f*a)))*(1+.21f*curl);
                float alpha=(.89f-.73f*S(60.27f,61.1f,t))*Pulse(0,.094f,.61f,1.86f,a)*(.83f+.17f*Sin(phase*4.2f));
                var drift=V(2.57f+1.09f*curl,4.22f+1.32f*a+1.1f*Sin(phase*7.5f),1.09f*Sin(phase*13.7f));
                var centre=leak.Point+leak.Direction*(scale*2.45f*(1-Exp(-3.4f*a)))+drift*a;
                var pose=CreateScale(size,size*1.19f,1)*CreateRotationZ(.46f*curl*a+id)*facing;
                soot.Put(pose with { Translation=centre },new Vector4(a,phase,heat,alpha),id);
            }
            // Intermittent showers from a damaged bus. Each trace starts at
            // a real vent, inherits its motion, then falls free under gravity.
            for(int n=0;n<HotMetal;n++)
            {
                int id=i*HotMetal+n;
                int start=when+(n<19?n/2:14+(n-19)/2);
                int period=39+i%4*3;
                int birth=start+Math.Max(0,(tick-start)/period)*period;
                var leak=VentAt(i,birth);
                float dt=Max(0,t-birth/60f);
                float phase=id*17.71f+birth*.47f;
                float lifetime=.5f+.26f*Sin(1.39f*phase);
                float d=Min(lifetime,dt);
                var drift=(leak.Point-VentAt(i,birth-1).Point)*22;
                var velocity=drift+leak.Direction*(4.34f+3.75f*Sin(phase))
                    +V(7.21f*Cos(phase),1.65f+6.49f*Sin(phase*1.83f),6.7f*Sin(phase*.76f));
                var tip=leak.Point+velocity*d-Y*(.5f*Gravity*d*d);
                float life=Pulse(0,.023f,.49f,1,dt/lifetime);
                float width=.002f+scale*life*(.057f+.025f*Cos(1.81f*phase));
                var axis=velocity-Y*Gravity*d;
                var tail=tip-axis*(.012f+.051f*life);
                var color=n%7==0 ? V(1.42f,4.51f,15.2f) : V(8.3f,2.49f,.51f);
                embers.Put(Span(tail,tip,width,width),new Vector4(color*life,1),id);
            }
        }
        embers.Draw(scene,RenderPass.Color);
        soot.Draw(scene,RenderPass.Transparent);
    }
}
