using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private static readonly Vector3 Shoulder = V(.781f, .872f, .188f), Elbow = V(.738f, .605f, .314f);
    private static readonly Vector3 Hip = V(.397f,.585f,.114f), Knee = V(.723f,.302f,.259f);
    private static readonly Vector3 Skull = V(.958f,1.021f,0);

    // Fit the standing suit to the machine once. Blend across the hip, knee, elbow
    // and shoulder, retaining the imported UVs. The helmet and gloves have their own mounts.
    private sealed class Leathers
    {
        private readonly record struct Bind(Vector3 P, Vector3 N, int A, int B, float Weight);
        private readonly Bind[] bind;
        public readonly Mesh Mesh;

        public Leathers(Assets assets, Mesh source)
        {
            var v = (Vertex[])source.Vertices.Clone();
            bind = new Bind[v.Length];
            for (int i = 0; i < v.Length; i++) bind[i] = Bend(v[i]);
            var keep = new List<uint>();
            for (int i = 0; i < source.Indices.Length; i += 3)
            {
                uint a = source.Indices[i], b = source.Indices[i+1], c = source.Indices[i+2];
                var q = (v[a].Position + v[b].Position + v[c].Position) / 3;
                if (q.Y > .647f || (Abs(q.X) > .251f && q.Y > -.176f && q.Y < .061f)) continue;
                keep.Add(a); keep.Add(b); keep.Add(c);
            }
            Mesh = new(v, keep.ToArray())
            {
                Maps = source.Maps,
                Uv1 = v.Select(a => new Vector2(a.Position.X, a.Position.Y)).ToArray(),
                Shading = assets.Surface("fabric").CreateMaterial(source.Material!.Value with { NormalScale = .63f })
            };
            if (source.Source != null) Mesh.Describe(source.Source);
        }

        private static Bind Bend(Vertex v)
        {
            var p = v.Position;
            float x = Abs(p.X), y = p.Y;
            int side = p.X < 0 ? 1 : -1;
            // Coordinates on the source suit, with the axes swapped into motorcycle space.
            var pos = V(p.Z, y, x);
            var normal = V(v.Normal.Z, v.Normal.Y, v.Normal.X * -side);
            (Vector3 P, Vector3 N) Segment(Vector3 from, Vector3 to, Vector3 a, Vector3 b, float width)
            {
                Vector3 d = to - from, e = b - a;
                float u = Vector3.Dot(pos - from, d) / d.LengthSquared();
                var perpendicular = pos - from - u*d;
                var rotation = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(
                    new Quaternion(Vector3.Cross(Unit(d), Unit(e)), 1 + Vector3.Dot(Unit(d), Unit(e)))));
                return (a + u*e + Vector3.TransformNormal(perpendicular, rotation)*width, Vector3.TransformNormal(normal, rotation));
            }
            static (Vector3 P, Vector3 N) Blend((Vector3 P, Vector3 N) a, (Vector3 P, Vector3 N) b, float w) =>
                (Vector3.Lerp(a.P,b.P,w), Unit(Vector3.Lerp(a.N,b.N,w)));
            Bind Skin((Vector3 P, Vector3 N) pt, int a, int b, float amount) =>
                new(Mirror(pt.P, side), Mirror(pt.N, side), a,b,amount);

            var hip = V(-.016f,.016f,.103f);
            var knee = V(-.036f,-.455f,.154f);
            var ankle = V(-.068f,-.813f,.187f);
            var shoulder = V(-.042f,.554f,.198f);
            var elbow = V(-.048f,.284f,.299f);
            var wrist = V(.026f,.077f,.352f);
            var chest = Segment(V(-.016f,.016f,0), V(-.042f,.554f,0), Hip with { Z = 0 }, Shoulder with { Z = 0 }, .935f);
            float armEdge = .184f + .27f*(.45f - y);
            if (y > -.18f && y < .61f && x > Math.Clamp(armEdge,.146f,.251f))
            {
                var upper = Segment(shoulder,elbow,Shoulder,Elbow,.99f);
                var sleeve = Segment(elbow,wrist,Elbow,Grip - X*.083f,.96f);
                float bend = S(.228f,.35f,y);
                float join = S(.155f,.228f,x) * (1-S(.539f,.628f,y));
                if (y > .39f) return Skin(Blend(chest,upper,join),1,2,join);
                return Skin(Blend(sleeve,upper,bend),3,2,bend);
            }
            if (y > .133f) return Skin(chest,1,1,0);
            var thigh = Segment(hip,knee,Hip,Knee,.99f);
            var heel = Peg + V(-.041f,.118f,.011f);
            var calf = Segment(knee,ankle,Knee,heel,.98f);
            var foot = (heel + .89f*(pos-ankle), normal);
            float crouch = S(-.55f,-.364f,y), waist = S(-.072f,.133f,y);
            var leg = Blend(Blend(foot,calf,S(-.863f,-.736f,y)),thigh,crouch);
            return Skin(Blend(leg,chest,waist),0,1,waist);
        }

        public void Flex(Matrix4x4 body, Matrix4x4 arm, Matrix4x4 sleeve)
        {
            ReadOnlySpan<Matrix4x4> joints = [Identity, body, arm, sleeve];
            for (int i = 0; i < bind.Length; i++)
            {
                var q = bind[i];
                var m = q.Weight == 0 ? joints[q.A] : Matrix4x4.Lerp(joints[q.A],joints[q.B],q.Weight);
                Mesh.Vertices[i] = Mesh.Vertices[i] with { Position = Vector3.Transform(q.P,m), Normal = Unit(Vector3.TransformNormal(q.N,m)) };
            }
            Mesh.MarkVerticesChanged();
        }
    }

    private static Mesh Visor(Assets assets, Mesh src)
    {
        var v = src.Vertices.Select(v =>
        {
            var a = v.Position;
            var n = v.Normal;
            return v with { Position = Skull + V(a.Z*.199f,a.Y*.183f,-a.X*.188f), Normal = V(n.Z,n.Y,-n.X) };
        }).ToArray();
        return new(v,src.Indices)
        {
            Maps = src.Maps,
            Uv1 = v.Select(a => new Vector2(Atan2(Abs(a.Position.Z),a.Position.X-Skull.X),a.Position.Y-Skull.Y)).ToArray(),
            Shading = assets.Surface("visor").CreateMaterial(src.Material!.Value with { NormalScale = .55f })
        };
    }

    private static Model HelmetTrim()
    {
        var m = new Model();
        // Articulated throat seal and breathing tube below the chin guard.
        var neck = V(.826f,.871f,0);
        var reach = Unit(V(.61f,.8f,0));
        m.Tube(Hide, Gun, neck, neck + .162f*reach, .096f, 28);
        for (int j=0;j<8;j++)
        {
            float h = j*.018f;
            m.Tube(j==2 ? Steel : Rubber, j==2 ? Gun*2 : Dark, neck+h*reach, neck+(h+.009f)*reach, .099f-.006f*j/8, 28);
        }
        foreach (int s in Sides)
        {
            Vector3 A(float x,float y,float z) => Skull + V(x,y,z*s);
            void Dial(Finish f,Vector3 c,float r,float a,float b,int n=32) =>
                m.Tube(f,c,A(.003f,-.008f,a),A(.003f,-.008f,b),r,n);
            Dial(Rubber, Dark,.049f,.131f,.153f);
            Dial(Brushed, Edge,.042f,.153f,.16f);
            Dial(Alloy, Gun,.039f,.16f,.163f);
            Dial(Plasma, Blue,.026f,.163f,.164f);
            Dial(Steel, Dark,.022f,.164f,.166f);
            Dial(Brushed, Edge,.011f,.166f,.168f,6);
            for (int j=0;j<6;j++)
            {
                var d = Radial(j*Tau/6)*.033f;
                m.Tube(Steel, Brass, A(.003f,-.008f,.163f)+d, A(.003f,-.008f,.165f)+d,.0035f,6);
            }
            m.Beam(Brushed,Gun,A(.007f,-.052f,.147f),A(.131f,-.105f,.104f),.035f,.012f);
            m.Beam(Pink,Fire,A(.021f,-.06f,.155f),A(.079f,-.085f,.137f),.003f,.004f);
            for (int j=0;j<5;j++)
            {
                float u = .012f*j;
                m.Beam(Alloy,Dark,A(.088f+u,-.064f-u*.45f,.138f-u*.62f),A(.079f+u,-.085f-u*.45f,.139f-u*.62f),.006f,.009f);
            }
            m.Beam(Alloy, Dark,A(-.184f,.078f,.093f),A(-.073f,.124f,.093f),.017f,.038f);
            m.Beam(Pink, Fire,A(-.184f,.079f,.113f),A(-.097f,.115f,.113f),.003f,.004f);
        }
        m.Beam(Alloy, Dark,V(.791f,1.125f,-.1f),V(.791f,1.125f,.1f),.019f,.023f);
        return m;
    }

    private static Model Jacket()
    {
        var m = new Model();
        // Flexible accordion collar, piped shoulders and a raised zip pull.
        var neck = V(.821f,.869f,0);
        var axis = Unit(V(.61f,.8f,0));
        m.Loft(Hide, Gun, X, 28, (neck-.044f*axis,.056f,.118f),(neck-.021f*axis,.097f,.125f),
            (neck+.016f*axis,.114f,.117f),(neck+.036f*axis,.107f,.11f));
        for (int j=0;j<3;j++)
            m.Tube(j==0 ? Enamel : Rubber, j==0 ? Fire : Gun, neck+axis*(j*.01f-.019f),neck+axis*(j*.01f-.013f),.115f,32);
        m.Tube(Brushed, Dark*4,neck+.016f*axis,neck+.032f*axis,.115f,32);
        foreach (int k in Sides)
        {
            m.Beam(Brushed, Gun, V(.891f,.847f,.052f*k), V(.816f,.781f,.091f*k), .014f,.012f);
            m.Beam(Hide,Dark,V(.706f,.934f,k*.051f),V(.736f,.928f,k*.187f),.036f,.036f);
            m.Beam(Enamel,Fire,V(.714f,.954f,k*.054f),V(.743f,.948f,k*.182f),.006f,.014f);
            m.Beam(Brushed,Gun,V(.79f,.766f,k*.129f),V(.829f,.853f,k*.116f),.035f,.022f);
            m.Beam(Steel,Edge,V(.808f,.787f,k*.134f),V(.823f,.819f,k*.129f),.007f,.013f);
        }
        var along = Unit(Shoulder with { Z = 0 } - (Hip with { Z = 0 }));
        var up = V(-along.Y,along.X,0);
        for (int i=0;i<10;i++)
        {
            var center = V(.379f,.726f,0)+along*(i*.049f)+up*(.017f*Sin(i*.34f));
            float w = .061f+.058f*S(0,8,i);
            m.Beam(Hide, Gun,center-along*.034f,center+along*.03f,.07f,2*w);
            m.Beam(Brushed, Gun*2,center-along*.019f+up*.034f,center+along*.018f+up*.029f,.022f,1.95f*w);
            m.Beam(i%3==0 ? Pink : Plasma,Blue,center-along*.013f+up*.047f,center+along*.013f+up*.043f,.004f,.014f);
            foreach(int s in Sides)
            {
                var d = center + Z*(s*w*.88f);
                m.Tube(Steel, Edge,d+up*.032f,d+up*.046f,.006f,6);
            }
        }
        return m;
    }

    private static Model Armor()
    {
        var m = new Model();
        foreach (int s in Sides)
        {
            var a = Mirror(Shoulder,s);
            Vector3 P(float x,float y,float z) => a+V(x,y,z*s);
            m.Oval(Hide, Gun,a,V(.099f,.091f,.087f),26);
            for(int j=0;j<4;j++)
            {
                float u = j*.016f;
                m.Beam(Brushed, Gun, P(.066f-u*.18f,.05f-u,.077f), P(.096f-u*.16f,.025f-u,.021f),.009f,.014f);
            }
            m.Oval(Brushed, Dark*3,P(0,.021f,.045f),V(.103f,.077f,.062f),24);
            m.Loft(Enamel, Fire,Y,20,(P(-.089f,.027f,.071f),.021f,.018f),
                (P(-.043f,.044f,.076f),.058f,.038f),(P(.052f,.036f,.071f),.049f,.039f),(P(.093f,.003f,.058f),.016f,.018f));
            m.Beam(Brushed, Dark,P(-.054f,-.026f,.088f),P(.047f,-.026f,.093f),.023f,.009f);
            for (int j=0;j<9;j++)
            {
                float u = -.036f + j*.009f;
                m.Beam(Steel, Edge, P(u,-.03f,.097f),P(u+.004f,-.023f,.097f),.002f,.002f);
            }
            m.Beam(Alloy, Dark,P(-.049f,.014f,.11f),P(.059f,.014f,.11f),.043f,.012f);
            for (int i=0;i<4;i++)
            {
                float u = -.037f + i*.024f;
                m.Beam(Plasma, Blue,P(u,.003f,.117f),P(u+.016f,.025f,.117f),.007f,.003f);
            }
            foreach(int k in Sides)
            {
                m.Tube(Alloy, Dark,P(k*.067f,.018f,.043f),P(k*.067f,.018f,.101f),.012f,10);
                m.Tube(Steel, Edge,P(k*.067f,.018f,.101f),P(k*.067f,.018f,.103f),.007f,6);
                m.Tube(Alloy, Dark,P(k*.067f,.018f,.103f),P(k*.067f,.018f,.104f),.0034f,6);
            }
        }
        return m;
    }

    private static Model Bracers()
    {
        var m = new Model();
        foreach (int k in Sides)
        {
            var elbow = Mirror(Elbow,k);
            Vector3 P(float x,float y,float z) => elbow+V(x,y,k*z);
            m.Oval(Brushed, Gun,elbow,V(.081f,.067f,.071f),24);
            m.Tube(Alloy, Dark,P(0,0,.063f),P(0,0,.076f),.047f,12);
            m.Tube(Steel, Edge,P(0,0,.076f),P(0,0,.078f),.028f,12);
            m.Tube(Alloy, Gun,P(0,0,.078f),P(0,0,.08f),.022f,6);
            m.Loft(Brushed, Gun, Y, 12, (P(.121f,.004f,.046f),.044f,.027f),(P(.209f,.017f,.054f),.054f,.038f),
                (P(.287f,.029f,.057f),.039f,.016f));
            m.Beam(Plasma,Blue,P(.176f,.024f,.089f),P(.234f,.029f,.089f),.006f,.006f);
            for(int i=0;i<3;i++)m.Beam(Alloy,Dark,P(.181f+i*.014f,.008f,.092f),P(.176f+i*.014f,-.011f,.089f),.007f,.003f);
        }
        return m;
    }

    private static Model GlovesAndBoots()
    {
        var m = new Model();
        foreach (int k in Sides)
        {
            var a = Mirror(Grip,k);
            Vector3 P(float x,float y,float z) => a+V(x,y,z*k);
            // Narrow at the wrist, then spread over the bar. Leave room for the rubber grip below the palm.
            m.Loft(Hide, Gun,Y,20,(P(-.119f,.006f,0),.056f,.059f),(P(-.068f,.004f,0),.038f,.042f),
                (P(-.041f,.017f,0),.034f,.047f),(P(-.018f,.032f,0),.023f,.052f),
                (P(.009f,.036f,-.003f),.017f,.052f),(P(.025f,.033f,-.006f),.012f,.041f));
            m.Tube(Rubber, Dark,P(-.103f,0,0),P(-.089f,0,0),.063f,24);
            m.Tube(Enamel, Fire,P(-.089f,0,0),P(-.083f,0,0),.062f,24);
            m.Beam(Brushed,Gun,P(-.09f,.045f,.047f),P(-.033f,.04f,.046f),.016f,.026f);
            for(int j=0;j<4;j++)
            {
                float x = -.081f+.012f*j;
                m.Beam(j==3 ? Pink : Alloy,Dark,P(x,.053f,.041f),P(x+.005f,.044f,.06f),.004f,.005f);
            }
            // The index finger is inboard. The little finger starts further back and wraps less far.
            foreach (var (z, reach, radius) in (ReadOnlySpan<(float, float, float)>)
                [(-.036f, .018f, .012f), (-.011f, .022f, .0125f), (.013f, .014f, .0115f), (.035f, .003f, .010f)])
            {
                float height = .031f + .43f * reach;
                var root = P(reach, height, z);
                var first = P(.033f + reach * .3f, .005f, z);
                var second = P(.025f, -.023f, z);
                var tip = P(.012f - reach, -.03f, z);
                m.Loft(Hide, Gun, Z, 12, (root, radius, radius * 1.2f), (first, radius, radius));
                m.Loft(Hide, Gun, Z, 12, (first, radius, radius), (second, .92f * radius, .9f * radius));
                m.Loft(Hide, Gun, Z, 12, (second, .92f * radius, .9f * radius), (tip, .8f * radius, .8f * radius));
                m.Oval(Hide, Gun, second, new(.92f * radius), 10);
                m.Oval(Hide, Gun, tip, new(.8f * radius), 10);
                m.Oval(Enamel, Fire, first, new(radius * 1.05f), 12);
                m.Oval(Rubber, Dark, root, V(.023f,.016f,radius), 14);
                m.Oval(Brushed, Edge * .68f, root + .009f * Y, V(.018f,.01f,.85f * radius), 14);
                m.Loft(Enamel, Fire, Y, 10, (P(-.067f,.041f,.76f*z),.004f,.003f),
                    (P(-.031f,.052f,.88f*z),.004f,.006f),(root + .01f*Y,.003f,.004f));
            }
            m.Loft(Hide, Gun, Z, 16, (P(-.054f,.015f,-.028f),.018f,.025f),
                (P(-.035f,-.008f,-.049f),.016f,.018f), (P(-.013f,-.025f,-.048f),.014f,.014f));
            m.Oval(Hide, Gun, P(-.01f,-.027f,-.045f), V(.017f,.013f,.014f), 16);
            var d = Mirror(Knee,k);
            m.Oval(Hide, Gun,d,V(.082f,.081f,.072f),24);
            m.Tube(Brushed, Edge,d+Z*(.061f*k),d+Z*(.081f*k),.06f,12);
            m.Tube(Alloy, Gun,d+Z*(.081f*k),d+Z*(.085f*k),.052f,12);
            m.Ring(Pink, Fire,d+Z*(.086f*k),.032f,.003f,.002f,36);
            var boot = Mirror(Peg,k);
            m.Tube(Alloy,Gun,boot+V(-.026f,.111f,.024f*k),boot+V(-.026f,.111f,.071f*k),.045f,14);
            m.Tube(Brushed,Edge,boot+V(-.026f,.111f,.071f*k),boot+V(-.026f,.111f,.074f*k),.03f,10);
            m.Tube(Alloy,Dark,boot+V(-.026f,.111f,.074f*k),boot+V(-.026f,.111f,.077f*k),.018f,6);
            m.Beam(Alloy,Gun,d+V(-.073f,-.049f,.047f*k),boot+V(.022f,.125f,.063f*k),.048f,.019f);
            m.Beam(Enamel,Ivory,d+V(-.1f,-.056f,.058f*k),boot+V(.048f,.138f,.074f*k),.007f,.006f);
            m.Beam(Rubber, Dark,boot+V(-.091f,.006f,0),boot+V(.156f,.003f,0),.027f,.111f);
            for(int j=0;j<4;j++)
                m.Beam(Alloy, Gun,boot+V(-.019f+.026f*j,.028f,.056f*k),boot+V(-.006f+.026f*j,.012f,.056f*k),.014f,.005f);
        }
        return m;
    }

    // The hips and gloves stay on the bike. Solve the elbow in the side plane with
    // the same link lengths on both sides. Each sleeve retains its lateral offset.
    private static (Matrix4x4 Body, Matrix4x4 Head) RiderPose(Ride p)
    {
        float t = p.T;
        float react=Pulse(39,40.15f,40.44f,41.09f,t)+Pulse(50.68f,51.13f,51.29f,51.91f,t);
        float glance = S(22.11f, 24.1f, t) - S(39, 44, t)+.53f*react;
        float brace = S(50, 56, t) - S(63, 65, t);
        float lift = S(65.7f, 68, t) - S(69, 73, t);
        float duck=Pulse(51.67f,52.53f,52.92f,53.38f,t)+.93f*Pulse(43.74f,44.33f,44.51f,45.31f,t)
            +Pulse(46.5f,47.09f,47.31f,48.18f,t)+.42f*Pulse(58.44f,59.89f,60.32f,61.73f,t);
        float lookBack=Pulse(59.9f,61.17f,61.8f,63.94f,t);
        float lean = -.125f*duck + .074f * glance - .072f * brace + .094f * lift - 1.09f * p.Compression
            + .025f * Sin(3.06f * p.Seconds) + .008f * Sin(7 * p.Seconds)
            - .108f * Load(p.Bank) + .074f * (S(47,51,t)-S(52,54,t));
        foreach (var shift in ProjectGame.Shifts)
            lean += .042f * (S(shift.At-.2f,shift.At+.09f,t)-S(shift.At+.09f,shift.At+.54f,t));
        var body = CreateRotationZ(lean, V(.397f, .585f, 0));
        var head = CreateRotationX(-.57f*p.Bank, Skull) * CreateRotationY((p.Air?.56f:1.42f)*p.Yaw - .61f*lookBack - .041f*p.Lane+.19f*duck + .051f*Sin(2.34f*t)-.21f*react+.15f*Pulse(17.3f,17.92f,18.15f,18.91f,t), Skull)
            * CreateRotationZ(.14f * glance - .45f * p.Pitch - .63f * lean - .72f * p.Compression, V(.919f, .991f, 0));
        return (body, head);
    }

    private static Vector3 HelmetCenter(Ride p)
    {
        var (body, head) = RiderPose(p);
        return Vector3.Transform(Skull, head * body * p.Chassis);
    }

    private void PoseRider(Ride p, bool inside = false)
    {
        var (body, head) = RiderPose(p);
        static Vector2 Side(Vector3 v) => new(v.X, v.Y);
        var s = Side(Shoulder);
        var e = Side(Elbow);
        var h = Side(Grip);
        var a = Side(Vector3.Transform(Shoulder, body));
        var d = h - a;
        float u = (d.LengthSquared() + (e - s).LengthSquared() - (h - e).LengthSquared()) / (2 * d.LengthSquared());
        float v = Sqrt(Max(0, (e - s).LengthSquared() / d.LengthSquared() - u * u));
        var b = a + d * u + new Vector2(d.Y, -d.X) * v;
        static float Angle(Vector2 vec) => Atan2(vec.Y, vec.X);
        var arm = CreateTranslation(new Vector3(-s, 0)) * CreateRotationZ(Angle(b - a) - Angle(e - s))
            * CreateTranslation(new Vector3(a, 0));
        var sleeve = CreateRotationZ(Angle(b - h) - Angle(e - h), Grip);
        leathers.Flex(body, arm, sleeve);
        rider.Put(p.Chassis);
        spine.Put(body * p.Chassis);
        helmet.Put(head * body * p.Chassis);
        upperArm.Put(arm * p.Chassis);
        forearm.Put(sleeve * p.Chassis);
        rider.Draw(scene);
        forearm.Draw(scene);
        if (inside) return;
        spine.Draw(scene);
        helmet.Draw(scene);
        upperArm.Draw(scene);
    }
}
