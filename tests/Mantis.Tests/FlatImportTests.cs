using System.IO.Compression;
using System.Numerics;
using System.Text;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

/// <summary>Files from Tiled, and files in the formats of Aseprite and LDtk. The fixtures' READMEs say how they were made.</summary>
public sealed class FlatImportTests
{
    internal static string Fixture(string path) => Path.Combine(AppContext.BaseDirectory, path);

    private static SpriteSheet Sheet(string name)
    {
        using var file = File.OpenRead(Fixture("aseprite/" + name));
        return AsepriteFile.Load(file);
    }

    private static IReadOnlyList<TileArt> Maps(string name, Func<string, byte[], byte[]>? change = null) => MapFile.Load(name, path =>
    {
        string file = Fixture(path);
        if (!File.Exists(file)) return null;
        byte[] bytes = File.ReadAllBytes(file);
        return new MemoryStream(change?.Invoke(path, bytes) ?? bytes);
    });

    private static Vector4 Texel(Atlas image, int x, int y)
    {
        int i = (y * image.Width + x) * 4;
        return new Vector4(image.Pixels[i], image.Pixels[i + 1], image.Pixels[i + 2], image.Pixels[i + 3]) / 255;
    }

    private static Vector4 Pixel(SpriteSheet sheet, int picture, int x, int y)
    {
        var (source, left, top) = sheet.Pictures[picture];
        (x, y) = (x - left, y - top);
        return x < 0 || y < 0 || x >= source.Width || y >= source.Height ? default : Texel(sheet.Image, source.X + x, source.Y + y);
    }

    private static Atlas Png(string path)
    {
        using var file = File.OpenRead(Fixture(path));
        return Assets.ReadPng(file, 8192);
    }

    [Fact]
    public void AsepriteFilesGiveClipsWithTheirTimesAndDirections()
    {
        var player = Sheet("player.aseprite");
        Assert.Equal((24, 24, 14), (player.Width, player.Height, player.Pictures.Length));
        Assert.Equal(["all", "idle", "walk-down", "walk-right", "walk-up"], player.Clips.Keys.Order());
        Assert.Equal((2, 400), (player.Clips["idle"].Frames.Length, player.Clips["idle"].Milliseconds));
        Assert.Equal((ClipDirection.PingPong, 1), (player.Clips["walk-right"].Direction, player.Clips["walk-right"].Repeat));
        Assert.Equal(ClipDirection.PingPongReverse, Sheet("ball.aseprite").Clips["squash"].Direction);
        Assert.Equal(["all", "rest", "squash"], Sheet("ball.aseprite").Clips.Keys.Order());
        // The cel's text names the events, also in a frame that shares its picture with another.
        Assert.Equal(["step", "dust"], player.Clips["walk-right"].Frames[2].Events);
        Assert.Empty(player.Clips["walk-right"].Frames[1].Events);
        Assert.Equal(["step", "dust"], player.Clips["walk-up"].Frames[2].Events);
        Assert.Equal(Pixel(player, 10, 8, 20), Pixel(player, 12, 8, 20));
        Assert.Equal(1, Pixel(player, 12, 12, 8).W);
    }

    [Fact]
    public void AsepriteFilesGiveSlicesAndPivots()
    {
        var sheet = Sheet("slices.aseprite");
        Assert.Equal(new ImageRegion(2, 3, 12, 18), sheet.Slices["body"].Area);
        Assert.Null(sheet.Slices["body"].Pivot);
        Assert.Equal(new Vector2(24, 21), sheet.Slices["sword"].Pivot);
        Assert.Equal(new Vector2(16, 32), sheet.Pivot);
    }

    [Theory]
    // (200, 100, 50) with (128, 255, 0) over it, worked out by hand from the formula of each mode.
    [InlineData(0, 200, 100, 50)]
    [InlineData(1, 100, 100, 0)]
    [InlineData(2, 228, 255, 50)]
    [InlineData(3, 128, 100, 0)]
    [InlineData(4, 255, 255, 50)]
    [InlineData(5, 72, 0, 50)]
    [InlineData(6, 164, 177, 25)]
    public void AsepriteLayersMixWithTheirBlendModes(int x, int r, int g, int b)
    {
        var sheet = Sheet("blend.aseprite");
        var seen = Pixel(sheet, 0, x, 4) * 255;
        Assert.InRange(Vector4.Distance(new(r, g, b, 255), seen), 0, 1.5f);
        // Hidden and reference layers cover this column, and nothing else does.
        Assert.Equal(0, Pixel(sheet, 0, 7, 4).W);
    }

