using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// A stroke of the brush over the head of whoever the hunter has to talk to next. Whom that is, <see cref="Person"/> gets from the one place that knows the goal. Folk only draws it.
/// It is seen from thirty metres, never gets smaller than one can see, and goes away while that person talks.
/// </summary>
internal static class Needed
{
    private const float Far = 30, Full = 26, Over = .24f, Wide = .16f, Tall = .42f;
    /// <summary>Beyond this many metres it grows with the distance, so that it stays as large in the eye.</summary>
    private const float Keeps = 4.2f;
    /// <summary>Whom the goal needs now, or nothing. It is the id of a soul, or of a handle without its "talk.".</summary>
    private static string Person(ProjectGame w) => Forced != "" ? Forced : Tale.Goals.Shown ? Tale.Goals.Person(w) : "";
    /// <summary>For pictures: NIGHT_STAGE=faces:...:sign puts it over the first of them.</summary>
    internal static string Forced = "";

    // Some are called by their work where one talks to them.
    private static string Body(string person) => person switch { "guard" => "kurobei", "harp" => "setsu", "watch" => "yohei", _ => person };

    /// <summary>Where the goal lies, if it does not name anybody. Whoever has the mouth there is meant.</summary>
    private static Vector3? _there;
    /// <summary>Whether the sign was over somebody in this picture, or would be if they did not talk. The far mark leaves the place to it then.</summary>
    internal static bool Hangs => _found;
    private static string _wanted = "", _shown = "", _meant = "", _voice = ""; private static float _much, _at = -1, _best; private static Vector3 _head, _last; private static bool _found, _quiet;
    /// <summary>Whom to look for in the picture that begins now.</summary>
    public static void Begin(ProjectGame w) { _wanted = w.Chapter == Chapter.Free ? Body(Person(w)) : ""; _there = _wanted == "" && w.Chapter == Chapter.Free && w.Rival == null && Tale.Goals.Shown ? Tale.Goals.Current(w)?.At : null; _voice = w.VoiceTicks > 0 ? w.Voice : ""; _found = false; _best = float.MaxValue; }

    /// <summary>Somebody has been drawn. If it is the one, the sign hangs over this head. Of two with the same face it is the one who goes by the name itself, and then the nearer one.</summary>
    /// <param name="whose">Whose face it is.</param>
    /// <param name="says">What the lips say. Only a line that one hears takes the sign away, and not what somebody mutters.</param>
    public static void Passes(Canvas canvas, string id, string whose, Vector3 crown, string? says)
    {
        if (_there is { } at) { var off = at - (crown - new Vector3(0, .23f, 0)); if (off.X * off.X + off.Z * off.Z > .2f || off.Y is < -.5f or > .65f) return; _meant = id; }
        else if (_wanted == "" || whose != _wanted) return; else _meant = _wanted;
        float far = Vector3.Distance(canvas.Eye, crown) + (id == whose ? 0 : 500); if (far >= _best) return;
        (_best, _found, _head, _quiet) = (far, true, crown, says != null && (Forced != "" || _voice != "" && _voice.Contains(says)));
    }

    private static ShaderMaterial Look(bool through) => Assets.Load(typeof(ProjectGame).Assembly).Surface("folk_needed").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = through ? MaterialBlend.Mix : MaterialBlend.Opaque, Cull = MaterialCull.None, Fog = false, DepthTest = !through, });
    private static Mesh Card(bool through) => new([.. ((Vector2[])[new(-.5f, 0), new(.5f, 0), new(.5f, 1), new(-.5f, 1)]).Select(q => new Vertex(new(q.X, q.Y, 0), Vector3.UnitZ, Vector4.One, new(q.X * Wide * 100, q.Y * Tall * 100 - 2)))], [0, 1, 2, 0, 2, 3]) { Shading = Look(through) };
    private static readonly Mesh Seen = Card(false), Behind = Card(true);
    private static readonly DynamicInstances One = new([new(Matrix4x4.CreateScale(1e-5f), default)]), Two = new([new(Matrix4x4.CreateScale(1e-5f), default)]);

    public static void Draw(Canvas canvas)
    {
        // While the graphics card gets its programs both kinds are drawn once, or the first sign would stop the game for a moment.
        if (ProjectGame.Looking) { var before = canvas.Eye + canvas.Front * 4; foreach (var mesh in (Mesh[])[Behind, Seen]) { var once = ReferenceEquals(mesh, Seen) ? One : Two; once[0] = new(Matrix4x4.CreateScale(Wide, Tall, 1) * Matrix4x4.CreateTranslation(before), new(1, 1, .5f, ReferenceEquals(mesh, Seen) ? 8.7f : 3.7f)); canvas.Scene.Batches.Add(ReferenceEquals(mesh, Seen) ? once.Bind(mesh) : once.Bind(mesh, RenderPass.Transparent)); } return; }
        float dt = canvas.Time - _at; _at = canvas.Time; if (Abs(dt) > .5f) { (_much, _shown) = (_found && !_quiet ? 1 : 0, _meant); dt = 0; }
        // Another one is needed now: the old sign goes first, where it hung, and then the new one comes.
        bool on = _found && !_quiet && (_shown == _meant || _much <= 0); if (on) { _shown = _meant; _last = _head; }
        _much = Math.Clamp(_much + (on ? Max(dt, 0) / .35f : -Max(dt, 0) / .2f), 0, 1); if (_much <= 0) return;
        float far = Vector3.Distance(canvas.Eye, _last), size = Max(1, far / Keeps), share = _much * Math.Clamp((Far - far) / (Far - Full), 0, 1); if (share <= .004f) return;
        var at = _last + new Vector3(0, Over + .02f * Sin(canvas.Time * 2.3f), 0); var to = canvas.Eye - at; to.Y = 0; if (to.LengthSquared() < 1e-4f) return; to = Vector3.Normalize(to); var side = Vector3.Cross(Vector3.UnitY, to);
        var place = new Matrix4x4(side.X * Wide * size, 0, side.Z * Wide * size, 0, 0, Tall * size, 0, 0, to.X, 0, to.Z, 0, at.X, at.Y, at.Z, 1);
        // It is ink on paper and no lamp, but it has the same brightness by day and by night. One step of the picture is about a thousandth of the distance.
        float white = 1.0f * Pow(2, -(canvas.Scene.HdrExposure ?? 0)), step = far / size * .115f; Vector4 Paint(float much, float edge) => new(share * much, white, step, edge);
        // Behind a wall or a post near by one still sees where it is, faintly.
        float hidden = .30f * Math.Clamp((16 - far) / 3, 0, 1);
        if (hidden > 0) { Two[0] = new(place, Paint(hidden, 3.7f)); canvas.Scene.Batches.Add(Two.Bind(Behind, RenderPass.Transparent) with { Id = "needed-behind" }); }
        One[0] = new(place, Paint(1, 8.7f)); canvas.Scene.Batches.Add(One.Bind(Seen) with { Id = "needed" });
    }
}
