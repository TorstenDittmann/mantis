using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;

namespace Mantis.Rendering;

// Waterfalls that land in the water, and the water inside hulls.
public sealed partial class WaterGeometry
{
    // The water in a hull and the lid over it come before the sea, which the lid then keeps out.
    private const int HoldOrder = -26, LidOrder = -25, BoilOrder = -8, VeilOrder = -6;
    private static SurfaceShader? _veilShader, _boilShader, _lidShader;

    private readonly List<Fall> _falls = [];
    private readonly ConditionalWeakTable<FloodedHull, Hold> _holds = []; // Lets go of hulls that the game dropped.
    private ShaderMaterial? _veil, _boil, _hold, _lid;

    /// <summary>Whether waterfalls throw up spray and mist. Both are particles that sort with <see cref="Scene.SortTransparent"/>.</summary>
    public bool Spray { get; set; } = true;

    /// <summary>
    /// Draw the water inside a floating hull, and keep the sea around the hull out of it. Call it for each hull after
    /// <see cref="Append"/> and before <see cref="Scene.SortTransparent"/>. The inside of the boat must be modeled.
    /// </summary>
    /// <param name="scene">The scene to add to.</param>
    /// <param name="hull">A hull of the <see cref="Buoyancy"/>.</param>
    /// <param name="position">Position of its body as it is drawn, between two ticks.</param>
    /// <param name="orientation">Orientation of its body as it is drawn.</param>
    /// <param name="blend">Position between the previous tick (0) and the current one (1).</param>
    public void AppendHull(Scene scene, FloodedHull hull, Vector3 position, Quaternion orientation, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(hull);
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Water needs Scene.Lighting.");
        _hold ??= _river.With(_river.State with { Order = HoldOrder });
        _lid ??= (_lidShader ??= Load("lid")).CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
            new() { Blend = MaterialBlend.Mix, DepthWrite = true, Fog = false, Order = LidOrder });
        if (!_holds.TryGetValue(hull, out var hold)) _holds.Add(hull, hold = new(hull, _lid));
        var clock = new Vector4(0, 0, -1e6f, (float)(SecondsAt(blend) - lighting.EyeTime.W));
        var shading = Reuse(ref hold.Shown, Style(_hold, Sea, default, clock, null));
        hold.Append(scene, shading, position, orientation, blend);
    }

    private int AppendFalls(Scene scene, Vector3 eye, float blend, Vector4 crest, Vector4 map)
    {
        var falls = _water.FallList;
        while (_falls.Count < falls.Count) _falls.Add(new(falls[_falls.Count]));
        if (falls.Count == 0) return 0;
        double seconds = SecondsAt(blend);
        int triangles = 0;
        for (int i = 0; i < _falls.Count; i++)
        {
            var fall = _falls[i];
            _veil ??= Create(ref _veilShader, "veil", new() { Blend = MaterialBlend.Mix, DepthWrite = false, Order = VeilOrder });
            _boil ??= Create(ref _boilShader, "boil", new() { Blend = MaterialBlend.Mix, DepthWrite = false, Order = BoilOrder });
            var middle = .5f * (fall.Water.Left + fall.Water.Right);
            if (Vector3.Distance(middle, eye) > Distance) continue;
            var veil = Reuse(ref fall.ShownVeil, Style(_veil.With(_veil.Factors with { Translucency = new(.42f) }), Sea, default, crest, null));
            // On a river the foam lies flat at the height where the water lands.
            bool sea = _water.HasSea && MathF.Abs(fall.Water.Surface - _water.LevelAt(1)) < .001f;
            var boil = Reuse(ref fall.ShownBoil, Style(_boil, Sea, sea ? Waves : default, sea ? crest : crest with { X = 0, Y = 0, Z = fall.Water.Surface }, _water.Bed));
            triangles += fall.Append(scene, veil, boil, seconds, blend, map, sea ? Reach : 0);
            if (Spray) fall.Throw(scene);
        }
        return triangles;
    }

    // Where this water pours over the lip nearest to the eye, packed for lipCut in waves.glsl.
    private bool Lip(Vector3 eye, out Vector4 edge, out Vector2 span)
    {
        (edge, span) = (default, default);
        if (_water.Waves != null) return false;
        float nearest = float.PositiveInfinity;
        foreach (var fall in _water.Drains)
        {
            if (!fall.OfLake) continue;
            var middle = .5f * (fall.Left + fall.Right);
            float distance = Vector3.DistanceSquared(middle, eye);
            if (distance >= nearest) continue;
            nearest = distance;
            edge = new(fall.Outward.X, fall.Outward.Z, Vector3.Dot(middle with { Y = 0 }, fall.Outward), -1);
            span = new(Vector3.Dot(middle with { Y = 0 }, fall.Across), .5f * fall.Width + Waterfall.PastSide);
        }
        return nearest < float.PositiveInfinity;
    }

    private sealed class Fall
    {
        // The sheet has three layers of one mesh. Its first rows lie on the upper water before the lip.
        private const int Rows = 56, Before = 4, Rings = 14;
        private readonly int _columns, _around;
        private readonly Mesh _sheet, _foam;
        private readonly float[] _speeds;
        private readonly (float Deep, float Speed)[] _lip; // The water at the start of each column.
        private readonly DynamicInstances _layers = new([new(Matrix4x4.Identity, new(0, 1, 1, 1)), new(Matrix4x4.Identity, new(1, 1, 1, 1)), new(Matrix4x4.Identity, new(2, 1, 1, 1))]);
        private readonly DynamicInstances _placed = new(1);
        private readonly List<ParticleEmitter> _spray = [];
        private float _power = -1;
        private (Vector3 Foot, float Reach, float Strength) _foamed;
        public readonly Waterfall Water;
        public ShaderMaterial? ShownVeil, ShownBoil;

        public Fall(Waterfall water)
        {
            Water = water;
            _columns = Math.Clamp((int)MathF.Ceiling(water.Width / .3f), 6, 48);
            _around = 2 * _columns + 24;
            _speeds = new float[_columns + 1];
            _lip = new (float, float)[_columns + 1];
            _sheet = Grid(_columns, Rows - 1);
            _foam = Grid(_around, Rings - 1);
        }

        private static Mesh Grid(int columns, int rows)
        {
            var indices = new uint[columns * rows * 6];
            int n = 0;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    uint a = (uint)(row * (columns + 1) + column), b = a + 1, c = a + (uint)columns + 1, d = c + 1;
                    foreach (uint index in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[n++] = index;
                }
            return new(new Vertex[(columns + 1) * (rows + 1)], indices);
        }

        public int Append(Scene scene, ShaderMaterial veil, ShaderMaterial boil, double seconds, float blend, Vector4 map, float sway)
        {
            int triangles = 0;
            // All patterns repeat after 64 seconds. The instances carry the clock, so water that falls the same way as
            // in the last frame uploads nothing.
            float phase = (float)(seconds % 64), time = Water.FallSeconds, end = time + .35f / MathF.Max(Water.ImpactSpeed, 1);
            var vertices = _sheet.Vertices;
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            for (int i = 0; i < _layers.Count; i++) _layers[i] = new(Matrix4x4.Identity, new(i, 1, phase, 1));
            bool any = false, changed = false;
            // Where no water falls yet or any more, the mesh goes on along the path of the water next to the gap.
            for (int column = 0; column <= _columns; column++)
            {
                _speeds[column] = 1;
                Water.Sheet((float)column / _columns, 0, blend, out _, out var first, out float deep);
                _lip[column] = (deep, first.Length());
                for (int row = 0; row < Rows - Before; row++)
                {
                    Water.Sheet((float)column / _columns, row * end / (Rows - 1 - Before), blend, out _, out var velocity, out float thickness);
                    if (thickness <= 0) continue;
                    _speeds[column] = Vector3.Dot(velocity, Water.Outward);
                    break;
                }
            }
            for (int row = 0, v = 0; row < Rows; row++)
            {
                float t = MathF.Max(row - Before, 0) * end / (Rows - 1 - Before), back = MathF.Max(Before - row, 0) * .12f;
                for (int column = 0; column <= _columns; column++, v++)
                {
                    float across = (float)column / _columns;
                    Water.Sheet(across, t, blend, out var at, out var velocity, out float thickness);
                    var (deep, speed) = _lip[column];
                    if (thickness > 0) _speeds[column] = Vector3.Dot(velocity, Water.Outward);
                    else
                    {
                        at += Water.Outward * (_speeds[column] * t - Vector3.Dot(at - Water.Left, Water.Outward));
                        velocity = Water.Outward * _speeds[column] - new Vector3(0, 9.81f * t, 0);
                    }
                    // The drawn sheet is the outer side, which leaves the lip as high as the upper water stands.
                    float head = 1.5f * deep, bow = MathF.Exp(-t / .16f);
                    var down = velocity / MathF.Max(velocity.Length(), .01f);
                    var outer = Vector3.Normalize(Vector3.Cross(Water.Across, down));
                    if (Vector3.Dot(outer, Water.Outward + Vector3.UnitY) < 0) outer = -outer;
                    var place = at + outer * (.5f * thickness) + new Vector3(0, head / 3 * bow, 0) - Water.Outward * back;
                    float side = MathF.Min(across, 1 - across) * Water.Width;
                    Vertex vertex = new(place, outer, new(thickness, MathF.Max(Water.Left.Y - at.Y, 0), velocity.Length(), side), new(across * Water.Width, back / MathF.Max(speed, .5f) - t));
                    changed |= vertices[v] != vertex;
                    vertices[v] = vertex;
                    any |= thickness > 0;
                    (min, max) = (Vector3.Min(min, place), Vector3.Max(max, place));
                }
            }
            if (changed) _sheet.MarkVerticesChanged();
            if (any && Geometry.Visible(min - new Vector3(1), max + new Vector3(1), scene.ViewProjection))
            {
                                scene.Batches.Add(_layers.Bind(new(vertices, _sheet.Indices) { Shading = veil }, RenderPass.Transparent) with { Bounds = new(min - new Vector3(1), max + new Vector3(1)) });
                triangles += _sheet.Indices.Length;
            }
            if (Water.Churn > .02f)
            {
                var foot = Water.Foot;
                float half = .5f * Water.Width, reach = Water.Reach;
                if (_foamed != (foot, reach, Water.Churn)) Foam(foot, half, reach, Water.Churn);
                var room = new Vector3(half + 4 * reach, sway + .5f, half + 4 * reach);
                _placed[0] = new(Matrix4x4.Identity, map);
                if (Geometry.Visible(foot - room, foot + room, scene.ViewProjection))
                {
                    scene.Batches.Add(_placed.Bind(new(_foam.Vertices, _foam.Indices) { Shading = boil }, RenderPass.Transparent) with { Bounds = new(foot - room, foot + room) });
                    triangles += _foam.Indices.Length / 3;
                }
            }
            return triangles;
        }

        private void Foam(Vector3 foot, float half, float reach, float strength)
        {
            var vertices = _foam.Vertices;
            for (int row = 0, v = 0; row < Rings; row++)
            {
                float r = 4f * row * row / ((Rings - 1) * (Rings - 1));
                for (int column = 0; column <= _around; column++, v++)
                {
                    // Around a line: along one side, around its end, and back.
                    var (along, turn) = Around((float)column / _around, half);
                    var away = Water.Across * turn.X + Water.Outward * turn.Y;
                    var place = foot + Water.Across * along + away * (r * reach);
                    vertices[v] = new(place, Vector3.Normalize(away + Vector3.UnitY), Vector4.One, new(r, strength));
                }
            }
            _foam.MarkVerticesChanged();
            _foamed = (foot, reach, strength);
        }

        // A stadium around the foot: the place along the line and the direction out of it. Half of the columns turn the ends.
        private static (float Along, Vector2 Turn) Around(float share, float half)
        {
            float at = share * 4;
            int part = Math.Min((int)at, 3);
            float t = at - part;
            return part switch
            {
                0 => (float.Lerp(-half, half, t), new(0, 1)),
                1 => (half, Direction(MathF.PI / 2 - MathF.PI * t)),
                2 => (float.Lerp(half, -half, t), new(0, -1)),
                _ => (-half, Direction(-MathF.PI / 2 - MathF.PI * t))
            };

            static Vector2 Direction(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
        }

        public void Throw(Scene scene)
        {
            float time = scene.Lighting!.Value.EyeTime.W, power = Water.Churn * MathF.Min(Water.ImpactSpeed / 6, 1.6f);
            // Particles keep what they were born with, so a clearly stronger or weaker fall starts new emitters.
            if (_power < 0 || MathF.Abs(power - _power) > .25f * MathF.Max(_power, .2f))
            {
                bool first = _power < 0;
                foreach (var emitter in _spray) emitter.Stop(time);
                _power = power;
                if (power > .08f)
                {
                    int count = Math.Clamp((int)MathF.Ceiling(Water.Width / (1.2f + Water.Reach)), 1, 6);
                    float part = Water.Width / count, size = .35f + .3f * Water.Reach;
                    for (int i = 0; i < count; i++)
                    {
                        var at = Water.Foot + Water.Across * ((i + .5f) * part - .5f * Water.Width);
                        // A fall that was there before the first frame has its mist already.
                        float start = first ? time - 8 : time;
                        _spray.Add(new(EffectLibrary.Mist(size, .5f * part), (uint)(i * 2 + 1), at + new Vector3(0, .15f * size, 0), start) { Wind = Water.Outward * .5f });
                        _spray.Add(new(EffectLibrary.Droplets(size, .5f * part), (uint)(i * 2 + 2), at, start) { Wind = Water.Outward * .3f });
                    }
                }
            }
            _spray.RemoveAll(e => e.Stopped != null && e.Finished(time));
            foreach (var emitter in _spray)
            {
                emitter.Advance(time);
                emitter.Draw(scene);
            }
        }
    }

    private sealed class Hold(FloodedHull hull, ShaderMaterial lid)
    {
        private static readonly uint[] Fan = [.. Enumerable.Range(0, ConvexHull.MaxVertices * 2).SelectMany(i => new uint[] { 0, (uint)i + 1, (uint)i + 2 })];
        private readonly Mesh[] _lids = [.. Enumerable.Range(0, hull.Compartments).Select(i => Solid(hull.Space(i), lid))];
        private readonly Vertex[][] _surfaces = [.. Enumerable.Range(0, hull.Compartments).Select(_ => new Vertex[Fan.Length / 3 + 2])];
        private readonly DynamicInstances _pose = new(1), _still = new([new(Matrix4x4.Identity, new(0, 0, 1, 0))]);
        private readonly List<Vector3> _outline = [];
        public ShaderMaterial? Shown;

        private static Mesh Solid(ConvexHull space, ShaderMaterial lid)
        {
            var mesh = Geometry.Hull(space);
            return new(mesh.Vertices, mesh.Indices) { Shading = lid };
        }

        public void Append(Scene scene, ShaderMaterial water, Vector3 position, Quaternion orientation, float blend)
        {
            _pose[0] = new(Matrix4x4.CreateFromQuaternion(orientation) * Matrix4x4.CreateTranslation(position), Vector4.One);
            float rush = Math.Clamp(MathF.Abs(hull.Inflow) / MathF.Pow(hull.Capacity, 2f / 3) * 5, 0, .45f);
            for (int i = 0; i < _lids.Length; i++)
            {
                scene.Batches.Add(_pose.Bind(_lids[i], RenderPass.Transparent));
                hull.Outline(i, position, orientation, blend, _outline);
                if (_outline.Count < 3) continue;
                var vertices = _surfaces[i];
                Vector3 middle = default, min = _outline[0], max = min;
                foreach (var p in _outline)
                {
                    middle += p / _outline.Count;
                    (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
                }
                // No current, and foam while water rushes in. Corners that the outline lacks repeat the last one.
                var color = new Vector4(0, 0, rush, 1);
                vertices[0] = new(middle, Vector3.UnitY, color, default);
                for (int k = 1; k < vertices.Length; k++) vertices[k] = new(k <= _outline.Count ? _outline[k - 1] : _outline[0], Vector3.UnitY, color, default);
                var mesh = new Mesh(vertices, Fan) { Shading = water };
                mesh.MarkVerticesChanged();
                scene.Batches.Add(_still.Bind(mesh, RenderPass.Transparent) with { Bounds = new(min - new Vector3(.1f), max + new Vector3(.1f)) });
            }
        }
    }
}
