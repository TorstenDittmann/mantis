using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Contacts of soft bodies. Two kinds of points keep them out of things: the points of their own surface against the faces of
// others, and the corners and edges of rigid shapes, or the points of other soft bodies, against the triangles of their surface.
public sealed partial class SoftWorld
{
    // Something that a point or a triangle of a soft body must stay in front of during the tick.
    private struct Touch
    {
        // One to three points of the soft body with their weights.
        public int Body, A, B, C;
        public float WeightA, WeightB, WeightC;
        // The other side: a point of another soft body, or a place on a rigid one. The place is in world space when Proxy is -1.
        public int Other, Point, Proxy;
        public Vector3 Place, Normal;
        // Whether the normal turns with the rigid body.
        public bool Turns;
        public float Room, Allowed, Friction, Impulse;
        public int Pair;
    }

    private Touch[] _touches = new Touch[256];
    private RigidWorld.SoftProxy[] _proxies = new RigidWorld.SoftProxy[16];
    private int[] _proxyOf = [];
    private int _touchCount, _proxyCount;
    private int[] _near = new int[64], _nearEdges = new int[64];
    private readonly List<SoftContact> _resting = [];
    private readonly List<int> _parts = [];
    private readonly List<RigidWorld.SoftMover> _movers = [];
    private readonly Dictionary<(int, int, bool), int> _pairs = [];
    // How far each body can go in the tick.
    private float[] _travel = [];
    // A point as a rigid shape, for the code that already knows how to touch meshes and terrain.
    private const float Speck = 1e-5f;
    private readonly RigidPart _speck = new() { Shape = RigidShape.Sphere(Speck), Body = -1, LocalPosition = default, LocalRotation = Quaternion.Identity };
    private readonly GroundContacts _touching = new();
    private readonly GroundPatch _patch = new();

    // Rigid bodies that can go farther than this in a tick are looked up on their own, because the search uses where shapes are now.
    private const float Slow = .05f;

    // A sleeping body wakes when what it lies on changes, or when something comes close that still moves.
    private void WakeDisturbed(float seconds)
    {
        _world.Movers(_movers, seconds);
        bool any = false;
        foreach (var b in _bodies)
        {
            if (b.Out) continue;
            if (!b.Sleeping)
            {
                any = true;
                continue;
            }
            bool wake = false;
            foreach (var (id, center, rotation) in b.Touching)
            {
                if (!_world.Contains(id) || !_world.Stops(id, b.Layer)) wake = true;
                else if (_world.SoftView(id) is var now) wake |= now.Center != center || now.Rotation != rotation || now.Motion != RigidMotion.Static && !now.Sleeping;
            }
            foreach (var mover in _movers)
            {
                if (wake) break;
                var room = new Vector3(mover.Travel + RigidWorld.SpeculativeDistance);
                wake = !Apart(b.Min, b.Max, mover.Min - room, mover.Max + room) && _world.Stops(mover.Id, b.Layer);
            }
            if (!wake && _world.HasGround) wake = _world.GroundUnder(b.Min, b.Max, b.Layer) != b.Ground;
            if (!wake) continue;
            Wake(b);
            any = true;
        }
        // One that moves wakes its neighbors, and those theirs.
        for (bool again = any; again;)
        {
            again = false;
            foreach (var b in _bodies)
            {
                if (b.Out || b.Sleeping || b.Rested > 0) continue;
                b.Bound();
                var room = new Vector3(Fastest(b) * seconds + RigidWorld.SpeculativeDistance);
                foreach (var other in _bodies)
                {
                    if (other.Out || !other.Sleeping || !_world.LayersMeet(b.Layer, other.Layer) || Apart(b.Min - room, b.Max + room, other.Min, other.Max)) continue;
                    Wake(other);
                    again = true;
                }
            }
        }
    }

    private static float Fastest(Body b)
    {
        float most = 0;
        for (int i = 0; i < b.Count; i++) most = MathF.Max(most, Dot(b.V[i].AsVector3(), b.V[i].AsVector3()));
        return MathF.Sqrt(most);
    }

