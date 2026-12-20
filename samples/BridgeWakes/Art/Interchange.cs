using static MantisProject.Foundry.Finish;

namespace MantisProject;

internal sealed partial class Stage
{
    // Distances run along the circular track. Share its tangent and radius
    // between the rail heads, piers, cars and portals at both stations.
    private readonly record struct Crossing(float X0,float Level,float Angle,float Radius,float Arrival)
    {
        public float Heading(float u)=>Angle+u/Radius;
        public Vector3 Point(float u,float height=0,float side=0)
        {
            float a=Heading(u);
            return V(X0+Radius*(Cos(Angle)-Cos(a))+side*Cos(a),
                Level+height,Radius*(Sin(a)-Sin(Angle))-side*Sin(a));
        }
    }
    private static readonly Crossing[] Stations =
    [
        new(-1490,20.6f,-.54f,145,15.55f),
        new(374,12.82f,.51f,-123,72.80f)
    ];

    private static void Viaduct(Model m,Crossing line)
    {
        var rust=V(.49f,.095f,.029f);
        var silver=V(.55f,.62f,.57f);
        Vector3 P(float u,float h=0,float w=0)=>line.Point(u,h,w);
        // The tied arches sit outside the loading gauge. The two crowns
        // have different heights and a common set of cross-braces.
        Vector3 Arch(float u,int side)
        {
            float f=1-u*u/(36*36);
            return P(u,.18f+f*(side<0?15.2f:10.6f),side*(3.17f+1.31f*f));
        }
        for(int i=-9;i<9;i++)
        {
            float u=4*i,v=u+4;
            m.Beam(Plate,Slate,P(u-.06f,-1.22f),P(v+.06f,-1.22f),1.55f,6.16f);
            m.Beam(Alloy,Gun,P(u-.04f,-.41f),P(v+.04f,-.41f),.41f,6.83f);
            m.Beam(Enamel,rust,P(u,-1.98f,-3.07f),P(u,-1.98f,3.07f),.53f,.47f);
            foreach(int k in Sides)
            {
                m.Beam(Steel,Edge,P(u,-.13f,.96f*k),P(v,-.13f,.96f*k),.26f,.21f);
                m.Beam(Enamel,rust,P(u,-1.47f,3.1f*k),P(v,-1.47f,3.1f*k),1.14f,.34f);
                m.Beam(Steel,Gun,P(u,-1.11f,3.31f*k),P(v,-1.11f,3.31f*k),.15f,.19f);
                m.Beam(Steel,Gun,P(u,-1.98f,3.31f*k),P(v,-1.98f,3.31f*k),.15f,.19f);
                for(int j=0;j<2;j++)
                    m.Beam(Alloy,Gun,P(u+2*j,-1.93f,3.34f*k),P(u+1.9f+2*j,-1.15f,3.34f*k),.17f,.15f);
                m.Beam(Lantern,Brass,P(u+.13f,-.69f,3.28f*k),P(v-.13f,-.69f,3.28f*k),.21f,.24f);
                m.Beam(Plate,silver,Arch(u,k),Arch(v,k),1.07f,.85f);
                m.Beam(Lantern,Brass,Arch(u,k)-Y*.57f,Arch(v,k)-Y*.57f,.15f,.41f);
                if (i>-9)
                {
                    m.Tube(Steel,Gun,Arch(u,k),P(u,.03f,k*3.12f),.106f,6);
                    m.Box(Enamel,rust,P(u,.12f,k*3.12f),V(.52f,.74f,.56f));
                    m.Box(Steel,Edge,P(u,.39f,k*3.12f),V(.41f,.31f,.39f));
                }
            }
            if(i is >=-6 and <=6 && i%2==0)
                m.Beam(Steel,Slate,Arch(u,1),Arch(u,-1),.31f,.57f);
            if(i%2==0)
                m.Beam(Ice,Ivory,P(u,-2.29f,-1.23f),P(u,-2.29f,1.23f),.1f,.31f);
        }
        foreach(int s in Sides)
        {
            float pillar=line.Level-1.98f-Street;
            m.Box(Stone,Slate,P(22*s,-1.98f-.5f*pillar),V(3.7f,pillar,3.71f));
            for(int j=0;j<5;j++)
            {
                var collar=P(22*s,-2.9f-j*3.24f);
                m.Box(Plate,Slate,collar,V(4.1f,.43f,4.1f));
                m.Box(j==0||j==4 ? Lantern:Steel,Brass,collar-Y*.27f,V(3.96f,.12f,3.96f));
            }
            foreach(int k in Sides)
            {
                m.Beam(Enamel,rust,P(22*s,-14,k),P(s*(22+9*k),-1.9f,0),1.42f,1.67f);
                m.Beam(Steel,Edge,P(22*s,-14,k),P(s*(22+9*k),-2,1.19f*k),.37f,.48f);
            }
            // Built into the slope. The train passes through the open mouth
            // and disappears behind the solid return walls.
            float a=36*s,b=64*s;
            m.Beam(Stone,Slate,P(a,-3),P(b,-3),5.18f,14);
            m.Beam(Plate,Gun,P(a,5.23f),P(b,5.23f),1.35f,16);
            m.Beam(Facade,Windows(4,s*27,1),P(a,8.7f),P(b,8.7f),5.49f,13);
            m.Beam(Lantern,Brass,P(a,4.45f,-7.9f),P(a,4.45f,7.9f),.19f,.27f);
            m.Beam(Alloy,Dark,P(50*s,2),P(b,2),5.6f,10);
            foreach(int k in Sides)
            {
                m.Beam(Plate,Slate,P(a,2,k*5.5f),P(b,2,k*5.5f),5.13f,4.16f);
                for(int j=0;j<6;j++)
                {
                    float u=s*(36.1f+j*3.01f);
                    m.Beam(Enamel,rust,P(u,-4,k*7.25f),P(u,11.6f,k*6.7f),.47f,.71f);
                    m.Beam(Lantern,Brass,P(u,.18f,k*3.31f),P(u,4.6f,k*3.31f),.24f,.22f);
                }
            }
        }
    }

