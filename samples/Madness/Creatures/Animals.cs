using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A penguin: a small one at the shore, or one of the six-foot blind white ones in the deep. Acts: "call", "fear", "sleep", "peck", "bite", "preen",
/// "slip" (it falls on its belly and slides), "bow" (two of them greet each other) and "dead". It waddles by itself, as fast as it is moved, and turns its head toward what it hears.
/// </summary>
internal sealed class Penguin(string id, Vector3 feet, float yaw = 0, bool blind = false) : Being(id, feet, yaw)
{
    public override float Tall => blind ? 1.85f : .7f;
    public override float Girth => blind ? .34f : .15f;
    protected override (float, Vector3) Grey => (blind ? .75f : .3f, blind ? new(.85f, .84f, .80f) : new(.10f, .11f, .13f));
    private static int Seed(string id) { int h = 7; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }

    /// <summary>What it listens to. Without it, a blind one listens to the player who comes near.</summary>
    public Vector3? Hark { get; set; }
    /// <summary>How wet it is, from 0 to 1.</summary>
    public float Wet { get; set; }

    /// <summary>A step to there, or beside it when a rock or a wall begins there: with such legs nobody climbs. Where no side is free, one of a flock stays, and a bird on its own goes on anyway, because somebody may wait for it.</summary>
    public Vector3 Tread(World world, Vector3 to)
    {
        var way = to - Feet; way.Y = 0; float step = Length(way); if (!blind || step < 1e-4f) return world.Level.Floor(to); way = Scale(way, 1 / step);
        foreach (float turn in (ReadOnlySpan<float>)[0, .7f, -.7f, 1.4f, -1.4f])
        {
            var (s, c) = SinCos(turn); var side = new Vector3(way.X * c - way.Z * s, 0, way.X * s + way.Z * c); var on = world.Level.Floor(Feet + Scale(side, step));
            if (on.Y < Highest && on.Y < Feet.Y + (Flocks ? .004f + step * .6f : .2f) && world.Level.Floor(Feet + Scale(side, .4f)).Y < Feet.Y + .28f && world.Level.Sees(Feet + new Vector3(0, .9f, 0), Feet + Scale(side, .4f) + new Vector3(0, .9f, 0))) return on;
        }
        if (!Flocks) return world.Level.Floor(to); Way.Clear(); return world.Level.Floor(Feet);
    }
    /// <summary>Is it one of a flock?</summary>
    public bool Flocks { get; init; }
    /// <summary>No step leads higher than this, so that nobody creeps up the foot of a column.</summary>
    public float Highest { get; set; } = float.MaxValue;
    protected override Vector3 Settle(World world, Vector3 at) => Tread(world, at);