    private static bool Apart(Vector3 minA, Vector3 maxA, Vector3 minB, Vector3 maxB) =>
        minA.X > maxB.X || maxA.X < minB.X || minA.Y > maxB.Y || maxA.Y < minB.Y || minA.Z > maxB.Z || maxA.Z < minB.Z;

    private void FindContacts(float seconds)
    {
        _touchCount = _proxyCount = 0;
        _pairs.Clear();
        // Bodies that sleep keep what they touched.
        _resting.Clear();
        foreach (var c in _contacts)
            if (Contains(c.Body) && _bodies[c.Body].Sleeping && (!c.Soft || Contains(c.Other) && _bodies[c.Other].Sleeping)) _resting.Add(c);
        _contacts.Clear();
        if (_proxyOf.Length < _world.Count) _proxyOf = new int[Math.Max(_world.Count, 2 * _proxyOf.Length)];
        Array.Fill(_proxyOf, -1);
        if (_travel.Length < _bodies.Count) _travel = new float[Math.Max(_bodies.Count, 2 * _travel.Length)];
        float fall = Length(_world.Gravity) * seconds;
        for (int id = 0; id < _bodies.Count; id++)
        {
            var b = _bodies[id];
            if (b.Out) continue;
            b.Bound();
            // Points can speed up within the tick, when something hits the body.
            _travel[id] = b.Sleeping ? 0 : (Fastest(b) + fall + Length(b.Pull) * seconds) * seconds + .1f * b.Design.Spacing;
        }
        for (int id = 0; id < _bodies.Count; id++)
            if (_bodies[id] is { Out: false, Sleeping: false }) TouchRigid(id, seconds);
        for (int a = 0; a < _bodies.Count; a++)
        {
            if (_bodies[a].Out) continue;
            for (int b = a + 1; b < _bodies.Count; b++)
            {
                if (_bodies[b].Out || _bodies[a].Sleeping && _bodies[b].Sleeping || !_world.LayersMeet(_bodies[a].Layer, _bodies[b].Layer)) continue;
                var room = new Vector3(_travel[a] + _travel[b]);
                if (Apart(_bodies[a].Min - room, _bodies[a].Max + room, _bodies[b].Min, _bodies[b].Max)) continue;
                TouchSoft(a, b, seconds);
                TouchSoft(b, a, seconds);
            }
        }
        foreach (var hold in _holds)
            if (!hold.Removed && hold.Rigid >= 0 && _world.Contains(hold.Rigid) && _bodies[hold.Body] is { Out: false, Sleeping: false } b) Proxy(hold.Rigid, b);

        var proxies = _proxies.AsSpan(0, _proxyCount);
        _world.Lean(proxies, _proxyOf, seconds);
        foreach (ref var proxy in proxies)
            if (proxy.Still) (proxy.InverseMass, proxy.InverseInertia, proxy.Pull, proxy.Twist) = (0, Mat3.Zero, default, default);
    }

    // The solver's copy of a rigid body. One that sleeps stays asleep while everything soft around it rests too.
    private int Proxy(int rigid, Body b)
    {
        int index = _proxyOf[rigid];
        if (index < 0)
        {
            if (_proxyCount == _proxies.Length) Array.Resize(ref _proxies, 2 * _proxyCount);
            index = _proxyOf[rigid] = _proxyCount++;
            _proxies[index] = _world.ProxyOf(rigid);
            _proxies[index].Still = _world.SoftView(rigid) is { Motion: RigidMotion.Dynamic, Sleeping: true };
        }
        if (b.Rested < _world.SleepSeconds) _proxies[index].Still = false;
        return index;
    }

    private bool Held(int soft, int rigid)
    {
        foreach (var hold in _holds)
            if (!hold.Removed && hold.Body == soft && hold.Rigid == rigid) return true;
        return false;
    }

