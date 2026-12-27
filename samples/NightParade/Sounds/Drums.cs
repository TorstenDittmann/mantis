using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>The big drums of the fight. They begin on the beat after the litter flies apart and go with how close it is and how much is left of you.</summary>
internal sealed class Drums
{
    private float _low, _high; private int _since;
    public void Reset() => (_low, _high, _since) = (0, 0, 0);

    public void Tick(ProjectGame w)
    {
        // What hears thoughts needs no drums, and neither does a fight in which one has only one's ears. One should hear the fire, the dog and what it says.
        bool fight = w.Rival is { Hostile: true } && w.Rival is not (Great.Satori or Tale.Round.Shade) && !w.Ape.Calmed && w.Chapter is not (Chapter.Litter or Chapter.Judge or Chapter.Page) && w.Hunter.Act != Act.Down && !((w.Ape.Dark || w.Ape.Hunts) && w.Ape.Lift > 1) && !(w.Ape.Hunts && !w.Ape.Landed) && w.Ape.Mood is not (Mood.Flee or Mood.Kneel or Mood.Rest or Mood.Dead);
        _since = fight ? _since + 1 : 0; float near = w.Rival is { } foe ? Math.Clamp((11 - Far(foe.Feet, w.Hunter.Feet)) / 7, 0, 1) : 0;
        // A fight has air in the beginning: one hears feet, cloth and breath. They come when it gets close for one of the two.
        bool late = w.Rival != w.Ape || w.Ape.Health - w.Ape.Floor < (Ape.Full - w.Ape.Floor) * .45f || w.Hunter.Health < 45;
        float low = fight && late && _since > 150 ? 1 : 0, high = low * MathF.Max(near, w.Hunter.Health < 45 ? 1 : 0);
        if (Tale.Parade.Drums(w) is > 0 and var row) { _low += Math.Clamp(row - _low, -.01f, .004f); _high += Math.Clamp(MathF.Max(0, row * 2 - 1) - _high, -.01f, .004f); return; }
        float fall = w.Ape.Dark || w.Ape.Calmed ? -.05f : -.012f; _low += Math.Clamp(low - _low, fall, .02f); _high += Math.Clamp(high - _high, fall / 2, .012f);
    }

    public void Loops(ProjectGame w, AudioLoops loops)
    {
        // Both layers always run together, so that they stay on the same beat.
        if (_low < .002f && _high < .002f) return; float duck = w.Aloud * (1 - .5f * w.Hushed) * (1 - .45f * w.Parted);
        if (Takes.Get("drums_low") is { } a) loops.Add("drums_low", new(a, null, MathF.Max(.001f, .36f * _low * duck), Group: AudioGroup.Music));
        if (Takes.Get("drums_high") is { } b) loops.Add("drums_high", new(b, null, MathF.Max(.001f, .32f * _high * duck), Group: AudioGroup.Music));
    }
}
