using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The first morning after the ape. On the way down from the ridge a hind stands across the path and grazes. She lifts her head and looks at the hunter, and that is all.
/// Who runs sees her white mirror between the trees. Who stands still sees her go on eating. She comes once, and nobody can hunt her.
/// </summary>
internal sealed class Hind(ProjectGame game)
{
    internal enum Minds { Away, Graze, Look, Walk, Flee }
    private static readonly Vector3 Spot = new(-75, 0, -296.5f);
    private const string Seen = "hind";

    public readonly HindMotion Motion = new();
    public Minds Mind { get; private set; }
    public Vector3 Feet { get; private set; }
    private float _yaw, _speed, _calm; private int _ticks;
    /// <summary>Whether she is there. The dog looks at her, too.</summary>
    public bool Here => Mind != Minds.Away;
    public Vector3 Head => Motion.Point(HindBody.Skull);

    private void Go(Minds mind) => (Mind, _ticks) = (mind, 0);

    public void Tick()
    {
        var hunter = game.Hunter;
        if (Mind == Minds.Away)
        {
            // Somebody who comes back later finds an empty path.
            if (game.Chapter != Chapter.Free || game.Hour is < 5 or > 8.5f || game.Fact(Seen) != "" || Far(hunter.Feet, Spot) is < 12 or > 80) return;
            // Across the path, so that one sees all of her at once.
            Feet = Ground.On(Spot); _yaw = Yaw(Right(Unit(Flat(Spot - hunter.Feet)))); _speed = _calm = 0; Go(Minds.Graze);
        }
        if (game.Chapter != Chapter.Free) { Mind = Minds.Away; return; }
        _ticks++; float far = Far(Feet, hunter.Feet), pace = Far(hunter.Feet, hunter.FeetBefore) * 60, want = 0; bool rush = far < 21 && pace > 3.4f || far < 26 && game.Rival != null, near = far < 9.5f;
        _calm = pace < .4f ? _calm + 1 : MathF.Max(0, _calm - 4);
        switch (Mind)
        {
            case Minds.Graze:
                if (_ticks > 150 && far < 27 && (_calm < 420 || _ticks > 840)) { Go(Minds.Look); game.Cue("twig", hunter.Feet, .25f); }
                break;
            case Minds.Look:
                // Whoever holds still for seven seconds is a tree to her.
                if (rush || near) { Leave(); break; }
                if (_calm > 420 && _ticks > 300) Go(Minds.Graze); else if (_ticks > 1500 || far > 34 && _ticks > 240) Go(Minds.Walk);
                break;
            case Minds.Walk: want = 1.15f; if (rush || near) Leave(); break;
            case Minds.Flee: want = 7.6f; break;
        }
        if (Mind is Minds.Graze && (rush || near)) Leave();
        void Leave() { Go(Minds.Flee); game.Facts[Seen] = "1"; game.Cue("brush", Feet, 1); }

        _speed += (want - _speed) * (Mind == Minds.Flee ? .10f : .05f);
        if (_speed > .02f)
        {
            // Away from the hunter and off the path, between the trees.
            var way = Forward(_yaw); var off = Unit(Flat(Feet - hunter.Feet)); var goal = Unit(off + Scale(way, Mind == Minds.Flee ? .8f : 2.2f)); float turn = Yaw(goal) - _yaw; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; _yaw += Math.Clamp(turn, -.05f, .05f) * MathF.Min(1, _speed);
            var from = Feet; var to = Ground.Walk(Feet, Scale(Forward(_yaw), _speed / 60), .34f); Feet = Ground.On(to);
            // A trunk in the way: round it on the side to which she already looks.
            if (Far(from, Feet) < _speed / 60 * .55f) _yaw += Dot(Right(way), off) > 0 ? .09f : -.09f;
        }
        Motion.Tick(new(Feet, _yaw, Mind == Minds.Graze ? 1 : 0, Mind == Minds.Look ? 1 : 0, Mind == Minds.Flee ? 1 : 0, Mind is Minds.Look or Minds.Walk ? hunter.Eyes : null), p => Ground.On(p));
        foreach (var (at, right) in Motion.Landed) if (far < 45 && (Mind is Minds.Walk or Minds.Flee)) { Marks.Of(game.Trail).Add(Mark.Hoof, at, Forward(_yaw), !right); game.Cue("foot-dirt", at, Mind == Minds.Flee ? .9f : .35f); }
        if (Mind is Minds.Walk or Minds.Flee && (_ticks > 1500 || far > 62 || far > 30 && Ground.Hidden(hunter.Eyes, Feet + new Vector3(0, 1.1f, 0)) && _ticks > 240)) { game.Facts[Seen] = "1"; Mind = Minds.Away; }
    }

    private static float Yaw(Vector3 way) => (float)Math.Round(Math.Atan2(way.X, -way.Z), 4);
    private static Vector3 Forward(float yaw) { var (s, c) = SinCos(yaw); return new(s, 0, -c); }

    // ---- For the eye alone

    private HindSight? _sight;
    private static readonly PuffField Steam = new(24, new() { Erosion = .85f, Translucency = .8f, Billows = 1.6f });
    public void Draw(Canvas canvas)
    {
        if (!Here || !canvas.Sees(Feet + new Vector3(0, .7f, 0), 1.2f, 140)) return;
        (_sight ??= new(Motion)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
        // Her breath in the cold morning.
        if (Vector3.Distance(Feet, canvas.Eye) > 40) return;
        Steam.Clear(); float time = _ticks + canvas.Blend; const float every = 170, life = 80; var turn = Motion.Bones[HindBody.Skull].Rotation; var nose = Vector3.Transform(HindBody.Snout - HindBody.Nape, turn * Quaternion.Conjugate(HindBody.Bind[HindBody.Skull].Turn)); float yaw = Motion.Place.Turn; nose = Vector3.Transform(nose, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw)); var ahead = Vector3.Normalize(nose); var from = Head + nose * 1.02f;
        for (int breath = 0; breath < 2; breath++) for (int i = 0; i < 7; i++)
        {
            float age = time % every + breath * every - i * 3; if (age <= 0 || age >= life || age > time) continue; float t = age / life, dice = SeededNoise.At(i, 31), other = SeededNoise.At(i, 32);
            Steam.Add(new(from + ahead * (.22f * (1 - MathF.Exp(-4 * t))) + new Vector3((other - .5f) * .10f * t, .16f * t * t - .02f * t, (dice - .5f) * .10f * t), .018f + .12f * MathF.Sqrt(t), new(.80f, .82f, .86f), .13f * MathF.Min(1, age / 6) * (1 - t) * (1 - t), dice, 0, t, canvas.Time - age / 60));
        }
        Steam.Draw(canvas.Scene);
    }
}
