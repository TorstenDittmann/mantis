using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Mantis.Transport;
using Xunit;

namespace Mantis.Tests;

public sealed class CheaterTests
{
    private struct Duel
    {
        public Vector2 At;
        public float Aim;
        public int Wait, DashWait, Shots, Opened, Ended;
    }

    private sealed class DuelCodec(bool strict) : IStateCodec<Duel>
    {
        public int Write(Duel state, Span<byte> target)
        {
            int at = 0;
            foreach (float value in (ReadOnlySpan<float>)[state.At.X, state.At.Y, state.Aim]) { BinaryPrimitives.WriteSingleLittleEndian(target[at..], value); at += 4; }
            foreach (int value in (ReadOnlySpan<int>)[state.Wait, state.DashWait, state.Shots, state.Opened, state.Ended]) { BinaryPrimitives.WriteInt32LittleEndian(target[at..], value); at += 4; }
            return at;
        }

        public bool TryRead(ReadOnlySpan<byte> payload, out Duel state)
        {
            state = new() { Aim = BinaryPrimitives.ReadSingleLittleEndian(payload[8..]) };
            return !strict || MathF.Abs(state.Aim) <= 100;
        }
    }

    // One walker with a gun, a dash and a lever ten meters ahead. Each hole in the rules is one switch.
    private class Arena(string hole) : OnlineGame<Duel>
    {
        private static readonly TransportPolicy Terms = new(Guid.Parse("6f0c0000-0000-4000-8000-000000000001"), MaxStateBytes: 64);
        private static readonly float[] Recoil = new float[8];
        private static readonly Vector2 Lever = new(0, 10);

        public override string Title => "Duel";
        public override int Slots => 2;
        public override TransportPolicy Policy => Terms;
        public override IStateCodec<Duel> Codec { get; } = new DuelCodec(hole == "codec");
        public override Duel Start(int seed) => default;
        public override bool Finished(in Duel state) => state.Ended != 0;

