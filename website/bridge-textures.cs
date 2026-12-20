// dotnet run website/bridge-textures.cs -- <new working directory>
// Write preview resources for the web build and optional higher mips for the player.
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using Mantis.Rendering;
using System.IO.Compression;
using System.Text.Json;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;

if(args.Length!=1)throw new ArgumentException("Supply a new staging directory.");
var folder=Path.GetFullPath(args[0]);
if(Directory.Exists(folder))throw new InvalidOperationException("Choose a new staging directory.");
var root=Path.Combine(Path.GetDirectoryName(Here())!, "../samples/BridgeWakes/Assets");
using var meta=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"Prepared/metadata.json")));
var boot=Directory.CreateDirectory(Path.Combine(folder,"preview"));
var textures=Directory.CreateDirectory(Path.Combine(folder,"detail"));
var manifest=new List<object>();
var input=meta.RootElement.GetProperty("textures").EnumerateObject().ToArray();
int Order(JsonProperty p)=>p.Value.GetProperty("scene").GetString() switch {
    "superbike.glb"=>p.Value.GetProperty("image").GetString()!.StartsWith("Titanium")?1:0,
    "helmet.glb"=>2,"suit.glb"=>3,"finishes.glb"=>4,"traffic.glb"=>5,_=>6
};
long bc=0, astc=0, preview=0;
foreach(var item in input.OrderBy(Order).ThenBy(p=>p.Value.GetProperty("role").GetString()))
{
    using var file=File.OpenRead(Path.Combine(root,item.Name));
    var src=PreparedTexture.Load(file);
    int skip=0;
    int limit=Order(item)<=3?512:256;
    while(Math.Max(src.Width,src.Height)>>skip > limit)skip++;
    int w=Math.Max(1,src.Width>>skip), h=Math.Max(1,src.Height>>skip);
    var low=new PreparedTexture(w,h,src.Role,src.Anisotropy,src.Chains.Select(c=>
        new TextureChain(c.Format,w,h,c.Data[c.Offset(skip)..])).ToArray());
    using(var output=File.Create(Path.Combine(boot.FullName,Path.GetFileName(item.Name))))
    {
        low.Save(output);
        preview+=output.Length;
    }
    if(skip==0) continue;
    foreach(var chain in src.Chains)
    {
        bool mobile=chain.Format==TextureFormat.Astc4x4;
        // Non-block-aligned images are CPU decoded from the first chain on all adapters.
        if (mobile && (src.Width%4!=0 || src.Height%4!=0)) continue;
        var prefix=chain.Data.AsSpan(0,chain.Offset(skip));
        var recovered=low.RestoreLevels(chain.Format,src.Width,src.Height,prefix);
        if(!recovered.Chains[0].Data.AsSpan().SequenceEqual(chain.Data))
            throw new InvalidDataException($"Mip mismatch in {item.Name}");
        // Deinterleave the block endpoints and indices, improving deflate on scanned materials.
        byte[] planar=new byte[prefix.Length];
        for(int lane=0,k=0;lane<16;lane++)
            for(int j=lane;j<prefix.Length;j+=16) planar[k++]=prefix[j];
        var straight=Zip(prefix);
        var separated=Zip(planar);
        bool shuffle=separated.Length<straight.Length;
        var bytes=shuffle?separated:straight;
        var name=$"{manifest.Count:D2}.bin";
        File.WriteAllBytes(Path.Combine(textures.FullName,name),bytes);
        if(mobile)astc+=bytes.Length;else bc+=bytes.Length;
        manifest.Add(new {path=item.Name,name,format=(int)chain.Format,width=src.Width,height=src.Height,
            bytes=bytes.Length,raw=prefix.Length,shuffle,integrity="sha256-"+Convert.ToBase64String(SHA256.HashData(bytes))});
    }
}
File.WriteAllText(Path.Combine(textures.FullName,"index.json"),JsonSerializer.Serialize(manifest));
Console.WriteLine($"Preview {preview:N0} bytes. BC {bc:N0} bytes. ASTC {astc:N0} bytes. {manifest.Count} verified chains.");

static byte[] Zip(ReadOnlySpan<byte> bytes)
{
    using var data=new MemoryStream();
    using(var stream=new GZipStream(data,CompressionLevel.SmallestSize,true))stream.Write(bytes);
    return data.ToArray();
}
static string Here([CallerFilePath]string path="")=>path;
