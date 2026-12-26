using MantisProject.Homes;

namespace MantisProject.Hounds;

/// <summary>Small places are made of few and large planes: the same shapes, with fewer steps along sticks and cords and fewer corners around stones.</summary>
internal static class Few
{
    public static void Steps(params ReadOnlySpan<Maker> all) { foreach (var m in all) m.Spare = m.Across = true; }
}
