using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// The RGBA32F data that lit and fog programs fetch by index. Light records and cluster lists fill the first 256
    /// columns. The rain and then the snow heights of a <see cref="RainMap"/> follow, four to a texel, because
    /// mapped materials with their own textures have no sampler slot left for another image. The smoke maps of
    /// <see cref="SmokeShadowBuffer"/>, the map of cloud shadows <see cref="SnowTracks"/> and
    /// <see cref="GroundMist"/>, two to a texel, come next. The patterns of lamps
    /// stand at the end.
    /// </summary>
    private sealed class LightTexture
    {
        public nint Texture, Transfer;
        public int Width, Rows, TransferBytes;
        public RainMap? Map;
        public readonly long[] Versions = new long[2];
        public SnowTracks? Snow;
        public long SnowVersion;
        public GroundMist? Mist;
        public int MistColumn;
        public readonly LampPattern.Tile?[] Patterns = new LampPattern.Tile?[LampPattern.Limit];
    }

    private readonly LightTexture _lightData = new();
    private nint _noLightData;

    /// <summary>Heights of <see cref="RainMap"/> copied to the GPU this frame, in bytes.</summary>
    public int RainMapBytes { get; private set; }

    /// <summary>Balls of smoke that cast a shadow in the last frame. See <see cref="Scene.SmokeShadows"/>.</summary>
    public int SmokeShadowPuffs => _localLights.Smoke.Count;
    /// <summary>Lamps whose light passed through smoke in the last frame.</summary>
    public int SmokeShadowLamps => _localLights.Smoke.Lamps;
    /// <summary>CPU milliseconds spent on the smoke maps of the last frame, part of <see cref="LocalLightBuildMs"/>.</summary>
    public double SmokeShadowBuildMs => _localLights.Smoke.BuildMs;

    // The first column of the smoke maps in the light texture.
    private int SmokeColumn => LocalLightBuffer.TextureWidth + (_weather.Map?.Texels ?? 0) / 2;

    private int CloudColumn => SmokeColumn + (_localLights.Smoke.Active ? SmokeShadowBuffer.Columns : 0);

    private int SnowColumn => CloudColumn + (_cloudMap != 0 ? AtmosphereBuffer.CloudMapSide : 0);

    private int MistColumn => SnowColumn + (_weather.Tracks?.Texels ?? 0) / 2;

    // Copy this frame's light records and cluster lists. Camera views keep their own copy, since the clusters
    // follow each camera.
    private int UploadLights(nint commands, LocalLightBuffer lights, LightTexture target)
    {
        const int texelBytes = 16, rowBytes = LocalLightBuffer.TextureWidth * texelBytes;
        int rows = lights.TextureRows;
        var map = _weather.Map;
        var smoke = _localLights.Smoke;
        const int side = AtmosphereBuffer.CloudMapSide;
        bool clouds = _cloudMap != 0;
        var snow = _weather.Tracks;
        var mist = _atmosphere.Mist;
        if (rows == 0 && map == null && !smoke.Active && !clouds && snow == null && mist == null) return 0;
        int patternColumn = MistColumn + (mist?.Side ?? 0) / 2, patterns = lights.PatternSlots;
        int width = patternColumn + (patterns + 1) / 2 * LampPattern.TileWidth;
        int height = Math.Max(Math.Max(rows, map?.Texels ?? 0), Math.Max(smoke.Active ? SmokeShadowBuffer.MaxRows : 0, Math.Max(clouds ? side : 0, Math.Max(snow?.Texels ?? 0, mist?.Side ?? 0))));
        height = Math.Max(height, Math.Min(patterns, 2) * LampPattern.Side);
        if (width != target.Width || height > target.Rows)
        {
            ReleaseLightData(target);
            (target.Width, target.Rows) = (width, (height + 15) / 16 * 16);
            target.Texture = Texture(target.Width, target.Rows, GPUTextureFormat.R32G32B32A32Float, GPUTextureUsageFlags.Sampler);
        }
        lights.PlacePatterns(patternColumn);
        var pass = Require(BeginGPUCopyPass(commands));
        try
        {
            // Shaders read only the rows written this frame.
            if (rows != 0)
                CopyLightData(pass, target, MemoryMarshal.AsBytes(lights.Texels.AsSpan())[..(rows * rowBytes)],
                    0, 0, LocalLightBuffer.TextureWidth, rows);
            if (map != null) UploadHeights(pass, target, map);
            if (snow != null) UploadTracks(pass, target, snow);
            if (mist != null && (!ReferenceEquals(target.Mist, mist) || target.MistColumn != MistColumn))
            {
                (target.Mist, target.MistColumn) = (mist, MistColumn);
                CopyLightData(pass, target, MemoryMarshal.AsBytes(mist.Points), MistColumn, 0, mist.Side / 2, mist.Side);
            }
            for (int i = 0; i < patterns; i++)
            {
                if (lights.Patterns[i] is not { } tile || ReferenceEquals(target.Patterns[i], tile)) continue;
                target.Patterns[i] = tile;
                var (x, y) = LocalLightBuffer.PatternPlace(i);
                CopyLightData(pass, target, MemoryMarshal.AsBytes(tile.Texels.AsSpan()), patternColumn + x, y, LampPattern.TileWidth, LampPattern.Side);
            }
            var (first, end) = smoke.Rows;
            if (end > first)
                CopyLightData(pass, target, MemoryMarshal.AsBytes(smoke.Texels[(first * SmokeShadowBuffer.Columns)..(end * SmokeShadowBuffer.Columns)]),
                    SmokeColumn, first, SmokeShadowBuffer.Columns, end - first);
            if (clouds)
                CopyGPUTextureToTexture(pass, new GPUTextureLocation { Texture = _cloudMap },
                    new GPUTextureLocation { Texture = target.Texture, X = (uint)CloudColumn }, side, side, 1, false);
        }
        finally { EndGPUCopyPass(pass); }
        return rows * rowBytes;
    }

    private void UploadHeights(nint pass, LightTexture target, RainMap map)
    {
        if (!ReferenceEquals(target.Map, map))
        {
            target.Map = map;
            Array.Clear(target.Versions);
        }
        int side = map.Texels / RainMap.Tile, columns = map.Texels / 4;
        for (int i = 0; i < 2; i++)
        {
            var layer = map.Layers[i];
            if (!layer.Valid || layer.Version == target.Versions[i]) continue;
            bool whole = layer.Version != target.Versions[i] + 1;
            target.Versions[i] = layer.Version;
            int left = LocalLightBuffer.TextureWidth + i * columns;
            for (int z = 0; z < side; z++)
            {
                // Copy runs of neighboring squares together, and whole rows of squares as one block.
                int from = z;
                while (z < side && (whole || !layer.Changed.AsSpan(z * side, side).Contains(false))) z++;
                if (z > from) Heights(from * RainMap.Tile, (z - from) * RainMap.Tile, 0, map.Texels);
                if (z == side) break;
                for (int x = 0; x < side; x++)
                {
                    int first = x;
                    while (x < side && layer.Changed[z * side + x]) x++;
                    if (x > first) Heights(z * RainMap.Tile, RainMap.Tile, first * RainMap.Tile, (x - first) * RainMap.Tile);
                }
            }

            void Heights(int row, int rows, int column, int count)
            {
                // The rows of a narrow run are not next to each other in memory.
                int bytes = rows * count * sizeof(float);
                RainMapBytes += bytes;
                var memory = Reserve(target, bytes);
                for (int r = 0; r < rows; r++)
                    MemoryMarshal.AsBytes(layer.Heights.AsSpan((row + r) * map.Texels + column, count))
                        .CopyTo(memory[(r * count * sizeof(float))..]);
                Copy(pass, target, left + column / 4, row, count / 4, rows);
            }
        }
    }

    private void UploadTracks(nint pass, LightTexture target, SnowTracks tracks)
    {
        bool same = ReferenceEquals(target.Snow, tracks);
        if (same && tracks.Version == target.SnowVersion) return;
        bool whole = !same || tracks.Version != target.SnowVersion + 1;
        (target.Snow, target.SnowVersion) = (tracks, tracks.Version);
        int side = tracks.Texels / SnowTracks.Tile;
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int first = x;
                while (x < side && (whole || tracks.Changed[z * side + x])) x++;
                if (x > first) Tiles(z, first, x - first);
            }

        void Tiles(int row, int column, int count)
        {
            const int tile = SnowTracks.Tile;
            int bytes = count * tile * 8;
            var memory = Reserve(target, bytes * tile);
            for (int r = 0; r < tile; r++)
                MemoryMarshal.AsBytes(tracks.Levels.AsSpan((row * tile + r) * tracks.Texels + column * tile, count * tile)).CopyTo(memory[(r * bytes)..]);
            Copy(pass, target, SnowColumn + column * tile / 2, row * tile, count * tile / 2, tile);
        }
    }

    private void CopyLightData(nint pass, LightTexture target, ReadOnlySpan<byte> bytes, int x, int y, int width, int rows)
    {
        bytes.CopyTo(Reserve(target, bytes.Length));
        Copy(pass, target, x, y, width, rows);
    }

    // The copy stages its bytes when it is recorded, so one buffer serves every region.
    private unsafe Span<byte> Reserve(LightTexture target, int bytes)
    {
        if (bytes > target.TransferBytes)
        {
            if (target.Transfer != 0) ReleaseGPUTransferBuffer(_device, target.Transfer);
            target.TransferBytes = (bytes + 0xffff) & ~0xffff;
            target.Transfer = Transfer(target.TransferBytes, GPUTransferBufferUsage.Upload);
        }
        return new((void*)Require(MapGPUTransferBuffer(_device, target.Transfer, true)), bytes);
    }

    private static void Copy(nint pass, LightTexture target, int x, int y, int width, int rows) =>
        UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = target.Transfer },
            new GPUTextureRegion { Texture = target.Texture, X = (uint)x, Y = (uint)y, W = (uint)width, H = (uint)rows, D = 1 }, false);

    private void ReleaseLightData(LightTexture target)
    {
        if (target.Texture != 0) ReleaseGPUTexture(_device, target.Texture);
        if (target.Transfer != 0) ReleaseGPUTransferBuffer(_device, target.Transfer);
        target.Texture = target.Transfer = 0;
        target.Width = target.Rows = target.TransferBytes = 0;
        target.Map = null;
        target.Snow = null;
        target.Mist = null;
        Array.Clear(target.Patterns);
    }
}
