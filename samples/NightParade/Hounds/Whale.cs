using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A mother right whale in the bay of Amagaura, forty years after the village killed her and her calf. From the road one sees only her breath, far out. Whoever stands on the rock below her shrine without fire
/// and without a bare blade, and waits, gets a visit: ribs and a jaw, and a back that only the rain draws. She looks for her calf. What lies in the doll of the smallest child can bring it back to her.
/// The way she goes is part of the rules, how she moves her tail only of the picture.
/// </summary>
internal sealed class Whale
{
    internal enum Does { Far, Comes, Lies, Goes, Flees, Meets, Leaves }

    /// <summary>One body in the water: where it is, where it looks, how high its back is, and how much of it is there.</summary>
    internal sealed class Beast
    {
        public Vector3 At, Before, Ahead = new(0, 0, 1), AheadBefore = new(0, 0, 1); /// <summary>How high the sea stands: it falls and rises, see <see cref="Coast.Tides"/>.</summary>
        public float Sea = Isle.Sea; public float Up = -3.4f, UpBefore = -3.4f, Beat, BeatBefore, Force = .5f, Pitch, PitchBefore, Flesh, FleshBefore; public int Next; public long Blew = -10000;
        public readonly (long Tick, Vector3 At, Vector3 Ahead)[] Breaths = new (long, Vector3, Vector3)[3]; private int _breath;
        public void Keep() { (Before, AheadBefore, UpBefore, BeatBefore, PitchBefore, FleshBefore) = (At, Ahead, Up, Beat, Pitch, Flesh); }
        /// <summary>The last places she went through, five in a second, how fast, and how close under the water: that is where the sea burns by night.</summary>
        public readonly (long Tick, Vector3 At, Vector3 Ahead, float Stirs)[] Wake = new (long, Vector3, Vector3, float)[44];
        public void Stir(long tick) { if (tick % 12 == 0) Wake[tick / 12 % Wake.Length] = (tick, At, Ahead, Math.Clamp(.30f + Far(At, Before) * 60 * .22f, 0, 1.4f) * Math.Clamp((Up + 4.6f) / 3.2f, .40f, 1)); }
        public void Swim(Vector3 to, float pace, float turns)
        {
            Ahead = Turn(Ahead, Unit(Flat(to - At)), turns); At += Scale(Ahead, pace / 60); Beat += (.10f + pace * .085f) / 60; Force += (Math.Clamp(.16f + pace * .15f, 0, 1) - Force) * .02f;
        }
        public void Rise(float to, float quick) { float was = Up; Up += Math.Clamp((to - Up) * quick, -.022f, .022f); Pitch += (Math.Clamp((Up - was) * 7, -.16f, .16f) - Pitch) * .05f; }
        public void Blow(long tick) { Blew = tick; Breaths[_breath++ % 3] = (tick, Hole(1), Ahead); }
        /// <summary>Where the breath comes out.</summary>
        public Vector3 Hole(float size) => At with { Y = Sea + Up + 1.66f * size } + Scale(Ahead, 3.55f * size);
    }

    private static readonly ConditionalWeakTable<ProjectGame, Whale> Games = [];
    public static Whale Of(ProjectGame w) => Games.GetValue(w, _ => new(w));
    public static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>Where she lies when she visits somebody on the rock: with one eye at its middle.</summary>
    private static readonly Vector3 Beside = new(-257.8f, 0, 685.1f), Bay = new(-215, 0, 675);
    private static readonly Vector3[] Round = [new(-231, 0, 650), new(-216, 0, 672), new(-206, 0, 684), new(-194, 0, 686), new(-188, 0, 676), new(-202, 0, 660), new(-216, 0, 642)], Wide = [new(-196, 0, 690), new(-160, 0, 730), new(-132, 0, 752), new(-128, 0, 738), new(-158, 0, 706), new(-186, 0, 672)],
        In = [new(-238, 0, 650), new(-251, 0, 662), new(-257.6f, 0, 673)], Off = [new(-257, 0, 702), new(-247, 0, 711), new(-238, 0, 700)], Out = [new(-256, 0, 704), new(-244, 0, 709), new(-234, 0, 688), new(-204, 0, 682), new(-190, 0, 706), new(-176, 0, 726), new(-150, 0, 752)];

