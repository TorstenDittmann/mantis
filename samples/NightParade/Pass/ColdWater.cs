using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>
/// The first ten seconds of the guest who asks for cold water. The gutters stop dripping one after the other, the steam lies down, somebody knocks and asks in a friendly voice.
/// Then the humming behind the wall has stopped, your own breath stands white before you, and beyond the gate a head turns toward it. Only the studio begins it.
/// </summary>
internal sealed class ColdWater : Hunt
{
    public override string Id => "water";
    public override string Title => "A cup of cold water";
    public override Place Where => Isle.Of("yunomori");
    public override Step[] Steps { get; } = [new("knock", Knock)];
    public override bool Ready(ProjectGame w) => false;

    /// <summary>The ticks at which things happen, counted from the first gutter that stops.</summary>
    internal const int Before = 150, Drops = 0, Sinks = 180, Knocks = 300, Begs = 372, Hums = 420, Breathes = 440, Turns = 486, Leaves = 900, Over = 1080;
    private sealed class Now { public int T = -Before; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Dog.Leave(); }

    private static float Rise(float t, float from, float over) => Easing.Smooth(Math.Clamp((t - from) / over, 0, 1));
    /// <summary>How still the air is around her: 1 lets nothing fall, and steam and breath stay where they are.</summary>
    public static float Still(ProjectGame w) => w.Running is ColdWater ? Rise(Of(w).T, Sinks, 150) * (1 - Rise(Of(w).T, Leaves + 30, 120)) : 0;

    /// <summary>Where she stands: some steps beyond the gate, in the snow that nobody has trodden.</summary>
    public static Vector3 Her => BathYard.Stand(.95f, 2.6f);
    /// <summary>Where her mouth is, for whoever hears her ask.</summary>
    public static Vector3? Voice(ProjectGame w, string text) => w.Running is ColdWater && text.Contains("cold water") ? Her + new Vector3(0, 1.5f, 0) : null;
    private static readonly Vector2 Seat = new(-6.05f, -8.3f), Gate = new(-1.7f, -1.45f);

    private static IEnumerable<Func<bool>> Knock(ProjectGame w)
    {
        Games.Remove(w); var from = BathYard.Stand(Seat.X, Seat.Y); w.Hunter.Place(from, Flat(BathYard.Stand(Gate.X, Gate.Y) - from)); w.Hunter.Lamp.Lit = false; w.Dog.Place(BathYard.Stand(Seat.X - 1.1f, Seat.Y + .5f), Hounds.Dogs.Heel);
        yield return () => Of(w).T > Over; w.Finish(Verdict.None);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); int t = ++n.T; var gate = BathYard.Stand(Gate.X, Gate.Y) + new Vector3(0, 1.3f, 0);
        if (t == Knocks) w.Cue("knock", gate, .8f);
        if (t == Begs) w.Speak("“Forgive me. A cup of cold water.”", 260);
        if (t == Hums) w.Hush();
        if (t == Breathes) Breath.Out(w, 1.6f);
    }

    /// <summary>What one hears in the village: water under the street, drops from three gutters, each at its own pace, and somebody who hums behind a wall.</summary>
    public static void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        var ear = w.Hunter.Feet; if (Far(ear, Isle.Of("yunomori").At) > 130) return; int t = w.Running is ColdWater ? Of(w).T : -Before; float back = w.Running is ColdWater ? Rise(t, Leaves + 90, 120) : 0;
        var near = BathYard.Stream(0); for (int i = 1; i <= 24; i++) { var p = BathYard.Stream(i / 24f); if (Far(p, ear) < Far(near, ear)) near = p; } at("stream", near, .55f * (1 - .8f * Still(w)), 2, 26);
        Vector3[] gutters = [Yunomori.On(-3.4f, -18.2f), Yunomori.On(-12.6f, -18.2f), Yunomori.On(1.8f, -21.5f)];
        for (int i = 0; i < gutters.Length; i++) at("bed_drops_" + i, gutters[i] + new Vector3(0, .4f, 0), .7f * MathF.Max(t < Drops + i * 55 ? 1 : 0, back), 2, 22);
        if (w.Hour is > 15 or < 1) at("bed_hum", Yunomori.On(-10.5f, -20.5f) + new Vector3(0, 1.4f, 0), .5f * MathF.Max(t < Hums ? 1 : 0, back), 3, 30);
    }

    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); float t = n.T + canvas.Blend; if (t is < Sinks or > Leaves + 40) return; var her = Her; if (!canvas.Sees(her, 2, 80)) return;
        // She listens to the door with her side to you, as somebody who is not sure that she may come in. She is blind, and looks up only when something is warm.
        var way = Vector3.Normalize(new Vector3(-.80f, 0, -.60f)); var warm = Breath.Last(w) ?? w.Hunter.Eyes; var look = t > Turns ? warm : her + way * 3 + new Vector3(-.2f, .75f, .8f);
        Folk.People.Draw(canvas, new("yuki", her, way, look, Says: t is > Begs and < Begs + 190 ? "Forgive me. A cup of cold water." : null, Since: (t - Begs) / 60));
        // The night around her is a little lighter than it should be.
        canvas.Lights.Add(LocalLight.Point(her + new Vector3(-.5f, 2.5f, -1.5f), new Vector3(.55f, .72f, 1) * .10f, 6) with { Scatter = .1f, Falloff = 1.2f, Specular = .2f });
    }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill) => default;
}
