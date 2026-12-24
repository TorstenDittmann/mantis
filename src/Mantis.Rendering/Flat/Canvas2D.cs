using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>How to draw one sprite. The default is as the image is.</summary>
public record struct SpriteLook()
{
    /// <summary>Display color and opacity that multiply the image.</summary>
    public Vector4 Tint { get; set; } = Vector4.One;
    public bool FlipX { get; set; }
    public bool FlipY { get; set; }
    /// <summary>Clockwise turn around the sprite's point.</summary>
    public Rotation2D Rotation { get; set; } = Rotation2D.Identity;
    public Vector2 Scale { get; set; } = Vector2.One;
    /// <summary>1 takes the light of the scene, 0 shines by itself.</summary>
    public float Lit { get; set; } = 1;
    /// <summary>Add to what is behind, for sparks and glows.</summary>
    public bool Additive { get; set; }
    /// <summary>From 0 to 1 toward a flat white shape in the color of the tint, for hits.</summary>
    public float Flash { get; set; }
}

[StructLayout(LayoutKind.Sequential)]
internal record struct CanvasSprite(Vector2 Origin, Vector2 AxisX, Vector2 AxisY, float Lit, float Kind, Vector4 Source, Vector4 Tint);

[StructLayout(LayoutKind.Sequential)]
internal record struct CanvasLight(Vector2 Center, float Radius, float Falloff, Vector3 Color, float Reach, Vector2 Direction, Vector2 Cone, float Row, float Size, float Steps, float Unused);

internal record struct CanvasSegment(Atlas Image, int First, int Count, bool Screen);

/// <summary>
/// A 2D picture over a scene: sprites, tiles, shapes and text in pixels with Y down, lit by lamps with shadows. Set it as
/// <see cref="Scene.Canvas"/>. In every Draw call <see cref="Begin"/> first, then draw from back to front.
/// </summary>
public sealed class Canvas2D
{
    private readonly List<CanvasSprite> _sprites = [];
    private readonly List<CanvasSegment> _segments = [];
    private readonly List<CanvasLight> _lights = [];
    private readonly List<(TileCollider Tiles, Vector2 Position)> _shades = [];
    private readonly List<(Vector2 A, Vector2 B)> _lines = [];
    private readonly List<int> _near = [];
    private Vector2 _shift;
    private bool _screen;
    private float _lit = 1;

    public Canvas2D(PixelView view) => View = view;

    /// <summary>The size of the picture. A change counts from the next <see cref="Begin"/>.</summary>
    public PixelView View { get; set; }
    /// <summary>The color behind everything, or null to show the 3D scene there.</summary>
    public Vector4? Background { get; set; }
    /// <summary>The color of the bars of <see cref="PixelFit.Bars"/>.</summary>
    public Vector3 BarColor { get; set; }
    /// <summary>The light everywhere. 1 shows art as it was drawn, less makes night and caves.</summary>
    public Vector3 Ambient { get; set; } = Vector3.One;

    internal CanvasFrame Frame { get; private set; } = CanvasFrame.Make(new(320, 180), 0, 0, default);
    internal (int Width, int Height) Output { get; private set; }
    internal ReadOnlySpan<CanvasSprite> Sprites => CollectionsMarshal.AsSpan(_sprites);
    internal ReadOnlySpan<CanvasSegment> Segments => CollectionsMarshal.AsSpan(_segments);
    internal ReadOnlySpan<CanvasLight> Lights => CollectionsMarshal.AsSpan(_lights);
    internal ShadowMap2D Shadows { get; } = new();
    /// <summary>Whether light changes any pixel.</summary>
    internal bool HasLight => _lights.Count > 0 || Ambient != Vector3.One;

    /// <summary>Number of sprites, tiles and shapes in this picture.</summary>
    public int Count => _sprites.Count;
    /// <summary>Number of lamps whose light reaches this picture.</summary>
    public int Lamps => _lights.Count;
    /// <summary>The top left corner of the visible part of the world.</summary>
    public Vector2 Corner => Frame.Corner;
    /// <summary>The visible part of the world in pixels. It is at least the size of the view, except for windows below it.</summary>
    public Vector2 Visible => Frame.Visible;

