using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;
    private Interface? _interface;
    /// <summary>Another place to look from, for the tools in Art/.</summary>
    internal CameraPose? Spectator;

    /// <summary>The men move only while somebody watches.</summary>
    private void Watch() => _view?.Watch(this);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _view ??= new(this);
        var camera = Spectator ?? (_phase == Phase.Title || Morning > 0 ? Idle(blend) : Shot(blend));
        if (Spectator == null && aspect < 1.5f)
        {
            // Leave room beside the hunter for the landing point on squarer displays.
            float extra = Math.Clamp((1.5f - aspect) * .38f, 0, .22f);
            camera = camera with { FieldOfView = camera.FieldOfView + extra };
        }
        var scene = _view.Draw(this, camera, aspect, blend);
        if (Spectator == null) (_interface ??= new()).Draw(scene, this, aspect, blend);
        return scene;
    }

    /// <summary>Everything at once, so that no shader and no picture is missing when play needs it.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        _view ??= new(this);
        foreach (bool near in (bool[])[true, false])
        {
            var scene = _view.Draw(this, new(new(0, 1.6f, 5.8f), new(0, 2.6f, 0), 1.13f), aspect, 1, near ? 1 : 20);
            (_interface ??= new()).Prepare(scene, aspect);
            yield return scene;
        }
    }

    /// <summary>Behind the title a slow look through the hall, from the gallery down to the stairs.</summary>
    internal CameraPose Idle(float blend)
    {
        float t = (Tick - 1 + blend) / 60f, a = .35f * MathF.Sin(t * .07f);
        var eye = new Vector3(1.7f * MathF.Sin(a * 2), 1.9f + .25f * MathF.Sin(t * .11f), 5.6f - .5f * MathF.Cos(t * .05f));
        return new(eye, eye + Vector3.Normalize(new Vector3(-MathF.Sin(a) * .8f, .07f, -1)), 1.05f);
    }

    /// <summary>The camera between two ticks. It trembles when the creature is hurt or takes somebody.</summary>
    internal CameraPose Shot(float blend)
    {
        var (a, b) = (CameraBefore, Camera);
        var eye = Vector3.Lerp(a.Eye, b.Eye, blend);
        // A fast half-turn can collapse a linear blend to zero or flip the
        // horizon over a pole. Travel around the horizon along the short arc.
        float heading = Atan2(a.Way.X, -a.Way.Z);
        float change = Atan2(b.Way.X, -b.Way.Z) - heading;
        float yaw = heading + Atan2(Sin(change), Cos(change)) * blend;
        float pitch = float.Lerp(Asin(Math.Clamp(a.Way.Y, -1, 1)), Asin(Math.Clamp(b.Way.Y, -1, 1)), blend);
        var way = new Vector3(Sin(yaw) * Cos(pitch), Sin(pitch), -Cos(yaw) * Cos(pitch));
        // The chord of a wide orbit can cross the hunter. Pull back along
        // the same aim ray so a turn cannot turn into a one-frame close-up.
        // Respect low ceilings and the deliberate close shots during a catch.
        float pull = 1.3f - Vector3.Dot(_focus - eye, way);
        if (pull > 0 && _stage < .01f && _down < .01f)
        {
            float room = _shell.Cast(eye, -way, pull, .17f);
            eye -= way * Math.Clamp(room, 0, pull);
        }
        float t = Tick - 1 + blend, roll = 0;
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        void Shake(float much, float speed)
        {
            way += (right * Sin(t / 60 * speed) + Vector3.UnitY * Sin(t / 60 * speed * 1.23f + 1)) * much;
            roll += much * .8f * Sin(t / 60 * speed * .61f + 2);
        }
        float hit = t - _jarAt;
        if (hit is >= 0 and < 40) Shake(_jar * MathF.Min(1, hit / 2) * Exp(-hit * .13f), 47);
        float burn = float.Lerp(_signs.Before.Burn, _signs.Now.Burn, blend);
        if (burn > 0) Shake(.006f * burn, 71);
        if (_phase == Phase.Dead)
        {
            float d = (PhaseTicks - 1 + blend) / 60f;
            Shake(.03f * MathF.Min(1, d * 25) * Exp(-d * 1.6f), 43);
            eye.Y += .25f * Math.Clamp(d / 3, 0, 1);
            roll += .12f * Math.Clamp(d / 3, 0, 1);
        }
        // The endpoints can both clear a door jamb while their chord cuts it.
        eye = _shell.Free(eye, .12f);
        return new(eye, eye + way, float.Lerp(a.Fov, b.Fov, blend), roll);
    }

    private float _jar;
    private int _jarAt = -9999;
    /// <summary>Something heavy happened close by.</summary>
    private void Jar(float much) { if (much > _jar * MathF.Exp(-(Tick - _jarAt) * .13f)) (_jar, _jarAt) = (much, Tick); }
}

