using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Folk;

/// <summary>A person with a home, a day, and something to say. Folk gives them bodies and minds, Tale gives them words.</summary>
internal sealed class Soul(string id, string name, string place, float x, float z, Func<ProjectGame, string> says)
{
    public string Id => id;
    public string Name => name;
    public Vector3 Feet, Before, Ahead = new(0, 0, 1);
    /// <summary>Where it is at an hour of the day. By default outside by day and gone from six in the evening.</summary>
    public Func<float, Vector3?> Where { get; init; } = hour => hour is > 5.5f and < 20 ? Isle.Of(place).Plan.On(x, 0, z) : null;
    /// <summary>Where it is because of what has happened. It goes before <see cref="Where"/>.</summary>
    public Func<ProjectGame, Vector3?>? Stands { get; init; }
    /// <summary>What the hands do while nobody comes near, and whether one kneels for it.</summary>
    public Func<ProjectGame, (Folk.Work Does, bool Sits)>? Busy { get; init; }
    public bool Here { get; private set; }
    private int _met, _goes;
    public string Says(ProjectGame w) => Tale.After.Says(w, id) ?? Tale.Heard.Says(w, id) ?? Tale.Omens.Says(w, id) ?? says(w);

    public void Tick(ProjectGame w)
    {
        Before = Feet;
        var goal = Tale.Quiet.Out(w, id) ?? Dusk.Seat(w, id) ?? Answers.Plays(w, this) ?? (Dusk.Early(w, id) ? null : Stands != null ? Stands(w) : Where(w.Hour));
        // Whoever has a name in this town sits at the wake as long as it lasts.
        if (Yokai.MillHouse.Hides(w, id) || Hounds.Grave.Out(w, id) || Hounds.Fort.Out(w, id) || Waded.Out(w, id) || Tale.Doors.Gone(w, id) || Tale.Again.Has(w, id) || place == "momiji" && (w.Running is Tale.Wake || Tale.Wake.Leaving(w).Count > 0) || id == "oyuki" && w.Running is Tale.Homecoming || id == "suzu" && w.Running is Tale.Basket || id is "otama" or "tadasuke" && w.Running is Yokai.Otama || id == "otama" && Homes.Kitchen.Open(w)) { Here = false; return; }
        // In the evening they walk to their door, and only then they are gone.
        if (goal is not { } to) { Here = Here && Far(Feet, w.Hunter.Feet) < 90 && Dusk.Goes(w, this, ref _goes); return; } _goes = 0;
        if (!Here || Far(Feet, w.Hunter.Feet) > 90) { Feet = Before = to; Here = true; }
        bool eats = Dusk.Seat(w, id) != null; var way = Flat((eats ? Dusk.Toward(Feet, to) : to) - Feet);
        if (eats && Far(Feet, to) < .35f) { Ahead = Turn(Ahead, Dusk.Out(id), .06f); return; }
        if (Length(way) > .3f) { Ahead = Turn(Ahead, Unit(way), .1f); Feet = Ground.Walk(Feet, Scale(Ahead, 1.2f / 60), .3f); }
        else if (Far(Feet, w.Hunter.Feet) is var far && !Chores.May(w, id)) { if (far < 6) Ahead = Turn(Ahead, Unit(Flat(w.Hunter.Feet - Feet)), .05f); }
        else
        {
            // They turn to whoever comes, wait for a word, and after some seconds turn half away again to what they were at.
            if (far > Chores.Near * 1.5f || w.VoiceTicks > 0 && far < Chores.Near) _met = 0; if (far > Chores.Near) return; _met++; var to_ = Unit(Flat(w.Hunter.Feet - Feet)); if (_met > Chores.Waits * 60) { float s = id.Length % 2 == 0 ? .8134f : -.8134f; to_ = new(to_.X * .5817f + to_.Z * s, 0, to_.Z * .5817f - to_.X * s); } Ahead = Turn(Ahead, to_, .05f);
        }
    }

