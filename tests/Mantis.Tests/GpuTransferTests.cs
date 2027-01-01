using System.Text.Json;
using Mantis.Gpu;
using Xunit;

namespace Mantis.Tests;

public sealed class GpuTransferTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StagingPrefixesIncludePaddingAndOnlyReachTheQueueInBrowsers(bool browser)
    {
        Api.GPUTransfers frame = default;
        // Five bytes occupy two words. The following texture starts at 256.
        frame.BufferUpload(5, 8);
        var (width, rows) = Api.Footprint(Api.GPUTextureFormat.R8G8B8A8Unorm, 3, 2);
        frame.TextureUpload(width, rows, 2);
        frame.Staging(256 + 4 * 256, browser);
        // BC7 at a non-block-sized mip covers two columns and two rows of 16-byte blocks.
        var (blockWidth, blockRows) = Api.Footprint(Api.GPUTextureFormat.BC7RGBAUnorm, 7, 5);
        frame.TextureUpload(blockWidth, blockRows, 1);
        frame.Staging(2 * 256, browser);
        frame.Uniforms(1024);
        frame.Uniforms(256);

        Assert.Equal(5, frame.BufferBytes);
        Assert.Equal(48 + 64, frame.TextureBytes);
        Assert.Equal(120, frame.UploadCopyBytes);
        Assert.Equal(3, frame.UploadCopies);
        Assert.Equal(1792, frame.StagingBytes);
        Assert.Equal(2, frame.StagingChunks);
        Assert.Equal(1280, frame.UniformBytes);
        Assert.Equal(2, frame.UniformWrites);
        Assert.Equal(browser ? 3072 : 1280, frame.QueueWriteBytes);
        Assert.Equal(browser ? 4 : 2, frame.QueueWrites);
    }

    [Fact]
    public void NoUploadsLeaveDeviceCopiesAndReadbacksOutOfTheQueue()
    {
        Api.GPUTransfers frame = new() { DeviceCopyBytes = 4096, ReadbackBytes = 64 };
        frame.ReadbackMarker();
        frame.Staging(4, browser: false);
        Assert.Equal(0, frame.QueueWrites);
        Assert.Equal(0, frame.BufferBytes);
        Assert.Equal(4, frame.UploadCopyBytes);
        Api.GPUTransfers total = default;
        total.Add(frame);
        total.Add(default);
        total.Add(frame);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            total.Write(writer);
            writer.WriteEndObject();
        }
        using var document = JsonDocument.Parse(stream.ToArray());
        var profile = document.RootElement.GetProperty("transfers");
        Assert.Equal(8192, profile.GetProperty("deviceCopyBytes").GetInt64());
        Assert.Equal(128, profile.GetProperty("readbackBytes").GetInt64());
        Assert.Equal(8, profile.GetProperty("uploadCopyBytes").GetInt64());
        Assert.Equal(0, profile.GetProperty("queueWriteBytes").GetInt64());
    }
}
