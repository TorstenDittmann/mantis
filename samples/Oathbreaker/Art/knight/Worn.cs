using Vec = System.Numerics.Vector3;
using static System.MathF;

/// <summary>
/// What twenty years of war did to the knight's armour. No sheet is true any more, blows left dents wherever a man is hit, and a few cuts went deep
/// enough to be felt with a thumb. Whatever lies under a dent gives way with it, so that plates never pass through each other.
/// </summary>
static class Worn
{
    private sealed record Dent(Vec At, float Radius, Vec Way);
    private sealed record Score(string On, Vec[] Line, Vec Face, float Wide, float Deep);
    private static readonly List<Dent> Dents = []; private static readonly List<Score> Scores = [];

    private static Vec Sheet(Vec p) => p + (new Vec(Baker.Noise(p * 15), Baker.Noise(p * 15 + new Vec(31)), Baker.Noise(p * 15 + new Vec(67))) - new Vec(.5f)) * .0042f;
    private static Vec Struck(Vec p)
    {
        var q = p; foreach (var d in Dents) { float far = Vec.DistanceSquared(p, d.At) / (d.Radius * d.Radius); if (far < 4) q += d.Way * (Exp(-far * far) * (.82f + .36f * Baker.Noise(p * 60)) - .14f * Exp(-(far - 1.9f) * (far - 1.9f) * 3)); }
        return q;
    }
    private static Vec Opened(Vec p, string part)
    {
        foreach (var s in Scores)
        {
            if (s.On != part) continue; float near = 1; float at = 0; Vec foot = default;
            for (int i = 1; i < s.Line.Length; i++)
            {
                var a = s.Line[i - 1]; var way = s.Line[i] - a; float t = Math.Clamp(Vec.Dot(p - a, way) / way.LengthSquared(), 0, 1); var c = a + way * t; float d = Vec.Distance(p, c); if (d < near) (near, at, foot) = (d, (i - 1 + t) / (s.Line.Length - 1), c);
            }
            if (near > .02f) continue; float deep = s.Deep * Pow(Sin(PI * Math.Clamp(at * .94f + .03f, 0, 1)), .6f), half = s.Wide * .5f * (.75f + .5f * Baker.Noise(foot * 160)), x = near / half; var along = s.Line[^1] - s.Line[0]; bool one = Vec.Dot(Vec.Cross(along, s.Face), p - foot) > 0;
            // A wedge with a burr on each lip, and a shallow hollow around it where the sheet went in with the blade.
            p += s.Face * (x < 1 ? -deep * (1 - x) : deep * (one ? .42f : .20f) * Max(0, 1 - Abs(x - 1.35f) / .5f)) - s.Face * (.5f * deep * Exp(-near * near / (.009f * .009f)));
        }
        return p;
    }

