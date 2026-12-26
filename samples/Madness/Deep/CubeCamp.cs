using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The way through the city to the round tower: a hall whose end is choked, a passage across which somebody has set out tins, and the cube of twenty feet
/// where somebody lives with what was ours. One of them is at home. Who comes with a light, or kicks a tin, finds an empty room and a lamp that still smokes.
/// Who comes in the dark can watch it.
/// </summary>
internal sealed class CubeCamp : Place
{
    /// <summary>Where the hall meets the side passage, the door of the cube, its middle and the door on its far side.</summary>
    public static readonly Vector3 Cross = new(0, 0, -40), Door = new(-22.6f, 0, -40), Middle = new(-26, 0, -40), Back = new(-26, 0, -43.4f);
    /// <summary>The lamp on the floor, which was on Lake's table, and the can that it was filled from.</summary>
    public static readonly Vector3 Lamp = new(-27.5f, .92f, -40.6f), Can = new(-28.1f, 0, -38.3f), Sketch = new(-26.0f, .012f, -39.3f), Tins = new(-24.8f, 0, -40.9f), Burnt = new(-26.0f, 0, -41.1f);
    /// <summary>How bright the lamp burns, from 0 to 1.</summary>
    public float Bright { get; set; } = 1;

    public CubeCamp(RoundTower tower)
    {
        var ways = tower.Ways; var mood = new RoomMood(.12f, .15f, .6f, .5f);
        var hall = ways.Passage("petrol-hall", new(0, 0, -16), new(0, 0, -35.7f), 3.4f, 3.9f, mood, 631); var cross = ways.Box("petrol-cross", new(-4.5f, 0, -44.4f), new(4.5f, 4.8f, -36.2f), mood, 632); ways.Door(hall, cross, new(0, 0, -35.95f));
        // The straight way on has come down. Whoever dragged something through here closed it behind him, or the roof did.
        var shut = ways.Passage("petrol-shut", new(0, 0, -44.9f), new(0, 0, -49), 3, 3.7f, mood, 633); ways.Door(cross, shut, new(0, 0, -44.65f)); _heap.Heap(new(0, 0, -45.6f), 1.9f, 3.0f, 46, 1.2f, 634).Heap(new(.3f, 0, -44.0f), 1.6f, 1.0f, 26, .7f, 635).Scatter(new(4.2f, 0, -36.6f), new(4.2f, 0, -44), -2.6f, 50, .24f, 636);
        var way = ways.Passage("petrol-way", new(-5, 0, -40), new(-22.3f, 0, -40), 2.8f, 3.7f, mood with { Frost = .05f }, 637); ways.Door(cross, way, new(-4.75f, 0, -40));
        // Six metres each way, as wide as high.
        var cube = ways.Box("petrol-cube", new(-29.05f, 0, -43.05f), new(-22.95f, 6.1f, -36.95f), mood with { Frost = 0, Courses = ["plain", "ornament", "plain", "plain", "ornament", "plain"] }, 638, .5f); _heap.Heap(new(-23.5f, 0, -42.5f), .7f, .5f, 16, .4f, 640); Sweep(); ways.Door(way, cube, new(-22.62f, 0, -40)); ways.Door(cube, tower.South, Back, 1.9f, 3.3f);
    }
    // The floor of the room is full of what has come down in half a million years. Somebody has swept a round place clean and pushed the stones to its rim.
    private void Sweep()
    {
        var middle = new Vector3(-26, 0, -40.1f); for (int i = 0; i < 420; i++)
        {
            float a = Maker.Hash(i, 71) * MathF.Tau, r = i < 190 ? 1.95f + .30f * Maker.Hash(i, 72) + .12f * MathF.Sin(a * 5) : 2.1f + 2.2f * MathF.Sqrt(Maker.Hash(i, 72)); var (s, c) = Exact.SinCos(a); var at = middle + new Vector3(r * c, 0, r * s); if (MathF.Abs(at.X - middle.X) > 2.95f || at.Z is < -42.95f or > -37.05f) continue;
            // Two ways through it, from door to door.
            if (at.X > -24.2f && MathF.Abs(at.Z + 40) < .75f || at.Z < -41.8f && MathF.Abs(at.X + 26) < .75f) continue; float size = (i < 190 ? .05f : .03f) + (i < 190 ? .15f : .22f) * MathF.Pow(Maker.Hash(i, 73), 3); _heap.Block(at + new Vector3(0, size * .24f, 0), size);
        }
    }
    private readonly Rubble _heap = new(); private readonly List<Thing> _tins = []; private Mesh[]? _tin; private readonly Litter _litter = new();
    public override IEnumerable<float> Load(World world) { var parts = new List<Mesh>(); foreach (var part in Finds.Opened()) { parts.Add(part); yield return parts.Count / 14f; } _tin = [.. parts]; foreach (float share in _litter.Load()) yield return .6f + .2f * share; foreach (float share in SledgeLook.Pack(["dynamite", "fuel", "bed"])) yield return .8f + .2f * share; }

