using System.Numerics;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What somebody feels while they say a sentence.</summary>
internal enum Feeling { None, Fond, Laughs, Grieves, Fears, Angry, Proud, Doubts, Shut }

/// <summary>
/// Eight feelings, each one strong shape of brows and mouth that one reads from two metres. Which one it is comes from the words: every sentence is looked up by a piece of itself, and a sentence that is not here is only said.
/// They use only the shapes that the simpler heads have as well, so that a face does not change when one steps back.
/// </summary>
internal static class Feelings
{
    private static readonly (Feeling Is, string[] When)[] All =
    [
        // Somebody thinks of somebody, and it is good.
        (Feeling.Fond, ["when we were seventeen", "I will be the one who hangs up", "Eat something", "I had missed that", "It is still hot", "I made it for a friend", "You have cold hands", "It wanted somebody to laugh with", "I would miss them", "It was the first that ever knew", "she has underlined it", "My aunt has sent me a pear", "I have put some out", "I shall wait with you", "I hope they fit", "One grows out of them",
            "And you were this high", "So have you", "I bowed too", "There is room by the fire", "Come in as long as it rains", "Then I make another one", "That is my knot", "Thank you", "One hears the water better", "We only wanted you to be warm", "I bring it soup", "We get on", "There you are", "Is it warm in there", "I keep it for her", "It waited at the bend", "lit my way home", "And the hunter came back", "You have a dog", "Somebody up there greeted me", "Now it knows your voice", "I keep the fire small", "because I carried them", "for a long life"]),
        // Short, through the nose.
        (Feeling.Laughs, ["the one with the two monks", "I laugh in my sleep", "She sleeps at her sister", "Forty-nine years of it", "You have no hair to comb", "I was a tree", "and it was shorter", "This one has seen you without", "back for the tobacco", "or am I thinner", "It is the same water", "at the funeral", "at your wedding", "The judge has to carry wood", "And it was still the fastest", "It leaks less than you do", "I hear nothing", "either", "Nobody said anything about breakfast", "Good for business",
            "I had something on my face", "I never do", "What does one talk about", "Yes, I would", "One can sell it", "By yours it has not grown", "Like somebody", "I can do it too", "With shoes", "The judge is hungry", "No whale has ever come here", "One could have carried something"]),
        // The brows go up in the middle, the eyes down.
        (Feeling.Grieves, ["They paid me with a comb", "Where does one go with a comb", "Now I lie awake", "It killed him", "It would not stop", "I made it", "Nobody has died", "The wheel stands", "Those are my son", "The soles are new", "They are new every year", "She was always up early", "It does not leave one out", "This one would be thirty-nine", "My wife left me", "She left me", "After eight winters", "The fish have gone", "It does not take long any more", "I lost it", "She does not call any more", "She was always cold", "You were always so cold", "They sang", "I sang loudest",
            "Three dead at home", "Eight of us dived", "I was the last one", "Eight bowls were not enough", "now I am eating it alone", "There was a well here", "You never told me", "It was my father", "He came home from the mill", "It is always the same spring", "The fire is out", "Every morning there is sand", "It was forty in the spring", "I ran the wrong way", "That is all it does", "It was always cold in the mornings", "They are for the bridge", "I looked like this yesterday"]),
        // Awake to the edge of the eyes, and never quite at you.
        (Feeling.Fears, ["It smelled of tea", "It had no feet", "Does it hear me", "Is it in there", "There is no hand", "I was locked out", "I knocked with my forehead", "I must have sung in my sleep", "I dream of windows", "My neck is cold", "They are looking down here", "They stand still", "Somebody stood before my door", "I held it from inside", "One is missing", "so I did not knock", "the lamp when it is alone", "before it gets dark", "I walk faster now", "It moves", "bows to my girl", "I do not want to hear what it says", "says good evening to the water", "Do not open it", "and it looked at me", "Now I cannot get out",
            "He says a number", "He asked me twice", "it came as far as the cord", "Is she cold in there", "She does not like the light", "You have to put your light out", "It does not like light", "and then grandmother goes out", "At the height of a hand", "I do not sleep since then", "I hear it when I cannot sleep", "Is it far down", "They are at my boat", "The small lights are nearer", "Make it stop", "Then who turned it", "It screamed", "Did the bells ring", "Then we run", "Are you the bride", "Then it has heard everything", "One is very small", "so that I know that it was not me"]),
        // The brows come down together and the mouth shuts.
        (Feeling.Angry, ["You killed it", "The village made the bargain", "A girl for a harvest", "Other years they paid nobody", "They have paid you", "Now they will pay somebody", "It never hurt us", "Nobody has done it", "Too many bones", "And who is to clean them", "All of you", "Bail", "Nobody lives here", "Still nobody", "Burn it or bury it", "Forty mon, they want", "Forty", "Stupid dreams", "Next year I shall say it myself", "My father has told everybody yes", "He told nobody that he knew you", "Leave it there", "Leave it as it hangs", "Not into my hand", "From the dead bowl", "That is what they always say", "Wrong", "Prison",
            "They all say that", "The hunter has eaten rice", "You are asking questions", "Then I owe you nothing", "Three weeks now", "Somebody has to", "It is never", "They do not hear me", "Ask him nothing", "A trout does not look", "They do not believe me", "Sango does not believe me", "and pretends"]),
        // The chin goes up.
        (Feeling.Proud, ["Even Mei can read it", "I am the judge", "I can count further", "I have measured it", "I have counted them", "I counted them", "I have read the whole book", "I carried tea up there", "It has grown by a thumb", "It took me nine evenings", "This one is good", "I stayed awake", "I called them quite loudly", "I have practice", "I shall carry by night", "We carry it as far as the stone", "I ground the flour for the lord", "It made good firewood", "I see to that", "I polish it every day", "I have oiled the poles", "I have nailed it shut", "I had to tell him how one does it", "There were five", "longer than the road has",
            "It helps", "I counted the fox gates", "It has never been so hot", "The eighth one is finished", "It is dead", "I heard it with my own ears", "She showed me how", "I knew two of them", "Page one", "I am never cold", "I know that dog"]),
        // One brow up and one down, and a look aside.
        (Feeling.Doubts, ["That is not what I saw", "Does it bite", "What does it taste of", "Who makes the tea now", "Who held it from outside", "May I see the paper", "Where was that", "Who was it", "Is it dead", "Is it asleep", "Is it over", "Is it quiet", "Is that why I know", "How small", "What was in the den", "a small one", "Small ones", "Does one hear them from here", "Who lived here before", "How many were there", "How many did you count", "Was it you", "Then it was him", "Then it was the straw", "What does the straw say", "Is it always this hot", "But that is", "Nobody can tell me why", "Nobody reads it the other way round", "So you want to ask something", "Perhaps it rains", "Perhaps I should have asked",
            "Where do you go", "What", "You smell of lamp oil", "what year it is", "Do not tell the others", "Then you are not one", "It was never this clean", "In a coin", "and that he did not want to stay", "Then she has read the star", "And now tell me", "I do not know what it says", "She writes that they still sing"]),
        // They know more, and one sees that they will not say it.
        (Feeling.Shut, ["Eight", "Six", "Two", "Twice", "Sixty mon", "I ask you nothing either", "It said dead", "The price stays the same", "Ask me about fish", "Father says it was nobody", "I did not ask who", "It is quiet", "Quiet", "Dead, it said", "I count the bags", "It is polite", "They never say it", "It was a quiet night", "A quiet night", "At my age one notices that", "I forgot to shut the door", "No questions", "and no questions", "There is not", "You do not have to know", "I know nothing today", "It is the draught", "That is the draught", "It comes through there", "Everybody meant well", "Nobody says anything to him", "I cannot, I still owe them", "She does not write", "It stands in the book", "She says that I have ruined it",
            "there are no children here", "We have bells against that", "I would like it better", "It rained that night", "Nobody heard a thing", "It did not rain", "I slept", "I asked", "I got no answer", "It counts", "Then let it lie", "I had only thought it", "One does not ask at a fire", "Upstairs is let", "Mind the heap", "Good", "I know what I look like", "Not now", "His father promised things"])
    ];
    /// <summary>What belongs to this sentence. The longest piece of it that is known decides.</summary>
    public static Feeling Of(string sentence)
    {
        var best = Feeling.None; int most = 0; foreach (var (feeling, when) in All) foreach (string words in when) if (words.Length > most && Fits(sentence, words)) (best, most) = (feeling, words.Length); return best;
        // A single short word is the whole sentence, or it would be everywhere.
        static bool Fits(string sentence, string words) => words.Length < 8 ? sentence.Equals(words, StringComparison.Ordinal) || words == "either" && sentence.EndsWith(words, StringComparison.Ordinal) : sentence.Contains(words, StringComparison.Ordinal);
    }

