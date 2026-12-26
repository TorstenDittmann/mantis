using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>Draws who lives in the silk house now: Mohei, his mother, the child, the door with its bar, the ball, the fire. It decides nothing.</summary>
internal static class CountPicture
{
    private const float F = SilkHouse.F; private static readonly string[] Who = ["mohei", "ofuku", "warashi"];
    public static IEnumerable<Action> Parts()
    {
        foreach (var h in new[] { SilkHouse.Kept, SilkHouse.Slide, SilkHouse.Bar, SilkHouse.Ball, SilkHouse.Charm }) yield return () => { while (h.Ahead()) { } };
        foreach (var piece in People.Ahead(("mohei", Likeness.Kind.Out, false), ("mohei", Likeness.Kind.Within, false), ("ofuku", Likeness.Kind.Out, true), ("warashi", Likeness.Kind.Within, false), ("warashi", Likeness.Kind.Within, true))) yield return piece;
    }

    private static float _lamp = 1, _seen = -1; private static ParticleEmitter[]? _fire, _smoke;
    private static bool Dead(ProjectGame w) => w.Fact("hunt.count") == "killed" || CountToTen.Of(w).Mood == Game_.Quiet && CountToTen.Of(w).Ticks > 60;
    /// <summary>How bright the lamp burns. It goes out slowly, with whatever made the house a lucky one.</summary>
    public static float Light(ProjectGame w, Canvas canvas) { float dt = Math.Clamp(canvas.Time - _seen, 0, .1f), to = Dead(w) ? 0 : 1; if (_seen < 0 || canvas.Time < _seen) _lamp = to; _seen = canvas.Time; _lamp += Math.Clamp(to - _lamp, -dt * .4f, dt * .4f); return _lamp; }

