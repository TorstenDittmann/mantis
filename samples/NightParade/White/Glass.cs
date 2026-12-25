using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// The mirror of Sen. All mirrors of the village show their backs, with cranes and tortoises for a long life. This one can be turned round, and then somebody of ninety two looks out of it.
/// It is a round window in the back wall of her room: behind it kneels the old woman, just as far away as Sen kneels before it.
/// </summary>
internal static class Glass
{
    /// <summary>The bay of her house in which she sits, and how wide the metal is.</summary>
    public const int Bay = 1; private const float R = .195f, High = 1.345f, Wall = -1.66f, Before = -.72f, Kneels = .70f;
    private sealed class State { public bool Turned; public int Way, Left; }
    private const int Turns = 84; private static readonly ConditionalWeakTable<ProjectGame, State> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static State Of(ProjectGame w) => Games.GetValue(w, _ => new());
    private static Homestead Home => Tokowa.Village[0].At; private static Townhouse House => Tokowa.Village[0].House; private static float X => -House.X + (Bay + .5f) * Townhouse.Ken;
    private static Vector3 In(float x, float y, float z) => Home.On(X + x, y, House.Z + z);
    /// <summary>After the hunt nobody turns anything to the wall any more.</summary>
    private static bool Over(ProjectGame w) => w.Fact("hunt.roots") is not ("" or null);
    public static bool Shows(ProjectGame w) => Over(w) || Of(w).Way >= Turns;

    public static Vector3 Mouth => In(0, Townhouse.Raised + .85f, Before);
    /// <summary>Who has seen it does not have to look at it for ever. When everybody has gone away, Sen turns it back.</summary>
    public static void Tick(ProjectGame w)
    {
        var s = Of(w); if (Over(w)) return; if (s.Turned && s.Way < Turns) { s.Way++; if (s.Way == Turns) w.Facts["tokowa.saw"] = "1"; } else if (!s.Turned && s.Way > 0) s.Way--;
        if (!s.Turned || s.Way < Turns) return; if (Exact.Far(w.Hunter.Feet, Mouth) < 7) s.Left = 0; else if (++s.Left > 240) { (s.Turned, s.Left) = (false, 0); w.Cue("wood", In(0, High, Wall), .25f); }
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var s = Of(w); if (Over(w) || s.Way is > 0 and < Turns) yield break;
        yield return new("tokowa.mirror", In(0, High, Wall + .1f), s.Turned ? "Turn the mirror to the wall" : "Turn the mirror round", x => { var now = Of(x); now.Turned = !now.Turned; now.Left = 0; x.Cue("wood", In(0, High, Wall), .35f); }) { Reach = 3.4f };
    }

    // ---------------------------------------------------------------- what it is made of

