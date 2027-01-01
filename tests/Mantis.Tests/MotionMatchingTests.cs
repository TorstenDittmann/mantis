using System.Numerics;
using System.Runtime.Intrinsics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class MotionMatchingTests
{
    private const float Tick = 1 / 60f;
    private static readonly MotionFeatures Features = new("hips", "foot.L", "foot.R");

    private static Bone B(string name, int parent, Vector3 at) => new(name, parent, at, Quaternion.Identity, Vector3.One);
    private static readonly Bone[] Bones =
        [B("root", -1, default), B("hips", 0, Vector3.UnitY), B("foot.L", 1, new(.1f, -1, 0)), B("foot.R", 1, new(-.1f, -1, 0))];

    /// <summary>The root travels with a velocity and a turn rate that change halfway, and the feet pass each other.</summary>
    private static MotionClip Walk(string name, float seconds, float speed, float later, float turnRate = 0)
    {
        int keys = (int)MathF.Round(seconds * 30);
        var times = new float[keys + 1];
        var (root, spin, left, right) = (new Vector4[keys + 1], new Vector4[keys + 1], new Vector4[keys + 1], new Vector4[keys + 1]);
        var at = Vector3.Zero;
        for (int k = 0; k <= keys; k++)
        {
            times[k] = k / 30f;
            float now = k < keys / 2 ? speed : later, yaw = turnRate * times[k], swing = MathF.Sin(times[k] * MathF.Tau) * now * .2f;
            root[k] = new(at, 0);
            spin[k] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw).AsVector4();
            left[k] = new(.1f, -1, swing, 0);
            right[k] = new(-.1f, -1, -swing, 0);
            at += Vector3.Transform(new(0, 0, now / 30), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        }
        return new(name, [
            new(0, TrackPath.Translation, Interpolation.Linear, times, root), new(0, TrackPath.Rotation, Interpolation.Linear, times, spin),
            new(2, TrackPath.Translation, Interpolation.Linear, times, left), new(3, TrackPath.Translation, Interpolation.Linear, times, right)
        ]);
    }

    private static SkinnedModel Rig(params MotionClip[] clips) => new(
        new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), Bones, [0], [Matrix4x4.Identity], [new(0, 0, 0, 0, Vector4.UnitX)], clips);

    private static readonly MotionDatabase Database = Build();

    private static MotionDatabase Build()
    {
        var bare = Rig();
        MotionClip[] clips = [Walk("stand", 1, 0, 0), Walk("walk", 1, 1, 1), Walk("start", 2, 0, 1), Walk("stop", 2, 1, 0),
            Walk("left", 3, 1, 1, .8f), Walk("right", 3, 1, 1, -.8f)];
        return new(Rig([.. clips.Select(c => RootMotion.Extract(bare, c, "root"))]), Features,
            new("stand", true), new("walk", true), new("start"), new("stop"), new("left"), new("right"));
    }

    private static MotionTarget[] Path(in MotionSteering body, Vector2 position, float yaw)
    {
        var path = new MotionTarget[Features.Horizons.Length];
        body.Predict(Features.Horizons, position, yaw, path);
        return path;
    }

    [Fact]
    public void ALoopWithOneKeyStaysAtZeroAndRestores()
    {
        var clip = RootMotion.Extract(Rig(), Walk("still", 0, 0, 0), "root");
        var db = new MotionDatabase(Rig(clip), Features, new MotionSource("still", true));
        var matcher = new MotionMatcher(db, "still");
        var path = new MotionTarget[Features.Horizons.Length];
        for (int i = 0; i < 12; i++) matcher.Update(Tick, path);
        Assert.Equal(0, matcher.ClipTime);
        Assert.Equal(default, matcher.RootDelta);
        matcher.Restore(matcher.Capture());
        Assert.True(float.IsFinite(matcher.Cost));
    }

    [Fact]
    public void AnExcessiveExtrapolationDoesNotLeaveTheCurrentClip()
    {
        var matcher = new MotionMatcher(Database, "stop", .5f);
        var path = new MotionTarget[Features.Horizons.Length];
        Assert.Throws<ArgumentOutOfRangeException>(() => matcher.Update(float.MaxValue, path));
        Assert.Equal(.5f, matcher.ClipTime);
        matcher.Update(Tick, path);
        Assert.True(float.IsFinite(matcher.ClipTime));
    }

    [Fact]
    public void SteeringPredictsWhatItThenDoes()
    {
        var body = new MotionSteering();
        body.Wish(new(1, 2), 2.5f);
        for (int i = 0; i < 20; i++) body.Update(Tick);
        body.Wish(new(-3, .5f), -1);
        var then = body.After(.5f);
        for (int i = 0; i < 30; i++) body.Update(Tick);
        Assert.Equal(then.Position.X, body.Position.X, 1e-3f);
        Assert.Equal(then.Position.Y, body.Position.Y, 1e-3f);
        Assert.Equal(then.Velocity.X, body.Velocity.X, 1e-3f);
        Assert.Equal(then.Yaw, body.Yaw, 1e-3f);
        for (int i = 0; i < 300; i++) body.Update(Tick);
        Assert.Equal(-3, body.Velocity.X, 1e-3f);
        Assert.Equal(-1, MathF.IEEERemainder(body.Yaw, MathF.Tau), 1e-3f);
    }

    [Fact]
    public void SteeringTurnsTheShortWayAndKeepsAHalfTurnsSide()
    {
        var body = new MotionSteering { Yaw = 3, WishedYaw = 3 };
        body.Wish(default, -3);
        Assert.Equal(MathF.Tau - 3, body.WishedYaw, 1e-4f);
        body = new();
        body.Wish(default, 3.1f);
        for (int i = 0; i < 5; i++) body.Update(Tick);
        body.Wish(default, 3.1f - MathF.Tau);
        Assert.Equal(3.1f, body.WishedYaw, 1e-3f);
        Assert.Throws<ArgumentOutOfRangeException>(() => new MotionSteering().Wish(new(float.NaN, 0), 0));
        Assert.Throws<InvalidOperationException>(() => default(MotionSteering).After(1));
    }

    [Fact]
    public void ACorrectionNeverMovesAStandingCharacter()
    {
        var body = new MotionSteering { Position = new(1, 0) };
        Assert.Equal(default, body.Correct(default, 0, default, Tick).Move);
        var (move, turn) = body.Correct(default, 0, new(new(0, .02f), 0), Tick);
        Assert.Equal(.003f, move.X, 1e-6f);
        Assert.Equal(0, turn);
    }

    [Fact]
    public void BoundsNeverChangeTheResultOfASearch()
    {
        var random = new Random(3);
        var query = new Vector128<float>[Database.QueryLength];
        var path = new MotionTarget[Features.Horizons.Length];
        int skipped = 0;
        for (int i = 0; i < 300; i++)
        {
            for (int h = 0; h < path.Length; h++)
                path[h] = new(new(random.NextSingle() * 2 - 1, random.NextSingle() * 2 - .5f), random.NextSingle() * 3 - 1.5f);
            Database.Query(random.Next(Database.Frames), path, query);
            // Every frame is an entry except the tails of clips that end.
            var (best, cost) = (-1, float.PositiveInfinity);
            for (int f = 0; f < Database.Frames; f++)
            {
                var (source, time) = Database.Locate(f);
                if (!Database.Sources[source].Loop && time > Database.Sources[source].Clip.Duration - Features.Tail) continue;
                if (Database.Cost(f, query) is var c && c < cost) (best, cost) = (f, c);
            }
            var match = Database.Search(query, float.PositiveInfinity);
            Assert.Equal(best, match.Frame);
            Assert.Equal(cost, match.Cost);
            if (match.Compared < Database.Frames * 3 / 4) skipped++;
            Assert.Equal(-1, Database.Search(query, cost * .5f).Frame);
        }
        Assert.True(skipped > 150, $"{skipped}");
    }

    [Fact]
    public void FollowsAWishToWalkTurnAndStop()
    {
        var matcher = new MotionMatcher(Database, "stand");
        var body = new MotionSteering();
        var position = Vector2.Zero;
        float yaw = 0;
        var clips = new HashSet<string>();
        void Run(int ticks)
        {
            clips.Clear();
            for (int i = 0; i < ticks; i++)
            {
                body.Update(Tick);
                matcher.Update(Tick, Path(body, position, yaw));
                var step = matcher.RootDelta;
                position += step.Velocity(yaw, 1);
                yaw += step.Turn;
                clips.Add(matcher.Clip);
            }
        }
        Run(60);
        Assert.Equal(["stand"], clips);
        Assert.Equal(Vector2.Zero, position);
        body.Wish(new(0, 1), 0);
        Run(180);
        Assert.Contains("start", clips);
        Assert.InRange(position.Y, 1.5f, 3.5f);
        body.Wish(new(1, 0), MathF.PI / 2);
        Run(120);
        Assert.Contains("left", clips);
        Assert.InRange(yaw, .9f, 2.2f);
        body.Wish(default, body.WishedYaw);
        Run(180);
        Assert.Equal("stand", matcher.Clip);
        var rest = position;
        Run(60);
        Assert.Equal(rest.X, position.X, 1e-3f);
        Assert.Equal(rest.Y, position.Y, 1e-3f);
        Assert.InRange(matcher.Changes, 3, 40);
    }

    [Fact]
    public void AChangeNeitherJumpsNorLosesASnapshot()
    {
        var matcher = new MotionMatcher(Database, "walk") { FadeHalfLife = .1f };
        var body = new MotionSteering { Velocity = new(0, 1), WishedVelocity = new(0, 1) };
        var (before, now) = (new Bone[4], new Bone[4]);
        matcher.Evaluate(before);
        byte[]? saved = null;
        var follow = new List<Vector3>();
        float largest = 0;
        var steering = body;
        for (int i = 0; i < 240; i++)
        {
            if (i == 47) body.Wish(default, 0);
            body.Update(Tick);
            matcher.Update(Tick, Path(body, body.Position, body.Yaw));
            matcher.Evaluate(now);
            if (saved != null) follow.Add(now[2].Translation);
            largest = MathF.Max(largest, Vector3.Distance(now[2].Translation, before[2].Translation));
            if (saved == null && matcher.Changed && i > 47) (saved, steering) = (matcher.Capture(), body);
            (before, now) = (now, before);
        }
        // The feet swing at up to 1.3 m/s. A jump between clips would move one by up to 0.2 in a tick.
        Assert.InRange(largest, .015f, .045f);
        Assert.NotNull(saved);
        var other = new MotionMatcher(Database, "stand") { FadeHalfLife = .1f };
        other.Restore(saved);
        foreach (var expected in follow)
        {
            steering.Update(Tick);
            other.Update(Tick, Path(steering, steering.Position, steering.Yaw));
            other.Evaluate(now);
            Assert.Equal(expected, now[2].Translation);
        }
        Assert.Equal(matcher.Changes, other.Changes);
        Assert.Throws<InvalidDataException>(() => other.Restore(saved.AsSpan(0, saved.Length - 1)));
        Assert.Throws<InvalidDataException>(() => other.Restore([.. saved, 0]));
        Assert.Throws<InvalidDataException>(() => other.Restore([1, 2, 3, 4]));
    }

    [Fact]
    public void RejectsWhatItCannotMatch()
    {
        var raw = Rig(Walk("walk", 1, 1, 1));
        Assert.Contains("RootMotion.Extract", Assert.Throws<ArgumentException>(() => new MotionDatabase(raw, Features, new MotionSource("walk"))).Message);
        var model = Database.Model;
        Assert.Throws<ArgumentException>(() => new MotionDatabase(model, Features));
        Assert.Throws<ArgumentException>(() => new MotionDatabase(model, Features, new MotionSource("missing")));
        Assert.Throws<ArgumentException>(() => new MotionDatabase(model, Features with { Horizons = [.5f, .2f] }, new MotionSource("walk")));
        Assert.Throws<ArgumentException>(() => new MotionDatabase(model, Features with { Tail = 9 }, new MotionSource("stop")));
        Assert.Throws<ArgumentException>(() => new MotionMatcher(Database, "missing"));
        var matcher = new MotionMatcher(Database, "stand");
        Assert.Throws<ArgumentException>(() => matcher.Update(Tick, [default]));
        Assert.Throws<ArgumentException>(() => matcher.Update(Tick, [new(new(float.NaN, 0), 0), default, default, default]));
    }
}
