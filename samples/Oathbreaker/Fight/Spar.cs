using System.Globalization;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Test fights inside the game. OATH_SPAR=knight:2:.5 puts two knights of half skill before the player instead of the cast, or at a place with
/// knight:2:.5:6,0,-5, and OATH_BOT=.8 lets a bot of that skill play the player. OATH_AT=x,z or x,y,z or x,y,z,yaw starts the player somewhere else, and
/// OATH_PLAY plays keys: "0-30:n+,30:j,40-90:n" runs north for thirty ticks at a sprint, leaps and goes on. The letters are
/// n, s, e and w for the way, + for a sprint, - for a walk, j to dodge or climb, l, h and b to strike (l for longer than a click grows into h), g to guard and k to drink.
/// </summary>
internal static class Spar
{
    private static readonly string[]? Foes = Environment.GetEnvironmentVariable("OATH_SPAR")?.Split(':');
    private static readonly string? Skill = Environment.GetEnvironmentVariable("OATH_BOT");
    private static readonly float[]? At = Environment.GetEnvironmentVariable("OATH_AT")?.Split(',').Select(Number).ToArray();
    private static readonly (int From, int To, string Keys)[]? Script = Environment.GetEnvironmentVariable("OATH_PLAY")?.Split(',').Select(part =>
    {
        var (ticks, keys) = (part.Split(':')[0].Split('-'), part.Split(':')[1]); return (int.Parse(ticks[0]), int.Parse(ticks[^1]), keys);
    }).ToArray();
    private static Bot? _bot;
    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>A brother as a test needs one: strong, and slow enough to read.</summary>
    public static Kind Partner() => Swordsman.Kind with
    {
        Mail = 1, Unstopped = false, ParryFor = 9,
        Name = "partner", Health = 230, Stance = 100, Flasks = 0, Run = 3.4f, StaminaBack = 30, StanceBack = 7,
        Moves = Swordsman.Kind.Moves.ToDictionary(m => m.Key, m => m.Value.Pair is { } pair ? m.Value with { Pair = pair with { Damage = 45 } } : m.Value.Cuts.Length == 0 ? m.Value : m.Value.Stretch(m.Key is "cut2" or "cut3" ? 1.45f : 1.9f))
    };

    public static void Place(World world)
    {
        _bot = Skill == null ? null : new(Number(Skill), 5) { Heeds = f => Vector3.Distance(f.Feet, world.Hero.Feet) < 7 && MathF.Abs(f.Feet.Y - world.Hero.Feet.Y) < 3 ? Player.Sees(world, world.Hero, f) : Vector3.Distance(f.Feet, world.Hero.Feet) < 25 && MathF.Abs(f.Feet.Y - world.Hero.Feet.Y) < 1 }; if (At != null) world.Hero.Place(At.Length > 2 ? new(At[0], At[1], At[2]) : new(At[0], 0, At[1]), At.Length > 3 ? At[3] * MathF.PI / 180 : world.Hero.Yaw); if (Foes == null) return;
        world.Foes.Clear(); int count = Foes.Length > 1 ? int.Parse(Foes[1]) : 1; float skill = Foes.Length > 2 ? Number(Foes[2]) : .5f; var kind = Sheet.Kinds[Foes[0]]();
        for (int i = 0; i < count; i++)
        {
            var side = new Vector3(MathF.Cos(world.Hero.Yaw), 0, -MathF.Sin(world.Hero.Yaw)) * (i - (count - 1) / 2f) * 2.4f;
            var at = Foes.Length > 3 && Foes[3].Split(',').Select(Number).ToArray() is [var x, var y, var z] ? new Vector3(x, y, z) : world.Hero.Feet + world.Hero.Heading * 6;
            world.Foes.Add(new($"spar{i}", at + side, world.Hero.Yaw + MathF.PI, kind) { Mind = skill < 0 ? null : new Bot(skill, (uint)i + 11) });
        }
    }

    public static bool Playing => _bot != null;
    public static Intent? Play(World world) => Script != null ? Read(world) : _bot?.Think(world.Hero, world);

    private static Intent Read(World world)
    {
        var way = Vector2.Zero; var pace = Pace.Run; var act = Act.None; bool guard = false, hold = false, climb = false, grows = false;
        foreach (var (from, to, keys) in Script!)
        {
            if (world.Tick < from || world.Tick > to) continue;
            foreach (char key in keys) switch (key)
            {
                case 'n': way.Y--; break; case 's': way.Y++; break; case 'e': way.X++; break; case 'w': way.X--; break; case '+': pace = Pace.Sprint; break; case '-': pace = Pace.Walk; break; case 'g': guard = true; break;
                case 'j': climb = true; if (world.Tick == from) act = Act.Dodge; break; case 'k': act = Act.Heal; break; case 'b': act = Act.Bash; break; case 'l': hold = true; if (world.Tick == from) act = Act.Light; else if (world.Tick == from + Player.HoldFor - 1) grows = true; break; case 'h': hold = true; if (world.Tick == from) act = Act.Heavy; break;
            }
        }
        var hero = world.Hero; if (act is Act.Light or Act.Heavy or Act.Bash) hero.Target = Player.Aimed(world, hero, way == default ? hero.Heading : new(way.X, 0, way.Y));
        return new(way == default ? way : Vector2.Normalize(way), pace, hero.Doing == Doing.Moving && hero.Motion is { Cuts.Length: > 0 } ? hero.Target?.Middle : null, act, guard, hold, climb, grows);
    }
}
