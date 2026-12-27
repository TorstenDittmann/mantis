using Mantis.Game;
using Mantis.Native;
using Mantis.Platform;
using Xunit;

namespace Mantis.Tests;

public class ActionMapTests
{
    private static ActionMap Map() => new(
        [new("move", ActionKind.Axis), new("look", ActionKind.Axis), new("fire"), new("slot"), new("next")],
        [
            new("KeyW", "move"), new("KeyS", "move", Scale: -1), new("PadLeftY", "move", Scale: -1),
            new("MouseX", "look", Scale: .5f), new("Mouse0", "fire"), new("PadRightTrigger", "fire"),
            new("Digit1", "slot", 1), new("Digit2", "slot", 2), new("WheelY", "next", Scale: -1)
        ]);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MenuLetsAFreshPressThroughEvenWhenTheOldButtonWasReleasedThisTick(bool tap)
    {
        var input = new ActionInput(Map());
        var raw = new ActionFrame(5);
        var top = new InputContext(5);
        var menu = new InputContext(5);
        var middle = new ActionFrame(5);
        var game = new ActionFrame(5);
        const int slot = 3;
        input.Set("Digit1", 1);
        menu.Filter(input.Sample(), game, [slot]);
        var state = menu.Save();

        // A second binding pressed during the old hold must not leak its payload.
        input.Set("Digit2", 1);
        input.Set("Digit1", 0);
        input.Set("Digit2", 0);
        input.Set("Digit1", 1);
        if (tap) input.Set("Digit1", 0);
        input.Sample(raw);
        top.Filter(raw, middle);
        menu.Restore(state);
        menu.Filter(middle, game);
        Assert.True(game.Pressed(slot));
        Assert.Equal(tap, game.Released(slot));
        Assert.Equal(!tap, game.Held(slot));
        Assert.Equal(new ActionTrigger(slot, 1), Assert.Single(game.Triggers));
        Assert.Equal([2, 1], raw.Triggers.Select(t => t.Payload));
        input.Sample(raw);
        menu.Filter(raw, game);
        Assert.Equal(!tap, game.Held(slot));
        Assert.False(game.Pressed(slot) || game.Released(slot));
        Assert.Empty(game.Triggers);
    }

    [Fact]
    public void WheelTapDoesNotUnblockAHeldBinding()
    {
        var input = new ActionInput(Map().Bind(new("WheelY", "slot", 9)));
        var menu = new InputContext(5);
        var game = new ActionFrame(5);
        input.Set("Digit1", 1);
        menu.Filter(input.Sample(), game, [3]);
        input.Add("WheelY", 1);
        menu.Filter(input.Sample(), game);
        Assert.False(game.Pressed(3) || game.Released(3) || game.Held(3));
        Assert.Empty(game.Triggers);

        input.Add("WheelY", 1);
        input.Set("Digit1", 0);
        input.Add("WheelY", 1);
        menu.Filter(input.Sample(), game);
        Assert.True(game.Pressed(3) && game.Released(3) && !game.Held(3));
        Assert.Equal(new ActionTrigger(3, 9), Assert.Single(game.Triggers));
    }

    [Fact]
    public void ANewTapAndHoldKeepBothEdgesAfterAMenuCloses()
    {
        var input = new ActionInput(Map());
        var menu = new InputContext(5);
        var game = new ActionFrame(5);
        input.Set("Digit1", 1);
        menu.Filter(input.Sample(), game, [3]);
        input.Set("Digit1", 0);
        input.Set("Digit2", 1);
        input.Set("Digit2", 0);
        input.Set("Digit1", 1);
        menu.Filter(input.Sample(), game);
        Assert.True(game.Pressed(3) && game.Released(3) && game.Held(3));
        Assert.Equal([2, 1], game.Triggers.Select(t => t.Payload));
    }