    [Fact]
    public void AsepriteTileMapsPalettesAndGraysAreFlattened()
    {
        // The corner of the tile, and the pixel to its right, in each of the mirrored tiles.
        var tiles = Sheet("tiles.aseprite");
        Vector4 gold = new Vector4(255, 192, 64, 255) / 255, blue = new Vector4(64, 192, 255, 255) / 255;
        Assert.Equal((gold, blue, gold), (Pixel(tiles, 0, 0, 0), Pixel(tiles, 0, 1, 0), Pixel(tiles, 0, 0, 1)));
        Assert.Equal((gold, blue, gold), (Pixel(tiles, 0, 7, 0), Pixel(tiles, 0, 6, 0), Pixel(tiles, 0, 7, 1)));
        Assert.Equal((gold, blue, gold), (Pixel(tiles, 0, 8, 3), Pixel(tiles, 0, 9, 3), Pixel(tiles, 0, 8, 2)));
        Assert.Equal((gold, gold, blue), (Pixel(tiles, 0, 12, 0), Pixel(tiles, 0, 13, 0), Pixel(tiles, 0, 12, 1)));
        Assert.Equal((0, 1, 0), (Pixel(tiles, 0, 0, 4).W, Pixel(tiles, 0, 4, 4).W, Pixel(tiles, 0, 8, 4).W));
        // Dots from a palette. Color 2 stands for nothing.
        var indexed = Sheet("indexed.aseprite");
        Assert.Equal((0, 0), (Pixel(indexed, 0, 0, 0).W, Pixel(indexed, 0, 1, 2).W));
        Assert.Equal(new Vector4(172, 50, 50, 255) / 255, Pixel(indexed, 0, 2, 2));
        Assert.Equal(new Vector4(55, 148, 110, 255) / 255, Pixel(indexed, 0, 1, 1));
        // The first column lies outside of the picture.
        Assert.Equal(new Vector4(50, 50, 50, 128) / 255, Pixel(Sheet("gray.aseprite"), 0, 0, 0));
    }

    [Fact]
    public void ADamagedAsepriteFileSaysSo()
    {
        byte[] bytes = File.ReadAllBytes(Fixture("aseprite/player.aseprite"));
        Assert.Throws<InvalidDataException>(() => AsepriteFile.Load(new MemoryStream(bytes[..^40])));
        Assert.Throws<InvalidDataException>(() => AsepriteFile.Load(new MemoryStream(new byte[200])));
        // Any broken byte gives a picture or a clear error, never another exception.
        for (int i = 0; i < bytes.Length; i += 3)
        {
            byte[] broken = [.. bytes];
            broken[i] ^= 0xFF;
            try { AsepriteFile.Load(new MemoryStream(broken)); }
            catch (InvalidDataException) { }
        }
    }

    // What the canvas draws, in plain code: the layers of a map over gray.
    private static Vector3[] Picture(TileArt art, int left, int top, int width, int height)
    {
        var target = new Vector3[width * height];
        Array.Fill(target, new(.5f));
        void Put(Atlas image, ImageRegion source, Vector2 at, Vector2 size, TileFlip flip, Vector4 tint)
        {
            for (int y = Math.Max(0, (int)at.Y - top); y < Math.Min(height, at.Y - top + size.Y); y++)
                for (int x = Math.Max(0, (int)at.X - left); x < Math.Min(width, at.X - left + size.X); x++)
                {
                    float u = (x + left + .5f - at.X) / size.X, v = (y + top + .5f - at.Y) / size.Y;
                    if ((flip & TileFlip.X) != 0) u = 1 - u;
                    if ((flip & TileFlip.Y) != 0) v = 1 - v;
                    if ((flip & TileFlip.Diagonal) != 0) (u, v) = (v, u);
                    var color = Texel(image, source.X + (int)(u * source.Width), source.Y + (int)(v * source.Height)) * tint;
                    ref var pixel = ref target[y * width + x];
                    pixel = Vector3.Lerp(pixel, color.AsVector3(), color.W);
                }
        }
        foreach (var layer in art.Map.Layers.Where(l => l.Visible && l.Name != "things"))
            if (layer is PictureLayer picture)
                Put(art.Pictures[picture.Source], new(0, 0, picture.Width, picture.Height), layer.Offset, new(picture.Width, picture.Height), 0, layer.Tint);
            else if (layer is ObjectLayer objects)
                foreach (var o in objects.Objects)
                {
                    var cell = art.At(o.Tile, 0);
                    var set = art.Map.SetOf(o.Tile.Id)!;
                    Put(cell.Image!, cell.Source, layer.Offset + o.Position + set.Offset * o.Size / new Vector2(cell.Source.Width, cell.Source.Height), o.Size, o.Tile.Flip, layer.Tint);
                }
            else if (layer is TileLayer tiles)
                for (int y = tiles.Top; y < tiles.Top + tiles.Height; y++)
                    for (int x = tiles.Left; x < tiles.Left + tiles.Width; x++)
                    {
                        var cell = art.At(tiles[x, y], 0);
                        if (cell.Image == null) continue;
                        var set = art.Map.Sets.First(s => s.Contains(tiles[x, y].Id));
                        var size = new Vector2(cell.Source.Width, cell.Source.Height);
                        Put(cell.Image, cell.Source, layer.Offset + new Vector2(x * tiles.TileWidth, (y + 1) * tiles.TileHeight - size.Y) + set.Offset, size, tiles[x, y].Flip, layer.Tint);
                    }
        return target;
    }

