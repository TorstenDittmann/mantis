namespace MantisProject;

internal static partial class Stunt
{
    public const int UnlockTick=3435, EngulfTick=3696, GoneTick=3774;
    public const float Engulf=EngulfTick/60f, Consumed=GoneTick/60f;
    public static Vector3 Centre(float t)=>Trap+V(-3.46f,4.27f,-.23f)*S(Infall,Consumed,t);
    public static float Capture(float t)=>S(Engulf,Consumed,t);
}

internal sealed partial class Stage
{
    // Every mesh of a moving joint shares a single transformed instance
    // buffer. Keep the walking rig animated all the way to the horizon.
    private readonly Dictionary<Instance[],DynamicInstances> infalling=[];
    private readonly HashSet<Instance[]> moved=[];
    private readonly Rig columns, bearings;

    private void Mantis(Ride p,Camera cam)
    {
        float t=p.T;
        int start=scene.Batches.Count;
        if(t<Consumed)
        {
            TransformBridge(p);
            Afterburn(cam,t);
            if(t<=Engulf)return;
        }
        // The mouth, joint and damage lights go dark with the machine.
        pressure=default;
        var off=LocalLight.Point(Vector3.Zero,Vector3.Zero,1);
        lights[8]=lights[9]=off;
        for(int i=1;i<=20;i++)if(i is <4 or >6)lights[^i]=off;
        if(t>=Consumed)
        {
            columns.Draw(scene);
            bearings.Draw(scene);
            return;
        }

        // Apply one continuous tidal deformation about the trapped cell.
        // Every contact point maps to one point, even across two different
        // materials or two parts of a hinge. No individual part detaches.
        float u=Capture(t), s=1-.995f*u;
        var fold=CreateTranslation(-Trap)*CreateScale(s,s*(1-.48f*u),s*(1-.27f*u))
            *CreateRotationZ(-.62f*u*u)*CreateRotationX(.31f*u)*CreateTranslation(Centre(t));
        moved.Clear();
        for(int j=start;j<scene.Batches.Count;j++)
        {
            var batch=scene.Batches[j];
            var src=batch.Instances;
            if(!infalling.TryGetValue(src,out var dst))
                infalling.Add(src,dst=new DynamicInstances(src.Length));
            if(moved.Add(src))
                for(int k=0;k<src.Length;k++)
                {
                    // These slots belong to the bridge, not the creature.
                    bool fixedPier=batch.Id=="pylons" && k%5<2 || batch.Id=="pivots" && k%4==3;
                    dst[k]=fixedPier?src[k]:new Instance(src[k].Model*fold,src[k].Color);
                }
            scene.Batches[j]=dst.Bind(batch.Mesh,batch.Passes) with {Id=batch.Id, SoftDistance=batch.SoftDistance};
        }
    }
}