    [Fact]
    public void TapHoldCountsTicksHandlesFastTapsAndRestoresMidHold()
    {
        var input = new ActionInput(Map());
        int fire = input.Map.IndexOf("fire");
        var button = new TapHold(3);
        ButtonGesture Tick() => button.Advance(input.Sample(), fire);
        input.Set("Mouse0", 1);
        input.Set("Mouse0", 0);
        Assert.Equal(ButtonGesture.Tap, Tick());
        Assert.Equal(ButtonGesture.None, Tick());
        input.Set("Mouse0", 1);
        Assert.Equal(ButtonGesture.None, Tick());
        Assert.Equal(ButtonGesture.None, Tick());
        var saved = button;
        input.Set("Mouse0", 0);
        Assert.Equal(ButtonGesture.Tap, Tick());
        input.Set("Mouse0", 1);
        input.Sample();
        button = saved;
        Assert.Equal(ButtonGesture.HoldStarted, Tick());
        Assert.True(button.Holding);
        Assert.Equal(ButtonGesture.None, Tick());
        input.Set("Mouse0", 0);
        input.Set("Mouse0", 1);
        Assert.Equal(ButtonGesture.HoldReleased, Tick());
        Assert.Equal(1, button.HeldTicks);
        button.Reset();
        input.ReleaseAll();
        Assert.Equal(ButtonGesture.None, Tick());
        Assert.Throws<ArgumentOutOfRangeException>(() => new TapHold(0));
        Assert.Throws<InvalidOperationException>(() => default(TapHold).Advance(input.Sample(), fire));
    }

    [Fact]
    public void OneTickHoldCanReleaseAndRestartInOneFrame()
    {
        var input = new ActionInput(Map());
        var button = new TapHold(1);
        int fire = input.Map.IndexOf("fire");
        input.Set("Mouse0", 1);
        Assert.Equal(ButtonGesture.HoldStarted, button.Advance(input.Sample(), fire));
        input.Set("Mouse0", 0);
        input.Set("Mouse0", 1);
        Assert.Equal(ButtonGesture.HoldReleased | ButtonGesture.HoldStarted, button.Advance(input.Sample(), fire));
        Assert.True(button.Holding);
    }

    [Fact]
    public void RemappingRebuildsEachActionsBindingsInDeclarationOrder()
    {
        var input = new ActionInput(Map());
        input.Set("Mouse0", 1);
        input.Map = new ActionMap([new("x", ActionKind.Axis), new("go"), new("y", ActionKind.Axis)],
            [new("KeyA", "x", Scale: 1e8f), new("KeyB", "go"), new("KeyC", "x", Scale: -1e8f),
             new("KeyD", "x"), new("KeyD", "go"), new("MouseX", "x")]);
        var frame = new ActionFrame(3);
        foreach (var key in new[] { "KeyA", "KeyB", "KeyC", "KeyD" }) input.Set(key, 1);
        input.Add("MouseX", 3);
        input.Sample(frame);
        Assert.Equal(4, frame.Axis(0));
        Assert.True(frame.Pressed(1));
        Assert.Equal(0, frame.Axis(2));
        input.Set("KeyB", 0);
        input.Sample(frame);
        Assert.Equal(1, frame.Axis(0));
        Assert.True(frame.Held(1));
        Assert.False(frame.Released(1));
    }

    [Fact]
    public void RejectsInvalidMaps()
    {
        Assert.Throws<ArgumentException>(() => new ActionMap([new("a"), new("a")], []));
        Assert.Throws<ArgumentException>(() => new ActionMap([new("a")], [new("KeyW", "b")]));
        Assert.Throws<ArgumentException>(() => new ActionMap([new("a", ActionKind.Axis)], [new("KeyW", "a", 3)]));
        Assert.Throws<ArgumentException>(() => new ActionMap([new("a")], [new("KeyW", "a"), new("KeyW", "a")]));
        Assert.Throws<ArgumentException>(() => new ActionMap([new("a")], [new("key w", "a")]));
    }

    [Fact]
    public void RemapsMovesAndSwaps()
    {
        var map = Map();
        var moved = map.Remap("KeyW", "KeyI");
        Assert.Contains(moved.Bindings, b => b.Control == "KeyI" && b.Action == "move");
        Assert.DoesNotContain(moved.Bindings, b => b.Control == "KeyW");
        Assert.Throws<ArgumentException>(() => map.Remap("KeyW", "KeyS"));
        var swapped = map.Remap("Digit1", "Digit2", swap: true);
        Assert.Contains(swapped.Bindings, b => b.Control == "Digit2" && b.Payload == 1);
        Assert.Contains(swapped.Bindings, b => b.Control == "Digit1" && b.Payload == 2);
        Assert.Throws<ArgumentException>(() => map.Remap("Mouse0", "PadSouth"));
        Assert.DoesNotContain(map.Unbind("Mouse0").Bindings, b => b.Control == "Mouse0");
    }

