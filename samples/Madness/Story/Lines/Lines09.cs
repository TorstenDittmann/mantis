namespace MantisProject;

/// <summary>What is said in chapter 9. First words, for Story to make better.</summary>
internal static class Lines09
{
    public static readonly Line
        Bands = new("c09.bands", "dyer", "It goes all round the room. Bands of pictures, three feet high. Bring the light."),
        Made = new("c09.made", "dyer", "They came down from the stars, and they made life on earth. For food, and for a joke or a mistake."),
        Slaves = new("c09.slaves", "danforth", "These here are not animals. They have no shape. They are what they are told to be."),
        Rose = new("c09.rose", "dyer", "Shoggoths. They learned to think, and then they learned to disobey."),
        Enemies = new("c09.enemies", "dyer", "A war. Something with tentacles came out of the sea, and something with wings out of the sky."),
        Lost = new("c09.lost", "danforth", "They won every war. And every time they are fewer."),
        Snow = new("c09.snow", "dyer", "Now it is snowing in the pictures."),
        Down = new("c09.down", "dyer", "They did not die. They went down, into a sea below the city that never freezes. They built another one there."),
        Map = new("c09.map", "danforth", "That is a plan of the streets. We are here. And there, two tunnels, down to the water."),
        Abyss = new("c09.abyss", "dyer", "Half a mile. We have light for two hours, if we use one torch at a time.");
    public static readonly Line[] Before = [Bands, Slaves, Enemies, Snow];
    public static readonly Line[] After = [Made, Rose, Lost, Down];
}
