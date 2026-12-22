namespace MantisProject;

/// <summary>What a rider asks of the machine for one tick, from the player or from a rival.</summary>
internal readonly record struct Controls(float Steer, float Throttle, float Brake, bool Boost, bool Jump = false);

/// <summary>
/// One motorcycle. It steers by leaning: the bars ask for a sideways speed, the lean builds up and the tires follow.
/// The suspension carries it over the ramp and the landing.
/// </summary>
internal struct Rider
{
    public const float Top = 58, BoostTop = 79, Dt = 1f / 60;
    /// <summary>Sideways speed with the bars all the way over, in metres per second.</summary>
    public const float Across = 6.4f;
    public double S;
    public float Z, Speed, Drift, Lean, Y, Rise, Fork, ForkSpeed, Nose;
    /// <summary>Where the bars are, from -1 on the left to 1.</summary>
    public float Bars;
    /// <summary>Boost left, from 0 to 1.</summary>
    public float Charge;
    /// <summary>Seconds left on the ground after a crash or in the river, and seconds without collisions after it.</summary>
    public float Down, Safe;
    public bool Air, Burning, Fell;
    public float Slide;
    public float Tow;
    public readonly float X => Course.X(S);

    public void Move(Controls input, float story)
    {
        float before = X;
        if (Down > 0)
        {
            Down -= Dt;
            if (!Fell)
            {
                Speed *= .972f;
                Drift *= .96f;
                Slide = Min(1, Slide + .06f);
                Lean *= .9f;
            }
            else Speed *= .985f;
            Burning = false;
        }
        else
        {
            Slide *= .9f;
            Burning = input.Boost && Charge > (Burning ? 0 : .06f) && !Air;
            if (Burning) Charge = Max(0, Charge - .29f * Dt);
            float top = (Burning ? BoostTop : Top) + 6 * Tow, u = Speed / top;
            float pull = Burning ? 30 : 17;
            float push = u > 1 ? (top - Speed) * 1.1f : pull * Max(input.Throttle, Burning ? 1 : 0) * (1 - u * u);
            if (input.Throttle < .05f && !Burning) push = Min(push, -2.4f);
            if (!Air) Speed = Max(0, Speed + (push - 27 * input.Brake) * Dt);
            // A key is all or nothing, so the bars take a moment to follow it: a tap nudges the line, holding changes lanes.
            float turn = Math.Clamp(input.Steer, -1, 1) - Bars, rate = (Bars * turn < 0 ? 5.5f : 3.3f) * Dt;
            Bars += Math.Clamp(turn, -rate, rate);
            float want = Bars * Min(Across, .3f * Speed) * (Air ? .5f : 1);
            // It leans in gently and straightens up faster, so that letting go stops the slide.
            bool settle = Abs(want) < Abs(Drift) || want * Drift < 0;
            float grip = settle ? 18 : 13, pushAside = Math.Clamp((want - Drift) * (settle ? 7 : 5), -grip, grip) * (Air ? .3f : 1);
            Lean += (pushAside - Lean) * .16f;
            Drift += Lean * Dt;
        }
        S += Speed * Dt;
        Z += Drift * Dt;

        float x = X, target = 0;
        if (Air)
        {
            Rise -= Gravity * Dt;
            Y += Rise * Dt;
            Nose += (-.05f - Nose) * .03f;
        }
        else if (Course.Deck(x, story) is { } deck)
        {
            float slope = x < before ? 0 : (deck - Y) / Max(.05f, x - before);
            Nose += (Math.Clamp(slope, -.4f, .4f) - Nose) * .35f;
            Y = deck;
            target = .021f * input.Brake - (Burning ? .02f : 0);
        }
        else
        {
            Air = true;
            // The ramp's edge throws the bike up. Too slow, and it only drops off the end.
            Rise = Min(6.5f, .3f * Speed * Math.Clamp(Y / Stunt.Rise, 0, 1));
        }
        ForkSpeed += (-300 * (Fork - target) - 21 * ForkSpeed) * Dt;
        Fork = Math.Clamp(Fork + ForkSpeed * Dt, -.06f, .17f);
    }

    /// <summary>Touch down on the far side. Returns the speed of the impact, or 0 while still in the air.</summary>
    public float Land(float story)
    {
        if (!Air || Course.Deck(X, story) is not { } deck || Y > deck || Y < deck - 1.4f) return 0;
        float hit = -Rise;
        Air = false;
        Y = deck;
        Rise = 0;
        Nose = 0;
        ForkSpeed = Min(4.2f, .34f * hit);
        return hit;
    }
}
