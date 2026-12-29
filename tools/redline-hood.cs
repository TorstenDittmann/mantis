// Rebuild the Mount Hood DEM from four Terrarium PNG files. See samples/Redline/ASSETS.md.
#:property PublishAot=false
using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

if (args.Length != 1) throw new ArgumentException("Supply the directory containing the four Terrarium PNG tiles.");
// Preserve numeric samples without display colour management or canvas readback.
var result = new byte[512 * 512 * 2];
for (int tile = 0; tile < 4; tile++)
{
    byte[] png = File.ReadAllBytes(Path.Combine(args[0], $"{331 + tile%2}-{733 + tile/2}.png"));
    if (!png.AsSpan(16,13).SequenceEqual(new byte[]{0,0,1,0, 0,0,1,0, 8,2,0,0,0}))
        throw new InvalidDataException("Expected a 256px RGB24 tile");
    using var parts = new MemoryStream();
    for (int offset = 8; offset < png.Length;)
    {
        int n = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
        if (png.AsSpan(offset+4,4).SequenceEqual("IDAT"u8)) parts.Write(png,offset+8,n);
        offset += n+12;
    }
    parts.Position = 0;
    using var raw = new ZLibStream(parts, CompressionMode.Decompress);
    // Undo each PNG predictor at a stride of three bytes per pixel.
    var prev = new byte[768];
    var row = new byte[768];
    for (int y=0;y<256;y++)
    {
        int mode=raw.ReadByte();
        raw.ReadExactly(row);
        for(int k=0;k<768;k++)
        {
            int a=k<3?0:row[k-3],b=prev[k],c=k<3?0:prev[k-3];
            int p=a+b-c,da=Math.Abs(p-a),db=Math.Abs(p-b),dc=Math.Abs(p-c);
            int prediction=mode switch{0=>0,1=>a,2=>b,3=>(a+b)/2,4=>da<=db&&da<=dc?a:db<=dc?b:c,_=>throw new InvalidDataException()};
            row[k]=unchecked((byte)(row[k]+prediction));
        }
        int start=(tile/2*256+y)*512+tile%2*256;
        for(int x=0;x<256;x++)
        {
            int h=256*row[x*3]+row[x*3+1]-32768;
            BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(2*(start+x)), checked((ushort)h));
        }
        (prev,row)=(row,prev);
    }
}
var heights=Enumerable.Range(0,512*512).Select(i=>BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(2*i))).ToArray();
if (heights.Min() != 686 || heights.Max() != 3415 || heights[180 * 512 + 175] != 3415)
    throw new InvalidDataException("Unexpected elevations for the Mount Hood source grid.");
Console.WriteLine($"Grid {heights.Length}, {heights.Min()} to {heights.Max()} m, SHA256 {Convert.ToHexString(SHA256.HashData(result))}");

using var output = File.Create("samples/Redline/Assets/hood.bin");
using var archive = new ZLibStream(output, CompressionLevel.SmallestSize);
archive.Write(result);