    /// <summary>The back of a mirror: a rim, a knob with a cord through it, shells of tortoises round it, and two cranes.</summary>
    public static void Back(Maker m, float r, int fine = 150)
    {
        static float Hex(Vector2 p) { p *= 7.2f; const float tall = 1.7320508f; static float Mod(float x, float y) => x - y * Floor(x / y); Vector2 a = new(Mod(p.X, 1) - .5f, Mod(p.Y, tall) - tall / 2), b = new(Mod(p.X - .5f, 1) - .5f, Mod(p.Y - tall / 2, tall) - tall / 2), g = a.LengthSquared() < b.LengthSquared() ? a : b; return .5f - Max(Abs(g.X), Abs(g.X) * .5f + Abs(g.Y) * .8660254f); }
        // A crane as brushstrokes: neck, body, wing and legs, in the measure of the disc.
        static float Crane(Vector2 p) { static float Line(Vector2 p, Vector2 a, Vector2 b, float r0, float r1) { float t = Math.Clamp(Vector2.Dot(p - a, b - a) / Vector2.DistanceSquared(a, b), 0, 1); return Vector2.Distance(p, Vector2.Lerp(a, b, t)) - float.Lerp(r0, r1, t); } float d = Line(p, new(.02f, .0f), new(.20f, .05f), .055f, .02f); d = Min(d, Line(p, new(.0f, .02f), new(-.08f, .15f), .03f, .013f)); d = Min(d, Line(p, new(-.08f, .15f), new(-.17f, .19f), .015f, .006f)); d = Min(d, Line(p, new(.06f, .03f), new(.16f, .24f), .045f, .008f)); d = Min(d, Line(p, new(.03f, .03f), new(.02f, .22f), .035f, .006f)); d = Min(d, Line(p, new(.18f, .04f), new(.34f, -.02f), .009f, .005f)); return d; }
        float High_(Vector2 p) { float q = p.Length(); float rim = Smooth(.86f, .90f, q) * .030f, ring = .010f * Exp(-Pow((q - .60f) / .018f, 2)), knob = q < .16f ? .075f * Sqrt(1 - Pow(q / .16f, 2)) : 0, shell = q is > .62f and < .86f ? .008f * Smooth(.10f, .04f, Hex(p)) : 0; float bird = q < .60f ? .016f * Smooth(.012f, -.012f, Min(Crane(p - new Vector2(-.16f, .20f)), Crane(new Vector2(-p.X, -p.Y) - new Vector2(-.16f, .20f)))) : 0; return rim + ring + knob + shell + bird; }
        m.Sheet(Yard.Bronze, (u, v) => { float a = u * Tau; var p = new Vector2(Cos(a), Sin(a)) * v; return new(p.X * r, p.Y * r, High_(p) * r); }, fine, fine * 2 / 5, Vector3.UnitZ, (u, v) => new(Cos(u * Tau) * v * r, Sin(u * Tau) * v * r), (u, v) => { var p = new Vector2(Cos(u * Tau), Sin(u * Tau)) * v; float h = High_(p); return new(Vector3.Lerp(new(.42f, .55f, .46f), new(1.35f, 1.22f, 1.0f), Smooth(.001f, .014f, h)) * (.85f + .2f * Maker.Wave(p.X * 6, p.Y * 6, 1310)), 1); });
        m.Turned(Yard.Bronze, default, [new(r * .985f, -.006f), new(r, -.004f), new(r, .026f * r), new(r * .985f, .030f * r)], null, 60, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.Cord(Looks.Dyed, .0035f, new Vector3(-r * .16f, 0, .03f * r), new Vector3(-r * .22f, -r * .3f, .035f * r), new Vector3(-r * .14f, -r * .62f, .04f * r)); m.Cord(Looks.Dyed, .0035f, new Vector3(r * .16f, 0, .03f * r), new Vector3(r * .16f, -r * .34f, .035f * r), new Vector3(r * .20f, -r * .70f, .04f * r));
    }
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>What stands in the open bay: mats, a wall of clay with a round hole in it, the frame of black lacquer, and behind the hole the room that is not there.</summary>
    public static void Room(Townhouse h, Maker m, Maker fine)
    {
        const float half = Townhouse.Ken / 2, y = Townhouse.Raised + .03f, top = Townhouse.First - .1f; float x0 = -h.X + (Bay + .5f) * Townhouse.Ken; var was = (m.At, fine.At); m.At = fine.At = Matrix4x4.CreateTranslation(x0, 0, h.Z);
        m.Box(Looks.Tatami, new(half * 2 - .16f, .035f, 1.52f), new Vector3(0, y - .010f, -.86f), null, .004f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Indigo, new(s * (half - .13f), y + .009f, -1.60f), new(s * (half - .13f), y + .009f, -.12f), .05f, .003f, Vector3.UnitX, new(.6f, .6f, .6f), 0);
        // The wall, and the hole in it.
        bool Hole(float u, float v) { float px = (u - .5f) * (half * 2 - .1f), py = float.Lerp(y - .02f, top, v) - High; return px * px + py * py < Pow(R + .050f, 2); }
        m.Sheet(Looks.Room, (u, v) => { float px = (u - .5f) * (half * 2 - .1f), py = float.Lerp(y - .02f, top, v); return new(px, py, Wall + .004f * Maker.Wave(px * 2, py * 2, 1311)); }, 110, 130, Vector3.UnitZ, (u, v) => new(u * half * 2, v * (top - y)), (u, v) => new(Vector3.One * (.92f - .25f * v), 1), null, Hole);
        m.Timber(Looks.Smoked, new(-half + .05f, y + .02f, Wall + .02f), new(half - .05f, y + .02f, Wall + .02f), .05f, .05f, Vector3.UnitZ, null, .001f); m.Timber(Looks.Smoked, new(-half + .05f, top, Wall + .03f), new(half - .05f, top, Wall + .03f), .07f, .10f, Vector3.UnitZ, null, .001f);
        // A dish of black lacquer lies round the hole, and hides where the plaster ends.
        m.Sheet(Looks.Black, (u, v) => { float r = R + .009f + .085f * v; return new(Cos(u * Tau) * r, High + Sin(u * Tau) * r, Wall + .020f - .022f * v * v); }, 120, 6, Vector3.UnitZ, (u, v) => new(u * 1.4f, v * .1f), (_, _) => new(.9f, .7f, .6f, 1));
        // Short walls between the metal and the clay, so that nobody looks in from the side.
        m.Sheet(Looks.Black, (u, v) => new(Cos(u * Tau) * (R + .010f), High + Sin(u * Tau) * (R + .010f), Wall - .01f + .085f * v), 120, 1, Vector3.UnitZ, (u, v) => new(u, v * .1f), null, (u, _, _) => new(-Cos(u * Tau), -Sin(u * Tau), 0));
        // The frame stands on a small chest with two drawers.
        m.Box(Looks.Black, new(.56f, .30f, .26f), new Vector3(0, y + .16f, Wall + .15f), new(.9f, .7f, .6f), .008f); for (int k = 0; k < 2; k++) { fine.Box(Looks.Under, new(.49f, .105f, .008f), new Vector3(0, y + .095f + k * .13f, Wall + .284f), new(1.4f, 1.1f, .9f), .003f); fine.Turned(Yard.Bronze, new(0, y + .095f + k * .13f, Wall + .292f), [new(.018f, 0), new(.012f, .008f), new(0, .009f)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); }
        foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Black, [new(s * .10f, y + .31f, Wall + .07f), new(s * (R + .05f), y + .42f, Wall + .06f), new(s * (R + .045f), High - .05f, Wall + .045f), new(s * (R + .030f), High + .02f, Wall + .045f)], _ => .012f, new(.9f, .7f, .6f), 10, null, 0, true); fine.Turned(Yard.Bronze, new(s * (R + .030f), High + .03f, Wall + .045f), [new(.014f, -.012f), new(.017f, 0), new(.010f, .012f), new(0, .015f)], null, 14); }
        // A comb of boxwood lies there with its teeth down. It is not hers to use any more, and a cloth is folded over the powder.
        fine.Box(Looks.Comb, new(.105f, .008f, .042f), new Vector3(-.16f, y + .318f, Wall + .20f), new(.95f, .8f, .55f), .003f, .3f); fine.Box(Looks.Silk, new(.15f, .022f, .11f), new Vector3(.16f, y + .322f, Wall + .18f), null, .008f, -.12f);
        Put(m, new(.62f, y, -1.22f), .5f, Things.Lamp); Put(m, new(-.60f, y, -1.30f), 0, q => Chest(q, .42f, .52f, .34f)); Put(m, new(0, y, Before), 0, Seat);
        // The other room: as deep as this one, and dark. Only the lamp and the mat of the old woman can be seen in it.
        const float far = 2 * Wall - .15f; m.Flat(Looks.Tatami, new(-half, y, Wall - .02f), new(half * 2, 0, 0), new(0, 0, far - Wall), Vector3.UnitY, new(.5f, .48f, .45f)); m.Flat(Looks.Sooty, new(-half, y, far), new(half * 2, 0, 0), new(0, 2, 0), Vector3.UnitZ, new(.55f, .48f, .42f), 6, 6, .01f); foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Sooty, new(s * half, y, far), new(0, 0, Wall - far), new(0, 2, 0), new(-s, 0, 0), new(.5f, .44f, .38f)); Put(m, new(.62f, y, 2 * Wall + 1.22f), -.5f, Things.Lamp);
        (m.At, fine.At) = was;
    }

    private static readonly House Disc = new("tokowa-mirror", (m, _, _) => { Back(m, R, m.Coarse ? 60 : 150); m.Sheet(Yard.Mirror, (u, v) => new(Cos(u * Tau) * R * v, Sin(u * Tau) * R * v, -.006f), 60, 6, -Vector3.UnitZ, (u, v) => new(Cos(u * Tau) * v * .2f, Sin(u * Tau) * v * .2f)); }, .4f) { Plain = 5, Joined = float.PositiveInfinity },
        Ring = new("tokowa-mirror-ring", (m, _, _) => m.Sheet(Yard.Bronze, (u, v) => { float a = u * Tau, b = v * Tau; float r = R - .004f + .010f * Cos(b); return new(Cos(a) * r, Sin(a) * r, .008f * Sin(b)); }, 72, 12, Vector3.UnitZ, (u, v) => new(u, v * .06f), (_, _) => new(1.3f, 1.2f, 1, 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau) * Cos(v * Tau), Sin(u * Tau) * Cos(v * Tau), Sin(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }), .4f) { Joined = float.PositiveInfinity },
        Plug = new("tokowa-mirror-shut", (m, _, _) => m.Sheet(Looks.Room, (u, v) => new(Cos(u * Tau) * (R + .012f) * v, Sin(u * Tau) * (R + .012f) * v, 0), 40, 2, Vector3.UnitZ, (u, v) => new(Cos(u * Tau) * v * .2f, Sin(u * Tau) * v * .2f), (_, _) => new(.55f, .52f, .5f, 1)), .4f) { Joined = float.PositiveInfinity };
    /// <summary>The small ones that hang beside the other doors.</summary>
    public static readonly House Charm = new("tokowa-charm", (m, _, _) => Back(m, .105f, m.Coarse ? 60 : 105), .4f) { Plain = 5, Joined = float.PositiveInfinity };
    internal static House[] Pieces => [Disc, Ring, Plug, Charm];

    public static void Draw(Canvas canvas, ProjectGame w, bool lit, float glow)
    {
        if (!canvas.Sees(Mouth, 2.5f, 30)) return; var s = Of(w); bool over = Over(w), shows = Shows(w); float way = Smooth(0, 1, Math.Clamp((s.Way + (s.Way is > 0 and < Turns ? s.Turned ? canvas.Blend : -canvas.Blend : 0)) / Turns, 0, 1)); var (sin, cos) = MathF.SinCos(Home.Turn);
        Matrix4x4 On(float z, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateRotationY(Home.Turn) * Matrix4x4.CreateTranslation(In(0, High, z)); var ahead = new Vector3(sin, 0, cos);
        if (shows) Ring.Draw(canvas, On(Wall + .072f, 0), RenderPass.Color); else { Plug.Draw(canvas, On(Wall - .004f, 0)); Disc.Draw(canvas, On(Wall + .072f, PI * way), RenderPass.Color, moves: true); }
        // Sen herself. After the hunt the mirror and she agree.
        var eyes = In(0, High, Wall); var (says, since) = Neighbours.Says(w, "sen"); bool turned = s.Turned && s.Way > 10; var look = says != null ? canvas.Eye : Tokowa.Startled(w) ?? (turned ? In(.10f, Townhouse.Raised + .10f, Wall + .35f) : eyes + new Vector3(.18f, -.42f, 0)); Folk.People.Draw(canvas, new(over ? "aged/sen" : "sen", In(0, Townhouse.Raised + .055f, Before), -ahead, look, true, says, since, Years: .8f));
        float t = canvas.Time, flicker = 1 + .05f * Sin(t * 7.7f) + .04f * Sin(t * 19.1f), strong = lit ? Math.Clamp(glow * 1.6f, .30f, 1) : .55f;
        canvas.Lights.Add(LocalLight.Point(In(.62f, Townhouse.Raised + .52f, -1.16f), new Vector3(1, .58f, .26f) * .13f * strong * flicker, 4.5f, canvas.Eye.Y > 0 && lit) with { Scatter = .08f, Falloff = 1.3f });
        if (!shows) return;
        // She sits where whoever looks into the metal finds her face, from wherever they look, and that is not how a mirror works.
        var back = Matrix4x4.CreateRotationY(-Home.Turn); var eye = Vector3.Transform(canvas.Eye - In(0, High, Wall + .07f), back); float reach = .60f / Max(.3f, eye.Z); var face = new Vector3(Math.Clamp(-eye.X * reach, -.42f, .42f), Math.Clamp(-eye.Y * reach, -.40f, .16f), -.60f) + new Vector3(0, .02f * Sin(t * .7f), 0);
        Folk.People.Draw(canvas, new("aged", In(face.X, High + face.Y - Kneels, Wall + face.Z - .07f), ahead, canvas.Eye, true, Years: 1.0f, Nod: .02f * Sin(t * 1.9f)));
        canvas.Lights.Add(LocalLight.Point(In(face.X + .24f, High + face.Y + .12f, Wall - .16f), new Vector3(1, .66f, .38f) * .040f * (lit ? strong : 1.6f) * flicker, 1.5f, false) with { Scatter = 0, Falloff = 1.2f });
    }
}