    public readonly Beast Mother = new(), Calf = new(); public Does Now { get; private set; } = Does.Far; public int Ticks { get; private set; } public int Rests; private int _still, _alone, _heard, _next = 300, _call = 900; private bool _here;
    public bool Paired; public long Touched = -1, Nudged = -1; private bool _greeted;
    /// <summary>What the calf knows of the place where it comes up: before her mouth, looking at her.</summary>
    private static readonly Vector3 Meets = Beside + new Vector3(1.15f, 0, 10.4f);

    private Whale(ProjectGame w)
    {
        bool Is(string word) => (w.Staged ?? Show.Stage)?.Contains(word, StringComparison.Ordinal) == true;
        if (Is(":whale-sea")) { w.Facts["whale.end"] = "sea"; Lay(); To(Does.Meets); } else if (Is(":whale-after")) { w.Facts["whale.end"] = "sea"; Paired = true; } else if (Is(":whale-grave")) { w.Facts["whale.end"] = "grave"; Lay(); } else if (Is(":whale-near")) { w.Hunter.Lamp.Lit = false; Lay(); }
        else (Mother.At, Mother.Ahead) = (Round[0], new(0, 0, 1));
        Mother.Keep(); Calf.Keep();
    }
    private void Lay() { (Mother.At, Mother.Ahead, Mother.Up, Mother.Force) = (Beside, new(0, 0, 1), -.86f, .1f); To(Does.Lies); _next = 90; }
    private void To(Does now) { (Now, Ticks) = (now, 0); if (now is Does.Comes or Does.Goes or Does.Flees or Does.Leaves) Mother.Next = 0; }

    /// <summary>Whether she lies beside the rock, so that a hand reaches her.</summary>
    public bool Near => Now is Does.Lies or Does.Meets && Ticks < Parts;
    /// <summary>Whether it is dark enough for one who does not search any more.</summary>
    private static bool Night(ProjectGame w) => w.Hour is > 18.6f or < 5.2f;
    /// <summary>Fire or a bare blade: that is what the men had who stood round the bay.</summary>
    private static bool Scares(ProjectGame w) => w.Hunter.Lamp is { Lit: true, Yours: true } || w.Hunter.Lamp.Burns > 0 || w.Hunter.Act == Act.Cut || w.Hunter.Guarding || w.Hunter.Bow.Drawn > 0;

    // ---------------------------------------------------------------- the rules

    private const int Answers = 170, Grows = 300, Full = 1080, Greets = 1320, Back = 2700, Parts = 3500;
    public static void Tick(ProjectGame w) { if (Far(w.Hunter.Feet, Bay) > 420) { if (Games.TryGetValue(w, out var gone)) gone._here = false; return; } Of(w).Step(w); }