        // Walk to the lever, shoot and dash on the way, and pull it.
        public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 400).Select(t => new ScheduledInput<PlayerCommand>(t, new(
            MoveY: t < 190 ? 1 : 0, LookX: .01, Held: t % 40 < 10 ? PlayerButtons.Fire : 0,
            Pressed: t == 200 ? PlayerButtons.Interact : t == 100 ? PlayerButtons.Sprint : t % 40 == 0 ? PlayerButtons.Fire : 0)))]);

        public override Duel Rule(Duel s, int tick, ReadOnlySpan<PlayerCommand> inputs)
        {
            if (s.Ended != 0) return s;
            var c = inputs[0];
            var move = new Vector2((float)c.MoveX, (float)c.MoveY);
            if (hole == "nan" ? move != Vector2.Zero : move.LengthSquared() > 1) move /= move.Length();
            s.At += move * .05f;
            s.Aim = hole == "codec" ? s.Aim + (float)c.LookX : MathF.IEEERemainder(s.Aim + (float)c.LookX, MathF.Tau);
            if (hole == "crash") s.Aim += Recoil[(int)(Math.Abs(c.LookX) * 2)];
            if (s.Wait > 0) s.Wait--;
            if (s.DashWait > 0) s.DashWait--;
            // Hold the trigger or pull it: a shot each seventh tick.
            if (((c.Held | c.Pressed) & PlayerButtons.Fire) != 0 && (s.Wait == 0 || hole == "fire" && (c.Pressed & PlayerButtons.Fire) != 0)) (s.Shots, s.Wait) = (s.Shots + 1, 7);
            if ((c.Pressed & PlayerButtons.Sprint) != 0 && (s.DashWait == 0 || hole == "dash")) { s.At += new Vector2(0, .5f); s.DashWait = 40; }
            if ((c.Pressed & PlayerButtons.Interact) != 0 && s.Opened == 0 && (hole == "reach" || Vector2.Distance(s.At, Lever) < 2)) s.Opened = tick;
            if (tick == 400) s.Ended = tick;
            return s;
        }

        protected override void OnConfirmed(in Duel before, in Duel after)
        {
            if (after.Shots > before.Shots) Emit(new("shot", "hero"));
            if (after.Opened > before.Opened) Emit(new("opened", "lever"));
        }

        public override JsonObject State => new()
        {
            ["hero"] = new JsonObject { ["x"] = World.At.X, ["y"] = 0, ["z"] = World.At.Y, ["aim"] = World.Aim },
            ["rival"] = new JsonObject { ["x"] = 5, ["y"] = 0, ["z"] = 5 },
            ["lever"] = new JsonObject { ["x"] = Lever.X, ["y"] = 0, ["z"] = Lever.Y, ["open"] = World.Opened != 0 }
        };

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new() { Lighting = new() };
    }

    // The same rules in a game without a server.
    private sealed class Alone : CommandGame
    {
        private int _shots;
        public override string Title => "Alone";
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(300, default)]);
        public override bool IsComplete => Tick >= 300;
        public override JsonObject State => new() { ["hero"] = new JsonObject { ["x"] = 0, ["z"] = 0, ["shots"] = _shots } };
        protected override void OnReset() => _shots = 0;
        protected override void OnCommand(PlayerCommand c) { if ((c.Pressed & PlayerButtons.Fire) != 0) { _shots++; Emit(new("shot", "hero")); } }
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new() { Lighting = new() };
    }

    private static JsonObject Play(CommandGame game, params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(0, PlaytestCommand.Run(["--pictures", "2", "--players", "0", .. options], game, output));
        return JsonNode.Parse(output.ToString())!.AsObject();
    }

    private static JsonNode[] Found(JsonObject report) => [.. report["faults"]!.AsArray().Where(f => ((string)f!["code"]!).StartsWith("cheater")).Select(f => f!)];

    [Fact]
    public void RulesWithoutAHoleStaySilent()
    {
        var report = Play(new Arena(""));
        Assert.Empty(Found(report));
        var cheater = report["measurements"]!["cheater"]!;
        Assert.Equal("hero", (string?)cheater["player"]);
        Assert.Equal(400, (int)cheater["until"]!);
        Assert.DoesNotContain(report["skipped"]!.AsArray(), s => (string?)s!["part"] == "cheater");
    }

    [Theory]
    [InlineData("fire", "cheaterTooFast", "warning", "Fire on every tick")]
    [InlineData("dash", "cheaterTooFast", "warning", "Sprint on every tick")]
    [InlineData("reach", "cheaterReachesFar", "warning", "\"opened\" on \"lever\"")]
    [InlineData("nan", "cheaterBreaksState", "fault", "hero.x")]
    [InlineData("codec", "cheaterBreaksState", "fault", "refuses to read")]
    [InlineData("crash", "cheaterCrash", "fault", "IndexOutOfRangeException")]
    public void EachHoleIsNamedWithInputsThatShowIt(string hole, string code, string severity, string says)
    {
        string files = Directory.CreateTempSubdirectory("mantis-cheater-").FullName;
        try
        {
            var found = Assert.Single(Found(Play(new Arena(hole), "--files", files)));
            Assert.Equal((code, severity), ((string)found["code"]!, (string)found["severity"]!));
            Assert.Contains(says, (string)found["message"]!);
            // The saved inputs do it again.
            var data = RecordedPlay.Parse(File.ReadAllText((string)found["evidence"]!["file"]!));
            var game = new Arena(hole);
            var session = new GameSession(game, 0, commands: new([.. RecordedPlay.Entries(data, PlayerCommand.Parse)]));
            void All() { while (game.Tick < session.LastTick && session.Step()) { } }
            if (hole == "crash") { Assert.Throws<IndexOutOfRangeException>(All); return; }
            All();
            Assert.True(hole switch
            {
                "fire" => game.World.Shots >= 120,
                "dash" => game.World.At.Y > 50,
                "reach" => game.World is { Opened: > 0, At.Y: < 5 },
                "nan" => !float.IsFinite(game.World.At.X),
                _ => game.Unsendable != null
            });
        }
        finally { Directory.Delete(files, true); }
    }

    [Fact]
    public void OnlyGamesWithAServerAreTriedUnlessAsked()
    {
        Assert.Null(Play(new Alone())["measurements"]!["cheater"]);
        Assert.Contains("shot", (string)Assert.Single(Found(Play(new Alone(), "--cheater", "on")))["message"]!);
        Assert.Null(Play(new Arena("crash"), "--cheater", "off")["measurements"]!["cheater"]);
    }

    [Fact]
    public void ARunThatTakesTooLongSaysWhatIsMissing()
    {
        var game = new Arena("fire");
        var skipped = new JsonArray();
        Cheater.Run(game, new(game), 400, null, [], skipped, TimeSpan.Zero);
        Assert.Equal("cheater", (string?)Assert.Single(skipped)!["part"]);
    }
}
