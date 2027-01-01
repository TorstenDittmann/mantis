using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// The picture of everybody who has a body of their own. Whoever moves people about says where they are and what they look at, and the rest is done here:
/// steps, breath, faces, lips. Nothing in the game reads it.
/// </summary>
internal static class People
{
    /// <summary>One person at one moment. Look is where the eyes go, in the world, or null when they rest. Says is what is being said, begun Since seconds ago. Bow leans the back forward, in radians.</summary>
    internal readonly record struct Moment(string Id, Vector3 Feet, Vector3 Ahead, Vector3? Look = null, bool Sits = false, string? Says = null, float Since = 0, float Bow = 0, float Still = 0, bool Asleep = false, float Lift = 0, float Lean = 0, bool One = false, float Nod = 0, bool Holds = false, bool Barefoot = false, float Speed = 0, float Grip = 0, float Clings = 0, float Cheek = 0, float Lets = 0, float Feels = 0, bool Ragged = false, bool Lamp = false, float Twist = 0, bool Bathes = false, bool Within = false, Work Does = Work.None, float? Beat = null, Vector3? Takes = null, float Took = 0, bool Glides = false, float Years = 0, bool Headless = false, Action<Stance>? Stance = null, float Treads = 1, bool Soaked = false, float Marches = 0, bool Hears = false, bool Idles = true, bool Keeps = false, float Pain = 0);

    /// <summary>How far from the middle of a trunk of this thickness the feet of somebody are who clings to it. Clings is that thickness, Cheek the side on which the face looks out: 1 is left. Lets goes to 1 when somebody lets go and stands, and Feels when a foot and a hand look for a hold further down.
    /// Lamp puts a small paper lantern on a stick into the right hand of whoever stands or walks. Twist turns the head so far that no neck could, in radians to the left, while the shoulders stay: 2.27 are 130 degrees.
    /// Takes is a place in the world to which both hands of somebody who stands go out, as if to hold what is there, and Took how far they are on the way, from 0 to 1. Hears listens to somebody else than you, and nods. Glides makes no steps. Marches makes them without getting anywhere, in metres a second. Soaked has hair that never dries.
    /// Bathes puts somebody into hot water: Feet is then the place on its surface where they sit. Within leaves the straw hat at the door.
    /// Does is what the hands do, and Beat where they are in it, in turns: at each whole number a stick hits. Without it everybody keeps a rhythm of their own.
    /// Headless leaves the head to somebody else, for whom it is somewhere else.
    /// Years is how much of old age is in the back and the knees, from 0 to 1, whatever the face says.</summary>
    /// <summary>Keeps lets somebody without such a thing have a stick or a bundle, or sit on the heels, see <see cref="Postures"/>. Idles gives whoever has nothing else to do the thing they always do, see <see cref="Chores"/>. Whoever tells a scene in which that would be wrong says no.</summary>
    internal static float Off(float trunk) => trunk + .15f;

    private sealed class Seen(string id)
    {
        public readonly Likeness Body = new(id); public readonly int Seed = id.Sum(c => c); public Mien? Up, Down; public Vector3 Was; public float Step, Far, Turn, At = -1, Low, Still, Sleep, Lift, Lean, Hang, Knew = -1, Turned, Rest = 1, Met, Came = 1, Low_; public Posture? Stands; public Temper Feels; public Posture Stood; public Vector3 Faced, Pull; public readonly Greets.State Greet = new(); public Rain.Cover? Over;
    }
    private static readonly Dictionary<string, Seen> Known = [];
    private static string _voice = ""; private static float _voiceAt;

    /// <summary>Where the hips are of somebody who was drawn in this picture, for what hangs in the belt. A sword goes through it at Likeness.Sash.</summary>
    public static Matrix4x4 Waist(string id) => Known.TryGetValue(id, out var seen) ? seen.Body.Waist : Matrix4x4.CreateTranslation(0, -1000, 0);
    /// <summary>What somebody who was drawn in this picture could hold, as a place in the world.</summary>
    public static Matrix4x4 Held(string id) => Known.TryGetValue(id, out var seen) ? seen.Body.Held : Matrix4x4.CreateTranslation(0, -1000, 0);
    /// <summary>Where somebody's body is, and what their hands hold, as they were last drawn.</summary>
    public static Matrix4x4 Place(string id) => Known.TryGetValue(id, out var seen) ? seen.Body.Place : Matrix4x4.CreateTranslation(0, -1000, 0);
    public static (Matrix4x4 Left, Matrix4x4 Right) Tools(string id) => Known.TryGetValue(id, out var seen) ? seen.Body.Tools : (Matrix4x4.CreateTranslation(0, -1000, 0), Matrix4x4.CreateTranslation(0, -1000, 0));
    /// <summary>Where a wrist is of somebody who was drawn in this picture.</summary>
    public static Vector3 Hand(string id, bool left) => Known.TryGetValue(id, out var seen) ? seen.Body.Wrist(left) : new(0, -1000, 0);
    /// <summary>What somebody carries on the back, see <see cref="Likeness.Back"/>.</summary>
    public static Matrix4x4 Back(string id) => Known.TryGetValue(id, out var seen) ? seen.Body.Back : Matrix4x4.CreateTranslation(0, -1000, 0);
    public static bool Has(string id) => Likeness.Names.Contains(Whose(id)) && Likeness.Here(Whose(id));
    /// <summary>“sada/broom” is somebody else far down the street who has the face and the clothes of Sada.</summary>
    private static string Whose(string id) => id.IndexOf('/') is > 0 and var i ? Whose(id[..i]) : id switch { "monk-broom" => "donen", "monk-cook" => "tenzo", "monk-old" => "rosen", "monk-boy" => "shoan", "monk-1" or "monk-3" or "monk-5" => "eko", "monk-2" or "monk-4" => "gyoku", _ => id };

