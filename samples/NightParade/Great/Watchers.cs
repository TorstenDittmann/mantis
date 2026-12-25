using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The thirty who danced sit round the fight and do as their god does. When it bows, they bow. When it runs on all fours, they hide their eyes. Again the smallest is half a step late.
/// It is also the one who shows how the dog is won back. They belong to the picture alone: nobody can be hit by one or hit one.
/// </summary>
internal sealed class Watchers
{
    private const float Wide = 7.7f; private const int Small = 17;
    private readonly SatoriMotion _all = new(TroopBody.Body), _small = new(TroopBody.Body); private readonly SkinPose?[,] _poses = new SkinPose?[2, 3]; private SatoriPose _now = SatoriPose.Squat, _late = SatoriPose.Squat;
    private readonly Vector3[] _at = new Vector3[Troop.Many], _was = new Vector3[Troop.Many]; private readonly float[] _yaw = new float[Troop.Many], _turned = new float[Troop.Many], _hop = new float[Troop.Many], _hopped = new float[Troop.Many]; private int _age; private float _shines = .5f; private readonly Rite[] _past = new Rite[24]; private int _since; private Sarugami.Gift? _shows; private int _there; private Vector3 _lamp, _lampWas; private bool _lit;
    private static float Dice(int i, int k) => Maker.Dice(i * 7 + k * 131, 879);
    /// <summary>Where the i-th sits: in a wide bow, open toward the shrine, two rows deep.</summary>
    private static Vector3 Seat(int i) { float a = -2.25f + 4.5f * (i + .5f + .5f * (Dice(i, 1) - .5f)) / Troop.Many, r = Wide + 1.1f * (i % 2) + .5f * Dice(i, 2); return Shrine.On(Sin(a) * r, -10.5f - Cos(a) * r); }

    public void Tick(ProjectGame w, Sarugami god)
    {
        bool cut = _age++ == 0; var h = w.Hunter; _shines = MathF.Max(0, _shines + Math.Clamp((!Skies.Air.Dark(w) ? 0 : h.Lamp.Lit && h.Lamp.Yours ? 1 : .5f) - _shines, -.02f, .02f)); if (_past[0] != god.Mood) _since = 0; else _since++; Array.Copy(_past, 0, _past, 1, _past.Length - 1); _past[0] = god.Mood; if (cut) Array.Fill(_past, god.Mood); var small = _past[14];
        // ---- The smallest has seen that nobody understands. It goes to a basket that nobody has kicked over, sets it straight, and looks at you.
        if (god.Mood == Rite.Cradles && god.Ticks > 300 && _shows == null) _shows = god.Gifts.Where(g => g.Fell < 0).MinBy(g => Far(g.At, h.Feet)); if (god.Mood != Rite.Cradles || _shows is { Fell: >= 0 }) (_shows, _there) = (null, 0);
        for (int i = 0; i < Troop.Many; i++)
        {
            (_was[i], _turned[i], _hopped[i]) = (_at[i], _yaw[i], _hop[i]); var seat = Seat(i); bool shows = i == Small && _shows != null, brings = i == Small && god.Mood == Rite.Falls && _since > 40; if (shows) { var from = Unit(Flat(_shows!.At - h.Feet)); seat = _shows.At + Scale(Right(from), .52f) + Scale(from, .10f); }
            // And when it lies there, the same one brings the lamp from the hall, so that it is not in the dark.
            else if (brings) seat = god.Feet + Scale(god.Ahead, 2.45f) + Scale(Right(god.Ahead), 1.45f);
            // Whoever comes too near makes them scatter.
            else foreach (var (at, room) in ((Vector3, float)[])[(god.Feet, god.Mood == Rite.Runs ? 3.4f : 2.5f), (h.Feet, 1.9f)]) { var off = Flat(seat - at); float d = Length(off); if (d < room) seat = at + Scale(d > .05f ? off / d : new Vector3(1, 0, 0), room); }
            if (cut) { _at[i] = _was[i] = Ground.On(seat); } var go = Flat(seat - _at[i]); float left = Length(go), step = Math.Min(left, (shows ? 3.8f : brings ? 3.4f : god.Mood == Rite.Runs ? 7 : 4.2f) / 60); bool moves = left > .06f; if (moves) { _at[i] = Ground.On(_at[i] + Scale(go / left, step)); Yielding.Of(w).Touch(_at[i], .46f); }
            _hop[i] = moves ? _hop[i] + .30f : 0; var look = moves ? go : shows ? Flat((_there < 74 ? _shows!.At : h.Feet) - _at[i]) : Flat(god.Feet - _at[i]); float yaw = Atan2(-look.X, -look.Z); if (cut) _yaw[i] = _turned[i] = yaw; else { float d = yaw - _yaw[i]; d -= Round(d / Tau) * Tau; _yaw[i] += d * .12f; _turned[i] = _yaw[i] - d * .12f; }
            if (brings) { _lampWas = _lit ? _lamp : _at[i]; _lamp = moves ? _at[i] + Scale(Unit(go), .22f) + new Vector3(0, .20f, 0) : Exact.Mix(_lamp, Ground.On(_at[i] + Scale(Unit(Flat(god.Feet + Scale(god.Ahead, 1.75f) + Scale(Right(god.Ahead), 1.35f) - _at[i])), .52f)), .15f); if (!_lit) _lampWas = _lamp; _lit = true; }
            if (shows && !moves && ++_there is 24 or 60) w.Cue("wood", _shows!.At, .45f);
        }
        var want = Pose(god.Mood, _since); var other = _shows != null ? _there > 0 ? Sets(_there) : SatoriPose.Squat : Pose(small, Math.Max(0, _since - 14)); _now = cut ? want : SatoriPose.Mix(_now, want, .14f); _late = cut ? other : SatoriPose.Mix(_late, other, .14f); _all.Tick(_now, cut); _small.Tick(_late, cut);
        if (_shows != null) _shows.Tips = _there is > 10 and < 70 ? .16f * Abs(Sin((_there - 10) / 60f * PI * 2)) : 0;
        // Thirty pairs of hands on the ground at once, and one pair after them.
        if (god.Mood == Rite.Bows && _since is (13 or 14 or 27)) w.Cue("foot-small", Seat(_since == 27 ? Small : _since == 13 ? 6 : 24), _since == 27 ? .5f : .9f); if (god.Mood == Rite.Runs && _since is (36 or 44 or 52)) w.Cue("leaves", Seat(_since % 30), .5f);
    }

