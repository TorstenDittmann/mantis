using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded expedition: up the ridge, up the cliff, through the sunrise and on to the flag. It holds the input that a
/// player would give and nothing else, so the game still has to find every foothold.
/// </summary>
internal static class Route
{
    private static readonly List<ScheduledInput<PlayerCommand>> Inputs = [];

    public static Replay<PlayerCommand> Record()
    {
        lock (Inputs)
        {
            if (Inputs.Count == 0) Play();
            return new([.. Inputs]);
        }
    }

    private static double _yaw, _pitch, _x, _z, _pace;

    private static void Play()
    {
        (_yaw, _pitch, _x, _z, _pace) = (-.25, .02, Peak.Start.X, Peak.Start.Y, 0);
        Wait(100, -.25, .02);
        // Up the ridge, with a glance at the mountains on both sides and at the cliff.
        Go(Peak.Way[1], 1.4, .10, .02);
        Go(Peak.Way[2], 2.6, .75, .00);
        Go(Peak.Way[3], 1.5, -.55, .02);
        Go(Peak.Way[4], 1.5, .10, .16);
        Go(Peak.Way[5], 1.4, .02, .30);
        Go(new(.45f, 2.0f), 1.2, 0, .32);
        // The climb. The camera comes round to the side of the sun.
        Stick(180, 0, 1, -.55, .30);
        Stick(300, .15, 1, -.95, .10);
        Stick(110, 1, .35, -.6, .12);
        Stick(220, -.1, 1, .55, .05);
        Stick(130, -.9, .5, .85, -.10);
        Stick(230, .05, 1, .45, -.25);
        Wait(130, .3, -.05);
        // From the edge to the outlook.
        (_x, _z) = (.37, -.98);
        Go(Peak.Outlook, 1.3, 1.62, -.04, absolute: true);
        Wait(760, 1.62, -.03);
        Go(new(2.4f, -16), 1.4, .1, 0);
        Go(new(Peak.Cairn.X - 1.1f, Peak.Cairn.Y + 2.0f), 1.4, .25, .08);
        Go(new(Peak.Cairn.X - 1.15f, Peak.Cairn.Y + 1.0f), 1, .55, .10);
        Wait(50, .55, .14);
        Stick(440, 0, 1, .75, .22);
        Wait(400, 1.15, .16);
    }

    private static double Ease(double t) => t * t * (3 - 2 * t);
    private static double Wrap(double a) => a - Math.Tau * Math.Floor((a + Math.PI) / Math.Tau);

    private static void Add(double moveX, double moveY, PlayerButtons held = 0) =>
        Inputs.Add(new(Inputs.Count + 1, new(Math.Round(moveX, 3), Math.Round(moveY, 3), Math.Round(_yaw, 4), Math.Round(_pitch, 4), 0, held, 0, 0, AbsoluteLook: true)));

    private static void Wait(int ticks, double yaw, double pitch) => Stick(ticks, 0, 0, yaw, pitch);

    private static void Stick(int ticks, double x, double y, double yaw, double pitch)
    {
        double from = _yaw, tilt = _pitch;
        for (int i = 1; i <= ticks; i++)
        {
            double t = Ease(i / (double)ticks);
            (_yaw, _pitch) = (from + (yaw - from) * t, tilt + (pitch - tilt) * t);
            Add(x, y);
        }
        _pace = 0;
    }

    /// <param name="yaw">Camera heading against the way at the end of the leg, or in the world when absolute.</param>
    private static void Go(Vector2 to, double speed, double yaw, double pitch, bool absolute = false)
    {
        double whole = Math.Max(.01, Math.Sqrt(Sq(to.X - _x) + Sq(to.Y - _z))), from = _yaw, tilt = _pitch;
        bool run = speed > Climber.WalkSpeed + .01;
        for (int i = 0; i < 4000; i++)
        {
            double dx = to.X - _x, dz = to.Y - _z, left = Math.Sqrt(dx * dx + dz * dz);
            if (left < .12) break;
            double heading = Math.Atan2(dx, -dz), t = Ease(Math.Clamp(1 - left / whole, 0, 1)), goal = absolute ? yaw : heading + yaw;
            double want = from + Wrap(goal - from) * t;
            _yaw += Math.Clamp(Wrap(want - _yaw), -.03, .03);
            _pitch = tilt + (pitch - tilt) * t;
            _pace += Math.Clamp(speed - _pace, -.05, .05);
            double push = Math.Round(_pace, 2) / (run ? Climber.RunSpeed : Climber.WalkSpeed), turn = heading - _yaw;
            Add(Math.Sin(turn) * push, Math.Cos(turn) * push, run ? PlayerButtons.Sprint : 0);
            double slow = 1 - .18 * Peak.Snow((float)_x, (float)_z);
            _x += Math.Sin(heading) * _pace * slow / 60;
            _z -= Math.Cos(heading) * _pace * slow / 60;
        }
        static double Sq(double v) => v * v;
    }
}