    private static Vector3 Way(Vector3 v) => Vector3.Normalize(Exact.Flat(CountToTen.To(v with { Y = 2 }) - CountToTen.To(new(0, 2, 0))));
    private static string? _said; private static float _began;
    private static (string? Says, float Since) Speaks(ProjectGame w, Canvas canvas, Vector3 head)
    {
        if (w.VoiceTicks <= 0 || CountToTen.Mouth(w, w.Voice) is not { } from || Vector3.Distance(from, head) > .9f) return (null, 0); if (_said != w.Voice) (_said, _began) = (w.Voice, canvas.Time); return (w.Voice, canvas.Time - _began);
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!CountToTen.Owned(w)) return; var home = SilkHouse.Home; float far = Vector3.Distance(canvas.Eye, home.At); if (far > 230 || !SilkPicture.Stands(canvas)) return; var n = CountToTen.Of(w); var place = home.Place; bool runs = w.Running is CountToTen, dead = Dead(w); float t = canvas.Time, glow = Homestead.Glow(canvas);
        if (!dead) { (_smoke ??= [new(EffectLibrary.Smoke(.8f, .7f).Layers[0].Effect, 61, home.On(-2.4f, 8.2f, .3f), 0)])[0].Advance(t); _smoke[0].Draw(canvas.Scene); } if (far > 75) return;
        // The door runs on its rail, and the bar is where one has put it.
        float door = float.Lerp(n.DoorBefore, n.Door, canvas.Blend); SilkHouse.Slide.Draw(canvas, Matrix4x4.CreateTranslation(2.785f, F + .025f, .56f + .88f * door) * place, moves: true);
        var leans = Matrix4x4.CreateRotationX(-PI / 2 + .10f) * Matrix4x4.CreateRotationZ(-.06f) * Matrix4x4.CreateTranslation(2.56f, F + .655f, 1.50f); var lies = Matrix4x4.CreateTranslation(2.615f, F + .965f, .56f); float laid = n.Bar == 0 ? 1 : n.Mood == Game_.Barred && runs ? Easing.Smooth(Math.Clamp((n.Ticks + canvas.Blend - 6) / 20, 0, 1)) : 0;
        if (n.Bar == 1) SilkHouse.Bar.Draw(canvas, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(-2.25f, .20f, .20f) * place, moves: true);
        else if (n.Bar != 2) SilkHouse.Bar.Draw(canvas, (laid <= 0 ? leans : laid >= 1 ? lies : Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(leans), Quaternion.CreateFromRotationMatrix(lies), laid)) * Matrix4x4.CreateTranslation(Vector3.Lerp(leans.Translation, lies.Translation, laid) - new Vector3(.14f * Sin(PI * laid), 0, 0))) * place, moves: true);
        if (dead) SilkHouse.Charm.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2 + .08f) * Matrix4x4.CreateTranslation(2.60f, F + .013f, .54f) * place);
        if (runs && n.Ball is { } ball && n.Mood is Game_.Ball) Ball(canvas, Vector3.Lerp(ball.Before, ball.At, canvas.Blend), float.Lerp(ball.RollBefore, ball.Roll, canvas.Blend), place); else if (dead || w.Fact("hunt.count") == "bound") Ball(canvas, new(dead ? 3.05f : 2.35f, F + .085f, dead ? .95f : -1.05f), .7f, place);
        Lights(canvas, far, glow, place, dead, n); Folk_(canvas, w, n, runs, far);
    }
    private static void Ball(Canvas canvas, Vector3 at, float roll, in Matrix4x4 place) => SilkHouse.Ball.Draw(canvas, Matrix4x4.CreateRotationX(.4f) * Matrix4x4.CreateRotationZ(-roll) * Matrix4x4.CreateTranslation(at) * place, moves: true);

    private static void Lights(Canvas canvas, float far, float glow, in Matrix4x4 place, bool dead, CountToTen.Now n)
    {
        float t = canvas.Time, flicker = 1 + .03f * Sin(t * 7) * Sin(t * 2.3f); var warm = new Vector3(1, .56f, .25f) * _lamp * flicker; _ = glow;
        Andon.Draw(canvas, Matrix4x4.CreateTranslation(CountToTen.Lamp + new Vector3(0, .012f, 0)) * place); if (_lamp > .02f) { canvas.Lights.Add(LocalLight.Point(CountToTen.To(CountToTen.Lamp + new Vector3(0, .42f, 0)), warm * .55f, 10, far < 14) with { Scatter = .2f, Falloff = 1.4f }); if (far < 30) canvas.Lights.Add(LocalLight.Point(CountToTen.To(new(5.75f, F + .42f, 1.62f)), warm * .22f, 6, far < 9) with { Falloff = 1.4f }); }
        if (dead) return; var fire = CountToTen.To(SilkHouse.Fire); float burns = 1 + .16f * (.5f * Sin(t * 8.3f) + .3f * Sin(t * 21.7f) + .4f * Sin(t * 2.9f)), high = n.Bar == 1 ? 1.7f : 1; if (far < 40) canvas.Lights.Add(LocalLight.Point(CountToTen.To(SilkHouse.Fire + new Vector3(.42f, .14f, 0)), new Vector3(1, .40f, .12f) * .16f * burns * high, 5) with { Falloff = 1.5f });
        if (far < 26) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.11f), 62, fire, 0), new(EffectLibrary.Embers(.10f), 63, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
    }
    private static readonly House Andon = new("silk-andon", (m, _, _) => Things.Lamp(m), .6f) { Casts = 0 };

    private static void Folk_(Canvas canvas, ProjectGame w, CountToTen.Now n, bool runs, float far)
    {
        if (far > 60) return; bool plays = runs && n.Mood == Game_.Mohei; string end = w.Fact("count.end"); float t = canvas.Time;
        // He bows until his forehead touches the post, and stays there for as long as he counts.
        if (plays || CountToTen.Mohei(w) is not null)
        {
            var at = plays ? Vector3.Lerp(n.ManBefore, n.Man, canvas.Blend) : CountToTen.Mohei(w)!.Value; bool inside = at.Z < 4.8f; var feet = CountToTen.To(at); float bow = plays ? Easing.Smooth(Math.Clamp((n.Beat - 60) / 60f, 0, 1)) * Easing.Smooth(Math.Clamp((900 - n.Beat) / 50f, 0, 1)) : inside ? 1 : 0; float speed = plays ? Vector3.Distance(n.Man, n.ManBefore) * 60 : 0; if (speed > 4) speed = 0;
            var ahead = plays ? Way(n.ManAhead) : inside ? Way(new(-1, 0, 0)) : Vector3.Normalize(Exact.Flat(CountToTen.To(new(.7f, 0, 14)) - feet)); if (inside && bow > 0) { } bool near = Vector3.Distance(canvas.Eye, feet) < 7; var (says, since) = Speaks(w, canvas, feet + new Vector3(0, 1.4f, 0)); if (canvas.Sees(feet, 2, 90)) People.Draw(canvas, new("mohei", feet, ahead, !plays && !inside && near ? canvas.Eye : null, false, says, since, Bow: .17f * bow, Speed: speed, Within: inside));
        }
        // She is blind. She turns to whoever makes a noise, a little past them.
        if (CountToTen.Sits(w)) { var feet = CountToTen.To(CountToTen.Mother); var (says, since) = Speaks(w, canvas, feet + new Vector3(0, .75f, 0)); bool hears = Vector3.Distance(canvas.Eye, feet) < 6; if (canvas.Sees(feet, 1.4f, 60)) People.Draw(canvas, new("ofuku", feet, Way(new(-.35f, 0, 1)), hears ? canvas.Eye + new Vector3(.5f, .25f, .3f) : null, true, says, since, Within: true)); }
        bool stays = end == "home" && !CountToTen.Inside_(w); if (!(runs && n.Here) && !stays) return;
        {
            var at = stays ? new Vector3(-3.75f, 0, -2.95f) : Vector3.Lerp(n.Before, n.At, canvas.Blend); var feet = CountToTen.To(at); if (!canvas.Sees(feet, 1, 60)) return; float speed = stays ? 0 : n.Speed; bool counts = runs && n.Mood == Game_.Its && n.Way.Length == 0; var ahead = Way(stays ? new(.3f, 0, 1) : counts ? new(-1, 0, 0) : n.Ahead);
            bool looks = !counts && speed < .1f && Vector3.Distance(canvas.Eye, feet) < 6; var (says, since) = Speaks(w, canvas, feet + new Vector3(0, .75f, 0)); People.Draw(canvas, new("warashi", feet, ahead, looks ? canvas.Eye : null, stays || n.Sits, says, since, Bow: counts ? .10f : 0, Speed: speed, Within: true, Barefoot: true));
            if (runs && n.Mood == Game_.Leaves) { var side = new Vector3(-ahead.Z, 0, ahead.X); SilkHouse.Ball.Draw(canvas, Matrix4x4.CreateTranslation(feet + ahead * .15f + side * .10f + new Vector3(0, .50f, 0)), moves: true, copy: 1); }
        }
    }
}
