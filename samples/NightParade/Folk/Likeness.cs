using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// What one sees of a person: the head with its face, hair and eyes. It is only for the picture, and nothing in the game reads it.
/// Art/folk makes the models from numbers.
/// </summary>
internal sealed partial class Likeness
{
    /// <summary>What all pictures of one person share.</summary>
    private sealed class Model
    {
        public readonly Lazy<SkinnedModel>[] Heads; public readonly Lazy<SkinnedModel>[] Bodies; public readonly ShaderMaterial Skin, Strand, Lock, Veil, Bristle, Flesh, Breast; public readonly string Name, Made; public readonly (ShaderMaterial Lock, ShaderMaterial Strand) Drenched;
        /// <summary>What hangs on one bone of each head and, after them, of each body.</summary>
        public readonly Pin[][] Pins = new Pin[23][]; public readonly Place_[] Near = [new(), new(), new(), new()]; public readonly SkinnedModel Bones;
        /// <summary>What is left of a head and of a body, seated and standing, for whoever is forty metres away.</summary>
        public readonly Lazy<(SkinnedModel Model, Pin[] Pins)>[] Dots;
        private Lazy<SkinnedModel> Made_(int which, Func<(SkinnedModel, Pin[])> make) => new(() => { var (model, pins) = make(); Pins[which] = pins; return model; });
        public Model(string name)
        {
            // Small children look alike, and so do some cousins.
            Name = name; Made = Face_(name); Bones = Bare(Made); string card = Card(name); var maps = Later.Of(card).Scene(card).Primitives.First(p => p.MaterialName == Made + "_face").Mesh.Maps!; Skin = Face.With("portrait", maps.BaseColor!).With("facts", maps.MetallicRoughness!);
            var (hair, grey, skin) = Colours.GetValueOrDefault(name, Colours["oyuki"]); Strand = Hair.With("tone", hair).With("grey", grey); Lock = Locks_.With("tone", hair).With("grey", grey); Veil = Veils_.With("tone", hair).With("grey", grey); var soaked = new Vector4(hair.AsVector3() * .62f, .23f); var dull = new Vector4(grey.AsVector3() * .62f, grey.W); Drenched = (Locks_.With("tone", soaked).With("grey", dull), Hair.With("tone", soaked).With("grey", dull)); Bristle = Hair.With("tone", hair).With("grey", grey with { W = grey.W - .01f }); Flesh = Palms.With("tone", new Vector4(Painted(Made) ? skin * new Vector3(.98f, .84f, .70f) : skin, Years(name))); Breast = Palms.With("tone", new Vector4(skin * new Vector3(.95f, 1.03f, .97f) * .80f, .12f)); Skin = Skin.With("flesh", new Vector4(skin, name is "oyuki" or "wayfarer" ? .30f : Years(name))); // The last number says that the face is painted. Whoever has somebody else's face has the skin of their own hands on it.
            var over = Made == name ? Vector3.One : skin / Colours[Made].Skin; if (name == "frozen") over = new(1.10f, 1.50f, 2.05f); /* the sun of forty summers on it */ if (Monk(name)) over = Vector3.One; Skin = Skin.With("look", new Vector4(over, 0)); if (name == "wheel") Skin = Skin.With("moist", new Vector4(0, 0, .95f, .035f)); if (Shorn(name)) Skin = Skin.With("scalp", name switch { "rosen" => new Vector4(.36f, .34f, .32f, .26f), "gyoku" => new(.26f, .245f, .23f, .34f), "shoan" or "eko" => new(.115f, .122f, .135f, .44f), "donen" or "tenzo" => new(.165f, .168f, .178f, .42f), _ => new Vector4(.150f, .135f, .125f, .42f) }); Heads = [.. Enumerable.Range(0, 12).Select(i => Made_(i < 9 ? i : 11 + i, () => Dress(this, i % 3, (Kind)(i / 3))))]; Bodies = [.. Enumerable.Range(0, 6).Select(i => Made_(9 + i, () => Clothed(this, i % 2 == 0, i / 2))), .. Enumerable.Range(0, 2).Select(i => Made_(15 + i, () => Clothed(this, false, i, true))), .. Enumerable.Range(0, 3).Select(i => Made_(17 + i, () => Clothed(this, true, i, false, true)))];
            Dots = [.. Enumerable.Range(0, 3).Select(i => new Lazy<(SkinnedModel, Pin[])>(() => i == 0 ? Dot(Heads[2].Value, Pins[2]) : Dot(Bodies[3 + i].Value, [])))];
        }
    }
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Model>> Models = [];
    private static Model Of(string name) => Models.GetOrAdd(name, n => new(() => new(n))).Value;
    /// <summary>The colour of the hair, of the grey in it and how much of it there is, and the skin of hands and throat.</summary>
    private static readonly Dictionary<string, (Vector4 Hair, Vector4 Grey, Vector3 Skin)> Colours = new()
    {
        ["oyuki"] = (new(.085f, .078f, .074f, .42f), new(.34f, .31f, .28f, .42f), new(.50f, .312f, .208f)),
        ["chiyo"] = (new(.0110f, .0125f, .0175f, .30f), new(.10f, .09f, .08f, -.60f), new(.565f, .368f, .258f)),
        ["tadasuke"] = (new(.018f, .015f, .013f, .36f), new(.28f, .27f, .26f, .12f), new(.53f, .333f, .222f)),
        ["genzo"] = (new(.022f, .018f, .015f, .50f), new(.30f, .27f, .235f, .50f), new(.41f, .232f, .142f)),
        ["otama"] = (new(.016f, .012f, .010f, .36f), new(.25f, .24f, .22f, -.05f), new(.55f, .352f, .240f)),
        // The same face in the parade, with as little blood in it as the neck below it.
        ["late"] = (new(.050f, .046f, .042f, .50f), new(.56f, .55f, .52f, .95f), new(.455f, .280f, .190f)), ["late-child"] = (new(.022f, .014f, .010f, .46f), new(.10f, .09f, .08f, -.60f), new(.51f, .316f, .208f)),
        ["wayfarer"] = (new(.022f, .017f, .014f, .42f), new(.30f, .29f, .275f, .36f), new(.50f, .312f, .208f)),
        ["bloodless"] = (new(.016f, .012f, .010f, .36f), new(.25f, .24f, .22f, -.05f), new(.445f, .372f, .310f)),
        // All of the wet row have one face, and hair that has not been dry for years.
        ["drowned"] = (new(.010f, .010f, .011f, .20f), new(.05f, .05f, .05f, -.60f), new(.300f, .315f, .300f)),
        ["suma"] = (new(.06f, .055f, .05f, .48f), new(.52f, .51f, .48f, .95f), new(.475f, .295f, .195f)),
        ["jinbei"] = (new(.017f, .012f, .009f, .46f), new(.10f, .09f, .08f, -.60f), new(.445f, .262f, .165f)),
        ["kichi"] = (new(.022f, .014f, .010f, .46f), new(.10f, .09f, .08f, -.60f), new(.51f, .316f, .208f)),
        ["gonta"] = (new(.018f, .014f, .011f, .50f), new(.26f, .25f, .23f, .10f), new(.42f, .238f, .147f)),
        ["sada"] = (new(.018f, .015f, .013f, .34f), new(.34f, .33f, .31f, .42f), new(.495f, .318f, .222f)),
        ["wife"] = (new(.020f, .013f, .009f, .44f), new(.10f, .09f, .08f, -.60f), new(.465f, .280f, .180f)),
        ["miller"] = (new(.020f, .015f, .012f, .50f), new(.26f, .25f, .23f, -.10f), new(.535f, .352f, .248f)),
        ["suzu"] = (new(.014f, .010f, .008f, .40f), new(.10f, .09f, .08f, -.60f), new(.55f, .355f, .246f)),
        ["shichi"] = (new(.050f, .046f, .042f, .46f), new(.46f, .45f, .42f, .85f), new(.41f, .232f, .142f)),
        ["mei"] = (new(.016f, .011f, .008f, .44f), new(.10f, .09f, .08f, -.60f), new(.54f, .345f, .235f)),
        ["isaku"] = (new(.060f, .055f, .050f, .50f), new(.56f, .55f, .52f, 1.05f), new(.385f, .215f, .130f)),
        ["tokuji"] = (new(.055f, .050f, .045f, .50f), new(.54f, .53f, .50f, .90f), new(.43f, .245f, .155f)),
        ["monk"] = (new(.030f, .028f, .026f, .50f), new(.30f, .29f, .27f, .20f), new(.40f, .232f, .150f)),
        // Whoever walks at the front has no face that anybody has seen, and no hat of their own: that one can tilt.
        ["front"] = (new(.030f, .028f, .026f, .50f), new(.30f, .29f, .27f, .20f), new(.40f, .232f, .150f)),
        ["washer"] = (new(.055f, .050f, .045f, .50f), new(.54f, .53f, .50f, .90f), new(.37f, .235f, .165f)),
        ["yasu"] = (new(.017f, .013f, .010f, .48f), new(.24f, .23f, .22f, -.12f), new(.480f, .292f, .190f)),
        ["shino"] = (new(.014f, .012f, .012f, .30f), new(.40f, .39f, .38f, .02f), new(.555f, .378f, .278f)),
        ["setsu"] = (new(.016f, .013f, .012f, .40f), new(.42f, .41f, .39f, .18f), new(.500f, .318f, .218f)),
        ["kurobei"] = (new(.050f, .046f, .042f, .50f), new(.62f, .61f, .58f, 1.10f), new(.400f, .222f, .135f)),
        ["kanbei"] = (new(.018f, .014f, .011f, .50f), new(.28f, .27f, .25f, .08f), new(.430f, .250f, .157f)),
        ["dokai"] = (new(.040f, .038f, .036f, .55f), new(.40f, .39f, .37f, .60f), new(.455f, .278f, .180f)),
        ["roku"] = (new(.018f, .012f, .009f, .44f), new(.10f, .09f, .08f, -.60f), new(.465f, .278f, .178f)),
        ["toyo"] = (new(.075f, .070f, .065f, .46f), new(.62f, .61f, .58f, 1.15f), new(.500f, .315f, .213f)),
        ["genpachi"] = (new(.085f, .080f, .074f, .50f), new(.66f, .65f, .62f, 1.25f), new(.345f, .188f, .112f)),
        ["isa"] = (new(.030f, .027f, .025f, .46f), new(.44f, .43f, .41f, .62f), new(.400f, .226f, .138f)),
        ["nami"] = (new(.024f, .014f, .009f, .44f), new(.10f, .09f, .08f, -.60f), new(.450f, .268f, .170f)),
        ["haru"] = (new(.016f, .011f, .008f, .40f), new(.10f, .09f, .08f, -.60f), new(.420f, .243f, .152f)),
        ["ferryman"] = (new(.085f, .080f, .074f, .50f), new(.62f, .61f, .58f, 1.10f), new(.330f, .176f, .102f)),
        ["masa"] = (new(.022f, .018f, .015f, .42f), new(.42f, .41f, .39f, .50f), new(.480f, .300f, .200f)),
        ["suga"] = (new(.022f, .018f, .015f, .46f), new(.42f, .41f, .39f, .48f), new(.325f, .170f, .098f)),
        ["priest"] = (new(.075f, .070f, .064f, .44f), new(.62f, .61f, .58f, 1.12f), new(.510f, .335f, .235f)),
        ["fuki"] = (new(.090f, .086f, .080f, .46f), new(.70f, .69f, .66f, 1.30f), new(.415f, .250f, .165f)),
        ["yohei"] = (new(.050f, .046f, .042f, .50f), new(.56f, .55f, .52f, .95f), new(.455f, .280f, .190f)),
        ["kasaji"] = (new(.050f, .046f, .042f, .44f), new(.56f, .55f, .52f, .92f), new(.485f, .302f, .205f)),
        ["donen"] = (new(.018f, .015f, .013f, .50f), new(.30f, .29f, .27f, .05f), new(.485f, .294f, .192f)),
        ["tenzo"] = (new(.030f, .027f, .024f, .50f), new(.40f, .39f, .37f, .45f), new(.515f, .312f, .210f)),
        ["rosen"] = (new(.110f, .106f, .100f, .50f), new(.70f, .69f, .66f, 1.30f), new(.485f, .315f, .218f)),
        ["shoan"] = (new(.016f, .012f, .010f, .46f), new(.10f, .09f, .08f, -.60f), new(.560f, .355f, .245f)),
        ["eko"] = (new(.017f, .013f, .010f, .48f), new(.24f, .23f, .22f, -.30f), new(.420f, .242f, .152f)),
        ["gyoku"] = (new(.055f, .050f, .046f, .50f), new(.58f, .57f, .54f, 1.0f), new(.505f, .325f, .224f)),
        ["muneji"] = (new(.040f, .037f, .034f, .50f), new(.44f, .43f, .41f, .78f), new(.445f, .260f, .168f)),
        // They look fifty, and their hair has gone grey as far as it had forty years ago.
        ["sen"] = (new(.013f, .011f, .011f, .30f), new(.42f, .41f, .40f, .10f), new(.560f, .380f, .276f)),
        ["umeno"] = (new(.018f, .014f, .012f, .38f), new(.38f, .37f, .35f, .16f), new(.535f, .345f, .240f)),
        ["kume"] = (new(.022f, .018f, .015f, .42f), new(.42f, .41f, .39f, .40f), new(.430f, .252f, .158f)),
        ["denzo"] = (new(.024f, .021f, .019f, .40f), new(.46f, .45f, .43f, .50f), new(.505f, .315f, .213f)),
        ["kyubei"] = (new(.018f, .014f, .011f, .48f), new(.30f, .29f, .27f, .12f), new(.425f, .242f, .150f)),
        ["aged"] = (new(.12f, .115f, .11f, .50f), new(.72f, .71f, .69f, 1.35f), new(.500f, .345f, .255f)),
        ["hayato"] = (new(.024f, .019f, .015f, .50f), new(.34f, .33f, .31f, .20f), new(.415f, .242f, .152f)),
        ["kyuzo"] = (new(.017f, .012f, .009f, .46f), new(.10f, .09f, .08f, -.30f), new(.400f, .230f, .142f)),
        ["jiro"] = (new(.014f, .011f, .009f, .46f), new(.08f, .07f, .06f, -.60f), new(.470f, .285f, .185f)),
        // Mohei has bought a house, his mother is blind, and the child has been in it for longer than the house has had that roof.
        // Two who shovel the snow of Yunomori. He has the forehead of the watchman, and she a face from the coast.
        ["goro"] = (new(.026f, .021f, .018f, .48f), new(.12f, .11f, .10f, .35f), new(.455f, .262f, .165f)), ["tami"] = (new(.020f, .015f, .012f, .40f), new(.09f, .08f, .07f, -.40f), new(.500f, .305f, .205f)),
        // Those who only pass by, see Passing.
        ["woodman"] = (new(.036f, .028f, .022f, .50f), new(.26f, .24f, .21f, .30f), new(.445f, .250f, .150f)), ["palmer"] = (new(.10f, .095f, .090f, .50f), new(.58f, .57f, .55f, 1.0f), new(.520f, .330f, .225f)), ["goatgirl"] = (new(.030f, .016f, .010f, .42f), new(.10f, .09f, .08f, -.60f), new(.53f, .325f, .210f)),
        ["oilman"] = (new(.020f, .016f, .014f, .52f), new(.10f, .09f, .08f, -.20f), new(.500f, .300f, .190f)), ["midwife"] = (new(.055f, .048f, .044f, .46f), new(.48f, .46f, .44f, .55f), new(.505f, .318f, .220f)), ["burner"] = (new(.018f, .015f, .013f, .50f), new(.16f, .15f, .14f, .10f), new(.340f, .195f, .125f)),
        // The aunt of Otama, and a carter who was up at the castle.
        ["aunt"] = (new(.040f, .034f, .030f, .46f), new(.40f, .38f, .36f, .70f), new(.500f, .310f, .212f)), ["carter"] = (new(.030f, .025f, .021f, .50f), new(.20f, .185f, .165f, .40f), new(.430f, .245f, .150f)),
        ["mohei"] = (new(.030f, .024f, .020f, .42f), new(.14f, .13f, .12f, .20f), new(.520f, .325f, .220f)), ["ofuku"] = (new(.070f, .066f, .062f, .46f), new(.66f, .65f, .63f, 1.1f), new(.490f, .305f, .205f)), ["warashi"] = (new(.030f, .040f, .085f, .34f), new(.05f, .045f, .04f, -.60f), new(.52f, .355f, .265f)),
        ["mosuke"] = (new(.050f, .046f, .042f, .50f), new(.48f, .47f, .44f, .60f), new(.390f, .222f, .138f)),
        ["tazu"] = (new(.022f, .018f, .015f, .46f), new(.36f, .35f, .33f, .22f), new(.395f, .220f, .132f)),
        ["kinu"] = (new(.014f, .011f, .010f, .38f), new(.10f, .09f, .08f, -.60f), new(.485f, .300f, .200f)),
        // The brides of four autumns, whom nobody has seen since. The sun has not reached them for a while.
        ["bride-first"] = (new(.022f, .018f, .015f, .46f), new(.36f, .35f, .33f, .10f), new(.500f, .330f, .245f)), ["bride-second"] = (new(.016f, .011f, .008f, .40f), new(.10f, .09f, .08f, -.60f), new(.520f, .345f, .255f)),
        ["bride-third"] = (new(.014f, .011f, .010f, .38f), new(.10f, .09f, .08f, -.60f), new(.550f, .365f, .270f)), ["bride-fourth"] = (new(.020f, .013f, .009f, .44f), new(.10f, .09f, .08f, -.60f), new(.560f, .370f, .275f)),
        ["doan"] = (new(.030f, .027f, .024f, .50f), new(.46f, .45f, .43f, .60f), new(.440f, .262f, .168f)),
        ["ine"] = (new(.080f, .076f, .070f, .44f), new(.64f, .63f, .60f, 1.12f), new(.500f, .322f, .220f)),
        ["sakon"] = (new(.021f, .017f, .014f, .40f), new(.42f, .41f, .39f, .34f), new(.435f, .272f, .184f)),
        ["yahei"] = (new(.050f, .046f, .042f, .48f), new(.52f, .51f, .48f, .72f), new(.400f, .230f, .143f)),
        ["rintaro"] = (new(.013f, .010f, .009f, .40f), new(.10f, .09f, .08f, -.60f), new(.505f, .325f, .225f)),
        ["matahachi"] = (new(.018f, .012f, .009f, .48f), new(.10f, .09f, .08f, -.60f), new(.385f, .215f, .128f)),
        ["sakubei"] = (new(.110f, .105f, .098f, .50f), new(.70f, .69f, .66f, 1.30f), new(.370f, .205f, .122f)),
        ["heita"] = (new(.022f, .015f, .011f, .50f), new(.28f, .26f, .23f, .05f), new(.380f, .214f, .131f)),
        ["tome"] = (new(.085f, .080f, .075f, .48f), new(.64f, .63f, .60f, 1.20f), new(.480f, .300f, .200f)),
        ["sango"] = (new(.026f, .016f, .010f, .46f), new(.10f, .09f, .08f, -.60f), new(.48f, .295f, .192f)),
        ["umi"] = (new(.020f, .013f, .009f, .44f), new(.10f, .09f, .08f, -.60f), new(.46f, .275f, .176f)),
        // One who froze on the pass road. Only his head is made here.
        // The head in the hub of the burning wheel. Only his head is made here.
        ["wheel"] = (new(.050f, .040f, .034f, .50f), new(.62f, .56f, .50f, 1.10f), new(.360f, .150f, .085f)),
        ["frozen"] = (new(.020f, .017f, .015f, .50f), new(.60f, .64f, .68f, .35f), new(.36f, .33f, .34f)),
        ["yuki"] = (new(.0075f, .0085f, .0125f, .28f), new(.10f, .09f, .08f, -.60f), new(.66f, .61f, .62f)),
        // She who washes her hair in the rain. Only her head is made here, and nobody sees much of it.
        // She who lies in the hall of roots. Only her head is made here, see Great/NurseLook.cs.
        ["nurse"] = (new(.120f, .108f, .092f, .50f), new(.66f, .60f, .50f, 1.20f), new(.440f, .310f, .218f)),
        ["nure"] = (new(.0070f, .0085f, .0085f, .26f), new(.10f, .09f, .08f, -.60f), new(.37f, .325f, .29f)),
        ["koyuki"] = (new(.013f, .010f, .009f, .42f), new(.10f, .09f, .08f, -.60f), new(.56f, .362f, .255f)),
        ["kuzuha"] = (new(.012f, .010f, .010f, .32f), new(.40f, .39f, .38f, -.20f), new(.640f, .470f, .370f))
    };
    /// <summary>What somebody wears: a man's cut or not, how tall one is beside a metre and a half, the cloth with its second colour and its pattern (see cloth.glsl), the belt, how wide the shoulders are, and how large the head is beside the body, and how broad and long the skull is.</summary>
    private sealed record Outfit(bool Man, float Tall, Vector4 Tone, Vector4 Other, Vector4 Cut, Vector4 Belt, float Wide = 1, float Big = 1, float Broad = 1, float Long = 1, string Straw = "");
    private static readonly Dictionary<string, Outfit> Outfits = Dyed(new()
    {
        ["oyuki"] = new(false, .92f, default, default, default, new(.045f, .050f, .075f, .74f)),
        // The white one that was sewn for the bride of this year, over red, as a bride wears it.
        ["chiyo"] = new(false, 1.02f, new(.49f, .458f, .400f, .60f), new(.58f, .555f, .50f, 0), new(3, .040f, .10f, .55f), new(.52f, .49f, .44f, .60f)),
        // Those before her. The white has lain in the forest with them.
        ["bride-first"] = new(false, 1.03f, new(.30f, .285f, .25f, .60f), new(.42f, .40f, .36f, 0), new(3, .040f, .10f, .55f), new(.36f, .34f, .30f, .60f), 1.05f, 1, 1, 1, "bride"),
        ["bride-second"] = new(false, .99f, new(.33f, .31f, .275f, .60f), new(.42f, .40f, .36f, 0), new(3, .040f, .10f, .55f), new(.36f, .34f, .30f, .60f), 1.0f, 1, 1, 1, "bride"),
        ["bride-third"] = new(false, .97f, new(.35f, .33f, .29f, .60f), new(.42f, .40f, .36f, 0), new(3, .040f, .10f, .55f), new(.36f, .34f, .30f, .60f), .96f, 1, 1, 1, "bride"),
        ["bride-fourth"] = new(false, 1.00f, new(.37f, .35f, .305f, .60f), new(.42f, .40f, .36f, 0), new(3, .040f, .10f, .55f), new(.36f, .34f, .30f, .60f), .97f, 1, 1, 1, "bride"),
        ["tadasuke"] = new(true, 1.10f, new(.030f, .024f, .022f, .66f), new(.060f, .050f, .042f, 0), new(1, .010f, .15f, 0), new(.10f, .085f, .070f, .70f), 1.1f, 1f, 0.985f, 1.05f),
        ["genzo"] = new(true, 1.11f, new(.032f, .045f, .078f, .84f), new(.05f, .065f, .10f, 0), new(0, .02f, 1, 0), new(.050f, .038f, .028f, .80f), 1.15f, 0.97f, 1.035f, 1f),
        ["otama"] = new(false, 1.03f, new(.185f, .075f, .038f, .74f), new(.095f, .042f, .028f, 0), new(2, .026f, .35f, 0), new(.045f, .055f, .040f, .70f), 1.07f, 1f, 1.055f, 0.975f),
        ["bloodless"] = new(false, 1.03f, new(.185f, .075f, .038f, .74f), new(.095f, .042f, .028f, 0), new(2, .026f, .35f, 0), new(.045f, .055f, .040f, .70f), 1.07f, 1f, 1.055f, 0.975f),
        ["suma"] = new(false, .955f, new(.100f, .088f, .078f, .82f), new(.21f, .19f, .165f, 0), new(4, .030f, .8f, 0), new(.050f, .035f, .045f, .78f), 0.94f, 1.02f, 0.97f, 0.94f),
        ["jinbei"] = new(true, 1.13f, new(.060f, .078f, .110f, .86f), new(.17f, .175f, .18f, 0), new(1, .024f, .9f, 0), new(.11f, .09f, .065f, .84f), 1.12f, 0.95f, 1.02f, 1.02f),
        ["kichi"] = new(true, .79f, new(.115f, .100f, .072f, .86f), new(.045f, .058f, .085f, 0), new(2, .019f, .9f, 0), new(.12f, .05f, .03f, .80f), 0.94f, 1.27f),
        ["gonta"] = new(true, 1.06f, new(.225f, .118f, .040f, .88f), new(.090f, .046f, .028f, 0), new(0, .066f, .4f, 0), new(.040f, .045f, .060f, .84f), 1.02f, 1.03f, 1.075f, 0.95f),
        ["sada"] = new(false, 1.04f, new(.028f, .036f, .070f, .72f), new(.32f, .33f, .36f, 0), new(3, .030f, .2f, 0), new(.115f, .030f, .024f, .66f), 0.93f, 1f, 0.93f, 1.04f),
        ["wife"] = new(false, 1.01f, new(.075f, .090f, .070f, .86f), new(.155f, .155f, .120f, 0), new(1, .018f, .9f, 0), new(.14f, .085f, .035f, .80f), 1f, 1f, 1.03f, 0.97f),
        // Flour lies on the shoulders of the miller, and his daughter wears what was her mother's, cut down.
        ["miller"] = new(true, 1.10f, new(.082f, .086f, .092f, .88f), new(.165f, .158f, .142f, 0), new(1, .030f, .9f, 0), new(.060f, .062f, .070f, .84f), .95f, .98f, .95f, 1.05f),
        ["suzu"] = new(false, .77f, new(.075f, .115f, .175f, .84f), new(.36f, .37f, .36f, 0), new(4, .028f, .6f, 0), new(.21f, .10f, .040f, .80f), .96f, 1.20f, 1.02f, .97f),
        // He has walked with his tea box all his life, and has become thin over it.
        ["shichi"] = new(true, 1.02f, new(.105f, .125f, .070f, .84f), new(.060f, .070f, .045f, 0), new(2, .024f, .7f, 0), new(.16f, .12f, .07f, .82f), .93f, 1.0f, .98f, 1.02f),
        ["mei"] = new(false, .56f, new(.235f, .050f, .034f, .84f), new(.46f, .30f, .22f, 0), new(4, .034f, .6f, 0), new(.10f, .12f, .07f, .80f), 1f, 1.62f),
        // People of the winter country, in straw against the snow.
        ["isaku"] = new(true, 1.08f, new(.040f, .050f, .072f, .88f), new(.10f, .11f, .13f, 0), new(1, .026f, 1, 0), new(.07f, .06f, .05f, .84f), 1.0f, .98f, .95f, 1.06f, "hat"),
        ["tokuji"] = new(true, 1.01f, new(.090f, .068f, .045f, .88f), new(.17f, .14f, .10f, 0), new(2, .024f, 1, 0), new(.05f, .06f, .08f, .84f), 1.08f, 1.02f, 1.06f, .97f, "cape"),
        // The one who grows. Only his head is made here, and it is shaved.
        ["monk"] = new(true, 1, new(.030f, .032f, .036f, .86f), new(.05f, .05f, .055f, 0), new(0, .02f, .6f, 0), new(.12f, .08f, .04f, .8f), Straw: "hat"),
        ["front"] = new(true, 1, new(.030f, .032f, .036f, .86f), new(.05f, .05f, .055f, 0), new(0, .02f, .6f, 0), new(.12f, .08f, .04f, .8f), Straw: "cape"),
        // Who washes beans is as high as a cat that sits, and his head is as large as his patience.
        ["washer"] = new(true, .60f, new(.105f, .075f, .040f, .88f), new(.05f, .045f, .03f, 0), new(1, .022f, 1, 0), new(.06f, .05f, .04f, .84f), .95f, 1.75f, 1.06f, .94f),
        // He carries wood and ash all day, and she has never carried anything.
        ["yasu"] = new(true, 1.10f, new(.062f, .052f, .044f, .88f), new(.12f, .10f, .08f, 0), new(1, .020f, 1, 0), new(.045f, .055f, .075f, .86f), 1.02f, .98f, .98f, 1.02f),
        ["shino"] = new(false, 1.05f, new(.060f, .030f, .046f, .62f), new(.20f, .155f, .12f, 0), new(3, .034f, .22f, 0), new(.155f, .125f, .070f, .56f), .97f, .98f, .96f, 1.02f),
        // The guests of the bath. What they wear hangs in the house. The old woman bathes in a shirt of linen, as people did in the time of her mother.
        ["kanbei"] = new(true, 1.15f, new(.070f, .058f, .042f, .88f), new(.13f, .11f, .08f, 0), new(1, .030f, 1, 0), new(.05f, .05f, .06f, .84f), 1.15f, .97f, 1.05f, 1.0f),
        ["dokai"] = new(true, 1.08f, new(.052f, .050f, .048f, .86f), new(.09f, .09f, .085f, 0), new(0, .02f, 1, 0), new(.10f, .092f, .080f, .84f), .98f, .98f, .97f, 1.04f),
        ["roku"] = new(true, 1.12f, new(.045f, .062f, .090f, .86f), new(.13f, .14f, .15f, 0), new(1, .022f, .9f, 0), new(.10f, .08f, .06f, .84f), 1.06f, .95f, 1.0f, 1.02f),
        ["toyo"] = new(false, .92f, new(.40f, .37f, .32f, .50f), new(.36f, .33f, .28f, 0), new(0, .040f, .2f, 0), new(.36f, .33f, .28f, .60f), 1.02f, 1.04f, 1.04f, .95f),
        // A work coat that was blue once, and a straw cape that he wears in the sun as well.
        ["genpachi"] = new(true, 1.07f, new(.090f, .118f, .150f, .90f), new(.17f, .20f, .225f, 0), new(1, .030f, 1, 0), new(.12f, .10f, .075f, .86f), .98f, .98f, .97f, 1.03f, "rain"),
        // The people of the rain coast: indigo that salt and sun have eaten, and patches of other blues.
        ["isa"] = new(false, 1.08f, new(.052f, .072f, .105f, .90f), new(.16f, .18f, .20f, 0), new(1, .034f, 1, 0), new(.19f, .060f, .034f, .84f), 1.13f, .98f, 1.04f, 1.0f, "shore"),
        ["nami"] = new(false, .86f, new(.115f, .145f, .175f, .90f), new(.25f, .26f, .26f, 0), new(4, .024f, 1, 0), new(.070f, .075f, .085f, .84f), .92f, 1.13f, .97f, 1.0f, "shore"),
        ["haru"] = new(false, 1.04f, new(.075f, .100f, .125f, .90f), new(.19f, .21f, .21f, 0), new(2, .026f, 1, 0), new(.15f, .11f, .055f, .84f), 1.07f, 1.0f, 1.05f, .98f, "shore"),
        // Straw on the back only, so that both arms are free for the pole, and bare legs below it.
        ["ferryman"] = new(true, 1.01f, new(.088f, .092f, .098f, .90f), new(.150f, .145f, .130f, 0), new(1, .026f, 1, 0), new(.085f, .060f, .042f, .88f), .93f, .99f, .97f, 1.02f, "ferry"),
        // The sword smith on the pass road: the coat in which he worked, black at the sleeves from a fire that is out.
        // Two sisters in the same worn cotton, which their mother cut from one piece. One has lost its blue to the sun and one to the steam.
        ["masa"] = new(false, .99f, new(.085f, .110f, .150f, .88f), new(.20f, .22f, .25f, 0), new(1, .022f, .8f, 0), new(.10f, .060f, .040f, .86f), 1.14f, 1.02f, 1.05f, .97f, "salt"),
        ["suga"] = new(false, 1.0f, new(.120f, .130f, .140f, .90f), new(.23f, .24f, .25f, 0), new(1, .022f, .8f, 0), new(.10f, .060f, .040f, .86f), .93f, 1.0f, 1.02f, .98f, "shore"),
        // A robe that was white, and trousers of a blue that one sees only beside the white.
        ["priest"] = new(true, 1.06f, new(.47f, .455f, .42f, .84f), new(.52f, .51f, .48f, 0), new(3, .040f, .06f, 0), new(.17f, .22f, .27f, .82f), .96f, .99f, .95f, 1.05f),
        ["fuki"] = new(false, .90f, new(.050f, .050f, .056f, .92f), new(.115f, .115f, .12f, 0), new(1, .018f, .9f, 0), new(.045f, .040f, .040f, .86f), .90f, 1.0f, 1.0f, .97f, "shore"),
        // A father and his child from another coast, who come home by the light of Amagaura. Homes.
        ["late"] = new(true, .99f, new(.040f, .046f, .062f, .90f), new(.10f, .10f, .10f, 0), new(1, .020f, 1, 0), new(.070f, .055f, .040f, .86f), .94f, 1.02f, .97f, 1.03f, "ferry"),
        ["late-child"] = new(true, .79f, new(.100f, .120f, .135f, .86f), new(.045f, .058f, .085f, 0), new(2, .019f, .9f, 0), new(.12f, .05f, .03f, .80f), 0.94f, 1.27f),
        ["yohei"] = new(true, .99f, new(.040f, .046f, .062f, .90f), new(.10f, .10f, .10f, 0), new(1, .020f, 1, 0), new(.070f, .055f, .040f, .86f), .94f, 1.02f, .97f, 1.03f, "hat"),
        // The maker of umbrellas: cotton that was grey, stiff with glue at the front, and sleeves that never come down.
        ["kasaji"] = new(true, 1.07f, new(.088f, .092f, .082f, .90f), new(.17f, .175f, .15f, 0), new(1, .020f, .9f, 0), new(.16f, .105f, .050f, .86f), .90f, .99f, .94f, 1.05f, "shore"),
        // The monks of the long wind, in brown that was dyed with bark and has faded on each of them in another way.
        ["donen"] = new(true, 1.08f, new(.088f, .058f, .036f, .92f), new(.12f, .085f, .055f, 0), new(0, .02f, .9f, 0), new(.040f, .034f, .028f, .86f), .99f, .98f, 1.0f, 1.0f),
        ["tenzo"] = new(true, 1.02f, new(.100f, .070f, .046f, .92f), new(.13f, .095f, .065f, 0), new(0, .02f, .9f, 0), new(.055f, .045f, .034f, .86f), 1.24f, 1.03f, 1.06f, .96f, "salt"),
        ["rosen"] = new(true, .97f, new(.112f, .082f, .058f, .92f), new(.14f, .11f, .08f, 0), new(0, .02f, .9f, 0), new(.055f, .045f, .034f, .86f), .89f, 1.01f, .96f, 1.03f),
        ["shoan"] = new(true, .90f, new(.078f, .050f, .031f, .92f), new(.11f, .08f, .05f, 0), new(0, .02f, .9f, 0), new(.040f, .034f, .028f, .86f), .87f, 1.16f, .99f, .98f),
        ["eko"] = new(true, 1.14f, new(.070f, .047f, .031f, .92f), new(.10f, .075f, .05f, 0), new(0, .02f, .9f, 0), new(.040f, .034f, .028f, .86f), 1.08f, .96f, 1.02f, 1.02f),
        ["gyoku"] = new(true, 1.04f, new(.098f, .072f, .052f, .92f), new(.13f, .10f, .07f, 0), new(0, .02f, .9f, 0), new(.055f, .045f, .034f, .86f), .91f, .98f, .94f, 1.05f),
        ["muneji"] = new(true, 1.10f, new(.034f, .036f, .042f, .88f), new(.075f, .070f, .062f, 0), new(1, .022f, 1, 0), new(.095f, .072f, .048f, .86f), 1.03f, .97f, 1.0f, 1.04f),
        // Tokowa: good cloth that is older than it looks, washed pale and mended so well that one has to look for it.
        ["sen"] = new(false, 1.05f, new(.150f, .118f, .150f, .70f), new(.34f, .30f, .32f, 0), new(3, .034f, .2f, 0), new(.24f, .20f, .12f, .60f), .94f, .97f, .96f, 1.03f),
        ["umeno"] = new(false, .98f, new(.150f, .165f, .110f, .84f), new(.29f, .30f, .22f, 0), new(4, .026f, .5f, 0), new(.20f, .085f, .060f, .80f), 1.10f, 1.02f, 1.06f, .96f),
        ["kume"] = new(false, 1.0f, new(.120f, .135f, .165f, .86f), new(.27f, .28f, .30f, 0), new(1, .022f, .7f, 0), new(.15f, .12f, .10f, .82f), .94f, 1f, .96f, 1.03f),
        ["denzo"] = new(true, 1.08f, new(.098f, .092f, .088f, .80f), new(.20f, .19f, .18f, 0), new(1, .014f, .4f, 0), new(.060f, .058f, .070f, .74f), 1.02f, 1f, .97f, 1.06f),
        ["kyubei"] = new(true, 1.07f, new(.150f, .108f, .060f, .88f), new(.075f, .060f, .042f, 0), new(2, .024f, .8f, 0), new(.050f, .062f, .085f, .84f), 1.16f, .98f, 1.05f, .98f),
        ["aged"] = new(false, 1.0f, new(.150f, .118f, .150f, .70f), new(.34f, .30f, .32f, 0), new(3, .034f, .2f, 0), new(.24f, .20f, .12f, .60f), .88f, .99f, .94f, 1.03f),
        // Four of the two armies that the winter had stopped. They have borrowed their faces.
        ["hayato"] = new(true, 1.10f, new(.060f, .022f, .020f, .88f), new(.12f, .09f, .07f, 0), new(1, .026f, 1, 0), new(.045f, .04f, .04f, .86f), 1.08f, .97f, .97f, 1.05f),
        ["kyuzo"] = new(true, 1.04f, new(.036f, .046f, .070f, .88f), new(.11f, .10f, .09f, 0), new(1, .024f, 1, 0), new(.10f, .035f, .028f, .86f), 1.0f, 1.0f, 1.03f, 1.0f, "cape"),
        ["jiro"] = new(true, .96f, new(.115f, .110f, .100f, .90f), new(.07f, .07f, .08f, 0), new(1, .022f, 1, 0), new(.05f, .06f, .08f, .84f), .90f, 1.0f, .97f, 1.0f),
        ["mosuke"] = new(true, 1.03f, new(.050f, .044f, .036f, .88f), new(.12f, .10f, .08f, 0), new(2, .026f, 1, 0), new(.09f, .04f, .03f, .86f), 1.02f, .98f, 1.0f, 1.03f, "cape"),
        // Those who are on the way.
        ["tazu"] = new(false, 1.04f, new(.040f, .060f, .100f, .90f), new(.13f, .16f, .20f, 0), new(1, .026f, .9f, 0), new(.17f, .090f, .045f, .86f), 1.12f, .99f, 1.10f, .96f, "shore"),
        ["kinu"] = new(false, .97f, new(.105f, .042f, .052f, .88f), new(.30f, .24f, .17f, 0), new(4, .026f, .8f, 0), new(.045f, .060f, .085f, .84f), .93f, 1.0f, .97f, 1.02f, "ferry"),
        ["doan"] = new(true, 1.07f, new(.070f, .066f, .062f, .92f), new(.11f, .105f, .10f, 0), new(0, .02f, .9f, 0), new(.045f, .040f, .036f, .88f), .90f, .97f, .96f, 1.05f),
        ["ine"] = new(false, .93f, new(.44f, .425f, .39f, .90f), new(.50f, .49f, .46f, 0), new(3, .030f, .05f, 0), new(.12f, .115f, .11f, .86f), .98f, 1.02f, 1.0f, .98f),
        ["sakon"] = new(true, 1.20f, new(.060f, .066f, .074f, .84f), new(.14f, .14f, .13f, 0), new(1, .020f, .8f, 0), new(.050f, .030f, .026f, .82f), .90f, .96f, .92f, 1.08f),
        ["yahei"] = new(true, 1.01f, new(.105f, .070f, .044f, .88f), new(.17f, .13f, .09f, 0), new(2, .024f, 1, 0), new(.040f, .040f, .046f, .86f), 1.08f, .99f, 1.05f, 1.0f),
        ["rintaro"] = new(true, .96f, new(.058f, .080f, .070f, .82f), new(.20f, .22f, .19f, 0), new(4, .026f, .7f, 0), new(.090f, .078f, .054f, .82f), 1.16f, 1.02f, 1.10f, .98f, "road"),
        ["matahachi"] = new(true, 1.03f, new(.33f, .31f, .27f, .90f), new(.060f, .085f, .130f, 0), new(4, .034f, .9f, 0), new(.040f, .055f, .085f, .86f), .92f, .97f, 1.03f, 1.04f, "shore"),
        ["sakubei"] = new(true, .99f, new(.082f, .074f, .054f, .92f), new(.16f, .14f, .10f, 0), new(2, .020f, .9f, 0), new(.055f, .070f, .095f, .86f), .93f, 1.02f, .98f, 1.0f, "shore"),
        ["heita"] = new(true, 1.06f, new(.105f, .100f, .085f, .90f), new(.18f, .175f, .15f, 0), new(1, .028f, 1, 0), new(.052f, .072f, .105f, .86f), 1.0f, 1.0f, 1.0f, 1.0f, "shore"),
        ["tome"] = new(false, .93f, new(.085f, .088f, .092f, .90f), new(.18f, .18f, .175f, 0), new(1, .020f, 1, 0), new(.075f, .055f, .050f, .84f), 1.0f, 1.04f, 1.03f, .95f, "shore"),
        ["sango"] = new(true, .80f, new(.060f, .085f, .120f, .90f), new(.20f, .22f, .23f, 0), new(2, .030f, 1, 0), new(.17f, .13f, .07f, .84f), .94f, 1.26f, 1.03f, .97f, "shore"),
        ["goro"] = new(true, 1.09f, new(.060f, .085f, .080f, .84f), new(.28f, .25f, .19f, 0), new(1, .030f, .5f, 0), new(.24f, .09f, .04f, .76f), 1.16f, 1.0f, 1.12f, 1.0f), ["tami"] = new(false, 1.0f, new(.215f, .105f, .045f, .82f), new(.40f, .31f, .20f, 0), new(4, .028f, .5f, 0), new(.05f, .075f, .12f, .78f), 1.04f, 1.0f, 1.04f, 1.0f),
        ["woodman"] = new(true, 1.05f, new(.060f, .105f, .070f, .84f), new(.26f, .30f, .18f, 0), new(1, .030f, .5f, 0), new(.25f, .10f, .03f, .80f), 1.10f, 1.0f, 1.10f, 1.0f), ["palmer"] = new(true, 1.06f, new(.62f, .60f, .55f, .88f), new(.50f, .48f, .44f, 0), new(0, .02f, .5f, 0), new(.10f, .07f, .16f, .80f), .96f, 1.0f, .98f, 1.02f, "road"),
        ["goatgirl"] = new(false, .76f, new(.300f, .165f, .035f, .84f), new(.50f, .36f, .14f, 0), new(4, .030f, .6f, 0), new(.20f, .035f, .045f, .80f), 1.0f, 1.24f), ["oilman"] = new(true, 1.03f, new(.055f, .085f, .150f, .84f), new(.34f, .33f, .28f, 0), new(3, .032f, .5f, 0), new(.28f, .16f, .04f, .80f), .98f, 1.0f, 1.03f, 1.0f),
        ["midwife"] = new(false, .98f, new(.130f, .070f, .140f, .84f), new(.34f, .24f, .32f, 0), new(2, .028f, .4f, 0), new(.36f, .30f, .20f, .80f), 1.04f, 1.0f, 1.02f, 1.0f), ["burner"] = new(true, 1.08f, new(.055f, .050f, .046f, .88f), new(.15f, .12f, .09f, 0), new(1, .026f, .9f, 0), new(.20f, .06f, .03f, .84f), 1.08f, 1.0f, 1.08f, 1.02f),
        ["aunt"] = new(false, .97f, new(.150f, .175f, .080f, .84f), new(.40f, .33f, .20f, 0), new(2, .030f, .4f, 0), new(.26f, .085f, .035f, .80f), 1.06f, 1.0f, 1.03f, 1.0f), ["carter"] = new(true, 1.07f, new(.135f, .080f, .050f, .84f), new(.34f, .28f, .19f, 0), new(1, .034f, .5f, 0), new(.045f, .070f, .120f, .80f), 1.14f, 1.0f, 1.12f, 1.0f),
        ["mohei"] = new(true, 1.0f, new(.070f, .085f, .130f, .72f), new(.30f, .27f, .20f, 0), new(3, .020f, .3f, 0), new(.20f, .15f, .06f, .66f), 1.12f, 1.02f, 1.10f, .97f), ["ofuku"] = new(false, .90f, new(.165f, .150f, .175f, .70f), new(.34f, .32f, .30f, 0), new(0, .034f, .2f, 0), new(.11f, .10f, .13f, .72f), 1.0f, 1.04f, 1.02f, .95f), ["warashi"] = new(false, .70f, new(.330f, .030f, .026f, .74f), new(.62f, .50f, .34f, 0), new(4, .034f, .6f, 0), new(.42f, .28f, .07f, .70f), .98f, 1.32f, 1.04f, .96f),
        ["umi"] = new(false, .69f, new(.150f, .060f, .045f, .90f), new(.30f, .24f, .20f, 0), new(4, .030f, 1, 0), new(.060f, .085f, .12f, .84f), .98f, 1.32f, 1.04f, .96f, "shore"),
        // What Oyuki wears when she goes out: she has dyed it herself, with the bark of a maple, and it did not take everywhere.
        ["wayfarer"] = new(false, 1, new(.190f, .062f, .034f, .84f), new(.36f, .19f, .115f, 0), new(3, .070f, .80f, .45f), new(.045f, .062f, .105f, .82f), Straw: "road"),
        ["wheel"] = new(true, 1, new(.030f, .024f, .020f, .86f), new(.05f, .04f, .035f, 0), new(0, .02f, .6f, 0), new(.12f, .06f, .03f, .8f)),
        ["frozen"] = new(true, 1, new(.030f, .032f, .036f, .86f), new(.05f, .05f, .055f, 0), new(0, .02f, .6f, 0), new(.12f, .08f, .04f, .8f)),
        ["drowned"] = new(true, 1, new(.014f, .017f, .021f, .42f), new(.05f, .05f, .055f, 0), new(0, .02f, .6f, 0), new(.12f, .08f, .04f, .8f)),
        // He has stood at a gate for forty winters, in the coat of a lord who is ice.
        // She goes from village to village with a song, in indigo that was mended by others.
        ["setsu"] = new(false, 1.02f, new(.034f, .046f, .078f, .88f), new(.11f, .125f, .155f, 0), new(1, .024f, 1, 0), new(.17f, .060f, .036f, .84f), .95f, .99f, .97f, 1.02f, "hat"),
        ["kurobei"] = new(true, 1.06f, new(.060f, .034f, .030f, .88f), new(.13f, .10f, .08f, 0), new(1, .026f, 1, 0), new(.05f, .045f, .04f, .86f), 1.04f, .97f, .94f, 1.07f, "hat"),
        // The guest who asks for cold water. Her robe has no pattern, and its hem lies on the snow.
        ["yuki"] = new(false, 1.10f, new(.60f, .63f, .68f, .55f), new(.62f, .65f, .70f, 0), new(3, .040f, .10f, .2f), new(.55f, .58f, .64f, .60f), .94f, .95f, .96f, 1.03f),
        ["nurse"] = new(false, 1.0f, new(.55f, .52f, .45f, .86f), new(.55f, .52f, .45f, 0), new(0, .02f, .6f, 0), new(.45f, .45f, .42f, .60f), Broad: .98f, Long: 1.03f),
        ["nure"] = new(false, 1.0f, new(.40f, .40f, .41f, .55f), new(.42f, .42f, .43f, 0), new(3, .040f, .10f, .2f), new(.45f, .45f, .42f, .60f)),
        ["koyuki"] = new(false, .73f, new(.200f, .042f, .034f, .86f), new(.44f, .30f, .25f, 0), new(4, .026f, .6f, 0), new(.07f, .10f, .15f, .80f), 1.0f, 1.26f, 1.03f, .97f, "hood"),
        // Everything on her is right, and nothing is worn.
        ["kuzuha"] = new(false, 1.05f, new(.200f, .205f, .225f, .74f), new(.36f, .37f, .40f, 0), new(3, .034f, .15f, 0), new(.17f, .045f, .036f, .70f), .93f, .98f, .97f, .99f, "hat")
    });
    public static float High(string name) => Outfits[name].Tall;
    public float Tall => Outfits[_model.Name].Tall;
    /// <summary>How far the left and the right shoulder hang lower than those of others.</summary>
    private (float Left, float Right) Sunk_ => _model.Name == "ferryman" ? (-.006f, .030f) : default;
    public static IEnumerable<string> Names => Colours.Keys;
    /// <summary>Whether everything that makes a picture of somebody has arrived. See <see cref="Later"/>.</summary>
    public static bool Here(string name) => Later.Here(Card(name)) && Later.Here("folk_wear_") && Later.Here($"folk_{Face_(name)}_") && (!Bathers.ContainsKey(name) || Later.Here($"folk_{name}_bath"));
    // A line for each, so that two who add one at the same time do not meet.
    private static string Face_(string name) => name switch
    {
        "mei" or "sango" => "kichi", "bloodless" => "otama", "drowned" or "frozen" => "heita", "roku" => "jinbei", "tome" => "toyo", "umi" => "koyuki", "monk" => "isaku", "washer" => "tokuji",
        "front" => "isaku",
        "late" => "yohei", "late-child" => "kichi",
        "mohei" => "denzo", "ofuku" => "toyo", "warashi" => "koyuki",
        "wayfarer" => "oyuki",
        "goro" => "yohei", "tami" => "tazu", "aunt" => "umeno", "carter" => "heita",
        "woodman" => "yohei", "palmer" => "muneji", "goatgirl" => "koyuki", "oilman" => "shichi", "midwife" => "sen", "burner" => "mosuke",
        "wheel" => "dokai",
        "nure" => "yuki",
        "bride-first" => "tazu", "bride-second" => "haru", "bride-third" => "kinu", "bride-fourth" => "wife",
        "nurse" => "ine",
        _ => name
    };
    // The faces of the winter country come later than those of the village.
    private static readonly HashSet<string> Later_ = ["isaku", "tokuji", "koyuki", "kuzuha", "yasu", "shino", "kanbei", "dokai", "toyo", "yuki", "genpachi", "isa", "nami", "haru", "heita", "shichi", "ferryman", "sen", "umeno", "kume", "denzo", "kyubei", "aged", "muneji", "masa", "suga", "priest", "kurobei", "setsu", "yohei", "fuki", "kasaji", "donen", "tenzo", "rosen", "shoan", "eko", "gyoku", "hayato", "kyuzo", "jiro", "mosuke", "tazu", "kinu", "doan", "ine", "matahachi", "sakubei", "sakon", "yahei", "rintaro"];
    private static string Card(string name) => Later_.Contains(Face_(name)) ? "folk_winter" : "folk_looks";
    private readonly Model _model;
    /// <summary>The bones and shapes of the near head.</summary>
    internal readonly SkinnedModel Full;
    public Likeness(string name = "oyuki")
    {
        var model = _model = Of(name); Full = model.Bones; _rest = Full.Bones[Full.FindBone("neck")].Translation; _shape = new float[Full.Morphs.Count];
    }

