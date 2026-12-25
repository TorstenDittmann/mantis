using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A sledge dog. Acts: "sit", "lie", "sleep", "bark", "growl", "howl", "fear", "eat", "sniff", "pull", "listen" (with its head on one side), "greet", "play",
/// "hang" (in the air, its legs hang and kick; put its feet about .56 below its chest), "bite", "snap" and "dead". It walks, trots and gallops by itself, as fast as it is moved. The dog named "juno" is Juno: white with rust patches,
/// one dark ear, a dark ring around her brown left eye, and a blue right eye.
/// </summary>
internal sealed class Dog(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => .82f;
    public override float Girth => .28f;
    public override Style Style => Style.Dog;
    protected override (float, Vector3) Grey => (.35f, new(.36f, .33f, .30f));
    private static int Seed(string id) { int h = 11; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }
    private readonly int _seed = Seed(id);

    /// <summary>0 is Juno's. The others: 1 wolf grey, 2 black and white, 3 brown, 4 nearly black, 5 cream.</summary>
    public int Coat { get; init; } = id == "juno" ? 0 : 1 + Seed(id) % 5;
    /// <summary>How glad it is to see the player who comes near, from 0 to 1. The others are polite.</summary>
    public float Fond { get; set; } = id == "juno" ? 1 : .25f;
    /// <summary>What it looks at. Without it, it looks at the player who comes near.</summary>
    public Vector3? Watch { get; set; }
    /// <summary>How much snow lies in its fur, from 0 to 1.</summary>
    public float Snow { get; set; }

    public override void Tick(World world)
    {
        _turns = false; base.Tick(world); if (_turns) Look(_along, .35); if (_air && Speed < .01f && !Dead) Feet = Hops(world, Feet, default); var eye = world.Hero.Eye; float far = Length(eye - Head); Vector3? watch = Watch ?? (far < 7 ? eye : null);
        // Nobody told it anything: it sits, lies down, sniffs, listens, and turns a little to where it likes to look. Only the picture knows, the rules see it stand.
        bool free = Doing == null && !Foe && !Dead && Speed < .05f && Arrived && Whom == null; _still = free ? _still + 1 : 0; if (_still > 50 && far > 3.4f) { int turn = (world.Tick + _seed * 97) / (430 + _seed % 5 * 60); if (turn != _turned) (_turned, _mood, _began) = (turn, Moods[(turn * 7 + _seed) % Moods.Length], 0); _began++; } else (_mood, _turned) = (null, -1);
        float lean = _still > 50 ? ((_seed * 13 + Math.Max(0, _turned) * 5) % 11 - 5) * .11f : 0; _lean += (lean - _lean) * .03f;
        _motion.Tick(new(Feet, Yaw + _lean, _mood ?? Doing, _mood != null ? _began : Since, watch, Dead, far < 4 ? Fond : 0), at => world.Level.Floor(at, .5f, 1));
    }
    // It does not run into what stands in its way. It turns to the side that is open first, and follows what is there on that side, also back out of a corner, until the way is free and it is further than where it began.
    // What is lower than its head it jumps over.
    private int _aside, _round; private bool _turns, _air; private Vector3 _along, _met;
    protected override Vector3 Settle(World world, Vector3 at)
    {
        var way = (at - Feet) with { Y = 0 }; float step = Length(way); if (step < .002f || step > .5f) return base.Settle(world, at); way = Scale(way, 1 / step);
        bool Free(Vector3 to, float far) { var low = Feet + new Vector3(0, .9f, 0); var beside = Scale(new Vector3(-to.Z, 0, to.X), Girth * .8f); return world.Level.Sees(low, low + Scale(to, far)) && world.Level.Sees(low + beside, low + beside + Scale(to, far)) && world.Level.Sees(low - beside, low - beside + Scale(to, far)); }
        static Vector3 Turned(Vector3 way, double by) { var (s, c) = SinCos(by); return new(way.X * c - way.Z * s, 0, way.X * s + way.Z * c); }
        // Whoever finds no way around it for fifteen seconds goes straight on.
        if (_round > 900) { if (++_round > 960) (_aside, _round) = (0, 0); return Hops(world, at, way); }
        if (Free(way, 1.0f) && (_aside == 0 || Dot(Feet - _met, way) > .1f)) { (_aside, _round) = (0, 0); return Hops(world, at, way); }
        // It does not run around a tent to somebody who is just behind the canvas. It waits there.
        if (Whom != null && Length((Whom() - Feet) with { Y = 0 }) < 3.5f) { (_aside, _round) = (0, 0); return Feet; }
        if (_aside == 0) { for (int i = 1; i <= 6 && _aside == 0; i++) foreach (int side in (ReadOnlySpan<int>)[1, -1]) if (Free(Turned(way, side * i * .42), .8f)) { _aside = side; break; } (_met, _along) = (Feet, way); }
        // Along it, and round its end in a small bow.
        for (int i = 0; i < 12 && _aside != 0; i++) { var to = Turned(_along, _aside * (i == 0 ? -.10 : (i - 1) * .28)); if (!Free(to, .8f)) continue; _round++; (_along, _turns) = (to, true); return Hops(world, Feet + Scale(to, step), to); }
        _aside = 0; return Hops(world, at, way);
    }
    // The floor there. Before the edge of something low it rises already, and behind it it comes down like something with weight.
    private Vector3 Hops(World world, Vector3 at, Vector3 way)
    {
        var floor = base.Settle(world, at); float high = floor.Y, on = base.Settle(world, at + Scale(way, .7f)).Y - high; if (on is > .35f and < 1.0f && base.Settle(world, at + Scale(way, .15f)).Y - high < .06f) high += on;
        float off = high - Feet.Y; _air = high != floor.Y || MathF.Abs(off) >= .13f; return MathF.Abs(off) < .13f ? floor with { Y = high } : floor with { Y = Feet.Y + Math.Clamp(off, -.075f, .12f) };
    }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _motion.Jolt(hit.Way); _blood = Math.Min(1, _blood + .5f); return felt; }

    private static readonly string?[] Moods = [null, "sit", "lie", null, "sniff", "sit", "listen", "lie", null, "sit"]; private string? _mood; private int _still, _turned = -1, _began; private float _lean;

    // ---- How it looks

    private readonly HoundMotion _motion = new(Seed(id), id == "juno" ? 0 : 1 + Seed(id) / 5 % 3); private readonly SkinPose?[] _poses = new SkinPose?[4]; private float _blood;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, sight.Blend); float far = Vector3.Distance(at, sight.Eye), turn = to.Turn - from.Turn; if (far > 700) return; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        // A dog that runs is seen from behind and in motion, so its longest fur is only for the one at the knee.
        int kind = far < (Vector3.Distance(from.At, to.At) > .03f ? 1.7f : 3.4f) ? 0 : far < 11 ? 1 : far < 34 ? 2 : 3; var pose = _poses[kind] ??= (kind == 0 ? HoundLook.Near : kind == 1 ? HoundLook.Middle : kind == 2 ? HoundLook.Far : HoundLook.Speck).CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at), new(Coat, _blood * .98f + MathF.Floor(Math.Clamp(_motion.Dread, 0, 1) * 8), Snow, _seed * .37f % 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id };
        // Gedney's mother has knitted it for him.
        if (Id == "juno" && far < 60) Knitted.On(scene, _motion, sight.Blend, Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at));
    }
}
