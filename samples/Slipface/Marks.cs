using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>What the wheels leave for the eye: clouds of dust, clods and the prints of the tires. The rules never read it.</summary>
internal sealed class Marks
{
    public enum Kind { Sand, Mud, Snow, Smoke }

    /// <summary>Something in the air. Its place follows from its age, so every picture of a tick is the same.</summary>
    public readonly record struct Puff(int Tick, Vector3 At, Vector3 Way, float Size, float Life, float Thick, Kind Kind, bool Clod);

    /// <summary>A step of a tire: the middle of the print, half its width to the left and how firm it is. A gap starts a new trail.</summary>
    public readonly record struct Step(Vector3 At, Vector3 Side, float Firm, float Along, Kind Kind, bool Gap);

    /// <summary>The oldest steps go away this many at a time, and the view draws them in pieces of that size.</summary>
    public const int Piece = 60;
    private const int Longest = 7 * Piece;

    public readonly List<Puff> Puffs = [];
    public readonly List<Step>[] Trails = [[], []];
    public int Changes { get; private set; }

    public void Clear()
    {
        Puffs.Clear();
        foreach (var trail in Trails) trail.Clear();
        Changes++;
    }

    public void Advance(ProjectGame game)
    {
        int tick = game.Tick;
        if (tick % 30 == 0) Puffs.RemoveAll(p => tick - p.Tick > p.Life * 60);
        var truck = game.Vehicle;
        var body = truck.Body;
        var forward = truck.Forward;
        for (int i = 0; i < truck.WheelCount; i++)
        {
            var wheel = truck.Wheel(i);
            if (!wheel.Grounded) { if (i > 1) Break(i - 2); continue; }
            var spot = game.Loose.At(wheel.Point.X, wheel.Point.Z);
            var kind = spot.Material?.Name switch { "sand" => Kind.Sand, "mud" => Kind.Mud, "snow" => Kind.Snow, _ => Kind.Smoke };
            if (i > 1) Print(i - 2, game, wheel.Point, forward, spot, kind);
            if (kind == Kind.Smoke || (tick + i) % 2 != 0) continue;
            float slip = MathF.Abs(wheel.Slip), speed = MathF.Abs(truck.Speed), power = slip * .55f + MathF.Max(0, speed - 1.5f) * (kind == Kind.Mud ? .05f : .12f);
            if (power < .22f) continue;
            float R(int salt) => SeededNoise.At(tick, i, salt, 77);
            var side = Vector3.Cross(Vector3.UnitY, forward);
            float throwing = -MathF.Sign(wheel.Slip == 0 ? 1 : wheel.Slip) * MathF.Min(slip, 7);
            var from = wheel.Point - forward * .3f + side * ((R(1) - .5f) * .5f) + new Vector3(0, .12f, 0);
            if (kind != Kind.Mud && Puffs.Count < 500)
                Puffs.Add(new(tick, from, body.Velocity * .30f + forward * (throwing * .22f) + side * ((R(2) - .5f) * 1.6f) + new Vector3(0, .5f + MathF.Min(1.6f, power * .5f) * R(3), 0),
                    .24f + .24f * R(4), 1.1f + 1.5f * R(5), Math.Clamp(power * .11f, .03f, kind == Kind.Snow ? .13f : .20f), kind, false));
            // Clods fly off a tread that slips.
            int clods = slip > 1.2f || kind == Kind.Mud && speed > 4 ? 2 : slip > .5f ? 1 : 0;
            for (int k = 0; k < clods && Puffs.Count < 700; k++)
                Puffs.Add(new(tick, from, body.Velocity * .55f + forward * (throwing * (.35f + .5f * R(6 + k))) + side * ((R(8 + k) - .5f) * 2.2f) + new Vector3(0, 1.1f + 2.4f * R(10 + k), 0),
                    .018f + .04f * R(12 + k) * R(14 + k), .8f, 1, kind, true));
        }
    }

    /// <summary>A shower of sand from the spade.</summary>
    public void Throw(int tick, Vector3 at, Vector3 side, Kind kind)
    {
        for (int k = 0; k < 16; k++)
        {
            float R(int salt) => SeededNoise.At(tick, k, salt, 78);
            Puffs.Add(new(tick, at + side * (.3f * R(0)), side * (1.6f + 2 * R(1)) + new Vector3(R(2) - .5f, 1.4f + 1.8f * R(3), R(4) - .5f), k < 3 ? .22f : .02f + .05f * R(5) * R(6), k < 3 ? 1.2f : .9f, .3f, kind, k >= 3));
        }
    }

    private void Break(int trail)
    {
        if (Trails[trail] is [.., { Gap: false } last] list) list[^1] = last with { Gap = true };
    }

    private void Print(int trail, ProjectGame game, Vector3 at, Vector3 forward, LooseSpot spot, Kind kind)
    {
        var list = Trails[trail];
        var flat = Vector3.Normalize(forward with { Y = 0 });
        float along = 0;
        if (list.Count > 0)
        {
            float away = Vector3.Distance(list[^1].At with { Y = 0 }, at with { Y = 0 });
            if (away < .22f) return;
            if (away > 1.5f) Break(trail);
            along = list[^1].Along + away;
        }
        float firm = kind switch { Kind.Smoke => 0, Kind.Sand => .75f, _ => 1 } * Math.Clamp(spot.Pressed * 8 + .35f, 0, 1);
        list.Add(new(at, Vector3.Cross(Vector3.UnitY, flat) * (game.Pressure.Width * .5f), firm, along, kind, false));
        if (list.Count > Longest) list.RemoveRange(0, Piece);
        Changes++;
    }

    public void Write(BinaryWriter w)
    {
        w.Write(Puffs.Count);
        foreach (var p in Puffs) { w.Write(p.Tick); V(p.At); V(p.Way); w.Write(p.Size); w.Write(p.Life); w.Write(p.Thick); w.Write((byte)p.Kind); w.Write(p.Clod); }
        foreach (var trail in Trails)
        {
            w.Write(trail.Count);
            foreach (var s in trail) { V(s.At); V(s.Side); w.Write(s.Firm); w.Write(s.Along); w.Write((byte)s.Kind); w.Write(s.Gap); }
        }
        void V(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
    }

    public void Read(BinaryReader r)
    {
        Clear();
        for (int n = r.ReadInt32(); n > 0; n--) Puffs.Add(new(r.ReadInt32(), V(), V(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), (Kind)r.ReadByte(), r.ReadBoolean()));
        foreach (var trail in Trails)
            for (int n = r.ReadInt32(); n > 0; n--) trail.Add(new(V(), V(), r.ReadSingle(), r.ReadSingle(), (Kind)r.ReadByte(), r.ReadBoolean()));
        Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