    private void TouchRigid(int id, float seconds)
    {
        var b = _bodies[id];
        float travel = _travel[id];
        _parts.Clear();
        var room = new Vector3(travel + Slow);
        foreach (int part in _world.PartsNear(b.Min - room, b.Max + room)) _parts.Add(part);
        int slow = _parts.Count;
        foreach (var mover in _movers)
        {
            var reach = new Vector3(travel + mover.Travel);
            if (mover.Travel <= Slow || Apart(b.Min - reach, b.Max + reach, mover.Min, mover.Max)) continue;
            var (first, count) = _world.PartsOf(mover.Id);
            for (int part = first; part < first + count; part++) _parts.Add(part);
        }
        if (_parts.Count > slow) _parts.Sort();

        int last = -1, body = -1;
        bool stops = false;
        float reachOf = 0;
        foreach (int index in _parts)
        {
            if (index == last) continue;
            last = index;
            var part = _world.PartAt(index);
            if (part.Body != body)
            {
                body = part.Body;
                stops = _world.Stops(body, b.Layer) && !Held(id, body);
                reachOf = travel;
                foreach (var mover in _movers)
                    if (mover.Id == body) reachOf += mover.Travel;
            }
            var grow = new Vector3(reachOf);
            if (!stops || Apart(b.Min - grow, b.Max + grow, part.Min, part.Max)) continue;
            PointsOnto(id, part, reachOf, seconds);
            FeaturesInto(id, part, reachOf, seconds);
        }
        foreach (int ground in _world.Grounds)
            if (_world.GroundAt(ground) is { } terrain && _world.Stops(ground, b.Layer)) PointsOntoGround(id, ground, terrain, travel, seconds);
        foreach (int cave in _world.SculptedGrounds)
            if (_world.Stops(cave, b.Layer)) PointsOntoCave(id, cave, travel, seconds);
    }

    // The points of a soft body against one rigid shape.
    private void PointsOnto(int id, RigidPart part, float reach, float seconds)
    {
        var b = _bodies[id];
        float skin = b.Design.Skin, margin = reach + skin;
        var grow = new Vector3(margin);
        Vector3 min = part.Min - grow, max = part.Max + grow;
        foreach (int i in b.Design.Surface)
        {
            var p = b.X[i].AsVector3();
            if (p.X < min.X || p.X > max.X || p.Y < min.Y || p.Y > max.Y || p.Z < min.Z || p.Z > max.Z) continue;
            float gap;
            Vector3 normal;
            switch (part.Shape.Kind)
            {
                case RigidShapeKind.Hull:
                    // Outside, the face that the point is farthest in front of keeps it out for a tick. Inside, it is the nearest way out.
                    gap = float.NegativeInfinity;
                    normal = default;
                    for (int f = 0; f < part.Normals.Length; f++)
                    {
                        float s = Dot(part.Normals[f], p) - part.Offsets[f];
                        if (s > gap) (gap, normal) = (s, part.Normals[f]);
                    }
                    break;
                case RigidShapeKind.Mesh:
                    Speckle(p);
                    _touching.Clear();
                    MeshCollision.Collide(_speck, part, margin, _touching);
                    AddFound(id, i, part.Body, seconds);
                    continue;
                default:
                    var core = part.Center;
                    if (part.Shape.Kind == RigidShapeKind.Capsule)
                    {
                        Vector3 along = part.Points[1] - part.Points[0];
                        core = part.Points[0] + Scale(along, Math.Clamp(Dot(p - part.Points[0], along) / Dot(along, along), 0, 1));
                    }
                    var d = p - core;
                    float distance = Length(d);
                    normal = distance > 1e-6f ? Scale(d, 1 / distance) : Vector3.UnitY;
                    gap = distance - part.Shape.Radius;
                    break;
            }
            if (gap > margin) continue;
            AddPoint(id, i, part.Body, p - Scale(normal, gap), normal, gap - skin, seconds);
        }
    }

    private void PointsOntoGround(int id, int ground, Terrain terrain, float reach, float seconds)
    {
        var b = _bodies[id];
        float margin = reach + b.Design.Skin;
        if (!_patch.Read(terrain, b.Min, b.Max, reach) || b.Min.Y - reach > _patch.Highest) return;
        foreach (int i in b.Design.Surface)
        {
            var p = b.X[i].AsVector3();
            if (p.Y - margin > _patch.Highest) continue;
            Speckle(p);
            if (!_patch.Read(terrain, p, p, margin) || p.Y - margin > _patch.Highest) continue;
            _touching.Clear();
            GroundCollision.Collide(_speck, _patch, margin, _touching);
            AddFound(id, i, ground, seconds);
        }
    }