    /// <summary>Where a conch is that somebody blows: its mouthpiece, with +Z out of the mouth and +Y up. In metres.</summary>
    public static Matrix4x4 Conch(string id) => Known.TryGetValue(id, out var seen) ? Matrix4x4.CreateRotationY(.42f) * Matrix4x4.CreateRotationX(.30f) * Matrix4x4.CreateRotationY(seen.Turn) * Matrix4x4.CreateTranslation(seen.Body.Mouth) : Matrix4x4.CreateTranslation(0, -1000, 0);
    /// <summary>The pole of a boat in the hands of whoever does <see cref="Work.Poles"/>, as a place in the world: its lower end is the middle, and +Z goes up along it. The water answers where it goes in.</summary>
    public static Matrix4x4 Pole(string id) => Known.TryGetValue(id, out var seen) ? Works.Poled(seen.Body.Beat) * seen.Body.Place : Matrix4x4.CreateTranslation(0, -1000, 0);
    // What the eyes are on while the hands work, how far the back bends over it, and how many turns it takes in a second.
    private static (Vector3 On, float Bow, float Pace) Busy(Work does) => does switch { Work.Mends => (new(.02f, .36f, .30f), .16f, .40f), Work.Whisks => (default, .10f, 3.1f), Work.Sips => (default, 0, .3f), Work.Eats => (new(.04f, .42f, .34f), .08f, .17f), Work.Straps or Work.Shoulders => (default, 0, 0), Work.Carves => (new(-.02f, .36f, .34f), .20f, .95f), Work.Forges => (new(-.02f, .46f, .46f), .16f, 1.5f), Work.Drums => (default, .05f, 2.4f), Work.Beats => (default, .03f, 2.1f), Work.Claps => (default, .02f, 1.7f), Work.Clappers => (default, .04f, 1.3f), Work.Poles => (default, 0, .25f), Work.Sews => (new(.03f, .36f, .28f), .16f, .34f), Work.Sweeps => (new(-.10f, 0, .62f), .16f, .42f), Work.Leans => (default, .06f, .1f), Work.Rakes => (new(0, 0, .95f), .16f, .33f), Work.Stirs => (new(0, .40f, .75f), .15f, .20f), Work.Pastes => (new(0, .45f, .32f), .14f, .22f), Work.Wets => (default, 0, .30f), Work.Broom => (new(-.10f, 0, .66f), .12f, .24f), Work.Heels => (new(0, 0, 1.3f), -.03f, .1f), Work.Edge => (default, .05f, .1f), Work.Beads => (default, .05f, .55f), Work.Hush => (default, .03f, .1f), _ => (default, 0, .2f) };

    /// <summary>
    /// The bodies of those who will soon be met, as pieces of work, so that no picture has to wait for them. On a computer they are made beside the game, in a browser one in every few pictures.
    /// Say how each is dressed there, as <see cref="Moment.Bathes"/> and <see cref="Moment.Within"/> do, and whether they sit. Who does both is named twice.
    /// </summary>
    public static IEnumerable<Action> Ahead(params (string Id, Likeness.Kind Dressed, bool Sits)[] who)
    {
        foreach (var (id, dressed, sits) in who) if (Has(id)) foreach (var piece in Likeness.Ahead(Whose(id), dressed, sits)) yield return piece;
        foreach (var (id, _, _) in who) foreach (var piece in Chores.Ahead(Whose(id))) yield return piece; foreach (var piece in Dusk.Ahead()) yield return piece; foreach (var piece in Rain.Ahead()) yield return piece;
    }

    private static readonly Dictionary<(string, Likeness.Kind, bool), Task> Made_ = [];
    /// <summary>
    /// Whoever comes into sight is made beside the game, and is left out for these few pictures. Whoever stands right before you is made at once.
    /// From near by the other posture comes too, so that nothing stops when they sit down or get up.
    /// </summary>
    private static bool Made(Canvas canvas, in Moment now)
    {
        if (OperatingSystem.IsBrowser() || Show.Still) return true; string who = Whose(now.Id); var dressed = now.Bathes ? Likeness.Kind.Bathing : now.Soaked ? Likeness.Kind.Soaked : now.Within ? Likeness.Kind.Within : Likeness.Kind.Out; float far = Vector3.Distance(canvas.Eye, now.Feet);
        Task Of(bool sits)
        {
            if (Made_.TryGetValue((who, dressed, sits), out var comes)) { if (comes.IsFaulted) comes.GetAwaiter().GetResult(); return comes; }
            return Made_[(who, dressed, sits)] = Backstage.Run(() => { foreach (var piece in Likeness.Ahead(who, dressed, sits)) piece(); });
        }
        bool ready = Of(now.Sits).IsCompleted; if (ready && far < 30 && dressed != Likeness.Kind.Bathing) Of(!now.Sits); return ready || far < 9 && (Backstage.Sudden || far < 4);
    }

