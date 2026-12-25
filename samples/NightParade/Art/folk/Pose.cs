using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>Where every joint of a body is, and the body itself as clay, for cloth to lie on. Lengths come from Frame.</summary>
sealed class Pose
{
    readonly Dictionary<string, Vector3> _at = [];
    public Vector3 this[string joint] => _at[joint];
    /// <summary>The joints in the order of Frame, for the model.</summary>
    public (string Name, int Parent, Vector3 At)[] Joints => [.. Frame.Joints.Select(j => (j.Name, j.Parent, _at.TryGetValue(j.Name, out var p) ? p : j.At))];

    static Vector3 Rest(string name) => Frame.Joints[Frame.Bone(name)].At;
    static float Long(string a, string b) => Vector3.Distance(Rest(a), Rest(b));
    static Vector3 Turn(Vector3 a, Vector3 b, float t) { a = Vector3.Normalize(a); b = Vector3.Normalize(b); float w = Acos(Math.Clamp(Vector3.Dot(a, b), -1, 1)); return w < 1e-4f ? b : (a * Sin((1 - t) * w) + b * Sin(t * w)) / Sin(w); }

    /// <param name="arms">0 with the arms held out, 1 with the hands in the lap.</param>
    /// <param name="kneel">0 standing, 1 sitting on the heels.</param>
    public static Pose Of(float arms, float kneel)
    {
        var to = new Pose(); var p = to._at; float a = 68 * PI / 180 * kneel, b = -87 * PI / 180 * Smooth(0, .92f, kneel);
        Vector3 thigh = Vector3.Normalize(new(.045f * kneel, -Cos(a), Sin(a))), shin = Vector3.Normalize(new(-.13f * kneel, -Cos(b), Sin(b))); float lt = Long("thigh.L", "knee.L"), ls = Long("knee.L", "foot.L");
        // The hips are as high as the legs carry them.
        float down = Min(Min((thigh * lt).Y - .058f, (thigh * lt + shin * ls).Y - Mix(.065f, .045f, kneel)), -.158f), high = -down + (Rest("hips") - Rest("thigh.L")).Y;
        var hips = new Vector3(0, high, -.005f); p["root"] = default; p["hips"] = hips; float bow = kneel; Vector3 Up(string name, float forward) => hips + (Rest(name) - Rest("hips")) * new Vector3(1, Mix(1, .985f, bow), 1) + new Vector3(0, 0, forward * bow);
        p["spine"] = Up("spine", -.012f); p["chest"] = Up("chest", -.004f); p["neck"] = Up("neck", .030f); p["head"] = Up("head", .036f);
        foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
        {
            Vector3 S(Vector3 v) => v with { X = v.X * s };
            p["thigh" + side] = hips + Rest("thigh" + side) - Rest("hips"); p["knee" + side] = p["thigh" + side] + S(thigh) * lt; p["foot" + side] = p["knee" + side] + S(shin) * ls; p["toe" + side] = p["foot" + side] + S(Vector3.Normalize(Vector3.Lerp(new(.02f, -.40f, .92f), new(-.10f, -.22f, -.97f), kneel))) * Long("foot.L", "toe.L");
            p["collar" + side] = Up("collar" + side, .022f); p["arm" + side] = Up("arm" + side, .020f) + new Vector3(0, -.012f * arms, 0);
            var upper = Turn(new(.97f, -.24f, 0), new(.19f, -.955f, .18f), arms); var fore = Turn(new(.98f, -.2f, .03f), new(s > 0 ? -.70f : -.62f, -.24f, .70f), Smooth(.15f, 1, arms));
            p["elbow" + side] = p["arm" + side] + S(upper) * Long("arm.L", "elbow.L"); p["hand" + side] = p["elbow" + side] + S(fore) * Long("elbow.L", "hand.L") + new Vector3(0, s < 0 ? .012f * arms : 0, s < 0 ? .012f * arms : 0);
        }
        return to;
    }

    /// <summary>The body below the clothes: small, thin over the shoulders, a little round in the belly.</summary>
    public Clay Body(float throat = .046f)
    {
        var c = new Clay(); var p = _at; Vector4 K(Vector3 at, float r) => new(at, r); var hips = p["hips"]; var chest = p["chest"]; var neck = p["neck"];
        c.Add(new Egg(hips + V(0, -.030f, -.012f), V(.150f, .100f, .108f)), .02f);
        c.Add(new Tube([K(hips + V(0, -.01f, .012f), .118f), K(p["spine"] + V(0, 0, .010f), .108f), K(chest + V(0, 0, .010f), .112f), K(Vector3.Lerp(chest, neck, .45f) + V(0, 0, .002f), .116f), K(Vector3.Lerp(chest, neck, .70f), .092f)], 5, Vector3.UnitZ, .80f), .03f);
        foreach (int s in (int[])[1, -1]) c.Add(new Egg(Vector3.Lerp(chest, neck, .30f) + V(s * .058f, -.012f, .070f), V(.046f, .050f, .036f)), .03f);
        c.Cone(neck + V(0, -.03f, 0), Vector3.Lerp(neck, p["head"], .9f), throat, throat - .010f, .03f);
        foreach (string side in (string[])[".L", ".R"])
        {
            float s = side == ".L" ? 1 : -1; Vector3 J(string name) => p[name + side];
            c.Add(new Tube([K(neck + V(s * .030f, -.012f, -.010f), .036f), K(Vector3.Lerp(neck, J("arm"), .6f) + V(0, .012f, -.004f), .040f), K(J("arm"), .046f)], 4), .03f);
            c.Add(new Tube([K(J("arm"), .045f), K(Vector3.Lerp(J("arm"), J("elbow"), .4f), .040f), K(J("elbow"), .032f)], 3), .02f); c.Add(new Tube([K(J("elbow"), .032f), K(Vector3.Lerp(J("elbow"), J("hand"), .3f), .033f), K(J("hand"), .021f)], 3), .012f);
            var on = Vector3.Normalize(J("hand") - J("elbow")); c.Add(new Egg(J("hand") + on * .055f, V(.030f, .022f, .030f)), .015f);
            c.Add(new Tube([K(J("thigh") + V(s * .004f, 0, 0), .084f), K(Vector3.Lerp(J("thigh"), J("knee"), .5f), .070f), K(J("knee"), .053f)], 4), .03f); c.Add(new Tube([K(J("knee"), .050f), K(Vector3.Lerp(J("knee"), J("foot"), .35f), .051f), K(J("foot"), .031f)], 4), .02f);
            c.Add(new Tube([K(J("foot") + (J("foot") - J("toe")) * .25f, .030f), K(Vector3.Lerp(J("foot"), J("toe"), .6f), .032f), K(J("toe") + (J("toe") - J("foot")) * .4f, .022f)], 3), .012f);
        }
        return c;
    }
}
