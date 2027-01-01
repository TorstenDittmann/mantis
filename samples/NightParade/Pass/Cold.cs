using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>The cold of the shut pass. It creeps into the hands of whoever walks through snow for ten minutes, and makes the blade a little late. It never kills, no number shows it, and any fire, steam or lit window takes it away.</summary>
internal static class Cold
{
    /// <summary>Seconds in the snow until the hands are as cold as they get, and seconds at a fire until they are warm.</summary>
    private const float Freezes = 600, Thaws = 9, Fades = 75;
    /// <summary>How many ticks a frozen hand is late.</summary>
    private const int Late = 5;

    private sealed class Now { public float Much, Before, Free, FreeBefore; public bool Warm, Holds; public int Blows = -1, Rests = 60; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new() { Much = Staged, Before = Staged });
    private static float Staged => Show.Stage?.Contains(":cold", StringComparison.Ordinal) == true ? 1 : 0;

    /// <summary>How cold the hands are, from 0 to 1.</summary>
    public static float Hands(ProjectGame w) => Of(w).Much;
    /// <summary>What one sees of it: red knuckles from a third on, and rime on the sleeves at the end.</summary>
    public static float Seen(ProjectGame w, float blend) { var n = Of(w); return Math.Clamp((Mix(n.Before, n.Much, blend) - .20f) / .80f, 0, 1); }
    /// <summary>Whoever breaks through ice has frozen hands at once.</summary>
    public static void Freeze(ProjectGame w) => Of(w).Much = 1;
    /// <summary>Hands that something cold has touched.</summary>
    public static void Add(ProjectGame w, float much) { var n = Of(w); n.Much = MathF.Min(1, n.Much + much); }
    /// <summary>Whether something warm is near enough to hold the hands to it.</summary>
    public static bool Warm(ProjectGame w) => Of(w).Warm;
    /// <summary>Ticks that every blow begins later. The first half of the cold costs nothing.</summary>
    public static int Slows(ProjectGame w) => (int)(Math.Clamp((Of(w).Much - .5f) * 2, 0, 1) * Late + .5f);

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); n.Before = n.Much; var at = w.Hunter.Feet;
        if (w.Since % 15 == 0) n.Warm = Near(w, at);
        var sky = Skies.Air.Over(w, at); float white = Math.Clamp((sky.White - .4f) / .4f, 0, 1);
        if (n.Warm || Nobody.Keeps(w)) n.Much -= 1 / (Thaws * 60);
        else if (white <= 0 || Reasons.Warms(w)) n.Much -= 1 / (Fades * 60);
        // Falling snow and wet feet hurry it on. Whoever walks fast stays warm longer than somebody who lies in wait.
        else n.Much += white * (.8f + .5f * sky.Snow + 2 * w.Hunter.Wet) * (Far(w.Hunter.FeetBefore, at) > .05f ? .75f : 1) / (Freezes * 60);
        // What the dog had buried keeps the left hand warm, and the left one warms the right one.
        if (white > 0 && n.Much > n.Before && w.Fact("loot.glove") != "") n.Much = Mix(n.Before, n.Much, .72f);
        // A cape of straw keeps the wind off, see Homes.Capes.
        if (n.Much > n.Before && Capes.Worn(w)) n.Much = Mix(n.Before, n.Much, .5f);
        n.Much = Math.Clamp(n.Much, 0, 1); Shows(w, n);
        if (n.Much > .62f && n.Before <= .62f && w.LineTicks <= 0 && w.Fact("knows.cold") == "") { w.Facts["knows.cold"] = "1"; w.Tell("Your fingers no longer close by themselves. Find a fire, or a lit window.", 260); }
    }

    // ---- One sees it on the hands: every now and then you breathe into the left one, and at a fire you hold it out until the feeling comes back.
    private const int Breathes = 170, Pause = 2700;
    private static void Shows(ProjectGame w, Now n)
    {
        n.FreeBefore = n.Free; var h = w.Hunter; bool idle = w.Rival == null && h.Act == Blade.Act.Ready && !h.Guarding && !h.Dodging && !h.Seated && !h.Bow.Out && h.Lifts <= 0 && !w.Reading;
        if (n.Blows >= 0 && ++n.Blows > Breathes) (n.Blows, n.Rests) = (-1, Pause);
        if (n.Blows is 42 or 90) { w.Cue("blow-hands", h.Eyes, .5f); n.Much = MathF.Max(0, n.Much - Blade.WarmBreath.Warms(w)); }
        if (n.Rests > 0) n.Rests--;
        if (!idle) { if (n.Blows >= 0) (n.Blows, n.Rests) = (-1, 600); n.Free = MathF.Max(0, n.Free - .12f); return; }
        n.Holds = n.Warm && n.Much > (n.Holds ? .05f : .25f);
        if (n.Blows < 0 && n.Rests == 0 && !n.Holds && n.Much > (w.Fact("loot.glove") != "" ? .70f : .38f)) n.Blows = 0;
        bool up = n.Holds || n.Blows is >= 0 and < Breathes - 30; n.Free = Math.Clamp(n.Free + (up ? .036f : -.040f), 0, 1);
    }

    /// <summary>Where the left hand is now, in the space of the eyes with X to the left, or nothing.</summary>
    public static (Vector3, Quaternion, float[], float)? Hand(ProjectGame w, float blend, float time)
    {
        if (TwoHares.Carries(w) || White.Kume.Carries(w)) return TwoHares.Palm; if (ColdWater.Of(w).Carries > 0) return (new Vector3(.165f, -.110f, -.470f), Blade.Limbs.Facing(new(-.22f, -.30f, -.93f), new(.30f, .93f, -.25f)), Blade.Curls.Of("left"), 1);
        var n = Of(w); float free = Mix(n.FreeBefore, n.Free, blend); if (free <= 0) return null; free = free * free * (3 - 2 * free); float shiver = MathF.Sin(time * 61) * .0012f * n.Much;
        if (n.Holds) return (new Vector3(.15f + shiver, -.13f, -.50f), Blade.Limbs.Facing(new(-.20f, .80f, -.55f), new(.12f, .50f, .85f)), Blade.Curls.Of("open"), free);
        return (new Vector3(.085f + shiver, -.150f + .004f * MathF.Sin(time * 2.1f), -.33f), Blade.Limbs.Facing(new(-.80f, .55f, -.25f), new(.30f, .45f, .85f)), Cupped, free);
    }

    private static readonly float[] Cupped = [.. Blade.Curls.Of("loose").Zip(Blade.Curls.Of("left"), (a, b) => a * .48f + b * .52f)];
    private static readonly Mantis.Rendering.PuffField Puffs = new(40, new Mantis.Rendering.PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f });
    /// <summary>The breath that goes through the fingers.</summary>
    public static void Breath(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); if (n.Blows < 0) return; Puffs.Clear(); var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); var up = Vector3.Cross(right, canvas.Front); float t = n.Blows + canvas.Blend;
        foreach (int start in (int[])[42, 92]) for (int i = 0; i < 12; i++)
        {
            float age = (t - start - i * 2.2f) / 52; if (age is <= 0 or >= 1) continue; float side = Homes.Maker.Dice(i + start) - .5f, out_ = 1 - (1 - age) * (1 - age);
            var p = canvas.Eye + canvas.Front * (.20f + .52f * out_) - up * (.17f - .11f * age * age) + right * (-.05f + side * .24f * out_); float seen = .30f * Smooth(age * 6) * Smooth((1 - age) * 1.4f);
            Puffs.Add(new Mantis.Rendering.Puff(p, .05f + .24f * out_, new(.78f, .82f, .88f), seen, side + .5f, 0, .2f + .7f * age, canvas.Time - age * .87f, .3f));
        }
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }
    private static float Smooth(float t) => Mantis.Core.Easing.Smooth(Math.Clamp(t, 0, 1));

    private static bool Near(ProjectGame w, Vector3 at)
    {
        if (ColdWater.Iced(w) > .5f && Far(at, Isle.Of("yunomori").At) < 60) return false; if (Yunomori.Warm(w, at) || Fishing.Warm(w, at) || Sites.All.Warm(w, at) || w.Running is Great.Fireside && Far(at, Isle.Of("charcoal").At) < 6) return true;
        // Under a roof where a lamp burns, and right before the door.
        return Homestead.All.Any(h => { var p = h.At - at; return Length(p with { Y = 0 }) < MathF.Max(h.Room.X, h.Room.Z) + 1.2f && MathF.Abs(p.Y) < 4; });
    }
}
