using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Transport;

namespace MantisProject;

/// <summary>A sphere on the gravel. A boule waits in its player's hand until it is thrown.</summary>
public struct Ball
{
    public Vector3 At, Velocity;
    public bool Thrown;
    public readonly bool Moving => Velocity != Vector3.Zero;
}

/// <summary>One player's aim. Turn is the last steering input, which other clients expect to continue.</summary>
public struct Hand
{
    /// <summary>Sideways part of the aim per meter ahead.</summary>
    public float Aim, Loft;
    public float Turn, Lift;
    /// <summary>Ticks since the throw button went down, or 0.</summary>
    public int Charge;
    /// <summary>Ticks in a row that a charging hand did not hold the button.</summary>
    public int Loose;
    public int Left;
}

/// <summary>Everything the rules need. Inline arrays copy with the struct, so an old state never changes.</summary>
public struct Round
{
    public const int MaxPlayers = 4, Each = 3, Balls = 1 + MaxPlayers * Each;

    [InlineArray(Balls)]
    public struct Set { private Ball _first; }
    [InlineArray(MaxPlayers)]
    public struct Seats { private Hand _first; }

    public int Players;
    /// <summary>The tick on which the last ball came to rest, or 0.</summary>
    public int Ended;
    /// <summary>Ball 0 is the jack. Player p throws the balls from 1 + p * Each.</summary>
    public Set Ball;
    public Seats Hand;

    public static int Owner(int ball) => (ball - 1) / Each;
}

/// <summary>
/// The rules of a round, for every player and the authority. They use only +, -, *, / and square roots on floats, which
/// give the same bits in .NET on a desktop and in WebAssembly.
/// </summary>
public static class Rules
{
    /// <summary>Shared by the players and the server. Change the build ID with every change to the rules or the codec.</summary>
    public static readonly TransportPolicy Terms = new(Guid.Parse("b0b1e5a0-5380-4c6e-9a55-000000000002"),
        MaxStateBytes: RoundCodec.Size, FrameMs: 5000);

    public const float Radius = .037f, JackRadius = .015f, HalfWidth = 1.5f, Far = 9.6f, Near = -.4f, Height = .85f;
    public const float MaxAim = .3f, MaxLoft = 1.6f, MinLoft = .3f, Slowest = 4.2f, Fastest = 9.4f;
    public const int FullCharge = 75, Limit = 60 * 180;
    private const float Tick = 1f / 60, Gravity = 9.81f, Rolling = 1.15f;
    private const int Steps = 5;
    /// <summary>Ticks without input after which a charging hand lets go.</summary>
    public const int Patience = 60;

    public static Round Start(int seed, int players)
    {
        var round = new Round { Players = players };
        // Park and Miller's generator places the jack.
        uint random = (uint)(seed * 7919L % 2147483646 + 2147483646) % 2147483646 + 1;
        float Next() => (random = (uint)(random * 48271UL % 2147483647)) / 2147483647f;
        Next();
        round.Ball[0] = new() { At = new((Next() - .5f) * 1.2f, JackRadius, 6.3f + Next() * 1.3f), Thrown = true };
        for (int p = 0; p < Round.MaxPlayers; p++) round.Hand[p] = new() { Left = p < players ? Round.Each : 0, Loft = .8f };
        for (int i = 1; i < Round.Balls; i++) round.Ball[i].At = new(0, -1, 0);
        return round;
    }

    /// <summary>Where a player stands behind the line. All throw at the same time.</summary>
    public static Vector3 Place(int player, int players) => new(((players - 1) * .5f - player) * .42f, Height, 0);

    /// <summary>The strength of a charge: up over the full time, then down again.</summary>
    public static float Power(int charge)
    {
        int phase = charge % (2 * FullCharge);
        return (phase <= FullCharge ? phase : 2 * FullCharge - phase) / (float)FullCharge;
    }

