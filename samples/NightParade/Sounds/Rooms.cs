using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>How the place around the ears answers, and what stands between them and a sound.</summary>
internal sealed class Rooms
{
    /// <param name="Size">How long it rings, from 0 to 1.</param>
    /// <param name="Dull">How soft its walls are.</param>
    /// <param name="Wet">How much comes back.</param>
    /// <param name="Late">Seconds until the far side answers, and how loudly it does.</param>
    /// <param name="Shelter">How well it keeps the outside out.</param>
    internal readonly record struct Echo(float Size, float Dull, float Wet, float Late, float Back, float Shelter);
    /// <summary>Lacquered boards a hand from the ear, a wood of thick trunks, a hollow between rocks, rooms of paper and straw mats, the ribs of a ship, and last a round hall under a hill, with water for a floor.</summary>
    private static readonly Echo Litter = new(.10f, .55f, .16f, .02f, 0, .6f), Wood = new(.62f, .86f, .055f, .31f, .07f, 0), Rocks = new(.78f, .55f, .16f, .21f, .14f, .35f), Paper = new(.16f, .8f, .07f, .02f, 0, .7f), Open = new(.4f, .95f, .015f, .62f, .03f, 0), Ribs = new(.36f, .7f, .10f, .03f, 0, .62f), Hill = new(.88f, .42f, .24f, .17f, .16f, .95f);

    private readonly Reverb _verb = new() { Dry = 1, Wet = 0 }; private readonly Delay _back = new() { Dry = 1, Wet = 0, Feedback = .18f }; private readonly AudioBus _bus; private readonly LowPassFilter[] _water = [new(), new(), new()]; private float _deep;
    private Echo _now = Wood;

    public Rooms(AudioMixer mixer)
    {
        _bus = mixer.AddBus("place", mixer.Bus(AudioGroup.Effects));
        _bus.Effects.Add(new HighPassFilter { Cutoff = 28 }); _bus.Effects.Add(_back); _bus.Effects.Add(_verb);
        // Under water the whole world is behind a wall. It takes everything but what is at one's own ear.
        _bus.Effects.Add(_water[0]); mixer.Bus(AudioGroup.Ambience).Effects.Add(_water[1]); mixer.Bus(AudioGroup.Music).Effects.Add(_water[2]);
    }

    public string Bus => _bus.Name;
    public void World(float left) => _bus.Volume = left * left;
    /// <summary>How much of the night is kept out, from 0 to 1.</summary>
    public float Shelter => _now.Shelter;

    public void Tick(ProjectGame w, bool cut)
    {
        var to = w.Hunter.Seated && w.Chapter != Chapter.Free ? Litter with { Shelter = w.Gap >= 0 && w.Smell >= ProjectGame.Nose.Breaks ? .35f : .6f } : Coast.Cave.Within(w.Hunter.Eyes) ? Hill : Shores.Below(w) ? Ribs : Inside(w) ? Paper : Far(w.Hunter.Feet, Valley.Den) < 14 ? Rocks : w.Here?.Kind is "town" or "village" or "view" ? Open : Wood;
        _deep = Math.Clamp(_deep + (w.Hunter.Under ? .20f : -.34f), 0, 1); foreach (var f in _water) f.Cutoff = 20000 * MathF.Pow(.019f, _deep);
        // Boards that fly apart let the night in at once.
        float t = cut || _now.Shelter > .3f && to == Wood && w.Chapter != Chapter.Free ? 1 : .04f; float L(float a, float b) => a + (b - a) * t;
        _now = new(L(_now.Size, to.Size), L(_now.Dull, to.Dull), L(_now.Wet, to.Wet), L(_now.Late, to.Late), L(_now.Back, to.Back), L(_now.Shelter, to.Shelter));
        (_verb.RoomSize, _verb.Damping, _verb.Wet, _back.Time, _back.Wet) = (_now.Size, _now.Dull, _now.Wet, MathF.Max(.01f, _now.Late), _now.Back);
    }

    /// <summary>What the sandals of the hunter stand on.</summary>
    public string Sole(ProjectGame w)
    {
        var at = w.Hunter.Feet; if (Ground.Floor(at with { Y = at.Y + .3f }) > Ground.Height(at.X, at.Z) + .12f) return "foot-board";
        if (Yokai.MillPond.Depth(at, w.Foes.OfType<Yokai.Kappa>().Select(k => k.Risen).DefaultIfEmpty(0).Max()) > .05f || Far(at, Valley.Camp) < 200 && Valley.Water(at.X, at.Z) <= 0 || White.Brook.Edge(at.X, at.Z) <= 0) return "foot-wet";
        if (Hounds.Snowed.Lies(w, at)) return w.Hunter.Sunk > .5f ? "foot-snow" : "foot-packed";
        return w.Here?.Kind is "town" or "village" || Isle.RoadOff(at.X, at.Z) < 2 ? "foot-dirt" : "foot";
    }

    /// <summary>Under a roof with walls on more than one side.</summary>
    private static bool Inside(ProjectGame w)
    {
        int walls = 0; var e = w.Hunter.Eyes;
        foreach (var way in new Vector3[] { new(7, 0, 0), new(-7, 0, 0), new(0, 0, 7), new(0, 0, -7) }) if (w.Here != null && Ground.Hidden(e, e + way)) walls++;
        return walls >= 3;
    }

    /// <summary>What stands between the ears and a point, from 0 to 1.</summary>
    public float Between(ProjectGame w, Vector3 at)
    {
        var e = w.Hunter.Eyes; float far = Far(e, at);
        if (w.Hunter.Seated && w.Chapter != Chapter.Free) return far < 1.1f ? 0 : _now.Shelter * .8f;
        return far > 1.5f && Ground.Hidden(e, at) ? .4f : 0;
    }
}