/// <summary>
/// Draws the house. A room is drawn only when an open way leads to it, and the lamps in those rooms are the only lights.
/// The moon and the lightning see the whole house as plain boxes.
/// </summary>
internal sealed class View
{
    private static readonly BatchBounds Lit = new(new(House.West + .4f, .35f, House.North + .4f), new(House.East - .4f, House.Attic - .4f, House.South - .4f));
    private static readonly Vector3 Dawn = Vector3.Normalize(new(.34f, .36f, -.87f));
    private static readonly Vector3 Flame = new(1, .61f, .27f);
    private readonly Scene _scene = new() { LocalShadowSize = 512, LocalShadowBudget = 36 };
    private readonly List<Batch>[] _rooms = [.. Enumerable.Range(0, 10).Select(_ => new List<Batch>())];
    private readonly List<Batch> _always = [];
    private readonly LiveLight _light = new(Lit, 1.9f) { Reach = 6 };
    private readonly ReflectionProbe _inside;
    private readonly (Mesh[] Parts, DynamicInstances Place)[] _items, _lamps;
    private readonly (Mesh Wood, Mesh Brass, DynamicInstances Place)[] _doors;
    private Cast? _cast;
    private Man[]? _castOf;
    private readonly Mesh[] _lantern;
    private readonly (Mesh Mesh, DynamicInstances Place)[] _heart;
    private readonly (Mesh Mesh, Mesh Shade, DynamicInstances Place, Vector3 At)[] _trees;
    private readonly Mesh _flame, _shards, _rope, _sky, _morning;
    private readonly Mesh[] _chandelier;
    private readonly DynamicInstances _flames = new(96), _pieces = new(48), _ropes = new(2), _hanging = new(1), _dome = new(1);
    private readonly Vector3[] _candles;
    private readonly EnvironmentMap _night, _dawn;
    private readonly bool[] _seen = new bool[10];
    private readonly ParticleEmitter[] _fire;
    private readonly Skin _skin = new(Assets.Load(typeof(ProjectGame).Assembly));

    public View(ProjectGame game)
    {
        Scenes.Prepare(Furnishing.All.Select(p => p.Model).Concat(Furnishing.Items.Select(i => i.Model)).Concat(Furnishing.Lamps.Where(l => l.Model != null).Select(l => l.Model!)).Append("chandelier").Append("lantern"));
        var m = new Joiner(5);
        Mansion.Build(m);
        _light.Add(m.Plain());
        var casters = new List<(Zone Zone, bool Large, Matrix4x4 Place, Mesh Mesh)>();
        foreach (var (zone, stuff, mesh) in m.Finish())
        {
            // Walls and floors throw their shadows as plain boxes.
            bool flat = stuff is Stuff.Paper or Stuff.Plaster or Stuff.Parquet or Stuff.Boards or Stuff.Tiles or Stuff.Slab or Stuff.Soil or Stuff.Soot;
            if (!flat && stuff != Stuff.Pane) casters.Add((zone, stuff != Stuff.Book, Identity, mesh));
            foreach (var part in zone == Zone.Hall && !flat ? Split(mesh) : [mesh]) _rooms[(int)zone].Add(Still(part, Identity) with { Passes = stuff == Stuff.Pane ? RenderPass.Transparent : RenderPass.Color, Id = $"{zone}-{stuff}".ToLowerInvariant() });
        }
        foreach (var (min, max, y, tone) in Carpets.All) Carpet(min, max, y, tone);
        float run = House.StairFoot - House.StairTop, up = House.Upper - House.Landing;
        _rooms[0].Add(Still(Mansion.Runner(new(0, 0, House.StairFoot), -1, 1.1f, House.Landing, run, 15, 0x5e1418, 0x8a7450), Identity) with { Passes = RenderPass.Color });
        foreach (float s in (float[])[-4.13f, 4.13f]) _rooms[0].Add(Still(Mansion.Runner(new(s, House.Landing, House.StairTop), 1, .48f, up, -House.StairTop, 10, 0x5e1418, 0x8a7450), Identity) with { Passes = RenderPass.Color });

        foreach (var piece in Furnishing.All)
            foreach (var mesh in Scenes.Load(piece.Model))
            {
                var extent = piece.Size.Max - piece.Size.Min;
                var batch = Still(mesh, piece.Place) with { Id = piece.Model, Passes = RenderPass.Color };
                _rooms[(int)piece.Zone].Add(batch);
                casters.Add((piece.Zone, MathF.Max(extent.X, extent.Y) * piece.Scale > .75f, piece.Place, mesh));
                if (piece.Bulk == Bulk.Block && MathF.Max(piece.Size.Max.X - piece.Size.Min.X, piece.Size.Max.Y) > 1 && mesh.IndexCount < 24000) _light.Add(batch);
            }
        Shadows(casters);
        var shell = new Joiner(1);
        foreach (var box in (ReadOnlySpan<PhysicsBox>)[.. House.Masonry, .. House.Slabs[2..]]) shell.Box(Stuff.Soot, box.Min, box.Max, Vector3.One);
        shell.Box(Stuff.Soot, new(-1.68f, 0, -.8f), new(1.68f, 1.2f, .0f), Vector3.One);
        _always.Add(Still(shell.Single(Stuff.Soot), Identity) with { Passes = RenderPass.Shadow, Id = "shell" });

        (Mesh[], DynamicInstances) Own(string model) => (Scenes.Load(model), new DynamicInstances(1));
        _items = [.. game.Items.Select(i => Own(i.Plan.Model))];
        _lamps = [.. Furnishing.Lamps.Select(l => l.Model is { } model ? Own(model) : ([], new DynamicInstances(1)))];
        _doors = [.. game.Doors.SelectMany(d =>
        {
            int tone = d.Front ? 0x5c4032 : 0x7c5a40;
            float wide = d.Hole.Width / (d.Front ? 2 : 1);
            var (wood, brass) = Mansion.Leaf(m, wide, d.Hole.Top - d.Hole.Bottom, tone, d.Front);
            return Enumerable.Range(0, d.Front ? 2 : 1).Select(_ => (wood, brass, new DynamicInstances(1)));
        })];
        foreach (var (wood, _, place) in _doors) _light.Add(place.Bind(Slab(wood)), Joiner.Tone(0x5c4032));
        _lantern = Scenes.Load("lantern");
        _heart = [(Heartbeat(), new DynamicInstances(1))];
        // They stand beyond the reach of every lamp, so their sway redraws only the shadows of the moon.
        _trees = [.. new (int Seed, Vector3 At)[] { (8, new(-4.2f, 0, -18.6f)), (3, new(-15.5f, 0, -18)), (5, new(-25, 0, -9)), (11, new(-26, 0, 2)), (6, new(5, 0, -18.5f)), (9, new(25, 0, 5)), (4, new(-10, 0, 18.5f)), (7, new(9.5f, 0, 18)) }
            .Select(t => (Tree: Mansion.Tree(m, t.Seed), t.At)).ToArray().AsParallel().AsOrdered().Select(t => (t.Tree, MeshReducer.ShadowProxy(t.Tree, .3f, .03f), new DynamicInstances(1), t.At))];
        _chandelier = Scenes.Load("chandelier");
        _candles = [.. Enumerable.Range(0, 18).Select(i => i < 6 ? new Vector3(.512f * Cos(i * Tau / 6), .1f, .512f * Sin(i * Tau / 6)) : new Vector3(.77f * Cos((i + .5f) * Tau / 12), -.07f, .77f * Sin((i + .5f) * Tau / 12)))];

        m.Turn(Stuff.Wax, default, 10, Vector3.One, false, (.0012f, -.004f), (.0045f, .001f), (.0068f, .008f), (.0062f, .016f), (.0036f, .027f), (.001f, .04f), (.0003f, .046f));
        var flame = m.Single(Stuff.Wax);
        _flame = new(flame.Vertices, flame.Indices) { Material = new(new(0, 0, 0, 1), 0, 1, new Vector3(1, .62f, .24f) * 16) };
        var dice = new Random(4);
        for (int i = 0; i < 46; i++)
        {
            float a = dice.NextSingle() * Tau, r = Sqrt(dice.NextSingle()) * .55f, size = .012f + .03f * dice.NextSingle() * dice.NextSingle();
            var turn = CreateFromYawPitchRoll(a * 3, .5f * (dice.NextSingle() - .5f), .5f * (dice.NextSingle() - .5f)) * CreateTranslation(Cos(a) * r, .006f, Sin(a) * r);
            Vector3 P(float x, float z) => Vector3.Transform(new(x * size, 0, z * size), turn);
            var n = Vector3.TransformNormal(Vector3.UnitY, turn);
            var tint = new Vector4(1);
            m.Triangle(Stuff.Wax, new(P(-1, -.6f), n, tint, default), new(P(1.1f, -.2f + dice.NextSingle() * .4f), n, tint, default), new(P(dice.NextSingle() - .5f, 1), n, tint, default));
        }
        var shards = m.Single(Stuff.Wax);
        _shards = new(shards.Vertices, shards.Indices) { Material = new(Vector4.One, 0, .07f) };
        m.Beam(Stuff.Book, default, Vector3.UnitY, .024f, .024f, new(.12f, .09f, .055f), .008f);
        _rope = m.Single(Stuff.Book);
        (_sky, _morning) = (Night.Dome(false), Night.Dome(true));
        _fire = Fire();

        (_night, _dawn) = (Night.Around(false), Night.Around(true));
        _inside = new(Night.Room(), new(0, 4.2f, 0), new(14, 4.4f, 7), .3f);
        _scene.ReflectionProbes.Add(_inside);
        _scene.LiveLight = _light;
    }

