using static MantisProject.Foundry.Finish;
namespace MantisProject;

// Passing times are shared by the choreography, the mix and the clearance check.
// The queue slows to a stop before the opening in the bridge.
internal sealed partial class Traffic
{
    internal readonly record struct Car(string Model, float Pass, float Lane)
    {
        public float Width => Model == "van" ? 1.24f : Model == "cab" ? .89f : 1.06f;
        public float HalfLength => Model == "van" ? 2.99f : 2.5f;
        private static float Flow(float t)
        {
            float u = Math.Clamp((t-42)/6,0,1);
            return Min(48,t)-6*u*u*u*(1-u*.5f);
        }
        public float XAt(float t) => DistanceAt(Pass)+.72f + 14.25f*(Flow(t)-Flow(Pass));
    }
    private static readonly Car[] Vehicles =
    [
        new("cab",2.79f,-2.78f), new("saloon",4.46f,2.98f), new("van",6.93f,-2.6f),
        new("cab",8.75f,3.6f), new("saloon",10.72f,-2.79f), new("van",12.6f,-2.2f),
        new("cab",15.52f,-2.87f), new("saloon",16.16f,4.05f),
        new("cab",17.14f,.33f), new("saloon",18.2f,-4.05f),
        new("van",19.54f,-.69f), new("saloon",19.54f,4.31f),
        new("cab",21.64f,1.72f), new("van",22.9f,-3.78f), new("saloon",24.25f,-.79f),
        new("cab",25.8f,3.55f), new("van",34.75f,3.85f), new("saloon",38.75f,2.81f),
        new("saloon",40.55f,3.94f), new("van",41.65f,-.67f), new("cab",41.74f,4.23f),
        new("cab",42.65f,-4.13f), new("saloon",43.89f,.45f), new("van",45.25f,3.89f),
        new("cab",46.6f,-3.24f), new("saloon",48.92f,-1.28f), new("van",51.43f,2.99f)
    ];
    public static int LampCount => Vehicles.Length;
    private readonly Rig[] cars, rims;
    private readonly Rig train, shuttle, portals, contact, express;
    private const int Convoy = 90;
    private static readonly Vector3[] PaintColors =
    [
        V(.047f,.19f,.28f), V(.58f,.65f,.72f), V(.37f,.034f,.052f),
        V(.068f,.084f,.16f), V(.19f,.14f,.34f)
    ];

