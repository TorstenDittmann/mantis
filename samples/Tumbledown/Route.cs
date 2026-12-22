using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override Replay<PlayerCommand> CommandReplay { get; } = Route();

    // Gold in all eight levels. Angles count in the gun's own steps of 1/4096 radian. The gun starts each level level at
    // yaw 0 and pitch -410, and keeps its place on the rail.
    private static Replay<PlayerCommand> Route()
    {
        List<ScheduledInput<PlayerCommand>> frames = [];
        int tick = 0, yaw = 0, pitch = -410;
        void Send(PlayerCommand input) => frames.Add(new(++tick, input));
        void Slide(int ticks, int side)
        {
            for (int i = 0; i < ticks; i++) Send(new(MoveX: side));
            tick += 45;
        }
        void Shoot(int toYaw, int toPitch, int charge, bool swap = false)
        {
            const int turn = 40;
            if (swap) Send(new(Pressed: Interact));
            for (int i = 0; i < turn; i++) Send(new(LookX: (toYaw - yaw) * Grain / turn, LookY: (toPitch - pitch) * Grain / turn));
            (yaw, pitch) = (toYaw, toPitch);
            for (int i = 0; i < charge; i++) Send(new(Held: PlayerButtons.Fire, Pressed: i == 0 ? PlayerButtons.Fire : None));
            Send(new(Released: PlayerButtons.Fire));
        }
        void Next(int wait)
        {
            tick += wait;
            Send(new(Pressed: Jump));
            (yaw, pitch) = (0, -410);
            tick += 110;
        }

        tick = 110;
        Shoot(591, -70, 61);
        tick += 180;
        Shoot(-591, 236, 40);
        Next(330);
        Shoot(-1329, -363, 49);
        Next(500);
        Shoot(0, -147, 70);
        Next(330);
        Shoot(-1289, 537, 30);
        Next(400);
        Shoot(-848, -421, 59);
        Next(380);
        Shoot(0, 114, 32, swap: true);
        tick += 260;
        Shoot(0, -206, 70);
        Next(420);
        Shoot(-108, 521, 28);
        Next(480);
        Slide(80, 1);
        Shoot(-965, -686, 70);
        tick += 330;
        Shoot(-85, -335, 70, swap: true);
        tick += 700;
        Send(default);
        return new(frames.ToArray());
    }
}
