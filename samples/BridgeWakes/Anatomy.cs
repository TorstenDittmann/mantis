using static MantisProject.Foundry.Finish;
namespace MantisProject;

internal sealed partial class Stage
{
    // Dorsal shield on the elongated prothorax. The two rails widen into
    // a saddle where the front coxae pivot, immediately behind the head.
    private static Model Pronotum()
    {
        var m=new Model();
        m.Loft(Chitin,Blacksteel,Y,12,(V(0,0,0),2.44f,2.66f),
            (V(.29f,.23f,0),1.72f,1.81f),(V(.71f,.16f,0),1.83f,2.08f),
            (V(.89f,.16f,0),2.45f,3.08f),(X,2.07f,2.35f));
        for(int j=0;j<12;j++)
        {
            float u=(j+.5f)/12;
            float h=1.96f+.62f*Cos(6.62f*u+.64f);
            foreach(int k in Sides)
            {
                var a=V(u-.044f,h+.29f,0);
                var b=V(u+.05f,h*.57f,(h+.31f)*k);
                var c=V(u+.029f,-.76f,(h-.22f)*k);
                ScalePlate(m,j%3==1?Iron:Oxide,a,b,c,V(.045f,0,0),.18f);
                m.Beam(Chitin,Copper,V(u-.044f,-1.29f,k*1.54f),V(u+.049f,-1.41f,k*1.54f),.24f,.24f);
                m.Beam(Chitin,Dark,V(u-.05f,.1f,k*h),V(u+.05f,.17f,k*h),.48f,.48f);
                m.Beam(j%4==1?Amber:Lantern,Brass,V(u-.04f,.19f,k*(h+.28f)),V(u+.026f,.28f,k*(h+.28f)),.096f,.108f);
            }
        }
        return m;
    }

    // Opposing rows on the thick femur leave a channel for the blade. Tilt
    // each tooth toward the base so the end of the folded leg stays sharp.
    private static Model FemurComb()
    {
        var m=new Model();
        m.Loft(Chitin,Iron,Y,10,(Vector3.Zero,.97f,.73f),(X*4,1.89f,1.41f),
            (X*9,2.03f,1.58f),(X*15,1.62f,.97f),(X*18.6f,.77f,.79f));
        foreach(int k in Sides)
        {
            for(int j=0;j<13;j++)
            {
                float x=2.53f+j*1.16f;
                float length=j%3==0?2.28f:1.24f;
                var a=V(x,1.27f,k*.83f);
                m.Loft(Chitin,j%3==0?Bone:Copper,Z,6,(a,.33f,.41f),
                    (a+V(-.24f,.94f,.17f*k),.21f,.24f),
                    (a+V(-1.07f,length+.38f,.31f*k),.021f,.028f));
                m.Beam(Chitin,Oxide,V(x-.32f,-1.43f,1.13f*k),a,.34f,.37f);
            }
        }
        return m;
    }

    private static Model ForeTarsus()
    {
        var m=new Model();
        // Five small segments below the capture spine, ending in paired hooks.
        var a=Vector3.Zero;
        for(int j=0;j<5;j++)
        {
            var b=a+V(j==0?1.71f:.72f,-.14f+.082f*j,.08f);
            float r=.18f-.018f*j;
            m.Tube(Chitin,Blacksteel,a,b,r,9);
            m.Tube(Alloy,Copper,a,a+.17f*X,r*1.29f,9);
            a=b;
        }
        foreach(int k in Sides)
        {
            var b=a+V(.46f,.13f,k*.22f);
            m.Loft(Chitin,Bone,Z,6,(a,.119f,.1f),(b,.088f,.083f),
                (b+V(.13f,.48f,0),.01f,.01f));
        }
        return m;
    }
}
