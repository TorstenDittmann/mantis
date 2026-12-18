sealed partial class Film
{
    // Search for a separating plane between the convex hulls of two posed pieces.
    // Any successful plane proves separation even for concave meshes.
    sealed class Piece(string name, Vector3[] src, int index)
    {
        public string Name = name;
        public Vector3[] P = new Vector3[src.Length];
        public Vector3 Low, High, Axis;
        public void Move(Matrix4x4[] bones)
        {
            var m = bones[index]; Axis = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, m)); Vector3 lo = new(1e6f), hi = new(-1e6f);
            for (int i = 0; i < src.Length; i++)
            {
                var v = P[i] = Vector3.Transform(src[i], m);
                lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v);
            }
            Low = lo; High = hi;
        }
        Vector3 Support(Vector3 d)
        {
            float best = float.NegativeInfinity; Vector3 point = default;
            foreach (var v in P) { float t = Vector3.Dot(v, d); if (t > best) { point = v; best = t; } }
            return point;
        }
        public bool Clear(Piece b)
        {
            const float margin = .00045f;
            var gap = Vector3.Max(Low - b.High, b.Low - High);
            if (Max(gap.X, Max(gap.Y, gap.Z)) > margin) return true;
            Vector3 d = (High + Low - b.High - b.Low) * .5f;
            foreach (var pass in new[] { Axis, b.Axis })
            {
                var normal = Vector3.Dot(d, pass) < 0 ? -pass : pass;
                if (Vector3.Dot(Support(-normal) - b.Support(normal), normal) > margin) return true;
            }
            for (int j = 0; j < 72; j++)
            {
                var q = Support(-d) - b.Support(d);
                if (Vector3.Dot(d, q) > margin * d.Length()) return true;
                var e = q - d;
                d += e * Math.Clamp(-Vector3.Dot(d, e) / Max(1e-14f, e.LengthSquared()), 0, 1);
                if (d.LengthSquared() < margin * margin) return false;
            }
            return false;
        }
    }
    static bool TestPart(string n) => n is "cuirass" or "mask" or "helm" or "leathersheath" or "goldguard" or "goldpommel" or "leatherhandle"
        || n.StartsWith("goldrim") || n.Contains("goldwelt") || n is "goldshoe" or "goldbrow" or "goldbeak" || (n.StartsWith("arm") && n.Length == 9 && n.Contains("gold")) || n.StartsWith("fauld") || (n.StartsWith("hip") && !n.Contains("gold") && !n.Contains("mail")) || n.Contains("mantle") || n.Contains("shell") || n.Contains("bracer") || n.Contains("elbow") || n.Contains("fingerplate") || n.EndsWith("shin") || n.EndsWith("cop") || n.EndsWith("toe3") || n.EndsWith("toe2") || n.EndsWith("toe1") || n.EndsWith("toe0") || n.EndsWith("toesole") || n.EndsWith("toeheel") || n.EndsWith("thigh") || n.StartsWith("goldclasp");
    public int CheckPlates(int stride = 1)
    {
        var plates = parts.Select((p, i) => new Piece(p.MeshName, p.Mesh.Vertices.Select(v => v.Position).Distinct().ToArray(), i)).Where(p => TestPart(p.Name)).ToArray();
        var tip = plates.Single(p => p.Name == "goldshoe");
        float minHeight = float.PositiveInfinity;
        var soles = plates.Where(a => a.Name.EndsWith("toesole") || a.Name.EndsWith("toeheel")).ToArray();
        float soleGap = 1f, stanceError = 0;
        var hits = new Dictionary<string, int>(); int tests = 0;
        jumping = true; Reset();
        for (int t = 0; t <= End; t++)
        {
            if (t % stride == 0)
            {
                Rig();
                foreach (var a in plates) a.Move(bones);
                foreach (var v in tip.P) minHeight = Min(minHeight, v.Y - H(v.X, v.Z));
                float l = 1, r = 1;
                foreach (var sole in soles)
                {
                    float gap = sole.Low.Y;
                    if (sole.Name[4] == 'L') l = Min(l, gap); else r = Min(r, gap);
                }
                soleGap = Min(soleGap, Min(l, r));
                if (leftSole.Y == 0) stanceError = Max(stanceError, Abs(l - leftSole.Y - H(leftSole.X, leftSole.Z)));
                if (rightSole.Y == 0) stanceError = Max(stanceError, Abs(r - rightSole.Y - H(rightSole.X, rightSole.Z)));
                for (int i = 0; i < plates.Length; i++) for (int j = i + 1; j < plates.Length; j++)
                {
                    var a = plates[i]; var b = plates[j];
                    if (Bond(a.Name, b.Name)) continue;
                    tests++;
                    if (!a.Clear(b))
                    {
                        string key = a.Name + " / " + b.Name;
                        hits[key] = hits.GetValueOrDefault(key) + 1;
                    }
                }
            }
            if (t < End) Step();
        }
        jumping = false; Reset();
        foreach (var p in hits) Console.WriteLine($"{p.Key} {p.Value}");
        Console.WriteLine($"{tests} plate pair tests, {hits.Count} pairs without proven clearance.");
        Console.WriteLine($"Minimum scabbard height over terrain {minHeight * 1000:F1}mm");
        Console.WriteLine($"Maximum planted sole height error {stanceError * 1000:F3}mm, lowest sole elevation {soleGap * 1000:F3}mm, {armour.Count} rigid draws");
        return hits.Count + (minHeight > 0 && stanceError < .0001f && soleGap > -.0001f ? 0 : 1);
    }
    static bool Bond(string a, string b)
    {
        static string Unit(string n) => n switch
        {
            "goldshoe" or "leathersheath" or "goldguard" or "goldpommel" or "leatherhandle" => "sword",
            "helm" or "mask" or "goldbeak" or "goldbrow" => "head",
            _ when n.StartsWith("knee") && n.Contains("toe") => n[..5] + "boot",
            _ when n.StartsWith("goldrim") => "fauld" + n[^1],
            _ when n.Contains("goldwelt") => n.Replace("goldwelt", "tasset"),
            _ when n.StartsWith("arm") && n.Contains("gold") => n.Replace("gold", "shell"),
            "goldclaspL" or "goldclaspR" or "cuirass" => "chest",
            _ => n
        };
        return Unit(a) == Unit(b);
    }
}
