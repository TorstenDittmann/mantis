using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public class TextInputQueueTests
{
    [Fact]
    public void CommittedTextAdvancesByScalarAndDoesNotInterpretPastedCommands()
    {
        var queue = new TextInputQueue();
        queue.Append("A\b\n\r\u001b\0\t\u2028\u2029🪶é");
        queue.Backspace();
        queue.Submit();
        foreach (var scalar in "A🪶é\b\n".EnumerateRunes())
        {
            var command = new PlayerCommand { Text = queue.Take() };
            Assert.Equal(scalar, command.Text);
            Assert.Equal(command, PlayerCommand.Parse(JsonNode.Parse(command.ToJson().ToJsonString())));
        }
        Assert.Equal(default, queue.Take());
        Assert.Equal("{}", new PlayerCommand().ToJson().ToJsonString());
    }

    [Fact]
    public void OverflowLeavesRoomForSubmitAndCancellationDiscardsAllQueuedText()
    {
        var queue = new TextInputQueue();
        queue.Append(new string('x', TextInputQueue.Capacity * 2));
        queue.Backspace();
        queue.Submit();
        for (int i = 1; i < TextInputQueue.Capacity; i++) Assert.Equal(new Rune('x'), queue.Take());
        Assert.Equal(new Rune('\n'), queue.Take());
        Assert.Equal(default, queue.Take());
        queue.Append("ab");
        queue.Submit();
        queue.Cancel();
        Assert.Equal(new Rune(27), queue.Take());
        Assert.Equal(default, queue.Take());
        queue.Append("discard");
        queue.Clear();
        Assert.Equal(default, queue.Take());
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("e\u0301")]
    [InlineData("🪶!")]
    [InlineData("\0")]
    [InlineData("\r")]
    [InlineData("\t")]
    [InlineData("\u007f")]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    public void ReplayRejectsInvalidOrMultipleScalars(string text) =>
        Assert.Throws<InvalidDataException>(() => PlayerCommand.Parse(new JsonObject { ["text"] = text }));

    [Fact]
    public void RejectIncompleteScalarAndNonStringValues()
    {
        var partial = new string((char)0xd800, 1);
        Assert.Throws<InvalidDataException>(() => PlayerCommand.Parse(new JsonObject { ["text"] = partial }));
        Assert.Throws<InvalidDataException>(() => PlayerCommand.Parse(new JsonObject { ["text"] = 42 }));
        Assert.Throws<InvalidDataException>(() => PlayerCommand.Parse(new JsonObject { ["text"] = null }));
    }

    [Fact]
    public void V1NetworkCommandsNeverSilentlyDropText()
    {
        var peer = new NetworkPeer(0, Guid.NewGuid());
        var input = new PlayerCommand(Pressed: PlayerButtons.Jump) { Text = new Rune('L') };
        var command = new NetworkCommand(peer, 1, input);
        var bytes = new byte[NetworkCommand.Size];
        Assert.Throws<InvalidDataException>(() => command.Write(bytes));
        Assert.All(bytes, b => Assert.Equal(0, b));
        var clean = command with { Input = input with { Text = default } };
        clean.Write(bytes);
        Assert.True(NetworkCommand.TryRead(bytes, out var roundTrip));
        Assert.Equal(clean, roundTrip);
    }
}
