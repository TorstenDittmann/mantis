using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Homes;

/// <summary>What is built on each place. A place without a real plan stays empty in the game. With NIGHT_GREY=1 it shows a grey one from its kind, to see how much room it needs.</summary>
internal static class Plans
{
    /// <summary>The older ones, by the id of the place. A new one goes into its own file in Sites.</summary>
    private static readonly Dictionary<string, Action<Plan>> Real = new()
    {
        ["mill"] = p => { Farmhouse.Solids(p); Watermill.Solids(p); },
        ["momiji"] = p => { Momiji.Solids(p); Island.Square.Solids(p); Yokai.PaperHouse.Solids(p); },
        ["teahouse"] = Ruin.Solids,
        ["silk"] = Yokai.SilkHouse.Solids,
        ["lanterns"] = Seven.Solids,
        ["ridge"] = Ridge.Solids,
        ["wolves"] = Pass.Wolves.Solids,
        ["tunnel"] = Pass.Tunnel.Solids,
        ["hermit"] = Mountain.Hermit.Solids,
        ["foxgate"] = FoxGate.Solids,
        ["charcoal"] = Great.Charcoal.Solids,
        ["snowmen"] = Pass.Forty.Solids,
        ["gatehouse"] = Pass.ShutGate.Solids,
        ["bathhouse"] = Pass.Nobody.Solids,
        ["icefall"] = Pass.Harp.Solids,
        ["watch"] = Pass.Watch.Solids,
        ["yunomori"] = p => { Pass.Yunomori.Solids(p); Pass.Fishing.Solids(p); Boiler.Solids(p); SnowHouse.Solids(p); },
        ["amagaura"] = p => { Coast.Amagaura.Solids(p); Coast.DryStep.Solids(p); Coast.Wedded.Solids(p); Harbour.Solids(p); Menders.Solids(p); Island.Strandways.Solids(p); },
        ["reeds"] = Coast.Landings.Solids,
        ["tokowa"] = White.Tokowa.Solids,
        ["northshore"] = Island.Driftwood.Solids,
        ["fireflies"] = Blade.Truce.Solids,
        ["terraces"] = p => { Island.Terraces.Solids(p); Yokai.WetWoman.Solids(p); },
        ["bamboo"] = Island.Hushed.Solids,
        ["graves"] = Island.Graves.Solids,
    };

    private static readonly bool Greys = Environment.GetEnvironmentVariable("NIGHT_GREY") == "1";

    public static Plan Build(Place place)
    {
        var plan = new Plan(place);
        if (Real.TryGetValue(place.Id, out var build)) build(plan); else if (Sites.All.Of(place.Id)?.Solids is { } solids) solids(plan); else if (Greys) Grey(place, plan);
        return plan;
    }

    private static readonly Vector4 Wall = new(.42f, .41f, .39f, 1), Roof = new(.2f, .21f, .23f, 1), Wood = new(.3f, .27f, .24f, 1), Stone = new(.34f, .35f, .36f, 1), Red = new(.4f, .1f, .07f, 1);