    public static Vector3 Launch(in Hand hand, float power)
    {
        // The players look along +Z, where +X is on their left.
        var way = new Vector3(-hand.Aim, hand.Loft, 1);
        return way * ((Slowest + (Fastest - Slowest) * power) / MathF.Sqrt(way.X * way.X + way.Y * way.Y + 1));
    }

    /// <summary>Where a throw first touches the gravel.</summary>
    public static Vector3 Landing(Vector3 from, Vector3 velocity)
    {
        float time = (velocity.Y + MathF.Sqrt(velocity.Y * velocity.Y + 2 * Gravity * (from.Y - Radius))) / Gravity;
        return new(from.X + velocity.X * time, 0, from.Z + velocity.Z * time);
    }

    public static Round Step(Round round, int tick, ReadOnlySpan<PlayerCommand> inputs)
    {
        if (round.Ended != 0) return round;
        for (int p = 0; p < round.Players; p++) Play(ref round, p, inputs[p]);
        for (int i = 0; i < Steps; i++) Move(ref round, Tick / Steps);

        bool still = true, thrown = true;
        for (int i = 0; i < Round.Balls; i++) still &= !round.Ball[i].Moving;
        for (int p = 0; p < round.Players; p++) thrown &= round.Hand[p].Left == 0;
        // Whoever walked away forfeits the boules they still hold.
        if (still && thrown || tick >= Limit) round.Ended = tick;
        return round;
    }

    private static void Play(ref Round round, int player, PlayerCommand input)
    {
        ref var hand = ref round.Hand[player];
        hand.Turn = (float)input.MoveX;
        hand.Lift = (float)input.MoveY;
        hand.Aim = Math.Clamp(hand.Aim + hand.Turn * .0022f + (float)input.LookX * .3f, -MaxAim, MaxAim);
        hand.Loft = Math.Clamp(hand.Loft + hand.Lift * .012f + (float)input.LookY * .5f, MinLoft, MaxLoft);
        if (hand.Left == 0) return;
        const PlayerButtons swing = PlayerButtons.Jump | PlayerButtons.Fire;
        bool held = (input.Held & swing) != 0;
        if (hand.Charge == 0)
        {
            if (!held && (input.Pressed & swing) == 0) return;
            hand.Charge = 1;
            // A quick tap goes down and up in one command.
            if (held || (input.Released & swing) == 0) return;
        }
        // A late command looks like open hands, but its release still arrives. Without one, only a player who has
        // been away for a while lets go. A shorter wait would throw early on every lost packet.
        hand.Loose = held ? 0 : hand.Loose + 1;
        if ((input.Released & swing) == 0 && hand.Loose < Patience)
        {
            if (held) hand.Charge++;
            return;
        }
        ref var ball = ref round.Ball[1 + player * Round.Each + Round.Each - hand.Left];
        ball.At = Place(player, round.Players);
        ball.Velocity = Launch(hand, Power(hand.Charge));
        ball.Thrown = true;
        hand.Left--;
        hand.Charge = hand.Loose = 0;
    }

    private static float Size(int ball) => ball == 0 ? JackRadius : Radius;