    public Traffic(Assets assets)
    {
        var parts = assets.Scene("traffic").Primitives;
        var shared = new Dictionary<(string,string), Mesh>();
        var panels = new Dictionary<string, Mesh[]>();
        Rig Vehicle(string name, int color, int count)
        {
            var list = new List<Mesh>();
            foreach (var part in parts.Where(q=>q.MeshName == name))
            {
                string slot = part.MaterialName;
                if (shared.TryGetValue((name,slot),out var ready))
                {
                    list.Add(ready);
                    continue;
                }
                var src = part.Mesh;
                Vector3 paint = name == "cab" ? V(.93f,.38f,.034f) : PaintColors[color%PaintColors.Length];
                var mat = slot switch
                {
                    "lacquer" => new PbrMaterial(new(paint,1),.34f,.233f),
                    "tyre" => new(new(Dark,1),.024f,.52f),
                    "smoke" => new(new(.008f,.032f,.061f,1),.39f,.141f,name == "train" ? V(.67f,.39f,.14f) : default),
                    "beam" => new(Vector4.One,.17f,.23f,V(4,6.8f,9)),
                    "stop" => new(new(.84f,.013f,.01f,1),.16f,.19f,V(7.8f,.038f,.042f)),
                    "sign" => new(new(Brass,1),.15f,.28f,V(3.7f,1.23f,.074f)),
                    _ => src.Material!.Value
                };
                var m = Geometry.RemoveDegenerateTriangles(new Mesh(src.Vertices,src.Indices)
                    { Material = mat, Maps = src.Maps, Uv1 = src.Uv1 });
                if (slot != "lacquer") shared[(name,slot)] = m;
                list.Add(m);
            }
            if (name is "van" or "saloon" or "cab")
            {
                if (!panels.TryGetValue(name,out var trim)) panels[name] = trim = Trim(name).Build([]);
                list.AddRange(trim);
            }
            return new(name,list.ToArray(),count);
        }
        cars = Vehicles.Select((q,i)=>Vehicle(q.Model,i,1)).ToArray();
        var wheel = WheelFace().Build([]);
        rims = Vehicles.Select(_ => new Rig("wheelFace", wheel, 4)).ToArray();
        train = Vehicle("train",1,10);
        shuttle = Vehicle("shuttle",0,12);
        express = new("avenues", Commuter().Build([]), Convoy*4);
        var girder = assets.Mesh("gantry");
        var body = Geometry.RemoveDegenerateTriangles(new Mesh(girder.Vertices,girder.Indices)
            { Material = new(Vector4.One,.67f,.34f) });
        var led = new Model();
        foreach(int k in Sides)
        {
            for(int j=-1;j<=1;j++)
            {
                float z = j*2.74f;
                led.Beam(j==0 ? Plasma : Amber, Blue,V(.45f*k,5.68f,z-.38f),V(.45f*k,5.29f,z),.068f,.087f);
                led.Beam(j==0 ? Plasma : Amber, Blue,V(.45f*k,5.29f,z),V(.45f*k,5.68f,z+.38f),.068f,.087f);
            }
            led.Tube(k==1 ? Plasma : Pink,Blue,V(-.192f,1.47f,k*5.53f),V(-.192f,3.28f,k*5.53f),.027f);
            led.Tube(Pink,Fire,V(0,6.29f,k*3.8f),V(0,6.47f,k*3.8f),.084f);
        }
        led.Box(Ice,Ivory,V(0,5.034f,0),V(.2f,.044f,6.7f));
        portals = new("signal", [body, .. led.Build([])], 33);
        var mask = new Model();
        mask.Quad(Rubber,Dark,V(-.5f,0,-.5f), V(-.5f,0,.5f), V(.5f,0,.5f), V(.5f,0,-.5f));
        var shadow = assets.Surface("contact").CreateMaterial(new(Vector4.One,0,1));
        contact = new("contact",mask.Build([],(_,m)=>new Mesh(m.Vertices,m.Indices)
            { Shading = shadow, Maps = new(Alpha: AlphaMode.Blend), Uv1 = m.Vertices.Select(v=>v.UV).ToArray() }),Vehicles.Length+3);
    }

