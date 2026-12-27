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
        new("Hihi", "the laughing one", "An old baboon, strong as ten men. In every old picture it sits under a tree, and dry. The sight of a person makes it laugh, and then its upper lip folds up over its eyes.", "While it laughs, it is blind.")
        {
            Laughs = true,
            Signs =
            [
                "It sat here.",
                "Teeth marks. Spit, far above them.",
                "Round and round a hat.",
                "Licked clean. Only the laughing mouth."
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
                "Five snares. It stepped round each.",
                "Its toes point at you.",
                "A pit. It stopped at the edge.",
                "A pine cone, trampled to dust."
            ],
            Voice = "“You will look to the left now,” says somebody between the trees.",
            Plea = "“It hears the whole valley think,” says the oldest bride. “It was the first that ever knew what we wanted.”",
            Grievance = "It wants a place so high that no thought reaches it, and your word that nobody follows.",
            Settled = "You lead it above the last trees. For the first time in a hundred years it hears nothing."
        },
        new("Sarugami", "the monkey god", "A village that wants a harvest owes it a bride every seventh autumn. It fears nothing, and asks at every door whether the dog is home.", "Blades slide off it, unless a dog has it by the leg.")
        {
            FearsDog = true,
            Signs =
            [
                "Given, not stolen.",
                "A dog’s grave. It kept away.",
                "Seven bridal combs, in a row.",
                "The dog barked. It jumped aside."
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
    /// <summary>It says something in words when one looks closer. The others are only there to be seen, and <see cref="Seen"/> counts for how long somebody did.</summary>
    public bool Spoken => Text != "";
    public int Seen;
    /// <summary>Where the beast left the way for it. From there the dog does not know where to, and shows only whether one gets closer.</summary>
    public System.Numerics.Vector3? From;
    /// <summary>Whether the dog has shown the place where the way is left.</summary>
    public bool Met;
    /// <summary>Where one looks at it.</summary>
    public System.Numerics.Vector3 Face => At + new System.Numerics.Vector3(0, Look == "branch" ? 1.6f : .2f, 0);
}
