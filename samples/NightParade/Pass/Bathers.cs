using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The five who sit in the hot pool of Yunomori in the evening, and Yasu at his stove. Two of them talk, until somebody with a blade comes near. Then nobody has seen anything:
/// everybody looks at the water, and nobody looks at you.
/// </summary>
internal static class Bathers
{
    /// <summary>One guest: where on the edge of the pool, how far in from it, and where he faces: 0 to the middle of the pool, half a turn to the land.</summary>
    private sealed record Seat(string Id, float Edge, float In, float Turned);
    private static readonly Seat[] Seats =
    [
        new("kanbei", PI * 1.02f, .92f, 0), // with his arms on a log, and a towel on his head
        new("dokai", PI * 1.30f, .74f, .15f), // the pilgrim, who hears everything
        new("toyo", PI * 1.53f, .60f, -.55f), new("tokuji", PI * 1.70f, .68f, .75f), // these two talk about fish and about the dead
        new("roku", PI * .74f, .78f, PI) // asleep on the edge since noon
    ];
    public static IEnumerable<string> Names => Seats.Select(s => s.Id);
    private static (Vector2 At, Vector2 Way) Place(Seat s) { var edge = BathYard.Edge_(s.Edge); var into = Vector2.Normalize(BathYard.Pool - edge); return (edge + into * s.In, Vector2.TransformNormal(into, Matrix3x2.CreateRotation(s.Turned))); }

    /// <summary>The two logs in the water: one behind the back of the woodcutter, who brought it, and one below the arms of the sleeper.</summary>
    public static void Logs(Maker m)
    {
        foreach (var (id, off, low, l, thick) in ((string, float, float, float, float)[])[("kanbei", -.225f, -.050f, 1.05f, .100f), ("roku", .310f, -.055f, .66f, .098f)])
        {
            var (at, way) = Place(Seats.First(s => s.Id == id)); var side = new Vector2(-way.Y, way.X); var p = at + way * off; Vector3 End(float s) => BathYard.P(p + side * s * l, BathYard.Level + low); m.Log(BathYard.Old, End(-1), End(1), thick, thick * .94f, new(0, .008f, 0), new(1.15f, 1.0f, .85f), .06f, 18);
        }
    }