    private static ParticleEmitter[] Fire() => [new(EffectLibrary.Flames(.42f), 3, new(13.68f, .2f, 2.75f), 0), new(EffectLibrary.Embers(.4f), 5, new(13.68f, .25f, 2.75f), 0)];
    private static Batch Still(Mesh mesh, Matrix4x4 place) => new(mesh, [new(place, Vector4.One)]) { StaticTransforms = true };

    /// <summary>
    /// The furniture of a room throws its shadows as one plain mesh with a sixth of the triangles. The moon does not
    /// need the shadow of every cup, so small things have a mesh of their own that only the lamps see.
    /// </summary>
    private void Shadows(List<(Zone Zone, bool Large, Matrix4x4 Place, Mesh Mesh)> casters)
    {
        var plain = casters.Select(c => c.Mesh).Distinct().AsParallel().ToDictionary(m => m, m => MeshReducer.ShadowProxy(m, m.IndexCount > 1800 ? .16f : 1, .02f));
        foreach (var group in casters.GroupBy(c => (c.Zone, c.Large)))
        {
            var vertices = new List<Vertex>();
            var indices = new List<uint>();
            foreach (var (_, _, place, mesh) in group)
            {
                uint first = (uint)vertices.Count;
                foreach (var v in plain[mesh].Vertices) vertices.Add(v with { Position = Vector3.Transform(v.Position, place) });
                foreach (uint i in plain[mesh].Indices) indices.Add(first + i);
            }
            _rooms[(int)group.Key.Zone].Add(Still(new([.. vertices], [.. indices]), Identity) with { Passes = RenderPass.Shadow, Id = "shadows", ShadowCascades = group.Key.Large ? Batch.AllCascades : 0 });
        }
    }

