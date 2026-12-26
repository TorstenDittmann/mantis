using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

/// <summary>Seeded random numbers, noise, easing, springs, slowed clocks and camera shake.</summary>
public sealed class GameFeelTests
{
    [Fact]
    public void TimersFireOnTheLastTickAndWaitThroughAStop()
    {
        var clock = new GameClock();
        var timer = new TickTimer(2);
        Assert.Equal(0, timer.Advance());
        clock.HitStop(2);
        for (int i = 0; i < 2; i++)
        {
            clock.Advance();
            Assert.Equal(0, timer.Advance(clock.Ticks));
            Assert.Equal(1, timer.Remaining);
        }
        clock.Advance();
        Assert.Equal(1, timer.Advance(clock.Ticks));
        Assert.False(timer.Active);
        Assert.Equal(0, timer.Advance(100));
        Assert.Equal(1, new TickTimer(2).Advance(100));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickTimer(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickTimer(2, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => timer.Advance(-1));
    }

    [Fact]
    public void RepeatingTimersCountEveryExpirationAcrossASaveAndFastForward()
    {
        var timer = new TickTimer(2, 5);
        Assert.Equal(3, timer.Advance(14));
        Assert.Equal(3, timer.Remaining);
        var saved = timer;
        int fired = 0;
        for (int i = 0; i < 123; i++) fired += timer.Advance();
        Assert.Equal(fired, saved.Advance(123));
        Assert.Equal(saved, timer);
        Assert.Equal(5, timer.Remaining);
        timer = default;
        Assert.Equal(0, timer.Advance(100));
        Assert.Equal(int.MaxValue, new TickTimer(1, 1).Advance(int.MaxValue));
    }

    private static int Draws(ReadOnlySpan<float> weights, int times, int index)
    {
        var dice = new SeededRandom(5);
        int count = 0;
        for (int i = 0; i < times; i++) if (dice.PickWeighted(weights) == index) count++;
        return count;
    }

    [Fact]
    public void RandomNumbersRepeatFromTheirStateAndStreamsDiffer()
    {
        var dice = new SeededRandom(7);
        for (int i = 0; i < 10; i++) dice.NextBits();
        ulong saved = dice.State;
        var first = Enumerable.Range(0, 50).Select(_ => dice.NextBits()).ToArray();
        dice.State = saved;
        Assert.Equal(first, Enumerable.Range(0, 50).Select(_ => dice.NextBits()));
        Assert.NotEqual(new SeededRandom(7).NextBits(), new SeededRandom(8).NextBits());
        Assert.NotEqual(new SeededRandom(7).NextBits(), new SeededRandom(7, 1).NextBits());
        // A change here breaks every saved game and recording that uses the generator.
        Assert.Equal((0x2AUL, 0xBDD732262FEB6E95UL), (0x2AUL, new SeededRandom(0) { State = 42 }.NextBits()));
    }

    [Fact]
    public void RandomNumbersAreEvenAndStayInRange()
    {
        var dice = new SeededRandom(1);
        var faces = new int[6];
        var mean = Vector3.Zero;
        double sum = 0;
        int hits = 0;
        const int Count = 60_000;
        for (int i = 0; i < Count; i++)
        {
            faces[dice.Next(6)]++;
            float value = dice.Range(-2, 6);
            Assert.InRange(value, -2, 6);
            sum += value;
            if (dice.Chance(.25f)) hits++;
            var direction = dice.Direction();
            Assert.Equal(1, direction.Length(), 1e-5f);
            mean += direction;
            Assert.True(dice.InCircle().Length() <= 1.000001f && dice.InSphere().Length() <= 1.000001f);
            Assert.InRange(dice.Next(-3, 4), -3, 3);
        }
        Assert.All(faces, n => Assert.InRange(n, Count / 6 * .95, Count / 6 * 1.05));
        Assert.Equal(2, sum / Count, 1);
        Assert.Equal(.25, hits / (double)Count, 2);
        Assert.True((mean / Count).Length() < .02f);
        Assert.InRange(Draws([1, 0, 3], 10_000, 2), 7300, 7700);
        Assert.Equal(0, Draws([1, 0, 3], 10_000, 1));
        Assert.False(dice.Chance(0));
        Assert.True(dice.Chance(1));
        Assert.Equal(int.MinValue, dice.Next(int.MinValue, int.MinValue + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => dice.Next(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => dice.Next(3, 3));
        Assert.Throws<ArgumentException>(() => dice.PickWeighted([0, 0]));
        Assert.Throws<ArgumentException>(() => dice.Pick<int>([]));

        // Every order of three cards comes up equally often.
        var orders = new Dictionary<string, int>();
        for (int i = 0; i < 12_000; i++)
        {
            char[] cards = ['a', 'b', 'c'];
            dice.Shuffle(cards.AsSpan());
            orders[new(cards)] = orders.GetValueOrDefault(new(cards)) + 1;
        }
        Assert.Equal(6, orders.Count);
        Assert.All(orders.Values, n => Assert.InRange(n, 1800, 2200));
    }

    public static TheoryData<string> Kinds => ["value1", "value2", "value3", "gradient1", "gradient2", "gradient3", "fractal2", "fractal3"];

    private static float Sample(string kind, Vector3 p, uint seed = 3, int period = 0) => kind switch
    {
        "value1" => SeededNoise.Value(p.X, seed, period), "value2" => SeededNoise.Value(new Vector2(p.X, p.Y), seed, period), "value3" => SeededNoise.Value(p, seed, period),
        "gradient1" => SeededNoise.Gradient(p.X, seed, period), "gradient2" => SeededNoise.Gradient(new Vector2(p.X, p.Y), seed, period), "gradient3" => SeededNoise.Gradient(p, seed, period),
        "fractal2" => SeededNoise.Fractal(new Vector2(p.X, p.Y), 4, seed, .5f, period), _ => SeededNoise.Fractal(p, 4, seed, .5f, period)
    };

    [Theory, MemberData(nameof(Kinds))]
    public void NoiseIsSmoothFillsItsRangeAndRepeatsWithItsPeriod(string kind)
    {
        var dice = new SeededRandom(2);
        float low = 1, high = -1, step = 0;
        double sum = 0;
        const int Count = 40_000;
        for (int i = 0; i < Count; i++)
        {
            var p = dice.InSphere() * 60;
            float value = Sample(kind, p);
            (low, high) = (MathF.Min(low, value), MathF.Max(high, value));
            sum += value;
            step = MathF.Max(step, MathF.Abs(Sample(kind, p + new Vector3(.001f, .001f, .001f)) - value));
            Assert.Equal(Sample(kind, p, period: 8), Sample(kind, p + new Vector3(8, -16, 24), period: 8), 1e-3f);
        }
        bool zeroToOne = kind.StartsWith("value");
        Assert.InRange(low, zeroToOne ? 0 : -1, zeroToOne ? .05f : -.5f);
        Assert.InRange(high, zeroToOne ? .95f : .5f, 1);
        Assert.Equal(zeroToOne ? .5 : 0, sum / Count, 1);
        Assert.True(step < .04f, $"{kind} jumps by {step}");
    }

    [Fact]
    public void NeighbouringSeedsAndPlacesAreUnrelated()
    {
        foreach (var next in new Func<int, int, uint, float>[] { (x, y, s) => SeededNoise.At(x + 1, y, 0, s), (x, y, s) => SeededNoise.At(x, y + 1, 0, s), (x, y, s) => SeededNoise.At(x, y, 0, s + 1), (x, y, s) => SeededNoise.At(y, x, 0, s) })
        {
            double both = 0;
            int count = 0;
            for (int y = -60; y < 60; y++)
                for (int x = -60; x < 60; x++)
                {
                    if (x == y) continue;
                    both += (SeededNoise.At(x, y, 0, 5) - .5) * (next(x, y, 5) - .5) * 12;
                    count++;
                }
            Assert.InRange(both / count, -.03, .03);
        }
    }

    [Fact]
    public void CellNoiseFindsTheNearestTwoPoints()
    {
        var dice = new SeededRandom(4);
        for (int n = 0; n < 2000; n++)
        {
            var p = dice.InCircle() * 20;
            var found = SeededNoise.Cells(p, 9);
            // The points themselves, found by asking a jitterless grid for nothing: a distance of zero on the point.
            Assert.True(found.Nearest <= found.Second);
            Assert.InRange(found.Id, 0, .9999999f);
            // Moving by d changes a distance to the nearest of some fixed points by at most d.
            var q = p + dice.InCircle() * .1f;
            var there = SeededNoise.Cells(q, 9);
            float moved = Vector2.Distance(p, q) + 1e-4f;
            Assert.True(MathF.Abs(there.Nearest - found.Nearest) <= moved && MathF.Abs(there.Second - found.Second) <= moved, $"{p} {q} {found} {there}");
            var solid = dice.InSphere() * 20;
            var near = solid + dice.InSphere() * .1f;
            var (a, b) = (SeededNoise.Cells(solid, 9), SeededNoise.Cells(near, 9));
            moved = Vector3.Distance(solid, near) + 1e-4f;
            Assert.True(MathF.Abs(a.Nearest - b.Nearest) <= moved && MathF.Abs(a.Second - b.Second) <= moved);
        }
        // Without jitter the points are the middles of the cells.
        Assert.Equal((0f, 1f), (SeededNoise.Cells(new Vector2(3.5f, -2.5f), 1, 0).Nearest, SeededNoise.Cells(new Vector2(3.5f, -2.5f), 1, 0).Second));
        Assert.Equal(SeededNoise.Cells(new Vector2(.3f, 5.8f), 1, 1, 6).Id, SeededNoise.Cells(new Vector2(6.3f, -.2f), 1, 1, 6).Id);
        Assert.Throws<ArgumentOutOfRangeException>(() => SeededNoise.Cells(Vector2.Zero, 0, 2));
    }

    [Fact]
    public void EveryCurveStartsAtZeroEndsAtOneAndKeepsItsShape()
    {
        foreach (var ease in Enum.GetValues<CameraEase>())
        {
            Assert.Equal((0f, 1f), (CameraDirector.Ease(ease, -1), CameraDirector.Ease(ease, 2)));
            Assert.Equal((0f, 1f), (MathF.Abs(CameraDirector.Ease(ease, 0)), CameraDirector.Ease(ease, 1)));
            float last = 0, most = 0;
            for (int i = 1; i <= 1000; i++)
            {
                float value = CameraDirector.Ease(ease, i / 1000f);
                Assert.True(MathF.Abs(value - last) < .03f, $"{ease} jumps at {i}");
                string name = ease.ToString();
                if (!name.Contains("Back") && !name.Contains("Elastic") && !name.Contains("Bounce"))
                    Assert.True(value >= last - 1e-6f, $"{ease} turns back at {i}");
                if (name.Contains("InOut")) Assert.Equal(1 - value, CameraDirector.Ease(ease, 1 - i / 1000f), 1e-4f);
                (last, most) = (value, MathF.Max(most, value));
            }
            if (ease == CameraEase.OutBack) Assert.Equal(1.1f, most, 2);
        }
        for (int i = 1; i < 100; i++)
        {
            float t = i / 100f;
            Assert.Equal((MathF.Pow(2, 10 * t - 10) - 1 / 1024f) / (1 - 1 / 1024f), Easing.InExpo(t), 1e-5f);
            Assert.Equal(1 + MathF.Pow(2, -10 * t) * MathF.Sin((10 * t - .75f) * MathF.Tau / 3), Easing.OutElastic(t), 1e-4f);
        }
        Assert.Equal((0f, .5f, 1f), (Easing.Progress(10, 20, 3), Easing.Progress(10, 20, 15), Easing.Progress(10, 20, 30)));
        Assert.Equal((0f, 1f, .25f), (Easing.Progress(5, 5, 4), Easing.Progress(5, 5, 5), Easing.Progress(20, 0, 15)));
    }

    [Fact]
    public void SpringsArriveSwingAndNeverBlowUp()
    {
        float value = 0, speed = 0, most = 0;
        for (int i = 0; i < 120; i++)
        {
            new Spring(3).Step(ref value, ref speed, 1, 1 / 60f);
            most = MathF.Max(most, value);
        }
        Assert.Equal(1, value, 4);
        Assert.True(most <= 1.0001f);
        (value, speed, most) = (0, 0, 0);
        int crossings = 0;
        for (int i = 0; i < 60; i++)
        {
            float before = value;
            new Spring(4, .1f).Step(ref value, ref speed, 1, 1 / 60f);
            most = MathF.Max(most, value);
            if (before < 1 != value < 1) crossings++;
        }
        // Four swings a second cross the target about eight times.
        Assert.InRange(crossings, 7, 9);
        Assert.InRange(most, 1.4f, 1.8f);
        var (where, how) = (new Vector3(5, -5, 1), Vector3.Zero);
        for (int i = 0; i < 100; i++) new Spring(500, 0).Step(ref where, ref how, Vector3.Zero, 1);
        Assert.True(where.Length() < 8);
        var kept = where;
        new Spring(2).Step(ref where, ref how, Vector3.One, 0);
        Assert.Equal(kept, where);
        Assert.Throws<InvalidOperationException>(() => default(Spring).Step(ref value, ref speed, 1, .1f));
    }

    [Fact]
    public void AClockAtNormalSpeedIsTheTick()
    {
        var clock = new GameClock();
        for (int i = 1; i <= 500; i++)
        {
            clock.Advance();
            Assert.Equal((i, 1, 1f, 1 / 60f), (clock.Time, clock.Ticks, clock.Rate, clock.Seconds));
            Assert.Equal(i - .75, clock.TimeAt(.25f));
            Assert.Equal(.25f, clock.Blend(.25f));
        }
    }

    [Fact]
    public void AHitStopHoldsExactlyItsTicksAndStopsDoNotAddUp()
    {
        var clock = new GameClock();
        clock.Advance();
        clock.HitStop(5);
        clock.HitStop(3);
        var rates = new List<float>();
        for (int i = 0; i < 7; i++)
        {
            clock.Advance();
            rates.Add(clock.Rate);
            Assert.Equal(1, clock.SoundSpeed);
        }
        Assert.Equal([0, 0, 0, 0, 0, 1, 1], rates);
        Assert.Equal(3, clock.Time);
        clock.HitStop(2, .25f);
        clock.Advance();
        Assert.Equal((.25f, true), (clock.Rate, clock.Stopped));
        clock.Advance();
        clock.Advance();
        Assert.Equal((1f, false), (clock.Rate, clock.Stopped));
    }

    [Fact]
    public void SlowMotionEasesInHoldsEasesOutAndRunsWholeTicksEvenly()
    {
        var clock = new GameClock();
        clock.SlowMotion(.25f, hold: 40, enter: 10, leave: 20);
        var rates = new List<float>();
        int ticks = 0, lastTick = 0;
        double drawn = 0;
        for (int i = 0; i < 80; i++)
        {
            clock.Advance();
            rates.Add(clock.Rate);
            ticks += clock.Ticks;
            Assert.InRange(clock.Ticks, 0, 1);
            // Whole ticks are at most one ahead of the time, and the drawn moment never goes back.
            Assert.InRange(ticks - clock.Time, 0, .99999);
            foreach (float blend in new[] { 0, .5f, 1 })
            {
                double now = ticks - 1 + clock.Blend(blend);
                Assert.True(now >= drawn - 1e-6, $"{i} {blend}: {now} after {drawn}");
                drawn = now;
            }
            Assert.Equal(clock.Time, drawn, 1e-4);
            if (i is > 12 and < 48 && clock.Ticks == 1)
            {
                if (lastTick > 0) Assert.Equal(4, i - lastTick);
                lastTick = i;
            }
        }
        for (int i = 1; i < 10; i++) Assert.True(rates[i] < rates[i - 1]);
        Assert.All(rates[9..50], r => Assert.Equal(.25f, r));
        for (int i = 50; i < 70; i++) Assert.True(rates[i] > rates[i - 1]);
        Assert.All(rates[69..], r => Assert.Equal(1f, r));
        Assert.False(clock.Slowed);

        // A second call goes on from the current speed, and an end without a way out is immediate.
        clock.SlowMotion(.2f, 30, 0, 0);
        clock.Advance();
        Assert.Equal(.2f, clock.Rate, 4);
        clock.SlowMotion(.6f, 5, 4, 0);
        clock.Advance();
        Assert.InRange(clock.Rate, .2f, .4f);
        clock.EndSlowMotion();
        clock.Advance();
        Assert.Equal(1, clock.Rate);
        clock.SlowMotion(.5f, 2, 0, 0);
        rates.Clear();
        for (int i = 0; i < 4; i++) { clock.Advance(); rates.Add(clock.Rate); }
        Assert.Equal([.5f, .5f, 1, 1], rates);
    }

    [Fact]
    public void PartsFollowTheirParentAndStopAlone()
    {
        var world = new GameClock();
        var (hero, foe) = (new GameClock(world), new GameClock(world));
        void Tick() { world.Advance(); hero.Advance(); foe.Advance(); }
        world.Speed = .5f;
        foe.HitStop(2);
        hero.Speed = .5f;
        Tick();
        Assert.Equal((.5f, .25f, 0f), (world.Rate, hero.Rate, foe.Rate));
        Assert.Equal((.5f, .25f, .5f), (world.SoundSpeed, hero.SoundSpeed, foe.SoundSpeed));
        world.HitStop(1);
        Tick();
        Assert.Equal((0f, 0f, 0f), (world.Rate, hero.Rate, foe.Rate));
        Tick();
        Assert.Equal((.5f, .25f, .5f), (world.Rate, hero.Rate, foe.Rate));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Speed = -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.HitStop(3, float.NaN));
    }

    private sealed class Fight : Game.Game, ICheckpointableGame
    {
        public override string Title => "Fight";
        public override bool IsComplete => Tick == 400;
        public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.None), new(61, GameInput.Use), new(180, GameInput.None), new(181, GameInput.Use), new(400, GameInput.None)]);
        private readonly GameClock _clock = new();
        private GameClock _foe = null!;
        private readonly CameraShake _shake = new();
        private readonly TimelinePlayer _story = new();
        private SeededRandom _dice = null!;
        private static readonly Timeline Plot = new(150, [new(40, "a"), new(90, "b") { Cosmetic = true }]);
        private float _x, _speed;
        private int _steps;