    private static SatoriPose Pose(Rite mood, int t)
    {
        var p = SatoriPose.Squat; p.Tilt = 0; p.Lids = 1; float breath = Sin(t * .05f); p.Hips.Y += .006f * breath;
        // The hands of the first dance lie in the lap, and the head goes with what it sees.
        void Hands(Vector3 left, Vector3 along, Vector3 palm, float curl) { p.WristL = left; p.WristR = left with { X = -left.X }; p.AlongL = along; p.AlongR = along with { X = -along.X }; p.PalmL = palm; p.PalmR = palm with { X = -palm.X }; p.CurlL = p.CurlR = curl; }
        switch (mood)
        {
            case Rite.Bows or Rite.Rises: float down = mood == Rite.Bows ? 1 : Mantis.Core.Easing.Smooth((t - 150) / 30f); p.Hips += new Vector3(0, -.035f, .08f) * down; p.Waist = Vector3.Lerp(p.Waist, new(0, .42f, -1), down); p.Spine = Vector3.Lerp(p.Spine, new(0, -.30f, -1), down); p.Front = Vector3.Lerp(p.Front, new(0, -1, -.35f), down); if (down > .5f) Hands(new(-.13f, .03f, -.62f), new(.15f, 0, -1), new(0, -1, 0), .02f); break;
            // They have seen nothing.
            case Rite.Drops or Rite.Runs or Rite.Straightens: p.Front = new(0, -.45f, -1); Hands(new(-.105f, .665f, -.350f), new(.45f, .88f, -.05f), new(.1f, .05f, 1), .12f); p.ElbowL = new(-1, -.5f, -.2f); p.ElbowR = new(1, -.5f, -.2f); break;
            case Rite.Dizzy or Rite.Bitten: p.Hips.Y += .10f; p.Front = new(0, .25f, -1); p.Mouth = .45f; Hands(new(-.20f, .86f, -.24f), new(.10f, 1, .1f), new(.8f, 0, -.3f), .10f); break;
            case Rite.Cradles or Rite.Takes: float rock = Sin(t * .035f); p.Spine.X += .22f * rock; p.Waist.X += .10f * rock; p.Tilt = .18f * rock; break;
            case Rite.Kneels: p.Front = new(0, -.30f, -1); break;
            case Rite.Falls: float sinks = Mantis.Core.Easing.Smooth((t - 70) / 60f); p.Hips.Y -= .05f * sinks; p.Spine = Vector3.Lerp(p.Spine, new(0, .75f, -1), sinks); p.Front = Vector3.Lerp(p.Front, new(.45f * Sin(t * .02f), -.55f, -1), sinks); p.Lids = 1 - .45f * sinks; break;
        }
        return p;
    }
    /// <summary>Both hands at the rim of a basket, to and fro, until it stands as it stood before.</summary>
    private static SatoriPose Sets(int t) { var p = SatoriPose.Squat; float busy = t < 74 ? 1 : 0, shake = Sin(t * .21f) * busy; p.Tilt = busy > 0 ? 0 : .25f; p.Lids = 1; if (busy == 0) return p; p.Hips = new(0, .80f, -.02f); p.Waist = new(0, 1, -.12f); p.Spine = new(.05f * shake, 1, -.20f); p.WristL = new(-.20f, 1.38f + .06f * shake, -.46f); p.WristR = new(.20f, 1.38f - .06f * shake, -.46f); p.AlongL = new(.1f, .5f, -1); p.AlongR = new(-.1f, .5f, -1); p.Front = new(0, .15f, -1); return p; }

    public void Draw(Canvas canvas)
    {
        if (_age == 0) return; var near = new List<Instance>[2, 3]; for (int k = 0; k < 6; k++) near[k / 3, k % 3] = [];
        for (int i = 0; i < Troop.Many; i++)
        {
            bool small = i == Small; float size = TroopBody.Size * (small ? .72f : .95f + .22f * Dice(i, 5)); var at = canvas.Between(_was[i], _at[i]) + new Vector3(0, .11f * Abs(Sin(float.Lerp(_hopped[i], _hop[i], canvas.Blend))), 0); if (!canvas.Sees(at + new Vector3(0, .3f, 0), .7f, 90)) continue;
            float far = Vector3.Distance(at, canvas.Eye); int level = far < 1.8f ? 0 : far < 7 ? 1 : 2; near[small ? 1 : 0, level].Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(float.Lerp(_turned[i], _yaw[i], canvas.Blend)) * Matrix4x4.CreateTranslation(at), new Vector4(0, .012f, 0, 0)));
        }
        if (_lit) Shrine.Light(canvas, canvas.Between(_lampWas, _lamp), 1.25f); Troop.Put(canvas, near, _poses, [_all, _small], _shines);
    }
}
