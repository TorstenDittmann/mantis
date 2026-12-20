namespace MantisProject;

internal static partial class Stunt
{
    // Deliberate changes of footing with short holds at the reversals.
    // The first sweep acquires the rider, the last precedes the pounce.
    public static float Peer(float t)
    {
        float sweep = -.84f*S(28.66f,29.27f,t) + 1.86f*S(29.28f,30.22f,t)
            - 1.81f*S(30.37f,31.67f,t) + 1.46f*S(31.84f,32.98f,t)
            - 1.22f*S(33.04f,33.84f,t) + 1.19f*S(33.91f,34.92f,t)
            - 1.56f*S(34.96f,35.98f,t) + 1.73f*S(36.03f,37.31f,t)
            - 1.49f*S(37.4f,38.67f,t) + .68f*S(38.67f,39.45f,t);
        float running = .27f*Running(t)*Sin(3.31f*(t-38.6f)+.59f*Sin(2.13f*t));
        float aim = .48f*Pulse(46.78f,47.51f,47.63f,48.48f,t)
            - .71f*Pulse(50.61f,51.46f,51.56f,52.83f,t)
            + .89f*Pulse(52.17f,53.96f,54.09f,55.23f,t)
            - .58f*Pulse(54.11f,55.13f,55.25f,56.47f,t);
        return sweep*(1-.76f*Pulse(32.95f,33.45f,37.32f,38.55f,t)) + running + aim;
    }
}

internal sealed partial class Stage
{
    // The optical axis is local -X. Roll around it first, independently
    // of the leaning thorax, then pitch and yaw toward the helmet.
    internal static (float Pitch,float Yaw) Sight(Ride p)
    {
        float t=p.T;
        var delta = Vector3.Lerp(HelmetCenter(p), Trap,
            Pulse(59.98f,60.7f,61.76f,63.42f,t))-SkullCenter(p);
        // Avoid an instantaneous half turn at the vertical. As the rider
        // passes between the forelegs, bias the turn toward the open side.
        float side=delta.Z-2.13f*S(56,57.15f,t);
        float pitch=Atan2(-delta.Y,Sqrt(delta.X*delta.X+side*side));
        float yaw=Atan2(side,-delta.X);
        float acquire=S(28.93f,29.59f,t);
        // Acquire from the side. Keep watching down the road while the
        // forelegs open, then follow the bike down to the lip of the gap.
        float search=.48f-.19f*S(28.42f,29.11f,t);
        float recoil=Recoil(t,Roar,3.6f);
        pitch=float.Lerp(-.37f+.17f*Crossing(t),pitch,acquire);
        yaw=float.Lerp(search,yaw,acquire);
        float resist=Pulse(60.44f,61.29f,61.62f,62.51f,t);
        yaw=float.Lerp(yaw,.96f,resist);
        pitch=float.Lerp(pitch,.17f+.38f*S(61.54f,62.03f,t),resist);
        // Keep the eyes on the trapped blades during the heave. As the
        // neck folds through the ring, follow the torso through the turn.
        float lockOn=S(61.62f,61.98f,t);
        float turn=S(62.96f,Consumed,t);
        yaw=float.Lerp(yaw,.95f+.38f*S(62.31f,62.76f,t)+.74f*turn,lockOn);
        pitch=float.Lerp(pitch,.69f-.36f*Pulse(61.92f,62.21f,62.26f,62.77f,t)-.74f*turn,lockOn);
        // Steering stops before the head would swivel through the collar.
        return (Min(1.41f,pitch)-.139f*Bellow(t)-.092f*recoil,
            Math.Clamp(yaw,-2.17f,2.17f));
    }

    private static Matrix4x4 HeadPose(Ride p,Vector3 head)
    {
        var (pitch,yaw)=Sight(p);
        float t=p.T;
        float roll=-.19f*(1-Crossing(t))+.071f*Peer(t-.11f)
            +.112f*Pulse(28.72f,29.11f,29.21f,29.64f,t)
            -.27f*BraceRoll(t-.07f)+.08f*Recoil(t,Punch)+.122f*Jolt(t).Z;
        return CreateScale(.817f)*CreateRotationX(roll)*CreateRotationZ(pitch)
            *CreateRotationY(yaw)*CreateTranslation(head);
    }
}