    [Theory]
    [InlineData("tiled/cave.tmx", "tiled/cave.png", 0)]
    [InlineData("tiled/cave.tmj", "tiled/cave.png", 0)]
    [InlineData("tiled/endless.tmx", "tiled/endless.png", -128)]
    [InlineData("tiled/endless.tmj", "tiled/endless.png", -128)]
    public void ATiledMapLooksLikeTiledsOwnPicture(string map, string reference, int left)
    {
        var expected = Png(reference);
        var actual = Picture(Assert.Single(Maps(map)), left, 0, expected.Width, expected.Height);
        int wrong = 0;
        string first = "";
        for (int i = 0; i < actual.Length; i++)
        {
            var texel = Texel(expected, i % expected.Width, i / expected.Width);
            var difference = Vector3.Abs(Vector3.Lerp(new(.5f), texel.AsVector3(), texel.W) - actual[i]);
            if (MathF.Max(difference.X, MathF.Max(difference.Y, difference.Z)) <= 3 / 255f) continue;
            if (wrong++ == 0) first = $"{i % expected.Width},{i / expected.Width}: {texel * 255} and {actual[i] * 255}";
        }
        Assert.True(wrong == 0, $"{wrong} pixels differ, first {first}");
    }

    [Theory]
    [InlineData("tiled/cave.tmx")]
    [InlineData("tiled/cave.tmj")]
    [InlineData("tiled/endless.tmx")]
    [InlineData("tiled/endless.tmj")]
    public void TiledMapsKeepObjectsPropertiesAndShapes(string file)
    {
        var map = Maps(file)[0].Map;
        Assert.Equal("cave", map.Properties.Text("music"));
        Assert.Equal("two\nlines", map.Properties.Text("note"));
        Assert.Equal(new Vector4(0x1a, 0x1b, 0x2c, 255) / 255, map.Background);
        var flips = map.Layer("flips");
        Assert.Equal(new Vector2(2, 3), flips.Offset);
        Assert.Equal(.75f, flips.Tint.W, 1e-5f);
        Assert.True(flips.Properties.Flag("deep"));
        Assert.Equal((new Vector2(.5f, .75f), false), (map.Layer("hidden").Parallax, map.Layer("hidden").Visible));

        var things = map.Objects.ToDictionary(o => o.Name);
        Assert.Equal((MapObjectKind.Point, "spawn", new Vector2(20, 60)), (things["start"].Kind, things["start"].Class, things["start"].Position));
        var door = things["door"];
        Assert.Equal((MapObjectKind.Rectangle, 30f, "cave2", false, 1.5f), (door.Kind, door.Degrees, door.Properties.Text("to"), door.Properties.Flag("open"), door.Properties.Number("speed")));
        Assert.Equal([new(0, 0), new(30, 0), new(30, 12.5f)], things["patrol"].Points);
        Assert.Equal((MapObjectKind.Polygon, MapObjectKind.Ellipse), (things["zone"].Kind, things["pool"].Kind));
        // Tile objects are counted from their bottom left corner in the file.
        Assert.Equal((new Vector2(30, 50), "lamp"), (things["torch"].Position, things["torch"].Class));
        Assert.Equal((24, TileFlip.X), (things["big"].Tile.Id - 3, things["big"].Tile.Flip));
        // Turned by 90 degrees, the top left corner goes to the right of the anchor.
        var crate = things["crate"];
        Assert.Equal((new Vector2(59, 72), new Vector2(16, 9), 3), (crate.Position, crate.Size, crate.Tile.Id - map.SetOf(crate.Tile.Id)!.First));
        Assert.Equal((3, "gem", "crate"), (crate.Properties.Whole("weight"), crate.Properties.Text("loot"), crate.Class));

        var (ground, props) = (map.Sets[0], map.Sets[1]);
        Assert.Equal("stone", ground.Properties.Text("material"));
        Assert.Equal((0, 24, new Vector2(1, -2)), (ground.First, props.First, props.Offset));
        Assert.Same(TileShape.Ledge, ground[17]);
        Assert.Same(TileShape.Solid, ground[18]);
        Assert.Same(TileShape.Solid, ground[22]);
        // How far a ray falls into a tile near its left and right edge.
        (float, float) Depth(int tile)
        {
            var world = new World2D();
            world.AddTiles(new TileCollider(0, 0, 1, 1, 8, 8, (_, _) => ground[tile]));
            return (Fall(1), Fall(7));
            float Fall(float x) => world.CastRay(new(x, -10), new(x, 20), out var hit) ? MathF.Round(hit.Point.Y, 2) : -1;
        }
        Assert.Equal((7, 1), Depth(20));
        Assert.Equal((0, 0), Depth(21));
        Assert.True(ground[23]!.OneWay);
        Assert.Null(ground[16]);
        Assert.True(ground.PropertiesOf(18).Flag("slippery"));
        Assert.Equal((16, 19, 16), (ground.ShownAt(16, 0), ground.ShownAt(16, 6.5), ground.ShownAt(16, 21.5)));
    }

