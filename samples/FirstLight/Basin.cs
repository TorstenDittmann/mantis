sealed partial class Film
{
    // Ortho depth of the actual cliffs, scree and ledges seen from above.
    // This also provides offscreen geometry for the pool reflection rays.
    public const int MapWidth = 512;
    public float[] Basin()
    {
        if (bed.Length > 0) return bed;
        const int N = MapWidth;
        float[] map = new float[N * N]; Array.Fill(map, -44f);
        foreach (var b in place)
        {
            if (kinds[b.Mesh] != 18) continue;
            var idx = b.Mesh.Indices;
            Vector3[] points = new Vector3[b.Mesh.Vertices.Length];
            foreach (var instance in b.Instances)
            {
                if (instance.Model.M43 > 4) continue;
                for (int j = 0; j < points.Length; j++)
                {
                    var p = Vector3.Transform(b.Mesh.Vertices[j].Position, instance.Model);
                    points[j] = V((p.X + 26) * 8 - .5f, (p.Z + 56) * 8 - .5f, p.Y);
                }
                for (int t = 0; t < idx.Length; t += 3)
                {
                    var a = points[idx[t]]; var d = points[idx[t + 1]]; var c = points[idx[t + 2]];
                    int x0 = Math.Max(0, (int)Ceiling(Min(a.X, Min(d.X, c.X))));
                    int x1 = Math.Min(N - 1, (int)Floor(Max(a.X, Max(d.X, c.X))));
                    int y0 = Math.Max(0, (int)Ceiling(Min(a.Y, Min(d.Y, c.Y))));
                    int y1 = Math.Min(N - 1, (int)Floor(Max(a.Y, Max(d.Y, c.Y))));
                    if (x0 > x1 || y0 > y1) continue;
                    d -= a; c -= a;
                    float det = d.X * c.Y - c.X * d.Y;
                    if (Abs(det) < 1e-6f) continue;
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        float u = ((x - a.X) * c.Y - (y - a.Y) * c.X) / det;
                        float v = ((y - a.Y) * d.X - (x - a.X) * d.Y) / det;
                        if (u >= 0 && v >= 0 && u + v <= 1) map[x + y * N] = Max(map[x + y * N], a.Z + u * d.Z + v * c.Z);
                    }
                }
            }
        }
        return map;
    }
}
