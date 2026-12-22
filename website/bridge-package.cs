// dotnet run website/bridge-package.cs -- <staged player> <texture detail directory> <new player directory>
#:property PublishAot=false
using System.IO.Compression;
using System.Text.Json;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
if (args.Length!=3 || Directory.Exists(args[2])) throw new ArgumentException("Supply the exported player, detail directory and a fresh target.");
string runtime=Path.Combine(args[0],"_framework"), target=Path.GetFullPath(args[2]);
Directory.CreateDirectory(Path.Combine(target,"_framework"));
Directory.CreateDirectory(Path.Combine(target,"detail"));
var bundles=new List<object>();
var views=new Dictionary<string,object>();
long bootSize=0;
foreach(var group in Directory.GetFiles(runtime,"*.wasm").Order().GroupBy(f=>new FileInfo(f).Length>3*1024*1024 ? Path.GetFileName(f) : "shared"))
{
    using var raw=new MemoryStream();
    foreach (var path in group) {
        var bytes=File.ReadAllBytes(path);
        views.Add(Path.GetFileName(path),new{index=bundles.Count,start=raw.Position,size=bytes.Length});
        raw.Write(bytes);
    }
    if(raw.Length>40_000_000)throw new InvalidDataException("The game was built without the texture preview resources.");
    string url=$"startup-{bundles.Count}.bin";
    using var compressed=File.Create(Path.Combine(target,url));
    using(var gzip=new GZipStream(compressed,CompressionLevel.SmallestSize,true))
        gzip.Write(raw.GetBuffer(),0,(int)raw.Length);
    bootSize+=compressed.Length;
    bundles.Add(new{url,size=raw.Length});
}
foreach (var file in Directory.GetFiles(runtime,"*.js"))
{
    string script=File.ReadAllText(file);
    script=Regex.Replace(script,@"(?m)^// (end )?include: /.*/([^/\r\n]+)$","// $1include: $2");
    File.WriteAllText(Path.Combine(target,"_framework",Path.GetFileName(file)),script);
}
foreach (var file in Directory.GetFiles(args[0]))File.Copy(file,Path.Combine(target,Path.GetFileName(file)));
var details=File.ReadAllText(Path.Combine(args[1],"index.json"));
using var manifest=JsonDocument.Parse(details);
foreach(var item in manifest.RootElement.EnumerateArray())
{
    string name=item.GetProperty("name").GetString()!;
    if (!Regex.IsMatch(name,@"^[0-9]+\.bin$"))throw new InvalidDataException("Bad detail filename");
    File.Copy(Path.Combine(args[1],name), Path.Combine(target,"detail",name));
}
File.Copy(Path.Combine(Path.GetDirectoryName(Here())!,"bridge-stream.js"),Path.Combine(target,"bridge-stream.js"));
File.WriteAllText(Path.Combine(target,"bridge-layout.js"),$"export const bundles={JsonSerializer.Serialize(bundles)}, views={JsonSerializer.Serialize(views)}, details={details};\n");
var entry=Path.Combine(target,"main.js");
var text=File.ReadAllText(entry);
void Replace(string search,string value)
{
    if(!text.Contains(search)) throw new InvalidDataException("Updated web host. Missing "+search);
    text=text.Replace(search,value);
}
Replace("await counted(dotnet).create()", "await boot(dotnet,fail).create()");
Replace("parent.postMessage('film-ready', location.origin);","parent.postMessage('film-ready', location.origin);\n    requestAnimationFrame(() => void sharpen(game));");
Replace("else if (film) await cinematic(game, anchor, paused, yaw, stats);","else if (film) { await cinematic(game, anchor, paused, yaw, stats); void sharpen(game); }");
Replace("Math.min(12, last)", "Math.min(3, last)");
if (!text.Contains("params.get('jump')")) Replace("tick = game.Seek(0);", "tick = game.Seek(params.get('jump') === '1' ? 3294 : 0);");
File.WriteAllText(entry,"import { boot, sharpen } from './bridge-stream.js';\n"+text);
Console.WriteLine($"Startup {bootSize:N0} bytes for {views.Count} modules. Total {Directory.EnumerateFiles(target,"*",SearchOption.AllDirectories).Sum(f=>new FileInfo(f).Length):N0} bytes.");
static string Here([CallerFilePath]string path="")=>path;