    private void PointsOntoCave(int id, int cave, float reach, float seconds)
    {
        var b = _bodies[id];
        float margin = reach + b.Design.Skin;
        if (!_world.CaveNear(cave, b.Min - new Vector3(margin), b.Max + new Vector3(margin))) return;
        foreach (int i in b.Design.Surface)
        {
            Speckle(b.X[i].AsVector3());
            _world.TouchCave(cave, _speck, margin, _touching);
            AddFound(id, i, cave, seconds);
        }
    }

    private void Speckle(Vector3 p)
    {
        var r = new Vector3(Speck);
        (_speck.Center, _speck.Centroid, _speck.Min, _speck.Max) = (p, p, p - r, p + r);
    }

    private void AddFound(int id, int point, int rigid, float seconds)
    {
        float skin = _bodies[id].Design.Skin;
        for (int m = 0; m < _touching.Count; m++)
            foreach (ref readonly var found in _touching.Manifold(m, out var normal))
                AddPoint(id, point, rigid, found.Position - Scale(normal, .5f * found.Separation), normal, found.Separation + Speck - skin, seconds);
    }

    // The corners, edges and round cores of a rigid shape against the triangles of a soft body. Edges get a point every so often.
    private void FeaturesInto(int id, RigidPart part, float reach, float seconds)
    {
        var b = _bodies[id];
        float radius = part.Shape.Radius, step = .5f * b.Design.Spacing;
        var grow = new Vector3(reach + radius);
        Vector3 min = b.Min - grow, max = b.Max + grow;
        switch (part.Shape.Kind)
        {
            case RigidShapeKind.Sphere:
                Into(id, part.Body, part.Center, radius, reach, seconds);
                return;
            case RigidShapeKind.Capsule:
                Edge(part.Points[0], part.Points[1]);
                return;
            case RigidShapeKind.Hull:
                foreach (var (from, to, _, _) in part.Shape.Hull!.Edges) Edge(part.Vertices[from], part.Vertices[to]);
                return;
        }
        var mesh = part.Shape.Mesh!;
        foreach (int index in MeshCollision.Near(part, min, max, ref _nearEdges))
        {
            var t = new MeshTriangle(part, index);
            for (int e = 0; e < 3; e++)
                // Only the first of the two triangles beside an edge asks for it.
                if ((mesh.Crests(index) & 1 << e) != 0 && !(mesh.Across(index, e) is >= 0 and var other && other < index)) Edge(t[e], t[(e + 1) % 3]);
        }

        void Edge(Vector3 from, Vector3 to)
        {
            var d = to - from;
            float start = 0, end = 1;
            for (int axis = 0; axis < 3; axis++)
            {
                if (d[axis] == 0)
                {
                    if (from[axis] < min[axis] || from[axis] > max[axis]) return;
                    continue;
                }
                float t0 = (min[axis] - from[axis]) / d[axis], t1 = (max[axis] - from[axis]) / d[axis];
                (start, end) = (MathF.Max(start, MathF.Min(t0, t1)), MathF.Min(end, MathF.Max(t0, t1)));
            }
            if (start > end) return;
            // The same places along the edge whatever part of it is near.
            int pieces = Math.Max(1, (int)MathF.Min(MathF.Ceiling(Length(d) / step), 4096));
            for (int k = (int)MathF.Ceiling(start * pieces - 1e-3f); k <= end * pieces + 1e-3f; k++) Into(id, part.Body, from + Scale(d, (float)k / pieces), radius, reach, seconds);
        }
    }

    // A place on a rigid body, with a radius, against the surface of a soft one.
    private void Into(int id, int rigid, Vector3 place, float radius, float reach, float seconds)
    {
        var b = _bodies[id];
        float room = radius + b.Design.Skin;
        if (!Nearest(b, place, reach + room, out int t, out var weights, out var normal, out float gap)) return;
        var triangles = b.Design.Triangles;
        Add(new()
        {
            Body = id, A = triangles[3 * t], B = triangles[3 * t + 1], C = triangles[3 * t + 2], WeightA = weights.X, WeightB = weights.Y, WeightC = weights.Z,
            Other = -1, Normal = -normal, Room = room
        }, rigid, place, false, gap - room, seconds);
    }

