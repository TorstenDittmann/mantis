using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>What the ship meets: the tanker, the waterspouts, the buoys, and North Haven with its island.</summary>
internal sealed class Surroundings
{
    private static readonly MaterialState Dry = new() { Fog = true };
    private readonly Mesh[] _tanker = Models.Part("world", "tanker"), _quay = Models.Part("world", "quay"), _rock = Models.Part("world", "rock"), _pebble = Models.Part("world", "pebble"),
        _buoy = Models.Part("world", "buoy"), _breaker = Models.Part("world", "breaker"), _island = Models.Part("world", "island");
    private readonly Mesh[] _light = Lit("light"), _cap = Lit("cap"), _crane = Lit("crane"), _town = Lit("town");
    private readonly Mesh _spout;
    /// <summary>The rocks of the breakwaters in groups, and the middle of each group.</summary>
    private readonly (Vector2 Middle, Instance[] Rocks)[] _rocks;
    private readonly Instance[] _caps;
    private readonly List<Echo> _echoes = [];
    /// <summary>Buoys that mark the way: place and which side.</summary>
    private static readonly (Vector2 Place, bool Red)[] Buoys = [.. from x in new[] { 3560f, 3780, 4000 } from side in new[] { -1, 1 } select (new Vector2(x, side * (92 + (4000 - x) * .05f)), side < 0)];

