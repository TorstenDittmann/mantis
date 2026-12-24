using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>An axe that brakes on ice. It is held ready, comes down with both hands and the whole chest on it, trembles while it cuts, and throws splinters.</summary>
internal sealed class Arrest
{
    private Vector3 _hand = new(.30f, -.60f, -.25f), _was, _shaft = new(-.2f, .8f, -.5f), _wasShaft, _pick = new(0, -.4f, -1), _wasPick; private ParticleEmitter? _chips; private float _bite, _fast; private bool _out; private Vector3 _cut;
    private static readonly ParticleEffect Chips = new() { Capacity = 160, Rate = 280, Lifetime = new(.25f, .8f), Shape = ParticleShape.Sphere, ShapeSize = new(.02f, .02f, .02f), Direction = new(0, .8f, .6f), Spread = .6f, Speed = new(1.5f, 5), Gravity = new(0, -9, 0), Drag = 1.2f, Size = new(.008f, .034f), Opacity = new(.9f, .9f, .7f, 0), StartColor = new(.86f, .92f, .97f), EndColor = new(.86f, .92f, .97f), Look = ParticleLook.Lit };

    /// <param name="bite">How deep it cuts, from 0 to 1.</param>
    /// <param name="fast">Metres per second.</param>
    /// <param name="lean">How far the body leans to the right, from -1 to 1.</param>
    /// <param name="air">True while the body flies.</param>
    /// <param name="rope">True if the left hand is needed on a rope, so that the right one does it alone.</param>
    public void Tick(World world, float bite, float fast, float lean = 0, bool air = false, bool rope = false)
    {
        var hero = world.Hero; var limbs = hero.Limbs; (_was, _wasShaft, _wasPick) = (_hand, _shaft, _pick); (_bite, _fast, _out) = (bite, fast, true); float on = Ease(bite * 1.25f), shake = (.0015f + (.0045f + .008f * on) * Math.Clamp(fast / 9, 0, 1)); var (s, c) = SinCos(world.Tick * 1.63); var (u, _) = SinCos(world.Tick * 2.31);
        var hand = Vector3.Lerp(new Vector3(.27f + .05f * lean, -.27f, -.43f), rope ? new(.27f, -.37f, -.37f) : new(.20f, -.36f, -.36f), on); if (air) hand = new(.33f, -.06f, -.44f); hand += new Vector3(s * u, u, c * s) * shake; var shaft = Vector3.Normalize(Vector3.Lerp(new(-.30f, .80f, -.45f), rope ? new(-.12f, -.05f, -1) : new(-.62f, -.06f, -.78f), on)); var pick = Vector3.Normalize(Vector3.Lerp(new(-.15f, -.25f, -1), new(.05f, -1, .05f), on));
        _hand += (hand - _hand) * .22f; _shaft = Vector3.Normalize(_shaft + (shaft - _shaft) * .22f); _pick = Vector3.Normalize(_pick + (pick - _pick) * .22f); if (world.Cut) (_was, _wasShaft, _wasPick) = (_hand, _shaft, _pick);
        limbs.Grip(false, _hand, _shaft, Vector3.Normalize(new Vector3(.75f, .45f, .15f)), "shaft", 6); if (rope) return;
        if (on > .3f) limbs.Grip(true, _hand + _shaft * .27f, _shaft, Vector3.Normalize(new Vector3(-.55f, .8f, .1f)), "shaft", 4);
        // Until then the left one feels for the ice beside him.
        else { float skips = .012f * Math.Clamp(fast / 8, 0, 1) * (s + .6f * u); limbs.Reach(true, air ? new(-.36f, -.02f, -.42f) : new(-.33f + .10f * lean, -.43f + .06f * lean + skips, -.42f), new(-.35f, air ? .5f : -.12f, -.9f), new(-.15f, 1, .1f), "open", 2.4f); }
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_out) return; float b = sight.Blend; var view = world.Hero.Feel.At(b) * Matrix4x4.CreateWorld(sight.Eye, sight.Forward, Vector3.UnitY); var pose = IceAxe.Pose(Vector3.Lerp(_was, _hand, b), Vector3.Lerp(_wasShaft, _shaft, b), Vector3.Lerp(_wasPick, _pick, b)) * view; IceAxe.Draw(scene, pose, .35f);
        _cut = Vector3.Transform(IceAxe.Point + new Vector3(0, .02f, .06f), pose); if (_bite > .35f && _fast > 1) { _chips ??= new(Chips, 5, _cut, sight.Seconds); }
        if (_chips == null) return; if (_bite > .35f && _fast > 1) _chips.Position = _cut; else _chips.Position = new(0, -9999, 0); _chips.Advance(sight.Seconds); _chips.Draw(scene);
    }
}
