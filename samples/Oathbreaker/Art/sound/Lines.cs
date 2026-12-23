/// <summary>The spoken lines of Story/Script.cs, as sounds. A line keeps the id that it has there.</summary>
static class Lines
{
    // The seconds are the time the line stays on screen: seventy ticks and four for every letter.
    public static readonly (string Id, string Who, double Seconds, string Sounds)[] All =
    [
        ("castle-1", "radu", 2.3, "AY1 N OW1 DH AE1 T S T EH1 P"),
        ("castle-2", "radu", 5.2, "K AH1 M AH1 P . DH AX T EY1 B AX L IH Z L EY1 D . IH T HH AE Z B IH N L EY1 D S IH N S Y UW L EH1 F T"),
        ("road-1", "radu", 6.6, "F AO R G IH1 V DH AX V IH1 L AX JH ER Z . AY AE1 S K T DH EH M F AO R AX L IH1 T AX L , AE N D DH EY W ER T UW1 P AX L AY1 T T UW S T AA1 P"),
        ("bridge-1", "radu", 6.4, "M AY1 N D DH AX B R IH1 JH . W IY B R OW1 K IH T AW R S EH1 L V Z , T UW K HH IY1 P DH EH M AW1 T . IH T K HH EH1 P T AH1 S IH1 N"),
        ("gate-1", "radu", 4.6, "F AO R G IH1 V DH AX G EY1 T . IH T IH Z OW1 L D , AE N D IH T HH AE Z M IH1 S T Y UW1"),
        ("ilie-1", "ilie", 2.8, "HH AO1 L T . AE N D G IH1 V DH AX W ER1 D"),
        ("ilie-2", "ilie", 4.3, "DH AX W ER1 D W AA Z F IY1 D EH M . Y UW W AO1 R IH T AA N Y AO R B R AW1"),
        ("ilie-3", "ilie", 3.0, "DH EH1 N AY M AH1 S T K IY1 P DH AX G EY1 T"),
        ("ilie-parry", "ilie", 3.3, "Y UW K EH1 P T ' Y AO R R IH1 S T ' L UW1 S . G UH1 D"),
        ("ilie-4", "ilie", 2.4, "IH1 Z DH AX W AA1 CH OW1 V ER"),
        ("ilie-5", "knight", 3.3, "IH T IH Z OW1 V ER , IH1 L IY EH . S T AE1 N D D AW1 N"),
        ("ilie-6", "ilie", 3.7, "DH EH1 N S AH1 M W AH N EH1 L S K AE1 N HH OW1 L D DH AX D AO1 R"),
        ("ward-1", "radu", 5.3, "HH IY AE1 S K T F AO R Y UW1 EH1 V R IY IY1 V N IH NG . AY T OW1 L D HH IH M Y UW W ER OW1 N L IY L EY1 T"),
        ("walls-1", "radu", 6.8, "DH EY K EY1 M AH1 P DH AE T W AO1 L W AH1 N S , F AO1 R T IY IH N AX N AY1 T . AY R IY M EH1 M B ER DH EH R F EY1 S IX Z , B EH1 T ER DH AX N M AY OW1 N"),
        ("matei-1", "matei", 5.5, "Y UW HH AE V K AH1 M AE T N OW1 AW1 ER AE T AO1 L , B R AH1 DH ER . W IY R AE1 N AW1 T AH V DH EH M"),
        ("matei-2", "matei", 5.2, "R IH1 NG IH T F AO R M IY1 . W AH1 N S . AY N EH1 V ER K UH1 D HH IY1 R IH T F R AH M IH N S AY1 D"),
        ("bell-1", "radu", 4.4, "DH AX B EH1 L . AY HH AE D F AO R G AA1 T AX N IH T W AA Z S OW1 L OW1"),
        ("crypt-1", "radu", 5.7, "S AO1 F T L IY , DH EH1 R . DH EY HH AE V N AA T S L EH1 P T S OW W EH1 L , S IH N S DH AX W EH1 L Z F R OW1 Z"),
        ("crypt-2", "radu", 5.3, "Y UW W OW1 K DH EH M . N AW1 Y UW M AH S T B IY DH AX W AH1 N T UW P UH1 T DH EH M B AE1 K"),
        ("toma-1", "toma", 6.0, "W IY S T IH1 L S EY1 DH AX AO1 F IH S HH IY1 R . N OW1 B AA D IY AE1 N S ER Z . W IY AA R V EH1 R IY P EY1 SH AX N T M EH1 N"),
        ("toma-2", "toma", 3.7, "AA M EH1 N . HH AW SH AO1 R T IH T IH1 Z , AE F T ER AO1 L"),
        ("doors-1", "radu", 1.9, "L EH1 T HH IH M IH1 N"),
        ("hall-1", "radu", 4.1, "AY HH EH1 L D DH IH S P AE1 S , AX G EH N S T F AO1 R T IY TH AW1 Z AX N D ' M EH1 N"),
        ("hall-2", "radu", 6.0, "AY HH EH1 L D IH T AX G EH N S T ' HH AH1 NG G ER . AY HH EH1 L D IH T AX G EH N S T G AA1 D , HH UW W AO1 N T AX D IH T B AE1 K"),
        ("hall-3", "radu", 4.8, "EH1 V R IY TH IH NG AY S W AO1 R , AY K EH1 P T . Y UW1 S W AO1 R IH T B IY S AY1 D M IY"),
        ("hall-4", "radu", 3.5, "K AH1 M , DH EH1 N . K IY1 P Y AO R L AE1 S T W ER1 D"),
        ("duel-1", "radu", 4.1, "Y AO R G AA1 R D . Y UW D R AA1 P IH T W EH N Y UW AA R S AA1 R IY"),
        ("duel-2", "radu", 1.6, "AX G EH1 N"),
        ("pillars-1", "radu", 2.8, "Y UW HH AY1 D B IX HH AY N D M AY HH AW1 S"),
        ("pillars-2", "radu", 3.5, "V EH1 R IY W EH1 L . IH T IH Z OW1 N L IY AX HH AW1 S"),
        ("dawn-1", "radu", 2.0, "W AA1 T IH1 Z DH AE1 T"),
        ("dawn-2", "radu", 3.3, "AY HH AE D F AO R G AA1 T AX N , IH T W AA Z G OW1 L D"),
        ("kneel-1", "radu", 5.0, "AY S W AO1 R T UW1 , Y UW N OW . T UW HH OW1 L D DH IH S P L EY1 S , AX N T IH L R IX L IY1 V D"),
        ("kneel-2", "radu", 3.4, "N OW1 W AH N EH1 V ER K EY1 M , T UW R IX L IY1 V M IY"),
        ("kneel-3", "radu", 1.9, "R IX L IY1 V M IY1"),
        ("mercy-1", "knight", 3.0, "M AY L AO1 R D . Y UW AA R R IX L IY1 V D"),
        ("sun-1", "radu", 3.6, "DH EH1 N S T EY1 AX L IH1 T AX L . W AA1 CH W IH DH M IY1"),
        ("sun-2", "radu", 4.6, "L UH1 K . IH T L AY1 Z D AW1 N B IX HH AY1 N D M IY , L AY K EH1 N IY W AH N Z"),
    ];

    /// <summary>
    /// Nobody in the castle has a full voice left. Radu whispers, and something deep rattles along in his throat. The brothers
    /// whisper from inside their helmets. The knight has not spoken since he left, and the first words come out hoarse.
    /// </summary>
    public static double[] Speak(Dice dice, string who, double seconds, string sounds)
    {
        double most = seconds * .88; int seed = dice.Pick(int.MaxValue);
        var (size, pace, low, rattle, helmet) = who switch { "radu" => (.95, 1.45, 46, .26, 0), "ilie" => (1.0, 1.36, 66, .34, .6), "matei" => (.96, 1.42, 52, .36, .6), "toma" => (1.05, 1.36, 72, .30, .6), _ => (.99, 1.4, 74, .3, .35) };
        var y = Voices.Say(new(seed), sounds, 90, 0, 1, pace, 0, size, most).Level(1); var throat = Voices.Say(new(seed), sounds, low, 1, .8, pace, .85, size, most).Level(1); y.Mix(throat.Low(2600), 0, rattle);
        return y.Behind(helmet).Level(1);
    }
}
