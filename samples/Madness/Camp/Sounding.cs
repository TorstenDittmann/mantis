using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A row of pillars that bars the way. One of them carries nothing. All others carry the roof.</summary>
/// <param name="middle">Its middle on the floor.</param>
/// <param name="way">The way that leads through it.</param>
/// <param name="free">Which one can be taken, counted from the left.</param>
internal sealed class Gate(string name, Vector3 middle, Vector3 way, int count, int free)
{
    public const float Apart = .82f, Thick = .19f;
    public string Name { get; } = name; public Vector3 Middle { get; } = middle; public Vector3 Way { get; } = Scale(way, 1 / Length(way)); public int Free { get; } = free;
    /// <summary>How often each was struck hard. Two blows break it.</summary>
    public int[] Struck { get; } = new int[count]; public int[] Bodies { get; } = new int[count];
    public int Count => Struck.Length; public bool Open { get { foreach (int n in Struck) if (n > 1) return true; return false; } }
    public Vector3 Foot(int i) => Middle + Scale(new Vector3(-Way.Z, 0, Way.X), (i - (Count - 1) / 2f) * Apart);
}

/// <summary>
/// Knock on the pillars and listen. A light tap makes a free one ring like a glass, and what hangs on it trembles. One that carries the roof sounds dull, and dust comes down.
/// A hard blow breaks it, and the wrong one brings a part of the roof with it.
/// </summary>
internal sealed class Sounding(Hollow hollow, Gate gate) : Handwork(gate.Middle + new Vector3(0, 1.58f, 0), "Knock on the pillars")
{
    public float Drawn { get; private set; } private int _wait, _hit = -1, _taps, _answer; private float _back; private Vector3 _shaft, _face, _wasShaft, _wasFace; private readonly bool[] _heard = new bool[gate.Count];
    protected override float Near => 1.02f; protected override float Bows => .5f; protected override float Reach => 1.25f;
    private Vector3 Spot(World world, int i) { var foot = gate.Foot(i); var to = world.Hero.Eye - foot; to.Y = 0; float y = Math.Clamp(world.Hero.Eye.Y + (float)Math.Tan(world.Hero.Pitch) * Length(to), foot.Y + .7f, foot.Y + 1.75f); return foot + Scale(to, Gate.Thick / MathF.Max(.1f, Length(to))) + new Vector3(0, y - foot.Y, 0); }
    /// <summary>The pillar before the eyes, or -1.</summary>
    public int Aim(World world) { int best = -1; float near = .36f; for (int i = 0; i < gate.Count; i++) { if (gate.Struck[i] > 1) continue; float off = Off(world, Spot(world, i)); if (off < near) (near, best) = (off, i); } return best; }

    protected override void Work(World world, in PlayerCommand command)
    {
        if (_answer > 0 && --_answer == 0) world.Say("knock", hollow.Far, default, 1, "answer", "far");
        if (_wait > 0) { _wait--; if (_wait == 0 && _hit >= 0) _hit = -1; return; }
        if (Age > 30 && Pressed(command, PlayerButtons.Interact)) { world.Be(new Walk()); return; }
        if (Held(command, PlayerButtons.Fire)) { Drawn = MathF.Min(1, Drawn + World.Dt / .6f); return; } if (Drawn <= 0) return;
        float force = Drawn; Drawn = 0; _wait = 16; int i = Aim(world); _hit = i; world.Hero.Feel.Push(new(0, -.012f, -.03f * force), new(-.07f * force, 0, 0)); if (i < 0) { world.Say("swing", world.Hero.Eye, world.Hero.Forward, force, "hero"); return; }
        var at = Spot(world, i); bool free = i == gate.Free; var out_ = Scale(world.Hero.Forward, -1); _heard[i] = true;
        if (force < .62f)
        {
            // Somewhere in the dark something knocks as well, once, and too late.
            world.Say("knock", at, out_, .5f + force, "hero", free ? "rings" : "dull"); if (++_taps == 3 && gate.Name == "narrow") _answer = 105; hollow.Quiver(world, at, free);
            if (!free) { var roof = gate.Foot(i); hollow.Fall.Puff(roof with { Y = hollow.High(roof.X, roof.Z) - .05f }, .12f); } return;
        }
        world.Say("strike", at, out_, force, "hero", free ? "rings" : "dull"); hollow.Fall.Puff(at, .2f); if (++gate.Struck[i] < 2) { if (!free) { world.Say("creak", at + Vector3.UnitY, -Vector3.UnitY, 1, "roof", "stone"); hollow.Warn(world, gate.Foot(i)); } return; }
        hollow.Break(world, gate, i); if (!free) Flaw(world, "collapse", at); Share = 1;
    }
    // The head of the hammer on its way to the stone, and the hand that holds the shaft.
    private (Vector3 Hand, Vector3 Shaft, Vector3 Face) Pose(World world, float back)
    {
        var hero = world.Hero; var ahead = hero.Forward; int i = Aim(world); var at = i < 0 ? hero.Eye + ahead * .85f : Spot(world, i); float close = _hit >= 0 && _wait > 8 ? 1 - (_wait - 8) / 8f : _wait > 0 && _hit >= 0 ? _wait / 8f : 0; close = MathF.Sin(close * MathF.PI / 2);
        var hand = From(hero.Eye, ahead, new(.22f - .05f * close + .03f * back, -.24f + .12f * back + .05f * close, -.42f - .10f * close + .12f * back)); var rest = From(Vector3.Zero, ahead, new(-.18f, .80f, -.46f)); var up = From(Vector3.Zero, ahead, new(.10f, .75f, .62f)); var hit = Vector3.Normalize(at - ahead * .045f - hand);
        var shaft = Vector3.Normalize(Vector3.Lerp(Vector3.Lerp(rest, up, back), hit, close)); return (hand, shaft, ahead);
    }
    protected override void Arms(World world, Limbs limbs)
    {
        _back += (Drawn - _back) * .4f; var (hand, shaft, face) = Pose(world, _back); (_wasShaft, _wasFace) = _shaft == default ? (shaft, face) : (_shaft, _face); (_shaft, _face) = (shaft, face); var side = Vector3.Normalize(Vector3.Cross(shaft, face)); limbs.GripWorld(world, false, hand, shaft, side, quick: 6);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); if (_shaft == default) return; var shaft = Vector3.Normalize(Vector3.Lerp(_wasShaft, _shaft, sight.Blend)); var face = Vector3.Normalize(Vector3.Lerp(_wasFace, _face, sight.Blend)); var hand = world.Hero.Limbs.Hand(world, false, sight).Translation; Hammer.Draw(scene, IceAxe.Pose(hand + shaft * .03f, shaft, face));
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("fire", "Tap it, or hold and strike"), ("interact", "Step back")];
    public override PlayerCommand Guide(World world)
    {
        // Two of them are heard first. Then the free one is struck.
        int to = gate.Free; bool tries = false; for (int i = 0; i < gate.Count && !tries; i++) if (!_heard[i] && (i == gate.Free || i == (gate.Free + 1) % gate.Count)) (to, tries) = (i, true); var look = Walk.Toward(world, Spot(world, to)); if (Age < 34 || _wait > 0 || Off(world, Spot(world, to)) > .06f) return look; return look with { Held = Drawn < (tries ? .25f : .8f) ? PlayerButtons.Fire : 0 };
    }
}

