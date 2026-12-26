// dotnet run tests/bridge-wakes.cs
#:project ../samples/BridgeWakes/Game.csproj
#:property PublishAot=false
using System.Numerics;
using MantisProject;
using Mantis.Game;
using Mantis.Rendering;
using System.Text.Json.Nodes;

var film = new ProjectGame();
CheckCloseUps(film);
var first = Verify(30);
var second = Verify(120);
Require(first.SequenceEqual(second), "Draw cadence changed the replay");
Console.WriteLine(string.Join(", ", first));
Console.WriteLine("Verified the 75 second film at 30 and 120 Hz.");

static void Require(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
}

static void CheckCloseUps(ProjectGame film)
{
    film.Reset();
    Scene At(int tick)
    {
        while (film.Tick < tick) Require(film.Step(), "Short replay");
        return film.Draw(true,16f / 9,0);
    }
    static Batch Get(Scene scene, string name) => scene.Batches.First(b => b.Id == name);
    static float Flame(Scene scene) => Get(scene,"plume").Instances[0].Color.Y;
    var shot = At(80);
    int cut = shot.CameraShot;
    var blocks=shot.Batches.Where(b=>b.Id=="metropolis").ToArray();
    int triangles=blocks.Sum(b=>b.Mesh.Indices.Length/3);
    Require(blocks.Length>1 && triangles is >0 and <600000,"The whole city was drawn behind the bike");
    Require(!shot.Batches.Any(b=>b.Id=="thorax"),"Submitted the creature beyond the far plane");
    Console.WriteLine($"Opening shot submits {triangles} city triangles in {blocks.Length} batches.");
    Require(shot.Temporal != null && shot.Weather?.Puddles == 0, "Standing water must stay on the road");
    Require(Get(shot,"plume").Passes == RenderPass.Transparent &&
        Get(shot,"plume").Mesh.Maps is { Transmits: true }, "Missing refractive exhaust");
    Require(Get(shot,"burner").Instances[0].Model == Get(shot,"fairing").Instances[0].Model, "Exhaust detached");
    float normal = Flame(shot);
    Require(Flame(At(260)) > normal + .42f, "No flare at the first upshift");
    shot = At(310);
    Require(shot.Temporal is { JitterScale: 0 } && shot.MotionBlur != null, "Unstable close-up");
    Require(shot.CameraShot != cut, "Missing cut before helmet close-up");
    foreach (string id in new[] { "fairing", "rider", "helmet" })
    {
        var m = Get(shot,id).Mesh;
        Require(m.Maps is { BaseColor.Anisotropy: >= 4, Normal.Anisotropy: >= 4, MetallicRoughness: not null },
            $"Missing filtered maps on {id}");
    }
    var suit = Get(shot,"rider").Mesh;
    var vertices = suit.Vertices.ToArray();
    ulong revision = suit.VertexRevision;
    // The first curved viaduct crosses the course in the chase shot.
    var train=At(980);
    var locomotive=Get(train,"tram0").Instances[0].Model;
    var carriage=Get(train,"tram1").Instances[0].Model;
    Require(Vector3.Distance(locomotive.Translation,carriage.Translation) is >12.3f and <12.5f &&
        Math.Abs(locomotive.M11-carriage.M11)>.04f,"Train cars did not follow the viaduct");
    var advance=Get(At(1010),"tram0").Instances[0].Model;
    Require(Vector3.Distance(locomotive.Translation,advance.Translation) is >10.7f and <11,
        "Unexpected metro speed");
    // Last riding shot before the camera moves below the bridge.
    var next = At(1465);
    Require(suit == Get(next,"rider").Mesh && suit.VertexRevision > revision, "No sleeve updates");
    Require(suit.Vertices.Where((v,i) => Vector3.Distance(v.Position,vertices[i].Position) > .02f).Any(),
        "Rider did not bend with the chassis");
    var pose = suit.Vertices.ToArray();
    // Inspect the first view of the whole machine. It starts outside the
    // truss, below the road. Both grabs happen before the chest crosses it.
    var emerge=At(1470);
    var below=Get(emerge,"head").Instances[0].Model.Translation;
    Require(below.Y < -8 && below.Z < -20,"The head did not start beneath the bridge");
    Require((int)film.State["wrecks"]! == 0,"Track damaged before first contact");
    var intact=Get(emerge,"breakaway").Instances.Select(b=>b.Model).ToArray();
    // Verify rendered vertices through the climb against a conservative
    // box around the deck, including both load-bearing tracks. Exclude the
    // two hooked tips and toes that actually bear on the steel.
    void CheckClimb(Scene scene,int tick)
    {
        Matrix4x4 Joint(string id,int n=0)=>Get(scene,id).Instances[n].Model;
        var tip=Vector3.Transform(Vector3.UnitX,Joint("segments",12));
        var root=Joint("thorax").Translation;
        if(tick==1596) Require(root.Y-tip.Y>10 && tip.Y<0,"Tail rose with the chest");
        if(tick==1692) Require(root.Z-tip.Z>10 && tip.Y<4,"Tail failed to trail the hip over the rail");
        if(tick==1744) Require(tip.Y>14,"Abdomen failed to clear the rail");
        foreach(var (leg,from,until) in new[]{(2,1470,1543),(3,1470,1599),(0,1597,1671),(1,1644,1704)})
        {
            var hip=Joint("coxae",leg);
            var knee=Joint("tibiae",leg);
            var ankle=Joint("talons",leg).Translation;
            Require(Math.Abs(Vector3.Distance(hip.Translation,knee.Translation)-16)<.001f &&
                Math.Abs(Vector3.Distance(knee.Translation,ankle)-22)<.001f,$"Stretched leg {leg} at {tick}");
            if(tick<from || tick>until) continue;
            int direction=(leg%2==0)?-1:1;
            var target=Joint(direction<0?"forestep":"hindstep").Translation;
            var pad=ankle+new Vector3(direction*5.03f,-2.83f,0);
            Require(Vector3.Distance(target,pad)<.06f,$"Foot {leg} lost purchase at tick {tick}");
        }
        foreach(var b in scene.Batches.Where(b=>b.Id is "head" or "thorax" or "prothorax" or "femora" or
            "elytra" or "segments" or "tibiae" or "coxae" or "pylons" or "guards" or "antennae" or
            "gearbox" or "carapace" or "splits" or "dynamo" or "manifold" or "runner"))
        for(int n=0;n<b.Instances.Length;n++)
        {
            var model=b.Instances[n].Model;
            foreach(var v in b.Mesh.Vertices)
            {
                var pos=Vector3.Transform(v.Position,model);
                if(Math.Abs(pos.Z)<10.35f && pos.Y is >-3.1f and <3.32f)
                    throw new Exception($"{b.Id} crossed the deck at {tick}");
            }
        }
    }
    int broken=0;
    void DamageCheck(int tick)
    {
        var slats=Get(At(tick),"breakaway").Instances;
        int count=slats.Where((b,i)=>b.Model!=intact[i]).Count();
        Require(count>broken && count<slats.Length,"Unexpected track damage");
        broken=count;
    }
    for(int tick=1470;tick<=1730;tick++)
    {
        var current=At(tick);
        CheckClimb(current,tick);
        if(tick is 1513 or 1555)DamageCheck(tick);
        if(tick is not (1509 or 1551))continue;
        var blade=Get(current,"blades").Instances[tick==1509?1:0];
        var point=Vector3.Transform(Vector3.UnitX,blade.Model);
        Require(Math.Abs(point.Y-3.29f)<.001 && point.Z is >-10 and <-8,"Claw missed the rail");
    }
    static int DistinctPieces(Scene scene) =>
        scene.Batches.Where(b => b.Id == "rupture").Select(b => b.Instances[0].Model).Distinct().Count();
    shot = At(1730);
    var rain = Get(shot, "rain");
    int drops = rain.Instances.Count(i => i.Color.W > 0);
    Require(rain.Passes == RenderPass.Transparent && drops > 1000 &&
        rain.Instances.Any(i => i.Color.W > .1f), "Rain missing or invisible");
    Require(rain.Instances.Length <= 2048 && rain.Instances.Skip(drops).All(i => i.Color == Vector4.Zero),
        "Rain outside the shot was uploaded or stale drops survived");
    var firstDrop = rain.Instances[0].Model;
    Require(Get(shot, "mandibles").Instances.Length == 2 && Get(shot, "hydraulics").Instances.Length == 8,
        "Missing mantis joints");
    var nextFrame = At(1731);
    CheckClimb(nextFrame, 1731);
    Require(firstDrop != Get(nextFrame, "rain").Instances[0].Model, "Rain froze");
    Require(Get(shot,"talons").Instances.Length == 4 && Get(shot,"elytra").Instances.Length == 2 &&
        Get(shot,"segments").Instances.Length == 13, "Incomplete body");
    var fixedBrace = Get(shot,"brace").Instances[0].Model;
    Matrix4x4 oldJaw = default;
    Vector3[] lastElbow = new Vector3[2], lastAxis = new Vector3[2];
    float upright=0, eyeLevel=0, faint=0;
    bool lifted=false, litRain=false;
    var catches=new List<int>();
    var supported=0;
    Vector3[] toes=new Vector3[4];
    int[] steps=new int[4];
    float firstChest=0;
    int explosions=0, lastLoss=0;
    float startSweep=0;
    var aims = new List<Vector3>();
    var impacts = new HashSet<string>();
    var released = new int[8];
    Matrix4x4 previousRotor = default, previousPiston = default;
    static Vector3 Ndc(Vector3 position,Scene scene)
    {
        var clip=Vector4.Transform(new Vector4(position,1),scene.ViewProjection);
        Require(clip.W>0,"Subject behind the camera");
        return new(clip.X/clip.W,clip.Y/clip.W,clip.Z/clip.W);
    }
    static void Focus(Scene shot, Vector3 target)
    {
        var mask=Get(shot,"head").Instances[0].Model;
        var gaze=Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitX,mask));
        float alignment=Vector3.Dot(gaze,Vector3.Normalize(target-mask.Translation));
        Require(alignment>.99999f,"The head stopped following the rider");
    }
    // Exercise the folding transition and both impulses, measuring the actual draw transforms.
    for (int tick = 1732; tick <= 3039; tick++)
    {
        shot = At(tick);
        Matrix4x4 Part(string id, int i) => Get(shot,id).Instances[i].Model;
        int loss=(int)film.State["wrecks"]!;
        supported=0;
        if(tick==1979){
            foreach(var prop in new[] {"receipts","wrappers","cans","grit","cartons"})
                Require(Get(shot,prop).Instances.Length>0,$"Missing roadside {prop}");
            upright=Part("thorax",0).Translation.Y;
            eyeLevel=Part("head",0).Translation.Y;
            Require(!shot.Batches.Any(b=>b.Id is "soot" or "cinders"),"Leak before first hit");
        }
        if(tick is >=2577 and <=2850 && !lifted)
            lifted=Get(shot,"receipts").Instances.Concat(Get(shot,"wrappers").Instances)
                .Any(i=>i.Model.Translation.Y>.1f && i.Model.GetDeterminant()>.002f);
        if(tick==2850)Require(lifted,"Bike wake failed to lift the paper");
        if(tick==2124){
            faint=Get(shot,"beacons").Instances[0].Color.X;
            Require(upright-Part("thorax",0).Translation.Y>3 && eyeLevel-Part("head",0).Translation.Y>7,
                "The second salvo did not buckle the machine");
        }
        if(tick==2175)Require(Get(shot,"beacons").Instances[0].Color.X>5*faint,"Eyes failed to rekindle");
        if(tick is >=2175 and <=2273 && !litRain)
            litRain=Get(shot,"rain").Instances.Any(drop => drop.Color.X > drop.Color.Z && drop.Color.W > .1f);
        if(tick==2274)Require(litRain,"The throat's amber light never reached the rain");
        if(tick is >=2300 and <=2790)
            Require(Part("thorax",0).Translation.Y<17 && Part("head",0).Translation.Y<27.8f,
                $"Charge rose off the supports at {tick}");
        if(tick is 2150 or 2360 or 2466 or 2649 or 2904 or 3028){
            var smoke=Get(shot,"soot").Instances;
            var sparks=Get(shot,"cinders").Instances;
            for(int slot=0;slot<8;slot++){
                var mount=Part("gearbox",slot).Translation;
                Require(smoke.Skip(slot*19).Take(19).Any(p=>p.Color.W>.08f &&
                    Vector3.Distance(p.Model.Translation,mount)<9),"Smoke detached from an open casing");
                Require(sparks.Skip(slot*38).Take(38).Any(p=>p.Color.X>.1f),"Sparks stopped during pursuit");
            }
        }
        Require(loss>=lastLoss,"A broken rail regenerated mid-shot");
        lastLoss=loss;
        if(tick<1786)CheckClimb(shot,tick);
        if(tick==1750)startSweep=Part("head",0).Translation.Z;
        if(tick==1817)
        {
            Require(Part("head",0).Translation.Z-startSweep>10,"No lateral peering sweep");
            Require(Math.Abs(Part("thorax",0).Translation.Z)<3,"The torso moved in lockstep with the head");
        }
        if(tick is >=1780 and <=2159 or >=2290 and <=3039)
        {
            // Check against road-space rider data even when the helmet
            // geometry is out of range for the current camera.
            var state=film.State;
            Focus(shot,new((float)state["rearX"]!+.958f,(float)state["rearY"]!+1.021f,(float)state["lane"]!));
        }
        if(tick==1791)
        {
            var head=Part("head",0).Translation;
            Require(head.Y>29 && Math.Abs(head.Z)<3,"The head never crossed the deck");
            var segment=Part("prothorax",0);
            var saddle=Vector3.Transform(Vector3.UnitX,segment);
            var chest=Part("thorax",0).Translation;
            Require(chest.X>head.X+16 && chest.Y<head.Y-12 && Vector3.Distance(chest,saddle)>18,
                "The raised prothorax collapsed into the abdomen");
            for(int j=0;j<2;j++)
            {
                var shoulder=Part("pylons",3*j).Translation;
                var elbow=Part("femora",j).Translation;
                var wrist=Part("blades",j).Translation;
                var tip=Vector3.Transform(Vector3.UnitX,Part("blades",j));
                Require(Vector3.Distance(saddle,shoulder)<3.4f && elbow.Y<shoulder.Y-12 && wrist.X<shoulder.X-10 &&
                    wrist.Y>elbow.Y+8 && tip.Y<wrist.Y-12,"Lost the folded foreleg posture");
                Require(Part("coxae",2*j).Translation.X>shoulder.X+8,"Foreleg attached to walking segment");
            }
            DamageCheck(tick);
        }
        if(tick is >=1818 and <2142)
            Require(shot.CameraShot==8,$"Cut in the volley at {tick}");
        if(tick==1904)
            Require(Get(shot,"launcher").Instances.Length==2 &&
                shot.Batches.Where(b=>b.Id=="rocket").Select(b=>b.Instances[0].Model).Distinct().Count()==8,
                "Volley did not split into eight trajectories before the charge");
        if(tick is >=1972 and <=2298)
        {
            for(int j=0;j<8;j++)
            {
                var mount=Part("gearbox",j);
                var panel=Part("carapace",j);
                if(released[j]==0)Require(panel==mount,"Cover came loose ahead of its impact");
                else if(tick-released[j]>18)
                    Require(Vector3.Distance(mount.Translation,panel.Translation)>2,"Missing flying panel");
            }
            if(tick is 2198 or 2216)
            {
                Matrix4x4 Relative(string part,int index)
                {
                    Require(Matrix4x4.Invert(Part("gearbox",index),out var toMount),"Singular socket");
                    return Part(part,0)*toMount;
                }
                var fan=Relative("dynamo",0);
                var pump=Relative("runner",1);
                if(tick==2198)(previousRotor,previousPiston)=(fan,pump);
                else Require(Math.Abs(fan.M11-previousRotor.M11)+Math.Abs(fan.M12-previousRotor.M12)>.1f &&
                    Vector3.Distance(pump.Translation,previousPiston.Translation)>.035f,"Drive stopped after exposure");
            }
        }
        if(tick==2450)
            for(int j=0;j<8;j++)
                Require(Vector3.Distance(Part("carapace",j).Translation,Part("gearbox",j).Translation)>10,
                    "Flying plate reattached during the charge");
        if(tick==2490)Require(shot.Batches.All(b=>b.Id!="carapace") && Get(shot,"gearbox").Instances.Length==8,
            "Detached covers returned during the run");
        if(tick is >=1972 and <=2130)
        {
            Require(shot.CameraShot==8,"Cut away before the explosions cleared");
            foreach(var cue in film.Events)
            if(cue.Kind=="detonation")
            {
                var fire=Get(shot,"fireball").Instances;
                Require(fire.Length==56 && Get(shot,"spall").Instances.Length==144,"Missing explosion or fragments");
                int slot=explosions++;
                Require(impacts.Add(cue.ObjectId),"Two rockets hit the same plate");
                var center=fire[7*slot].Model.Translation;
                var point=Vector3.Transform(1.32f*Vector3.UnitZ,Part("carapace",slot));
                Require(Vector3.Distance(point,center)<.005f,"Blast separated from the moving shell");
                Require(aims.All(v=>Vector3.Distance(v,point)>4),"Impacts too close together");
                aims.Add(point);
                released[slot]=tick;
                var eye=Ndc(Part("head",0).Translation,shot);
                var breast=Ndc(Part("thorax",0).Translation,shot);
                Require(Math.Max(Math.Abs(eye.Y),Math.Abs(breast.Y))<.94f,"The impact shot cropped the body");
                var uv=Vector4.Transform(new Vector4(center,1),shot.ViewProjection);
                Require(uv.W>0 && Math.Abs(uv.X)<.65f*uv.W && Math.Abs(uv.Y)<.65f*uv.W,"Impact outside central frame");
            }
        }
        for (int i = 0; i < 4; i++)
        {
            var hip = Part("coxae",i);
            var knee = Part("tibiae",i);
            var toe = Part("talons",i);
            Require(Vector3.Distance(Vector3.Transform(16*Vector3.UnitX,hip),knee.Translation) < .001f &&
                Vector3.Distance(Vector3.Transform(22*Vector3.UnitX,knee),toe.Translation) < .001f,
                $"Disconnected leg {i} at tick {tick}");
            if(tick>=1785)
            {
                var now=toe.Translation;
                Require(now.Y>=5.9999f,"Foot clipped through track");
                if(tick>1785 && now.Y<=6.00001f && toes[i].Y<=6.00001f)
                    Require(Vector3.Distance(toes[i],now)<.0005f,"Foot slid while planted");
                if(tick>2250 && now.Y<=6.00001f && toes[i].Y>6.00001f)steps[i]++;
                if(now.Y<=6.00001f){
                    supported++;
                    if(tick>1785 && tick<2250 && toes[i].Y>6.00001f)catches.Add(tick);
                }
                bool recovering=(i==3 && tick is >1994 and <2028)||(i==0 && tick is >2078 and <2112);
                if(!recovering && tick is (<2250 or >2850))
                    Require(Math.Abs(now.Y-6)<.0001f,"Unplanted support foot");
                toes[i]=now;
            }
        }
        for (int i = 0; i < 2; i++)
        {
            var upper = Part("pylons",3*i);
            var fore = Part("pylons",3*i+1);
            var scythe = Part("blades",i);
            Require(Vector3.Distance(Vector3.Transform(Vector3.UnitX,upper),fore.Translation) < .001f &&
                Vector3.Distance(Vector3.Transform(Vector3.UnitX,fore),scythe.Translation) < .001f &&
                Math.Abs(Vector3.TransformNormal(Vector3.UnitX,scythe).Length()-14.6f) < .001f,
                $"Arm changed length at tick {tick}");
            var axis=Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY,scythe));
            if(tick>1732){
                float limit=tick is >=1980 and <=2124 ? 1.02f : .8f;
                Require(Vector3.Distance(lastElbow[i],fore.Translation)<limit,$"Elbow jump at {tick}");
                Require(Vector3.Dot(lastAxis[i],axis)>.976f,$"Blade rolled over at {tick}");
            }
            lastAxis[i]=axis;
            lastElbow[i]=fore.Translation;
        }
        if(tick>=1785)Require(supported>=(tick<2250?3:2),$"No support at tick {tick}");
        if(tick==2250)Require(catches.SequenceEqual([2028,2112]),"Missing recovery steps");
        if(tick==2250)firstChest=Part("thorax",0).Translation.X;
        if(tick==2850)
        {
            DamageCheck(tick);
            Require(lastLoss==broken && broken==90,"Unexpected number of crushed rail panels");
            Console.WriteLine($"Verified {broken} torn panels.");
        }
        if(tick==2850)Require(steps.All(n=>n==6) && firstChest-Part("thorax",0).Translation.X>140,
            "The six-stride charge did not reach the broken span");
        if(tick is 2577 or 2735 or 2648 or 2810)
        {
            bool drum=tick is 2577 or 2648;
            var part=Part(drum?"drum":"deflector",0).Translation;
            if(tick is 2577 or 2735){
                Require(part.Y>7 && Vector3.Distance(part,Part("hangers",drum?0:1).Translation)<5,
                    "Fixture detached from its own bracket");
                Require(Vector3.Distance(part,Part("blades",drum?1:0).Translation)>280,
                    "Object was launched by a blade");
            } else Require(Math.Abs(part.Y-(drum?1.09f:.9f))<.001,"Fixture missed its road impact");
        }
        if(tick%6==0)
        {
            Matrix4x4.Invert(Part("head",0),out var toHead);
            foreach(var b in shot.Batches.Where(b=>b.Id is "jaw" or "mandibles"))
            foreach(var instance in b.Instances)
            {
                var local=instance.Model*toHead;
                foreach(var v in b.Mesh.Vertices)
                {
                    var q=Vector3.Transform(v.Position,local);
                    if(b.Id=="mandibles")Require(Math.Abs(q.Z)>1.32f,"Mandible crossed the mouth");
                    if(q.X is >-3.36f and <-2.48f)
                        Require(new Vector2(q.Y+1.58f,q.Z).Length()>1.6f,"Jaw clipped the throat housing");
                }
            }
        }
        if (tick == 2124)
        {
            Require(aims.Count==8 && impacts.Count(name=>name.Contains("cheek"))==2 &&
                aims.Max(pt=>pt.X)-aims.Min(pt=>pt.X)>30,"The volley missed the limbs and wings");
            oldJaw = Part("jaw",0);
        }
        if (tick == 2198) Require(Part("jaw",0) != oldJaw && Get(shot,"throat").Instances[0].Color.X > 2 &&
            Get(shot,"blast").Instances.Length == 18, "Silent jaw or missing blast");
        if (tick == 2898) Require(DistinctPieces(shot) == 1, "The deck separated before the strike");
        if (tick < 2899) continue;
        var steel = Get(shot,"brace").Instances[0].Model;
        if (tick <= 3024) Require(steel == fixedBrace, $"Brace moved before contact at tick {tick}");
        var claw = Vector3.Transform(Vector3.UnitX, Get(shot, "blades").Instances[1].Model);
        if (tick == 2904)
        {
            var smash = Vector3.Transform(Vector3.UnitX, Get(shot,"blades").Instances[0].Model);
            Require(Vector3.Distance(smash,new(16.2f,.12f,-4.16f)) < .001f, "First strike missed the lane");
        }
        if (tick == 2945) Require(DistinctPieces(shot) is > 2 and < 38, "Whole span released at once");
        if (tick == 3024) Require(Vector3.Distance(claw, steel.Translation + .86f*Vector3.UnitX) < .001f,
            "The right blade missed the face of the mounted brace");
        if (tick == 3036) Require(steel.Translation.X < -4 && steel.Translation.Y > 2 &&
            Vector3.Distance(claw, steel.Translation) > 3, "The brace did not leave on the snag");
    }
    void CheckBrace(int tick)
    {
        var projectile = Get(shot, "brace").Instances[0].Model.Translation;
        if (tick == 3104)
        {
            var claw = Vector3.Transform(Vector3.UnitX, Get(shot, "blades").Instances[1].Model);
            Require(Vector3.Distance(claw, projectile) > 18, "Brace never left the claw");
        }
        foreach (var vehicle in shot.Batches.Where(b => b.Id is "van" or "cab" or "saloon"))
            Require(Vector3.Distance(vehicle.Instances[0].Model.Translation, projectile) > 6,
                $"Brace crossed traffic at tick {tick}");
        if (tick == 3180) Require(DistinctPieces(shot) == 38, "Missing independent deck fragments");
    }
    Require(explosions==8,"Missing early hits");
    for (int tick=3040;tick<=3336;tick++)
    {
        if(tick<3183 && tick%4!=0)continue;
        shot=At(tick);
        if(tick<=3216 && tick%4==0)CheckBrace(tick);
        if(tick<3183)continue;
        if(tick==3249)Require(Get(shot,"head").Instances[0].Color.Y>1.69f,"Scorch marks did not persist");
        var rider=Vector3.Transform(new Vector3(.958f,1.021f,0),Get(shot,"helmet").Instances[0].Model);
        Focus(shot,rider);
        foreach(var point in new[] {rider,Get(shot,"head").Instances[0].Model.Translation})
        {
            var uv=Ndc(point,shot);
            Require(Math.Max(Math.Abs(uv.X),Math.Abs(uv.Y))<.93f,$"Subject cropped at {tick}");
        }
    }
    Require(DistinctPieces(At(3420)) == 5, "Damaged sections should still hang from the edges");
    Console.WriteLine("Verified peering, gaze, eight separate plate releases, drive motion and two wide views.");
    Console.WriteLine("Verified rain, six articulated limbs, turbine, stumble, snag and uneven deck failure.");
    At(3938);
    film.Reset();
    Require(Get(At(1465),"rider").Mesh.Vertices.SequenceEqual(pose), "Sleeve pose accumulated between plays");
    Console.WriteLine("Verified filtered maps, shifting, refractive exhaust and repeatable riding pose.");
}