        protected override void OnReset()
        {
            _clock.Reset();
            _foe = new(_clock);
            _shake.Clear();
            _dice = new(Seed);
            _story.Play(Plot);
            (_x, _speed, _steps) = (0, 0, 0);
        }

        protected override void OnTick(GameInput input)
        {
            _clock.Advance();
            _foe.Advance();
            if (input == GameInput.Use)
            {
                _clock.SlowMotion(.2f, 50);
                _foe.HitStop(6);
                _shake.Add(_dice.Chance(.5f) ? Shake.Hit : Shake.Blast, .7f, _dice.Direction() * .1f);
            }
            if (Tick is > 100 and < 130) _shake.Sustain(Shake.Tremor, .5f);
            new Spring(2, .4f).Step(ref _x, ref _speed, _dice.Range(-1, 1), _foe.Seconds);
            _steps += _clock.Ticks;
            _story.Advance(_clock);
            foreach (var cue in _story.Cues) Emit(new(cue.Name, ""));
            _shake.Tick();
        }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

        public override JsonObject State
        {
            get
            {
                var pose = _shake.Apply(new(new(0, 1, 5), new(0, 1, 0), 1));
                return new()
                {
                    ["x"] = _x, ["steps"] = _steps, ["time"] = _clock.Time, ["foe"] = _foe.Time, ["dice"] = $"{_dice.State:x}",
                    ["story"] = _story.At(1), ["drawn"] = _clock.Blend(.5f), ["eye"] = $"{pose}"
                };
            }
        }

