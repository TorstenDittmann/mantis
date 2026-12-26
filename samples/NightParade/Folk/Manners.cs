using System.Numerics;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What a body does while its owner talks, listens or only stands there. The hands say what the sentence says: they show the way to what is spoken of, lay themselves on the breast, count, refuse, or offer.
/// The eyes and the head go to that place too, just before the word. Between two sentences somebody thinks, and the weight goes from one foot to the other all the while.
/// Everybody does it in the way of their work: a smith with closed hands and seldom, an innkeeper with both arms, a monk hardly at all.
/// All of it follows from the words and the clock, so a picture of a moment is always the same picture. The game reads nothing of it.
/// </summary>
internal static class Manners
{
    /// <summary>How somebody talks with the hands.</summary>
    /// <param name="Big">How far they go, from 0 for hands that stay where they are to 1.2.</param>
    /// <param name="Closed">How far they are closed meanwhile.</param>
    /// <param name="Left">Whoever leads with the left hand.</param>
    /// <param name="Sways">Seconds on one foot.</param>
    /// <param name="Own">Whether that is how one knows them from far away, and not only in a talk.</param>
    /// <param name="Rests">Where the hands are in a talk when they have nothing to say.</param>
    private sealed record Way(float Big, float Closed = .10f, bool Left = false, float Sways = 7, Action<Stance>? Rests = null, float Shift = 1, bool Own = false);

    private static readonly Way Common = new(.80f), Monk = new(.25f, .2f, Sways: 14, Shift: .4f, Rests: s => Sleeves(s));
    private static readonly Dictionary<string, Way> Of = new()
    {
        ["oyuki"] = new(.62f, .12f, Sways: 9, Rests: s => s.Hips(new(.010f, -.006f, -.020f), 0, .05f, .03f).Bend("spine", 0, .13f, -.02f).Bend("chest", .05f, .20f, -.03f).Bend("neck", 0, -.30f, .03f).Arm(true, new(.050f, .925f, -.150f), new(-.75f, .10f, -.15f), new(.05f, 0, 1), .30f, new(1, -.2f, -.7f)).Arm(false, new(-.115f, .775f, .165f), new(.10f, -.85f, .40f), new(.05f, -.35f, -1), .15f), Shift: .6f, Own: true),
        ["chiyo"] = new(.50f, .20f, true, 12, Hip, .4f, true),
        // His thumbs are in the belt. When he says something with a hand it is a fist that sets something down.
        ["genzo"] = new(.80f, .72f, Sways: 14, Rests: Belt, Shift: .3f, Own: true),
        ["miller"] = new(.95f, .10f, true, 6),
        // One hand is always in the small of her back.
        ["suma"] = new(.60f, .25f, Sways: 10, Rests: s => s.Arm(true, new(.055f, .905f, -.135f), new(-.75f, .10f, -.15f), new(.05f, 0, 1), .40f, new(1, -.3f, -.6f)), Shift: .7f),
        // Whoever pours has the hands on the hips when there is nothing to pour.
        ["otama"] = new(1.15f, .06f, Sways: 5, Rests: s => s.Arm(true, new(.170f, .900f, .040f), new(-.35f, -.25f, .85f), new(-1, -.10f, -.15f), .30f, new(1, -.15f, -.55f)).Arm(false, new(-.170f, .900f, .040f), new(.35f, -.25f, .85f), new(1, -.10f, -.15f), .30f, new(-1, -.15f, -.55f)), Shift: 1.3f),
        // The left hand holds the right wrist before the belly, as somebody stands who is being looked at.
        ["tadasuke"] = new(.85f, .08f, Sways: 8, Rests: s => s.Arm(false, new(.010f, .930f, .200f), new(.86f, -.40f, .15f), new(.05f, -.20f, -1), .40f).Arm(true, new(.015f, .950f, .235f), new(-.88f, -.30f, .10f), new(-.05f, -.20f, -1), .55f), Shift: .8f),
        ["jinbei"] = new(.90f, .30f, Sways: 5, Shift: 1.5f),
        ["shichi"] = new(.75f, .15f, true, 6),
        ["suzu"] = new(1.10f, .05f, Sways: 2.6f, Shift: 1.5f), ["kichi"] = new(1.05f, .10f, true, 3, Shift: 1.5f), ["nami"] = new(1.05f, .15f, Sways: 3, Shift: 1.4f), ["koyuki"] = new(.7f, .3f, Sways: 4), ["mei"] = new(.6f, .2f, Sways: 3), ["umi"] = new(.6f, .2f, Sways: 3), ["sango"] = new(.6f, .2f, Sways: 3),
        // Two neighbours: he has his hands in his sleeves, she holds her elbow, and the other hand is at her chin.
        ["gonta"] = new(.75f, .45f, Sways: 9, Rests: Belly, Shift: .5f, Own: true), ["sada"] = new(1.05f, .10f, Sways: 5, Rests: s => s.Arm(false, new(-.045f, .945f, .205f), new(.92f, -.15f, .15f), new(.05f, .30f, -1), .45f).Arm(true, new(.055f, 1.245f, .175f), new(-.30f, .90f, .10f), new(-.55f, .10f, -.85f), .50f, new(.6f, -1, .1f)), Shift: 1.2f),
        ["donen"] = Monk, ["rosen"] = Monk with { Big = .15f }, ["eko"] = Monk, ["gyoku"] = Monk, ["shoan"] = Monk with { Big = .7f, Sways = 4, Shift = 1.1f }, ["monk"] = Monk, ["priest"] = Monk with { Big = .5f },
        ["tenzo"] = new(1, .35f, Sways: 6), ["muneji"] = new(.55f, .70f, Sways: 12, Shift: .7f), ["ferryman"] = new(.55f, .55f, true, 5, Shift: 1.4f), ["genpachi"] = new(.8f, .5f, Sways: 4, Shift: 1.4f), ["isa"] = new(1, .2f, Sways: 6), ["tokuji"] = new(1.15f, .1f, Sways: 5, Shift: 1.3f)
    };
    private static void Sleeves(Stance s) => s.Arm(true, new(.030f, .985f, .195f), new(-.95f, .05f, .10f), new(0, -.10f, -1), .55f).Arm(false, new(-.030f, .975f, .215f), new(.95f, .05f, .10f), new(0, -.10f, -1), .55f);

