using System.Buffers.Binary;

namespace Picket;

// The simulation knows nothing about Mantis. It could run on a dedicated server, inside client
// prediction or in another engine. It only consumes TickCommand, which it encodes itself.

/// <summary>Button actions, in the order of their bits in <see cref="TickCommand.Held"/>.</summary>
public enum Act : byte
{
    Jump, Crouch, Prone, Sprint, Walk, LeanLeft, LeanRight, Fire, Aim, Reload, Melee, Grenade, Interact, Use,
    Inventory, Map, Scoreboard, Chat, Pause, NextWeapon, PreviousWeapon, SelectWeapon, Zeroing, FireMode,
    Flashlight, HoldBreath, Ping, Emote, Bandage, DropItem, VoiceChat
}

/// <summary>A payload action and its value, such as weapon slot 3 or one zeroing step up.</summary>
public readonly record struct Trigger(Act Action, int Payload);

/// <summary>
/// One tick of input. Movement is quantised to hundredths and look to milliradians so the encoding is exact.
/// A real game would send this to its server and keep it for prediction and replays.
/// </summary>
public sealed record TickCommand
{
    public sbyte MoveX { get; init; }
    public sbyte MoveY { get; init; }
    public short LookX { get; init; }
    public short LookY { get; init; }
    public uint Held { get; init; }
    public uint Pressed { get; init; }
    public Trigger[] Triggers { get; init; } = [];

    public static TickCommand Idle { get; } = new();

    public bool IsHeld(Act action) => (Held & 1u << (int)action) != 0;
    public bool WasPressed(Act action) => (Pressed & 1u << (int)action) != 0;

    public bool IsIdle => MoveX == 0 && MoveY == 0 && LookX == 0 && LookY == 0 && Held == 0 && Pressed == 0 && Triggers.Length == 0;

    /// <summary>Encode as 15 bytes plus 5 per trigger.</summary>
    public byte[] Encode()
    {
        if (Triggers.Length > 255) throw new InvalidOperationException("Too many triggers in one tick.");
        var data = new byte[15 + Triggers.Length * 5];
        data[0] = (byte)MoveX;
        data[1] = (byte)MoveY;
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(2), LookX);
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(4), LookY);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(6), Held);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(10), Pressed);
        data[14] = (byte)Triggers.Length;
        for (int i = 0; i < Triggers.Length; i++)
        {
            data[15 + i * 5] = (byte)Triggers[i].Action;
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(16 + i * 5), Triggers[i].Payload);
        }
        return data;
    }

    public static TickCommand Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length < 15 || data.Length != 15 + data[14] * 5) throw new InvalidDataException("Malformed command.");
        var triggers = new Trigger[data[14]];
        for (int i = 0; i < triggers.Length; i++)
        {
            byte action = data[15 + i * 5];
            if (!Enum.IsDefined((Act)action)) throw new InvalidDataException("Unknown action in command.");
            triggers[i] = new((Act)action, BinaryPrimitives.ReadInt32LittleEndian(data[(16 + i * 5)..]));
        }
        return new()
        {
            MoveX = (sbyte)data[0], MoveY = (sbyte)data[1],
            LookX = BinaryPrimitives.ReadInt16LittleEndian(data[2..]), LookY = BinaryPrimitives.ReadInt16LittleEndian(data[4..]),
            Held = BinaryPrimitives.ReadUInt32LittleEndian(data[6..]), Pressed = BinaryPrimitives.ReadUInt32LittleEndian(data[10..]),
            Triggers = triggers
        };
    }
}

/// <summary>Something that happened during a tick, for the presentation to show or play. Target is -1 unless a target fell.</summary>
public readonly record struct SimEvent(SimEventKind Kind, int Target = -1);

public enum SimEventKind { Shot, Empty, Hit, Reload, Jump, Land }

/// <summary>A sentry walking a fenced yard with five pop-up targets, stepped at a fixed rate.</summary>
public sealed class Sim
{
    public const int TicksPerSecond = 60;
    private const double Dt = 1.0 / TicksPerSecond;
    public static readonly (double X, double Z)[] Targets = [(-6, 14), (-2, 18), (3, 16), (7, 12), (0, 24)];

