using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Hounds;

/// <summary>Draws the hunter's dog, and puts it on the turntable: show:dog, or an act such as show:dog-track.</summary>
internal static class DogShape
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DogMotion, DogSight> Sights = [];

    private static readonly Homes.House Chip = new("bark-chip", (m, _, _) => m.Tube(Homes.Looks.Cedar, [new(-.022f, 0, 0), new(-.006f, .003f, .001f), new(.020f, .001f, 0)], t => .0045f - .002f * t, null, 5, null, 0, true), .05f) { Layers = 1 | DogSight.Own };
    public static void Draw(Canvas canvas, Dog dog)
    {
        if (!canvas.Sees(dog.Feet, 1, 160)) return;
        // In the crown of the cedar the moon shines straight on it. Its coat is a little damp from the mist, or it would be white like a toy.
        var sight = Sights.GetValue(dog.Motion, m => new(m)); sight.Wet = MathF.Max(dog.Mood == Dogs.Taken ? .15f : 0, dog.Soaked * .8f); sight.Draw(canvas.Scene, canvas.Eye, canvas.Blend);
        Spray(canvas, dog);
        if (dog.Shows < .01f) return;
        // What it says matters now, so the moon finds it: a rim on its back from behind, and a little of the mist's light on the side one sees. In the litter it is the bearers' lantern that shines through to its face.
        var at = canvas.Between(dog.Before, dog.Feet); var you = canvas.Eye - at; you.Y = 0; you = you.LengthSquared() < .01f ? Vector3.UnitZ : Vector3.Normalize(you); var side = new Vector3(-you.Z, 0, you.X); bool bars = dog.Mood == Dogs.Bars;
        void Falls(Vector3 from, Vector3 light, float range) => canvas.Lights.Add(LocalLight.Point(at + from, light * dog.Shows, range) with { Scatter = 0, Layers = DogSight.Own });
        Falls(-you * 1.0f + side * .55f + new Vector3(0, 1.75f, 0), new Vector3(.52f, .70f, 1) * (bars ? .05f : .11f), 3.2f);
        Falls(-you * .7f - side * .9f + new Vector3(0, 1.30f, 0), new Vector3(.52f, .70f, 1) * (bars ? .025f : .04f), 3.2f);
        if (bars) Falls(you * .95f + side * .30f + new Vector3(0, 1.05f, 0), new Vector3(1, .60f, .30f) * .017f, 2.2f); else Falls(you * 1.5f + side * .4f + new Vector3(0, .8f, 0), new Vector3(1, .80f, .62f) * .022f, 3.2f);
        Earth(canvas, dog);
        // Pieces of bark fly from its claws and fall.
        if (!dog.Treed || Vector3.DistanceSquared(at, canvas.Eye) > 400) return; var on = dog.Ahead; var out_ = new Vector3(-on.Z, 0, on.X); var chips = new List<Instance>(14);
        for (int i = 0; i < 14; i++)
        {
            float t = canvas.Time * 1.55f + i / 14f; int turn = (int)MathF.Floor(t); t = (t - turn) * .64f; float A(int n) => Homes.Maker.Dice(i * 31 + turn, (uint)n) - .5f; if (A(660) > .2f) continue;
            var from = at + on * (DogPose.Trunk - .04f) + out_ * (.16f * MathF.Sign(A(661)) * .5f) + new Vector3(0, .95f + .12f * A(662), 0); var go = -on * (.9f + A(663)) + out_ * 1.5f * A(664) + new Vector3(0, .7f + 1.3f * A(665), 0);
            chips.Add(new(Matrix4x4.CreateScale(1.3f + 1.2f * A(666)) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(new(A(667), .3f, A(668))), t * (14 + 16 * A(669))) * Matrix4x4.CreateTranslation(from + go * t - new Vector3(0, 4.9f * t * t, 0)), Vector4.One));
        }
        Chip.Many(canvas, [.. chips], "treed");
    }

    private static readonly Homes.House Drop = new("dog-drop", (m, _, _) => m.Tube(Homes.Looks.Clean, [new(0, 0, -.016f), new(0, 0, 0), new(0, 0, .012f)], t => .0036f * MathF.Sin(MathF.PI * MathF.Min(.98f, t + .06f)), null, 5, null, 0, true), .03f) { Layers = 1 | DogSight.Own };
    /// <summary>Crumbs of earth that it throws out behind itself between its hind legs.</summary>
    private static void Earth(Canvas canvas, Dog dog)
    {
        float t = dog.Digs; if (t < .3f || Vector3.DistanceSquared(dog.Feet, canvas.Eye) > 400) return; t += canvas.Blend / 60; var on = dog.Ahead; var out_ = new Vector3(-on.Z, 0, on.X); var all = new List<Instance>(24);
        for (int i = 0; i < 24; i++)
        {
            float u = t * 1.7f + i / 24f; int turn = (int)MathF.Floor(u); float age = (u - turn) * .60f; float A(int n) => Homes.Maker.Dice(i * 31 + turn, (uint)n) - .5f; if (turn == 0) continue;
            var from = dog.Feet + on * .30f + out_ * (.14f * A(671)) + new Vector3(0, .03f, 0); var go = -on * (1.7f + 1.1f * A(672)) + out_ * .9f * A(673) + new Vector3(0, 1.9f + .9f * A(674), 0); var at = from + go * age - new Vector3(0, 4.9f * age * age, 0); if (at.Y < dog.Feet.Y - .05f) continue;
            all.Add(new(Matrix4x4.CreateScale(1.1f + 1.4f * (A(675) + .5f)) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(new(A(676), .3f, A(677))), age * 17) * Matrix4x4.CreateTranslation(at), Vector4.One));
        }
        if (all.Count > 0) Chip.Many(canvas, [.. all], "digs");
    }
    /// <summary>What was in the coat flies off it to all sides, first from the head and last from the tail.</summary>
    private static void Spray(Canvas canvas, Dog dog)
    {
        float t = dog.Shakes; if (t < .2f || dog.Soaked < .05f || Vector3.DistanceSquared(dog.Feet, canvas.Eye) > 400) return; t += canvas.Blend / 60;
        var on = dog.Ahead; var out_ = new Vector3(-on.Z, 0, on.X); var all = new List<Instance>(120);
        for (int i = 0; i < 120; i++)
        {
            float A(int n) => Homes.Maker.Dice(i * 17, (uint)n); float along = A(1), age = t - .25f - (1 - along) * .25f - A(2) * .75f; if (age is < 0 or > .55f) continue;
            float round = (A(3) - .5f) * 2.6f; var way = out_ * MathF.Sin(round) + Vector3.UnitY * MathF.Cos(round) + on * (A(4) - .5f) * .5f; var from = dog.Feet + on * (along * .85f - .35f) + new Vector3(0, .42f + .14f * along, 0) + way * .10f; var go = way * (1.6f + 1.5f * A(5));
            var at = from + go * age - new Vector3(0, 4.9f * age * age, 0); if (at.Y < dog.Feet.Y) continue; var fly = Vector3.Normalize(go - new Vector3(0, 9.8f * age, 0)); var side = Vector3.Normalize(Vector3.Cross(fly, new Vector3(.3f, .2f, .9f))); var up = Vector3.Cross(side, fly); float big = .5f + .9f * A(6);
            all.Add(new(new Matrix4x4(side.X * big, side.Y * big, side.Z * big, 0, up.X * big, up.Y * big, up.Z * big, 0, fly.X * big, fly.Y * big, fly.Z * big, 0, at.X, at.Y, at.Z, 1), Vector4.One));
        }
        if (all.Count > 0) Drop.Many(canvas, [.. all], "spray");
    }

    public static void Shows()
    {
        Marks.Shows(); Finds.Shows(); Crow.Shows(); Crane.Shows(); Owl.Shows(); Hares.Shows(); Frog.Shows(); TroutBody.Shows(); WhaleBody.Shows(); NozuchiBody.Shows(); Creature.Shows(); Add("dog", null, 0); Add("dog-walk", null, 1.1f); Add("dog-trot", null, 2.6f); Add("dog-run", null, 8); Add("dog-wet", null, 0, .85f);
        foreach (string act in (string[])["track", "point", "lost", "wait", "petted", "stroked", "bark", "growl", "hang", "hurt", "lick", "sit", "lie", "sleep", "shake", "listen", "howl", "taken", "harks", "tree", "bars", "hears", "warns", "frozen", "come", "lean", "nudge", "glum", "arrives", "tilts", "holds", "danger", "fear", "poised", "snaps", "sneeze", "rolls", "hearth", "dig"]) Add("dog-" + act, act, act == "track" ? 1.6f : 0);
        foreach (var act in Enum.GetValues<OtterAct>()) Otter(act); foreach (var act in Enum.GetValues<CatAct>()) foreach (var coat in Enum.GetValues<CatCoat>()) Cat(act, coat, act == CatAct.Goes ? .8f : 0); Cat(CatAct.Goes, CatCoat.Three, 2.1f, "trots"); Cat(CatAct.Goes, CatCoat.Tabby, 4.2f, "runs");

        foreach (var act in Enum.GetValues<FoxAct>()) foreach (var coat in Enum.GetValues<FoxCoat>()) Fox(act, coat, act == FoxAct.Goes ? .8f : 0); Fox(FoxAct.Goes, FoxCoat.White, 2.4f, "trots"); Fox(FoxAct.Goes, FoxCoat.Red, 6, "runs");
        Turns("cat-turns", cat: true); Turns("fox-turns", cat: false);
        // On the spot, to and fro: whose feet slide is seen here first.
        static void Turns(string name, bool cat)
        {
            CatMotion? one = null; CatSight? of = null; FoxMotion? two = null; FoxSight? sight = null; int done = 0;
            Show.Add(name, canvas =>
            {
                one ??= new(); of ??= new(one, CatCoat.Three); two ??= new(); sight ??= new(two, FoxCoat.Red);
                for (; done <= canvas.Time * 60; done++) { float turn = 1.4f * MathF.Sin(done / 70f); one.Tick(default, turn, CatAct.Goes, done); two.Tick(default, turn, FoxAct.Stands, done); }
                if (cat) of.Draw(canvas.Scene, canvas.Eye, 1); else sight.Draw(canvas.Scene, canvas.Eye, 1);
            });
        }
        HindMotion? hind = null; HindSight? she = null; int steps = 0;
        Show.Add("hind", canvas => { hind ??= new(); she ??= new(hind); for (; steps <= canvas.Time * 60; steps++) hind.Tick(new(default, 0, 0, 1, 0, null), p => p with { Y = 0 }); she.Draw(canvas.Scene, canvas.Eye, 1); });
        static void Cat(CatAct act, CatCoat coat, float pace, string? name = null)
        {
            CatMotion? motion = null; CatSight? sight = null; int done = 0;
            Show.Add($"cat-{name ?? act.ToString().ToLowerInvariant()}{(coat == CatCoat.Three ? "" : "-" + coat.ToString().ToLowerInvariant())}", canvas =>
            {
                motion ??= new(coat == CatCoat.Black ? 1 : .2f, (int)coat); sight ??= new(motion, coat);
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 1.2f; motion.Tick(pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 1.2f, turn, act, done, act == CatAct.Goes ? new Vector3(-MathF.Cos(turn + 1.2f) * 1.2f, .4f, -MathF.Sin(turn + 1.2f) * 1.2f) : canvas.Eye); }
                sight.Draw(canvas.Scene, canvas.Eye, 1);
            });
        }
        static void Fox(FoxAct act, FoxCoat coat, float pace, string? name = null)
        {
            FoxMotion? motion = null; FoxSight? sight = null; int done = 0;
            Show.Add($"fox-{name ?? act.ToString().ToLowerInvariant()}{(coat == FoxCoat.White ? "" : "-red")}", canvas =>
            {
                motion ??= new((int)coat); sight ??= new(motion, coat); const float round = 1.6f;
                for (; done <= canvas.Time * 60; done++)
                {
                    float turn = pace * done / 60 / round, t = Math.Clamp((done % 140 - FoxMotion.Up) / (float)(FoxMotion.Down - FoxMotion.Up), 0, 1); var at = pace != 0 ? new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * round : act == FoxAct.Leaps ? new Vector3(0, 0, .7f - 1.4f * t) : default;
                    motion.Tick(at, turn, act, act == FoxAct.Leaps ? done % 140 : done, act == FoxAct.Goes ? null : canvas.Eye);
                }
                sight.Draw(canvas.Scene, canvas.Eye, 1);
            });
        }
        static void Otter(OtterAct act)
        {
            OtterMotion? motion = null; OtterSight? sight = null; int done = 0; float pace = act == OtterAct.Runs ? 4.4f : act == OtterAct.Leads ? 1.9f : 0;
            Show.Add("otter-" + act.ToString().ToLowerInvariant(), canvas =>
            {
                motion ??= new(); sight ??= new(motion);
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 1.2f; motion.Tick(pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 1.2f, new(MathF.Sin(turn), 0, -MathF.Cos(turn)), act, done, p => p with { Y = 0 }); }
                sight.Draw(canvas.Scene, canvas.Eye, 1); if (act is OtterAct.Eats or OtterAct.Seen) Tale.Kawauso.End.Draw(canvas, motion.Food(1, Tale.Kawauso.Piece, .8f));
            });
        }
        static void Add(string name, string? act, float pace, float wet = 0)
        {
            DogMotion? motion = null; DogSight? sight = null; int done = 0;
            Show.Add(name, canvas =>
            {
                motion ??= new(3); sight ??= new(motion) { Wet = wet };
                // It walks in a circle, so that it stays on the table.
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 1.6f; motion.Tick(new(pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 1.6f, turn, act, done), p => p with { Y = 0 }); }
                sight.Draw(canvas.Scene, canvas.Eye, 1);
            });
        }
    }
}
