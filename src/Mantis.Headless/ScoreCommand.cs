using System.Globalization;
using System.Text.Json.Nodes;
using Mantis.Game;
using Project = Mantis.Game.Game;

namespace Mantis.Headless;

/// <summary>
/// mantis score, and the whole program of an exported checker. Runs in a process of its own, which ends when the time is
/// up, even inside a tick that never does. Returns 0 for an accepted run and 1 for a refused one. See docs/high-scores.md.
/// </summary>
public static class ScoreCommand
{
    /// <summary>The program of an exported checker: one run from a file or standard input, one line of JSON as the answer.</summary>
    public static int MainFor(string[] args, Func<Project> create)
    {
        try
        {
            HostConsole.UseUtf8();
            var output = Console.Out;
            Console.SetOut(Console.Error);
            return Run(args is [] or ["--seed" or "--seconds" or "--max-ticks", ..] ? ["-", .. args] : args, create, output);
        }
        catch (Exception e)
        {
            GameRunner.Explain(e, null, Console.Error);
            return 2;
        }
    }

    internal static int Run(string[] args, Func<Project> create, TextWriter output)
    {
        string? file = null, save = null;
        var policy = new RunPolicy();
        var seen = new HashSet<string>();
        for (int i = 0; i < args.Length; i++)
        {
            string option = args[i];
            if (option == "-" || !option.StartsWith('-'))
            {
                file = file == null ? option : throw new ArgumentException("Check one run at a time.");
                continue;
            }
            if (!seen.Add(option)) throw new ArgumentException($"Repeated option '{option}'.");
            string Next() => ++i < args.Length ? args[i] : throw new ArgumentException($"Missing value for {option}.");
            switch (option)
            {
                case "--seed":
                    string seed = Next();
                    policy = policy with { Seed = seed == "any" ? null : int.TryParse(seed, CultureInfo.InvariantCulture, out int n) ? n
                        : throw new ArgumentException("--seed expects an integer or any.") };
                    break;
                case "--seconds":
                    policy = policy with { MaxTime = double.TryParse(Next(), CultureInfo.InvariantCulture, out double s) && s is > 0 and <= 3600
                        ? TimeSpan.FromSeconds(s) : throw new ArgumentException("--seconds expects a number up to 3600.") };
                    break;
                case "--max-ticks":
                    policy = policy with { MaxTicks = int.TryParse(Next(), CultureInfo.InvariantCulture, out int ticks) && ticks is > 0 and <= ScoredRun.MaxTicks
                        ? ticks : throw new ArgumentException($"--max-ticks expects an integer from 1 to {ScoredRun.MaxTicks}.") };
                    break;
                case "--save": save = Next(); break;
                default: throw new ArgumentException($"Unknown option '{option}'.");
            }
        }
        if (file != null && save != null) throw new ArgumentException("--save writes the run of the game's own replay, so it takes no run to check.");

        byte[]? data;
        if (file == null)
        {
            data = Own(create(), policy);
            if (save != null)
            {
                using var stream = new FileStream(save, FileMode.CreateNew, FileAccess.Write);
                stream.Write(data);
            }
        }
        else data = null;

        // Only one of the two answers: the check, or the clock.
        int answered = 0;
        int Answer(RunVerdict verdict)
        {
            if (Interlocked.Exchange(ref answered, 1) != 0) Thread.Sleep(Timeout.Infinite);
            output.WriteLine(verdict.ToJson().ToJsonString());
            output.Flush();
            return verdict.Accepted ? 0 : 1;
        }
        // Not a timer, because a game can keep every thread of the pool busy.
        new Thread(() =>
        {
            Thread.Sleep(policy.MaxTime);
            Environment.Exit(Answer(new(RunProblem.TooSlow, RunChecker.Slow(policy))));
        }) { IsBackground = true, Name = "Mantis checker limit" }.Start();
        if (file != null)
        {
            using var stream = file == "-" ? Console.OpenStandardInput() : File.OpenRead(file);
            data = ScoredRun.ReadAtMost(stream, policy);
            if (data == null) return Answer(new(RunProblem.TooLarge, ScoredRun.TooLarge(policy).Message));
        }
        return Answer(RunChecker.Check(create, data, policy));
    }

    // What a player with the inputs of the game's own replay would send.
    private static byte[] Own(Project game, RunPolicy policy)
    {
        if (game is not IScoredGame scored) throw new ArgumentException(RunChecker.NoScore(game));
        var session = new GameSession(game, policy.Seed ?? 0);
        session.ConfigureCheckpoints(maxCount: 0);
        session.KeepInputHistory();
        while (!scored.RunOver && game.Tick < Math.Min(session.LastTick, policy.MaxTicks) && session.Step()) { }
        if (!scored.RunOver) throw new ArgumentException($"The game's own replay ends at tick {game.Tick} before the run is over, so it has no final score.");
        return System.Text.Encoding.UTF8.GetBytes(session.CaptureRun()!.ToJson());
    }
}