    private void Step(ProjectGame w)
    {
        Mother.Sea = Calf.Sea = Coast.Tides.Level(w);
        string end = w.Fact("whale.end"); if (!_here) { _here = true; if (end == "sea" && Now != Does.Meets) { Paired = true; (Mother.At, Mother.Flesh) = (Wide[0], 1); (Calf.At, Calf.Flesh, Calf.Ahead) = (Wide[0] + new Vector3(3, 0, -1), 1, Mother.Ahead); To(Does.Far); Mother.Next = 1; } }
        Mother.Keep(); Calf.Keep(); Ticks++; if (Rests > 0) Rests--; bool rock = WhaleShrine.OnRock(w.Hunter.Feet), scares = Scares(w); float near = Far(w.Hunter.Feet, Mother.At); _still = rock && !scares ? _still + 1 : 0; _alone = Far(w.Hunter.Feet, WhaleShrine.Rock) < 24 ? 0 : _alone + 1;
        if (end == "" && scares && near < 34 && Now is (Does.Comes or Does.Lies))
        {
            To(Does.Flees); Rests = 60 * 22; w.Cue("splash", Mother.At with { Y = Mother.Sea }, 1.4f); w.Cue("whale-call", Mother.At with { Y = Mother.Sea }, 1);
            if (w.Fact("whale.fled") == "") { w.Facts["whale.fled"] = "1"; w.Tell(w.Hunter.Lamp is { Lit: true, Yours: true } ? "She saw the light, and went." : "She saw the blade, and went.", 220); }
        }
        // One sees it before one hears it.
        if (_heard > 0 && --_heard == 0) w.Cue("whale-breath", Mother.Hole(1), 1);
        switch (Now)
        {
            case Does.Far:
                Follow(Mother, Paired ? Wide : Round, true, Paired ? 1.7f : 2.0f, .0055f); if (Paired) Beside_(1); Swell(w, 3);
                if (end == "grave" ? Night(w) && Rests == 0 : end == "" && _still > 240 && Rests == 0) To(Does.Comes); break;
            case Does.Comes:
                float left = Far(Mother.At, Beside); if (Mother.Next < In.Length && Far(Mother.At, In[Mother.Next]) < 5) Mother.Next++; bool last = Mother.Next >= In.Length;
                if (last) { Mother.Ahead = Turn(Mother.Ahead, Unit(new Vector3(Math.Clamp((Beside.X - Mother.At.X) * .12f, -.5f, .5f), 0, 1)), .012f); float pace = Math.Clamp(left * .30f, .25f, 3.4f); Mother.At += Scale(Mother.Ahead, pace / 60); Mother.At.X += (Beside.X - Mother.At.X) * .01f; Mother.Beat += (.08f + pace * .07f) / 60; Mother.Force += (.10f + pace * .10f - Mother.Force) * .02f; if (Mother.At.Z >= Beside.Z - .1f) To(Does.Lies); }
                else Mother.Swim(In[Mother.Next], 4.2f, .010f);
                Mother.Rise(last && left < 14 ? -.9f : -2.5f, .02f); if (last && Ticks % 240 == 0 && left < 20) w.Cue("whale-bones", Mother.At with { Y = Mother.Sea - 1 }, .6f); if (end == "" && _alone > 480 || end == "grave" && !Night(w)) Leave(20); break;
            case Does.Lies:
                Ride(w); if (Ticks % 760 == 200 && end == "") w.Cue("whale-call", Mother.Hole(1), 1); if (end == "grave" ? !Night(w) : _alone > 420 || Ticks > 60 * 100) Leave(end == "grave" ? 30 : 14); break;
            case Does.Goes or Does.Flees:
                if (Far(Mother.At, Off[Mother.Next]) < 6 && ++Mother.Next == Off.Length) { To(Does.Far); Mother.Next = 1; break; }
                Mother.Swim(Off[Mother.Next], Now == Does.Flees ? 5.4f : MathF.Min(2.6f, .3f + Ticks * .012f), .011f); Mother.Rise(-3.4f, Now == Does.Flees ? .05f : .012f); break;
            case Does.Meets: Meet(w); break;
            case Does.Leaves:
                if (Far(Mother.At, Out[Mother.Next]) < 7 && ++Mother.Next == Out.Length) { To(Does.Far); Paired = true; Mother.Next = 2; break; }
                Mother.Swim(Out[Mother.Next], MathF.Min(2.3f, .2f + Ticks * .006f), .007f); Beside_(MathF.Min(1, Ticks / 400f)); Swell(w, 4); break;
        }
        Mother.Stir(w.Tick); if (Paired || Now is Does.Meets or Does.Leaves) Calf.Stir(w.Tick);
        if (Now is Does.Far && end == "" && --_call <= 0) { _call = 60 * 38 + (int)(w.Tick % 500); w.Cue("whale-call", Mother.At with { Y = Mother.Sea }, .8f); }
    }
    private void Leave(int seconds) { To(Does.Goes); Rests = 60 * seconds; }

    private static void Follow(Beast b, Vector3[] way, bool round, float pace, float turns) { if (b.Next >= way.Length) b.Next = 0; if (Far(b.At, way[b.Next]) < 9) b.Next = (b.Next + 1) % way.Length; b.Swim(way[b.Next], pace, turns); }

