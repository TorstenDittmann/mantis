using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    private readonly Rig booms, leads;
    private static Model Bracket()
    {
        // Triangulated arm above the driving lane with a pair of pendants.
        var mesh=new Model();
        mesh.Box(Plate,Gun,V(0,-4.98f,0),V(.32f,10.67f,.46f));
        mesh.Box(Alloy,Iron,V(0,.07f,2.15f),V(.58f,.29f,5.21f));
        mesh.Box(Steel,Iron,V(0,.89f,2.15f),V(.32f,.18f,5.21f));
        for(int j=0;j<6;j++)
        {
            var a=V(0,.09f,j*.76f);
            mesh.Beam(Chitin,Copper,a,a+V(0,.81f,.38f),.14f,.11f);
            mesh.Beam(Alloy,Iron,a+V(0,.81f,.38f),a+.76f*Z,.13f,.11f);
        }
        for(int j=0;j<9;j++)
        {
            mesh.Box(Chitin,Copper,V(0,-.09f-j*1.17f,0),V(.46f,.19f,.58f));
            mesh.Box(Amber,Ivory,V(-.25f,-.11f-j*1.17f,0),V(.07f,.058f,.42f));
        }
        mesh.Beam(Alloy,Gun,V(0,-2.3f,0),V(0,.1f,2.18f),.27f,.24f);
        return mesh;
    }
    private void Supports(float t)
    {
        for(int i=0;i<2;i++)
        {
            var f=Hangers[i];
            float age=t-f.FallsAt, fall=S(0,.58f,age);
            float twist=Recoil(age,0,2.86f);
            var joint=f.Base with { X=f.Base.X-origin,Y=f.Base.Y+1.36f,Z=f.Side*5.92f };
            var arm=CreateScale(1,1,-f.Side)*CreateRotationZ(.12f*twist)*CreateTranslation(joint);
            booms.Put(arm,i);
            for(int m=0;m<2;m++)
            {
                var start=joint+Z*(f.Base.Z-joint.Z)+X*(m==0?.54f:-.54f);
                var last=start;
                for(int j=1;j<=9;j++)
                {
                    float u=j/9f;
                    float sway=fall*Sin(5.4f*age+.71f*m-u)*Exp(-.51f*Max(0,age));
                    var v=u*V(.64f*twist-.59f*sway,-1.29f+.19f*Abs(sway),sway+.27f*fall*f.Side);
                    var point=start+v+Y*.051f*Sin((9+age)*u)*fall;
                    leads.Put(Span(last,point,.061f,.061f),18*i+9*m+j-1);
                    last=point;
                }
            }
        }
        booms.Draw(scene); leads.Draw(scene);
    }

    // A running compression travels along successive stays. The permanent
    // sag follows a short, sharper lateral whip of the suspension cable.
    private static Vector3 Sag(float x,int side,float t)
    {
        var hanger=side>0?Drum:Shield;
        float age=t-hanger.Delay(x);
        float h=S(hanger.Base.X-40,hanger.Base.X,x)*(1-S(-20,13,x));
        return h*V(0,-1.46f*S(0,.5f,age)-.86f*Recoil(age,0,1.7f),-side*1.73f*Recoil(age,0,2.04f));
    }
}
