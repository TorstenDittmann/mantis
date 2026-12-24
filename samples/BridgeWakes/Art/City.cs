using static MantisProject.Foundry.Finish;

namespace MantisProject;

// A continuous city, built around a high expressway through the upper quarter of the towers.
internal sealed partial class Stage
{
    private const float Street = -108;
    private static readonly Vector3 Slate = V(.078f,.104f,.135f);
    private static readonly Vector3 Brick = V(.264f,.105f,.065f);
    private static readonly Vector3 Pine = V(.029f,.131f,.088f);
    private static readonly Finish[] Beacons = [Lantern, Jade, Pink, Lilac, Red, Amber];

    private static int District(float x) => x switch
    {
        < -1890 => 0, < -1550 => 1, < -1080 => 2, < -275 => 3, < 110 => 4, _ => 5
    };

    // Spill from the exchange floors, transit lines and the covered market.
    private static readonly (Vector3 Position, Vector3 Color)[] Glow =
    [
        (V(-2084,8,11),V(21,98,139)), (V(-1920,6,-12),V(137,43,9)),
        (V(-1702,8,-11),V(131,13,74)), (V(-1433,7,11),V(183,37,17)),
        (V(-1244,8,-11),V(198,51,12)), (V(-445,8,-11),V(16,124,197)),
        (V(-220,9,-11),V(122,15,68)), (V(-89,6,12),V(189,41,5)),
        (V(69,7,12),V(13,92,148)), (V(168,7,-11),V(177,51,11)),
        (V(321,9,11),V(197,47,14)), (V(368,7,-12),V(16,121,199))
    ];

    private void Ventilation()
    {
        for(int i=0;i<Glow.Length;i++)
            lights[14+Traffic.LampCount+i] = LocalLight.Point(Glow[i].Position-X*origin,Glow[i].Color,32);
        int n=0;
        foreach(int s in Sides)
        for(int j=-34;j<14;j++)
        {
            float x = j*96+24, h = 19+6*Sin(73*j+s);
            float angle = j*.81f+s;
            var tint = District(x) switch
            {
                2 when s>0 => V(.79f,.079f,.31f),
                0 or 4 or 5 when s>0 => V(1.21f,.35f,.09f),
                _ => V(.146f,.51f,.86f)
            };
            void Column(Vector3 basePoint, float width, float height, float yaw, Vector3 light)
            {
                var matrix = CreateScale(width,height,1)*CreateRotationY(yaw)*CreateTranslation(basePoint-X*origin);
                vapor.Put(matrix,new Vector4(light,n*.83f),n++);
            }
            var vent = V(x,-5.19f,s*(s<0?17+LiftBay(x):17));
            Column(vent,h*.91f,h,angle,tint);
            Column(vent,h*.77f,h*.87f,angle+1.57f,tint*.67f);
            Column(V(x+16,-52,s*20),69,66,.22f*s,V(1.79f,.479f,.104f));
        }
    }

    private static Vector3 Windows(int style, int seed, int quarter) =>
        V((style+.5f)/10,((seed&255)+.5f)/256,(quarter+.5f)/8);

    private static void Billboard(Model m, Vector3 center, int side, float w, float h, int symbol, int seed)
    {
        m.Box(Alloy,Dark,center,V(w+.34f,h+.4f,.53f));
        m.Panel(Finish.Sign,V((symbol+.5f)/8,(seed%23+.5f)/23,(seed&1)*.82f),
            center-side*Z*.29f,side*X*w,Y*h);
    }

    private static float Setback(float x,int s) =>
        (s<0 ? LiftBay(x) : 0) + 35 + 5.2f*Sin(.0083f*x+s)+3.2f*Cos(.017f*x+2*s) + 16*Exp(-Pow((x+513)/148,2));

    // Leave a full-height shaft outside the west rail. The insect comes up
    // here, so move the lower pilings, terraces and upper crossing together.
    private static float LiftBay(float x)=>33*Pulse(26,94,226,320,x);

    // One shared road-space transform. Cull before submission so the
    // velocity pass also skips geometry outside the camera. Pad for jitter.
    private sealed class Skyline(IEnumerable<Mesh?> city)
    {
        private readonly DynamicInstances placement = new(1), still = new(1) { [0] = new(Matrix4x4.Identity,Vector4.One) };
        private readonly List<(Mesh Mesh, Vector3 Min, Vector3 Max)> blocks = [];
        private IEnumerator<Mesh?>? work = city.GetEnumerator();

        /// <summary>Build the next part of the city. False once it stands.</summary>
        public bool Build()
        {
            if (work == null) return false;
            if (!work.MoveNext())
            {
                work = null;
                return false;
            }
            if (work.Current is { } mesh)
            {
                var bounds = InstanceBlocks.Of(still.Bind(mesh,RenderPass.Color));
                blocks.Add((mesh,bounds.Min(0)-new Vector3(3),bounds.Max(0)+new Vector3(3)));
            }
            return true;
        }

        public void Place(float origin) => placement[0]=new(CreateTranslation(-origin,0,0),Vector4.One);

        public void Draw(Scene scene)
        {
            while (Build()) { }
            var projection = placement[0].Model * scene.ViewProjection;
            foreach (var (mesh,min,max) in blocks)
                if (Geometry.Visible(min,max,projection))
                    scene.Batches.Add(placement.Bind(mesh,RenderPass.Color) with { Id="metropolis" });
        }
    }

