using System.Numerics;

/// <summary>The bones of everybody, for a woman of a metre and a half. Y is up, she faces +Z and her left is +X. Her feet stand at 0.</summary>
static class Frame
{
    /// <summary>From the middle between her pupils, where the head was made, to where it sits on her.</summary>
    public static readonly Vector3 Head = new(0, 1.395f, .085f);
    public static readonly (string Name, int Parent, Vector3 At)[] Joints = Make();
    public static int Bone(string name) => Array.FindIndex(Joints, j => j.Name == name) is >= 0 and var i ? i : throw new ArgumentException($"No bone '{name}'.");
    static (string, int, Vector3)[] Make()
    {
        var all = new List<(string Name, int Parent, Vector3 At)>(); int Add(string name, string? on, float x, float y, float z) { all.Add((name, on == null ? -1 : all.FindIndex(j => j.Name == on), new(x, y, z))); return all.Count - 1; }
        Add("root", null, 0, 0, 0); Add("hips", "root", 0, .82f, -.005f); Add("spine", "hips", 0, .92f, -.02f); Add("chest", "spine", 0, 1.04f, -.03f); Add("neck", "chest", 0, 1.225f, -.03f); Add("head", "neck", 0, 1.315f, -.005f);
        foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
        {
            Add("collar" + side, "chest", s * .02f, 1.19f, .01f); Add("arm" + side, "collar" + side, s * .150f, 1.165f, -.02f); Add("elbow" + side, "arm" + side, s * .185f, .915f, -.03f); Add("hand" + side, "elbow" + side, s * .205f, .700f, .005f);
            string[] fingers = ["thumb", "point", "middle", "ring", "little"]; for (int f = 0; f < 5; f++)
            {
                float z = f == 0 ? .032f : .030f - .0185f * (f - 1), y = f == 0 ? -.022f : -.078f + (f == 4 ? .010f : f == 1 ? .002f : 0), l = f switch { 0 => .034f, 1 => .036f, 2 => .040f, 3 => .037f, _ => .029f }; var way = f == 0 ? Vector3.Normalize(new(-.10f * s, -.80f, .55f)) : new Vector3(0, -1, 0); var at = new Vector3(s * .205f, .700f + y, .005f + z); string on = "hand" + side;
                for (int k = 1; k <= 3; k++) { Add($"{fingers[f]}{k}{side}", on, at.X, at.Y, at.Z); on = $"{fingers[f]}{k}{side}"; at += way * (l * (k == 1 ? 1 : .66f)); }
            }
            Add("thigh" + side, "hips", s * .080f, .775f, 0); Add("knee" + side, "thigh" + side, s * .083f, .420f, .005f); Add("foot" + side, "knee" + side, s * .083f, .065f, -.025f); Add("toe" + side, "foot" + side, s * .088f, .018f, .085f);
        }
        return [.. all];
    }
}