    private static void Move(ref Round round, float time)
    {
        for (int i = 0; i < Round.Balls; i++)
        {
            ref var ball = ref round.Ball[i];
            if (!ball.Moving) continue;
            float radius = Size(i);
            var (at, v) = (ball.At, ball.Velocity);
            v.Y -= Gravity * time;
            at += v * time;
            if (at.Y <= radius)
            {
                at.Y = radius;
                if (v.Y < -.5f)
                {
                    // Gravel swallows most of a landing.
                    v = new(v.X * .56f, v.Y * -.2f, v.Z * .56f);
                }
                else
                {
                    v.Y = 0;
                    float speed = MathF.Sqrt(v.X * v.X + v.Z * v.Z), slower = speed - Rolling * time;
                    v = slower <= .01f ? Vector3.Zero : v * (slower / speed);
                }
            }
            // The timber around the lane.
            if (at.X > HalfWidth - radius && v.X > 0 || at.X < radius - HalfWidth && v.X < 0) v.X *= -.35f;
            if (at.Z > Far - radius && v.Z > 0 || at.Z < Near + radius && v.Z < 0) v.Z *= -.35f;
            at.X = Math.Clamp(at.X, radius - HalfWidth, HalfWidth - radius);
            at.Z = Math.Clamp(at.Z, Near + radius, Far - radius);
            (ball.At, ball.Velocity) = (at, v);
        }
        for (int i = 0; i < Round.Balls; i++)
        for (int j = i + 1; j < Round.Balls; j++)
        {
            ref var a = ref round.Ball[i];
            ref var b = ref round.Ball[j];
            if (!a.Thrown || !b.Thrown || !a.Moving && !b.Moving) continue;
            var gap = b.At - a.At;
            float reach = Size(i) + Size(j), square = gap.X * gap.X + gap.Y * gap.Y + gap.Z * gap.Z;
            if (square >= reach * reach || square < 1e-12f) continue;
            float distance = MathF.Sqrt(square);
            var n = gap * (1 / distance);
            // The jack weighs a fiftieth of a boule.
            float heavy = i == 0 ? .02f : 1, share = 1 / (heavy + 1);
            a.At -= n * ((reach - distance) * share);
            b.At += n * ((reach - distance) * heavy * share);
            a.At.Y = MathF.Max(a.At.Y, Size(i));
            b.At.Y = MathF.Max(b.At.Y, Size(j));
            var between = a.Velocity - b.Velocity;
            float closing = between.X * n.X + between.Y * n.Y + between.Z * n.Z;
            if (closing <= 0) continue;
            float push = closing * 1.72f * share;
            a.Velocity -= n * push;
            b.Velocity += n * (push * heavy);
        }
    }

    /// <summary>Distance to the jack along the ground, or infinity in the hand.</summary>
    public static float Distance(in Round round, int ball)
    {
        if (!round.Ball[ball].Thrown) return float.PositiveInfinity;
        var gap = round.Ball[ball].At - round.Ball[0].At;
        return MathF.Sqrt(gap.X * gap.X + gap.Z * gap.Z);
    }

    /// <summary>The player with the closest boule and a point for each one closer than any other player's best, or -1.</summary>
    public static (int Player, int Points) Score(in Round round)
    {
        int best = -1;
        float near = float.PositiveInfinity, rival = float.PositiveInfinity;
        for (int i = 1; i < Round.Balls; i++)
            if (Distance(round, i) is var d && d < near) (near, best) = (d, Round.Owner(i));
        if (best < 0) return (-1, 0);
        for (int i = 1; i < Round.Balls; i++)
            if (Round.Owner(i) != best) rival = MathF.Min(rival, Distance(round, i));
        int points = 0;
        for (int k = 0; k < Round.Each; k++)
            if (Distance(round, 1 + best * Round.Each + k) < rival) points++;
        return (best, points);
    }

    /// <summary>How the players at the table play when nobody sits there. Each throw is a little off in its own way.</summary>
    public static PlayerCommand Companion(in Round round, int tick, int player)
    {
        ref readonly var hand = ref round.Hand[player];
        int thrown = Round.Each - hand.Left;
        // One after the other, with time to walk up and look.
        int turn = 200 + thrown * 420 + (player - 1) * 125;
        if (hand.Left == 0 || tick < turn - 100) return default;
        uint mix = (uint)(player * 73856093 ^ thrown * 19349663 ^ BitConverter.SingleToInt32Bits(round.Ball[0].At.X) * 83492791);
        mix = (mix ^ mix >> 13) * 1274126177;
        float side = ((mix & 255) / 255f - .5f) * .5f, length = ((mix >> 8 & 255) / 255f - .5f) * .7f;
        var from = Place(player, round.Players);
        var jack = round.Ball[0].At;
        float aim = (from.X - jack.X - side) / (jack.Z - from.Z);
        // Measured for a loft of 0.8: holding for h ticks rolls out to about 3.3 + 0.085 h + 0.00066 h² meters.
        float reach = jack.Z + length - .05f - 3.3f;
        int hold = Math.Clamp((int)((MathF.Sqrt(MathF.Max(0, .007225f + .00264f * reach)) - .085f) / .00132f), 1, FullCharge);
        return new(MoveX: Math.Clamp((aim - hand.Aim) / .0022f, -1, 1),
            Held: tick >= turn && tick < turn + hold ? PlayerButtons.Fire : 0,
            Pressed: tick == turn ? PlayerButtons.Fire : 0, Released: tick == turn + hold ? PlayerButtons.Fire : 0);
    }
}