    public override void Lay(World world, Level level)
    {
        level.Later.Enqueue(() => _heap.Lay(level)); level.Solid([RigidShape.Box(new(.27f, .18f, .19f))], Can + new Vector3(0, .18f, 0), null, Stuff.Metal);
        foreach (var (name, low, high, echo) in ((string, Vector3, Vector3, string)[])[("petrol-hall", new(-2, -1, -36), new(2, 5, -15), "tunnel"), ("petrol-cross", new(-5, -1, -50), new(5, 6, -36), "hall"), ("petrol-way", new(-22.6f, -1, -42), new(-4.6f, 5, -38), "tunnel"), ("petrol-cube", new(-29.5f, -1, -43.4f), new(-22.6f, 7, -36.5f), "hall")]) level.Zones.Add(new(name, low, high, echo) { Shelter = 1 });
        // Four rows of tins from wall to wall, the small ones on one side and the large ones on the other, a boot's width apart.
        _tins.Clear(); for (int row = 0; row < 4; row++) for (int k = 0; k < 4; k++) _tins.Add(level.Toys.Put($"tin-{row}-{k}", Sort.Tin, new(-9.2f - row * 3.1f, .061f, -38.95f - k * .70f + (row % 2) * .18f), row + k * .7f)); foreach (var tin in _tins) tin.Shows = (_, _) => { };
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.Distance(sight.Eye, Middle) > 45) return; _litter.Draw(scene); _heap.Draw(scene, () => DeepFinish.Stone(new(.2f, .1f, .6f, 0), .2f)); SledgeLook.Good(scene, "dynamite", Matrix4x4.CreateScale(1, 1.75f, 1) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(Lamp with { Y = 0 })); SledgeLook.Good(scene, "fuel", Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(Can)); SledgeLook.Good(scene, "bed", Matrix4x4.CreateRotationY(1.3f) * Matrix4x4.CreateTranslation(-28.2f, 0, -42.0f + 3.9f));
        // The box in the hands of physics is as high as a tin and stands on its middle.
        float blend = sight.Blend; if (_tin != null) { Instance[] where = [.. _tins.Where(t => !t.Gone).Select(t => new Instance(Matrix4x4.CreateScale(1.2f) * Matrix4x4.CreateTranslation(0, -.06f, 0) * t.Placed(blend), Vector4.One))]; foreach (var part in _tin) scene.Batches.Add(new(part, where) { Id = "tins" }); }
        float s = sight.Seconds, beat = .93f + .04f * MathF.Sin(s * 11) + .03f * MathF.Sin(s * 27.1f); Lantern.Draw(scene, Lamp, Bright, .3f); if (Bright > .01f) sight.Lights.Add(LocalLight.Point(Lamp + new Vector3(0, .05f, 0), new Vector3(1, .60f, .27f) * (15 * Bright * beat), 26) with { Shadows = true, Scatter = .7f, Specular = .6f });
        // What the walls of the room give back falls a little way into the passage.
        if (Bright > .01f) sight.Lights.Add(LocalLight.Point(Door + new Vector3(-.4f, 2.0f, 0), new Vector3(1, .62f, .32f) * (6.5f * Bright * beat), 19) with { Specular = .5f });
        // Enough of it reaches the tins that somebody without a torch can count them.
        if (Bright > .01f) foreach (float x in (ReadOnlySpan<float>)[-11, -17]) sight.Lights.Add(LocalLight.Point(new(x, 2.7f, -40), new Vector3(1, .62f, .32f) * (1.9f * Bright * beat), 8) with { Specular = .8f, Scatter = 0 });
    }
}