    [Fact]
    public void SavesAndRestoresBindings()
    {
        var map = Map().Remap("KeyW", "KeyI");
        var restored = ActionMap.Parse(map.ToJson(), Map());
        Assert.Equal(map.Bindings, restored.Bindings);
        Assert.Throws<InvalidDataException>(() => ActionMap.Parse("""{"bindings":[{"control":"KeyW","action":"gone"}]}""", Map()));
        Assert.Throws<InvalidDataException>(() => ActionMap.Parse("[]", Map()));
        Assert.Throws<InvalidDataException>(() => ActionMap.Parse("{", Map()));
    }

    [Fact]
    public void ReportsTapsHoldsAndAxes()
    {
        var map = Map();
        var input = new ActionInput(map);
        int fire = map.IndexOf("fire"), move = map.IndexOf("move"), look = map.IndexOf("look");
        input.Set("Mouse0", 1);
        input.Set("Mouse0", 0);
        input.Set("KeyW", 1);
        input.Add("MouseX", 4);
        input.Add("MouseX", 6);
        var frame = input.Sample();
        Assert.True(frame.Pressed(fire) && frame.Released(fire) && !frame.Held(fire));
        Assert.Equal(1, frame.Axis(move));
        Assert.Equal(5, frame.Axis(look));

        frame = input.Sample();
        Assert.False(frame.Pressed(fire) || frame.Released(fire));
        Assert.Equal(1, frame.Axis(move));
        Assert.Equal(0, frame.Axis(look));

        input.Set("KeyS", 1);
        Assert.Equal(0, input.Sample().Axis(move));
        input.ReleaseAll();
        Assert.Equal(0, input.Sample().Axis(move));
    }

    [Fact]
    public void TriggersCountAsButtonsAndSticksHaveADeadZone()
    {
        var map = Map();
        var input = new ActionInput(map);
        int fire = map.IndexOf("fire"), move = map.IndexOf("move");
        input.Set("PadRightTrigger", .3f);
        Assert.False(input.Sample().Held(fire));
        input.Set("PadRightTrigger", .8f);
        var frame = input.Sample();
        Assert.True(frame.Held(fire) && frame.Pressed(fire));
        // Mouse and trigger hold the same action. Releasing one keeps it held.
        input.Set("Mouse0", 1);
        input.Set("PadRightTrigger", 0);
        frame = input.Sample();
        Assert.True(frame.Held(fire) && !frame.Released(fire));
        input.Set("PadLeftY", -.1f);
        Assert.Equal(0, input.Sample().Axis(move));
        input.Set("PadLeftY", -1);
        Assert.Equal(1, input.Sample().Axis(move));
        input.ReleasePads();
        Assert.Equal(0, input.Sample().Axis(move));
    }

    [Fact]
    public void DeliversPayloadsInOrder()
    {
        var map = Map();
        var input = new ActionInput(map);
        int slot = map.IndexOf("slot"), next = map.IndexOf("next");
        input.Set("Digit2", 1);
        input.Set("Digit1", 1);
        input.Set("Digit1", 1); // a held key reports once
        input.Add("WheelY", -1);
        input.Add("WheelY", 1); // the other direction is not bound
        var frame = input.Sample();
        Assert.Equal([new(slot, 2), new(slot, 1)], frame.Triggers);
        Assert.True(frame.Pressed(next) && frame.Released(next));
        Assert.Empty(input.Sample().Triggers);
        input.Set("Digit1", 0);
        input.Set("Digit1", 1);
        Assert.Equal([new(slot, 1)], input.Sample().Triggers);
    }

    [Fact]
    public void ReplacingTheMapReleasesEverything()
    {
        var input = new ActionInput(Map());
        input.Set("KeyW", 1);
        input.Map = Map().Remap("KeyW", "KeyI");
        var map = input.Map;
        Assert.Equal(0, input.Sample().Axis(map.IndexOf("move")));
        input.Set("KeyI", 1);
        Assert.Equal(1, input.Sample().Axis(map.IndexOf("move")));
    }

    [Fact]
    public void AKeyHeldThroughARemapWorksAgainAfterItIsPressedAgain()
    {
        // The player confirms a remap with a key that is bound itself, and lets go of it only after the change.
        var input = new ActionInput(Map());
        input.Set("Digit1", 1);
        input.Sample();
        input.Map = Map().Remap("KeyW", "KeyI");
        input.Set("Digit1", 1);
        Assert.Equal([new(input.Map.IndexOf("slot"), 1)], input.Sample().Triggers);
    }