    /// <summary>Draw somebody, or say that nobody of this name has a body yet.</summary>
    public static bool Draw(Canvas canvas, in Moment given)
    {
        var now = given; if (now.Bathes && Has(now.Id)) now = now with { Feet = now.Feet - new Vector3(0, Likeness.Deep(Whose(now.Id)), 0), Barefoot = true };
        if (!Has(now.Id)) return Likeness.Names.Contains(Whose(now.Id)); if (!canvas.Sees(now.Feet, 2, 120)) return true;
        if (!Made(canvas, now)) return true;
        if (!Known.TryGetValue(now.Id, out var seen)) Known[now.Id] = seen = new(Whose(now.Id));
        var (on, over, pace) = Busy(now.Does); if (now.Does != Work.None) { now = now with { Bow = now.Bow + over, Holds = now.Does is not (Work.Hush or Work.Shoulders), Grip = 0, Look = now.Look ?? (on == default ? null : now.Feet + Vector3.Transform(on * seen.Body.Tall, Matrix4x4.CreateRotationY(Atan2(now.Ahead.X, now.Ahead.Z)))) }; }
        var greets = Greets.Hands(seen.Greet, Whose(now.Id)); now = Greets.Near(canvas, now, seen.Greet, Whose(now.Id), canvas.Time - seen.At);
        var body = seen.Body; float turn = Atan2(now.Ahead.X, now.Ahead.Z), dt = canvas.Time - seen.At; var chore = Task(canvas, ref now, seen, dt); chore = Stand(canvas, now, seen, dt, chore);
        // The end of one tick and the start of the next are the same moment, however the two are rounded.
        if (Abs(dt) < 1e-3f) dt = 0;
        if (dt is <= 0 or > .5f) { if (dt != 0) (seen.Was, seen.Far, seen.Turn, seen.Low, seen.Still, seen.Sleep, seen.Lift, seen.Lean, seen.Hang) = (now.Feet, 0, turn, now.Sits ? 1 : 0, now.Still, now.Asleep ? 1 : 0, now.Lift, now.Lean, now.Holds || now.Sits ? 0 : 1); if (dt != 0 && now.Speed > .1f) { float quick = now.Speed / body.Tall, longer = Math.Clamp((quick - 1.3f) * .5f, 0, .8f); (seen.Far, seen.Step) = (Math.Clamp(quick, 0, 1) * (1 + longer), canvas.Time * now.Speed / (.82f * (1 + longer) * body.Tall) % 1); } }
        else
        {
            // Small steps, as a kimono asks for: a double step is as long as four fifths of a metre. Whoever hurries takes longer ones, and leans into them.
            var way = now.Feet - seen.Was; way.Y = 0; float gone = (now.Glides ? 0 : way.Length()) + now.Marches * dt; float quick = gone / dt / body.Tall, longer = Math.Clamp((quick - 1.3f) * .5f, 0, quick > 3.2f ? 1.5f : .8f); /* Backwards the feet do the same in the other order. */ float back_ = Vector3.Dot(way, now.Ahead) < 0 ? -1 : 1; seen.Step = (seen.Step + back_ * gone / (.82f * (1 + longer) * body.Tall) + 1) % 1; float go = 1 - Exp(-dt * 8); seen.Far += (Math.Clamp(quick, 0, 1) * (1 + longer) - seen.Far) * go;
            float off = IEEERemainder(turn - seen.Turn, Tau); seen.Turn += off * (1 - Exp(-dt * 10)); seen.Was = now.Feet;
            bool slow = Manners.Old(Whose(now.Id)); seen.Low = now.Sits ? MathF.Min(1, seen.Low + dt / (slow ? 4.6f : 1.5f)) : MathF.Max(0, seen.Low - dt / (slow ? 3.4f : 1.2f)); seen.Still += (now.Still - seen.Still) * (1 - Exp(-dt * 5)); seen.Sleep = now.Asleep ? MathF.Min(1, seen.Sleep + dt / 2) : MathF.Max(0, seen.Sleep - dt * 5);
        }
        if (dt is > 0 and <= .5f) { float up_ = 1.1f * dt; seen.Lift += Math.Clamp(now.Lift - seen.Lift, -up_, up_); seen.Hang = Math.Clamp(seen.Hang + (now.Holds || now.Sits ? -dt : dt) / 1.1f, 0, 1); seen.Lean += (now.Lean - seen.Lean) * (1 - Exp(-dt * 2.6f)); }
        seen.At = canvas.Time; (body.Lift, body.Lean, body.One, body.Hang, body.Barefoot) = (seen.Lift, seen.Lean, now.One, seen.Hang, now.Barefoot); body.Grip = now.Grip; body.Dressed = now.Bathes ? Likeness.Kind.Bathing : now.Soaked ? Likeness.Kind.Soaked : now.Within ? Likeness.Kind.Within : Likeness.Kind.Out; (body.Clings, body.Lets, body.Feels, body.Ragged_) = (now.Clings, now.Lets, now.Feels, now.Clings > 0 || now.Ragged); if (now.Clings > 0) body.Hang = seen.Hang = seen.Far = 0;
        // Whoever gets up leans forward first. The knees come off the ground under the cloth, where nobody sees them.
        bool old_ = Manners.Old(Whose(now.Id)); float low = Manners.Stages(seen.Low, old_); bool sits = low > .55f; float bow = now.Bow + MathF.Max(0, seen.Far - 1) * .22f + (sits ? 1 - low : 0) * .40f + seen.Sleep * (sits ? 1.22f : .3f), up = sits && now.Id.StartsWith("oyuki") ? (1 - low) * .30f : 0; body.Rises = sits && up == 0 ? Math.Clamp((1 - low) / .45f, 0, 1) : 0;
        var place = Matrix4x4.CreateRotationY(seen.Turn) * Matrix4x4.CreateTranslation(now.Feet + new Vector3(0, up * body.Tall, 0) + now.Ahead * (seen.Sleep * (sits ? .16f : 0)));
        var mien = sits ? seen.Down ??= new(body, seen.Seed) { Eye = new(0, .815f, .19f), Mood = Tempers.Of(Tempers.Now(Whose(now.Id))) } : seen.Up ??= new(body, seen.Seed) { Eye = new(0, 1.40f, .17f), Mood = Tempers.Of(Tempers.Now(Whose(now.Id))) };
        var temper = Tempers.Now(Whose(now.Id)); (mien.Mood, mien.Lasts) = (Tempers.Of(temper), Tempers.Lasts(temper));
        // Eyes first, then the head, and the body last: the head sets out slowly, and is there after most of a second.
        var eyes = now.Feet + new Vector3(0, (sits ? .815f : 1.40f) * body.Tall, 0); Matrix4x4.Invert(place, out var back);
        // Nobody sees what is behind their back. The head goes to the front then, at its own pace, and does not snap.
        bool behind = false; if (now.Look is { } there) { var at = Vector3.Transform(there, back) / body.Tall; behind = at.Z < -.2f && Abs(at.X) < 1.5f * -at.Z; }
        var goal = now.Look is { } seenAt && !behind ? Vector3.Normalize(seenAt - eyes + new Vector3(0, 0, 1e-5f)) : now.Ahead; if (dt is <= 0 or > .5f) { if (dt != 0) seen.Faced = seen.Pull = goal; } else { seen.Pull += (goal - seen.Pull) * (1 - Exp(-dt * 4.5f)); seen.Faced += (seen.Pull - seen.Faced) * (1 - Exp(-dt * 4.5f)); }
        Vector3? faced = Vector3.Transform(eyes + seen.Faced * 3, back) / body.Tall;
        Vector3? look = null; if (now.Look is { } to) { look = Vector3.Transform(behind ? eyes + now.Ahead * 5 : to, back) / body.Tall; }
        // Whoever has you before them does what they always do then. The hands of somebody who works or carries something are busy already.
        float far_ = Vector3.Distance(canvas.Eye, eyes); float close = now.Look is { } eye && Vector3.Distance(eye, canvas.Eye) < .5f && seen.Still < .3f && !now.Asleep ? Math.Clamp((3.6f - Vector3.Distance(canvas.Eye, eyes)) / .7f, 0, 1) : 0; var lied = Mien.Lied(now.Says, now.Since); string whose = Whose(now.Id); var own = Habits.Face(whose, canvas.Time, close, lied);
        if (!sits && now.Stance == null && now.Does == Work.None && !now.Holds && !now.Lamp && now.Takes == null && now.Clings == 0 && now.Speed < .1f && seen.Far < .2f) 
        {
            // The feet and the hands of a talk, and over them now and then what the hands do by themselves. Far away nobody sees it.
            float still = 1 - seen.Far * 5, talks = (now.Says != null || now.Hears ? 1 : close) * still * (1 - seen.Still); var habit = now.Says != null && lied == null && now.Since < Mien.Long(now.Says) + 1 ? null : Habits.Hands(whose, canvas.Time, close * still, lied); float reach = Manners.Seen(whose); var manner = far_ < reach && !now.Asleep ? Manners.Hands(whose, now.Says, now.Since, canvas.Time, talks, now.Feet, seen.Turn, seen.Hang > .95f, seen.Stands is Posture.Squats ? Posture.Squats : seen.Stands ?? Posture.Hangs, seen.Stands is Posture.Squats ? Posture.Hangs : seen.Stood, seen.Stands is Posture.Squats ? Ease(seen.Low_) : Ease(seen.Came)) : null;
            if (manner != null) now = now with { Stance = s => { s.Part(still * Math.Clamp((reach - far_) / 3, 0, 1) * (1 - low), manner); habit?.Invoke(s); } }; else now = now with { Stance = habit };
            if (greets != null) { var first = now.Stance; now = now with { Stance = s => { first?.Invoke(s); greets(s); } }; }
        }
        if (chore != null)
        {
            // First the work, over it whatever they do while they talk, and last the arm that keeps the thing.
            var over_ = now.Stance; float rest = seen.Rest * seen.Rest * (3 - 2 * seen.Rest), at = seen.Turned; now = now with { Stance = s => { if (rest < 1) s.Part(1 - rest, q => chore.Works(q, at)); if (rest > 0) { if (over_ != null) s.Part(rest, over_); s.Part(rest, chore.Rests); } } };
        }
        mien.Glance = now.Asleep || seen.Still > .3f || far_ > 9 ? default : Manners.Glance(whose, now.Says, now.Since, canvas.Time, now.Hears ? 1 : close, now.Feet, seen.Turn); mien.Pain = now.Pain; (mien.Still, mien.Asleep, mien.Blind) = (seen.Still, seen.Sleep, Whose(now.Id) is "setsu" or "ofuku"); mien.At(canvas.Time, look, now.Says, now.Since, look == null ? null : faced, own); body.Rained = canvas.Scene.Weather is { Streaks: > 0 and var strong } falls && !now.Within && !now.Bathes ? Math.Clamp(strong * 1.3f, 0, 1) * (Dry(falls, now.Feet) ? 0 : 1) * (1 - .85f * (seen.Over?.Up ?? 0)) : 0; body.Turn += new Vector3(0, -now.Nod, now.Id.StartsWith("genpachi") ? .15f : 0); if (now.Clings > 0 && now.Look is { } sees) body.Press(Vector3.Transform(sees, back) / body.Tall, now.Cheek, canvas.Time);
        if (!sits && low > .001f && now.Clings == 0) { var stood = now.Stance; float down = low / .55f, time = canvas.Time; bool arms = !now.Holds && now.Takes == null && !now.Lamp && now.Does == Work.None; now = now with { Stance = s => { stood?.Invoke(s); Manners.Down(s, down, old_, arms, time); } }; }
        if (now.Twist != 0) body.Wring(now.Twist, now.Look is { } wants ? Vector3.Transform(wants, back) / body.Tall : null); body.Takes = now.Takes is { } takes && now.Took > 0 ? Vector3.Transform(takes, back) / body.Tall : null; body.Took = now.Took; body.Years_ = now.Years; body.Lamp = now.Lamp; body.Headless = now.Headless; body.Does = now.Does; body.Stands = now.Stance; body.Beat = now.Beat ?? canvas.Time * pace + seen.Seed * .37f % 1; if (now.Bathes && !now.Sits) { Weight.Of("beside people", canvas.Scene); body.Bathe(canvas, place, .5f + .5f * Sin(canvas.Time * Tau / 5.2f + seen.Seed)); Weight.Of("people in the water", canvas.Scene); return true; }
        Weight.Of("beside people", canvas.Scene); body.Body(canvas, place, .5f + .5f * Sin(canvas.Time * Tau / 4.4f + seen.Seed), sits, seen.Step, seen.Far * now.Treads, bow); Weight.Of(Vector3.Distance(canvas.Eye, now.Feet + new Vector3(0, 1, 0)) switch { < 2.4f => "people in a talk", < 10 => "people in the room", _ => "people far away" }, canvas.Scene); if (now.Lamp && !sits) Winter.Lamp(canvas, body.Hand); if (now.Does != Work.None) Works.Draw(canvas, now.Does, body.Tools.Left, body.Tools.Right, body.Place, body.Beat); chore?.Draws(canvas, new(body.Tools.Left, body.Tools.Right, body.Place, body.Waist, seen.Turned, seen.Rest * seen.Rest * (3 - 2 * seen.Rest)));
        Needed.Passes(canvas, now.Id, Whose(now.Id), body.Mouth + new Vector3(0, .23f * body.Tall + .45f * (seen.Over?.Up ?? 0), 0), now.Says);
        return true;
    }

