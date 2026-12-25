namespace MantisProject;

/// <summary>What the men call out by themselves, in a fight or when they are down. First words, for Story to make better. Anybody without words of his own takes those of "man".</summary>
internal static class Calls
{
    private static readonly Line[] All =
    [
        new("call.danforth.foe.0", "danforth", "There! In front of us!"), new("call.danforth.foe.1", "danforth", "It's coming, Professor!"), new("call.danforth.left.0", "danforth", "Left! On your left!"), new("call.danforth.right.0", "danforth", "Right! To the right!"),
        new("call.danforth.load.0", "danforth", "Loading!"), new("call.danforth.load.1", "danforth", "Wait, wait, I have to load!"), new("call.danforth.empty.0", "danforth", "I'm out. I have nothing left!"), new("call.danforth.killed.0", "danforth", "It's down. Oh God. It's down."),
        new("call.danforth.help.0", "danforth", "Dyer! I can't get up!"), new("call.danforth.help.1", "danforth", "Professor! Please!"), new("call.danforth.thanks.0", "danforth", "I'm all right. I'm all right. Go on."),
        new("call.danforth.way.0", "danforth", "This way, Professor!"), new("call.danforth.way.1", "danforth", "Over here, I think!"), new("call.man.way.0", "man", "This way!"), new("call.man.way.1", "man", "Over there!"),
        new("call.man.foe.0", "man", "There it is!"), new("call.man.foe.1", "man", "It's moving! It's moving!"), new("call.man.left.0", "man", "On the left!"), new("call.man.right.0", "man", "On the right!"), new("call.man.load.0", "man", "Loading!"), new("call.man.empty.0", "man", "I'm empty!"),
        new("call.man.killed.0", "man", "Got it! Did you see that?"), new("call.man.help.0", "man", "Help me! For God's sake!"), new("call.man.thanks.0", "man", "Thanks. I can stand."),
    ];
    private static readonly ILookup<string, Line> By = All.ToLookup(l => l.Id[..l.Id.LastIndexOf('.')]);
    /// <summary>One of the lines that fit, spoken by <paramref name="who"/>.</summary>
    public static Line? Of(string who, string what, int pick)
    {
        var fit = By[$"call.{who}.{what}"].ToArray(); if (fit.Length == 0) fit = By[$"call.man.{what}"].ToArray(); if (fit.Length == 0) return null; var line = fit[pick % fit.Length]; return line.Who == who ? line : line with { Who = who };
    }
}
