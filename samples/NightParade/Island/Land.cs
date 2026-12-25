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
    private readonly DetailStream _details = new();
    private readonly Waters _water = new();
    private readonly Batch[] _grey;
    private readonly Dictionary<string, Batch> _places = [];
    private Vector3 _was = new(1e6f);

    public Land()
    {
        _woods = new(_near, Assets.Load(typeof(ProjectGame).Assembly), Season);
        _farShape = new(_far, Tint) { Shading = _woods.Beyond };
        static Matrix4x4 Box(Vector3 size, Vector3 at, float turn = 0) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
        _grey =
        [
            // The den: a black mouth between two rocks. What stands in the camp is in Hounds/Finds.cs.
            new(_box, [
                new(Box(new(6, 4.5f, .5f), Ground.On(Valley.Cave, 2) + new Vector3(0, 0, -.9f)), new(.01f, .01f, .012f, 1))
            ]) { StaticTransforms = true },
            // Three slabs that have slid against each other carry the roof.
            new(_woods.Slab, [new(Box(new(5.6f, 1.25f, 2.6f), Ground.On(Valley.Cave, 5.0f) + new Vector3(-.4f, 0, .3f), .10f), Vector4.One), new(Box(new(4.4f, 1.5f, 2.4f), Ground.On(Valley.Cave, 6.1f) + new Vector3(1.6f, 0, -.8f), -.32f), new(.92f, .92f, .92f, 1)), new(Box(new(3.6f, 1.1f, 2), Ground.On(Valley.Cave, 6.3f) + new Vector3(-3, 0, -.9f), .5f), new(.85f, .85f, .85f, 1))]) { StaticTransforms = true }
        ];
    }

    /// <summary>Call it last, because water lets one see what is behind it.</summary>
    public void Pour(Canvas canvas, ProjectGame w) => _water.Append(canvas.Scene, w.Tick, canvas.Blend);

    /// <summary>The far land lies a little lower, so that it never comes through the close one.</summary>
    private static float Low(float x, float z)
    {
        float h = Woods.Heights.At(x, z);
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(-8, 0), (8, 0), (0, -8), (0, 8)]) h = MathF.Min(h, Woods.Heights.At(x + a, z + b));
        return h - 1;
    }

    private static readonly Vector3[] Grass = [new(.23f, .15f, .08f), new(.07f, .15f, .05f), new(.17f, .2f, .1f), new(.44f, .47f, .52f), new(.062f, .060f, .064f)], Leaves = [new(.42f, .09f, .02f), new(.05f, .13f, .035f), new(.55f, .34f, .38f), new(.42f, .46f, .5f), new(.09f, .1f, .1f)];

    /// <summary>The colour of a season at a point. The regions flow into each other where they meet.</summary>
    private static Vector3 Of(Vector3[] colors, Vector3 p)
    {
        float wave = (SeededNoise.Value(new Vector2(p.X / 40, p.Z / 40), 33) - .5f) * 80;
        float east = Math.Clamp((p.X - Isle.Middle.X + wave) / 120 + .5f, 0, 1), north = Math.Clamp((Isle.Middle.Z - p.Z + wave) / 120 + .5f, 0, 1), dark = Math.Clamp((430 - Far(p, Isle.Middle) + wave * .9f) / 110, 0, 1);
        return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(colors[2], colors[1], east), Vector3.Lerp(colors[3], colors[0], east), north), colors[4], dark);
    }

    private static Vector4 Tint(Vector3 p, Vector3 n)
    {
        float road = Math.Clamp((Ahead.Off(p.X, p.Z) - .3f) / 1.6f, 0, 1), speck = SeededNoise.Value(new Vector2(p.X * .8f, p.Z * .8f), 9);
        var c = Of(Grass, p);
        c = Vector3.Lerp(new(.16f, .16f, .165f), c, Math.Clamp((n.Y - .62f) / .16f, 0, 1));
        c = Vector3.Lerp(new(.36f, .33f, .27f), c, Math.Clamp((p.Y - Isle.Sea - 1.2f) / 1.4f, 0, 1));
        c = Vector3.Lerp(new(.24f, .2f, .15f), c, road);
        c = Vector3.Lerp(c, new(.185f, .185f, .070f), .85f * Fields.Meadow(p.X, p.Z) * road);
        if (Fields.Taken(p.X, p.Z)) c = Vector3.Lerp(new(.15f, .17f, .06f), new Vector3(.40f, .31f, .155f) * (.75f + .5f * Fields.Kind(p.X, p.Z).Dice), Fields.In(p.X, p.Z));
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
        bool whole = canvas.Blend == 1; var at = new Vector2(eye.X, eye.Z); if (jump && !whole) _near.Stream(at, 56);
        else _near.Stream(at, Close, whole ? int.MaxValue : 1);
        _far.Stream(new(Isle.Middle.X, Isle.Middle.Z), 1500, jump ? int.MaxValue : 1);
        _farShape.AppendVisible(scene, 1280, 720);
        // Leaves move with the wind, and their motion is written where their depth is, so that nothing is drawn twice for it.
        scene.Wind ??= WindField.Steady(new(3, 1.5f), .7f, canvas.Time);
        scene.Details ??= _details; scene.LodPixelError = 1.5f;
        _details.Wait = whole;
        _woods.Append(scene, 1280, 720, jump && !whole);
        if (Far(eye, Valley.Camp) < 420) scene.Batches.AddRange(_grey);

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
