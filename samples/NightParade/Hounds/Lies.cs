using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The beast lies twice on its way to the den, and nobody says so.
/// In the stream its blood drifts down with the water. Who follows the blood walks away from it, and there it has all the time to find a stone.
/// Behind the full jar it went into a dead end and came back in its own steps. Who walks to the end stands under its tree. Who sees the double heels and leaves in time hears it fall out of that tree.
/// </summary>
internal sealed class Lies(ProjectGame game, Trail trail)
{
    /// <summary>Where it went into the water, where it came out, and how far down one has to believe the blood.</summary>
    private const float In = 3, Out = 17, Down = -15;
    private const int Lifts = 58, Flies = 44;
    private static readonly float Fork = Valley.Near(Valley.Way[8]).Along;

    private int _stone; private bool _paid; private Vector3 _from, _to;
    /// <summary>The stone in the air, and where it came to rest.</summary>
    private Vector3 _at, _before;
    /// <summary>Whether somebody saw through the false trail and walked on.</summary>
    public bool Turned { get; private set; }
    /// <summary>Whether somebody followed the blood down the stream, and has heard from where it laughs.</summary>
    public bool Paid => _paid;

    public void Tick()
    {
        _before = _at; Look();
        if (_stone > 0) Fly();
        if (game.Chapter != Chapter.Trail) return;
        if (++_took > 60 * 100 && _took % (60 * 15) == 0 && _rested < 60) Rest();
        var hunter = game.Hunter; var p = hunter.Feet;
        if (!_paid && _stone == 0 && p.X < Down && MathF.Abs(p.Z - Valley.Stream(p.X)) < 10 && trail.Reached < Fork) Lift();
        if (trail.Trick.Read) return;
        // Under its tree one has believed it to the end. The rest is the ape's.
        if (Far(p, trail.Trick.At) < 3.2f) { trail.Trick.Read = true; return; }
        if (trail.Reached > Fork + 9) { trail.Trick.Read = Turned = true; }
    }

    /// <summary>What needs no words is read when somebody has really looked at it.</summary>
    private void Look()
    {
        if (game.Chapter == Chapter.Free || game.Ape.Here) return; var hunter = game.Hunter;
        foreach (var s in trail.Signs)
        {
            if (s.Read || s.Spoken || s == trail.Trick || Far(s.At, hunter.Feet) > 4.5f) continue;
            s.Seen = Dot(Unit(s.Face - hunter.Eyes), hunter.Sight) > .80f ? s.Seen + 1 : Math.Max(0, s.Seen - 1); if (s.Seen > 36) s.Read = true;
        }
    }

    // ---- Time

    private int _took; private float _rested;
    /// <summary>Whoever searches long learns its name, and lets it rest. One hears it, each time a little stronger.</summary>
    private void Rest() { _rested += 6; game.Ape.Heal(6); game.Cue(game.Nature.Laughs ? "laugh" : "roar", Ground.On(Valley.Den, 2), .5f + _rested / 80); }

    // ---- The stone

    /// <summary>It stands upstream, behind whoever walks down, and the dog knows it first.</summary>
    private void Lift()
    {
        var p = game.Hunter.Feet; float x = p.X + 25; _from = Ground.On(new(x, 0, Valley.Stream(x) + 3), 3.4f); _at = _before = _from; _stone = 1;
        game.Cue("trunk", _from, .9f); game.Dog.Eye = _from; game.Dog.Go(Dogs.Warn);
    }
    private void Fly()
    {
        var hunter = game.Hunter; _stone++;
        if (_stone < Lifts) { if (_stone == 30) game.Cue("twig", _from, 1); return; }
        // It throws at where one will be, as long as one does not turn.
        if (_stone == Lifts) { _to = Ground.On(hunter.Feet + Scale(hunter.Feet - hunter.FeetBefore, Flies * .8f), .1f); game.Cue("whoosh-big", _from, .9f); }
        float t = (_stone - Lifts) / (float)Flies; if (t > 1) { if (_stone == Lifts + Flies + 40) Laugh(); if (_stone > Lifts + Flies + 40) _stone = 0; return; }
        _at = Mix(_from, _to, t) + new Vector3(0, 11 * t * (1 - t), 0);
        if (_stone != Lifts + Flies) return;
        bool wet = Valley.Water(_to.X, _to.Z) <= .3f; game.Cue("stone", _at, 1.2f); if (wet) game.Cue("splash", _at, 1.3f); game.Quake(_at, .8f);
        if (Far(hunter.Feet, _to) < 1.15f) hunter.Struck(30, _from, true, "stone");
        game.Cue("bark", game.Dog.Feet, 1.2f);
    }
    /// <summary>Its voice says where it really is. While one walked down the stream, it sat and licked its wounds.</summary>
    private void Laugh()
    {
        _paid = true; var up = Ground.On(new(Out + 6, 0, -64), 3); game.Cue(game.Nature.Laughs ? "laugh" : "roar", up, 1.2f); game.Ape.Heal(45); game.Dog.Eye = up; if (game.Dog.Mood == Dogs.Warn) game.Dog.Go(Dogs.Lead);
    }