/// <summary>The state on the wire: little-endian floats and small counts. A reader refuses anything out of range.</summary>
public sealed class RoundCodec : IStateCodec<Round>
{
    public const int Size = 6 + Round.Balls * 25 + Round.MaxPlayers * 23;

    public int Write(Round round, Span<byte> target)
    {
        int at = 0;
        target[at++] = (byte)round.Players;
        target[at++] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(target[at..], round.Ended);
        at += 4;
        foreach (ref readonly var ball in (ReadOnlySpan<Ball>)round.Ball)
        {
            target[at++] = ball.Thrown ? (byte)1 : (byte)0;
            foreach (float value in (ReadOnlySpan<float>)[ball.At.X, ball.At.Y, ball.At.Z, ball.Velocity.X, ball.Velocity.Y, ball.Velocity.Z])
            {
                BinaryPrimitives.WriteSingleLittleEndian(target[at..], value);
                at += 4;
            }
        }
        foreach (ref readonly var hand in (ReadOnlySpan<Hand>)round.Hand)
        {
            foreach (float value in (ReadOnlySpan<float>)[hand.Aim, hand.Loft, hand.Turn, hand.Lift])
            {
                BinaryPrimitives.WriteSingleLittleEndian(target[at..], value);
                at += 4;
            }
            BinaryPrimitives.WriteInt32LittleEndian(target[at..], hand.Charge);
            at += 4;
            target[at++] = (byte)hand.Loose;
            target[at++] = (byte)hand.Left;
            target[at++] = 0;
        }
        return at;
    }

    public bool TryRead(ReadOnlySpan<byte> payload, out Round round)
    {
        round = default;
        if (payload.Length != Size || payload[0] is < 1 or > Round.MaxPlayers || payload[1] != 1) return false;
        round.Players = payload[0];
        round.Ended = BinaryPrimitives.ReadInt32LittleEndian(payload[2..]);
        bool valid = round.Ended is >= 0 and <= Rules.Limit;
        int at = 6;
        foreach (ref var ball in (Span<Ball>)round.Ball)
        {
            valid &= payload[at] <= 1;
            ball.Thrown = payload[at++] == 1;
            ball.At = new(Next(payload, 20), Next(payload, 20), Next(payload, 20));
            ball.Velocity = new(Next(payload, 60), Next(payload, 60), Next(payload, 60));
        }
        foreach (ref var hand in (Span<Hand>)round.Hand)
        {
            (hand.Aim, hand.Loft) = (Next(payload, Rules.MaxAim), Next(payload, Rules.MaxLoft));
            (hand.Turn, hand.Lift) = (Next(payload, 1), Next(payload, 1));
            hand.Charge = BinaryPrimitives.ReadInt32LittleEndian(payload[at..]);
            (hand.Loose, hand.Left) = (payload[at + 4], payload[at + 5]);
            valid &= hand.Charge is >= 0 and <= Rules.Limit && hand.Loose < Rules.Patience && hand.Left <= Round.Each && payload[at + 6] == 0;
            at += 7;
        }
        return valid;

        float Next(ReadOnlySpan<byte> bytes, float limit)
        {
            float value = BinaryPrimitives.ReadSingleLittleEndian(bytes[at..]);
            at += 4;
            // Also false for NaN.
            valid &= MathF.Abs(value) <= limit;
            return value;
        }
    }
}