    /// <summary>Yields nothing while it raises the buildings, and then the city's meshes.</summary>
    private static IEnumerable<Mesh?> City(Func<Model, IEnumerable<Mesh>> furnish)
    {
        var m = new Model(districts: true);
        var rng = new Random(2867);
        LowerCity(m);
        yield return null;
        UpperCity(m);
        yield return null;
        foreach (int s in Sides)
        {
            for (int i=-39;i<18;i++)
            {
                float x = i*80+40;
                int zone = District(x);
                float setback = Setback(x,s);
                float high = -12+3*Sin(x*.014f+s);
                float hill = 3+9*Sin(x*.009f+s*2)+13*Cos(.018f*x);
                float ridge = 36+17*Sin(.022f*x+s)+13*Cos(.012f*x);
                void Slab(float start, float end, float level)
                {
                    m.Box(Stone,Slate,V(x,(level+Street-3)*.5f,s*(end+start)*.5f),V(80,level-Street+3,end-start));
                }
                Slab(setback,setback+11,-17);
                Slab(setback+11,setback+44,high);
                Slab(setback+44,setback+91,hill);
                Slab(setback+91,setback+170,ridge);
                Slab(setback+170,setback+292,ridge+14);
                Slab(setback+292,1100,ridge+48);
                Arcade(m,rng,x,setback,high,s,zone);
                for (int row=0;row<4;row++)
                {
                    int count = row switch {0=>4,1=>3, _=>2};
                    float stride = 80f/count;
                    float y = row switch {0=>high,1=>hill,2=>ridge,_=>ridge+14};
                    for (int j=0;j<count;j++)
                    {
                        float u=x-40+(j+.5f)*stride+2*rng.NextSingle()-1;
                        float width = stride*(.58f+.34f*rng.NextSingle());
                        float depth = 13+row*6+rng.Next(6);
                        float z=setback+(row switch {0=>26,1=>65,2=>125,_=>210})+rng.Next(6);
                        float h = row switch
                        {
                            0 => zone switch {0=>rng.Next(21,50),2=>rng.Next(18,42),4=>rng.Next(16,35),_=>rng.Next(28,63)},
                            1 => rng.Next(26,88), 2=>rng.Next(38,88), _=>rng.Next(35,141)
                        };
                        if (zone==3 && row>0) h*=1.36f;
                        if ((zone==2 || zone==4) && row>0) h*=.61f;
                        if (row==0 && s<0 && (Abs(u+1300)<59 || Abs(u-12)<47)) continue;
                        if (row==0 && s>0 && Abs(u+490)<64) continue;
                        if (row==1 && s<0 && Abs(u+395)<87) continue;
                        if (row>0 && rng.Next(12)==0) continue;
                        int style = zone switch
                        {
                            0 => row==0 ? 1 : rng.Next(2,5),
                            1 => rng.Next(3,8),
                            2 or 4 => row<2 ? rng.Next(0,2) : rng.Next(2,6),
                            3 => rng.Next(2,8), _ => rng.Next(1,8)
                        };
                        Block(m,rng,V(u,y,z*s),width,h,depth,s,style,zone,row);
                    }
                }
                if (i%8==0) yield return null;
            }
            Hills(m,s);
            yield return null;
        }
        Transit(m);
        yield return null;
        foreach(var line in Stations) Viaduct(m,line);
        Landmarks(m);
        yield return null;
        foreach (var mesh in furnish(m)) yield return mesh;
    }

    // Most residential roofs are 25–50 m above the expressway, while the street
    // grid is 108 m below it. Mechanical levels, a freight route and a second
    // arcade cut across that depth, all separated from the stunt path.
    // Each pier carries a return to an occupied level. The near balconies
    // face into the shaft, leaving the launch deck and the climb clear.
    private static void PierLanding(Model m,int index,float x,int side,float pier)
    {
        float level=index%2==0 ? -5.12f : -6.455f;
        float wall=Setback(x,side)+4.1f;
        Vector3 P(float dx,float dy,float z)=>V(x+dx,level+dy,side*z);
        m.Beam(Plate,Slate,P(0,.39f,pier-1.85f),P(0,.39f,wall),.78f,4.39f);
        m.Beam(Alloy,Gun,P(0,-5.2f,pier),P(0,0,pier+7.4f),.68f,.86f);
        foreach(int k in Sides)
        {
            m.Beam(Alloy,Slate,P(k*2,.91f,pier-1.9f),P(k*2,.91f,wall),.42f,.23f);
            m.Beam(Steel,Edge,P(k*2,1.95f,pier-1.9f),P(k*2,1.95f,wall),.081f,.092f);
            m.Beam(Amber,Brass,P(k*2.13f,.47f,pier-1.88f),P(k*2.13f,.47f,pier+.69f),.14f,.09f);
            for(float z=pier-1.86f;z<wall;z+=3.8f)
                m.Box(Alloy,Gun,P(k*2,1.49f,z),V(.11f,1.08f,.11f));
        }
        m.Beam(Steel,Edge,P(-2,1.95f,pier-1.85f),P(2,1.95f,pier-1.85f),.081f,.11f);
        if (side<0 || x is < -480 or >480)return;
        // Shopfronts, awnings and a second balcony below the motorway.
        var q=V(x,-22.4f,wall-3.7f);
        m.Box(Stone,Slate,q,V(46.9f,6.24f,5));
        for(int j=0;j<6;j++)
        {
            var front=q+V(7.57f*(j-2.5f),.4f,-2.57f);
            m.Panel(Rooms,V(1,(j+13*index+190)/360f,.52f),front,-7.31f*X,3.22f*Y,0,3);
            m.Beam(Enamel,(j+index)%3==0?Brick:Pine,front+V(0,1.88f,.22f),front+V(0,1.32f,-2.17f),.21f,7.49f);
            m.Box((j+index)%3==0 ? Lantern:Teal,Brass,front+V(0,1.23f,-2.21f),V(6.61f,.12f,.19f));
            m.Box(Plate,Gun,front+V(3.71f,0,-1.71f),V(.15f,3.42f,.24f));
        }
        m.Box(Plate,Slate,q+V(0,-1.32f,-4.66f),V(47.6f,.28f,5.3f));
        m.Box(Alloy,Gun,q+V(0,-.18f,-7.27f),V(47.6f,.17f,.17f));
    }

