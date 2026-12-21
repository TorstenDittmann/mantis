using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static MantisProject.Models;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private const int Cyan = 0x47faff, Amber = 0xffc356, Pink = 0xff416b, White = 0xf3fbff;
    private readonly Dictionary<Mesh, List<Instance>> _layers = [];
    private Scene? _scene;
    private Matrix4x4 _screen;
    private readonly Vector3[] _stars = new Vector3[270];
    private int? _skySeed;
    // How far the picture is through the last flight tick, and the flight time it shows. A docked flight stands still.
    private float _part, _time;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _part = _flew ? blend : 1;
        _time = _flightTick - 1 + _part;
        _scene ??= new Scene { Texture = Sky.Paint() };
        _scene.Batches.Clear();
        float height = Math.Max(720, 1080 / aspect);
        float orbit = MathF.Sin(yaw) * .64f;
        Vector3 eye = new(1100 * MathF.Sin(orbit), -660, 1100 * MathF.Cos(orbit));
        _scene.ViewProjection = is3D
            ? CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) *
              CreatePerspectiveFieldOfView(2 * MathF.Atan(height / 2560), aspect, 60, 3000)
            : CreateLookAt(new(0, 0, 1200), Vector3.Zero, Vector3.UnitY) *
              CreateOrthographic(height * aspect, height, 60, 3000);
        Invert(_scene.ViewProjection, out var inverse);
        float width = Math.Max(700, 720 * aspect);
        float h = width / aspect;
        _screen = CreateScale(2 / width, 2 / h, 1) * inverse;

        Starfield(width, h);
        Flush();
        Fleet();
        // The transparent parts of a glow write depth. Draw the ships before foreground light.
        Flush();
        Fire();
        Flush();
        Hud(width, h);
        Flush();
        return _scene;
    }

    private void Add(Mesh mesh, Matrix4x4 model, Vector4 tint)
    {
        if (!_layers.TryGetValue(mesh, out var batch))
            _layers.Add(mesh, batch = []);
        batch.Add(new Instance(model, tint));
    }

    private void Flush()
    {
        foreach (var (mesh, group) in _layers)
        {
            if (group.Count == 0) continue;
            _scene!.Add(mesh, group.ToArray());
            group.Clear();
        }
    }

    private void Billboard(Mesh mesh, float x, float y, float depth, float w, float h, Vector4 color, float slant = 0)
    {
        var model = CreateScale(w, h, 1);
        model.M21 = slant * h;
        Add(mesh, model * CreateTranslation(x, y, depth) * _screen, color);
    }

    private void Starfield(float w, float h)
    {
        if (_skySeed != _flightSeed)
        {
            var rng = new Random(_flightSeed);
            for (int i = 0; i < _stars.Length; i++)
                _stars[i] = new(rng.NextSingle(), rng.NextSingle(), rng.NextSingle());
            _skySeed = _flightSeed;
        }
        Billboard(Sky.Background, 0, 0, .9998f, w, h, Vector4.One);
        foreach (var s in _stars)
        {
            float x = (s.X - .5f) * w;
            float y = (.5f - (s.Y + _time * (.00045f + s.Z * s.Z * .003f)) % 1) * h;
            float size = .7f + 1.2f * s.Z;
            Billboard(Sky.Solid, x, y, .998f, size, size + 5 * MathF.Pow(s.Z, 9), Ink(0xb9defe, .21f + .58f * s.Z));
            if (s.Z < .945f) continue;
            Billboard(Sky.Glow, x, y, .997f, 28, 33, Ink(Cyan, .34f));
            Billboard(Sky.Solid, x, y, .996f, 7, 1.5f, Ink(White, .78f));
        }
    }

    private void Beam(float x, float y, float z, float w, float h, int color, float alpha = 1, float angle = 0) =>
        Add(Sky.Solid, CreateScale(w, h, 1) * CreateRotationZ(angle) * CreateTranslation(x, y, z), Ink(color, alpha));

    private void Halo(float x, float y, float z, float w, float h, int color, float alpha = 1) =>
        Add(Sky.Glow, CreateScale(w, h, 1) * CreateTranslation(x, y, z), Ink(color, alpha));

    private void Fleet()
    {
        for (int lane = -3; lane <= 3; lane++)
        {
            float x = lane * Lane;
            Beam(x, -263, -5, 33, 3, lane == _lane ? White : 0x9eb6ff, lane == _lane ? .9f : .45f);
            for (int j = 0; j < 11; j++)
                Beam(x, -231 + j * 43, -9, 1.5f, 12, Cyan, lane == _lane ? .24f : .085f);
        }

        float px = float.Lerp(_lastX, _x, _part), py = float.Lerp(_lastY, _y, _part);
        float bank = float.Lerp(_lastBank, _bank, _part);
        float t = _time * .06f;
        for (int i = 0; i < _ships.Length; i++)
        {
            ref var ship = ref _ships[i];
            if (ship.HP <= 0) continue;
            bool boss = _wave == 3;
            var (x, y) = At(ship);
            Halo(x, y, -40, boss ? 600 : 161, boss ? 290 : 133, Pink, .64f);
            int offset = boss ? 104 : 23;
            for (int side = -1; side <= 1; side += 2)
            {
                float flame = 30 + 6 * MathF.Sin(t + i);
                Halo(x + side * offset, y + (boss ? 57 : 19), -35, boss ? 74 : 27, flame * 2, 0xff3566);
            }
            var model = CreateRotationY(MathF.Sin(t + i * .6f) * (boss ? .07f : .18f)) * CreateTranslation(x, y, 0);
            var tint = i >= 7 ? Ink(0xdd85ff) : Vector4.One;
            Add(boss ? Crown : Raider, model, ship.Flash > _flightTick ? tint * 1.8f : tint);
        }

        float phase = Math.Max(0, _time - _pulse) / 41;
        if (phase < 1) Orbit(px, py, 2, phase * 482 + 10, 72, t, Cyan, 1 - phase);
        if (_hull == 0) return;
        for (int side = -1; side <= 1; side += 2)
        {
            int engine = _wins > 0 || _flightTick < _double ? Amber : Cyan;
            float x = px + side * 15, y = py - 26;
            Halo(x, y - 8, -6, 87, 160, engine);
            Halo(x, y - 6, -4, 17, 74 + 11 * MathF.Sin(t * 3), White);
            Beam(x, y - 4, 0, 6, 12, White, .9f);
        }
        if (_shield > _flightTick)
            Orbit(px, py, -8, 55, 26, t * .55f, _flightTick - _hit < 36 ? Pink : Cyan);
        Halo(px, py, -25, 167, 167, Cyan, .58f);
        Add(Fighter, CreateRotationY(bank * .047f) * CreateRotationZ(bank * -.014f) *
            CreateTranslation(px, py, 0), _flightTick - _hit < 7 ? Ink(Pink) : Vector4.One);
    }

    private (float X, float Y) At(in Enemy ship) =>
        (float.Lerp(ship.LastX, ship.X, _part), float.Lerp(ship.LastY, ship.Y, _part));

    private void Orbit(float x, float y, float z, float r, int n, float angle, int color, float alpha = 1)
    {
        for (int j = 0; j < n; j++)
        {
            float a = angle + j * MathF.Tau / n;
            Beam(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, z, 2.4f, 4 * r / n, color, alpha, a);
        }
    }

    private void Fire()
    {
        if (_wave == 3 && _ships[0].HP > 0)
        {
            var (x, y) = At(_ships[0]);
            Halo(x, y, 34, 146, 146, Amber, .54f);
            Orbit(x, y, 37, 44, 14, _time * .009f, Amber);
        }
        foreach (var bolt in _bolts)
        {
            float x = bolt.X - bolt.Dx * (1 - _part), y = bolt.Y - bolt.Dy * (1 - _part);
            if (bolt.Dy > 0)
            {
                int color = _flightTick < _double ? Amber : Cyan;
                Halo(x, y, 1, 42, 98, color);
                Beam(x, y, 4, 5, 25, color);
                Beam(x, y + 1, 5, 2, 18, White);
            }
            else
            {
                Halo(x, y, 23, 68, 68, Pink, .94f);
                Beam(x, y, 24, 13, 13, Pink, angle: .785f);
                Beam(x, y, 25, 7, 7, 0xffed9d, angle: .785f);
            }
        }

        foreach (var shard in _shards)
        {
            float x = shard.X, y = shard.Y + 4 * (1 - _part);
            Halo(x, y, 14, 104, 104, 0x21ffa4);
            Orbit(x, y, 22, 19, 8, _time * .064f, 0x54ffb8);
            Beam(x, y, 23, 18, 5, 0xaaffd9);
            Beam(x, y, 23, 5, 18, 0xaaffd9);
        }
        foreach (var burst in _sparks)
        {
            float age = Math.Max(0, _time - burst.Born) / 32;
            int color = burst.Friendly ? Pink : Amber;
            Halo(burst.X, burst.Y, 40, 169, 169, color, 1 - age);
            for (int j = 0; j < 9; j++)
            {
                float a = j * 2.4f + burst.Born;
                float r = age * (52 + 7 * j);
                Beam(burst.X + MathF.Cos(a) * r, burst.Y + MathF.Sin(a) * r,
                    41, 15 * (1 - age), 3, j % 2 == 0 ? White : color, 1 - age, a);
            }
        }
    }

    private void Label(string text, float x, float y, float size, int color, float slant = 0)
    {
        float advance = size * 6.5f;
        x -= (text.Length - 1) * advance / 2;
        foreach (char ch in text)
        {
            int index = Sky.Alphabet.IndexOf(ch);
            if (index != -1)
                Billboard(Sky.Glyphs[index], x, y, .01f, 5 * size, 7 * size, Ink(color), slant);
            x += advance;
        }
    }

    private void Hud(float w, float h)
    {
        float left = 36 - w / 2, top = h / 2 - 39;
        void Strip(float x, float y, float width, float height, int color, float alpha = 1, float slant = 0, float depth = .024f) =>
            Billboard(Sky.Solid, x, y, depth, width, height, Ink(color, alpha), slant);

        Strip(0, top, w, 78, 0x060c28, .67f, depth: .05f);
        Strip(0, top - 39, w, 1, 0x728dff, .32f);
        for (int j = 0; j < 3; j++) Strip(left + 7 + j * 10, top, 6, 14 + j * 7, Cyan, 1, .34f);
        Label("STARFALL", left + 123, top, 3, White, .21f);
        Label(_wave == 3 ? "THE CROWN" : $"WAVE 0{_wave} / 03", 0, top + 7, 2, _wave == 3 ? Amber : White);
        float progress = _wave == 3 ? _ships[0].HP / (float)CrownHealth : _left / (_wave == 1 ? 7f : 11f);
        Strip(0, top - 13, 144, 5, 0x434770, depth: .03f);
        if (progress > 0) Strip((progress - 1) * 72, top - 13, progress * 144, 5, Pink);
        Label("SCORE", -left - 37, top + 14, 1.7f, 0x8cabe1);
        Label(_score.ToString("D7"), -left - 68, top - 8, 3, White);
        if (_combo > 1) Label($"X{_combo}", -left - 172, top - 8, 2.5f, Amber, .2f);

        Label("HULL", left + 23, -top + 1, 2, White);
        for (int j = 0; j < Hull; j++)
            Strip(left + 78 + j * 21, -top + 1, 15, 19, j < _hull ? (_flightTick - _hit < 25 ? Pink : Cyan) : 0x343451, 1, .23f);
        Label("PULSE", -left - 158, -top + 1, 2, White);
        int charge = Math.Min(Cooldown, _flightTick - _pulse);
        for (int j = 0; j < 12; j++)
            Strip(-left - 107 + j * 9, -top + 1, 6.5f, 17, (j + 1) * Cooldown <= charge * 12 ? Amber : 0x53415a, 1, .21f);
        if (_docked)
        {
            Strip(0, 0, w, h, 0x090a24, .71f, depth: .017f);
            Label("DOCKED", 0, 57, 6, Cyan, .18f);
            Label(_saved ? "FLIGHT SAVED" : Profile.Enabled ? "SAVE FAILED / KEEP OPEN" : "SESSION ONLY",
                0, 4, 2.4f, _saved ? White : Amber);
            Label("SPACE RESUME   /   UP NEW FLIGHT", 0, -51, 2.4f, White);
        }
        else if (IsComplete)
        {
            Strip(0, 0, w, h, 0x090a24, .61f, depth: .017f);
            Label(_won ? "SECTOR CLEAR" : "SIGNAL LOST", 0, 18, 6, _won ? Cyan : Pink, .18f);
            Label($"SCORE {_score:D7}   /   BEST {_best:D7}", 0, -37, 2.5f, White);
            if (Profile.Enabled && !_saved) Label("SAVE FAILED", 0, -83, 2.2f, Pink);
            else if (_won) Label(_wins == 1 ? "ACE RANK UNLOCKED" : $"ACE   /   {_wins} WINS", 0, -83, 2.2f, Amber);
        }
        else if (_nextWave != 0) Label("WAVE CLEAR", 0, 35, 4, Cyan, .18f);
        else if (_flightTick < _double)
            Label(_flightTick - _pickup < 40 ? "POWER UP" : "OVERDRIVE", 0, -top + 1, 2, 0x5cffb6);
        else if (_deck == 0)
            Label("DOWN TO DOCK", 0, -top + 1, 1.8f, 0x9abced);
    }
}
