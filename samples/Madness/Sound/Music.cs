using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The music that <see cref="World.Score"/> asks for. A theme is a set of layers of the same length that run together: the first is always there, the second
/// comes with the press, the third only at its height. It is thin on purpose, it holds its breath with the place, and after the "silence" it does not come back
/// before somebody asks for another theme.
/// </summary>
internal sealed class Music
{
    private const float Loud = .8f;
    private readonly Dictionary<string, (float Level, float Goal, int Since)[]> _layers = []; private (string Theme, float Press) _asked; private bool _over; private int _tick, _calm; private bool _met; private string _last = "";

    public void Reset() { _layers.Clear(); (_asked, _over, _tick, _calm) = (("", 0), false, 0, 0); }

    public void Tick(World world, Phase phase, float life)
    {
        _tick++; if (world.Role is Shut) _layers.Clear(); if (world.Score.Theme != _asked.Theme || world.Score.Press > _asked.Press) _over = false; _asked = world.Score; foreach (var cue in world.Cues) if (cue.Name is "silence" or "dark" || cue.Name == "engine-cough" && _asked.Theme == "storm" || cue.Name == "blast" && cue.Who == "charge") _over = true;
        // The music of a fight needs somebody to fight. When the last one is gone it does not end with a chord, it is only not there any more.
        string theme = _asked.Theme is "storm" or "chase" ? "danger" : _asked.Theme; bool fights = theme is "fight" or "danger" or "shoggoth"; bool foes = world.Beings.Exists(b => b.Foe && !b.Dead); _met = _asked.Theme == _last && (_met || foes); _last = _asked.Theme;
        // In the storm of chapter 3 it goes on until the last engine is lost, and then there is only wind.
        // Danger is also a floe that breaks or a wing that ices, and there nobody has to be fought.
        _calm = theme == "fight" && !foes || theme == "danger" && _met && !foes ? _calm + 1 : 0;
        bool plays = phase == Phase.Play && !_over && !(theme == "shoggoth" && world.Beat.Name == "four") && theme.Length > 0 && _calm < 90; if (plays && !_layers.ContainsKey(theme) && Takes.Get($"music_{theme}") is not null) _layers[theme] = Enumerable.Range(0, 3).Select(_ => (0f, 0f, _tick)).ToArray();
        // Between two rounds of a quiet theme there is a round without it.
        foreach (var (name, layers) in _layers)
        {
            bool now = plays && name == theme; float press = _asked.Press; if (now && !fights && Takes.Get($"music_{name}") is { } clip && (int)((_tick - layers[0].Since) / 60f / clip.Duration) % 2 == 1) press = -1;
            for (int i = 0; i < 3; i++)
            {
                float goal = !now || press < 0 ? 0 : i == 0 ? 1 : Math.Clamp((press - (i == 1 ? .3f : .75f)) / .25f, 0, 1), level = layers[i].Level, speed = goal > level ? fights ? .02f : .004f : fights ? .012f : .008f;
                layers[i] = (level + (goal * life - level) * (life < .5f ? .05f : speed), goal, layers[i].Since);
            }
        }
        foreach (string gone in _layers.Where(l => l.Key != theme && l.Value.All(x => x.Level < .004f)).Select(l => l.Key).ToArray()) _layers.Remove(gone);
    }

    public void Loops(AudioLoops loops)
    {
        foreach (var (name, layers) in _layers) for (int i = 0; i < 3; i++) if (layers[i].Level > .004f && loops.Count < AudioLoops.Limit - 1 && Takes.Get($"music_{name}", i) is { } clip)
            loops.Add($"music-{name}-{i}", new(clip, Volume: (name == "fight" ? .5f : name == "shoggoth" ? .3f : Loud) * layers[i].Level, Group: AudioGroup.Music) { StartOffset = (_tick - layers[i].Since) / 60f % clip.Duration, Priority = 11 });
    }
}