    private static void LowerCity(Model m)
    {
        m.Box(Asphalt,Slate,V(-910,Street-.5f,0),V(4800,1,180));
        foreach(int s in Sides)
        {
            for(int i=-68;i<27;i++)
            {
                float x=i*48+24;
                float z=29+4*Sin(.016f*x+s)+(s<0?LiftBay(x):0);
                float top=-35+17*Sin(.026f*x+s)+9*Cos(i);
                m.Box(Facade,Windows(2+(i&3),i,3),V(x,(Street+top)*.5f,s*(z+18)),V(46,top-Street,36));
                m.Box(Alloy,Gun,V(x,top,s*(z+18)),V(47,1.24f,37));
                for(int level=0;level<3;level++)
                {
                    float y=Street+11+19*level;
                    if(y>=top-5)continue;
                    m.Box(Plate,Slate,V(x,y,s*z),V(46,.92f,6));
                    m.Box(level==2?Teal:Lantern,Brass,V(x,y-.29f,s*(z-3.1f)),V(45,.23f,.27f));
                    m.Box(Stone,Slate,V(x+17,y+4,s*(z-1)),V(3.7f,9,3.2f));
                }
                float pier=s<0?17+LiftBay(x):17;
                var foot=V(x,-57.5f,s*pier);
                m.Box(Stone,Slate,foot,V(2.15f,101,2.1f));
                m.Box(Steel,Gun,foot-Z*(s*1.12f),V(.59f,101,.27f));
                m.Box(Amber,Brass,foot+Y*44.8f-Z*(s*1.3f),V(.32f,2.89f,.13f));
                m.Box(Plate,Gun,V(x,-7,s*pier),V(4.28f,1.09f,4.21f));
                if (i%2==0)
                {
                    m.Tube(Alloy,Slate,V(x,-6.96f,s*pier),V(x,-5.18f,s*pier),1.42f,12);
                    m.Tube(Lantern,Brass,V(x,-5.37f,s*pier),V(x,-5.27f,s*pier),1.48f,12);
                    m.Tube(Rubber,Dark,V(x,-5.23f,s*pier),V(x,-5.12f,s*pier),1.23f,12);
                }
                PierLanding(m,i,x,s,pier);
                m.Box(Asphalt,Gun,V(x,-42,s*15),V(48,1.26f,8.9f));
                m.Box(s==1?Pink:Teal,Blue,V(x,-42,s*10.43f),V(48,.24f,.31f));
                foreach (int k in Sides)
                    m.Beam(Plate,Slate,foot,V(x+k*10,-42,s*15),.7f,1.25f);
                if(s>0 && i%2==0 && LiftBay(x)<1)
                {
                    m.Box(Alloy,Gun,V(x,-27,0),V(8,2.35f,79));
                    m.Box(Lantern,Brass,V(x,-27,0),V(8.21f,.18f,78));
                }
            }
            // Parallel lines of sodium light at the freight level.
            m.Box(Alloy,Dark,V(-911,Street+.7f,21*s),V(4880,1.87f,1.54f));
            m.Box(Lantern,Brass,V(-911,Street+1.71f,21*s),V(4880,.33f,.41f));
            for(int j=0;j<3;j++)
            {
                float z=s*(7.58f+.79f*j);
                m.Box(Alloy,Gun,V(-910,-8-j*1.24f,z),V(3110,.72f,.74f));
                m.Box(j==1?Teal:Steel,Edge,V(-910,-7.65f-j*1.24f,z),V(3110,.084f,.49f));
            }
        }
        // The foot tracks terminate in tall concrete shafts. Leave
        // clearance for the two traffic lanes beneath the loading bay.
        for (int j=0;j<7;j++)
        foreach (int s in Sides)
        {
            var top=V(37+24*j,-22,s*8.3f);
            m.Tube(Stone,Slate,top+Y,top-86*Y,1.88f,10);
            m.Tube(Plate,Iron,top+.73f*Y,top-1.82f*Y,2.18f,10);
            m.Tube(Amber,Brass,top-.73f*Y,top-.92f*Y,2.22f,10);
            for (int i=0;i<3;i++)
            {
                var bracket=top-(11+21*i)*Y;
                m.Box(Plate,Gun,bracket,V(4.26f,1.21f,4.26f));
                m.Beam(Plate,Gun,bracket,bracket+V(0,0,-s*8.3f),.94f,.91f);
                m.Beam(Steel,Slate,bracket-Y*6.2f,bracket+V(0,0,-s*5.28f),.72f,.71f);
            }
        }
        // Concrete and bundled conduits carry both bridge trusses to street level.
        for (int n=0;n<=13;n++)
        {
            float x=13-n*200;
            foreach(int s in Sides)
            {
                m.Box(Stone,Slate,V(x,-65,8.3f*s),V(4.6f,86,5.67f));
                m.Box(Plate,Gun,V(x,-47,8.3f*s),V(7.7f,5,7.5f));
                m.Box(Amber,Brass,V(x,-46,8.3f*s),V(7.84f,.37f,7.64f));
            }
        }
    }

    private static void Wall(Model m, Vector3 c, Vector3 across, float height, int tile)
    {
        // Only storefronts and machinery retain swatches from the old atlas.
        if(tile>=2)
        {
            m.Panel(Cladding, Vector3.One, c, across, Y*height, (tile%2)*.5f+.006f, .488f, .506f, .488f);
            return;
        }
        int seed=Math.Abs((int)(23*c.X+31*c.Y-13*c.Z));
        float width=across.Length();
        int floors=Math.Max(1,(int)Round(height/(tile==0?3.23f:3.91f)));
        int units=Math.Max(1,(int)Round(width/(tile==0?4.1f:5.32f)));
        var color=V(tile,(seed%254+.5f)/255,(seed%27)/27f);
        m.Panel(Rooms,color,c,across,Y*height,0,units,0,floors);
        // Rim-lit concrete sills and steel rails project into the rain.
        // Reserve the deeper galleries for the street-facing residential row.
        if(Abs(c.Z)>85 || Abs(across.X)<1)return;
        var outboard=Unit(Vector3.Cross(across,Y));
        float rise=height/floors;
        var bottom=c-Y*(.5f*height);
        for(int i=0;i<floors;i++)
        {
            var floor=bottom+Y*(rise*i+.13f);
            bool balcony=tile==0 && (seed+i)%4!=1;
            m.Beam(Alloy,Slate,floor-.5f*across,floor+.5f*across,.24f,balcony?2.7f:.73f);
            if(!balcony)continue;
            var rail=floor+outboard*1.22f+Y*1.19f;
            m.Beam(Steel,Gun,rail-.5f*across,rail+.5f*across,.103f,.089f);
            m.Beam(Alloy,Iron,rail-.5f*across-.49f*Y,rail+.5f*across-.49f*Y,.39f,.067f);
            var unit=floor+across*((seed+i)%2==0?.361f:-.36f)+outboard*.59f+Y*.57f;
            m.Box(Plate,Slate,unit,V(1.16f,.86f,.73f));
            m.Box(Alloy,Dark,unit+.39f*outboard,V(.86f,.49f,.08f));
            if((seed+i)%3==0)
                m.Beam((seed&1)==0?Teal:Lantern,Brass,rail-.25f*across-.98f*Y,rail-.98f*Y,.062f,.091f);
        }
        for(int j=0;j<=units;j++)
        {
            var q=bottom+(j/(float)units-.5f)*across+outboard*.26f;
            m.Beam(Plate,Gun,q,q+height*Y,.28f,.71f);
            if(tile==0)m.Beam(Steel,Iron,q+outboard*.96f,q+outboard*.96f+height*Y,.074f,.074f);
        }
    }