    /// <summary>
    /// Brows, mouth and lids of a feeling, where the eyes go, what the head does (to the left, up, and over to one side), what the shoulders do (turned to the left, bent forward, over to one side), and how warm the face gets:
    /// 1 is red cheeks, -1 a face without blood. Side is 1 or -1, so that not everybody looks away to the same one. No two of them share the way of the head, since that is what one sees first.
    /// </summary>
    public static ((string Shape, float Much)[] Face, Vector2 Eyes, Vector3 Head, Vector3 Body, float Warm) Shape(Feeling feeling, float side)
    {
        string near = side > 0 ? "Left" : "Right", far = side > 0 ? "Right" : "Left"; return feeling switch
        {
            // The head lies over to one side, the eyes are half shut and smile.
            Feeling.Fond => ([("mouthSmileLeft", .62f), ("mouthSmileRight", .58f), ("cheekSquintLeft", .60f), ("cheekSquintRight", .60f), ("browInnerUp", .60f), ("eyeBlinkLeft", .34f), ("eyeBlinkRight", .34f)], default, new(.05f * side, -.05f, .30f * side), new(.05f * side, .03f, .07f * side), .55f),
            // Thrown back, with eyes that are nearly gone.
            Feeling.Laughs => ([("mouthSmileLeft", 1), ("mouthSmileRight", 1), ("cheekSquintLeft", .90f), ("cheekSquintRight", .90f), ("browOuterUpLeft", .60f), ("browOuterUpRight", .60f), ("eyeBlinkLeft", .62f), ("eyeBlinkRight", .62f), ("jawOpen", .10f)], default, new(.06f * side, .20f, .10f * side), new(0, -.09f, .03f * side), .90f),
            // Everything sinks.
            Feeling.Grieves => ([("browInnerUp", 1), ("mouthFrownLeft", .75f), ("mouthFrownRight", .75f), ("eyeBlinkLeft", .40f), ("eyeBlinkRight", .40f)], new(.06f * side, -.40f), new(.10f * side, -.34f, .10f * side), new(0, .16f, .03f * side), -.45f),
            // Away from you, and the eyes stay at the edge.
            Feeling.Fears => ([("browInnerUp", 1), ("browOuterUpLeft", .70f), ("browOuterUpRight", .70f), ("eyeWideLeft", 1), ("eyeWideRight", 1), ("mouthFrownLeft", .45f), ("mouthFrownRight", .45f), ("mouthStretchLeft", .55f), ("mouthStretchRight", .55f), ("jawOpen", .12f)], new(.50f * side, .04f), new(-.22f * side, .03f, -.05f * side), new(-.12f * side, -.12f, 0), -1),
            // Down like a bull.
            Feeling.Angry => ([("browDownLeft", 1), ("browDownRight", 1), ("mouthPressLeft", .60f), ("mouthPressRight", .60f), ("mouthFrownLeft", .50f), ("mouthFrownRight", .50f), ("eyeSquintLeft", .70f), ("eyeSquintRight", .70f), ("eyeBlinkLeft", .12f), ("eyeBlinkRight", .12f), ("noseSneerLeft", .55f), ("noseSneerRight", .55f)], new(0, .10f), new(0, -.24f, 0), new(0, .11f, 0), 1),
            // The chin up, and down the nose at whoever stands there.
            Feeling.Proud => ([("browOuterUpLeft", .85f), ("browOuterUpRight", .85f), ("mouthSmile" + near, .55f), ("mouthPressLeft", .45f), ("mouthPressRight", .45f), ("eyeBlinkLeft", .38f), ("eyeBlinkRight", .38f)], new(0, -.12f), new(.08f * side, .36f, 0), new(.07f * side, -.12f, 0), .25f),
            // One brow up, one down, and the head to the side of the low one.
            Feeling.Doubts => ([("browOuterUp" + near, 1), ("browInnerUp", .20f), ("browDown" + far, 1), ("mouthFrown" + far, .60f), ("mouthPress" + near, .50f), ("eyeSquint" + far, .80f), ("eyeBlink" + far, .30f)], new(.10f * side, .05f), new(.20f * side, .02f, -.27f * side), new(.10f * side, -.03f, -.05f * side), 0),
            // The face goes to the wall.
            Feeling.Shut => ([("mouthPressLeft", 1), ("mouthPressRight", 1), ("mouthFrownLeft", .35f), ("mouthFrownRight", .35f), ("browDownLeft", .45f), ("browDownRight", .45f), ("eyeBlinkLeft", .36f), ("eyeBlinkRight", .36f)], new(.55f * side, -.22f), new(.42f * side, -.10f, 0), new(.16f * side, .04f, 0), -.25f),
            _ => ([], default, default, default, 0)
        };
    }
    /// <summary>How much further than its own measure a shape goes with a feeling. A lid that is shut cannot be shut more.</summary>
    public static float Strong(string shape) => shape.StartsWith("eyeB", StringComparison.Ordinal) || shape == "jawOpen" ? 1 : shape.StartsWith("eye", StringComparison.Ordinal) ? 1.7f : shape.StartsWith("mouth", StringComparison.Ordinal) ? 2.5f : shape.StartsWith("brow", StringComparison.Ordinal) ? 3.2f : 1.8f;
    /// <summary>A short laugh after the words: three small pushes of breath, each weaker than the one before.</summary>
    public static float Chuckle(float since) => since is < 0 or > .95f ? 0 : Pow(MathF.Max(0, Sin(since * Tau * 3.4f)), 1.5f) * (1 - since);
}
