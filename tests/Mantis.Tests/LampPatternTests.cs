using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LampPatternTests
{
    // Dark on the left and red on the right, over blue at the top.
    private static Atlas Picture(int side = 64)
    {
        var pixels = new byte[4 * side * side];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
                (pixels[4 * (y * side + x)], pixels[4 * (y * side + x) + 2], pixels[4 * (y * side + x) + 3]) = ((byte)(x < side / 2 ? 0 : 255), (byte)(y < side / 2 ? 255 : 0), 255);
        return new(side, side, pixels);
    }

    private static readonly LampPattern Slide = LampPattern.FromPicture(Picture());
    // At Z = 0, shining to -Z with Y up, so its right is +X.
    private static readonly LocalLight Projector = LocalLight.Spot(new(0, 1, 0), new(10), 20, -Vector3.UnitZ, .3f, .5f) with { Pattern = Slide };

    private static Scene Lit(params LocalLight[] lights) => new()
    {
        Lighting = new Lighting(Matrix4x4.Identity, default, default, default, default), LocalLights = lights
    };

    [Fact]
    public void APictureStandsUprightAsSeenFromTheLamp()
    {
        Assert.Equal(Vector3.UnitX, Slide.Toward(Projector, new(.2f, -.2f, -1)));
        Assert.Equal(new Vector3(1, 0, 1), Slide.Toward(Projector, new(.2f, .2f, -1)));
        Assert.Equal(Vector3.UnitZ, Slide.Toward(Projector, new(-.2f, .2f, -1)));
        // Turning the lamp turns the picture.
        Assert.Equal(Vector3.UnitX, Slide.Toward(Projector with { Up = Vector3.UnitX }, new(-.2f, -.2f, -1)));
        // Around a lamp the middle of the picture faces up, and its top lies behind the lamp.
        var bulb = LocalLight.Point(default, Vector3.One, 5) with { Pattern = Slide, Direction = -Vector3.UnitZ };
        Assert.Equal(Vector3.UnitX, Slide.Toward(bulb, new(1, .2f, -1)));
        Assert.Equal(Vector3.UnitZ, Slide.Toward(bulb, new(-1, .2f, 1)));
        // A smaller picture has darkness around it.
        var small = LampPattern.FromPicture(Picture(), scale: .5f);
        Assert.Equal(new Vector3(1, 0, 1), small.Toward(Projector with { Pattern = small }, new(.1f, .1f, -1)));
        Assert.Equal(Vector3.Zero, small.Toward(Projector with { Pattern = small }, new(.3f, .3f, -1)));
    }

    [Fact]
    public void TheShaderTilesHoldEveryVersionOfThePicture()
    {
        var tile = Slide.For(Projector);
        Assert.Equal((false, false, 0), (tile.Around, tile.Plain, tile.Kind));
        Assert.Same(tile, Slide.For(Projector with { OuterAngle = .7f }));
        Assert.Equal(LampPattern.TileWidth * LampPattern.Side, tile.Texels.Length);
        // patternLevel in lit.frag: four neighbors in each texel, red in the highest eight bits.
        for (int level = 0; level < LampPattern.Levels; level++)
        {
            int count = 256 >> level, left = level == 0 ? 0 : 256, top = level == 0 ? 0 : 256 - (512 >> level);
            Vector3 Look(float u, float v)
            {
                float x = u * (count - 1) + .5f, y = v * (count - 1) + .5f;
                int i = Math.Min((int)x, count - 1), j = Math.Min((int)y, count - 1);
                var four = tile.Texels[(top + j) * LampPattern.TileWidth + left + i];
                Vector3 sum = default;
                for (int n = 0; n < 4; n++)
                {
                    int packed = (int)four[n];
                    var c = new Vector3(packed >> 16, packed >> 8 & 255, packed & 255) / 255;
                    sum += c * c * ((n & 1) == 0 ? 1 - (x - i) : x - i) * (n < 2 ? 1 - (y - j) : y - j);
                }
                return sum;
            }
            if (level == 7)
            {
                // The coarsest version is one texel, the average of the picture.
                Assert.Equal(.5f, Look(.5f, .5f).X, .01f);
                continue;
            }
            Assert.Equal(new Vector3(0, 0, 1), Look(.1f, .1f));
            Assert.Equal(new Vector3(1, 0, 0), Look(.9f, .9f));
            Assert.Equal(new Vector3(1, 0, 1), Look(1, 0));
        }
        Assert.Equal(.5f, tile.Mean.X, .01f);
        Assert.Equal(0, tile.Mean.Y);
    }

    private const string Ies = """
        IESNA:LM-63-2002
        [TEST] Mantis
        [LUMINAIRE] A downlight with a tail
        TILT=NONE
        1 1000 2 3 3 1 1 0 0 0
        1.0 1.0 50
        0 45 90
        0 90 180
        100 50 0
        100 60 0
        100 90 10
        """;

    [Fact]
    public void AnIesFileGivesTheMeasuredLightInEachDirection()
    {
        var measured = LampPattern.FromIes(Ies, "downlight");
        Assert.Equal(("downlight", 200f), (measured.Name, measured.Candela));
        var lamp = LocalLight.Point(default, Vector3.One, 5) with { Pattern = measured, Up = Vector3.UnitX };
        float At(float down, float around)
        {
            var (sinV, cosV) = MathF.SinCos(down * MathF.PI / 180);
            var (sinH, cosH) = MathF.SinCos(around * MathF.PI / 180);
            var right = Vector3.Cross(-Vector3.UnitY, Vector3.UnitX);
            return measured.Toward(lamp, -Vector3.UnitY * cosV + Vector3.UnitX * (sinV * cosH) + right * (sinV * sinH)).X;
        }
        Assert.Equal(1, At(0, 0), .02f);
        Assert.Equal(.5f, At(45, 0), .02f);
        Assert.Equal(.6f, At(45, 90), .02f);
        Assert.Equal(.9f, At(45, 180), .02f);
        // The half that the file leaves out mirrors the other.
        Assert.Equal(.6f, At(45, 270), .02f);
        Assert.Equal(.55f, At(45, 315), .02f);
        Assert.Equal(.25f, At(67.5f, 0), .02f);
        Assert.Equal(0, At(120, 180), .02f);
        Assert.True(measured.For(lamp).Plain);

        foreach (var (from, to) in new[] { ("TILT=NONE", "TILT=lamp.tlt"), ("3 3 1 1 0", "3 3 2 1 0"), ("0 90 180", "0 90 170"), ("0 45 90", "0 45 45"), ("100 90 10", "100 90"), ("100 60 0", "100 x 0"), ("TILT=NONE", "") })
            Assert.Throws<InvalidDataException>(() => LampPattern.FromIes(Ies.Replace(from, to)));
        // One horizontal angle is the same all around, and a tilt table does not matter upright.
        var round = LampPattern.FromIes("IESNA\nTILT=INCLUDE\n1 2 0 90 1 .8\n1 -1 1 2 1 1 2 0 0 0 1 1 9\n0 90\n0\n40, 20");
        Assert.Equal(40, round.Candela);
        Assert.Equal(.75f, round.Toward(lamp with { Pattern = round }, new(1, -1, 0)).X, .01f);
    }

    [Fact]
    public void ProfilesScaleToTheirBrightestDirection()
    {
        var wall = LampPattern.FromProfile(static (down, _) => down < MathF.PI / 2 ? 3 : 0);
        var lamp = LocalLight.Point(default, Vector3.One, 5) with { Pattern = wall };
        Assert.Equal(Vector3.One, wall.Toward(lamp, new(1, -2, 0)));
        Assert.Equal(Vector3.Zero, wall.Toward(lamp, new(1, 2, 0)));
        Assert.Equal(.5f, wall.Mean(lamp).X, .01f);
        // All of a narrow cone is lit.
        Assert.Equal(1, wall.Mean(LocalLight.Spot(default, Vector3.One, 5, -Vector3.UnitY, .2f, .4f)).X);
        Assert.Throws<ArgumentException>(() => LampPattern.FromProfile(static (_, _) => 0));
        Assert.Throws<ArgumentException>(() => LampPattern.FromProfile(static (_, _) => float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => LampPattern.FromPicture(Picture(), scale: 2));
    }

    [Fact]
    public void LampsKeepThePlacesOfTheirPatterns()
    {
        var others = Enumerable.Range(0, LampPattern.Limit).Select(i => LampPattern.FromProfile((_, _) => 1 + i)).ToArray();
        var buffer = new LocalLightBuffer();
        buffer.Update(Lit(Projector, LocalLight.Point(default, Vector3.One, 5), Projector with { Pattern = others[0] }, Projector));
        Assert.Equal(2, buffer.PatternSlots);
        Assert.Same(Slide.For(Projector), buffer.Patterns[0]);
        // The first goes, and the second stays where the host uploaded it.
        buffer.Update(Lit(Projector with { Pattern = others[0] }));
        Assert.Equal(2, buffer.PatternSlots);
        Assert.Null(buffer.Patterns[0]);
        buffer.PlacePatterns(1000);
        // One lamp takes four texels, then its three further ones start.
        var record = buffer.Texels.AsSpan(16, 12);
        Assert.Equal(-1, record[2]);
        Assert.Equal([1000f, 256f, 3f], record.Slice(8, 3).ToArray());
        buffer.Update(Lit());
        Assert.Equal(0, buffer.PatternSlots);
        Assert.Throws<ArgumentException>(() => buffer.Update(Lit([Projector, .. others.Select(o => Projector with { Pattern = o })])));
    }

    [Fact]
    public void PatternsNeedALampThatCanThrowThem()
    {
        RenderGraph.ForScene(Lit(Projector));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(LocalLight.Area(default, Vector3.One, 5, Vector3.UnitZ, 1, 1) with { Pattern = Slide })));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(Projector with { Up = Vector3.UnitZ })));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Lit(LocalLight.Point(default, Vector3.One, 5) with { Pattern = Slide, Up = Vector3.UnitY })));
    }

    [Fact]
    public void BouncedLightTakesTheColorOfThePattern()
    {
        var pixels = new byte[16];
        for (int i = 0; i < 4; i++) (pixels[4 * i], pixels[4 * i + 3]) = (255, 255);
        var red = LampPattern.FromPicture(new Atlas(2, 2, pixels));
        var floor = new Batch(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, 1) },
            [new(Matrix4x4.CreateScale(4, 1, 4) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]);
        var lamp = LocalLight.Spot(new(0, 2, 0), new(20), 6, -Vector3.UnitY, .3f, .6f);
        Half[] Bake(LocalLight light) => LightBaker.Bake(new LightBake("room")
        {
            Samples = 16, ProbeSpacing = 1, ProbeVolume = new(new(-1, .5f, -1), new(1, 1.5f, 1)), LocalLights = [light]
        }.Add([floor])).Light.Pixels;
        var tinted = Bake(lamp with { Intensity = new(20, 0, 0) });
        var patterned = Bake(lamp with { Pattern = red });
        Assert.Equal(tinted.Length, patterned.Length);
        for (int i = 0; i < tinted.Length; i++) Assert.Equal((float)tinted[i], (float)patterned[i], .002f);
        Assert.NotEqual(tinted, Bake(lamp));
    }
}