    // Cover the smooth wheel discs in the source model with a recessed centre,
    // a turned lip and swept spokes. All four faces share one instanced draw.
    private static Model WheelFace()
    {
        static Vector3 Radial(float a) => V(Cos(a), Sin(a), 0);
        var m = new Model();
        m.Tube(Steel, Dark, -Z * .04f, Z * .01f, 1, 32);
        m.Ring(Steel, Edge, .03f * Z, .94f, .052f, .038f, 32, 6);
        m.Tube(Steel, Gun, Vector3.Zero, Z * .09f, .28f, 12);
        m.Tube(Steel, Edge, Z * .09f, Z * .13f, .16f, 12);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Tau / 7;
            m.Beam(Steel, Edge * .72f, .19f * Radial(a) + .063f * Z,
                .93f * Radial(a + .24f) + .031f * Z, .136f, .047f);
        }
        return m;
    }

    private void Roll(Scene scene, int index, Vector3 pos, float origin)
    {
        // Axle centres and outer faces measured on the three traffic meshes.
        var (rear, front, radius, halfWidth, rim) = Vehicles[index].Model switch
        {
            "cab" => (-1.1925f, 1.4875f, .305f, .809f, .18f),
            "van" => (-1.655f, 2.005f, .352f, .975f, .204f),
            _ => (-1.355f, 1.475f, .334f, .915f, .23f)
        };
        var turn = CreateRotationZ(-(pos.X + origin) / radius);
        for (int i = 0; i < 4; i++)
        {
            int side = Sides[i % 2];
            var hub = pos + V(i < 2 ? rear : front, radius, side * halfWidth);
            rims[index].Put(CreateScale(rim * side, rim, rim * side) * turn * CreateTranslation(hub), i);
        }
        rims[index].Draw(scene, RenderPass.Color);
    }

    // The secondary avenues are well below the actor, but they cross the
    // profile camera's frame. Give the traffic real silhouettes and light bars.
    private static Model Commuter()
    {
        var m = new Model();
        m.Loft(Enamel,V(.29f,.34f,.42f),Y,8,
            (V(-2.33f,.63f,0),.29f,.88f), (V(-1.9f,.63f,0),.43f,1.09f),
            (V(1.72f,.55f,0),.37f,1.06f), (V(2.25f,.52f,0),.22f,.82f));
        m.Loft(Lacquer,Gun,Y,8, (V(-1.83f,.89f,0),.1f,.78f),
            (V(-.84f,1.03f,0),.41f,.81f),(V(.51f,1.03f,0),.39f,.75f),(V(1.47f,.78f,0),.073f,.73f));
        m.Box(Red,Fire,V(-2.34f,.72f,0),V(.09f,.21f,1.63f));
        foreach (int s in Sides)
        {
            m.Box(Ice,Ivory,V(2.26f,.62f,.56f*s),V(.08f,.17f,.49f));
            m.Tube(Rubber,Dark,V(s*1.52f,.319f,-1),V(s*1.52f,.319f,1),.319f,8);
        }
        return m;
    }

    internal static Vector3 Avenue(float x) => V(x,-5+6*Sin(.011f*x),29+6*Sin(x*.018f));

    private void Commuters(Scene scene, float time, float origin)
    {
        // Time runs at the same reduced rate as the bike during the leap.
        for(int lane=0;lane<4;lane++)
        {
            int s = lane%2==0 ? 1 : -1;
            for(int i=0;i<Convoy;i++)
            {
                float travel = i*40+12*Sin(i*11+3*lane)+s*(14+2*lane)*time;
                float x = travel-3600*Floor(travel/3600)-2810;
                var pos = V(x,-41.37f,s*13.45f);
                float yaw = s==1 ? 0 : PI, pitch = 0;
                if(lane>=2)
                {
                    float edge=24*Floor(x/24);
                    var a=Avenue(edge);
                    var b=Avenue(edge+24);
                    pos=Vector3.Lerp(a,b,(x-edge)/24)+V(0,.905f,-s*1.53f);
                    yaw-=Atan2(b.Z-a.Z,24);
                    pitch=s*Atan2(b.Y-a.Y,24);
                }
                var pose = CreateScale(.92f+.11f*(i%3),1,1)*CreateRotationZ(pitch)*CreateRotationY(yaw);
                express.Put(pose*CreateTranslation(pos-X*origin),lane*Convoy+i);
            }
        }
        express.Draw(scene,RenderPass.Color);
    }

    public void PlaceSignals(float origin)
    {
        for(int i=0;i<33;i++) portals.Put(CreateTranslation(-115-68*i+(i==4?23:0)-origin,0,0),i);
    }

    // Cargo doors, a cab livery and the split light bar make each vehicle
    // recognizable before the rider has drawn alongside it.
    private static Model Trim(string name)
    {
        var m = new Model();
        bool van = name == "van", cab = name == "cab";
        float rear = van ? -2.982f : cab ? -2.363f : -2.489f;
        float half = van ? 1.01f : cab ? .854f : .923f;
        float y = van ? .567f : cab ? .468f : .414f;
        m.Box(Alloy,Dark,V(rear,y,0),V(.095f,.142f,half*1.87f));
        m.Box(Steel,Gun,V(rear-.047f,y+.083f,0),V(.01f,.024f,half*1.79f));
        m.Box(Rubber,Dark,V(rear-.056f,y+.153f,0),V(.046f,.186f,.512f));
        m.Box(Enamel,Ivory,V(rear-.081f,y+.158f,0),V(.008f,.128f,.45f));
        for(int i=0;i<8;i++)
            m.Box(Rubber,Dark,V(rear-.088f,y+.154f,-.15f+i*.042f),V(.008f,.077f,i%3==0 ? .024f : .015f));
        foreach(int s in Sides)
        {
            Vector3 P(float x,float h,float z) => V(x,h,s*z);
            m.Box(Pink,Fire,P(rear-.055f,y+.019f,half*.72f),V(.014f,.022f,.31f));
            m.Beam(Teal,Blue,P(-1.05f,.344f,half), P(.96f,.344f,half),.017f,.015f);
            if(van)
            {
                m.Box(Alloy,Gun,P(-2.954f,1.53f,.415f),V(.044f,1.619f,.79f));
                m.Box(Enamel,V(.095f,.164f,.204f),P(-2.98f,1.55f,.415f),V(.025f,1.54f,.73f));
                m.Box(Lacquer,Dark,P(-2.998f,1.793f,.415f),V(.022f,.83f,.64f));
                m.Box(Steel,Edge,P(-3.009f,1.244f,.14f),V(.049f,.06f,.161f));
                for(int j=0;j<4;j++)
                {
                    m.Box(Alloy,Dark,P(-3.013f,1.45f+.103f*j,.415f),V(.018f,.024f,.64f));
                    m.Box(Steel,Edge,P(-2.984f,.912f+.41f*j,.81f),V(.048f,.109f,.087f));
                    m.Beam(Amber,Brass,P(-3.001f,.88f,.15f+.14f*j),P(-3.001f,1.03f,.24f+.14f*j),.047f,.012f);
                }
                m.Box(Plasma,Blue,P(-3.012f,2.172f,.415f),V(.011f,.029f,.607f));
                m.Box(Red,Fire,P(-2.967f,1.61f,.918f),V(.024f,1.47f,.021f));
                m.Box(Alloy,Gun,P(-.914f,1.49f,1.013f),V(3.68f,.88f,.034f));
                for(int j=0;j<5;j++) m.Beam(Teal,Blue,P(-2.57f+.33f*j,1.29f,1.036f),
                    P(-2.38f+.33f*j,1.71f,1.036f),.097f,.018f);
            }
            else
            {
                float z = cab ? .59f : .68f;
                m.Beam(Alloy,Dark,P(rear-.015f,.827f,.017f),P(rear+.062f,.873f,z),.108f,.051f);
                m.Beam(Red,Fire,P(rear-.041f,.835f,.027f),P(rear+.036f,.881f,z),.024f,.019f);
                m.Tube(Steel,Edge,P(rear,.321f,z),P(rear-.057f,.321f,z),.058f,16);
                m.Tube(Rubber,Dark,P(rear-.057f,.321f,z),P(rear-.061f,.321f,z),.045f,16);
                if (!cab) continue;
                m.Box(Alloy,Dark,P(0,.764f,.859f),V(3.66f,.166f,.022f));
                for(int j=0;j<24;j++)
                    m.Box(Enamel,Ivory,P(-1.72f+j*.146f,j%2==0?.722f:.798f,.876f),V(.068f,.068f,.013f));
            }
        }
        if (cab) m.Box(Rubber,Dark,V(-.31f,1.63f,0),V(.045f,.154f,.41f));
        return m;
    }

    // Minimum gap of conservative plan-view boxes. Include the helmet's lateral
    // travel when the rider banks and the front wheel's offset during steering.
    public static float Clearance(Ride p)
    {
        float best = 100;
        foreach(var v in Vehicles)
        {
            float dx = Max(0,Abs(v.XAt(p.T)-p.Rear.X-.72f)-v.HalfLength-1.17f);
            float dz = Max(0,Abs(p.Lane-v.Lane)-v.Width-.447f-1.4f*Abs(Sin(p.Bank))-1.9f*Abs(Sin(p.Yaw)));
            best = Min(best,Sqrt(dx*dx+dz*dz));
        }
        return best;
    }

    public static float Rush(Ride p)
    {
        float gain = 0;
        foreach(var car in Vehicles)
        {
            float d = (car.XAt(p.T)-p.Rear.X)/5;
            gain = Max(gain,1/(1+d*d));
        }
        return gain;
    }

    public void Draw(Scene scene,Ride p,Camera cam,LocalLight[] lights,float origin)
    {
        for(int i=0;i<cars.Length;i++)
        {
            var car = Vehicles[i];
            var pos = V(car.XAt(p.T)-origin,0,car.Lane);
            contact.Put(CreateScale(car.HalfLength*2.42f,1,car.Width*2.82f)*CreateTranslation(pos+Y*.016f),new(.76f,0,0,1),i);
            var tail = pos + V(-car.HalfLength-.12f,.52f,0);
            lights[14+i] = LocalLight.Point(tail,V(2.65f,.035f,.018f),2.74f);
            if (Abs(pos.X-cam.Eye.X)>305) continue;
            // Keep offscreen shadow casters. Skip the velocity draws for cars
            // that cannot contribute to either the image or the sun shadow.
            var extent = V(car.HalfLength+1,4,car.Width+1);
            if (!Geometry.Visible(pos-extent,pos+extent,scene.ViewProjection)
                && scene.Lighting is { } sun && !Geometry.Visible(pos-extent,pos+extent,sun.LightViewProjection)) continue;
            cars[i].Put(CreateTranslation(pos));
            cars[i].Draw(scene);
            if (Abs(pos.X - cam.Eye.X) < 55) Roll(scene, i, pos, origin);
        }
        // Feathered occlusion under the tires and engine. Fade it at the lip of the ramp.
        float opacity = 1-S(55,56,p.T)+S(65.65f,66.1f,p.T);
        var ground = (p.Rear with { Y = .016f }) - Z*(Radius*Sin(p.Bank));
        var align = CreateRotationY(p.Yaw)*CreateTranslation(ground);
        int first = Vehicles.Length;
        contact.Put(CreateScale(2.74f,1,.95f)*CreateTranslation(.72f,0,0)*align,new(.58f*opacity,0,0,1),first);
        contact.Put(CreateScale(.74f,1,.39f)*align,new(.94f*opacity,0,0,1),first+1);
        contact.Put(CreateScale(.6f,1,.32f)*CreateTranslation(Wheelbase,0,0)*align,new(.91f*opacity,0,0,1),first+2);
        contact.Draw(scene,RenderPass.Transparent);
        // Two lines in opposite directions on the stacked deck to the left.
        for(int j=0;j<2;j++) for(int i=0;i<5;i++)
        {
            float x = j==0 ? -1304-23*p.T+i*19.86f : -1042+17*p.T-i*19.86f;
            train.Put(CreateRotationY(j*PI)*CreateTranslation(x-origin,6.33f+7*j,-22-5*j),5*j+i);
        }
        train.Draw(scene,RenderPass.Color);
        Commuters(scene,p.Seconds,origin);
        for(int i=0;i<12;i++)
        {
            int sign = i%2==0 ? -1 : 1;
            float x = -610 - 207*(i%6) + (p.T-29)*(sign*22f+6);
            shuttle.Put(CreateRotationY(sign<0?PI:0)*CreateTranslation(x-origin,15+6*(i%4)+.47f*Sin(p.T+i),sign*(17+i*2)),i);
        }
        // Last pair banks away from the expanding wing cases.
        for(int j=0;j<2;j++)
        {
            int side=j==0 ? 1 : -1;
            float fly=p.T-32.8f-j*1.91f;
            float climb=S(2,7,fly);
            var pos=V(29-origin+side*fly*29,12+5*j+24*climb+1.3f*Sin(fly*1.87f),side*(31+7*j+5*climb));
            shuttle.Put(CreateRotationX(.37f*Sin(fly))*CreateRotationZ(.35f*Pulse(2,4,5,7,fly))
                *CreateRotationY(side<0?PI:0)*CreateTranslation(pos),j+10);
        }
        shuttle.Draw(scene,RenderPass.Color);
        portals.Draw(scene);
    }
}