    /// <summary>Makes only the head, from close by and from afar.</summary>
    public static void Faces(string name) { _ = new Likeness(name); for (int level = 1; level < 3; level++) _ = Of(name).Heads[level].Value; }
    /// <summary>Everything that a picture of somebody needs in this dress, from far to near, one piece after the other. Any thread may make it. See <see cref="People.Ahead"/>.</summary>
    public static IEnumerable<Action> Ahead(string name, Kind dressed, bool sits)
    {
        yield return () => _ = new Likeness(name);
        for (int level = 2; level >= 0; level--)
        {
            int head = level + 3 * (int)dressed, body = dressed == Kind.Bathing && !sits ? -1 : sits && dressed == Kind.Out && Outfits[name].Straw is "cape" or "hat" or "rain" ? 8 + level : 2 * level + (sits ? 0 : 1);
            if (level > 0) yield return () => _ = Of(name).Heads[head].Value; if (body >= 0) yield return () => _ = Of(name).Bodies[body].Value;
            if (level == 2 && dressed == Kind.Out && body is 4 or 5) { yield return () => _ = Of(name).Dots[0].Value; yield return () => _ = Of(name).Dots[body - 3].Value; }
        }
    }

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    // What is only read to make something else from it stays packed.
    private static SkinnedModel Rig(string id) { if (id.StartsWith("folk_", StringComparison.Ordinal) && (id.EndsWith("_head", StringComparison.Ordinal) || id.EndsWith("_hair", StringComparison.Ordinal))) return Packed(id); var rig = Later.Of(id).Rig(id); foreach (var p in rig.Parts) if (p.Name is not ("skin" or "near" or "mid" or "far")) p.Mesh.CompressCpuCopy(); return rig; }
    private static readonly MaterialState Solid_ = new() { Blend = MaterialBlend.Opaque };
    private static readonly ShaderMaterial Face = Files.Surface("folk_face").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.44f, .17f, .10f), ScatterDepth = .0030f }, Solid_);
    private static readonly ShaderMaterial Eye = Files.Surface("folk_eyes").CreateMaterial(new PbrMaterial(Vector4.One, 0, .06f), Solid_);
    private static readonly ShaderMaterial Hair = Files.Surface("folk_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Hair = new HairShading(Depth: .006f, Backlight: .22f) }, Solid_);
    // How old the hands are, from 0 to 1: spots, veins and blotches come with the years.
    /// <summary>What somebody wears of straw against the weather, or nothing.</summary>
    internal static string Straws(string name) => Outfits.TryGetValue(name, out var own) ? own.Straw : "";
    private static float Years(string name) => name switch { "chiyo" or "suzu" or "shoan" or "koyuki" or "yuki" or "nami" or "sango" or "umi" or "warashi" => .06f, "kichi" or "jiro" => .2f, "wife" or "haru" or "kinu" or "matahachi" => .28f, "rintaro" => .16f, "sakon" => .55f, "kuzuha" => .10f, "otama" or "setsu" => .3f, "jinbei" or "miller" or "roku" or "yasu" or "kyuzo" or "heita" or "eko" or "sen" => .45f, "shino" => .5f, "sada" or "gonta" or "tadasuke" or "umeno" or "kume" or "denzo" or "kyubei" or "donen" or "tenzo" or "hayato" or "mosuke" or "tazu" or "doan" => .6f, _ => 1 };
    /// <summary>What the work leaves on somebody, see face.glsl: 1 is nothing, 2 soot, 3 flour, 4 the dust of the road, 5 freckles. And how much one sweats at it.</summary>
    private static (int Lies, float Sweat) Trade(string name) => name switch { "oyuki" => (6, 0), "genzo" => (2, .62f), "miller" => (3, .12f), "jinbei" or "roku" => (4, .50f), "gonta" => (4, .35f), "genpachi" or "isa" or "ferryman" => (1, .25f), "suzu" or "nami" or "haru" => (5, .05f), "otama" => (1, .30f), "yasu" => (2, .55f), "matahachi" or "kyuzo" or "heita" or "mosuke" => (4, .30f), "tenzo" => (1, .35f), _ => (1, 0) };
    /// <summary>How much rain runs down the face, from 0 to 1.</summary>
    public float Rained { get; set; }
    // Each has a number of their own, for the places of spots and moles.
    private Vector4 Worked { get { var (lies, sweat) = Trade(_model.Name); return new(1 - Rained, 1 - sweat, lies + _model.Name.Aggregate(7, (h, c) => (h * 31 + c) % 9973) / 9973f * .98f + .01f, Warm >= 0 ? 1 - .4f * Math.Min(1, Warm) : .5f + .45f * Math.Max(-1, Warm)); } }
    private static readonly ShaderMaterial Palms = Files.Surface("folk_hand").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.44f, .17f, .10f), ScatterDepth = .0030f }, Solid_);
    private static readonly PbrMaterial Lacquer = new(Vector4.One, 0, .28f);
    private static readonly PbrMaterial Tooth = new(new(.66f, .56f, .41f, 1), 0, .45f) { Scatter = new(.2f, .16f, .10f), ScatterDepth = .002f };
    private static readonly ShaderMaterial Tongue = Files.Surface("folk_hand").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), Solid_).With("tone", new Vector4(.34f, .10f, .085f, 1));

    /// <summary>The head: near, across a room, and far away. The parts of the near one keep their shapes.</summary>
    private static (SkinnedModel, Pin[]) Dress(Model who, int level, Kind kind)
    {
        bool wet = kind is Kind.Bathing or Kind.Soaked; var skin_ = wet ? who.Skin.With("moist", new Vector4(1, 0, 0, 0)) : who.Skin;
        var from = Rig($"folk_{who.Made}_head" + level switch { 0 => "", 1 => "_mid", _ => "_far" }); var parts = new List<SkinPart>();
        foreach (var part in from.Parts) parts.Add(part.Name == "bristles" ? Bristles(from, part, who.Bristle) : Wear(from, part, part.Name switch { "skin" => m => new(Shorn(who.Name) ? Unparted(m) : Under(m), Only(m, v => v.UV.Y < .92f)) { Shading = skin_ }, "eyes" => m => new(m.Vertices, m.Indices) { Shading = Eye }, "throat" => m => new(Sunk(m), Only(m, v => MathF.Abs(v.Position.X) < .125f)) { Shading = who.Breast }, "tongue" => m => new([.. m.Vertices.Select(v => v with { Color = new(v.Color.X * .34f * Math.Clamp((v.Position.Z - .085f + .040f) / .034f, 0, 1), .45f, 0, 1) })], m.Indices) { Shading = Tongue }, _ => m => new(Plain(m), m.Indices) { Material = Tooth } }));
        if (wet && Bathers.ContainsKey(who.Name)) parts.RemoveAll(p => p.Name == "throat");
        int head = from.FindBone("head"); Matrix4x4.Invert(Worlds([.. from.Bones])[head], out var rest); if (!Shorn(who.Name) && who.Name is not ("monk" or "front" or "washer")) foreach (var hair in Combed(who, level, wet)) parts.Add(new(hair.Shading == who.Veil ? "veil" : "hair", hair, [head], [rest], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), hair.Vertices.Length)], []));
        if (kind == Kind.Bathing) parts.AddRange(Bathed(who, from, head, rest, level)); if (kind == Kind.Out && Outfits[who.Name].Straw is ("hat" or "hood" or "ferry" or "salt" or "road") && who.Name != "tenzo") parts.Add(Outfits[who.Name].Straw != "hood" ? Winter.Hat(head, rest, level, Outfits[who.Name].Straw == "ferry" ? .295f : .245f) : Winter.Hood(head, rest, level));
        if (kind == Kind.Out && Outfits[who.Name].Straw == "bride") parts.Add(Winter.Silk(head, rest, level));
        if (kind != Kind.Bathing && (OfShore(who.Name) || who.Name == "priest")) parts.AddRange(Tied(who, from, head, rest, level));
        // A comb, a pin and a cord, whose colours lie in the model.
        foreach (var worn in Rig($"folk_{who.Made}_hair").Parts.Skip(1).Where(p => !p.Name.StartsWith("helm", StringComparison.Ordinal) && (level < 2 || p.Name == "scarf"))) { var small = level == 0 ? worn.Mesh : MeshReducer.Simplify(new Mesh(worn.Mesh.Vertices, worn.Mesh.Indices), (worn.Name, level) switch { ("scarf", 1) => 1000, ("scarf", _) => 500, _ => 500 }); int on = worn.Name == "scarf" ? from.FindBone("neck") : head; Matrix4x4.Invert(Worlds([.. from.Bones])[on], out var still); parts.Add(new(worn.Name, worn.Name == "scarf" ? new Mesh(small.Vertices, small.Indices) { Shading = Worn("folk_robe", true).With("tone", new Vector4(.150f, .052f, .022f, .93f)).With("other", new Vector4(.105f, .040f, .020f, 0)).With("cut", new Vector4(0, .02f, .5f, 0)) } : new Mesh(small.Vertices, small.Indices) { Material = Lacquer }, [on], [still], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), small.Vertices.Length)], [])); }
        // What the cloth is for: a line round the neck, as thin as a thread.
        if (level < 2 && Rig($"folk_{who.Made}_hair").Parts.FirstOrDefault(p => p.Name == "scarf") is { } cloth)
        {
            var wool = cloth.Mesh.Vertices; float top = wool.Max(v => v.Position.Y) - .030f; var axis = new Vector2(wool.Average(v => v.Position.X), wool.Average(v => v.Position.Z)); var skin = from.Parts.First(p => p.Name == "skin").Mesh; const int Around = 72; var ring = new Vector3[Around + 1]; var ix = skin.Indices; var at = skin.Vertices;
            for (int i = 0; i <= Around; i++)
            {
                // Where a ray from the outside meets the skin.
                float a = i * Tau / Around, y = top + .0022f * Sin(a * 2 + .4f); var o = new Vector3(axis.X + .2f * Sin(a), y, axis.Y + .2f * Cos(a)); var d = new Vector3(-Sin(a), 0, -Cos(a)); float near = .16f;
                for (int k = 0; k < ix.Length; k += 3) { Vector3 p = at[(int)ix[k]].Position, e = at[(int)ix[k + 1]].Position - p, f = at[(int)ix[k + 2]].Position - p, h = Vector3.Cross(d, f); float det = Vector3.Dot(e, h); if (Abs(det) < 1e-12f) continue; var s = o - p; float u = Vector3.Dot(s, h) / det; if (u is < 0 or > 1) continue; var q = Vector3.Cross(s, e); float v = Vector3.Dot(d, q) / det; if (v < 0 || u + v > 1) continue; float t = Vector3.Dot(f, q) / det; if (t > 0 && t < near) near = t; }
                ring[i] = o + d * near;
            }
            var line = new Homes.Maker(); line.Tube(Homes.Looks.Red, ring, t => .0008f + .0003f * Sin(t * 40), new(.55f, .30f, .30f), 6); int neck = from.FindBone("neck"); Matrix4x4.Invert(Worlds([.. from.Bones])[neck], out var rests); foreach (var mesh in line.Done()) parts.Add(new("line", mesh, [neck], [rests], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), mesh.Vertices.Length)], []));
        }
        // Across a room a light head throws the shadow of this one.
        if (level == 1 && !Shorn(who.Name))
        {
            var rough = Rig($"folk_{who.Made}_head_far"); var dark = Worn("folk_cotton", true); var cap = Helmet(who, 2) ?? Comb(who, Rig($"folk_{who.Made}_hair").Parts[0], 2)[0].Mesh;
            parts.AddRange(Joined([Wear(rough, rough.Parts.Single(p => p.Name == "skin"), m => new([.. m.Vertices.Select(v => v with { Position = v.Position - v.Normal * .002f })], m.Indices) { Shading = dark }, "shade"), new("shade", new Mesh(cap.Vertices, cap.Indices) { Shading = dark }, [head], [rest], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), cap.Vertices.Length)], [])], from, ("shade", ["shade"])));
        }
        return Settled($"{who.Made} {level}", parts, from, level > 0);
    }
    /// <summary>Pieces of the same stuff as one, with all the joints and shapes that any of them has.</summary>
    private static List<SkinPart> Joined(List<SkinPart> parts, SkinnedModel of, params (string Name, string[] From)[] groups)
    {
        var to = new List<SkinPart>(parts); var bones = Worlds([.. of.Bones]);
        foreach (var (name, names) in groups)
        {
            var all = to.Where(p => names.Contains(p.Name)).ToArray(); if (all.Length == 0) continue; if (all.Length == 1 && all[0].Name == name) continue;
            int[] joints = [.. all.SelectMany(p => p.Palette).Distinct()]; var at = new List<Vertex>(); var ix = new List<uint>(); var weights = new List<SkinWeights>();
            string[] shapes = [.. all.SelectMany(p => p.Morphs).Distinct()]; var moves = shapes.Select(_ => new List<Vector3>()).ToArray(); var turns = shapes.Select(_ => new List<Vector3>()).ToArray();
            foreach (var part in all)
            {
                uint start = (uint)at.Count; at.AddRange(part.Mesh.Vertices); ix.AddRange(part.Mesh.Indices.ToArray().Select(i => i + start)); int[] now = [.. part.Palette.Select(b => Array.IndexOf(joints, b))];
                weights.AddRange(part.Influences.Select(w => new SkinWeights(now[w.A], now[w.B], now[w.C], now[w.D], w.Weights)));
                var alone = shapes.Length == 0 ? null : new SkinnedModel([part], [.. of.Bones], []); var pose = alone?.CreatePose();
                for (int s = 0; s < shapes.Length; s++)
                {
                    int k = part.Morphs.Contains(shapes[s]) ? alone!.FindMorph(shapes[s]) : -1; if (k < 0) { moves[s].AddRange(new Vector3[part.Mesh.VertexCount]); turns[s].AddRange(new Vector3[part.Mesh.VertexCount]); continue; }
                    var few = new float[alone!.Morphs.Count]; few[k] = 1; pose!.SetMorphs(few); var moved = pose.Meshes[0].Vertices;
                    for (int i = 0; i < part.Mesh.VertexCount; i++) { var d = moved[i].Position - part.Mesh.Vertices[i].Position; bool still = d.LengthSquared() < 1e-10f; moves[s].Add(still ? default : d); turns[s].Add(still ? default : moved[i].Normal - part.Mesh.Vertices[i].Normal); }
                }
            }
            var first = all[0].Mesh; var one = first.Shading != null ? new Mesh([.. at], [.. ix]) { Shading = first.Shading } : new Mesh([.. at], [.. ix]) { Material = first.Material };
            int where = to.IndexOf(all[0]); to.RemoveAll(p => names.Contains(p.Name)); to.Insert(where, new(name, one, joints, [.. joints.Select(b => Matrix4x4.Invert(bones[b], out var undo) ? undo : throw new InvalidDataException("A bone has no size."))], [.. weights], [.. shapes.Select((shape, s) => new MorphTarget(shape, [.. moves[s]], [.. turns[s]]))]));
        }
        return to;
    }
    // The neck goes in below the breast, so that the line where they meet is no edge of triangles.
    private static Vertex[] Under(Mesh m) => [.. m.Vertices.Select(v => { float t = Math.Clamp((v.UV.Y - .80f) / .10f, 0, 1); return v with { Position = v.Position - v.Normal * (.012f * t * t * (3 - 2 * t)) }; })];
    // Beside the neck the skin goes down under the cloth, so that it closes the collar from within and never comes through.
    private static Vertex[] Sunk(Mesh m) { float top = m.Vertices.Where(v => MathF.Abs(v.Position.X) < .03f).Max(v => v.Position.Y); return [.. m.Vertices.Select(v => { /* Where the neck stands on it both lie in one light, and no edge shows. */ float under = Math.Clamp((top - .012f - v.Position.Y) / .150f, 0, 1); v = v with { Normal = Vector3.Normalize(v.Normal * new Vector3(1, .10f + .90f * under * under * (3 - 2 * under), 1) + new Vector3(0, 0, 1e-4f)) }; float x = Math.Clamp((MathF.Abs(v.Position.X) - .022f) / .040f, 0, 1); return v with { Position = v.Position - v.Normal * (.003f + .013f * x * x * (3 - 2 * x)) }; })]; }
    // The breast below the collar is all that shows of a throat. The shoulders would come through the cloth.
    private static uint[] Only(Mesh m, Func<Vertex, bool> keep) => [.. m.Indices.ToArray().Chunk(3).Where(t => t.All(i => keep(m.Vertices[(int)i]))).SelectMany(t => t)];
    // Red says how open a place is, which plain materials take as their tint.
    private static Vertex[] Plain(Mesh m) => [.. m.Vertices.Select(v => v with { Color = new(v.Color.X, v.Color.X, v.Color.X, 1) })];

    /// <summary>The same part in another material, with the same weights and shapes.</summary>
    private static SkinPart Wear(SkinnedModel of, SkinPart part, Func<Mesh, Mesh> look, string? name = null) => part.With(look(part.Mesh), name);
    public static Matrix4x4[] Worlds(ReadOnlySpan<Bone> bones)
    {
        var to = new Matrix4x4[bones.Length]; for (int i = 0; i < bones.Length; i++) { var b = bones[i]; var own = Matrix4x4.CreateFromQuaternion(b.Rotation) * Matrix4x4.CreateTranslation(b.Translation); to[i] = b.Parent < 0 ? own : own * to[b.Parent]; } return to;
    }

    // Loose hairs over the others, with air between them. They are blended, for a hole in what is solid would show the sky.
    private static readonly ShaderMaterial Veils_ = Files.Surface("folk_lock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Hair = new HairShading(Depth: .006f, Backlight: .30f) }, new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None });
    private static readonly ShaderMaterial Locks_ = Files.Surface("folk_lock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Hair = new HairShading(Depth: .006f, Backlight: 0) }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
    /// <summary>
    /// Hairs lie in the model as rows of points. The hair that one sees is wide locks on which single hairs are painted, and over them some hairs that are really there.
    /// In a talk that is 30,000 triangles for a head, at five metres 5,000, and farther away 1,000.
    /// </summary>
    private static (Mesh Mesh, int[] From)[] Comb(Model who, SkinPart part, int level, bool tail = false, bool wet = false)
    {
        const int Points = 12; var rows = who.Name == "warashi" && !tail ? Straight([.. part.Mesh.Vertices]) : [.. part.Mesh.Vertices]; int all = rows.Length / Points, veils = 0; while (veils < all && rows[(all - 1 - veils) * Points].UV.Y > 5) veils++; all -= veils; bool fine_ = veils > 0; var lines = Enumerable.Range(0, all + veils).Select(i => rows.Skip(i * Points).Take(Points).Select(v => v.Position).ToArray()).ToArray();
        // The rows come in an order in which any first part covers the head.
        int locks_ = tail ? 60 : 430; var order = Enumerable.Range(0, level switch { 0 => locks_, 1 => tail ? 20 : 150, _ => tail ? 6 : 40 }); int step = level switch { 0 => 1, 1 => 2, _ => 3 }; float wide = level switch { 0 => 1, 1 => 2.1f, _ => 3.4f } * (tail ? .0085f : .0125f);
        // Before the ears hang a few thin ends. Where all hair is short, as on a boy, each of them has to cover its place.
        bool cropped = lines.Take(locks_).Order(Comparer<Vector3[]>.Create((a, b) => Way(a).CompareTo(Way(b)))).ElementAt(Math.Min(lines.Length, locks_) / 2) is var middle && Way(middle) < .10f;
        // A child's fringe is cut too, though the rest is tied: it ends above the eyes.
        bool Cut_(Vector3[] l) => who.Name != "warashi" && (cropped || !tail && l[^1] is { Z: > -.030f, Y: > .022f } end && MathF.Abs(end.X) < .053f && l[0].Y > .060f);
        var at = new List<Vertex>(); var ix = new List<uint>(); var from = new List<int>(); const int Across = 3;
        foreach (int s in order)
        {
            if (!tail && Way(lines[s]) < .035f) continue; bool crop = Cut_(lines[s]); // a lock as wide as it is long is a plate
            int count = 0; float tint = rows[s * Points].UV.X, slim = tail || crop ? 1 : Math.Clamp(Way(lines[s]) / .13f, .28f, 1); slim *= slim > .9f ? 1 : slim;
            if (!tail && level == 0)
            {
                // Each lock falls apart into thin ones. Short hair is cut with a knife, and there none ends where its neighbour ends.
                int Thin = crop ? 5 : 4, Rows = crop ? 6 : 8; for (int b = 0; b < Thin; b++)
                {
                    float mine = SeededNoise.At(s * 7 + b, 31), length = crop ? .72f + .30f * mine : 1, aside = (b + .5f) / Thin * 2 - 1;
                    for (int r = 0; r <= Rows; r++)
                    {
                        float t = r / (float)Rows, f = MathF.Min(t * length, 1) * (Points - 1); int k = Math.Min((int)f, Points - 2); var way = Vector3.Normalize(lines[s][k + 1] - lines[s][k]); var up = rows[s * Points + k].Normal; up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Cross(up, way);
                        float all_ = wide * slim * (.8f + .4f * tint) * (r == 0 && !crop ? .8f : 1), w = (r == 0 && !crop ? .22f : 1) * all_ / Thin * 1.25f * (slim < .5f ? .62f * (1 - .92f * t) : 1 - (crop ? .80f : .45f) * t * t) * (fine_ ? .02f + rows[s * Points + k].UV.Y : 1); var p = Vector3.Lerp(lines[s][k], lines[s][k + 1], f - k) + side * (aside * all_ / 2 * (1 + .5f * t * (mine - .3f) * (crop ? 1 : .4f))) + up * (.0010f + .0014f * (1 - t) + (crop ? .0016f : .0011f) * (mine - .5f) - aside * aside * all_ * .16f);
                        for (int a = 0; a < 2; a++) { float u = a * 2 - 1; at.Add(new(Side(lines[s], p + side * (u * w / 2)), Vector3.Normalize(up + side * (fine_ ? aside * .10f + u * .12f : aside * .14f + u * .3f)), new((tint + mine * .61f) % 1, Age(lines[s][0]), fine_ ? .05f : 0, 1), new((b + a) / (float)Thin, t * .9f))); from.Add(s * Points + k); }
                        if (r > 0) { uint q = (uint)at.Count - 4; ix.AddRange([q, q + 1, q + 3, q, q + 3, q + 2]); }
                    }
                }
                continue;
            }
            for (int k = 0; k < Points; k += k + step < Points || k == Points - 1 ? step : Points - 1 - k)
            {
                var p = lines[s][k]; var way = Vector3.Normalize(lines[s][Math.Min(k + 1, Points - 1)] - lines[s][Math.Max(k - 1, 0)]); var up = rows[s * Points + k].Normal; up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Cross(up, way); float t = k / (Points - 1f), w = wide * slim * (.8f + .4f * tint) * (1 - .55f * t) * (k == 0 && !tail ? .22f : 1) * (t > .99f ? .18f : 1);
                // A lock is bent like a gutter turned over, so that light runs along its middle.
                for (int a = 0; a < Across; a++) { float u = a - 1; at.Add(new(p + side * (u * w / 2) - up * (u * u * w * .16f - (tail ? -.0006f : .0022f * (1 - t))), Vector3.Normalize(up + side * (u * .14f)), new(tint, Age(lines[s][0]), 0, 1), new(a / (Across - 1f), t))); from.Add(s * Points + k); }
                if (count++ > 0) for (int a = 0; a + 1 < Across; a++) { uint q = (uint)(at.Count - 2 * Across + a), r = q + Across; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
            }
        }
        // Below them lies a dark cap of wide smooth bands, so that no light and no skin comes through.
        if (!tail) for (int s = 0; s < order.Count(); s++)
        {
            if (Way(lines[s]) < .035f) continue; bool crop = Cut_(lines[s]); int count = 0; float tint = rows[s * Points].UV.X; float slim = crop ? 1 : Math.Clamp(Way(lines[s]) / .13f, .28f, 1); slim *= slim > .9f ? 1 : slim; if (slim < .45f) continue; // a thin end hangs alone before the ear, and a dark band behind it would be a stick
            for (int k = 0; k < Points - 2; k += k == 0 ? 2 : 3)
            {
                var p = lines[s][k]; var way = Vector3.Normalize(lines[s][Math.Min(k + 1, Points - 1)] - lines[s][Math.Max(k - 1, 0)]); var up = rows[s * Points + k].Normal; up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Cross(up, way); float w = wide * slim * 1.9f * (1 - .5f * k / Points) * (k == 0 ? fine_ ? .08f : .35f : fine_ && k == 2 ? .55f : 1) * (fine_ ? .02f + rows[s * Points + k].UV.Y : 1);
                for (int a = 0; a < Across; a++) { float u = a - 1; at.Add(new(Side(lines[s], p + side * (u * w / 2) + up * (-.0010f - u * u * w * .06f)), up, new(tint, Age(lines[s][0]), level == 0 ? 1 : 0, 1), new(a / (Across - 1f), k / (Points - 1f)))); from.Add(s * Points + k); }
                if (count++ > 0) for (int a = 0; a + 1 < Across; a++) { uint q = (uint)(at.Count - 2 * Across + a), r = q + Across; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
            }
        }
        // The loose veils over them, near by alone.
        int solid = ix.Count, joined = at.Count; if (level == 0) for (int s = all; s < all + veils; s++)
        {
            if (Way(lines[s]) < .035f) continue; const int Rows = 7; float mine = SeededNoise.At(s, 33), w0 = .0045f + .0040f * mine; for (int r = 0; r <= Rows; r++)
            {
                float t = r / (float)Rows, f = t * (Points - 1); int k = Math.Min((int)f, Points - 2); var way = Vector3.Normalize(lines[s][k + 1] - lines[s][k]); var up = rows[s * Points + k].Normal; up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Cross(up, way); var p = Vector3.Lerp(lines[s][k], lines[s][k + 1], f - k) + up * (.0016f * (1 - t)); float w = w0 * (1 - .5f * t * t);
                for (int a = 0; a < 2; a++) { float u = a * 2 - 1; at.Add(new(Side(lines[s], p + side * (u * w / 2)), Vector3.Normalize(up + side * (u * .1f)), new(rows[s * Points].UV.X, Age(lines[s][0]), .25f, 1), new(a, t))); from.Add(s * Points + k); } if (r > 0) { uint q = (uint)at.Count - 4; ix.AddRange([q, q + 1, q + 3, q, q + 3, q + 2]); }
            }
        }
        // In a parting one sees skin: nothing that falls to one side reaches over to the other.
        Vector3 Side(Vector3[] line, Vector3 p) { float z = p.Z - .085f, y = p.Y - 1.395f; if (!fine_ || !Parted(who.Name) || z < -.112f || y < .04f) return p; float to = line[Points / 2].X < 0 ? -1 : 1, least = .0012f * Math.Clamp((z + .112f) / .03f, 0, 1); return p.X * to < least ? p with { X = to * least } : p; }
        Mesh? veil = joined < at.Count ? new Mesh([.. at.Skip(joined)], [.. ix.Skip(solid).Select(i => i - (uint)joined)]) { Shading = who.Veil } : null; int[] over = [.. from.Skip(joined)]; if (veil != null) { ix.RemoveRange(solid, ix.Count - solid); from.RemoveRange(joined, from.Count - joined); at.RemoveRange(joined, at.Count - joined); }
        var locks = new Mesh([.. at], [.. ix]) { Shading = wet ? who.Drenched.Lock : who.Lock }; if (level > 0) return [(locks, [.. from])];
        // Single hairs, and the ones that stand off first.
        var few = Enumerable.Range(locks_, all - locks_).ToArray(); var mesh = HairStrands.Build([.. few.Select(i => new HairStrand(tail || wet ? lines[i] : Astray(i), rows[i * Points].UV.Y / 1000 * 1.25f) { Root = new(rows[i * Points].UV.X, Age(lines[i][0]), 0), Tip = new(rows[i * Points].UV.X, Age(lines[i][0]), 0) })], new PbrMaterial(Vector4.One, 0, .4f), segments: tail ? 0 : 7);
        return [(locks, [.. from]), (new(mesh.Vertices, mesh.Indices) { Shading = wet ? who.Drenched.Strand : who.Strand }, [.. few.SelectMany(i => Enumerable.Range(0, Points).SelectMany(k => Enumerable.Repeat(i * Points + k, 3)))]), .. veil != null ? [(veil, over)] : Array.Empty<(Mesh, int[])>()];
        // Not every hair does what the comb wants. Some are too short to reach the knot and stand off along the brow and at the neck, and some have come loose on the way.
        Vector3[] Astray(int i)
        {
            float mine = SeededNoise.At(i, 71), how = SeededNoise.At(i, 72); var line = lines[i]; bool edge = line[0].Z > -.070f || line[0].Y < .010f; if (mine > (edge ? .30f : .10f) || cropped) return line; var to = new Vector3[Points]; bool brief = edge && mine < .20f; float share = brief ? .16f + .22f * how : 1, off = brief ? .004f + .008f * how : .003f + .006f * how, aside = (SeededNoise.At(i, 73) - .5f) * (brief ? .016f : .008f);
            for (int k = 0; k < Points; k++)
            {
                float t = k / (Points - 1f), f = t * share * (Points - 1); int j = Math.Min((int)f, Points - 2); var way = Vector3.Normalize(line[j + 1] - line[j]); var up = Vector3.Normalize(rows[i * Points + j].Normal); var side = Vector3.Cross(up, way); float lifts = brief ? t * t : Sin(MathF.Min(1, t * 1.1f) * PI);
                to[k] = Vector3.Lerp(line[j], line[j + 1], f - j) + (up * off + side * aside) * lifts - new Vector3(0, brief ? .003f * t * t * t : 0, 0);
            }
            return to;
        }
        static bool Parted(string name) => name is "oyuki" or "wayfarer";
        static float Way(Vector3[] line) { float way = 0; for (int k = 1; k < line.Length; k++) way += Vector3.Distance(line[k], line[k - 1]); return way; }
        static float Age(Vector3 root) => SeededNoise.At((int)(root.X * 90) + 50, (int)(root.Z * 90) + 50);
    }
    private static ShaderMaterial Worn(string name, bool both = false, PbrMaterial? of = null) => Files.Surface(name).CreateMaterial(of ?? new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = both ? MaterialCull.None : MaterialCull.Back });
    // A pattern is as wide as two fingers at least, or it is only noise from the other side of the street.
    private static Vector4 Bold(Vector4 cut) => cut.X switch { 1 => cut with { Y = .058f + cut.Y }, 2 => cut with { Y = .050f + cut.Y }, 3 => cut with { Y = .050f + cut.Y }, 4 => cut with { Y = .048f + cut.Y }, _ => cut };
    // Only the outline decides from so far away. What is left are corners of the piece itself, so each keeps its colour and its bones.
    private static (Vertex[] At, uint[] Index, int[] From) Small(Mesh mesh, int few)
    {
        var now = MeshReducer.ShadowProxy(mesh, MathF.Min(1, few / (mesh.IndexCount / 3f))); var all = mesh.Vertices.ToArray(); var at = now.Vertices.ToArray(); var from = new int[at.Length];
        for (int i = 0; i < at.Length; i++) { float near = 1e9f; var normal = Vector3.Zero; for (int k = 0; k < all.Length; k++) { float d = Vector3.DistanceSquared(all[k].Position, at[i].Position); if (d < near) (near, from[i]) = (d, k); if (d < 1e-10f) normal += all[k].Normal; } at[i] = all[from[i]] with { Normal = normal.LengthSquared() > 1e-8f ? Vector3.Normalize(normal) : all[from[i]].Normal }; }
        uint[] ix = [.. now.Indices];
        // Hands and hair do not get small that way, since every finger wants to stay. So whatever lies in one lump becomes one corner, and the lumps grow until it is enough.
        for (float lump = .008f; ix.Length > few * 4 && lump < .2f; lump *= 1.25f)
        {
            var first = new Dictionary<(int, int, int), uint>(); var to = new uint[at.Length]; for (int i = 0; i < at.Length; i++) { var p = at[i].Position / lump; var key = ((int)Floor(p.X), (int)Floor(p.Y), (int)Floor(p.Z)); if (!first.TryGetValue(key, out to[i])) first[key] = to[i] = (uint)i; }
            var left = new List<uint>(); for (int i = 0; i + 2 < ix.Length; i += 3) { uint a = to[ix[i]], b = to[ix[i + 1]], c = to[ix[i + 2]]; if (a != b && b != c && a != c) left.AddRange([a, b, c]); }
            if (left.Count < 12) break; ix = [.. left];
        }
        uint[] used = [.. ix.Distinct()]; var place = used.Select((k, n) => (k, n)).ToDictionary(t => t.k, t => (uint)t.n); return ([.. used.Select(k => at[k])], [.. ix.Select(k => place[k])], [.. used.Select(k => from[k])]);
    }
    /// <summary>A piece with fewer triangles and no shapes. Every corner keeps the bones of the one that lay nearest.</summary>
    private static SkinPart Fewer(SkinnedModel from, SkinPart p, int few)
    {
        var (at, ix, by) = Small(p.Mesh, few); var hold = p.Influences.ToArray();
        return new(p.Name, p.Mesh.Shading != null ? new Mesh(at, ix) { Shading = p.Mesh.Shading } : new Mesh(at, ix) { Material = p.Mesh.Material }, [.. p.Palette], [.. Undo(from, p)], [.. by.Select(k => hold[k])], []);
    }
    /// <summary>The same with a third of the triangles, and without what is smaller than a hand.</summary>
    private static (SkinnedModel, Pin[]) Dot(SkinnedModel from, Pin[] pins)
    {
        static int Few(string name) => name switch { "silk" => 330, "straw" => 100, "skin" => 130, "helm" or "hair" => 90, "hands" => 60, "belt" or "legs" or "gaiter" or "apron" or "hakama" => 36, _ => 0 };
        var parts = new List<SkinPart>(); foreach (var p in from.Parts)
        {
            int few = Few(p.Name); if (few > 0) parts.Add(Fewer(from, p, few));
        }
        Pin Less(Pin p) { if (p.Mesh.IndexCount <= 360) return p; var (at, ix, _) = Small(p.Mesh, p.Name is "hair" or "helm" ? 90 : 110); return p with { Mesh = p.Mesh.Shading != null ? new(at, ix) { Shading = p.Mesh.Shading } : new(at, ix) { Material = p.Mesh.Material } }; }
        return (new([.. parts], [.. from.Bones], []), [.. pins.Select(Less)]);
    }
    /// <summary>Everything below the neck. The cloth was draped once on a body that knelt down or stood, and it moves only as far as the bones below it move.</summary>
    private static (SkinnedModel, Pin[]) Clothed(Model who, bool sits, int level, bool ragged = false, bool caped = false)
    {
        bool her = who.Name == "oyuki", shore = OfShore(who.Name); var own = Outfits[who.Name]; bool tied = !ragged && !shore && Built(who) is { Bare: true }; string rig_ = her && sits ? "folk_oyuki_seat" : $"folk_wear_{(own.Man ? "man" : "woman")}_{(sits ? "sits" : "stands")}"; var from = Rig(rig_ + level switch { 0 => "", 1 => "_mid", _ => "_far" }); var silk = her ? Worn("folk_silk", true) : Worn("folk_robe", true).With("tone", own.Tone).With("other", own.Other).With("cut", Bold(own.Cut)); var belt = Worn("folk_belt").With("tone", own.Belt); var cord = Worn("folk_cord"); var cotton = Worn("folk_cotton", true); var under = who.Name == "oyuki" ? cotton : who.Name == "chiyo" ? cotton.With("tone", new Vector4(.36f, .040f, .030f, .80f)) : cotton.With("tone", new Vector4(own.Other.AsVector3() * .35f + new Vector3(.115f, .100f, .082f), .92f)); // cotton that was never white
        var wood = Worn("folk_wood"); var parts = new List<SkinPart>();
        // An arm that hangs down leaves its sleeve behind, so whoever stands has only as much of the forearm as looks out of it.
        var joints = Worlds([.. from.Bones]); uint[] Shown(string name, Mesh m) { if (name is not ("left" or "right") || sits || ragged || shore || tied || who.Name == "kuzuha" || Monk(who.Name)) return [.. m.Indices]; string side = name == "left" ? ".L" : ".R"; Vector3 wrist = joints[from.FindBone("hand" + side)].Translation, up = Vector3.Normalize(joints[from.FindBone("elbow" + side)].Translation - wrist); return Only(m, v => Vector3.Dot(v.Position - wrist, up) < .035f); }
        // Whoever works or runs has pulled the cloth up through the belt a little, and one sees the feet go.
        float up_ = ragged ? .40f : !sits && Built(who) is { Short: > 0 } short_ ? short_.Short : sits || her ? 0 : shore ? .26f : who.Name switch { "chiyo" or "otama" or "sada" => .03f, "suzu" or "kichi" or "mei" or "koyuki" => .15f, "yuki" => 0, _ => .08f }; Vertex[] Tucked(string name, Mesh m) => name != "silk" || up_ == 0 ? [.. m.Vertices] : [.. m.Vertices.Select(v => v.Position.Y < .85f ? v with { Position = v.Position with { Y = .85f - (.85f - v.Position.Y) * (1 - up_) } } : v)];
        Vertex[] Fresh(SkinPart part, Vertex[] now) => Young(from, part, now, who.Name);
        foreach (var part in from.Parts.Where(p => p.Name != "tail")) parts.Add(Wear(from, part, m => new(Fresh(part, Tucked(part.Name, m)), Shown(part.Name, m)) { Shading = part.Name switch { "silk" => silk, "belt" or "knot" => belt, "cord" => cord, "shirt" => under, "sock" or "tabi" => cotton, "comb" => wood, _ => who.Flesh } }));
        if (ragged) Ragged(parts, from, who); else if (shore) Shore(parts, from, who, sits); if (tied) { int i = parts.FindIndex(p => p.Name == "silk"); parts[i] = Hitched(parts[i], from, .22f); } if (!sits && !ragged && Built(who) is { Short: > 0 } legs) Calves(parts, from, who, joints, legs.Leg, who.Name == "genzo" ? new(.030f, .034f, .052f, .9f) : new(.052f, .060f, .095f, .9f), legs.Wound); if (Built(who) is { Apron: true } && !ragged && !sits) Aproned(parts, from, true);
        if (own.Straw is not ("" or "shore" or "salt" or "road" or "bride") && !sits && who.Name != "kinu") { if (own.Straw is not ("rain" or "ferry")) parts.AddRange(Winter.Boots(from, Worlds([.. from.Bones]), level)); parts.Add(Winter.Cape(from, Worlds([.. from.Bones]), from.Parts.Where(p => p.Name is "silk" or "left" or "right").SelectMany(p => p.Mesh.Vertices.ToArray()).Select(v => v.Position), level, name_: who.Name, low: own.Straw == "ferry" ? -.08f : 0, gap: own.Straw == "ferry" ? 1.12f : .07f)); }
        // Whoever sits down outside keeps the cape on, and it stands on the ground around him.
        if (caped) { var at = Worlds([.. from.Bones]); parts.Add(Winter.Cape(from, at, from.Parts.Where(p => p.Name is "silk" or "left" or "right").SelectMany(p => p.Mesh.Vertices.ToArray()).Select(v => v.Position), level, who.Name, 1.225f - at[from.FindBone("neck")].Translation.Y)); }
        if (!sits && level < 2 && own.Straw is ("" or "rain" or "shore" or "ferry" or "salt" or "road")) parts.AddRange((ragged ? 1 : 2) is var shoes ? Sandals.Under(from, Worlds([.. from.Bones]), Vector3.Lerp(own.Belt.AsVector3(), new(.05f, .02f, .02f), .5f), false).Skip(2 - shoes) : []);
        if (!sits && who.Name is ("tazu" or "woodman" or "oilman" or "burner" or "palmer" or "kinu" or "matahachi" or "sakubei" or "jiro" or "sakon" or "yahei" or "rintaro")) Kneed(parts, from, !OfShore(who.Name)); if (Monk(who.Name)) Habit(parts, from, who, sits); if (who.Name is "kasaji" or "sakubei") Towel(parts, from); if (who.Name == "priest") Robed(parts, from); if (own.Straw == "salt") Aproned(parts, from);
        // What is made of the same stuff is one piece, because every piece costs a draw.
        parts = Joined(parts, from, ("hands", ["left", "right"]), ("cotton", ["sock", "tabi"]), ("belt", ["belt", "knot"]), ("sandal", ["sandal"]));
        // What throws the shadow lies a little below what is seen, or the threads would saw the edge of every fold.
        // Across a room the hands throw theirs with it, and from ten metres on nobody sees the difference.
        if (level < 2)
        {
            var rough = Rig(rig_ + (level == 0 ? "_mid" : "_far")); SkinPart Under(string name, float deep) => Wear(rough, rough.Parts.Single(p => p.Name == name), m => new([.. Tucked(name, m).Select(v => v with { Position = v.Position - v.Normal * deep })], Shown(name, m)) { Shading = silk }, "shade"); SkinPart Cast_() { var one = Under("silk", .007f); return shore || tied ? Hitched(one, rough, tied ? .22f : .62f) : one; }
            if (!ragged) parts.AddRange(Joined(level == 0 ? [Cast_()] : [Cast_(), Under("left", .002f), Under("right", .002f)], rough, ("shade", ["shade"])));
        }
        // The hair behind the cord goes with the head above and with the back below.
        if (her || who.Name is "yuki" or "wayfarer" && !sits) { string rig = her && sits ? "folk_oyuki_tail" : $"folk_wear_woman_{(sits ? "sits" : "stands")}"; var tail = Rig(rig).Parts.Single(p => p.Name == "tail"); if (!her) tail = Falls(tail, from); if (Painted(who.Made)) parts.Add(Rope(who, tail, from, level)); else foreach (var (hair, rows) in Comb(who, tail, level, true)) parts.Add(new("tail", hair, [.. tail.Palette], [.. Undo(from, tail)], [.. rows.Select(i => tail.Influences[i])], [])); }
        if (level == 2) parts = [.. parts.Select(p => p.Name == "hands" && p.Mesh.IndexCount > 1200 ? Fewer(from, p, 300) : p)];
        if (Built(who) is { } build) parts = Filled(parts, from, build, sits, who.Name.Sum(c => c), level);
        // What casts the shadow lies a little under what is seen, or every fold throws one on the next.
        if (level == 2 && !ragged && parts.FirstOrDefault(p => p.Name == "silk") is { } top) parts.Add(new("shade", new Mesh([.. top.Mesh.Vertices.Select(v => v with { Position = v.Position - v.Normal * .028f })], [.. top.Mesh.Indices]) { Shading = top.Mesh.Shading }, [.. top.Palette], [.. Undo(from, top)], [.. top.Influences], []));
        return Settled(rig_ + level, parts, from);
    }
    // The way children wore it for a thousand years: from the crown straight down on all sides, cut in one line over the eyes and in another at the jaw.
    private static Vertex[] Straight(Vertex[] rows)
    {
        const int Points = 12; var middle = new Vector3(0, 1.400f, .002f); const float High = .100f, Brow = 1.413f, Jaw = 1.318f;
        for (int row = 0; row + Points <= rows.Length; row += Points)
        {
            float own = SeededNoise.At(row / Points, 91), two = SeededNoise.At(row / Points, 92); var root = rows[row].Position - middle; float a = Atan2(root.X, root.Z + (root.Y > .06f ? .02f : 0)) + .05f * (two - .5f), up = Math.Clamp(root.Y / High, -.95f, .97f), from = MathF.Acos(up); bool brow = MathF.Abs(a) < .86f; float hem = (brow ? Brow + .004f * MathF.Abs(a) : Jaw) + .003f * own, wide = .0835f + .006f * own, deep = Cos(a) > 0 ? .101f + .006f * own : .090f + .006f * own;
            // Over the skull it follows it, and from its widest place on it hangs.
            Vector3 On(float way) { float turn = from + way / .092f, y, r; if (turn < PI / 2) { y = High * Cos(turn); r = Sin(turn); } else { y = -(MathF.Max(from, PI / 2) == from ? -High * Cos(from) : 0) - (turn - MathF.Max(from, PI / 2)) * .092f; r = MathF.Max(.80f, 1 - 1.6f * MathF.Max(0, -y) * (brow ? .4f : 1)); } return middle + new Vector3(Sin(a) * wide * r, y, Cos(a) * deep * r); }
            float longest = 0; while (longest < .30f && On(longest).Y > hem) longest += .002f; Vector3 last = default; for (int k = 0; k < Points; k++) { float t = k / (Points - 1f), l = longest * t; var p = On(l); if (k == 0) p = Vector3.Lerp(p, rows[row].Position, .5f); var way = On(l + .004f) - On(l); var side = new Vector3(Cos(a), 0, -Sin(a)); var n = Vector3.Normalize(Vector3.Cross(way, side)); if (Vector3.Dot(n, p - middle) < 0) n = -n; last = p; rows[row + k] = rows[row + k] with { Position = p, Normal = n }; }
        }
        return rows;
    }
    // Hair that nobody has cut for a very long time: it falls over the back to the hips, spreads, and lies on whatever stands out there.
    private static SkinPart Falls(SkinPart tail, SkinnedModel worn)
    {
        const int Points = 12, Rows = 90; const float Cell = .012f, Longer = 2.35f; var at = tail.Mesh.Vertices.ToArray(); float top = at.Max(v => v.Position.Y); var back = new float[Rows, 9]; for (int i = 0; i < Rows; i++) for (int k = 0; k < 9; k++) back[i, k] = 1;
        foreach (var v in worn.Parts.Where(p => p.Name is "silk" or "belt" or "knot").SelectMany(p => p.Mesh.Vertices.ToArray())) { int i = (int)((top - v.Position.Y) / Cell), k = (int)Round(v.Position.X / .025f) + 4; if (i is >= 0 and < Rows && k is >= 0 and < 9) back[i, k] = MathF.Min(back[i, k], v.Position.Z); }
        // It cannot follow a hollow below something that stands out, or only slowly.
        for (int k = 0; k < 9; k++) { float last = -.05f; for (int i = 0; i < Rows; i++) { float z = back[i, k] > .5f ? last + .004f : back[i, k]; last = back[i, k] = MathF.Min(z, last + .0035f); } for (int i = Rows - 2; i >= 0; i--) back[i, k] = MathF.Min(back[i, k], back[i + 1, k] + .006f); }
        for (int round = 0; round < 3; round++) { var was = (float[,])back.Clone(); for (int i = 0; i < Rows; i++) for (int k = 0; k < 9; k++) back[i, k] = MathF.Min(was[i, k] + .004f, (was[i, Math.Max(0, k - 1)] + was[i, Math.Min(8, k + 1)] + was[Math.Max(0, i - 1), k] + was[Math.Min(Rows - 1, i + 1), k]) / 4); }
        for (int row = 0; row + Points <= at.Length; row += Points) for (int j = 0; j < Points; j++)
        {
            var p = at[row + j].Position; float down = top - p.Y, own = SeededNoise.At(row / Points, 77), far = down * (1 + (Longer - 1) * MathF.Min(1, down * 6)) * (.86f + .22f * own); float open = 1 + 3.2f * MathF.Min(1, far * 1.6f), x = p.X * open + .010f * Sin(far * 9 + own * 6), y = top - far; float i_ = Math.Clamp(far / Cell, 0, Rows - 1.01f), k_ = Math.Clamp(x / .025f + 4, 0, 7.99f); int a = (int)i_, b = (int)k_;
            float wall = float.Lerp(float.Lerp(back[a, b], back[a + 1, b], i_ - a), float.Lerp(back[a, b + 1], back[a + 1, b + 1], i_ - a), k_ - b), z = MathF.Min(p.Z, wall - .008f - .020f * SeededNoise.At(row / Points, 78) * MathF.Min(1, far * 5)); if (far < .05f) z = float.Lerp(p.Z, z, far / .05f); at[row + j] = at[row + j] with { Position = new(x, y, z) };
        }
        return new(tail.Name, new Mesh(at, tail.Mesh.Indices) { Material = tail.Mesh.Material }, [.. tail.Palette], [.. Undo(worn, tail)], [.. tail.Influences], []);
    }
    // The hands were made after an old man. Young ones have no veins, no sinews and no thick joints.
    private static Vertex[] Young(SkinnedModel of, SkinPart part, Vertex[] now, string name)
    {
        float years = Years(name); if (years > .5f || part.Name is not ("left" or "right") || !part.Morphs.Contains("young")) return now; int index = 0; while (of.Parts[index] != part) index++;
        var pose = of.CreatePose(); var weights = new float[of.Morphs.Count]; weights[of.FindMorph("young")] = 1 - years; pose.SetMorphs(weights); var moved = pose.Meshes[index].Vertices; var normal = new Vector3[now.Length]; var ix = part.Mesh.Indices;
        // One place can be several corners, and they share one normal.
        var same = new Dictionary<Vector3, int>(); var one = now.Select((v, i) => same.TryGetValue(v.Position, out int k) ? k : same[v.Position] = i).ToArray();
        for (int t = 0; t < ix.Length; t += 3) { int a = (int)ix[t], b = (int)ix[t + 1], c = (int)ix[t + 2]; var w = Vector3.Cross(moved[b].Position - moved[a].Position, moved[c].Position - moved[a].Position); if (Vector3.Dot(w, now[a].Normal) < 0) w = -w; normal[one[a]] += w; normal[one[b]] += w; normal[one[c]] += w; }
        return [.. now.Select((v, i) => v with { Position = moved[i].Position, Normal = Vector3.Normalize(normal[one[i]] + v.Normal * 1e-9f) })];
    }
    private static IEnumerable<Matrix4x4> Undo(SkinnedModel of, SkinPart part) { var rest = Worlds([.. of.Bones]); return part.Palette.ToArray().Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : throw new InvalidDataException("A bone has no size.")); }

    /// <summary>Where something stands in the hands, since the body was last drawn.</summary>
    public Matrix4x4 Held { get; private set; }
    /// <summary>How wide the thing is that both hands hold, from its middle to its side in metres, and 0 for folded hands.</summary>
    public float Grip { get; set; }
    /// <summary>How far the hands are lifted from the lap to the mouth, from 0 to 1. What stands in them goes along.</summary>
    public float Lift { get; set; }
    /// <summary>Only the right hand goes up, as when somebody lays a finger on the lips.</summary>
    public bool One { get; set; }
    /// <summary>How far the arms hang down at the sides, from 0 to 1, for whoever stands and holds nothing.</summary>
    public float Hang { get; set; }
    /// <summary>Nobody wears straw on a mat: in a house the sandals stay at the door.</summary>
    public bool Barefoot { get; set; }
    /// <summary>How far the knees are drawn up, from 0 to 1, for whoever lies on the side.</summary>
    public float Curl { get; set; }
    /// <summary>How far the back leans over to the left, in radians.</summary>
    public float Lean { get; set; }
    /// <summary>How much of old age is in the back and the knees, from 0 to 1.</summary>
    public float Years_ { get => MathF.Max(field, Built(_model)?.Bent ?? 0); set; }
    /// <summary>Whether the right hand carries a lantern on a stick, and where that hand is since the body was last drawn.</summary>
    public bool Lamp { get; set; }
    public Matrix4x4 Hand { get; private set; }
    private Vector3 _leftWrist, _rightWrist; public Vector3 Wrist(bool left) => left ? _leftWrist : _rightWrist;
    /// <summary>What both hands go out to, in the body's own space, and how far they are on the way, from 0 to 1.</summary>
    public Vector3? Takes { get; set; }
    public float Took { get; set; }
    /// <summary>The head goes round on the neck, level and without haste, and the eyes go to whoever is there.</summary>
    public void Wring(float left, Vector3? seen)
    {
        float much = Math.Clamp(Abs(left) / 1.2f, 0, 1); Turn = new(left + Turn.X * (1 - much), Turn.Y * (1 - much), Turn.Z * (1 - much)); if (seen is not { } to) return; to -= new Vector3(0, 1.40f, 0); float over = IEEERemainder(Atan2(to.X, to.Z) - left, Tau), up = Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)); Gaze = Vector2.Lerp(Gaze, new(Math.Clamp(over, -.5f, .5f), Math.Clamp(up, -.4f, .3f)), much);
    }
    /// <summary>From the breast and back as they were made to where they were last drawn: whatever is carried on the back is built round a body that stands, and goes along with this.</summary>
    public Matrix4x4 Back { get; private set; } = Matrix4x4.CreateTranslation(0, -1000, 0);
    private Quaternion _nape = Quaternion.Identity; // what a stance does with the neck
    private readonly SkinPose?[] _bodies = new SkinPose?[13];
    /// <summary>Draw all of a person, on the heels. Breath goes from 0 to 1.</summary>
    public void Sit(Canvas canvas, in Matrix4x4 place, float breath) => Body(canvas, place, breath, true);
    /// <summary>
    /// Draw all of a person, kneeling or standing. Stride is where the legs are in a double step, in turns, and far how wide the steps are, from 0 to 1. A kimono allows only small ones.
    /// Bow leans the back forward, in radians.
    /// </summary>
    public void Body(Canvas canvas, in Matrix4x4 at, float breath, bool sits, float stride = 0, float far = 0, float bow = 0)
    {
        var own = Outfits[_model.Name]; var place = Matrix4x4.CreateScale(Tall * own.Wide, Tall, Tall * (1 + own.Wide) / 2) * Matrix4x4.CreateTranslation(0, sits ? 0 : -(Sandals.Sinks + (Barefoot ? Sandals.Thick : 0)) * Tall, 0) * (Does == Work.Edge && !sits ? Matrix4x4.CreateTranslation(0, -Edged.Down * Tall, -Edged.Back * Tall) : Matrix4x4.Identity) * at; if (sits) far = 0; float off = Vector3.Distance(canvas.Eye, at.Translation + new Vector3(0, 1, 0)); int which = Ragged_ ? off < 2.4f ? 6 : 7 : (sits ? 0 : 1) + (off < 2.4f ? 0 : off < 10 ? 2 : 4); if (sits && Dressed == Kind.Out && own.Straw is ("cape" or "hat" or "rain")) which = 8 + which / 2; bool dot = off > 40 && which is 4 or 5 && Dressed == Kind.Out && _model.Dots[which - 3].IsValueCreated; var model = dot ? _model.Dots[which - 3].Value.Model : _model.Bodies[which].Value; Bone[] bones = [.. model.Bones]; int B(string name) => model.FindBone(name); int neck = B("neck"), head = B("head"), chest = B("chest"), spine = B("spine");
        bones[chest] = bones[chest] with { Translation = bones[chest].Translation + new Vector3(0, .0016f, .0010f) * breath, Rotation = Quaternion.CreateFromYawPitchRoll(Turn.X * (sits ? .13f : .06f) + Bears.X * .6f, -.012f * breath + bow * .5f + Bears.Y * .7f, Bears.Z * .6f) }; bones[spine] = bones[spine] with { Rotation = Quaternion.CreateFromYawPitchRoll(Turn.X * (sits ? .13f : .06f) + Bears.X * .4f, .004f * breath + bow * .5f + Bears.Y * .3f, Bears.Z * .4f) };
        if (!sits) foreach (string side in (string[])[".L", ".R"]) { int foot = B("foot" + side); bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Sandals.Flat) }; }
        if (far > 0)
        {
            float a = stride * Tau; foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) }) { float swing = Sin(a) * s, lift = MathF.Max(0, Cos(a) * s); int thigh = B("thigh" + side), knee = B("knee" + side), foot = B("foot" + side); bones[thigh] = bones[thigh] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -far * ((far > 1 ? .24f + .10f * MathF.Min(1, far * 1.6f - 1.6f) : .24f) * swing + .10f * lift)) }; bones[knee] = bones[knee] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, far * (.40f * lift + .06f)) }; bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, far * (.14f * swing - .16f * lift) - Sandals.Flat) }; }
            int hips = B("hips"); bones[hips] = bones[hips] with { Translation = bones[hips].Translation + new Vector3(.010f * Cos(a), -.012f * far + .007f * Cos(2 * a), 0) * far, Rotation = Quaternion.CreateFromYawPitchRoll(-.06f * Sin(a) * far, 0, .02f * Cos(a) * far) };
            // Every kind of body carries its weight in another way.
            if (Bodies.Of(_model.Name) is { } kind) { var (roll, drop, turn_, bow_) = Bodies.Walk(kind); float much = MathF.Min(1, far); var h = bones[hips]; bones[hips] = h with { Translation = h.Translation + new Vector3(roll * .35f * Cos(a), -drop * (.5f + .5f * Cos(2 * a)), 0) * much, Rotation = Quaternion.CreateFromYawPitchRoll(-turn_ * Sin(a) * much, bow_ * much, roll * Cos(a) * much) * h.Rotation }; bones[spine] = bones[spine] with { Rotation = bones[spine].Rotation * Quaternion.CreateFromYawPitchRoll(turn_ * 1.6f * Sin(a) * much, 0, -roll * .9f * Cos(a) * much) }; }
        }
        if (Does == Work.Edge && !sits) foreach (string side in (string[])[".L", ".R"]) { int thigh = B("thigh" + side), knee = B("knee" + side), foot = B("foot" + side); float own_ = side == ".L" ? 1 : -1; bones[thigh] = bones[thigh] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.46f) }; bones[knee] = bones[knee] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.36f + .05f * own_) }; bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .10f) }; }
        if (Curl > 0 && !sits) foreach (string side in (string[])[".L", ".R"]) { int thigh = B("thigh" + side), knee = B("knee" + side), foot = B("foot" + side); bones[thigh] = bones[thigh] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, (side == ".L" ? -1.45f : -1.70f) * Curl) }; bones[knee] = bones[knee] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, (side == ".L" ? 1.75f : 1.95f) * Curl) }; bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f * Curl) }; }
        if (Curl > 0)
        {
            // One hand lies before the face, and the other arm has slipped down before the breast.
            void Bend(string bone, float x, float y, float z) { int b = B(bone); bones[b] = bones[b] with { Rotation = Quaternion.Slerp(Quaternion.Identity, Quaternion.CreateFromYawPitchRoll(y, x, z), Curl) * bones[b].Rotation }; }
            Bend("arm.R", -.55f, .1f, -.15f); Bend("elbow.R", -.35f, -.2f, 0); Bend("hand.R", .5f, 0, 0); Bend("spine", .22f, 0, 0); Bend("chest", .18f, 0, 0);
        }
        if (Built(_model) is { Broad: not 0 } wide) foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) }) { int arm = B("arm" + side); bones[arm] = bones[arm] with { Translation = bones[arm].Translation + new Vector3(s * wide.Broad, 0, 0) }; }
        if (Years_ > 0)
        {
            // The knees do not stretch any more, the hips stay behind, and the back goes forward over both. The neck lifts the face again.
            float old = Years_; var over = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .17f * old); bones[spine] = bones[spine] with { Rotation = bones[spine].Rotation * over }; bones[chest] = bones[chest] with { Rotation = bones[chest].Rotation * over };
            if (!sits)
            {
                int hips = B("hips"); bones[hips] = bones[hips] with { Translation = bones[hips].Translation + new Vector3(0, -.022f, -.048f) * old }; foreach (string side in (string[])[".L", ".R"]) { float more = side == ".L" ? 1.12f : .88f; int thigh = B("thigh" + side), knee = B("knee" + side), foot = B("foot" + side); bones[thigh] = bones[thigh] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.27f * old * more) * bones[thigh].Rotation }; bones[knee] = bones[knee] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .40f * old * more) * bones[knee].Rotation }; bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.13f * old * more) * bones[foot].Rotation }; }
            }
        }
        if (Lean != 0) { var over = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -Lean * .5f); bones[spine] = bones[spine] with { Rotation = over * bones[spine].Rotation }; bones[chest] = bones[chest] with { Rotation = over * bones[chest].Rotation }; }
        if (Sunk_ != default) foreach (var (bone, down) in new[] { ("arm.L", Sunk_.Left), ("arm.R", Sunk_.Right) }) { int arm = B(bone); bones[arm] = bones[arm] with { Translation = bones[arm].Translation - new Vector3(0, down, 0) }; }
        if (!sits && Built(_model) != null) foreach (string side in (string[])[".L", ".R"]) { int arm = B("arm" + side); bones[arm] = bones[arm] with { Translation = bones[arm].Translation - new Vector3(0, Slope, 0) }; }
        if (Hang > 0 && !sits && Built(_model) is not { Folded: true })
        {
            // Out of the lap and down to the thighs, the palms to the cloth. With each step the arm across from the foot goes forward a little.
            var rest = Worlds([.. model.Bones]); foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
            {
                int arm = B("arm" + side), elbow = B("elbow" + side), hand = B("hand" + side); Vector3 a = rest[arm].Translation, b = rest[elbow].Translation, c = rest[hand].Translation; float upper = Vector3.Distance(a, b), fore = Vector3.Distance(b, c), t = Hang * Hang * (3 - 2 * Hang), swing = -s * Sin(stride * Tau) * .075f * far;
                var to = Vector3.Lerp(c, a + new Vector3(s * .058f, -(upper + fore) * .955f, .055f + swing) + (Lamp && s < 0 ? new Vector3(-.035f, .050f, .135f - swing * .85f) : default), t) + new Vector3(s * .05f, 0, .05f) * Sin(t * PI); var way = to - a; float long_ = Math.Clamp(way.Length(), .05f, (upper + fore) * .995f); way = Vector3.Normalize(way);
                float cos = Math.Clamp((upper * upper + long_ * long_ - fore * fore) / (2 * upper * long_), -1, 1); var pole = Vector3.Lerp(b - a - way * Vector3.Dot(b - a, way), new Vector3(s * .06f, 0, -.1f), t); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
                var bend = a + (way * cos + pole * Sqrt(1 - cos * cos)) * upper; var first = Between(b - a, bend - a); var second = Between(c - b, a + way * long_ - bend);
                var fingers = Vector3.Normalize((c - b) with { Y = 0 }); var down = Vector3.Normalize(new Vector3(-s * .06f, -1, .16f)); var turned = Turned(down, new(-s, 0, .25f)) * Quaternion.Inverse(Turned(fingers, Vector3.UnitY));
                bones[arm] = bones[arm] with { Rotation = first }; bones[elbow] = bones[elbow] with { Rotation = Quaternion.Inverse(first) * second }; bones[hand] = bones[hand] with { Rotation = Quaternion.Inverse(second) * Quaternion.Slerp(Quaternion.Identity, turned, t) };
            }
        }
        if (Takes is { } wants && Took > 0 && !sits)
        {
            // Both hands go out to one thing, the palms toward each other, as one takes a face or a cup. The arms only reach so far, and then the hands stay before it.
            var rest = Worlds([.. model.Bones]); float t = Took * Took * (3 - 2 * Took); foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
            {
                int arm = B("arm" + side), elbow = B("elbow" + side), hand = B("hand" + side); Vector3 a = rest[arm].Translation, b = rest[elbow].Translation, c = rest[hand].Translation; float upper = Vector3.Distance(a, b), fore = Vector3.Distance(b, c);
                var to = wants + new Vector3(s * .075f, -.02f, -.115f); var way = to - a; float long_ = Math.Clamp(way.Length(), .16f, (upper + fore) * .985f); way = Vector3.Normalize(way);
                float cos = Math.Clamp((upper * upper + long_ * long_ - fore * fore) / (2 * upper * long_), -1, 1); var pole = new Vector3(s * .55f, -1, -.25f); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
                var bend = a + (way * cos + pole * Sqrt(1 - cos * cos)) * upper; var end = a + way * long_; var first = Between(b - a, bend - a); var second = Between(c - b, end - bend);
                var fingers = Vector3.Normalize((c - b) with { Y = 0 }); var along = Vector3.Normalize(Vector3.Normalize(end - bend) + new Vector3(-s * .15f, .35f, .5f)); var turned = Turned(along, new(-s, .25f, 0)) * Quaternion.Inverse(Turned(fingers, Vector3.UnitY));
                bones[arm] = bones[arm] with { Rotation = Quaternion.Slerp(bones[arm].Rotation, first, t) }; bones[elbow] = bones[elbow] with { Rotation = Quaternion.Slerp(bones[elbow].Rotation, Quaternion.Inverse(first) * second, t) }; bones[hand] = bones[hand] with { Rotation = Quaternion.Slerp(bones[hand].Rotation, Quaternion.Inverse(second) * turned, t) };
            }
        }
        // Something in the hands stands in the lap between both palms, and goes up to the mouth with them. A hand that talks goes up alone.
        var stands = Vector3.Zero; if (sits && _model.Name != "oyuki" && (Lift > 0 || Grip > 0))
        {
            var rest = Worlds([.. model.Bones]); Vector3 left = rest[B("hand.L")].Translation, right = rest[B("hand.R")].Translation; float t = Lift * Lift * (3 - 2 * Lift), both = One ? 0 : t;
            stands = Vector3.Lerp((left + right) / 2 + new Vector3(0, .012f, .070f), rest[head].Translation + new Vector3(0, -.049f, .236f + Grip * .4f), both) + new Vector3(0, 0, .06f * Sin(both * PI));
            foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
            {
                bool talks = One && s < 0; if (Grip == 0 && !talks) continue; int arm = B("arm" + side), elbow = B("elbow" + side), hand = B("hand" + side); Vector3 a = rest[arm].Translation, b = rest[elbow].Translation, c = rest[hand].Translation; float upper = Vector3.Distance(a, b), fore = Vector3.Distance(b, c), much = talks ? t : both;
                var holds = stands + new Vector3(s * (Grip + .028f), -.004f, -.054f); if (Grip == 0) holds = c; var to = talks ? Vector3.Lerp(holds, rest[head].Translation + new Vector3(s * .072f, -.127f, .180f), t) + new Vector3(0, 0, .07f * Sin(t * PI)) : holds; var way = to - a; float far_ = Math.Clamp(way.Length(), .05f, (upper + fore) * .995f); way = Vector3.Normalize(way);
                float cos = Math.Clamp((upper * upper + far_ * far_ - fore * fore) / (2 * upper * far_), -1, 1); var pole = Vector3.Lerp(b - a - way * Vector3.Dot(b - a, way), new Vector3(s * .30f, -1, .15f) * .1f, much); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
                var bend = a + (way * cos + pole * Sqrt(1 - cos * cos)) * upper; var first = Between(b - a, bend - a); var second = Between(c - b, a + way * far_ - bend); var along = Vector3.Normalize(a + way * far_ - bend);
                // How the hands lie in each other in the lap, see Dress.Seat.
                var lies = s > 0 ? Turned(Vector3.Normalize(new Vector3(-.84f, -.10f, .53f)), -new Vector3(.06f, 1, .12f)) : Turned(Vector3.Normalize(new Vector3(.86f, -.13f, .50f)), -new Vector3(.10f, 1, .14f));
                var round = Turned(Vector3.Normalize(along * 1.6f + new Vector3(-s * .16f, .10f, 1)), new(-s, .12f, 0)); var turned = talks ? Quaternion.Slerp(Grip > 0 ? round : lies, Turned(Vector3.Normalize(along + new Vector3(0, .1f, .2f)), new(-s * .8f, .55f, .1f)), t) : round;
                bones[arm] = bones[arm] with { Rotation = first }; bones[elbow] = bones[elbow] with { Rotation = Quaternion.Inverse(first) * second }; bones[hand] = bones[hand] with { Rotation = Quaternion.Inverse(second) * turned * Quaternion.Inverse(lies) };
            }
        }
        if (Clings > 0) Cling(model, bones, own.Tall); if (Does != Work.None) Toil(model, bones, sits); else (_left, _right) = (0, Lamp && !sits ? .92f : 0); _nape = Quaternion.Identity; if (Stands != null && !sits) { Stood(model, bones); _nape = Quaternion.Normalize(bones[neck].Rotation); } if (sits && Rises > .001f) new Stance(model, bones, _fists).Rise(Rises);
        if (!sits) foreach (string side in (string[])[".L", ".R"]) Droops(model, bones, B("elbow" + side), B("hand" + side));
        if (Built(_model) is { } build) foreach (string side in (string[])[".L", ".R"]) { int hand = B("hand" + side); bones[hand] = bones[hand] with { Scale = new Vector3(build.Hand) }; }
        var turn = Quaternion.CreateFromYawPitchRoll(Turn.X * .5f, -Turn.Y * .5f, Turn.Z * .5f); bones[neck] = bones[neck] with { Rotation = Years_ > 0 ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.24f * Years_) * turn : _nape * turn }; bones[head] = bones[head] with { Rotation = turn }; var now = Worlds(bones); { var made = Worlds([.. model.Bones])[chest]; Matrix4x4.Invert(made, out var undone); Back = undone * now[chest] * place; int waist = model.FindBone("hips"); Matrix4x4.Invert(Worlds([.. model.Bones])[waist], out undone); Waist = undone * now[waist] * place; }
        var pose = _bodies[dot ? which + 7 : which] ??= model.CreatePose(SkinningMode.Gpu); if (model.Morphs.Count > 0) { Span<float> few = stackalloc float[model.Morphs.Count]; for (int i = 0; i < few.Length; i++) few[i] = model.Morphs[i] switch { "hold" when Grip > 0 => Math.Clamp(1.2f - Grip * 6, .7f, 1), "fist.L" => _left, "fist.R" => _right, _ => 0 }; pose.SetLocal(bones, few); } else pose.SetLocal(bones); bool edge = Does == Work.Edge && !sits; /* Over an edge the rougher cloth below bends in another place than the one that is seen, and would throw its shadow on it. */ RenderPass Pass(string name) => name switch { "shade" => RenderPass.Shadow, "hands" when which is 0 or 1 or 6 or 8 => RenderPass.Both, "silk" when !dot && which is 4 or 5 && !edge => RenderPass.Color, "silk" or "legs" when which is (> 3 and < 8) or 10 || edge => RenderPass.Both, "straw" => RenderPass.Both, "tail" => RenderPass.Both, _ => RenderPass.Color };
        for (int i = 0; i < pose.Meshes.Count; i++) if ((!Barefoot || model.Parts[i].Name != "sandal") && !(edge && model.Parts[i].Name == "shade")) canvas.Scene.Batches.Add(new(pose.Meshes[i], [new(place, model.Parts[i].Name == "hands" ? Worked with { W = 1 } : Vector4.One)]) { Passes = Pass(model.Parts[i].Name) });
        foreach (var pin in dot ? [] : _model.Pins[9 + which]) canvas.Scene.Batches.Add(new(pin.Mesh, [new(pin.Undo * pose.BoneWorld(pin.Bone) * place, Vector4.One)]) { Passes = Pass(pin.Name) });
        // What somebody holds stands in the lap or between the hands, and whoever stands has it on the open palms.
        Hand = place with { Translation = _rightWrist = Vector3.Transform(now[B("hand.R")].Translation, place) }; _leftWrist = Vector3.Transform(now[B("hand.L")].Translation, place); var palms = stands != default ? stands : (now[B("hand.L")].Translation + now[B("hand.R")].Translation) / 2 + new Vector3(0, .012f, .062f); Held = Matrix4x4.CreateRotationX(-.75f * Math.Clamp((One ? 0 : Lift) * 5 - 4, 0, 1)) * Matrix4x4.CreateTranslation(palms) * place;
        Grasped(model, now, sits, place);
        // The head was made on a standing body, so it is moved to where the neck is now.
        if (!Headless) Draw(canvas, Matrix4x4.CreateTranslation(-Worlds([.. Full.Bones])[Full.FindBone("neck")].Translation) * Matrix4x4.CreateScale(1 / own.Wide, 1, 2 / (1 + own.Wide)) * Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromRotationMatrix(now[chest])) * Matrix4x4.CreateTranslation(now[neck].Translation) * place, _rest - model.Bones[neck].Translation);
    }

    /// <summary>The bag of a sleeve hangs down whichever way the arm goes: the forearm turns about itself until it does, and the hand stays as it is.</summary>
    private static void Droops(SkinnedModel model, Bone[] bones, int elbow, int hand)
    {
        var rest = Worlds([.. model.Bones]); var now = Worlds(bones); var was = Vector3.Normalize(rest[hand].Translation - rest[elbow].Translation); var way = Vector3.Normalize(now[hand].Translation - now[elbow].Translation); var bag = Vector3.Normalize(-Vector3.UnitY + was * was.Y);
        var own = Quaternion.CreateFromRotationMatrix(now[elbow]); var hangs = Vector3.Transform(bag, own); var down = -Vector3.UnitY + way * way.Y; float level = down.Length(); if (level < .05f) return; down /= level; float turn = Atan2(Vector3.Dot(Vector3.Cross(hangs, down), way), Vector3.Dot(hangs, down));
        // An arm that hangs has no below, and one that would have to go right round stops on the way.
        turn = Math.Clamp(turn, -1.7f, 1.7f) * Math.Clamp((level - .10f) / .35f, 0, 1) * Math.Clamp((PI - Abs(turn)) / .7f, 0, 1); var roll = Quaternion.CreateFromAxisAngle(way, turn); var above = Quaternion.Inverse(own) * roll * own;
        bones[elbow] = bones[elbow] with { Rotation = Quaternion.Normalize(bones[elbow].Rotation * above) }; bones[hand] = bones[hand] with { Rotation = Quaternion.Normalize(Quaternion.Inverse(above) * bones[hand].Rotation) };
    }

    // Where fingers point and where the palm looks.
    internal static Quaternion Turned(Vector3 fingers, Vector3 palm) { palm = Vector3.Normalize(palm - fingers * Vector3.Dot(palm, fingers)); var side = Vector3.Cross(palm, fingers); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(side.X, side.Y, side.Z, 0, palm.X, palm.Y, palm.Z, 0, fingers.X, fingers.Y, fingers.Z, 0, 0, 0, 0, 1))); }
    internal static Quaternion Between(Vector3 from, Vector3 to) { from = Vector3.Normalize(from); to = Vector3.Normalize(to); var axis = Vector3.Cross(from, to); return Quaternion.Normalize(new(axis, 1 + Vector3.Dot(from, to))); }

    private readonly SkinPose?[] _poses = new SkinPose?[13];
    private readonly Bone[]?[] _bones = new Bone[]?[12]; private readonly float[] _shape;

    /// <summary>One shape of the face, from 0 to 1.</summary>
    public float this[string shape] { set => _shape[Full.FindMorph(shape)] = value; }
    public float this[int shape] { set => _shape[shape] = value; }
    /// <summary>Where the eyes look, to the left and up, in radians.</summary>
    public Vector2 Gaze { get; set; }
    /// <summary>The body goes without the head.</summary>
    public bool Headless { get; set; }
    /// <summary>How the head is turned on the neck: to the left, up, and to the side.</summary>
    public Vector3 Turn { get; set; }
    /// <summary>What a feeling does to the shoulders, turned to the left, bent forward and over to one side, and to the blood in the face: 1 is red, -1 white.</summary>
    public Vector3 Bears { get; set; } public float Warm { get; set; }
    /// <summary>How far a cloth has slipped from the neck, from 0 to 1.</summary>
    public float Slip { get; set; }
    // It opens, sinks together and lies on the collar, lower in front than behind.
    private Matrix4x4 Loose() { var m = _loose ??= Rig($"folk_{_model.Made}_hair").Parts.First(p => p.Name == "scarf").Mesh.Vertices is var v ? new Vector3(v.Average(a => a.Position.X), v.Average(a => a.Position.Y), v.Average(a => a.Position.Z)) : default; float s = Slip; return Matrix4x4.CreateTranslation(-m) * Matrix4x4.CreateScale(1 + .30f * s, 1 - .25f * s, 1 + .30f * s) * Matrix4x4.CreateRotationX(.20f * s) * Matrix4x4.CreateTranslation(m + new Vector3(0, -.031f * s, .010f * s)); }
    private Vector3? _loose;

    public void Draw(Canvas canvas, in Matrix4x4 place) => Draw(canvas, place, default);
    /// <summary>The head alone. Its skin goes on about three centimetres below the jaw and ends there grain by grain.</summary>
    /// <param name="large">How many times larger than others somebody is.</param>
    public void Alone(Canvas canvas, in Matrix4x4 place, float large = 1) => Draw(canvas, place, default, true, large);
    private readonly Vector3 _rest;
    // Whoever sits holds the neck further forward than whoever stands, so the breast below it goes back by that much, or it would come through the cloth.
    private void Draw(Canvas canvas, in Matrix4x4 place, Vector3 back, bool alone = false, float large = 1, bool dark = false)
    {
        int from = canvas.Scene.Batches.Count;
        var at = place;
        float far = large == 1 ? Vector3.Distance(canvas.Eye, place.Translation + new Vector3(0, 1.4f, 0)) : Vector3.Distance(canvas.Eye, Vector3.Transform(new Vector3(0, 1.4f, 0), place)) / large; var nigh = Nigh(Dressed, far); int level = far < 1.9f && nigh != null && !dark ? 0 : far < 9 ? 1 : 2, which = level + 3 * (int)Dressed; bool dot = far > 40 && which == 2 && _model.Dots[0].IsValueCreated; var model = level == 0 ? nigh!.Model : dot ? _model.Dots[0].Value.Model : _model.Heads[which].Value; SkinPose pose; if (level > 0) pose = _poses[dot ? 12 : which] ??= model.CreatePose(SkinningMode.Gpu); else if (!nigh!.Poses.TryGetValue(this, out pose!)) nigh.Poses[this] = pose = model.CreatePose(SkinningMode.Gpu);
        var bones = _bones[which] ??= [.. model.Bones]; int neck = model.FindBone("neck"), head = model.FindBone("head"), chest = model.FindBone("chest"); bones[chest] = bones[chest] with { Translation = model.Bones[chest].Translation + back }; bones[neck] = bones[neck] with { Translation = model.Bones[neck].Translation - back }; var turn = Quaternion.CreateFromYawPitchRoll(Turn.X * .5f, -Turn.Y * .5f, Turn.Z * .5f); bones[neck] = bones[neck] with { Rotation = _nape * turn }; bones[head] = bones[head] with { Rotation = turn, Scale = new Vector3(Outfits[_model.Name].Broad, Outfits[_model.Name].Long, 1) * Outfits[_model.Name].Big * (Built(_model)?.Head ?? 1) };
        if (model.Morphs.Count > 0) { Span<float> few = stackalloc float[model.Morphs.Count]; for (int i = 0; i < few.Length; i++) few[i] = _shape[Full.FindMorph(model.Morphs[i])]; pose.SetLocal(bones, few); } else pose.SetLocal(bones);
        float blink = MathF.Max(_shape[Full.FindMorph("eyeBlinkLeft")], .4f * _shape[Full.FindMorph("eyeLookDownLeft")]);
        bool Seen(string name) => (!alone || name is not ("throat" or "scarf" or "line")) && (level == 0 || name != "tongue" || _shape[Full.FindMorph("jawOpen")] > .03f); var worked = Worked; Vector4 Says(string name) => name == "eyes" ? new(Gaze.X, Gaze.Y, blink, 1) : name == "skin" ? worked : Vector4.One;
        RenderPass Pass(string name) => name switch { "veil" => RenderPass.Transparent, "shade" => RenderPass.Shadow, "straw" or "bare" or "towel" => RenderPass.Both, /* From ten metres on nobody finds the shadow of a face or a hand. */ "skin" when level == 0 || Shorn(_model.Name) => RenderPass.Both, "hair" when level != 1 => RenderPass.Both, _ => RenderPass.Color };
        for (int i = 0; i < pose.Meshes.Count; i++) if (model.Parts[i].Name is var name && Seen(name)) canvas.Scene.Batches.Add(new(pose.Meshes[i], [new(at, Says(name))]) { Passes = Pass(name) });
        foreach (var pin in level == 0 ? nigh!.Pins : dot ? _model.Dots[0].Value.Pins : _model.Pins[which < 9 ? which : 11 + which]) if (Seen(pin.Name)) canvas.Scene.Batches.Add(new(pin.Mesh, [new(pin.Undo * pose.BoneWorld(pin.Bone) * (Slip > 0 && pin.Name == "scarf" ? Loose() * at : at), Says(pin.Name))]) { Passes = Pass(pin.Name) });
        // Close by too the shadow comes from the middle step.
        if (level == 0) { Shadows(canvas, from, false); Draw(canvas, place, back, alone, large, true); } else if (dark) Shadows(canvas, from, true);

    }

    // Takes the shadow away from what was just drawn, or leaves only that.
    private static void Shadows(Canvas canvas, int from, bool only)
    {
        var all = canvas.Scene.Batches; for (int i = all.Count - 1; i >= from; i--) { var left = only ? all[i].Passes & RenderPass.Shadow : all[i].Passes & ~RenderPass.Shadow; if (left == 0) all.RemoveAt(i); else if (left != all[i].Passes) all[i] = all[i] with { Passes = left }; }
    }

    public static void Shows()
    {
        var she = new Lazy<Likeness>(() => new());
        // As bright as the hour asks for, so that a portrait can be taken by day and by night.
        void Under(Canvas canvas, float key, float lift = 0)
        {
            key *= Pow(2, -(canvas.Scene.HdrExposure ?? 0)) * (canvas.Scene.HdrExposure > 1.5f ? 1 : .35f); canvas.Lights.Add(LocalLight.Point(new(.95f, 1.78f + lift, 1.0f), new Vector3(1, .82f, .64f) * .95f * key, 6, shadows: true));
            canvas.Lights.Add(LocalLight.Point(new(-.8f, 1.7f + lift, -.7f), new Vector3(.55f, .72f, 1) * .42f * key, 6)); canvas.Lights.Add(LocalLight.Point(new(-.9f, 1.3f + lift, 1.5f), new Vector3(.8f, .88f, 1) * .10f * key, 6));
        }
        Show.Add("oyuki", c => { Under(c, 1); she.Value.Draw(c, Matrix4x4.Identity); });
        // "oyuki-says" is her first line from its beginning. The seconds since then are the ticks of the picture.
        Show.Add("oyuki-says", c => { Under(c, 1); var place = Matrix4x4.CreateRotationY(-.25f); Matrix4x4.Invert(place, out var back); var mien = new Mien(she.Value, 4); float since = c.Time - .5f; mien.At(c.Time, Vector3.Transform(c.Eye, back), since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Draw(c, place); });
        // "oyuki-saw" is the line with which the way home ends: tick 30 is its beginning.
        Show.Add("oyuki-saw", c => { Under(c, 1); var place = Matrix4x4.CreateRotationY(-.25f); Matrix4x4.Invert(place, out var back); var mien = new Mien(she.Value, 4); float since = c.Time - .5f; mien.At(c.Time, Vector3.Transform(c.Eye, back), since > 0 ? "“That is not what I saw,” says Oyuki." : null, since); she.Value.Draw(c, place); });
        Show.Add("oyuki-sits", c => { Under(c, 1, -.58f); Matrix4x4 place = Matrix4x4.Identity; var mien = new Mien(she.Value, 4) { Eye = new(0, .815f, .19f) }; float since = c.Time - .5f; mien.At(c.Time, c.Eye, since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Sit(c, place, .5f + .5f * Sin(c.Time * Tau / 4.6f)); });
        // By the fire of the miller's house, as a guest sees her: the hearth lies between you.
        var seat = Homes.Farmhouse.Fire + new Vector3(0, 0, -.98f); ParticleEmitter[]? fire = null;
        Show.Add("oyuki-hearth", c =>
        {
            Homes.Farmhouse.Made.Draw(c, Matrix4x4.CreateTranslation(-seat)); c.Scene.LocalShadowSize = 1024; var at = Homes.Farmhouse.Fire - seat;
            foreach (var f in fire ??= [new(EffectLibrary.Flames(.17f), 3, at + new Vector3(0, -.10f, 0), 0), new(EffectLibrary.Embers(.16f), 5, at + new Vector3(0, -.06f, 0), 0)]) { f.Advance(c.Time); f.Draw(c.Scene); }
            float flicker = 1 + .06f * Sin(c.Time * 11) + .04f * Sin(c.Time * 23); c.Lights.Add(LocalLight.Point(at + new Vector3(.10f, .20f, 0), new Vector3(1, .50f, .20f) * .085f * flicker, 7, shadows: true)); c.Lights.Add(LocalLight.Point(new(1.0f, 1.10f, .35f), new Vector3(1, .72f, .44f) * .085f, 6, shadows: true)); c.Lights.Add(LocalLight.Point(new(-1.3f, 1.4f, -.5f), new Vector3(.45f, .62f, 1) * .030f, 6));
            var mien = new Mien(she.Value, 4) { Eye = new(0, .815f, .19f) }; float since = c.Time - .5f; mien.At(c.Time, c.Eye, since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Sit(c, Matrix4x4.Identity, .5f + .5f * Sin(c.Time * Tau / 4.6f));
        });
        foreach (string name in Names.Skip(1)) { var one = new Lazy<Likeness>(() => new(name)); Show.Add(name, c => { Under(c, 1); var mien = new Mien(one.Value, name.Length); mien.At(c.Time, c.Eye, null, 0); one.Value.Draw(c, Matrix4x4.Identity); }); }
        foreach (string name in Names) foreach (bool sits in (bool[])[true, false])
            if (name != "oyuki" || !sits) { var one = new Lazy<Likeness>(() => new(name)); Show.Add(name + (sits ? "-kneels" : "-stands"), c => { Under(c, 1, sits ? -.58f : 0); one.Value.Hang = sits || Outfits[name].Straw is not ("" or "shore" or "ferry") ? 0 : 1; one.Value.Grip = sits && name is "suma" or "genzo" && sits ? .028f : 0; one.Value.Lift = one.Value.Grip > 0 && c.Time > 2 ? .5f - .5f * Cos((c.Time - 2) * PI / 2) : 0; var mien = new Mien(one.Value, name.Length) { Eye = new(0, sits ? .815f : 1.40f, .17f) }; mien.At(c.Time, c.Eye / one.Value.Tall, null, 0); one.Value.Body(c, Matrix4x4.Identity, .5f + .5f * Sin(c.Time * 1.4f), sits); }); }
        // Everybody in a row, for judging whether they are different people.
        var row = new Lazy<Likeness[]>(() => [.. Names.Select(n => new Likeness(n))]);
        // She walks ahead with a lantern. "kuzuha-turns" looks back over a shoulder that does not move, and "kuzuha-goes" walks.
        Show.Add("kuzuha-turns", c => { Under(c, .7f); float t = Math.Clamp((c.Time - 1) / 2.4f, 0, 1); People.Draw(c, new("kuzuha", default, new(0, 0, -1), c.Eye, Still: 1, Lamp: true, Twist: 2.27f * t * t * (3 - 2 * t))); });
        Show.Add("kuzuha-goes", c => { Under(c, .7f); People.Draw(c, new("kuzuha", new(0, 0, c.Time * .9f - 1), new(0, 0, 1), null, Lamp: true, Speed: .9f)); });
        Show.Add("haru-goes", c => { Under(c, .7f); People.Draw(c, new("haru", new(0, 0, c.Time * .9f - 1), new(0, 0, 1), null, Speed: .9f)); });
        // Those who bathe, over a floor that stands for the water.
        var pool = new Mesh([new(new(-3, 0, -2), Vector3.UnitY, new(.02f, .03f, .035f, 1), default), new(new(-3, 0, 2), Vector3.UnitY, new(.02f, .03f, .035f, 1), default), new(new(3, 0, 2), Vector3.UnitY, new(.02f, .03f, .035f, 1), default), new(new(3, 0, -2), Vector3.UnitY, new(.02f, .03f, .035f, 1), default)], [0, 1, 2, 0, 2, 3]) { Material = new PbrMaterial(Vector4.One, 0, .12f) }; string[] bathers = ["kanbei", "tokuji", "toyo", "dokai", "roku"];
        void Bath(Canvas c, string name, float x) { People.Draw(c, new(name, new(x, .03f, 0), new(0, 0, 1), null, name == "toyo", Asleep: name is "roku" or "dokai" or "kanbei", Bathes: true)); }
        Show.Add("bath-row", c => { Under(c, 1.6f, -.9f); c.Scene.Batches.Add(new(pool, [new(Matrix4x4.CreateTranslation(0, .03f, 0), Vector4.One)])); for (int i = 0; i < 5; i++) Bath(c, bathers[i], (i - 2) * .75f - (i == 0 ? .3f : 0)); });
        foreach (string name in bathers) Show.Add("bath-" + name, c => { Under(c, 1, -.9f); c.Scene.Batches.Add(new(pool, [new(Matrix4x4.CreateTranslation(0, .03f, 0), Vector4.One)])); Bath(c, name, 0); });
        // The people of the coast at work.
        foreach (var (name, does, sits) in new[] { ("isa", Work.Mends, true), ("genpachi", Work.Mends, true), ("nami", Work.Carves, true), ("haru", Work.Drums, false), ("heita", Work.Beats, false), ("sango", Work.Claps, false), ("tome", Work.Claps, true), ("isa", Work.Blows, false), ("ferryman", Work.Poles, false), ("umeno", Work.Sews, true), ("kume", Work.Sweeps, false), ("denzo", Work.Leans, false), ("kyubei", Work.Carves, true), ("muneji", Work.Beats, false), ("suga", Work.Rakes, false), ("masa", Work.Stirs, false), ("priest", Work.Sweeps, false), ("fuki", Work.Pastes, true), ("kasaji", Work.Wets, false), ("kasaji", Work.Pastes, true), ("donen", Work.Broom, false), ("rosen", Work.Heels, true), ("rosen", Work.Edge, false), ("shoan", Work.Beads, true), ("shoan", Work.Beads, false), ("donen", Work.Hush, false), ("tenzo", Work.Stirs, false) }) Show.Add($"{name}-{does.ToString().ToLowerInvariant()}", c => { Under(c, 1, sits ? -.58f : 0); if (does == Work.Edge) c.Box(new(1.6f, .10f, .9f), new(0, -.05f, -.45f), new(.35f, .26f, .17f, 1)); People.Draw(c, new(name, default, new(0, 0, 1), does is Work.Wets or Work.Broom or Work.Heels or Work.Beads or Work.Mends or Work.Carves or Work.Poles or Work.Sews or Work.Pastes or Work.Sweeps or Work.Rakes or Work.Stirs ? null : c.Eye, sits, Barefoot: name is "suga" or "masa", Does: does, Years: name == "priest" ? 0 : does is Work.Sews or Work.Sweeps or Work.Leans || name == "kyubei" ? 1 : 0)); if (name == "isa" && does == Work.Blows) Works.Horn(c, People.Conch(name)); });
        foreach (string name in (string[])["genzo", "muneji"]) Show.Add($"{name}-forges", c => { Under(c, 1, -.58f); People.Draw(c, new(name, default, new(0, 0, 1), null, true, Does: Work.Forges)); });
        Show.Add("shore-row", c => { Under(c, 1.7f, 0); (string, Work, float)[] all = [("heita", Work.Beats, -1.05f), ("sango", Work.Claps, -.45f), ("tome", Work.Claps, .02f), ("haru", Work.Drums, .62f), ("nami", Work.None, 1.25f), ("umi", Work.None, 1.62f)]; foreach (var (name, does, x) in all) People.Draw(c, new(name, new(x, 0, -.15f * Abs(x)), Vector3.Normalize(new(-x * .35f, 0, 1)), null, Does: does)); });
        // The bearer in the cedar, beside a trunk as thick as his.
        var tree = new Lazy<Mesh>(() => { var bark = new List<Vertex>(); var ix = new List<uint>(); for (int j = 0; j <= 40; j++) for (int i = 0; i <= 96; i++) { float a = Tau * i / 96, w = .42f + .012f * Abs(Sin(a * 24)); bark.Add(new(new(Sin(a) * w, j * .1f, Cos(a) * w), new(Sin(a), 0, Cos(a)), new(new Vector3(.075f, .048f, .032f) * (.6f + .8f * Abs(Sin(a * 24))), 1), default)); } for (uint j = 0; j < 40; j++) for (uint i = 0; i < 96; i++) { uint q = j * 97 + i; ix.AddRange([q, q + 1, q + 98, q, q + 98, q + 97]); } return new([.. bark], [.. ix]) { Material = new PbrMaterial(Vector4.One, 0, .9f) }; });
        Stances(Under);
        Show.Add("bearer-clings", c => { Under(c, 1.5f, .6f); c.Scene.Batches.Add(new(tree.Value, [new(Matrix4x4.Identity, Vector4.One)])); People.Draw(c, new("jinbei/tree", new(People.Off(.43f), 1.0f, 0), new(-1, 0, 0), c.Eye, Clings: .43f, Cheek: 1)); });
        // He comes down: 200 ticks foot by foot, then he slides.
        Show.Add("bearer-comes", c => { Under(c, 1.5f, .3f); c.Scene.Batches.Add(new(tree.Value, [new(Matrix4x4.Identity, Vector4.One)])); var (high, lets, knees, feels) = Great.Asides.Coming((int)(c.Time * 60)); People.Draw(c, new("jinbei/tree", new(People.Off(.43f), high, 0), new(-1, 0, 0), c.Eye, Clings: .43f, Cheek: 1, Lets: lets, Feels: feels, Bow: knees * .5f)); });
        Show.Add("bearer-stands", c => { Under(c, 1.5f, 0); People.Draw(c, new("jinbei/tree", default, new(0, 0, 1), c.Eye, Ragged: true)); });
        Show.Add("folk-lap", c => { Under(c, 2.2f); var wife = new Tale.Wake.Guest("wife", 0, 0, true); People.Draw(c, new("wife", default, new(0, 0, 1), new(0, .5f, 2), true)); People.Child(c, wife); });
        Show.Add("folk-row", c => { Under(c, 2.2f); for (int i = 0; i < row.Value.Length; i++) { var place = Matrix4x4.CreateTranslation((i - 7) * .44f, 0, -.10f * MathF.Abs(i - 7)); var mien = new Mien(row.Value[i], i + 3) { Eye = new(0, 1.40f, .17f) }; mien.At(c.Time, (c.Eye - place.Translation) / row.Value[i].Tall, null, 0); row.Value[i].Body(c, place, .5f, false); } });
        foreach (string name in (string[])["jawOpen", "eyeBlinkLeft", "mouthSmileLeft", "mouthPucker", "browInnerUp"]) Show.Add("oyuki-" + name, c => { Under(c, 1); she.Value[name] = 1; if (name.EndsWith("Left")) she.Value[name[..^4] + "Right"] = 1; she.Value.Draw(c, Matrix4x4.Identity); });
    }
}
