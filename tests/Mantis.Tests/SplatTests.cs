using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SplatTests
{
    private static Vector3 Unit(Random random) => Vector3.Normalize(new(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f));

    internal static SplatSource Scatter(int count, int degree, int seed = 5)
    {
        var random = new Random(seed);
        Vector3 Point(float size) => size * new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f);
        int each = SplatHarmonics.Count(degree);
        return new(
            [.. Enumerable.Range(0, count).Select(_ => Point(20))],
            [.. Enumerable.Range(0, count).Select(_ => Quaternion.CreateFromAxisAngle(Unit(random), random.NextSingle() * 6))],
            [.. Enumerable.Range(0, count).Select(_ => new Vector3(.02f) + .05f * new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()))],
            [.. Enumerable.Range(0, count).Select(_ => .1f + .9f * random.NextSingle())],
            [.. Enumerable.Range(0, count).Select(_ => new Vector3(.5f) + Point(1.2f))],
            [.. Enumerable.Range(0, count * each).Select(_ => Point(.4f))]);
    }

    private static Vector3 Shade(SplatSource source, int i, Vector3 direction)
    {
        int each = SplatHarmonics.Count(source.Degree);
        Span<float> basis = stackalloc float[each];
        SplatHarmonics.Evaluate(direction, basis);
        var color = source.Colors[i];
        for (int k = 0; k < each; k++) color += basis[k] * source.Harmonics[i * each + k];
        return color;
    }

    private static Vector3 Spread(SplatSource source, int i, Vector3 axis) =>
        source.Scales[i] * Vector3.Transform(axis, Quaternion.Conjugate(source.Rotations[i]));

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3)]
    public void PlyKeepsEverySplat(int degree)
    {
        var source = Scatter(50, degree);
        using var file = new MemoryStream();
        source.WritePly(file);
        file.Position = 0;
        var back = SplatSource.ReadPly(file);
        Assert.Equal(degree, back.Degree);
        for (int i = 0; i < source.Count; i++)
        {
            Assert.Equal(source.Positions[i], back.Positions[i]);
            Assert.True(Vector3.Distance(source.Scales[i], back.Scales[i]) < 1e-6f);
            Assert.True(MathF.Abs(Quaternion.Dot(source.Rotations[i], back.Rotations[i])) > .99999f);
            Assert.Equal(source.Opacities[i], back.Opacities[i], 1e-5f);
            Assert.True(Vector3.Distance(source.Colors[i], back.Colors[i]) < 1e-5f);
        }
        for (int i = 0; i < source.Harmonics.Length; i++) Assert.Equal(source.Harmonics[i], back.Harmonics[i]);
    }

    [Theory]
    [InlineData("ply\nformat ascii 1.0\nelement vertex 1\nproperty float x\nend_header\n", "binary little endian")]
    [InlineData("ply\nformat binary_little_endian 1.0\nelement chunk 1\nproperty float min_x\nend_header\n", "compressed")]
    [InlineData("ply\nformat binary_little_endian 1.0\nelement vertex 1\nproperty float x\nend_header\n", "not Gaussian splats")]
    [InlineData("ply\nformat binary_little_endian 1.0\nelement vertex 1\nproperty list uchar int i\nend_header\n", "list")]
    [InlineData("glTF", "PLY header")]
    [InlineData("obj\nend_header\n", "PLY file")]
    public void OtherPlyFilesSayWhy(string text, string reason) =>
        Assert.Contains(reason, Assert.Throws<InvalidDataException>(() => SplatSource.ReadPly(new MemoryStream(Encoding.ASCII.GetBytes(text)))).Message);

    [Fact]
    public void ShortPlyFails()
    {
        using var file = new MemoryStream();
        Scatter(3, 0).WritePly(file);
        file.SetLength(file.Length - 1);
        file.Position = 0;
        Assert.Throws<EndOfStreamException>(() => SplatSource.ReadPly(file));
    }

    // Splats at one, two and three along X in the encodings that the extension allows.
    internal static (string Json, byte[] Data) Gltf(string space = "srgb_rec709_display", string extra = "", string node = "")
    {
        using var data = new MemoryStream();
        using var writer = new BinaryWriter(data);
        for (int i = 1; i <= 3; i++) foreach (float f in new float[] { i, 0, 0 }) writer.Write(f);
        for (int i = 0; i < 3; i++) foreach (short s in new short[] { 0, 0, 23170, 23170 }) writer.Write(s);
        for (int i = 0; i < 3; i++) foreach (ushort s in new ushort[] { 65535, 32768, 6554, 0 }) writer.Write(s); // Stride 8.
        writer.Write((byte)255); writer.Write((byte)51); writer.Write((byte)0); writer.Write((byte)0);
        for (int i = 0; i < 3; i++) foreach (float f in new[] { 1f, 0, -1 }) writer.Write(f);
        for (int n = 0; n < 3; n++) for (int i = 0; i < 3; i++) foreach (float f in new float[] { n == 2 ? 1 : 0, 0, 0 }) writer.Write(f);
        string views = string.Join(',', new (int At, int Size, int Stride)[] { (0, 36, 0), (36, 24, 0), (60, 24, 8), (84, 4, 0), (88, 36, 0), (124, 108, 0) }
            .Select(static v => $$"""{"buffer":0,"byteOffset":{{v.At}},"byteLength":{{v.Size}}{{(v.Stride > 0 ? $",\"byteStride\":{v.Stride}" : "")}} }"""));
        string Accessor(int view, int type, string kind, bool unit = false, int at = 0) =>
            $$"""{"bufferView":{{view}},"byteOffset":{{at}},"componentType":{{type}},"count":3,"type":"{{kind}}","normalized":{{(unit ? "true" : "false")}} }""";
        string json = $$"""
            {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[1]}],
             "nodes":[{"mesh":0{{node}} },{"children":[0],"translation":[0,5,0]}],
             "buffers":[{"byteLength":{{data.Length}}{{extra}} }],"bufferViews":[{{views}}],
             "accessors":[{{Accessor(0, 5126, "VEC3")}},{{Accessor(1, 5122, "VEC4", true)}},{{Accessor(2, 5123, "VEC3", true)}},{{Accessor(3, 5121, "SCALAR", true)}},
              {{Accessor(4, 5126, "VEC3")}},{{Accessor(5, 5126, "VEC3")}},{{Accessor(5, 5126, "VEC3", false, 36)}},{{Accessor(5, 5126, "VEC3", false, 72)}}],
             "meshes":[{"primitives":[{"mode":0,"attributes":{"POSITION":0,"KHR_gaussian_splatting:ROTATION":1,"KHR_gaussian_splatting:SCALE":2,
              "KHR_gaussian_splatting:OPACITY":3,"KHR_gaussian_splatting:SH_DEGREE_0_COEF_0":4,"KHR_gaussian_splatting:SH_DEGREE_1_COEF_0":5,
              "KHR_gaussian_splatting:SH_DEGREE_1_COEF_1":6,"KHR_gaussian_splatting:SH_DEGREE_1_COEF_2":7},
              "extensions":{"KHR_gaussian_splatting":{"kernel":"ellipse","colorSpace":"{{space}}"} } },{"attributes":{"POSITION":0} }]}]}
            """;
        return (json, data.ToArray());
    }

    private static MemoryStream Glb(string json, byte[] data)
    {
        var text = Encoding.UTF8.GetBytes(json.PadRight((Encoding.UTF8.GetByteCount(json) + 3) / 4 * 4));
        var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true);
        foreach (int i in new[] { 0x46546c67, 2, 28 + text.Length + data.Length, text.Length, 0x4e4f534a }) writer.Write(i);
        writer.Write(text);
        writer.Write(data.Length);
        writer.Write(0x004e4942);
        writer.Write(data);
        output.Position = 0;
        return output;
    }

    [Fact]
    public void GltfPlacesSplatsByTheirNodes()
    {
        // Half a turn about Y and twice the size.
        var (json, data) = Gltf(node: ",\"rotation\":[0,1,0,0],\"scale\":[2,2,2]");
        var splats = SplatSource.ReadGltf(Glb(json, data));
        Assert.Equal((3, 1, false), (splats.Count, splats.Degree, splats.Linear));
        Assert.True(Vector3.Distance(new(-4, 5, 0), splats.Positions[1]) < 1e-5f);
        Assert.Equal([1f, .2f, 0f], splats.Opacities);
        Assert.True(Vector3.Distance(new(2, 1, .2f), splats.Scales[0]) < 1e-3f);
        // A quarter turn about Z puts the longest axis on Y, where half a turn about Y leaves it.
        Assert.True(Spread(splats, 0, Vector3.UnitY).Length() > 1.99f);
        Assert.True(Vector3.Distance(new(.5f + SplatHarmonics.Zero, .5f, .5f - SplatHarmonics.Zero), splats.Colors[0]) < 1e-6f);
        // Red was brightest along -X. The half turn makes that +X.
        Assert.True(Shade(splats, 0, Vector3.UnitX).X > Shade(splats, 0, -Vector3.UnitX).X + .9f);
    }

    [Fact]
    public void GltfReadsSeparateAndInlineBuffers()
    {
        var (json, data) = Gltf("lin_rec709_display", ",\"uri\":\"town%20wall.bin\"");
        string? asked = null;
        var splats = SplatSource.ReadGltf(new MemoryStream(Encoding.UTF8.GetBytes(json)), name => { asked = name; return new MemoryStream(data); });
        Assert.Equal("town wall.bin", asked);
        Assert.True(splats.Linear);
        (json, data) = Gltf(extra: $",\"uri\":\"data:application/octet-stream;base64,{Convert.ToBase64String(data)}\"");
        Assert.Equal(3, SplatSource.ReadGltf(new MemoryStream(Encoding.UTF8.GetBytes(json))).Count);
    }

    [Theory]
    [InlineData("\"ellipse\"", "\"cube\"", "kernel")]
    [InlineData("srgb_rec709_display", "rec2020", "color space")]
    [InlineData("\"mode\":0", "\"mode\":4", "points")]
    [InlineData("\"kernel\"", "\"extensions\":{\"KHR_gaussian_splatting_compression_spz_2\":{}},\"kernel\"", "compression")]
    [InlineData("\"count\":3", "\"count\":4", "leaves its buffer")]
    [InlineData("\"extensions\":{", "\"extras\":{", "no primitive")]
    [InlineData("\"children\":[0]", "\"children\":[0,0]", "two parents")]
    [InlineData("\"bufferView\":3", "\"bufferView\":30", "Invalid glTF")]
    public void DamagedGltfSaysWhy(string from, string to, string reason)
    {
        var (json, data) = Gltf();
        Assert.Contains(from, json);
        Assert.Contains(reason, Assert.Throws<InvalidDataException>(() => SplatSource.ReadGltf(Glb(json.Replace(from, to), data))).Message);
    }

    [Fact]
    public void ViewDependentColorTurnsWithTheScene()
    {
        var source = Scatter(20, 3);
        var turn = Quaternion.CreateFromYawPitchRoll(.7f, -1.1f, 2.3f);
        var placed = source.Transformed(Matrix4x4.CreateScale(3) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(1, 2, 3));
        var random = new Random(1);
        for (int i = 0; i < source.Count; i++)
        {
            var d = Unit(random);
            Assert.True(Vector3.Distance(Shade(source, i, d), Shade(placed, i, Vector3.Transform(d, turn))) < 1e-4f);
            Assert.Equal(3 * Spread(source, i, d).Length(), Spread(placed, i, Vector3.Transform(d, turn)).Length(), 1e-4f);
        }
        Assert.Throws<ArgumentException>(() => source.Transformed(Matrix4x4.CreateScale(1, 2, 1)));
        Assert.Throws<ArgumentException>(() => source.Transformed(Matrix4x4.CreateScale(-1, 1, 1)));
    }

    [Fact]
    public void PackingStaysClose()
    {
        var source = Scatter(3000, 3);
        var cloud = SplatCloud.Build(source, new() { MinOpacity = 0 });
        var packed = cloud.Unpack();
        Assert.Equal((source.Count, 3), (packed.Count, packed.Degree));
        // Each splat of the source has one close to it with the same looks.
        var nearest = source.Positions.Select((p, i) => (i, At: Enumerable.Range(0, packed.Count).MinBy(j => Vector3.DistanceSquared(p, packed.Positions[j])))).ToArray();
        Assert.Equal(source.Count, nearest.Select(static n => n.At).Distinct().Count());
        foreach (var (i, j) in nearest)
        {
            Assert.True(Vector3.Distance(source.Positions[i], packed.Positions[j]) < .012f);
            Assert.True(Vector3.Distance(source.Scales[i], packed.Scales[j]) < .001f);
            Assert.True(MathF.Abs(Quaternion.Dot(source.Rotations[i], packed.Rotations[j])) > .99999f);
            Assert.Equal(source.Opacities[i], packed.Opacities[j], .002f + 1e-6f);
            Assert.True(Vector3.Distance(source.Colors[i], packed.Colors[j]) < .005f);
            for (int k = 0; k < 15; k++) Assert.True(Vector3.Distance(source.Harmonics[15 * i + k], packed.Harmonics[15 * j + k]) < .0015f);
        }
    }

    [Fact]
    public void FileReturnsTheSameCloud()
    {
        SplatCollider[] boxes = [new(new(1, 2, 3), new(4, 5, 6)), new(default, Vector3.One, Quaternion.CreateFromAxisAngle(Vector3.UnitY, .3f))];
        var cloud = SplatCloud.Build(Scatter(20_000, 1), new() { Colliders = boxes });
        using var file = new MemoryStream();
        cloud.Save(file);
        file.Position = 0;
        var back = SplatCloud.Load(file);
        Assert.Equal(file.Length, file.Position);
        Assert.Equal(cloud.Splats, back.Splats);
        Assert.Equal(cloud.Harmonics, back.Harmonics);
        Assert.Equal(cloud.Blocks, back.Blocks);
        Assert.Equal(boxes, back.Colliders);
        Assert.Equal((cloud.Bounds, cloud.Count, cloud.Degree), (back.Bounds, back.Count, back.Degree));
        Assert.Equal(cloud.Detail, back.Detail);
    }

    [Fact]
    public void DamagedFilesFail()
    {
        using var file = new MemoryStream();
        SplatCloud.Build(Scatter(600, 0)).Save(file);
        var data = file.ToArray();
        // Magic, version, counts, a group's level, a block's splat count, and an end that is missing.
        foreach (int at in new[] { 0, 4, 8, 12, 16, 48 + 24, 48 + 28, 48 + 32 })
        {
            var broken = (byte[])data.Clone();
            BinaryPrimitives.WriteInt32LittleEndian(broken.AsSpan(at), 0x7fffffff);
            Assert.Contains("town", Assert.Throws<InvalidDataException>(() => SplatCloud.Load(new MemoryStream(broken), "town")).Message);
        }
        Assert.Throws<InvalidDataException>(() => SplatCloud.Load(new MemoryStream(data, 0, data.Length - 1)));
    }

    // A flat wall of overlapping splats with a slow change of color.
    [Fact]
    public void SelectionMatchesIndividualBlocksAcrossClippingBudgetRetriesAndTruncation()
    {
        var cloud = SplatCloud.Build(Wall(129));
        var selection = new SplatSelection();
        var scene = new Scene { SplatPixelError = 0, ViewProjection = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 100) };
        foreach (float x in new[] { 0f, 6f, -6f, 40f, 0f })
            scene.Splats.Add(new(cloud, Matrix4x4.CreateTranslation(x, 0, -12)));
        scene.Splats[^1].Opacity = 0;
        foreach (int limit in new[] { 1024, 80, 2, 0, 1024 })
        {
            selection.Update(scene, default, 800, 800, limit);
            var expected = new List<SplatSelection.Entry>();
            float error = 0;
            for (int attempt = 0; ; attempt++)
            {
                expected.Clear();
                var lod = LodProjection.Create(scene.ViewProjection, 800, 800, error);
                for (int i = 0; i < scene.Splats.Count; i++)
                {
                    if (scene.Splats[i].Opacity == 0) continue;
                    var model = scene.Splats[i].Model;
                    foreach (var group in cloud.Groups)
                    {
                        var (min, max) = group.Bounds;
                        float allowed = lod.LocalLimit((min + max) * .5f, (max - min) * .5f, model);
                        var chosen = group.Levels[0];
                        foreach (var level in group.Levels)
                            if (level.Blocks > 0 && level.Error <= allowed) chosen = level;
                        for (int b = chosen.First; b < chosen.First + chosen.Blocks; b++)
                        {
                            var box = cloud.BlockBounds[b];
                            if (Geometry.Visible(box.Min, box.Max, model * scene.ViewProjection)) expected.Add(new(b, i));
                        }
                    }
                }
                if (expected.Count <= limit || attempt == 24) break;
                error = Math.Max(error, .5f) * 1.5f;
            }
            Assert.Equal(error, selection.PixelError);
            Assert.Equal(expected.Take(limit), selection.Entries.ToArray());
            Assert.Equal(expected.Take(limit).Sum(e => (int)cloud.Blocks[(e.Block + 1) * SplatCloud.BlockWords - 1]), selection.Splats);
        }
    }

    private static SplatSource Wall(int side)
    {
        int count = side * side;
        var positions = new Vector3[count];
        var colors = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            positions[i] = new((i % side + .5f) / side * 8 - 4, (i / side + .5f) / side * 8 - 4, 0);
            colors[i] = new(.5f + positions[i].X / 10, .5f + positions[i].Y / 10, .3f);
        }
        return new(positions, [.. Enumerable.Repeat(Quaternion.Identity, count)], [.. Enumerable.Repeat(new Vector3(5f / side, 5f / side, .001f), count)],
            [.. Enumerable.Repeat(.9f, count)], colors);
    }

    [Fact]
    public void CoarseLevelsKeepShapeAndColor()
    {
        const float Covered = .9f * 5 * 5;
        var cloud = SplatCloud.Build(Wall(256));
        Assert.Equal([65536, 16384, 4096, 1024], cloud.Detail.Select(static d => d.Splats));
        for (int l = 1; l < 4; l++)
        {
            // One step quadruples the area of a splat, so it moves the finer ones by about half its width.
            Assert.InRange(cloud.Detail[l].Error, cloud.Detail[l - 1].Error * 1.5f, 8f / 256 * (1 << l) * 2);
            var level = cloud.Unpack(l);
            // A wall stays a wall: together the splats cover as much as before.
            Assert.InRange(Enumerable.Range(0, level.Count).Sum(i => level.Opacities[i] * level.Scales[i].X * level.Scales[i].Y), .9f * Covered, 1.1f * Covered);
            for (int i = 0; i < level.Count; i++)
            {
                Assert.True(MathF.Abs(level.Positions[i].Z) < .001f && Spread(level, i, Vector3.UnitZ).Length() < .01f);
                Assert.True(Vector3.Distance(level.Colors[i], new(.5f + level.Positions[i].X / 10, .5f + level.Positions[i].Y / 10, .3f)) < .01f);
                Assert.True(level.Opacities[i] > .85f);
            }
        }
    }

    [Fact]
    public void OptionsLeaveOutWhatNobodySees()
    {
        var source = Scatter(1000, 3);
        source.Opacities.AsSpan(0, 400).Fill(.001f);
        var cloud = SplatCloud.Build(source, new() { Degree = 1 });
        Assert.Equal((600, 1), (cloud.Count, cloud.Degree));
        source.Opacities.AsSpan().Fill(0);
        Assert.Throws<InvalidDataException>(() => SplatCloud.Build(source));
        var inside = source.Cropped(new(new(-5), new(5)));
        Assert.All(inside.Positions, static p => Assert.True(MathF.Max(MathF.Abs(p.X), MathF.Max(MathF.Abs(p.Y), MathF.Abs(p.Z))) <= 5));
        Assert.Throws<InvalidDataException>(() => source.Cropped(new(new(50), new(60))));
    }

    [Fact]
    public void CollidersFollowTheSceneAndStopACharacter()
    {
        var wall = new SplatCollider(new(2, 1, 0), new(.5f, 1, 3));
        var model = Matrix4x4.CreateScale(2) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 0, 1);
        var solid = wall.Placed(model).Solid();
        Assert.True(Vector3.Distance(new(0, 2, -3), solid.Center) < 1e-4f);
        Assert.True(Vector3.Distance(new(6, 2, 1), solid.HalfSize) < 1e-3f);
        var walker = new CharacterMotor(new(0, 0, 3), new(.3f, .9f, .3f));
        var floor = PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20));
        for (int i = 0; i < 240; i++) walker.Step(new(0, -3), [floor, solid]);
        Assert.InRange(walker.Feet.Z, -1.8f, -1.6f);
        Assert.Throws<InvalidOperationException>(() => wall.Placed(Matrix4x4.CreateRotationY(.4f)).Solid());
        Assert.Throws<ArgumentException>(() => SplatCloud.Build(Scatter(5, 0), new() { Colliders = [new(default, new(1, 0, 1))] }));
    }
}
