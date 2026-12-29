global using System.Numerics;
global using Mantis.Rendering;
global using Mantis.Game;
global using static System.MathF;
global using static System.Numerics.Matrix4x4;
using Mantis.Core;
using System.Text.Json.Nodes;

public partial class Film : Game
{
    public override string Title => "First Light";
    public override bool Cinematic => true;
    public const int End = 36 * 60;
    // The scripted camera ends, the simulation continues at the overlook.
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([new(End, GameInput.None)]);
    public override JsonObject State => new() { ["tick"] = Tick, ["z"] = feet.Z, ["dawn"] = dawn };
    public float time, dawn, fade, focus, aperture;
    Vector3 feet, eye, aim, sun;
    float angle, walking, phase, fov;
    public static float S(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static Vector3 Y = Vector3.UnitY, X = Vector3.UnitX, Z = Vector3.UnitZ;
    static Vector3 L(Vector3 a, Vector3 b, float u) => Vector3.Lerp(a, b, u);
    Vector3[] initial = [], previous = [];
    protected override void OnReset()
    {
        canBlend = false; Direct(); Listen();
        if (jumping) return;
        Rig();
        if (initial.Length == 0)
        {
            ResetCloth();
            initial = (Vector3[])cloth.Clone();
            previous = (Vector3[])old.Clone();
        }
        else
        {
            ResetInertia();
            initial.CopyTo(cloth, 0);
            previous.CopyTo(old, 0);
        }
    }
    bool jumping;
    public void Jump(int t)
    {
        jumping = true; Reset(); while (Tick < t) Step(); jumping = false; Rig(); ResetCloth();
    }
    readonly Vector3[] pastStep = new Vector3[W * N + Guides * Steps], preview = new Vector3[W * N + Guides * Steps];
    bool canBlend;
    protected override void OnTick(GameInput input)
    {
        Direct();
        Listen();
        if (jumping) return;
        Footfall();
        cloth.CopyTo(pastStep, 0); canBlend = true;
        Rig(); StepCloth();
    }
    // Sample the timeline at presentation time, between two fixed physics steps.
    // Keep the interpolation out of solver history and test contacts at the sampled pose.
    public Scene Sample(float progress, float aspect)
    {
        if (!canBlend || progress >= 1) return View(aspect);
        Direct((Tick - 1 + progress) / 60f);
        Rig();
        var state = cloth;
        for (int i = 0; i < state.Length; i++) preview[i] = L(pastStep[i], state[i], progress);
        cloth = preview;
        Constrain(false);
        var view = View(aspect);
        cloth = state;
        // Leave the presentation fields at the current tick, so a snapshot never sees a drawn frame.
        Direct(); Rig();
        return view;
    }
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => Sample(blend, aspect);
    const float Speed = .916f, Cadence = 1.36f, StopAt = 18.5f;
    static float Advance(float t)
    {
        const float half = .88f;
        if (t < StopAt - half) return Speed * (StopAt - t);
        float u = Math.Clamp((t - StopAt + half) / (2 * half), 0, 1);
        return Speed * 2 * half * (.5f - u + u * u * u - .5f * u * u * u * u);
    }
    // The arc and straight section share both a tangent and a constant travel speed.
    static Vector3 PathAt(float t, out float heading)
    {
        const float radius = 2.26f;
        float arc = Max(0, 10 - t) * Speed;
        heading = Min(PI * .5f, arc / radius);
        return V(radius * (Cos(heading) - 1) - Max(0, arc - radius * PI * .5f), 0,
            Advance(Max(10, t)) + radius * Sin(heading));
    }
    void Direct(float? seconds = null)
    {
        float t = time = seconds ?? Tick / 60f;
        float entry = S(5.5f, 10, t);
        walking = 1 - S(17.62f, 19.38f, t);
        feet = PathAt(t, out angle);
        phase = (t - StopAt) * PI * Cadence;
        dawn = S(18, 29, t); fade = 1;
        sun = Vector3.Normalize(L(V(-.64f, .42f, -1), V(-.105f, -.012f + .137f * S(26, 33, t), -1), dawn));
        aperture = 0;
        if (waterfall) t = 25.35f;
        if (t < 10)
        {
            eye = L(V(.42f, 1.15f, 23), V(1.23f, 1.41f, 11.83f), t / 10);
            aim = L(V(-.88f, 3.6f, 11), V(.08f, 1.11f, 7.6f), S(0, 10, t));
            fov = 48 - 10 * S(0, 10, t); focus = 7 - 3 * entry; aperture = .22f;
        }
        else if (t < 20)
        {
            float a = float.Lerp(2.12f, 1.28f, S(10, 17, t)) - .84f * S(16, 20, t);
            float d = 3.93f - 1.93f * S(11, 14.7f, t) + .94f * S(15, 20, t);
            eye = feet + V(d * Sin(a), 1.14f + .38f * S(11, 14.7f, t) - .25f * S(16, 20, t), d * Cos(a));
            aim = feet + V(0, .94f + .51f * S(11, 14.7f, t) - .17f * S(16, 20, t), -.21f);
            if (boots && t < 18)
            {
                float u = 1 - S(15, 18, t);
                eye = L(eye, feet + V(1.06f, .265f, -.23f), u);
                aim = L(aim, feet + V(.07f, .228f, -.061f), u);
                d = float.Lerp(d, 1.02f, u);
            }
            focus = d; aperture = .69f - .49f * S(17, 20, t); fov = 36;
        }
        else if (t < 27)
        {
            float u = S(20, 27, t);
            // A forward crane clears the crown before banking along the brink.
            eye = V(1.25f - 16.83f * u * u, 1.27f + 9.52f * u, 2.66f - 13.3f * u + 2.16f * u * u);
            float az = float.Lerp(-.411f, .562f, S(0, .94f, u));
            float pitch = .0035f - .758f * S(0, .44f, u) + .179f * S(.45f, 1, u);
            aim = eye + V(Sin(az) * Cos(pitch), Sin(pitch), -Cos(az) * Cos(pitch)) * (3.13f + 37 * u);
            fov = 36 + 19 * S(.03f, .75f, u); focus = 3.1f + 39 * S(.11f, .49f, u);
        }
        else
        {
            float u = S(27, 32.8f, t);
            eye = L(V(-.19f, .49f, 5.35f), V(.25f, .87f, 9.75f), u);
            aim = L(V(0, 1.36f, 0), V(0, 2.67f, 0), u);
            fov = 39 + 12 * u; focus = eye.Z;
        }
    }
    // Viewers may drag to turn around the shot's target and scroll to move closer or further.
    public override bool Orbits => true;
    public bool boots, waterfall;
    public Scene scene = new();
    public Dictionary<Mesh, int> kinds = new();
    List<Batch> place = new();
    Assets assets = Assets.Load(typeof(Film).Assembly);
    Random rand = new(191);
    float R(float a = 0, float b = 1) => float.Lerp(a, b, rand.NextSingle());
    static Vector4 C(float r, float g, float b) => new(r, g, b, 1);
    static Instance one = new(Identity, Vector4.One);
    void Add(Mesh m, int kind, Instance[] instances)
    {
        kinds[m] = kind; place.Add(new(m, instances));
    }
    public Film() { BuildForest(); Hero(); }
    static Vector3 radial(float a) => V(Sin(a), 0, Cos(a));
    // Give the walking shot enough horizontal room to follow the knight through
    // the bend even when the player is in a tall window.
    float FieldOfView(float aspect) => 2 * Atan(Min(1.08f, Tan(fov * PI / 360) * Max(1, 1.22f / aspect)));

    Scene View(float aspect)
    {
        Vector3 from = eye;
        if (ViewerOrbit != default)
        {
            var offset = eye - aim;
            float yawAngle = Atan2(offset.X, offset.Z) - ViewerOrbit.Yaw;
            float pitch = Math.Clamp(Asin(offset.Y / offset.Length()) + ViewerOrbit.Pitch, -1.46f, 1.46f);
            // At maximum zoom the original orbit put the near plane inside
            // the shoulder plates. The ground also rises on either side of the path.
            float distance = Max(.81f, offset.Length() * Exp(ViewerOrbit.Zoom));
            from = aim + distance * (Cos(pitch) * radial(yawAngle) + Sin(pitch) * Y);
            float ground = H(from.X, from.Z) * S(-.5f, 0, from.Z - Edge(from.X));
            from.Y = Max(.18f + ground, from.Y);
        }
        scene.ViewProjection = new CameraPose(from, aim, FieldOfView(aspect)).ViewProjection(aspect, .06f, 350);
        Present(from, aspect);
        Pose();
        return scene;
    }
    static Mesh Grid(int w, int h, Func<float, float, Vector3> fn)
    {
        Vertex[] v = new Vertex[(w + 1) * (h + 1)]; List<uint> ids = [];
        for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++)
        {
            float u = (float)i / w, t = (float)j / h;
            uint a = (uint)(j * (w + 1) + i), b = a + (uint)w + 1;
            var p = fn(u, t); var n = Vector3.Normalize(Vector3.Cross(fn(u + .0001f, t) - p, fn(u, t + .0001f) - p));
            v[a] = new(p, n, Vector4.One, new(u, t));
            if (i < w && j < h) ids.AddRange([a, a + 1, b, b, a + 1, b + 1]);
        }
        return new(v, ids.ToArray());
    }
}
