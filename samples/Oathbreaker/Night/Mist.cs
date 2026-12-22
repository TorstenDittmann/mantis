using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>Mist on the level floors of the ward, the crypt and the great hall. It parts around bodies and closes behind them.</summary>
internal sealed class Mist
{
    // Middle and half size on X and Z, floor, height, density, scale of the billows, own light, share of the light on the floor below.
    private static readonly (Vector4 Area, float Floor, float Tall, float Dense, float Scale, Vector3 Tone, float Share)[] Beds =
    [
        (new(0, (WardNorth + WardSouth) / 2, WardHalf, (WardSouth - WardNorth) / 2), 0, 1.15f, .55f, .24f, new(.020f, .026f, .040f), .55f),
        (new((VaultWest + CryptEast) / 2, (CryptNorth + StairNorth) / 2, (CryptEast - VaultWest) / 2, (StairNorth - CryptNorth) / 2), CryptFloor, .85f, .95f, .30f, new(.0035f, .0050f, .0070f), .75f),
        (new(0, (HallNorth + HallSouth) / 2, HallHalf, (HallSouth - HallNorth) / 2), HallFloor, .75f, .60f, .22f, new(.006f, .006f, .009f), .60f),
    ];

    private readonly Mesh _box; private readonly ShaderMaterial _look;
    private readonly Dictionary<string, (Vector2 Now, Vector2 Late, Vector2 LateBefore)> _wakes = [];

    public Mist(Assets assets)
    {
        _look = assets.Surface("night_mist").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, DepthTest = false, Cull = MaterialCull.Front, Fog = false, Order = -5 });
        _box = Geometry.Cube;
    }

    public void Reset() => _wakes.Clear();

    public void Tick(World world)
    {
        Follow(world.Hero); foreach (var foe in world.Foes) Follow(foe);
        void Follow(Fighter body)
        {
            var now = new Vector2(body.Feet.X, body.Feet.Z); if (!_wakes.TryGetValue(body.Id, out var w) || Vector2.DistanceSquared(w.Late, now) > 16) w = (now, now, now);
            _wakes[body.Id] = (now, w.Late + (now - w.Late) * .035f, w.Late);
        }
    }

    public void Draw(Scene scene, World world, in Sight sight, float thin)
    {
        var eye = sight.Eye; var hero = world.Hero.Feet;
        foreach (var bed in Beds)
        {
            // Only the floor one walks on, seen from inside its walls.
            if (MathF.Abs(hero.X - bed.Area.X) > bed.Area.Z + 1 || MathF.Abs(hero.Z - bed.Area.Y) > bed.Area.W + 1 || hero.Y < bed.Floor - 1 || hero.Y > bed.Floor + 3.5f || eye.Y > bed.Floor + 14 || eye.Y < bed.Floor - .5f) continue;
            Span<Vector4> wakes = [Away, Away, Away]; int n = 1; float blend = sight.Blend; wakes[0] = Wake(world.Hero, blend);
            foreach (var foe in world.Foes.OrderBy(f => Vector3.DistanceSquared(f.Feet, hero))) if (n < 3 && MathF.Abs(foe.Feet.Y - bed.Floor) < 2) wakes[n++] = Wake(foe, blend);
            var look = _look.With("bed", new Vector4(bed.Floor, bed.Tall, bed.Dense * thin, bed.Scale)).With("plot", bed.Area).With("tone", new Vector4(bed.Tone, bed.Share)).With("hero", wakes[0]);
            scene.Batches.Add(new(new Mesh(_box.Vertices, _box.Indices) { Shading = look }, [new(Matrix4x4.CreateScale(bed.Area.Z * 2, bed.Tall, bed.Area.W * 2) * Matrix4x4.CreateTranslation(bed.Area.X, bed.Floor + bed.Tall / 2, bed.Area.Y), wakes[1])])
                { Passes = RenderPass.Transparent, Data = [wakes[2]], Id = "mist" });
            return;
        }
    }

    private static readonly Vector4 Away = new(9999, 9999, 9999, 9999);
    private Vector4 Wake(Fighter body, float blend)
    {
        var now = Vector3.Lerp(body.Before, body.Feet, blend); if (!_wakes.TryGetValue(body.Id, out var w)) return Away;
        var late = Vector2.Lerp(w.LateBefore, w.Late, blend); return new(now.X, now.Z, late.X, late.Y);
    }
}
