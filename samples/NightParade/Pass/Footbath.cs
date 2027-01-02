using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// Where the hot water runs along the street somebody has laid a plank beside it. In the evening Goro and Tami, who have shovelled snow all day, sit there with their feet in the channel.
/// When it is over with the guest at the gate the plank belongs to Isaku, and if Koyuki still has somebody who sang for her she sits beside him.
/// </summary>
internal static class Footbath
{
    private const float High = .30f, Deep = .09f; private static readonly Vector2 Middle = new(4.1f, -5.83f);
    private static Vector3 Water(float x) => BathYard.On(Middle.X + x, Middle.Y + -.07f * x, BathYard.Level - .045f);
    private static readonly House Plank = new("yunomori-plank", (m, fine, _) =>
    {
        m.Timber(Looks.Hinoki, new(-1.25f, High - .035f, -.44f), new(1.25f, High - .035f, -.44f), .36f, .07f, Vector3.UnitZ, new(1.05f, .86f, .62f), .006f); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * .88f, .06f, -.68f), new(s * .88f, .06f, -.22f), .165f, .155f, default, new(.85f, .72f, .60f), .05f, 9);
        // What they took off, and what one drinks to it.
        foreach (float x in (float[])[-.78f, .22f]) for (int i = 0; i < 2; i++) Things.Put(fine, new(x + i * .12f, High, -.55f), PI + .1f * i, q => Things.Sandal(q, .24f)); m.Box(Looks.Smoked, new(.26f, .018f, .20f), new Vector3(0, High + .010f, -.44f), new(.55f, .20f, .14f), .005f);
        m.Turned(Looks.Celadon, new(-.04f, High + .02f, -.46f), [new(0, 0), new(.032f, .002f), new(.040f, .05f), new(.018f, .10f), new(.024f, .125f), new(0, .115f)], null, 12); m.Turned(Looks.Celadon, new(.07f, High + .02f, -.40f), [new(0, .004f), new(.020f, 0), new(.030f, .036f), new(.026f, .036f), new(0, .010f)], null, 10);
        // Boards against the snow behind them, and at one end a post for the lamp.
        m.Bamboo(Looks.Bamboo, new(1.42f, -.2f, -.60f), new(1.42f, 1.55f, -.60f), .026f, new(.8f, .7f, .5f)); m.Tube(Looks.Smoked, [new(1.42f, 1.50f, -.60f), new(1.36f, 1.56f, -.46f), new(1.36f, 1.50f, -.36f)], _ => .009f, null, 5);
    }, 1.8f) { Plain = 14 };
    public static IEnumerable<Action> Parts() { yield return () => { while (Plank.Ahead()) { } }; }
    public static void Solids(Plan plan) { plan.Box(Water(0) + new Vector3(0, -.4f, -.44f), new(2.5f, High + .4f, .40f), 0, default); }

    private static bool Over(ProjectGame w) => w.Fact("hunt.water") is "killed" or "bound" or "settled";
    public static bool Here(ProjectGame w) => w.Hour is > 16.2f && w.Hour < (Over(w) ? 21.2f : 17.5f) && !ColdWater.Night(w) && !Tale.Quiet.Here(w);
    /// <summary>Whether the old man sits here and not in the yard, and whether the child is with him.</summary>
    public static bool Isaku(ProjectGame w) => Over(w) && Here(w); public static bool Koyuki(ProjectGame w) => Isaku(w) && w.Fact("hunt.water") != "killed";
    /// <summary>The top of the plank.</summary>
    internal static Vector3 Top => Water(0) + new Vector3(0, High, -.44f);
    internal static Vector3 Feet(float x, float tall) => Water(x) + new Vector3(0, MathF.Max(-Deep, High + .085f - Hip * tall), 0);
    private const float Hip = .47f;
    public static Vector3 Old => Feet(-.55f, 1.08f); public static Vector3 Child => Feet(.45f, .73f);

    /// <summary>They sit on the plank with their knees before them. The feet go back and forth a little in the water, one after the other.</summary>
    public static Action<Stance> Sits(float time, float quick) => s =>
    {
        float hip = s.At("hips").Y, l = Sin(time * quick), r = Sin(time * quick * .93f + 1.9f); s.Hips(new(0, Hip - hip, -.40f), 0, -.05f).Bend("spine", 0, .10f).Bend("chest", 0, .08f);
        s.Leg(true, new(.085f, .065f, .035f + .035f * l), new(.10f, .8f, 1), new(.12f, 0, 1)).Leg(false, new(-.085f, .065f, .035f + .035f * r), new(-.10f, .8f, 1), new(-.12f, 0, 1));
        s.Arm(true, new(.115f, Hip + .125f, -.12f), new(-.25f, -.15f, 1), new(0, -1, -.1f), .15f).Arm(false, new(-.115f, Hip + .125f, -.12f), new(.25f, -.15f, 1), new(0, -1, -.1f), .15f);
    };

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Water(0), 3, 120)) return; Plank.Draw(canvas, Matrix4x4.CreateTranslation(Water(0))); var hangs = Water(1.36f) + new Vector3(0, 1.34f, -.36f); bool lit = w.Hour is > 16.6f or < 6; Bathers.Paper.Draw(canvas, Matrix4x4.CreateRotationZ(.04f * Sin(canvas.Time * 1.3f)) * Matrix4x4.CreateTranslation(hangs), RenderPass.Color, true, 0, lit ? Homestead.Glow(canvas) * .45f : .06f);
        if (lit) canvas.Lights.Add(LocalLight.Point(hangs, new Vector3(1, .56f, .24f) * .15f * (1 + .04f * Sin(canvas.Time * 8.3f)), 5.5f, false) with { Scatter = .16f, Falloff = 1.3f }); if (!Here(w)) return;
        void One(string id, Vector3 feet, float quick, Vector3 looks, string? says = null, float since = 0, bool holds = false) { float far = Vector3.Distance(canvas.Eye, feet); bool sees = says != null || far < 5 && (canvas.Time + feet.X) % 11 < 5; People.Draw(canvas, new(id, feet, Vector3.UnitZ, sees ? canvas.Eye : looks, Says: says, Since: since, Barefoot: true, Stance: Sits(canvas.Time, quick), Idles: false)); }
        if (!Over(w)) { One("goro", Feet(-.55f, 1.09f), .8f, Water(.4f) + new Vector3(0, .95f, .1f)); One("tami", Feet(.52f, 1.0f), 1.3f, Water(.3f) + new Vector3(0, .1f, .25f)); return; }
        var (asks, a) = Neighbours.Says(w, "isaku"); var (tells, b) = Neighbours.Says(w, "koyuki"); One("isaku", Old, .5f, Koyuki(w) ? Child + new Vector3(0, .75f, 0) : Water(.45f) + new Vector3(0, .4f, 0), asks, a); if (Koyuki(w)) One("koyuki", Child, 2.4f, Child + new Vector3(0, .1f, .3f), tells, b);
    }
}
