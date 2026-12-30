using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // The same seed supplies the verge plants and the forest, even though
    // their 100 m cells may be built hundreds of metres apart.
    static Random SectionSeed(int stage, int start) => new(142 + stage + (start + 100) * 117);

    static (int Tree, int Back, float Fern) DrawSpecies(Random random, int stage, int s, int side)
    {
        bool hood = stage >= 3;
        int kind = s % 2 != 0 || !RoadTree(stage, s, side) || !hood && s > 20 && s % 14 == 0 ? -1
            : hood && s % 6 == 0 ? 0 : Math.Min(2, random.Next(4));
        int back = s % 3 == 0 && (!hood || HoodGrove(s, side)) ? random.Next(3) : -1;
        return (kind, back, s % 2 == 0 ? random.NextSingle() : 0);
    }

    // Thin about one in seven background plants independently of the placement
    // random stream. The remaining meshes keep their positions and dimensions.
    // Never remove a roadside tree used by the collision solver.
    static bool KeepPlant(int station, int side, int layer)
    {
        uint bits = unchecked((uint)station * 2654435761u + (uint)(side + 1) * 1097u + (uint)layer * 7919u);
        bits = unchecked((bits ^ (bits >> 16)) * 0x7feb352du);
        return (bits ^ (bits >> 15)) % 7 != 0;
    }

    static float PatchTone(int s, int side)
        => .5f + .31f * Sin(.127f * s + side) + .19f * Sin(4.61f * s + 2.91f * side);

    static Vector4 PineTint(int stage, float patchTone) => stage switch
    {
        4 => Vector4.Lerp(new(.72f, .79f, .58f, 1), new(.994f, .993f, .67f, 1), patchTone),
        >= 3 => Vector4.Lerp(new(.652f, .828f, .782f, 1), new(.914f, 1.052f, 1.051f, 1), patchTone),
        _ => Vector4.Lerp(new(.79f, .9f, .98f, 1), new(1.19f, 1.13f, .81f, 1), patchTone)
    };

    // The footprint and pivot of each distant crown follow its scanned mesh.
    // Scaling the local card before the original placement keeps the base
    // fixed even on a cambered bend. Cache the fit once per species.
    readonly Dictionary<Mesh, Matrix4x4> pineFits = [];
    Matrix4x4 CardFit(Mesh mesh)
    {
        if (pineFits.TryGetValue(mesh, out var fit)) return fit;
        var lo = new Vector3(float.MaxValue);
        var hi = new Vector3(float.MinValue);
        foreach (var vertex in mesh.Vertices)
        {
            lo = Vector3.Min(lo, vertex.Position);
            hi = Vector3.Max(hi, vertex.Position);
        }
        float width = Max(hi.X - lo.X, hi.Z - lo.Z) / 10.42f;
        float height = (hi.Y - lo.Y) / 21;
        return pineFits[mesh] = CreateScale(width, height, width) * CreateTranslation(0, lo.Y + 1.8f * height, 0);
    }

    // Trees of a species share two immutable render states. Resolve the
    // groups at build time, keeping dictionary lookups out of the per-tree loop.
    sealed record PineMesh(SceneryGroup Main, SceneryGroup Outside);
    readonly Dictionary<Mesh, PineMesh> pineMeshes = [];
    PineMesh PineGroups(Mesh mesh)
    {
        if (pineMeshes.TryGetValue(mesh, out var groups)) return groups;
        var batch = new Batch(mesh, []) { StaticTransforms = true };
        return pineMeshes[mesh] = new(GroupFor(batch), GroupFor(batch with { Layers = 4 }));
    }

    sealed record PineSite(float Station, float MiddleAt, float CoarseAt, float CardAt,
        PineMesh Near, PineMesh Middle, PineMesh Coarse, Instance[] Model, Instance[] Card);

    // Far outside the shadow volume a whole cell uses one packed array.
    // Closer in, split by individual tree and change LOD at staggered distances.
    sealed record Stand(PineSite[] Sites, Instance[] Cards);
    Stand GrowStand(int start)
    {
        int stage = car.Stage;
        bool hood = stage >= 3;
        var random = SectionSeed(stage, start);
        List<PineSite> sites = [];
        Mesh[] near = [scans["fir-tall-2"], scans["fir-wide-1"], scans["fir-young-1"]];
        Mesh[] mid = [near[0], scans["fir-wide-2"], scans["fir-young-2"]];
        Mesh[] low = [scans["fir-tall-3"], scans["fir-wide-3"], scans["fir-young-3"], scans["fir-bare-3"]];
        for (int s = start; s < start + 100; s++)
        for (int side = -1; side <= 1; side += 2)
        {
            float k = .65f + random.NextSingle() * .62f;
            var (tree, back, _) = DrawSpecies(random, stage, s, side);
            if (tree < 0 && back < 0) continue;
            float d = Tree(s, side, stage);
            Vector4 tint = PineTint(stage, PatchTone(s, side));
            if (tree >= 0) Plant(tree, true, d, -.55f, k * (hood ? 1.05f : 1.45f), k, s, tint);
            if (back < 0) continue;
            if (!hood || s % 2 == 0 && KeepPlant(s, side, 7))
                Plant(Math.Abs(s / 3) % 2, false, d + 6 + 4 * Sin(.47f * s), -.73f, k * 1.52f, k * 1.18f,
                    s * .73f, tint * new Vector4(.78f, .83f, .79f, 1));
            if (!hood || KeepPlant(s, side, 8))
                Plant(back == 2 ? 3 : back, false, d + 22, -2, k * 2.1f, k * 1.25f, -s, tint);

            void Plant(int kind, bool front, float offset, float depth, float w, float h, float yaw, Vector4 color)
            {
                float x = side * offset;
                Vector3 root = At(s, x, Rise(s, x) + depth);
                var model = MapPose(CreateScale(w, h, w) * CreateRotationY(yaw) * CreateTranslation(root));
                var full = front ? near[kind] : low[kind];
                // Stable variations depend on placement, never camera motion or frame rate.
                float f = .5f + .5f * Sin(s * 17.13f + x * 3.31f);
                sites.Add(new(s, 34 + 12 * f, 77 + 24 * f, (front ? 272 : 206) + 44 * f,
                    PineGroups(full), PineGroups(front ? mid[kind] : full), PineGroups(low[kind]), [new(model, color)],
                    [new(CardFit(full) * model, color)]));
            }
        }
        return new([.. sites], [.. sites.Select(t => t.Card[0])]);
    }

    void DrawStand(Stand stand, int start, float station, float behind, float detail,
        SceneryGroup horizon, SceneryGroup transitions, bool probe)
    {
        float gap = start - station;
        if (gap < -behind - 100 || stand.Sites.Length == 0) return;
        if (gap >= 316 * detail)
        {
            IncludeScenery(horizon, stand.Cards);
            return;
        }
        float cell = Round(station / LightSpacing) * LightSpacing;
        foreach (var tree in stand.Sites)
        {
            float distance = tree.Station - station;
            if (distance < -behind) continue;
            float range = Abs(distance) / detail;
            if (range >= tree.CardAt)
            {
                IncludeScenery(transitions, tree.Card);
                continue;
            }
            var mesh = range < tree.MiddleAt ? tree.Near : range < tree.CoarseAt ? tree.Middle : tree.Coarse;
            var group = probe && Abs(tree.Station - cell) > 76 ? mesh.Outside : mesh.Main;
            IncludeScenery(group, tree.Model);
        }
    }
}