    // A stack of occupied cylindrical floors. Service rings flare out over
    // smaller glazed levels, with separate maintenance ribs, ducts and masts.
    private static void Exchange(Model m, float x, float z, float radius, int floors, Finish light)
    {
        int s = Math.Sign(z);
        Vector3 P(float y) => V(x,y,z);
        Vector3 Rim(int n,float y,float r) => P(y)+V(Cos(n*Tau/32),0,Sin(n*Tau/32))*r;
        void Band(Finish f,Vector3 c,float y,float h,float r,float taper=0)
            => m.Loft(f,c,X,32,(P(y),r,r),(P(y+h),r+taper,r+taper));
        float start=-21;
        Band(Stone,Slate,Street,start-Street,radius*.74f);
        for(int j=0;j<floors;j++)
        {
            float y=start+9*j;
            float r=radius*(j==floors-1 ? .71f : j%3==2 ? .85f : .94f);
            for(int k=0;k<32;k++)
            {
                var panes=Windows(8,j*17+k,District(x));
                m.Quad(Facade,panes,Rim(k+1,y,r),Rim(k,y,r),Rim(k,y+9,r),Rim(k+1,y+9,r));
                m.Beam(Steel,Gun,Rim(k,y,r+.02f),Rim(k,y+8,r+.02f),.127f,.136f);
                if (k%4==0)
                {
                    m.Beam(Alloy,Slate,Rim(k,y,r+.09f),Rim(k,y+9,r+.09f),.51f,.57f);
                    if (j%3==2)
                        m.Beam(Steel,Edge,Rim(k,y+2,r+.17f),Rim(k,y+8.2f,r+2.27f),.43f,.38f);
                }
            }
            Band(Alloy,Dark,y+3.8f,.47f,r+.28f);
            Band(Alloy,Slate,y+7.24f,1.23f,r+.22f,2.36f);
            Band(Plate,Gun,y+8.43f,.63f,r+2.63f);
            Band(j%3==2 ? Ice : light,Blue,y+8.28f,j%3==2 ? .49f : .17f,r+2.68f);
            if(j%3!=2)continue;
            for(int k=0;k<32;k+=2)
                m.Tube(Red,Fire,Rim(k,y+9.04f,r+2.46f),Rim(k,y+9.48f,r+2.46f),.129f,6);
        }
        float roof=start+9*floors;
        Band(Alloy,Gun,roof,4.28f,radius*.54f,-1.8f);
        Band(light,Blue,roof+3.4f,.48f,radius*.49f);
        for(int n=-1;n<2;n++)
        {
            Vector3 a=P(roof)+V(3*n,0,n*s);
            float h=n==0?28:15-6*n;
            m.Tube(Plate,Slate,a,a+h*Y,n==0?.46f:.23f,8);
            m.Tube(Red,Fire,a+h*Y,a+(h+.76f)*Y,.28f,8);
        }
        // A vertical bank of cargo lifts runs down the side facing the road.
        foreach(int k in Sides)
        {
            var c=V(x+k*radius*.39f,(roof+Street)*.5f,z-s*(radius+.9f));
            m.Box(Plate,Slate,c,V(2.21f,roof-Street,3.81f));
            m.Box(Steel,Gun,c-2*s*Z,V(.72f,roof-Street,.45f));
            m.Box(light,Blue,c-2.27f*s*Z,V(.29f,roof-Street,.15f));
            for(int j=0;j<floors;j++)
                m.Box(Alloy,Gun,c-2.24f*s*Z+Y*(start+6+9*j-c.Y),V(2.64f,.73f,.82f));
        }
    }

    // Occupied terraces, lit soffits and climbing stairs on the outer edge
    // of the market. Expose both the long side and the end on approach.
    private static void Terraces(Model m,float x,float z,int tiers)
    {
        int s=Math.Sign(z);
        m.Box(Stone,Slate,V(x,(Street-17)*.5f,z),V(39,-17-Street,24));
        for(int i=0;i<tiers;i++)
        {
            float y=-17+i*8.62f;
            float w=38-i*2.85f, d=23-i*1.47f;
            float shift=(i%2)*1.6f;
            Vector3 P(float u,float v,float a) => V(x+u+shift,y+v,z+a*s);
            var metal=i%3==0 ? Brick : Slate;
            m.Box(Alloy,metal,P(0,4.31f,0),V(w,8.62f,d));
            int count=i<3?3:2;
            for(int j=0;j<count;j++)
            {
                float width=w/count;
                var c=P((j+.5f)*width-.5f*w,4.42f,-d*.5f-.12f);
                Wall(m,c,-s*X*(width-.17f),7.95f,(j+i)%3==1 ? 0 : 2);
            }
            Wall(m,P(-w*.5f-.1f,4.47f,0),Z*(d-.38f),8,i%2==1?2:1);
            m.Box(Plate,Slate,P(0,.17f,0),V(w+5,.86f,d+4));
            m.Box(i%2==0 ? Lantern : Red,Brass,P(0,-.24f,0),V(w+5.08f,.187f,d+4.16f));
            for(int j=0;j<11;j++)
            {
                float u=(j-5)*w*.099f;
                m.Box(Alloy,Gun,P(u,4.28f,-d*.5f-.37f),V(.23f,8.4f,.48f));
                if((i+j)%3==0)
                {
                    var lamp=P(u,7,-d*.5f-1.34f);
                    m.Beam(Alloy,Gun,lamp+Y*.78f,lamp+Y*1.33f+Z*s*2,.18f,.19f);
                    m.Loft(Red,Fire,X,8,(lamp-.74f*Y,.31f,.31f),(lamp,.47f,.47f),(lamp+.74f*Y,.31f,.31f));
                    m.Tube(Lantern,Brass,lamp-.81f*Y,lamp-.67f*Y,.34f,8);
                }
            }
            foreach(int k in Sides)
            {
                m.Box(Enamel,Brick,P(k*(w*.5f+.7f),4.63f,-d*.5f-.61f),V(.58f,9.17f,.67f));
                m.Beam(Alloy,Gun,P(k*w*.36f,6,-d*.5f),P(k*(w*.5f+2),8,-d*.5f-2.1f),.72f,.56f);
                m.Box(Steel,Gun,P(k*(w*.5f+2.21f),1.44f,0),V(.097f,.094f,d+3.86f));
                for(int j=-3;j<4;j++)
                    m.Box(Steel,Gun,P(k*(w*.5f+2.2f),.86f,j*d*.16f),V(.083f,1.24f,.091f));
            }
            var first=P(-w*.5f-1.1f,.57f,-d*.37f);
            var last=P(-w*.5f-1.1f,9.19f,d*.37f);
            m.Beam(Alloy,Gun,first,last,.48f,1.62f);
            m.Beam(Lantern,Brass,first-X*.84f,last-X*.84f,.142f,.17f);
            if(i%2==0)
                Billboard(m,P(-.31f*w,5,-d*.5f-1.88f),s,3.16f,7.53f,1,i);
            if(i!=tiers-1)continue;
            m.Box(Alloy,Slate,P(0,8.88f,0),V(w+4,.76f,d+4));
            m.Box(Lantern,Brass,P(0,8.51f,0),V(w+4.15f,.19f,d+4.15f));
            m.Loft(Enamel,Brick,X,8,(P(0,9,0),w*.71f,d*.66f),(P(0,12.76f,0),w*.33f,d*.38f));
        }
    }

