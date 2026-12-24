using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A stroke that glows now: its foot, how bright it is, its shape and the light that it leaves in the clouds.</summary>
internal readonly record struct Bolt(Vector3 Foot, float Height, float Flash, int Shape, float Distance, bool Hidden = false)
{
    public Vector4 Cloud => new(Foot.X, 560, Foot.Z, Flash * 1.15f);
}

internal static class Lightning
{
    public static List<Bolt> Now(ProjectGame game, float clock, Vector3 eye)
    {
        var list = new List<Bolt>();
        ref readonly var now = ref game.Now;
        if (now.StruckAt > 0 && Storm.Pulse(clock - now.StruckAt) is > .01f and var near)
        {
            // The one that takes the power goes into the mast.
            var mast = now.Ship.World(new(-68, 44.5f, 0));
            list.Add(new(mast, 420, 2.6f * near, 5, Vector3.Distance(eye, mast)));
        }
        foreach (ref readonly var stroke in now.Sky[..])
        {
            if (stroke.Power <= 0 || Storm.Pulse(clock - stroke.At) is not (> .01f and var pulse)) continue;
            var foot = new Vector3(stroke.Place.X, -4, stroke.Place.Y);
            list.Add(new(foot, 520, stroke.Power * pulse, stroke.Shape, Vector3.Distance(eye, foot), stroke.Hidden));
        }
        // The sea and the clouds know two of them.
        list.Sort((a, b) => b.Flash.CompareTo(a.Flash));
        return list;
    }

    /// <summary>The channel is a line that breaks in two again and again, with branches.</summary>
    public static void Draw(Scene scene, Mesh bar, in Bolt bolt, Vector3 eye)
    {
        var bars = new List<Instance>();
        int salt = 0, shape = bolt.Shape;
        float width = Max(.16f, bolt.Distance * .0011f);
        var light = new Vector4(new Vector3(11, 13, 18) * Min(bolt.Flash, 2.2f) * (1 + bolt.Distance / 1400), 1);
        Vector3 Off() => new(Plan.Chance(shape * 31 + 5, ++salt) - .5f, (Plan.Chance(shape * 31 + 6, salt) - .5f) * .5f, Plan.Chance(shape * 31 + 7, salt) - .5f);
        Grow(bolt.Foot + new Vector3((Plan.Chance(shape, 1) - .5f) * .6f, 1, (Plan.Chance(shape, 2) - .5f) * .6f) * bolt.Height, bolt.Foot, 7, width, true, light);
        scene.Batches.Add(new(bar, [.. bars]) { Passes = RenderPass.Color });

        void Grow(Vector3 a, Vector3 b, int depth, float wide, bool trunk, Vector4 color)
        {
            if (depth == 0)
            {
                var along = b - a;
                float length = along.Length();
                var z = along / length;
                var x = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(eye - a), z));
                var y = Vector3.Cross(z, x);
                bars.Add(new(new(x.X * wide, x.Y * wide, x.Z * wide, 0, y.X * wide, y.Y * wide, y.Z * wide, 0, along.X * 1.06f, along.Y * 1.06f, along.Z * 1.06f, 0,
                    (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1), color));
                return;
            }
            float reach = Vector3.Distance(a, b) * .19f;
            var middle = (a + b) / 2 + Off() * (2 * reach);
            Grow(a, middle, depth - 1, wide, trunk, color);
            Grow(middle, b, depth - 1, wide, trunk, color);
            if (trunk && depth is >= 2 and <= 5 && Plan.Chance(shape * 17 + depth, salt) > .45f)
                Grow(middle, middle + (b - a) * .55f + Off() * (3.4f * reach), Math.Max(depth - 2, 1), wide * .5f, false, color * .4f);
        }
    }
}

