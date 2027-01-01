using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The first ten seconds with Sarugami. In the first hour you sat in the litter as bait. Now you kneel beside a new chest, your dog is in it, and you close the lid yourself.
/// Many small feet run over the roof, then nothing moves any more, and a hand as long as your arm comes down out of the dark and is laid on the lid, quite gently. One reads of it on a paper, or on the lid itself, and kneels down there by night.
/// </summary>
internal sealed class Offering : Hunt
{
    public override string Id => "sarugami";
    public override string Title => "The tenth basket";
    public override Place Where => Isle.Of("orchard");
    public override Step[] Steps { get; } = [new("chest", Chest), new("fight", Fight)];
    /// <summary>One has been asked, it is night, and one has knelt down beside the chest. Whoever has run from it finds it before its hall.</summary>
    public override bool Ready(ProjectGame w) => Dark(w) && w.Fact("hunt.ape") != "" && (w.Fact("rest.sarugami") == "fight" ? Far(w.Hunter.Feet, Shrine.Middle) < 13 : w.Fact("orchard.kneels") != "" && Kneel.TryGetValue(w, out var k) && w.Tick - k.At is > 11 and < 60);
    internal static bool Dark(ProjectGame w) => w.Hour is > 19 or < 4.6f;
    private sealed class Knelt { public long At = -999; public float Hour; public bool Ran; }
    private static readonly ConditionalWeakTable<ProjectGame, Knelt> Kneel = [];
    /// <summary>One closes the eyes for a moment while one kneels down, and the dog climbs into the chest.</summary>
    internal static float Lid(ProjectGame w, float blend) { return Kneel.TryGetValue(w, out var k) ? Blink(w.Tick - k.At + blend) : 0; }
    /// <summary>The eyes shut for half a second and open again.</summary>
    internal static float Blink(float t) => t is < 0 or > 60 ? 0 : Easing.Smooth(t / 10) * (1 - Easing.Smooth((t - 34) / 22));
    /// <summary>In every night somebody lays a new pear into the chest.</summary>
    internal static void Step(ProjectGame w) { var k = Kneel.GetValue(w, _ => new()); if (w.Hour < k.Hour - 1) w.Facts.Remove("orchard.pear"); k.Hour = w.Hour; }
    internal static void Forget(ProjectGame w) { Kneel.Remove(w); Games.Remove(w); }
    private static bool Asked(ProjectGame w) => w.Fact("orchard.asked") != "";
    /// <summary>The chest stands in the hall as soon as the villages have heard who has been in the litter.</summary>
    private static bool Stands(ProjectGame w) => w.Fact("hunt.ape") != "";
    internal static IEnumerable<Handle> Found(ProjectGame w)
    {
        if (w.Running is Offering || !Stands(w) || Far(w.Hunter.Feet, Shrine.Middle) > 9) yield break; string end = w.Fact("hunt.sarugami"); var at = Shrine.Chest + new Vector3(0, .55f, .1f);
        if (end != "") yield return new("sarugami.after", at, "Look into the chest", g =>
        {
            bool eats = g.Fact("hunt.sarugami") == "settled" && g.Fact("orchard.pear") == ""; if (eats) { g.Facts["orchard.pear"] = "eaten"; g.Hunter.Health = 100; g.Cue("chew", g.Hunter.Eyes, .8f); }
            g.Tell(g.Fact("hunt.sarugami") switch { "killed" => "Thirty chestnuts, laid in rows. They do not know who it is for now.", "bound" => "It is empty. On the wood lies the print of a hand, as long as your arm.", _ => eats ? "A pear, wrapped in a leaf. You eat it, and somebody up in the beams is content." : "It is empty. In the beams somebody breathes, quite slowly." }, 400);
        }) { Reach = 2.6f };
        else if (!Asked(w)) yield return new("sarugami.paper", at, "Read what is pasted on the lid", g => { g.Facts["orchard.asked"] = "1"; g.Tell("“One guard for the orchard, one night. Payment in fruit.” Nine lids like this one lie behind the hall.", 420); }) { Reach = 2.6f };
        else if (!Dark(w)) yield return new("sarugami.chest", at, "Lift the lid", g => g.Tell("New wood, and straw as for a dog. It is large enough for you as well. They come for it when it is dark.", 380)) { Reach = 2.6f };
        else if (Tale.Quiet.Here(w)) yield return new("sarugami.nobody", at, "Kneel down and wait", g => { g.Cue("cloth", g.Hunter.Feet, .7f); g.Tell("Nobody comes. The dog has lain down in the straw.", 380); }) { Reach = 2.6f };
        else yield return new("sarugami.kneel", at, "Kneel down and wait", g => { g.Facts["orchard.kneels"] = "1"; Kneel.GetValue(g, _ => new()).At = g.Tick; g.Cue("cloth", g.Hunter.Feet, .7f); }) { Reach = 2.6f };
    }
    internal static string? Thought(ProjectGame w) => w.Fact("hunt.sarugami") switch { "killed" => w.Fact("orchard.danced") != "" ? "They still dance on some nights. Now they get to the end." : "They still dance on some nights. They get as far as the third step.", "bound" => "The hall is empty. The baskets are full again.", "settled" => "It bowed first.", _ => w.Fact("rest.sarugami") == "fight" ? "It has not come after me. It stands before its hall." : Asked(w) ? "One night beside a chest, for fruit." : null };

