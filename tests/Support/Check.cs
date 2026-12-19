using System.Runtime.CompilerServices;

namespace Mantis.TestSupport;

public sealed class CheckFailed(string message) : Exception(message);

/// <summary>Assertions that report the failed expression, like Python's assert.</summary>
public static class Check
{
    public static void That(bool condition, object? detail = null, [CallerArgumentExpression(nameof(condition))] string expression = "")
    {
        if (!condition)
            throw new CheckFailed(detail is null ? expression : $"{expression}: {detail}");
    }

    public static void Equal<T>(T expected, T actual, [CallerArgumentExpression(nameof(actual))] string expression = "")
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new CheckFailed($"{expression} was {actual}, expected {expected}");
    }

    /// <summary>Compare JSON by value with an expected JSON literal.</summary>
    public static void Json(string expected, System.Text.Json.Nodes.JsonNode? actual, [CallerArgumentExpression(nameof(actual))] string expression = "")
    {
        if (!System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(expected), actual))
            throw new CheckFailed($"{expression} was {actual?.ToJsonString()}, expected {expected}");
    }

    public static void Close(double expected, double actual, double tolerance, [CallerArgumentExpression(nameof(actual))] string expression = "")
    {
        if (!(Math.Abs(expected - actual) <= tolerance))
            throw new CheckFailed($"{expression} was {actual}, expected {expected} ± {tolerance}");
    }

    /// <summary>Run a script body, print a failed check without a stack trace, and return the exit code.</summary>
    public static async Task<int> Run(Func<Task> body)
    {
        try
        {
            await body();
            return 0;
        }
        catch (CheckFailed e)
        {
            Console.Error.WriteLine($"Check failed: {e.Message}");
            return 1;
        }
    }
}