    private static void Grey(Place place, Plan plan)
    {
        var random = new SeededRandom(place.Id.Length * 131 + (int)place.At.X * 7 + (int)place.At.Z);
        if (place.Kind is not ("town" or "village" or "great" or "hunt" or "view"))
            plan.Shift = Enumerable.Range(0, 24).Select(i => { var (s, c) = SinCos(i % 12 * Math.Tau / 12); return Scale(new Vector3(s, 0, c), i < 12 ? 6 : 13); }).MaxBy(q => MathF.Min(12, Isle.RoadOff(place.At.X + q.X, place.At.Z + q.Z)) - Length(q) * .1f);
        switch (place.Kind)
        {
            case "town" or "village":
                int rings = place.Kind == "town" ? 3 : 2;
                for (int ring = 0; ring < rings; ring++)
                    for (int i = 0, n = 6 + ring * 5; i < n; i++)
                    {
                        float at = (i + random.Range(-.16f, .16f)) * (float)Math.Tau / n;
                        var (s, c) = SinCos(at);
                        float far = 17 + ring * 15;
                        var foot = plan.On(s * far, 0, c * far);
                        if (Isle.RoadOff(foot.X, foot.Z) < 8) continue;
                        House(plan, foot, random.Range(6, 9), random.Range(5, 7), at);
                    }
                plan.Box(plan.On(0, 0, 0), new(1.6f, .8f, 1.6f), 0, Stone);
                Gate(plan, plan.On(0, 0, 9), 0);
                break;
            case "great":
                for (int i = 0; i < 4; i++) plan.Box(plan.On(0, 0, 0), new(34 - i * 7, .4f * (i + 1), 34 - i * 7), 0, Stone);
                for (int i = 0; i < 12; i++) { var (s, c) = SinCos(i * Math.Tau / 12); plan.Box(plan.On(s * 9, 0, c * 9), new(.7f, 9, .7f), 0, Wood); }
                plan.Box(plan.On(0, 9.4f, 0), new(26, 1.2f, 26), 0, Roof); plan.Box(plan.On(0, 10.6f, 0), new(17, 1.6f, 17), 0, Roof);
                Gate(plan, plan.On(0, 0, place.Radius - 6), 0);
                break;
            case "gates": for (int i = 0; i < 6; i++) Gate(plan, plan.On((i - 2.5f) * 2.6f, 0, 6), Quarter); Shrine(plan, plan.On(11, 0, 6), Quarter); break;
            case "shrine": Gate(plan, plan.On(0, 0, 8), 0); Shrine(plan, plan.On(0, 0, -5), 0); break;
            case "mill": House(plan, plan.On(11, 0, 0), 8, 6, 0); plan.Box(plan.On(5.6f, 0, 0), new(.8f, 3.6f, 3.6f), 0, Wood); plan.Box(plan.On(-6, 0, 9), new(3, .5f, 1.4f), .3f, Wood); break;
            case "hut": House(plan, plan.On(7, 0, 5), 7, 5.5f, .4f); plan.Box(plan.On(3, 0, 10), new(1.4f, 1, .9f), .2f, Wood); break;
            case "bridge": for (int i = 0; i < 7; i++) plan.Box(plan.On(0, 0, (i - 3) * 2), new(3, .3f + .25f * (3 - Math.Abs(i - 3)), 2), 0, Wood); break;
            case "bell": plan.Box(plan.On(6, 0, 4), new(4.4f, .4f, 4.4f), 0, Stone); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) plan.Box(plan.On(6 + x * 1.7f, 0, 4 + z * 1.7f), new(.3f, 4, .3f), 0, Wood); plan.Box(plan.On(6, 4, 4), new(5.4f, .8f, 5.4f), 0, Roof); plan.Box(plan.On(6, 1.9f, 4), new(1.2f, 1.7f, 1.2f), 0, Roof); break;
            case "field": for (int i = 0; i < 6; i++) plan.Box(plan.On(6 + i * 2, 0, 0), new(2, .4f * (i + 1), 16), 0, Stone); break;
            case "camp": plan.Box(plan.On(5, 0, 4), new(2.6f, .5f, 1.2f), .5f, Wood); plan.Box(plan.On(-5, 0, 5), new(1, .9f, 1), 1, Wood); break;
            case "stones": for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * Math.Tau / 9); plan.Box(plan.On(s * 8, 0, c * 8), new(.7f, 1.2f + random.Range(0, .8f), .7f), i, Stone); } break;
        }
    }

    private const float Quarter = (float)Math.PI / 2;

    /// <summary>A grey house with a raised floor, a step, and an open door toward its front.</summary>
    private static void House(Plan plan, Vector3 foot, float wide, float deep, float turn)
    {
        // Its front looks away from the angle, toward the middle of the place.
        var (s, c) = SinCos(turn);
        Vector3 front = new(-s, 0, -c), side = Right(front);
        Vector3 At(float x, float y, float z) => foot + Scale(side, x) + Scale(front, z) + new Vector3(0, y, 0);
        void Box(float x, float y, float z, float w, float h, float d, Vector4 color) => plan.Box(At(x, y, z), new(w, h, d), turn, color);
        Box(0, -.4f, 0, wide, .8f, deep, Wood); Box(0, -.3f, deep / 2 + .5f, 2.4f, .5f, 1, Stone);
        float x1 = wide / 2 - .1f, z1 = deep / 2 - .1f, w = (wide - 1.6f) / 2;
        Box(-x1, .4f, 0, .2f, 2.5f, deep, Wall); Box(x1, .4f, 0, .2f, 2.5f, deep, Wall); Box(0, .4f, -z1, wide, 2.5f, .2f, Wall);
        Box(-(w + 1.6f) / 2, .4f, z1, w, 2.5f, .2f, Wall); Box((w + 1.6f) / 2, .4f, z1, w, 2.5f, .2f, Wall);
        for (int i = 0; i < 4; i++) Box(0, 2.9f + i * .5f, 0, wide + 1.6f - i * .4f, .5f, (deep + 1.8f) * (1 - i * .24f), Roof);
    }

    private static void Gate(Plan plan, Vector3 foot, float turn)
    {
        var (s, c) = SinCos(turn); var side = Right(new(s, 0, c));
        foreach (int k in (int[])[-1, 1]) plan.Box(foot + Scale(side, 1.5f * k), new(.3f, 3.4f, .3f), turn, Red);
        plan.Box(foot + new Vector3(0, 3.4f, 0), new(4.6f, .3f, .4f), turn, Red); plan.Box(foot + new Vector3(0, 2.7f, 0), new(3.4f, .22f, .2f), turn, Red);
    }

    private static void Shrine(Plan plan, Vector3 foot, float turn)
    {
        plan.Box(foot, new(3.4f, .7f, 3), turn, Stone); plan.Box(foot + new Vector3(0, .7f, 0), new(2.4f, 2, 2), turn, Wood); plan.Box(foot + new Vector3(0, 2.7f, 0), new(3.8f, .6f, 3.6f), turn, Roof);
    }
}
