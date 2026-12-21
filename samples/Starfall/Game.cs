using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Integer coordinates, 60 Hz, seven flight lanes. Rendering never advances the simulation.</summary>
public sealed partial class ProjectGame : Game, IProfileGame
{
    public override string Title => "Starfall";
    public override string ActionLabel => "Pulse";
    public override bool IsComplete => _hull == 0 || _won;
    public override bool Succeeded => _won;
    public override Replay<GameInput> Replay { get; } = FlightPlan();

    private const int Lane = 116, Hull = 5, Cooldown = 210, CrownHealth = 58;
    private readonly Enemy[] _ships = new Enemy[11];
    private readonly List<Bolt> _bolts = new(96);
    private readonly List<Spark> _sparks = new(128);
    private readonly List<(int X, int Y)> _shards = new(8);
    private int _lane, _deck, _x, _y, _bank, _hull, _wave, _entered, _left, _nextWave;
    private int _score, _combo, _lastKill, _kills, _pulse, _shield, _double, _hit, _pickup;
    private int _lastX, _lastY, _lastBank;
    private bool _won, _flew;

    private struct Enemy(string id, int lane, int y, int hp)
    {
        public readonly string Id = id;
        public readonly int Home = lane * Lane, BaseY = y;
        public int X = lane * Lane, Y = y, HP = hp, Flash;
        public int LastX = lane * Lane, LastY = y;
    }

    private readonly record struct Bolt(int X, int Y, int Dx, int Dy);
    private readonly record struct Spark(int X, int Y, int Born, bool Friendly);

    private static readonly string[] Callsigns = Enumerable.Range(1, 11).Select(i => $"drone-{i}").ToArray();

    private void Launch(int seed)
    {
        _flightSeed = seed;
        _flightTick = 0;
        _docked = false;
        _inputs.Clear();
        _x = _deck = _lane = _bank = _score = _combo = _kills = _nextWave = _entered = _shield = _double = 0;
        _lastKill = _pulse = _hit = _pickup = -1000;
        _hull = Hull;
        _y = -218;
        (_lastX, _lastY, _lastBank) = (_x, _y, _bank);
        _won = _flew = false;
        _bolts.Clear();
        _shards.Clear();
        _sparks.Clear();
        Spawn(1);
    }

    private void Spawn(int wave)
    {
        _wave = wave;
        _entered = _flightTick;
        _nextWave = 0;
        Array.Clear(_ships);
        _left = wave switch { 1 => 7, 2 => 11, _ => 1 };
        if (wave == 3)
            _ships[0] = new Enemy("crown", 0, 153, CrownHealth);
        else
            for (int i = 0; i < _left; i++)
            {
                int lane = i < 7 ? i - 3 : (i - 7) * 2 - 3;
                int y = i >= 7 ? 202 : wave == 1 ? 78 + Math.Abs(lane) * 43 : 67 + i % 2 * 54;
                _ships[i] = new Enemy(Callsigns[i], lane, y, wave == 1 ? 3 : i < 7 ? 4 : 2);
            }
        if (_flightTick != 0) FlightEvent(new(wave == 3 ? "boss-arrived" : "wave-started", "mission"));
    }

    private void Fly(GameInput input)
    {
        _flightTick++;
        _flew = true;
        (_lastX, _lastY, _lastBank) = (_x, _y, _bank);
        if (_nextWave == _flightTick) Spawn(_wave + 1);
        switch (input)
        {
            case GameInput.West: _lane = Math.Max(-3, _lane - 1); break;
            case GameInput.East: _lane = Math.Min(3, _lane + 1); break;
            case GameInput.North: _deck = Math.Min(2, _deck + 1); break;
            case GameInput.South: _deck = Math.Max(0, _deck - 1); break;
            case GameInput.Use when _flightTick - _pulse >= Cooldown:
                _pulse = _flightTick;
                _shield = Math.Max(_shield, _flightTick + 47);
                _bolts.RemoveAll(static b => b.Dy < 0);
                FlightEvent(new("pulse", "player"));
                break;
            case GameInput.Use: FlightEvent(new("pulse-rejected", "player", "charging")); break;
        }

        _bank = Math.Clamp(_lane * Lane - _x, -11, 11);
        _x += _bank;
        _y += Math.Clamp(-218 + _deck * 62 - _y, -8, 8);
        if (_flightTick % 10 == 1)
        {
            if (_flightTick < _double)
            {
                _bolts.Add(new(_x - 12, _y + 28, 0, 15));
                _bolts.Add(new(_x + 12, _y + 28, 0, 15));
            }
            else _bolts.Add(new(_x, _y + 28, 0, 15));
        }
        if (_flightTick - _lastKill > 115) _combo = 0;
        for (int i = _sparks.Count - 1; i >= 0; i--)
            if (_flightTick - _sparks[i].Born >= 32) _sparks.RemoveAt(i);
        Attack();
        ResolveShots();
        if (!IsComplete) Collect();
    }