    /// <summary>She comes up for some breaths, one after the other, and then goes down for a while.</summary>
    private int _breaths; private void Swell(ProjectGame w, int many)
    {
        _next--; bool up = (_next < 100 || _breaths > 0) && Far(Coast.Skiff.At(Coast.Skiff.Of(w), 0).Translation, Mother.At) > 13; Mother.Rise(up ? -1.05f : -3.6f, .02f); if (_next > 0) return; if (!up || Mother.Up < -1.5f) { _next = 1; return; }
        Mother.Blow(w.Tick); _heard = 1 + (int)(Far(w.Hunter.Feet, Mother.At) / 5.7f); _breaths = (_breaths + 1) % many; _next = _breaths == 0 ? 60 * 11 : 60 * 5;
    }
    /// <summary>She lies in the water, sinks a little with each breath out and comes up again with the next one.</summary>
    private void Ride(ProjectGame w)
    {
        Mother.At += Scale(Beside - Mother.At, .01f); Mother.Ahead = Turn(Mother.Ahead, new(0, 0, 1), .004f); Mother.Beat += .07f / 60; Mother.Force += (.09f - Mother.Force) * .02f; Mother.Rise(-.86f - .16f * SinCos(Ticks * .011).Sin, .05f);
        if (--_next > 0) return; Mother.Blow(w.Tick); w.Cue("whale-breath", Mother.Hole(1), 1.2f); _next = 60 * 9 + (int)(w.Tick % 90);
    }

    /// <summary>The calf keeps to the side of its mother and a little behind her eye.</summary>
    private void Beside_(float keeps)
    {
        var side = Right(Mother.Ahead); var goal = Mother.At + Scale(side, -2.75f) + Scale(Mother.Ahead, 1.1f); var way = goal - Calf.At; way.Y = 0; float gap = Length(way);
        Calf.At += Scale(way, MathF.Min(1, (.010f + .012f * keeps) * MathF.Min(1, 2.6f / MathF.Max(gap, .01f)))); Calf.Ahead = Turn(Calf.Ahead, gap > 2.5f ? Unit(Mother.Ahead + Scale(way, .25f)) : Mother.Ahead, .013f); Calf.Beat += (.35f + gap * .06f) / 60; Calf.Force += (.55f - Calf.Force) * .02f; Calf.Rise(Mother.Up + .72f, .04f);
    }