    public Surroundings()
    {
        _spout = Models.Quad(Models.Assets.Surface("spout").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false })
            .With("billows", Ocean.Billows));
        var groups = new List<(Vector2, Instance[])>();
        var caps = new List<Instance>();
        int n = 0;
        foreach (var line in new[] { Harbour.North, Harbour.South })
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], b = line[i], way = Vector2.Normalize(b - a), side = new(-way.Y, way.X);
                float length = Vector2.Distance(a, b), turn = -Atan2(way.Y, way.X);
                for (float s = 5; s < length; s += 10) caps.Add(new(CreateRotationY(turn) * CreateTranslation(a.X + way.X * s, 0, a.Y + way.Y * s), Vector4.One));
                var rocks = new List<Instance>();
                float start = 0;
                for (float s = 0; s < length; s += 3.1f)
                {
                    if (s - start > 90)
                    {
                        groups.Add((a + way * ((start + s) / 2), [.. rocks]));
                        rocks.Clear();
                        start = s;
                    }
                    for (int k = 0; k < 6; k++, n++)
                    {
                        float off = (Plan.Chance(n, 31) - .5f) * 2, across = off * 17;
                        if (Abs(across) < 4.5f) across += across < 0 ? -4.5f : 4.5f;
                        var at = a + way * (s + 3 * Plan.Chance(n, 32)) + side * across;
                        float big = .75f + .75f * Plan.Chance(n, 33), y = 4.6f - .52f * Abs(across) + 1.2f * (Plan.Chance(n, 34) - .5f);
                        float shade = .30f + .20f * Plan.Chance(n, 35);
                        rocks.Add(new(CreateScale(big) * CreateFromYawPitchRoll(Plan.Chance(n, 36) * 6.28f, Plan.Chance(n, 37) * 6.28f, Plan.Chance(n, 38) * 6.28f) * CreateTranslation(at.X, y, at.Y), new(shade, shade, shade, 1)));
                    }
                }
                groups.Add((a + way * ((start + length) / 2), [.. rocks]));
            }
        (_rocks, _caps) = ([.. groups], [.. caps]);
    }

    /// <summary>The meshes of a node, with windows and lamps that glow without any other light.</summary>
    private static Mesh[] Lit(string node)
    {
        var glow = Models.Assets.Surface("glow").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), Dry);
        return [.. Models.Split("world", node).Select(p => p.Material is "window" or "lamp" ? Models.With(p.Mesh, glow) : p.Mesh)];
    }

    public void Append(Scene scene, List<LocalLight> lamps, ProjectGame game, Matrix4x4 ship, in SeaState sea, Vector3 eye, float t)
    {
        void Put(Mesh[] meshes, Matrix4x4 m, float glow = 1)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m, mesh.Shading is null ? Vector4.One : new(glow, glow, glow, 1))]));
        }
        ref readonly var now = ref game.Now;
        float x = now.Ship.Place.X;
        // The breaker on deck, with its light.
        var spot = Walker.Breaker;
        Put(_breaker, CreateRotationY(PI) * CreateTranslation(spot.X, Plan.Deck + 1.25f, -12.95f) * ship);

        if (x is > 100 and < 2700)
        {
            // The wreck wallows. The sea is too big for it to follow quickly.
            float lift = .45f * Sea.Height(Tanker.Place, sea with { Time = t - 1 });
            Put(_tanker, CreateRotationX(.05f * Sin(t * .37f)) * CreateRotationZ(.03f * Sin(t * .29f + 1)) * CreateRotationY(-Tanker.Heading) * CreateTranslation(Tanker.Place.X, lift - .5f, Tanker.Place.Y));
        }
        if (x is > 850 and < 3300 && now.Stage != Stage.Open)
            for (int i = 0; i < Spouts.Count; i++) Spout(scene, Spouts.Place(i, 0 * i + now.Clock), i, eye, x);
        foreach (var (place, red) in Buoys)
        {
            if (Abs(place.X - x) > 1000) continue;
            float y = Sea.Height(place, sea), lean = (Sea.Height(place + new Vector2(3, 0), sea) - y) / 3, tip = (Sea.Height(place + new Vector2(0, 3), sea) - y) / 3;
            var m = CreateRotationZ(Atan(lean) * .8f) * CreateRotationX(-Atan(tip) * .8f) * CreateTranslation(place.X, y - .9f, place.Y);
            var tint = red ? new Vector4(1, .35f, .3f, 1) : new Vector4(.22f, .9f, .45f, 1);
            foreach (var mesh in _buoy) scene.Batches.Add(new(mesh, [new(m, tint)]));
            bool on = (t + place.X * .01f) % 2.4f < .7f;
            if (on) lamps.Add(LocalLight.Point(Vector3.Transform(new Vector3(0, 7.4f, 0), m), (red ? new Vector3(1, .05f, .02f) : new(.05f, 1, .3f)) * 60, 42) with { Scatter = 1.2f });
        }
        if (x > 2900) Haven(scene, lamps, game, eye, t);
    }

    private void Haven(Scene scene, List<LocalLight> lamps, ProjectGame game, Vector3 eye, float t)
    {
        // Far rocks have fewer triangles and no shadows.
        foreach (var (middle, rocks) in _rocks)
        {
            float far = Vector2.Distance(middle, new(eye.X, eye.Z));
            foreach (var mesh in far < 330 ? _rock : _pebble) scene.Batches.Add(new(mesh, rocks) { StaticTransforms = true, Passes = far < 330 ? RenderPass.Both : RenderPass.Color });
        }
        foreach (var mesh in _cap) scene.Batches.Add(new(mesh, mesh.Shading is null ? _caps : [.. _caps.Select(c => c with { Color = new(5, 3.6f, 2, 1) })]) { StaticTransforms = true });
        Instance[] here = [new(Identity, Vector4.One)];
        foreach (var mesh in _island) scene.Batches.Add(new(mesh, here));
        foreach (var mesh in _town) scene.Batches.Add(new(mesh, mesh.Shading is null ? here : [new(Identity, new(3.2f, 3.2f, 3.2f, 1))]));
        var quays = new Instance[9];
        for (int i = 0; i < quays.Length; i++) quays[i] = new(CreateTranslation(4420 + 40 * i, 0, 78), Vector4.One);
        foreach (var mesh in _quay) scene.Batches.Add(new(mesh, quays));
        Instance[] cranes = [new(CreateTranslation(4490, 0, 78), Vector4.One), new(CreateTranslation(4590, 0, 78), Vector4.One), new(CreateTranslation(4690, 0, 78), Vector4.One)];
        foreach (var mesh in _crane) scene.Batches.Add(new(mesh, mesh.Shading is null ? cranes : [.. cranes.Select(c => c with { Color = new(9, 8, 6.4f, 1) })]));
        foreach (var crane in cranes) lamps.Add(LocalLight.Spot(crane.Model.Translation + new Vector3(0, 48, -8), new Vector3(1, .88f, .7f) * 2600, 130, -Vector3.UnitY, .5f, 1.05f, shadows: false) with { Scatter = .6f });
        for (int i = 0; i < 2; i++)
        {
            var head = (i == 0 ? Harbour.North : Harbour.South)[0];
            bool north = i == 0;
            foreach (var mesh in _light) scene.Batches.Add(new(mesh, [new(CreateTranslation(head.X, 0, head.Y), mesh.Shading is null ? Vector4.One : new(north ? 14 : 3, north ? 4 : 13, north ? 2 : 5, 1))]));
            var lamp = new Vector3(head.X, 24.6f, head.Y);
            lamps.Add(LocalLight.Point(lamp + new Vector3(-6, 0, 0), (north ? new Vector3(1, .15f, .06f) : new(.1f, 1, .35f)) * 300, 90) with { Scatter = 1 });
            float turn = t * .9f + i * 2.1f;
            foreach (float back in new[] { 0, PI }) lamps.Add(LocalLight.Spot(lamp, new Vector3(1, .90f, .7f) * 9000, 700, new(Cos(turn + back), -.02f, Sin(turn + back)), .02f, .075f) with { Scatter = 3, Specular = .3f });
        }
    }

    private void Spout(Scene scene, Vector2 place, int i, Vector3 eye, float ship)
    {
        const float Wide = 112, Top = 430;
        // They come down from the clouds as the ship gets near.
        float strength = Sea.Smooth(850, 1250, ship) * Sea.Smooth(3300, 3000, ship);
        var to = new Vector2(place.X - eye.X, place.Y - eye.Z);
        float distance = to.Length();
        if (strength <= 0 || distance > 2600) return;
        // One pane stands before the column and just covers it.
        float near = Max(distance - Wide, 1.2f);
        Vector3 forward = distance > 1 ? new(to.X / distance, 0, to.Y / distance) : Vector3.UnitX, right = new(-forward.Z, 0, forward.X);
        bool within = distance < Wide * 1.3f;
        float half = within ? near * 6 : near * Wide / Sqrt(distance * distance - Wide * Wide), low = within ? -near * 6 : (-16 - eye.Y) * near / (distance - Wide), high = within ? near * 6 : (Top - eye.Y) * near / (distance - Wide);
        var middle = eye + forward * near + new Vector3(0, (low + high) / 2, 0);
        var m = new Matrix4x4(right.X * half * 2, 0, right.Z * half * 2, 0, 0, high - low, 0, 0, forward.X, 0, forward.Z, 0, middle.X, middle.Y, middle.Z, 1);
        scene.Batches.Add(new(_spout, [new(m, new(place.X, place.Y, 1.7f * i + .4f, strength))]) { Passes = RenderPass.Transparent });
    }

    /// <summary>What the radar sees now.</summary>
    public ReadOnlySpan<Echo> Echoes(ProjectGame game, float t)
    {
        _echoes.Clear();
        ref readonly var now = ref game.Now;
        var ship = now.Ship.Place;
        foreach (ref readonly var box in game.Cargo.Boxes.AsSpan())
            if (box.Hold == Hold.Afloat && !box.Struck && Vector2.Distance(new(box.At.X, box.At.Z), ship) is > 60 and < Radar.Range) _echoes.Add(new(new(box.At.X, box.At.Z), 11, .75f));
        for (int i = -4; i <= 4; i++) _echoes.Add(new(Tanker.Place + Tanker.Way * (i * 20), 20, 1));
        if (now.Stage is Stage.Wrecks or Stage.Spouts) for (int i = 0; i < Spouts.Count; i++) _echoes.Add(new(Spouts.Place(i, now.Clock), 46, .85f));
        foreach (var line in new[] { Harbour.North, Harbour.South })
            for (int i = 1; i < line.Length; i++)
                for (float s = 0; s < 1; s += .1f) _echoes.Add(new(Vector2.Lerp(line[i - 1], line[i], s), 17, 1));
        foreach (var (place, _) in Buoys) _echoes.Add(new(place, 9, .9f));
        foreach (var wall in new[] { now.First, now.Second })
            if (wall.Height > 0 && now.Stage != Stage.Dark)
            {
                // A wall of water is a long line.
                Vector2 side = new(-wall.Way.Y, wall.Way.X), middle = wall.Way * wall.Crest + side * wall.Middle;
                for (int i = -16; i <= 16; i++) _echoes.Add(new(middle + side * (i * 24), 15, .95f - .02f * Abs(i)));
            }
        return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_echoes);
    }
}
