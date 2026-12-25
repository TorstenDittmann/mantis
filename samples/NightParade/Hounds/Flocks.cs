using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The crows along the trail. They hear better than any beast, and the beast listens to them. Walk, and they only turn their heads.
/// Run, and they are gone, and everything in the wood knows where you are. But when they fly up without you, somebody else is there: over your head, away from what stands behind the trees.
/// </summary>
internal sealed class Flocks
{
    internal sealed class Flock(Vector3 at, int count, bool tree)
    {
        public readonly Vector3 At = at; public readonly int Count = count; public readonly bool Tree = tree;
        /// <summary>Ticks since they flew up, 0 while they sit. Uneasy goes to 1 as somebody comes too near.</summary>
        public int Gone; public float Uneasy; public Vector3 From;
        public int Called;
        /// <summary>Seconds that they live, faster the more uneasy they are. For the eye alone.</summary>
        public float Lived, LivedBefore, UneasyBefore;
    }

    /// <summary>At the snapped tree, over the camp, at the end of the false trail, and before the den.</summary>
    private static readonly Vector3[] Spots = [new(-12.3f, 0, -40), Valley.Camp + new Vector3(1, 0, -2), Valley.DeadEnd + new Vector3(2, 0, 17), Valley.Den + new Vector3(11.5f, 0, 10.5f)], Views = [new(-4.7f, 0, -32), default, Valley.DeadEnd, Valley.Den];
    public readonly Flock[] All = [new(Ground.On(Spots[0]), 6, true), new(Ground.On(Spots[1]), 4, false), new(Ground.On(Spots[2]), 7, true), new(Ground.On(Spots[3]), 6, true)];
    /// <summary>No tree grows round a dead one with crows, nor between it and the way.</summary>
    public static bool Clear(Vector3 p) { for (int i = 0; i < 4; i++) if (i != 1 && (Far(p, Spots[i]) < 4.2f || Ground.SegmentFar(p, Spots[i], Views[i]) < 1.7f)) return true; return false; }
    private Flock Watch => All[2];
    private Flock Guard => All[3];
    private bool _begun, _woken;

    public void Tick(ProjectGame game)
    {
        var hunter = game.Hunter; if (game.Chapter == Chapter.Free) return;
        // Who comes back to a trail finds the crows gone that he has passed.
        if (!_begun) { _begun = true; foreach (var f in All) if (Valley.Near(f.At).Along < game.Trail.Reached - 6) f.Gone = 100000; }
        // It sleeps with one ear on the crows.
        if (_woken && game.Chapter == Chapter.Den && game.Ape.Mood == Mood.Rest && game.Since > 40) { _woken = false; game.Ape.Go(Mood.Stalk); game.Cue("roar", game.Ape.Head, 1.3f); game.Dog.Go(Dogs.Fight); }
        for (int i = 0; i < All.Length; i++)
        {
            var f = All[i]; (f.LivedBefore, f.UneasyBefore) = (f.Lived, f.Uneasy); f.Lived += (.55f + .75f * f.Uneasy) / 60; if (f.Gone > 0) { f.Gone++; if (f.Gone is 34 or 95) game.Cue("caw", f.At + new Vector3(0, 9, 0) + Scale(Unit(Flat(f.At - f.From)), f.Gone * .1f), .8f); continue; }
            if (game.Chapter == Chapter.Litter || game.Chapter == Chapter.Clearing) continue;
            float far = Far(f.At, hunter.Feet); if (far > 70) continue;
            float close = 3.6f + 8.5f * hunter.Noise, wary = Math.Clamp(1 - (far - close) / 7, 0, 1); f.Uneasy = Mix(f.Uneasy, wary, .08f);
            if (f.Uneasy > .45f && f.Called == 0) { f.Called = 1; game.Cue("caw", f.At + new Vector3(0, 3, 0), .55f); } else if (f.Uneasy < .1f) f.Called = 0;
            bool foe = game.Ape.Here && game.Chapter != Chapter.Den && Far(f.At, game.Ape.Feet) < 16, warned = f == Watch && game.Dog.Mood == Dogs.Warn && game.Dog.Ticks > 46;
            if (far < close || foe || warned) Fly(game, f, foe ? game.Ape.Feet : warned ? f.At + Scale(Unit(Flat(f.At - hunter.Feet)), 7) : hunter.Feet, far < close);
        }
    }

    private void Fly(ProjectGame game, Flock f, Vector3 from, bool yours)
    {
        (f.Gone, f.From) = (1, from); game.Cue("wings", f.At + new Vector3(0, 3, 0), 1.2f); game.Cue("caw", f.At + new Vector3(0, 4, 0), 1.2f);
        _woken |= f == Guard && yours;
    }

    // ---- For the eye alone

    private static float Dice(int i, int k) => Craft.Roll(i, k);
    private static float Smooth(float a, float b, float x) => Grain.Smooth(a, b, x);
    private readonly Crow.Many _many = new();
    private static Mesh Snag => field ??= Finds.Snag();
    private Batch? _snags;

    /// <summary>Where a crow of a flock sits, and where it looks.</summary>
    private static (Vector3 At, float Turn) Perch(Flock f, int i, int salt)
    {
        float turn = MathF.Tau * Dice(i + salt, 1);
        if (!f.Tree) return (f.At + new Vector3(-1.55f + i * 1.0f + .2f * Dice(i, 2), Finds.Ridge(-1.55f + i * 1.0f + .2f * Dice(i, 2)), 0) + new Vector3(0, 0, .22f + .37f * (-1.55f + i)), turn);
        // Two search the ground under the tree, the others sit in it.
        if (i < 2) return (Ground.On(f.At + new Vector3(1.6f * MathF.Cos(i * 2.4f + salt), 0, 1.9f * MathF.Sin(i * 2.4f + salt)), .012f), turn);
        var (limb, along) = Finds.Limb((i - 2) % 5, .52f + .4f * Dice(i + salt, 3)); return (f.At + limb, MathF.Atan2(along.Z, along.X) + (Dice(i, 4) > .5f ? 0 : MathF.PI));
    }

