using System.Runtime.InteropServices;
sealed partial class Film
{
    static void Main() { var film = new Film { boots = false, waterfall = false, orbit = default }; film.ExportRig(); film.ExportScene(); }
    void ExportRig()
    {
        using var w = new BinaryWriter(File.Create("rig.dat"));
        w.Write(outsole.Length);
        w.Write(MemoryMarshal.AsBytes(outsole.AsSpan()));
        w.Write(armour.Count);
        var seen = new HashSet<Binding>();
        foreach (var (_, i) in armour)
        {
            Binding binding = bindings[i];
            w.Write((int)binding.Joint);
            w.Write(binding.Side);
            // Parts using the same joint share a transform. Stamp each box once.
            Hull[] boxes = seen.Add(binding) ? parts.Select((p,j)=>(p,j))
                .Where(t => bindings[t.j]==binding && !t.p.MeshName.StartsWith("redcowl",StringComparison.Ordinal))
                .SelectMany(t => shell[t.p.Mesh]).ToArray() : [];
            w.Write(boxes.Length);
            w.Write(MemoryMarshal.AsBytes(boxes.AsSpan()));
        }
    }

    void ExportScene()
    {
        Reset();
        var batches = Sample(1, 1920f / 806).Batches;
        using var writer = new BinaryWriter(File.Create("mesh"));
        writer.Write(batches.Count);
        foreach (var batch in batches)
        {
            var mesh = batch.Mesh;
            writer.Write(kinds[mesh]);
            writer.Write(mesh.Vertices.Length);
            writer.Write(mesh.Indices.Length);
            writer.Write(batch.Instances.Length);
            writer.Write(MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()));
            writer.Write(MemoryMarshal.AsBytes(mesh.Indices.AsSpan()));
            writer.Write(MemoryMarshal.AsBytes(batch.Instances.AsSpan()));
        }
        File.WriteAllBytes("spray", BakeSpray());
        File.WriteAllBytes("basin", MemoryMarshal.AsBytes(Basin().AsSpan()).ToArray());
    }
}
