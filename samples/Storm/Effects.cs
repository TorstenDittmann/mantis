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
    private static readonly ImpactEffect Boom = EffectLibrary.Explosion(85, floor: 0).Brighten(Glow), Burnt = EffectLibrary.Explosion(9).Brighten(Glow), Sparks = EffectLibrary.Sparks(2.2f).Brighten(Glow * 1.6f), Snap = EffectLibrary.Sparks(1.1f).Brighten(Glow * 1.4f);
    private static readonly VisualEffect Fire = EffectLibrary.Fire(17, shadows: false).Brighten(Glow), Oil = EffectLibrary.Fire(9, shadows: false).Brighten(Glow), Smoke = EffectLibrary.Smoke(21, .05f);
    /// <summary>Flames on the deck. The air drags them along with the ship.</summary>
    private static readonly VisualEffect Deck = Blazing(1.05f, 40, true), High = Blazing(1.5f, 42, false);
    private static VisualEffect Blazing(float size, float rate, bool smoke) => new VisualEffect
    {
        Layers =
        [
            new(EffectLibrary.Haze(size) with { Drag = 6 }, new(0, 1.6f, 0)),
            new(new ParticleEffect
            {
                Capacity = 90, Rate = smoke ? 26 : 6, Lifetime = new(1.4f, 2.6f), Shape = ParticleShape.Disc, ShapeSize = new(.7f), Spread = .5f, Speed = new(1, 2), Gravity = new(0, 11, 0), Drag = 5.5f, Size = new(1.1f, 1.8f),
                SizeCurve = new(.7f, 1.5f, 2.3f, 3), Opacity = new(0, .5f, .28f, 0), StartColor = new(.05f, .045f, .04f), EndColor = new(.10f, .10f, .10f), Look = ParticleLook.Puff, Erosion = .75f, Billows = 2
            }, new(0, 1.7f, 0)),
            new(EffectLibrary.Flames(size) with { Capacity = 110, Rate = rate, ShapeSize = new(.45f * size), Gravity = new(0, 15, 0), Drag = 7.5f, Stretch = .2f }, new(0, .1f, 0)),
            new(EffectLibrary.Embers(size) with { Drag = 4, Gravity = new(0, 9, 0) }, new(0, .8f, 0))
        ]
    }.Brighten(Glow * .55f);
    /// <summary>Burning drops that fall from the tank over the walk, and the steam where a wave meets the fire.</summary>
    private static readonly VisualEffect Drip = new VisualEffect
    {
        Layers = [new(EffectLibrary.Flames(.34f) with { Capacity = 60, Rate = 44, Lifetime = new(.62f, .74f), ShapeSize = new(.05f), Speed = new(.1f, .4f), Gravity = new(0, -34, 0), Drag = 7.5f, Stretch = .5f, SizeCurve = new(.7f, .8f, .9f, 1), Opacity = new(.7f, .8f, .8f, .5f) }, default)]
    }.Brighten(Glow * .7f);
    private static readonly VisualEffect Steam = new()
    {
        Layers =
        [
            new(new ParticleEffect
            {
                Capacity = 150, Rate = 105, Lifetime = new(1.1f, 2.4f), Shape = ParticleShape.Disc, ShapeSize = new(.9f), Spread = .8f, Speed = new(1.5f, 4), Gravity = new(0, 9, 0), Drag = 5, Size = new(.7f, 1.3f),
                SizeCurve = new(.5f, 1.5f, 2.6f, 3.6f), Opacity = new(0, .55f, .30f, 0), StartColor = new(.46f, .45f, .43f), EndColor = new(.34f, .35f, .37f), Look = ParticleLook.Puff, Erosion = .7f, Billows = 1.8f, SoftDistance = .4f
            }, new(0, .3f, 0))
        ]
    };
    /// <summary>Foam from the extinguisher. The wind of this emitter is the way of the jet.</summary>
    private static readonly ParticleEffect Jet = new()
    {
        Capacity = 170, Rate = 110, Lifetime = new(.45f, .95f), Shape = ParticleShape.Sphere, ShapeSize = new(.04f), Spread = 1, Speed = new(1.5f, 10), Drag = 8, Size = new(.14f, .30f), SizeCurve = new(.4f, 2.6f, 5.5f, 8),
        Opacity = new(.42f, .40f, .20f, 0), StartColor = new(.52f, .55f, .57f), EndColor = new(.46f, .49f, .50f), Look = ParticleLook.Puff, Erosion = .6f, Billows = 1.6f, SoftDistance = .25f
    };
    private readonly VisualEmitter?[] _deck = new VisualEmitter?[Fires.Count], _high = new VisualEmitter?[Fires.Count], _drip = new VisualEmitter?[Fires.Count], _steam = new VisualEmitter?[Fires.Count];
    private readonly int[] _lit = new int[Fires.Count], _wet = new int[Fires.Count];
    private readonly Mesh _foam = Drop();
    private ParticleEmitter? _jet;
    private float _jetEnds;
    private readonly Mesh _chunk = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .9f) };
    private readonly Mesh _bar = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Models.Assets.Surface("glow").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Fog = false }) };
    private readonly Mesh _veil = Models.Quad(Models.Assets.Surface("veil").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false }).With("billows", Ocean.Billows));
    private readonly Splash _side = new("splash-side.png"), _bow = new("splash-bow.png");
    /// <summary>How the water was thrown: at the side of the ship, at both sides of her bow, or by something that fell into the sea.</summary>
    private enum Form { Side, Bow, Fall }
    /// <summary>Water in the air. On the ship the place is in her own frame, so the water moves with her.</summary>
    private readonly record struct Burst(Form Form, Vector3 At, float Turn, float Start, float Size, float Strength, float Seed);
    private readonly record struct Veil(Vector3 At, float Start, Vector2 Way, float Power);
    private readonly List<Burst> _bursts = [];
    private readonly List<Veil> _veils = [];
    private readonly List<VisualEmitter> _fires = [];
    private ImpactEffects _impacts = new();
    private int _take = -1, _seen;

    /// <summary>The next picture starts without any of these effects.</summary>
    public void Forget() => _take = -1;

    public void Append(Scene scene, List<LocalLight> lamps, ProjectGame game, in Matrix4x4 ship, Vector3 eye, Vector3 look, bool inside, List<Bolt> bolts, in SeaState sea, float t, float blend)
    {
        foreach (var bolt in bolts)
        {
            if (!bolt.Hidden) Lightning.Draw(scene, _bar, bolt, eye);
            if (bolt.Distance < 300) lamps.Add(LocalLight.Point(bolt.Foot + new Vector3(0, 6, 0), new Vector3(.62f, .74f, 1) * ((inside ? 180 : 4200) * bolt.Flash), 420) with { Scatter = .3f });
        }
        if (_take != game.Take || t < 1)
        {
            _bursts.Clear();
            _veils.Clear();
            _fires.Clear();
            Array.Clear(_deck);
            Array.Clear(_high);
            Array.Clear(_drip);
            Array.Clear(_steam);
            _jet = null;
            _impacts = new();
            (_take, _seen) = (game.Take, 0);
        }
        var wind = new Vector3(-15, 0, 3);
        _impacts.Wind = wind * .5f;
        foreach (var mark in game.Marks)
        {
            if (mark.Id <= _seen) continue;
            _seen = mark.Id;
            // A jump into the middle of the crossing meets old water that has long come down.
            if (t - mark.Clock / 60f < 6) Start(mark, ship);
        }
        _bursts.RemoveAll(b => t - b.Start > Splash.Lasts * Sqrt(b.Size));
        _veils.RemoveAll(v => t - v.Start > 4.6f);
        foreach (var burst in _bursts) if (t > burst.Start) Water(scene, burst, game, ship, eye, t - burst.Start);
        foreach (var veil in _veils) if (t > veil.Start) Drift(scene, veil, eye, look, t - veil.Start);
        _impacts.Advance(t);
        lamps.AddRange(_impacts.Lights());
        _impacts.Draw(scene);
        Burn(scene, lamps, game, sea, wind, t, blend);
        OnDeck(scene, lamps, game, ship, eye, look, wind, t);
    }

    /// <summary>The oil that burns on the walk, the waves that beat it down, and the foam that puts it out.</summary>
    private void OnDeck(Scene scene, List<LocalLight> lamps, ProjectGame game, in Matrix4x4 ship, Vector3 eye, Vector3 look, Vector3 wind, float t)
    {
        ref readonly var now = ref game.Now;
        var going = new Vector3(now.Ship.Way.X, 0, now.Ship.Way.Y) * now.Ship.Ahead + new Vector3(0, (now.Ship.World(now.Walker.Feet).Y - game.Before.Ship.World(now.Walker.Feet).Y) * 60, 0);
        for (int i = 0; i < Fires.Count; i++)
        {
            ref readonly var fire = ref now.Fires[i];
            // A wave beats the flames down for a moment. The oil still leaks and lights again.
            float since = fire.Wet > 0 ? t - fire.Wet / 60f : 99, down = since < 0 ? 0 : Min(1, since / .15f) * (1 - Sea.Smooth(1.5f, 3.6f, since)), heat = fire.Heat * (1 - down);
            if (heat > 0 && down < .5f && _deck[i] is null) (_deck[i], _lit[i]) = (new(Deck, 60 + (uint)i, default, _lit[i] != fire.At ? fire.At / 60f : t), fire.At);
            // High flames only while it is hot, so that the foam shows what it does.
            if (heat > .40f && _high[i] is null) _high[i] = new(High, 70 + (uint)i, default, t);
            if (fire.Heat > 0 && _drip[i] is null) _drip[i] = new(Drip, 80 + (uint)i, default, t);
            if (since is >= 0 and < 1 && _wet[i] != fire.Wet) (_steam[i], _wet[i]) = (new(Steam, 90 + (uint)i, default, fire.Wet / 60f), fire.Wet);
            Flames(ref _deck[i], Route.Fires[i], fire.Heat <= 0 || down > .6f, ship);
            Flames(ref _high[i], Route.Fires[i], heat < .34f, ship);
            Flames(ref _drip[i], Route.Fires[i] + new Vector3(.25f, 2.35f, .1f), fire.Heat <= 0, ship);
            Flames(ref _steam[i], Route.Fires[i], since > 1.1f, ship);
            if (fire.At > 0) Foam(scene, fire, i, ship);
            if (fire.Heat <= 0) continue;
            Debris(scene, fire with { Heat = heat }, Route.Fires[i], ship, t);
            lamps.Add(LocalLight.Point(Vector3.Transform(Route.Fires[i] + new Vector3(0, 1.5f, -.6f), ship), new Vector3(1, .42f, .11f) * ((1.6f + 4.2f * heat) * (1 - .6f * down) * (1 + .17f * Sin(t * 11.3f + i) + .12f * Sin(t * 17.9f + 2 * i))), 22) with { Scatter = .6f });
        }
        void Flames(ref VisualEmitter? flames, Vector3 place, bool over, in Matrix4x4 ship)
        {
            if (flames is null) return;
            if (over) flames.Stop(t);
            else flames.Position = Vector3.Transform(place, ship) + going * .13f;
            flames.Wind = going + wind * .10f;
            if (t < flames.Start) return;
            if (flames.Finished(t)) { flames = null; return; }
            flames.Advance(t);
            flames.Draw(scene);
        }
        if (now.Spraying && _jet is null) _jet = new(Jet, 77, eye, t);
        if (_jet is null) return;
        var right = Vector3.Normalize(Vector3.Cross(look, Vector3.UnitY));
        if (now.Spraying)
        {
            _jet.Position = eye + look * 1.1f + right * .30f - Vector3.UnitY * .55f + going * .1f;
            _jetEnds = t;
        }
        else if (_jet.Stopped is null) _jet.Stop(t);
        _jet.Wind = going + (look + new Vector3(0, .03f, 0)) * 11;
        _jet.Advance(t);
        _jet.Draw(scene);
        if (!now.Spraying && t > _jetEnds + 1.2f || _jet.Stopped is not null && now.Spraying) _jet = null;
    }

    /// <summary>Foam that covers the oil. There is more of it the longer one sprays.</summary>
    private void Foam(Scene scene, in Fire fire, int slot, in Matrix4x4 ship)
    {
        float much = 1 - fire.Heat / Fires.First(slot);
        if (much < .04f) return;
        var blobs = new Instance[26];
        for (int i = 0; i < blobs.Length; i++)
        {
            float a = Plan.Chance(fire.At + i, 95), b = Plan.Chance(fire.At + i, 96), c = Plan.Chance(fire.At + i, 97), grown = Math.Clamp(much * 1.9f - .9f * i / blobs.Length, 0, 1);
            float far = Sqrt((i + .5f) / blobs.Length), turn = i * 2.4f + a;
            blobs[i] = new(Matrix4x4.CreateScale(new Vector3(.30f + .30f * a, (.10f + .13f * b) * (1.25f - .7f * far), .28f + .26f * c) * grown) * Matrix4x4.CreateRotationY(a * 6)
                * Matrix4x4.CreateTranslation(Route.Fires[slot] + new Vector3(1.25f * far * Cos(turn), -.09f, .72f * far * Sin(turn))) * ship, new(.74f, .76f, .76f, 1));
        }
        scene.Batches.Add(new(_foam, blobs) { Passes = RenderPass.Color });
    }

    /// <summary>A round drop of one meter across.</summary>
    private static Mesh Drop()
    {
        const int Rows = 8, Columns = 14;
        var points = new List<Vertex>();
        var faces = new List<uint>();
        for (int r = 0; r <= Rows; r++)
            for (int c = 0; c <= Columns; c++)
            {
                float a = PI * r / Rows, b = 2 * PI * c / Columns;
                Vector3 n = new(Sin(a) * Cos(b), Cos(a), Sin(a) * Sin(b));
                points.Add(new(n * .5f, n, Vector4.One, new((float)c / Columns, (float)r / Rows)));
                if (r == Rows || c == Columns) continue;
                uint v = (uint)(r * (Columns + 1) + c), under = v + Columns + 1;
                if (r > 0) faces.AddRange([v, v + 1, under + 1]);
                if (r < Rows - 1) faces.AddRange([v, under + 1, under]);
            }
        return new([.. points], [.. faces]) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    }

    /// <summary>Charred pieces that lie in the burning oil, with glowing edges.</summary>
    private void Debris(Scene scene, in Fire fire, Vector3 at, in Matrix4x4 ship, float t)
    {
        var black = new Instance[5];
        var hot = new Instance[5];
        for (int i = 0; i < black.Length; i++)
        {
            float a = Plan.Chance(fire.At + i, 91), b = Plan.Chance(fire.At + i, 92), c = Plan.Chance(fire.At + i, 93);
            var size = new Vector3(.25f + .6f * a, .05f + .12f * b, .18f + .35f * c);
            var place = Matrix4x4.CreateFromYawPitchRoll(a * 6, .5f * (b - .5f), .7f * (c - .5f)) * Matrix4x4.CreateTranslation(at + new Vector3((b - .5f) * 1.7f, .1f * i, (c - .5f) * 1.1f)) * ship;
            black[i] = new(Matrix4x4.CreateScale(size) * place, new(.02f, .018f, .017f, 1));
            hot[i] = new(Matrix4x4.CreateScale(size * new Vector3(.9f, .5f, 1.03f)) * place, new(new Vector3(1.15f, .20f, .025f) * ((.25f + .75f * fire.Heat) * (.8f + .2f * Sin(t * 7 + i * 2))), 1));
        }
        scene.Batches.Add(new(_chunk, black) { Passes = RenderPass.Color });
        scene.Batches.Add(new(_bar, hot) { Passes = RenderPass.Color });
    }

    private void Start(Mark mark, in Matrix4x4 ship)
    {
        float start = mark.Clock / 60f, size = mark.Size, chance = Plan.Chance(mark.Id, 81);
        uint seed = (uint)mark.Id * 13;
        var at = mark.At;
        Matrix4x4.Invert(ship, out var back);
        var here = Vector3.Transform(at, back);
        // The wave breaks on the stacks, and through the gaps between them it reaches the walk behind.
        void Side(float big, float before, int next = 0)
        {
            float bay = Plan.Bay((int)Round((here.X + 49) / 14.2f) + next), s = here.Z < 0 ? -1 : 1;
            _bursts.RemoveAll(b => b.Form == Form.Side && Abs(b.At.X - bay) < 10 && b.At.Z * s > 0 && start - b.Start > 1.6f);
            if (_bursts.Count(b => b.Form == Form.Side) < 6) _bursts.Add(new(Form.Side, new(bay, Plan.Deck - 11 * (1 - big), Plan.Half * s), 0, start - before, big, 1, chance + .23f * next));
        }
        switch (mark.Kind)
        {
            case MarkKind.Slam:
                // She is on her way down. The simulation starts a little earlier.
                _bursts.Add(new(Form.Bow, new(101, at.Y - 11 + 11 * .35f, 0), 0, start - .55f, .80f + .30f * size, 1, chance));
                // The gale tears the tops off and carries them to the bridge.
                if (size > .55f) _veils.Add(new(at + new Vector3(0, 6, 0), start + .35f, new(mark.Way.X, mark.Way.Z), Min(size, 1.3f)));
                break;
            case MarkKind.Side: Side(size < .3f ? .34f + .6f * size : Math.Clamp(.52f + .42f * size, .6f, 1.08f), .12f); break;
            case MarkKind.Rail:
                // The whole length of the wave breaks, first where the captain stands.
                Side(1.05f, .10f, 0);
                Side(.96f, -.16f, 1);
                Side(.90f, -.30f, -1);
                break;
            case MarkKind.Over:
                // No stacks stop it here. It stands over the hatches before it falls on them.
                for (int i = -2; i <= 2; i++) if (_bursts.Count < 12) _bursts.Add(new(Form.Side, new(here.X + 10.5f * i, Plan.Deck - 1.5f - Abs(i), Plan.Half * (here.Z < 0 ? -1 : 1)), 0, start - .12f - .09f * i, 1.12f - .06f * Abs(i), 1, chance + .23f * i));
                break;
            case MarkKind.Splash: _bursts.Add(new(Form.Fall, at, chance * 2 * PI, start - .15f, .42f + .12f * size, 1, chance)); break;
            case MarkKind.Snap: _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Snap); break;
            case MarkKind.Bang: if (size > .45f) _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Sparks); break;
            case MarkKind.Burst: _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Burnt); break;
            case MarkKind.Blast: _impacts.Record(new((ulong)mark.Id, start, at, Vector3.UnitY, Seed: seed), Boom); break;
        }
    }

    private void Water(Scene scene, in Burst burst, ProjectGame game, in Matrix4x4 ship, Vector3 eye, float age)
    {
        // Small water is over sooner than big water.
        age /= Sqrt(burst.Size);
        float k = burst.Size;
        switch (burst.Form)
        {
            case Form.Side:
                // The wave comes from the sea on either side.
                _side.Draw(scene, Matrix4x4.CreateScale(k, k, burst.At.Z < 0 ? -k : k) * Matrix4x4.CreateTranslation(burst.At) * ship, age, burst.Seed, burst.Strength, eye);
                break;
            case Form.Bow:
                // It rises from the sea and goes along with her, but it does not nod with the bow.
                var stem = Vector3.Transform(new Vector3(burst.At.X, 0, 0), ship);
                var course = Matrix4x4.CreateRotationY(-game.Now.Ship.Heading) * Matrix4x4.CreateTranslation(stem.X, burst.At.Y, stem.Z);
                _bow.Draw(scene, Matrix4x4.CreateScale(k) * course, age, burst.Seed, burst.Strength, eye);
                _bow.Draw(scene, Matrix4x4.CreateScale(k * 1.04f, k * .95f, -k) * course, age - .05f, burst.Seed + .37f, burst.Strength, eye);
                break;
            case Form.Fall:
                var place = Matrix4x4.CreateRotationY(burst.Turn) * Matrix4x4.CreateTranslation(burst.At + new Vector3(0, 4 * k, 0));
                _bow.Draw(scene, Matrix4x4.CreateScale(k) * place, age + .5f, burst.Seed, burst.Strength, eye);
                _bow.Draw(scene, Matrix4x4.CreateScale(k, k, -k) * place, age + .45f, burst.Seed + .4f, burst.Strength, eye);
                break;
        }
    }

    /// <summary>One pane before the eye for the fine water that flies aft.</summary>
    private void Drift(Scene scene, in Veil veil, Vector3 eye, Vector3 look, float age)
    {
        if (Vector3.Distance(eye, veil.At) > 900) return;
        var right = Vector3.Normalize(Vector3.Cross(look, Vector3.UnitY));
        var up = Vector3.Cross(right, look);
        var place = eye + look * .25f;
        const float Wide = 1.8f;
        scene.Batches.Add(new(_veil, [new(new(right.X * Wide, right.Y * Wide, right.Z * Wide, 0, up.X * Wide, up.Y * Wide, up.Z * Wide, 0, look.X, look.Y, look.Z, 0, place.X, place.Y, place.Z, 1),
            new(veil.At, age))]) { Data = [new(veil.Way, 0, veil.Power)], Passes = RenderPass.Transparent });
    }

    /// <summary>Before the blast she burns at the stern. After it all of her burns, and the oil on the water too.</summary>
    private static float Power(in Crossing now, float t)
    {
        float burst = now.BlastAt > 0 ? Max(0, 1 - (t - now.BlastAt / 60f) / 2.4f) : 0;
        return (1 + .13f * Sin(t * 9.1f) + .09f * Sin(t * 14.7f + 1)) * (now.BlastAt > 0 ? 1.7f : 1) + 14 * burst * burst;
    }

    /// <summary>The fire as the sea and the clouds see it: a place, and how bright it is.</summary>
    public static Vector4 Blaze(ProjectGame game, float t, float blend)
    {
        ref readonly var now = ref game.Now;
        if (!Tanker.Near(now)) return default;
        Vector2 place = Tanker.Place(game, blend) - Tanker.Way * 20;
        // At the bow the last wave comes out of the dark.
        return new(place.X, 16, place.Y, Power(now, t) * (1 - .7f * Sea.Smooth(5.1f, 5.8f, now.Light)) * Sea.Smooth(1000, 300, Vector2.Distance(place, now.Ship.Place)));
    }

    private void Burn(Scene scene, List<LocalLight> lamps, ProjectGame game, in SeaState sea, Vector3 wind, float t, float blend)
    {
        ref readonly var now = ref game.Now;
        if (!Tanker.Near(now)) return;
        Vector2 way = Tanker.Way, place = Tanker.Place(game, blend);
        float blast = now.BlastAt / 60f;
        if (_fires.Count == 0)
        {
            _fires.Add(new(Fire, 40, default, Max(0, t - 6)));
            _fires.Add(new(Fire, 41, default, Max(0, t - 6)));
            _fires.Add(new(Smoke, 42, default, Max(0, t - 6)));
        }
        if (now.BlastAt > 0 && _fires.Count == 3)
        {
            for (int i = 0; i < 6; i++) _fires.Add(new(Oil, 50 + (uint)i, default, blast + .8f + .9f * i));
            _fires.Add(new(Smoke, 43, default, blast + 1.5f));
        }
        for (int i = 0; i < _fires.Count; i++)
        {
            var fire = _fires[i];
            Vector2 at = i switch
            {
                0 => place - way * 14, 1 => place - way * 55, 2 => place - way * 30, 9 => place + way * 8,
                _ => place - way * 10 + new Vector2(-way.Y, way.X) * 40 + new Vector2(Cos(i * 1.05f + .4f), Sin(i * 1.05f + .4f)) * (34 + 17 * (i % 3))
            };
            float water = Sea.Height(at, sea);
            fire.Position = new(at.X, i switch { 0 => 5, 1 => 17, 2 => 9, 9 => 6, _ => water + 1 }, at.Y);
            foreach (var layer in fire.Emitters) layer.Wind = wind * (layer.Effect.Heat.Max > 0 ? .35f : .8f);
            fire.Advance(Max(t, fire.Emitters[0].Start));
            fire.Draw(scene);
        }
        // One strong light for the whole blaze.
        float power = Power(now, t);
        lamps.Add(LocalLight.Point(new(place.X - way.X * 20, 14, place.Y - way.Y * 20), new Vector3(1, .42f, .10f) * (130 * Min(power, 5)), 160));
        // The glow on the ship comes from a lamp that stays near her, so the smoke over the fire does not catch it.
        var ship = now.Ship.Place;
        float far = Vector2.Distance(place, ship);
        if (far > 620) return;
        var near = ship + now.Ship.Way * 4 + Vector2.Normalize(place - ship) * 78;
        lamps.Add(LocalLight.Point(new(near.X, 32, near.Y), new Vector3(1, .42f, .12f) * (1500 * power * Sea.Smooth(620, 180, far)), 150));
    }
}