    /// <summary>Somebody laid what the calf hears with into the water, and she was there.</summary>
    public void Give(ProjectGame w) { w.Facts["whale.end"] = "sea"; w.Facts.Remove("whale.ear"); To(Does.Meets); (Touched, Nudged, _greeted) = (-1, -1, false); w.Cue("ear-hum", WhaleShrine.Edge, 1.3f); w.Cue("splash", WhaleShrine.Edge, .3f); }
    private void Meet(ProjectGame w)
    {
        if (Ticks == 1) { (Calf.At, Calf.Ahead, Calf.Up, Calf.Flesh, Calf.Force) = (Meets + new Vector3(3.5f, 0, 5), Unit(new(-.4f, 0, -1)), -3.6f, 0, .4f); Calf.Keep(); _next = 700; }
        if (Ticks == Answers) w.Cue("whale-answer", Calf.At with { Y = Mother.Sea }, 1); if (Ticks == Answers + 200) w.Cue("whale-call", Mother.Hole(1), 1.2f); if (Ticks == Answers + 330) w.Cue("whale-answer", Calf.Hole(.38f), 1);
        // Then the small one comes along the edge of the rock and looks at whoever stands there.
        bool visits = Ticks is >= Greets and < Back; if (visits)
        {
            var me = w.Hunter.Feet; var goal = new Vector3(Math.Clamp(me.X + .9f, -265.2f, -262.2f), 0, WhaleShrine.Rock.Z + 6.25f); var way = goal - Calf.At; way.Y = 0; float gap = Length(way);
            Calf.At += Scale(way, MathF.Min(.012f, .016f / MathF.Max(gap, .01f))); Calf.Ahead = Turn(Calf.Ahead, gap > 1.6f ? Unit(way) : Unit(new(-1, 0, -.12f)), .011f); Calf.Beat += (.22f + gap * .10f) / 60; Calf.Force += ((gap > 1 ? .5f : .2f) - Calf.Force) * .02f;
            if (gap < 1.3f && !_greeted) { _greeted = true; Calf.Blow(w.Tick); w.Cue("whale-breath-small", Calf.Hole(.38f), 1.2f); }
            float push = Nudged < 0 ? 0 : Ease((w.Tick - Nudged) / 40f) * (1 - Ease((w.Tick - Nudged - 80) / 90f)); Calf.Rise((gap < 2 ? -.10f : -.24f) - .04f * SinCos(Ticks * .02).Sin + .26f * push, .05f);
        }
        else if (Ticks < Back + 420) { var way = Meets - Calf.At; way.Y = 0; Calf.At += Scale(way, .006f); Calf.Ahead = Turn(Calf.Ahead, Unit(Flat(Mother.At + Scale(Mother.Ahead, 6.5f) - Calf.At)), .010f); Calf.Beat += .32f / 60; Calf.Force += (.30f - Calf.Force) * .02f; Calf.Rise(-.22f - .05f * SinCos(Ticks * .02).Sin, .02f); }
        else Beside_(.2f);
        // Flesh comes from the tail to the head, on the small one first.
        Calf.Flesh = Ease((Ticks - Grows) / 420f); Mother.Flesh = Ease((Ticks - Grows - 180) / 600f); Ride(w); Mother.Force += .0012f;
        if (Ticks == 820 || Ticks > 1000 && !visits && Ticks % 520 == 0) { Calf.Blow(w.Tick); Array.Fill(Calf.Breaths, (w.Tick, Calf.Hole(.38f), Calf.Ahead), 0, 1); w.Cue("whale-breath-small", Calf.Hole(.38f), 1); }
        if (Ticks >= Parts || Touched >= 0 && Ticks > Back + 420 && w.Tick - Touched > 60 * 9 || _alone > 900 && Ticks > Full) { To(Does.Leaves); w.Cue("whale-answer", Calf.Hole(.38f), .8f); }
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Whether the small one waits at the edge for a hand.</summary>
    public bool Curious => Now == Does.Meets && _greeted && Ticks < Back - 120 && Nudged < 0;
    public bool Warm => Now == Does.Meets && Ticks > Full && Touched < 0;

    // ---------------------------------------------------------------- the picture

    private static readonly Mesh Spark = Solid.Sphere(1, 6, 2).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.10f, .62f, 1.05f)));
    /// <summary>By night the sea burns blue where something large goes through it. So one sees which way she turns before one sees her.</summary>
    private static void Burns(ProjectGame w, Canvas canvas, Beast b, float size)
    {
        float dark = MathF.Max(Easing.Smooth((w.Hour - 18.2f) / 1.4f), Easing.Smooth((5.4f - w.Hour) / 1.2f)); if (dark <= .02f) return; var at = canvas.Between(b.Before, b.At) with { Y = b.Sea }; var all = new List<Instance>(); float stirs = 0, more = 1 + .9f * Easing.Smooth((Vector3.Distance(canvas.Eye, at) - 25) / 45);
        foreach (var (tick, on, ahead, force) in b.Wake)
        {
            float since = (w.Tick - tick + canvas.Blend) / 60; if (tick == 0 || since is < 0 or > 8.6f) continue; if (since < .4f) stirs = MathF.Max(stirs, force); var side = Right(ahead); int row = (int)(tick / 12 % 9973);
            for (int k = 0; k < 6; k++)
            {
                // Two arms that open behind her, and between them what is still turning from the beat of the tail.
                float own = SeededNoise.At(row, k + 60), life = since / (4.6f + 4 * own); if (life >= 1) continue; float off = k < 4 ? (k % 2 * 2 - 1) * (1.15f + .42f * since + .5f * own) : (own - .5f) * 1.6f, wide = size * more * dark * force * MathF.Min(1, since * 1.6f + .2f) * MathF.Pow(1 - life, .7f) * (.75f + .35f * MathF.Sin(canvas.Time * (2 + 3 * own) + own * 40));
                var p = on + Scale(side, off * size) - Scale(ahead, (own * 1.6f + 1.2f - (k < 4 ? 3.6f : -2.4f)) * size); all.Add(new(Matrix4x4.CreateScale((.05f + .07f * own) * wide, .012f, (.26f + .55f * own) * wide) * Matrix4x4.CreateRotationY(MathF.Atan2(-ahead.X, -ahead.Z) + (k < 4 ? (k % 2 * 2 - 1) * -.22f : own - .5f)) * Matrix4x4.CreateTranslation(p with { Y = b.Sea + .045f }), Vector4.One));
            }
        }
        if (all.Count == 0) return; canvas.Scene.Batches.Add(new(Spark, [.. all]) { Id = size < 1 ? "calf-fire" : "whale-fire", Passes = RenderPass.Color });
        if (stirs > 0 && Vector3.Distance(canvas.Eye, at) < 90) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, 1.9f * size, 0), new Vector3(.16f, .62f, 1) * (.9f * size * dark * stirs), 13 * size) with { Scatter = .15f });
    }
    private static readonly PuffField Mist = new(192, new() { Erosion = .9f, Translucency = .85f, Billows = 2.2f });
    /// <summary>Two streams side by side that go up like a fan, stand for a moment, and drift away with the wind.</summary>
    private static void Breathes(ProjectGame w, Canvas canvas, Beast b, float size)
    {
        foreach (var (tick, at, ahead) in b.Breaths)
        {
            float since = (w.Tick - tick + canvas.Blend) / 60; if (tick == 0 || since is < 0 or > 6.5f) continue; var side = Right(ahead); float far = Vector3.Distance(canvas.Eye, at), more = 1 + 1.2f * Easing.Smooth((far - 40) / 90);
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 15; k++)
            {
                float t = since - k * .055f; if (t <= 0) continue; float own = SeededNoise.At(k, s + 3 + (int)(tick % 97)), top = (1.6f + 3.9f * (k / 14f) * (.75f + .5f * own)) * size * more, up = top * (1 - MathF.Exp(-3.1f * t)) - .16f * t * t, life = MathF.Min(1, t / (3.2f + 2.6f * own)); if (life >= 1) continue;
                var p = at + Scale(side, s * (.14f * size + up * .24f)) + new Vector3(.35f * t + (own - .5f) * .5f * t * size, MathF.Max(.05f, up), .15f * t) - Scale(ahead, up * .10f); float wide = size * more * (.20f + .62f * MathF.Sqrt(t) * (.7f + .5f * own));
                Mist.Add(new(p, wide, new(.80f, .87f, .95f), .62f * MathF.Min(1, t * 6) * (1 - life) * (1 - life * .4f), own, 0, life, canvas.Time - t));
            }
        }
    }

    public static void Draw(ProjectGame w, Canvas canvas) => Each(w, canvas, (b, at, beat, flesh, id) => WhaleBody.Draw(canvas.Scene, canvas.Eye, at, beat, b.Force, 0, flesh, id));
    /// <summary>What is above the water: call it after the water has been drawn.</summary>
    public static void Over(ProjectGame w, Canvas canvas)
    {
        float rain = Math.Clamp(Skies.Air.Over(w, Beside).Rain * 1.6f, .30f, 1); Mist.Clear(); if (Vector3.Distance(canvas.Eye, Bay) < 430 && Games.TryGetValue(w, out var n) && n._here) { Breathes(w, canvas, n.Mother, 1); Breathes(w, canvas, n.Calf, .38f); Burns(w, canvas, n.Mother, 1); Burns(w, canvas, n.Calf, .42f); }
        Each(w, canvas, (b, at, beat, flesh, id) => WhaleBody.Rain(canvas.Scene, canvas.Eye, at, beat, b.Force, 0, flesh, id, rain)); Mist.Draw(canvas.Scene);
    }
    private static void Each(ProjectGame w, Canvas canvas, Action<Beast, Matrix4x4, float, float, string> draw)
    {
        if (Vector3.Distance(canvas.Eye, Bay) > 430 || !WhaleBody.Ahead() || !Games.TryGetValue(w, out var n) || !n._here) return;
        One(n.Mother, 1, "whale"); if (n.Paired || n.Now is Does.Meets or Does.Leaves) One(n.Calf, .38f, "calf");
        void One(Beast b, float size, string id)
        {
            var at = canvas.Between(b.Before, b.At); float up = float.Lerp(b.UpBefore, b.Up, canvas.Blend), flesh = float.Lerp(b.FleshBefore, b.Flesh, canvas.Blend), pitch = float.Lerp(b.PitchBefore, b.Pitch, canvas.Blend); var ahead = Vector3.Normalize(Vector3.Lerp(b.AheadBefore, b.Ahead, canvas.Blend));
            float off = Vector3.Distance(canvas.Eye, at); if (off > 260 || up < -2.6f && off > 60 || !canvas.Sees(at with { Y = b.Sea }, 9 * size, 260)) return;
            draw(b, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(pitch) * Matrix4x4.CreateRotationY(MathF.Atan2(-ahead.X, -ahead.Z)) * Matrix4x4.CreateTranslation(at with { Y = b.Sea + up }), float.Lerp(b.BeatBefore, b.Beat, canvas.Blend), flesh, id);
        }
    }
}
