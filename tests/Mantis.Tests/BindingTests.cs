using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class BindingTests
{
    private sealed class Pilot(CommandBindings bindings) : CommandGame
    {
        public override string Title => "Pilot";
        public override CommandBindings Bindings => bindings;
        public override string BindingId => "studio.pilot";
        public override bool IsComplete => Tick == 2;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([
            new(1, new(Pressed: PlayerButtons.Jump, MoveY: 1)), new(2, new(Released: PlayerButtons.Jump))
        ]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        private int _height;
        protected override void OnReset() => _height = 0;
        protected override void OnCommand(PlayerCommand command)
        {
            if (command.Pressed.HasFlag(PlayerButtons.Jump))
            {
                _height++;
                Emit(new("jump", "pilot"));
            }
        }
        public override JsonObject State => new() { ["pilot"] = new JsonObject { ["height"] = _height } };
    }

    [Fact]
    public void ProjectDefaultsSurviveEditingAndRecordedButtonsKeepTheirMeaning()
    {
        var authored = CommandBindings.Default.Remap("KeyW", "KeyI").Remap("PadSouth", "PadWest", swap: true);
        var custom = authored.Remap("Space", "KeyJ").Remap("PadLeftTrigger", "PadDPadLeft");
        var loaded = CommandBindings.Parse(custom.ToJson());
        Assert.Equal("Jump", authored.Map["Space"]);
        Assert.Equal("Forward", CommandBindings.Default.Map["KeyW"]);
        Assert.Equal("Forward", loaded.Map["KeyI"]);
        Assert.Equal("Jump", loaded.Map["KeyJ"]);
        Assert.Equal("Jump", loaded.Map["PadWest"]);
        Assert.Equal("Reload", loaded.Map["PadSouth"]);
        Assert.Equal("Aim", loaded.Map["PadDPadLeft"]);
        Assert.DoesNotContain("Space", loaded.Map.Keys);

        var previous = new GameSession(new Pilot(CommandBindings.Default), 0);
        var remapped = new GameSession(new Pilot(loaded), 0);
        for (int i = 0; i < 2; i++)
        {
            Assert.True(previous.Step());
            Assert.True(remapped.Step());
            Assert.True(JsonNode.DeepEquals(previous.Snapshot(), remapped.Snapshot()));
        }
        Assert.Equal(1, (int?)remapped.Game.State["pilot"]!["height"]);
    }

    [Theory]
    [InlineData("Space", "KeyF")]
    [InlineData("KeyP", "KeyI")]
    [InlineData("KeyW", "KeyM")]
    [InlineData("KeyW", "Escape")]
    [InlineData("KeyW", "PadDPadLeft")]
    [InlineData("PadSouth", "PadNorth")]
    [InlineData("PadSouth", "PadGuide")]
    public void ConflictsAndUnsupportedInputsAreRejected(string from, string to) =>
        Assert.Throws<ArgumentException>(() => CommandBindings.Default.Remap(from, to));

    [Fact]
    public void StoredMapsMustBeCompleteUnambiguousAndProjectScoped()
    {
        string data = CommandBindings.Default.ToJson();
        foreach (string bad in new[] { "{}", data.Replace("Forward", "Jump"), data.Replace("KeyW", "KeyP"),
                 data.Replace("KeyW", "KeyA"), data.Replace("KeyW", "PadDPadLeft"),
                 data.Replace("KeyW", "unknown"), new string(' ', CommandBindings.MaxLength + 1) })
            Assert.Throws<InvalidDataException>(() => CommandBindings.Parse(bad));
        Assert.NotEqual(CommandBindings.StorageKey("one"), CommandBindings.StorageKey("two"));
        Assert.DoesNotContain('/', CommandBindings.StorageKey("../outside"));
        Assert.Equal(CommandBindings.Codes.Count, CommandBindings.Codes.Distinct().Count());
    }
}
