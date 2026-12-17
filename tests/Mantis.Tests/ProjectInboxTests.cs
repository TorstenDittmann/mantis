using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class ProjectInboxTests
{
    private static JsonNode Request(string id) => JsonNode.Parse(
        $$"""{"jsonrpc":"2.0","id":{{id}},"method":"tools/call"}""")!;

    private static JsonNode Cancel(string id) => JsonNode.Parse(
        $$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{id}}} }""")!;

    [Fact]
    public void CancellingRunningAndQueuedCallsPreservesUnrelatedRequests()
    {
        var handled = new List<string>();
        using var started = new ManualResetEventSlim();
        using (var inbox = new ProjectInbox())
        {
            void Submit(JsonNode request) => inbox.Submit(request, (message, token) =>
            {
                string id = message!["id"]!.ToJsonString();
                handled.Add(id);
                if (id != "7") return;
                started.Set();
                Assert.True(token.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
                token.ThrowIfCancellationRequested();
            }, (_, _, reason) => Assert.Fail(reason));

            Submit(Request("7"));
            Assert.True(started.Wait(TimeSpan.FromSeconds(10)));
            Submit(Request("\"7\""));
            Submit(Request("8"));
            Submit(Cancel("8"));
            Submit(Cancel("999"));
            Submit(Cancel("7"));
            Submit(Request("9"));
        }
        Assert.Equal(["7", "\"7\"", "9"], handled);
    }

    [Fact]
    public void FailedAdmissionDoesNotBlockCancellation()
    {
        var errors = new List<int>();
        using var started = new ManualResetEventSlim();
        int handled = 0;
        using (var inbox = new ProjectInbox())
        {
            void Submit(JsonNode request) => inbox.Submit(request, (_, token) =>
            {
                if (++handled != 1) return;
                started.Set();
                Assert.True(token.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
            }, (_, code, _) => errors.Add(code));

            Submit(Request("0"));
            Assert.True(started.Wait(TimeSpan.FromSeconds(10)));
            Submit(Request("0"));
            for (int i = 1; i <= 65; i++) Submit(Request(i.ToString()));
            Submit(Cancel("0"));
        }
        Assert.Equal([-32600, -32001], errors);
        Assert.Equal(65, handled);
    }
}