    private static void UpperCity(Model m)
    {
        Exchange(m,-2078,44,13,8,Teal);
        Terraces(m,-1920,-49,5);
        Exchange(m,-1690,-49,14,9,Jade);
        Terraces(m,-1422,52,6);
        Terraces(m,-1360,-51,4);
        Terraces(m,-1229,-53,5);
        Exchange(m,-432,-43,16,8,Teal);
        Terraces(m,-338,51,5);
        Exchange(m,-222,-39,11,6,Lilac);
        Terraces(m,-89,50,4);
        Exchange(m,78,46,12,6,Teal);
        Terraces(m,172,-70,6);
        Terraces(m,343,50,8);
        Exchange(m,397,-48,20,10,Teal);
        // Mechanical equipment over the last low rooftops catches the passing
        // light as the camera clears the bridge.
        for(int i=0;i<4;i++)
        {
            float x=264+i*48;
            float z=29+4*Sin(.016f*x-1);
            float roof=-35+17*Sin(.026f*x-1)+9*Cos(i+5)+.62f;
            var c=V(x,roof,-z);
            m.Box(Plate,Gun,c+V(0,.44f,.39f),V(46.9f,1.12f,.48f));
            m.Box(Lantern,Brass,c+V(0,.94f,.62f),V(46.7f,.11f,.11f));
            m.Box(Alloy,Slate,c+V(-6,1.26f,-7),V(21,2.71f,7.5f));
            Wall(m,c+V(-6,1.45f,-3.19f),X*20.8f,2.53f,3);
            for(int j=0;j<4;j++)
            {
                var pipe=c+V(j*4.87f-13.36f,2.58f,-7);
                m.Tube(Alloy,Gun,pipe,pipe+Y*1.75f,2.04f,14);
                m.Tube(Steel,Edge,pipe+Y*1.57f,pipe+Y*1.82f,2.16f,14);
                m.Tube(Rubber,Dark,pipe+Y*1.81f,pipe+Y*1.84f,1.84f,14);
                var elbow=c+V(7,1.1f,-3-j*1.17f);
                m.Tube(Plate,Slate,elbow,elbow+X*13.7f,.45f,8);
                m.Tube(Plate,Slate,elbow+X*13.7f,elbow+X*13.7f-Y*1.45f,.45f,8);
            }
        }
    }

    private static void Arcade(Model m,Random rng,float x,float setback,float high,int s,int zone)
    {
        Vector3 P(float u,float v,float z) => V(x+u,v,(setback+z)*s);
        m.Box(Alloy,Edge*.52f,P(0,-17,.55f),V(80,.55f,1.42f));
        m.Box(Lantern,Brass,P(0,-17.42f,-.22f),V(79.8f,.14f,.16f));
        m.Box(Enamel,Dark,P(0,-16.92f,5.7f),V(80,.18f,8));
        for(int j=0;j<8;j++)
        {
            float u=10*j-35;
            m.Box(Enamel,Ivory,P(u,-16.817f,5.75f),V(4,.03f,.13f));
            m.Box(Stone,Slate,P(u,-20.39f,.04f),V(.68f,7.56f,1.12f));
            if ((j&1)==0)
            {
                m.Box(Alloy,Gun,P(u,-15.34f,.78f),V(.14f,3.64f,.14f));
                m.Box(Lantern,Brass,P(u,-13.42f,.78f),V(.44f,.81f,.44f));
                m.Box(Plate,Slate,P(u,-16.4f,7.97f),V(4.1f,1.01f,.47f));
            }
            else if (zone!=0)
            {
                float a=1.45f+.94f*rng.NextSingle();
                m.Box(Plate,Slate,P(u,-16.69f,9),V(2.92f,.71f,2.38f));
                m.Box(Enamel,Dark,P(u,-15.2f,9),V(.31f,4,.37f));
                m.Oval(Rubber,Pine,P(u,-12.78f,9),V(a,1.21f*a,a),7);
            }
        }
        // Balustrade, service doors and lit parapets on the lower terraces.
        for(int j=0;j<20;j++)
        {
            float u=4*j-38;
            m.Box(Steel,Gun,P(u,-16.32f,.17f),V(.082f,1.29f,.085f));
            if((j%5)==0)
            {
                m.Box(Plate,Slate,P(u,-15.98f,1.26f),V(1.75f,1.76f,1.56f));
                m.Box(Jade,Blue,P(u,-15.45f,.44f),V(.94f,.13f,.12f));
            }
            if(j%4==2)
            {
                m.Box(Enamel,Dark,P(u,-15.48f,11),V(2.49f,3.25f,.32f));
                m.Box(Amber,Brass,P(u,-13.84f,10.78f),V(2.63f,.19f,.45f));
            }
        }
        m.Box(Steel,Edge,P(0,-15.71f,.17f),V(80,.069f,.085f));
        m.Box(Plate,Slate,P(0,high-.24f,11),V(80,.61f,2.29f));
        m.Box(Beacons[zone],Blue,P(0,high-.57f,9.79f),V(79.6f,.19f,.14f));
        for(int u=-30;u<=30;u+=20)
            Wall(m,P(u,-28,-.24f),-s*X*19.92f,20.64f,zone==0?3:0);
        if (zone is 2 or 4)
        {
            for(int k=-3;k<4;k++)
            {
                var p=P(11*k,high+2.35f,13.84f);
                m.Box(Alloy,Brick,p,V(10.38f,4.84f,5));
                Wall(m,p-Z*s*2.54f,-s*X*10.35f,4.77f,2);
                m.Beam(Enamel,k%2==0?Brick:Pine,p+V(-5,.81f,-s*3.3f),p+V(5,.81f,-s*3.3f),.67f,2.82f);
                m.Box(Lantern,Brass,p+V(0,.41f,-4.58f*s),V(9.77f,.18f,.2f));
            }
        }
    }

