using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Mantis.Core;

/// <summary>A side of a cell, seen from above with Z toward you: north is -Z, east +X, south +Z and west -X.</summary>
public enum LevelSide : byte { North, East, South, West, Up, Down }

/// <summary>
/// A demand of the game on a finished level. A level that breaks it is thrown away and the generator tries again. The
/// answer may depend on the level only, not on the clock or the game's state, or a seed stops giving the same level.
/// </summary>
/// <param name="Name">Names the rule in a <see cref="LevelReport"/>.</param>
public sealed record LevelRule<T>(string Name, Func<T, bool> Holds);

/// <summary>Why attempts at a level failed.</summary>
/// <param name="Rule">A rule of the game, or what the generator could not do, such as "rooms" or "keys".</param>
/// <param name="Count">How often.</param>
/// <param name="Detail">What happened, in words. For the case that happened most often if there were several.</param>
public sealed record LevelFailure(string Rule, int Count, string Detail);

/// <summary>What a generator tried, for a designer who has to change the rules.</summary>
public sealed class LevelReport
{
    internal LevelReport(int attempts, bool impossible, LevelFailure[] failures) => (Attempts, Impossible, Failures) = (attempts, impossible, failures);

    /// <summary>How many levels were started, with the one that succeeded.</summary>
    public int Attempts { get; }
    /// <summary>No seed can ever succeed. False means only that every attempt failed.</summary>
    public bool Impossible { get; }
    /// <summary>The most frequent first. A level that came out after some attempts lists here what was wrong with the others.</summary>
    public IReadOnlyList<LevelFailure> Failures { get; }

    public override string ToString()
    {
        var text = new StringBuilder(Impossible ? "No level can follow these rules." : $"{Attempts} attempts.");
        foreach (var failure in Failures) text.Append($"\n{failure.Rule} ({failure.Count}x): {failure.Detail}");
        return text.ToString();
    }
}

/// <summary>No level followed the rules. The message is the whole <see cref="Report"/>.</summary>
public sealed class LevelException(LevelReport report) : Exception(report.ToString())
{
    public LevelReport Report { get; } = report;
}

/// <summary>Collects failures while a generator tries again and again.</summary>
internal sealed class LevelLog
{
    private readonly List<(string Rule, List<(string Detail, int Count)> Details)> _rules = [];

    public bool Impossible { get; set; }

    public void Fail(string rule, string detail, int count = 1)
    {
        if (!_rules.Exists(r => r.Rule == rule)) _rules.Add((rule, []));
        var details = _rules.Find(r => r.Rule == rule).Details;
        int same = details.FindIndex(d => d.Detail == detail);
        if (same >= 0) details[same] = (detail, details[same].Count + count);
        else details.Add((detail, count));
    }

    private LevelReport Report(int attempts) => new(attempts, Impossible,
        [.. _rules.Select(r => new LevelFailure(r.Rule, r.Details.Sum(d => d.Count), r.Details.MaxBy(d => d.Count).Detail)).OrderByDescending(f => f.Count)]);

    /// <summary>Every attempt draws from a random number stream of its own, so a change to one leaves the others alone.</summary>
    public static bool Try<T>(int seed, int stream, int attempts, IReadOnlyList<LevelRule<T>> rules, Func<SeededRandom, LevelLog, T?> build,
        [NotNullWhen(true)] out T? level, out LevelReport report) where T : class
    {
        var log = new LevelLog();
        for (int i = 0; i < attempts; i++)
        {
            level = build(new SeededRandom(seed, stream + i), log);
            if (level is not null)
            {
                var broken = false;
                foreach (var rule in rules)
                {
                    if (rule.Holds(level)) continue;
                    log.Fail(rule.Name, "The rule does not hold.");
                    broken = true;
                }
                if (!broken)
                {
                    report = log.Report(i + 1);
                    return true;
                }
            }
            if (log.Impossible)
            {
                (level, report) = (null, log.Report(i + 1));
                return false;
            }
        }
        (level, report) = (null, log.Report(attempts));
        return false;
    }
}