    /// <summary>Forget the last picture and point the camera at a place, which comes to the middle.</summary>
    /// <param name="outputWidth">Width of the window, from Game.Output.</param>
    /// <param name="outputHeight">Height of the window, from Game.Output.</param>
    /// <param name="camera">The middle of the picture in the world.</param>
    public void Begin(int outputWidth, int outputHeight, Vector2 camera)
    {
        if (!float.IsFinite(camera.X) || !float.IsFinite(camera.Y)) throw new ArgumentOutOfRangeException(nameof(camera));
        Frame = CanvasFrame.Make(View, outputWidth, outputHeight, camera);
        Output = (outputWidth, outputHeight);
        _sprites.Clear();
        _segments.Clear();
        _lights.Clear();
        _shades.Clear();
        _lines.Clear();
        Shadows.Clear();
        World();
    }

    /// <summary>Draw the next things in the world. Parallax below 1 puts them farther away: at 0 they stay on the screen.</summary>
    public void World(Vector2? parallax = null, float lit = 1)
    {
        var p = parallax ?? Vector2.One;
        _screen = false;
        _lit = lit;
        // A layer moves in whole texels too, so its art stays sharp.
        var origin = Frame.Corner * p * Frame.Unit;
        _shift = p == Vector2.One ? Frame.Origin : new(Round(origin.X), Round(origin.Y));
    }

    /// <summary>Draw the next things on the screen, from its top left corner and without light, for score and menus. Draw them last.</summary>
    public void Screen()
    {
        _screen = true;
        _lit = 0;
        _shift = default;
    }

    private static float Round(float value) => MathF.Floor(value + .5f);

    /// <summary>Draw a part of an image with its top left corner at a position.</summary>
    public void Draw(Atlas image, ImageRegion source, Vector2 position, in SpriteLook look) =>
        Draw(image, source, position, default, look);

    public void Draw(Atlas image, ImageRegion source, Vector2 position) => Draw(image, source, position, default, new());

    /// <summary>Draw a part of an image so that a point of it, from its top left corner, lies at a position.</summary>
    public void Draw(Atlas image, ImageRegion source, Vector2 position, Vector2 pivot, in SpriteLook look)
    {
        ArgumentNullException.ThrowIfNull(image);
        source.Check(image.Width, image.Height);
        var turn = look.Rotation;
        Vector2 scale = look.Scale * Frame.Unit * new Vector2(look.FlipX ? -1 : 1, look.FlipY ? -1 : 1);
        Vector2 x = turn.Apply(new(scale.X, 0)), y = turn.Apply(new(0, scale.Y));
        var at = position * Frame.Unit - _shift;
        if (Frame.Unit == 1 && !View.Smooth) at = new(Round(at.X), Round(at.Y));
        Put(image, source, at - x * pivot.X - y * pivot.Y, x * source.Width, y * source.Height, look.Tint, look.Lit * _lit, look.Additive, look.Flash);
    }