    private static void Block(Model m, Random rng, Vector3 p, float w, float h, float d, int s, int kind, int zone, int row)
    {
        var tag = Windows(kind,rng.Next(256),zone);
        Finish glow = rng.Next(5)==0 ? Beacons[rng.Next(6)] : Beacons[zone];
        // Leave some crowns dark. Navigation beacons stay lit even on
        // office towers that have no decorative strip around the roof.
        if ((tag.Y<.37f && row>0) || (kind==7 && tag.Y>.78f)) glow=Steel;
        Vector3 P(float x,float y,float v) => p+V(x,y,s*v);
        float face=-d*.5f;
        if (kind==6 && row>0)
        {
            // Elliptic towers. Real facets and projecting balconies catch passing light.
            const int steps=12;
            Vector3 Point(int n,float y,float r) => p+V(w*.51f*r*Cos(Tau*n/steps),y,d*.54f*r*Sin(Tau*n/steps));
            for (int n=0;n<steps;n++)
                m.Quad(Facade,tag,Point(n,0,1),Point(n,h,.83f),Point(n+1,h,.83f),Point(n+1,0,1));
            m.Loft(Alloy,Gun,X,steps,(P(0,h-.18f,0),w*.44f,d*.47f),(P(0,h+1.7f,0),w*.41f,d*.45f));
            for (int j=1;j<=3;j++)
            {
                float y = h*(1-(j-1)*.09f), r=1-.17f*y/h;
                m.Loft(j==1 ? glow : Steel,Edge,X,steps,(P(0,y-.66f,0),w*.54f*r,d*.57f*r),(P(0,y,0),w*.54f*r,d*.57f*r));
            }
            return;
        }
        bool stepsBack = kind is 1 or 3 or 7;
        float roof = stepsBack ? h*.72f : h;
        m.Box(Facade,tag,P(0,roof*.5f,0),V(w,roof,d));
        m.Box(Alloy,kind==0 ? Brick : Slate,P(0,roof,0),V(w+1,.78f,d+1));
        if(stepsBack)
        {
            m.Box(Facade,tag,P(-w*.058f,h*.86f,0),V(w*.764f,h*.28f,d*.79f));
            m.Box(Plate,Gun,P(-w*.058f,h,0),V(w*.81f,.94f,d*.83f));
        }
        if(row<=1)
        {
            int bays=Math.Max(1,(int)MathF.Round(roof/w));
            float size=(roof-.65f)/bays;
            for(int bay=0;bay<bays;bay++)
            {
                int tile=kind is 3 or 4 or 5 ? 1 : 0;
                var c=P(0,(bay+.5f)*size,face-.075f);
                Wall(m,c,-s*X*(w-.2f),size-.12f,tile);
                if(row==0)foreach(int k in Sides) Wall(m,P(k*(w*.5f+.044f),(bay+.5f)*size,0),-k*Z*(d-.26f),size-.13f,tile);
            }
        }
        if (kind==0)
        {
            // Tiled, ridged roofs and timber galleries.
            m.Loft(Enamel,Brick,Z,4,(P(0,h+.29f,0),.58f*w,.6f*d),(P(0,h+3.7f,0),.36f*w,.19f*d));
            m.Box(Lantern,Brass,P(0,h-.38f,face-.63f),V(w+.83f,.213f,.21f));
            for(int j=1;j<4;j++)
            {
                float u=h*j/4;
                m.Box(Alloy,Brick,P(0,u,face-.61f),V(w+.72f,.33f,1.73f));
                m.Box(Lantern,Brass,P(w*.39f,u-.61f,face-1.2f),V(.56f,.84f,.61f));
            }
        }
        else if (kind is 2 or 5 or 7)
        {
            for(int k=-1;k<=1;k+=2)
            {
                float u=k*(w*.5f-.44f);
                m.Box(Plate,Slate,P(u,.5f*roof,face-.28f),V(1.42f,roof,.88f));
                m.Box(glow,Blue,P(u,roof*.61f,face-.79f),V(.29f,roof*.73f,.21f));
            }
            m.Box(glow,Blue,P(0,roof-.66f,face-.58f),V(w,.41f,.27f));
            if (kind==5)
            {
                m.Box(Alloy,Dark,P(0,h+1,0),V(w*.68f,3,d*.69f));
                m.Box(glow,Blue,P(0,h+2.58f,0),V(w*.69f,.63f,d*.7f));
            }
        }
        else
        {
            int bands=kind==4 ? 5:2;
            for(int j=1;j<=bands;j++)
            {
                float y=roof*j/bands-1;
                m.Box(j==bands ? glow : Steel,Edge*.66f,P(0,y,0),V(w+.66f,.52f,d+.81f));
            }
        }
        if (row<=1)
        {
            // Independent lift housings, service bridges, fire escapes and roof plants.
            m.Box(Alloy,Slate,P(w*.16f,h+1.34f,1),V(.32f*w,2.92f,.51f*d));
            if (kind!=0)
            {
                for (int j=0;j<3;j++)
                    m.Box(Alloy,Edge*.54f,P(-w*.27f,h+1,-d*.23f+j*2.41f),V(.14f*w,1.91f,1.72f));
                if (rng.Next(4)==1)
                {
                    float sw=Min(11,w*.53f), sh=Min(roof*.76f,sw*(rng.Next(3)==1 ? .77f : 1.86f));
                    Billboard(m,P(w*.048f,roof*.54f,face-1.21f),s,sw,sh,rng.Next(6),rng.Next(80));
                }
            }
            if(row==0 && rng.Next(2)==1)
            {
                float z = face-1.25f;
                float rail = -.41f*w;
                for(int j=0;j<4;j++)
                {
                    float y=1+j*roof*.2f;
                    m.Box(Alloy,Gun,P(rail,y,z),V(3.54f,.23f,2.73f));
                    m.Beam(Steel,Edge,P(rail-1.64f,y,z-.7f),P(rail+1.64f,y+roof*.2f,z-.7f),.34f,1.14f);
                }
            }
        }
        if (row>0 && rng.Next(3)==1)
        {
            var top=P(0,h+6.2f,0);
            m.Box(Plate,Slate,top,V(w*.194f,12.6f,d*.34f));
            m.Box(glow,Blue,top+6*Y,V(w*.208f,.77f,d*.37f));
            m.Box(Steel,Edge,top+13*Y,V(.54f,17,.56f));
            m.Box(Red,Fire,top+21.52f*Y,new(.67f));
        }
    }