    /// <summary>What somebody goes on with who has nothing else to do. They look up when one comes, wait some seconds for a word, and go on with it.</summary>
    private static Chore? Task(Canvas canvas, ref Moment now, Seen seen, float dt)
    {
        if (!now.Idles || now.Does != Work.None || now.Sits || seen.Low > .01f || now.Asleep || now.Holds || now.Lamp || now.Takes != null || now.Clings > 0 || now.Stance != null || now.Bathes || now.Within || now.Headless || now.Still > .5f || now.Marches > 0 || now.Glides) { seen.Over?.Task(canvas, now.Feet, dt, false); seen.Rest = 1; return null; }
        // Whoever stands in the rain has the left hand full, and leaves the work.
        if (!now.Soaked && now.Marches == 0 && Outside(Whose(now.Id)) && (seen.Over ??= new(Whose(now.Id), seen.Seed)).Task(canvas, now.Feet, dt, true) is { } over) { seen.Rest = 1; return over; }
        if (Chores.Of(Whose(now.Id)) is not { } chore) { seen.Rest = 1; return null; }
        float far = Vector3.Distance(canvas.Eye with { Y = now.Feet.Y }, now.Feet); if (far > 60) return null; if (Chores.Alone) far = 50; if (Abs(dt) < 1e-3f) dt = 0; bool jumps = dt is < 0 or > .5f; if (jumps) dt = 0;
        // Whoever goes away and comes back is somebody new.
        if (now.Says != null || now.Hears) seen.Met = 0; else if (far < Chores.Near) seen.Met += dt; else if (far > Chores.Near * 1.5f) seen.Met = 0;
        bool rests = now.Says != null || now.Hears || now.Speed > .1f || far < Chores.Near && seen.Met < Chores.Waits; if (jumps) seen.Rest = rests ? 1 : 0;
        if (!rests || chore.Lands && seen.Rest < .01f && seen.Turned > .06f) { float before = seen.Turned; seen.Turned += dt / chore.Lasts * (1 - seen.Rest * seen.Rest); if (rests && seen.Turned >= 1) seen.Turned = before = 0; seen.Turned %= 1; if (!rests) seen.Rest = MathF.Max(0, seen.Rest - dt / .9f); } else seen.Rest = MathF.Min(1, seen.Rest + dt / .7f);
        // While they work their eyes are on it, and now and then they go up to whoever still stands there.
        if (!rests && now.Speed < .1f) { bool peeks = far < 7 && (canvas.Time + seen.Seed) % 13 > 11.6f; now = now with { Look = peeks ? canvas.Eye : now.Feet + Vector3.Transform(chore.Eyes(seen.Turned) * seen.Body.Tall, Matrix4x4.CreateRotationY(Atan2(now.Ahead.X, now.Ahead.Z))) }; }
        return chore;
    }

    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Which way somebody stands who has nothing to do, so that it is not the way of anybody within ten metres. Of two who have the same one the later in the alphabet changes. What it needs in the hands comes back as something to draw.</summary>
    private static Chore? Stand(Canvas canvas, in Moment now, Seen seen, float dt, Chore? chore)
    {
        string who = Whose(now.Id); if (now.Sits || now.Does != Work.None || now.Stance != null || now.Holds || now.Lamp || now.Takes != null || now.Clings > 0 || now.Bathes || now.Headless || now.Glides || now.Asleep) { seen.Stands = null; return chore; }
        bool things = chore == null && (now.Keeps || now.Idles) && now.Still < .3f && !now.Soaked && !Yokai_.Contains(who), jumps = Abs(dt) > .5f; if (jumps) seen.Stands = null; var taken = new HashSet<Posture>(); bool gives = false;
        foreach (var (id, other) in Known)
        {
            if (other == seen || other.Stands is not { } has || Abs(canvas.Time - other.At) > .4f || Vector3.DistanceSquared(other.Was, now.Feet) > Postures.Apart * Postures.Apart) continue; taken.Add(has); gives |= has == seen.Stands && (Postures.Always(Whose(id)) != null || string.CompareOrdinal(id, now.Id) < 0);
        }
        var feels = Tempers.Now(who); bool other_ = seen.Feels != feels; seen.Feels = feels;
        if (seen.Stands == null || Postures.Always(who) == null && (other_ || gives || !things && seen.Stands is (Posture.Staff or Posture.Bundle or Posture.Squats)))
        {
            var next = Postures.Choose(who, things, taken, feels); if (seen.Stands is { } last && next != last) (seen.Stood, seen.Came) = (last == Posture.Squats ? Posture.Hangs : last, 0); else if (seen.Stands == null) seen.Came = 1; seen.Stands = next;
        }
        if (dt is > 0 and <= .5f) seen.Came = MathF.Min(1, seen.Came + dt / 1.1f);
        // Whoever sits on the heels gets up when one comes near, to be asked something.
        bool down = seen.Stands == Posture.Squats && now.Says == null && !now.Hears && now.Speed < .1f && Vector3.Distance(canvas.Eye with { Y = now.Feet.Y }, now.Feet) > (seen.Low_ > .5f ? 3.2f : 4.2f); seen.Low_ = jumps ? down ? 1 : 0 : Math.Clamp(seen.Low_ + (down ? 1 : -1) * MathF.Max(0, dt) / 1.0f, 0, 1);
        return chore ?? (things ? Postures.Thing(seen.Stands ?? Posture.Hangs) : null);
    }

