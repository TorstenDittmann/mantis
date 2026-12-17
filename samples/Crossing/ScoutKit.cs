namespace MantisProject;

internal sealed partial class Scout
{
    private const int Field = 0x71734b, Sun = 0x87875a, Fold = 0x51553b, Seam = 0x454734;
    private const int Serge = 0x525744, Puttee = 0x817354, Canvas = 0xb19c69, Khaki = 0x918052;
    private const int Cord = 0xd5ba7c, Brass = 0xb39255, Buckle = 0x6d6142, Iron = 0x393e38;
    private const int Leather = 0x70432a, Hide = 0x472c21, Welt = 0x966038, Sole = 0x302522;

    // Interlocking stepped sections leave a softer outline than square shoulder and hip blocks.
    private static void Tunic(Shapes s)
    {
        s.Box(0, .128f, 0, .317f, .287f, .214f, Field);
        s.Box(0, .308f, 0, .363f, .242f, .223f, Field);
        s.Box(0, .321f, 0, .306f, .231f, .248f, Field);
        s.Box(0, .432f, 0, .395f, .091f, .189f, Field);
        s.Box(0, .479f, 0, .299f, .038f, .175f, Sun);
        s.Box(0, .478f, 0, .199f, .081f, .196f, Fold);
        s.Box(0, .233f, -.123f, .022f, .363f, .014f, Fold);
        for (int i = 0; i < 4; i++)
            s.Box(0, .133f + .081f * i, -.133f, .012f, .012f, .009f, Buckle);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(.088f * k, .423f, -.12f, .064f, .108f, .025f, Sun, roll: k * .46f);
            s.Box(.069f * k, .292f, -.128f, .088f, .104f, .022f, Fold);
            s.Box(.071f * k, .323f, -.142f, .094f, .036f, .016f, Sun);
            s.Box(.063f * k, .316f, -.152f, .012f, .011f, .007f, Buckle);
            s.Box(.146f * k, .481f, 0, .122f, .017f, .055f, Fold);
            s.Box(.125f * k, .476f, 0, .054f, .055f, .251f, Khaki);
            s.Beam(new(.125f * k, .476f, -.115f), new(.105f * k, .30f, -.157f), .052f, .025f, Canvas);
            s.Beam(new(.105f * k, .30f, -.157f), new(.081f * k, .058f, -.129f), .052f, .024f, Khaki);
            s.Box(.11f * k, .353f, -.157f, .064f, .052f, .021f, Buckle);
            s.Box(.11f * k, .353f, -.169f, .044f, .032f, .009f, Leather);
            s.Box(.11f * k, .35f, -.175f, .061f, .012f, .009f, Brass);
            s.Beam(new(.13f * k, .476f, .116f), new(.13f * k, .108f, .133f), .062f, .039f, Khaki);
        }
    }

    private static void Belt(Shapes s)
    {
        s.Box(0, .005f, .002f, .326f, .146f, .23f, Serge);
        s.Box(0, .04f, 0, .368f, .105f, .244f, Fold);
        s.Box(0, .079f, 0, .345f, .051f, .253f, Field);
        s.Box(0, .118f, 0, .346f, .068f, .262f, Hide);
        s.Box(0, .119f, -.138f, .084f, .052f, .018f, Brass);
        s.Box(0, .119f, -.149f, .055f, .031f, .009f, Leather);
        for (int k = -1; k <= 1; k += 2)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = k * (.076f + i * .068f);
                s.Box(x, .104f, -.146f, .063f, .112f, .065f, Hide);
                s.Box(x, .13f, -.167f, .064f, .063f, .038f, Leather);
                s.Box(x, .096f, -.188f, .021f, .056f, .009f, Welt);
                s.Box(x, .09f, -.195f, .012f, .011f, .006f, Brass);
            }
            s.Box(.176f * k, .079f, .082f, .081f, .143f, .118f, k < 0 ? Khaki : Fold);
            s.Box(.18f * k, .127f, .082f, .089f, .061f, .126f, k < 0 ? Canvas : Field);
            s.Box(.224f * k, .095f, .082f, .014f, .071f, .032f, Leather);
            s.Box(.233f * k, .081f, .082f, .008f, .012f, .014f, Brass);
        }
    }

    private static void Thigh(Shapes s, int side)
    {
        s.Box(0, -.145f, 0, .162f, .326f, .182f, Serge);
        s.Box(0, -.311f, 0, .143f, .197f, .16f, Serge);
        s.Box(0, -.39f, 0, .137f, .142f, .151f, Seam);
        s.Box(0, -.413f, -.053f, .132f, .121f, .063f, Serge);
        s.Box(.084f * side, -.212f, .008f, .048f, .159f, .139f, Fold);
        s.Box(.09f * side, -.163f, .008f, .054f, .066f, .147f, Field);
        s.Box(.12f * side, -.181f, .008f, .013f, .015f, .018f, Seam);
        s.Box(0, -.306f, 0, .153f, .048f, .175f, Fold, pitch: .1f);
        s.Box(0, -.362f, .008f, .147f, .038f, .167f, Serge, pitch: -.14f);
    }

    private static void Calf(Shapes s, int side)
    {
        s.Box(0, -.089f, .006f, .126f, .244f, .142f, Serge);
        s.Box(0, -.176f, .009f, .133f, .068f, .149f, Seam, pitch: -.09f);
        s.Box(0, -.218f, .011f, .131f, .051f, .138f, Serge);
        s.Box(0, -.291f, .004f, .115f, .123f, .13f, Puttee);
        s.Box(0, -.381f, 0, .102f, .102f, .114f, Puttee);
        for (int i = 0; i < 2; i++)
        {
            float y = -.256f - i * .084f;
            s.Box(0, y, .004f, .123f - i * .006f, .022f, .142f, i == 0 ? Leather : Hide);
            s.Box(.062f * side, y, .015f, .011f, .028f, .037f, Brass);
        }
    }

    private static void Boot(Shapes s)
    {
        s.Box(0, -.005f, .007f, .113f, .136f, .125f, Hide);
        s.Box(0, -.032f, -.05f, .126f, .074f, .219f, Leather);
        s.Box(0, -.041f, -.136f, .133f, .051f, .116f, Hide);
        s.Box(0, -.069f, -.063f, .135f, .018f, .271f, Sole);
        s.Box(0, -.079f, .028f, .119f, .01f, .089f, Hide);
        for (int i = 0; i < 5; i++)
            s.Box(0, -.079f, -.186f + i * .031f, .112f, .01f, .018f, 0x544134);
        for (int i = 0; i < 3; i++)
            s.Box(0, .035f - .016f * i, -.058f - .018f * i, .073f, .012f, .021f, Welt);
        s.Box(0, -.049f, .062f, .119f, .037f, .018f, Leather);
    }

    private static void Sleeve(Shapes s, int side)
    {
        s.Box(0, -.119f, 0, .131f, .303f, .149f, Field);
        s.Box(0, .018f, 0, .097f, .071f, .12f, Sun);
        s.Box(0, -.262f, 0, .118f, .135f, .127f, Fold);
        s.Box(0, -.207f, .006f, .137f, .043f, .152f, Field, pitch: -.074f);
        s.Box(0, -.317f, .005f, .114f, .102f, .129f, Fold);
        // Woven double chevron on the outside of each sleeve.
        s.Box(.067f * side, -.086f, 0, .014f, .114f, .096f, 0x373e34);
        for (int i = 0; i < 2; i++)
            for (int k = -1; k <= 1; k += 2)
                s.Box(.076f * side, -.062f - i * .031f, k * .019f, .01f, .014f, .047f, Canvas, pitch: .49f * k);
    }

    private static void Cuff(Shapes s, int side)
    {
        s.Box(0, -.079f, 0, .119f, .172f, .128f, Field);
        s.Box(0, -.176f, 0, .103f, .114f, .114f, Field);
        s.Box(0, -.126f, 0, .123f, .044f, .13f, Fold, pitch: -.12f);
        s.Box(0, -.229f, 0, .098f, .051f, .105f, Fold);
        s.Box(.051f * side, -.229f, 0, .009f, .021f, .022f, Buckle);
    }

    private static void Glove(Shapes s, int side)
    {
        s.Box(0, -.004f, 0, .076f, .067f, .088f, Hide);
        s.Box(0, -.064f, 0, .084f, .078f, .104f, Leather);
        s.Box(.022f * side, -.067f, -.008f, .044f, .067f, .086f, Welt);
        s.Box(-.032f * side, -.059f, -.042f, .037f, .074f, .041f, Leather, pitch: -.26f);
        for (int i = 0; i < 4; i++)
            s.Box(-.011f * side, -.093f, -.038f + i * .026f, .069f, .036f, .023f, Hide);
    }
}
