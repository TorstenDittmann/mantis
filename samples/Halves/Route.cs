using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override Replay<PlayerCommand> CommandReplay { get; } = Route();

    /// <summary>Swings of the recorded run: the tick at which one starts, and its ends on the plane of <see cref="Course.Ray"/> in thousandths.</summary>
    private static readonly (int Tick, int X, int Y, int ToX, int ToY)[] Swings =
    [
        (113, -160, 127, 160, 239), (147, -50, 302, 50, -38), (275, -21, 115, -312, 290), (397, 41, 71, 293, 298),
        (532, 255, 198, -254, 196), (699, -108, 292, 218, 195), (851, 385, 225, -370, 211), (872, -9, 33, 91, -307),
        (1012, -350, 133, -46, 285), (1080, 345, 127, 41, 279), (1244, -485, 179, 495, 185), (1441, 284, 221, -279, 242),
        (1624, -456, 207, 465, 198), (2077, -603, -118, -366, -12), (2211, -268, 38, -55, -111), (2370, 60, -169, 263, -7),
        (2515, 371, 147, 599, 22), (2664, -620, -100, 620, -60), (3114, -455, -117, 455, -93), (3165, 520, 210, -520, -210),
        (3263, -500, 300, 100, -120)
    ];

    private static Replay<PlayerCommand> Route()
    {
        const int cut = 5;
        List<ScheduledInput<PlayerCommand>> frames = [];
        foreach (var (tick, x, y, toX, toY) in Swings)
            for (int i = 0; i <= cut; i++)
            {
                double at = i / (double)cut;
                frames.Add(new(tick + i, new(LookX: (x + (toX - x) * at) / 1000, LookY: (y + (toY - y) * at) / 1000, AbsoluteLook: true,
                    Held: i < cut ? PlayerButtons.Fire : 0, Pressed: i == 0 ? PlayerButtons.Fire : 0, Released: i == cut ? PlayerButtons.Fire : 0)));
            }
        frames.Add(new(Total, default));
        return new(frames.ToArray());
    }

    private const int Total = 3752;
}
