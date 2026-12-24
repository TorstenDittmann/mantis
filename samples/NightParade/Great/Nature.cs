namespace MantisProject.Great;

/// <summary>
/// What the beast is. All of them look alike in the dark. Each leaves other signs, fights in another way and wants
/// something else, so the name has to be worked out before the last fight.
/// </summary>
internal sealed record Nature(string Name, string Called, string Book, string Weak)
{
    /// <summary>It laughs when it has hurt somebody, and its lip covers its eyes.</summary>
    public bool Laughs { get; init; }
    /// <summary>It hears a cut before it is made.</summary>
    public bool Hears { get; init; }
    /// <summary>Blades slide off it, unless a dog holds it.</summary>
    public bool FearsDog { get; init; }
    public string[] Taunts { get; init; } = [];
    /// <summary>The four signs on its trail that no other beast leaves.</summary>
    public string[] Signs { get; init; } = [];
    public string Voice { get; init; } = "";
    /// <summary>What the women in the den say while it kneels.</summary>
    public string Plea { get; init; } = "";
    public string Grievance { get; init; } = "";
    public string Settled { get; init; } = "";

    public static readonly Nature[] All =
    [
        new("Hihi", "the laughing one", "An old baboon, strong as ten men. The sight of a person makes it laugh, and then its upper lip folds up over its eyes.", "While it laughs, it is blind.")
        {
            Laughs = true,
            Signs =
            [
                "A straw doll on a branch, with a face of charcoal. Something sat in front of it for hours.",
                "Teeth marks in the bark, higher than your head, and spit above them. The lip that did this reaches the brow.",
                "Prints in a ring round a scarecrow's hat. It danced here.",
                "A theatre mask, licked clean. The mouth is laughing."
            ],
            Voice = "Somewhere ahead somebody laughs, much too long.",
            Plea = "“It never hurt us,” says the oldest bride. “It wanted somebody to laugh with.”",
            Grievance = "It wants one night a year when the village dances and nobody throws stones.",
            Settled = "The village grumbles, and then hangs up lanterns. One night a year."
        },
        new("Satori", "the one who hears thoughts", "It says what you are about to do, before you do it. No plan can touch it. A thing that nobody meant can.", "Answer its blow without thinking. Or let the dog decide.")
        {
            Hears = true, Taunts = ["“Now you cut.”", "“From the left, you think.”", "“You hope I did not hear that.”", "“No. Not there either.”", "“You are thinking of the dog.”"],
            Signs =
            [
                "Five snares in a row, set by a trapper. The prints step neatly around every one.",
                "It stood here and waited. Its toes point at the spot where you are standing now.",
                "A trapper's pit with fresh leaves on it. It walked up to the edge, and round.",
                "A fallen pine cone, trampled to dust, and hair on it. This one hit it. Nobody threw it."
            ],
            Voice = "“You will look to the left now,” says somebody between the trees.",
            Plea = "“It hears the whole valley think,” says the oldest bride. “It was the first that ever knew what we wanted.”",
            Grievance = "It wants a place so high that no thought reaches it, and your word that nobody follows.",
            Settled = "You lead it above the last trees. For the first time in a hundred years it hears nothing."
        },
        new("Sarugami", "the monkey god", "A village that wants a harvest owes it a bride each autumn. It fears nothing, and asks at every door whether the dog is home.", "Blades slide off it, unless a dog has it by the leg.")
        {
            FearsDog = true,
            Signs =
            [
                "A piece of holy rope and trampled offering rice. It was given this. It did not steal it.",
                "The village buried a dog here. Every print of the beast keeps ten steps away from the stone.",
                "Seven bridal combs in a row on a root, one for each autumn.",
                "Your dog's bark has scared something here: the prints jump three metres to the side."
            ],
            Voice = "“Is the dog here tonight?” asks something in the dark. It does not ask you.",
            Plea = "“The village made the bargain,” says the oldest bride. “A girl for a harvest. It only kept its side.”",
            Grievance = "It wants the bargain ended by those who made it, aloud, in front of its shrine.",
            Settled = "The headman says the words. He does not look at the seven women while he does."
        },
        new("Shojo", "the red drinker", "It comes from the sea for sake, and dances. It harms nobody who pours.", "Pour.")
    ];

    /// <summary>The last of the names is never the right one here: no drinker passes a full jar.</summary>
    public const int Real = 3;
}

/// <summary>Something that the beast left behind.</summary>
internal sealed class Sign(System.Numerics.Vector3 at, string look, string text, bool telling)
{
    public System.Numerics.Vector3 At = at;
    public string Look = look, Text = text;
    /// <summary>Whether it says something about what the beast is.</summary>
    public bool Telling = telling;
    public bool Read;
    /// <summary>The dog finds it. Where the scent ends, only eyes help.</summary>
    public bool Scent = true;
}
