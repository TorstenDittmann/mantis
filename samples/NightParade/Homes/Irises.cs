using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// What grows on an old roof of straw, and what an old house has at its back. Under the ridge lies earth, and in the earth stand irises: their roots hold the ridge together, and in spring the house wears a violet comb.
/// </summary>
internal sealed partial class Townhouse
{
    /// <summary>It has a window and a lean-to behind, so that it is no box for whoever comes over the fields.</summary>
    public bool Rear;
    private static readonly Look Turf = new("washi", new Wear(.2f, 0) { Uneven = .5f, Tint = new(.15f, .25f, .065f, .25f) }), Blade = new("washi", new Wear(.1f, 0) { Uneven = .4f, Both = true, Tint = new(.17f, .30f, .085f, .25f), Thin = new(.12f, .22f, .03f) }), Petal = new("washi", new Wear(.05f, 0) { Uneven = .3f, Both = true, Tint = new(.25f, .13f, .56f, .2f), Thin = new(.16f, .07f, .34f) });

    private void Irises(Maker m)
    {
        // The earth lies like a saddle over the ridge, deeper in some places, and its rim creeps down over the straw.
        var r = Reeds; float half = r.Top + .20f; float Lies(float x, float z) => r.Ridge + .62f + .12f * Maker.Wave(x * .9f + seed, 2, 2501) - 1.12f * (Sqrt(z * z + .12f) - .35f) - .5f * Pow(Abs(x / half), 10);
        m.Sheet(Turf, (u, v) => { float x = (u * 2 - 1) * half, q = v * 2 - 1, wide = 1.25f + .60f * Maker.Wave(x * 1.1f, q < 0 ? 3 : 9, 2502); return new(x, Lies(x, q * wide) - .95f * Pow(Abs(q), 12), q * wide); }, Coarse ? 24 : 26, Coarse ? 16 : 14, Vector3.UnitY, (u, v) => new(u * half * 2, v * 2), (u, v) => new(new Vector3(1, 1, 1) * (.58f + .5f * Sin(v * PI) + .18f * Maker.Wave(u * 9, v * 3, 2503)), 1));
        // They stand in groups, tall in the middle of each, with bare grass between.
        int many = (int)(half * 2 * (Coarse ? 11f : 14f)); float more = Coarse ? 1.55f : 1.15f; for (int i = 0; i < many; i++)
        {
            int k = i * 13 + 3000; float x = (Roll(k) * 2 - 1) * (half - .15f), thick = Maker.Wave(x * 1.1f + seed, 7, 2504); if (thick < -.55f) continue; float z = (Roll(k + 1) - .5f) * 1.5f, tall = (.46f + .30f * Roll(k + 2)) * (.85f + .35f * Max(0, thick)), turn = Roll(k + 3) * PI;
            var at = new Vector3(x, Lies(x, z) - .04f, z); var side = new Vector3(Cos(turn), 0, Sin(turn)); var to = new Vector3(-side.Z, 0, side.X); int blades = Coarse ? 3 : 5 + (int)(2 * Roll(k + 4));
            for (int j = 0; j < blades; j++)
            {
                float f = (j + .5f) / blades * 2 - 1, l = tall * (1.05f - .30f * f * f) * (.85f + .3f * Roll(k + 20 + j)), w = .042f * more; var mid = at + side * (f * l * .30f) + new Vector3(0, l * .62f, 0) + to * (.05f * (Roll(k + 30 + j) - .5f)); var tip = at + side * (f * l * .68f) + new Vector3(0, l * (1 - .28f * Abs(f)), 0); var foot_ = at + side * (f * .05f); float lit = .70f + .55f * Roll(k + 40 + j);
                m.Quad(Blade, foot_ - side * w, foot_ + side * w, mid + side * w * .9f, mid - side * w * .9f, to, new(new Vector3(lit * .75f), 1), default, new(.05f, 0), new(.05f, .4f), new(0, .4f)); m.Quad(Blade, mid - side * w * .9f, mid + side * w * .9f, tip + side * .004f, tip - side * .004f, to, new(new Vector3(lit * 1.15f), 1), new(0, .4f), new(.05f, .4f), new(.05f, .8f), new(0, .8f));
            }
            if (Roll(k + 5) > (thick > 0 ? .95f : .80f)) continue;
            // Three petals hang, three stand. A few of them are white.
            var head = at + new Vector3(.05f * (Roll(k + 6) - .5f), tall * (1.10f + .22f * Roll(k + 7)), .05f * (Roll(k + 8) - .5f)); var tone = (Roll(k + 9) > .88f ? new Vector3(3.6f, 6.2f, 1.7f) : Vector3.Lerp(new(.80f, .75f, .85f), new(1.45f, 1.5f, 1.35f), Roll(k + 10))); float size = (.150f + .045f * Roll(k + 11)) * more; if (!Coarse) m.Quad(Blade, at - side * .010f, at + side * .010f, head + side * .008f, head - side * .008f, to, new(.8f, .8f, .8f, 1), default, new(.02f, 0), new(.02f, .5f), new(0, .5f));
            for (int j = 0; j < 6; j++) { if (Coarse && j % 2 == 1) continue; float a = j * PI / 3 + turn; bool hangs = j % 2 == 0; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-o.Z, 0, o.X) * size * (hangs ? .52f : .36f); var belly = head + o * size * (hangs ? .62f : .30f) + new Vector3(0, size * (hangs ? .16f : .55f), 0); var end = head + o * size * (hangs ? 1.05f : .10f) + new Vector3(0, size * (hangs ? -.42f : 1.15f), 0); m.Quad(Petal, head, belly - s, end, belly + s, Vector3.Normalize(o * .5f + Vector3.UnitY), new(tone * (hangs ? .85f : 1.15f), 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); }
        }
    }