    // The surface nearest to a place, with the distance to it, which is negative inside. A body that something is too deep in lets it
    // pass, because no way out is right any more.
    private bool Nearest(Body b, Vector3 place, float reach, out int triangle, out Vector3 weights, out Vector3 normal, out float gap)
    {
        (triangle, weights, normal, gap) = (-1, default, default, 0);
        float deep = b.Design.Spacing, search = MathF.Max(reach, deep);
        var room = new Vector3(search);
        if (Apart(place - room, place + room, b.Min, b.Max)) return false;
        b.Fit();
        var triangles = b.Design.Triangles;
        float least = search * search, upright = -1;
        Vector3 on = default, face = default;
        foreach (int t in b.Tree.Find(place - room, place + room, ref _near))
        {
            Vector3 p = b.X[triangles[3 * t]].AsVector3(), q = b.X[triangles[3 * t + 1]].AsVector3(), r = b.X[triangles[3 * t + 2]].AsVector3();
            var n = RigidMath.Normalize(Cross(q - p, r - p));
            if (n == Vector3.Zero) continue;
            var c = GroundCollision.Closest(p, q, r, n, place, out _);
            var d = place - c;
            float distance = Dot(d, d), facing = MathF.Abs(Dot(n, d));
            // On an edge, the triangle that faces the place most tells which side it is on.
            if (distance > search * search || distance > least * 1.0001f || distance > least * .9999f && facing <= upright) continue;
            (least, upright, on, face, triangle) = (distance, facing, c, n, t);
        }
        if (triangle < 0) return false;
        gap = Length(place - on);
        bool inside = Dot(face, place - on) < 0;
        if (inside ? gap > deep : gap > reach) return false;
        normal = inside || gap < 1e-4f ? face : Scale(place - on, 1 / gap);
        if (inside) gap = -gap;
        Vector3 a = b.X[triangles[3 * triangle]].AsVector3(), u = b.X[triangles[3 * triangle + 1]].AsVector3() - a, v = b.X[triangles[3 * triangle + 2]].AsVector3() - a, w = on - a;
        float uu = Dot(u, u), uv = Dot(u, v), vv = Dot(v, v), wu = Dot(w, u), wv = Dot(w, v), size = uu * vv - uv * uv;
        if (!(size > 0)) return false;
        float y = Math.Clamp((vv * wu - uv * wv) / size, 0, 1), z = Math.Clamp((uu * wv - uv * wu) / size, 0, 1 - y);
        weights = new(1 - y - z, y, z);
        return true;
    }

    // The points of one soft body against the surface of another.
    private void TouchSoft(int id, int other, float seconds)
    {
        Body b = _bodies[id], o = _bodies[other];
        float room = b.Design.Skin + o.Design.Skin, reach = _travel[id] + _travel[other] + room;
        var grow = new Vector3(MathF.Max(reach, b.Design.Spacing));
        Vector3 min = b.Min - grow, max = b.Max + grow;
        var triangles = b.Design.Triangles;
        foreach (int i in o.Design.Surface)
        {
            var p = o.X[i].AsVector3();
            if (p.X < min.X || p.X > max.X || p.Y < min.Y || p.Y > max.Y || p.Z < min.Z || p.Z > max.Z) continue;
            if (!Nearest(b, p, reach, out int t, out var weights, out var normal, out float gap)) continue;
            Add(new()
            {
                Body = id, A = triangles[3 * t], B = triangles[3 * t + 1], C = triangles[3 * t + 2], WeightA = weights.X, WeightB = weights.Y, WeightC = weights.Z,
                Other = other, Point = i, Proxy = -1, Normal = -normal, Room = room
            }, -1, p, false, gap - room, seconds);
        }
    }

    private void AddPoint(int id, int point, int rigid, Vector3 place, Vector3 normal, float gap, float seconds) =>
        Add(new() { Body = id, A = point, WeightA = 1, Other = -1, Normal = normal, Room = _bodies[id].Design.Skin }, rigid, place, true, gap, seconds);

