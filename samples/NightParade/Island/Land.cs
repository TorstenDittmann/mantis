using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>Draws the island: the ground, close and far, the sea, the woods, and in grey whatever is built on it.</summary>
internal sealed class Land
{
    private const float Close = 200;
    private static readonly PbrMaterial Plain = new(Vector4.One, 0, .85f);
    private readonly Terrain _near = new(Ground.Corner, 1, 260), _far = new(Low, 8, 220);
    private readonly TerrainGeometry _farShape;
    private readonly Woods _woods;
    private readonly Mesh _box = Solid.Box(new(1)).With(Plain);
    private readonly DetailStream _details = new() { Loads = Math.Clamp(Environment.ProcessorCount - 2, 1, 4) };
    private readonly Waters _water = new();
    private readonly Batch[] _grey;
    private readonly Dictionary<string, Batch> _places = [];
    private Vector3 _was = new(1e6f);

    public Land()
    {
        _woods = new(_near, Assets.Load(typeof(ProjectGame).Assembly), Season);
        _farShape = new(_far, Tint) { ShadowError = 1, Shading = _woods.Beyond };
        static Matrix4x4 Box(Vector3 size, Vector3 at, float turn = 0) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
        _grey =
        [
            // The den: a black mouth between two rocks, whose roof is in Great/Campfire.cs. What stands in the camp is in Hounds/Finds.cs.
            new(_box, [
                new(Box(new(6, 4.5f, .5f), Ground.On(Valley.Cave, 2) + new Vector3(0, 0, -.9f)), new(.01f, .01f, .012f, 1))
            ]) { StaticTransforms = true }
        ];
    }

    /// <summary>Call it last, because water lets one see what is behind it.</summary>
    public void Pour(Canvas canvas, ProjectGame w) 
    {
        _water.Append(canvas.Scene, w.Tick, canvas.Blend, Coast.Mine.Of(w).Aboard || Coast.Bay.Off(canvas.Eye.X, canvas.Eye.Z) < 60 && canvas.Eye.Z < 860 ? Coast.Tides.Swell(canvas.Eye) : null, sea => { Coast.Skiff.Of(w).Pour(canvas, sea); Coast.Mine.Of(w).Pour(canvas, sea); }, rings => { if (Coast.Mine.Of(w).Aboard) Coast.Mine.Of(w).Wakes(rings); else Hounds.Shoal.Stir(w, rings); }, Coast.Tides.Level(w));
        Lagoon.Pour(canvas, w.Tick, Coast.Ferry.Of(w), look => Blade.SwimShape.Below(w, look)); Blade.Marsh.Pour(canvas, w.Tick); Yokai.WetPool.Pour(canvas, w); Hounds.Whale.Over(w, canvas);
    }

    private Task? _learns;
    /// <summary>One square of the close land for each picture, the nearest first. Its heights take ten milliseconds to find out, so that happens beside the game.</summary>
    private void Come(Vector2 at)
    {
        const int Side = TerrainTile.Size; var ahead = new List<(float Far, TerrainTile Tile)>();
        for (int z = (int)MathF.Floor((at.Y - Close) / Side); z <= (int)MathF.Floor((at.Y + Close) / Side); z++) for (int x = (int)MathF.Floor((at.X - Close) / Side); x <= (int)MathF.Floor((at.X + Close) / Side); x++)
        {
            var gap = Vector2.Max(Vector2.Max(new Vector2(x, z) * Side - at, at - new Vector2(x + 1, z + 1) * Side), default);
            if (gap.Length() < Close - .01f && new TerrainTile(x, z) is var tile && !_near.Contains(tile)) ahead.Add((gap.Length(), tile));
        }
        ahead.Sort((a, b) => a.Far.CompareTo(b.Far));
        foreach (var (_, tile) in ahead) if (_near.Count < _near.Capacity && Ground.Known(tile.X, tile.Z)) { _near.Load(tile); break; }
        if (_learns is { IsCompleted: false }) return;
        var next = ahead.Where(a => !Ground.Known(a.Tile.X, a.Tile.Z)).Take(6).Select(a => a.Tile).ToArray(); if (next.Length > 0) _learns = Backstage.Run(() => { foreach (var tile in next) Ground.Learn(tile.X, tile.Z); });
    }