    private enum Sign { None, Offers, Both, Breast, Refuses, Shows, Counts, Child, Sets, Chin }
    /// <summary>One sentence: from when to when, what the hand does with it, and which place of the island it is about.</summary>
    private readonly record struct Piece(float From, float To, Sign Does, string? Place, bool Thinks);
    private static readonly Dictionary<(string, string), Piece[]> Known = [];

    // What people call a place when they speak of it. The longer word goes first.
    private static readonly (string Word, string Place)[] Places =
    [
        ("dark mountain", "hall"), ("Amagaura", "amagaura"), ("Tokowa", "tokowa"), ("Yunomori", "yunomori"), ("Momiji", "momiji"), ("mill", "mill"), ("pond", "mill"), ("wheel", "mill"), ("monastery", "monastery"), ("litter", "litter"), ("ferry", "reeds"), ("the pass", "gatehouse"), ("castle", "castle"), ("temple", "temple"), ("the coast", "amagaura"), ("fox gate", "foxgate"), ("charcoal", "charcoal"), ("the bell", "bell"), ("mountain", "hall"), ("the wood", "den"), ("forest", "den"), ("the ice", "icefall"), ("the steps", "terraces"), ("bathhouse", "bathhouse"), ("whale", "whale")
    ];
    private static readonly string[] Numbers = ["two ", "three", "four", "five", "six ", "seven", "eight", "nine", "ten ", "forty", "thirty", "hundred", "how many", "every", "count"], Small = ["child", "boy", "girl", "small", "little", " baby"], Never = ["nobody", "nothing", "never", " not ", "n’t", "no ", "cannot", "neither", "without"], Mine = ["i ", "my ", " me", "mine", "we ", "our "], Hard = ["shall", "must", "has to", "have to", "do not", "burn", "stab", "keep", "hold", "carr", "nailed", "shut"], Doubts = ["perhaps", "maybe", "i think", "if ", "once", "...", "…", "one could", "i do not know"];

