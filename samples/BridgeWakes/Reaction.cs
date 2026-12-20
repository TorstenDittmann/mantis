namespace MantisProject;

internal static partial class Stunt
{
    // The first salvo rocks the far side back. The second folds the near
    // shoulder. Each foot has to find new steel before it can take load.
    public const int CatchRear=2028, CatchFront=2112;
    public static int Slip(int leg) => leg switch { 3 => CatchRear, 0 => CatchFront, _ => 0 };
    public static float Stagger(float t) =>
        .43f*Pulse(33.11f,33.86f,33.91f,34.58f,t) + Pulse(34.28f,35.22f,35.48f,36.43f,t);
    public static float BraceRoll(float t) =>
        .69f*Pulse(33,33.73f,33.86f,34.47f,t)-Pulse(34.31f,35.14f,35.36f,36.38f,t);
    public static float Anger(float t) => Pulse(35.53f,36.24f,60.6f,65.3f,t);
    public static float ChargeLean(float t) => Pulse(37.04f,37.91f,46.7f,48.56f,t);

    // Only load a foot after it has made contact. Flexion takes longer
    // than the initial impulse and is followed by a small damped return.
    public static float CompressionAt(float t)
    {
        static float Load(float age) => Pulse(0,.112f,.147f,.419f,age)-.12f*Pulse(.29f,.42f,.45f,.67f,age);
        if(t<33 || t>48.4f)return 0;
        float load=.57f*Load(t-CatchRear/60f)+.94f*Load(t-CatchFront/60f);
        if(t>38)
            for(int leg=0;leg<4;leg++)
            {
                float dt=t-Footfall(leg,0)/60f;
                if(dt>=0 && dt<9)load+=Load(dt%1.5f)*(leg%2==0?.54f:.32f);
            }
        return load;
    }

    public static Vector3 Setback(float t,int leg)
    {
        int plant=Slip(leg);
        if(plant==0)return Vector3.Zero;
        float u=(60*t-plant+34)/34;
        float step=S(.02f,.93f,u)-S(-42,-5,60*t-Footfall(leg,0));
        float lift=Pulse(0,.46f,.51f,1,u);
        return V((leg==0?6.18f:4.9f)*step,(leg==0?3.8f:2.45f)*lift,(leg==0?-1.48f:1.07f)*lift);
    }
}
