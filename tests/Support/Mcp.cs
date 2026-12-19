using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Mantis.TestSupport;

/// <summary>A line-delimited JSON-RPC session with <c>mantis mcp</c> over standard input and output.</summary>
public sealed class Mcp : IDisposable
{
    private readonly Process _server;
    private int _ids;

    private Mcp(Process server) => _server = server;

    /// <summary>
    /// Start the server for a project. The listed variables, and the MSBuild settings that <c>dotnet run</c> passes to
    /// scripts, are removed from its environment, and the environment overrides are applied after that.
    /// </summary>
    public static Mcp Start(string? project, string? workingDirectory = null, IEnumerable<string>? unset = null, string[]? cli = null,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        cli ??= ["dotnet", Repo.Cli];
        var start = new ProcessStartInfo(cli[0], [.. cli[1..], "mcp", .. project is null ? Array.Empty<string>() : ["--project", project]])
        {
            WorkingDirectory = workingDirectory ?? Repo.Root,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
        };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" }
            .Concat(unset ?? []))
            start.Environment.Remove(name);
        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
            start.Environment[key] = value;
        var server = Process.Start(start)!;
        server.StandardInput.AutoFlush = true;
        return new Mcp(server);
    }

    public Process Process => _server;

    /// <summary>Send a request with the next id and return its result.</summary>
    public JsonNode Request(string method, JsonObject parameters)
    {
        var id = ++_ids;
        Send(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = parameters });
        var line = _server.StandardOutput.ReadLine();
        Check.That(!string.IsNullOrEmpty(line), $"MCP closed during {method}");
        var reply = JsonNode.Parse(line!)!;
        Check.That((int?)reply["id"] == id && reply["result"] is not null, reply);
        return reply["result"]!;
    }

    public void Notify(string method, JsonObject parameters) =>
        Send(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method, ["params"] = parameters });

    /// <summary>Initialize the session as a named client.</summary>
    public JsonNode Initialize(string client, string version = "2025-06-18")
    {
        var hello = Request("initialize", new JsonObject
        {
            ["protocolVersion"] = version, ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = client, ["version"] = "1" },
        });
        Notify("notifications/initialized", []);
        return hello;
    }

    /// <summary>Call a tool that must succeed and return its structured result, parsed from the text content.</summary>
    public JsonNode Tool(string name, JsonObject? arguments = null)
    {
        var result = Call(name, arguments);
        Check.That(result["isError"] is null || !(bool)result["isError"]!, result);
        return JsonNode.Parse((string)result["content"]![0]!["text"]!)!;
    }

    /// <summary>Call a tool and return the raw result, including errors.</summary>
    public JsonNode Call(string name, JsonObject? arguments = null) =>
        Request("tools/call", new JsonObject { ["name"] = name, ["arguments"] = arguments ?? [] });

    private void Send(JsonObject packet) => _server.StandardInput.WriteLine(packet.ToJsonString());

    /// <summary>Close standard input and wait for a clean exit.</summary>
    public int Close(TimeSpan? timeout = null)
    {
        _server.StandardInput.Close();
        if (!_server.WaitForExit(timeout ?? TimeSpan.FromSeconds(30)))
        {
            _server.Kill(entireProcessTree: true);
            throw new TimeoutException("the MCP server did not exit");
        }
        return _server.ExitCode;
    }

    public void Dispose()
    {
        try
        {
            if (!_server.HasExited)
                _server.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
        _server.Dispose();
    }
}
