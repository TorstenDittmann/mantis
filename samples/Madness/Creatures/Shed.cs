using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What a shoggoth sheds: a lump the size of a dog that crawls by itself and calls with voices that it has heard. It pulls itself along with two arms that end
/// in hands, because it has seen hands. When it calls, it raises something that is meant to be a head, with two eyes and a jaw that moves. Fire kills it, light holds it off.
/// Acts: "call", "still", or null.
/// </summary>
internal sealed class Shed(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => .8f; public override Style Style => Style.Shed; protected override (float, Vector3) Grey => (.9f, new(.02f, .03f, .02f));
    private static int Seed(string id) { int h = 7; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }
    private readonly ShedMotion _motion = new(Seed(id));

    public override void Tick(World world)
    {
        base.Tick(world); bool fights = Foe && !Dead; string phase = fights ? Fight.Phase : "none";
        _motion.Tick(new(Feet, Yaw, Dead ? "dead" : fights ? Fight.Move : Doing, Since, phase, fights ? Fight.Share : 0, phase != "none" ? Fight.Reach : world.Hero.Eye, world.Hero.Eye, Burning > 0, Shone(world)), at => world.Level.Floor(at, .6f, 1));
    }
    // Whether the beam of the player's torch lies on it.
    private bool Shone(World world) { var to = Feet + new Vector3(0, .3f, 0) - world.Hero.Eye; float far = Exact.Length(to); return world.Hero.Lit && far < 13 && Vector3.Dot(to, world.Hero.Forward) > far * .93f; }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _motion.Jolt(Exact.Length(hit.Way) > 0 ? hit.Way : Vector3.UnitY); return felt; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.Distance(sight.Eye, Feet) > 90) return; if (_motion.Draw(scene, Id, sight.Seconds, sight.Blend, MathF.Max(0, 1 - Vector3.Distance(sight.Eye, Feet) / 14) > 0) is { } light) sight.Lights.Add(light); if (!Dead && Vector3.Distance(sight.Eye, Feet) < 12) sight.Lights.Add(_motion.Edge(sight.Eye));
    }
}

internal readonly record struct ShedIntent(Vector3 Feet, float Yaw, string? Doing, int Since, string Phase, float Share, Vector3 Reach, Vector3 Look, bool Burns, bool Beam = false);

