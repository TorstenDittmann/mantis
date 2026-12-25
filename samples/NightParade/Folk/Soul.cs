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
    public bool Here { get; private set; }
    public string Says(ProjectGame w) => says(w);

    public void Tick(ProjectGame w)
    {
        Before = Feet;
        var goal = Where(w.Hour);
        // Whoever has a name in this town sits at the wake as long as it lasts.
        if (goal is not { } to || place == "momiji" && w.Running is Tale.Wake) { Here = false; return; }
        if (!Here || Far(Feet, w.Hunter.Feet) > 90) { Feet = Before = to; Here = true; }
        var way = Flat(to - Feet);
        if (Length(way) > .3f) { Ahead = Turn(Ahead, Unit(way), .1f); Feet = Ground.Walk(Feet, Scale(Ahead, 1.2f / 60), .3f); }
        else if (Far(Feet, w.Hunter.Feet) < 6) Ahead = Turn(Ahead, Unit(Flat(w.Hunter.Feet - Feet)), .05f);
    }

    /// <summary>Everybody on the island who has a name.</summary>
    public static Soul[] All() =>
    [
        new("oyuki", "Oyuki", "momiji", 3, 6, w => w.Fact("hunt.ape") switch
        {
            "killed" => "“You killed it. Some of us slept better in its den than here. Did anyone tell you that?”",
            "bound" => "“Is it in there? In the paper? Does it hear me?”",
            "settled" => "“One night a year, you promised it. I will be the one who hangs up the lanterns.”",
            _ => "“They paid me with a comb.”"
        }),
        new("genzo", "Genzo the smith", "momiji", -6, 5, w => w.Bones > 0 ? "“Bone. Good. Steel remembers what it is made of.”" : "“That blade is honest. It is also dull.”"),
        new("miller", "The miller", "mill", 6, 8, Yokai.MillersDaughter.Miller),
        new("suzu", "Suzu", "mill", 3.4f, 6.5f, Yokai.MillersDaughter.Suzu)
    ];
}