    [Fact]
    public void TiledTerrainsBecomeAutomaticEdges()
    {
        var map = Maps("tiled/cave.tmx")[0].Map;
        var edges = Assert.Single(map.Sets[0].Edges).Value;
        var ground = map.Tiles("ground");
        var again = new TileLayer("again", ground.Width, ground.Height, 8, 8);
        edges.Fill(again, (x, y) => ground.Contains(x, y) ? ground[x, y] is { IsEmpty: false, Id: < 16 } : true);
        for (int y = 0; y < ground.Height; y++)
            for (int x = 0; x < ground.Width; x++)
                if (ground[x, y] is { IsEmpty: false, Id: < 16 }) Assert.Equal(ground[x, y], again[x, y]);
                else Assert.True(again[x, y].IsEmpty);
    }

    [Fact]
    public void LdtkProjectsGiveLayersNumbersAndEntities()
    {
        var art = Assert.Single(Maps("ldtk/room.ldtk"));
        var map = art.Map;
        Assert.Equal((20, 12, 8f), (map.Width, map.Height, map.TileWidth));
        Assert.Equal(new Vector4(0x1a, 0x1b, 0x2c, 255) / 255, map.Background);
        // The sky lies behind, and the walls have their numbers beside the tiles that the rules placed.
        Assert.Equal("Sky", map.Layers[0].Name);
        var walls = map.Tiles("Walls");
        Assert.NotNull(walls.Values);
        Assert.Equal((1, 2, 0), (walls.Value(0, 0), walls.Value(3, 10), walls.Value(3, 3)));
        int placed = map.Layers.OfType<TileLayer>().Where(l => l.Name == "Walls").Sum(l => Enumerable.Range(0, l.Width * l.Height).Count(i => !l[i % l.Width, i / l.Width].IsEmpty));
        Assert.Equal(walls.Values!.Count(v => v == 1), placed);
        Assert.Equal(TileFlip.X, walls[19, 4].Flip);
        Assert.Equal(new Vector2(.5f, 1), map.Layers[0].Parallax);
        var birds = map.Objects.Where(o => o.Class == "Bird").ToArray();
        Assert.Equal(new Vector2(40, 16), birds[0].Position);
        Assert.Equal("#EA0CCC", birds[0].Properties.Text("color"));
        // The player stands on its pivot.
        Assert.Equal(new Vector2(16, 72), map.Objects.Single(o => o.Class == "Player").Position);
        Assert.Contains("1.0 or later", Assert.Throws<InvalidDataException>(() => Maps("ldtk/room.ldtk", (_, bytes) =>
            Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("\"jsonVersion\": \"1.5.3\"", "\"jsonVersion\": \"0.9.3\"")))).Message);
    }

    [Fact]
    public void LdtkLevelsInTheirOwnFilesAreFound()
    {
        var levels = Maps("ldtk/apart.ldtk");
        Assert.Equal(["Level_A", "Level_B", "Level_C"], levels.Select(l => l.Map.Name));
        var walls = levels[0].Map.Tiles("Walls");
        Assert.Equal(1, walls.Properties.Whole("walls"));
        var collider = new TileCollider([walls], (layer, x, y) => layer.Value(x, y) == 1 ? TileShape.Solid : null);
        Assert.Contains(Enumerable.Range(0, walls.Width * walls.Height), i => collider[i % walls.Width, i / walls.Width] == TileShape.Solid);
    }

    [Fact]
    public void LdtkTilesOnTopOfEachOtherKeepTheirOrder()
    {
        const string project = """
        {"jsonVersion":"1.5.3","defaultGridSize":8,"worlds":[],"defs":{"tilesets":[
            {"identifier":"Icons","uid":1,"relPath":null},
            {"identifier":"T","uid":2,"relPath":"t.png","pxWid":32,"pxHei":16,"tileGridSize":8,"spacing":0,"padding":0,
             "enumTags":[{"enumValueId":"Solid","tileIds":[1]},{"enumValueId":"Ramp_Up","tileIds":[2]}],"customData":[{"tileId":3,"data":"hot"}]}],
          "layers":[{"uid":10,"parallaxFactorX":0.25,"parallaxFactorY":0,"intGridValues":[]}]},
         "levels":[{"identifier":"One","iid":"x","pxWid":16,"pxHei":16,"worldX":100,"worldY":-50,"__bgColor":"#102030","bgRelPath":null,"fieldInstances":[],
          "layerInstances":[
           {"__identifier":"E","__type":"Entities","__cWid":2,"__cHei":2,"__gridSize":8,"__opacity":1,"__pxTotalOffsetX":0,"__pxTotalOffsetY":0,"layerDefUid":11,"visible":true,"entityInstances":[
             {"__identifier":"Lift","__pivot":[0.5,1],"iid":"abc","width":8,"height":4,"px":[12,16],"fieldInstances":[
               {"__identifier":"stops","__type":"Array<Point>","__value":[{"cx":0,"cy":1},{"cx":1,"cy":0}]},
               {"__identifier":"name","__type":"String","__value":"lift one"},
               {"__identifier":"next","__type":"EntityRef","__value":{"entityIid":"def","layerIid":"l","levelIid":"v","worldIid":"w"}},
               {"__identifier":"empty","__type":"Int","__value":null}]}]},
           {"__identifier":"L","__type":"Tiles","__cWid":2,"__cHei":2,"__gridSize":8,"__opacity":0.5,"__pxTotalOffsetX":3,"__pxTotalOffsetY":0,"layerDefUid":10,"visible":true,
            "__tilesetDefUid":2,"intGridCsv":[],"autoLayerTiles":[],"entityInstances":[],
            "gridTiles":[{"px":[0,0],"f":0,"t":1},{"px":[0,0],"f":1,"t":2},{"px":[8,0],"f":0,"t":3},{"px":[10,8],"f":3,"t":4,"a":0.5}]}]}]}
        """;
        var map = Assert.Single(MapFile.Load("a/world.ldtk", path => path switch
        {
            "a/world.ldtk" => new MemoryStream(Encoding.UTF8.GetBytes(project)),
            "a/t.png" => new MemoryStream(PngWriter.Encode(32, 16, new byte[32 * 16 * 4])),
            _ => null
        })).Map;
        var layers = map.Layers.OfType<TileLayer>().ToArray();
        Assert.Equal(3, layers.Length);
        Assert.Equal((new Tile(1), new Tile(3)), (layers[0][0, 0], layers[0][1, 0]));
        Assert.Equal(new Tile(2, TileFlip.X), layers[1][0, 0]);
        Assert.Equal(new Tile(4, TileFlip.X | TileFlip.Y), layers[2][1, 1]);
        Assert.Equal((new Vector2(5, 0), .25f), (layers[2].Offset, layers[2].Tint.W));
        Assert.All(layers, l => Assert.Equal(new Vector2(.75f, 1), l.Parallax));
        Assert.Equal(new Vector2(100, -50), map.WorldPosition);
        var set = Assert.Single(map.Sets);
        Assert.Equal((TileShape.Solid, TileShape.RampUp, "hot"), (set[1], set[2], set.PropertiesOf(3).Text("data")));
        var lift = Assert.Single(map.Objects);
        Assert.Equal(("abc", "lift one", "Lift", new Vector2(8, 12)), (lift.Id, lift.Name, lift.Class, lift.Position));
        Assert.Equal([new(4, 12), new(12, 4)], lift.Properties.Points("stops"));
        Assert.Equal("def", lift.Properties.Text("next"));
        Assert.False(lift.Properties.Has("empty"));
    }

    [Fact]
    public void MapsWithMissingFilesOrOtherFormsSaySo()
    {
        string Fails(string file, string from, string to) => Assert.Throws<InvalidDataException>(() => Maps(file, (path, bytes) =>
            path == file ? Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace(from, to)) : bytes)).Message;
        Assert.Contains("isometric", Fails("tiled/cave.tmx", "orthogonal", "isometric"));
        Assert.Contains("'tiled/other.tsx' is missing", Fails("tiled/cave.tmx", "ground.tsx", "other.tsx"));
        Assert.Contains("outside of the assets", Fails("tiled/cave.tmx", "ground.tsx", "../../ground.tsx"));
        Assert.Contains("from its own folder", Fails("tiled/cave.tmx", "ground.tsx", "/etc/ground.tsx"));
        Assert.Contains("zlib, gzip or CSV", Fails("tiled/endless.tmx", "\"zlib\"", "\"zstd\""));
        Assert.Contains("none of the map's tile sets", Fails("tiled/cave.tmx", "0,0,0,17,", "0,0,0,99,"));
        Assert.Contains("damaged", Fails("tiled/cave.tmx", "</map>", ""));
        Assert.Contains("damaged", Fails("tiled/cave.tmj", "\"height\":10", "\"height\":"));
    }

    [Fact]
    public void GzipAndBareTilesLoadToo()
    {
        static byte[] Gzip()
        {
            var bytes = new byte[32];
            (bytes[0], bytes[4], bytes[7]) = (1, 2, 0x80);
            var packed = new MemoryStream();
            using (var gzip = new GZipStream(packed, CompressionLevel.Fastest)) gzip.Write(bytes);
            return packed.ToArray();
        }
        string Map(string data) => $"""
            <map orientation="orthogonal" width="4" height="2" tilewidth="8" tileheight="8"><tileset firstgid="1" name="t" tilewidth="8" tileheight="8"><image source="ground.png"/></tileset>
            <layer name="l" width="4" height="2">{data}</layer></map>
            """;
        foreach (string data in new[]
        {
            $"<data encoding=\"base64\" compression=\"gzip\">\n  {Convert.ToBase64String(Gzip())}\n</data>",
            "<data><tile gid=\"1\"/><tile gid=\"2147483650\"/><tile/><tile/><tile/><tile/><tile/><tile/></data>"
        })
        {
            var layer = MapFile.Load("tiled/x.tmx", path => path == "tiled/x.tmx" ? new MemoryStream(Encoding.UTF8.GetBytes(Map(data))) : File.OpenRead(Fixture(path)))[0].Map.Tiles("l");
            Assert.Equal((new Tile(0), new Tile(1, TileFlip.X), Tile.Empty), (layer[0, 0], layer[1, 0], layer[2, 0]));
        }
    }

    [Fact]
    public void TheManifestGivesSheetsAndFreshMaps()
    {
        const string manifest = """{"sheets":{"hero":"aseprite/player.aseprite"},"maps":{"cave":"tiled/cave.tmx","world":"ldtk/apart.ldtk"}}""";
        var assets = Assets.Load(new MemoryStream(Encoding.UTF8.GetBytes(manifest)), path => File.Exists(Fixture(path)) ? File.OpenRead(Fixture(path)) : null);
        Assert.Equal(14, assets.Sheet("hero").Pictures.Length);
        var art = assets.Map("cave");
        var ground = art.Map.Tiles("ground");
        var before = ground[0, 9];
        ground[0, 9] = Tile.Empty;
        Assert.Equal(before, assets.Map("cave").Map.Tiles("ground")[0, 9]);
        Assert.Equal(["Level_A", "Level_B", "Level_C"], assets.Levels("world"));
        Assert.Equal("Level_B", assets.Map("world", "Level_B").Map.Name);
        Assert.Contains("Level_A, Level_B, Level_C", Assert.Throws<KeyNotFoundException>(() => assets.Map("world", "Level_D")).Message);
    }
}
