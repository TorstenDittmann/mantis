using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Falling snow around the eye. The flakes keep their places in the world, fly with the wind and stay out from under roofs. Under the roofs the same
/// flakes are motes of dust that hang in the air and show where light falls through it.</summary>
internal sealed class Snowfall
{
    private const int Flakes = 5200, Densities = 8, Across = 128, Down = 384;
    // The ground the map of the roofs covers: west, north, width and depth. Heights run from -40 to 100.
    private static readonly Vector4 Area = new(-48, -112, 96, 288);
    private const float Fall = 1.15f;

    private readonly ShaderMaterial _look;
    private readonly Atlas _roofs = new(Across, Down, new byte[Across * Down * 4]);
    // The shader keeps flakes in seed order up to the current density. Share their vertices and
    // only submit enough triangles for that density, even as the camera crosses a room boundary.
    private readonly Mesh[] _clouds = new Mesh[Densities];
    private static readonly Vector3 Near = new(12, 8, 12), Far = new(44, 20, 44), Room = new(13, 8, 13);
    private static readonly Instance[] Snow = [new(Matrix4x4.CreateScale(Near), new(1, 0, 0, 0)), new(Matrix4x4.CreateScale(Far), new(1.9f, 0, 0, 0))];
    private static readonly Instance[] Motes = [new(Matrix4x4.CreateScale(Room), new(.42f, 0, 0, 0))];
    private Vector3 _gone, _before; private int _holes;

    public Snowfall(Assets assets, IReadOnlyList<WeatherShelter> roofs)
    {
        var random = new Random(4); var v = new Vertex[Flakes * 4]; var n = new uint[Flakes * 6];
        for (int i = 0; i < Flakes; i++)
        {
            float R() => random.NextSingle(); var at = new Vector3(R(), R(), R()); var kind = new Vector4(R(), R(), (i + .5f) / Flakes, R());
            for (int c = 0; c < 4; c++) v[i * 4 + c] = new(at, Vector3.UnitY, kind, new(c is 0 or 3 ? -1 : 1, c < 2 ? -1 : 1));
            uint o = (uint)i * 4; (n[i * 6], n[i * 6 + 1], n[i * 6 + 2], n[i * 6 + 3], n[i * 6 + 4], n[i * 6 + 5]) = (o, o + 1, o + 2, o, o + 2, o + 3);
        }
        for (int i = 1; i <= Densities; i++) _clouds[i - 1] = new(v, i == Densities ? n : n[..(i * n.Length / Densities)]);
        Map(roofs, []);
        _look = assets.Surface("night_snow").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Order = 1 })
            .With("plot", Area).With("roofs", new TextureMap(_roofs, WrapS: 33071, WrapT: 33071, MinFilter: 9728, MagFilter: 9728));
    }

    // The height of the highest roof over each patch of ground, in two bytes.
    private void Map(IReadOnlyList<WeatherShelter> roofs, List<(Vector3 Min, Vector3 Max)> holes)
    {
        for (int y = 0; y < Down; y++) for (int x = 0; x < Across; x++)
        {
            var at = new Vector2(Area.X + (x + .5f) * Area.Z / Across, Area.Y + (y + .5f) * Area.W / Down); float top = -40;
            foreach (var r in roofs) if (at.X > r.Min.X && at.X < r.Max.X && at.Y > r.Min.Z && at.Y < r.Max.Z) top = MathF.Max(top, r.Max.Y);
            foreach (var h in holes) if (at.X > h.Min.X && at.X < h.Max.X && at.Y > h.Min.Z && at.Y < h.Max.Z) top = -40;
            int code = (int)Math.Clamp((top + 40) / 140 * 65535, 0, 65535), p = (y * Across + x) * 4;
            (_roofs.Pixels[p], _roofs.Pixels[p + 1], _roofs.Pixels[p + 2], _roofs.Pixels[p + 3]) = ((byte)(code >> 8), (byte)code, 0, 255);
        }
        _roofs.MarkPixelsChanged(); _holes = holes.Count;
    }

    public void Reset() => _gone = _before = default;

    private Mesh Cloud(float amount, ShaderMaterial look) =>
        _clouds[Math.Clamp((int)MathF.Ceiling(amount * Densities), 1, Densities) - 1].WithShading(look);

    /// <summary>The wind carries the snow on, so a gust moves it without a jump.</summary>
    public void Tick(Vector3 wind)
    {
        _before = _gone; _gone += new Vector3(wind.X, Fall, wind.Z) / 60;
        // The flakes repeat after this far, whatever their pace.
        var turn = new Vector3(_gone.X > 1056 ? 1056 : _gone.X < 0 ? -1056 : 0, _gone.Y > 320 ? 320 : 0, _gone.Z > 1056 ? 1056 : _gone.Z < 0 ? -1056 : 0); _gone -= turn; _before -= turn;
    }

    public void Draw(Scene scene, in Sight sight, Vector3 wind, float amount, List<(Vector3 Min, Vector3 Max)> holes, IReadOnlyList<WeatherShelter> roofs)
    {
        if (holes.Count != _holes) Map(roofs, holes);
        if (amount <= .01f) return;
        var gone = Vector3.Lerp(_before, _gone, sight.Blend);
        var look = _look.With("carry", new Vector4(gone, Fall)).With("gust", new Vector4(wind.X, 0, wind.Z, MathF.Min(amount, 1))).With("gaze", new Vector4(sight.Forward, 0));
        // Fine flakes near the eye and coarse ones far away.
        scene.Batches.Add(new(Cloud(amount, look), Snow)
            { Passes = RenderPass.Transparent, Bounds = new(sight.Eye - Far, sight.Eye + Far), Id = "snow" });
    }

    public void Dust(Scene scene, in Sight sight, float amount)
    {
        if (amount <= .01f) return;
        var look = _look.With("carry", new Vector4(sight.Seconds * .035f, sight.Seconds * .012f, sight.Seconds * .021f, .02f)).With("gust", new Vector4(.03f, 1, .02f, MathF.Min(amount, 1))).With("gaze", new Vector4(sight.Forward, 0));
        scene.Batches.Add(new(Cloud(amount, look), Motes)
            { Passes = RenderPass.Transparent, Bounds = new(sight.Eye - Room, sight.Eye + Room), Id = "dust" });
    }
}