    private static bool Outside(string who) => Likeness.Straws(who) is "" or "shore" && !Yokai_.Contains(who);
    // They like it, or do not feel it.
    private static readonly HashSet<string> Yokai_ = ["drowned", "frozen", "bloodless", "washer", "kasaji", "warashi", "yuki", "nure", "wheel"];
    internal static bool Dry(Weather falls, Vector3 at) => falls.Shelters.Any(s => at.X > s.Min.X && at.X < s.Max.X && at.Z > s.Min.Z && at.Z < s.Max.Z && at.Y + 1.4f < s.Max.Y);

    // Who says what is written on the screen, by the words around it.
    private static readonly (string Word, string Id)[] Called = [("says Chiyo", "chiyo"), ("Granny Suma", "suma"), ("the headman", "tadasuke"), ("the smith", "genzo"), ("with the jug", "otama"), ("says Oyuki", "oyuki"), ("says Tokuji", "tokuji"), ("says Genpachi", "genpachi"), ("this hot here", "tokuji"), ("with the net", "genpachi")];
    /// <summary>Somebody in a scene that is told. What they look at is a place on the ground, and if somebody stands there it is the face that they look at.</summary>
    public static bool Draw(Canvas canvas, Tale.Wake.Guest who, ProjectGame game)
    {
        if (!Has(who.Id)) return Likeness.Names.Contains(Whose(who.Id)); if (game.Voice != _voice) (_voice, _voiceAt) = (game.Voice, canvas.Time + game.Waits);
        string by = Tale.Wake.Teller(_voice) ?? Called.FirstOrDefault(c => _voice.Contains(c.Word)).Id ?? ""; bool says = game.VoiceTicks > 0 && _voice.Contains('“') && (by == who.Id || by == "" && (who.Id is "chiyo" or "oyuki"));
        var look = Exact.Far(who.Look, game.Hunter.Feet) < .4f ? canvas.Eye : who.Look + new Vector3(0, who.Sits ? .30f : 1.2f, 0); bool sleeps = who.Sleepy >= 1 && !who.Knows;
        float lift = 0, lean = 0, nod = 0; bool one = false; var seen = Known.GetValueOrDefault(who.Id);
        if (!who.Sits || sleeps || game.Running is not Tale.Wake) { if (seen != null) seen.Knew = -1; }
        else if (who.Id == "kichi") { if (seen != null) { if (!who.Knows) seen.Knew = -1; else if (seen.Knew < 0) seen.Knew = canvas.Time; one = true; lift = seen.Knew >= 0 && canvas.Time - seen.Knew < 5 ? 1 : 0; } }
        else if (who.Knows)
        {
            // What was on its way to the mouth stays in the air, and comes down when nobody looks at it any more.
            if (seen != null) { if (seen.Knew < 0) seen.Knew = canvas.Time; lift = canvas.Time - seen.Knew < 9 && seen.Lift > .15f ? seen.Lift : 0; }
        }
        else
        {
            if (seen != null) seen.Knew = -1; int seed = who.Id.Sum(c => c); float t = canvas.Time; var guests = Tale.Wake.Of(game).Guests; var other = Beside.GetValueOrDefault(who.Id) is { } name ? guests.FirstOrDefault(g => g.Id == name && g.Sits) : null;
            // Two who sit side by side put their heads together every few seconds. One begins, and the other turns to it a moment later.
            if (other != null && who.Doubt < .4f)
            {
                bool first = string.CompareOrdinal(who.Id, other.Id) < 0, told = _voice.Contains('“') && game.VoiceTicks > 0 && (by == who.Id || by == other.Id); float at = (t + (first ? 0 : -.55f) + (seed + other.Id.Sum(c => c)) % 7) % 12.5f;
                if (told || at < 5.8f) { var way = other.Feet - who.Feet; lean = .17f * Math.Sign(way.X * who.Ahead.Z - way.Z * who.Ahead.X) * (by == who.Id && told || first ? 1 : .7f); if (told || at is > .3f and < 5.2f) look = other.Feet + new Vector3(0, .80f, 0) + other.Ahead * .15f; says |= !told && first && at is > 1 and < 4.6f;
                // Whoever talks moves a hand with it, and whoever listens nods: twice, and a while later once more.
                if (first ? at is > 1.2f and < 4.4f : told && by == who.Id) { one = true; lift = .34f + .16f * Sin(t * 3.1f + seed) + .07f * Sin(t * 7.3f); }
                else if (!first && at is > 1.4f and < 5) { float n = at - 1.4f; nod = .17f * MathF.Max(0, Sin(n * 8.5f)) * (n < .75f || n is > 2.2f and < 2.58f ? 1 : 0); } }
            }
            // And everybody eats or drinks in between.
            float sip = (t + seed * 1.7f) % (6.4f + seed % 3); if (!one && Grips(who.Id) > 0 && sip < 2.5f) lift = 1;
            // Alone with a cup one also looks up from it now and then, and nods to nobody.
            if (other == null && who.Id != "otama" && sip is > 3.6f and < 4.3f) nod = .15f * MathF.Max(0, Sin((sip - 3.6f) * 9));
        }
        // What two of them mutter is not heard, but one sees the lips.
        bool mutters = says && !(game.VoiceTicks > 0 && _voice.Contains('“'));
        if (who.Id == "otama") { if (seen == null) Known[who.Id] = seen = new(who.Id); seen.Body.Slip = who.Slip; } return Draw(canvas, new(who.Id, canvas.Between(who.Before, who.Feet), who.Ahead, who.Does != Work.None && who.Look == default ? null : look, who.Sits, says ? mutters ? "“And the soup is good, and nobody asked what it cost.”" : _voice : null, mutters ? canvas.Time % 12.5f % 4.2f : canvas.Time - _voiceAt, who.Bow, who.Knows ? 1 : Math.Clamp(who.Doubt * 1.4f - .6f, 0, .7f), sleeps, lift, lean, one, nod, who.Holds || who.Id == "otama" && game.Running is Tale.Wake || who.Id == "suzu" && game.Running is Tale.Upstairs && game.Fact("hunt.mill") == "settled", game.Running is Tale.Upstairs, Exact.Far(who.Before, who.Feet) * 60, who.Sits && !sleeps && game.Running is Tale.Wake ? Grips(who.Id) : 0, Within: who.Sits, Does: who.Does, Soaked: Yokai.MillHouse.Soaked(game, who.Id), Idles: false));
    }
    // Cups and bowls of the wake, see WakePicture.Body: how wide each is from its middle to its side.
    private static float Grips(string id) => id switch { "suma" or "sada" or "genzo" => .028f, "gonta" or "wife" => .058f, _ => 0 };
    private static readonly Dictionary<string, string> Beside = new() { ["gonta"] = "sada", ["sada"] = "gonta", ["genzo"] = "wife", ["wife"] = "genzo" };