    /// <summary>Draw a picture of a sheet with its <see cref="SpriteSheet.Pivot"/> at a position.</summary>
    public void Draw(SpriteSheet sheet, int picture, Vector2 position, in SpriteLook look)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        var shown = sheet.Pictures[picture];
        if (shown.Source.Area == 0) return;
        Draw(sheet.Image, shown.Source, position, sheet.Pivot - new Vector2(shown.OffsetX, shown.OffsetY), look);
    }

    public void Draw(SpriteSheet sheet, int picture, Vector2 position) => Draw(sheet, picture, position, new());

    /// <summary>Fill a rectangle with one color.</summary>
    public void Fill(Vector2 position, Vector2 size, Vector4 color, float lit = 1, bool additive = false)
    {
        var (from, to) = Box(position, size);
        if (to.X <= from.X || to.Y <= from.Y) return;
        Put(Atlas.White, new(0, 0, 1, 1), from, new(to.X - from.X, 0), new(0, to.Y - from.Y), color, lit * _lit, additive, 0);
    }

    // Both corners round the same way, so neighbors share their edge at every size.
    private (Vector2 From, Vector2 To) Box(Vector2 position, Vector2 size)
    {
        Vector2 a = position * Frame.Unit - _shift, b = (position + size) * Frame.Unit - _shift;
        return (new(Round(a.X), Round(a.Y)), new(Round(b.X), Round(b.Y)));
    }

    /// <summary>Draw a straight line. In a pixel view it is made of whole pixels.</summary>
    public void Line(Vector2 a, Vector2 b, Vector4 color, float width = 1, float lit = 1)
    {
        Vector2 from = a * Frame.Unit - _shift, way = (b - a) * Frame.Unit;
        float length = way.Length();
        if (length == 0) return;
        Vector2 along = way / length, across = new(-along.Y, along.X);
        float half = width * Frame.Unit / 2;
        Put(Atlas.White, new(0, 0, 1, 1), from - along * half - across * half, along * (length + 2 * half), across * 2 * half, color, lit * _lit, false, 0);
    }

    /// <summary>Write with the pixel font, five pixels wide and seven high per letter. The position is its top left corner.</summary>
    public void Text(ReadOnlySpan<char> text, Vector2 position, Vector4 color, int scale = 1, float lit = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
        PixelFont.Runs(text, (x, y, height) => Fill(position + new Vector2(x, y) * scale, new Vector2(1, height) * scale, color, lit));
    }

    /// <summary>Repeat an image over the whole picture, such as clouds behind a level. Use it after <see cref="World"/> with a parallax.</summary>
    public void Repeat(Atlas image, Vector2 position, bool x = true, bool y = false, Vector4? tint = null, float lit = 1)
    {
        ArgumentNullException.ThrowIfNull(image);
        Vector2 size = new(image.Width, image.Height), first = _shift / Frame.Unit, last = first + new Vector2(Frame.TargetWidth, Frame.TargetHeight) / Frame.Unit;
        int x0 = x ? (int)MathF.Floor((first.X - position.X) / size.X) : 0, x1 = x ? (int)MathF.Floor((last.X - position.X) / size.X) : 0;
        int y0 = y ? (int)MathF.Floor((first.Y - position.Y) / size.Y) : 0, y1 = y ? (int)MathF.Floor((last.Y - position.Y) / size.Y) : 0;
        for (int row = y0; row <= y1; row++)
            for (int column = x0; column <= x1; column++)
                Block(image, new(0, 0, image.Width, image.Height), position + size * new Vector2(column, row), size, TileFlip.None, tint ?? Vector4.One, lit * _lit);
    }

    /// <summary>Draw every visible layer of a map from back to front. The time in ticks moves animated tiles.</summary>
    public void Draw(TileArt art, double ticks, Vector2 position = default)
    {
        ArgumentNullException.ThrowIfNull(art);
        foreach (var layer in art.Map.Layers) Draw(art, layer, ticks, position);
    }

    /// <summary>Draw one layer of a map with its own parallax, so sprites can go between two layers.</summary>
    public void Draw(TileArt art, MapLayer layer, double ticks, Vector2 position = default)
    {
        ArgumentNullException.ThrowIfNull(art);
        ArgumentNullException.ThrowIfNull(layer);
        if (!layer.Visible) return;
        var (shift, screen, lit) = (_shift, _screen, _lit);
        if (layer.Parallax != Vector2.One) World(layer.Parallax, lit);
        position += layer.Offset;
        if (layer is PictureLayer { Source: not "" } picture)
        {
            var image = art.Pictures[picture.Source];
            if (picture.RepeatX || picture.RepeatY) Repeat(image, position, picture.RepeatX, picture.RepeatY, layer.Tint);
            else Block(image, new(0, 0, image.Width, image.Height), position, new(image.Width, image.Height), TileFlip.None, layer.Tint, _lit);
        }
        else if (layer is TileLayer tiles) Draw(art, tiles, ticks, position, layer.Tint);
        else if (layer is ObjectLayer objects)
            foreach (var o in objects.Objects)
                if (o is { Visible: true, Kind: MapObjectKind.Tile } && art.At(o.Tile, ticks) is { Image: { } image } cell)
                {
                    var size = new Vector2(cell.Source.Width, cell.Source.Height);
                    // Mirrored around its middle instead of the corner.
                    var corner = new Vector2((o.Tile.Flip & TileFlip.X) != 0 ? size.X : 0, (o.Tile.Flip & TileFlip.Y) != 0 ? size.Y : 0);
                    Draw(image, cell.Source, position + o.Position + Rotation2D.FromDegrees(o.Degrees).Apply(cell.Offset * o.Size / size), corner, new()
                    {
                        Tint = layer.Tint, Rotation = Rotation2D.FromDegrees(o.Degrees), Scale = o.Size / size,
                        FlipX = (o.Tile.Flip & TileFlip.X) != 0, FlipY = (o.Tile.Flip & TileFlip.Y) != 0
                    });
                }
        (_shift, _screen, _lit) = (shift, screen, lit);
    }

    private void Draw(TileArt art, TileLayer layer, double ticks, Vector2 position, Vector4 tint)
    {
        Vector2 tile = new(layer.TileWidth, layer.TileHeight), first = (_shift / Frame.Unit - position) / tile,
            last = ((_shift + new Vector2(Frame.TargetWidth, Frame.TargetHeight)) / Frame.Unit - position) / tile;
        // Tiles larger than the grid stick out to the right and up.
        float wide = 1, high = 1;
        foreach (var set in art.Map.Sets)
        {
            wide = MathF.Max(wide, MathF.Ceiling((Math.Max(set.TileWidth, set.TileHeight) + MathF.Abs(set.Offset.X)) / tile.X));
            high = MathF.Max(high, MathF.Ceiling((Math.Max(set.TileWidth, set.TileHeight) + MathF.Abs(set.Offset.Y)) / tile.Y));
        }
        // An offset can go either way.
        bool moved = false;
        foreach (var set in art.Map.Sets) moved |= set.Offset != default;
        int x0 = Math.Max(layer.Left, (int)MathF.Floor(first.X - wide + 1)), x1 = Math.Min(layer.Left + layer.Width - 1, (int)MathF.Floor(last.X + (moved ? wide : 0)));
        int y0 = Math.Max(layer.Top, (int)MathF.Floor(first.Y - (moved ? high : 0))), y1 = Math.Min(layer.Top + layer.Height - 1, (int)MathF.Floor(last.Y + high - 1));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var t = layer[x, y];
                if (t.IsEmpty || art.At(t, ticks) is not { Image: { } image } cell) continue;
                var size = new Vector2(cell.Source.Width, cell.Source.Height);
                if ((t.Flip & TileFlip.Diagonal) != 0) size = new(size.Y, size.X);
                Block(image, cell.Source, position + new Vector2(x * tile.X, (y + 1) * tile.Y - size.Y) + cell.Offset, size, t.Flip, tint, _lit);
            }
    }

    // An upright image whose edges lie on texels.
    private void Block(Atlas image, ImageRegion source, Vector2 position, Vector2 size, TileFlip flip, Vector4 tint, float lit)
    {
        var (from, to) = Box(position, size);
        if (to.X <= from.X || to.Y <= from.Y) return;
        Vector2 x = new(to.X - from.X, 0), y = new(0, to.Y - from.Y);
        // Swap the axes first and mirror then, so the mirrors come first on the way from the target to the image.
        if ((flip & TileFlip.X) != 0) (from, x) = (from + x, -x);
        if ((flip & TileFlip.Y) != 0) (from, y) = (from + y, -y);
        if ((flip & TileFlip.Diagonal) != 0) (x, y) = (y, x);
        Put(image, source, from, x, y, tint, lit, false, 0);
    }

    private void Put(Atlas image, ImageRegion source, Vector2 origin, Vector2 x, Vector2 y, Vector4 tint, float lit, bool additive, float flash)
    {
        Vector2 a = origin + x, b = origin + y, c = a + y;
        if (MathF.Max(MathF.Max(origin.X, a.X), MathF.Max(b.X, c.X)) <= 0 || MathF.Min(MathF.Min(origin.X, a.X), MathF.Min(b.X, c.X)) >= Frame.TargetWidth
            || MathF.Max(MathF.Max(origin.Y, a.Y), MathF.Max(b.Y, c.Y)) <= 0 || MathF.Min(MathF.Min(origin.Y, a.Y), MathF.Min(b.Y, c.Y)) >= Frame.TargetHeight) return;
        var segments = CollectionsMarshal.AsSpan(_segments);
        if (segments.Length > 0 && ReferenceEquals(segments[^1].Image, image) && segments[^1].Screen == _screen) segments[^1].Count++;
        else _segments.Add(new(image, _sprites.Count, 1, _screen));
        _sprites.Add(new(origin, x, y, Math.Clamp(lit, 0, 1), Math.Clamp(flash, 0, 1) + (additive ? 2 : 0),
            new(source.X, source.Y, source.X + source.Width, source.Y + source.Height), tint));
    }

    /// <summary>Let the outline of solid tiles stop light. Ledges let it through. Call it before <see cref="Add(in Light2D)"/>.</summary>
    public void CastShadows(TileCollider tiles, Vector2 position = default)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        _shades.Add((tiles, position + tiles.Origin));
    }

    /// <summary>Let a closed outline stop light, such as a crate. Call it before <see cref="Add(in Light2D)"/>.</summary>
    public void CastShadow(params ReadOnlySpan<Vector2> outline)
    {
        for (int i = 0; i < outline.Length; i++) _lines.Add((outline[i], outline[(i + 1) % outline.Length]));
    }

    /// <summary>Add a lamp for this picture. It shines on everything with light, in front and behind. 128 lamps can cast shadows.</summary>
    public void Add(in Light2D light)
    {
        if (!(light.Radius > 0) || !float.IsFinite(light.Radius) || !(light.Energy > 0)) return;
        float unit = Frame.Unit;
        var center = light.Position * unit - Frame.Origin;
        if (center.X + light.Radius * unit <= 0 || center.Y + light.Radius * unit <= 0
            || center.X - light.Radius * unit >= Frame.TargetWidth || center.Y - light.Radius * unit >= Frame.TargetHeight) return;
        int row = -1;
        if (light.Shadows && (_shades.Count > 0 || _lines.Count > 0) && (row = Shadows.Begin()) >= 0)
        {
            var reach = new Vector2(light.Radius, light.Radius);
            foreach (var (tiles, position) in _shades)
            {
                var from = light.Position - position;
                tiles.Near(from - reach, from + reach, _near);
                foreach (int index in _near)
                {
                    ref readonly var edge = ref tiles.Edges[index];
                    // The front of a solid, seen from the lamp. A lamp inside of a solid shines out.
                    if (!edge.Ledge && Vector2.Dot(edge.Normal, from - edge.A) > 0) Shadows.Add(edge.A - from, edge.B - from, light.Radius);
                }
            }
            foreach (var (a, b) in _lines) Shadows.Add(a - light.Position, b - light.Position, light.Radius);
            Shadows.End();
        }
        bool spot = light.Direction != default;
        float half = MathF.Cos(Math.Clamp(light.Cone, 1, 360) * MathF.PI / 360);
        _lights.Add(new(center, light.Radius * unit, MathF.Max(.05f, light.Falloff), light.Color * light.Energy, light.Reach / light.Radius,
            spot ? Vector2.Normalize(light.Direction) : new(1, 0), spot ? new(half, half + .1f * (1 - half) + .01f) : new(-3, -2),
            row, light.Size / light.Radius, Math.Clamp(light.Steps, 0, 64), 0));
    }
}
