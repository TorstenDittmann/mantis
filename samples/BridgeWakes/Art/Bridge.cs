using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    // A repeatable twenty metre deck section. Real geometry gives the gantry lights a catch
    // on the wet side rails, expansion strips and retroreflectors.
    private static Model Deck(bool approach = false,int? strip = null)
    {
        var m = new Model();
        if(strip is int index)LandingStrip(m,index);
        else m.Box(Road, V(.49f, .56f, .63f), V(10, -.381f, 0), V(20, .762f, 12));
        if(strip is null or 0)m.Box(Alloy, Gun, V(.03f, .002f, 0), V(.06f, .005f, strip==null?11.95f:6.57f));
        foreach (int s in Sides)
        {
            Vector3 A(float x, float y, float z) => new(x, y, z * s);
            if(strip is null or 0)
            {
                m.Box(Enamel, Brass, A(10, .005f, .092f), V(20, .01f, .08f));
                for(int j=0;j<4;j++)
                    m.Box(Enamel, Ivory, A(5 * j + 2, .006f, 2.43f), V(2.3f, .012f, .12f));
            }
            if(strip!=null && strip!=s)continue;
            m.Box(Enamel, Ivory, A(10, .005f, 4.83f), V(20, .01f, .125f));
            for (int j = 0; j < 4; j++)
            {
                m.Box(Plate, Edge, A(5 * j + .22f, .42f, 5.71f), V(.145f, .91f, .15f));
                m.Box(Amber, Brass, A(5 * j + .22f, .61f, 5.562f), V(.18f, .083f, .07f));
                m.Beam(Alloy, Gun, A(5 * j, -.66f, 5.84f), A(5 * j + 2.5f, -2.6f, 5.84f), .25f, .36f);
                m.Beam(Alloy, Gun, A(5 * j + 2.5f, -2.6f, 5.84f), A(5 * j + 5, -.66f, 5.84f), .25f, .36f);
            }
            m.Box(Alloy, Gun, A(10, -2.66f, 5.84f), V(20, .31f, .42f));
            m.Box(Plate, Edge, A(10, .29f, 5.65f), V(20, .32f, .13f));
            m.Box(Steel, Edge, A(10, .88f, 5.69f), V(20, .085f, .16f));
            m.Box(s>0 ? Pink : Plasma, Blue, A(10, .157f, 5.56f), V(19.9f, .029f, .024f));
            if(strip!=null)
            {
                for(int j=0;j<5;j++)
                {
                    float x=4*j+1.46f;
                    m.Beam(Plate,Iron,A(x,-1.16f,4.98f),A(x,-1.16f,8.3f),.58f,.46f);
                    m.Beam(Chitin,Edge,A(x,-2.6f,5.84f),A(x,1.79f,8.08f),.36f,.41f);
                }
            }
            if (approach) continue;
            m.Tube(Alloy, Gun, A(3, 0, 5.93f), A(3, 7.42f, 5.93f), .099f);
            m.Beam(Alloy, Gun, A(3, 7.42f, 5.93f), A(3, 8.06f, 3.88f), .134f, .15f);
            m.Box(Ice, Ivory, A(3, 7.948f, 3.91f), V(.765f, .089f, .38f));
        }
        return m;
    }

    // Cut the first twenty metres of the landing into three matching
    // strips. Both sides of a crack use the same jagged polyline, so the
    // rider still has a continuous running surface after the shoulders go.
    private static void LandingStrip(Model m,int strip)
    {
        const int steps=22;
        var down=.762f*Y;
        Vector3 EdgeAt(int i,int side)
        {
            float z=side==0?6:3.31f+1.32f*Grain(87*i*i+351+side*149);
            return V(20f*i/steps,0,z);
        }
        (Vector3 left,Vector3 right) Cut(int i)
        {
            var left=Mirror(EdgeAt(i,-1),-1);
            var right=EdgeAt(i,1);
            return strip switch
            {
                -1=>(Mirror(EdgeAt(i,0),-1),left),
                1=>(right,EdgeAt(i,0)),
                _=>(left,right)
            };
        }
        for(int i=0;i<steps;i++)
        {
            var (a,b)=Cut(i);
            var (d,c)=Cut(i+1);
            var paint=V(.49f,.56f,.63f);
            m.Triangle(Road,paint,a,b,c);
            m.Triangle(Road,paint,c,d,a);
            m.Quad(Stone,Slate,a-down,d-down,c-down,b-down);
            m.Quad(Stone,Iron,a,d,d-down,a-down);
            m.Quad(Stone,Iron,c,b,b-down,c-down);
            if(i==0)m.Quad(Stone,Iron,b,a,a-down,b-down);
            if(i==steps-1)m.Quad(Stone,Iron,d,c,c-down,d-down);
            foreach(int side in Sides)
            {
                if(strip==side)continue;
                var bar=(side<0?a:b)-Y*(.24f+.31f*Grain(i*791+141));
                var tip=bar+side*Z*(.21f+.66f*Grain(728*i+69));
                m.Tube(Steel,Iron,bar,tip,.046f,6);
                m.Tube(Steel,Gun,tip,tip+V(.11f,.27f*Sin(i*7),side*.18f),.043f,6);
            }
        }
    }

    private static Model Truss()
    {
        var m = new Model();
        foreach (int s in Sides)
        {
            m.Box(Plate, Edge, V(.5f, .29f * s, 0), V(1, .15f, .78f));
            m.Box(Alloy, Gun, V(.5f, .38f * s, 0), V(1, .054f, 1));
            // Paired hydraulic rams, hose clamps, and overlapping outer guards
            // keep the structural web of the bridge visible between joints.
            m.Box(Chitin,Gun,V(.5f,.407f*s,0),V(.67f,.018f,.032f));
            for(int k=-1;k<=1;k+=2)
            {
                Vector3 D(float along,float outboard=0)=>V(along,s*(.382f+outboard),k*.44f);
                m.Tube(Chitin,Oxide,D(.028f),D(.56f),.096f,10);
                m.Tube(Steel,Edge*.8f,D(.548f),D(.909f),.055f,10);
                m.Tube(Chitin,Iron,D(.898f),D(.999f),.117f,10);
                for(int q=0;q<7;q++)
                {
                    float x=q*.073f+.086f;
                    m.Tube(Chitin,q%3==0?Copper:Iron,D(x),D(x+.009f),.114f,10);
                }
                for(int q=0;q<4;q++)
                {
                    float x=.069f+q*.18f;
                    m.Loft(Chitin,q==0 ? Iron : Oxide,Y,7,
                        (D(x,.014f),.115f,.131f),(D(x+.087f,.09f),.179f,.18f),
                        (D(x+.169f,.114f),.072f,.131f),(D(x+.192f,.156f),.019f,.029f));
                    m.Beam(Alloy,Gun,D(x+.049f,.188f),D(x+.14f,.197f),.022f,.052f);
                    m.Beam(Chitin,Iron,D(x+.074f,.224f),D(x+.111f,.229f),.013f,.029f);
                }
            }
            for (int n = 0; n < 5; n++)
            {
                float x = n * .2f;
                m.Beam(Enamel, Fire * .55f, V(x, -.27f, s * .313f), V(x + .106f, .27f, s * .313f), .052f, .109f);
                m.Beam(Alloy, Gun, V(x + .106f, .27f, s * .313f), V(x + .202f, -.27f, s * .313f), .052f, .109f);
            }
        }
        return m;
    }

    // Local X points down the blade. The hooked teeth are behind the cutting edge.
    private static Model Scythe()
    {
        var m = new Model();
        m.Loft(Plate, Edge, Y, 12, (V(0, 0, 0), .318f, .403f), (V(.16f, .067f, 0), .491f, .449f),
            (V(.63f, .139f, 0), .327f, .29f), (V(.92f, .07f, 0), .146f, .113f), (X, .019f, .026f));
        m.Beam(Alloy, Gun, V(.04f, .386f, 0), V(.676f, .438f, 0), .103f, .33f);
        foreach (int s in Sides)
        {
            m.Beam(Chitin, Copper, V(.13f, .232f, s * .428f), V(.664f, .211f, s * .286f), .031f, .042f);
            for(int j=0;j<8;j++)
            {
                float u=j/8f;
                float x=.054f+.74f*u;
                var p=V(x,.23f-.17f*u,s*(.38f-.242f*u));
                m.Loft(Chitin,j%3==0?Iron:Oxide,Y,7,
                    (p,.114f,.093f),(p+V(.049f,.081f,.053f*s),.16f,.139f),
                    (p+V(.128f,.13f,.03f*s),.084f,.046f));
                m.Beam(Steel,Edge*.77f,p+V(.018f,.218f,.033f*s),p+V(.059f,.237f,.064f*s),.022f,.044f);
            }
            m.Beam(Steel, Edge, V(.1f, -.241f, s * .29f), V(.855f, -.138f, s * .082f), .096f, .067f);
        }
        for (int j = 0; j < 8; j++)
        {
            float x = .14f + j * .087f;
            m.Loft(Steel, Edge, Z, 7, (V(x, -.089f, 0), .177f, .032f),
                (V(x + .022f, -.365f + .24f * x, 0), .122f, .027f), (V(x - .031f, -.812f + .57f * x, 0), .016f, .004f));
        }
        return m;
    }

    private static Model Bearing()
    {
        var m = new Model();
        m.Tube(Plate, Edge, -Z * .8f, Z * .8f, 1.11f, 24);
        foreach (int s in Sides)
        {
            m.Ring(Alloy, Dark, Z * (s * .8f), .73f, .263f, .163f);
            m.Ring(Chitin,Copper,Z*(s*.94f),.715f,.049f,.029f);
            m.Tube(Chitin, Iron, Z * (s * .93f), Z * (s * 1.06f), .52f, 20);
            m.Ring(Steel,Edge,Z*(s*1.06f),.401f,.04f,.07f);
            m.Ring(Alloy,Iron,Z*(s*1.12f),.284f,.019f,.021f);
            m.Tube(Chitin,Oxide,Z*(s*1.07f),Z*(s*1.16f),.25f,6);
            for(int i=0;i<24;i++)
            {
                var axis=Radial(Tau*i/24);
                var point=Z*(s*.79f)+axis*.934f;
                m.Beam(Chitin,i%4==0 ? Copper : Iron,point,point+.194f*axis,.141f,.27f);
            }
            for (int i = 0; i < 10; i++)
            {
                var bolt = Radial(i * Tau / 10) * .9f;
                m.Tube(Steel, Edge, bolt + Z * (s * .81f), bolt + Z * (s * .946f), .066f, 6);
            }
        }
        return m;
    }

    private static readonly Vector3 Oxide=V(.071f,.107f,.126f), Iron=V(.17f,.205f,.222f), Copper=V(.45f,.167f,.058f);
    private static readonly Vector3 Blacksteel=V(.032f,.044f,.051f), Bone=V(.397f,.392f,.344f);
    private static readonly Vector3 Throat=V(-2.91f,-1.58f,0);
    private static readonly Vector3 Socket=V(-1.62f,-2.13f,2.24f);

    // A folded plate with a raised spine, a narrow silver bevel and a dark underside.
    // Each row is a station along the ridge. z is reflected for the opposite side.
    private static void ScalePlate(Model m,Vector3 color,Vector3 a,Vector3 b,Vector3 c,Vector3 width,float h)
    {
        var n=Unit(Vector3.Cross(c-a,width));
        if(Vector3.Dot(n,V(-.78f,1,0))<0)n=-n;
        var mid=b+n*h;
        foreach(int side in Sides)
        {
            var v=width*side;
            var x=a+v*.42f;
            var y=b+v;
            var z=c+v*.075f;
            m.Quad(Chitin,color,a,mid,y,x);
            m.Quad(Chitin,color*.86f,mid,c,z,y);
            m.Quad(Chitin,Iron,x,y,y-.087f*n,x-.087f*n);
            m.Quad(Chitin,Bone*.8f,y,z,z-.054f*n,y-.087f*n);
            m.Quad(Chitin,Blacksteel,x-.087f*n,y-.087f*n,z-.054f*n,b-.12f*n);
        }
    }

    private static Model Mask()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,9,(V(-2,-.42f,0),1.54f,2.1f),(V(-.24f,.88f,0),2.32f,4.26f),
            (V(1.77f,1.32f,0),2.07f,3.31f),(V(3.24f,1.47f,0),1.28f,1.54f));
        // Central keel. A bank of overlapping blades runs back over the neck.
        for(int j=0;j<8;j++)
        {
            float u=j/7f;
            var p=V(-3.61f+5.43f*u,-.09f+3.45f*Sin(1.9f*u),0);
            ScalePlate(m,j%3==1 ? Iron : Oxide,p+V(.88f,.13f,0),p+V(.2f,.84f,0),
                p+V(-.51f,-.74f+.42f*u,0),Z*(.66f+.55f*Sin(PI*u)),.34f);
        }
        foreach(int k in Sides)
        {
            Vector3 A(float x,float y,float z)=>V(x,y,k*z);
            // Continue the head into long swept lateral vanes. No spherical sockets.
            m.Loft(Chitin,Blacksteel,Y,7,(A(-2.99f,.44f,.4f),.68f,.67f),
                (A(-1.47f,1.23f,3.31f),1.16f,1.46f),(A(1.9f,2.59f,5.71f),.64f,1.01f),
                (A(4.6f,3.21f,6.63f),.056f,.051f));
            for(int j=0;j<7;j++)
            {
                float u=j/6f;
                var p=A(-3.6f+2.33f*u,.91f+1.74f*u,.51f+4.22f*u);
                ScalePlate(m,j%3==2?Iron:Oxide,p,p+A(1.28f,.84f,.61f),p+A(3.31f+.84f*u,1.04f+.41f*u,1.53f),A(.23f,-.04f,.6f),.43f);
                m.Tube(Alloy,Gun,p,p+A(-.02f,-.19f,.017f),.11f,8);
                m.Tube(Steel,Edge*.6f,p-.16f*Y,p-.22f*Y,.079f,6);
            }
            // Two rigid rails enclose the optical bench. The angled slit lies in their shadow.
            for(int r=0;r<2;r++)
            {
                float y=r==0 ? .34f : -.31f;
                Vector3 R(float u)=>A(-3.84f+1.96f*u*u,.17f+1.87f*u+y*(.42f+.65f*Sin(PI*u)),.72f+4.94f*u);
                for(int j=0;j<9;j++)
                {
                    float u=j/9f;
                    m.Beam(Chitin,r==0?Iron:Oxide,R(u),R(u+.114f),r==0?.24f:.17f,.29f);
                    m.Tube(Chitin,Blacksteel,R(u)+X*.22f,R(u+.115f)+X*.22f,.214f,8);
                    if(j%2==1)m.Tube(Steel,Edge*.64f,R(u),R(u)-X*.19f,.047f,6);
                }
            }
            for(int j=0;j<9;j++)
            {
                float u=j/8f;
                var p=A(-3.61f+2.42f*u,-.24f+1.64f*u,.91f+4.41f*u);
                ScalePlate(m,j%3==0?Iron:Oxide,p+X*.84f,p+A(.15f,-.077f,-.12f),
                    p+A(.32f,-1.47f-.93f*u,-.81f),A(.1f,.14f,.424f),.207f);
                if(j>2)m.Beam(Chitin,j%3==1?Copper:Blacksteel,p+A(-.13f,-.29f,-.23f),p+A(-.063f,-.65f,-.34f),.061f,.079f);
            }
            // Paired oil lines bridge the cheek gearbox and the mandible hinges.
            for(int j=0;j<6;j++)
            {
                var a=A(-1.77f+.117f*j,.68f+.107f*j,4.73f+.158f*j);
                var b=Mirror(Socket,k)+A(-.31f,.016f*j,.48f+j*.14f);
                Vector3 Hose(float u)=>Vector3.Lerp(a,b,u)+Sin(PI*u)*A(.51f,-.51f,.54f);
                for(int q=0;q<12;q++)m.Tube(Chitin,j==2?Copper:Blacksteel,Hose(q/12f),Hose((q+1)/12f),.114f,8);
                for(int q=0;q<3;q++)m.Tube(Steel,Iron,Hose(.21f+.263f*q),Hose(.24f+.263f*q),.142f,8);
            }
            for(int n=0;n<4;n++)
            {
                var basePoint=A(-.7f+.58f*n,2.13f-.61f*n,3.31f+.46f*n);
                ScalePlate(m,n%2==0?Oxide:Iron,basePoint,basePoint+A(1.23f,1.46f,1.77f),
                    basePoint+A(4.1f-.39f*n,2.34f-.35f*n,2.16f-.26f*n),A(.61f,-.3f,.32f),.75f);
            }
            m.Tube(Chitin,Iron,A(.12f,.13f,1.3f),Mirror(Socket,k),.64f,12);
            var hinge=Mirror(Socket,k);
            m.Tube(Chitin,Gun,hinge,hinge+A(.31f,-1.04f,-1.42f),.39f,12);
            m.Tube(Steel,Iron,A(-1.39f,-3.07f,0),A(-1.39f,-3.07f,1.28f),.26f,12);
            m.Tube(Chitin,Blacksteel,A(-.63f,2.82f,2.09f),A(.21f,3.16f,2.93f),.453f,12);
            for(int u=0;u<4;u++)
            {
                var p=A(-2.94f,-.07f-.22f*u,1.63f-.087f*u);
                m.Loft(Chitin,u==0?Iron:Bone,Y,6,(p,.18f,.17f),
                    (p+A(-.56f,-.42f,-.09f),.132f,.13f),(p+A(-.81f,-1.16f,-.42f),.018f,.046f));
            }
        }
        // Intake housing and flared outlet around a recessed compressor.
        var o=Throat;
        m.Sleeve(Chitin,Gun,o,X,-.36f,1.24f,1.32f,1.62f);
        m.Sleeve(Chitin,Iron,o,X,.62f,.91f,-.43f,1.23f);
        for(int j=0;j<26;j++)
        {
            float a=j*Tau/26;
            var r=Y*Cos(a)+Z*Sin(a);
            var p=o+r*1.26f;
            m.Beam(Chitin,j%3==0?Copper:Iron,p-.48f*X,p+.44f*X+r*.27f,.13f,.144f);
            m.Tube(Steel,Iron,p-.52f*X,p-.63f*X,.06f,6);
        }
        return m;
    }

    // Optics are tiny recessed, liquid-cooled slivers. Intensity tracks the blink and charge.
    private static Model Eye()
    {
        var m=new Model();
        foreach(int k in Sides)
        {
            // The cornea fits into an armoured recess at either end of
            // the optical rail. Its honeycomb is shaded in local space.
            Vector3 A(float x,float y,float z)=>V(x,y,k*z);
            m.Loft(Chitin,Blacksteel,Y,22,(A(-2.22f,1.62f,3.68f),.93f,.71f),
                (A(-1.12f,2.03f,4.93f),1.68f,1.71f),(A(.51f,2.43f,5.74f),1.01f,1.21f),
                (A(2.68f,3.16f,6.68f),.19f,.24f));
            m.Loft(Compound,V(.017f,.07f,1),Y,48,(A(-2.87f,1.61f,4.1f),.32f,.44f),
                (A(-2.44f,1.85f,4.68f),1.13f,1.02f),(A(-1.71f,2.17f,5.27f),1.49f,1.36f),
                (A(-1.08f,2.33f,5.66f),1.37f,1.19f),(A(-.31f,2.62f,6.08f),.74f,.79f),
                (A(.5f,2.85f,6.13f),.17f,.16f));
            ScalePlate(m,Iron,A(-2.89f,2.27f,3.64f),A(-1.41f,3.74f,5.31f),
                A(2.94f,3.91f,6.94f),A(.63f,.08f,.47f),.3f);
            m.Beam(Chitin,Iron,A(-2.71f,.97f,4.13f),A(-.35f,1.29f,6.31f),.27f,.43f);
            for(int j=0;j<42;j++)
            {
                float u=(j+.5f)/42;
                float h=.043f+.197f*Pow(Sin(PI*u),.7f);
                var p=V(-3.809f+1.96f*u*u,.17f+1.87f*u,k*(.72f+4.94f*u));
                var v=V(3.92f*u,1.87f,4.94f*k)*.0115f;
                m.Beam(Chitin,Blacksteel,p-v+.102f*X,p+v+.102f*X,h*2.86f,.15f);
                var color=V(.13f+.28f*Sin(PI*u),.027f,.008f);
                for(int r=-1;r<=1;r++)
                {
                    var a=p+Y*(h*.62f*r)-X*.039f;
                    m.Beam(Compound,r==0?V(1,.168f,.041f):color,a-v,a+v,h*.49f,.083f);
                }
                if(j>27&&j%2==0)m.Tube(Compound,V(.53f,.031f,.005f),p-.098f*X-.38f*Y,p-.38f*Y,.047f,8);
            }
        }
        return m;
    }

    private static Model Mandible()
    {
        var m=new Model();
        m.Tube(Chitin,Blacksteel,-.56f*Z,.91f*Z,.671f,20);
        m.Ring(Chitin,Bone,Z*.913f,.41f,.069f,.081f);
        m.Tube(Chitin,Copper,Z*.85f,Z*.986f,.224f,8);
        m.Loft(Chitin,Oxide,Z,8,(V(.18f,.2f,.11f),.41f,.57f),(V(-.62f,-1.22f,.31f),.76f,.82f),
            (V(-1.91f,-2.21f,-.34f),.517f,.56f),(V(-3.42f,-2.7f,-1.36f),.049f,.074f));
        for(int j=0;j<6;j++)
        {
            float u=j/5f;
            var p=V(-.72f-1.98f*u,-1.13f-1.19f*u,.23f-.99f*u);
            m.Loft(Chitin,j%2==0?Bone:Iron,Y,6,(p,.27f,.192f),
                (p-.56f*Z+.07f*Y,.142f,.116f),(p-.91f*Z-X*.38f+.36f*Y,.024f,.022f));
            ScalePlate(m,j%3==0?Iron:Oxide,p+.22f*X,p+.57f*Z-.19f*Y,p-X*.98f-Y*.76f+.46f*Z,Y*.34f,.21f);
        }
        m.Tube(Chitin,Gun,V(-.15f,-.35f,.64f),V(-1.56f,-1.72f,.683f),.183f);
        m.Tube(Steel,Edge,V(-1.46f,-1.66f,.69f),V(-2.68f,-2.47f,-.42f),.119f);
        return m;
    }
}