    /// <summary>The far land lies a little lower, so that it never comes through the close one.</summary>
    private static float Low(float x, float z)
    {
        float h = Woods.Heights.At(x, z);
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(-8, 0), (8, 0), (0, -8), (0, 8)]) h = MathF.Min(h, Woods.Heights.At(x + a, z + b));
        // A slot that is narrower than a step of this land would be covered by it.
        if (Hounds.Slot.Under(x, z) is { } floor) h = MathF.Min(h, floor);
        return h - (Exact.Far(new(x, 0, z), Exact.Flat(Pass.Roots.Middle)) < 14 ? 3 : 1); // The grave in the hall of roots is deeper than that.
    }

    private static readonly Vector3[] Grass = [new(.23f, .15f, .08f), new(.07f, .15f, .05f), new(.17f, .2f, .1f), new(.27f, .29f, .325f), new(.058f, .062f, .046f)], Leaves = [new(.42f, .09f, .02f), new(.05f, .13f, .035f), new(.55f, .34f, .38f), new(.42f, .46f, .5f), new(.09f, .1f, .1f)];

    private static readonly Vector3[] Summer = [default, Vector3.One, default, default, default];
    /// <summary>The colour of a season at a point. The regions flow into each other where they meet.</summary>
    private static Vector3 Of(Vector3[] colors, Vector3 p)
    {
        float wave = (SeededNoise.Value(new Vector2(p.X / 40, p.Z / 40), 33) - .5f) * 80;
        float east = Math.Clamp((p.X - Isle.Middle.X + wave) / 120 + .5f, 0, 1), north = Math.Clamp((-Pass.Tunnel.South_(p) + wave) / 120 + .5f, 0, 1), dark = Math.Clamp(MathF.Max((430 - Far(p, Isle.Middle) + wave * .9f) / 110, (170 - Far(p, Isle.Foot) + wave * .5f) / 60), 0, 1);
        return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(colors[2], colors[1], east), Vector3.Lerp(colors[3], colors[0], east), north), colors[4], dark);
    }

    private static Vector4 Tint(Vector3 p, Vector3 n)
    {
        float road = Math.Clamp((Ahead.Off(p.X, p.Z) - .3f) / 1.6f, 0, 1), speck = SeededNoise.Value(new Vector2(p.X * .8f, p.Z * .8f), 9);
        var c = Coast.Bay.Grown(p, n, Of(Grass, p), Of(Summer, p).X); float rains = Of(Summer, p).X;
        // Whole hillsides differ: heath here, sedge there. High up the wind dries it, and near the water it stays dark and green.
        float hill = SeededNoise.Value(new Vector2(p.X / 130, p.Z / 130), 217), high = Math.Clamp((p.Y - Isle.Sea - 22) / 45, 0, 1), damp = Math.Clamp((14 - p.Y + Isle.Sea) / 9, 0, 1); var straw = new Vector3(1.35f, 1.12f, .72f) * (.35f * c.X + .55f * c.Y + .10f * c.Z);
        if (c.Z < .2f) { c = Vector3.Lerp(c, straw, Math.Clamp(.60f * (hill - .42f) + .35f * high, 0, .5f) * (1 - .55f * rains)); c = Vector3.Lerp(c, c * new Vector3(.66f, .84f, .80f), damp * (1.1f - hill)); }
        // The rock of the dark mountain once ran like honey, and is as black as a burnt pot.
        float burnt = Math.Clamp((430 - Far(p, Isle.Middle)) / 110, 0, 1); c = Vector3.Lerp(new Vector3(.16f, .16f, .165f) * (Coast.Bay.Off(p.X, p.Z) < 120 ? .5f : 1 - .56f * burnt), c, Math.Clamp((n.Y - .62f) / .16f, 0, 1));
        // The shore: no line, but tongues of gravel and moss that reach to the water, and black wet stones below them.
        float up = p.Y - Isle.Sea, tongue = SeededNoise.Value(new Vector2(p.X / 11, p.Z / 11), 34), grit = SeededNoise.Value(new Vector2(p.X / 2.3f, p.Z / 2.3f), 35); float cliff = Coast.Bay.Off(p.X, p.Z) < 120 ? 1 - Coast.Bay.At(p.X, p.Z) : 0; var shore = Vector3.Lerp(new(.17f, .165f, .15f), new(.33f, .30f, .245f), .7f * tongue + .3f * grit) * (1 - .62f * cliff);
        c = Vector3.Lerp(shore, c, Math.Clamp((up - .3f - 2.1f * tongue - .5f * grit) / 1.1f, 0, 1)); c *= .42f + .58f * Math.Clamp((up - .15f - .35f * grit) / .5f, 0, 1);
        c = Vector3.Lerp(new(.24f, .2f, .15f), c, road);
        c = Vector3.Lerp(c, new(.185f, .185f, .070f), .85f * Fields.Meadow(p.X, p.Z) * road);
        if (Fields.Taken(p.X, p.Z)) c = Vector3.Lerp(new(.15f, .17f, .06f), new Vector3(.40f, .31f, .155f) * (.75f + .5f * Fields.Kind(p.X, p.Z).Dice), Fields.In(p.X, p.Z));
        c = Vector3.Lerp(Strandways.Tinted(p, c), new(.060f, .064f, .062f), Chasm.In(p.X, p.Z));
        return new(c * (.8f + .4f * speck), 1);
    }

    /// <summary>The same colour for the ground close by. The last number says how much the season changes the floor of the cedar forest.</summary>
    private static Vector4 Season(Vector3 p, Vector3 n) { var c = Tint(p, n); return c with { W = 1 - Math.Clamp((90 - Valley.Near(p).Off) / 40, 0, 1) }; }

    public void Draw(Canvas canvas, ProjectGame w)
    {
        var scene = canvas.Scene; var eye = canvas.Eye;
        // After a jump everything close has to be there at once. While one walks, a little comes in every picture.
        bool jump = Vector3.Distance(eye, _was) > 60; if (_was.X > 1e5f) Woods.Heights.Begin(eye); _was = eye;
        // A picture for looking at waits for everything. In play the closest is there at once, and the far land shows until the rest has come.
        bool whole = w.Whole; var at = new Vector2(eye.X, eye.Z); if (jump && !whole) _near.Stream(at, 56);
        else if (_near.Stream(at, Close, whole ? int.MaxValue : 0) > 0) Come(at);
        Weight.Part("near land", scene); _far.Stream(new(Isle.Middle.X, Isle.Middle.Z), 1500, jump ? int.MaxValue : 1);
        int first = scene.Batches.Count; _farShape.AppendVisible(scene, 1280, 720); Weight.Part("far land", scene); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Layers = Shades.Soil };
        // Leaves move with the wind, and their motion is written where their depth is, so that nothing is drawn twice for it.
        scene.Wind ??= WindField.Steady(new(4.2f, 2.1f), .9f, canvas.Time, gustSize: 30);
        scene.Details ??= _details; scene.LodPixelError = 1.5f;
        _details.Wait = whole;
        _woods.Append(scene, 1280, 720, jump && !whole && !w.Hasty);
        if (Far(eye, Valley.Camp) < 420) scene.Batches.AddRange(_grey);
        // In the hall of roots there is no land above one.
        if (Pass.Roots.Under(eye)) { scene.Batches.RemoveRange(first, scene.Batches.Count - first); return; }
        Square.Draw(canvas); Wayside.Draw(w, canvas);

        foreach (var place in Isle.Places)
        {
            if (Far(place.At, eye) > 900) continue;
            if (!_places.TryGetValue(place.Id, out var batch))
            {
                static Instance Of(Block b) => new(Matrix4x4.CreateScale(b.Half * 2) * new Matrix4x4(-b.Front.Z, 0, b.Front.X, 0, 0, 1, 0, 0, b.Front.X, 0, b.Front.Z, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(b.Middle), b.Color);
                _places[place.Id] = batch = new(_box, [.. place.Plan.Blocks.Where(b => b.Color.W > 0).Select(Of)]) { StaticTransforms = true };
            }
            if (batch.Instances.Length > 0) scene.Batches.Add(batch);
        }
    }
}
