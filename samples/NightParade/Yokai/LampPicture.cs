using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>Your own lantern as one sees it. It follows the ticks and changes nothing.</summary>
internal sealed class LampPicture
{
    private const float Size = .62f;
    private static readonly ConditionalWeakTable<ProjectGame, LampPicture> All = [];
    private readonly LanternMotion _motion = new(); private readonly LanternShape _shape = new(); private long _tick = -1; private int _taken;

    public static void Draw(Canvas canvas, ProjectGame w, bool dark) => All.GetValue(w, _ => new()).Show(canvas, w, dark);

    private void Show(Canvas canvas, ProjectGame w, bool dark)
    {
        var lamp = w.Hunter.Lamp; if (lamp.Where == LampAt.Lost || Teahouse.Now_(w) is { Lodged: true }) return;
        // Whoever told it that the last guest is home carries it on. It opens its eyes when something is near.
        bool kept = w.Fact("hunt.lantern") == "settled", near = kept && w.Foes.Any(f => f.Here && f.Hostile && Exact.Far(f.Feet, w.Hunter.Feet) < 30); if (_tick < 0 || w.Tick < _tick || w.Tick - _tick > 20) _tick = w.Tick - 20; float burning = lamp.Lit && (dark || !lamp.Yours) ? 1 : 0;
        for (; _tick < w.Tick; _tick++) { _taken = near ? _taken + 1 : 0; _motion.Tick(lamp.At, w.Hunter.Ahead, near ? "still" : "carried", _taken, w.Hunter.Eyes, -99); }
        if (!canvas.Sees(lamp.At, 1, 60)) { if (burning == 0) return; }
        var before = _motion.Before; var now = _motion.Now; before.Flame *= burning; now.Flame *= burning; before.Shade = now.Shade = near ? now.Shade : 0;
        _shape.Draw(canvas, before, now, .37f, !kept, Size, light: false, bright: w.Chapter == Chapter.Litter ? 7 : 2.2f);
        float time = canvas.Time, flicker = Skies.Candle.Flicker(time);
        if (burning > 0 && w.Chapter != Chapter.Litter)
        {
            var at = canvas.Between(lamp.Before, lamp.At); bool up = lamp.Where == LampAt.Hand;
            // At the hip it hangs a little further out than one sees, or your own body would stand in it.
            var ahead = Vector3.Normalize(new(w.Hunter.Ahead.X, 0, w.Hunter.Ahead.Z)); var flame = (lamp.Where != LampAt.Hip ? at - new Vector3(0, .36f, 0) : at - new Vector3(0, .15f, 0) - Vector3.Cross(ahead, Vector3.UnitY) * .30f - ahead * .10f);
            Skies.Candle.Cage(canvas, flame, Vector3.Lerp(before.Hoop[0].Up, now.Hoop[0].Up, canvas.Blend), now.Hoop[0].Right);
            canvas.Lights.Add(LocalLight.Point(flame + Skies.Candle.Lean(time), new Vector3(1, .54f, .2f) * (up ? .85f : 1.15f) * flicker * now.Flame, up ? 14 : 12, shadows: true) with { Scatter = .35f, Layers = LocalLight.AllLayers & ~LanternShape.Own & (w.Reading || Words.Scroll.Seen ? ~Limbs.Layer : LocalLight.AllLayers) });
        }
        if (lamp.Burns <= 0) return;
        // Oil burns where it broke open.
        float left = Math.Min(1, lamp.Burns / 40f); var floor = Ground.On(lamp.At); var cards = new List<Instance>();
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .05f + .035f * i, tall = (.42f - .03f * i) * left * (.8f + .3f * Sin(time * 9 + i * 2)); var p = Ground.On(floor + new Vector3(Sin(a) * r, 0, Cos(a) * r)); var to = canvas.Eye - p; to.Y = 0; to = Vector3.Normalize(to); var side = Vector3.Cross(Vector3.UnitY, to); cards.Add(new(new(side.X * tall * .7f, 0, side.Z * tall * .7f, 0, 0, tall, 0, 0, to.X, 0, to.Z, 0, p.X, p.Y - .01f, p.Z, 1), new(1.6f, i * .37f, 0, 0))); }
        canvas.Scene.Batches.Add(new(LanternLook.Flame, [.. cards]) { Passes = RenderPass.Transparent }); canvas.Lights.Add(LocalLight.Point(floor + new Vector3(0, .35f, 0), new Vector3(1, .46f, .14f) * .5f * left * flicker, 9) with { Scatter = .4f });
    }
}