    /// <summary>Cut a mesh into eighths, so that a lamp redraws only the part it reaches.</summary>
    private static IEnumerable<Mesh> Split(Mesh mesh) => mesh.Indices.Chunk(3).GroupBy(t =>
    {
        var p = mesh.Vertices[t[0]].Position;
        return (p.X > 0, p.Y > 3.9f, p.Z > 0);
    }).Select(part =>
    {
        var places = new Dictionary<uint, uint>();
        var vertices = new List<Vertex>();
        var indices = part.SelectMany(t => t).Select(i =>
        {
            if (places.TryGetValue(i, out uint k)) return k;
            vertices.Add(mesh.Vertices[i]);
            return places[i] = (uint)vertices.Count - 1;
        }).ToArray();
        return new Mesh([.. vertices], indices) { Material = mesh.Shading == null ? mesh.Material : null, Shading = mesh.Shading };
    });

    /// <summary>A box around a mesh, for the light that bounces.</summary>
    private static Mesh Slab(Mesh mesh)
    {
        Vector3 min = new(9), max = new(-9);
        foreach (var v in mesh.Vertices) (min, max) = (Vector3.Min(min, v.Position), Vector3.Max(max, v.Position));
        var j = new Joiner(1);
        j.Box(Stuff.Soot, min, max, Vector3.One);
        return j.Single(Stuff.Soot);
    }

    private void Carpet(Vector2 min, Vector2 max, float y, int tone)
    {
        Vector2 half = (max - min) / 2, mid = (min + max) / 2;
        bool runner = MathF.Min(half.X, half.Y) < .6f;
        // It lies in soft waves, and its edge has a thickness.
        int nx = Math.Max(2, (int)(half.X * 8)), nz = Math.Max(2, (int)(half.Y * 8));
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        Vector3 At(float u, float v)
        {
            float x = half.X * u, z = half.Y * v, rim = MathF.Min(half.X - Abs(x), half.Y - Abs(z));
            return new(mid.X + x, y + .012f + .004f * Sin(x * 3.1f + mid.X) * Sin(z * 2.3f) * MathF.Min(1, rim * 3), mid.Y + z);
        }
        var ground = new Vector4(Joiner.Tone(tone), 1);
        for (int j = 0; j <= nz; j++)
        for (int i = 0; i <= nx; i++)
        {
            float u = i * 2f / nx - 1, v = j * 2f / nz - 1;
            var n = Vector3.Normalize(Vector3.Cross(At(u, v + .01f) - At(u, v), At(u + .01f, v) - At(u, v)));
            vertices.Add(new(At(u, v), n, ground, new(half.X * u, half.Y * v)));
            if (i == 0 || j == 0) continue;
            uint k = (uint)vertices.Count - 1, up = k - (uint)nx - 1;
            indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
        }
        foreach (var (a, b, n) in ((Vector2, Vector2, Vector3)[])[(new(-1, -1), new(1, -1), -Vector3.UnitZ), (new(-1, 1), new(1, 1), Vector3.UnitZ), (new(-1, -1), new(-1, 1), -Vector3.UnitX), (new(1, -1), new(1, 1), Vector3.UnitX)])
        {
            uint k = (uint)vertices.Count;
            foreach (var e in (Vector2[])[a, b])
            foreach (float down in (float[])[0, .012f]) vertices.Add(new(At(e.X, e.Y) - new Vector3(0, down, 0), n, ground * .6f, new(half.X * e.X, half.Y * e.Y)));
            bool flip = Vector3.Dot(Vector3.Cross(vertices[(int)k + 1].Position - vertices[(int)k].Position, vertices[(int)k + 2].Position - vertices[(int)k].Position), n) < 0;
            indices.AddRange(flip ? [k, k + 2, k + 1, k + 1, k + 2, k + 3] : [k, k + 1, k + 2, k + 1, k + 3, k + 2]);
        }
        // Longer carpets run along Z in the picture.
        var mesh = new Mesh([.. vertices], [.. indices]) { Shading = Finishes.Carpet(half, runner, 0x8a7450) };
        _rooms[(int)House.At(new(mid.X, y + .5f, mid.Y))].Add(Still(mesh, Identity) with { Passes = RenderPass.Color, Id = "carpet" });
    }

    /// <summary>Mark every room that an open way joins to the eye.</summary>
    private void Find(ProjectGame game, Vector3 eye)
    {
        Array.Clear(_seen);
        _seen[(int)House.At(eye)] = true;
        _seen[(int)Zone.Outside] = true;
        for (int round = 0; round < 4; round++)
            foreach (var door in game.Doors)
            {
                if (door.Open < .004f && door.Before < .004f) continue;
                var (a, b) = ((int)door.Wall.Low, (int)door.Wall.High);
                // The boarded stairhead belongs to the kitchen.
                if (door.Front && !_seen[a] && !_seen[b]) continue;
                if (_seen[a] && a != (int)Zone.Outside || _seen[b] && b != (int)Zone.Outside) _seen[a] = _seen[b] = true;
            }
    }

