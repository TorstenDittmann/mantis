using System.Numerics;

namespace MantisProject.Island;

/// <summary>
/// How closely a card can be cut around what is painted on its square of the sheet. Half of a square is air, and every point of air is looked at once for the depth and once for each tree that stands behind it.
/// Art/trims.cs fits these shapes to the sheets and says whether they still do.
/// </summary>
internal static class Cuts
{
    /// <param name="Four">The closest shape with four corners, in the order round it.</param>
    /// <param name="Six">The closest one with six.</param>
    /// <param name="Fold">For a card that is folded along its middle: left, middle and right at the low end of the square, and the same at its high end.</param>
    internal readonly record struct Trim(Vector2[] Four, Vector2[] Six, Vector2[] Fold);

    internal static readonly Dictionary<Vector4, Trim> Of = new()
    {
        // boughs: of the square 86%, 70% and 82%, the paint alone 63%
        [new(.012f, .488f, .012f, .488f)] = new([new(.4654f, .0035f), new(.4654f, .488f), new(.0586f, .488f), new(.0015f, .0791f)],
            [new(.0641f, .0693f), new(.2598f, .0348f), new(.4915f, .1686f), new(.3767f, .488f), new(.1466f, .488f), new(.0025f, .2384f)],
            [new(.018f, .0771f), new(.25f, .0373f), new(.4654f, .1487f), new(.018f, .488f), new(.25f, .488f), new(.4654f, .488f)]),
        // boughs: of the square 75%, 66% and 67%, the paint alone 59%
        [new(.512f, .988f, .012f, .488f)] = new([new(.5999f, .0432f), new(.9874f, .0633f), new(.9575f, .5058f), new(.4833f, .3635f)],
            [new(.5502f, .14f), new(.7488f, .0254f), new(.9964f, .1155f), new(.9517f, .3691f), new(.7851f, .4653f), new(.5105f, .3654f)],
            [new(.5307f, .1602f), new(.75f, .0162f), new(.981f, .1279f), new(.5307f, .3657f), new(.75f, .4672f), new(.981f, .3636f)]),
        // boughs: of the square 85%, 73% and 84%, the paint alone 66%
        [new(.03f, .47f, .505f, .94f)] = new([new(.4317f, .4983f), new(.4438f, .9061f), new(.0794f, .9703f), new(.0077f, .5635f)],
            [new(.1415f, .4996f), new(.439f, .5521f), new(.439f, .8461f), new(.2416f, .96f), new(.1258f, .8932f), new(.0217f, .7129f)],
            [new(.0356f, .5916f), new(.25f, .5047f), new(.439f, .5597f), new(.0356f, .94f), new(.25f, .94f), new(.439f, .94f)]),
        // boughs: of the square 76%, 63% and 67%, the paint alone 58%
        [new(.515f, .985f, .515f, .985f)] = new([new(.9742f, .4885f), new(.9742f, .9159f), new(.6049f, .9699f), new(.5042f, .6175f)],
            [new(.762f, .5261f), new(.9314f, .6239f), new(.9784f, .7532f), new(.8655f, .9488f), new(.581f, .9488f), new(.5301f, .66f)],
            [new(.5356f, .674f), new(.75f, .5151f), new(.9742f, .6628f), new(.5356f, .8946f), new(.75f, .9832f), new(.9742f, .8532f)]),
        // needles: of the square 62%, 58% and 58%, the paint alone 53%
        [new(.02f, .48f, .02f, .49f)] = new([new(.4746f, .0793f), new(.2527f, .4928f), new(.049f, .3658f), new(.0342f, .0065f)],
            [new(.0405f, .1025f), new(.1684f, .0287f), new(.3628f, .0608f), new(.4166f, .2086f), new(.2527f, .4925f), new(.0405f, .3699f)],
            [new(.0405f, .0711f), new(.25f, .0192f), new(.4058f, .0945f), new(.0405f, .3603f), new(.25f, .4898f), new(.4058f, .2057f)]),
        // needles: of the square 76%, 59% and 60%, the paint alone 54%
        [new(.52f, .98f, .02f, .49f)] = new([new(.8285f, .0134f), new(.9811f, .4493f), new(.5745f, .521f), new(.5017f, .1076f)],
            [new(.5593f, .0957f), new(.7445f, .0282f), new(.8532f, .0892f), new(.9324f, .3068f), new(.7607f, .5115f), new(.5211f, .3119f)],
            [new(.5307f, .103f), new(.75f, .0311f), new(.9156f, .1251f), new(.5307f, .3223f), new(.75f, .4898f), new(.9156f, .3325f)]),
        // needles: of the square 82%, 63% and 65%, the paint alone 58%
        [new(.02f, .48f, .52f, .99f)] = new([new(.0537f, .5956f), new(.3547f, .486f), new(.5048f, .9898f), new(.0272f, .9898f)],
            [new(.0562f, .6854f), new(.2747f, .502f), new(.4095f, .6151f), new(.4469f, .8269f), new(.2514f, .9908f), new(.0173f, .9056f)],
            [new(.0356f, .717f), new(.25f, .5197f), new(.4371f, .5408f), new(.0356f, .8919f), new(.25f, .9898f), new(.4371f, .8248f)]),
        // needles: of the square 78%, 56% and 57%, the paint alone 51%
        [new(.52f, .98f, .52f, .99f)] = new([new(.94f, .5555f), new(.94f, .9898f), new(.5405f, .9898f), new(.5338f, .588f)],
            [new(.6181f, .5893f), new(.7948f, .5581f), new(.8911f, .6389f), new(.9574f, .818f), new(.75f, .992f), new(.5032f, .7882f)],
            [new(.5366f, .6472f), new(.75f, .5196f), new(.94f, .6845f), new(.5366f, .8153f), new(.75f, .9898f), new(.94f, .7977f)]),
        // cedars: of the square 97%, 77% and 99%, the paint alone 67%
        [new(.057f, .435f, .009f, .49f)] = new([new(.109f, .009f), new(.4098f, .009f), new(.4596f, .49f), new(.0242f, .49f)],
            [new(.1996f, .009f), new(.4002f, .009f), new(.459f, .3425f), new(.2833f, .49f), new(.2421f, .49f), new(.0264f, .309f)],
            [new(.057f, .0398f), new(.246f, .0082f), new(.435f, .0082f), new(.057f, .49f), new(.246f, .49f), new(.435f, .49f)]),
        // cedars: of the square 98%, 76% and 100%, the paint alone 66%
        [new(.577f, .94f, .005f, .49f)] = new([new(.9082f, .005f), new(.9688f, .49f), new(.613f, .49f), new(.5537f, .005f)],
            [new(.7071f, .005f), new(.8085f, .005f), new(.9512f, .2522f), new(.8175f, .49f), new(.6191f, .49f), new(.5637f, .1758f)],
            [new(.577f, .005f), new(.7585f, .005f), new(.94f, .005f), new(.577f, .49f), new(.7585f, .49f), new(.94f, .49f)]),
        // cedars: of the square 89%, 75% and 86%, the paint alone 69%
        [new(.044f, .381f, .509f, .99f)] = new([new(.0839f, .4751f), new(.381f, .6512f), new(.381f, .99f), new(.0161f, .99f)],
            [new(.044f, .7172f), new(.0863f, .4775f), new(.2611f, .5785f), new(.4145f, .8442f), new(.1634f, .99f), new(.044f, .99f)],
            [new(.044f, .5099f), new(.2125f, .5084f), new(.381f, .7705f), new(.044f, .99f), new(.2125f, .99f), new(.381f, .99f)]),
        // cedars: of the square 89%, 83% and 88%, the paint alone 75%
        [new(.543f, .897f, .509f, .99f)] = new([new(.5643f, .4775f), new(.897f, .6388f), new(.897f, .99f), new(.5311f, .99f)],
            [new(.543f, .4804f), new(.7439f, .5535f), new(.897f, .7359f), new(.897f, .9184f), new(.7002f, .99f), new(.543f, .99f)],
            [new(.543f, .5082f), new(.72f, .5082f), new(.897f, .7418f), new(.543f, .99f), new(.72f, .99f), new(.897f, .99f)]),
        // leaves: of the square 79%, 59% and 75%, the paint alone 51%
        [new(.02f, .245f, .515f, .985f)] = new([new(.096f, .4841f), new(.2647f, .6257f), new(.2014f, .985f), new(.0077f, .985f)],
            [new(.1298f, .4916f), new(.2369f, .6771f), new(.2369f, .8152f), new(.1412f, .985f), new(.1303f, .985f), new(.0198f, .7937f)],
            [new(.0541f, .5141f), new(.1325f, .5141f), new(.2369f, .6349f), new(.0541f, .985f), new(.1325f, .985f), new(.2369f, .985f)]),
        // leaves: of the square 99%, 75% and 91%, the paint alone 62%
        [new(.325f, .52f, .7f, .985f)] = new([new(.325f, .7198f), new(.52f, .6854f), new(.52f, .985f), new(.325f, .985f)],
            [new(.325f, .7744f), new(.4473f, .6718f), new(.52f, .7977f), new(.52f, .8422f), new(.4002f, .985f), new(.325f, .985f)],
            [new(.325f, .7752f), new(.4225f, .7026f), new(.52f, .7268f), new(.325f, .985f), new(.4225f, .985f), new(.52f, .985f)]),
        // leaves: of the square 90%, 78% and 90%, the paint alone 70%
        [new(.514f, .748f, .53f, .985f)] = new([new(.5596f, .5639f), new(.748f, .554f), new(.748f, .985f), new(.4856f, .985f)],
            [new(.591f, .5561f), new(.748f, .5561f), new(.748f, .8563f), new(.64f, .985f), new(.562f, .985f), new(.4984f, .8104f)],
            [new(.514f, .6773f), new(.631f, .5297f), new(.748f, .5693f), new(.514f, .985f), new(.631f, .985f), new(.748f, .985f)]),
        // leaves: of the square 91%, 85% and 89%, the paint alone 76%
        [new(.754f, .988f, .53f, .985f)] = new([new(.983f, .5348f), new(.983f, .985f), new(.7676f, .985f), new(.75f, .5696f)],
            [new(.754f, .5701f), new(.9452f, .5364f), new(.9989f, .8411f), new(.9159f, .985f), new(.8626f, .985f), new(.754f, .9456f)],
            [new(.754f, .5736f), new(.871f, .543f), new(.983f, .6171f), new(.754f, .985f), new(.871f, .985f), new(.983f, .985f)]),
    };
}