    [Fact]
    public void NamesPlatformInputLikeTheBrowser()
    {
        Assert.Equal("KeyW", NativeControls.KeyName(Key.W));
        Assert.Equal("Digit1", NativeControls.KeyName(Key.Alpha1));
        Assert.Equal("Digit0", NativeControls.KeyName(Key.Alpha0));
        Assert.Equal("ShiftLeft", NativeControls.KeyName(Key.LShift));
        Assert.Equal("ArrowUp", NativeControls.KeyName(Key.Up));
        Assert.Equal("Backquote", NativeControls.KeyName(Key.Grave));
        Assert.Equal("F12", NativeControls.KeyName(Key.F12));
        Assert.Equal("Numpad7", NativeControls.KeyName(Key.Kp7));
        Assert.Equal("Mouse2", NativeControls.MouseName(MouseButton.Right));
        Assert.Equal("PadSouth", NativeControls.PadName(PadButton.South));

        var map = Map();
        var input = new ActionInput(map);
        Assert.True(input.Apply(Event.KeyDown(Key.W)));
        Assert.False(input.Apply(Event.KeyDown(Key.W, repeat: true)));
        input.Apply(Event.Motion(8, 0));
        input.Apply(new Event { Kind = EventKind.PadAxisMotion, PadAxis = PadAxis.RightTrigger, AxisValue = 32767 });
        var frame = input.Sample();
        Assert.Equal(1, frame.Axis(map.IndexOf("move")));
        Assert.Equal(4, frame.Axis(map.IndexOf("look")));
        Assert.True(frame.Held(map.IndexOf("fire")));
        input.Apply(Event.Of(EventKind.FocusLost));
        frame = input.Sample();
        Assert.True(frame.Released(map.IndexOf("fire")));
        Assert.Equal(0, frame.Axis(map.IndexOf("move")));
    }

    [Fact]
    public void ParsesLoopOptionsAndLeavesTheRest()
    {
        var options = LoopOptions.Parse(["--lockstep", "--frames", "30", "--map", "yard", "--capture", "a.png", "--profile"],
            out var rest, new LoopOptions { Title = "Yard" });
        Assert.True(options.Lockstep && options.Profile);
        Assert.Equal(30, options.Frames);
        Assert.Equal("a.png", options.CapturePath);
        Assert.Equal("Yard", options.Title);
        Assert.Equal(["--map", "yard"], rest);
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--capture", "a.png"], out _));
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--frames", "3", "--frames", "4"], out _));
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--reload", "a", "--watch-assets", "b"], out _));
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--reload-captures", "shots"], out _));
        Assert.Equal("shots", LoopOptions.Parse(["--reload", "signal.json", "--reload-captures", "shots"], out _).ReloadCaptures);
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--frames", "3", "--capture", "a.png", "--capture-frame", "3"], out _));
    }
}

public class LoopReloadTests
{
    [Fact]
    public void WatchedDirectoryReloadsOnceSettledAndReportsFailures()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-loop-watch-");
        var assembly = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(
            new System.Reflection.AssemblyName("LoopReloadProbe"), System.Reflection.Emit.AssemblyBuilderAccess.Run);
        try
        {
            string manifest = Path.Combine(dir.FullName, "manifest.json");
            File.WriteAllText(manifest, """{"materials":{"paint":"#ff0000"}}""");
            var original = Assets.LoadDirectory(dir.FullName);
            Assets.Replace(assembly, original);
            var reloader = new AssetReloader(new LoopOptions { WatchAssets = dir.FullName }, assembly);
            var clock = TimeSpan.Zero;
            AssetReloader.Loaded? Poll() => reloader.Poll(clock += TimeSpan.FromSeconds(1));
            Assert.Null(Poll());

            File.WriteAllText(manifest, """{"materials":{"paint":"#0000ff"}}""");
            File.SetLastWriteTimeUtc(manifest, DateTime.UtcNow.AddSeconds(5));
            Assert.Null(Poll()); // the change must hold still for one check
            var loaded = Poll();
            Assert.NotNull(loaded);
            Assert.Same(original, loaded.Previous);
            Assert.Equal(new System.Numerics.Vector4(0, 0, 1, 1), Assets.Load(assembly).Material("paint"));
            reloader.Accept(loaded);
            Assert.Null(Poll());

            File.WriteAllText(manifest, """{"meshes":{"crate":"missing.obj"}}""");
            File.SetLastWriteTimeUtc(manifest, DateTime.UtcNow.AddSeconds(10));
            Assert.Null(Poll());
            Assert.Null(Poll());
            Assert.Same(loaded.Assets, Assets.Load(assembly));
            Assert.Equal(["reloaded", "rejected"], reloader.Outcomes.Select(o => (string)o["event"]!));
        }
        finally { dir.Delete(recursive: true); }
    }
}
