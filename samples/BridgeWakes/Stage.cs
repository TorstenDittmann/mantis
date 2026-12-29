using static MantisProject.Foundry.Finish;

namespace MantisProject;

internal sealed partial class Stage
{
    // Allows A/B measurements without separate game builds. Leave motion
    // blur and reflections alone so a timing difference isolates TAA.
    private readonly bool temporal=Environment.GetEnvironmentVariable("MANTIS_BRIDGE_TAA")!="off";
    private readonly bool fast=Environment.GetEnvironmentVariable("MANTIS_BRIDGE_FX")=="fast";
    private readonly Skyline skyline;
    private readonly Scene scene = new() { Bloom = new(.73f, .45f, .74f, .5f), Lens = new(Vignette: .29f) };
    private readonly Dictionary<string, SurfaceMaps> maps;
    private readonly Rig wheels, front, frame, fork, rider, road, hinge, truss, blade, mask, eyes, struts;
    private readonly Rig bars, clutch, throttle;
    private readonly Rig landing;
    private readonly Rig[] shoulders;
    private readonly Rig spine, helmet, upperArm, forearm, heat, plume, jaws;
    private readonly Leathers leathers;
    private readonly Rig ties, blocks, litter, lift, shards, tears, brace, vapor;
    private readonly Fragment[] fractures;
    private readonly Mesh sky;
    private readonly Traffic traffic;
    private readonly ShaderMaterial squall;
    private readonly ScreenEffect grade;
    private readonly DynamicInstances dome = new(1);
    private readonly LocalLight[] lights = new LocalLight[14 + Traffic.LampCount + Glow.Length + 22];
    private readonly ParticleEmitter spray, mist, sparks, cable, ripping, grinding, shear;
    private readonly ParticleEmitter ruptureDust, dustFall, skid;
    private readonly Rig piston, actuator, anchor;
    private readonly EnvironmentMap skyLight = Radiance();
    private const int Spans = 13;
    private float origin = float.NaN;

    public Stage() : this(Assets.Load(typeof(ProjectGame).Assembly)) { }

    private readonly List<Rig> waiting = [];

    /// <summary>Builds what the constructor leaves for later, a little at a time. Yields how much is done, from 0 to 1.</summary>
    public IEnumerable<float> Steps()
    {
        // The city takes about as long as everything else.
        for (int part = 1; skyline.Build(); part++) yield return Min(.5f, .025f * part);
        for (int i = 0; i < waiting.Count; i++)
            if (waiting[i].Build()) yield return .5f + .5f * (i + 1) / waiting.Count;
    }

