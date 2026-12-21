using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override Replay<PlayerCommand> CommandReplay { get; } = Route();

    // Gold in two shots. An iron ball lights the kegs against the middle pier. Then a powder shell knocks over the last
    // pier, which has lost the arch that held it up on one side. Angles count in the gun's own steps of 1/4096 radian.
    private static Replay<PlayerCommand> Route()
    {
        List<ScheduledInput<PlayerCommand>> frames = [];
        int tick = 0;
        void Send(PlayerCommand input) => frames.Add(new(++tick, input));
        void Turn(int ticks, int yaw, int pitch)
        {
            for (int i = 0; i < ticks; i++) Send(new(LookX: yaw * Grain / ticks, LookY: pitch * Grain / ticks));
        }
        void Shoot(int ticks)
        {
            for (int i = 0; i < ticks; i++) Send(new(Held: PlayerButtons.Fire, Pressed: i == 0 ? PlayerButtons.Fire : None));
            Send(new(Released: PlayerButtons.Fire));
        }

        tick = 215;
        Turn(45, 0, -1334);
        Shoot(64);
        tick += 300;
        Send(new(Pressed: Reload));
        Turn(50, 1050, 531);
        Shoot(80);
        tick += 549;
        Send(default);
        return new(frames.ToArray());
    }
}