    // ---- For the eye alone

    private static Mesh Boulder => field ??= Finds.Boulder();
    private static readonly Assets Store = Assets.Load(typeof(Lies).Assembly);
    private static Batch? _blood;
    public void Draw(Canvas canvas)
    {
        // Where the trails part, the moon lies on the first of the double prints.
        foreach (float t in (float[])[.16f, .42f])
        {
            var on = Ground.On(Mix(Valley.Way[8], Valley.DeadEnd, t)); float near = Grain.Smooth(34, 22, Vector3.Distance(on, canvas.Eye)); if (near > 0 && game.Chapter is (Chapter.Trail or Chapter.Ambush)) canvas.Lights.Add(LocalLight.Spot(on + new Vector3(2.4f, 4.6f, -4.4f), new Vector3(.50f, .68f, 1) * (1.05f * near), 11, Vector3.Normalize(new(-2.4f, -4.6f, 4.4f)), .13f, .33f) with { Falloff = 0, Scatter = 0 });
        }
        if (_at != default && _stone >= Lifts || _paid) if (canvas.Sees(_at, 1, 60))
        {
            float spin = _stone >= Lifts && _stone <= Lifts + Flies ? (_stone + canvas.Blend) * .16f : (Lifts + Flies) * .16f;
            canvas.Scene.Batches.Add(new(Boulder, [new(Matrix4x4.CreateRotationX(spin) * Matrix4x4.CreateRotationY(spin * .37f) * Matrix4x4.CreateTranslation(Vector3.Lerp(_before, _at, canvas.Blend)), Vector4.One)]) { Id = "lie-stone", ShadowCascades = 1 });
        }
    }
    /// <summary>After the water, because nothing that one can see through shows in it.</summary>
    public void Float(Canvas canvas)
    {
        if (game.Chapter is <= Chapter.Clearing or Chapter.Free || !canvas.Sees(new(-6, 2, Valley.StreamZ), 28, 70)) return;
        // The moon finds the water between the crowns, on both ways.
        foreach (float x in (float[])[13, 4, -5, -14, -23]) { var on = new Vector3(x, Valley.Level(x), Valley.Stream(x)); float far = Vector3.Distance(on, canvas.Eye), near = Grain.Smooth(36, 24, far); if (near > 0) canvas.Lights.Add(LocalLight.Spot(on + new Vector3(2.5f, 9, 4), new Vector3(.50f, .68f, 1) * (17 * near), 16, Vector3.Normalize(new(-2.5f, -9, -4)), .24f, .46f)); }
        canvas.Scene.Batches.Add(_blood ??= new(Drift(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "drift", Passes = RenderPass.Transparent });
    }

    /// <summary>Threads of blood on the water, from where it climbed out down to where the rocks swallow the stream. Above that point the water is clean.</summary>
    private static Mesh Drift()
    {
        const float to = -34, step = .7f; int rows = (int)((Out - to) / step); const int wide = 6; var points = new Vertex[(rows + 1) * (wide + 1)]; var faces = new List<uint>();
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= wide; c++)
        {
            float x = Out - r * step, across = (c / (float)wide * 2 - 1) * (1.5f + Valley.Wide(x)); float here = Grain.Smooth(0, 1.6f, Out - x) * Grain.Smooth(to, to + 7, x) * (x > In ? 1 : float.Lerp(.5f, 1, Grain.Smooth(-26, In, x)));
            points[r * (wide + 1) + c] = new(new(x, Valley.Level(x) + .035f, Valley.Stream(x) + across), Vector3.UnitY, new(1, 1, 1, here * Grain.Smooth(1, .72f, MathF.Abs(c / (float)wide * 2 - 1))), new(Out - x, across));
            if (r < rows && c < wide) { uint a = (uint)(r * (wide + 1) + c), b = a + wide + 1; faces.AddRange([a, b, b + 1, a, b + 1, a + 1]); }
        }
        return new(points, [.. faces]) { Shading = Store.Surface("hounds_drift").CreateMaterial(new PbrMaterial(Vector4.One, 0, .2f), new MaterialState { Blend = MaterialBlend.Mix, Order = 6 }) };
    }
}
