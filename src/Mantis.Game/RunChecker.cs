using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>What a checker lets in. The defaults fit a game that players start from its page or executable.</summary>
public sealed record RunPolicy
{
    /// <summary>
    /// The seed that a run must have. Hosts start games with 0. Null takes any, so a cheater can look for an easy one.
    /// </summary>
    public int? Seed { get; init; } = 0;
    /// <summary>The longest run in ticks, 60 per second. Choose the longest that makes sense in the game.</summary>
    public int MaxTicks { get; init; } = ScoredRun.MaxTicks;
    /// <summary>The largest run in bytes, both as sent and unpacked.</summary>
    public int MaxBytes { get; init; } = 32 * 1024 * 1024;
    /// <summary>
    /// How long one check may take. It is looked at between ticks, so a tick that never ends also needs a limit on the
    /// process, as mantis score and an exported checker have.
    /// </summary>
    public TimeSpan MaxTime { get; init; } = TimeSpan.FromSeconds(30);

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxTicks);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxTicks, ScoredRun.MaxTicks);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxBytes);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(MaxTime, TimeSpan.Zero);
    }
}

/// <summary>Why a run was refused.</summary>
public enum RunProblem
{
    None,
    /// <summary>More bytes than the policy allows.</summary>
    TooLarge,
    /// <summary>Damaged, made up or not a run.</summary>
    Invalid,
    OtherGame,
    /// <summary>Played with another version of the game, which a checker of that version has to look at.</summary>
    OtherVersion,
    WrongSeed,
    /// <summary>More ticks than the policy allows.</summary>
    TooLong,
    /// <summary>The check took longer than the policy allows.</summary>
    TooSlow,
    /// <summary>The game threw an exception.</summary>
    Crashed,
    /// <summary>The inputs stop before the run is over.</summary>
    NotOver,
    /// <summary>The game ended before the inputs do.</summary>
    GoesOn,
    /// <summary>The inputs give another score than the run claims.</summary>
    WrongScore
}

/// <summary>The result of a check. Store <see cref="Score"/>, never the score that came with the run.</summary>
/// <param name="Problem">None when the run is accepted.</param>
/// <param name="Message">The reason in words, for a log. It can quote the run, so treat it as text from a stranger.</param>
/// <param name="Score">What the inputs are worth. Null unless the run was played to its end.</param>
/// <param name="Claimed">The score that came with the run, once it could be read.</param>
/// <param name="Seed">The seed of the run, once it could be read.</param>
/// <param name="Ticks">The ticks that the checker played.</param>
/// <param name="Fingerprint">
/// A hash of the seed and inputs of an accepted run. Store it and refuse a second run with the same one, or anybody who
/// gets hold of a run can hand it in as their own.
/// </param>
public sealed record RunVerdict(RunProblem Problem, string? Message, long? Score = null, long? Claimed = null, int? Seed = null,
    int Ticks = 0, string? Fingerprint = null)
{
    public bool Accepted => Problem == RunProblem.None;

    public JsonObject ToJson() => new()
    {
        ["accepted"] = Accepted,
        ["problem"] = Accepted ? null : char.ToLowerInvariant(Problem.ToString()[0]) + Problem.ToString()[1..],
        ["message"] = Message, ["score"] = Score, ["claimed"] = Claimed, ["seed"] = Seed, ["ticks"] = Ticks, ["fingerprint"] = Fingerprint
    };
}

/// <summary>Plays the inputs of a run that a stranger sent and accepts only the score that the game gives for them.</summary>
public static class RunChecker
{
    /// <summary>
    /// Check one run, as JSON or compressed. Never throws for what is in the run. Each check uses a new game, so several
    /// can go on at once if the game keeps no state in static fields.
    /// </summary>
    public static RunVerdict Check(Func<Game> create, ReadOnlyMemory<byte> data, RunPolicy? policy = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(create);
        policy ??= new();
        policy.Validate();
        long start = Stopwatch.GetTimestamp();
        var game = create();
        if (game is not IScoredGame scored) throw new ArgumentException(NoScore(game), nameof(create));
        ScoredRun run;
        try { run = ScoredRun.Parse(data, game, policy); }
        catch (RefusedRun e) { return new(e.Problem, e.Message); }
        // No code of the game has run yet, so whatever went wrong lies in the data.
        catch (Exception e) when (e is not OutOfMemoryException) { return new(RunProblem.Invalid, Short(e.Message)); }

        RunVerdict Refuse(RunProblem problem, string message) => new(problem, message, null, run.Score, run.Seed, game.Tick);
        if (run.Settings != null)
            try { scored.UseRunSettings(run.Settings); }
            catch (Exception e) when (e is not OutOfMemoryException) { return Refuse(RunProblem.Invalid, Short("Settings: " + e.Message)); }
        try
        {
            game.Seed = run.Seed;
            game.Reset();
            int next = 0;
            while (game.Tick < run.Ticks)
            {
                token.ThrowIfCancellationRequested();
                if (Stopwatch.GetElapsedTime(start) > policy.MaxTime) return Refuse(RunProblem.TooSlow, Slow(policy));
                if (game.IsComplete) return Refuse(RunProblem.GoesOn, $"The game ends at tick {game.Tick}, but the run has {run.Ticks}.");
                int tick = game.Tick + 1;
                if (run.Party is { } party)
                {
                    var command = next < party.Length && party[next].Tick == tick ? party[next++].Input : default;
                    try { command = ((PartyGame)game).Normalize(command); }
                    catch (InvalidDataException e) { return Refuse(RunProblem.Invalid, Short(e.Message)); }
                    ((PartyGame)game).StepValidated(command);
                }
                else if (run.Commands is { } commands)
                    ((CommandGame)game).StepValidated(next < commands.Length && commands[next].Tick == tick ? commands[next++].Input : default);
                else game.Step(next < run.Inputs!.Length && run.Inputs[next].Tick == tick ? run.Inputs[next++].Input : GameInput.None);
            }
            if (!scored.RunOver) return Refuse(RunProblem.NotOver, $"The run is not over at tick {game.Tick}.");
            long score = scored.Score;
            return score == run.Score
                ? new(RunProblem.None, null, score, run.Score, run.Seed, game.Tick, run.Fingerprint())
                : Refuse(RunProblem.WrongScore, $"The inputs give {score} points, not {run.Score}.") with { Score = score };
        }
        catch (Exception e) when (e is not OutOfMemoryException && !(e is OperationCanceledException && token.IsCancellationRequested))
        {
            return Refuse(RunProblem.Crashed, Short($"{e.GetType().Name} at tick {game.Tick}: {e.Message}"));
        }
    }

    internal static string NoScore(Game game) => $"{game.Title} has no score to check. Implement IScoredGame, see docs/high-scores.md.";
    internal static string Slow(RunPolicy policy) => FormattableString.Invariant($"The check took longer than {policy.MaxTime.TotalSeconds:0.###} seconds.");

    private static string Short(string text)
    {
        text = string.Concat(text.Select(c => char.IsControl(c) || char.IsSurrogate(c) ? ' ' : c));
        return text.Length <= 200 ? text : text[..200];
    }
}