    /// <summary>The ticks at which things happen, counted from the moment in which you let go of the lid.</summary>
    internal const int Shut = 34, Roof = 90, Climb = 190, Still = 510, Comes = 552, Lays = 666, Presses = 712, Face = 800, Goes = 1050, Ends = 1300;
    /// <summary>How far the lid stands open while a nose is in the gap.</summary>
    private const float Gap = .070f;
    internal sealed class Now { public int T = -1, Age; public readonly SaruMotion Body = new(); public readonly DogMotion Dog = new(3); public readonly DogSight Sight; public readonly SkinPose?[] Poses = new SkinPose?[3]; public readonly Troop Troop = new() { Stops = Still - Climb }; public bool Hung; public Sarugami? It; public int Wait, Cuts, Late, Answer, Turned, Rest; public Rite Last; public Verdict Wish, Close; public float Low = .04f; public Now() => Sight = new(Dog); public bool Here => T >= Still - 30; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); if (Of(w).It == null) { w.Hunter.Seated = false; w.Hunter.Low = 1.02f; } w.Dog.Lent = null; w.Bound = 0; Games.AddOrUpdate(w, new()); w.Dog.Go(Dogs.Heel); }

    private static IEnumerable<Func<bool>> Chest(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; w.Facts.Remove("orchard.kneels"); Games.AddOrUpdate(w, n = new()); h.Place(Shrine.Seat, new(0, 0, -1)); h.Seated = true; h.Low = .92f; h.Yaw = h.YawBefore = 0; h.Pitch = h.PitchBefore = -.34; if (h.Lamp.Lit) h.Lamp.Lit = false; w.Dog.Go(Dogs.Away);
        yield return () => n.T > Ends;
    }

    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        // It has come down, and stands between you and the road. The dog has pushed the lid up by itself.
        var h = w.Hunter; h.Seated = false; h.Low = 1.02f; var n = new Now { T = Ends + 1 }; Games.AddOrUpdate(w, n); var knelt = Kneel.GetValue(w, _ => new());
        // Whoever comes back finds it between themselves and its hall. Whoever has fallen, or comes out of the chest, stands before the steps.
        var from = Shrine.On(0, -11.5f); var to = new Vector3(0, 0, 1); if (knelt.Ran) { to = Unit(Flat(h.Feet - Shrine.Middle)); from = h.Feet - Scale(to, 6.5f); w.Dog.Go(Dogs.Fight); } else { h.Place(Shrine.On(0, -5.4f), new(0, 0, -1)); w.Dog.Place(Shrine.On(1.6f, -5.2f), Dogs.Fight); } knelt.Ran = false;
        var it = n.It = new Sarugami(w, 23 + w.Falls * 13); it.Place(from, to); w.Foes.Add(it); yield return () => false;
    }
    private static void End(ProjectGame w, Verdict verdict)
    {
        var s = Of(w).It!; if (verdict == Verdict.Killed) { w.Bones++; w.Cue("cut", s.Heart, 1.4f); w.Cue("flesh", s.Heart, 1); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", s.Heart, 1.2f); } else { w.Friends++; w.Cue("breath", s.Head, .8f); }
        // The scroll takes it at once. Otherwise one sees what becomes of it, and of those who danced.
        if (verdict == Verdict.Bound) { s.Go(Rite.Gone); w.Finish(verdict); } else { Of(w).Close = verdict; s.Go(verdict == Verdict.Killed ? Rite.Falls : Rite.Rises); } w.Dog.Place(w.Hunter.Feet + Scale(Right(w.Hunter.Ahead), 1.2f), Dogs.Heel); w.Speak(verdict switch
        {
            Verdict.Killed => "Thirty monkeys sit down round it. They do not know the next step.",
            Verdict.Bound => "On the page somebody very tall holds an empty basket. Where the name belongs, the paper stays white.",
            _ => "You say it aloud. It stands up straight, all four metres of it, and it bows first."
        }, 480);
    }
    public override bool Asks(ProjectGame w) => Of(w).It is { Mood: Rite.Kneels, Ticks: > 60 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Sarugami { Mood: Rite.Kneels } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w).It is not { Mood: Rite.Kneels } s) return false; if (s.Ticks < 60) return true;
        if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0; if ((input.Pressed & PlayerButtons.Interact) != 0 && Far(w.Hunter.Feet, s.Feet) < 3.4f) End(w, Verdict.Settled); return true;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; if (n.It is { } god) { if (god.Mood is Rite.Falls or Rite.Rises && god.Ticks > (god.Mood == Rite.Falls ? 540 : 330)) { god.Go(Rite.Gone); w.Finish(n.Close); } else if (god.Mood is not (Rite.Kneels or Rite.Falls or Rite.Rises or Rite.Gone) && Far(h.Feet, Shrine.Middle) > 62) { Kneel.GetValue(w, _ => new()).Ran = true; w.Rest("fight"); w.Tell("Behind you somebody claps twice, and it is quiet.", 300); } return; } if (w.Fact("hunt.sarugami") == "fight") return; n.Age++; h.Feet = h.FeetBefore = Shrine.Seat; w.Dog.Go(Dogs.Away); if (n.T >= 0) n.T++; int t = n.T; if (t == Ends - 12) Kneel.GetValue(w, _ => new()).At = w.Tick;
        // In the open chest it sits and looks up at you. Under the lid it lies, and its nose goes to where the air comes in.
        bool lies = t > 6, hides = t > Lays - 46; n.Low = Mix(n.Low, hides ? -.02f : lies ? .245f : .04f, hides ? .16f : .11f); n.Dog.Tick(new(Shrine.Chest + new Vector3(.10f, n.Low, hides ? -.16f : lies ? -.105f : -.05f), MathF.PI, lies ? "lie" : "sit", lies ? t - 6 : n.Age, hides ? Shrine.Chest + new Vector3(0, .1f, 1) : h.Eyes), p => p with { Y = Shrine.Chest.Y + n.Low });
        if (t < 0) return;
        if (t == Shut) { w.Cue("wood", Shrine.Chest + new Vector3(0, Shrine.High, 0), .8f); w.Cue("whine", Shrine.Chest, .5f); }
        // Feet, many and small, over the thatch from the back to the front.
        if (t is >= Roof and < Still && t % 7 == 0) { float k = (t - Roof) / (float)(Still - Roof), side = MathF.Sin(t * 12.9898f) * 3.4f; w.Cue(t % 21 == 0 ? "leaves" : "foot-small", Shrine.On(side, 3.2f - 6.2f * k, 4.6f), .25f + .5f * k); }
        if (t == Still) w.Hush(); if (t == Comes) w.Cue("cloth", Shrine.On(0, -1.2f, 3.4f), .8f); if (t == Lays) w.Cue("wood", Shrine.Chest + new Vector3(0, Shrine.High, 0), .35f); if (t == Presses) w.Cue("litter-creak", Shrine.Chest + new Vector3(0, Shrine.High, 0), .9f);
        if (t >= Climb) { n.Troop.Tick(t - Climb); if (t < Still && (t - Climb) % Troop.Beat == Troop.Beat / 2) w.Cue("foot-board", Shrine.On(1.8f * MathF.Sin(t), 1.6f * MathF.Cos(t)), .5f); if (t < Climb + 170 && t % 9 == 0) w.Cue("claws-bark", Shrine.On(4 * MathF.Sin(t * 1.7f), 3 * MathF.Cos(t * 1.7f), 2), .3f); }
        if (n.Here) Hang(n, t);
    }

    /// <summary>It sat up there all the time. First only the arm comes, and when the hand lies still the face follows it into the light.</summary>
    private static void Hang(Now n, int t)
    {
        float gone = Easing.Smooth((t - Goes) / 120f), down = Easing.Smooth((t - Comes) / (float)(Lays - Comes)) * (1 - gone), look = Easing.Smooth((t - Face) / 110f) * (1 - gone), breath = MathF.Sin(t * .035f); var p = SatoriPose.Mix(SaruPose.Perch, SaruPose.Reach, down);
        // The hand does not go straight. It stops once over the lid, as over a cup that is too hot, and the fingers open.
        float over = MathF.Exp(-MathF.Pow((t - Lays + 34) / 16f, 2)); p.WristR += new Vector3(.02f * breath * (1 - down), .050f * over + .040f * (1 - Easing.Smooth((t - Presses) / 22f)), 0); p.CurlR = float.Lerp(.42f, -.10f, Easing.Smooth((t - Lays + 40) / 36f)); float lifted = 1 - Easing.Smooth((t - Lays + 24) / 26f); p.AlongR = Vector3.Lerp(p.AlongR, new(0, -.75f, -.65f), lifted * down); p.PalmR = Vector3.Lerp(p.PalmR, new(0, -.65f, .75f), lifted * down);
        p.Front = Vector3.Lerp(new(0, -.95f, .10f), p.Front, look); p.Tilt = .30f * look; p.Lids = .40f; n.Body.Want.AsSpan().Clear(); n.Body.Want[Array.IndexOf(SatoriFace.Shapes, "worry")] = .7f * look; n.Body.Tick(p, !n.Hung); n.Hung = true;
    }
    private static float Open(Now n, float t) => n.T < 0 ? 1 : t < Shut ? float.Lerp(1, Gap, MathF.Pow(t / Shut, 1.7f)) : Gap * (1 - Easing.Smooth((t - Presses) / 22f));

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.It is { Hostile: true } it) { for (int i = 0; i < it.Gifts.Count; i++) { var g = it.Gifts[i]; if (g.Fell < 0) yield return new("sarugami.gift" + i, g.At + new Vector3(0, .4f, 0), "Kick it over", _ => it.Kick(g)) { Reach = 2.3f, Fights = true }; } yield break; }
        if (n.T < 0) yield return new("sarugami.lid", Shrine.Chest + new Vector3(0, .55f, .1f), "Close the lid", g => Of(g).T = 0) { Reach = 2.6f };
    }

    /// <summary>The hall is there for everybody. The chest is there when somebody has to be in it.</summary>
    public static void Place(Canvas canvas, ProjectGame w)
    {
        Repairs.Shows(canvas, w); var n = w.Running is Offering ? Of(w) : null; float t = n == null ? 0 : n.T + canvas.Blend; bool night = w.Hour is > 17.2f or < 6; Shrine.Draw(canvas, n == null ? Stands(w) ? w.Fact("hunt.sarugami") == "" ? 0 : 2 : -1 : n.It != null ? .55f : Open(n, t), n != null || night ? 1 : 0, n != null ? "" : w.Fact("hunt.sarugami") switch { "" => "asks", "killed" => "nuts", "settled" when w.Fact("orchard.pear") == "" => "pear", _ => "" }); if (n == null) return; if (n.It is { } it) { SarugamiFight.Draw(canvas, it); return; }
        Jump(canvas, n, t); if (n.T >= Climb) n.Troop.Draw(canvas, t - Climb); n.Sight.Draw(canvas.Scene, canvas.Eye, canvas.Blend, "dog-in-the-chest"); if (n.Here && n.Hung) SaruLook.Draw(canvas, n.Body, n.Poses, Shrine.On(0, -1.35f, Shrine.Beam + .43f), MathF.PI, shine: .035f * Easing.Smooth((t - Face) / 90f) * (1 - Easing.Smooth((t - Goes) / 90f)));
    }

    /// <summary>Petals round the chest. Whenever something lands on the roof they hop off the boards.</summary>
    private static void Jump(Canvas canvas, Now n, float t)
    {
        var all = new Instance[420]; for (int i = 0; i < all.Length; i++)
        {
            float D(int k) => Maker.Dice(i + k * 977, 871); float a = D(1) * MathF.Tau, r = .85f + 2.9f * MathF.Sqrt(D(2)), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r, since = t < Roof ? 9 : (t - Roof + 40 * D(3)) % 44 / 60, much = t < Roof || t > Still + 8 ? 0 : .35f + .65f * D(4), high = MathF.Max(0, (1.5f * since - 4.9f * since * since) * much), turn = D(5) * MathF.Tau + (high > 0 ? since * 7 * (D(6) - .5f) : 0);
            all[i] = new(Matrix4x4.CreateScale(.8f + .5f * D(7)) * Matrix4x4.CreateRotationX(high * 9 * (D(8) - .5f)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Shrine.On(x, z, .006f + high)), Vector4.One);
        }
        canvas.Scene.Batches.Add(new(Shrine.Leaf, all) { Passes = RenderPass.Color });
    }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.It is { } it) return SarugamiFight.Guide(w, n, it, random, skill); var at = n.T > Face ? Shrine.On(0, -.6f, 3.6f) : n.T > Comes ? Shrine.Chest + new Vector3(0, 1.0f, 0) : Shrine.Chest + new Vector3(0, .5f, 0); var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        return new(LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .06, -.05, .05), LookY: Math.Clamp((pitch - h.Pitch) * .06, -.03, .03), Held: n.T < 0 && n.Age % 60 == 50 ? PlayerButtons.Interact : 0, Pressed: n.T < 0 && n.Age % 60 == 50 ? PlayerButtons.Interact : 0);
    }
}