    private static float _up; private static float _upAt;
    /// <summary>The small one who fell asleep on her mother's lap. When the mother gets up, she stands beside her and walks along.</summary>
    public static void Child(Canvas canvas, Tale.Wake.Guest mother)
    {
        var feet = canvas.Between(mother.Before, mother.Feet); if (!canvas.Sees(feet, 2, 60)) return; float dt = canvas.Time - _upAt; _upAt = canvas.Time; float goal = mother.Sits ? 0 : 1; _up = dt is < 0 or > .5f ? goal : _up + Math.Clamp(goal - _up, -dt / 1.6f, dt / 1.6f);
        if (!Has("mei")) return; if (!Known.TryGetValue("mei", out var seen)) Known["mei"] = seen = new("mei"); var left = Vector3.Normalize(new Vector3(mother.Ahead.Z, 0, -mother.Ahead.X));
        if (_up >= 1) { Draw(canvas, new("mei", feet + left * .42f - mother.Ahead * .10f, mother.Ahead, null, false)); return; }
        // On the side, with the head on the lap, the knees drawn up as in a cradle, and the face to the table. Halfway up she stands on her feet.
        var up = Vector3.Normalize(-left + new Vector3(0, .13f, 0)); var ahead = Vector3.Normalize(mother.Ahead - up * Vector3.Dot(mother.Ahead, up)); var side = Vector3.Cross(up, ahead); float tall = seen.Body.Tall;
        var lies = new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, 0, 0, 0, 1); var stands = Matrix4x4.CreateRotationY(Atan2(mother.Ahead.X, mother.Ahead.Z)); float t = _up * _up * (3 - 2 * _up);
        var head = feet + mother.Ahead * .24f + left * .02f + new Vector3(0, .30f, 0) - up * ((t < .5f ? .79f : 1.36f) * tall); var turn = Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(lies), Quaternion.CreateFromRotationMatrix(stands), t);
        var place = Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(Vector3.Lerp(head, feet + left * .42f - mother.Ahead * .10f, t)); var mien = seen.Up ??= new(seen.Body, seen.Seed) { Eye = new(0, 1.40f, .17f) };
        mien.Asleep = 1 - t; mien.At(canvas.Time, null, null, 0); (seen.Body.Curl, seen.Body.Lift, seen.Body.Lean) = (1 - t, 0, 0); seen.Body.Body(canvas, place, .5f + .5f * Sin(canvas.Time * 1.2f), t < .5f); seen.Body.Curl = 0;
    }

    /// <summary>Somebody who goes about the island. Within six metres they look at you, and whoever is nearest says what is written on the screen.</summary>
    public static bool Draw(Canvas canvas, Soul soul, ProjectGame game)
    {
        if (!Has(soul.Id)) return false; if (game.Voice != _voice) (_voice, _voiceAt) = (game.Voice, canvas.Time + game.Waits);
        var feet = canvas.Between(soul.Before, soul.Feet); float far = Vector3.Distance(feet, canvas.Eye); bool talks = game.VoiceTicks > 0 && far < 4 && _voice.Contains('“') && !game.Souls.Any(s => s != soul && s.Here && Vector3.Distance(s.Feet, canvas.Eye) < far);
        var (does, sits) = soul.Busy?.Invoke(game) ?? (Work.None, false); if (Dusk.Eats(game, soul)) (does, sits) = (Work.Eats, true); if (far < 4 && does is not (Work.Pastes or Work.Eats)) does = Work.None;
        return Draw(canvas, new(soul.Id, feet, soul.Ahead, far < 7 && (does == Work.None || talks || does == Work.Eats && far < 3.4f && canvas.Time % 9 < 3) ? canvas.Eye : null, sits, talks ? _voice : null, canvas.Time - _voiceAt, Speed: Exact.Far(soul.Before, soul.Feet) * 60, Does: does, Soaked: Yokai.MillHouse.Soaked(game, soul.Id), Idles: Chores.May(game, soul.Id), Keeps: game.Running is not Tale.Parade));
    }
}
