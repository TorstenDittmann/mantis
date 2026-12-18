sealed partial class Film
{
    // A conservative depth buffer in the chest frame. Every source triangle
    // belongs to one box, including the thin trim and the end of the scabbard.
    record struct Hull(Vector3 C, Vector3 E);
#if FIRST_LIGHT_WEB
    readonly Hull[][] shell;
#else
    readonly Dictionary<Mesh, Hull[]> shell = new();
#endif
    const int NX = 78, NY = 111;
    readonly float[] limit = new float[NX * NY], bias = new float[NX * NY];
    readonly float[] required = new float[W * N];
    static int CellX(float x) => Math.Clamp((int)(x * 50 + 39), 0, NX - 1);
    static int CellY(float y) => Math.Clamp((int)(y * 50 + 6), 0, NY - 1);
#if !FIRST_LIGHT_WEB
    void Fit(Mesh mesh)
    {
        Dictionary<(int, int, int), (Vector3, Vector3)> regions = new();
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            Vector3 a = mesh.Vertices[mesh.Indices[i]].Position, b = mesh.Vertices[mesh.Indices[i + 1]].Position, c = mesh.Vertices[mesh.Indices[i + 2]].Position;
            Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), high = Vector3.Max(a, Vector3.Max(b, c));
            var q = (low + high) * 11;
            var key = ((int)Floor(q.X), (int)Floor(q.Y), (int)Floor(q.Z));
            if (regions.TryGetValue(key, out var oldBounds))
            {
                low = Vector3.Min(low, oldBounds.Item1); high = Vector3.Max(high, oldBounds.Item2);
            }
            regions[key] = (low, high);
        }
        shell[mesh] = regions.Values.Select(r => new Hull((r.Item1 + r.Item2) * .5f, (r.Item2 - r.Item1) * .5f)).ToArray();
    }
    void Stamp(Mesh mesh, Matrix4x4 m)
#else
    void Stamp(int mesh, Matrix4x4 m)
#endif
    {
        var abs = m;
        abs.M11 = Abs(m.M11); abs.M12 = Abs(m.M12); abs.M13 = Abs(m.M13);
        abs.M21 = Abs(m.M21); abs.M22 = Abs(m.M22); abs.M23 = Abs(m.M23);
        abs.M31 = Abs(m.M31); abs.M32 = Abs(m.M32); abs.M33 = Abs(m.M33);
        foreach (var box in shell[mesh])
        {
            var c = Vector3.Transform(box.C, m);
            var e = Vector3.TransformNormal(box.E, abs);
            var top = c + e; var bottom = c - e;
            if (top.Z < 0) continue;
            int l = CellX(bottom.X), r = CellX(top.X), lo = CellY(bottom.Y), hi = CellY(top.Y);
            for (int v = lo; v <= hi; v++) for (int j = v * NX + l; j <= v * NX + r; j++) limit[j] = Max(limit[j], top.Z);
        }
    }
    void UpdateBarrier()
    {
        Array.Clear(limit);
        Matrix4x4.Invert(chest, out var inverse);
#if FIRST_LIGHT_WEB
        for (int i = 0; i < shell.Length; i++) if (shell[i].Length > 0) Stamp(i, bones[i] * inverse);
#else
        for (int i = 0; i < parts.Length; i++) if (!parts[i].MeshName.StartsWith("redcowl", StringComparison.Ordinal)) Stamp(parts[i].Mesh, bones[i] * inverse);
#endif
        // Extend contact outward smoothly so the fabric bends around protrusions.
        Array.Copy(limit, bias, limit.Length);
        for (int j = 0; j < NY; j++)
        {
            int k = j * NX;
            for (int i = k + 1; i < k + NX; i++) bias[i] = Max(bias[i], bias[i - 1] - .026f);
            for (int i = k + NX - 2; i >= k; i--) bias[i] = Max(bias[i], bias[i + 1] - .026f);
        }
        for (int i = NX; i < bias.Length; i++) bias[i] = Max(bias[i], bias[i - NX] - .028f);
        for (int i = CellY(1.57f) * NX - 1; i >= 0; i--) bias[i] = Max(bias[i], bias[i + NX] - .028f);
    }
    static float Depth(float[] map, Vector3 a, Vector3 b, Vector3 c)
    {
        var low = Vector3.Min(a, Vector3.Min(b, c)); var high = Vector3.Max(a, Vector3.Max(b, c));
        int l = CellX(low.X), r = CellX(high.X), lo = CellY(low.Y), hi = CellY(high.Y);
        float result = 0;
        for (int y = lo; y <= hi; y++) for (int j = y * NX + l; j <= y * NX + r; j++) result = Max(result, map[j]);
        return result;
    }
    void Constrain(bool adjustVelocity = true)
    {
        Array.Clear(required);
        for (int i = 0; i < cape.Indices.Length; i += 3)
        {
            uint a = cape.Indices[i], b = cape.Indices[i + 1], c = cape.Indices[i + 2];
            float z = Depth(bias, cloth[a], cloth[b], cloth[c]) + .011f;
            required[a] = Max(required[a], z); required[b] = Max(required[b], z); required[c] = Max(required[c], z);
        }
        for (int i = 0; i < required.Length; i++) if (cloth[i].Z < required[i])
        {
            cloth[i].Z = required[i]; if (adjustVelocity) old[i].Z = Max(old[i].Z, required[i] - .003f);
        }
    }
    public float CheckGap()
    {
        float gap = float.PositiveInfinity;
        for (int i = 0; i < cape.Indices.Length; i += 3)
        {
            var a = cloth[cape.Indices[i]]; var b = cloth[cape.Indices[i + 1]]; var c = cloth[cape.Indices[i + 2]];
            gap = Min(gap, Min(a.Z, Min(b.Z, c.Z)) - Depth(limit, a, b, c));
        }
        if (!float.IsFinite(gap) || gap < .0109f) throw new Exception($"Cape penetration risk at {Tick}: {gap}");
        return gap;
    }
}
