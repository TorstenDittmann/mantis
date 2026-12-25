using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What there is between the tower and the plane in the last chapter: the prints of two men who went the other way this morning, half blown over, something broad
/// that has crossed them since, the snow that falls from the walls when the ground trembles, and what comes over the roof of a house beside the street.
/// </summary>
internal sealed class LongStreet(Vector3[] way) : Place
{
    private const int Falls = 90; private readonly PuffField _snow = new(Falls, new() { Erosion = .7f, Translucency = .8f, Billows = 2.4f }); private readonly List<(Vector3 From, Vector3 To)> _edges = []; private Vector3[] _over = []; private int _shaken = -1, _tick; private Shoggoth? _it; private float _went;
    /// <summary>The tremor, or the visitor on the roof, is over or has begun.</summary>
    public bool Shook => _shaken >= 0;
    public bool Came { get; private set; }

    public void Set() { (_shaken, _it, _went, Came) = (-1, null, 0, false); }
    public void Clear() => _edges.Clear();
    /// <summary>A house beside the street. Snow lies along its upper edge, and one of them has a roof that something can come over.</summary>
    public void House(Vector3 low, Vector3 high, bool visited)
    {
        float x = low.X < 0 ? high.X : low.X; _edges.Add((new(x, high.Y, low.Z), new(x, high.Y, high.Z))); if (!visited) return; float y = high.Y + .2f, near = high.X - 3, far = low.X - 1.5f, z = (low.Z + high.Z) / 2;
        _over = [new(low.X - 16, low.Y + 3, z + 1), new(far - 2, y - 3, z), new(far + 2, y, z), new(near, y, z - 3), new(near - 1, y, z + 4), new(far + 2, y, z + 6), new(far - 2, y - 3, z + 6), new(low.X - 22, low.Y + 2, z + 6)];
    }
    public override void Lay(World world, Level level)
    {
        for (int man = 0; man < 2; man++)
        {
            // The wind has filled every third of them, and more of them where the street is open.
            float rest = man * .3f; int count = 0; for (int i = 0; i + 1 < way.Length; i++)
            {
                var from = new Vector2(way[i].X, way[i].Z); var to = new Vector2(way[i + 1].X, way[i + 1].Z); float far = Vector2.Distance(from, to); var ahead = (to - from) / far; var side = new Vector2(-ahead.Y, ahead.X);
                for (; rest < far; rest += .74f, count++)
                {
                    float H(int n) => Masonry.Hash(count, man, 900 + n); var at = from + ahead * rest + side * (man * 1.25f - .6f + .5f * MathF.Sin(rest * .11f + man * 2) + (count % 2 * 2 - 1) * .105f); float left = .75f * Range.Noise(at.X / 6 + 40, at.Y / 6) + .25f * H(0); if (left < .34f) continue;
                    level.Pressed.Add(new(at - ahead * .15f, at + ahead * .15f, .058f, .22f + .5f * left, Press.Kind.Boot, H(1)));
                }
                rest -= far;
            }
        }
        // It came from the west, went for the plane, and turned away from the smell of petrol.
        Vector2[] broad = [new(-40, 184), new(-22, 196), new(-3, 205), new(12, 214), new(24, 212), new(40, 201), new(62, 196)]; for (int i = 0; i + 1 < broad.Length; i++) for (int k = 0; k < 8; k++)
        {
            Vector2 At(float t) => Vector2.Lerp(broad[i], broad[i + 1], t) + new Vector2(0, .7f * MathF.Sin((i + t) * 2.3f)); level.Pressed.Add(new(At(k / 8f), At((k + 1) / 8f), 1.15f, .85f, Press.Kind.Body));
        }
    }
    public void Shake(World world) { _shaken = _tick; world.Hero.Shake = .55f; var at = world.Hero.Feet; world.Say("crack", at + new Vector3(-30, -8, 20), Vector3.UnitY, 1.3f, "shelf"); world.Say("avalanche", at + new Vector3(24, 6, 26), default, .8f); }
    public void Come(World world) { Came = true; (_it, _went) = ((Shoggoth)world.Bring(new Shoggoth("roof", _over[0]) { Open = true }), 0); (_it.Eyes, _it.Long) = (.95f, 15); world.Say("piping", _over[2], default, .9f, "roof"); }
    /// <summary>Where it is, while it is there.</summary>
    public Vector3? Visitor => _it?.Head;
    public override void Tick(World world)
    {
        _tick++; if (Shook && _tick - _shaken < 100) world.Hero.Shake = MathF.Max(world.Hero.Shake, .4f * (1 - (_tick - _shaken) / 100f)); if (_it == null) return;
        // It flows up, lies at the edge of the roof and looks down into the street, and goes back another way.
        float whole = 0, edge = 0; for (int i = 0; i + 1 < _over.Length; i++) { if (i == 3) edge = whole; whole += Exact.Length(_over[i + 1] - _over[i]); } float close = MathF.Abs(_went - edge); _went += (close < 1.2f ? .55f : 7.5f) * World.Dt; if (_went >= whole) { world.Beings.Remove(_it); _it = null; return; }
        float left = _went; for (int i = 0; i + 1 < _over.Length; i++) { var step = _over[i + 1] - _over[i]; float far = Exact.Length(step); if (left > far) { left -= far; continue; } _it.Slide(_over[i] + Exact.Scale(step, left / far)); _it.Look(close < 2.5f ? world.Hero.Feet - _it.Feet : step, .09); break; }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float age = (_tick - _shaken - 1 + sight.Blend) / 60; if (!Shook || age > 6 || _edges.Count == 0) return; _snow.Clear();
        for (int i = 0; i < Falls; i++)
        {
            float H(int n) => Masonry.Hash(i, n, 1412); var (from, to) = _edges[i % _edges.Count]; float t = age - 1.3f * H(0); if (t < 0 || t > 4.4f) continue; var at = Vector3.Lerp(from, to, H(1)); float floor = world.Level.On(at.X, at.Z).Y, falls = MathF.Min(at.Y - floor, 3.4f * t * t), wide = 1.2f + 1.5f * H(2) + 1.1f * t;
            _snow.Add(new(new(at.X - MathF.Sign(at.X) * (.4f + .5f * t), at.Y - falls + wide * .2f, at.Z), wide, new(.80f, .84f, .88f), .75f * MathF.Min(1, t * 5) * MathF.Min(1, (4.4f - t) / 2), H(3), Wear: .1f + .16f * t));
        }
        _snow.Draw(scene);
    }
}
