using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>The recordings of the crossing. ASSETS.md names each one, and Art/sound.py cuts them.</summary>
internal static class Sounds
{
    /// <summary>An old truck that idles, pulls in a low gear and works hard.</summary>
    private static readonly SoundClip Idle = Clip("idle"), Pull = Clip("pull"), Work = Clip("work"), Rattle = Clip("rattle");
    /// <summary>The ground under the tires, made of many short pieces of steps and of a shovel, and wheels that spin.</summary>
    private static readonly SoundClip Sand = Clip("sand"), Crust = Clip("crust"), Snow = Clip("snow"), Spin = Clip("spin");
    private static readonly SoundClip Desert = Clip("desert"), Pass = Clip("pass"), Whistle = Clip("whistle"), Scarf = Clip("scarf");
    private static readonly SoundClip In = Clip("in"), Out = Clip("out");
    private static readonly SoundClip[] Shovel = Takes("shovel", 7), Thud = Takes("thud", 3), Lever = Takes("lever", 3), Dog = Takes("dog", 3);

    public static AudioListener Listener(ProjectGame game)
    {
        var shot = game.Camera(1);
        return new(shot.Eye, Vector3.Normalize(Vector3.Cross(shot.Target - shot.Eye, Vector3.UnitY)));
    }

    public static SpatialSound? For(ProjectGame game, GameEvent item)
    {
        var at = game.Vehicle.Body.Position;
        int turn = game.Tick % 97;
        float vary = .94f + .12f * SeededNoise.At(game.Tick, 17);
        return item.Kind switch
        {
            // Snow is softer than sand, and the crust of the lake is harder.
            "shovel" => new(Shovel[game.Shovels % Shovel.Length], at, .9f, 8, 80, Pitch: vary * (item.Reason switch { "snow" => .82f, "mud" => .92f, _ => 1.05f })),
            "landed" => new(Thud[turn % Thud.Length], at, Math.Min(1, .5f + .1f * (item.Reason is { Length: > 0 } height ? height[0] - '0' : 0)), 10, 120, Pitch: vary),
            "geared" => new(Lever[turn % Lever.Length], at, .3f, 7, 60, Pitch: vary),
            "deflated" => new(Out, at, .7f, 8, 60),
            "inflated" => new(In, at, .6f, 8, 60),
            "recovered" => new(Lever[0], at, .7f, 8, 60),
            "barked" => new(Dog[turn % Dog.Length], Yard, 1, 14, 200, Pitch: .97f) { DistanceLowPass = 2200 },
            _ => null
        };
    }

    public static void Loops(ProjectGame game, AudioLoops loops)
    {
        var truck = game.Vehicle;
        var at = truck.Body.Position;
        float speed = MathF.Abs(truck.Speed), revs = game.Revs, load = game.Load;
        // The driver turns the engine off at the camp, and only the wind is left.
        float runs = game.Arrived == 0 ? 1 : 1 - Land.Smooth((game.Tick - game.Arrived - 80) / 24f);
        if (runs > 0)
        {
            float pull = Land.Smooth(revs / .4f), work = Land.Smooth((revs - .45f) / .5f) * (.35f + .65f * load), low = .8f + .2f * runs;
            loops.Add("idle", new(Idle, at, .5f * runs * (1 - .8f * pull), 9, 200, Pitch: (1 + revs * .7f) * low));
            loops.Add("pull", new(Pull, at, runs * pull * (.22f + .72f * load) * (1 - .45f * work), 9, 200, Pitch: (.6f + revs * .7f) * low));
            loops.Add("work", new(Work, at, runs * work * .75f, 9, 200, Pitch: (.55f + revs * .65f) * low));
        }

        var ground = game.Loose.At(at.X, at.Z).Material?.Name;
        float rolls = Math.Clamp(speed / 9, 0, 1) * game.Contact, slides = Math.Clamp((game.Slip - 1.2f) / 4, 0, 1) * game.Contact;
        Roll("sand", Sand, 1);
        Roll("mud", Crust, .8f);
        Roll("snow", Snow, 1);
        loops.Add("spin", new(Spin, at, .75f * slides, 8, 120, Pitch: ground == "snow" ? .8f : .9f + .2f * slides));
        loops.Add("rattle", new(Rattle, at, .5f * rolls * MathF.Min(1, .25f + game.Shake), 8, 80, Pitch: .9f + .2f * rolls));

        float cold = Land.Smooth((game.Progress - .55f) / .25f);
        loops.Add("desert", new(Desert, Volume: .24f * (1 - .75f * cold), Group: AudioGroup.Ambience, Pitch: .92f));
        loops.Add("pass", new(Pass, Volume: .34f * cold, Group: AudioGroup.Ambience, Pitch: .95f));
        loops.Add("whistle", new(Whistle, Volume: .04f + .15f * cold, Group: AudioGroup.Ambience, Pitch: .9f));
        // The scarf of the nearest pole.
        var pole = Land.Way[Land.Poles[Math.Clamp(game.Near, 0, Land.Poles.Length - 1)]];
        loops.Add("scarf", new(Scarf, View.Pole(pole) + Vector3.UnitY * 3, .9f, 4, 45));

        // Every ground keeps its voice, so a border fades from one into the next.
        void Roll(string name, SoundClip clip, float volume) =>
            loops.Add(name, new(clip, at, volume * rolls * (ground == name ? 1 : ground is null ? .3f : .0f), 8, 120, Pitch: .75f + .4f * rolls));
    }

    private static Vector3 Yard => new(View.Ger.X + 4, Land.Height(View.Ger.X, View.Ger.Y) + .6f, View.Ger.Y + 3);

    private static SoundClip[] Takes(string name, int count) => [.. Enumerable.Range(0, count).Select(i => Clip($"{name}{i}"))];

    private static SoundClip Clip(string name)
    {
        using var stream = Scenes.Open($"Sound/{name}.ogg")!;
        return SoundClip.Load(stream);
    }
}