/// <summary>Moves one lump and says where its flesh lies. It is only the picture, no rule reads it.</summary>
internal sealed class ShedMotion(int seed)
{
    private const int Links = 5; private struct Shape { public Vector3 A, B, C, D, E, HandL, HandR, Crown; public float Turn, Wide, Rise, Sink, Grip; }
    private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) }; private readonly Vector3[] _spine = new Vector3[Links]; private readonly Vector3[] _hand = new Vector3[2], _from = new Vector3[2], _to = new Vector3[2]; private readonly float[] _swing = [1, 1];
    private Shape _was, _is; private bool _started; private Vector3 _speed, _jolt, _look; private float _open, _lidWas, _rise, _wide = 1, _hop, _pain, _dead, _burn, _grip = 1; private int _tick = seed * 77; private readonly float _own = seed * .37f % 1;
    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public void Jolt(Vector3 way) { _jolt += Vector3.Normalize(way) * .16f; _pain = 1; }

    public void Tick(in ShedIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; float t = _tick / 60f; _lidWas = _open; _open += ((it.Beam && it.Doing != "dead" ? 1 : 0) - _open) * (it.Beam ? .10f : .05f); var ahead = new Vector3(MathF.Sin(it.Yaw), 0, -MathF.Cos(it.Yaw)); var right = new Vector3(-ahead.Z, 0, ahead.X); _was = _is;
        if (!_started || Vector3.Distance(_spine[1], it.Feet) > 3) { for (int i = 0; i < Links; i++) _spine[i] = it.Feet + ahead * (.34f - i * .27f); for (int s = 0; s < 2; s++) _hand[s] = _from[s] = _to[s] = floor(it.Feet + ahead * .75f + right * (s == 0 ? -.32f : .32f)); _look = it.Look; }
        bool dead = it.Doing == "dead", leaps = it.Doing == "leap", clings = it.Doing == "cling", calls = it.Doing == "call"; float share = it.Share;
        // How it holds itself: it shrinks before a leap, stretches in the air, and spreads out where it lands.
        float wide = 1 + .05f * MathF.Sin(t * 2.3f + _own * 9), hop = 0, reach = .62f, grip = .9f, rise = calls ? Soft(0, 60, it.Since) : it.Doing == "watch" ? .28f : 0; if (dead) rise = 0;
        if (leaps) { if (it.Phase == "windup") { wide = 1 + .22f * share; reach = .62f - .22f * share; rise = .1f; } else if (it.Phase == "strike") { wide = .78f; hop = MathF.Sin(MathF.PI * share) * .75f; reach = 1.0f; grip = 0; } else { wide = 1.28f - .28f * share; reach = .8f; } }
        if (clings) { rise = it.Phase == "windup" ? .5f * share : it.Phase == "strike" ? .6f : .4f * (1 - share); grip = it.Phase == "strike" ? 1 : 0; }
        if (it.Doing is "stagger" or "flee") { wide = .9f; _pain = MathF.Max(_pain, .5f); }
        float quick = it.Phase == "strike" ? .45f : .16f; _wide += (wide - _wide) * quick; _hop += (hop - _hop) * .5f; _rise += (rise - _rise) * (calls ? .07f : .13f); _grip += (grip - _grip) * .25f; _dead += ((dead ? 1 : 0) - _dead) * .045f; _burn += ((it.Burns ? 1 : 0) - _burn) * .08f; _pain = MathF.Max(_burn * .8f, _pain * .955f); _jolt *= .86f; _look = Vector3.Lerp(_look, it.Look, .07f);
        // Whoever is pulled by two arms goes in jerks: the body follows when a hand has got hold.
        var head = it.Feet + ahead * (.34f + .05f * MathF.Sin(t * 5.2f)); _speed = Vector3.Lerp(_speed, (head - _spine[0]) * 60, .1f); _spine[0] = head;
        for (int i = 1; i < Links; i++) { var way = _spine[i] - _spine[i - 1]; way.Y = 0; float far = way.Length(), link = .27f * (leaps && it.Phase == "strike" ? 1.25f : 1); var at = _spine[i - 1] + (far > 1e-4f ? way * (link / far) : -ahead * link); at.Y = floor(at).Y; _spine[i] = Vector3.Lerp(_spine[i], at, .8f); }
        float pace = new Vector2(_speed.X, _speed.Z).Length();
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; var home = it.Feet + ahead * (reach + .30f) + right * side * (.27f + .05f * _own);
            if (dead) { _hand[s] = Vector3.Lerp(_hand[s], floor(_hand[s]) + new Vector3(0, .02f, 0), .1f); continue; }
            if (clings && it.Phase is "strike" or "windup" && clings) { var point = Vector3.Lerp(home + new Vector3(0, .5f, 0), it.Phase == "strike" ? it.Reach + right * side * .14f : home + new Vector3(0, .8f, 0) - ahead * .25f, it.Phase == "strike" ? 1 : share); var arm = point - it.Feet; if (arm.Length() > 1.5f) point = it.Feet + arm * (1.5f / arm.Length()); _hand[s] = Vector3.Lerp(_hand[s], point, .3f); _swing[s] = 1; _to[s] = _hand[s]; continue; }
            if (leaps && it.Phase == "strike") { _hand[s] = Vector3.Lerp(_hand[s], it.Feet + ahead * 1.15f + right * side * .3f + new Vector3(0, .5f + _hop, 0), .35f); _to[s] = _hand[s]; _swing[s] = 1; continue; }
            // A hand stays where it has got hold until the body has passed it. Never both at once.
            if (_swing[s] >= 1) { _hand[s] = _to[s]; var off = _to[s] - floor(home); if ((Vector3.Dot(off, ahead) < -.42f || off.Length() > .62f || _hand[s].Y > floor(_hand[s]).Y + .12f) && _swing[1 - s] > .55f) { _from[s] = _hand[s]; _to[s] = floor(home + ahead * MathF.Min(.34f, pace * .12f)); _swing[s] = 0; } }
            if (_swing[s] < 1) { _swing[s] = MathF.Min(1, _swing[s] + (.045f + .035f * MathF.Min(3, pace))); float w = Soft(0, 1, _swing[s]); _hand[s] = Vector3.Lerp(_from[s], _to[s], w) + new Vector3(0, .26f * MathF.Sin(MathF.PI * w), 0); }
        }
        float R = .27f * _wide * (1 + .12f * _dead), low = (R * .82f + _hop) - _dead * .24f; Vector3 Up(float y) => new(0, y, 0); float beat = MathF.Sin(t * 3.1f + _own * 6) * .025f * (1 - _dead);
        _is = new() { A = _spine[0] + Up(low + .05f + _rise * .26f) + _jolt, B = _spine[1] + Up(low + .05f + beat + _rise * .08f) + _jolt * .7f, C = _spine[2] + Up(low - .01f - beat), D = _spine[3] + Up(low - .08f + _hop * .1f), E = _spine[4] + Up(low - R * .38f), HandL = _hand[0], HandR = _hand[1], Turn = it.Yaw, Wide = R, Rise = _rise, Sink = _dead, Grip = _grip,
            Crown = _spine[0] + Up(low + .20f + .50f * _rise) + ahead * (.10f + .05f * MathF.Sin(t * 1.3f)) + right * (.09f * MathF.Sin(t * .9f + _own * 5)) + _jolt }; if (!_started) _was = _is; _started = true;
    }

    /// <summary>Puts the flesh into the picture and returns the faint light that its eyes throw, or null when it is dead.</summary>
    public LocalLight? Draw(Scene scene, string id, float seconds, float blend, bool near)
    {
        Vector3 L(Vector3 a, Vector3 b) => Vector3.Lerp(a, b, blend); float F(float a, float b) => a + (b - a) * blend; float turn = _is.Turn - _was.Turn; turn = _was.Turn + (turn - MathF.Round(turn / MathF.Tau) * MathF.Tau) * blend; var (sin, cos) = MathF.SinCos(turn); Vector3 ahead = new(sin, 0, -cos), right = new(cos, 0, sin);
        Vector3 a = L(_was.A, _is.A), b = L(_was.B, _is.B), c = L(_was.C, _is.C), d = L(_was.D, _is.D), e = L(_was.E, _is.E), crown = L(_was.Crown, _is.Crown); float r = F(_was.Wide, _is.Wide), rise = F(_was.Rise, _is.Rise), dead = F(_was.Sink, _is.Sink), grip = F(_was.Grip, _is.Grip);
        _flesh.Flow = seconds * .45f + _own * 7; _flesh.Look = new(.38f * (1 - dead), .9f * (1 - .93f * dead)); _flesh.Pain = new(Math.Clamp(_pain, 0, 1) * (1 - dead), 0); _flesh.Gaze = new(_look, .9f); _flesh.Slip = c; _flesh.Begin();
        // The lump is round pieces that grow into each other. No tube is ever seen from its open end.
        const float Bubble = .25f; void Round(Vector3 at, Vector3 way, float wide, float half, float bubbles) { way = Vector3.Normalize(way); _flesh.Limb(new(at - way * half * .18f, way, default, half * 1.18f, wide, wide), true, bubbles); _flesh.Limb(new(at + way * half * .18f, -way, default, half * 1.18f, wide, wide), true, bubbles); }
        Vector3 way; Round(a + ahead * r * .15f, ahead - new Vector3(0, .9f, 0), r * .88f, r * 1.0f, Bubble * .55f); Round((b + c) * .5f, b - c, r * 1.04f, r * 1.45f, Bubble * 1.1f); Round(d, c - d, r * .80f, r * 1.25f, Bubble); Round(e, d - e, r * .48f, r * .95f, Bubble * .8f);
        // An eye as large as a fist that sleeps in the flesh, and opens when a torch finds it.
        if (near)
        {
            float side = _own < .5f ? -1 : 1, lid = F(_lidWas, _open), awake = Soft(.15f, .85f, lid) * (1 - dead); var out_ = Vector3.Normalize(ahead + right * side * .42f + new Vector3(0, .62f, 0)); var at = a + ahead * r * .15f + out_ * r * 1.0f; var to = Vector3.Normalize(Vector3.Lerp(out_, Vector3.Normalize(_look - at), .6f));
            _flesh.Eye(at + to * .020f * awake, to, .088f, .02f + .98f * awake); var up = Vector3.Normalize(Vector3.UnitY - to * to.Y); var beside = Vector3.Cross(to, up);
            for (int l = 0; l < 5; l++)
            {
                float turned = l * 1.257f + .4f * MathF.Sin(l * 4.7f + _own * 9), wide = .078f + .018f * awake, thick = .026f + .012f * MathF.Abs(MathF.Sin(l * 2.9f + _own * 5)); var (ls, lc) = MathF.SinCos(turned); var (ls2, lc2) = MathF.SinCos(turned + 1.6f);
                _flesh.Limb(ShoggothFlesh.Arc(at + (up * lc + beside * ls) * wide + to * .01f, beside * lc - up * ls + to * .4f, at + (up * lc2 + beside * ls2) * wide + to * .004f, thick, thick * .8f, out _), false, .03f, l * 5);
            }
        }
        // What is meant to be a head, on what is meant to be a neck.
        if (rise > .12f) { float k = Soft(.12f, .8f, rise); var foot = a + ahead * r * .1f + new Vector3(0, r * .05f, 0); var chin = Vector3.Lerp(foot, crown, .72f); _flesh.Limb(ShoggothFlesh.Arc(foot, Vector3.Normalize(new Vector3(0, 1, 0) - ahead * .25f), chin, .115f * k + .02f, .060f * k + .01f, out way), false, .13f); 
            // A skull, a jaw that hangs from it and moves as if it spoke, a brow, and two eyes about where it has seen eyes. The cheeks do not match.
            var face = Vector3.Normalize(ahead * 1.0f + new Vector3(0, .12f, 0) + right * (.10f * MathF.Sin(seconds * .9f + _own * 5))); var beside = Vector3.Normalize(Vector3.Cross(face, Vector3.UnitY)); var over = Vector3.Cross(beside, face); float speaks = MathF.Max(0, rise - .55f) / .45f * (.45f + .30f * MathF.Sin(seconds * 9.7f) + .25f * MathF.Sin(seconds * 5.3f + 1)); var skull = chin + (over * .150f + face * .060f) * k;
            Round(skull, over + face * .25f, .098f * k, .135f * k, .055f); Round(skull + (over * .035f + face * .055f) * k, beside, .040f * k, .100f * k, .030f); Round(skull + (over * -.045f + face * .040f - beside * .050f) * k, over, .038f * k, .060f * k, .030f); Round(skull + (over * (-.110f - .055f * speaks) + face * (.078f - .020f * speaks)) * k, face - over * (.15f + .7f * speaks), .050f * k, .085f * k, .035f);
            for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; _flesh.Eye(skull + (over * (s == 0 ? .004f : -.012f) + face * .088f + beside * side * .043f) * k, Vector3.Normalize(face + beside * side * .30f), (s == 0 ? .026f : .019f) * k, (1 - dead) * k * (.62f + .38f * F(_lidWas, _open))); } }
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; var hand = s == 0 ? L(_was.HandL, _is.HandL) : L(_was.HandR, _is.HandR); var shoulder = a + right * side * r * .72f - new Vector3(0, .02f, 0); var span = hand - shoulder; float far = span.Length(); var wrist = hand + new Vector3(0, .055f, 0) - ahead * .05f;
            var elbow = (shoulder + wrist) * .5f + (new Vector3(0, 1, 0) + right * side * .55f) * MathF.Sqrt(MathF.Max(.004f, .115f - far * far * .13f)) * (1 - .8f * dead); _flesh.Limb(ShoggothFlesh.Arc(shoulder - right * side * .06f, Vector3.Normalize(right * side * .8f + new Vector3(0, .6f, 0) + ahead * .3f), elbow, .105f, .066f, out way), false, .11f); _flesh.Limb(ShoggothFlesh.Arc(elbow, way, wrist, .066f, .040f, out var down), false, .08f); if (near) { Round(elbow, way, .072f, .11f, .10f); Round(wrist, down, .046f, .07f, .06f); }
            // The hand: a palm and five fingers. It has counted them.
            var point = Vector3.Normalize(ahead + right * side * .18f + new Vector3(0, -.18f, 0)); var knuckle = wrist + point * .085f; Round(wrist + point * .045f, point, .046f, .075f, .06f); if (!near) continue;
            for (int f = 0; f < 5; f++)
            {
                float fan = (f - 1.8f) * .30f * side * -1; bool thumb = f == 4; var (fs, fc) = MathF.SinCos(thumb ? -side * 1.05f : fan); var across = Vector3.Normalize(Vector3.Cross(point, Vector3.UnitY)); var out_ = Vector3.Normalize(point * fc + across * fs); var root = thumb ? wrist + out_ * .03f : knuckle - point * .01f + across * MathF.Sin(fan) * .055f; float length = (thumb ? .075f : f == 1 ? .115f : f == 3 ? .085f : .105f) * (1 + .5f * _own); float curl = .35f + .8f * grip;
var end = root + (out_ + new Vector3(0, .12f - .34f * curl, 0)) * length; _flesh.Limb(ShoggothFlesh.Arc(root, Vector3.Normalize(out_ + new Vector3(0, .55f, 0)), end, .0175f, .010f, out _), true, .026f);
            }
        }
        _flesh.Draw(scene, id); Matrix4x4 Lump(Vector3 at, float wide, float high) => Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateTranslation(at);
        scene.Batches.Add(new(Shade, [new(Lump(a, r * .95f, r * .9f), Vector4.One), new(Lump((b + c) * .5f, r, r * .9f), Vector4.One), new(Lump(d, r * .75f, r * .7f), Vector4.One)]) { Passes = RenderPass.Shadow, Id = id + "-shade" });
        return dead > .8f ? null : LocalLight.Point(a + ahead * .3f + new Vector3(0, .25f, 0), new Vector3(.25f, .8f, .22f) * .34f * (1 - dead) * (.8f + .2f * MathF.Sin(seconds * 3 + _own * 8)), 3) with { Specular = .4f };
    }
    /// <summary>A little light from behind it, seen from the player, that lies on the wet rim of its back and on nothing else that one would notice.</summary>
    public LocalLight Edge(Vector3 eye) { var away = _is.B - eye; away.Y = 0; away = Vector3.Normalize(away); return LocalLight.Point(_is.B + away * .75f + new Vector3(0, .75f, 0), new Vector3(.42f, .62f, .50f) * .55f, 1.9f) with { Specular = 2.2f, Scatter = 0 }; }
    internal static readonly Mesh Shade = Ball();
    private static Mesh Ball() { const int n = 10, m = 6; var v = new Vertex[(n + 1) * (m + 1)]; var o = new List<uint>(); for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / n); var (b, a) = MathF.SinCos(j * MathF.PI / m); var p = new Vector3(b * c, a, b * s); v[j * (n + 1) + i] = new(p, p, Vector4.One, default); if (i < n && j < m) { uint k = (uint)(j * (n + 1) + i); o.AddRange([k, k + 1, k + n + 1, k + 1, k + n + 2, k + n + 1]); } } return new(v, [.. o]) { Material = new PbrMaterial(Vector4.One, 0, 1) }; }

    [ModuleInitializer]
    internal static void Turntable()
    {
        foreach (var (name, act, pace) in ((string, string?, float)[])[("shed", null, 0), ("shed-crawl", "stalk", 1.6f), ("shed-run", "stalk", 3.4f), ("shed-call", "call", 0), ("shed-leap", "leap", 0), ("shed-cling", "cling", 0), ("shed-dead", "dead", 0)])
        {
            ShedMotion? motion = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                motion ??= new(5); while (done <= tick)
                {
                    int t = done % 104; var (phase, share) = act is not ("leap" or "cling") ? ("none", 0f) : t < 34 ? ("windup", t / 34f) : t < 60 ? ("strike", (t - 34) / 26f) : ("recover", (t - 60) / 44f);
                    motion.Tick(new(new(0, 0, -pace * done / 60f + (act == "leap" ? -1.6f * Math.Clamp((t - 34) / 26f, 0, 1) : 0)), 0, act, done, phase, share, new(0, 1.2f, -1.2f), new(1.5f, 1.4f, -3), false, act is null or "call"), at => at with { Y = 0 }); done++;
                }
                motion.Draw(scene, name, tick / 60f, 1, true);
            }, 1.2f);
        }
    }
}
