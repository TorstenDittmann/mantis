using System.Numerics;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The room after the last blow. Whoever strikes it stands so close that a belly or a shoulder is all they see, just when the beast sinks down and speaks.
/// So it staggers back, and what it cannot go you go yourself, until one sees all of it.
/// </summary>
internal static class Aftermath
{
    /// <summary>For how long it staggers. After that it keeps its place, and you may come nearer again: to end it, or to ask.</summary>
    public const int Staggers = 80;
    /// <param name="room">From the middle of its feet to yours, in metres.</param>
    /// <param name="near">How near one comes afterwards. A blade must still reach it from there.</param>
    /// <param name="broad">How much place it needs between walls and trees.</param>
    /// <returns>Where it stands now.</returns>
    public static Vector3 Apart(Vector3 feet, Vector3 ahead, Hunter h, float room, float near, float broad, int ticks)
    {
        if (h.Act is Act.Held or Act.Down or Act.Thrown || MathF.Abs(h.Feet.Y - feet.Y) > 1.5f) return feet; var apart = Flat(h.Feet - feet); float now = Length(apart), missing = (ticks < Staggers ? room : near) - now; if (missing <= .01f) return feet;
        var off = now > .05f ? Scale(apart, 1 / now) : ahead; float soft = MathF.Min(1, ticks / 12f); if (ticks < Staggers) feet = Ground.Walk(feet, Scale(off, -MathF.Min(.050f, missing * .10f) * soft), broad); h.Shove(Scale(off, ticks < Staggers ? MathF.Min(.030f, missing * .06f) * soft : MathF.Min(.08f, missing * .4f))); return feet;
    }
}