    private static void Hills(Model m,int s)
    {
        for (int j=0;j<2;j++)
        {
            float Level(float x) => 135 + j*63 + 42*Sin(.0088f*x+s+2*j)+22*Cos(.026f*x+j)+8*Sin(x*.07f);
            for (int i=-90;i<44;i++)
            {
                float x=i*36, z=306+j*144;
                Vector3 L(float a) => V(a,25,z*s);
                Vector3 H(float a) => V(a,Level(a),s*(z+53+19*Sin(a*.036f)));
                m.Quad(Stone,Slate*.62f,L(x),L(x+36),H(x+36),H(x),18);
            }
        }
    }

    private static void Transit(Model m)
    {
        // A metro pair runs from the foundries into a hillside station. Leave the
        // central plaza unobstructed beside the creature and beyond the station.
        for(int j=0;j<2;j++)
        {
            float z = -22-j*5, y=6.83f+j*7;
            m.Box(Plate, Gun, V(-1880,y-1,z), V(2440,1.94f,4.5f));
            m.Box(j==0 ? Jade : Pink,Blue,V(-1880,y-.73f,z+2.27f),V(2440,.102f,.12f));
            for(int i=-77;i<-16;i++)
            {
                float x=i*40;
                m.Box(Stone,Slate,V(x,(y-108)*.5f,z),V(1.37f,y+106,1.37f));
                foreach(int k in Sides)
                    m.Beam(Alloy,Gun,V(x,y-6,z),V(x+5*k,y-1.5f,z),.73f,2.3f);
                m.Box(Lantern,Brass,V(x,y-2.2f,z+1.92f),V(.86f,.36f,.31f));
            }
        }
        foreach(int terminal in new[]{-1800,-1590,-654})
        {
            m.Box(Facade,Windows(2,terminal,1),V(terminal,2,-39),V(68,35,22));
            m.Box(Alloy,Slate,V(terminal,18,-24),V(64,.76f,17));
            m.Box(Ice,Ivory,V(terminal,17.33f,-16),V(63,.32f,.28f));
            for(int j=0;j<16;j++)
                m.Box(Enamel,Dark,V(terminal-30+j*4,8,-16.6f),V(.37f,19,1));
        }
        // Shallow, curved road on the eastern towers. Lower decks pass beneath us.
        for(int i=-110;i<25;i++)
        {
            Vector3 a=Traffic.Avenue(i*24), b=Traffic.Avenue((i+1)*24);
            m.Beam(Stone, Slate, a,b,1.76f,7);
            m.Beam(Teal, Blue, a-3.57f*Z,b-3.57f*Z,.19f,.21f);
            m.Box(Stone,Slate,new(a.X,(a.Y-108)*.5f,a.Z),V(2,108+a.Y,3));
            m.Beam(Steel, Gun,a+V(0,.94f,3.24f),b+V(0,.94f,3.24f),.54f,.28f);
            for (int j=0;j<3;j++)
            {
                var point=Vector3.Lerp(a,b,j/3f)+Y*.925f;
                m.Beam(Enamel,Ivory,point,point+(b-a)*.14f,.038f,.17f);
            }
        }
        foreach(float x in new float[]{-2050,-1433,-1206,-483,-256,271})
        {
            // Steel and glass aerial crossings, diagonally suspended above the train.
            float y=(x==-1206 ? 44 : 26+9*Sin(x));
            var a=V(x-10,y,-74); var b=V(x+10,y,74);
            m.Beam(Alloy,Gun,a,b,5.1f,5.12f);
            m.Beam(Facade,Windows(4,(int)x,3),a,b,4.42f,5.68f);
            m.Beam(Beacons[District(x)],Blue,a-Y*2.73f,b-Y*2.73f,.18f,5.83f);
            for(int i=0;i<24;i++)
            {
                var q = Vector3.Lerp(a,b,i/24f);
                m.Beam(Steel,Edge*.54f,q+V(-3.28f,-2.63f,0),q+V(-2.45f,2.63f,6.16f),.28f,.42f);
            }
            m.Box(Alloy,Gun,V(x,-17,0),V(9,1.43f,104));
            m.Box(Lantern,Brass,V(x,-16.8f,0),V(9.16f,.154f,103));
        }
        // Both ends disappear under real rock abutments well inside the draw radius.
        foreach(int s in Sides)
        {
            float x=s>0 ? 551 : -2408;
            m.Box(Stone,Slate,V(x+570*s,-57,0),V(1140,112,168));
            foreach(int k in Sides)
            {
                m.Box(Stone,Slate,V(x+190*s,13,46*k),V(380,29,76));
                m.Box(Lantern,Brass,V(x-.28f*s,4,8.57f*k),V(.51f,8.26f,.31f));
                for(int j=0;j<9;j++)
                    m.Box(Amber,Brass,V(x+s*j*3,6.6f,k*7.8f),V(.64f,1.2f,.43f));
            }
            m.Box(Stone,Slate,V(x+190*s,18.4f,0),V(380,19,17));
            m.Box(Alloy,Dark,V(x+28*s,4.5f,0),V(1,11,19));
            m.Box(Ice,Ivory,V(x-.46f*s,9.37f,0),V(.94f,.42f,18.5f));
            for (int j=-5;j<=5;j++)
            {
                float top=96+63*Cos(.76f*j);
                m.Box(Facade,Windows(3,j*19,5),V(x+32*s,27+top*.5f,j*28),V(49,top,24));
                m.Box(Lantern,Brass,V(x+32*s,27+top,j*28),V(50,.71f,25));
            }
        }
    }