    private static Piece[] Read(string who, string text)
    {
        if (Known.TryGetValue((who, text), out var known)) return known; var all = new List<Piece>(); int n = 0; Sign last = Sign.None;
        foreach (var (words, from, to) in Mien.Sentences(text))
        {
            string low = words.ToLowerInvariant() + " "; bool Any(string[] of) => of.Any(low.Contains); string? place = Places.FirstOrDefault(p => words.Contains(p.Word, StringComparison.Ordinal)).Place; int dice = (who.Sum(c => c) * 31 + text.Length * 7 + n * 13) % 100;
            var sign = place != null ? Sign.Shows : Any(Small) ? Sign.Child : Any(Numbers) ? Sign.Counts : low.StartsWith("no") || Any(Never) && dice < 70 ? Sign.Refuses : Mine.Any(m => low.StartsWith(m.TrimStart()) || low.Contains(" " + m.TrimStart())) && dice < 62 ? Sign.Breast : Any(Hard) ? Sign.Sets : dice < 34 ? Sign.Offers : dice < 58 ? Sign.Both : dice < 74 ? Sign.Sets : Sign.None;
            // Nobody does the same thing twice, and a word or two need no hand.
            if (sign == last || to - from < .45f) sign = sign == Sign.Refuses && n == 0 ? sign : dice % 2 == 0 ? Sign.None : Sign.Offers; bool thinks = Any(Doubts) || all.Count > 0 && from - all[^1].To > .75f; last = sign; all.Add(new(from, to, sign, place, thinks)); n++;
        }
        return Known[(who, text)] = [.. all];
    }