/// <summary>A geologist's hammer: a square face on one side, a flat beak on the other, and a shaft of ash with a wrapped grip. The hand holds it at the origin.</summary>
internal static class Hammer
{
    private static (Finish, Mesh)[]? _parts;
    public static void Draw(Scene scene, Matrix4x4 at) { _parts ??= Make().Done(false, inside: true); foreach (var (finish, mesh) in _parts) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { FirstPerson = true, Id = $"hammer-{finish}" }); }
    private static Maker Make()
    {
        var m = new Maker(); Vector3 steel = Maker.Tone(0x9a9c9c), wood = Maker.Tone(0xa87a48); const float High = .255f;
        // The shaft is an oval that swells toward its end.
        m.Sheet(Finish.Timber, (u, v) => { var (s, c) = SinCos(u * MathF.Tau); float y = -.085f + v * (High + .10f), r = .0125f + .004f * MathF.Exp(-MathF.Pow((y + .06f) / .05f, 2)) - .002f * MathF.Exp(-MathF.Pow((y - .16f) / .05f, 2)); if (v < .015f) r *= .6f; return new(s * r, y, -c * r * 1.35f); }, new(.09f, .36f), 18, 30, wood);
        for (int k = 0; k < 14; k++) for (int i = 0; i < 12; i++) { Vector3 P(int j) { var (s, c) = SinCos(j / 12f * MathF.Tau); return new(s * .0152f, -.055f + k * .0062f + j * .0005f, -c * .0205f); } m.Beam(Finish.Rope, P(i), P(i + 1), .0060f, .0045f, Maker.Tone(0x6e5a40)); }
        // The head: a block with a neck and a square face toward -Z, and a beak that bends down behind.
        Vector2 Size(float z) => z < -.030f ? new(.0125f + .0025f * Math.Clamp((-.034f - z) / .01f, 0, 1), .0125f + .0025f * Math.Clamp((-.034f - z) / .01f, 0, 1)) : z < .02f ? new(.0135f, .0165f) : new(.0135f * (1 - .15f * (z - .02f) / .09f), .0165f * MathF.Max(.10f, 1 - (z - .02f) / .098f));
        m.Sheet(Finish.Iron, (u, v) => { float z = -.062f + v * .172f; var size = Size(z); if (v < .01f || v > .99f) size *= .15f; var (s, c) = SinCos(u * MathF.Tau); float a = MathF.Pow(MathF.Abs(c), .35f) * MathF.Sign(c), b = MathF.Pow(MathF.Abs(s), .35f) * MathF.Sign(s), bend = z > .02f ? -2.1f * (z - .02f) * (z - .02f) : 0; return new(a * size.X, High + b * size.Y + bend, z); }, new(.11f, .17f), 28, 40, steel);
        return m;
    }
}
