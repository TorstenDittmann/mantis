using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>What the land of the island is held up with.</summary>
static class IslandWorks
{
    public static readonly Recipe[] All = [new("drywall", "island.cs", 2.6f, 1.3f, 1024, Drywall)];

    /// <summary>A wall of stones from the field, set without mortar. Large ones touch each other, small ones fill the gaps, and earth with moss has washed into the joints.</summary>
    private static void Drywall(Matter m)
    {
        // Two sizes of stone: where the joints of the large ones are wide there are small ones in them.
        (float Border, uint Id, Vector2 To) Stone(float u, float v) { float a = u + .006f * Fbm(u, v, 9, 3, 201), b = v + .012f * Fbm(u, v, 9, 3, 202); var c = Cells(a, b, 9, 5, 203, .82f); return (c.Border, c.Id, c.To); }
        var border = m.Grow((u, v) => Stone(u, v).Border); var id = m.Grow((u, v) => Of(Stone(u, v).Id, 1)); var other = m.Grow((u, v) => Of(Stone(u, v).Id, 2)); var tilt = m.Grow((u, v) => { var c = Stone(u, v); return (Of(c.Id, 3) - .5f) * c.To.X + (Of(c.Id, 4) - .5f) * c.To.Y; });
        var rough = m.Grow((u, v) => Fbm(u, v, 11, 6, 204, .56f)); var face = m.Grow((u, v) => Facets(u + .01f * Fbm(u, v, 14, 3, 205), v, 34, 19, 206, .5f, .4f)); var grain = m.Grow((u, v) => { var c = Cells(u, v, 420, 210, 207); return Smooth(.6f, .1f, c.Near) * (.4f + .6f * Of(c.Id, 1)); });
        var small = m.Grow((u, v) => { var c = Cells(u + .004f * Fbm(u, v, 20, 3, 208), v, 38, 20, 209); return Smooth(.03f, .30f, c.Border) * (.5f + .5f * Of(c.Id, 1)); });
        m.Each((u, v, at) =>
        {
            float b = border.V[at] + .05f * rough.V[at], gap = -.004f + .040f * other.V[at], on = Pow(Smooth(gap - .02f, gap + .24f, b), .62f); float stone = on * (.052f + .022f * id.V[at]) + on * tilt.V[at] * .034f + on * (rough.V[at] * .026f + face.V[at] * .013f) + grain.V[at] * .0006f; m.Height.V[at] = Max(stone, .020f * small.V[at] + .004f * rough.V[at]);
        });
        var low = m.Hollow(.035f); var crest = m.Crest(.02f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 6, 210, .56f)).Even(); var lichen = m.Grow((u, v) => { float a = u + .010f * Fbm(u, v, 26, 4, 211, .6f), b = v + .020f * Fbm(u, v, 26, 4, 212, .6f); var c = Cells(a, b, 22, 11, 213); float r = .12f + .30f * Of(c.Id, 2); return Of(c.Id, 1) > .62f ? Smooth(r, r * .8f, c.Near) : 0; });
        Vector3 grey = Matter.Hex(0x8d8a83), blue = Matter.Hex(0x67665f), warm = Matter.Hex(0x7f7260), pale = Matter.Hex(0xb0b3a4), earth = Matter.Hex(0x2a241a), moss = Matter.Hex(0x4d5a2b);
        m.Each((u, v, at) =>
        {
            float b = border.V[at] + .05f * rough.V[at], on = Smooth(.0f, .09f, b), i = id.V[at], c = cloud.V[at]; var col = Vector3.Lerp(Vector3.Lerp(grey, blue, Smooth(.35f, .75f, i)), warm, Smooth(.45f, .95f, other.V[at]) * .8f) * (.72f + .5f * Of((uint)(i * 9999), 5)); col *= .90f + .40f * rough.V[at] + .14f * grain.V[at]; col = Vector3.Lerp(col, pale, lichen.V[at] * on * .45f); col *= 1 + .25f * crest.V[at];
            col = Vector3.Lerp(Vector3.Lerp(earth, moss, Smooth(.42f, .75f, c)), col, on); col = Vector3.Lerp(col, earth * .7f, Math.Clamp(low.V[at] * .60f, 0, .85f)); m.Color[at] = Vector3.Max(col, new(.006f)); m.Rough.V[at] = Math.Clamp(.84f + .10f * (1 - on), .3f, 1);
        });
    }
}