    /// <summary>From how far away one still sees how somebody stands.</summary>
    public static float Seen(string who) => Way_(who).Own ? 30 : 14;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Way> Ways = [];
    // Whoever has no way of their own has that of their kind, and the arms do what they have always done if there was something.
    private static Way Way_(string who) => Ways.GetOrAdd(who, name =>
    {
        var own = Of.GetValueOrDefault(name, Common); if (own.Own || Bodies.Of(name) is not { } kind) return own; int seed = name.Sum(c => c); bool other = seed % 2 == 1; var arms = own.Rests ?? Bodies.Arms(kind, seed / 2); var (sways, shift) = Bodies.Weight(kind);
        return own with { Own = true, Sways = own == Common ? sways : own.Sways, Shift = own == Common ? shift : own.Shift, Rests = s => { Bodies.Stands(kind, other, s); arms?.Invoke(s); } };
    });
    // The four ways of standing, each a figure that one could draw in five lines.
    private static void Belt(Stance s)
    {
        // His weight on the left leg, the other one put out, and both fists on the belt.
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(.032f, -.014f, 0), .10f, 0, .075f).Bend("spine", 0, -.03f, -.07f).Bend("chest", -.12f, -.05f, -.05f).Leg(true, left + new Vector3(.010f, 0, -.015f), new(.10f, 0, 1), new(.22f, 0, 1)).Leg(false, right + new Vector3(-.090f, 0, .075f), new(-.30f, 0, 1), new(-.62f, 0, 1));
        s.Arm(true, new(.290f, .965f, .010f), new(-.50f, -.40f, .70f), new(-.70f, -.10f, -.60f), 1, new(1, -.05f, -.60f)).Arm(false, new(-.280f, .950f, .015f), new(.50f, -.40f, .70f), new(.70f, -.10f, -.60f), 1, new(-1, -.05f, -.60f));
    }
    private static void Belly(Stance s)
    {
        // Everything leans back to carry what is in front, the feet turned out, and the hands lie on it.
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(0, -.008f, .050f), 0, -.13f).Bend("spine", 0, -.12f).Bend("chest", 0, .02f).Bend("neck", 0, .15f).Leg(true, left + new Vector3(.040f, 0, 0), new(.35f, 0, 1), new(.60f, 0, 1)).Leg(false, right + new Vector3(-.040f, 0, 0), new(-.35f, 0, 1), new(-.60f, 0, 1));
        s.Arm(true, new(.105f, .985f, .255f), new(-.88f, -.25f, .10f), new(-.10f, -.45f, -.90f), .35f, new(1, -.6f, -.4f)).Arm(false, new(-.105f, .975f, .265f), new(.88f, -.25f, .10f), new(.10f, -.45f, -.90f), .35f, new(-1, -.6f, -.4f));
    }
    private static void Hip(Stance s)
    {
        // One hip out, the shoulders against it, and the free foot set behind the other.
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(.052f, -.014f, 0), .42f, 0, .115f).Bend("spine", -.14f, 0, -.115f).Bend("chest", -.30f, 0, -.085f).Bend("neck", 0, 0, .06f).Leg(true, left, new(.15f, 0, 1), new(.30f, 0, 1)).Leg(false, right + new Vector3(.030f, 0, -.050f), new(.05f, 0, 1), new(-.10f, 0, 1));
        s.Arm(true, new(.045f, .915f, .200f), new(-.92f, -.25f, .15f), new(-.05f, -.25f, -1), .45f).Arm(false, new(-.045f, .905f, .215f), new(.92f, -.25f, .15f), new(.05f, -.25f, -1), .45f);
    }

    /// <summary>What the body does now, or null when there is nothing to do.</summary>
    /// <param name="near">How close you are, from 0 to 1, for what is only done before somebody.</param>
    /// <param name="turn">Which way the body looks, as an angle.</param>
    public static Action<Stance>? Hands(string who, string? says, float since, float time, float near, Vector3 feet, float turn, bool armsFree)
    {
        var way = Way_(who); int seed = who.Sum(c => c); var pieces = says == null || !armsFree ? [] : Read(who, says); float over = pieces.Length == 0 ? 0 : Ease((pieces[^1].To + 1.6f - since) / 1.1f) * Ease((since + .5f) / .6f), rests = armsFree && way.Rests != null ? way.Own ? .999f : Max(over, near * .999f * Ease(near)) : 0;
        var (side, moving) = Foot(time, seed, way.Sways); return s =>
        {
            Shift(s, side * way.Shift, moving); if (rests > .01f) s.Part(rests, way.Rests!);
            foreach (var p in pieces)
            {
                if (p.Does == Sign.None) continue; float much = Ease((since - p.From + .32f) / .48f) * Ease((MathF.Min(p.To, p.From + 2.1f) + .30f - since) / .70f); if (much <= .001f) continue; float t = since - p.From; var to = p.Place == null ? Vector3.UnitZ : Toward(p.Place, feet, turn);
                s.Part(much, own => Do(own, p.Does, way, t, MathF.Max(.3f, p.To - p.From), to));
            }
        };
    }

    /// <summary>Where the eyes and the head go beside the one who listens: to the left and up.</summary>
    public static (Vector2 Eyes, Vector3 Head) Glance(string who, string? says, float since, float time, float near, Vector3 feet, float turn)
    {
        int seed = who.Sum(c => c); var eyes = Vector2.Zero; var head = Vector3.Zero;
        if (says != null) foreach (var p in Read(who, says))
        {
            if (p.Place != null)
            {
                // First the eyes, then the head, then the hand. And back to you before the sentence is over.
                var to = Toward(p.Place, feet, turn); float left = Math.Clamp(Atan2(to.X, to.Z), -1.35f, 1.35f), long_ = Math.Clamp(p.To - p.From, .8f, 1.9f), go = Ease((since - p.From + .45f) / .22f) * Ease((p.From + long_ * .85f - since) / .25f), slow = Ease((since - p.From + .35f) / .45f) * Ease((p.From + long_ - since) / .5f);
                eyes += new Vector2(left * .55f, .05f) * go; head += new Vector3(left * .46f, .03f, 0) * slow;
            }
            else if (p.Thinks)
            {
                float s = (seed + says.Length) % 2 == 0 ? 1 : -1, go = Ease((since - p.From + .75f) / .20f) * Ease((p.From + .22f - since) / .25f), slow = Ease((since - p.From + .70f) / .40f) * Ease((p.From + .40f - since) / .45f); eyes += new Vector2(s * .34f, .22f) * go; head += new Vector3(s * .13f, .05f, -s * .06f) * slow;
            }
        }
        else if (near > 0)
        {
            // Whoever listens nods now and then, once or twice, and holds the head a little to one side.
            const float Each = 5.3f; float clock = time + seed * .71f; int k = (int)Floor(clock / Each); float t = clock - k * Each - .6f - 2 * Dice(k, seed), twice = Dice(k + 40, seed) > .5f ? 2 : 1; if (t > 0 && t < .42f * twice) head.Y -= .085f * Sin(t / .42f * PI) * Sin(t / .42f * PI) * near; head.Z += .07f * near * (Dice(k, seed + 9) > .5f ? 1 : -1) * Ease((clock - k * Each) / 1.2f) * Ease(((k + 1) * Each - clock) / 1.2f);
        }
        return (eyes, head);
    }

    /// <summary>Those whose knees say something about it.</summary>
    public static bool Old(string who) => who is "suma" or "toyo" or "tokuji" or "isaku" or "genpachi" or "isa" or "rosen" or "kurobei" or "aged" or "sen" or "umeno" or "kume" or "denzo" or "ferryman" or "washer" or "tome" or "muneji" or "ofuku";
    /// <summary>How far down somebody is after a share of the time. Most go down in one go. The old do it in three stages: a hand on the knee, one knee on the ground, and after a breath the rest.</summary>
    public static float Stages(float t, bool old) => !old ? Ease(t) : t < .30f ? .20f * Ease(t / .22f) : t < .68f ? .20f + .33f * Ease((t - .30f) / .24f) : .53f + .47f * Ease((t - .68f) / .30f);
    /// <summary>On the way to the ground, as long as it is still the body of somebody who stands: from 0 for upright to 1 for one knee on the ground.</summary>
    public static void Down(Stance s, float t, bool old, bool armsFree, float time)
    {
        float deep = Ease(t), bow = Sin(MathF.Min(1, t * 1.15f) * PI) * (old ? .52f : .34f) + .16f * deep; Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(0, -.43f * deep, -.10f * Sin(deep * PI) - .03f * deep), 0, .10f * bow).Bend("spine", 0, bow * .55f).Bend("chest", 0, bow * .45f).Bend("neck", 0, -bow * .4f);
        // The left foot stays, the right one goes back until its knee is on the ground.
        s.Leg(true, left + new Vector3(.012f, 0, .10f * deep), new(.18f, .15f, 1), new(.10f, 0, 1)).Leg(false, Vector3.Lerp(right, new(right.X - .01f, .075f, -.33f), deep), new(-.12f, -.5f * deep, 1), new(0, -.85f * deep, 1 - .6f * deep), new(0, -1 + .6f * deep, -.85f * deep));
        if (!armsFree) return; var knee = s.At("knee.L"); float lean = Ease(t / .25f), shakes = old ? .004f * Sin(time * 21) * Sin(t * PI) : 0;
        s.Part(lean, b => { b.Arm(true, knee + new Vector3(.010f + shakes, .125f, -.015f), new(-.25f, -.35f, .85f), new(0, -.9f, -.25f), .22f, new(1, -.1f, -.3f)); if (old) b.Arm(false, Vector3.Lerp(new(-.16f, .74f, .10f), new(-.25f, .10f, .16f), Ease((t - .45f) / .5f)), Vector3.Lerp(new(0, -.8f, .4f), new(-.3f, -.35f, .9f), deep), new(.1f, -1, -.1f), .12f); });
    }

    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static float Dice(int n, int salt) { uint h = (uint)(n * 374761393 + salt * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65535f; }
    /// <summary>Which way a place lies, as the body sees it: +X is its left and +Z before it.</summary>
    private static Vector3 Toward(string place, Vector3 feet, float turn) { var way = Isle.Of(place).At - feet; way.Y = 0; if (way.LengthSquared() < 900) return Vector3.Normalize(new(.5f, 0, .85f)); return Vector3.TransformNormal(Vector3.Normalize(way), Matrix4x4.CreateRotationY(-turn)); }

    /// <summary>On which foot somebody stands now, from -1 to 1, and how much of the way to the other one is being done.</summary>
    private static (float Side, float Moving) Foot(float time, int seed, float each)
    {
        float clock = time / each + seed * .37f; int k = (int)Floor(clock); float On(int n) => (n % 2 == 0 ? 1 : -1) * (.55f + .45f * Dice(n, seed)); float t = (clock - k) * each / 1.1f; return (float.Lerp(On(k - 1), On(k), Ease(t)), t < 1 ? Sin(t * PI) : 0);
    }
    // The hip goes out over the foot that carries, the shoulders go the other way, and the free knee gives in. Both feet stay where they are.
    private static void Shift(Stance s, float side, float moving)
    {
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(side * .030f, -.006f - .008f * Abs(side), 0), side * .05f, 0, side * .045f).Bend("spine", 0, 0, -side * .040f).Bend("chest", -side * .06f, .015f * moving, -side * .030f);
        // The heel of the free foot comes up a little when it is let go.
        s.Leg(true, left + new Vector3(0, side < 0 ? .010f * moving : 0, 0), new(.10f, 0, 1), new(.12f, 0, 1)).Leg(false, right + new Vector3(0, side > 0 ? .010f * moving : 0, 0), new(-.10f, 0, 1), new(-.12f, 0, 1));
    }

    private static void Do(Stance s, Sign does, Way way, float t, float long_, Vector3 to)
    {
        // The hand is there before the word, strikes with it, and hangs on for a moment.
        float big = way.Big, beat = Exp(-Max(0, t) * 2.2f) * Sin(Max(0, t) * 9) * .030f * big, shut = way.Closed; bool left = does == Sign.Shows ? to.X > 0 : way.Left; float m = left ? 1 : -1; Vector3 M(float x, float y, float z) => new(m * x, y, z);
        switch (does)
        {
            case Sign.Offers: s.Arm(left, M(.165f, .900f + .110f * big + beat, .130f + .115f * big), M(.22f, .18f, .95f), M(-.18f, .95f, -.20f), shut); break;
            case Sign.Both: foreach (bool l in (bool[])[true, false]) { float k = l ? 1 : -1, lag = l == left ? 1 : .8f; s.Arm(l, new(k * (.135f + .050f * big), .900f + .085f * big * lag + beat * lag, .130f + .095f * big), new(k * .30f, .15f, .92f), new(-k * .25f, .92f, -.25f), shut); } break;
            case Sign.Breast: s.Bend("chest", 0, .03f * big).Arm(left, M(.045f, 1.065f + beat * .4f, .150f), M(-.90f, .32f, -.05f), M(0, -.05f, -1), .12f + shut * .5f, M(.7f, -1, .15f)); break;
            case Sign.Refuses: { float sweeps = Cos(Math.Clamp(t / MathF.Max(.7f, long_ * .7f), 0, 1) * Tau * 1.5f) * .055f * big; s.Bend("chest", m * -.03f).Arm(left, M(.125f + sweeps, .960f + .120f * big, .200f), M(.10f + sweeps * 3, .86f, .35f), M(-.10f, -.35f, .95f), .06f + shut * .4f); break; }
            case Sign.Shows:
                if (to.Z < -.25f) s.Bend("chest", m * .16f).Arm(left, M(.175f, 1.180f + beat * .5f, .085f), M(.30f, .55f, -.80f), M(-.55f, .55f, .55f), .62f, M(.9f, -.8f, .35f));
                else { var at = s.At(left ? "arm.L" : "arm.R"); s.Bend("chest", Math.Clamp(to.X, -.8f, .8f) * .16f).Arm(left, at + to * (.26f + .10f * big) + new Vector3(0, -.075f + beat * .5f, .015f), to + new Vector3(0, .16f, 0), M(-.60f, .62f, 0) + new Vector3(0, 0, .2f), .05f + shut * .25f, M(.5f, -1, -.1f)); }
                break;
            case Sign.Counts: { float taps = Abs(Sin(Max(0, t) * PI * 2.1f)) * Ease((long_ - t) / .3f + 1); s.Arm(!left, new(-m * .055f, .965f, .205f), new(m * .80f, .12f, .50f), new(-m * -.10f, .98f, -.15f), .06f).Arm(left, M(.050f, 1.030f + .035f * taps * big, .215f), M(-.62f, -.35f, .65f), M(-.10f, -.95f, -.20f), .42f); break; }
            case Sign.Child: s.Bend("chest", 0, .05f).Arm(left, M(.235f, .745f + beat * .6f, .190f), M(.12f, -.02f, .98f), new(0, -1, .05f), .04f); break;
            case Sign.Sets: s.Arm(left, M(.095f, .985f + .050f * big - .075f * big * Ease(t / .22f) + beat, .235f), M(-.25f, .22f, .92f), M(-.92f, .10f, -.20f), Max(shut, .28f)); break;
        }
    }
}
