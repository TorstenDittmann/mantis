using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>Your own lantern as one sees it. It follows the ticks and changes nothing.</summary>
internal sealed class LampPicture
{
    private const float Size = .46f;
    private static readonly ConditionalWeakTable<ProjectGame, LampPicture> All = [];
    private readonly LanternMotion _motion = new(); private readonly LanternShape _shape = new(); private long _tick = -1; private int _taken;

    public static void Draw(Canvas canvas, ProjectGame w, bool dark) { All.GetValue(w, _ => new()).Show(canvas, w, dark); (Broad, Shy) = (0, 0); }
    /// <summary>A place asks for one picture: how many metres wide the flame is, so that its shadows have soft edges, and how much of it a hand hides.</summary>
    public static float Broad, Shy;

    private void Show(Canvas canvas, ProjectGame w, bool dark)
    {
        var lamp = w.Hunter.Lamp; if (lamp.Where == LampAt.Lost || Teahouse.Now_(w) is { Lodged: true }) return;
        // Whoever told it that the last guest is home carries it on. It opens its eyes when something is near.
        bool kept = w.Fact("hunt.lantern") == "settled", near = kept && w.Foes.Any(f => f.Here && f.Hostile && Exact.Far(f.Feet, w.Hunter.Feet) < 30); if (_tick < 0 || w.Tick < _tick || w.Tick - _tick > 20) _tick = w.Tick - 20; float burning = lamp.Lit && (dark || !lamp.Yours || lamp.Where == LampAt.Hand /* Held up, it burns by day too: the others look at it. */) ? Great.SatoriFight.Cowers(canvas, w, lamp.At) : 0;
        for (; _tick < w.Tick; _tick++) { _taken = near ? _taken + 1 : 0; _motion.Tick(lamp.At, w.Hunter.Ahead, near ? "still" : "carried", _taken, w.Hunter.Eyes, -99); }
        if (!canvas.Sees(lamp.At, 1, 60)) { if (burning == 0) return; }
        var before = _motion.Before; var now = _motion.Now; before.Flame *= burning; now.Flame *= burning; before.Shade = now.Shade = near ? now.Shade : 0;
        // Where the eye is not wide open, as by day or in the white hall, a flame that is held up still has to look like one.
        float bold = MathF.Pow(2, Math.Clamp(1.8f * (4.2f - (canvas.Scene.HdrExposure ?? 4.2f)), 0, 3));
        _shape.Draw(canvas, before, now, .37f, !kept, Size, light: false, bright: w.Chapter == Chapter.Litter ? 7 : lamp.Hung ? 5 : lamp.Where == LampAt.Hand ? 3.4f * bold : 2.2f);
        float time = canvas.Time, flicker = Skies.Candle.Flicker(time);
        if (burning > 0 && w.Chapter != Chapter.Litter)
        {
            var at = canvas.Between(lamp.Before, lamp.At); bool up = lamp.Where == LampAt.Hand;
            // At the hip it hangs a little further out than one sees, or your own body would stand in it.
            float faces = (float)double.Lerp(w.Hunter.YawBefore, w.Hunter.Yaw, canvas.Blend); var ahead = new Vector3(-Sin(faces), 0, -Cos(faces)); var flame = (lamp.Where != LampAt.Hip ? at - new Vector3(0, .27f, 0) : at - new Vector3(0, .11f, 0) - Vector3.Cross(ahead, Vector3.UnitY) * .30f - ahead * .10f);
            // The disc below it would lie on the ground as a black hole between you and whoever you look at.
            if (!up) Skies.Candle.Cage(canvas, flame, Vector3.Lerp(before.Hoop[0].Up, now.Hoop[0].Up, canvas.Blend), Vector3.Lerp(before.Hoop[0].Right, now.Hoop[0].Right, canvas.Blend));
            var light = LocalLight.Point(flame + Skies.Candle.Lean(time), new Vector3(1, .54f, .2f) * (up ? .90f * MathF.Pow(bold, .8f) : lamp.Where == LampAt.Thrown ? 2.4f : /* Over open water nothing throws its light back. */ lamp.Hung ? 1.1f : .20f) * (lamp.Rich ? 1.35f : 1) * flicker * now.Flame * (1 - Shy) * (Shades.Indoors ? 1 : 1 - .5f * (canvas.Scene.Weather?.SnowCover ?? 0)), up ? 14 : 12, shadows: true) with { Scatter = lamp.Where == LampAt.Thrown ? .35f : lamp.Hung ? 1.3f : .6f, Falloff = lamp.Where == LampAt.Thrown ? 1.5f : 1.0f, Layers = LocalLight.AllLayers & ~LanternShape.Own & (w.Reading || Words.Scroll.Seen ? ~Limbs.Layer : LocalLight.AllLayers) };
            // Before the moon is up the eye is wide open, and your own hands are close to the flame. They take only as much of it as they can show.
            if (lamp.Hung) Coast.Glimmer.Draw(canvas, flame, Coast.Tides.Level(w), flicker * now.Flame, "lamp-glimmer", Coast.Skiff.At(Coast.Skiff.Of(w), canvas.Blend));
            // Held up, it is there for whoever stands before you. The hand beside it gets as much as it can bear.
            if (up && (light.Layers & Limbs.Layer) != 0) { canvas.Lights.Add(light with { Intensity = light.Intensity * .17f, Shadows = false, Scatter = 0, Layers = Limbs.Layer }); light = light with { Layers = light.Layers & ~Limbs.Layer }; }
            float ease = Blade.Arms.Eased(canvas); if (ease < 1 && !up && (light.Layers & Limbs.Layer) != 0) { canvas.Lights.Add(light with { Intensity = light.Intensity * ease, Shadows = false, Scatter = 0, Layers = Limbs.Layer }); light = light with { Layers = light.Layers & ~Limbs.Layer }; }
            // Before a white wall one sees every step of a hard shadow. A flame is as wide as a finger, so there it shines from three places.
            if (Broad == 0) canvas.Lights.Add(light); else { var side = Vector3.Cross(ahead, Vector3.UnitY); for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .3f; canvas.Lights.Add(light with { Intensity = light.Intensity / 3, Position = light.Position + (side * Cos(a) + Vector3.UnitY * Sin(a)) * Broad }); } }
            // Snow throws the light on, over itself: yellow at the feet, rose some steps away, and then the blue of the night.
            if (!Shades.Indoors && canvas.Scene.Weather is { SnowCover: > .2f } lies) canvas.Lights.Add(LocalLight.Point(flame + new Vector3(0, 1.9f, 0), new Vector3(.62f, .27f, .46f) * (.26f * lies.SnowCover * now.Flame * (1 - Shy)), 17) with { Scatter = 0, Specular = 0, Layers = light.Layers & ~Limbs.Layer });
        }
        if (lamp.Burns <= 0) return;
        // Oil burns where it broke open.
        float left = Math.Min(1, lamp.Burns / 40f), age = (lamp.Lasts - lamp.Burns + canvas.Blend) / 60; var floor = Ground.On(lamp.At); var cards = new List<Instance>(); static float A(int i, float k) => Abs(Sin(i * 12.9898f + k * 78.233f) * 43758.547f) % 1;
        void Flame(Vector3 p, float tall, float turn, float lean = 0) { var to = canvas.Eye - p; to.Y = 0; to = Vector3.Normalize(to); var side = Vector3.Cross(Vector3.UnitY, to); cards.Add(new(new(side.X * tall * .7f, 0, side.Z * tall * .7f, 0, side.X * lean * tall, tall, side.Z * lean * tall, 0, to.X, 0, to.Z, 0, p.X, p.Y - .01f, p.Z, 1), new(1.6f, turn, 0, 0))); }
        // It splashes, runs along the ground in tongues, and is highest at once.
        float burst = Exp(-age * 3.2f), spread = 1 - Exp(-age * 7);
        for (int i = 0; i < 22; i++) { float a = i * 2.4f + A(i, 1), far = i < 9 ? .04f * i : .22f + .75f * A(i, 2) * A(i, 3), dies = i < 9 ? 1 : Math.Clamp(1.5f - age * (.5f + A(i, 4)), 0, 1); float tall = (i < 9 ? .46f - .03f * i : .10f + .18f * A(i, 5)) * left * dies * (1 + 1.3f * burst) * (.8f + .3f * Sin(time * 9 + i * 2)); if (tall > .02f) Flame(Ground.On(floor + new Vector3(Sin(a) * far, 0, Cos(a) * far) * spread), tall, i * .37f, .25f * Sin(time * 5 + i)); }
        // Burning drops fly out of it and go out where they land.
        for (int i = 0; i < 18 && age < .9f; i++) { float a = i * 2.4f + 2 * A(i, 6), quick = 1.2f + 2.6f * A(i, 7), up = 1.4f + 2.2f * A(i, 8); var p = floor + new Vector3(Sin(a) * quick * age, .12f + up * age - 4.9f * age * age, Cos(a) * quick * age); if (p.Y > Ground.Height(p.X, p.Z)) Flame(p, (.05f + .07f * A(i, 9)) * (1 - age), i * .61f, .4f * Sin(i * 3f)); }
        canvas.Scene.Batches.Add(new(LanternLook.Flame, [.. cards]) { Passes = RenderPass.Transparent }); canvas.Lights.Add(LocalLight.Point(floor + new Vector3(0, .45f, 0), new Vector3(1, .46f, .14f) * (1.1f + 2.4f * burst) * left * flicker, 12, shadows: true) with { Scatter = .5f });
    }
}
