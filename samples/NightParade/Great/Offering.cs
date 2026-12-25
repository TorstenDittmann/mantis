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
/// Many small feet run over the roof, then nothing moves any more, and a hand as long as your arm comes down out of the dark and is laid on the lid, quite gently. Only the studio begins it.
/// </summary>
internal sealed class Offering : Hunt
{
    public override string Id => "sarugami";
    public override string Title => "The tenth basket";
    public override Place Where => Isle.Of("orchard");
    public override Step[] Steps { get; } = [new("chest", Chest)];
    public override bool Ready(ProjectGame w) => false;

    /// <summary>The ticks at which things happen, counted from the moment in which you let go of the lid.</summary>
    internal const int Shut = 34, Roof = 90, Climb = 190, Still = 510, Comes = 552, Lays = 666, Presses = 712, Face = 800, Goes = 1050, Ends = 1300;
    /// <summary>How far the lid stands open while a nose is in the gap.</summary>
    private const float Gap = .070f;
    internal sealed class Now { public int T = -1, Age; public readonly SaruMotion Body = new(); public readonly DogMotion Dog = new(3); public readonly DogSight Sight; public readonly SkinPose?[] Poses = new SkinPose?[3]; public readonly Troop Troop = new() { Stops = Still - Climb }; public bool Hung; public float Low = .04f; public Now() => Sight = new(Dog); public bool Here => T >= Still - 30; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); w.Hunter.Seated = false; w.Hunter.Low = 1.02f; Games.AddOrUpdate(w, new()); w.Dog.Go(Dogs.Heel); }

    private static IEnumerable<Func<bool>> Chest(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; Games.AddOrUpdate(w, n = new()); h.Place(Shrine.Seat, new(0, 0, -1)); h.Seated = true; h.Low = .92f; h.Yaw = h.YawBefore = 0; h.Pitch = h.PitchBefore = -.34; if (h.Lamp.Lit) h.Lamp.Lit = false; w.Dog.Go(Dogs.Away);
        yield return () => n.T > Ends;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; n.Age++; h.Feet = h.FeetBefore = Shrine.Seat; w.Dog.Go(Dogs.Away); if (n.T >= 0) n.T++; int t = n.T;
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
        var n = Of(w); if (n.T < 0) yield return new("sarugami.lid", Shrine.Chest + new Vector3(0, .55f, .1f), "Close the lid", g => Of(g).T = 0) { Reach = 2.6f };
    }

    /// <summary>The hall is there for everybody. The chest is there when somebody has to be in it.</summary>
    public static void Place(Canvas canvas, ProjectGame w)
    {
        var n = w.Running is Offering ? Of(w) : null; float t = n == null ? 0 : n.T + canvas.Blend; bool night = w.Hour is > 17.2f or < 6; Shrine.Draw(canvas, n == null ? -1 : Open(n, t), n != null || night ? 1 : 0); if (n == null) return;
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
        var n = Of(w); var h = w.Hunter; var at = n.T > Face ? Shrine.On(0, -.6f, 3.6f) : n.T > Comes ? Shrine.Chest + new Vector3(0, 1.0f, 0) : Shrine.Chest + new Vector3(0, .5f, 0); var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        return new(LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .06, -.05, .05), LookY: Math.Clamp((pitch - h.Pitch) * .06, -.03, .03), Held: n.T < 0 && n.Age % 60 == 50 ? PlayerButtons.Interact : 0, Pressed: n.T < 0 && n.Age % 60 == 50 ? PlayerButtons.Interact : 0);
    }
}
