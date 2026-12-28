#!/usr/bin/env dotnet
// Measure the driver's hands at 60 Hz with alternating digital inputs.
// Usage: dotnet run -c Release benchmarks/redline-wheel.cs
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../samples/Redline/*.cs
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public static void Main()
    {
        foreach (bool casual in new[] { false, true })
        foreach (float speed in new[] { 8f, 18f })
        {
            var game = new ProjectGame();
            game.Reset();
            game.countdown = 0;
            game.car.Casual = casual;
            game.car.Speed = speed;
            game.car.Course = game.car.Heading = Atan(game.car.Slope(0));
            float prior = 0, peak = 0, step = 0, travel = 0;
            const int hold = 8; // Four corrections and a 0.6 s hands-off interval.
            for (int i = 0; i < hold * 4 + 36; i++)
            {
                int key = i >= hold * 4 ? 0 : (i / hold % 2 == 0 ? 1 : -1);
                game.StepCommand(new(MoveX: key, MoveY: .4));
                float angle = game.wheelTurn * (180 / PI);
                float delta = Abs(angle - prior);
                prior = angle;
                step = Max(step, delta);
                peak = Max(peak, Abs(angle));
                travel += delta;
            }
            Console.WriteLine($"{(casual ? "Casual" : "Simulation")} {speed} m/s, peak {peak:F1}°, step {step:F1}°, travel {travel:F1}°, rest {prior:F2}°, {game.car.Crashes} hits.");
            if (peak < 5 || peak > 65 || step > 3.16f || Abs(prior) > .05f || game.car.Crashes != 0)
                throw new InvalidOperationException("Excessive travel, missing steering, collision or failure to centre.");
            game.StepCommand(new(MoveX: -1));
            game.StepCommand(new(Pressed: PlayerButtons.Reload));
            if (game.previousWheelTurn != 0 || game.wheelTurn != 0)
                throw new InvalidOperationException("Recovery left a turn in the steering wheel.");
        }
    }
}