    /// <summary>Choose where he was hit. It takes the grown plates, because blows land on their outer side.</summary>
    private static void Fight(List<Baker.Part> parts)
    {
        var random = new Random(41); float R(float a, float b) => a + (b - a) * random.NextSingle(); Dents.Clear(); Scores.Clear();
        (string On, int Count, float Small, float Large, float Deep)[] hits =
        [
            ("trunk_breast", 5, .018f, .042f, .0062f), ("trunk_plackart", 3, .018f, .034f, .0050f), ("trunk_back", 4, .022f, .048f, .0060f), ("arm_cop.L", 3, .016f, .032f, .0055f), ("arm_cop.R", 3, .016f, .034f, .0060f),
            ("arm_spaudler1.L", 1, .014f, .024f, .0040f), ("arm_spaudler2.R", 1, .014f, .024f, .0040f), ("arm_rerebrace.L", 1, .012f, .022f, .0036f), ("arm_rerebrace.R", 2, .012f, .022f, .0036f), ("arm_vambrace.L", 2, .011f, .020f, .0034f), ("arm_vambrace.R", 2, .011f, .022f, .0036f),
            ("leg_cuisse.L", 3, .018f, .034f, .0052f), ("leg_cuisse.R", 3, .018f, .034f, .0052f), ("leg_greave.L", 2, .013f, .024f, .0038f), ("leg_greave.R", 3, .013f, .024f, .0038f), ("leg_poleyn.L", 1, .012f, .018f, .0030f), ("helm_skull", 3, .013f, .024f, .0036f), ("helm_visor", 1, .012f, .016f, .0024f),
            ("trunk_tasset.L", 1, .016f, .026f, .0042f), ("trunk_tasset.R", 2, .016f, .026f, .0042f), ("trunk_fauld1", 2, .014f, .022f, .0036f),
        ];
        foreach (var (on, count, small, large, deep) in hits)
        {
            if (parts.FirstOrDefault(p => p.Name == on) is not { } part) { Console.WriteLine($"no plate {on}"); continue; }
            var middle = new Vec(part.Position.Average(p => p.X), part.Position.Average(p => p.Y), part.Position.Average(p => p.Z)); if (on.StartsWith("trunk")) middle = new(0, middle.Y, -.01f); else if (on.StartsWith("arm_cop")) middle.X *= .85f;
            for (int k = 0, tries = 0; k < count && tries < 400; tries++)
            {
                // A corner of a triangle taken by its size, on the side that looks out.
                int t = random.Next(part.Index.Length / 3) * 3; var (a, b, c) = (part.Position[part.Index[t]], part.Position[part.Index[t + 1]], part.Position[part.Index[t + 2]]); if (Vec.Cross(b - a, c - a).Length() * 2e4f < random.NextSingle()) continue;
                var at = (a + b + c) / 3; var face = part.Normal[part.Index[t]]; if (Vec.Dot(face, at - middle) < .7f * Vec.Distance(at, middle) || Dents.Any(d => Vec.Distance(d.At, at) < d.Radius * 1.5f)) continue;
                float radius = R(small, large); Dents.Add(new(at, radius, Vec.Normalize(-face + new Vec(R(-.3f, .3f), R(-.4f, .1f), R(-.3f, .3f))) * (1.5f * deep * R(.6f, 1) * radius / large))); k++;
            }
        }
        // From where a cut landed to where it left the plate, in directions around the plate. The line is laid on the steel.
        void Cut(string on, Vec from, Vec to, float wide, float deep)
        {
            if (parts.FirstOrDefault(p => p.Name == on) is not { } part) { Console.WriteLine($"no plate {on}"); return; }
            var middle = new Vec(part.Position.Average(p => p.X), part.Position.Average(p => p.Y), part.Position.Average(p => p.Z)); if (on.StartsWith("trunk")) middle = new(0, middle.Y, 0); var line = new List<Vec>(); var face = Vec.Zero;
            for (int i = 0; i <= 12; i++)
            {
                var way = Vec.Normalize(Vec.Lerp(from, to, i / 12f)); float best = -1; int found = 0;
                for (int k = 0; k < part.Position.Length; k++) { var d = part.Position[k] - middle; float cos = Vec.Dot(d, way) / d.Length(), score = cos * cos * cos + .4f * d.Length(); if (Vec.Dot(part.Normal[k], way) > .1f && cos > 0 && score > best) (best, found) = (score, k); }
                var n = part.Normal[found]; float t = Vec.Dot(part.Position[found] - middle, n) / Max(.2f, Vec.Dot(way, n)); line.Add(middle + way * t); face += n;
            }
            Scores.Add(new(on, [.. line], Vec.Normalize(face), wide, deep));
        }
        Cut("arm_cop.R", new(-.75f, .55f, .35f), new(-.95f, -.15f, .15f), .0052f, .0030f); Cut("arm_cop.L", new(.35f, .55f, .75f), new(.85f, .10f, .52f), .0044f, .0026f);
        Cut("trunk_breast", new(-.62f, .42f, .80f), new(.08f, .02f, 1), .0050f, .0028f); Cut("trunk_breast", new(.60f, -.15f, .85f), new(.34f, -.42f, .95f), .0036f, .0020f); Cut("trunk_back", new(.45f, .35f, -.9f), new(-.25f, -.10f, -1), .0048f, .0028f);
        Cut("leg_cuisse.R", new(-.55f, .55f, .85f), new(-.10f, -.20f, 1), .0046f, .0026f); Cut("leg_cuisse.L", new(.85f, .30f, .45f), new(.45f, -.30f, .9f), .0040f, .0022f); Cut("leg_greave.L", new(.45f, .25f, .9f), new(.05f, -.15f, 1), .0038f, .0020f);
        Cut("helm_skull", new(-.45f, .85f, .45f), new(-.75f, .30f, .55f), .0042f, .0024f); Cut("arm_vambrace.R", new(-.9f, .5f, .2f), new(-.7f, -.4f, .6f), .0036f, .0018f);
    }

    public static List<Baker.Part> Wear(List<Baker.Part> parts)
    {
        Fight(parts);
        return [.. parts.Select(part =>
        {
            if (part.Model == "arms") return part; var cuts = Scores.Where(s => s.On == part.Name).ToArray();
            if (cuts.Length > 0) { var fine = Baker.Refine(part, [.. cuts.SelectMany(s => Enumerable.Range(0, 49).Select(i => (Vec.Lerp(s.Line[i / 4], s.Line[Math.Min(i / 4 + 1, 12)], i % 4 / 4f), .0058f)))]); part = fine with { Weights = [.. Enumerable.Repeat(part.Weights[0], fine.Position.Length)] }; }
            return Baker.Bend(part, p => Opened(Struck(Sheet(p)), part.Name));
        })];
    }
    /// <summary>A border goes where its plate goes.</summary>
    public static Vec Along(Vec p) => Struck(Sheet(p));
}
