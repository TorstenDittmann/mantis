using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The sled of the winter post, as it lies in the slot: on its side, with one runner. The other one went away under the arm of its driver. In its box are four letters, and each of them is for somebody whom one can find.
/// Facts: "sled.box" is open, "letter.otama", "letter.genzo", "letter.tazu" and "letter.kihachi" are has or given, "sled.fish" is his.
/// </summary>
internal static class Mail
{
    private static readonly string[] Names = ["otama", "genzo", "tazu", "kihachi"];
    private const float L = 4.5f, Lean = .27f; private static readonly float Z = Slot.Mid(L) - .42f;
    /// <summary>Along the sled is z, with its nose toward the blind end.</summary>
    private static readonly Lazy<Matrix4x4> Its = new(() => Matrix4x4.CreateRotationZ(Lean) * Matrix4x4.CreateRotationX(.05f) * Matrix4x4.CreateRotationY(MathF.PI / 2 + .16f) * Matrix4x4.CreateTranslation(L, Slot.High(L, Z) + .05f, Z) * Slot.Its);
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Its.Value);
    public static IEnumerable<Pillar> Solids() => [new(On(0, 0, -.45f), .36f, .8f, Pillar.Post), new(On(0, 0, .45f), .36f, .8f, Pillar.Post)];

    // ---------------------------------------------------------------- what the hands do

    public static IEnumerable<Handle> Below(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, On(0, 0, 0)) > 4 || h.Feet.Y > Slot.Base + 3) yield break; var box = On(0, .66f, .32f); string open = w.Fact("sled.box");
        if (open == "") yield return new("sled.open", box, "Open the post box", g => { g.Facts["sled.box"] = "open"; g.Cue("wood", box, .7f); g.Cue("ice", box, .3f); }) { Reach = 2.5f };
        else if (open == "open") yield return new("sled.take", box, "Take the letters", g => { g.Facts["sled.box"] = "empty"; foreach (string who in Names) g.Facts["letter." + who] = "has"; g.Cue("paper", box, .9f); g.Tell("Four, and dry. Otama. Genzo. Tazu. The last one is for a Kihachi.", 360); }) { Reach = 2.5f };
        if (w.Fact("sled.fish") == "" && w.Dog.Mood != Dogs.Away && Far(w.Dog.Feet, h.Feet) < 7) yield return new("sled.fish", On(-.38f, .42f, -.52f), "Give him the fish", g => { g.Facts["sled.fish"] = "1"; g.Cue("rope", On(.3f, .4f, -.5f), .4f); g.Cue("sniff", g.Dog.Feet, .9f); g.Dog.Feed(); }) { Reach = 2.4f };
    }

    /// <summary>A letter is given where its reader is, by day or on the road.</summary>
    public static IEnumerable<Handle> Gives(ProjectGame w)
    {
        if (w.Fact("sled.box") != "empty" || w.Rival != null || w.VoiceTicks > 0) yield break; var h = w.Hunter;
        bool Has(string who) => w.Fact("letter." + who) == "has"; static void Give(ProjectGame g, string who, string says, int ticks) { g.Facts["letter." + who] = "given"; g.Cue("paper", g.Hunter.Eyes, .8f); g.Speak(says, ticks); }
        foreach (var s in w.Souls)
        {
            if (!s.Here || Far(s.Feet, h.Feet) > 3.4f || !Has(s.Id)) continue; var hands = s.Feet + new Vector3(0, 1.05f, 0);
            if (s.Id == "otama") yield return new("letter.otama", hands, "Give her the letter", g => Give(g, "otama", "“From my aunt in Tokowa,” says Otama. “The same words as last winter. I would miss them.”", 330)) { Reach = 2.9f };
            if (s.Id == "genzo") yield return new("letter.genzo", hands, "Give him the letter", g => { bool blunt = g.Fact("ground") == ""; if (blunt) { g.Facts["ground"] = "1"; g.Cue("block", s.Feet, .5f); } Give(g, "genzo", blunt ? "“My brother needs no coal,” says the smith. He reads it again, and holds out his hand for your blade." : "“My brother needs no coal,” says the smith. He reads it again.", 330); }) { Reach = 2.9f };
        }
        if (Has("tazu") && Travellers.Of(w, "tazu") is { There: true } she && Far(she.Feet, h.Feet) < 4) yield return new("letter.tazu", she.Feet + new Vector3(0, she.Sits ? .65f : 1.0f, 0), "Give her the letter", g =>
        {
            var one = Travellers.Of(g, "tazu"); one.Stops = Math.Max(one.Stops, 380); one.Looks = true;
            Give(g, "tazu", Travellers.Home(g) ? "“He writes that he is on his way,” says Tazu, and looks behind her." : g.Fact("tazu.knife") != "" || g.Fact("tazu.sack") != "" ? "She puts it under the strap, where the salt does not reach it." : "“That is how he makes his signs,” says Tazu. “Too large.” She does not open it.", 330);
        }) { Reach = 3.4f };
        if (Has("kihachi") && w.Fact("kihachi.seen") != "" && Far(Kihachi.Feet, h.Feet) < 3.4f) yield return new("letter.kihachi", Kihachi.Hat + new Vector3(0, .1f, 0), "Lay the letter into his hat", g => { g.Facts["letter.kihachi"] = "given"; g.Cue("paper", Kihachi.Hat, .7f); g.Tell("The wet has opened it. “Come home before the snow. Nobody needs the pelt.”", 360); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- for the eye

    private static readonly Look Ash = new("hinoki", new Wear(.4f, .25f) { Uneven = .6f, Tint = new(.86f, .72f, .58f, 1) }), Skin = new("lacquer", default) { Plain = new(new(.36f, .24f, .115f, 1), .1f, .42f) };
    private static float Dice(int k, uint row) => Maker.Dice(k, 6300 + row);
    /// <summary>One runner of ash wood, bent up in front as high as a knee.</summary>
    private static void Runner(Maker m, float x) => m.Tube(Ash, [new(x, .36f, -1.22f), new(x, .28f, -1.24f), new(x, .12f, -1.14f), new(x, .035f, -.94f), new(x, .022f, -.5f), new(x, .022f, .2f), new(x, .024f, .98f)], _ => .023f, null, 10, (a, _) => 1 + .25f * MathF.Abs(MathF.Cos(a * MathF.Tau)), 0, true);
    private static readonly House Sled = new("mail-sled", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // It lies on the right one. Of the left one only the stumps are left, and the cords that he cut.
        Runner(m, .27f); for (int i = 0; i < 4; i++)
        {
            float z = -.78f + i * .52f; m.Log(Ash, new(.27f, .02f, z), new(.245f, .30f, z), .017f, .015f, default, null, .03f, 8); m.Log(Ash, new(-.27f, i % 2 == 0 ? .10f : .16f, z), new(-.245f, .30f, z), .017f, .015f, default, null, .03f, 8);
            m.Log(Ash, new(-.33f, .305f, z), new(.33f, .305f, z), .019f, .018f, new(0, .008f, 0), null, .03f, 9); foreach (int s in (int[])[-1, 1]) fine.Lash(Looks.Rope, new(s * .247f, .30f, z), new(0, 1, 0), .021f, .0042f, 4);
            fine.Cord(Looks.Rope, .0035f, new(-.268f, i % 2 == 0 ? .11f : .17f, z), new(-.285f, .07f + .02f * i, z + .03f), new(-.30f, .015f + .02f * i, z + .05f));
        }
        for (int i = 0; i < 5; i++) { float x = -.24f + i * .12f; m.Box(Ash, new(.078f, .014f, i == 1 ? 1.55f : 1.92f), new Vector3(x, .331f, i == 1 ? .15f : .01f), new Vector3(1, .97f, .93f) * (.82f + .2f * Dice(i, 1)), .004f); }
        m.Log(Ash, new(-.30f, .36f, -1.20f), new(.30f, .36f, -1.21f), .017f, .017f, new(0, 0, -.03f), null, .02f, 9);
        // The box is red, so that one finds it in the snow, and its corners are brass.
        var red = Looks.Red; var at = new Vector3(0, .338f, .32f); m.Box(red, new(.50f, .30f, .62f), at + new Vector3(0, .15f, 0), new(1.05f, .85f, .8f), .008f);
        foreach (float y in (float[])[.03f, .27f]) m.Box(Looks.Brass, new(.507f, .020f, .627f), at + new Vector3(0, y, 0), new(.80f, .66f, .42f), .002f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Box(Looks.Brass, new(.040f, .26f, .040f), at + new Vector3(x * .236f, .15f, z * .296f), new(.80f, .66f, .42f), .002f);
        m.Box(Looks.Paper, new(.002f, .19f, .16f), at + new Vector3(-.254f, .15f, 0), new(1, .96f, .86f), .001f); Brushed.Write(m, "文", new(-.2560f, .56f, .252f), new(0, 0, .135f), new(0, -.135f, 0));
        foreach (float z in (float[])[.14f, .50f]) fine.Cord(Looks.Rope, .007f, new(-.27f, .33f, z), new(-.262f, .50f, z), new(-.262f, .637f, z)); 
        // Before it a basket with what he lived on, and on the pole that he left here the bell.
        Things.Put(m, new(.02f, .340f, -.42f), .4f, q => Things.Basket(q, .19f, .22f)); m.Sheet(Looks.Indigo, (u, v) => { float a = u * MathF.Tau, r = .205f * v; return new(.02f + MathF.Cos(a) * r, .575f - .055f * v * v + .016f * Maker.Wave(MathF.Cos(a) * v * 2, MathF.Sin(a) * v * 2, 6310), -.42f + MathF.Sin(a) * r); }, 30, 9, Vector3.UnitY, (u, v) => new(MathF.Cos(u * MathF.Tau) * v * .2f, MathF.Sin(u * MathF.Tau) * v * .2f), (_, v) => new(new Vector3(.9f, .9f, .95f) * (1 - .2f * v), 1));
        m.Bamboo(Looks.Bamboo, new(-.385f, .15f, .92f), new(-.36f, .56f, -.98f), .017f, null, 10); m.Turned(Looks.Brass, new(-.36f, .418f, -.93f), [new(0, .098f), new(.024f, .094f), new(.040f, .060f), new(.050f, .010f), new(.047f, 0), new(.036f, .05f), new(0, .084f)], null, 24); fine.Cord(Looks.Rope, .004f, new(-.36f, .55f, -.93f), new(-.36f, .511f, -.93f));
        // The rope with which somebody pulled went up into the light.
        fine.Cord(Looks.Rope, .012f, new(-.05f, .36f, -1.21f), new(.05f, .20f, -1.34f), new(.02f, .03f, -1.52f), new(-.22f, .02f, -1.62f), new(-.34f, .03f, -1.44f), new(-.20f, .04f, -1.36f), new(.12f, .03f, -1.70f));
    }, 1.6f) { Casts = 0b0011, Plain = 14 };
    private static readonly House Lid = new("mail-lid", (m, _, _) => { m.Box(Looks.Red, new(.525f, .050f, .645f), new Vector3(0, .025f, 0), new(1.05f, .85f, .8f), .010f); m.Box(Looks.Brass, new(.10f, .004f, .650f), new Vector3(0, .051f, 0), new(.80f, .66f, .42f), .002f); }, .4f) { Casts = 0b0001 };
    /// <summary>What one sees when it is open: the dark, and in it what he carried.</summary>
    private static readonly House Inside = new("mail-inside", (m, _, _) => m.Box(Looks.Black, new(.455f, .004f, .575f), new Vector3(0, .641f, .32f), new(.4f, .3f, .3f), .001f), .4f), Letters = new("mail-letters", (m, fine, _) =>
    {
        for (int i = 0; i < 4; i++) { float turn = .12f * (Dice(i, 5) - .5f), y = .646f + i * .007f; m.Box(Looks.Paper, new(.085f, .006f, .27f), new Vector3(-.03f + .035f * i, y, .31f + .02f * Dice(i, 6)), new Vector3(1, .96f, .86f) * (.9f + .1f * Dice(i, 7)), .002f, turn); } Brushed.Write(m, "人", new(.045f, .6722f, .235f), new(.055f, 0, 0), new(0, 0, .055f));
    }, .4f) { Casts = 0b0001 };
    /// <summary>Five dried fish on a straw cord, which is why he ran.</summary>
    private static readonly House Fish = new("mail-fish", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        fine.Cord(Looks.Straw, .004f, new(-.362f, .50f, -.74f), new(-.385f, .465f, -.58f), new(-.385f, .445f, -.45f), new(-.372f, .43f, -.26f)); for (int i = 0; i < 5; i++)
        {
            float z = -.66f + i * .085f, high = .462f - .012f * (2 - MathF.Abs(i - 2)), turn = .35f * (Dice(i, 8) - .5f), size = .92f + .16f * Dice(i, 9); int own = i;
            Things.Put(m, new(-.387f, high, z), turn, q =>
            {
                q.Sheet(Skin, (u, v) => { float a = u * MathF.Tau, body = MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(MathF.Min(1, v / .86f), .62f)), .8f) * .027f + .004f, tail = Math.Clamp((v - .84f) / .16f, 0, 1); body = body * (1 - .4f * tail) + .024f * tail * tail; return new(MathF.Cos(a) * (.008f * (1 - .8f * tail) + .001f), -v * .185f + .006f * MathF.Sin(v * 5 + own), MathF.Sin(a) * body); }, 14, 22, Vector3.UnitX, (u, v) => new(u * .1f, v * .2f), (u, v) => new(Vector3.Lerp(new(.55f, .48f, .42f), new(1.35f, 1.15f, .85f), .5f + .5f * MathF.Sin(u * MathF.Tau)) * (.8f + .3f * Maker.Wave(u * 6, v * 9 + own, 6311)), 1), (u, _, n) => Vector3.Dot(n, new(MathF.Cos(u * MathF.Tau), 0, MathF.Sin(u * MathF.Tau))) < 0 ? -n : n);
            }, 0, 0, size);
        }
    }, .4f) { Casts = 0b0001 };
    /// <summary>Its other end, up in the snow beside the road: a loop as for a shoulder, and from there a line that goes toward the smooth snow and into it.</summary>
    private static readonly House Rope = new("mail-rope", (_, fine, _) =>
    {
        Few.Steps(fine);
        const float l = -.9f; float mid = Slot.Mid(l), end = mid + Slot.Rim(l) + 3.1f; Vector3 P(float x, float z, float up = .012f) => new(x, Slot.High(x, z) + up, z);
        fine.Cord(Looks.Rope, .013f, P(l + .02f, end - .45f), P(l + .26f, end - .28f), P(l + .30f, end + .05f), P(l + .02f, end + .22f), P(l - .24f, end + .06f), P(l - .20f, end - .26f), P(l + .04f, end - .47f, .035f), P(l + .10f, end - .95f), P(l - .05f, end - 1.5f, .004f), P(l + .06f, end - 2.0f, -.004f), P(l + .02f, end - 2.6f, -.03f));
        fine.Lash(Looks.Rope, P(l + .03f, end - .46f, .024f), new(.3f, 0, 1), .016f, .006f, 5);
    }, 3) { Throws = false };

    public static IEnumerable<Action> Parts() { yield return () => { while (Sled.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Lid, Inside, Letters, Fish, Rope]) while (h.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Slot.At(2, 2, 0), 9, 90)) return; Rope.Draw(canvas, Slot.Its); if (Vector3.Distance(canvas.Eye, On(0, 0, 0)) > 45) return; string open = w.Fact("sled.box"); var its = Its.Value; Sled.Draw(canvas, its);
        if (open == "") Lid.Draw(canvas, Matrix4x4.CreateTranslation(0, .632f, .32f) * its);
        else { Lid.Draw(canvas, Matrix4x4.CreateRotationZ(-1.15f) * Matrix4x4.CreateTranslation(-.62f, .13f + .24f, .55f) * its); Inside.Draw(canvas, its); if (open == "open") Letters.Draw(canvas, its); }
        if (w.Fact("sled.fish") == "") Fish.Draw(canvas, its);
    }
}
