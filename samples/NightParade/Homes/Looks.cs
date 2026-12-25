using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>What houses are made of, and what years of weather, smoke and hands have done to it.</summary>
internal static class Looks
{
    private static Vector4 Tint(int color, float own = 1) => new(Matter.Hex(color), own);

    // Outside: silver from the sun, green where water stays.
    public static readonly Look Cedar = new("cedar", new Wear(.45f, .55f, .10f) { Uneven = .9f }), Damp = new("cedar", new Wear(.7f, .4f, .42f) { Uneven = .9f, Tint = new(.72f, .68f, .62f, 1) });
    public static readonly Look Clay = new("clay", new Wear(.35f, .3f) { Uneven = .9f }), Lime = new("lime", new Wear(.45f, .2f, .04f) { Uneven = .6f });
    public static readonly Look Thatch = new("thatch", new Wear(.22f, .1f, .36f) { Uneven = .9f, Relief = 1.3f, Tint = new(1.30f, 1.14f, .92f, 1) }), Ends = new("reedends", new Wear(.35f, .1f, .08f) { Uneven = .8f }), Reed = new("thatch", new Wear(.5f, 0) { Tint = new(.30f, .22f, .15f, 1) });
    public static readonly Look Straw = new("straw", new Wear(.3f, 0) { Uneven = .5f, Both = true, Tint = new(.72f, .66f, .56f, .85f) }), Grey = new("straw", new Wear(.3f, 0) { Uneven = .4f, Tint = new(.44f, .42f, .40f, .55f) }), Rope = new("rope", new Wear(.4f, 0) { Tint = new(.62f, .56f, .48f, 1) }), Mat = new("mat", new Wear(.35f, 0) { Tint = new(.80f, .66f, .52f, .7f) });
    public static readonly Look Bamboo = new("bamboo", new Wear(.35f, .2f, .06f) { Tint = new(.68f, .66f, .60f, .75f) }), Green = new("bamboo", new Wear(.1f, 0) { Tint = new(.42f, .62f, .20f, .4f) }), Cane = new("bamboo", new Wear(.3f, .2f) { Tint = new(.34f, .24f, .16f, 1) });
    public static readonly Look Field = new("fieldstone", new Wear(.4f, .4f, .42f), 1, true), Granite = new("granite", new Wear(.35f, .5f, .34f), 1, true), Loam = new("loam", new Wear(.2f, 0), 1, true), Pebble = new("fieldstone", new Wear(.5f, .2f, .16f, .35f), .5f, true);

