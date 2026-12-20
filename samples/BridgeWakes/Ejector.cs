using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    // A saddle welded to the tail subframe. Local +X points toward the rider.
    private static Rig Rail()
    {
        var m=new Model();
        foreach(int k in Sides)
        {
            m.Beam(Alloy,Gun,V(-.15f,-.195f,.082f*k),V(.29f,-.227f,.082f*k),.036f,.026f);
            m.Beam(Alloy,Edge,V(-.09f,-.214f,.07f*k),V(.21f,-.117f,.082f*k),.032f,.034f);
            m.Tube(Steel,Edge,V(-.18f,-.159f,k*.109f),V(.223f,-.159f,k*.109f),.018f,14);
            m.Tube(Alloy,Gun,V(.152f,-.159f,k*.109f),V(.21f,0,k*.119f),.024f,12);
            m.Box(Enamel,Fire,V(.24f,-.126f,.088f*k),V(.12f,.048f,.041f));
        }
        m.Tube(Alloy,Dark,.18f*X,.327f*X,.092f,24);
        m.Sleeve(Steel,Edge,Vector3.Zero,X,.184f,.094f,.241f,.114f,0,1,24);
        m.Sleeve(Enamel,Fire,Vector3.Zero,X,.241f,.114f,.31f,.092f,0,1,24);
        return new("tailRail",m.Build([]));
    }

    private static Rig Gate()
    {
        var m=new Model();
        // Hinge along the lower edge of each cheek. Split the armour at
        // the crown, leaving a narrow view of the blue locking ring.
        Vector3 Point(float x,float a,float r=.187f)=>V(x,.159f+r*Sin(a),r*Cos(a)-.109f);
        for(int j=0;j<11;j++)
        {
            float a=-.92f+j*.22f,b=a+.22f;
            var paint=j<3||j>8?Gun:V(.32f,.025f,.012f);
            m.Quad(Paint,paint,Point(-.155f,a),Point(.15f,a),Point(.15f,b),Point(-.155f,b));
            m.Quad(Alloy,Dark,Point(-.155f,b,.177f),Point(.15f,b,.177f),Point(.15f,a,.177f),Point(-.155f,a,.177f));
            m.Quad(Steel,Edge,Point(-.155f,a),Point(-.155f,b),Point(-.174f,b,.158f),Point(-.174f,a,.158f));
            m.Quad(Alloy,Gun,Point(.15f,b),Point(.15f,a),Point(.217f,a,.104f),Point(.217f,b,.104f));
            m.Quad(Enamel,Dark,Point(-.051f,a,.19f),Point(.074f,a,.19f),Point(.074f,b,.19f),Point(-.051f,b,.19f));
        }
        foreach (float x in new[]{-.139f,.126f})
        {
            for(int i=0;i<10;i++)
            {
                float a=-.86f+.23f*i;
                m.Beam(Alloy,Edge*.63f,Point(x,a,.19f),Point(x,a+.23f,.19f),.009f,.012f);
            }
            foreach (float a in new[]{-.46f,.47f,.99f})
                m.Tube(Steel,Edge,Point(x,a,.19f),Point(x,a,.202f),.011f,7);
        }
        for(int i=0;i<5;i++)
        {
            float a=-.68f+.108f*i;
            m.Beam(Steel,Dark,Point(-.11f,a,.19f),Point(.113f,a,.19f),.008f,.011f);
        }
        m.Beam(Steel,Edge,Point(-.16f,1.48f),Point(.149f,1.48f),.012f,.014f);
        m.Beam(Red,Fire,Point(-.163f,.14f,.192f),Point(.153f,.14f,.192f),.012f,.013f);
        for(int i=0;i<3;i++)
        {
            float x=i*.029f-.032f;
            m.Beam(Amber,Brass,Point(x,.39f,.196f),Point(x+.018f,.74f,.196f),.01f,.009f);
        }
        m.Tube(Alloy,Dark,-X*.121f,X*.144f,.026f,14);
        m.Tube(Steel,Brass,-X*.14f,-X*.112f,.024f,14);
        return new("tailLocks",m.Build([]),2);
    }

    private static Rig Pusher()
    {
        var m=new Model();
        m.Tube(Alloy,Gun,X*.16f,X*.184f,.088f,20);
        m.Tube(Steel,Edge,X*.18f,X*.355f,.043f,14);
        m.Sleeve(Plasma,Blue,Vector3.Zero,X,.157f,.079f,.17f,.094f,0,1,20);
        m.Tube(Alloy,Dark,X*.154f,X*.16f,.053f,16);
        return new("tailPiston",m.Build([]));
    }

    private const int Flecks=43;
    private static Rig GasJet()
    {
        var m=new Model();
        m.Tube(Ice,Blue,Vector3.Zero,X,1,5);
        return new("launchGas",m.Build([]),Flecks);
    }

    private readonly Rig rail=Rail(), locks=Gate(), plunger=Pusher(), jetSpray=GasJet();

    private void Ejector(Ride p)
    {
        var orient=CreateTranslation(TailSocket)*p.Chassis;
        rail.Put(orient);
        for(int j=0;j<2;j++)
        {
            int k=Sides[j];
            float open=Breech(p.T-.037f*j);
            locks.Put(CreateScale(1,1,k)*CreateRotationX(k*open*1.31f)*CreateTranslation(0,-.159f,k*.109f)*orient,j);
        }
        plunger.Put(CreateTranslation(-RamTravel(p.T)*X)*orient);
        rail.Draw(scene); locks.Draw(scene); plunger.Draw(scene);
        float age=p.T-Eject;
        if(age is < -.012f or > .64f)return;
        for(int j=0;j<Flecks;j++)
        {
            float f=Grain(j*j+167), h=Grain(j*47+3), phi=Tau*Grain(j*j*51+12);
            float dt=Max(0,age-.093f*f+.012f);
            float reach=dt*(1.29f+2.16f*h);
            var radial=Y*Sin(phi)+Z*Cos(phi);
            var basePoint=V(.157f-RamTravel(p.T),0,0)+radial*.039f;
            var v=-X+radial*(.041f+.52f*f);
            var a=Vector3.Transform(basePoint+reach*v,orient);
            var b=a+Vector3.TransformNormal(v*(.018f+.224f*h),orient);
            float u=Pulse(0,.029f,.041f,.23f+.38f*h,dt);
            float width=.00001f+u*(.0011f+.0037f*f);
            var tint=j%5==0?V(2.43f,.39f,.042f):V(.113f,.52f,.91f);
            jetSpray.Put(Span(a,b,width,width),new Vector4(tint*u,1),j);
        }
        jetSpray.Draw(scene,RenderPass.Color);
    }
}