        private sealed record Saved(GameClockState Clock, GameClockState Foe, string Dice, TimelinePosition Story, float X, float Speed, int Steps, CameraShakeState Shake);

        public byte[] CaptureCheckpoint() => JsonSerializer.SerializeToUtf8Bytes(new Saved(_clock.Capture(), _foe.Capture(), $"{_dice.State}",
            _story.Capture(), _x, _speed, _steps, _shake.Capture()), Options);

        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            var saved = JsonSerializer.Deserialize<Saved>(data, Options)!;
            _clock.Restore(saved.Clock);
            _foe.Restore(saved.Foe);
            _dice.State = ulong.Parse(saved.Dice);
            _story.Restore(Plot, saved.Story);
            (_x, _speed, _steps) = (saved.X, saved.Speed, saved.Steps);
            _shake.Restore(saved.Shake);
        }

        // Vectors are fields.
        private static readonly JsonSerializerOptions Options = new() { IncludeFields = true };
    }

    [Fact]
    public void SlowMotionReplaysAndSeeksToTheSameState()
    {
        var straight = new GameSession(new Fight(), seed: 12);
        straight.ConfigureCheckpoints(maxCount: 0);
        var expected = new List<string>();
        for (int i = 0; i <= 400; i++)
        {
            straight.Seek(i);
            expected.Add(straight.Snapshot().ToString()!);
        }
        Assert.Equal(401, expected.Distinct().Count());
        var seeking = new GameSession(new Fight(), seed: 12);
        seeking.ConfigureCheckpoints(interval: 7, maxCount: 100);
        seeking.Seek(400);
        var dice = new SeededRandom(3);
        for (int i = 0; i < 300; i++)
        {
            int tick = dice.Next(401);
            seeking.Seek(tick);
            Assert.Equal(expected[tick], seeking.Snapshot().ToString());
        }
        Assert.NotEqual(expected[^1], Last(13));
        static string Last(int seed)
        {
            var other = new GameSession(new Fight(), seed);
            other.Seek(400);
            return other.Snapshot().ToString()!;
        }
    }

    private static readonly CameraPose Steady = new(new(0, 1.6f, 5), new(0, 1, 0), 1);

    [Fact]
    public void ShakeStartsSmoothlyFadesOutAndCanBeTurnedOff()
    {
        var shake = new CameraShake();
        Assert.Equal(Steady, shake.Apply(Steady));
        shake.Add(Shake.Blast, 1, push: new(.1f, 0, 0));
        shake.Tick();
        Assert.Equal(0, Vector3.Distance(Steady.Eye, shake.Apply(Steady, 0).Eye), 5);
        float most = 0, step = 0;
        var last = Steady.Eye;
        for (int i = 0; i < 70; i++, shake.Tick())
            for (float blend = 0; blend < 1; blend += .25f)
            {
                var pose = shake.Apply(Steady, blend);
                Assert.Equal(Vector3.Distance(Steady.Eye, Steady.Target), Vector3.Distance(pose.Eye, pose.Target), 1e-4f);
                step = MathF.Max(step, Vector3.Distance(last, pose.Eye));
                most = MathF.Max(most, Vector3.Distance(Steady.Eye, pose.Eye));
                last = pose.Eye;
                Assert.Equal(Steady, shake.Apply(Steady, blend, 0));
                Assert.InRange(Vector3.Distance(Steady.Eye, shake.Apply(Steady, blend, .5f).Eye), 0, Vector3.Distance(Steady.Eye, pose.Eye) * .5f + 1e-5f);
            }
        Assert.InRange(most, .06f, .25f);
        Assert.True(step < .035f, $"jumps by {step}");
        Assert.True(shake.Still);
        Assert.Equal(Steady, shake.Apply(Steady));
        Assert.Throws<ArgumentOutOfRangeException>(() => shake.Add(Shake.Hit, 1.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => shake.Apply(Steady, 1, 2));
    }

    [Fact]
    public void ManyShakesStayWithinOneFullShakeAndFadeWithDistance()
    {
        var shake = new CameraShake();
        for (int i = 0; i < 60; i++)
        {
            for (int n = 0; n < 3; n++) shake.Add(Shake.Blast);
            shake.Tick();
            var offset = Vector3.Abs(shake.Apply(Steady).Eye - Steady.Eye);
            Assert.True(offset.Length() <= Shake.Blast.Move.Length() + 1e-4f);
            Assert.True(shake.Capture().Running.Count <= CameraShake.Limit);
        }
        shake.Clear();
        shake.AddAt(Shake.Blast, new(0, 0, -20), Vector3.Zero, reach: 20);
        Assert.True(shake.Still);
        shake.AddAt(Shake.Blast, new(0, 0, -10), Vector3.Zero, reach: 20);
        Assert.Equal(.25f, shake.Capture().Running[0].Strength, 4);
    }

    [Fact]
    public void ASustainedShakeLastsAsLongAsItIsAskedFor()
    {
        var shake = new CameraShake();
        int moving = 0;
        for (int i = 0; i < 300; i++)
        {
            if (i < 200) shake.Sustain(Shake.Tremor, 1);
            shake.Tick();
            if (shake.Apply(Steady).Eye != Steady.Eye) moving++;
        }
        Assert.InRange(moving, 190, 201);
        Assert.True(shake.Still);
    }

    [Fact]
    public void TheDirectorAppliesTheShakeWithoutFeelingIt()
    {
        var camera = new CameraDirector(CameraRig.Orbit(4), new(Vector3.Zero));
        var shake = new CameraShake();
        shake.Add(Shake.Blast);
        shake.Tick();
        camera.Tick(new(Vector3.Zero));
        shake.Tick();
        camera.Tick(new(Vector3.Zero));
        var pose = camera.Pose;
        var scene = new Scene { Lighting = new(Matrix4x4.Identity, default, new(Vector3.UnitY, 1), default, default) };
        var drawn = camera.Apply(scene, 1.5f, 1, shake, 1);
        Assert.NotEqual(pose, drawn);
        Assert.Equal(pose, camera.Pose);
        Assert.Equal(drawn.Eye, new Vector3(scene.Lighting!.Value.EyeTime.X, scene.Lighting!.Value.EyeTime.Y, scene.Lighting!.Value.EyeTime.Z));
        Assert.Equal(camera.Apply(new Scene(), 1.5f), camera.Apply(new Scene(), 1.5f, 1, shake, 0));
    }

    [Fact]
    public void SoundSlowsDownWithTheGameExceptForMusicAndInterface()
    {
        var clip = new SoundClip(new float[2400]);
        var listener = new AudioListener(Vector3.Zero, Vector3.UnitX);
        var mixer = new AudioMixer { Speed = .5f };
        float Pitch(AudioGroup group, float pitch = 1, bool keep = false) => mixer.Mix(new(clip, Group: group, Pitch: pitch) { KeepSpeed = keep }, listener).Pitch;
        Assert.Equal((.5f, .5f, .5f), (Pitch(AudioGroup.Effects), Pitch(AudioGroup.Ambience), Pitch(AudioGroup.Dialogue)));
        Assert.Equal((1f, 1f, 1f), (Pitch(AudioGroup.Music), Pitch(AudioGroup.UI), Pitch(AudioGroup.Effects, keep: true)));
        mixer.Speed = 0;
        Assert.Equal(SpatialSound.MinPitch, Pitch(AudioGroup.Effects));
        mixer.Speed = 8;
        Assert.Equal(SpatialSound.MaxPitch, Pitch(AudioGroup.Effects, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => mixer.Speed = -1);

        // A voice that already plays slows down too: at half speed a clip of 60 ticks lasts 90 when the change comes halfway.
        var second = new SoundClip([.. Enumerable.Repeat(.5f, SoundClip.SampleRate)]);
        var output = new SoundMixer(SoundClip.SampleRate);
        var audio = new AudioPlayer(output);
        mixer.Speed = 1;
        var block = new float[800];
        int heard = 0;
        for (int i = 0; i < 120; i++)
        {
            if (i == 30) mixer.Speed = .5f;
            audio.Advance(mixer, listener, i == 0 ? [new(second)] : [], new());
            output.Mix(block);
            if (MathF.Abs(block[400]) > .1f) heard++;
        }
        Assert.InRange(heard, 88, 92);
    }
}
