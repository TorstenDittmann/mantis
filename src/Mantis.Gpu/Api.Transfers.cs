using System.Text.Json;

namespace Mantis.Gpu;

public static partial class Api
{
    /// <summary>
    /// Transfers recorded by a submission. Payload, queue and copy counts describe different
    /// steps of the same transfer. They do not add up to memory use or bus traffic.
    /// </summary>
    public struct GPUTransfers
    {
        /// <summary>Unpadded CPU payloads, excluding uniforms and readback markers.</summary>
        public long BufferBytes { get; private set; }
        public long TextureBytes { get; private set; }
        /// <summary>Used prefixes of mapped chunks, including alignment gaps and row padding.</summary>
        public long StagingBytes { get; private set; }
        public long StagingChunks { get; private set; }
        /// <summary>Uniform writes include dynamic offset alignment and zero-filled slots.</summary>
        public long UniformBytes { get; private set; }
        public long UniformWrites { get; private set; }
        /// <summary>WebGPU writeBuffer calls. Native staging is mapped, browser staging goes through the queue.</summary>
        public long QueueWriteBytes { get; private set; }
        public long QueueWrites { get; private set; }
        /// <summary>Staging copies to GPU buffers (whole words), textures (texels or blocks) and readback markers.</summary>
        public long UploadCopyBytes { get; private set; }
        public long UploadCopies { get; private set; }
        /// <summary>GPU-to-GPU copies, excluding uploads and readbacks.</summary>
        public long DeviceCopyBytes { get; internal set; }
        /// <summary>Downloads of textures and indirect counts, excluding the timing system's private buffers.</summary>
        public long ReadbackBytes { get; internal set; }

        internal void BufferUpload(uint bytes, uint aligned)
        {
            BufferBytes += bytes;
            UploadCopyBytes += aligned;
            UploadCopies++;
        }

        internal void TextureUpload(uint rowBytes, uint rows, uint slices)
        {
            long bytes = (long)rowBytes * rows * slices;
            TextureBytes += bytes;
            UploadCopyBytes += bytes;
            UploadCopies++;
        }

        internal void ReadbackMarker()
        {
            UploadCopyBytes += sizeof(uint);
            UploadCopies++;
        }

        internal void Staging(uint used, bool browser)
        {
            if (used == 0) return;
            StagingBytes += used;
            StagingChunks++;
            if (browser)
            {
                QueueWriteBytes += used;
                QueueWrites++;
            }
        }

        internal void Uniforms(int used)
        {
            UniformBytes += used;
            UniformWrites++;
            QueueWriteBytes += used;
            QueueWrites++;
        }

        /// <summary>Add one submission to a running total.</summary>
        public void Add(in GPUTransfers frame)
        {
            BufferBytes += frame.BufferBytes;
            TextureBytes += frame.TextureBytes;
            StagingBytes += frame.StagingBytes;
            StagingChunks += frame.StagingChunks;
            UniformBytes += frame.UniformBytes;
            UniformWrites += frame.UniformWrites;
            QueueWriteBytes += frame.QueueWriteBytes;
            QueueWrites += frame.QueueWrites;
            UploadCopyBytes += frame.UploadCopyBytes;
            UploadCopies += frame.UploadCopies;
            DeviceCopyBytes += frame.DeviceCopyBytes;
            ReadbackBytes += frame.ReadbackBytes;
        }

        /// <summary>Write the same profile section on desktop and in trimmed browser builds.</summary>
        public readonly void Write(Utf8JsonWriter json)
        {
            json.WriteStartObject("transfers");
            json.WriteNumber("bufferBytes", BufferBytes);
            json.WriteNumber("textureBytes", TextureBytes);
            json.WriteNumber("stagingBytes", StagingBytes);
            json.WriteNumber("stagingChunks", StagingChunks);
            json.WriteNumber("uniformBytes", UniformBytes);
            json.WriteNumber("uniformWrites", UniformWrites);
            json.WriteNumber("queueWriteBytes", QueueWriteBytes);
            json.WriteNumber("queueWrites", QueueWrites);
            json.WriteNumber("uploadCopyBytes", UploadCopyBytes);
            json.WriteNumber("uploadCopies", UploadCopies);
            json.WriteNumber("deviceCopyBytes", DeviceCopyBytes);
            json.WriteNumber("readbackBytes", ReadbackBytes);
            json.WriteEndObject();
        }
    }
}
