using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;

    /// <summary>The host wants this picture complete, because it depends on the tick alone. Canvas.Blend does not say so: it is 1 while a hit holds the world too.</summary>
    internal bool Whole { get; private set; }
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) { Whole = blend == 1 || Show.Still; return DrawMenu((_view ??= new(this)).Draw(aspect, PlayBlend(blend), (float)(TickAt(blend) / 60)), aspect); }

    /// <summary>Puts the picture together: where the eyes are, and then every piece draws its own part.</summary>
    private sealed class View(ProjectGame game)
    {
        private static readonly Scene Scene = new()
        {
            SunShadows = new SunShadows { Distance = 110, CasterReach = 90, Resolution = 2048 }, AmbientOcclusion = new AmbientOcclusion(.6f, 1), Temporal = new TemporalAntialiasing { ShareDepth = true }, Bloom = new Bloom(1.2f, .25f), Reflections = new ScreenReflections(), MotionBlur = new MotionBlur(.24f)
        };
        private readonly Canvas _canvas = new(Scene);
        private static readonly Mantis.Rendering.ScreenEffect? Look = Looks_(Environment.GetEnvironmentVariable("NIGHT_LOOK"));
        private static Mantis.Rendering.ScreenEffect? Looks_(string? name) { if (name == "0") return null; name ??= "1"; var e = Assets.Load(typeof(ProjectGame).Assembly).Screen("look").CreateEffect(); return name switch {
            "1" => e.With("how", new Vector4(3.2f, .9f, 0, 0)).With("tone", new Vector4(0, 1.15f, .6f, 1)).With("shade", new Vector4(.03f, .035f, .10f, 0)).With("light", new Vector4(1.07f, 1.01f, .90f, 0)).With("open", new Vector4(.74f, .25f, 0, 0)),
            "2" => e.With("how", new Vector4(3, 1, .9f, .07f)).With("tone", new Vector4(5, .92f, 1, 1)).With("shade", new Vector4(.03f, .05f, .13f, 0)).With("light", new Vector4(1.05f, 1, .90f, 0)).With("open", new Vector4(.64f, .2f, 0, 0)),
            _ => e.With("how", new Vector4(1.6f, .8f, .6f, 0)).With("tone", new Vector4(0, 1.22f, .5f, 1)).With("shade", new Vector4(.035f, .02f, .11f, 0)).With("light", new Vector4(1.05f, 1.02f, .94f, 0)).With("open", new Vector4(.66f, .35f, 0, 0)) }; }
        private readonly bool _sculpting = Great.ApeLook.Warm();
        private readonly Air _air = new();
        private readonly Land _land = new();
        private Words _words = new(game, Scene);
        /// <summary>The same pictures of another game. Behind the loading bar one runs ahead: Core/Rehearsal.cs.</summary>
        public void Turn(ProjectGame to) { game = to; _words = new(to, Scene); }
        private Vector3 _was;
        private int _cuts; private Vector3 _looked;

        public Scene Draw(float aspect, float blend, float time)
        {
            var h = game.Hunter; float turns = blend; if (game.Frozen) blend = 1;
            var feet = Vector3.Lerp(h.FeetBefore, h.Feet, blend);
            float eye = float.Lerp(h.EyeBefore, h.Eye, blend);
            // Looking up at a hook can replace the heading outright, even across ±pi.
            float yaw = (float)(h.YawBefore + Math.IEEERemainder(h.Yaw - h.YawBefore, Math.Tau) * turns);
            float pitch = (float)Math.Clamp(double.Lerp(h.PitchBefore, h.Pitch, turns), -1.45, 1.45);
            bool title = game.Stage == Stage.Title;
            var eyes = feet + new Vector3(0, eye, 0);
            // Between two ticks both ends count: where the eyes and the beast were, and where they are. With only one of them the view shakes.
            var grip = game.Gripped; float share = Easing.Smooth(float.Lerp(grip.ShareBefore, grip.Share, blend));
            if (share > 0) { var to = Vector3.Lerp(grip.Before, grip.At, blend) - eyes; float side = MathF.Atan2(-to.X, -to.Z) - yaw; side -= MathF.Round(side / MathF.Tau) * MathF.Tau; yaw += side * share; pitch = float.Lerp(pitch, MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) * .8f, share); }
            if (title) { eyes = Ground.On(new(4.0f + .10f * MathF.Sin(time * .11f), 0, 4.3f), .96f); yaw = 1.045f + .012f * MathF.Sin(time * .2f); pitch = .035f; }
            var ahead = new Vector3(-MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));
            // A blow is seen in this order: what hit you, the arm and the head that it knocks aside, and only then the red.
            float since = h.SinceHurt + blend, hurt = h.Caught ? 0 : Math.Clamp((since - 4) / 5, 0, 1) * MathF.Max(0, 1 - since / 38), kick = since < 60 ? since / 3 * MathF.Exp(1 - since / 3) - .30f * MathF.Exp(-(since - 13) * (since - 13) / 30) : 0;
            var pose = game.Shaking.Apply(new(eyes, eyes + ahead, title ? .95f : 1.22f * Great.Fireside.Lens(game, blend) * Homes.LightTower.Lens(game, blend) * (1 + .09f * Easing.Smooth(float.Lerp(h.WindBefore, h.Wind, blend))), -.13f * h.BlowSide * kick + .035f * h.BlowFront * kick + Arms.Roll(h, blend) + RopeShape.Roll(h, blend)), turns);
            if (kick != 0 && !title) { var side = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); pose = pose with { Target = pose.Eye + Vector3.Transform(pose.Target - pose.Eye, Quaternion.CreateFromAxisAngle(side, .10f * h.BlowFront * kick) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, .08f * h.BlowSide * kick)) }; }
            if (h.Act == Act.Down) pose = pose with { Roll = Math.Clamp((h.Ticks - 1 + blend) / 30, 0, 1) * .9f };
            if (h.Act == Act.Thrown)
            {
                // On your back you look up at what threw you.
                // Whoever already looks up does not lose him out of the picture below.
                float tip = h.Tipped(h.Ticks - 1 + blend); float up_ = tip * MathF.Max(0, .30f - .8f * MathF.Max(0, pitch)); var side = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); pose = pose with { Roll = pose.Roll + tip * .30f, Target = pose.Eye + Vector3.Transform(pose.Target - pose.Eye, Quaternion.CreateFromAxisAngle(side, up_)) };
            }
            bool studio = Show.Eye != null || Show.Thing != null;
            if (!studio && !title)
            {
                // Leave room for the second hand and the edge of the sword on square screens.
                float extra = Math.Clamp((1.5f - aspect) * .35f, 0, .22f);
                pose = pose with { FieldOfView = pose.FieldOfView + extra };
            }
            if (Show.Eye is { } own) pose = new(own.Eye, own.Target, own.Degrees * MathF.PI / 180);
            else if (Show.Thing != null) { float turn = time * .6f; pose = new(new(4 * MathF.Sin(turn), 1.6f, 4 * MathF.Cos(turn)), new(0, 1, 0), .8f); }

            // A jump of the eyes is a cut, and what was drawn before it says nothing about what comes now.
            var looks = Vector3.Normalize(pose.Target - pose.Eye); float leaps = Vector3.Distance(_was, pose.Eye);
            float facing = Vector3.Dot(looks, _looked);
            if (leaps > 12 || leaps > 1.2f && facing < .5f || facing < -.1f) _cuts++;
            _looked = looks;
            Hounds.Stock.Sweep();
            Backstage.Look(leaps > 60);
            _was = pose.Eye;
            Scene.ViewProjection = pose.ViewProjection(aspect, .05f, Air.Far);
            Scene.CameraShot = _cuts;
            Scene.Batches.Clear(); Weight.Begin();
            var front = looks;
            var vertical = MathF.Abs(front.Y) > .9999f ? Vector3.UnitZ : Vector3.UnitY;
            var right = Vector3.Normalize(Vector3.Cross(front, vertical));
            var up = Vector3.Cross(right, front);
            _canvas.Begin(pose.Eye, front, blend, time, turns); Folk.Needed.Begin(game); Folk.Tempers.World = game;
            Later.Come(game); _air.Draw(_canvas, game); Weight.Of("air", Scene);
            if (Show.Thing is { } thing)
            {
                _canvas.Box(new(8, .1f, 8), new(0, -.05f, 0), Canvas.Dim); thing(_canvas); _canvas.End();
                if (Look != null) Scene.Lens = (Scene.Lens ?? new Mantis.Rendering.Lens()) with { Screen = Look, Time = time }; return Scene;
            }
            // Inside the hill at the mill pond there is neither land nor sky.
            if (!title && Yokai.UnderDam.Within(pose.Eye))
            {
                Yokai.UnderDamPicture.Inside(_canvas, game); if (!studio) Lamp(feet, front, right, time); SwimShape.Draw(_canvas, game); Yokai.UnderDamPicture.Dark(_canvas, game); _canvas.End(); Weight.Of("under the dam", Scene);
                if (!studio) { Arms.Draw(_canvas, game, pose.Eye, right, up, front); if (game.Stage == Stage.Play) _words.Draw(aspect, hurt, time); } Shades.Choose(Scene, pose.Eye); Weight.Of("shades", Scene); Arms.Alone(_canvas); Weight.Tell(Scene); return Scene;
            }
            if (!title && Coast.Cave.Within(pose.Eye))
            {
                Coast.CavePicture.Inside(_canvas, game); if (!studio) Lamp(feet, front, right, time); Coast.CavePicture.Dark(_canvas, game); _canvas.End(); Weight.Of("the cave", Scene);
                if (!studio) { Arms.Draw(_canvas, game, pose.Eye, right, up, front); if (game.Stage == Stage.Play) _words.Draw(aspect, hurt, time); } Shades.Choose(Scene, pose.Eye); Weight.Of("shades", Scene); Arms.Alone(_canvas); Weight.Tell(Scene); return Scene;
            }
            _land.Draw(_canvas, game); Weight.Of("land", Scene);
            Homestead.Draw(_canvas, game); Weight.Of("homes", Scene);
            Great.ApeBreath.Draw(_canvas, game);
            if (!studio) Lamp(feet, front, right, time);
            if (!title && !studio && Air.Dark(game)) Arms.Light(_canvas, game, pose.Eye, right, up, front);
            if (Vector3.Distance(pose.Eye, Valley.Den) < 420) Hunt(title); Weight.Of("hunt", Scene);
            if (game.Chapter == Chapter.Free)
            {
                Yokai.WalkerPicture.Draw(game, _canvas); Weight.Of("walker and ruin", Scene); Yokai.MikoshiPicture.Draw(game, _canvas); Yokai.Beans.Draw(game, _canvas); Yokai.SilkPicture.Draw(game, _canvas); Weight.Of("mikoshi", Scene);
                foreach (var soul in game.Souls) if (soul.Here && _canvas.Sees(soul.Feet, 2, 120) && !Folk.People.Draw(_canvas, soul, game)) _canvas.Person(_canvas.Between(soul.Before, soul.Feet), soul.Ahead, MathF.Sin(time * 7) * Math.Clamp(Exact.Far(soul.Before, soul.Feet) * 50, 0, 1), Canvas.Skin);
                int first = Scene.Batches.Count; foreach (var foe in game.Foes) if (foe != game.Ape || game.Ape.Visits && game.Ape.Mood != Mood.Gone) { int from = Scene.Batches.Count; _canvas.Still = foe.Seized > 0; foe.Draw(_canvas); _canvas.Still = false; Blade.Give.Lean(_canvas, game, foe, from); Blade.Paint.Outline(_canvas, game, foe, from); Great.Binding.Keep(_canvas, game, foe, from); foe.Marks?.Draw(_canvas); } Fireflies.Draw(_canvas, game); Weight.Of("yokai", Scene);
                game.Running?.Draw(game, _canvas); Tale.Round.Moon(_canvas, game, first); Weight.Of("contract", Scene);
            }
            Great.Binding.Draw(_canvas, game, right, up, front); Weight.Of("binding", Scene);
            Blood.Draw(_canvas, game); Ablaze.Draw(_canvas, game); Tufts.Draw(_canvas, game); LastCut.Draw(_canvas, game); Stems.Draw(_canvas, game); Powder.Draw(_canvas, game); BowShape.Fly(_canvas, game); Weight.Of("blood", Scene);
            if (game.Dog.Mood != Dogs.Away) DogShape.Draw(_canvas, game.Dog); if (game.Chapter == Chapter.Free) { Cats.Draw(game, _canvas); Weight.Part("Cats", Scene); Vixen.Draw(game, _canvas); Weight.Part("Vixen", Scene); Tarn.Draw(game, _canvas); Weight.Part("Tarn", Scene); Kuzuha.Draw(game, _canvas); Weight.Part("Kuzuha", Scene); Coldfire.Draw(game, _canvas); Weight.Part("Coldfire", Scene); Whiteout.Draw(game, _canvas); Weight.Part("Whiteout", Scene); Roadside.Draw(game, _canvas); Weight.Part("Roadside", Scene); Company.Draw(game, _canvas); Weight.Part("Company", Scene); } Weight.Of("dog", Scene);
            SwimShape.Draw(_canvas, game); RopeShape.Draw(_canvas, game); Shoal.Draw(game, _canvas); if (!Pass.Roots.Under(pose.Eye)) _land.Pour(_canvas, game); game.Trail.Lies.Float(_canvas); Waters.Mirrors(Scene, pose.Eye);
            _air.Finish(_canvas, game); SwimShape.Sky(_canvas, game); Weight.Of("water and air", Scene);
            if (Tale.Parade.Dark(game) is > 0 and var row) Scene.HdrExposure = (Scene.HdrExposure ?? 0) - (1.4f - .5f * Tale.Parade.Wide(game)) * row - 2.6f * Tale.Parade.Lid(game, blend);
            if (!title && !studio && Yokai.Teahouse.Gloom(game, blend) is > 0 and var gloom) Scene.HdrExposure = (Scene.HdrExposure ?? 0) - gloom;
            if (game.Shine != 1 && Scene.Grading is { } tone) Scene.Grading = tone with { Gamma = tone.Gamma * game.Shine };
            if (game.Chapter == Chapter.Free) Yokai.LastFlame.Draw(_canvas, game);
            if (!title && (!studio || Folk.Needed.Forced != "")) Folk.Needed.Draw(_canvas);
            _canvas.End(); Weight.Of("simple shapes", Scene);
            if (game.Chapter == Chapter.Free) { Yokai.MillersDaughter.DrawPond(game, _canvas); Tale.Town.Draw(game, _canvas); Weight.Of("town", Scene); }
            _air.Cover(_canvas, game); Weight.Of("cover", Scene); Great.Fireside.Prints(_canvas, game); Snowed.Draw(_canvas, game); PrintsPicture.Draw(_canvas, game); Yielding.Of(game).Draw(_canvas); Weight.Of("prints", Scene);
            if (!title && !studio) { Arms.Draw(_canvas, game, pose.Eye, right, up, front); Weight.Of("arms", Scene); if (game.Stage == Stage.Play) _words.Draw(aspect, hurt, time); } Weight.Of("words", Scene);
            Shades.Choose(Scene, pose.Eye); Weight.Of("shades", Scene); Arms.Alone(_canvas); Weight.Tell(Scene);
            if (Look != null) Scene.Lens = (Scene.Lens ?? new Mantis.Rendering.Lens()) with { Screen = Look, Time = time }; return Scene;
        }

        /// <summary>Your lantern hangs at your hip when it is dark, and a blow that is turned away throws a light.</summary>
        private void Lamp(Vector3 feet, Vector3 front, Vector3 right, float time)
        {
            float flicker = 1 + .08f * MathF.Sin(time * 11) + .05f * MathF.Sin(time * 23);
            if (game.Hunter.SinceParry < 6) _canvas.Lights.Add(LocalLight.Point(_canvas.Eye + front * .24f, new Vector3(1, .78f, .5f) * ((.062f - (game.Hunter.SinceParry + _canvas.Blend) * .010f) * Great.SatoriFight.Pale(game)), 6) with { Scatter = .25f });
            Yokai.LampPicture.Draw(_canvas, game, Air.Dark(game));
        }

        /// <summary>What belongs to the first hunt.</summary>
        private void Hunt(bool title)
        {
            float time = _canvas.Time, flicker = 1 + .08f * MathF.Sin(time * 11) + .05f * MathF.Sin(time * 23);
            if (game.Chapter == Chapter.Litter)
            {
                // In the litter the lantern stands outside, where the bearers dropped it.
                var lamp = Ground.On(new(.6f, 0, -4.2f), .4f);
                _canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .13f, 0), new Vector3(1, .62f, .3f) * 1.1f * flicker, 14, shadows: true) with { Scatter = .5f, Layers = LocalLight.AllLayers & ~Yokai.LanternShape.Own });
                // Inside it is dark. The light belongs to what comes down to the slats: it lies on the ape alone, from below, as the lantern on the ground would throw it.
                var it = game.Ape; float near = Math.Clamp((3.2f - Exact.Far(it.Feet, Valley.Litter)) / .6f, 0, 1);
                if (near > 0) _canvas.Lights.Add(LocalLight.Point(Ground.On(Valley.Litter, .30f) + Exact.Right(it.Ahead) * .75f + it.Ahead * .1f, new Vector3(1, .56f, .26f) * .085f * near * flicker, 4) with { Layers = 2 });
                // What falls through the gap from your side shows the hand that takes the blade.
                if (it.Grasps) _canvas.Lights.Add(LocalLight.Point(it.Hold.Wrist - it.Hold.Along * .1f + it.Ahead * .30f + new Vector3(0, .28f, 0), new Vector3(1, .60f, .32f) * .022f, 1.2f) with { Layers = 2 });
            }
            var fire = Ground.On(Valley.Den + new Vector3(2.6f, 0, 1.6f), .35f);
            if (game.Fire)
            {
                _canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .42f, 0), new Vector3(1, .5f, .18f) * 3.2f * flicker, 22, shadows: true) with { Scatter = .22f });
            }
            Great.Campfire.Draw(_canvas, game);
            Litter.Draw(_canvas, game); Weight.Of("litter", Scene);
            // In the dark of the den no sign lights up any more.
            int lamps = _canvas.Lights.Count; Signs.Draw(_canvas, game); if (game.Chapter == Chapter.Den && !game.Fire) _canvas.Lights.RemoveRange(lamps, _canvas.Lights.Count - lamps); Weight.Of("signs", Scene);
            var ape = game.Ape;
            if (ape.Mood == Mood.Stuck) _canvas.Lights.Add(LocalLight.Point(_canvas.Between(ape.Before[(int)Part.Chest].A, ape.Heart) + new Vector3(0, .3f, 0) + ape.Ahead * .7f, new Vector3(1, .8f, .5f) * .45f, 7));
            if (ape.Mood != Mood.Gone) { int from = Scene.Batches.Count; ape.Draw(_canvas); Blade.Paint.Outline(_canvas, game, ape, from); Great.Binding.Keep(_canvas, game, ape, from); ape.Marks?.Draw(_canvas); } game.Asides.Draw(_canvas); Weight.Of("ape", Scene);
            if (game.Chapter == Chapter.Den) ApeShape.Dress(); if (game.Chapter is Chapter.Judge or Chapter.Page) ApeShape.Brides(_canvas, game);
            Thrown.Draw(_canvas, game);
            BellRope.Draw(_canvas, game);
            CharmShape.Fly(_canvas, game);
        }
    }
}
