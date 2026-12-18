using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

sealed partial class Film
{
    Vector2 kneeAngles;
    public Film()
    {
        using var reader = new BinaryReader(typeof(Film).Assembly.GetManifestResourceStream("rig.dat")!);
        outsole = new Vector2[reader.ReadInt32()];
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(outsole.AsSpan()));
        int count = reader.ReadInt32();
        if (count != 54) throw new InvalidDataException("Armour batch count changed");
        bindings = new Binding[count];
        bones = new Matrix4x4[count];
        shell = new Hull[count][];
        for (int i = 0; i < count; i++)
        {
            bindings[i] = new((Joint)reader.ReadInt32(), reader.ReadInt32());
            shell[i] = new Hull[reader.ReadInt32()];
            reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(shell[i].AsSpan()));
        }
        cape = Grid(W - 1, N - 1, (u,v) => V(u,v,0));
        Reset();
    }

    // One persistent WebAssembly buffer for camera, bones, cape and hair guides.
    readonly float[] packet = GC.AllocateArray<float>(72 + 888 + 128 * 39 * 3, pinned: true);
    void Pose()
    {
        Matrix4x4.Invert(scene.ViewProjection, out var inv);
        var buffer = packet.AsSpan();
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer), scene.ViewProjection);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer[16..]), scene.Lighting!.Value);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer[48..]), inv);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer[64..]), leftSole);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer[68..]), rightSole);
        MemoryMarshal.Cast<Matrix4x4,float>(bones.AsSpan()).CopyTo(buffer[72..]);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(buffer[936..]), chest);
        MemoryMarshal.Cast<Vector3,float>(cloth.AsSpan()).CopyTo(buffer[960..]);
    }
    public unsafe int Frame(double seconds, float aspect, int mode, float x, float y, float zoom)
    {
        boots = (mode & 1) != 0;
        waterfall = (mode & 2) != 0;
        orbit = new Vector3(x,y,zoom);
        double ticks = seconds * 60;
        int target = (int)Math.Ceiling(ticks);
        if (target < Tick || target > Tick+12 || (mode & 4)!=0)
        {
            if (target==0) Reset(); else Jump(target);
        }
        while (Tick < target) Step();
        Sample((float)(ticks-target+1),aspect);
        fixed (float* p = packet) return (int)p;
    }
}

internal static partial class Browser
{
    static readonly Film film = new();
    public static void Main() {}
    [JSExport]
    public static int Frame(double time, float aspect, int mode, float x, float y, float zoom)
        => film.Frame(time,aspect,mode,x,y,zoom);
}