    private static void Landmarks(Model m)
    {
        // A pair of container cranes silhouette the western freight yards.
        foreach(int x in new[]{-2181,-2078,-1974})
        {
            var p=V(x,-17, -34);
            foreach(int k in Sides)
            {
                var q=p+X*(k*7);
                m.Beam(Enamel,Brick,q,p+Y*31,1.44f,1.52f);
                m.Beam(Lantern,Brass,q+Z,p+Y*31+Z,.25f,.25f);
            }
            m.Beam(Enamel,Brick,p,p+Y*47,1.86f,1.71f);
            m.Box(Enamel,Brick,p+Y*33,V(52,1.42f,2.07f));
            m.Beam(Alloy,Gun,p+Y*46,p+Y*33+X*26,.24f,.24f);
            m.Beam(Alloy,Gun,p+Y*46,p+Y*33-X*26,.24f,.24f);
            m.Box(Red,Fire,p+Y*47,new(.73f));
            m.Box(Facade,Windows(4,x,0),p+Y*35.4f+X*6,V(7,4,4));
        }
        // Rooftop promenade and an illuminated observation wheel above the old market.
        WheelHouse(m,-1286,-55,30,35,1);
        WheelHouse(m,-478,71,39,44,-1);
        foreach(var (x,z,h) in new[]{(-1065,91,62),(4,-68,40),(51,-85,27),(254,73,54)})
            Pavilion(m,x,z,h);

        // Tall diamond crowns connected by staggered habitable sky bridges.
        for (int k=-1;k<=1;k++)
        {
            float u=-404+k*44;
            float h=155-40*k;
            var p=V(u,-6,-107);
            m.Box(Facade,Windows(3,19+k,3),p+.5f*h*Y,V(34,h,36));
            foreach(int s in Sides)
            {
                m.Box(Alloy,Gun,p+V(s*16,.5f*h,19),V(2.1f,h,2.33f));
                m.Box(Lilac,Blue,p+V(s*16,.5f*h,20.26f),V(.48f,h,.24f));
                m.Beam(Plate,Slate,p+V(s*16,h,19),p+V(0,h+31,0),2.33f,2.4f);
                m.Beam(Ice,Ivory,p+V(s*16,h,20.37f),p+V(0,h+31,1.44f),.56f,.62f);
            }
            m.Box(Red,Fire,p+(h+31)*Y,new(1.06f));
            if(k<1)
                m.Box(Facade,Windows(3,109,3),p+V(22,h-63,11),V(26,11,11));
        }

        // Three slender watchtowers at the last bend.
        foreach(int k in new[]{-1,0,1})
        {
            var p=V(453,0,90*k+26);
            float h=k==0 ? 159 : 87;
            m.Loft(Steel,Slate,X,14,(p-17*Y,12,12),(p+Y*h,4,4));
            m.Loft(Alloy,Gun,X,24,(p+Y*(h-11),6,6),(p+Y*h,21,21),(p+Y*(h+12),16,16));
            foreach(float y in new[]{0f,4,8})
                m.Loft(k==0?Lantern:Pink,Brass,X,24,(p+Y*(h+y),21-y*.3f,21-y*.3f),(p+Y*(h+y+.78f),21-y*.3f,21-y*.3f));
            m.Box(Steel,Edge,p+Y*(h+21),V(.94f,39,.94f));
            m.Box(Red,Fire,p+Y*(h+41),new(1.41f));
        }
    }

    private static void WheelHouse(Model m, float x, float z, float y, float radius, int s)
    {
        var p=V(x,y,z);
        m.Box(Facade,Windows(4,53,2),V(x,-11,z),V(74,18,31));
        foreach (int k in Sides)
        {
            m.Beam(Plate,Edge,V(x+radius*.39f*k,-2,z-4*s),p,2.25f,2.57f);
            m.Beam(Amber,Brass,V(x+radius*.39f*k,-2,z-2.6f*s),p+Z*(1.4f*s),.33f,.25f);
        }
        m.Ring(Alloy,Edge,p,radius,1.37f,2,96);
        m.Ring(s==1?Lantern:Pink,Brass,p+Z*(2.11f*s),radius,.61f,.52f,112);
        m.Ring(Teal,Blue,p,radius*.907f,.33f,.41f,96);
        m.Tube(Lantern,Brass,p-Z*3,p+Z*3,2.49f,20);
        for (int j=0;j<32;j++)
        {
            var d=Radial(j*Tau/32);
            m.Beam(j%4==0?Lilac:Steel,Edge,p,p+d*radius,.18f,.24f);
            m.Box(Alloy,Dark,p+d*(radius+1.82f),V(2.6f,3,3));
            m.Box(j%4==0?Ice:Lantern,Brass,p+d*(radius+1.82f),V(2.7f,1.32f,3.23f));
        }
    }

    private static void Pavilion(Model m,float x,float z,float height)
    {
        var p=V(x,-16,z);
        m.Box(Facade,Windows(0,(int)x,4),p,V(41,28,26));
        for(int i=0;i<5;i++)
        {
            float w=17-2*i, u=height/5;
            var b=V(x,-2+i*u,z);
            m.Box(Facade,Windows(0,63+i,4),b+Y*(u*.5f),V(1.57f*w,u,1.26f*w));
            Wall(m,b+Y*(u*.49f)+Z*.64f*w,-X*(1.56f*w),u*.934f,i==0?2:0);
            foreach(int k in Sides)
            {
                m.Box(Lantern,Brass,b+V(0,u-1,k*.84f*w),V(2*w,.48f,.36f));
                foreach(int side in Sides)
                {
                    m.Box(Enamel,Brick,b+V(k*.71f*w,u*.5f,side*.7f*w),V(.83f,u,1.04f));
                    m.Box(Red,Fire,b+V(k*.85f*w,u-1.73f,side*.73f*w),V(.91f,1.64f,.88f));
                    m.Beam(Lantern,Brass,b+V(k*w,u-.89f,side*.84f*w),b+V(k*1.26f*w,u+.15f,side*w),.31f,.34f);
                }
            }
            m.Loft(Enamel,Brick,X,8,(b+Y*(u-.84f),w*1.29f,w),(b+Y*(u+2.12f),w*.66f,w*.58f));
        }
        m.Box(Lantern,Brass,V(x,height+4,z),V(.28f,10,.33f));
    }
}
