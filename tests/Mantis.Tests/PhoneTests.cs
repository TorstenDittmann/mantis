using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class PhoneTests
{
    [Fact]
    public void ExportsKnowTheirPhones()
    {
        var android = GameProject.ParseExport(["export", "android", "--out", "x"], null);
        Assert.Equal(("android", "embedded"), (android.Platform, android.Assets));
        Assert.Equal(["android-arm64"], android.Targets);
        Assert.Equal(["android-x64", "android-arm64"], GameProject.ParseExport(["export", "android", "--target", "android-x64, android-arm64", "--out", "x"], null).Targets);
        Assert.Equal(["ios-arm64"], GameProject.ParseExport(["export", "ios", "--out", "x"], null).Targets);
        Assert.Equal(["iossimulator-arm64"], GameProject.ParseExport(["export", "ios", "--out", "x", "--target", "iossimulator-arm64"], null).Targets);
        foreach (string[] wrong in new string[][]
        {
            ["export", "android"], ["export", "android", "--out", "x", "--target", "ios-arm64"], ["export", "android", "--out", "x", "--assets", "packs"],
            ["export", "android", "--out", "x", "--target", "android-x64,android-x64"], ["export", "ios", "--out", "x", "--target", "ios-arm64,iossimulator-arm64"],
            ["export", "ios", "--out", "x", "--archive"], ["export", "desktop", "--out", "x", "--target", "android-arm64"]
        })
            Assert.Throws<ArgumentException>(() => GameProject.ParseExport(wrong, null));
    }

    [Fact]
    public void AnAndroidAppGetsAnIdAndANumberThatOrdersItsVersions()
    {
        Assert.Equal("com.my_studio.game", Phones.AndroidId("com.my-studio.game"));
        Assert.Throws<ArgumentException>(() => Phones.AndroidId("game"));
        Assert.Throws<ArgumentException>(() => Phones.AndroidId("com.example.2048"));
        Assert.Equal(1_002_003, Phones.VersionCode("1.2.3-beta.4"));
        Assert.Equal(1, Phones.VersionCode("0.0.0"));
        Assert.True(Phones.VersionCode("1.10.0") > Phones.VersionCode("1.9.12"));
        Assert.Throws<ArgumentException>(() => Phones.VersionCode("1.2000.0"));
    }

    [Fact]
    public void AMissingToolIsNamed()
    {
        Assert.Contains("dotnet workload install android", Phones.Missing("android", "error NETSDK1147: the following workloads must be installed: android"));
        Assert.Contains("ANDROID_HOME", Phones.Missing("android", "error XA5300: The Android SDK directory could not be found."));
        Assert.Contains("version of Xcode", Phones.Missing("ios", "error : This version of .NET for iOS requires Xcode 27.3."));
        Assert.Null(Phones.Missing("android", "Game.cs(3,1): error CS1002: ; expected"));
    }

    [Fact]
    public void AThumbWalksAndAnotherLooksAround()
    {
        var touch = new TouchControls(new Hero());
        touch.Arrange(800, 400);
        touch.Down(1, .2, .7, 0);
        Assert.Empty(Take(touch));
        // 52 units are the whole way, and past 1.7 times that the thumb runs.
        touch.Move(1, .2, .7 - 60 / 400.0);
        Assert.Equal([("touch.PadLeftX", 0, 0), ("touch.PadLeftY", -1, 0), ("touch.Sprint", 0, 0)], Take(touch));
        touch.Down(2, .6, .3, 0);
        touch.Move(2, .61, .3);
        var (name, x, y) = Assert.Single(Take(touch));
        Assert.Equal(("touch.motion", 24, 0), (name, Math.Round(x), Math.Round(y)));
        touch.Move(1, .2, .7 - 100 / 400.0);
        Assert.Contains(("touch.Sprint", 1, 0), Take(touch));
        touch.Up(1);
        Assert.Equal([("touch.PadLeftX", 0, 0), ("touch.PadLeftY", 0, 0), ("touch.Sprint", 0, 0)], Take(touch));
        // A finger that came down before the last pause has nothing left to say.
        touch.Cancel();
        touch.Move(2, .9, .9);
        touch.Up(2);
        Assert.Empty(Take(touch));
    }

    [Fact]
    public void ButtonsKeepClearOfANotchAndHoldUntilTheLastFingerIsUp()
    {
        var game = new Hero();
        var touch = new TouchControls(game);
        touch.Arrange(800, 400, right: 40, bottom: 20);
        double x = (800 - 40 - 76) / 800.0, y = (400 - 20 - 72) / 400.0;
        touch.Down(1, x, y, 0);
        touch.Down(2, x, y, 0);
        touch.Up(1);
        Assert.Equal([("touch.Jump", 1, 0)], Take(touch));
        touch.Up(2);
        Assert.Equal([("touch.Jump", 0, 0)], Take(touch));
        // A game can offer other buttons at any time, here in a vehicle.
        game.Buttons = [new(PlayerButtons.Use) { Label = "Leave" }];
        touch.Arrange(800, 400, right: 40, bottom: 20);
        touch.Down(3, x, y, 0);
        Assert.Equal([("touch.Use", 1, 0)], Take(touch));
    }

    [Fact]
    public void TheControlsLieOverThePictureUntilAControllerTakesOver()
    {
        var touch = new TouchControls(new Hero());
        var scene = new Scene();
        int drawn = touch.AppendTo(scene);
        Assert.True(drawn > 0);
        Assert.Equal(drawn, scene.Batches.Count);
        touch.Visible = false;
        Assert.Equal(0, touch.AppendTo(scene));
        touch.Down(1, .5, .5, 0);
        Assert.True(touch.Visible);
    }

    private static List<(string, double, double)> Take(TouchControls touch)
    {
        var inputs = new List<(string, double, double)>();
        while (touch.TryTake(out var input)) inputs.Add((input.Name, Math.Round(input.X, 6) + 0.0, Math.Round(input.Y, 6) + 0.0));
        return inputs;
    }

    private sealed class Hero : CommandGame
    {
        public IReadOnlyList<TouchButton> Buttons { get; set; } = TouchButton.Default;
        public override IReadOnlyList<TouchButton> TouchButtons => Buttons;
        public override string Title => "Hero";
        public override bool IsComplete => false;
        public override JsonObject State => [];
        public override Replay<PlayerCommand> CommandReplay => new([default]);
        protected override void OnReset() { }
        protected override void OnCommand(PlayerCommand input) { }
        public override Scene Draw(bool is3D, float aspect, float viewYaw = 0, float blend = 1) => new();
    }
}
