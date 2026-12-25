using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>An axe that brakes on ice. It is held ready, comes down with both hands and the whole chest on it, trembles while it cuts, and throws splinters.</summary>
internal sealed class Arrest
{
    private Vector3 _hand = new(.30f, -.60f, -.25f), _was, _shaft = new(-.2f, .8f, -.5f), _wasShaft, _pick = new(0, -.4f, -1), _wasPick; private ParticleEmitter? _chips, _dust; private float _bite, _fast; private bool _out, _cuts; private Vector3 _cut, _feet, _run;
    // The splinters fly on with the body, or else it would run into them.
    private static readonly ParticleEffect Chips = new() { Capacity = 900, Rate = 1300, Lifetime = new(.25f, .75f), Shape = ParticleShape.Sphere, ShapeSize = new(.015f, .01f, .015f), Gravity = new(0, -9, 0), Drag = .5f, Size = new(.005f, .021f), Opacity = new(.9f, .9f, .7f, 0), StartColor = new(1.5f, 1.6f, 1.7f), EndColor = new(1.5f, 1.6f, 1.7f), Look = ParticleLook.Glow };
    private static readonly ParticleEffect Dust = new() { Capacity = 200, Rate = 380, Lifetime = new(.22f, .5f), Shape = ParticleShape.Sphere, ShapeSize = new(.02f, .01f, .02f), Gravity = new(0, -1.5f, 0), Drag = .8f, Size = new(.07f, .15f), SizeCurve = new(.5f, 1.2f, 2, 2.6f), Opacity = new(.5f, .34f, .14f, 0), StartColor = new(1.5f), EndColor = new(1.5f), Look = ParticleLook.Puff };

    /// <param name="bite">How deep it cuts, from 0 to 1.</param>
    /// <param name="fast">Metres per second.</param>
    /// <param name="lean">How far the body leans to the right, from -1 to 1.</param>
    /// <param name="air">True while the body flies.</param>
    /// <param name="rope">True if the left hand is needed on a rope, so that the right one does it alone.</param>
    public void Tick(World world, float bite, float fast, float lean = 0, bool air = false, bool rope = false)
    {
        var hero = world.Hero; var limbs = hero.Limbs; (_was, _wasShaft, _wasPick) = (_hand, _shaft, _pick); (_bite, _fast, _out) = (bite, fast, true); float on = Ease(Down(bite)), shake = (.0015f + (.0045f + .008f * on) * Math.Clamp(fast / 9, 0, 1)); var (s, c) = SinCos(world.Tick * 1.63); var (u, _) = SinCos(world.Tick * 2.31);
        var hand = Vector3.Lerp(new Vector3(.27f + .05f * lean, -.27f, -.43f), rope ? new(.27f, -.37f, -.37f) : new(.23f, -.35f, -.34f), on); if (air) hand = new(.33f, -.06f, -.44f); hand += new Vector3(s * u, u, c * s) * shake; var shaft = Vector3.Normalize(Vector3.Lerp(new(-.30f, .80f, -.45f), rope ? new(-.12f, -.05f, -1) : new(-.42f, .10f, -.90f), on)); var pick = Vector3.Normalize(Vector3.Lerp(new(-.15f, -.25f, -1), new(.05f, -1, .05f), on));
        // The point goes into the ice below, however high the eyes are and wherever they look: the shaft tips as far as it must.
        _run = world.Cut || _feet == default ? default : (hero.Feet - _feet) / World.Dt; _feet = hero.Feet;
        if (!air && on > 0)
        {
            var ahead = new Vector3(hero.Forward.X, 0, hero.Forward.Z); ahead = Vector3.Normalize(ahead); var side = new Vector3(-ahead.Z, 0, ahead.X); float deep = hero.Eye.Y - hero.Feet.Y + .02f, low = MathF.Max(.34f, deep - .41f), turn = MathF.Asin(Math.Clamp((deep - low) / .4356f, .45f, 1)) - .451f;
            var arm = ahead * .47f + side * (rope ? .38f : .30f) - Vector3.UnitY * low; var way = Vector3.Normalize(ahead - side * (rope ? .30f : .62f)) * MathF.Cos(turn) - Vector3.UnitY * MathF.Sin(turn);
            hand = Vector3.Lerp(hand, Limbs.Local(world, arm) + new Vector3(s * u, u, c * s) * shake, on); shaft = Vector3.Normalize(Vector3.Lerp(shaft, Limbs.Local(world, way), on)); pick = Vector3.Normalize(Vector3.Lerp(pick, Limbs.Local(world, -Vector3.UnitY), on));
        }
        _hand += (hand - _hand) * .22f; _shaft = Vector3.Normalize(_shaft + (shaft - _shaft) * .22f); _pick = Vector3.Normalize(_pick + (pick - _pick) * .22f); if (world.Cut) (_was, _wasShaft, _wasPick) = (_hand, _shaft, _pick);
        limbs.Grip(false, _hand, _shaft, Vector3.Normalize(new Vector3(.75f, .45f, .15f)), "shaft", 6); if (rope) return;
        if (on > .3f) limbs.Grip(true, _hand + _shaft * .16f, _shaft, Vector3.Normalize(new Vector3(-.35f, 1, .1f)), "shaft", 4);
        // Until then the left one feels for the ice beside him.
        else { float skips = .012f * Math.Clamp(fast / 8, 0, 1) * (s + .6f * u); limbs.Reach(true, air ? new(-.36f, -.02f, -.42f) : new(-.33f + .10f * lean, -.43f + .06f * lean + skips, -.42f), new(-.35f, air ? .5f : -.12f, -.9f), new(-.15f, 1, .1f), "open", 2.4f); }
    }
    /// <summary>How far the chest is down on the axe, from 0 to 1. A light brake already brings the point to the ice.</summary>
    public static float Down(float bite) => Math.Clamp(bite * 2.4f, 0, 1);
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_out) return; float b = sight.Blend; var view = world.Hero.Feel.At(b) * Matrix4x4.CreateWorld(sight.Eye, sight.Forward, Vector3.UnitY); var pose = IceAxe.Pose(Vector3.Lerp(_was, _hand, b), Vector3.Lerp(_wasShaft, _shaft, b), Vector3.Lerp(_wasPick, _pick, b)) * view; IceAxe.Draw(scene, pose, .35f);
        _cut = Vector3.Transform(IceAxe.Point + new Vector3(0, .02f, .03f), pose); bool cuts = _bite > .3f && _fast > 1;
        if (cuts && !_cuts) { var ahead = sight.Forward; var way = _run + new Vector3(0, 1.3f + .05f * _fast, 0) + new Vector3(ahead.Z, 0, -ahead.X) * .9f; float quick = way.Length(); way /= quick; _chips = new(Chips with { Direction = way, Speed = new(quick - .4f, quick + 2.4f), Spread = MathF.Min(.6f, 1.7f / quick) }, 5, _cut, sight.Seconds); _dust = new(Dust with { Direction = way, Speed = new(quick - .3f, quick + 1.1f), Spread = MathF.Min(.4f, .8f / quick) }, 6, _cut, sight.Seconds); }
        if (!cuts && _cuts) { _chips?.Stop(sight.Seconds); _dust?.Stop(sight.Seconds); }
        _cuts = cuts; foreach (var throws in (ParticleEmitter?[])[_chips, _dust]) if (throws != null) { if (cuts) throws.Position = _cut; throws.Advance(sight.Seconds); throws.Draw(scene); }
    }
}
