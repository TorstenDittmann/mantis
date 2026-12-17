sealed partial class Film
{
    // Cold-work the imported pieces once, before computing the collision hulls.
    // Signed ellipsoidal strikes have a shallow raised rim and a depressed core.
    static void Distress(Mesh mesh, string name)
    {
        if (name.Contains("mail") || name.Contains("leather") || name.Contains("red") || name.Contains("strap")) return;
        bool brass = name.Contains("gold");
        Vector3 low = new(10), high = new(-10);
        foreach (var v in mesh.Vertices) { low = Vector3.Min(low, v.Position); high = Vector3.Max(high, v.Position); }
        uint seed = 23891;
        foreach (char ch in name) seed = unchecked(seed * 16777619 ^ ch);
        var rng = new Random((int)seed);
        float variant = rng.NextSingle();
        // Reserve two unambiguous UV offsets for the deep glancing cuts.
        if (name == "armRmantle") variant = 3;
        if (name == "helm") variant = 6;
        var dents = new List<(Vector3 point, float width, float depth)>();
        float diameter = (high - low).Length();
        if (diameter > .09f) for (int d = 0; d < (brass ? 6 : 17); d++)
        {
            float w = .004f + .024f * Pow(rng.NextSingle(), 2);
            dents.Add((mesh.Vertices[rng.Next(mesh.Vertices.Length)].Position, w, (brass ? .045f : .164f) * w));
        }
        if (name == "armRmantle")
        {
            dents.Add((V(.41f, 1.466f, -.102f), .036f, .009f));
            dents.Add((V(.382f, 1.501f, -.121f), .022f, .006f));
        }
        if (name == "helm") dents.Add((V(.101f, 1.783f, -.087f), .027f, .005f));
        for (int i = 0; i < mesh.Vertices.Length; i++)
        {
            var v = mesh.Vertices[i]; var p = v.Position;
            float bruise = 0, offset = 0;
            Vector3 slope = Vector3.Zero;
            foreach (var hit in dents)
            {
                var d = (p - hit.point) / hit.width;
                float q = d.LengthSquared(); if (q > 5) continue;
                float roll = Exp(-1.92f * q) * hit.depth;
                offset += roll * (1.6f * q - 1);
                slope += d * (2 * roll / hit.width * (3.52f - 3.072f * q));
                bruise = Max(bruise, Exp(-q));
            }
            float rim = 1 - S(.001f, .021f, Min(p.Y - low.Y, high.Y - p.Y));
            var n = v.Normal;
            float ding = Sin(p.X * 131 + p.Z * 122 + variant) * Sin(p.Y * 172 + p.Z * 139);
            if (diameter > .055f) offset += (brass ? .00041f : .00089f) * ding * (.44f + rim);
            mesh.Vertices[i] = v with
            {
                Position = p + n * offset,
                Normal = Vector3.Normalize(n - slope + Vector3.Dot(n, slope) * n),
                Color = new(rim, bruise, variant, 1)
            };
        }
    }
}
