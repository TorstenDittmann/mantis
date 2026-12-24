using System.Numerics;

namespace MantisProject.Yokai;

/// <summary>The kappa on the turntable: "show:kappa", and "show:kappa-ACT" for each pose of <see cref="KappaPose"/>.</summary>
internal static class KappaShow
{
    /// <summary>What a line says when something happens for the first time.</summary>
    public static string Teach(string what) => what switch
    {
        "kappa-sumo" => "It stamps like a wrestler. After the stamp it comes, and no guard holds it. Step to the side. [step]", "kappa-swipe" => "A hand goes back. Turn it away, and its water spills. [guard]", "kappa-reach" => "One arm grows while the other shrinks. Cut it, or turn it away. [guard]",
        "kappa-leap" => "It leaps like a frog. Step aside when it comes down. [step]", "kappa-shell" => "That is the shell. It only laughs at that.", "kappa-full" => "With a full head it hardly feels the blade. What keeps the water in there?", _ => ""
    };
    public static void Add()
    {
        foreach (string act in (string[])["stand", "mind", "scratch", "stalk", "lurk", "sumo", "reach", "push", "swipe", "leap", "bow", "nod", "dip", "dry", "plead", "hurt", "shell", "swim", "eat", "peek", "dead"])
        {
            KappaMotion? motion = null; KappaShape? shape = null; int tick = 0;
            Show.Add(act == "stand" ? "kappa" : "kappa-" + act, canvas =>
            {
                motion ??= new(); shape ??= new(); int now = (int)(canvas.Time * 60); for (; tick <= now; tick++) { motion.Tick(default, new(0, 0, 1), act, tick % 300, new(0, 1.4f, 3), _ => 0); shape.Tick(motion.Now); shape.Pour(motion.Before, motion.Now, _ => 0); }
                shape.Draw(canvas.Scene, canvas.Eye, motion.Before, motion.Now, canvas.Blend);
            });
        }
    }
}