    /// <param name="all">How far away to show the hunter in a picture of everything, or zero for the picture of the game.</param>
    public Scene Draw(ProjectGame game, CameraPose camera, float aspect, float blend, float all = 0)
    {
        var eye = _eye = camera.Eye;
        float seconds = (float)((game.Tick - 1 + blend) / 60.0);
        Find(game, eye);
        if (all > 0) Array.Fill(_seen, true);
        var storm = game.Storm;
        float flash = storm.Flash;
        _scene.ViewProjection = camera.ViewProjection(aspect, .04f, 260);
        // The night ends with the last of them.
        float day = game.Morning <= 0 ? 0 : Math.Clamp((game.Morning - 1 + blend) / 200f, .02f, 1);
        var sky = day > 0 ? Dawn : storm.Light;
        if (day > 0) flash = 0;
        _scene.Lighting = new(Lighting.DirectionalShadow(default, sky, 30), new(eye, seconds), new(sky, 1), default, default);
        _scene.SunLight = Vector3.Lerp(new Vector3(.34f, .5f, .82f) * .9f, new Vector3(.72f, .84f, 1) * 9, flash);
        if (day > 0) _scene.SunLight = new Vector3(1, .62f, .34f) * 4.2f * day;
        _scene.SunShadows = new() { Cascades = 2, Distance = 20, Resolution = 2048, Softness = .03f, ContactLength = .1f, CasterReach = 40 };
        _scene.Environment = day > 0 ? new(_dawn, Intensity: .1f + 2.4f * day) : new(_night, Intensity: 9 + 36 * flash);
        _scene.HdrExposure = float.Lerp(2.3f, .8f, day);
        _scene.AmbientOcclusion = new(.45f, 1.2f) { HalfResolution = true };
        _scene.Bloom = new(1.6f, .35f, .65f);
        _scene.Temporal = new(.9f);
        _scene.ClearColor = new(.002f, .003f, .005f, 1);
        _scene.ReflectionProbes[0] = _inside with { Intensity = .5f };
        _scene.Atmosphere = new()
        {
            Density = .012f, Falloff = .05f, Ambient = Vector3.Lerp(new Vector3(.006f, .008f, .012f) * (1 + 5 * flash), new(.03f, .028f, .03f), day), SunIntensity = float.Lerp(1.6f - 1.25f * flash, .3f, day), LocalLights = .12f, Distance = 28, Anisotropy = .5f, HalfResolution = true
        };

        _scene.Weather = new()
        {
            Rain = .8f * (1 - day), Wind = new(.35f, .3f), Streaks = 1, DropColor = new Vector3(.5f, .6f, .75f) * (.12f + 3 * flash), Wetness = .9f, Puddles = .4f, Lightning = 0,
            Shelters = [.. ((float[])[2.5f, House.Ceiling, 6.4f, House.Roof]).Select(y => new WeatherShelter(new(House.West - .15f, y, House.North - .15f), new(House.East + .15f, y + .1f, House.South + .15f)))]
        };

        Mood(game, blend);

        var batches = _scene.Batches;
        batches.Clear();
        batches.AddRange(_always);
        for (int i = 0; i < _rooms.Length; i++)
            if (_seen[i])
                batches.AddRange(_rooms[i]);
        _dome[0] = new(Identity, new(new Vector3(day > 0 ? .15f + .85f * day : 1 + 5 * flash), 1));
        batches.Add(_dome.Bind(day > 0 ? _morning : _sky, RenderPass.Color) with { Id = "sky" });
        foreach (var (mesh, shade, place, at) in _trees)
        {
            float sway = .008f * Sin(seconds * .9f + at.X) + .005f * Sin(seconds * 2.3f + at.Z);
            place[0] = new(CreateScale(1.35f) * CreateRotationZ(sway) * CreateRotationX(sway * .7f) * CreateTranslation(at), Vector4.One);
            batches.Add(place.Bind(mesh, RenderPass.Color) with { Id = "tree" });
            batches.Add(place.Bind(shade, RenderPass.Shadow) with { Id = "tree" });
        }
        Doors(game, blend, batches);
        Things(game, blend, batches);
        Lamps(game, eye, Vector3.Normalize(camera.Eye - camera.Target), seconds, blend, batches);
        Hang(game, blend, batches);
        Crowd(game, blend, eye, batches);
        if (all > 0)
        {
            _skin.Draw(_scene, game.Creature, 1, game.Creature.Place.At + new Vector3(0, all, 0));
            batches.Add(_pieces.Bind(_shards, RenderPass.Color));
            batches.Add(_dome.Bind(_morning, RenderPass.Color));
            foreach (var emitter in Fire()) { emitter.Advance(1); emitter.Draw(_scene); }
        }
        else _skin.Draw(_scene, game.Creature, blend, eye);
        foreach (var emitter in _fire) { if (_seen[(int)Zone.Drawing]) { emitter.Advance(seconds); emitter.Draw(_scene); } }
        return _scene;
    }