    private void Add(Touch touch, int rigid, Vector3 place, bool turns, float gap, float seconds)
    {
        var b = _bodies[touch.Body];
        touch.Allowed = MathF.Max(0, -gap);
        float friction;
        Vector3 speed = Scale(b.V[touch.A].AsVector3(), touch.WeightA);
        if (touch.WeightA < 1) speed += Scale(b.V[touch.B].AsVector3(), touch.WeightB) + Scale(b.V[touch.C].AsVector3(), touch.WeightC);
        if (touch.Other >= 0)
        {
            friction = _bodies[touch.Other].Material.Friction;
            speed -= _bodies[touch.Other].V[touch.Point].AsVector3();
        }
        else
        {
            var (_, _, motion, _, grip) = _world.SoftView(rigid);
            friction = grip;
            touch.Proxy = -1;
            touch.Place = place;
            if (motion != RigidMotion.Static)
            {
                touch.Proxy = Proxy(rigid, b);
                ref readonly var proxy = ref _proxies[touch.Proxy];
                var back = Conjugate(proxy.Rotation);
                touch.Place = Rotate(back, place - proxy.Center);
                if (turns) touch.Normal = Rotate(back, touch.Normal);
                touch.Turns = turns;
                speed -= proxy.Velocity + Cross(proxy.Spin, place - proxy.Center);
            }
        }
        touch.Friction = MathF.Sqrt(friction * b.Material.Friction);
        var normal = touch.Turns ? Rotate(_proxies[touch.Proxy].Rotation, touch.Normal) : touch.Normal;

        // Both directions of a pair of soft bodies share an entry, seen from the first one.
        bool soft = touch.Other >= 0;
        var key = soft ? (Math.Min(touch.Body, touch.Other), Math.Max(touch.Body, touch.Other), true) : (touch.Body, rigid, false);
        if (!_pairs.TryGetValue(key, out touch.Pair))
        {
            _pairs[key] = touch.Pair = _contacts.Count;
            _contacts.Add(new(key.Item1, key.Item2, soft, default, default, 0, 0));
        }
        ref var pair = ref CollectionsMarshal.AsSpan(_contacts)[touch.Pair];
        // Only what can meet within the tick counts as an approach.
        float approach = -Dot(speed, normal);
        if (gap <= approach * seconds) pair = pair with { Speed = MathF.Max(pair.Speed, approach) };
        if (_touchCount == _touches.Length) Array.Resize(ref _touches, 2 * _touchCount);
        _touches[_touchCount++] = touch;
    }