    public override void Tick(World world)
    {
        base.Tick(world); if (!blind && !Dead && !Foe && Whom == null) Stroll(world); var eye = world.Hero.Eye; float far = Length(eye - Head); _motion.Tick(new(Feet, Yaw, Doing, Since, Hark ?? (far < (blind ? 7 : 4) ? eye : null), Dead, blind), at => world.Level.Floor(at, .5f, 1));
    }
    // The small ones have never seen a man, and come to look at him. They stop a few steps away, and hop aside for his boots.
    private Vector3 _home = feet; private int _age; private string? _mood;
    private void Stroll(World world)
    {
        _age++; if (_rises > 0) { if (--_rises == 0) { Face(null); Act(_mood = null); } return; } if (Doing != null && Doing != _mood) return; var hero = world.Hero.Feet; float far = Length(hero - Feet); int seed = Seed(Id), beat = _age + seed * 37;
        if (far < 1.4f) { Act(_mood = null); var away = Feet - hero; away.Y = 0; float long_ = MathF.Max(.05f, Length(away)); Go(1.1f, Shore(world, Feet + Scale(away, 1.6f / long_))); return; }
        if (far > 4.5f && _file >= 0 && (world.Tick / 2100 + _file / Row) % 3 == 1) { March(world); return; }
        if (!Arrived && Speed > .3f && (_age + seed * 131) % 2600 == 0) { Slip(world); return; }
        if (beat % 240 != 0 || !Arrived) return; int what = (seed + beat / 240 * 7) % 10;
        if (far < 12 && what < 7) { if (far > 3.4f + seed % 5 * .35f) { Act(_mood = null); var toward = hero - Feet; toward.Y = 0; Go(.42f, Shore(world, Feet + Scale(toward, MathF.Min(2.2f, far - 2.8f) / far))); } else Act(_mood = what == 3 ? "call" : null); return; }
        if (what < 4) { Act(_mood = null); var (s, c) = SinCos(beat / 240 * 2.4f + seed); Go(.35f, Shore(world, _home + new Vector3(s * 2.4f, 0, c * 2.4f))); } else if (what is 8 or 9 && Greet(world)) { } else Act(_mood = what switch { 4 or 5 => "preen", 6 => "call", 7 => "peck", 8 => "sleep", _ => null });
    }
    private int _rises;
    // It slides on for half a second in the way it went, and whoever stands near looks at it.
    private void Slip(World world)
    {
        var (s, c) = SinCos(Yaw); _rises = 200; Act(_mood = "slip"); Go(.75f, Shore(world, Feet + new Vector3(s * .7f, 0, -c * .7f))); world.Say("squawk", Head, default, .5f, Id);
        foreach (var being in world.Beings) if (being is Penguin { _rises: 0, Arrived: true, Dead: false } other && other != this && Length(other.Feet - Feet) < 4) { other._rises = 130; other.Act(other._mood = null); other.Face(() => Feet); }
    }
    // Two that stand near each other and have nothing to do.
    private bool Greet(World world)
    {
        foreach (var being in world.Beings) if (being is Penguin { _rises: 0, Arrived: true, Dead: false } other && other != this && other.Tall == Tall && Length(other.Feet - Feet) is > .3f and < 1.5f) { foreach (var (one, two) in ((Penguin, Penguin)[])[(this, other), (other, this)]) { one._rises = 336; one.Stop(); one.Face(() => two.Feet); one.Act(one._mood = "bow"); } return true; }
        return false;
    }
    // Now and then four of them have somewhere to go. They walk one behind the other, and nobody knows why it is there.
    private const int Row = 4; private readonly int _file = int.TryParse(id[(id.LastIndexOf('-') + 1)..], out int n) ? n : -1;
    private void March(World world)
    {
        if (world.Tick % 12 != 0) return; if (Doing != null) Act(_mood = null);
        if (_file % Row == 0) { if (!Arrived) return; var (s, c) = SinCos(world.Tick / 540 * 2.1f + _file); Go(.46f, Shore(world, _home + new Vector3(s * 9, 0, c * 6))); return; }
        if (world.Find<Penguin>($"penguin-{_file - 1}") is not { Dead: false } ahead) return; var (hs, hc) = SinCos(ahead.Yaw); var place = ahead.Feet - new Vector3(hs, 0, -hc) * .62f; float off = Length((place - Feet) with { Y = 0 }); if (off > .12f) Go(MathF.Min(.95f, .30f + off * .4f), Shore(world, place)); else Stop();
    }
    private Vector3 Shore(World world, Vector3 at) { var floor = world.Level.Floor(at, .6f, 1); return floor.Y < .2f ? Feet : floor; }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _motion.Jolt(hit.Way); _blood = MathF.Min(1, _blood + .4f); return felt; }

    private readonly BirdMotion _motion = new(Seed(id)); private readonly SkinPose?[] _poses = new SkinPose?[3]; private readonly float _own = Seed(id) * .37f % 1; private float _blood;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, sight.Blend); float far = Vector3.Distance(at, sight.Eye), turn = to.Turn - from.Turn, size = Tall / BirdBody.Tall; if (far > 500) return; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        int kind = far < 1.5f * size + .7f ? 0 : far < 16 * size + 2 ? 1 : 2; var pose = _poses[kind] ??= BirdLook.Of(!blind, kind).CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        // No two are as tall or as fat.
        float high = size * (.94f + .11f * _own), wide = size * (blind ? .92f + .16f * (_own * 7 % 1) : 1.12f); pose.AddTo(scene, Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at), new(blind ? 0 : 1, _blood, Wet, _own)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id };
    }
}