    internal Stage(Assets assets)
    {
        traffic = new(assets);
        var commuter = Tram().Build([]);
        tramCars = Enumerable.Range(0,5).Select(i=>new Rig("tram"+i,commuter)).ToArray();
        downpour = Rain(assets);
        var facets=assets.Surface("ommatidia").CreateMaterial(new(Vector4.One,.38f,.146f));
        var enamel=assets.Surface("carapace").CreateMaterial(new(Vector4.One,.68f,.37f));
        grade = assets.Screen("negative").CreateEffect();
        maps = assets.Scene("finishes").Primitives.ToDictionary(p => p.MeshName, p => p.Mesh.Maps!);
        Mesh Dress(Finish f, Mesh m)
        {
            if(f==Stone)
                return new Mesh(m.Vertices,m.Indices)
                {
                    Material=new(new(.73f,.62f,.51f,1),.041f,.87f),
                    Maps=maps["cliff"] with {DoubleSided=true},
                    Uv1=m.Vertices.Select(v=>v.UV).ToArray()
                };
            if(f==Chitin)
                return new Mesh(m.Vertices,m.Indices)
                {
                    Maps=new SurfaceMaps(){DoubleSided=true},
                    Uv1=m.Vertices.Select(v=>new Vector2(v.Position.X+v.Position.Z*.79f,v.Position.Y-v.Position.Z*.41f)).ToArray(),
                    Shading=enamel
                };
            if(f==Compound)
                return new Mesh(m.Vertices,m.Indices)
                {
                    Shading = facets,
                    Uv1=m.Vertices.Select(v=>new Vector2(Abs(v.Position.Z)+v.Position.X*.71f,v.Position.Y-1.71f)).ToArray(),
                    Maps = new SurfaceMaps(){DoubleSided=true}
                };
            if (f is not (Road or Tread or Paint)) return m;
            return new(m.Vertices, m.Indices)
            {
                Maps = f == Paint ? new SurfaceMaps() : m.Maps, Uv1 = f == Paint ? m.Vertices.Select(v => new Vector2(v.Position.X,v.Position.Y)).ToArray() : m.Uv1,
                Shading = assets.Surface(f switch { Road => "deck", Paint => "paint", _ => "rubber" }).CreateMaterial(m.Material!.Value)
            };
        }
        Rig Part(string name, Model model, int count = 1) => new(name, model.Build(maps, Dress), count);
        // Most of the set waits for Steps, or for the first picture that shows it.
        Rig Shape(string name, Func<Model> model, int count = 1)
        {
            var rig = new Rig(name, () => model().Build(maps, Dress), count);
            waiting.Add(rig);
            return rig;
        }
        var parts = assets.Scene("superbike").Primitives;
        maps.Add("brushed", parts.Single(p => p.MeshName == "brushed").Mesh.Maps!);
        wheels = Bike(parts, "rear", Wheel(false), Dress);
        front = Bike(parts, "front", Wheel(true), Dress);
        frame = Bike(parts, "fairing", Frame(), Dress);
        fork = Bike(parts, "fork", Controls());
        (heat, plume) = Exhaust(assets);
        leathers = new(assets, assets.Scene("suit").Primitives.Single().Mesh);
        rider = new("rider", [leathers.Mesh, .. Boots().Build(maps)]);
        bars = Part("bars", Handlebars());
        clutch = Part("clutch", RidingGlove(-1));
        throttle = Part("throttle", RidingGlove(1));
        spine = Shape("spine", Jacket);
        helmet = new("helmet", [Visor(assets, assets.Scene("helmet").Primitives.Single().Mesh), .. HelmetTrim().Build(maps)]);
        upperArm = Shape("upperArm", Armor);
        forearm = Shape("forearm", Bracers);
        road = Shape("bridge", () => Deck(), 155);
        landing=Shape("landing", () => Deck(strip:0));
        landing.Put(CreateTranslation(Gap,0,0));
        shoulders=[Shape("farEdge", () => Deck(strip:-1)),Shape("nearEdge", () => Deck(strip:1))];
        roadside=ScatterLitter(Part);
        lift = Shape("ramp", () => Deck(true), 12);
        fractures=Fracture(Part);
        tears=Shape("rebar", Ruin,2);
        brace=Shape("brace", TwistedSteel);
        anchor=Shape("socket", ParapetMount);
        var ram=new Model();
        ram.Tube(Chitin,Oxide,Vector3.Zero,.56f*X,.288f,12);
        ram.Tube(Chitin,Copper,.51f*X,.56f*X,.317f,12);
        for(int b=0;b<5;b++)
            ram.Tube(Alloy,Gun,X*(.07f+.082f*b),X*(.094f+.082f*b),.307f,10);
        piston=Part("hydraulics",ram,8);
        var jointBall=new Model();
        jointBall.Oval(Chitin,Iron,Vector3.Zero,new(.51f),12);
        actuator=Part("couplings",jointBall,16);
        var cladding = assets.Scene("skyline").Primitives.Single().Mesh.Maps!;
        var surfaces = assets.Surface("panels").CreateMaterial(new(Vector4.One,.21f,.46f));
        var interiors = assets.Surface("rooms").CreateMaterial(new(Vector4.One,.2f,.4f));
        Mesh Furnish(Finish finish, Mesh mesh)
        {
            if (finish==Rooms)
                return new Mesh(mesh.Vertices,mesh.Indices)
                {
                    Maps=new SurfaceMaps { DoubleSided=true },
                    Uv1=mesh.Vertices.Select(v=>v.UV).ToArray(),
                    Shading=interiors
                };
            if (finish == Cladding)
                return new Mesh(mesh.Vertices,mesh.Indices)
                {
                    Maps = cladding with { DoubleSided = true },
                    Uv1 = mesh.Vertices.Select(v=>v.UV).ToArray(),
                    Shading = surfaces
                };
            if (finish is Lantern or Lilac or Pink or Teal or Jade && mesh.Material is { } neon)
                return new Mesh(mesh.Vertices,mesh.Indices) { Shading=assets.Surface("grid").CreateMaterial(neon) };
            if (finish is not (Facade or Stone or Asphalt or Finish.Sign) || mesh.Material is not { } material) return mesh;
            string shader = finish switch { Finish.Sign => "sign", Facade => "windows", Stone => "stone", _ => "boulevard" };
            return new Mesh(mesh.Vertices, mesh.Indices) { Shading = assets.Surface(shader).CreateMaterial(material) };
        }
        skyline = new(City(city => city.Meshes(maps, Furnish)));
        var column = new Model();
        column.Panel(Gas,Vector3.One,Y*.5f,X,Y);
        var backlight = assets.Surface("vapor").CreateMaterial(new(Vector4.One,0,1));
        vapor = new("vents",column.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
        {
            Shading = backlight, Maps = new SurfaceMaps(Alpha:AlphaMode.Blend) { DoubleSided = true },
            Uv1 = m.Vertices.Select(v=>v.UV).ToArray()
        }), 48*2*3);
        frontSpan=Shape("frontSpan", () => GripSpan(false),2);
        rearSpan=Shape("rearSpan", () => GripSpan(true),2);
        columns=Shape("bridgeSupports", Truss,4);
        bearings=Shape("bridgeBearings", Bearing,2);
        for(int j=0;j<2;j++)
        {
            int k=Sides[j];
            columns.Put(Span(V(13,-25,k*8.3f),V(13,-4,k*8.3f),3.3f,3.2f),2*j);
            columns.Put(Span(V(36,-25,k*8.3f),V(36,-5,k*8.3f),3.7f,3.32f),2*j+1);
        }
        hinge = Shape("pivots", Bearing, 6);
        truss = Shape("pylons", Truss, 6);
        blade = Shape("blades", Scythe, 2);
        mask = Shape("head", Mask);
        jaws = Shape("mandibles", Mandible,2);
        var rod=new Model();
        rod.Tube(Steel,Edge,Vector3.Zero,X,.19f,16);
        rod.Tube(Chitin,Blacksteel,.91f*X,X,.33f,12);
        rods=Part("sliding",rod,8);
        core=Shape("thorax", Breastplate);
        pronotum=Shape("prothorax", Pronotum);
        comb=Shape("femora", FemurComb,2);
        tarsi=Shape("forefeet", ForeTarsus,2);
        booms=Shape("hangers", Bracket,2);
        var cord=new Model();
        cord.Beam(Chitin,Dark,Vector3.Zero,X,1,1);
        leads=Part("lanyard",cord,36);
        drum=Shape("drum", DrumMesh);
        deflector=Shape("deflector", Deflector);
        edges=Shape("cuttingEdge", HotEdge,2);
        ledges=[Shape("forestep", () => PierStep(true)),Shape("hindstep", () => PierStep(false))];
        outriggers=Shape("tracks", ShoulderTrack,2);
        bracing=Shape("lattice", Bracing,Plates.Length/2);
        fascia=Shape("breakaway", Fascia,Plates.Length);
        teeth=Shape("treads", Teeth,Plates.Length);
        flinders=Shape("shrapnel", Shred,16*(3+Contacts.Length));
        torn=Shape("cap", BoltPlate,2);
        carriage=Shape("fastener", BoltPlate,2);
        pursuit=Footprints();
        var stay=new Model();
        stay.Tube(Alloy,Iron,Vector3.Zero,X,.022f,10);
        stay.Tube(Steel,Edge,Vector3.Zero,X*.46f,.031f,10);
        stays=Part("outriggers",stay,4);
        bays=Shape("launcher", Bay,2);
        carapace=Shape("carapace", Cuirass,8);
        gearbox=Shape("gearbox", Drive,8);
        turbine=Shape("dynamo", Dynamo,4);
        runners=Shape("runner", Rod,4);
        plumbing=Shape("manifold", Rails,4);
        plungers=Shape("crosshead", Shuttle,16);
        fins=Shape("splits", Skirt,16);
        filaments=Shape("arc", Wire,48);
        soot=PlumeMesh(assets);
        var trace=new Model();
        trace.Beam(Ice,Vector3.One,Vector3.Zero,X,1,1);
        embers=Part("cinders",trace,8*HotMetal);
        rockets=BuildSalvo(Part,assets.Surface("propellant").CreateMaterial(new(Vector4.One,0,1)));
        var combustion=new Model();
        combustion.Oval(Gas,Vector3.One,Vector3.Zero,Vector3.One,18);
        var flame=assets.Surface("fireball").CreateMaterial(new(Vector4.One,0,1));
        fireballs=new("fireball",combustion.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
        {
            Shading=flame,Maps=new SurfaceMaps(Alpha:AlphaMode.Blend),
            Uv1=m.Vertices.Select(v=>v.UV).ToArray()
        }),7*rockets.Length);
        guards=Shape("guards", GuardPlate,20);
        spineRings=Shape("segments", Segment,13);
        haunch=Shape("coxae", () => Link(false),4);
        shins=Shape("tibiae", () => Link(true),4);
        talons=Shape("talons", Heel,4);
        heelLocks=Shape("heelLocks", HeelLock,4);
        feet=Shape("knees", Bearing,8);
        wings=Shape("elytra", WingCase,2);
        exhaustFlaps=Shape("intakes", Vent,12);
        eyes=Shape("beacons", Eye);
        whiskers=Shape("antennae", Whip,44);
        fan=Shape("impeller", Impeller);
        tongue=Shape("jaw", Chin);
        var firebox=new Model();
        firebox.Tube(Compound,V(1,.294f,.037f),X*.22f,X*.43f,1.04f,32);
        throatLight=Part("throat",firebox);
        var sensor=new Model();
        sensor.Oval(Lantern,Brass,Vector3.Zero,new(.093f),10);
        feelers=Part("tips",sensor,2);
        var vaporJet=new Model();
        vaporJet.Panel(Gas,Vector3.One,.5f*X,Z*4.1f,X);
        shockSpray=new("blast",vaporJet.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
        {
            Shading=assets.Surface("vapor").CreateMaterial(new(Vector4.One,0,1)),
            Maps=new SurfaceMaps(Alpha:AlphaMode.Blend){DoubleSided=true},
            Uv1=m.Vertices.Select(v=>v.UV).ToArray()
        }),18);
        hammer=Burst(Punch,Mount);
        shockDust=Pulverize(Punch,Mount,false);
        var scream=At(Roar);
        var vent=Vector3.Transform(Throat,HeadPose(scream,SkullCenter(scream)));
        concussion=new(new ParticleEffect
        {
            Capacity=980,Bursts=[new(0,576),new(.12f,301),new(.62f,271)],Look=ParticleLook.Glow,
            Shape=ParticleShape.Sphere,ShapeSize=new(.94f),Direction=Unit(V(-1,-.23f,0)),Spread=1.38f,
            Speed=new(13,43),Lifetime=new(.22f,.87f),Size=new(.014f,.083f),Stretch=.022f,Drag=1.6f,
            StartColor=V(8,3.7f,.74f),EndColor=V(.46f,.63f,.91f),Opacity=new(1,.74f,.29f,0)
        },457,vent,Roar);
        hiss=new(new ParticleEffect
        {
            Capacity=310,Bursts=[new(0,106),new(.19f,80),new(.71f,96)],Look=ParticleLook.Lit,
            Shape=ParticleShape.Sphere,ShapeSize=new(.65f),Direction=-X,Spread=1.5f,
            Speed=new(9,29),Lifetime=new(.46f,1.32f),Size=new(.3f,1.54f),Drag=.68f,SoftDistance=.54f,
            SizeCurve=new(.29f,1.19f,1.81f,2.62f),Opacity=new(.09f,.13f,.071f,0),
            StartColor=V(.92f,.75f,.61f),EndColor=V(.48f,.69f,.74f)
        },415,vent,Roar);
        var unit = new Model(); unit.Box(Alloy, Gun, X * .5f, Vector3.One);
        struts = Part("cables", unit, Spans * 2 * 49);
        ties = Part("anchors", unit, Spans * 3);
        blocks = Part("tendons", unit, 100);
        var shard = new Model();
        shard.Loft(Plate, Edge, Y, 5, (V(-.45f, 0, 0), .08f, .23f), (V(-.1f, .03f, 0), .32f, .41f), (V(.65f, .12f, 0), .18f, .11f));
        shards = Part("debris", shard, 216);
        splinters=Part("spall",shard,18*rockets.Length);
        litter = Part("glass", shard, 150);
        var ball = new Model();
        ball.Oval(Alloy, Vector3.One, Vector3.Zero, new(1), 36);
        var shell = ball.Build(maps)[0];
        // A sky without depth lets the depth pass write motion too, which saves Spanbreaker drawing the world again.
        squall = assets.Surface("squall").CreateMaterial(new(Vector4.One, 0, 1), new() { DepthWrite = false });
        sky = new(shell.Vertices, shell.Indices) { Shading = squall };
        spray = Spray(0, 0, 57);
        mist = Spray(1, Launch + Flight / .18f, 12);
        sparks = Burst(Launch + .556f / .18f, At(60.1f).Tip(1)-.07f*Z);
        cable = Burst(30.2f, V(Runway-8, 2, -6));
        ripping=Burst(Rip,Buckle);
        grinding=Burst(Hit,Impact-.51f*Y);
        shear=Burst(49.43f,V(13,.23f,-1.6f));
        ruptureDust=Pulverize(Rip,Buckle,false);
        dustFall=Pulverize(49.16f,V(12.1f,-.45f,1.22f),false);
        skid=Pulverize(Hit,V(-78,.2f,-1.58f),true);
    }

    private const int Drops = 5600;
    private readonly (Vector3 Position, float Size)[] streaks = new (Vector3,float)[Drops];
    private readonly Mesh downpour;
    // Reuse one draw buffer per size so even the widest shot has a single rain draw.
    private readonly Instance[] visibleRain = new Instance[Drops];
    private readonly DynamicInstances?[] rainBuffers = new DynamicInstances?[BitOperations.Log2(Drops) + 2];

    private Mesh Rain(Assets assets)
    {
        var rng = new Random(84728);
        for(int j=0;j<Drops;j++)
            streaks[j]=(V(rng.NextSingle(),rng.NextSingle(),rng.NextSingle())*32,rng.NextSingle());
        var strip=new Model();
        strip.Panel(Gas,Vector3.One,Vector3.Zero,X,Y);
        var rain=assets.Surface("rainfall").CreateMaterial(new(Vector4.One,0,1));
        return strip.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
        {
            Shading=rain, Maps=new SurfaceMaps(Alpha:AlphaMode.Blend){DoubleSided=true},
            Uv1=m.Vertices.Select(v=>v.UV).ToArray()
        }).Single();
    }

    // Wrap the storm in road coordinates, fading before the edge of the volume.
    // The simulated fall and the shutter both slow down around the jump.
    private void DrawRain(float time, float speed, Vector3 view, Vector3 forward, float lightning, Ride? film = null)
    {
        static float Wrap(float d) => d-32*Floor((d+16)/32);
        var eye=view+origin*X;
        var center=eye+forward*6.6f;
        var wind=V(-1.83f,-14,2.47f);
        float t=film?.T ?? 0;
        float shutter=film.HasValue ? .016f*(1-.79f*Pulse(55.9f,57,65.5f,66.5f,t)) : .013f;
        var fall=wind-X*speed;
        var across=Unit(Vector3.Cross(forward,fall));
        var n=Unit(Vector3.Cross(across,fall));
        // Solve the articulated head once per frame, before sampling the pressure front.
        bool roar=t is >=Roar and <Roar+1.96f, implosion=t is >=Infall and <WaveTime+1.5f;
        var source=roar ? SkullCenter(film.GetValueOrDefault())-3*X-1.5f*Y : Centre(t);
        float age=t-WaveTime, pull=Pulse(Infall,WaveTime-.14f,WaveTime,WaveTime+.48f,t);
        float burst=S(0,.16f,age);
        // Allow the tips of streaks to enter the shot before their centres, including
        // the impulse at the wave. Projection columns include the race camera's roll.
        var vp=scene.ViewProjection;
        float radius=.08f+.68f*shutter*(fall.Length()+(roar || implosion ? 22 : 0));
        float marginX=radius*(1+V(vp.M11,vp.M21,vp.M31).Length());
        float marginY=radius*(1+V(vp.M12,vp.M22,vp.M32).Length());
        int count=0;
        for(int j=0;j<Drops;j++)
        {
            var (a,h)=streaks[j];
            var q=a+wind*(time*(.93f+.14f*h))-center;
            q=V(Wrap(q.X),Wrap(q.Y),Wrap(q.Z));
            var point=q+center;
            float impulse=0;
            Vector3 radial=default;
            if(roar || implosion)
            {
                var delta=point-source;
                float r=delta.Length();
                radial=delta/Max(.01f,r);
                if(roar)
                {
                    impulse=1-S(0,4.87f,Abs(r-31*(t-Roar)));
                    point+=impulse*radial*1.38f;
                }
                else
                {
                    float drag=pull*(1-S(14,34,r));
                    float shock=(1-S(0,5,Abs(r-44*age)))*burst;
                    point+=delta*(-.96f*drag+shock*4.5f/Max(1,r));
                    impulse=shock-drag;
                }
            }
            var b=point-origin*X;
            var clip=Vector4.Transform(new Vector4(b,1),vp);
            float depth=clip.W;
            if(Abs(clip.X)>depth+marginX || Abs(clip.Y)>depth+marginY) continue;
            float fade=film.HasValue ? S(1.12f,4.4f,depth) : S(1.4f,5,depth);
            fade*=1-S(12,16,Max(Abs(q.X),Max(Abs(q.Y),Abs(q.Z))));
            fade*=Max(S(-.1f,.38f,point.Y),S(10,13,Abs(point.Z)))*(.35f+.65f*h);
            if(fade<=0) continue;
            float lamp=1-S(0,8,Abs(point.X-5-20*Round((point.X-5)/20)));
            float hot=lamp*(1-S(0,9,Abs(point.Y-7)));
            var color=V(.71f,1.16f,1.68f)*(.89f+hot*2.15f+1.16f*h+lightning);
            // Drops catch the throat's amber light or the charge's blue spill. Their
            // trails turn into the pull, then fan out with the returning wave.
            var velocity=fall;
            var u=across;
            var normal=n;
            if(impulse!=0)
            {
                color+=Abs(impulse)*(roar ? V(3.4f,1.31f,.25f) : V(.21f,1.81f,3.6f));
                velocity+=radial*(22*impulse);
                var width=Vector3.Cross(forward,velocity);
                if(width.LengthSquared()<.0001f) continue;
                u=Unit(width);
                normal=Unit(Vector3.Cross(u,velocity));
            }
            u*=(.009f+.00161f*depth)*(.72f+.52f*h);
            var v=velocity*(shutter*(.57f+.79f*h));
            var matrix=new Matrix4x4(u.X,u.Y,u.Z,0,v.X,v.Y,v.Z,0,normal.X,normal.Y,normal.Z,0,b.X,b.Y,b.Z,1);
            float alpha=film.HasValue ? .367f+.205f*hot : .3f+.2f*hot;
            visibleRain[count++]=new(matrix,new Vector4(color,fade*alpha));
        }
        if(count==0) return;
        int size=(int)BitOperations.RoundUpToPowerOf2((uint)count);
        var batch=rainBuffers[BitOperations.Log2((uint)size)] ??= new(Math.Min(size,Drops));
        for(int j=0;j<count;j++) batch[j]=visibleRain[j];
        var hidden=new Instance(CreateTranslation(view-forward),Vector4.Zero);
        for(int j=count;j<batch.Count;j++) batch[j]=hidden;
        scene.Batches.Add(batch.Bind(downpour,RenderPass.Transparent) with { Id="rain" });
    }

    private static ParticleEmitter Spray(int seed, float start, float duration) =>
        new(new ParticleEffect
        {
            Capacity = 420,
            Rate = 1090,
            Duration = duration,
            Shape = ParticleShape.Sphere,
            ShapeSize = new(.056f),
            Direction = Unit(V(-.8f, .57f, 0)),
            Spread = .55f,
            Speed = new(1.7f, 5.6f),
            Lifetime = new(.12f, .42f),
            Size = new(.014f, .081f),
            Stretch = .009f,
            SoftDistance = .036f,
            SizeCurve = ParticleCurve.Line(.46f, 1.72f),
            Opacity = new(.42f, .32f, .083f, 0),
            StartColor = new(.46f, .72f, .92f),
            EndColor = new(.17f, .35f, .47f),
            Drag = .45f
        }, (uint)seed, At(start).Rear - Y * .237f, start);
    private static ParticleEmitter Pulverize(float time, Vector3 position, bool sliding) =>
        new(new ParticleEffect
        {
            Capacity=178, Bursts=[new(0,95),new(.14f,74)],
            Look=ParticleLook.Lit, Shape=ParticleShape.Box,
            ShapeSize=sliding ? V(1,.17f,1) : V(1.91f,.35f,1.54f),
            Speed=new(1.5f,sliding ? 16f : 9.4f), Lifetime=sliding ? new(.32f,.91f) : new(1.1f,2.4f),
            Direction=sliding?Unit(V(-1,.31f,0)):Y, Spread=sliding?.64f:1.97f,
            Drag=1.15f, Gravity=V(.2f,-1.34f,.71f),
            Size=new(.34f,sliding?.79f:1.85f), SizeCurve=new(.21f,1.04f,1.68f,2.18f),
            SoftDistance=.92f, Opacity=new(.18f,.28f,.14f,0),
            StartColor=V(.64f,.49f,.32f),EndColor=V(.34f,.42f,.47f)
        },(uint)(time*101),position,time);

    private static ParticleEmitter Burst(float start, Vector3 position) =>
        new(new ParticleEffect
        {
            Capacity = 610,
            Bursts = [new(0, 385), new(.064f, 219)],
            Lifetime = new(.19f, 1.24f),
            Speed = new(3, 16),
            Direction = Y,
            Spread = 3,
            Size = new(.02f, .097f),
            Drag = .95f,
            Stretch = .036f,
            StartColor = V(12, 4, .21f),
            EndColor = V(2, .06f, 0),
            Collision = ParticleCollision.Floor(0)
        }, 721, position, start);
    private static EnvironmentMap Radiance()
    {
        const int w = 160, h = 80;
        var pixels = new Vector3[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float x = Tau * (i + .5f) / w, a = (.5f - (j + .5f) / h) * PI;
                var v = V(.061f, .133f, .206f) * (.68f + .43f * Sin(a));
                v += V(.53f, .81f, 1.12f) * Exp(-5 * Abs(a - .18f));
                if (Cos(x * 4 + .6f) > .86f && Abs(a - .76f) < .19f) v += V(3.8f, 6.6f, 8.41f);
                if (Cos(x * 3 - .3f) > .969f && Abs(a - .26f) < .56f) v += V(5.91f, 1.47f, .29f);
                if (Abs(a + .36f) < .05f) v += V(.24f, 1.15f, 1.33f);
                pixels[j * w + i] = v;
            }
        return EnvironmentMap.Bake(w, h, pixels, size: 24, samples: 32);
    }

    public Scene Draw(Ride p, float aspect)
    {
        // Keep sub-millimetre details near the origin. Switch coordinates only at cuts
        // where the renderer resets motion history. Replay state stays in road space.
        float anchor = p.T switch { < 5 => -2080, < 10 => -1940, < 15 => -1740, < 22 => -1500, < 24.5f => -1280, _ => 0 };
        if (anchor != origin)
        {
            origin = anchor;
            for (int i = 0; i < 155; i++)
                road.Put(CreateTranslation((i < 124 ? -38-20*i : Gap+20*(i-123))-origin,0,0),i);
            skyline.Place(origin);
            traffic.PlaceSignals(origin);
            Ventilation();
        }
        float travelX = p.Rear.X;
        p = p with { Rear = p.Rear - X*origin };
        var cam = Camera.For(p);
        // Widen vertical coverage on narrow screens before projecting the
        // implosion and the rider's foreground mask through the same lens.
        if (aspect < 1.55f)
            cam = cam with { Degrees = Min(102, 360 / PI * Atan(Tan(cam.Degrees * PI / 360) * 1.55f / aspect)) };
        scene.Batches.Clear();
        scene.CameraShot = cam.Cut;
        float t = p.T;
        scene.ViewProjection = new CameraPose(cam.Eye, cam.Target, cam.Degrees * PI / 180).ViewProjection(aspect, .103f, 930);
        var sun = Unit(V(.51f, .66f, -.74f));
        static float Flash(float seconds) => seconds < 0 ? 0 : Exp(-6 * seconds) * (.7f + .3f * Cos(43 * seconds));
        float lightning = Flash(t - 30.2f) + Flash(t - 45.47f) + Flash(t - 53.6f) + .41f * Flash(t - 7.72f);
        bool close = cam.Cut is 0 or 1 or 2 or 3 or 7 or 9 or 10 or 11 or 22 || cam.Cut==8 && t<31.68f;
        // Keep motion compensation but lock subpixel sampling for the tracked bike.
        scene.Temporal = temporal ? new TemporalAntialiasing(close ? .86f : .89f) { JitterScale = close ? 0 : .65f } : null;
        scene.MotionBlur = !fast && close ? new MotionBlur(cam.Cut == 10 ? .12f : cam.Cut is 0 or 2 or 11 ? .109f : .26f) : null;
        Vector3 hero = p.World(V(.72f, .51f, 0));
        // Shadow texels follow the vehicle instead of snapping to world-space
        // grid lines at speed. Keep the wide establishing views world-stable.
        var shadow = close ? CreateTranslation(-hero) * Lighting.DirectionalShadow(Vector3.Zero, sun, cam.Cut < 3 ? 4.6f : 12)
            : Lighting.DirectionalShadow(cam.Target, sun, 82);
        scene.Lighting = new(shadow, new(cam.Eye, t), new(sun, .546f), default, new(.067f, .11f, .184f, .0021f));
        scene.HdrExposure = -.82f;
        var forward = Unit(cam.Target-cam.Eye);
        float run = Math.Clamp((RoadSpeed(t)-10)/32f,0,1)*(1-S(55,57,t)+S(65.6f,67,t));
        if (cam.Cut is 5 or 6 or 8 or 13 or 14 or 15 or 16 or 17 or 20 or 23) run = 0;
        var travel = new Vector4(forward.Z*run,run,forward.X,p.Seconds);
        scene.DepthOfField = !fast && cam.Cut is 0 or 1 or 2 ? new DepthOfField((cam.Eye - cam.Target).Length(), .83f, .009f) : null;
        scene.Environment = new(skyLight, 0, .866f);
        scene.Weather = new Weather { Lightning = lightning * 3.3f };
        scene.Atmosphere = new Atmosphere
        {
            Density = .0071f,
            Steps = fast ? 4 : 8,
            Distance = 98,
            Albedo = V(.61f, .67f, .89f),
            Ambient = V(.033f, .069f, .146f),
            Anisotropy = .37f,
            LocalLights = .64f,
            SunIntensity = .4f,
            Falloff = .039f
        };
        scene.Reflections = !fast && cam.Cut is 3 or 7 or 9 or 11 ? new ScreenReflections(.43f, 11, 9) : null;
        dome[0] = new(CreateScale(810) * CreateTranslation(cam.Eye), Vector4.One);
        var clouds = lightning < .001f ? sky : new Mesh(sky.Vertices, sky.Indices) { Shading = squall.With("strike", lightning) };
        if ((hero - cam.Eye).Length() < 180)
        {
            frame.Put(p.Chassis); fork.Put(p.Axles);
            var spin = CreateRotationZ(-travelX / Radius);
            wheels.Put(spin * p.Axles);
            front.Put(spin * CreateTranslation(Wheelbase,0,0) * p.Axles);
            wheels.Draw(scene); front.Draw(scene); frame.Draw(scene); PoseRider(p); fork.Draw(scene);
        }
        Salvo(p,(hero-cam.Eye).Length()<180);
        Heat(p);
        traffic.Draw(scene,p,cam,lights,origin);
        TransitTraffic(p,cam);
        StreetWake(t,cam);
        // Draw nearer opaque surfaces first to reject the skyline behind them.
        // The entire lift bay, including the approaching machine, lies
        // beyond the 930 m far plane until the cut below the deck. Keep
        // the span cables, traffic, rain and the lights on the bike.
        if (origin == 0)
        {
            Roadway(p);
            Chase(p);
            Mantis(p,cam);
            TornSteel(t);
        }
        else
        {
            var off=LocalLight.Point(Vector3.Zero,Vector3.Zero,1);
            lights[8]=lights[9]=off;
            lights.AsSpan(^22).Fill(off);
            pressure=default;
        }
        Suspension(t);
        var well=Implosion(p,cam);
        var subject=Vector4.Zero;
        if(well.Z>0)
        {
            var q=Vector4.Transform(new Vector4(hero,1),scene.ViewProjection);
            subject=new(.5f+.5f*q.X/q.W,.5f-.5f*q.Y/q.W,.5f/(q.W*Tan(cam.Degrees*PI/360)),0);
        }
        scene.Lens = new Lens(Vignette: .24f) { Screen = grade.With("travel",travel).With("pressure",pressure).With("well",well).With("foreground",subject), Time = t };
        road.Draw(scene, RenderPass.Color);
        skyline.Draw(scene);
        scene.Batches.Add(dome.Bind(clouds, RenderPass.Color));
        vapor.Draw(scene,RenderPass.Transparent);
        float rainSpeed=cam.Cut is 16 or 17 ? -16 : cam.Cut is 5 or 6 or 8 or 13 or 14 or 15 or 20 or 23 ? 0 : RoadSpeed(t);
        DrawRain(p.Seconds,rainSpeed,cam.Eye,forward,lightning,p);
        float wide = cam.Cut == 23 ? 1 : Pulse(60.2f,61.01f,63.24f,63.95f,t);
        lights[0] = LocalLight.Point(p.World(V(-.34f, .615f, 0)), V(1.76f, .044f, .017f)*(1+22*wide), 1.7f+2*wide);
        lights[1] = LocalLight.Spot(p.World(V(1.61f, .467f, 0)), V(41, 79, 107)*(1+12*wide), 26, Unit(V(1, -.14f + p.Pitch, 0)), .114f, .41f);
        lights[2] = LocalLight.Point(hero + V(-1.14f, 1.54f, -1.4f), V(13.5f, 1.97f, 3.16f), 5);
        lights[3] = LocalLight.Point(hero + V(1.17f, 1.52f, 1.44f), V(7.5f, 13.5f, 20.1f)*(1+5.3f*wide), 5);
        // Hand the road lights over at zero intensity so the tracked paint
        // never catches a discontinuity as we cross a lamp post.
        for (int i = 0; i < 4; i++)
        {
            float x = Floor((travelX-5)/20)*20+5+20*(i/2);
            float level = 1-S(13,20,Abs(travelX-x));
            var lamp=V(x-origin,6.9f,i%2==0 ? 3.9f : -3.9f);
            if(x==25)
            {
                int leg=i%2==0?3:1;
                lamp=Vector3.Transform(lamp+4*X,GripMotion(t,leg));
                level*=1-S(0,.31f,t-ShearTick(leg)/60f);
            }
            lights[4+i]=LocalLight.Point(lamp,V(14,42,68)*level,14);
        }
        lights[12] = LocalLight.Point(hero + V(-1.12f,.28f,1.22f), V(3.21f,.69f,3.62f), 3.4f);
        lights[13] = LocalLight.Point(p.World(V(1.081f,.754f,.069f)), V(.019f,.167f,.282f), .75f);
        if(t is >=Eject-.67f and <WaveTime+1.8f)
        {
            float age=t-WaveTime;
            float energy=.16f*S(Eject-.36f,Eject+.09f,t)+1.33f*Pulse(Infall,WaveTime-.62f,WaveTime-.41f,WaveTime-.105f,t);
            float wave=age>=0?Exp(-age*4.7f):0;
            lights[12]=LocalLight.Point(Cell(p)+.08f*Y,V(.34f,3,5.37f)*(energy+136*wave+42*energy*energy*energy),26);
            lights[13]=t<Eject+.53f
                ? LocalLight.Point(p.World(TailSocket-X*.21f+Y*.112f),V(.36f,2.87f,5.1f)
                    *(.16f*S(Eject-.67f,Eject-.1f,t)+3.61f*Pulse(Eject-.05f,Eject+.021f,Eject+.049f,Eject+.35f,t)),1.82f)
                : LocalLight.Point(Centre(t)+V(-1,1,0),V(297,711,915)*wave,34);
            if(t>=Infall && age<-.094f)
            {
                // Bounce off the near blade keeps the leather and rear rim readable.
                float spill=Pulse(Infall,Infall+.53f,WaveTime-.41f,WaveTime-.094f,t);
                lights[13]=LocalLight.Point(p.Rear+V(-1.3f,1.53f,1.51f),V(6.1f,24.2f,38.6f)*(1+2*wide)*spill,6);
            }
        }
        scene.LocalLights = lights;
        foreach (var emitter in effects ??= [spray, mist, cable, sparks, ripping, grinding, shear, ruptureDust, dustFall, skid, hammer, shockDust, concussion, hiss])
        {
            if (emitter == spray || emitter == mist) emitter.Position = p.Rear - Y * .235f - X * .107f;
            emitter.Advance(p.T);
            emitter.Draw(scene);
        }
        return scene;
    }
    private ParticleEmitter[]? effects;

    private void Roadway(Ride p)
    {
        float incline = S(49, 54, p.T);
        for (int i = 0; i < 12; i++)
        {
            float x = -18 + 1.5f * i;
            var a = V(x, incline * Ramp(x), 0);
            float y = (Ramp(x + 1.5f) - Ramp(x)) * incline;
            lift.Put(CreateScale(Sqrt(2.25f + y * y) / 20, 1, 1) * CreateRotationZ(Atan(y / 1.5f)) * CreateTranslation(a), i);
        }
        lift.Draw(scene);
        float t=p.T;
        landing.Draw(scene,RenderPass.Color);
        if(t<Consumed)
        {
            for(int j=0;j<2;j++)
            {
                shoulders[j].Put(CreateTranslation(Gap,0,0)*GripMotion(t,2*j+1));
                shoulders[j].Draw(scene,RenderPass.Color);
            }
        }
        Rupture(p);
        var posBrace=Brace(t);
        var releaseAge=Max(0,t-Punch);
        if(releaseAge<4.6f)
        {
            anchor.Put(CreateRotationZ(.91f*releaseAge)*CreateRotationX(-1.26f*releaseAge)*
                CreateTranslation(Mount+V(-5.7f,3.43f,1.23f)*releaseAge-Y*(Gravity*releaseAge*releaseAge/2)));
            anchor.Draw(scene);
        }
        float twist=.68f*Sin(PI*S(Punch,Hit,t));
        float spin=Tau*2*Math.Clamp((t-Punch)/(Hit-Punch),0,1)+.27f*Sin(16*Max(0,t-Hit))*Exp(-3*Max(0,t-Hit));
        var throwPose=CreateRotationY(twist+.47f*Sin(spin))*CreateRotationX(spin)*CreateRotationZ(.56f*twist);
        brace.Put(throwPose*CreateTranslation(posBrace));
        brace.Draw(scene);
        float flare=S(Punch-.06f,Punch+.11f,t)*(1-S(Hit,Hit+.53f,t));
        float surge=t<Hit ? 0 : Exp(-9*(t-Hit));
        float rip=t<Rip ? 0 : Exp(-4*(t-Rip));
        float shearFlash=t<49.43f ? 0 : Exp(-2.81f*(t-49.43f));
        lights[^5]=LocalLight.Point(Buckle+V(-2,4,1),V(43,94,138)+V(387,145,26)*rip,14);
        lights[^6]=LocalLight.Point(V(14,-2,-2.61f),V(184,63,14)+V(536,149,39)*shearFlash,18);
        lights[^4]=LocalLight.Point(posBrace+V(-1,1,0),V(48,9,.47f)*flare+V(480,144,24)*(t<Punch?0:Exp(-6*releaseAge))+V(219,62,2)*surge,10);
        if (p.T < 56) return;
        for (int i = 0; i < 150; i++)
        {
            float s = Math.Clamp(p.Seconds + .31f + (i % 5) * .041f, 0, 3.1f);
            var pos = V(-.29f, 2.42f, 5.3f * Sin(33 * i)) + V(4 + 5 * Sin(i), 1 + 4 * Cos(i), Sin(i * 4)) * s - Y * (Gravity * s * s / 2);
            litter.Put(CreateScale(.027f + .03f * (i % 7)) * CreateRotationZ(i + 6 * s) * CreateTranslation(pos), i);
        }
        litter.Draw(scene, RenderPass.Color);
    }

    private readonly record struct Foreleg(Vector3 Root, Vector3 Joint, Vector3 Wrist, Vector3 Tip,
        Vector3 Direction, Vector3 Axle, Matrix4x4 Upper, Matrix4x4 Lower, Matrix4x4 Claw,
        float Guard, float Tension, float Strain);

    private static Matrix4x4 LinkBasis(Vector3 at,Vector3 axis,Vector3 normal)
    {
        var x=Unit(axis);
        var y=Unit(Vector3.Cross(normal,x));
        var z=Vector3.Cross(x,y);
        return new(x.X,x.Y,x.Z,0,y.X,y.Y,y.Z,0,z.X,z.Y,z.Z,0,at.X,at.Y,at.Z,1);
    }

    private static Foreleg ArmPose(Ride p, Vector3 shoulder, int k, float origin)
    {
        float t=p.T;
        float cock=Pulse(47.54f,49.74f,49.74f,50.61f,t);
        float slam=Pulse(45.42f,47.72f,48.54f,50.95f,t);
        float wind=Pulse(48.07f,49.89f,50.13f,51.97f,t);
        float lag=Peer(t-.18f-.044f*k)-Peer(t);
        float roll=Sin(p.Seconds*1.98f+k)+lag*.93f;
        float flinch=Stagger(t-.04f);
        float drive=ChargeLean(t);
        var root=shoulder+V(.14f+k*.48f*cock,-1.04f,2.64f*k)+Y*(.53f*k*Peer(t)*HookRelease(t,k));
        var tip=StrikeTip(p,k)-X*origin;
        var rest=V(-.82f+.11f*roll,.55f+.139f*Cos(p.Seconds*1.72f+k),k*.39f);
        var lift=k<0 ? V(-.47f,.6f,-.38f) : V(-.18f-.48f*cock,.81f,.76f);
        var aim=Vector3.Lerp(rest,lift,k<0 ? slam : wind);
        aim=Vector3.Lerp(aim,V(-.52f,.32f,k*1.33f),S(54,57,t)-S(62,66,t));
        // The wrists climb around the trapped tips as the head drops.
        // Lift the elbows off the rider's line through the open bay.
        aim=Vector3.Lerp(aim,V(-.91f,1.21f,k*1.02f),Pulse(61.43f,61.82f,62.06f,62.54f,t));
        float guard=Guard(t,k);
        float reach=HookRelease(t,k);
        var grip=V(k>0?.36f:.57f,.51f,k>0?-.43f:-1.41f);
        aim=Vector3.Lerp(grip,aim,reach)+Y*(.56f*Sin(PI*reach));
        // At rest the coxa drops from the saddle. The heavy femur
        // folds up in front of it and the shorter tibia doubles back
        // underneath, with its teeth facing the inner femoral spines.
        float spread=Pulse(35.86f,36.6f,37.03f,38.13f,t);
        float reachBeat=Running(t)*Sin(Stride(t)+k*.82f);
        float elapsed=t-Detonation[k>0?1:6]/60f;
        float kick=Pulse(0,.197f,.222f,.57f,elapsed)-.19f*Pulse(.48f,.61f,.67f,.88f,elapsed);
        var folded=root+V(-12.24f-1.53f*reachBeat-2.39f*spread+2.76f*kick+1.18f*flinch,-1.03f+1.07f*roll-1.51f*kick+4.11f*flinch+.89f*drive,
            k*(3.39f+.71f*roll+8.1f*spread)+lag*1.98f-1.61f*k*kick+2.11f*k*flinch);
        var closing=Unit(V(.154f+.106f*roll-.47f*spread+.51f*drive+.31f*flinch,-.98f,k*(-.103f+.37f*spread)+.24f*lag));
        var wrist=Vector3.Lerp(tip+Sickle*Unit(aim),folded,guard);
        var direction=Unit(Vector3.Lerp(-Unit(aim),closing,guard));
        tip=wrist+Sickle*direction;
        // The inboard elbow must swing outside the girder before
        // it can rise through the plane of the track.
        var outside=k>0?Vector3.Lerp(V(1,.37f,-.19f),V(.34f,.84f,.7f),S(26.43f,27.81f,t)):V(.34f,.84f,-.7f);
        var pole=Vector3.Lerp(outside,V(.81f,-1.27f,k*.91f),Crossing(t));
        pole=Vector3.Lerp(pole,V(.42f,-1.39f,k*.16f),guard);
        pole=Vector3.Lerp(pole,V(1.63f,-.41f,k*.31f),Pulse(44.87f,46.66f,52.58f,54.13f,t));
        pole=Vector3.Lerp(pole,V(1,.21f,k*.53f),Pulse(61.4f,61.84f,62.11f,62.58f,t));
        var joint=HingeAt(root,wrist,17,18.6f,pole);
        // The bearing's axis is perpendicular to both links. Carry that
        // reference through the stroke instead of rolling about world up.
        var pin=Unit(Vector3.Cross(joint-root,wrist-joint));
        // Near full closure the blade and femur are almost parallel.
        // Preserve a lateral hinge axis through that singularity.
        var hingeAxis=Vector3.Cross(Unit(wrist-joint),direction);
        var axle=Vector3.Lerp(hingeAxis,Vector3.Cross(-X,direction),S(30.17f,32.41f,t));
        axle=Unit(axle);
        var upper=LinkBasis(root,joint-root,pin);
        var lower=LinkBasis(joint,wrist-joint,pin);
        var claw=LinkBasis(wrist,tip-wrist,axle);
        return new(root,joint,wrist,tip,direction,axle,upper,lower,claw,guard,(k>0?wind:slam)*.36f,Anger(t)+Abs(kick));
    }

    private void TransformBridge(Ride p)
    {
        float t=p.T;
        var head=SkullCenter(p)-origin*X;
        var headPose=HeadPose(p,head);
        var body=BodyPose(p,origin);
        var shoulder=Anatomy(p,head,body);
        pressure=default;
        Face(p,headPose);
        lights[^1]=LocalLight.Point(head+V(-9,6,-5),V(139,269,307),23);
        lights[^2]=LocalLight.Point(head+V(-2,7,9),V(396,101,26),22);
        lights[^3]=LocalLight.Point(head+V(-8,-5,0),V(37,58,92),18);
        int link=0;
        for(int j=0;j<2;j++)
        {
            int k=Sides[j];
            var (root,joint,wrist,tip,direction,axle,upper,lower,claw,guard,tension,strain)=ArmPose(p,shoulder,k,origin);
            var wing=WingPose(p,body,j);
            wings.Put(wing,j);
            for(int n=0;n<4;n++)
            {
                int slot=k>0?n:7-n;
                Armor(p,slot,Housing(slot,body,headPose,wing,lower));
            }
            truss.Put(CreateScale(17,1.31f,1.41f)*upper,j*3);
            truss.Put(CreateScale(18.6f,2.13f,1.72f)*lower,j*3+1);
            truss.Put(CreateScale(Vector3.Distance(root,shoulder),1.73f,1.69f)*LinkBasis(root,shoulder-root,X),j*3+2);
            hinge.Put(CreateScale(1.18f)*lower,j*3);
            hinge.Put(CreateScale(1.09f)*claw,j*3+1);
            hinge.Put(CreateScale(1.07f)*upper,j*3+2);
            blade.Put(CreateScale(Sickle,2.74f,1.74f)*claw,j);
            comb.Put(LinkBasis(joint,wrist-joint,axle),j);
            var digit=Unit(Vector3.Lerp(V(.71f,.41f,k*.32f),V(-.32f,-1,k*.11f),guard));
            tarsi.Put(CreateScale(.36f+.64f*guard,.56f,.56f)*LinkBasis(tip-2.32f*direction,digit,Z),j);
            float heat=.26f+.57f*guard+.71f*strain+1.64f*Pulse(24,25,28.41f,30,t)+1.43f*Pulse(55.09f,58.5f,61.6f,64,t)+6.1f*p.Jaw;
            edges.Put(CreateScale(Sickle/19.6f,.75f,.61f)*claw,new Vector4(heat,heat,heat,1),j);
            for(int n=0;n<5;n++)
            {
                float flare=.21f*Pulse(34.77f+n*.069f,36.32f+n*.05f,37.08f,38.82f,t);
                float a=.058f+flare+tension+.023f*Sin(p.Seconds*5.1f+n);
                for(int side=0;side<2;side++)
                {
                    float s=side==0?-1:1;
                    guards.Put(CreateScale(1,s*.75f,.72f)*CreateRotationZ(s*a)*CreateTranslation(2.15f+2.92f*n,s*1.01f,0)*lower,
                        10*j+5*side+n);
                }
            }
            // Separate telescoping pistons across the elbow and the wrist.
            // Their lugs stay attached even as the steel bracing changes length.
            void Ram(int index,Vector3 a,Vector3 b)
            {
                int slot=j*4+index;
                var d=Unit(b-a);
                float length=Vector3.Distance(a,b);
                float barrel=Min(4.31f,length*.82f);
                piston.Put(Span(a,a+d*(barrel/.56f),1,1),slot);
                rods.Put(Span(a+d*(barrel-.27f),b,1,1),slot);
                actuator.Put(CreateTranslation(a),slot*2);
                actuator.Put(CreateTranslation(b),slot*2+1);
            }
            for(int u=0;u<2;u++)
            {
                var split=(u==0?-1:1)*.94f*Z;
                Ram(u,Vector3.Lerp(root,joint,.71f)+split-Y,Vector3.Lerp(joint,wrist,.34f)+split+.96f*X);
                Ram(u+2,Vector3.Lerp(joint,wrist,.71f)+split+.7f*X,Vector3.Lerp(wrist,tip,.31f)+split+Y);
            }
            for (int n = 0; n < 10; n++)
            {
                // The lines now run down the outside of the articulated
                // arm to the wrist. They cannot span the face or the road.
                float time=t*.83f;
                var a = Vector3.Lerp(joint, root, n * .046f);
                var end=Vector3.Lerp(wrist,joint,.13f+.031f*n);
                var last=a;
                for(int strand=1;strand<=5;strand++)
                {
                    float u=strand*.2f;
                    var pt=Vector3.Lerp(a,end,u)+u*(1-u)*V(2*Sin(3*time+n-u*5),-7-1.9f*Sin(n),k*(5+1.7f*Sin(n+2*time-u*3)));
                    blocks.Put(Span(last,pt,.112f,.112f),link++);
                    last=pt;
                }
            }
        }
        wings.Draw(scene);
        DrawArmor(t);
        comb.Draw(scene); tarsi.Draw(scene); guards.Draw(scene);actuator.Draw(scene);piston.Draw(scene);rods.Draw(scene);
        truss.Draw(scene); hinge.Draw(scene); blade.Draw(scene); edges.Draw(scene); blocks.Draw(scene, RenderPass.Color);
    }

    private void Suspension(float t)
    {
        int cableId = 0;
        for (int i = 0; i < Spans; i++)
        {
            float x = 13 - origin - 200 * i;
            float release=S(30.2f,32.9f,t);
            float top=35-28.8f*release;
            for (int j = 0; j < 2; j++)
            {
                int k = Sides[j];
                var a = V(x - 200, 35, k * 7.86f);
                var b = i == 0 ? V(x,top,k*8.3f) : V(x, 35, k * 7.86f);
                var last = a;
                ties.Put(Span(V(x - 200, -25, k * 7.86f), a, 2.5f, 2.3f), i * 3 + j);
                for (int n = 1; n <= 25; n++)
                {
                    float u = n / 25f;
                    float slack=i==0 ? 96-76*release : 96;
                    var here=Vector3.Lerp(a,b,u)-Y*(slack*u*(1-u));
                    here+=Sin(PI*u)*Sag(here.X+origin,k,t);
                    if(i==0)here+=Z*(k*6*Sin(u*PI)*Recoil(t-.64f*(1-u),30.23f,1.03f));
                    if(i==0 && n==25 && BearingAge(k,t)>0)
                    {
                        // The stay follows its socket until the end pulls out,
                        // then whips back against the last intact hanger.
                        float age=BearingAge(k,t);
                        var loose=V(6.74f,1.02f,k*6.58f)+V(1.39f,-2.31f,k)*Recoil(age,.34f,3);
                        here=Vector3.Lerp(BearingPath(k,t),loose,S(.28f,.68f,age));
                    }
                    struts.Put(Span(last, here, .29f, .29f), cableId++);
                    if (n < 25) struts.Put(Span(here, V(here.X, .26f, k * 5.91f), .071f, .071f), cableId++);
                    last = here;
                }
            }
            ties.Put(Span(V(x - 200, 31, -8), V(x - 200, 31, 8), 2.21f, 2.21f), i * 3 + 2);
        }
        ties.Draw(scene, RenderPass.Color); struts.Draw(scene, RenderPass.Color);
    }
}