    private void Solve(ref Touch touch, float h, int step)
    {
        var b = _bodies[touch.Body];
        ref var a = ref b.X[touch.A];
        float easeA = b.Sleeping ? 0 : a.GetElement(3), easeB = 0, easeC = 0, wa = touch.WeightA, wb = touch.WeightB, wc = touch.WeightC;
        bool face = wa < 1;
        Vector3 at = a.AsVector3(), moved = at - b.Start[touch.A].AsVector3();
        if (face)
        {
            Vector3 p = b.X[touch.B].AsVector3(), q = b.X[touch.C].AsVector3();
            at = Scale(at, wa) + Scale(p, wb) + Scale(q, wc);
            moved = at - (Scale(b.Start[touch.A].AsVector3(), wa) + Scale(b.Start[touch.B].AsVector3(), wb) + Scale(b.Start[touch.C].AsVector3(), wc));
            if (!b.Sleeping) (easeB, easeC) = (b.X[touch.B].GetElement(3), b.X[touch.C].GetElement(3));
        }
        if (b.Sleeping) moved = default;
        float give = wa * wa * easeA + wb * wb * easeB + wc * wc * easeC;

        // Where the other side is, and how it moved in this step.
        Vector3 place = touch.Place, normal = touch.Normal, arm = default;
        Body? o = null;
        float easeO = 0;
        if (touch.Other >= 0)
        {
            o = _bodies[touch.Other];
            place = o.X[touch.Point].AsVector3();
            if (!o.Sleeping)
            {
                easeO = o.X[touch.Point].GetElement(3);
                moved -= place - o.Start[touch.Point].AsVector3();
            }
        }
        else if (touch.Proxy >= 0)
        {
            ref readonly var rigid = ref _proxies[touch.Proxy];
            arm = Rotate(rigid.Rotation, place);
            place = rigid.Center + arm + Cross(rigid.Turn, arm);
            if (touch.Turns) normal = Rotate(rigid.Rotation, normal);
        }
        // Bodies that overlap already part at a limited speed.
        float allowed = MathF.Max(0, touch.Allowed - MaxPushVelocity * h * step);
        float gap = Dot(normal, at - place) - touch.Room + allowed;
        if (gap >= 0) return;
        float all = give + easeO;
        if (touch.Proxy >= 0) all += Ease(_proxies[touch.Proxy], arm, normal);
        if (!(all > 0)) return;
        float push = -gap / all;
        var total = Scale(normal, push);
        touch.Impulse += push / h;
        b.Pressed += push / h;
        if (o is not null) o.Pressed += push / h;

        // Friction undoes the sliding of this step, as far as its share of the push goes.
        if (touch.Friction > 0)
        {
            if (touch.Proxy >= 0)
            {
                ref readonly var rigid = ref _proxies[touch.Proxy];
                moved -= Scale(rigid.Velocity + Cross(rigid.Spin, arm), h);
            }
            var slide = moved - Scale(normal, Dot(normal, moved));
            float distance = Length(slide);
            if (distance > 1e-9f)
            {
                var way = Scale(slide, 1 / distance);
                float around = give + easeO;
                if (touch.Proxy >= 0) around += Ease(_proxies[touch.Proxy], arm, way);
                total -= Scale(way, MathF.Min(distance / around, touch.Friction * push));
            }
        }

        var shift = new Vector4(total, 0).AsVector128();
        if (easeA > 0) a += shift * (wa * easeA);
        if (easeB > 0) b.X[touch.B] += shift * (wb * easeB);
        if (easeC > 0) b.X[touch.C] += shift * (wc * easeC);
        if (easeO > 0) o!.X[touch.Point] -= shift * easeO;
        else if (touch.Proxy >= 0) Push(ref _proxies[touch.Proxy], arm, -total, h);
    }

    private static float Ease(in RigidWorld.SoftProxy rigid, Vector3 arm, Vector3 along)
    {
        if (rigid.InverseMass == 0) return 0;
        var turn = Cross(arm, along);
        return rigid.InverseMass + Dot(turn, rigid.InverseInertia.Transform(turn));
    }

    // Sum up what each pair did.
    private void Report()
    {
        var contacts = CollectionsMarshal.AsSpan(_contacts);
        float deepest = 0;
        foreach (ref var touch in _touches.AsSpan(0, _touchCount))
        {
            var b = _bodies[touch.Body];
            var at = b.X[touch.A].AsVector3();
            if (touch.WeightA < 1) at = Scale(at, touch.WeightA) + Scale(b.X[touch.B].AsVector3(), touch.WeightB) + Scale(b.X[touch.C].AsVector3(), touch.WeightC);
            Vector3 place = touch.Place, normal = touch.Normal;
            if (touch.Other >= 0) place = _bodies[touch.Other].X[touch.Point].AsVector3();
            else if (touch.Proxy >= 0)
            {
                ref readonly var rigid = ref _proxies[touch.Proxy];
                place = rigid.Center + Rotate(rigid.Rotation, place);
                if (touch.Turns) normal = Rotate(rigid.Rotation, normal);
            }
            deepest = MathF.Max(deepest, touch.Room - Dot(normal, at - place));
            if (touch.Impulse == 0) continue;
            ref var pair = ref contacts[touch.Pair];
            if (touch.Body != pair.Body) normal = -normal;
            pair = pair with { Point = pair.Point + Scale(at, touch.Impulse), Normal = pair.Normal + Scale(normal, touch.Impulse), Impulse = pair.Impulse + touch.Impulse };
        }
        // Drop the pairs that only came close.
        int kept = 0;
        foreach (var pair in contacts)
        {
            if (pair.Impulse == 0) continue;
            contacts[kept++] = pair with { Point = Scale(pair.Point, 1 / pair.Impulse), Normal = RigidMath.Normalize(pair.Normal), Impulse = Length(pair.Normal) };
        }
        CollectionsMarshal.SetCount(_contacts, kept);
        _contacts.AddRange(_resting);
        Stats = Stats with { Contacts = _touchCount, MaxPenetration = deepest };
    }
}