    // Triangular flight paths keep identical hit boxes across native and WASM builds.
    private static int Sweep(int time, int radius) => Math.Abs(time % (4 * radius) - 2 * radius) - radius;

    private void Attack()
    {
        int t = _flightTick - _entered;
        int phase = (int)((uint)_flightSeed % 107);
        for (int i = 0; i < _ships.Length; ++i)
        {
            ref Enemy ship = ref _ships[i];
            if (ship.HP <= 0) continue;
            (ship.LastX, ship.LastY) = (ship.X, ship.Y);
            if (_wave == 3)
            {
                ship.X = Sweep(t * 2 + Lane * 2, Lane * 2);
                ship.Y = ship.BaseY + Sweep(t / 2, 16);
                if (t % 54 == 22)
                    for (int dx = -3; dx <= 3; dx++)
                        _bolts.Add(new(ship.X, ship.Y - 33, dx, -4));
                if (t % 72 == 48)
                    for (int s = -1; s <= 1; s += 2) Aim(ship.X + s * 106, ship.Y);
            }
            else
            {
                ship.X = ship.Home + Sweep(t / 2 + i * 7, 15);
                ship.Y = ship.BaseY + Sweep(t / 3 + i * 6, 9);
                if (t >= 30 && (t + i * 29 + phase) % (_wave == 1 ? 128 : 104) == 0)
                {
                    if (i >= 7 || i % 3 == 1) Aim(ship.X, ship.Y);
                    else _bolts.Add(new(ship.X, ship.Y - 18, 0, -4));
                }
            }
            // A wave appears in place. It has no earlier position to move from.
            if (t == 0) (ship.LastX, ship.LastY) = (ship.X, ship.Y);
        }
    }

    private void Aim(int x, int y)
    {
        int dx = Math.Clamp((_x - x) * 5 / (y - _y), -5, 5);
        _bolts.Add(new(x, y - 16, dx, -5));
    }