    /// <summary>The picture closes in with the light on its skin, goes black at the end, and warms in the morning.</summary>
    private void Mood(ProjectGame game, float blend)
    {
        float t = (game.PhaseTicks - 1 + blend) / 60f;
        var (was, now) = game.Signs;
        float hurt = float.Lerp(was.Hurt, now.Hurt, blend), burn = float.Lerp(was.Burn, now.Burn, blend), feast = float.Lerp(was.Feast, now.Feast, blend);
        _scene.Lens = new(Vignette: .34f + .42f * MathF.Max(hurt * .8f, burn));
        _scene.Grading = new(0, 0, 1 + .1f * burn + .12f * feast, .95f - .45f * hurt + .25f * feast);
        _scene.PostTint = game.Phase switch
        {
            Phase.Title => new Vector3(.62f) * Math.Clamp(t / 2.5f, 0, 1),
            Phase.Play => Vector3.Clamp(new Vector3(1, 1 - .20f * burn - .22f * feast, 1 - .42f * burn - .28f * feast), Vector3.Zero, Vector3.One) * (Math.Clamp(t / 1.4f, 0, 1) * (1 - .25f * hurt)),
            Phase.Dead => Vector3.Lerp(new Vector3(1, .78f, .5f), Vector3.Zero, Math.Clamp(t / 1.6f, 0, 1)),
            Phase.Dawn => Vector3.One * (game.Morning <= 0 ? Math.Clamp(1.75f - t, 0, 1) : Math.Clamp((game.Morning - 1 + blend) / 160f, 0, 1) * float.Lerp(1, .74f, Math.Clamp((game.Morning - 1 + blend) / 90f - 2, 0, 1))),
            Phase.Over => new Vector3(.74f),
            _ => null
        };
    }

    // ---- The men

    /// <summary>Called once a tick while there is a picture.</summary>
    public void Watch(ProjectGame game)
    {
        if (_castOf != game.Men) (_cast, _castOf) = (new(game), game.Men);
        _cast!.Tick(game);
    }

    private void Crowd(ProjectGame game, float blend, Vector3 eye, List<Batch> batches)
    {
        if (_cast == null || _castOf != game.Men) Watch(game);
        if (game.Phase == Phase.Title) return;
        foreach (var actor in _cast!.Actors)
            if (actor.Shown && _seen[(int)House.At(actor.Middle)] && !Inside(actor.Middle)) actor.Draw(_scene, blend, eye, _lantern, game.Men[actor.Number].Lit);
        // Whoever the camera is about to run through is not drawn.
        bool Inside(Vector3 middle) => MathF.Abs(eye.Y - middle.Y) < 1.2f && new Vector2(eye.X - middle.X, eye.Z - middle.Z).Length() < .62f;
        if (game.Heart.Taken) return;
        var (mesh, place) = _heart[0];
        float beat = game.PulseAt(blend);
        place[0] = new(CreateScale(1 + .09f * beat) * CreateTranslation(Vector3.Lerp(game.Heart.Before, game.Heart.At, blend)), Vector4.One);
        if (_seen[(int)House.At(game.Heart.At)]) batches.Add(place.Bind(mesh) with { Id = "heart" });
    }

