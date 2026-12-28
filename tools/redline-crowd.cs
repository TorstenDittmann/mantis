// Run from the repo root with dotnet run tools/redline-crowd.cs.
// Bake just the two spectator poses used at trackside. See Metropolis/ASSETS.md.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

const string input="samples/Metropolis/Assets/";
const string output="samples/Redline/Assets/";
string[] names=["worker","neighbor","friend","artist","shopper","student"];
using var data=new BinaryWriter(File.Create(output+"stands.bin"));
data.Write(names.Length);
foreach(string name in names)
{
    using var manifest=new MemoryStream(Encoding.UTF8.GetBytes("{\"rigs\":{\"person\":\""+name+".glb\"}}"));
    var rig=Assets.Load(manifest,path=>File.OpenRead(input+path)).Rig("person");
    var pose=rig.CreatePose();
    File.Copy(input+name+".jpg","samples/Redline/Art/Masters/fan-"+name+".jpg",true);
    data.Write(name);
    for(int style=0;style<2;style++)
    {
        pose.Sample(style==0?"talk":"idle",.24f+Array.IndexOf(names,name)*.26f);
        int level=Enumerable.Range(0,rig.Parts.Count).OrderByDescending(i=>rig.Parts[i].Mesh.Indices.Length).ElementAt(style+1);
        var mesh=pose.Meshes[level];
        var min=mesh.Vertices.Min(v=>v.Position.Y);
        var height=mesh.Vertices.Max(v=>v.Position.Y)-min;
        Console.WriteLine($"{name} {mesh.Indices.Length/3} triangles, {height:F2}m");
        data.Write(mesh.Vertices.Length);
        data.Write(mesh.Indices.Length);
        foreach(var v in mesh.Vertices)
        {
            var p=(v.Position-Vector3.UnitY*min)*(1.74f/height);
            data.Write(p.X);data.Write(p.Y);data.Write(p.Z);
            data.Write(v.Normal.X);data.Write(v.Normal.Y);data.Write(v.Normal.Z);
            data.Write(v.UV.X);data.Write(v.UV.Y);
        }
        foreach(uint index in mesh.Indices)data.Write(checked((ushort)index));
    }
}
