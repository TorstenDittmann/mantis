using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// What the camera hears: the river and wind at the bridge, the courier's boots, the shell and the falling wall, the
/// square's fountain and the two aircraft. The wall splits the street into two rooms. The fountain is muffled behind it
/// until the shell opens the gap.
/// </summary>
public sealed partial class ProjectGame
{
    private static readonly SoundClip Wind = SoundClip.Hum(4000, 30, noise: .9f, volume: .1f);
    private static readonly SoundClip River = SoundClip.Hum(2400, 60, noise: .97f, volume: .14f);
    private static readonly SoundClip Spray = SoundClip.Hum(1300, 420, noise: .97f, volume: .11f);
    private static readonly SoundClip Engine = SoundClip.Hum(1000, 92, noise: .3f, volume: .2f);
    private static readonly SoundClip Boot = SoundClip.Sweep(75, 140, 80, noise: .75f, volume: .24f);
    private static readonly SoundClip Landing = SoundClip.Sweep(170, 95, 45, noise: .7f, volume: .3f);
    private static readonly SoundClip Shell = SoundClip.Sweep(400, 1500, 480, noise: .35f, volume: .24f);
    private static readonly SoundClip Blast = SoundClip.Sweep(1500, 95, 28, noise: .8f, volume: .9f);
    private static readonly SoundClip Rubble = SoundClip.Sweep(2200, 210, 60, noise: .97f, volume: .22f);

    private static readonly Vector3 Gap = new(0, 1.4f, -9);
    private readonly AudioEnvironment _acoustics;
    private readonly AcousticPortal _gap;
    private AudioListener _listener;
    private int _steps;

    public ProjectGame()
    {
        Audio[AudioGroup.Ambience] = .8f;
        _acoustics = new AudioEnvironment(Audio) { Blend = 3 };
        // Stone facades on both sides of an open street.
        var stone = new RoomAcoustics(.55f, .5f, .14f);
        var south = _acoustics.AddRoom("street", new(-5.15f, 0, Gap.Z), new(5.18f, 9, 10), stone);
        var north = _acoustics.AddRoom("village", new(-5.15f, 0, -24), new(5.18f, 9, Gap.Z), stone);
        _acoustics.AddPortal("bridge end", new(0, 2.5f, 10), south);
        _acoustics.AddPortal("square end", new(0, 2.5f, -24), north);
        _gap = _acoustics.AddPortal("gap", Gap, south, north, open: 0);
    }

    // The microphone travels with the camera, which depends only on the tick.
    private void Listen()
    {
        var shot = Presentation.Shot(Seconds, _courier.Feet, 16 / 9f);
        var ahead = shot.Target - shot.Eye;
        var right = Vector3.Cross(ahead, Vector3.UnitY);
        _listener = new(shot.Eye, right.LengthSquared() > 1e-6f ? Vector3.Normalize(right) : Vector3.UnitX);
        _gap.Open = _breach.Open ? 1 : 0;
        _acoustics.Update(shot.Eye);
    }

    /// <summary>Boots touch the ground twice in each stride of the gait that Scout draws.</summary>
    private void Steps()
    {
        int steps = (int)(_distance / Scout.Stride * 2);
        if (steps != _steps && _courier.Grounded) Emit(new("step", "courier"));
        _steps = steps;
    }

    private SpatialSound Place(SpatialSound sound) => _acoustics.Place(sound, _listener.Position);

    public override AudioListener Listener => _listener;

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "step" => Place(new(Boot, _courier.Feet, Volume: .8f, ReferenceDistance: 2.5f, MaxDistance: 40, Pitch: _steps % 2 == 0 ? 1 : .9f)),
        "vaulted" => Place(new(Landing, _courier.Feet, ReferenceDistance: 3, MaxDistance: 40)),
        "fired" => Place(new(Shell, Gap + new Vector3(2, 9, 0), ReferenceDistance: 8, MaxDistance: 90)),
        "breached" => Place(new(Blast, Gap, ReferenceDistance: 9, MaxDistance: 140) { Priority = 10 }),
        "collapsed" => Place(new(Rubble, Gap with { Y = .2f }, ReferenceDistance: 6, MaxDistance: 80)),
        _ => base.SpatialSoundFor(item)
    };

    public override void Loops(AudioLoops loops)
    {
        loops.Add("wind", new(Wind, Volume: .55f, Group: AudioGroup.Ambience));
        loops.Add("river", Place(new(River, new(0, -1.5f, 19), ReferenceDistance: 6, MaxDistance: 80, Group: AudioGroup.Ambience)
        {
            DistanceLowPass = 2500
        }));
        loops.Add("fountain", Place(new(Spray, new(-2.6f, 1.3f, -29), Volume: .9f, ReferenceDistance: 3, MaxDistance: 60, Group: AudioGroup.Ambience)));
        for (int i = 0; i < 2; i++)
        {
            if (Presentation.Aircraft(i, Seconds) is not { } plane) continue;
            // The engine drops in pitch as the aircraft passes the camera.
            var (from, to) = (Presentation.Aircraft(i, Seconds - .05f) ?? plane, plane);
            float approach = (Vector3.Distance(from, _listener.Position) - Vector3.Distance(to, _listener.Position)) / .05f;
            loops.Add(i == 0 ? "lead" : "wingman", Place(new(Engine, plane, ReferenceDistance: 14, MaxDistance: 160, Group: AudioGroup.Effects,
                Pitch: Math.Clamp((i == 0 ? 1 : .94f) / (1 - approach / 340), .7f, 1.4f)) { DistanceLowPass = 4000 }));
        }
    }
}
