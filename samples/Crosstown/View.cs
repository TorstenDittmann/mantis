using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the town. The streets and houses never change. Everything that moves is a few instanced batches.</summary>
internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.5f, .8f, .42f));
    private static readonly Vector4 White = Vector4.One;
    private static readonly Vector4[] Paints =
    [
        new(.62f, .08f, .06f, 1), new(.07f, .16f, .38f, 1), new(.78f, .77f, .73f, 1), new(.1f, .11f, .12f, 1),
        new(.36f, .4f, .42f, 1), new(.1f, .27f, .2f, 1), new(.75f, .45f, .08f, 1),
    ];
    private static readonly Vector4[] Coats =
    [
        new(.2f, .24f, .33f, 1), new(.45f, .16f, .13f, 1), new(.55f, .47f, .34f, 1), new(.13f, .13f, .15f, 1),
        new(.24f, .34f, .25f, 1), new(.6f, .58f, .55f, 1), new(.3f, .2f, .34f, 1), new(.2f, .4f, .45f, 1),
    ];
    private static readonly Vector4[] Skins = [new(.72f, .5f, .38f, 1), new(.5f, .31f, .21f, 1), new(.27f, .16f, .1f, 1), new(.8f, .6f, .47f, 1)];
    private static readonly Vector4[] Hair = [new(.05f, .04f, .035f, 1), new(.18f, .1f, .05f, 1), new(.45f, .32f, .15f, 1), new(.4f, .39f, .38f, 1)];
    private static readonly Vector4 Yellow = new(.95f, .62f, .04f, 1);

    private readonly Scene _scene = new() { ClearColor = new(.5f, .63f, .78f, 1) };
    private readonly Dictionary<Mesh, List<Instance>> _fixed = [];
    private readonly Mesh _cube = Cube(.85f), _painted = Cube(.7f);

    private const int Walkers = ProjectGame.People + 1;
    private readonly DynamicInstances _coats = new(Walkers), _heads = new(Walkers), _hair = new(Walkers), _limbs = new(Walkers * 4 + 1);
    private readonly DynamicInstances _saloons = new(ProjectGame.Cars), _saloonGlass = new(ProjectGame.Cars), _vans = new(ProjectGame.Cars),
        _vanGlass = new(ProjectGame.Cars), _wheels = new(ProjectGame.Cars * 4), _head = new(ProjectGame.Cars * 2), _tail = new(ProjectGame.Cars * 2),
        _brake = new(ProjectGame.Cars * 2), _blink = new(ProjectGame.Cars * 2);
    private readonly (Vector3 At, RoadSignal Signal, bool Walk)[] _signals;
    private readonly DynamicInstances _red, _amber, _green;

    private static Mesh Cube(float roughness) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(White, 0, roughness) };
    private static Mesh Glow(Vector3 color) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.05f, .05f, .05f, 1), 0, .5f, color) };

    public View()
    {
        _signals = [.. Build()];
        foreach (var (mesh, instances) in _fixed) _scene.Batches.Add(new(mesh, instances.ToArray()));
        var paint = new PbrMaterial(White, .1f, .32f);
        var glass = new PbrMaterial(new(.03f, .04f, .05f, 1), .2f, .12f);
        // Side views from the back bumper to the front, in units. Z is forward.
        Add(_saloons, Hull(paint, .88f, .8f, (-2.18f, .32f), (-2.2f, .72f), (-2.05f, .9f), (-1.2f, .97f), (.75f, .95f), (2.0f, .78f), (2.2f, .6f), (2.18f, .3f)));
        Add(_saloonGlass, Hull(glass, .8f, .62f, (-1.75f, .93f), (-1.15f, 1.38f), (.1f, 1.42f), (.95f, .93f)));
        Add(_vans, Hull(paint, .96f, .9f, (-2.78f, .35f), (-2.8f, 2.1f), (-2.7f, 2.2f), (1.1f, 2.2f), (1.95f, 1.25f), (2.7f, 1.05f), (2.8f, .7f), (2.78f, .35f)));
        Add(_vanGlass, Hull(glass, .975f, .88f, (.55f, 1.3f), (.55f, 1.95f), (1.27f, 2.05f), (1.98f, 1.27f)));
        Add(_wheels, Lathe(new(new(.02f, .02f, .022f, 1), 0, .8f), 14, (0, -.5f), (.75f, -.5f), (1, -.38f), (1, .38f), (.75f, .5f), (0, .5f)));
        Add(_head, Glow(new(1.6f, 1.5f, 1.2f)), RenderPass.Color);
        Add(_tail, Glow(new(.35f, .01f, .01f)), RenderPass.Color);
        Add(_brake, Glow(new(3.2f, .06f, .04f)), RenderPass.Color);
        Add(_blink, Glow(new(3, 1.1f, .05f)), RenderPass.Color);
        // A coat wider than deep, a head and hair that covers its top and back.
        Add(_coats, Lathe(new(White, 0, .9f), 12, (0, .62f), (.2f, .62f), (.19f, .95f), (.225f, 1.32f), (.16f, 1.45f), (.06f, 1.49f), (.055f, 1.54f)));
        Add(_heads, Lathe(new(White, 0, .6f), 12, (0, 1.48f), (.07f, 1.5f), (.1f, 1.59f), (.095f, 1.68f), (0, 1.74f)));
        Add(_hair, Lathe(new(White, 0, .8f), 12, (.108f, 1.6f), (.112f, 1.68f), (.075f, 1.755f), (0, 1.77f)));
        Add(_limbs, _painted);
        _red = new(_signals.Length);
        _amber = new(_signals.Length);
        _green = new(_signals.Length);
        Add(_red, Glow(new(3.4f, .08f, .05f)), RenderPass.Color);
        Add(_amber, Glow(new(3.2f, 1.4f, .05f)), RenderPass.Color);
        Add(_green, Glow(new(.08f, 2.6f, .7f)), RenderPass.Color);

        void Add(DynamicInstances instances, Mesh mesh, RenderPass passes = RenderPass.Both) => _scene.Batches.Add(instances.Bind(mesh, passes));
    }

    private void Box(Vector3 center, Vector3 size, Vector4 color) => Place(_cube, CreateScale(size) * CreateTranslation(center), color);

    private void Place(Mesh mesh, Matrix4x4 model, Vector4 color)
    {
        if (!_fixed.TryGetValue(mesh, out var list)) _fixed[mesh] = list = [];
        list.Add(new(model, color));
    }

    // ---- Streets and houses.

    private IEnumerable<(Vector3, RoadSignal, bool)> Build()
    {
        var city = ProjectGame.City;
        float reach = city.Blocks * city.Pitch + 60, half = city.Block / 2, road = city.Street / 2;
        Vector4 line = new(.72f, .72f, .68f, 1), stone = new(.5f, .48f, .45f, 1), kerb = new(.62f, .6f, .57f, 1);
        Box(new(0, -.55f, 0), new(reach, 1, reach), new(.27f, .33f, .19f, 1));
        float streets = city.Blocks * city.Pitch + city.Street;
        Box(new(0, -.05f, 0), new(streets, .1f, streets), new(.115f, .118f, .125f, 1));

        var corner = Lathe(new(White, 0, .85f), 32, (0, -.05f), (City.Notch, -.05f), (City.Notch, City.KerbHeight), (0, City.KerbHeight));
        foreach (var floor in city.Floors)
            if (floor.Max.Y > 0) Box(floor.Center with { Y = City.KerbHeight / 2 - .025f }, new(floor.HalfSize.X * 2, City.KerbHeight + .05f, floor.HalfSize.Z * 2), stone);
        var random = new Random(12);
        for (int x = 0; x < city.Blocks; x++)
            for (int z = 0; z < city.Blocks; z++)
            {
                var c = city.Middle(x, z);
                foreach (int sx in (int[])[-1, 1])
                    foreach (int sz in (int[])[-1, 1]) Place(corner, CreateTranslation(c + new Vector3(sx * (half - City.Notch), 0, sz * (half - City.Notch))), stone);
                // A pale kerb along each side.
                for (int d = 0; d < 4; d++)
                {
                    var way = City.Way(d);
                    Box(c + way * (half - .1f) + new Vector3(0, City.KerbHeight / 2, 0), Along(way, .2f, 2 * (half - City.Notch), City.KerbHeight + .02f), kerb);
                }
                Houses(c, half - City.Pavement, random);
            }

        // Middle lines, stop lines and crossings.
        foreach (int id in city.Roads)
        {
            var lane = city.Map.Lanes[id];
            Vector3 way = lane.Direction(0), left = new(way.Z, 0, -way.X);
            Box(lane.At(lane.StopLine + .25f) with { Y = .012f }, Along(way, .3f, City.LaneWidth - .3f, .01f), line);
            if (way.X + way.Z > 0)
                for (float at = 5; at < lane.Length - 5; at += 3) Box(lane.At(at) + left * (City.LaneWidth / 2) + new Vector3(0, .012f, 0), Along(way, 1.5f, .12f, .01f), line);
        }
        foreach (var crossing in city.Map.Crossings)
        {
            var axis = new Vector3(crossing.Axis.X, 0, crossing.Axis.Y);
            for (float at = .6f; at < crossing.Length; at += 1) Box(crossing.From + axis * at + new Vector3(0, .012f, 0), Along(axis, .5f, crossing.Width, .01f), line);
            // Lights for people, on the far side of both directions.
            foreach (var (end, sign) in new[] { (crossing.From, -1), (crossing.To, 1) })
            {
                var foot = end + axis * (sign * .35f) + new Vector3(axis.Z, 0, -axis.X) * (crossing.Width / 2 + .2f);
                yield return (Post(foot, 2.3f, new(.26f, .55f, .26f)), crossing.Signal!.Value, true);
            }
        }
        foreach (int id in city.Roads)
        {
            var lane = city.Map.Lanes[id];
            if (city.Map.Lanes[lane.Turns[0]].Signal is not { } signal) continue;
            Vector3 way = lane.Direction(0), right = new(-way.Z, 0, way.X);
            yield return (Post(lane.At(lane.Length) + right * (City.LaneWidth / 2 + 1.1f) + way * .3f, 3.4f, new(.34f, .95f, .34f)), signal, false);
        }

        static Vector3 Along(Vector3 way, float length, float width, float height) =>
            way.X != 0 ? new(length, height, width) : new(width, height, length);
    }

    /// <summary>A pole with a dark box for lamps on top. Returns the middle of the box.</summary>
    private Vector3 Post(Vector3 foot, float height, Vector3 box)
    {
        Vector4 iron = new(.06f, .065f, .07f, 1);
        Box(foot with { Y = height / 2 }, new(.1f, height, .1f), iron);
        Box(foot with { Y = height }, box, iron);
        return foot with { Y = height };
    }

    private void Houses(Vector3 c, float half, Random random)
    {
        Vector4[] walls = [new(.62f, .42f, .33f, 1), new(.72f, .66f, .55f, 1), new(.5f, .3f, .24f, 1), new(.55f, .58f, .58f, 1), new(.75f, .56f, .42f, 1), new(.42f, .4f, .4f, 1)];
        Vector4 glass = new(.08f, .11f, .15f, 1);
        // A garden in the middle, two rows of houses along Z and two between them.
        const float depth = 9.5f;
        Box(c + new Vector3(0, .06f, 0), new(2 * (half - depth), .2f, 2 * (half - depth)), new(.2f, .3f, .12f, 1));
        for (int i = 0; i < 5; i++) Tree(c + new Vector3((random.NextSingle() - .5f) * 9, 0, (random.NextSingle() - .5f) * 9), .8f + .4f * random.NextSingle());
        for (int d = 0; d < 4; d++)
        {
            Vector3 way = City.Way(d), side = City.Way(d + 1);
            float length = d % 2 == 0 ? 2 * half : 2 * (half - depth), at = -length / 2;
            while (at < length / 2 - .1f)
            {
                float width = MathF.Min(7 + 4 * random.NextSingle(), length / 2 - at);
                if (length / 2 - at - width < 5) width = length / 2 - at;
                int floors = 2 + random.Next(3);
                float height = 1 + floors * 3;
                var wall = walls[random.Next(walls.Length)] * new Vector4(new Vector3(.9f + .2f * random.NextSingle()), 1);
                var middle = c + way * (half - depth / 2) + side * (at + width / 2);
                Vector3 Size(float along, float across, float up) => d % 2 == 0 ? new(along, up, across) : new(across, up, along);
                Box(middle + new Vector3(0, height / 2, 0), Size(width - .02f, depth, height), wall);
                Box(middle + new Vector3(0, height + .12f, 0), Size(width + .1f, depth + .3f, .24f), wall * new Vector4(.7f, .7f, .7f, 1));
                Box(middle + new Vector3(0, height + .27f, 0), Size(width - .5f, depth - .4f, .1f), new(.3f, .3f, .31f, 1));
                if (random.Next(2) == 0) Box(middle + side * (width * .2f) + new Vector3(0, height + .8f, 0), new(1.1f, 1.4f, 1.1f), wall * new Vector4(.8f, .8f, .8f, 1));
                var front = middle + way * (depth / 2);
                int windows = Math.Max(2, (int)(width / 2.2f));
                for (int f = 0; f < floors; f++)
                    for (int w = 0; w < windows; w++)
                    {
                        var p = front + side * (((w + .5f) / windows - .5f) * width) + new Vector3(0, f == 0 ? 1.5f : 2.3f + f * 3, 0);
                        Box(p, Size(f == 0 ? 1.5f : 1.05f, .08f, f == 0 ? 2.2f : 1.6f), glass);
                        if (f > 0) Box(p + new Vector3(0, -.87f, 0) + way * .05f, Size(1.25f, .2f, .1f), kerbWhite);
                    }
                // An awning over some of the shops.
                if (random.Next(3) > 0) Box(front + way * .55f + new Vector3(0, 2.85f, 0), Size(width * .8f, 1.1f, .12f), Paints[random.Next(Paints.Length)]);
                at += width;
            }
        }
    }
    private static readonly Vector4 kerbWhite = new(.75f, .73f, .68f, 1);

    private readonly Mesh _crown = Lathe(new(White, 0, .95f), 10, (0, 1.6f), (1, 1.9f), (1.5f, 2.9f), (1.25f, 3.9f), (.6f, 4.6f), (0, 4.8f));
    private void Tree(Vector3 at, float size)
    {
        Box(at + new Vector3(0, size, 0), new(.25f, 2 * size, .25f), new(.2f, .13f, .08f, 1));
        Place(_crown, CreateScale(size) * CreateTranslation(at), new(.16f, .3f, .09f, 1));
    }

    // ---- Meshes.

    private static Mesh Lathe(PbrMaterial material, int sides, params (float Radius, float Height)[] profile)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 1; i < profile.Length; i++)
        {
            var (a, b) = (profile[i - 1], profile[i]);
            for (int j = 0; j <= sides; j++)
            {
                var outward = new Vector3(Sin(j * Tau / sides), 0, Cos(j * Tau / sides));
                var normal = Vector3.Normalize(outward * (b.Height - a.Height) + Vector3.UnitY * (a.Radius - b.Radius));
                uint k = (uint)vertices.Count;
                vertices.Add(new(outward * a.Radius + Vector3.UnitY * a.Height, normal, White, default));
                vertices.Add(new(outward * b.Radius + Vector3.UnitY * b.Height, normal, White, default));
                if (j == 0) continue;
                if (a.Radius > 0) indices.AddRange([k - 2, k, k + 1]);
                if (b.Radius > 0) indices.AddRange([k - 2, k + 1, k - 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray()) { Material = material };
    }

    /// <summary>A body from its side view, given clockwise from the bottom at the back. It is narrower at the top than at the bottom.</summary>
    private static Mesh Hull(PbrMaterial material, float bottom, float top, params (float Z, float Y)[] side)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        float low = side.Min(p => p.Y), high = side.Max(p => p.Y);
        Vector3 At(int i, int s)
        {
            var (z, y) = side[(i + side.Length) % side.Length];
            return new(s * (bottom + (top - bottom) * (y - low) / (high - low)), y, z);
        }
        var middle = new Vector3(0, side.Average(p => p.Y), side.Average(p => p.Z));
        for (int i = 0; i < side.Length; i++)
        {
            Face(At(i, -1), At(i, 1), At(i + 1, 1), At(i + 1, -1));
            foreach (int s in (int[])[-1, 1])
                if (i > 0 && i < side.Length - 1) Face(At(0, s), At(i, s), At(i + 1, s));
        }
        return new(vertices.ToArray(), indices.ToArray()) { Material = material };

        void Face(params ReadOnlySpan<Vector3> p)
        {
            var normal = Vector3.Normalize(Vector3.Cross(p[1] - p[0], p[2] - p[0]));
            // Counterclockwise from outside.
            bool flip = Vector3.Dot(normal, p[0] + p[1] + p[2] - 3 * middle) < 0;
            uint k = (uint)vertices.Count;
            foreach (var v in p) vertices.Add(new(v, flip ? -normal : normal, White, default));
            for (uint i = 2; i < p.Length; i++) indices.AddRange(flip ? [k, k + i, k + i - 1] : [k, k + i - 1, k + i]);
        }
    }

    // ---- Every frame.

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        for (int i = 0; i < ProjectGame.People; i++) Person(i, game.Person(i, blend), Coats[i * 5 % Coats.Length], .93f + .14f * (i * 7 % 11 / 10f));
        var courier = game.Courier(blend);
        Person(Walkers - 1, courier, Yellow, 1.02f);
        // The parcel, or the place where it was left.
        var carried = CreateScale(.42f, .3f, .3f) * CreateTranslation(0, 1.12f, .3f) * Stand(courier.Position, courier.Facing);
        _limbs[Walkers * 4] = new(game.IsComplete ? CreateScale(.42f, .3f, .3f) * CreateTranslation(ProjectGame.Door + new Vector3(.9f, .15f, 0)) : carried, new(.5f, .33f, .17f, 1));
        for (int i = 0; i < ProjectGame.Cars; i++) Car(game, i, blend);
        for (int i = 0; i < _signals.Length; i++)
        {
            var (at, signal, walk) = _signals[i];
            var light = signal.At(game.Traffic.Tick);
            // People see red as soon as they should not start any more.
            if (walk && light == SignalLight.Amber) light = SignalLight.Red;
            float step = walk ? .13f : .29f;
            var size = walk ? new Vector3(.3f, .17f, .3f) : new(.38f, .23f, .38f);
            Lamp(_red, SignalLight.Red, step);
            Lamp(_amber, SignalLight.Amber, 0);
            Lamp(_green, SignalLight.Green, -step);
            void Lamp(DynamicInstances lamps, SignalLight lit, float up) =>
                lamps[i] = new(CreateScale(size) * CreateTranslation(light == lit ? at + new Vector3(0, up, 0) : new(at.X, -2, at.Z)), White);
        }

        var focus = courier.Position with { Y = 0 };
        var camera = new CameraPose(focus + new Vector3(9, 27, 27), focus + new Vector3(1.5f, 0, -1.5f), .8f);
        _scene.ViewProjection = camera.ViewProjection(aspect, 1, 260);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus, Sun, 90), new(camera.Eye, game.Tick / 60f), new(Sun, 1), default, new(.5f, .63f, .78f, .0008f));
        _scene.SunShadows = new() { Distance = 110, Softness = .05f, Resolution = 2048 };
        _scene.AmbientOcclusion = new(.6f, 1.2f);
        return _scene;
    }

    private static Matrix4x4 Stand(Vector3 position, Vector3 facing) => CreateRotationY(Atan2(facing.X, facing.Z)) * CreateTranslation(position);

    private void Person(int i, in Stance at, Vector4 coat, float height)
    {
        float pace = Min(1, at.Speed / 1.2f), stride = at.Walked * 4.2f, bob = .02f * pace * Abs(Sin(stride));
        var body = CreateScale(height) * Stand(at.Position + new Vector3(0, bob, 0), at.Facing);
        _coats[i] = new(CreateScale(1.05f, 1, .78f) * body, coat);
        _heads[i] = new(body, Skins[i * 3 % Skins.Length]);
        _hair[i] = new(CreateTranslation(0, 0, -.012f) * body, i == Walkers - 1 ? Yellow : Hair[i * 7 % Hair.Length]);
        for (int side = 0; side < 2; side++)
        {
            float s = side * 2 - 1, swing = .5f * pace * Sin(stride + side * PI);
            _limbs[i * 4 + side] = new(CreateScale(.13f, .68f, .15f) * CreateTranslation(0, -.34f, 0) * CreateRotationX(swing) *
                CreateTranslation(.09f * s, .69f, 0) * body, new(.09f, .1f, .13f, 1));
            // The courier holds the parcel with both arms.
            float lift = i == Walkers - 1 ? -1.1f : -swing * .8f;
            _limbs[i * 4 + 2 + side] = new(CreateScale(.09f, .6f, .11f) * CreateTranslation(0, -.28f, 0) * CreateRotationX(lift) *
                CreateTranslation(.255f * s, 1.38f, 0) * body, coat * new Vector4(.85f, .85f, .85f, 1));
        }
    }

    private void Car(ProjectGame game, int i, float blend)
    {
        var (position, forward, now) = game.Car(i, blend);
        bool van = now.Driver.Length > 5;
        float front = now.Driver.Length / 2, wide = van ? .74f : .66f, wheel = van ? .36f : .32f, axle = van ? 1.75f : 1.35f;
        var place = Stand(position, forward);
        var away = CreateScale(.01f) * CreateTranslation(position with { Y = -3 });
        var paint = van ? new(.8f, .79f, .76f, 1) : Paints[i * 3 % Paints.Length];
        _saloons[i] = new(van ? away : place, paint);
        _saloonGlass[i] = new(van ? away : place, White);
        _vans[i] = new(van ? place : away, paint);
        _vanGlass[i] = new(van ? place : away, White);
        bool brakes = now.Acceleration < -.6f || now.Speed < .1f, blinks = now.Bend != 0 && game.Tick / 22 % 2 == 0;
        for (int k = 0; k < 4; k++)
        {
            float side = k % 2 * 2 - 1, end = k / 2 * 2 - 1;
            // A lathe around Y, laid on its side.
            _wheels[i * 4 + k] = new(CreateScale(wheel, .22f, wheel) * CreateRotationZ(PI / 2) * CreateTranslation(side * (van ? .87f : .8f), wheel, end * axle) * place, White);
        }
        for (int side = 0; side < 2; side++)
        {
            float s = side * 2 - 1, y = van ? .82f : .66f;
            _head[i * 2 + side] = new(CreateScale(.3f, .13f, .08f) * CreateTranslation(wide * s, y, front - .02f) * place, White);
            var rear = CreateScale(.28f, .14f, .08f) * CreateTranslation(wide * s, y + .08f, -front + .02f) * place;
            _tail[i * 2 + side] = new(brakes ? away : rear, White);
            _brake[i * 2 + side] = new(brakes ? rear : away, White);
            // Seen from behind, the right of the car is at negative X.
            bool on = blinks && now.Bend == -(int)s;
            _blink[i * 2 + side] = new(on ? CreateScale(.14f, .13f, now.Driver.Length + .04f) * CreateTranslation((wide + .14f) * s, y, 0) * place : away, White);
        }
    }
}