    /// <summary>Everybody on the island who has a name.</summary>
    public static Soul[] All() =>
    [
        new("oyuki", "Oyuki", "momiji", 3, 6, w => w.Fact("oyuki.home") switch
        {
            "suma" => "“She made it for me when we were seventeen,” says Oyuki. “She says that I have ruined it.”",
            "headman" => "“I have read the whole book,” says Oyuki. “It is mostly rice.”",
            _ => w.Fact("hunt.ape") switch { "killed" => "“You killed it. Some of us slept better up there than here.”", "bound" => "“Is it in there? In the paper? Does it hear me?”", "settled" => "“One night a year, you promised it. I will be the one who hangs up the lanterns.”", _ => "“They paid me with a comb.”" }
        }) { Stands = w => w.Hour is < 6 or > 19.5f || Tale.Bride.Waits(w) || Travellers.Away(w, "oyuki") ? null : w.Fact("oyuki.home") switch { "suma" => Tale.Wake.On(1.2f, -3.6f), "headman" => Tale.Wake.On(37.4f, .4f), "den" => null, _ => Tale.Wake.On(12, -1.2f) } },
        new("suma", "Granny Suma", "momiji", 0, 0, w => Tale.Bride.Waits(w) && w.Fact("ape.terms") != "" ? "She looks at your hair for a while. Then she puts the comb back." : Tale.Bride.Waits(w) && w.Fact("met.suma") != "" ? "“Eight,” says Granny Suma, and closes the drawer." : w.Fact("oyuki.home") == "suma" && Travellers.Away(w, "oyuki") ? Travellers.Words.Of("suma.missed") : w.Fact("oyuki.home") == "suma" ? "“She talks all night,” says Granny Suma. “Forty-nine years of it.”" : w.Fact("met.suma") == "" ? "“You have no hair to comb,” she says. “So you want to ask something.”" : "She puts a comb back into its drawer and waits until you look somewhere else.") { Stands = w => w.Hour is > 7 and < 18 && w.Running is not Tale.Homecoming ? Tale.Town.Suma : null },
        new("otama", "Otama", "momiji", 0, 0, w => Tale.Bride.Waits(w) && w.Fact("otama") is "" or "asked" ? w.Fact("ape.terms") != "" ? "“Eat something first,” says Otama. “It is a long night to sit still.”" : "“Forty mon for tonight, it says on the board,” says Otama. “Other years they paid nobody.”" : w.Fact("otama") == "asked" ? ((int)(w.Hour * 4) % 3) switch { 0 => "“No salt,” she says. “You do not like it.”", 1 => "“My neck is cold in the morning,” she says. “Nobody can tell me why, and everybody tells me everything.”", _ => "“I dream of windows,” she says. “Stupid dreams. Everybody is asleep.”" } : w.Fact("otama") == "told" ? "“I slept,” says Otama. “I know nothing today. What does one talk about?”" : w.Fact("otama") == "quiet" && w.Fact("hunt.mill") is "" or "asked" or "signs" ? "“The miller talks in his sleep,” says Otama. “He says a number.”" : w.Fact("mill.terms") == "" ? "“Eat first,” she says. “Then read the board. Nobody reads it the other way round twice.”" : w.Fact("hunt.mill") is "" or "asked" or "signs" ? "“He used to bring two children to the market,” she says. “Ask him nothing.”" : "“You owe me nothing yet,” she says. “I keep an eye on it.”") { Stands = w => w.Hour is > 5.5f and < 22 && w.Fact("otama") != "named" ? Tale.Town.Tea : null },
        new("tadasuke", "The headman", "momiji", 0, 0, w => Tale.Tablet.Says(w, "tadasuke") is { } tablet ? tablet : Yokai.PaperEyes.Says(w) is { } let ? let : Tale.Bride.Waits(w) ? w.Fact("ape.terms") != "" ? "“You are not what it expects,” says the headman. “Wear the hood.”" : "“My daughter rides tonight,” says the headman. “It is an honour. It was one every time.”" : w.Fact("oyuki.home") == "headman" ? "“She corrects my sums,” says the headman. “She is right, too.”" : w.Fact("wake.pay") switch { "eighth" => "He looks at you as one looks at a dog that has understood a word.", "kept" => "“It stands in the book,” says the headman. “Everything stands in the book.”", _ => "“If you need anything,” says the headman, and does not say from whom." }) { Stands = w => w.Hour is > 8 and < 18 && w.Running is not Tale.Homecoming ? Tale.Town.Head : null },
        new("chiyo", "Chiyo", "momiji", 0, 0, w => Tale.Tablet.Says(w, "chiyo") is { } tablet ? tablet : Tale.Bride.Waits(w) ? w.Fact("ape.terms") != "" ? "“Then sit on the left side,” says Chiyo. “On the right there is a nail.”" : "“It is me this year,” says Chiyo. “They have already washed my hair.”" : w.Fact("wake.told") switch { "killed" => "“I sleep now,” says Chiyo. “I did not know that one can sleep so long.”", "bound" => "“Do not open it here,” says Chiyo.", "settled" => "“I go up to the edge of the wood in the evening,” says Chiyo. “It is polite.”", _ => "“You never told me,” says Chiyo." }) { Stands = w => Tale.Bride.Waits(w) ? w.Hour is > 5.5f and < 20 ? Tale.Bride.Beside : null : w.Hour is > 8 and < 19 && w.Fact("hunt.wake") == "none" ? Tale.Wake.On(22, 1.8f) : Tale.WoodsEdge.Goes(w) ? Tale.WoodsEdge.Beside : null },
        new("kichi", "Kichi", "momiji", 0, 0, w => !Tale.Bride.Waits(w) && Tale.Count.Morning(w) is { } strokes ? strokes : Tale.Bride.Waits(w) && w.Fact("ape.terms") != "" ? "“Are you the bride now?” asks Kichi." : Tale.Bride.Waits(w) && w.Fact("met.kichi") != "" ? "“Chiyo gets to ride in the litter,” says Kichi. “I never do.”" : w.Fact("otama") == "asked" ? "“It had no feet,” says Kichi. “It smelled of tea.”" : w.Fact("otama") == "named" ? "“Who makes the tea now?” asks Kichi." : w.Fact("astray.fort") != "" && (int)w.Hour % 2 == 0 ? "“The court is closed today,” says Kichi. “The judge has to carry wood.”" : w.Fact("wake.rice") != "" ? "“You ate the rice,” Kichi whispers. “From the dead bowl! What does it taste of?”" : "“Does it bite?” asks Kichi, and has his hand in its fur already.") { Stands = w => w.Hour is > 7 and < 18.5f ? Tale.Wake.On(8.6f, -1.6f) : null },
        new("jinbei", "Jinbei", "momiji", 0, 0, w => Tale.Bride.Waits(w) ? w.Fact("ape.terms") != "" ? "“You are heavier than she is,” says Jinbei. “One will hear it in the poles.”" : w.Fact("met.jinbei") != "" ? "“One year it rained,” says Jinbei. “That year we did not have to run.”" : "“We carry it as far as the stone,” says Jinbei. “Then we run. My father ran too.”" : "“We were four,” says Jinbei. “If I had been alone, I would not have run.” He thinks about it. “Yes, I would.”") { Stands = w => w.Hour is > 9 and < 20 ? Tale.Wake.On(5, 2.4f) : null },
        new("genzo", "Genzo the smith", "momiji", 0, 0, w => Tale.Bride.Waits(w) && w.Fact("ape.terms") != "" ? "“In a litter one does not swing,” says the smith. “One stabs.”" : w.Fact("ground") != "" ? "“Do not let it rust,” says the smith. “It has only just learned to talk.”" : w.Bones > 0 ? "“Bone. Good. Steel remembers what it is made of.”" : "“That blade is honest. It is also dull.”") { Stands = w => w.Hour is > 5.5f and < 20 ? Tale.Wake.On(-26.4f, -2.8f) : null },
        new("miller", "The miller", "mill", 6.2f, 3.0f, Yokai.MillersDaughter.Miller),
        new("shichi", "Shichi the tea seller", "momiji", 9, -3, Yokai.Teahouse.Seller),
        new("fuki", "Fuki", "fireflies", 0, 0, Blade.Truce.Fuki) { Stands = Blade.Truce.Mourns, Busy = w => Skies.Air.Dark(w) ? (Folk.Work.None, false) : (Folk.Work.Pastes, true) },
        new("suzu", "Suzu", "mill", 3.4f, 6.5f, Yokai.MillersDaughter.Suzu)
    ];
}
