using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Reef
{
    private sealed class Colony(Mesh mesh)
    {
        public readonly List<Instance> Items = [];
        private readonly List<Instance> _visible = [];
        private readonly Swarm _copies = new();
        private readonly List<BatchBounds> _boxes = [];

        // Compute each placement's actual box once. The sponges and plate corals
        // are much narrower than a cube twice their height.
        private readonly InstanceBlocks _local = InstanceBlocks.Of(new Batch(mesh, [new(Identity, Vector4.One)]));
        public void Add(Instance item)
        {
            Items.Add(item);
            var min = _local.Min(0);
            var max = _local.Max(0);
            var center = Vector3.Transform((min + max) * .5f, item.Model);
            var radius = (max - min) * .5f;
            Vector3 Axis(int i) => Vector3.Abs(item.Model.GetRow(i).AsVector3());
            var extent = radius.X * Axis(0) + radius.Y * Axis(1) + radius.Z * Axis(2);
            _boxes.Add(new(center - extent, center + extent));
        }

        public void Draw(Scene scene, Vector3 eye)
        {
            _visible.Clear();
            for (int i = 0; i < Items.Count; i++)
            {
                var box = _boxes[i];
                if (!Geometry.Visible(box.Min, box.Max, scene.ViewProjection)) continue;
                var item = Items[i];
                float distance = Vector3.Distance(item.Model.Translation, eye);
                float fog = Math.Clamp((distance - 6) / 18, 0, 1);
                var color = Vector4.Lerp(item.Color, Color(0x0e809f), fog);
                _visible.Add(new(item.Model, color));
            }
            _copies.Draw(scene, mesh, _visible);
        }
    }

    private readonly Dictionary<Mesh, Colony> _garden = [];
    private readonly Mesh _stone = Boulder();
    private readonly Mesh _cliff;
    private readonly Mesh _plate = Shelf();
    private readonly Mesh _sponge;
    private readonly Mesh _clam;
    private readonly Mesh _fan;
    private readonly Mesh _leaf = Frond();

    public Reef()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var manta = assets.Rig("manta");
        _ray = manta.CreatePose();
        _disc = manta.FindBone("Disc");
        _crest = assets.Mesh("crest");
        var fish = assets.Mesh("bannerfish");
        _fish = [new(fish), new(fish), new(fish), new(fish)];
        _sponge = SunWash(assets.Mesh("vase"));
        _fan = SunWash(assets.Mesh("staghorn"));
        _clam = SunWash(assets.Mesh("clam"));
        _cliff = assets.Mesh("outcrop");

        // Leave a meandering blue channel in the lee of the outer reef.
        for (int i = 0; i < 56; i++)
        {
            float a = i * Tau / 56;
            float r = Range(21, 29);
            var p = new Vector3(Cos(a) * r, 0, Sin(a) * r);
            float h = Range(1.81f, 4.26f) + 1.78f * Sin(a * 8);
            Place(_cliff, p, new(Range(2, 5), h, Range(2, 5)), 0x44a5bb, a);
            for (int j = 0; j < 3; j++)
                Place(_cliff, p + new Vector3(Range(-2, 2), 0, Range(-2, 2)), new(1.6f, h * Range(1, 2), 1.6f),
                    0x328aaf, a, Range(-.18f, .18f));
        }
        for (int i = 0; i < 47; i++)
        {
            float a = i * 2.4f, r = i switch
            {
                < 6 => Range(.5f, 2.6f),
                < 17 => Range(3.2f, 5.5f),
                _ => Range(11.8f, 16.7f)
            };
            Atoll(Cos(a) * r, Sin(a) * r, Range(.66f, 1.32f));
        }
        for (int i = 0; i < 170; i++)
        {
            float a = i * 2.39f, r = Range(1, 17), size = Range(.07f, .57f);
            float x = Cos(a) * r, z = Sin(a) * r;
            var p = new Vector3(x, Bed(x, z), z);
            Place(_stone, p, new(size, size * .72f, size * 1.41f), 0x336676, a);
            if (i % 3 == 1)
                Place(_leaf, p, new(size * 1.2f), 0x35ba95, a);
        }
        ShadeBed();
    }

    private void Atoll(float x, float z, float size)
    {
        var anchor = new Vector3(x, Bed(x, z) - .16f, z);
        int hue = _rng.Next(3) switch { 0 => 0xff7086, 1 => 0xe682ff, _ => 0xffac73 };
        for (int i = 0; i < 5; i++)
        {
            float a = i * 2.4f, d = i == 0 ? 0 : Range(.7f, 1.69f);
            var p = anchor + new Vector3(d * Cos(a), 0, d * Sin(a)) * size;
            float height = (i == 0 ? 1.86f : Range(.4f, 1.33f)) * size;
            float radius = Range(.76f, 1.16f) * size;
            Place(_stone, p, new(radius, height, radius), 0x244965, a, Range(-.24f, .24f));
            var top = p + Vector3.UnitY * height * .81f;
            float crown = Range(.47f, .89f) * size;
            if (i <= 1)
            {
                Place(_fan, top, new(crown), hue, Range(-1.14f, .71f), Range(-.34f, .34f));
                for (int j = 0; j < 4; j++)
                {
                    float s = crown * Range(.59f, .98f);
                    var q = top + new Vector3(Range(-.38f,.38f), -.12f, Range(.12f,.39f)) * radius;
                    Place(_sponge, q, new(s * .67f, s * Range(1, 1.6f), s * .67f), 0xfff9e1, a, Range(-.48f,.48f));
                }
            }
            else if (i == 2)
            {
                // The outer ledges have room for an open shell beside the rock.
                if (d > 1.12f)
                    Place(_clam, top + Vector3.UnitY * height * .16f, new(crown), 0xffffff, x, -.126f);
                else
                    Place(_leaf, top, new(crown), 0x27b8a2, a);
            }
            else
            {
                for (int j = 0; j < 5; j++)
                {
                    float b = a + 2.4f * j;
                    float scale = crown * Range(.6f, 1.09f);
                    var q = top + new Vector3(.38f * Cos(b), .075f * j, .38f * Sin(b)) * radius;
                    Place(_plate, q, new(scale), i == 3 ? 0xc965a0 : 0xf07254, b, Range(-.23f,.23f));
                }
            }
        }
    }

    private void Place(Mesh mesh, Vector3 p, Vector3 size, int color, float yaw, float roll = 0)
    {
        if (!_garden.TryGetValue(mesh, out var colony)) _garden[mesh] = colony = new(mesh);
        var transform = CreateScale(size) * CreateFromYawPitchRoll(yaw, 0, roll) * CreateTranslation(p);
        colony.Add(new(transform, Color(color)));
    }

    // Bake shallow-water fill into the stationary animals. Keep imported meshes
    // immutable so that starting another loop never compounds the lighting.
    private static Mesh SunWash(Mesh mesh)
    {
        var vertices = mesh.Vertices.ToArray();
        foreach (ref var v in vertices.AsSpan())
        {
            var p = v.Position;
            float light = .63f + .41f * p.Y + .29f * Max(0, Vector3.Dot(v.Normal, Sun));
            float glint = Ripple(1.7f * p.X + p.Y, 1.9f * p.Z + p.Y, 0) * .37f * Max(0, p.Y);
            var tint = v.Color * light + new Vector4(.67f, .91f, 1, 0) * glint;
            v = v with { Normal = default, Color = tint with { W = 1 } };
        }
        return new(vertices, mesh.Indices);
    }

    private static Mesh Boulder() => Grid(11, 7, (u, v) =>
    {
        float a = u * Tau, y = (v - .5f) * PI;
        float r = Cos(y) * (1 + .18f * Sin(a * 3 + y * 5) + .13f * Sin(a * 8 - y));
        return new(r * Cos(a), Sin(y), r * Sin(a));
    }, p =>
    {
        float l = .51f + .39f * Max(0, Vector3.Dot(p, Sun)) + p.Y * .26f;
        return new(l, l * (1 + .39f * p.Y), l * 1.14f, 1);
    }, (u, v) => new(.501f + u * .498f, .001f + .496f * v));

    private static Mesh Shelf() => Grid(24, 7, (u, v) =>
    {
        float a = u * Tau;
        float r = v * (.84f + .07f * Sin(a * 5) + .069f * Sin(a * 9));
        return new(r * Sin(a), v * v * .27f + .056f * Cos(a * 7) * v, r * Cos(a));
    }, p => new Vector4(.39f, .18f, .44f, 1) + new Vector4(1.24f, 1.14f, 1.48f, 0) * p.Length()
        + new Vector4(.37f, .89f, 1.05f, 0) * Math.Clamp((p.Length() - .72f) * 8, 0, 1),
        (u,v) => new(.501f + u*.498f, .501f + .496f*v));

    private static Mesh Frond() => Grid(2, 36, (u, v) =>
    {
        float s = v * 6, y = s - MathF.Floor(s);
        float a = MathF.Floor(s) * 2.399f;
        float w = (u - .5f) * .31f * Sin(y * PI);
        return new(w * Cos(a) + .5f * y * Sin(a) + .16f * Sin(y * Tau),
            y * (1.24f + .19f * Cos(a * 3)), .44f * y * Cos(a) - w * Sin(a));
    }, p => Vector4.Lerp(Color(0x162776), Color(0xaafba8), p.Y));
}
