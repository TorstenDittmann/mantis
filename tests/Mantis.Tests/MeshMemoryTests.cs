using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;
using static Mantis.Gpu.Api;

namespace Mantis.Tests;

public sealed class MeshMemoryTests
{
    private static Mesh Cube() => new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]);

    private static Vertex At(Vector3 normal = default, Vector4? color = null, Vector2 uv = default) =>
        new(new(1.1f, -2.2f, 3.3f), normal == default ? Vector3.UnitY : normal, color ?? Vector4.One, uv);

    [Fact]
    public void PackedNormalsStayWithinATenthOfADegree()
    {
        var random = new Random(7);
        double worst = 0;
        for (int i = 0; i < 100_000; i++)
        {
            var n = new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f);
            if (n.LengthSquared() < 1e-4f) continue;
            n = Vector3.Normalize(n);
            worst = Math.Max(worst, Vector3.Distance(n, CompactVertices.UnpackNormal(CompactVertices.PackNormal(n))));
        }
        Assert.InRange(worst, 0, .0004);
        foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
        {
            Assert.Equal(axis, CompactVertices.UnpackNormal(CompactVertices.PackNormal(axis)));
            Assert.Equal(-axis, CompactVertices.UnpackNormal(CompactVertices.PackNormal(-axis)));
        }
        Assert.Equal(Vector3.Zero, CompactVertices.UnpackNormal(CompactVertices.PackNormal(Vector3.Zero)));
    }

    [Fact]
    public void EachMeshGetsTheSmallestLayoutThatKeepsItsData()
    {
        const GPUVertexLayout Compact = GPUVertexLayout.Compact, Color = GPUVertexLayout.WideColor, Uv = GPUVertexLayout.WideUv,
            Fixed = GPUVertexLayout.FixedColor, Scalar = GPUVertexLayout.ScalarUv;
        void Is(GPUVertexLayout color, GPUVertexLayout data, params Vertex[] vertices) =>
            Assert.Equal(new CompactVertices.Layouts(color, data), CompactVertices.Choose(vertices));
        Is(Compact, Compact, At());
        Is(Compact, Compact, At(uv: new(-1, 1)), At(uv: new(.25f, 3)));
        // A color may round, but not one that a surface shader may read as data.
        Is(Compact, Compact | Color, At(color: new(.3f, .5f, .7f, 1)));
        Is(Compact | Color, Compact | Color, At(color: new(1.5f, 0, 0, 1)));
        Is(Compact | Color, Compact | Color, At(color: new(-1, 0, 0, 1)));
        Is(Compact | Color, GPUVertexLayout.Full, At(color: new(1000.3f, 0, 0, 1)));
        // Tiles far from the origin of the UVs lose too much in 16 bits.
        Is(Compact | Uv, Compact | Uv, At(uv: new(41.337f, .1f)));
        Is(Compact | Color | Uv, Compact | Color | Uv, At(color: new(2, 0, 0, 1), uv: new(41.337f, .1f)));
        Is(Compact, Compact, At(uv: new(41, 4096)));
        // Numbers in vertex colors and U, as a tree's bark may have them.
        Is(Compact | Color | Scalar, Compact | Fixed | Scalar, At(color: new(1.7f, 15.3f, -2.2f, 1), uv: new(200_001, 0)));
        Is(Compact | Color, Compact | Fixed | Scalar, At(color: new(1.7f, 15.3f, -2.2f, 1), uv: new(.5f, 0)));
        Is(Compact | Color, Compact | Fixed | Uv, At(color: new(1.7f, 15.3f, -2.2f, 1), uv: new(.5f, .5f)));
        foreach (var full in new[]
        {
            At(normal: new(0, 2, 0)), At(normal: new(float.NaN, 1, 0)), At(uv: new(float.NaN, 0)),
            At(uv: new(0, float.PositiveInfinity)), At(color: new(1e6f, 0, 0, 1)), At(color: new(0, float.NaN, 0, 1))
        }) Is(GPUVertexLayout.Full, GPUVertexLayout.Full, At(), full);
        Assert.Equal([48, 24, 28, 28, 32, 28, 32], new[] { GPUVertexLayout.Full, Compact, Compact | Color, Compact | Uv, Compact | Color | Uv,
            Compact | Fixed | Scalar, Compact | Fixed | Uv }.Select(GPUVertexSize));
    }

    [Fact]
    public void PackedVerticesDecodeWithinTheirLimits()
    {
        var random = new Random(3);
        float Next(float span) => (random.NextSingle() - .5f) * 2 * span;
        for (int round = 0; round < 200; round++)
        {
            float span = MathF.Pow(2, round % 8 - 4);
            var vertices = Enumerable.Range(0, 32).Select(_ => new Vertex(new(Next(100), Next(100), Next(100)),
                Vector3.Normalize(new(Next(1), Next(1), Next(1) + 1.5f)),
                new(random.NextSingle(), random.NextSingle(), random.NextSingle(), random.NextSingle()), new(Next(span), Next(span)))).ToArray();
            var layout = CompactVertices.Choose(vertices).Color;
            Assert.NotEqual(GPUVertexLayout.Full, layout);
            int size = GPUVertexSize(layout);
            var bytes = new byte[size * vertices.Length];
            CompactVertices.Pack(vertices, layout, bytes);
            for (int i = 0; i < vertices.Length; i++)
            {
                var at = bytes.AsSpan(i * size);
                uint normal = BitConverter.ToUInt32(at[12..]);
                Assert.Equal(vertices[i].Position, MemoryMarshal.Read<Vector3>(at));
                Assert.InRange(Vector3.Distance(vertices[i].Normal, CompactVertices.UnpackNormal(normal)), 0, .0004f);
                var color = CompactVertices.UnpackColor(BitConverter.ToUInt32(at[16..]));
                // An sRGB texture of eight bits rounds about as much.
                Assert.InRange(Vector4.Distance(Vector4.SquareRoot(vertices[i].Color with { W = 0 }), Vector4.SquareRoot(color with { W = 0 })), 0, .0035f);
                Assert.InRange(MathF.Abs(vertices[i].Color.W - color.W), 0, .002f);
                var uv = (layout & GPUVertexLayout.WideUv) != 0 ? MemoryMarshal.Read<Vector2>(at[20..])
                    : CompactVertices.UnpackUv(BitConverter.ToUInt32(at[20..]), normal);
                Assert.InRange(Vector2.Distance(vertices[i].UV, uv), 0, 2f / 8192);
            }
        }
    }

    [Fact]
    public void FixedPointColorsAndScalarUvsKeepShaderData()
    {
        var random = new Random(5);
        var vertices = Enumerable.Range(0, 5000).Select(i => At(color: new(random.NextSingle() * 2, random.NextSingle() * 31.9f,
            random.NextSingle() * 8 - 4, 1), uv: new(random.Next(1 << 24), 0))).ToArray();
        var layout = CompactVertices.Choose(vertices).Data;
        Assert.Equal(GPUVertexLayout.Compact | GPUVertexLayout.FixedColor | GPUVertexLayout.ScalarUv, layout);
        var bytes = new byte[28 * vertices.Length];
        CompactVertices.Pack(vertices, layout, bytes);
        for (int i = 0; i < vertices.Length; i++)
        {
            var at = bytes.AsSpan(i * 28);
            float step = (1u << (int)(MemoryMarshal.Read<uint>(at[12..]) >> 28)) / 32768f;
            for (int c = 0; c < 4; c++)
                Assert.InRange(MathF.Abs(vertices[i].Color[c] - MemoryMarshal.Read<short>(at[(16 + 2 * c)..]) * step), 0, 1f / 2048);
            Assert.Equal(1, MemoryMarshal.Read<short>(at[22..]) * step, 1f / 2048);
            Assert.Equal(vertices[i].UV.X, MemoryMarshal.Read<float>(at[24..]));
        }
    }

    [Fact]
    public void WaitingGeometryCompressesWithoutLoss()
    {
        var random = new Random(1);
        // Every bit pattern has to survive, NaN payloads and negative zero included.
        var noise = new uint[3000];
        for (int i = 0; i < noise.Length; i++) noise[i] = (uint)random.NextInt64() & 0xff0000ff;
        var again = new uint[noise.Length];
        GeometryCompression.Expand(GeometryCompression.Compress(noise)!, again);
        Assert.Equal(noise, again);
        Assert.Null(GeometryCompression.Compress(new uint[10]));

        var vertices = Enumerable.Range(0, 4000).Select(i => new Vertex(new(i % 63 * .1f, MathF.Sin(i), i / 63 * .1f), Vector3.UnitY,
            new(1, .5f, -0f, 1), new(i % 63, 0))).ToArray();
        var indices = Enumerable.Range(0, 12000).Select(i => (uint)(i / 3 + i % 3) % 4000).ToArray();
        var mesh = new Mesh([.. vertices], [.. indices]);
        mesh.DropCpuCopy();
        mesh.VertexStore.Compress();
        mesh.IndexStore.Compress();
        Assert.True(mesh.VertexStore is { Data: null, Resident: true } && mesh.IndexStore is { Data: null, Resident: true });
        Assert.Equal(vertices, mesh.VertexStore.Load());
        Assert.Equal(indices, mesh.IndexStore.Load());
        Assert.Throws<InvalidOperationException>(() => mesh.Vertices);
        mesh.VertexStore.Release();
        Assert.False(mesh.VertexStore.Resident);
    }

    [Theory]
    [InlineData(new uint[] { 0, 1, 65535 }, true, 8)]
    [InlineData(new uint[] { 0, 1, 65536 }, false, 12)]
    public void IndicesTakeSixteenBitsWhereTheyFit(uint[] indices, bool fits, int bytes)
    {
        Assert.Equal(fits, CompactVertices.FitsShort(GeometryStore<uint>.Of(indices)));
        var packed = Enumerable.Repeat((byte)0xcd, bytes).ToArray();
        CompactVertices.Pack(indices, fits, packed);
        for (int i = 0; i < 3; i++)
            Assert.Equal(indices[i], fits ? BitConverter.ToUInt16(packed, i * 2) : BitConverter.ToUInt32(packed, i * 4));
        if (fits) Assert.Equal(0, BitConverter.ToUInt16(packed, 6));
    }

    [Fact]
    public void NarrowIndicesKeepTheirOrderAcrossVectorsAndClearAllPadding()
    {
        for (int count = 0; count <= 3 * Vector<ushort>.Count; count++)
        {
            var indices = Enumerable.Range(0, count).Select(i => i % 2 == 0 ? ushort.MaxValue - (uint)i : (uint)i).ToArray();
            Assert.True(CompactVertices.FitsShort(GeometryStore<uint>.Of(indices)));
            // A cluster starts after its vertices and pads the last group to a whole vertex stride.
            const int stride = 28;
            int size = (count * 2 + stride - 1) / stride * stride;
            var bytes = Enumerable.Repeat((byte)0xcd, stride + size + 1).ToArray();
            var destination = bytes.AsSpan(stride, size);
            CompactVertices.Pack(indices, narrow: true, destination);
            for (int i = 0; i < count; i++) Assert.Equal(indices[i], BitConverter.ToUInt16(destination[(i * 2)..]));
            Assert.False(destination[(count * 2)..].ContainsAnyExcept((byte)0));
            Assert.Equal(0xcd, bytes[stride - 1]);
            Assert.Equal(0xcd, bytes[^1]);
        }
    }

    [Fact]
    public void AWideIndexInAnyPositionRequiresThirtyTwoBits()
    {
        int count = 2 * Vector<ushort>.Count + 1;
        for (int at = 0; at < count; at++)
        {
            var indices = new uint[count];
            indices[at] = at % 2 == 0 ? 65536u : uint.MaxValue;
            Assert.False(CompactVertices.FitsShort(GeometryStore<uint>.Of(indices)));
        }
    }

    [Fact]
    public void TheVertexShaderDecodesOnlyTheInputsItsLayoutPacks()
    {
        const string Code = "struct Out { @location(1) n: vec3<f32> }\n@vertex\nfn main(@location(0) p: vec3<f32>, @location(1) n: vec3<f32>, "
            + "@location(2) c: vec4<f32>, @location(3) t: vec2<f32>) -> Out {\n    body\n}";
        var compact = CompactVertexShader(Code, GPUVertexLayout.Compact);
        Assert.Contains("@location(1) mantis_packed_normal: u32", compact);
        Assert.Contains("@location(3) mantis_packed_uv: u32", compact);
        Assert.Contains("let n = mantisNormal(mantis_packed_normal);", compact);
        Assert.Contains("let t = mantisUv(mantis_packed_uv, mantis_packed_normal);", compact);
        Assert.Contains("struct Out { @location(1) n: vec3<f32> }", compact);
        var wide = CompactVertexShader(Code, GPUVertexLayout.Compact | GPUVertexLayout.WideColor | GPUVertexLayout.WideUv);
        Assert.Contains("@location(2) c: vec4<f32>", wide);
        Assert.Contains("@location(3) t: vec2<f32>", wide);
        var data = CompactVertexShader(Code, GPUVertexLayout.Compact | GPUVertexLayout.FixedColor | GPUVertexLayout.ScalarUv);
        Assert.Contains("@location(2) mantis_packed_color: vec4<i32>", data);
        Assert.Contains("let c = vec4<f32>(mantis_packed_color) * mantisStep(mantis_packed_normal);", data);
        Assert.Contains("let t = vec2<f32>(mantis_packed_uv, 0f);", data);
        // Masked shadows read UVs but no normals. The exponent is still beside the normal.
        var cutout = CompactVertexShader("@vertex\nfn main(@location(0) p: vec3<f32>, @location(3) t: vec2<f32>) -> Out {}", GPUVertexLayout.Compact);
        Assert.Contains("fn main(@location(1) mantis_packed_normal: u32, @location(0) p", cutout);
    }

    [Fact]
    public void ADroppedMeshCanDrawTheTrianglesOfAnotherOneOverItsVertices()
    {
        var cube = Cube();
        var material = new PbrMaterial(new(1, .5f, .2f, 1), 0, .5f);
        var mesh = new Mesh(cube.Vertices, cube.Indices) { Material = material };
        var coarse = new Mesh(cube.Vertices, cube.Indices[..6]);
        var other = new Mesh([.. cube.Vertices], [0, 1, 2]);
        mesh.DropCpuCopy();
        coarse.DropCpuCopy();
        var drawn = mesh.WithTriangles(coarse);
        Assert.Equal((mesh.VertexCount, 6, material), (drawn.VertexCount, drawn.IndexCount, drawn.Material));
        Assert.Same(mesh.VertexIdentity, drawn.VertexIdentity);
        Assert.Same(coarse.IndexIdentity, drawn.IndexIdentity);
        Assert.NotSame(mesh.IndexIdentity, drawn.IndexIdentity);
        Assert.Equal(InstanceBlocks.LocalBounds(mesh), InstanceBlocks.LocalBounds(drawn));
        Assert.Throws<ArgumentException>(() => mesh.WithTriangles(other));
        var shader = new SurfaceShader("other", [], [], "@fragment fn main() {}", "g").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1));
        var shaded = mesh.WithShading(shader);
        Assert.Equal((mesh.VertexCount, mesh.IndexCount, shader), (shaded.VertexCount, shaded.IndexCount, shaded.Shading));
        Assert.Equal((mesh.VertexIdentity, mesh.IndexIdentity), (shaded.VertexIdentity, shaded.IndexIdentity));
    }

    [Fact]
    public void ADroppedMeshStillDrawsAndExplainsWhatItCannotDo()
    {
        var mesh = Cube();
        mesh.Describe(new("house.glb", "roof"));
        var expected = InstanceBlocks.LocalBounds(mesh);
        int vertices = mesh.Vertices.Length, indices = mesh.Indices.Length;
        mesh.DropCpuCopy();
        Assert.True(mesh.CpuCopyDropped);
        Assert.Equal((vertices, indices), (mesh.VertexCount, mesh.IndexCount));
        Assert.Equal("house.glb", mesh.Source!.Asset);
        Assert.Equal(expected, InstanceBlocks.LocalBounds(mesh));
        Assert.Equal(1, InstanceBlocks.Of(new Batch(mesh, [new(Matrix4x4.Identity, Vector4.One)])).Count);

        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 5), Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1, .1f, 10)
        };
        scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
        // The arrays are still in memory without a renderer. The answer must not depend on that.
        foreach (Action use in new Action[]
        {
            () => _ = mesh.Vertices, () => _ = mesh.Indices,
            () => ScenePicker.Pick(scene, 64, 64, 32, 32),
            () => DecalProjector.Project(mesh, Matrix4x4.Identity, new DecalBox(Vector3.UnitZ * .5f, Vector3.UnitZ, new(.3f, .3f, .3f)), new DecalMaterial(new PbrMaterial(Vector4.One, 0, 1), new SurfaceMaps(Alpha: AlphaMode.Blend))),
            () => MeshReducer.Simplify(mesh, 4)
        })
        {
            var error = Assert.Throws<InvalidOperationException>(use);
            Assert.Contains("'roof'", error.Message);
            Assert.Contains("Mesh.DropCpuCopy", error.Message);
        }
        Assert.Contains("cannot change", Assert.Throws<InvalidOperationException>(mesh.MarkVerticesChanged).Message);
    }

    [Fact]
    public void ADroppedRigStillPosesOnTheGpu()
    {
        var cube = Cube();
        var weights = cube.Vertices.Select(_ => new SkinWeights(0, 0, 0, 0, Vector4.UnitX)).ToArray();
        var part = new SkinPart("coat", cube, [0], [Matrix4x4.Identity], weights,
            new MorphTarget("wide", [.. cube.Vertices.Select(v => new Vector3(v.Position.X, 0, 0))]));
        Bone[] bones = [new("root", -1, Vector3.Zero, Quaternion.Identity, Vector3.One)];
        var model = new SkinnedModel([part], bones, []);
        var before = model.CreatePose(SkinningMode.Gpu);
        before.SetMorphs([1]);
        var (min, max) = (before.Min, before.Max);

        model.DropCpuCopy();
        // What the renderer does once the buffers are on the GPU.
        part.Mesh.VertexStore.Release();
        part.Mesh.IndexStore.Release();
        part.WeightStore.Release();
        part.Shapes!.Store.Release();

        // New poses, bounds and another look need none of it.
        var after = model.CreatePose(SkinningMode.Gpu);
        after.SetMorphs([1]);
        Assert.Equal((min, max), (after.Min, after.Max));
        Assert.Same(before.Mesh.VertexStore, after.Mesh.VertexStore);
        Assert.Equal(["wide"], part.Morphs);
        foreach (Action use in new Action[]
        {
            () => model.CreatePose(), () => after.Mesh.Skin!.Deformed(), () => _ = part.Influences,
            () => _ = after.Mesh.Skin!.Weights, () => _ = after.Mesh.Skin!.MorphTable, () => _ = after.Mesh.Vertices
        }) Assert.Contains("DropCpuCopy", Assert.Throws<InvalidOperationException>(use).Message);
        Assert.Contains("SkinnedModel.DropCpuCopy", Assert.Throws<InvalidOperationException>(() => after.Mesh.DropCpuCopy()).Message);
    }

    [Fact]
    public void AReloadFunctionServesEveryReaderAndIsChecked()
    {
        var mesh = Cube();
        int calls = 0;
        mesh.DropCpuCopy(() =>
        {
            calls++;
            var again = Cube();
            return (again.Vertices, again.Indices);
        });
        var vertices = mesh.Vertices;
        Assert.Equal(Geometry.Cube.Vertices, vertices);
        // Vertices and indices load together and stay while something uses them.
        var indices = mesh.Indices;
        Assert.Equal(Geometry.Cube.Indices, indices);
        Assert.Same(vertices, mesh.Vertices);
        GC.KeepAlive(indices);
        Assert.InRange(calls, 1, 2);

        var decal = new DecalMaterial(new PbrMaterial(Vector4.One, 0, 1), new SurfaceMaps(Alpha: AlphaMode.Blend));
        var box = new DecalBox(Vector3.UnitZ * .5f, Vector3.UnitZ, new(.3f, .3f, .3f));
        Assert.Equal(DecalProjector.Project(Cube(), Matrix4x4.Identity, box, decal)!.Vertices,
            DecalProjector.Project(mesh, Matrix4x4.Identity, box, decal)!.Vertices);

        var wrong = Cube();
        wrong.DropCpuCopy(() => (new Vertex[3], [0, 1, 2]));
        Assert.Contains("returned 3 vertices", Assert.Throws<InvalidOperationException>(() => wrong.Vertices).Message);
    }

    [Fact]
    public void MeshesOverTheSameArraysDropThemTogether()
    {
        var mesh = Cube();
        var variant = new Mesh(mesh.Vertices, mesh.Indices);
        var other = new Mesh(mesh.Vertices, [0, 1, 2]);
        mesh.DropCpuCopy();
        Assert.True(variant.CpuCopyDropped && other.CpuCopyDropped);
        Assert.Throws<InvalidOperationException>(() => variant.Indices);
        Assert.Equal([0, 1, 2], other.Indices);
        Assert.Throws<InvalidOperationException>(() => other.Vertices);
    }

    [Fact]
    public void ReleasedArraysCanBeCollectedWhileTheMeshLives()
    {
        var (mesh, vertices, indices) = Make();
        // What the renderer does once the buffers are on the GPU.
        mesh.VertexStore.Release();
        mesh.IndexStore.Release();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(vertices.IsAlive || indices.IsAlive);
        Assert.Equal(new Vector3(-.5f), InstanceBlocks.LocalBox(mesh).Min);
        Assert.Throws<InvalidOperationException>(() => mesh.VertexStore.Load());

        [MethodImpl(MethodImplOptions.NoInlining)]
        static (Mesh, WeakReference, WeakReference) Make()
        {
            var mesh = Cube();
            var (v, i) = (new WeakReference(mesh.Vertices), new WeakReference(mesh.Indices));
            mesh.DropCpuCopy();
            return (mesh, v, i);
        }
    }

    [Fact]
    public void ACompressedCopyStillServesEveryReader()
    {
        var vertices = Enumerable.Range(0, 4000).Select(i => new Vertex(new(i % 63, 0, i / 63), Vector3.UnitY, Vector4.One, default)).ToArray();
        var mesh = new Mesh([.. vertices], [.. Enumerable.Range(0, 6000).Select(i => (uint)i % 4000)]);
        mesh.CompressCpuCopy();
        mesh.VertexStore.Compress();
        mesh.IndexStore.Compress();
        Assert.Null(mesh.VertexStore.Data);
        Assert.False(mesh.CpuCopyDropped);
        var read = mesh.Vertices;
        Assert.Equal(vertices, read);
        // A variant over the arrays that were read shares the geometry, as it does before.
        var variant = new Mesh(read, mesh.Indices);
        Assert.Same(mesh.VertexStore, variant.VertexStore);
        Assert.Contains("CompressCpuCopy", Assert.Throws<InvalidOperationException>(mesh.MarkVerticesChanged).Message);
        // What was expanded goes again without more work.
        mesh.VertexStore.Compress();
        Assert.Null(mesh.VertexStore.Data);
        Assert.Same(read, mesh.Vertices);
        // Drawing does not take it away, and a later drop does.
        mesh.VertexStore.Release();
        Assert.Equal(4000, mesh.Vertices.Length);
        mesh.DropCpuCopy();
        Assert.Throws<InvalidOperationException>(() => variant.Vertices);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACopyCanCompressBeforeTheCallReturns(bool alreadyWaiting)
    {
        var vertices = Enumerable.Range(0, 4000).Select(i => new Vertex(new(i % 63, 0, i / 63), Vector3.UnitY, Vector4.One, default)).ToArray();
        var indices = Enumerable.Range(0, 6000).Select(i => (uint)i % 4000).ToArray();
        var mesh = new Mesh([.. vertices], [.. indices]);
        if (alreadyWaiting) mesh.CompressCpuCopy();
        mesh.CompressCpuCopy(now: true);
        Assert.True(mesh.VertexStore is { Data: null, Resident: true } && mesh.IndexStore is { Data: null, Resident: true });
        // Placing the mesh reads its bounds, which must not bring the arrays back.
        new ResidentScene().Add(new Batch(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
        Assert.True(mesh.VertexStore.Data == null && mesh.IndexStore.Data == null);
        Assert.Equal(vertices, mesh.Vertices);
        Assert.Equal(indices, mesh.Indices);
    }

    [Fact]
    public async Task SeveralWaitingCopiesCompressInTheBackground()
    {
        var meshes = Enumerable.Range(0, 24).Select(_ => new Mesh([.. Enumerable.Range(0, 4000).Select(i =>
            new Vertex(new(i % 63, 0, i / 63), Vector3.UnitY, Vector4.One, default))], [.. Enumerable.Range(0, 6000).Select(i => (uint)i % 4000)])).ToArray();
        foreach (var mesh in meshes) mesh.CompressCpuCopy();
        // Two seconds after the call at the earliest. The limit only ends a test that hangs.
        for (int i = 0; i < 600 && meshes.Any(static m => m.VertexStore.Data != null || m.IndexStore.Data != null); i++)
            await Task.Delay(100);
        Assert.All(meshes, static m => Assert.True(m.VertexStore.Data == null && m.IndexStore.Data == null));
    }

    [Fact]
    public void TheWeldedCopyOfACompressedMeshCompressesToo()
    {
        // Quads that share corners in space but not their vertices.
        var vertices = Enumerable.Range(0, 1500).SelectMany(q => new[] { (0, 0), (1, 0), (1, 1), (0, 1) }.Select(c =>
            new Vertex(new(q % 30 + c.Item1, 0, q / 30 + c.Item2), Vector3.UnitY, Vector4.One, default))).ToArray();
        var mesh = new Mesh(vertices, [.. Enumerable.Range(0, 1500).SelectMany(q => new[] { 0, 1, 2, 0, 2, 3 }.Select(c => (uint)(q * 4 + c)))]);
        mesh.CompressCpuCopy(now: true);
        var welded = GpuHost.PositionIndices(mesh);
        Assert.NotSame(mesh.IndexStore, welded);
        Assert.True(welded.Compact);
    }

    [Fact]
    public void MeshesThatChangeKeepTheirCopy()
    {
        var moved = Cube();
        moved.MarkVerticesChanged();
        Assert.Contains("change in place", Assert.Throws<InvalidOperationException>(() => moved.DropCpuCopy()).Message);
        Assert.False(moved.CpuCopyDropped);
    }
}