    internal static readonly House Paper = new("yunomori-pool-lamp", (m, _, _) => Dress.Lantern(m, default, .135f, Looks.Lit, .16f), 1);
    private static Vector2 Pole(float out_) { var edge = BathYard.Edge_(PI * 1.615f); return edge - Vector2.Normalize(BathYard.Pool - edge) * out_; }
    private static Vector3 Hangs => BathYard.On(Pole(.10f).X, Pole(.10f).Y, 1.30f);
    /// <summary>A bent cane at the edge, on which a lamp hangs over those who talk.</summary>
    public static void Cane(Maker m) { Vector3 at(float o, float up) => BathYard.P(Pole(o), up); m.Bamboo(Looks.Bamboo, at(.95f, 0), at(.80f, 1.0f), .017f); m.Bamboo(Looks.Bamboo, at(.80f, 1.0f), at(.50f, 1.52f), .014f); m.Bamboo(Looks.Bamboo, at(.50f, 1.52f), at(.06f, 1.66f), .010f); }
    /// <summary>Where something can hang on it, above the place in which Tokuji sits.</summary>
    internal static Vector3 Peg => BathYard.On(Pole(.86f).X, Pole(.86f).Y, 1.22f);
    /// <summary>Whether the pool has guests: in the evening, and not in the night in which she asks for cold water.</summary>
    public static bool Here(ProjectGame w) => w.Hour is > 15 and < 21.5f && !ColdWater.Night(w);
    /// <summary>Where the words of one of them come from.</summary>
    public static Vector3 Mouth(string id) { var (at, _) = Place(Seats.First(s => s.Id == id)); return BathYard.On(at.X, at.Y, BathYard.Level + .30f); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (ColdWater.Night(w)) return; Yasu(canvas, w); bool first = w.Hour is > 11.75f and <= 15; if (!Here(w) && !first) return; var pool = BathYard.On(BathYard.Pool.X, BathYard.Pool.Y, BathYard.Level); float far = Vector3.Distance(canvas.Eye, pool); if (far > 70) return;
        float sway = .04f * Sin(canvas.Time * 1.2f), glow = Homestead.Glow(canvas), strong = Math.Clamp(glow * 1.6f, .30f, 1); Paper.Draw(canvas, Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(Hangs), RenderPass.Color, true, 0, glow * .45f);
        canvas.Lights.Add(LocalLight.Point(Hangs - new Vector3(0, .02f, 0), new Vector3(1, .56f, .25f) * .070f * strong * (1 + .05f * Sin(canvas.Time * 7.1f) + .03f * Sin(canvas.Time * 17)), 6, false) with { Scatter = .14f, Falloff = 1.2f });
        // They stop when one comes close, and it takes them a while to begin again. What they say, and when, is in Sounds/Pool.cs, so that one hears what the lips say.
        float t = canvas.Time; bool alone = Tale.Parting.Abroad(w), hush = w.Pool.Hush, stares = Tale.Evening.Stares(w);
        foreach (var s in Seats)
        {
            if (first && s.Id != "roku") continue; // He has shovelled since the morning, and from noon on he has the pool for himself.
            if (s.Id == "tokuji" && alone) continue; // He is still on the road, or he never arrived, and nobody sits in his place.
            var (at, to) = Place(s); var feet = BathYard.On(at.X, at.Y, BathYard.Level + .012f * Sin(t * .9f + s.Edge * 5) * .3f); var way = new Vector3(to.X, 0, to.Y); Vector3? look = null; string? says = null; float since = 0, nod = 0;
            if (s.Id is "toyo" or "tokuji")
            {
                var (there, _) = Place(Seats.First(o => o.Id == (s.Id == "toyo" ? "tokuji" : "toyo"))); look = BathYard.On(there.X, there.Y, BathYard.Level + .30f);
                if (w.Pool.Says is { } now && now.Id == s.Id) (says, since) = (now.Text, now.Since); else if (Sin(t * 1.7f) > .6f) nod = .10f * Sin(t * 6);
                // Whoever has nothing to say looks at the water between his knees, a little away from you.
                if (hush) { var away = feet - canvas.Eye; away.Y = 0; away = Vector3.Normalize(away); if (Vector3.Dot(away, way) < .2f) away = Vector3.Normalize(way * 1.2f + away * .4f); look = feet + away * .9f + new Vector3(0, -.05f, 0); (says, nod) = (null, 0); }
            }
            else if (s.Id == "dokai" && hush) look = feet + way * 1.5f;
            // One of them speaks to whoever sits in the water with them. After one of the answers nobody sleeps.
            if ((Tale.Evening.Lips(w, s.Id) ?? Tale.Remains.Lips(w, s.Id)) is { } lips) { (says, since) = lips; if (s.Id == "toyo") look = canvas.Eye; } if (stares) (look, nod) = (canvas.Eye, 0);
            Folk.People.Draw(canvas, new(s.Id, feet, way, look, s.Id == "toyo", says, since, Still: hush ? .7f : 0, Asleep: !stares && s.Id is "roku" or "kanbei" or "dokai", Nod: nod, Bathes: true));
        }
    }

    /// <summary>Where he stands: before the door of the stove, under the roof.</summary>
    public static Vector3 Stoker => BathYard.On(BathYard.Stove.X - .28f, BathYard.Stove.Y + 1.22f, .05f);
    public static bool Stokes(ProjectGame w) => w.Hour is > 5 and < 22.5f && !ColdWater.Night(w);
    private static void Yasu(Canvas canvas, ProjectGame w)
    {
        if (!Stokes(w)) return; var feet = Stoker; if (!canvas.Sees(feet, 2, 90)) return; var fire = BathYard.Fire; var way = fire - feet; way.Y = 0; way = Vector3.Normalize(way);
        // He looks into the fire. Every now and then he looks over to one towel, and then for a while he does not.
        float t = canvas.Time % 13.7f, far = Vector3.Distance(canvas.Eye, feet); var look = far < 3.6f && t is < 8 or > 11 ? canvas.Eye : t is > 8.4f and < 10.8f ? BathYard.Steams(BathYard.Frozen) : fire;
        var (says, since) = Neighbours.Says(w, "yasu"); Folk.People.Draw(canvas, new("yasu", feet, way, says != null ? canvas.Eye : look, Says: says, Since: since, Bow: far < 3.6f ? .03f : .13f));
    }
}