    private static Model Tram()
    {
        var m=new Model();
        var paint=V(.9f,.53f,.19f);
        m.Loft(Enamel,paint,Y,12,(V(-5.98f,2,0),1.41f,1.25f),(V(-5.42f,2,0),1.79f,1.76f),
            (V(5.42f,2,0),1.79f,1.76f),(V(5.98f,2,0),1.41f,1.25f));
        m.Box(Rubber,Dark,V(0,2.35f,0),V(11.39f,1.45f,3.54f));
        m.Box(Alloy,Slate,V(0,3.77f,0),V(6.27f,.51f,1.86f));
        m.Box(Rubber,Dark,V(0,.77f,0),V(12.65f,.76f,2.08f));
        foreach(int s in Sides)
        {
            m.Box(Steel,Gun,V(3.81f*s,.4f,0),V(2.92f,.8f,2.42f));
            for(int j=0;j<10;j++)
            {
                float x=(j-4.5f)*1.12f;
                m.Box(j%4==1 ? Ice:Lantern,Brass,V(x,2.37f,1.78f*s),V(.91f,1.07f,.05f));
                m.Box(Alloy,Dark,V(x+.18f*Sin(j),2,1.834f*s),V(.31f,.48f+.53f*Abs(Sin(j*21)),.068f));
            }
            m.Box(Lantern,Brass,V(0,1.07f,1.69f*s),V(11.79f,.13f,.15f));
            m.Box(Ice,Ivory,V(5.93f,1.48f,s*.7f),V(.31f,.39f,.73f));
            m.Box(Red,Fire,V(-5.96f,1.44f,s*.7f),V(.24f,.27f,.51f));
            m.Box(Rubber,Dark,V(s*5.91f,2.46f,0),V(.26f,1.04f,2.21f));
        }
        return m;
    }

    private readonly Rig[] tramCars;
    private void TransitTraffic(Ride p,Camera camera)
    {
        foreach(var line in Stations)
        {
            if(Abs(camera.Eye.X+origin-line.X0)>450)continue;
            float nose=(p.Seconds-Clock(line.Arrival))*21.7f;
            for(int i=0;i<tramCars.Length;i++)
            {
                float u=nose-12.4f*i;
                if(Abs(u)>56)continue;
                var a=line.Point(u-3.81f);
                var b=line.Point(u+3.81f);
                var center=(a+b)*.5f-origin*X;
                tramCars[i].Put(CreateRotationY(line.Heading(u)-PI*.5f)*CreateTranslation(center));
                tramCars[i].Draw(scene,RenderPass.Color);
            }
        }
    }
}
