using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Snow that shows a pilot what the air does: banners that stream from a ridge while it blows, snow that climbs in a column, and wisps that pass the glass.
/// This is only the picture. The wind itself is in <see cref="Aloft"/>.
/// </summary>
internal sealed class Plumes
{
    /// <summary>A place where snow goes into the air.</summary>
    /// <param name="Way">Metres per second.</param>
    /// <param name="Width">Metres across when it is fresh. It spreads to three times that.</param>
    /// <param name="Life">Seconds until it is gone.</param>
    /// <param name="Round">Metres from the middle at which it circles while it rises, or zero.</param>
    /// <param name="Thick">How dense it is. Dense snow is grey against the sky.</param>
    /// <param name="Strong">How much there is, from 0 to 1, for the tick at which it left the ground.</param>
    internal readonly record struct Banner(Vector3 From, Vector3 Way, float Width, float Life, int Puffs = 24, float Round = 0, Func<int, float>? Strong = null, float Thick = 1);
    public List<Banner> Banners { get; } = [];

    private const int Wisps = 90; private const float Reach = 170;
    private readonly PuffField _far = new(1500, new() { Erosion = .75f, Translucency = .8f, Billows = 2.5f }), _near = new(Wisps, new() { Erosion = .9f, Translucency = .8f, Billows = 3 });
    private readonly Vector3[] _at = new Vector3[Wisps], _was = new Vector3[Wisps], _wind = new Vector3[Wisps]; private bool _begun;
    private static float Hash(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }

    /// <summary>Let the wisps drift with the air around the eye.</summary>
    public void Tick(World world, Aloft air, Vector3 eye)
    {
        for (int i = 0; i < Wisps; i++)
        {
            if (!_begun) _at[i] = eye + (new Vector3(Hash(i, 1), Hash(i, 2), Hash(i, 3)) * 2 - Vector3.One) * Reach;
            if (!_begun || (i + world.Tick) % 12 == 0) _wind[i] = air.Wind(world.Level.Ground, _at[i]);
            var next = _at[i] + _wind[i] * World.Dt; var to = next - eye; float Wrap(float x) => x - MathF.Round(x / (2 * Reach)) * 2 * Reach; var here = eye + new Vector3(Wrap(to.X), Wrap(to.Y), Wrap(to.Z));
            _was[i] = here - (next - _at[i]); _at[i] = here;
        }
        _begun = true;
    }

    /// <param name="snow">How much snow is in the air anyway, from 0 to 1.</param>
    public void Draw(Scene scene, in Sight sight, World world, float snow)
    {
        if (scene.Lighting is not { } light) return; float now = light.EyeTime.W; var eye = sight.Eye; var ground = world.Level.Ground;
        _near.Clear(); for (int i = 0; i < Wisps && _begun; i++)
        {
            var at = Vector3.Lerp(_was[i], _at[i], sight.Blend); float far = Vector3.Distance(at, eye), shows = Math.Clamp(MathF.Abs(_wind[i].Y) / 9 + snow - .1f, 0, 1) * Math.Clamp((far - 14) / 25, 0, 1) * Math.Clamp((Reach - far) / 50, 0, 1); if (shows < .02f) continue;
            float size = 9 + 16 * Hash(i, 5); _near.Add(new(at, size, new(.86f, .90f, .96f), .30f * shows, Hash(i, 6), Wear: .35f, Start: now - 6 - 8 * Hash(i, 7), Height: size * (.35f + .65f * Math.Clamp(MathF.Abs(_wind[i].Y) / 12, 0, 1))));
        }
        _far.Clear(); int number = 0; foreach (var b in Banners)
        {
            number++; if (Vector3.Distance(b.From, eye) > 16000) continue; float every = b.Life / b.Puffs, time = (world.Tick + sight.Blend) / 60; int first = (int)MathF.Floor(time / every);
            for (int k = 0; k < b.Puffs; k++)
            {
                int id = first - k; float born = id * every, age = time - born, share = age / b.Life; if (share is < 0 or > 1) continue; float a = Hash(id, number), c = Hash(id, number + 50), d = Hash(id, number + 90), much = b.Strong?.Invoke((int)(born * 60)) ?? 1; if (much < .03f) continue;
                var at = b.From + b.Way * age + new Vector3(a - .5f, (c - .5f) * .6f, d - .5f) * b.Width * (1 + share);
                if (b.Round > 0) { float turn = a * MathF.Tau + age * .16f, r = b.Round * (.6f + .5f * c); at = b.From + b.Way * age + new Vector3(MathF.Cos(turn) * r, 0, MathF.Sin(turn) * r); if (ground != null) at.Y = MathF.Max(at.Y, ground.Height(at.X, at.Z) + b.Width * .3f); }
                float size = b.Width * (.6f + 1.6f * MathF.Sqrt(share)) * (.8f + .5f * d), cover = much * .42f * b.Thick * MathF.Min(1, share * 9) * (1 - share) * Math.Clamp((Vector3.Distance(at, eye) - size * .6f) / size, 0, 1); if (cover < .01f) continue;
                _far.Add(new(at, size, Vector3.Lerp(new(.88f, .91f, .97f), new(.52f, .57f, .66f), Math.Clamp(b.Thick - 1, 0, 1)), MathF.Min(1, cover), c, Wear: .25f + .5f * share, Start: now - age, Height: size * .62f));
            }
        }
        _far.Draw(scene); _near.Draw(scene);
    }
}