    // ---------------------------------------------------------------- the back

    /// <summary>The bay with the window, and where the lean-to begins and ends.</summary>
    private (int Window, float From, float To) Behind { get { int n = front.Length; bool left = Roll(60) > .5f; float far = Straws && !Tall ? 0 : (n > 3 ? 2 : 1.45f) * Ken; return (left ? n > 4 ? 1 : 0 : n - 1 - (n > 4 ? 1 : 0), left ? -X - .30f : X + .30f - far, left ? -X - .30f + far : X + .30f); } }
    private const float Reach = 1.30f;
    private void Rearward(Maker m)
    {
        var (_, from, to) = Behind; float wide = to - from, z = -Z, top = 2.62f, low = 1.92f; if (wide < .5f) { Put(m, new(-X + Ken * .9f, 0, z - .42f), 1, q => Tub(q, .30f, .62f, false, .8f)); Put(m, new(-X + Ken * 1.35f, 0, z - .38f), 2, q => Tub(q, .22f, .34f)); return; }
        int posts = wide > 3 ? 3 : 2; for (int i = 0; i < posts; i++) { float px = from + .22f + (wide - .44f) * i / (posts - 1); Sheds.Post(m, new(px, 0, z - Reach + .16f), low - .06f, seed * 7 + i, .105f); Sheds.Beam(m, new(px, low - .02f, z - Reach + .02f), new(px, top - .10f, z + .1f), seed + i, .070f, .03f); }
        Sheds.Beam(m, new(from - .1f, low - .06f, z - Reach + .16f), new(to + .1f, low - .02f, z - Reach + .16f), seed, .095f);
        Sheds.Planks(m, (u, v) => new(float.Lerp(from - .16f, to + .16f, u), top - (top - low + .10f) * v - .10f * Sin(u * PI) * v, z + .04f - (Reach + .22f) * v), Vector3.Normalize(new(0, Reach, -(top - low))), wide + .32f, 2, seed * 11, Snowy ? 0 : posts);
        // One end is closed. Under the roof stands what one needs every day.
        bool left = from < -X; float end = left ? from + .12f : to - .12f; Sheds.Boards(m, new(end, 0, z - .05f), new(end, 0, z - Reach + .18f), new(left ? -1 : 1, 0, 0), t => top - .12f - (top - low) * t, seed * 5);
        Put(m, new(left ? end + .95f : end - .95f, 0, z - .42f), 0, q => Firewood(q, 1.35f, 1.12f, .40f)); Put(m, new(left ? to - .55f : from + .55f, 0, z - .52f), 1, q => Tub(q, .30f, .58f, false, .8f)); if (wide > 3) Put(m, new(left ? to - 1.25f : from + 1.25f, 0, z - .46f), 2, q => Tub(q, .21f, .34f));
    }
}