    // Inside: black from smoke, bright where hands and feet go.
    public static readonly Look Smoked = new("smoked", new Wear(.2f, .55f) { Tint = new(1.9f, 1.75f, 1.6f, 1) }), Floor = new("floor", new Wear(.2f, .6f)), Hinoki = new("hinoki", new Wear(.3f, .4f) { Tint = new(.72f, .60f, .48f, 1) }), Clean = new("hinoki", new Wear(.15f, .3f));
    public static readonly Look Sooty = new("clay", new Wear(.45f, .2f) { Uneven = 1, Tint = new(.62f, .56f, .50f, 1) }), Tatami = new("tatami", new Wear(.12f, 0) { Uneven = .35f }), Ash = new("ash", new Wear(0, 0) { Tint = new(.42f, .40f, .38f, 1) }), Doma = new("loam", new Wear(.15f, 0) { Uneven = .6f });
    public static readonly Look Paper = new("washi", new Wear(.10f, 0) { Uneven = .3f, Thin = new(.46f, .42f, .34f), Both = true }), Sheet = new("washi", new Wear(.05f, 0) { Uneven = .2f, Both = true });
    public static readonly Look Iron = new("castiron", new Wear(.2f, .35f)), Steel = new("steel", new Wear(.5f, .8f) { Tint = new(.8f, .78f, .75f, 1) }), Red = new("lacquer", new Wear(.1f, .5f) { Tint = Tint(0x8c1e14) }), Black = new("lacquer", new Wear(.1f, .5f) { Tint = Tint(0x17110d) });
    public static readonly Look Jar = new("stoneware", new Wear(.3f, .2f)), Bowl = new("glaze", new Wear(.1f, .1f)), Celadon = new("glaze", new Wear(.1f, .1f) { Tint = new(.55f, .68f, .56f, .8f) });
    public static readonly Look Hemp = new("canvas", new Wear(.2f, 0) { Both = true }), Indigo = new("canvas", new Wear(.05f, .4f) { Tint = new(.10f, .16f, .34f, .3f), Both = true });
    public static readonly Look Pillar = new("floor", new Wear(.05f, .7f) { Uneven = .6f, Tint = new(.80f, .68f, .58f, 1) }), Stove = new("clay", new Wear(.3f, .3f) { Uneven = .8f, Tint = new(.80f, .70f, .60f, 1) }), Mill = new("granite", new Wear(.25f, .5f)), Basin = new("granite", new Wear(.35f, .5f, .5f)), Flour = new("ash", new Wear(0, 0) { Tint = new(1.5f, 1.45f, 1.3f, .2f) });
    public static readonly Look Fruit = new("lacquer", new Wear(0, 0) { Uneven = .2f, Relief = .5f }), Brocade = new("canvas", new Wear(.15f, 0) { Tint = new(.10f, .115f, .085f, .3f) }), Brush = new("washi", new Wear(0, 0) { Uneven = 0, Both = true, Tint = new(.030f, .027f, .026f, 0) }), Border = new("canvas", new Wear(.1f, .3f) { Tint = new(.035f, .04f, .05f, .2f) }), Quilt = new("canvas", new Wear(.1f, 0) { Both = true, Tint = new(.075f, .115f, .24f, .3f) });
    public static readonly Look Glow = new("washi", new Wear(.05f, 0) { Both = true, Thin = new(.9f, .82f, .66f) }), Coal = new("castiron", new Wear(0, 0) { Tint = new(.5f, .48f, .46f, 0) });
    // The bridal litter: lacquer that was red again and again, brass, silk.
    public static readonly Look Bar = new("lacquer", new Wear(.25f, .75f) { Uneven = .7f, Tint = Tint(0x9a2015) }), Under = new("lacquer", new Wear(.5f, .2f) { Tint = Tint(0x241008) }), Rubbed = new("hinoki", new Wear(.35f, .2f)), RoofBlack = new("lacquer", new Wear(.4f, .6f) { Uneven = .6f, Tint = Tint(0x1b1511) }), Pole = new("floor", new Wear(.1f, .6f) { Tint = new(.62f, .50f, .42f, 1) }), Brass = new("brass", new Wear(.35f, .6f)), Leaf = new("brass", new Wear(.3f, .3f) { Uneven = .8f, Tint = new(.85f, .72f, .48f, 1) });
    public static readonly Look Silk = new("canvas", new Wear(.12f, .1f) { Both = true, Uneven = .4f, Tint = new(.40f, .035f, .045f, .35f), Thin = new(.30f, .02f, .02f) }), GoldCord = new("rope", new Wear(.15f, 0) { Tint = new(1.0f, .66f, .22f, .5f) }), Thread = new("canvas", new Wear(0, 0) { Tint = new(.42f, .03f, .03f, .2f) }), Flower = new("washi", new Wear(.2f, 0) { Both = true, Tint = new(.62f, .50f, .42f, .4f) }), LampPaper = new("washi", new Wear(.15f, 0) { Uneven = .4f, Both = true, Thin = new(.045f, .030f, .016f) }), Cake = new("ash", new Wear(0, 0) { Uneven = .1f, Relief = .15f, Tint = new(2.0f, 1.9f, 1.75f, .1f) });
    // Towns.
    public static readonly Look Shingle = new("cedar", new Wear(.45f, .1f, .22f) { Uneven = .9f, Relief = 1.2f }), Pane = new("washi", new Wear(.15f, 0) { Uneven = .4f }), Sootboard = new("smoked", new Wear(.35f, .35f, .06f) { Uneven = .8f, Tint = new(1.5f, 1.35f, 1.2f, 1) }), Plum = new("canvas", new Wear(.2f, .3f) { Both = true, Tint = new(.23f, .085f, .13f, .35f) }), Persimmon = new("canvas", new Wear(.2f, .2f) { Both = true, Tint = new(.62f, .17f, .035f, .35f) }), Lit = new("ash", default) { Plain = new(new(.05f, .03f, .015f, 1), 0, 1, new(1.25f, .56f, .17f)) };
    public static readonly Look Ember = new("ash", default) { Plain = new(new(.08f, .02f, .01f, 1), 0, 1, new(3.4f, .38f, .04f)) }, Water = new("ash", default) { Plain = new(new(.015f, .018f, .016f, 1), 0, .05f) }, Dark = new("ash", default) { Plain = new(new(.012f, .009f, .007f, 1), 0, 1) };
}
