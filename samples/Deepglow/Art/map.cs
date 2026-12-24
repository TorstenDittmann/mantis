// Print a map of the floors. Usage: map.cs -- x0 x1 z0 z1 y  (looks down from y), one sign for each meter: height above -20 in base 36, # for rock.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=look
using System.Numerics;
using MantisProject;
var a = args.Select(float.Parse).ToArray();
Console.WriteLine("      " + string.Concat(Enumerable.Range(0, (int)(a[1] - a[0]) + 1).Select(i => { int x = (int)a[0] + i; return x % 5 == 0 ? $"{x,-5}" : ""; })));
for (float z = a[2]; z <= a[3]; z++)
{
    var line = "";
    for (float x = a[0]; x <= a[1]; x++)
    {
        var from = new Vector3(x, a[4], z);
        line += Cave.Shape.Distance(from) < 0 ? '#' : Cave.Find(from, -Vector3.UnitY, 40, out var at, out var n) ? "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopq"[(int)Math.Clamp((at.Y + 20) , 0, 50)] : '?';
    }
    Console.WriteLine($"{z,5} {line}");
}