    private void ResolveShots()
    {
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            var bolt = _bolts[i];
            int x = bolt.X + bolt.Dx, y = bolt.Y + bolt.Dy;
            bool spent = Math.Abs(x) > 515 || Math.Abs(y) > 340;
            if (bolt.Dy > 0)
            {
                for (int j = 0; j < _ships.Length; j++)
                {
                    ref Enemy target = ref _ships[j];
                    if (target.HP == 0 || Math.Abs(target.X - x) > (_wave == 3 ? 69 : 36)
                        || Math.Abs(target.Y - y) > (_wave == 3 ? 36 : 23)) continue;
                    target.Flash = _flightTick + 4;
                    _sparks.Add(new(x, y, _flightTick, false));
                    if (--target.HP == 0) Destroy(target);
                    else FlightEvent(new("hit", target.Id));
                    spent = true;
                    break;
                }
            }
            else if (Math.Abs(_x - x) <= 14 && Math.Abs(_y - y) <= 17)
            {
                spent = true;
                if (_flightTick >= _shield)
                {
                    _hit = _flightTick;
                    _shield = _flightTick + 74;
                    _combo = 0;
                    _sparks.Add(new(_x, _y, _flightTick, true));
                    FlightEvent(new("damaged", "player"));
                    if (--_hull == 0)
                    {
                        FlightEvent(new("defeat", "mission"));
                        return;
                    }
                }
            }
            if (spent) _bolts.RemoveAt(i);
            else _bolts[i] = bolt with { X = x, Y = y };
            if (_won) return;
        }
    }

    private void Destroy(Enemy ship)
    {
        _combo = Math.Min(9, _combo + 1);
        _lastKill = _flightTick;
        _score += _wave == 3 ? 5000 : _combo * 100;
        FlightEvent(new("destroyed", ship.Id));
        if (++_kills % 3 == 2) _shards.Add((ship.X, ship.Y));
        if (--_left != 0) return;
        if (_wave == 3)
        {
            _won = true;
            FlightEvent(new("victory", "mission"));
        }
        else
        {
            _nextWave = _flightTick + 60;
            FlightEvent(new("wave-cleared", "mission"));
        }
    }

    private void Collect()
    {
        for (int i = _shards.Count - 1; i >= 0; i--)
        {
            var (x, y) = _shards[i];
            y -= 4;
            if (Math.Abs(x - _x) <= 44 && Math.Abs(y - _y) <= 32)
            {
                _hull = Math.Min(Hull, _hull + 1);
                _double = _flightTick + 190;
                _pickup = _flightTick;
                _score += 250;
                FlightEvent(new("overdrive", "player"));
                _shards.RemoveAt(i);
            }
            else if (y < -310) _shards.RemoveAt(i);
            else _shards[i] = (x, y);
        }
    }

    public override JsonObject State
    {
        get
        {
            // Keep moving objects inspectable without writing a full particle array every tick.
            uint hash = 2166136261;
            void Mix(int value) => hash = unchecked((hash ^ (uint)value) * 16777619);
            foreach (var b in _bolts) { Mix(b.X); Mix(b.Y); Mix(b.Dx); Mix(b.Dy); }
            foreach (var shard in _shards) { Mix(shard.X); Mix(shard.Y); }
            var objects = new JsonObject
            {
                ["profile"] = new JsonObject
                {
                    ["best"] = _best, ["wins"] = _wins, ["rank"] = _wins > 0 ? "ace" : "pilot",
                    ["enabled"] = Profile.Enabled, ["saved"] = _saved
                },
                ["player"] = new JsonObject
                {
                    ["x"] = _x, ["y"] = _y, ["hull"] = _hull, ["lane"] = _lane, ["deck"] = _deck,
                    ["pulseCooldown"] = Math.Max(0, _pulse + Cooldown - _flightTick),
                    ["shield"] = Math.Max(0, _shield - _flightTick), ["double"] = Math.Max(0, _double - _flightTick)
                },
                ["mission"] = new JsonObject
                {
                    ["flightTick"] = _flightTick, ["seed"] = _flightSeed, ["docked"] = _docked,
                    ["wave"] = _wave, ["remaining"] = _left, ["score"] = _score, ["combo"] = _combo,
                    ["kills"] = _kills, ["victory"] = _won, ["shots"] = _bolts.Count, ["drops"] = _shards.Count,
                    ["projectileHash"] = hash
                }
            };
            foreach (var ship in _ships)
                if (ship.Id != null)
                    objects[ship.Id] = new JsonObject { ["x"] = ship.X, ["y"] = ship.Y, ["hp"] = ship.HP };
            return objects;
        }
    }

    // Cross back for the first shard, then lead the Crown as it banks.
    private static Replay<GameInput> FlightPlan() => new([
        new(38, GameInput.West), new(76, GameInput.West), new(114, GameInput.West),
        new(143, GameInput.East), new(151, GameInput.East), new(180, GameInput.Use),
        new(199, GameInput.East), new(204, GameInput.East), new(245, GameInput.East),
        new(283, GameInput.East), new(390, GameInput.Use), new(484, GameInput.West),
        new(521, GameInput.West), new(565, GameInput.West), new(602, GameInput.Use),
        new(607, GameInput.West), new(655, GameInput.West), new(707, GameInput.West),
        new(814, GameInput.Use), new(828, GameInput.East), new(833, GameInput.East),
        new(916, GameInput.West), new(972, GameInput.East), new(1025, GameInput.Use),
        new(1030, GameInput.East), new(1088, GameInput.East), new(1146, GameInput.East),
        new(1205, GameInput.West), new(1241, GameInput.Use), new(1263, GameInput.West),
        new(1400, GameInput.None)
    ]);
}
