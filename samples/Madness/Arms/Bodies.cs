using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Where a shot or a blade meets a body, and how much that part minds it. Plain shapes, until the ones who build the bodies give their bones.</summary>
internal static class Bodies
{
    /// <summary>How far along a line it comes close to a stretch, or infinity. The line is from + way × along.</summary>
    public static float Capsule(Vector3 from, Vector3 way, float far, Vector3 a, Vector3 b, float wide)
    {
        // The closest points of two stretches.
        Vector3 u = Scale(way, far), v = b - a, w = from - a; float uu = Dot(u, u), uv = Dot(u, v), vv = MathF.Max(1e-9f, Dot(v, v)), uw = Dot(u, w), vw = Dot(v, w), d = uu * vv - uv * uv; float s = d < 1e-8f ? 0 : Math.Clamp((uv * vw - vv * uw) / d, 0, 1), t = Math.Clamp((uv * s + vw) / vv, 0, 1); s = uu < 1e-9f ? 0 : Math.Clamp((uv * t - uw) / uu, 0, 1);
        var gap = w + Scale(u, s) - Scale(v, t); float n = Dot(gap, gap); return n > wide * wide ? float.PositiveInfinity : MathF.Max(0, s * far - MathF.Sqrt(wide * wide - n) * .8f);
    }

    public static bool Meets(Being being, Vector3 from, Vector3 way, float far, float wide, out float along, out string part)
    {
        float best = float.PositiveInfinity; string name = "body"; var feet = being.Feet; float tall = being.Tall, girth = being.Girth;
        void Try(string what, Vector3 a, Vector3 b, float r, float prefer = 0) { float at = Capsule(from, way, far, feet + a, feet + b, r + wide); if (at < float.PositiveInfinity && at - prefer < best) (best, name) = (at - prefer, what); }
        if (being.Style != Style.Elder)
        {
            if (being.Style.Small) Try("body", new(0, tall * .5f, 0), new(0, tall * .55f, 0), MathF.Max(tall * .5f, girth));
            else { Try("head", new(0, tall * .93f, 0), new(0, tall * .95f, 0), .16f, .1f); Try("body", new(0, tall * .45f, 0), new(0, tall * .78f, 0), .25f); Try("legs", new(0, .1f, 0), new(0, tall * .45f, 0), .2f); }
        }
        else
        {
            var fight = being.Foe ? being.Fight : null; bool shields = fight?.Shields == true; Try("body", new(0, .55f, 0), new(0, 1.65f, 0), .44f); Try("foot", new(0, .12f, 0), new(0, .3f, 0), .5f); Try("head", new(0, 2.05f, 0), new(0, 2.25f, 0), .3f);
            for (int i = 0; i < 5; i++)
            {
                var (s, c) = SinCos((being is OldOne old ? old.Turned : being.Yaw) + i * Math.Tau / 5); var o = new Vector3(s, 0, -c); if (!shields) Try($"eye{i}", o * .33f + new Vector3(0, 2.22f, 0), o * .36f + new Vector3(0, 2.24f, 0), .07f, .12f);
                if (being.Harms.GetValueOrDefault($"arm{i}") >= Being.ArmLife) continue; bool strikes = fight?.Phase is "windup" or "strike" && fight.Arm == i;
                // Raised arms cover the eyes, and the one that strikes reaches ahead.
                if (shields) Try($"arm{i}", o * .5f + new Vector3(0, 1.4f, 0), o * .42f + new Vector3(0, 2.3f, 0), .2f, .1f); else Try($"arm{i}", o * .45f + new Vector3(0, 1.25f, 0), o * (strikes ? 1.3f : .95f) + new Vector3(0, strikes ? 1.9f : .85f, 0), .09f);
            }
        }
        along = MathF.Max(0, best); part = name; return best < float.PositiveInfinity;
    }

    /// <summary>Whoever strikes with an axe into a blow that is coming meets the arm that reaches for him.</summary>
    public static string Meets(Being being, in Hit hit, string part)
    {
        if (hit.Kind != "axe" || being is not { Foe: true, Style: var style } || style != Style.Elder || being.Fight is not { Phase: "windup" or "strike", Move: "lash" or "slam" or "grasp" } fight) return part;
        string arm = $"arm{fight.Arm}"; return being.Harms.GetValueOrDefault(arm) < Being.ArmLife ? arm : part;
    }

    /// <summary>How much of a hit the body feels where it landed.</summary>
    public static float Harm(Being being, in Hit hit)
    {
        float open = being.Foe && being.Fight.Open ? 1.35f : 1; if (being.Style == Style.Elder)
        {
            if (hit.Kind == "blast" || hit.Kind == "burn") return hit.Harm; float part = hit.Part switch { "head" => .8f, "foot" => .42f, "wing" => .2f, "body" => .34f, _ => hit.Part.StartsWith("eye") ? 1.25f : .27f };
            return hit.Harm * open * (hit.Kind == "axe" ? MathF.Max(.5f, part * .85f) : hit.Kind == "fire" ? .8f : part);
        }
        if (being.Style == Style.Shed) return hit.Harm * (hit.Kind switch { "bullet" => .18f, "axe" => .4f, "fire" or "burn" or "disturb" => 1, "blast" => 1, _ => .4f }) * open;
        return hit.Harm * (hit.Part == "head" ? 2 : 1) * (hit.Kind == "claw" ? 1 : open);
    }
}