    /// <summary>A clenched, wet thing that glows from within.</summary>
    private static Mesh Heartbeat()
    {
        const int n = 40;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        Vector3 P(float u, float v)
        {
            float a = u * Tau, b = v * PI;
            var d = new Vector3(Sin(b) * Cos(a), Cos(b), Sin(b) * Sin(a));
            float r = .062f * (1 + .28f * d.Y + .12f * Sin(d.X * 5 + d.Y * 3) + .05f * Sin(d.Z * 13 + d.Y * 9) + .04f * Sin(d.X * 21 - d.Z * 17));
            return d * r * new Vector3(1, 1.25f, .85f) + new Vector3(0, .07f, 0);
        }
        for (int j = 0; j <= n; j++)
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, v = j / (float)n;
            var p = P(u, v);
            var normal = Vector3.Cross(P(u, v + .01f) - p, P(u + .01f, v) - p);
            if (normal.Length() < 1e-9f || Vector3.Dot(normal, p - new Vector3(0, .07f, 0)) < 0) normal = -normal;
            normal = normal.Length() < 1e-9f ? Vector3.UnitY * (j < n / 2 ? 1 : -1) : Vector3.Normalize(normal);
            float vein = Exp(-Abs(Sin(u * 19 + Sin(v * 11) * 1.5f)) * 9);
            vertices.Add(new(p, normal, new(Vector3.Lerp(new(.32f, .012f, .012f), new(.12f, .01f, .05f), vein), 1), default));
            if (i == 0 || j == 0) continue;
            uint k = (uint)vertices.Count - 1, up = k - n - 1;
            indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .22f, new Vector3(1.1f, .06f, .03f)) };
    }

    /// <summary>The beams that the men carry through the house, and the light that falls back on them.</summary>
    private void Lanterns(ProjectGame game, float blend, float seconds, List<LocalLight> lights)
    {
        if (_cast == null || game.Phase == Phase.Title) return;
        foreach (var actor in _cast.Actors)
        {
            var man = game.Men[actor.Number];
            // Light only gets through open doors, and a room behind an open door is one that is drawn.
            if (!actor.Shown || !_seen[(int)House.At(actor.Middle)]) continue;
            int own = 1 << (actor.Number + 1);
            var at = actor.Light(blend);
            if (man.Lit)
            {
                var look = Vector3.Normalize(Vector3.Lerp(man.LookBefore, man.Look, blend));
                float flicker = 1 + .06f * (Noise(seconds * 8 + actor.Number * 13) - .5f), power = man.Who.Lamp * flicker;
                lights.Add(LocalLight.Spot(at + look * .09f, new Vector3(1, .74f, .42f) * 30 * power, 15, look, .24f, .56f, shadows: true) with { Scatter = 1, ShadowLayers = LocalLight.AllLayers & ~own });
                lights.Add(LocalLight.Point(at + new Vector3(0, .05f, 0) + look * .16f, Flame * 1.5f * power, 3.4f) with { Scatter = 0 });
            }
            int shot = game.Tick - man.Shot;
            if (shot is >= 0 and < 5) lights.Add(LocalLight.Point(man.Chest + man.Ahead * .7f + new Vector3(0, .25f, 0), new Vector3(1, .7f, .35f) * 150 / (1 + shot * shot), 14, shadows: true) with { Scatter = 2 });
        }
        if (!game.Heart.Taken && _seen[(int)House.At(game.Heart.At)]) lights.Add(LocalLight.Point(Vector3.Lerp(game.Heart.Before, game.Heart.At, blend) + new Vector3(0, .22f, 0), new Vector3(1, .06f, .03f) * (1.2f + 2.4f * game.PulseAt(blend) + 6 * game.Heart.Burned), 4) with { Scatter = 1 });
    }

    private Vector3 _eye;
    private void Doors(ProjectGame game, float blend, List<Batch> batches)
    {
        int k = 0;
        foreach (var door in game.Doors)
        {
            bool seen = _seen[(int)door.Wall.Low] && door.Wall.Low != Zone.Outside || _seen[(int)door.Wall.High] && door.Wall.High != Zone.Outside;
            for (int leaf = 0; leaf < (door.Front ? 2 : 1); leaf++)
            {
                var (wood, brass, place) = _doors[k++];
                float open = float.Lerp(door.Before, door.Open, blend);
                var pose = door.Leaf(open);
                var at = pose.Matrix;
                if (leaf == 1)
                    // The other half hangs at the far side and mirrors the first.
                    at = CreateScale(-1, 1, 1) * CreateFromQuaternion(Quaternion.Conjugate(door.Leaf(open).Turn)) * CreateTranslation(door.Wall.Point(door.Hole.To, door.Hole.Bottom));
                if (door.Jolt > .01f) at = CreateRotationX(door.Jolt * .03f * Sin(door.Jolt * 40)) * at;
                place[0] = new(at, Vector4.One);
                if (!seen) continue;
                // An open leaf right before the camera would be all there is to see.
                var middle = Vector3.Transform(new Vector3(.55f, 1.1f, 0), at);
                if (open > .5f && MathF.Abs(_eye.Y - middle.Y) < 1.3f && new Vector2(_eye.X - middle.X, _eye.Z - middle.Z).Length() < .75f) continue;
                batches.Add(place.Bind(wood) with { Id = door.Name });
                batches.Add(place.Bind(brass) with { Id = door.Name });
            }
        }
    }

    private void Things(ProjectGame game, float blend, List<Batch> batches)
    {
        int piles = 0;
        void Pile(Vector3 at, Vector3 tint, float size)
        {
            if (piles < _pieces.Count) _pieces[piles++] = new(CreateScale(size) * CreateRotationY(at.X * 7) * CreateTranslation(at + new Vector3(0, .002f, 0)), new(tint, 1));
        }
        for (int i = 0; i < game.Items.Length; i++)
        {
            var item = game.Items[i];
            if (item.Broken)
            {
                Pile(item.Now.At, item.Plan.Model switch { "bottle" => new(.05f, .09f, .05f), "vase" or "whitevase" or "cup" => new(.6f, .6f, .56f), _ => new(.4f, .25f, .16f) }, .8f);
                continue;
            }
            var now = Pose.Lerp(item.Before, item.Now, blend);
            if (!_seen[(int)House.At(now.At + new Vector3(0, .1f, 0))]) continue;
            var (parts, place) = _items[i];
            place[0] = new(now.Matrix, Vector4.One);
            // What a hand holds sways with every step. Its shadow would redraw every lamp for nothing.
            foreach (var mesh in parts) batches.Add(place.Bind(mesh, item == game.Held ? RenderPass.Color : RenderPass.Both) with { Id = item.Name });
        }
        foreach (var lamp in game.Lamps)
            if (lamp.Broken) Pile(lamp.Shards, new(.35f, .3f, .2f), lamp.Plan.Name == "chandelier" ? 2.4f : 1);
        for (int i = piles; i < _pieces.Count; i++) _pieces[i] = new(CreateScale(0), Vector4.One);
        if (piles > 0) batches.Add(_pieces.Bind(_shards, RenderPass.Color) with { Id = "shards" });
    }

    private static float Noise(float t)
    {
        float i = Floor(t), f = t - i;
        static float H(float n) => (Sin(n * 127.1f) * 43758.55f % 1 + 1) % 1;
        return float.Lerp(H(i), H(i + 1), f * f * (3 - 2 * f));
    }

    private readonly List<(float Weight, LocalLight Light)> _sources = [];

    private void Lamps(ProjectGame game, Vector3 eye, Vector3 back, float seconds, float blend, List<Batch> batches)
    {
        _sources.Clear();
        int count = 0;
        void Burn(Vector3 at, float size, float glow, float seed)
        {
            if (count >= _flames.Count || glow < .02f) return;
            float t = seconds * 7 + seed, lean = .1f * (Noise(t * .8f) - .5f);
            _flames[count++] = new(CreateScale(size * (.92f + .16f * Noise(t)), size * (.55f + .5f * glow) * (.85f + .3f * Noise(t * 1.3f + 9)), size) * CreateRotationZ(lean) * CreateRotationX(lean * .7f) * CreateTranslation(at), Vector4.One);
        }
        for (int i = 0; i < game.Lamps.Length; i++)
        {
            var lamp = game.Lamps[i];
            var plan = lamp.Plan;
            if (!_seen[(int)plan.Zone]) continue;
            if (plan.Model != null && !lamp.Broken)
            {
                var (parts, place) = _lamps[i];
                place[0] = new(CreateScale(plan.Scale) * CreateTranslation(plan.At), Vector4.One);
                // Its own flame would throw the shadow of the lamp over the whole room.
                foreach (var mesh in parts) batches.Add(place.Bind(mesh, RenderPass.Color) with { Id = plan.Name });
            }
            if (lamp.Glow < .01f) continue;
            if (plan.Name == "chandelier")
                foreach (var c in _candles) Burn(lamp.Flame + c, 2.4f, lamp.Glow, c.X * 40);
            else if (plan.Model != null)
            {
                var flames = Model.All[plan.Model].Flames;
                if (flames.Length == 0) Burn(plan.At + new Vector3(0, .2f, 0), 1.4f, lamp.Glow, i * 7);
                else foreach (var f in flames) Burn(plan.At + f * plan.Scale, 1, lamp.Glow, f.X * 90 + i * 5);
            }
            float flicker = 1 + (.10f + .3f * lamp.Fear) * (Noise(seconds * 9 + i * 11) - .5f) + .06f * (Noise(seconds * 23 + i * 5) - .5f);
            if (plan.Name == "fire") flicker = 1 + .5f * (Noise(seconds * 7) - .5f);
            float power = plan.Power * lamp.Glow * flicker, far = Vector3.Distance(eye, lamp.Flame);
            var at = plan.Name == "fire" ? new Vector3(13.35f, .42f, 2.75f) : lamp.Flame + new Vector3(0, .09f, 0);
            _sources.Add((power / (1 + far * far * .06f), LocalLight.Point(at, Flame * power * 7, plan.Reach * 1.15f, shadows: true) with { Scatter = 1 }));
        }
        for (int i = count; i < _flames.Count; i++) _flames[i] = new(CreateScale(0), Vector4.One);
        if (count > 0) batches.Add(_flames.Bind(_flame, RenderPass.Color) with { Id = "flames" });
        _sources.Sort((a, b) => b.Weight.CompareTo(a.Weight));
        var lights = new List<LocalLight>();
        for (int i = 0; i < Math.Min(6, _sources.Count); i++) lights.Add(_sources[i].Light);
        Lanterns(game, blend, seconds, lights);
        // It sees in the dark: a cold gray that falls off with the distance.
        lights.Add(LocalLight.Point(eye + new Vector3(0, .5f, 0) + back * 1.2f, new Vector3(.42f, .60f, .86f) * 2.6f, 17) with { Scatter = 0, Specular = 0, Falloff = 1.2f });
        {
            // A rim on the creature alone, so that its shape never drowns in the room behind it.
            var you = Vector3.Lerp(game.Creature.PlaceBefore.At, game.Creature.Place.At, blend) + game.You.Up * .4f;
            var side = Vector3.Normalize(Vector3.Cross(back, Abs(back.Y) < .9999f ? Vector3.UnitY : Vector3.UnitZ));
            var up = Vector3.Cross(side, back);
            lights.Add(LocalLight.Point(you - back * 1.5f + side * .9f + up, new Vector3(.49f, .73f, 1) * 2.4f, 5) with { Scatter = 0, Layers = Skin.Layer });
            lights.Add(LocalLight.Point(you + back * 1.4f - side * 1.2f + up * .6f, new Vector3(.5f, .62f, .8f) * .3f, 5) with { Scatter = 0, Specular = .3f, Layers = Skin.Layer });
        }
        _scene.LocalLights = [.. lights];
    }

    /// <summary>The chandelier, and the rope that runs over the ceiling to its cleat on the gallery.</summary>
    private void Hang(ProjectGame game, float blend, List<Batch> batches)
    {
        if (!_seen[0]) return;
        float y = float.Lerp(game.Chandelier.Before, game.Chandelier.Y, blend);
        var top = House.Chandelier with { Y = y };
        _hanging[0] = new(CreateScale(Chandelier.Scale) * CreateRotationZ(game.Chandelier.Down ? .22f : 0) * CreateTranslation(top), Vector4.One);
        foreach (var mesh in _chandelier) batches.Add(_hanging.Bind(mesh) with { Id = "chandelier" });
        Matrix4x4 Span(Vector3 a, Vector3 b)
        {
            var along = b - a;
            var x = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitZ));
            var z = Vector3.Normalize(Vector3.Cross(x, along));
            return new(x.X, x.Y, x.Z, 0, along.X, along.Y, along.Z, 0, z.X, z.Y, z.Z, 0, a.X, a.Y, a.Z, 1);
        }
        var hook = House.Chandelier with { Y = House.Roof - .1f };
        if (game.Chandelier.Cut) { _ropes[0] = new(Span(top, top + new Vector3(.02f, .5f, 0)), Vector4.One); _ropes[1] = new(CreateScale(0), Vector4.One); }
        else { _ropes[0] = new(Span(top, hook), Vector4.One); _ropes[1] = new(Span(House.Cleat, hook + new Vector3(-.1f, 0, 0)), Vector4.One); }
        batches.Add(_ropes.Bind(_rope) with { Id = "rope" });
    }
}