/// <summary>The one who is at home in the cube. It works, it listens when it hears something, and it goes when it has heard or seen enough, or when its work is done.</summary>
internal sealed class Dweller(OldOne it, CubeCamp camp)
{
    public OldOne Me { get; } = it;
    /// <summary>How sure it is that somebody comes, from 0 to 1.</summary>
    public float Sure { get; private set; }
    /// <summary>Whether it left because it noticed them, whether they saw it at its work, and whether it is gone.</summary>
    public bool Fled { get; private set; }
    public bool Seen { get; private set; }
    public bool Gone { get; private set; }
    private int _watched, _heard, _left; private bool _pipes;

    public void Tick(World world)
    {
        if (Gone) return; var hero = world.Hero; var racket = world.Level.Racket;
        if (_left > 0)
        {
            _left++; if (Fled) camp.Bright = MathF.Max(0, camp.Bright - .07f); if (Me.Feet.Z < CubeCamp.Back.Z - 6.5f || _left > 1500) { Gone = true; world.Beings.Remove(Me); } return;
        }
        var off = hero.Feet - Me.Feet; off.Y = 0; float far = Exact.Length(off); bool inside = hero.Feet.X < -4.4f && hero.Feet.Z is < -38 and > -42;
        // A light in the passage, running feet, a tin, and somebody in the door.
        if (hero.Lit && inside) Sure += .010f; if (hero.Speed > 2.9f && far < 24) Sure += .008f; if (racket.Tick > _heard && Exact.Length(racket.At - Me.Feet) < 24) { _heard = world.Tick; Sure += .16f + .012f * racket.Loud; world.Speak(Lines10.Tin); } if (inside && far < 5.2f) Sure += .012f;
        Sure = MathF.Max(0, Sure - .0025f);
        if (Sure >= 1) { Fled = true; Leave(world, 4.6f); world.Say("lamp-out", CubeCamp.Lamp, Vector3.UnitY, 1, Me.Id); world.Say("scrape", Me.Head, Vector3.UnitX, .8f, Me.Id, "stone"); world.Know("petrol.fled"); return; }
        // It works at one thing after the other. Halfway through it stops and listens for them all the same.
        if (inside && far < 15 && !hero.Lit) _watched++; if (_watched > 90 && !Seen) { Seen = true; world.Know("petrol.seen"); world.Play("wonder", .6f); }
        int t = _watched; (string act, Vector3 at) = Sure > .45f ? ("listen", hero.Eye) : t < 260 ? ("examine", CubeCamp.Can + new Vector3(.9f, 1.15f, -1.0f)) : t < 480 ? ("carve", CubeCamp.Sketch + new Vector3(.2f, .25f, 0)) : t < 660 ? ("warm", CubeCamp.Lamp + new Vector3(0, .35f, 0)) : ("pipe", hero.Eye);
        Me.Target = at; Me.Act(act); if (act == "pipe" && !_pipes) { _pipes = true; world.Say("pipe", Me.Head, Vector3.UnitY, .5f, Me.Id); } if (t > 800) Leave(world, 1.15f);
    }
    private void Leave(World world, float pace) { _left = 1; Me.Target = null; Me.Act(null); Me.Go(pace, world.Level.Floor(CubeCamp.Back + new Vector3(0, .5f, .9f)), world.Level.Floor(CubeCamp.Back + new Vector3(0, .5f, -2)), world.Level.Floor(CubeCamp.Back + new Vector3(0, .5f, -17))); }
}