List<string> Verify(int hz)
{
    film.Reset();
    var events = new List<string>();
    // Exercise every pass-by at full volume, including the peaks between captured frames.
    var mixer = new SoundMixer(48000);
    var player = new AudioPlayer(mixer);
    float[] audio = new float[1600];
    float previousBank = 0, previousRate = 0, worst = 0;
    float nearest = float.MaxValue;
    float deepest = 0;
    float trafficGap = float.MaxValue, fastest = 0, minBank = 0, maxBank = 0;
    float braceGap = float.MaxValue, drumGap=float.MaxValue, shieldGap=float.MaxValue;
    int passTick = 0, dodgeTick = 0;
    bool left = false, landed = false;
    Matrix4x4[]? piers = null;
    var channels=new AudioLoops();
    var engine=new float[4501];
    var motorLevel=new float[4501];
    SoundClip? voice=null;
    while (film.Step())
    {
        player.Advance(film);
        mixer.Mix(audio);
        int tick = film.Tick;
        if(tick<4500){
            channels.Clear();
            film.Loops(channels);
            var (key,motor)=channels[0];
            Require(key=="throttle" && motor.Clip is {Rate:48000,Channels:2},"Missing stereo engine");
            engine[tick]=motor.Pitch*12000;
            motorLevel[tick]=motor.Volume;
            voice??=motor.Clip;
            Require(ReferenceEquals(motor.Clip,voice), $"Changed motor loop at {tick}");
        }
        foreach (var item in film.Events)
        {
            events.Add($"{tick} {item.Kind}");
            if (item.Kind == "shift")
                Require(film.SoundFor(item) == null && film.SpatialSoundFor(item) == null,
                    "Gear changes must stay on the motor loop");
            else
                Require(item.Kind == "escaped" || film.SoundFor(item) is { Channels:2, Rate:48000 }, $"Missing stereo cue at {tick}");
        }
        var before = film.State;
        float bank = (float)before["bank"]!;
        float rate = 60*(bank-previousBank);
        worst = Math.Max(worst, Math.Abs(rate-previousRate));
        previousRate = rate;
        previousBank = bank;
        if (tick is 1028 or 1172 or 2499) Require(Math.Abs(bank) > .17f, "Stood up at the apex");
        float gap = (float)before["trafficGap"]!;
        if (gap < trafficGap) (trafficGap, passTick) = (gap, tick);
        drumGap=Math.Min(drumGap,(float)before["drumClearance"]!);
        shieldGap=Math.Min(shieldGap,(float)before["shieldClearance"]!);
        float brace = (float)before["braceClearance"]!;
        if (brace < braceGap) (braceGap, dodgeTick) = (brace, tick);
        fastest = Math.Max(fastest, (float)before["speed"]!);
        minBank = Math.Min(minBank, (float)before["bank"]!);
        maxBank = Math.Max(maxBank, (float)before["bank"]!);
        if (tick is < 3337 or >= 4008 || hz == 30 && tick % 2 != 0) continue;
        // Tick 3336.5 is the last half-frame of the threat shot.
        if (hz == 120 && tick>3337) CheckPose(film.Draw(true, 16f/9, 0, .5f));
        CheckPose(film.Draw(true, 16f/9, 0, 1));
        Require(JsonNode.DeepEquals(before, film.State), $"Draw changed the replay at tick {tick}");
        deepest = Math.Max(deepest, (float)before["fork"]!);
        Require((int)before["shot"]! == 10, $"Cut inside jump at {tick}");
    }
    Require(film is { Tick: 4500, Succeeded: true } && left && landed, "Missed the ending");
    Require(events.Count(e=>e.EndsWith(" stride"))==24,"Incorrect number of footfalls");
    Require(mixer.DecodeErrors==0 && player.Dropped==0,"The mixer lost an audio cue");
    Require(events.Contains("2028 stumble") && events.Contains("2112 stumble"), "Missing weight transfer cues");
    int[] shifts=[259,643,955,2507,3146,4105];
    Require(events.Where(e=>e.EndsWith(" shift")).SequenceEqual(shifts.Select(t=>$"{t} shift")),
        "Gear changes no longer match the exhaust");
    foreach(int t in shifts){
        float delta=engine[t+7]-engine[t-5];
        Require(motorLevel[t]>.40f*motorLevel[t-5], $"Too much ignition cut at {t}");
        if(t==3146) Require(motorLevel[t+5]>motorLevel[t-5], "Missing downshift throttle blip");
        Require(t==3146 ? delta>1400 : delta< -2000,$"Missing rev change at {t}");
    }
    Require(engine[254]>13900 && engine[5]>8900 && engine[3490]<6200,"Bad engine pitch curve");
    Require(events.Contains("1597 grip") && events.Contains("1644 grip"),"Missing underdeck contact cues");
    var attacks=events.Where(e=>!e.EndsWith(" grip") && !e.EndsWith(" shift") && !e.EndsWith(" stride") && !e.EndsWith(" rocket") && !e.EndsWith(" detonation")).ToList();
    Require(attacks.Take(4).SequenceEqual(["1509 grapple","1551 grapple","1597 blink","1665 foot"]) &&
        attacks.Contains("1818 arm"),"Missing climb or deployment");
    Require(attacks.TakeLast(32).Take(16).SequenceEqual(["2124 charge", "2175 roar", "2577 shear",
        "2648 ricochet","2667 dodge","2735 shear","2754 thunder","2810 ricochet","2830 dodge",
        "2904 break", "2964 scrape", "2991 break", "3024 snag",
        "3105 break", "3153 impact", "3164 dodge"]), "Unexpected attack timing");
    Require(events.Count(e=>e.EndsWith(" rocket"))==8 && events.Count(e=>e.EndsWith(" detonation"))==8,
        "Incomplete return fire");
    Require(drumGap is >.45f and <1.3f && shieldGap is >.45f and <1.3f,"Unsafe or distant dodge");
    Console.WriteLine($"{hz} Hz: drum {drumGap:F3} m, deflector {shieldGap:F3} m.");
    Require(braceGap is > .55f and < 1.2f && dodgeTick is >= 3160 and <= 3166, "Missed the dodge");
    Console.WriteLine($"{hz} Hz: {braceGap:F3} m brace clearance at tick {dodgeTick}.");
    Require(attacks.TakeLast(16).SequenceEqual(["3420 launch", "3435 unlock", "3492 eject", "3606 snap",
        "3654 implode", "3687 tear", "3696 engulf", "3710 tear", "3724 unseat", "3747 unseat",
        "3760 wrench", "3777 wrench", "3822 consumed", "3864 shock", "3932 land", "4500 escaped"]),
        "Unexpected stunt timing");
    Require(worst < .12f, $"Jump in roll velocity {worst} rad/s per tick");
    Require(trafficGap is > .30f and < 1, "Traffic intersects the rider or misses all close passes");
    Require(minBank < -.30f && maxBank > .30f && fastest > 41, "Missing slalom or acceleration");
    Console.WriteLine($"{hz} Hz: peak {fastest*3.6f:F1} km/h, lean {minBank:F2} to {maxBank:F2} rad, closest vehicle {trafficGap:F3} m at tick {passTick}.");
    Require(deepest is > .07f and < .13f && nearest is > .15f and < .5f, "Unsafe clearance or fork stroke");
    Console.WriteLine($"{hz} Hz: {nearest:F3} m minimum tip clearance, {deepest:F3} m fork travel.");
    return events;

    void CheckPose(Scene scene)
    {
        Matrix4x4 Part(string name, int slot = 0) =>
            scene.Batches.First(x => x.Id == name).Instances[slot].Model;
        var rear = Part("rear").Translation;
        var front = Part("front").Translation;
        Require(Math.Abs(Vector3.Distance(front, rear) - 1.445f) < .001f, "Wheelbase changed");
        Require(Part("fairing") == Part("rider"), "Grips or pegs separated");
        foreach (int side in new[] { -1, 1 })
        {
            void Joint(Vector3 local, string parent, string child) =>
                Require(Vector3.Distance(Vector3.Transform(local, Part(parent)), Vector3.Transform(local, Part(child))) < .0001f,
                    $"Detached {child} at tick {film.Tick}");
            Joint(new(.781f, .872f, side * .188f), "spine", "upperArm");
            Joint(new(.738f, .605f, side * .314f), "upperArm", "forearm");
            Joint(new(1.102f, .634f, side * .331f), "forearm", "rider");
            Joint(new(.397f, .585f, side * .114f), "rider", "spine");
        }
        Require(Math.Abs(rear.Z) < .001f && Math.Abs(front.Z) < (film.Tick is >=3420 and <=3932 ? .76f : .001f),
            "Missed the ramp center or failed to straighten the whip");
        foreach (var axle in new[] { front, rear })
        {
            var uv = Vector4.Transform(new Vector4(axle, 1), scene.ViewProjection);
            Require(uv.W > 0 && Math.Abs(uv.X) < uv.W && Math.Abs(uv.Y) < uv.W, $"Lost the bike at {film.Tick}");
            if (axle.X is > 0 and < 26) Require(axle.Y > .318f, "Tire below the far edge");
        }
        if (rear.X >= 0) left = true;
        if (left && rear.Y <= .3181f)
        {
            Require(rear.X > 26 && Math.Abs(front.Y - .318f) < .001f, "Bad touchdown");
            landed = true;
        }
        if(film.Tick is >=3337 and <3492)
        {
            var socket=Vector3.Transform(new Vector3(-.156f,.803f,0), Part("fairing"));
            Require(Vector3.Distance(socket,Part("tailRail").Translation)<.0001f &&
                Vector3.Distance(Part("tailPiston").Translation,Part("capacitor").Translation)<.0001f,
                $"Charge detached from the tail before firing at {film.Tick}");
        }
        if(film.Tick==3506)
            Require(Vector3.Distance(Part("tailRail").Translation,Part("capacitor").Translation)>.60f,
                "Missing launch impulse");
        if(film.Tick is >=3492 and <=3606)
        {
            var bomb=Part("capacitor").Translation;
            var clip=Vector4.Transform(new Vector4(bomb,1),scene.ViewProjection);
            Require(bomb.X<rear.X && clip.W>0 && Math.Abs(clip.X)<.91f*clip.W && Math.Abs(clip.Y)<.91f*clip.W,
                $"Charge did not separate in view at {film.Tick}");
        }
        if(film.Tick is >=3615 and <3654)
            Require(scene.Batches.Any(b=>b.Id=="capacitor") && !scene.Batches.Any(b=>b.Id=="fluxTrails"),
                "The charge must stay intact for a beat between the blades");
        float time=scene.Lighting!.Value.EyeTime.W;
        if(film.Tick==3654)
            piers=scene.Batches.First(b=>b.Id=="bridgeSupports").Instances.Select(i=>i.Model).ToArray();

        if(time is >=61.6f and <63.7f)
        {
            // A pitched upper body must not turn a rigid leg into a
            // telescoping strut, even between ticks at the reversals.
            ReadOnlySpan<int> release=[3724,3760,3747,3777];
            for(int leg=0;leg<4;leg++)
            {
                int side=leg/2;
                bool frontLeg=leg%2==0;
                var seat=new Vector3(frontLeg?13:36,6,side==0?-8.3f:8.3f);
                var hip=Part("coxae",leg).Translation;
                var knee=Part("tibiae",leg).Translation;
                var shoe=Part("talons",leg);
                var ankle=shoe.Translation;
                var span=Part(frontLeg?"frontSpan":"rearSpan",side);
                Require(Math.Abs(Vector3.Distance(hip,knee)-16)<.001f &&
                    Math.Abs(Vector3.Distance(knee,ankle)-22)<.001f,
                    $"Walking leg {leg} changed length at {time}");
                Require(Vector3.Distance(ankle,span.Translation)<.001f &&
                    Vector3.Distance(ankle,Part("heelLocks",leg).Translation)<.001f &&
                    Math.Abs(span.GetDeterminant()-1)<.001f,$"Foot {leg} slipped at {time}");
                if(time>=61.71f)
                    Require(Part("heelLocks",leg)==shoe,$"Hook opened at {time}");
                if(time<=release[leg]/60f)
                    Require(Vector3.Distance(ankle,seat)<.001f,$"Foot {leg} left early at {time}");
                if(frontLeg)
                    Require(Vector3.Distance(Part("bridgeBearings",side).Translation,ankle)<.001f,
                        "Front bearing detached from the foot");
                else
                {
                    var road=Part(side==0?"farEdge":"nearEdge");
                    var contact=Vector3.Transform(seat-26*Vector3.UnitX,road);
                    Require(Vector3.Distance(contact,ankle)<.001f,"A guardrail slipped off the torn truss");
                }
            }
            for(int i=5;i<13;i++)
                Require(Math.Abs(Vector3.TransformNormal(Vector3.UnitX,Part("segments",i)).Length()-4.02f)<.001f,
                    $"Abdominal link {i} stretched at {time}");
            if(film.Tick==3716)Require(Part("thorax").Translation.Y<16,"Missing crouch");
            if(film.Tick==3732)Require(Part("thorax").Translation.Y>20,"Missing counterpull");
            if(film.Tick==3776)
            {
                Require(Part("frontSpan",1).Translation.Y>11 && Part("rearSpan",0).Translation.Y>10 &&
                    Part("rearSpan",1).Translation.Y==6,"The last leg did not hold its ground");
                Require(scene.Batches.Where(b=>b.Id=="rupture").Select(b=>b.Instances[0].Model).Distinct().Count() is >0 and <5,
                    "All five road fragments left at once");
            }
            if(film.Tick==3798)
                Require(Part("rearSpan",1).Translation.Y>17 && Part("treads",109).Translation.Y>14,
                    "The last leg must lift the outer track with the truss");
        }
        // Keep the whole struggle in view. Before hiding the rig, check
        // its silhouette against the opaque part of the eclipse.
        if(film.Tick is 3672 or 3696 or 3704 or 3716 or 3724 or 3732 or 3748 or 3768 or 3776 or 3792 or 3798 or 3804 or 3820)
        {
            Vector2 Project(Vector3 point)
            {
                var clip=Vector4.Transform(new Vector4(point,1),scene.ViewProjection);
                Require(clip.W>0,"Behind the camera during the pull");
                return new(clip.X/clip.W,clip.Y/clip.W);
            }
            var center=Project(new(5.8f,8.95f,-.23f));
            foreach(var batch in scene.Batches.Where(b=>b.Id is "head" or "thorax" or "segments" or "elytra"
                or "talons" or "knees" or "blades" or "antennae" or "tips" or "coxae" or "tibiae" or "pylons"
                or "heelLocks" or "frontSpan" or "rearSpan" or "nearEdge" or "farEdge" or "bridgeBearings"))
            foreach(var instance in batch.Instances)
            foreach(var vertex in batch.Mesh.Vertices)
            {
                var point=Vector3.Transform(vertex.Position,instance.Model);
                var uv=Project(point);
                if(!(Math.Abs(uv.X)<1 && Math.Abs(uv.Y)<1))
                    throw new Exception($"Cropped {batch.Id} during the pull at {film.Tick}");
                if(film.Tick==3820)
                    Require(((uv-center)*new Vector2(16f/9,1)).Length()<1.04f,"Outside the disk before removal");
            }
        }
        if(film.Tick is >=3670 and <3857)
            Require(scene.Batches.First(s=>s.Id=="fluxTrails").Instances.Length>=500 && scene.Batches.First(s=>s.Id=="spall").Instances.Length>120,
                "Missing inward material");
        if(time>=63.7f)
        {
            Require(!scene.Batches.Any(b=>b.Id is "beacons" or "head" or "thorax" or "blades" or "segments" or "elytra"
                or "talons" or "gearbox" or "fireball" or "soot" or "rupture" or "bridgeBearings" or "shearSparks"
                or "heelLocks" or "pierChips" or "frontSpan" or "rearSpan" or "nearEdge" or "farEdge"
                || b.Id?.StartsWith("broken-")==true) &&
                scene.Batches.Any(b=>b.Id=="bridgeSupports" && b.Instances.Length==4),
                $"The well must leave only the fixed piers at {film.Tick}");
            Require(piers != null && piers.SequenceEqual(scene.Batches.First(b=>b.Id=="bridgeSupports")
                .Instances.Select(i=>i.Model)), $"A fixed support moved during capture at {film.Tick}");
            if(film.Tick>=3864)Require(scene.Batches.All(b=>b.Id is not ("spall" or "fluxTrails")),
                "Fragments returned after the collapse");
            return;
        }
        for (int side = 0; side < 2; side++)
        {
            var tip = Vector3.Transform(Vector3.UnitX, Part("blades", side));
            if(film.Tick==3606)Require(Vector3.Distance(Part("capacitor").Translation,tip)<.19f,"Missed the cell");
            if(film.Tick==3696)Require(Math.Abs(tip.Z)<.08f,"Lost the grip before the pull");
            if(film.Tick is >=3590 and <=3620)
            {
                var uv=Vector4.Transform(new Vector4(tip,1),scene.ViewProjection);
                Require(uv.W>0 && Math.Abs(uv.X)<.55f*uv.W && Math.Abs(uv.Y)<.55f*uv.W,
                    "Blade left the shot at the near miss");
            }
            float dx = Math.Max(0, Math.Max(rear.X - .38f - tip.X, tip.X - front.X - .38f));
            float dz = Math.Max(0, Math.Abs(tip.Z) - .45f);
            nearest = Math.Min(nearest, MathF.Sqrt(dx * dx + dz * dz) - .23f);
        }
    }
}