    public void Draw(Canvas canvas, ProjectGame game)
    {
        canvas.Scene.Batches.Add(_snags ??= new(Snag, [.. All.Where(f => f.Tree).Select(f => new Instance(Matrix4x4.CreateTranslation(f.At), Vector4.One))]) { Id = "snag", StaticTransforms = true });
        _many.Eye = canvas.Eye;
        for (int k = 0; k < All.Length; k++)
        {
            var f = All[k]; float uneasy = float.Lerp(f.UneasyBefore, f.Uneasy, canvas.Blend), lived = float.Lerp(f.LivedBefore, f.Lived, canvas.Blend), gone = f.Gone == 0 ? 0 : (f.Gone - 1 + canvas.Blend) / 60, time = canvas.Time; if (gone > 9 || !canvas.Sees(f.At + new Vector3(0, 4, 0), f.Gone > 0 ? 40 : 6, 90)) continue;
            // The moon finds a dead tree more easily than a living one.
            if (f.Tree) { var from = f.At + new Vector3(5, 13, 6); canvas.Lights.Add(LocalLight.Spot(from, new Vector3(.50f, .68f, 1) * 150, 24, Vector3.Normalize(f.At + new Vector3(0, 3, 0) - from), .16f, .36f)); }
            for (int i = 0; i < f.Count; i++)
            {
                int id = k * 16 + i; var (at, turn) = Perch(f, i, k * 7); float later = .02f + .5f * Dice(id, 5), t = gone - later;
                if (f.Gone == 0 || t < 0)
                {
                    // A head never turns slowly. It stands still, and the next moment it looks somewhere else.
                    float clock = lived * (.8f + .4f * Dice(id, 6)) + Dice(id, 7) * 50; int now = (int)MathF.Floor(clock); float turned = Smooth(0, .10f, clock - now);
                    Vector2 Look(int n) => new((Dice(id * 97 + n, 8) - .5f) * 2.4f, (Dice(id * 97 + n, 9) - .4f) * .5f); var look = Vector2.Lerp(Look(now - 1), Look(now), turned);
                    var to = canvas.Eye - at; float eye = MathF.Atan2(to.X, -to.Z) - turn; eye -= MathF.Round(eye / MathF.Tau) * MathF.Tau; look = Vector2.Lerp(look, new(Math.Clamp(eye, -1.7f, 1.7f), .15f), Smooth(.35f, .7f, uneasy + .2f * Dice(id, 10)));
                    // On the ground it pecks, in the tree it wipes its beak or calls.
                    float bow = f.Tree && i < 2 ? .62f * Smooth(.30f, .55f, MathF.Sin(clock * 1.7f)) * (.6f + .4f * MathF.Abs(MathF.Sin(clock * 11))) * (1 - uneasy) : .06f * MathF.Sin(time * 1.1f + id); float crouch = f.Gone > 0 ? .30f : .16f * uneasy;
                    bool calls = uneasy > .5f && Dice(id * 31 + now, 11) > .6f && clock - now is > .2f and < .55f; _many.Sit(at, turn, bow + crouch + (calls ? .22f : 0), look, calls); continue;
                }
                // Up and away from what comes, each its own way, then round between the crowns and out of sight.
                var away = Vector3.Normalize(f.At - f.From + new Vector3(.01f, 0, 0)) with { Y = 0 }; float spread = (Dice(id, 12) - .5f) * 1.7f, curve = (Dice(id, 13) - .5f) * .55f;
                Vector3 Path(float s) { s = MathF.Max(0, s); float a = MathF.Atan2(away.X, -away.Z) + spread + curve * s, run = 7.6f * (s - (1 - MathF.Exp(-1.3f * s)) / 1.3f); var way = new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)); return at + way * run + new Vector3(0, 2.4f * (1 - MathF.Exp(-1.6f * s)) + (9 + 5 * Dice(id, 14)) * (1 - MathF.Exp(-.24f * s)), 0); }
                var here = Path(t); var ahead = Path(t + .06f) - here; float strength = t < 2.2f ? 1 : .55f + .45f * Smooth(-.2f, .4f, MathF.Sin(t * 2.3f + id)), beat = t * (5.6f - Smooth(1, 4, t) * 1.6f) + Dice(id, 15); bool cries = MathF.Sin(t * 5 + id * 2) > .75f;
                _many.Fly(here, ahead.LengthSquared() < 1e-8f ? new(0, 1, -.01f) : ahead, curve * 1.4f, beat, strength, cries);
            }
            // A few feathers come down, rocking, long after the noise.
            if (gone > .15f) for (int i = 0; i < 5; i++)
            {
                float t = gone - .15f - .2f * i; if (t < 0) continue; int id = k * 31 + i; var (at, _) = Perch(f, i % f.Count, k * 7); float drop = .62f * t + .08f * MathF.Sin(t * 5), rock = MathF.Sin(t * 2.5f + i); var p = at + new Vector3(.35f * rock + .2f * t * (Dice(id, 16) - .5f), .5f - drop, .3f * MathF.Cos(t * 2.1f + i)); float floor = Ground.Height(p.X, p.Z) + .01f; if (p.Y < floor) { p.Y = floor; rock = 0; }
                _many.Feather(Matrix4x4.CreateRotationZ(rock * .7f) * Matrix4x4.CreateRotationY(i * 1.3f + t * .6f) * Matrix4x4.CreateTranslation(p));
            }
        }
        _many.Draw(canvas.Scene);
    }
}
