using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

/// <summary>Development tools only. No sockets, process-global session, or game host dependency.</summary>
internal static class AgentServer
{
    private const string CurrentVersion = "2025-11-25";

    // Clients show this to the model before it calls a tool.
    private const string Instructions = """
        Tools for a game made with Mantis, a C# engine for 3D and 2D games.
        Look things up before you write them: docs with search finds the guide or example for a system, and docs with topic making-games says how to get from an idea to a game that is worth playing. The name of a class, such as CharacterCapsule, gives its members.
        After an edit call run with verify and expectComplete, then capture with includeImage and look at the picture. Name what is worst in it, fix that and look again.
        To try something as a player would, call play with steps such as {"walkTo":"door"} and {"press":["interact"]}. It returns the state, what happened and a picture, goes on from there with runId, and saves the way as the game's replay with saveAs.
        After each larger change call playtest, which plays the whole replay, lets players try who know only the goal that the game shows in CurrentGoal, lists faults and returns a sheet of pictures.
        Read AGENTS.md in the project for its rules.
        """;

    internal static int Serve(TextReader input, TextWriter output, TextWriter error, string workspace)
    {
        var tools = new AgentTools(Path.GetFullPath(workspace));
        string? version = null;
        var writeLock = new object();
        using var inbox = new ProjectInbox();
        while (input.ReadLine() is { } line)
        {
            try
            {
                var request = JsonNode.Parse(line, documentOptions: new() { AllowDuplicateProperties = false });
                // A client asks for a sign of life while a tool runs, which can take minutes. Answer at once.
                if (request is JsonObject { } message && Text(message["method"]) == "ping") Dispatch(request, default);
                else inbox.Submit(request, Dispatch, WriteError);
            }
            // Escaped strings are decoded lazily. An invalid surrogate can fail
            // while reading a field after the document itself parsed.
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                WriteError(null, -32700, "Parse error");
            }
        }
        return 0;

        void Dispatch(JsonNode? message, CancellationToken token)
        {
            try { Handle(message, token); }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                WriteError(null, -32700, "Parse error");
            }
        }

        void Handle(JsonNode? message, CancellationToken token)
        {
            if (message is not JsonObject request ||
                Text(request["jsonrpc"]) != "2.0" || Text(request["method"]) is not string method)
            {
                WriteError(null, -32600, "Invalid Request");
                return;
            }
            // Notifications (including notifications/initialized) never get a reply.
            if (!request.TryGetPropertyValue("id", out var id))
                return;
            if (id is not JsonValue value || (Text(value) is null && !value.TryGetValue<long>(out _)))
            {
                WriteError(null, -32600, "Expected a string or integer request ID");
                return;
            }
            if (request["params"] is not (null or JsonObject))
            {
                WriteError(id, -32602, "Expected an object for params");
                return;
            }

            var parameters = request["params"] as JsonObject;
            switch (method)
            {
                case "ping":
                    Reply(id, new { });
                    break;
                case "initialize":
                    if (Text(parameters?["protocolVersion"]) is not string requested)
                    {
                        WriteError(id, -32602, "Missing protocolVersion");
                        break;
                    }
                    version = requested is "2024-11-05" or "2025-03-26" or "2025-06-18"
                        ? requested : CurrentVersion;
                    Reply(id, new
                    {
                        protocolVersion = version,
                        capabilities = new { tools = new { } },
                        serverInfo = new { name = "mantis", version = Command.PackageVersion },
                        instructions = Instructions
                    });
                    break;
                case "tools/list" or "tools/call" when version is null:
                    WriteError(id, -32002, "Initialize Mantis first");
                    break;
                case "tools/list":
                    Reply(id, new { tools = tools.Descriptions });
                    break;
                case "tools/call":
                    if (Text(parameters?["name"]) is not string name || !tools.HasTool(name)
                        || parameters!["arguments"] is not (null or JsonObject))
                    {
                        WriteError(id, -32602, "Expected a known tool name and object arguments");
                        break;
                    }
                    try
                    {
                        var args = parameters["arguments"] as JsonObject ?? [];
                        var (data, isError) = tools.Call(name, args, token);
                        token.ThrowIfCancellationRequested();
                        var content = new List<object> { new { type = "text", text = data.ToJsonString() } };
                        if (!isError && (name == "capture" && args["includeImage"]?.GetValue<bool>() == true || name == "play" && data["captureId"] != null))
                        {
                            string png = tools.CaptureImage(data["captureId"]!.GetValue<string>());
                            content.Add(new { type = "image", mimeType = "image/png", data = png });
                        }
                        if (name == "playtest" && (string?)data["sheet"] is { } sheet)
                            content.Add(new { type = "image", mimeType = "image/png", data = Convert.ToBase64String(File.ReadAllBytes(sheet)) });
                        if (version is "2024-11-05" or "2025-03-26" || isError)
                            Reply(id, new { content, isError });
                        else
                            Reply(id, new { content, isError, structuredContent = data });
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                    catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                        or JsonException or InvalidOperationException)
                    {
                        Reply(id, new { content = new[] { new { type = "text", text = ex.Message } }, isError = true });
                    }
                    catch (Exception ex)
                    {
                        error.WriteLine($"Mantis tool {name} failed: {ex}");
                        WriteError(id, -32603, "Internal error");
                    }
                    break;
                default:
                    WriteError(id, -32601, "Method not found");
                    break;
            }
        }
        static string? Text(JsonNode? node) =>
            node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;

        void Reply(JsonNode id, object result) => Send(new { jsonrpc = "2.0", id, result });

        void WriteError(JsonNode? id, int code, string message) =>
            Send(new { jsonrpc = "2.0", id, error = new { code, message } });

        void Send(object packet)
        {
            lock (writeLock)
            {
                output.WriteLine(JsonSerializer.Serialize(packet));
                output.Flush();
            }
        }
    }
}