/// <summary>Spray, sparks, fire and lightning. Each one starts from a mark that the game left.</summary>
internal sealed class Effects
{
    private const float Glow = .16f;
    /// <summary>Heavy drops that rise with a burst of water and fall back.</summary>
    private static readonly ParticleEffect Drops = new()
    {
        Capacity = 420, Bursts = [new(0, 170), new(.1f, 140), new(.25f, 110)], Lifetime = new(1.4f, 3), Shape = ParticleShape.Box, ShapeSize = new(13, 1, 2.5f), Direction = new(0, 1, 0), Spread = .7f,
        Speed = new(8, 29), Drag = .25f, Size = new(.10f, .42f), SizeCurve = ParticleCurve.Line(1, .7f), Opacity = new(.8f, .7f, .4f, 0),
        StartColor = new(.8f, .86f, .9f), EndColor = new(.7f, .78f, .82f), Look = ParticleLook.Lit, Stretch = .035f
    };
    private static readonly ImpactEffect Boom = EffectLibrary.Explosion(85, floor: 0).Brighten(Glow), Sparks = EffectLibrary.Sparks(2.2f).Brighten(Glow * 1.6f), Snap = EffectLibrary.Sparks(1.1f).Brighten(Glow * 1.4f);
    private static readonly VisualEffect Fire = EffectLibrary.Fire(17, shadows: false).Brighten(Glow), Oil = EffectLibrary.Fire(9, shadows: false).Brighten(Glow), Smoke = EffectLibrary.Smoke(21, .05f);
    private readonly Mesh _bar = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Models.Assets.Surface("glow").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Fog = false }) };
    private readonly Mesh _spray = Models.Quad(Models.Assets.Surface("spray").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false }).With("billows", Ocean.Billows));
    /// <summary>A burst of water that Art/spray.glsl draws: where, when, which way with its lean, its form and its speed.</summary>
    private readonly record struct Burst(Vector3 At, float Start, Vector2 Way, float Form, float Speed);
    private const float Bow = -1, Veil = -2;
    private readonly List<Burst> _bursts = [];
    private readonly Dictionary<int, ParticleEmitter> _drops = [];
    private readonly List<VisualEmitter> _fires = [];
    private ImpactEffects _impacts = new();
    private int _take = -1, _seen;

    private Vector3 _look;

    /// <summary>The next picture starts without any of these effects.</summary>
    public void Forget() => _take = -1;

    public void Append(Scene scene, List<LocalLight> lamps, ProjectGame game, Vector3 eye, Vector3 look, bool inside, List<Bolt> bolts, in SeaState sea, float t)
    {
        _look = look;
        foreach (var bolt in bolts)
        {
            if (!bolt.Hidden) Lightning.Draw(scene, _bar, bolt, eye);
            if (bolt.Distance < 300) lamps.Add(LocalLight.Point(bolt.Foot + new Vector3(0, 6, 0), new Vector3(.62f, .74f, 1) * ((inside ? 180 : 4200) * bolt.Flash), 420) with { Scatter = .3f });
        }
        if (_take != game.Take || t < 1)
        {
            _drops.Clear();
            _bursts.Clear();
            _fires.Clear();
            _impacts = new();
            (_take, _seen) = (game.Take, 0);
        }
        var wind = new Vector3(-15, 0, 3);
        _impacts.Wind = wind * .5f;
        foreach (var mark in game.Marks)
        {
            if (mark.Id <= _seen) continue;
            _seen = mark.Id;
            Start(mark, wind);
        }
        foreach (int id in _drops.Keys.ToArray())
        {
            var drops = _drops[id];
            if (drops.Finished(t)) { _drops.Remove(id); continue; }
            drops.Advance(Max(t, drops.Start));
            drops.Draw(scene);
        }
        _bursts.RemoveAll(b => t - b.Start > 4.6f);
        foreach (var burst in _bursts) if (t > burst.Start) Water(scene, burst, eye, t - burst.Start);
        _impacts.Advance(t);
        lamps.AddRange(_impacts.Lights());
        _impacts.Draw(scene);
        Burn(scene, lamps, game, sea, wind, t);
    }

    private void Start(Mark mark, Vector3 wind)
    {
        float start = mark.Clock / 60f, size = mark.Size;
        uint seed = (uint)mark.Id * 13;
        var at = mark.At;
        var way = mark.Way;
        // White water in the air, and heavy drops around it.
        void Throw(float form, float lean, float fast, float drops, int count, float after = 0)
        {
            _bursts.Add(new(at, start + after, new Vector2(way.X, way.Z) * lean, form, fast));
            bool line = form > 0;
            var across = line ? form : form < 0 ? 12 : 3;
            _drops[mark.Id * 2 + (after > 0 ? 1 : 0)] = new(Drops with
            {
                Capacity = count, Bursts = [new(0, count * 2 / 5), new(.12f, count / 3), new(.3f, count / 4)],
                ShapeSize = Abs(way.X) > Abs(way.Z) && line ? new(2, 1, across) : new(across, 1, line ? 2 : 9), Direction = Vector3.Normalize(new Vector3(0, 1, 0) + (line ? way * lean : default)), Spread = line ? .5f : .75f,
                Stretch = drops < .4f ? .015f : .035f, Speed = new(8 * fast, 30 * fast), Size = new(.08f * drops, .34f * drops), Gravity = new(0, -9, 0)
            }, seed, at, start + after) { Wind = wind };
        }
        switch (mark.Kind)
        {
            case MarkKind.Slam:
                Throw(Bow, .62f, 1.05f + .62f * size, 1.3f, 900);
                // The gale tears the tops off and carries them to the bridge.
                if (size > .55f) _bursts.Add(new(at + new Vector3(0, 6, 0), start + .35f, new(way.X, way.Z), Veil, Min(size, 1.3f)));
                break;
            case MarkKind.Front: Throw(15, .16f, .80f + .50f * size, 1.1f, 700); break;
            case MarkKind.Side: Throw(13, .20f, .30f + .42f * size, .9f, 260); break;
            case MarkKind.Splash: Throw(0, .3f, .90f, .8f, 420); break;
            case MarkKind.Hull: Throw(0, .3f, 1, .8f, 420); break;
            case MarkKind.Rail: Throw(20, .55f, .46f * size, .20f, 900); break;
            case MarkKind.Snap: _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Snap); break;
            case MarkKind.Bang: if (size > .45f) _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Sparks); break;
            case MarkKind.Blast: _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Boom); break;
        }
    }

    /// <summary>One pane before the eye that just covers the burst.</summary>
    private void Water(Scene scene, in Burst burst, Vector3 eye, float age)
    {
        float flown = (1 - Exp(-.30f * age)) / .30f + .03f, s = burst.Speed, blown = age * age / (1.3f + age) * .8f;
        float reach = (burst.Form < 0 ? 30 : burst.Form * 1.15f + 1.5f * age) + s * (4 + 15 * flown);
        var middle = burst.At + new Vector3(-9, 0, 2) * blown + new Vector3(0, 9 * s * flown - 2.2f * age * age, 0) + new Vector3(burst.Way.X, 0, burst.Way.Y) * (burst.Form < 0 ? -14 : 7 * s * flown);
        var to = middle - eye;
        float distance = to.Length();
        if (distance > 1500) return;
        bool within = burst.Form == Veil || distance < reach * 1.25f;
        float near = within ? .25f : distance - reach, half = within ? .9f : near * reach / Sqrt(distance * distance - reach * reach) * 1.02f;
        var forward = distance > .01f ? to / distance : Vector3.UnitX;
        // Inside of the burst the pane has to face the view and not the burst.
        if (within) forward = _look;
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        var place = eye + forward * near;
        float wide = half * 2;
        scene.Batches.Add(new(_spray, [new(new(right.X * wide, right.Y * wide, right.Z * wide, 0, up.X * wide, up.Y * wide, up.Z * wide, 0, forward.X, forward.Y, forward.Z, 0, place.X, place.Y, place.Z, 1),
            new(burst.At, age))]) { Data = [new(burst.Way, burst.Form, burst.Speed)], Passes = RenderPass.Transparent });
    }

    /// <summary>The fire as the sea and the clouds see it: a place, and how bright it is.</summary>
    public static Vector4 Blaze(in Crossing now, float t)
    {
        float x = now.Ship.Place.X, burst = now.BlastAt > 0 ? Max(0, 1 - (t - now.BlastAt / 60f) / 2.4f) : 0;
        float power = (1 + .13f * Sin(t * 9.1f) + .09f * Sin(t * 14.7f + 1)) * (now.BlastAt > 0 ? 1.7f : 1) + 14 * burst * burst;
        return new(Tanker.Place.X - Tanker.Way.X * 20, 16, Tanker.Place.Y - Tanker.Way.Y * 20, power * Sea.Smooth(250, 420, x) * Sea.Smooth(2500, 2250, x));
    }

    /// <summary>The tanker burns from the start. After the blast the oil around it burns too.</summary>
    private void Burn(Scene scene, List<LocalLight> lamps, ProjectGame game, in SeaState sea, Vector3 wind, float t)
    {
        float x = game.Now.Ship.Place.X;
        if (x is < 250 or > 2500) return;
        var way = Tanker.Way;
        float blast = game.Now.BlastAt / 60f;
        if (_fires.Count == 0)
        {
            _fires.Add(new(Fire, 40, default, 0));
            _fires.Add(new(Fire, 41, default, 0));
            _fires.Add(new(Smoke, 42, default, 0));
        }
        if (game.Now.BlastAt > 0 && _fires.Count == 3)
        {
            for (int i = 0; i < 6; i++) _fires.Add(new(Oil, 50 + (uint)i, default, blast + .8f + .9f * i));
            _fires.Add(new(Smoke, 43, default, blast + 1.5f));
        }
        for (int i = 0; i < _fires.Count; i++)
        {
            var fire = _fires[i];
            Vector2 at = i switch
            {
                0 => Tanker.Place - way * 14, 1 => Tanker.Place - way * 55, 2 => Tanker.Place - way * 30, 9 => Tanker.Place + way * 8,
                _ => Tanker.Slick + new Vector2(Cos(i * 1.05f + .4f), Sin(i * 1.05f + .4f)) * (34 + 17 * (i % 3))
            };
            float water = Sea.Height(at, sea);
            fire.Position = new(at.X, i switch { 0 => 5, 1 => 17, 2 => 9, 9 => 6, _ => water + 1 }, at.Y);
            foreach (var layer in fire.Emitters) layer.Wind = wind * (layer.Effect.Heat.Max > 0 ? .35f : .8f);
            fire.Advance(Max(t, fire.Emitters[0].Start));
            fire.Draw(scene);
        }
        // One strong light for the whole blaze.
        float flicker = 1 + .16f * Sin(t * 9.1f) + .11f * Sin(t * 14.7f + 1), power = game.Now.BlastAt > 0 ? 1.7f : 1;
        lamps.Add(LocalLight.Point(new(Tanker.Place.X - way.X * 20, 14, Tanker.Place.Y - way.Y * 20), new Vector3(1, .42f, .10f) * (130 * flicker * power), 160));
        // The glow on the ship comes from a lamp that stays near her, so the smoke over the fire does not catch it.
        var ship = game.Now.Ship.Place;
        float far = Tanker.Distance(ship);
        if (far < 420)
        {
            var near = ship + Vector2.Normalize(Tanker.Place - ship) * Min(far * .5f, 75);
            lamps.Add(LocalLight.Point(new(near.X, 30, near.Y), new Vector3(1, .42f, .12f) * (900 * flicker * power * Sea.Smooth(420, 90, far)), 150));
        }
    }
}
