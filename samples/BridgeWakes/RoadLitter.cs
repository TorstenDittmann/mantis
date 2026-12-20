using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private readonly record struct Scrap(float X,float Z,float Phase,float Size,float Time,float Lane);
    private readonly record struct Scatter(Rig Mesh,Scrap[] Pieces,int PerCell,float Mobility);
    private readonly Scatter[] roadside;
    private const int Cell=12, VisibleCells=36;

    private static Model Ticket(bool wrap)
    {
        var m=new Model();
        Vector3 stock=wrap?V(.12f,.36f,.39f):V(.71f,.62f,.49f);
        float w=wrap?.081f:.121f;
        // A crease catches the wind. Print the margins and torn corner
        // in the same local frame so both faces turn with the sheet.
        var edge=wrap?V(.12f,.034f,.01f):V(.08f,.027f,.01f);
        var a=V(-.173f,.004f,-w);
        var b=a+2*w*Z;
        var c=V(.038f,.001f,w);
        var d=c-2*w*Z;
        m.Quad(Enamel,stock,a,b,c,d);
        m.Quad(Enamel,stock,d,c,c+edge,d+edge*.69f);
        m.Quad(Enamel,Gun,d,c,b,a);
        m.Quad(Enamel,stock*.61f,d+edge*.69f,c+edge,c,d);
        for(int i=0;i<7;i++)
        {
            float u=.12f+i*.125f;
            var p=Vector3.Lerp(a,d,u)+Y*.002f;
            m.Panel(Enamel,i==0?Fire:Gun,p+w*.93f*Z,X*(i==0?.027f:.008f),Z*w*(i%3==0?1.07f:1.48f));
        }
        m.Beam(Enamel,wrap?Fire:Brass,c+.43f*edge,d+.32f*edge,.006f,.016f);
        return m;
    }

    private static Model Tin()
    {
        var m=new Model();
        var c=Y*.048f;
        m.Loft(Alloy,V(.34f,.044f,.018f),Y,10,(c-X*.093f,.039f,.039f),
            (c-X*.081f,.047f,.047f),(c-X*.014f-Y*.011f,.029f,.052f),
            (c+X*.073f,.047f,.047f),(c+X*.084f,.038f,.039f));
        m.Tube(Steel,Edge,c+.084f*X,c+.09f*X,.039f,10);
        m.Tube(Alloy,Dark,c+.09f*X+.011f*Y,c+.091f*X+.011f*Y,.012f,7);
        m.Tube(Enamel,Ivory,c+.043f*X,c+.058f*X,.046f,10);
        return m;
    }
    private static Model Rubble()
    {
        var m=new Model();
        var rng=new Random(3441);
        for(int j=0;j<13;j++)
        {
            float r=.018f+.067f*rng.NextSingle();
            var p=V(1.73f*rng.NextSingle(),r*.22f,.36f*rng.NextSingle());
            if(j%4==0)
                m.Beam(Alloy,j==4?Copper:Iron,p,p+r*V(2.3f,.23f,-1.09f),r*.24f,r*.53f);
            else
                m.Loft(Stone,j%2==0?Gun:Edge,Y,5,(p-X*.69f*r,.09f*r,.49f*r),
                    (p+Y*.12f*r,.37f*r,.73f*r),(p+r*V(.78f,.01f,.53f),.18f*r,.39f*r));
        }
        m.Tube(Rubber,Dark,V(.05f,.013f,.21f),V(.47f,.029f,.14f),.017f,5);
        m.Beam(Rubber,Gun,V(.47f,.029f,.14f),V(.67f,.008f,.28f),.024f,.047f);
        return m;
    }

    private static Model Carton()
    {
        var m=new Model();
        var board=V(.32f,.183f,.078f);
        m.Box(Enamel,board,Y*.061f,V(.41f,.108f,.27f));
        foreach(int k in Sides)
        {
            var lip=V(.013f,.11f,.13f*k);
            m.Beam(Enamel,board,lip,lip+V(.014f,.052f,.104f*k),.01f,.39f);
            m.Box(Enamel,Dark,V(.149f,.055f,k*.137f),V(.061f,.024f,.007f));
        }
        m.Box(Enamel,Ivory,V(-.071f,.119f,.012f),V(.128f,.003f,.16f));
        m.Box(Enamel,V(.076f,.092f,.13f),V(.093f,.119f,.006f),V(.039f,.004f,.267f));
        return m;
    }

    private static Scatter[] ScatterLitter(Func<string,Model,int,Rig> part)
    {
        var rng=new Random(32754);
        Scatter Layer(string name,Model model,int count,float mobility)
        {
            var pieces=new List<Scrap>();
            for(int cell=-215;cell<58;cell++)
            {
                float side=rng.Next(2)==0?-1:1;
                float cluster=Cell*(cell+.2f+.6f*rng.NextSingle());
                for(int n=0;n<count;n++)
                {
                    float x=cluster+(rng.NextSingle()-.5f)*Cell*(n==0?.49f:1.41f);
                    float z=side*(3.91f+1.24f*rng.NextSingle());
                    if(mobility==0)z=side*(4.97f+.235f*rng.NextSingle());
                    else if(n!=0||rng.NextSingle()<.38f)z=9.16f*(rng.NextSingle()-.5f);
                    float size=.56f+.83f*rng.NextSingle();
                    if(mobility>.9f && n==1)size*=1.32f;
                    // Do not leave floating rubbish over the moving ramp or gap.
                    if(x is >-22 and <31 || mobility==0 && rng.Next(3)!=0)size=0;
                    // The outer strips of the first landing bay tear off.
                    if(x is >=31 and <47 && Abs(z)>3)size=0;
                    float start=0,end=75;
                    for(int j=0;j<17;j++){
                        float t=(start+end)*.5f;
                        if(DistanceAt(t)<x)start=t;else end=t;
                    }
                    pieces.Add(new(x,z,rng.NextSingle()*Tau,size,end,At(end).Lane));
                }
            }
            return new(part(name,model,count*VisibleCells),pieces.ToArray(),count,mobility);
        }
        return [Layer("receipts",Ticket(false),4,1),Layer("wrappers",Ticket(true),3,1.3f),
            Layer("cans",Tin(),2,.19f),Layer("grit",Rubble(),3,.02f),Layer("cartons",Carton(),1,0)];
    }

    private void StreetWake(float t,Camera camera)
    {
        // Recycle only outside the visible radius. A given world cell always
        // owns the same slots, including on the frame a camera cut occurs.
        float x=camera.Eye.X+origin;
        int first=Math.Clamp((int)Floor(x/Cell)-VisibleCells/2+215,0,273-VisibleCells);
        foreach(var layer in roadside)
        {
            int total=layer.PerCell*VisibleCells;
            for(int n=first*layer.PerCell;n<first*layer.PerCell+total;n++)
            {
                var a=layer.Pieces[n];
                float extent=1-S(106,184,Abs(a.X-x));
                // A few loose sheets are already moving in the crosswind as
                // we approach. Most stay wet and flat until the wake hits.
                bool loose=layer.Mobility>.9f && a.Phase<1.42f;
                float age=t-a.Time+(loose?.38f+.11f*Cos(11*a.Phase):.058f);
                float d=a.Z-a.Lane;
                float force=(1-S(.46f,loose?4.75f:3.36f,Abs(d)))*layer.Mobility;
                float u=Math.Clamp(age/(.71f+.16f*Sin(a.Phase)),0,1);
                float lift=4*u*(1-u);
                float drift=u*(2-u);
                float gust=force*lift;
                float turn=gust*Sin(11*u+a.Phase);
                float fall=layer.Mobility>.5f?1:.21f;
                float scale=.001f+a.Size*extent;
                var delta=V(drift*(loose?5.13f:2.83f),(loose?1.24f:.87f)*lift*fall,CopySign(1.02f*drift,d));
                var pos=V(a.X-origin,.016f,a.Z)+delta*force;
                var rotation=CreateRotationY(a.Phase+drift*force*2.11f)
                    *CreateRotationZ(turn*1.73f)*CreateRotationX(gust*2.32f);
                layer.Mesh.Put(CreateScale(scale)*rotation*CreateTranslation(pos),n%total);
            }
            layer.Mesh.Draw(scene,RenderPass.Color);
        }
    }
}
