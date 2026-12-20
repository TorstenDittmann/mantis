using System.Numerics;
using Mantis.Game;
using Mantis.Native;

namespace Picket;

/// <summary>
/// Picket's sound, played through <see cref="LoopAudio"/> without a <see cref="Game"/>. After each tick it places
/// the listener at the sentry's head, plays the tick's events as one-shots and names the loops that should be
/// audible. Like drawing, it only reads the simulation, so the same commands play the same sounds.
/// </summary>
public sealed class Sound
{
    private SoundClip _shot = null!, _hit = null!, _reload = null!, _steps = null!, _wind = null!;

    public Sound() => Rebuild();

    /// <summary>Look the clips up again, for example after the assets changed.</summary>
    public void Rebuild()
    {
        var assets = Assets.Load(typeof(Sound).Assembly);
        (_shot, _hit, _reload, _steps, _wind) =
            (assets.Sound("shot"), assets.Sound("hit"), assets.Sound("reload"), assets.Sound("steps"), assets.Sound("wind"));
    }

    /// <summary>The yard's bus layout: a small open-air reverb on effects and a quieter ambience group.</summary>
    public static void Configure(AudioMixer mixer)
    {
        var yard = mixer.AddBus("yard");
        yard.Effects.Add(new Reverb { RoomSize = .35f, Damping = .6f, Wet = .18f });
        mixer[AudioGroup.Ambience] = .6f;
        mixer.VoiceLimit = 24;
    }

    public void Tick(Sim sim, LoopAudio audio)
    {
        // A paused yard holds its loops, as the generated hosts do while a replay holds a tick.
        if (sim.Paused)
        {
            audio.Hold();
            return;
        }
        var head = new Vector3((float)sim.X, (float)(1.65 + sim.Height), (float)sim.Z);
        var right = new Vector3((float)Math.Cos(sim.Yaw), 0, (float)-Math.Sin(sim.Yaw));
        audio.Listener = new(head, right);
        foreach (var e in sim.Events)
            switch (e.Kind)
            {
                case SimEventKind.Shot:
                    audio.Play(new(_shot, Volume: .9f, Pitch: 1 + .02f * (sim.Shots % 5 - 2)) { Priority = 2, Bus = "yard" });
                    audio.Rumble(new(.7f, .4f, 90));
                    break;
                case SimEventKind.Empty:
                    audio.Play(new(_reload, Volume: .4f, Group: AudioGroup.UI, Pitch: 2.5f));
                    break;
                case SimEventKind.Hit:
                    var (x, z) = Sim.Targets[e.Target];
                    audio.Play(new(_hit, new Vector3((float)x, 1.45f, (float)z), Volume: .8f, ReferenceDistance: 3, MaxDistance: 60)
                    {
                        Priority = 1, Bus = "yard", DistanceLowPass = 4000
                    });
                    break;
                case SimEventKind.Reload:
                    audio.Play(new(_reload, Volume: .7f) { Priority = 1 });
                    break;
                case SimEventKind.Land:
                    audio.Play(new(_steps, head - Vector3.UnitY * 1.6f, Volume: .8f, Pitch: .8f));
                    audio.Rumble(new(.3f, 0, 60));
                    break;
            }
        // The wind bed is always there. Footsteps loop while walking, faster when sprinting.
        audio.Loops.Add("wind", new(_wind, Volume: .5f, Group: AudioGroup.Ambience));
        double speed = sim.Moved * Sim.TicksPerSecond;
        if (speed > .2)
            audio.Loops.Add("steps", new(_steps, head - Vector3.UnitY * 1.6f, Volume: (float)Math.Min(1, .3 + speed / 6),
                Pitch: (float)Math.Clamp(speed / 3.6, .5, 1.8)));
        audio.EndTick();
    }
}