    public int Tick { get; private set; }
    public double X { get; private set; }
    public double Z { get; private set; }
    public double Height { get; private set; }
    private double _rise;
    public double Yaw { get; private set; }
    public double Pitch { get; private set; }
    public int Lean { get; private set; }
    public bool Crouched { get; private set; }
    public bool Prone { get; private set; }
    public bool Aiming { get; private set; }
    public bool Paused { get; private set; }
    public bool Flashlight { get; private set; }
    public int Weapon { get; private set; } = 1;
    public int Zeroing { get; private set; } = 100;
    public int FireMode { get; private set; }
    public int Ammo { get; private set; } = 30;
    public int Shots { get; private set; }
    public int Emote { get; private set; }
    public bool[] Hit { get; } = new bool[Targets.Length];
    /// <summary>Metres moved on the ground during the last tick, for footsteps.</summary>
    public double Moved { get; private set; }
    /// <summary>What happened during the last tick, in order.</summary>
    public List<SimEvent> Events { get; } = [];
    /// <summary>How often each button action was pressed, which a test reads to check every binding.</summary>
    public int[] Presses { get; } = new int[Enum.GetValues<Act>().Length];
    private ulong _hash = 14695981039346656037;

    /// <summary>FNV-1a over every encoded command, to compare runs cheaply.</summary>
    public ulong CommandHash => _hash;

    public void Step(TickCommand command)
    {
        foreach (byte b in command.Encode()) _hash = (_hash ^ b) * 1099511628211;
        Tick++;
        Events.Clear();
        Moved = 0;
        for (int i = 0; i < Presses.Length; i++)
            if (command.WasPressed((Act)i)) Presses[i]++;
        if (command.WasPressed(Act.Pause)) Paused = !Paused;
        if (Paused) return;

        Yaw += command.LookX / 1000.0;
        Pitch = Math.Clamp(Pitch + command.LookY / 1000.0, -1.4, 1.4);
        if (command.WasPressed(Act.Crouch)) (Crouched, Prone) = (!Crouched, false);
        if (command.WasPressed(Act.Prone)) (Prone, Crouched) = (!Prone, false);
        Lean = (command.IsHeld(Act.LeanRight) ? 1 : 0) - (command.IsHeld(Act.LeanLeft) ? 1 : 0);
        Aiming = command.IsHeld(Act.Aim);
        if (command.WasPressed(Act.Flashlight)) Flashlight = !Flashlight;
        if (command.WasPressed(Act.FireMode)) FireMode = (FireMode + 1) % 3;
        if (command.WasPressed(Act.NextWeapon)) Weapon = Weapon % 5 + 1;
        if (command.WasPressed(Act.PreviousWeapon)) Weapon = (Weapon + 3) % 5 + 1;
        foreach (var trigger in command.Triggers)
            switch (trigger.Action)
            {
                case Act.SelectWeapon when trigger.Payload is >= 1 and <= 5: Weapon = trigger.Payload; break;
                case Act.Zeroing: Zeroing = Math.Clamp(Zeroing + trigger.Payload, 100, 800); break;
                case Act.Emote: Emote = trigger.Payload; break;
            }
        if (command.WasPressed(Act.Reload))
        {
            Ammo = 30;
            Events.Add(new(SimEventKind.Reload));
        }

        double speed = Prone ? .8 : Crouched ? 1.6 : command.IsHeld(Act.Sprint) ? 6 : command.IsHeld(Act.Walk) ? 1.8 : 3.6;
        double mx = command.MoveX / 100.0, my = command.MoveY / 100.0;
        double length = Math.Max(1, Math.Sqrt(mx * mx + my * my));
        double sin = Math.Sin(Yaw), cos = Math.Cos(Yaw);
        double x = X, z = Z;
        X = Math.Clamp(X + (mx * cos + my * sin) / length * speed * Dt, -10, 10);
        Z = Math.Clamp(Z + (my * cos - mx * sin) / length * speed * Dt, -4, 28);
        if (Height == 0) Moved = Math.Sqrt((X - x) * (X - x) + (Z - z) * (Z - z));
        if (command.WasPressed(Act.Jump) && Height == 0 && !Prone)
        {
            _rise = 4.2;
            Events.Add(new(SimEventKind.Jump));
        }
        if (Height > 0 || _rise > 0)
        {
            Height = Math.Max(0, Height + _rise * Dt);
            _rise = Height == 0 ? 0 : _rise - 9.8 * Dt;
            if (Height == 0) Events.Add(new(SimEventKind.Land));
        }

        if (command.WasPressed(Act.Fire) && Ammo == 0) Events.Add(new(SimEventKind.Empty));
        if (command.WasPressed(Act.Fire) && Ammo > 0)
        {
            Events.Add(new(SimEventKind.Shot));
            Ammo--;
            Shots++;
            // The nearest standing target within a quarter metre of the line of fire falls.
            int best = -1;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < Targets.Length; i++)
            {
                if (Hit[i]) continue;
                double dx = Targets[i].X - X, dz = Targets[i].Z - Z;
                double along = dx * sin + dz * cos, across = Math.Abs(dx * cos - dz * sin);
                if (along > 0 && across < .35 && along < bestDistance) (best, bestDistance) = (i, along);
            }
            if (best >= 0)
            {
                Hit[best] = true;
                Events.Add(new(SimEventKind.Hit, best));
            }
        }
    }
}
