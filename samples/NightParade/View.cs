using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => DrawMenu((_view ??= new(this)).Draw(aspect, PlayBlend(blend), Tick / 60f), aspect);

    /// <summary>The picture: grey shapes, the moon, a lantern, and only what has to be red is red.</summary>
    private sealed class View(ProjectGame game)
    {
        private static readonly Vector4 Skin = new(.33f, .34f, .37f, 1), Pale = new(.62f, .63f, .66f, 1), Dim = new(.2f, .21f, .23f, 1), Steel = new(.86f, .89f, .95f, 1), Red = new(.42f, .02f, .015f, 1), Paper = new(.86f, .82f, .7f, 1), Wood = new(.3f, .27f, .24f, 1);
        private static readonly PbrMaterial Plain = new(Vector4.One, 0, .85f), Shiny = new(Vector4.One, .7f, .28f), Glow = new(new(0, 0, 0, 1), 0, 1, new(1.1f, .55f, .15f)), Lit = new(Vector4.One, 0, 1, new(.6f, .45f, .25f)), Water = new(new(.05f, .06f, .07f, 1), .1f, .12f);

        private readonly Scene _scene = new()
        {
            SunShadows = new SunShadows { Distance = 70 }, AmbientOcclusion = new AmbientOcclusion(.6f, 1), Temporal = new TemporalAntialiasing(), Bloom = new Bloom(1.2f, .25f),
            Atmosphere = new Atmosphere { Density = .012f, Falloff = .06f, Distance = 90, Height = 0 }
        };
        private readonly DaySky.Frame _sky = new DaySky(new() { MoonAge = 13, MoonIntensity = .012f, DayOfYear = 290, Latitude = 36 }).At(22.2);
        private readonly TerrainGeometry _ground = new(Land.Ground, (p, n) =>
        {
            float path = Math.Clamp((Land.Near(p).Off - .7f) / 1.4f, 0, 1), speck = SeededNoise.Value(new Vector2(p.X * .8f, p.Z * .8f), 9);
            return new(new Vector3(.17f, .175f, .18f) * (1 - .35f * path) * (.8f + .4f * speck), 1);
        }) { Material = Plain };
        private readonly Batch[] _still = Still();
        private readonly Mesh _pole = Solid.Cylinder(1, 1, 14).With(Plain), _ball = Solid.Sphere(1, 18, 10).With(Plain), _box = Solid.Box(new(1)).With(Plain), _blade = Solid.Box(new(1)).With(Shiny), _glow = Solid.Sphere(1, 12, 8).With(Glow), _lit = Solid.Box(new(1)).With(Lit);
        private readonly List<Instance> _poles = [], _balls = [], _boxes = [], _glows = [], _lits = [];
        private readonly Hud _hud = new(640, 360);
        private readonly Typeface _ui = new(Assets.Load(typeof(ProjectGame).Assembly).Font("ui")), _text = new(Assets.Load(typeof(ProjectGame).Assembly).Font("text")), _voice = new(Assets.Load(typeof(ProjectGame).Assembly).Font("voice"));
        private float _blend, _time;

        private static Batch[] Still()
        {
            var trunks = Land.Pillars.Where(p => p.Kind == Land.Trunk).ToArray();
            static Batch All(Mesh mesh, IEnumerable<Instance> all) => new(mesh, [.. all]) { StaticTransforms = true };
            static Matrix4x4 Box(Vector3 size, Vector3 at, float turn = 0) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
            var bark = new Vector4(.24f, .235f, .23f, 1); var leaf = new Vector4(.13f, .14f, .145f, 1);
            return
            [
                All(Solid.Cone(1, .55f, 1, 10).With(Plain), trunks.Select(p => new Instance(Matrix4x4.CreateScale(p.Radius, p.Height + .6f, p.Radius) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height / 2 - .5f, 0)), bark))),
                All(Solid.Cone(1, 1, 9).With(Plain), trunks.SelectMany((p, i) => Enumerable.Range(0, 3).Select(k => new Instance(Matrix4x4.CreateScale((2.7f - k * .65f) * (.8f + p.Radius), 3.6f, (2.7f - k * .65f) * (.8f + p.Radius)) * Matrix4x4.CreateRotationY(i + k) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height * (.55f + .2f * k), 0)), leaf)))),
                All(Solid.Sphere(1, 9, 6).With(Plain), Land.Pillars.Where(p => p.Kind == Land.Boulder).Select((p, i) => new Instance(Matrix4x4.CreateScale(p.Radius * 1.04f, p.Height, p.Radius * 1.04f) * Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(p.Foot), new(.27f, .275f, .29f, 1)))),
                All(Solid.Box(new(1)).With(Plain),
                [
                    // The den: a black mouth between two rocks. The camp: a roof on two posts, a box, a cold hearth.
                    new(Box(new(6, 4.5f, .5f), Land.On(Land.Cave, 2) + new Vector3(0, 0, -.9f)), new(.01f, .01f, .012f, 1)), new(Box(new(9, 1.6f, 4), Land.On(Land.Cave, 5.1f)), new(.25f, .255f, .27f, 1)),
                    new(Box(new(3.8f, .08f, 2.2f), Land.On(Land.Camp + new Vector3(1, 0, -2), 2.05f)), Wood), new(Box(new(.9f, .45f, .5f), Land.On(Land.Camp + new Vector3(-.4f, 0, -.4f), .2f), .3f), Wood),
                    .. Enumerable.Range(0, 7).Select(i => new Instance(Box(new(.22f), Land.On(Land.Camp + new Vector3(-1.6f + .5f * MathF.Sin(i * .9f), 0, 1.2f + .5f * MathF.Cos(i * .9f)), .08f), i), new(.3f, .3f, .3f, 1)))
                ]),
                // The water of the stream lies a little under its banks.
                All(Solid.Box(new(1)).With(Water), Enumerable.Range(-9, 20).Select(i => { float x = i * 5; float z = Land.StreamZ + (SeededNoise.Value(new Vector2(x / 14, 3), 8) - .5f) * 5; return new Instance(Box(new(5.4f, .1f, 4.2f), Land.On(new(x, 0, z), .12f)), Vector4.One); }))
            ];
        }

        private Vector3 Between(Vector3 a, Vector3 b) => Vector3.Lerp(a, b, _blend);

        private void Limb(Vector3 a, Vector3 b, float r, Vector4 color, float thin = 1)
        {
            var way = b - a; float l = way.Length();
            if (l > .001f) _poles.Add(new(Matrix4x4.CreateScale(r * thin, l, r * thin) * Upright(way / l) * Matrix4x4.CreateTranslation((a + b) / 2), color));
            _balls.Add(new(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(a), color)); _balls.Add(new(Matrix4x4.CreateScale(r * thin) * Matrix4x4.CreateTranslation(b), color));
        }

        private static Matrix4x4 Upright(Vector3 up)
        {
            var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(up.Z) > .9f ? Vector3.UnitX : Vector3.UnitZ, up)); var front = Vector3.Cross(side, up);
            return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, front.X, front.Y, front.Z, 0, 0, 0, 0, 1);
        }

        private void Box(Vector3 size, Vector3 at, Vector4 color, float turn = 0, float tilt = 0) =>
            _boxes.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(tilt) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), color));

        public Scene Draw(float aspect, float blend, float time)
        {
            (_blend, _time) = (blend, time);
            foreach (var list in new[] { _poles, _balls, _boxes, _glows, _lits }) list.Clear();
            var h = game.Hunter;
            var feet = Between(h.FeetBefore, h.Feet);
            float eye = float.Lerp(h.EyeBefore, h.Eye, blend), yaw = (float)double.Lerp(h.YawBefore, h.Yaw, blend), pitch = (float)double.Lerp(h.PitchBefore, h.Pitch, blend);
            bool title = game.Stage == Stage.Title;
            var eyes = feet + new Vector3(0, eye, 0);
            if (h.Act == Act.Held) { var to = game.Ape.Head + new Vector3(0, .05f, 0) - eyes; yaw = MathF.Atan2(-to.X, -to.Z); pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) * .8f; }
            if (title) { eyes = Land.On(new(5.5f, 0, 9), 1.5f); yaw = .55f + .02f * MathF.Sin(time * .2f); pitch = -.02f; }
            var ahead = new Vector3(-MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));
            float hurt = MathF.Max(0, 1 - h.SinceHurt / 24f);
            var pose = game.Shaking.Apply(new(eyes, eyes + ahead, title ? .95f : 1.22f, hurt * .05f * MathF.Sin(h.SinceHurt * .7f)), blend);
            if (h.Act == Act.Down) pose = pose with { Roll = MathF.Min(1, h.Ticks / 30f) * .9f };

            _scene.ViewProjection = pose.ViewProjection(aspect, .05f, 260);
            _scene.CameraShot = game.Hunt * 100 + game.Falls + (title ? 50 : 0);
            _scene.Lighting = new(Lighting.DirectionalShadow(eyes, _sky.LightDirection, 60), new(pose.Eye, time), new(Vector3.UnitY, 1), default, default);
            _scene.Batches.Clear();
            _sky.Apply(_scene, stops: .4f);
            _ground.AppendVisible(_scene, 1280, 720);
            _scene.Batches.AddRange(_still);

            var right = Vector3.Normalize(Vector3.Cross(pose.Target - pose.Eye, Vector3.UnitY)); var front = Vector3.Normalize(pose.Target - pose.Eye); var up = Vector3.Cross(right, front);
            Lights(feet, front, right, time);
            Litter();
            Signs();
            if (game.Ape.Mood != Mood.Gone) Beast(game.Ape);
            if (game.Dog.Mood != Dogs.Away) Hound(game.Dog);
            if (game.Chapter is Chapter.Judge or Chapter.Page) Brides();
            foreach (var s in game.Ape.Stones) _balls.Add(new(Matrix4x4.CreateScale(.3f) * Matrix4x4.CreateTranslation(Between(s.Before, s.At)), Pale));
            foreach (var r in game.Ropes) { Box(new(2.4f, .03f, .03f), r + new Vector3(0, .38f, 0), Paper); Box(new(.06f, .5f, .06f), r + new Vector3(-1.2f, .22f, 0), Wood); Box(new(.06f, .5f, .06f), r + new Vector3(1.2f, .22f, 0), Wood); _glows.Add(new(Matrix4x4.CreateScale(.05f) * Matrix4x4.CreateTranslation(r + new Vector3(.4f, .32f, 0)), Vector4.One)); }
            if (game.Paper is { } p) _lits.Add(new(Matrix4x4.CreateScale(.1f, .3f, .01f) * Matrix4x4.CreateRotationY(time * 15) * Matrix4x4.CreateTranslation(Vector3.Lerp(p.From, p.To, (p.Ticks + blend) / 14)), Vector4.One));

            Add(_pole, _poles); Add(_ball, _balls); Add(_box, _boxes); Add(_glow, _glows); Add(_lit, _lits);
            if (!title && game.Stage != Stage.Title) Hands(pose.Eye, right, up, front);
            if (game.Stage == Stage.Play) Words(aspect, hurt);
            return _scene;
        }

        private void Add(Mesh mesh, List<Instance> all) { if (all.Count > 0) _scene.Batches.Add(new(mesh, [.. all])); }

        private void Lights(Vector3 feet, Vector3 front, Vector3 right, float time)
        {
            float flicker = 1 + .08f * MathF.Sin(time * 11) + .05f * MathF.Sin(time * 23);
            var lights = new List<LocalLight>();
            // Your lantern hangs at your hip. In the litter it stands outside, where the bearers dropped it.
            bool seated = game.Chapter == Chapter.Litter;
            var lamp = seated ? Land.On(new(.6f, 0, -4.2f), .4f) : feet + new Vector3(0, .95f, 0) - right * .62f + new Vector3(front.X, 0, front.Z) * .1f;
            lights.Add(LocalLight.Point(lamp, new Vector3(1, .62f, .3f) * (seated ? 1.1f : .42f) * flicker, seated ? 14 : 12, shadows: seated) with { Scatter = .5f });
            if (seated) _glows.Add(new(Matrix4x4.CreateScale(.11f) * Matrix4x4.CreateTranslation(lamp), Vector4.One));
            var fire = Land.On(Land.Den + new Vector3(2.6f, 0, 1.6f), .35f);
            if (game.Fire)
            {
                lights.Add(LocalLight.Point(fire + new Vector3(0, .5f, 0), new Vector3(1, .5f, .18f) * 3.2f * flicker, 22, shadows: true));
                for (int i = 0; i < 5; i++) _glows.Add(new(Matrix4x4.CreateScale(.16f + .05f * MathF.Sin(time * 9 + i * 2), .3f + .14f * MathF.Sin(time * 13 + i * 3), .16f) * Matrix4x4.CreateTranslation(fire + new Vector3(.2f * MathF.Sin(i * 2.1f), .1f * i, .2f * MathF.Cos(i * 2.1f))), Vector4.One));
            }
            for (int i = 0; i < 6; i++) Box(new(.9f, .13f, .13f), fire + new Vector3(0, -.2f, 0), Dim, i * 1.05f);
            if (game.Ape.Mood == Mood.Stuck) lights.Add(LocalLight.Point(game.Ape.Heart + new Vector3(0, .3f, 0) + game.Ape.Ahead * .7f, new Vector3(1, .8f, .5f) * .45f, 7));
            if (game.Hunter.SinceParry < 6) lights.Add(LocalLight.Point(game.Hunter.Eyes + front * .9f, new Vector3(1, .85f, .6f) * (.7f - game.Hunter.SinceParry * .11f), 5));
            _scene.LocalLights = [.. lights];
        }

        private void Litter()
        {
            var at = Land.On(Land.Litter);
            var c = Wood * 1.1f;
            if (game.Chapter == Chapter.Litter || game.Stage == Stage.Title)
            {
                for (int side = 0; side < 4; side++)
                {
                    float turn = side * MathF.PI / 2;
                    Vector3 On(float x, float y) => at + Vector3.Transform(new Vector3(x, y, .62f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
                    Box(new(.09f, 1.5f, .09f), On(.62f, .8f), c, turn);
                    // Slats with gaps to look and to stab through.
                    for (int i = -3; i <= 3; i++) Box(new(.055f, 1.25f, .025f), On(i * .165f, .78f), c, turn);
                    Box(new(1.3f, .07f, .05f), On(0, .18f), c, turn); Box(new(1.3f, .07f, .05f), On(0, 1.42f), c, turn);
                }
                Box(new(1.55f, .08f, 1.55f), at + new Vector3(0, 1.55f, 0), c); Box(new(1.3f, .06f, 1.3f), at + new Vector3(0, .1f, 0), c); Box(new(.11f, .11f, 5), at + new Vector3(0, 1.68f, 0), c);
                if (game.Chapter == Chapter.Litter && game.Since < 420)
                    for (int i = 0; i < 4; i++)
                    {
                        // The bearers, running for their lives.
                        float t = MathF.Max(0, game.Since + _blend - 40 - i * 9) / 60, run = MathF.Sin(t * 13 + i);
                        var b = Land.On(new((i % 2 * 2 - 1) * .7f + i * .5f * t, 0, (i < 2 ? -2.4f : 2.4f) + (i < 2 ? 0 : 1) + t * 5.2f + (i < 2 ? -.6f : 0)));
                        if (MathF.Abs(b.X) < .9f && MathF.Abs(b.Z) < 1.2f) b.X = b.X < 0 ? -1.1f : 1.1f;
                        if (b.Z < 40) Person(b, new(0, 0, 1), t > 0 ? run : 0, Skin, t > 0 ? .25f : 0);
                    }
                return;
            }
            // What is left of it.
            float gone = game.Chapter == Chapter.Clearing ? Math.Clamp((game.Since + _blend) / 34f, 0, 1) : 1;
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.399f, far = (1.3f + SeededNoise.At(i, 1) * 3.4f) * gone, high = 4 * gone * (1 - gone) * (.6f + SeededNoise.At(i, 2) * 1.6f);
                var p = Land.On(new(MathF.Sin(a) * far, 0, MathF.Cos(a) * far), .06f + high);
                Box(new(.06f, .04f, .5f + SeededNoise.At(i, 3) * .8f), p, c, a * 3 + gone * 2, (1 - gone) * 5);
            }
        }

        private void Beast(Ape ape)
        {
            Bone At(Part p) => new(Between(ape.Before[(int)p].A, ape.Body[(int)p].A), Between(ape.Before[(int)p].B, ape.Body[(int)p].B), ape.Body[(int)p].Radius);
            // Not a grey giant with a number over its head: what is cut turns red.
            Vector4 Color(Part p, Vector4 c) => Vector4.Lerp(c, Red, Math.Clamp(ape.Hurt[(int)p] / 80, 0, .8f));
            foreach (Part p in Enum.GetValues<Part>())
            {
                if (p == Part.Head) continue;
                var b = At(p);
                Limb(b.A, b.B, b.Radius, Color(p, Skin), p is Part.ForeL or Part.ForeR ? 1.12f : 1);
            }
            var head = At(Part.Head);
            var face = Vector3.Normalize(head.B - head.A); var side = Vector3.Normalize(Vector3.Cross(face, Vector3.UnitY)); var top = Vector3.Cross(side, face);
            Limb(head.A, head.B, .24f, Color(Part.Head, Skin)); Limb(head.B - top * .08f, head.B + face * .16f - top * .1f, .15f, Color(Part.Head, Pale));
            float laugh = ape.Mood == Mood.Laugh ? 1 : 0, open = ape.Mood is Mood.Laugh or Mood.Hold || ape.Threat is > .1f and < .6f ? .1f : 0;
            Limb(head.B + face * .03f - top * (.2f + open), head.B + face * .17f - top * (.2f + open), .1f, Dim);
            if (laugh > 0) Limb(head.B + face * .2f + top * .02f, head.B + face * .13f + top * .19f, .13f, Pale);
            else if (ape.Mood is not (Mood.Dead or Mood.Rest))
                foreach (int s in (int[])[-1, 1]) _glows.Add(new(Matrix4x4.CreateScale(ape.Mood is Mood.Kneel or Mood.Dead ? .02f : ape.Fury > 0 || ape.Rage ? .05f : .036f) * Matrix4x4.CreateTranslation(head.B + face * .19f + top * .075f + side * .095f * s), Vector4.One));
            if (ape.Mood == Mood.Stuck) _lits.Add(new(Matrix4x4.CreateScale(.16f, .42f, .02f) * Upright(top) * Matrix4x4.CreateTranslation(ape.Heart + ape.Ahead * .5f + new Vector3(0, .1f, 0)), Vector4.One));
        }

        private void Hound(Dog dog)
        {
            var at = Between(dog.Before, dog.Feet); var way = Vector3.Normalize(Vector3.Lerp(dog.AheadBefore == default ? dog.Ahead : dog.AheadBefore, dog.Ahead, _blend)); var side = Right(way);
            bool sit = dog.Mood is Dogs.Sit or Dogs.Point;
            float gait = dog.Gait * 5.5f; var c = Pale * 1.05f; c.W = 1;
            Vector3 P(float x, float y, float z) => at + side * x + way * z + new Vector3(0, y, 0);
            float hip = sit ? .3f : .52f;
            Limb(P(0, hip, -.3f), P(0, .56f, .26f), .15f, c);
            Limb(P(0, .62f, .3f), P(0, .78f - .5f * dog.Low, .46f), .1f, c);
            var skull = P(0, .84f - .62f * dog.Low, .52f);
            Limb(skull, skull + way * .2f - new Vector3(0, .05f, 0), .09f, c, .6f);
            foreach (int s in (int[])[-1, 1]) Box(new(.05f, .12f, .03f), skull + side * .07f * s + new Vector3(0, .12f, -.0f), c);
            Limb(P(0, hip + .08f, -.42f), P(.06f * MathF.Sin(_time * 9), hip + .34f, -.58f), .045f, c);
            for (int i = 0; i < 4; i++)
            {
                float z = i < 2 ? .22f : -.28f, x = i % 2 == 0 ? .09f : -.09f, swing = MathF.Sin(gait + (i is 0 or 3 ? 0 : MathF.PI)) * .16f * Math.Clamp(Far(dog.Before, dog.Feet) * 30, 0, 1);
                Limb(P(x, i < 2 ? .5f : hip, z), P(x, .05f + MathF.Max(0, swing) * .4f, z + swing + (sit && i > 1 ? .12f : 0)), .05f, dog.Mood == Dogs.Hurt && i == 0 ? Red : c, .8f);
            }
        }

        private void Person(Vector3 at, Vector3 way, float run, Vector4 c, float lean = 0)
        {
            var side = Right(way); Vector3 P(float x, float y, float z) => at + side * x + way * z + new Vector3(0, y, 0);
            Limb(P(0, .95f, 0), P(0, 1.35f, lean * .6f), .17f, c); _balls.Add(new(Matrix4x4.CreateScale(.13f) * Matrix4x4.CreateTranslation(P(0, 1.66f, lean)), Pale));
            foreach (int s in (int[])[-1, 1]) { Limb(P(.1f * s, .9f, 0), P(.1f * s, .06f, run * .4f * s), .085f, c); Limb(P(.22f * s, 1.38f, lean * .6f), P(.27f * s, .95f, -run * .35f * s + lean), .06f, c); }
        }

        private void Brides()
        {
            // As many as the autumns it has had. They stand and do not come closer.
            float t = game.Chapter == Chapter.Judge ? Easing.Smooth(game.Since / 170f) : 1;
            for (int i = 0; i < 4; i++)
            {
                var back = game.KneltTo; float side = (i % 2 * 2 - 1) * (1.9f + i / 2 * .8f);
                var at = Land.On(Land.Walk(game.Knelt + back * (1.2f + 6 * (1 - t)), Right(back) * side - back * (.9f + i / 2 * .5f), .3f));
                var way = Unit(Flat(game.Hunter.Feet - at));
                var c = new Vector4(.78f, .77f, .74f, 1);
                _poles.Add(new(Matrix4x4.CreateScale(.24f, 1.2f, .2f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .6f, 0)), c));
                Person(at, way, 0, c);
            }
        }

        private void Signs()
        {
            foreach (var (at, size) in game.Trail.Blood)
                if (Far(at, game.Hunter.Feet) < 34 && game.Chapter > Chapter.Clearing) Box(new(size * 1.6f, .012f, size), at + new Vector3(0, .012f, 0), Red, at.X * 7);
            if (game.Chapter < Chapter.Trail) return;
            foreach (var s in game.Trail.Signs)
            {
                if (Far(s.At, game.Hunter.Feet) > 45) continue;
                var p = s.At; Vector3 U(float x, float y, float z) => Land.On(p + new Vector3(x, 0, z), y);
                void Print(float x, float z, float turn) { var q = U(x, .015f, z); Box(new(.2f, .015f, .4f), q, Dim, turn); foreach (int k in (int[])[-1, 0, 1]) Box(new(.06f, .015f, .14f), q + Vector3.Transform(new(.08f * k, .002f, -.26f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn)), Dim, turn); }
                switch (s.Look)
                {
                    case "blood": for (int i = 0; i < 9; i++) Box(new(.3f + .2f * SeededNoise.At(i, 1), .015f, .26f), U(.5f * MathF.Sin(i * 2.4f) * i / 9, .014f + .0004f * i, .5f * MathF.Cos(i * 2.4f) * i / 9), Red, i); Print(.6f, -.4f, .3f); break;
                    case "branch": Limb(U(0, 2.4f, 0), U(1.3f, .1f, .5f), .1f, Wood); Limb(U(-.9f, 3, .1f), U(0, 2.4f, 0), .12f, Wood); Limb(U(-.9f, 0, .1f), U(-.9f, 5, .1f), .16f, Wood); break;
                    case "ford": Print(0, .2f, 0); Print(.4f, -.7f, 0); break;
                    case "stones": for (int i = 0; i < 5; i++) _balls.Add(new(Matrix4x4.CreateScale(.32f, .2f, .28f) * Matrix4x4.CreateTranslation(U(-1.6f + i * .8f, .06f, (i % 2) * .5f)), new(.11f, .115f, .125f, 1))); break;
                    case "jar": Limb(U(0, .22f, 0), U(0, .34f, 0), .22f, Pale); Limb(U(0, .5f, 0), U(0, .62f, 0), .08f, Pale); Box(new(.6f, .06f, .6f), U(0, .02f, 0), Wood); break;
                    case "back": for (int i = 0; i < 4; i++) { Print(1 + i * .8f, .3f + .25f * (i % 2), 1.4f); Print(1.4f + i * .8f, .5f + .25f * (i % 2), 1.4f + MathF.PI); } break;
                    case "camp": for (int i = 0; i < 3; i++) _lits.Add(new(Matrix4x4.CreateScale(.1f, .012f, .3f) * Matrix4x4.CreateRotationY(.3f * i) * Matrix4x4.CreateTranslation(Land.On(Land.Camp + new Vector3(-.65f + i * .2f, 0, -.4f), .45f)), Vector4.One)); break;
                    case "Hihi0": Limb(U(0, 0, 0), U(0, 1.6f, 0), .05f, Wood); Limb(U(0, 1.3f, 0), U(0, 1.55f, 0), .16f, Paper); Limb(U(-.35f, 1.35f, 0), U(.35f, 1.35f, 0), .06f, Paper); _balls.Add(new(Matrix4x4.CreateScale(.17f) * Matrix4x4.CreateTranslation(U(0, 1.85f, 0)), Paper)); Print(0, 1.6f, 0); Print(.4f, 1.7f, 0); break;
                    case "Hihi1": Limb(U(0, 0, 0), U(0, 6, 0), .3f, Wood); for (int i = 0; i < 6; i++) Box(new(.05f, .32f, .05f), U(-.2f + .08f * i, 2.35f - .03f * (i % 3), .3f), Paper); break;
                    case "Hihi2": for (int i = 0; i < 9; i++) Print(1.2f * MathF.Sin(i * .7f), 1.2f * MathF.Cos(i * .7f), i * .7f + 1.57f); Box(new(.7f, .06f, .7f), U(0, .06f, 0), Paper); Limb(U(0, .1f, 0), U(0, .22f, 0), .16f, Paper); break;
                    case "Hihi3": Limb(U(0, 0, 0), U(0, 1.5f, 0), .06f, Wood); Box(new(.34f, .46f, .06f), U(0, 1.6f, .06f), Paper, 0, .1f); Box(new(.2f, .07f, .02f), U(0, 1.47f, .11f), Red, 0, .1f); foreach (int k in (int[])[-1, 1]) Box(new(.08f, .04f, .02f), U(.08f * k, 1.68f, .11f), Dim); break;
                    case "Satori0": for (int i = 0; i < 5; i++) { float x = -1.6f + .8f * i; Limb(U(x, 0, 0), U(x + .1f, .5f, 0), .025f, Wood); Limb(U(x + .1f, .5f, 0), U(x + .45f, .04f, 0), .012f, Paper); Print(x + .3f, .8f - (i % 2) * 1.5f, 1.57f); } break;
                    case "Satori1": Print(-.25f, 0, 3.14f); Print(.25f, .05f, 3.14f); break;
                    case "Satori2": Box(new(1.6f, .03f, 1.6f), U(0, .03f, 0), Wood, .2f); for (int i = 0; i < 7; i++) Print(1.3f * MathF.Sin(i * .5f), 1.3f * MathF.Cos(i * .5f), i * .5f + 1.57f); break;
                    case "Satori3": for (int i = 0; i < 9; i++) Box(new(.1f, .03f, .06f), U(.25f * MathF.Sin(i * 2f), .03f, .25f * MathF.Cos(i * 1.7f)), Wood, i); Print(0, 0, .2f); Print(.3f, .5f, 1); break;
                    case "Sarugami0": Limb(U(-.6f, .05f, 0), U(.5f, .06f, .3f), .05f, Paper); Limb(U(.5f, .06f, .3f), U(.7f, .05f, -.3f), .05f, Paper); for (int i = 0; i < 14; i++) Box(new(.03f, .02f, .05f), U(.5f * MathF.Sin(i * 2.4f), .02f, .5f * MathF.Cos(i * 1.9f)), Paper, i); Print(.1f, -.5f, .4f); break;
                    case "Sarugami1": Limb(U(0, 0, 0), U(0, .55f, 0), .22f, Pale); Box(new(.8f, .1f, .8f), U(0, .04f, 0), Pale); for (int i = 0; i < 8; i++) Print(3.4f * MathF.Sin(i * .5f + 1), 3.4f * MathF.Cos(i * .5f + 1), i * .5f + 2.57f); break;
                    case "Sarugami2": Limb(U(-1.2f, .1f, 0), U(1.2f, .14f, .2f), .14f, Wood); for (int i = 0; i < 7; i++) Box(new(.16f, .1f, .03f), U(-.9f + .3f * i, .3f, .03f * i), new(.6f, .05f, .04f, 1)); break;
                    case "Sarugami3": for (int i = 0; i < 3; i++) { Print(-2.4f + i * .5f, .3f * (i % 2), 1.57f); Print(1.2f + i * .5f, -1.4f + .3f * (i % 2), 1.57f); } break;
                }
            }
        }

        private void Hands(Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
        {
            var h = game.Hunter;
            Vector3 W(Vector3 p) => eye + right * p.X + up * p.Y + front * p.Z;
            Vector3 hilt = Vector3.Lerp(h.HiltBefore, h.Hilt, _blend), point = Vector3.Normalize(Vector3.Lerp(h.PointBefore, h.Point, _blend));
            float sway = h.Seated ? 0 : MathF.Sin(_time * 1.7f) * .004f; hilt.Y += sway;
            Vector3 a = W(hilt), b = W(hilt + point * Hunter.Edge), way = Vector3.Normalize(b - a), low = W(hilt - point * .13f), mid = W(hilt - point * .02f);
            var poles = new List<Instance>(); var boxes = new List<Instance>(); var steel = new List<Instance>();
            void Pole(Vector3 x, Vector3 y, float r, Vector4 c) { var d = y - x; float l = d.Length(); poles.Add(new(Matrix4x4.CreateScale(r, l, r) * Upright(d / l) * Matrix4x4.CreateTranslation((x + y) / 2), c)); }
            Pole(W(hilt - point * .17f), a + way * .06f, .017f, Dim);
            Pole(a + way * .055f, a + way * .068f, .045f, Dim);
            // The flat of the blade follows the edge, which faces where it goes.
            var facing = Vector3.Normalize(Vector3.Cross(way, front)); if (!float.IsFinite(facing.X)) facing = right;
            var other = Vector3.Cross(facing, way);
            var frame = new Matrix4x4(facing.X, facing.Y, facing.Z, 0, way.X, way.Y, way.Z, 0, other.X, other.Y, other.Z, 0, 0, 0, 0, 1);
            steel.Add(new(Matrix4x4.CreateScale(.009f, Hunter.Edge - .07f, .034f) * frame * Matrix4x4.CreateTranslation((a + way * .07f + b) / 2), Steel));
            foreach (var (hand, x) in new[] { (mid, .34f), (low, -.12f) })
            {
                var elbow = eye + right * x - up * .62f + front * .12f;
                Pole(hand, Vector3.Lerp(hand, elbow, .82f), .042f, Skin); Pole(hand - way * .045f, hand + way * .045f, .036f, Pale);
            }
            void Put(Mesh mesh, List<Instance> all) => _scene.Batches.Add(new(mesh, [.. all]) { FirstPerson = true });
            Put(_pole, poles); Put(_blade, steel);
            if (h.Guarding && game.Hunter.SinceParry < 5) _glows.Clear();
        }

        // ---------------------------------------------------------------- the words

        private void Middle(float y, string text, TextStyle style, float width = 420)
        {
            var layout = TextLayout.Create(text, style, width);
            float x = (_hud.Width - layout.Width) / 2;
            _hud.Fill(new(x - 9, y - 4, layout.Width + 18, layout.Height + 8), new(0, 0, 0, .42f * style.Color.W));
            _hud.Text(layout, x, y);
        }

        private static string Keys(string text) => text.Replace("[fire]", "(left mouse)").Replace("[guard]", "(right mouse)").Replace("[step]", "(direction + space)").Replace("[thrust]", "(forward + left mouse)").Replace("[dog]", "(Q)").Replace("[rope]", "(G)");

        private void Words(float aspect, float hurt)
        {
            var h = game.Hunter; var ape = game.Ape;
            _hud.Begin(aspect);
            float w = _hud.Width, l = _hud.Height;
            Vector4 white = new(.95f, .94f, .9f, 1), soft = new(.8f, .8f, .78f, .8f);
            if (hurt > 0) _hud.Fill(new(0, 0, w, l), new(.35f, 0, 0, hurt * .4f));
            if (h.Health < 45) { float low = (1 - h.Health / 45) * .35f; _hud.Fill(new(0, 0, w, 26), new(.3f, 0, 0, low)); _hud.Fill(new(0, l - 26, w, 26), new(.3f, 0, 0, low)); }
            if (h.Act == Act.Down) _hud.Fill(new(0, 0, w, l), new(0, 0, 0, Math.Clamp((h.Ticks - 60) / 80f, 0, 1)));
            if (game.Chapter == Chapter.Page && game.Since > 110) { End(w, l, white, soft); _hud.AppendTo(_scene); return; }
            if (game.Reading) { Scroll(w, l); _hud.AppendTo(_scene); return; }
            if (!h.Seated && h.Act != Act.Down) _hud.Fill(new(w / 2 - 1, l / 2 - 1, 2, 2), new(1, 1, 1, .7f));

            if (game.LineTicks > 0) Middle(l - 74, Keys(game.Line), new(_ui, 11) { Color = white with { W = Math.Clamp(game.LineTicks / 20f, 0, 1) } });
            if (game.VoiceTicks > 0) Middle(l * (game.Chapter == Chapter.Judge ? .06f : .19f), game.Voice, new(_voice, 16) { Color = new Vector4(1, .93f, .78f, 1) with { W = Math.Clamp(game.VoiceTicks / 25f, 0, 1) } }, 460);

            if (h.Act != Act.Down && !h.Seated)
            {
                var small = new TextStyle(_ui, 8.5f) { Color = soft };
                bool fight = ape.Here;
                if (fight || h.Health < 99) { _hud.Meter(new(24, l - 26, 118, 5), h.Health / 100, new(0, 0, 0, .5f), new(.75f, .16f, .12f, 1)); }
                if (fight) _hud.Meter(new(24, l - 18, 118, 3), h.Guard / 100, new(0, 0, 0, .5f), h.Broken ? new(.4f, .4f, .4f, 1) : new(.8f, .8f, .74f, 1));
                var have = new List<string>();
                if (fight && game.Dog.Mood == Dogs.Fight) have.Add(game.Dog.Ready ? "Q  Dog" : "Q  Dog ...");
                if (game.Charms > 0) have.Add($"F  {(game.Named < 0 ? "Blank paper" : Nature.All[game.Named].Name)} x{game.Charms}");
                if (game.Carried > 0 && game.Chapter == Chapter.Den) have.Add($"G  Rope x{game.Carried}");
                if (fight && game.Pictures > 0 && game.Called == 0) have.Add("R  Let the picture out");
                float x = w - 24;
                foreach (string s in have.AsEnumerable().Reverse()) { var t = TextLayout.Create(s, small); x -= t.Width; _hud.Text(t, x, l - 28); x -= 16; }
                string ask = game.Near is { Look: "camp" } ? "E  Search the camp" : game.Near != null ? "E  Look closer" : game.Petting && h.Noise < .1f && game.Dog.Mood is Dogs.Heel or Dogs.Point ? "E  Pet the dog" : "";
                if (game.Chapter == Chapter.Judge && game.Since > 90) Ends(w, l);
                else if (ask != "") Middle(l * .6f, ask, new(_ui, 10) { Color = white });
            }
            if (game.Bound > 0) _hud.Meter(new(w / 2 - 50, l * .56f, 100, 4), game.Bound, new(0, 0, 0, .5f), Paper);
            _hud.AppendTo(_scene);
        }

        private void Ends(float w, float l)
        {
            var white = new Vector4(1, .96f, .88f, 1);
            Middle(l * .72f, "Left mouse   End it. Its bone makes the blade bite deeper.\nR, hold   Bind it into the scroll. It will fight for you once.\nE   Ask what it wants. It will remember you.", new(_ui, 10) { Color = white, LineHeight = 1.5f });
        }

        private void Scroll(float w, float l)
        {
            Vector4 ink = new(.1f, .08f, .07f, 1), pale = new(.3f, .26f, .22f, 1), red = new(.55f, .08f, .05f, 1);
            _hud.Fill(new(0, 0, w, l), new(0, 0, 0, .5f));
            float x = w / 2 - 290, y = 26, wide = 580, high = l - 52;
            _hud.Fill(new(x - 8, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1)); _hud.Fill(new(x + wide, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1));
            _hud.Fill(new(x, y, wide, high), new(.83f, .77f, .64f, 1));
            _hud.Text(x + 20, y + 12, "What it left", new TextStyle(_text, 17) { Color = red });
            float line = y + 38;
            var signs = game.Trail.Signs.Where(s => s.Read && s.Telling).ToArray();
            foreach (var s in signs) line += _hud.Text(x + 20, line, s.Text, new TextStyle(_text, 11.5f) { Color = ink, LineHeight = 1.05f }, 235).Height + 7;
            if (signs.Length == 0) _hud.Text(x + 20, line, "Nothing yet that says what it is.", new TextStyle(_voice, 11.5f) { Color = pale });
            _hud.Text(x + 285, y + 12, "What the old books know", new TextStyle(_text, 17) { Color = red });
            line = y + 38;
            for (int i = 0; i < Nature.All.Length; i++)
            {
                var n = Nature.All[i];
                float from = line;
                var name = new TextStyle(_text, 14) { Color = i == game.Named ? red : ink, Weight = 700 };
                var body = new TextStyle(_text, 10.5f) { Color = ink, LineHeight = 1.02f };
                var text = TextLayout.Create(n.Book + " " + n.Weak, body, 262);
                if (i == game.Focus) _hud.Fill(new(x + 279, from - 3, 284, text.Height + 24), new(.72f, .62f, .44f, 1));
                _hud.Text(x + 285, line, $"{n.Name}, {n.Called}", name); line += 17;
                _hud.Text(text, x + 285, line); line += text.Height + 9;
            }
            string foot = !game.Camped ? "You need paper and a brush to write a name.    R  Close" : game.Charms < 3 && game.Named >= 0 ? "The ink is dry.    R  Close" : "W S  Choose    E  Write this name on your three papers    R  Close";
            _hud.Text(x + 20, y + high - 20, foot, new TextStyle(_ui, 9.5f) { Color = pale });
        }

        private void End(float w, float l, Vector4 white, Vector4 soft)
        {
            float t = Math.Clamp((game.Since - 110) / 60f, 0, 1);
            _hud.Fill(new(0, 0, w, l), new(.02f, .02f, .03f, .86f * t));
            if (t < 1) return;
            var n = game.Nature;
            var (head, told, left) = game.Verdict switch
            {
                Verdict.Killed => ($"You killed the {n.Name}", "The women walk home behind you and nobody speaks. In the year's last parade there will be one more, and it will be angry.", $"Bone for the blade. It bites {12 * game.Bones} percent deeper."),
                Verdict.Bound => ($"The {n.Name} is in the scroll", "The ink is still wet and it breathes. You can feel its weight on your back.", "Let it out once, in a fight of your choice (R)."),
                _ => ($"You settled it with the {n.Name}", $"{n.Grievance} {n.Settled}", "It will remember you once, when you fall.")
            };
            float x = w / 2 - 210, y = 52;
            _hud.Text(x, y, head, new TextStyle(_text, 26) { Color = white }); y += 40;
            y += _hud.Text(x, y, told, new TextStyle(_voice, 14) { Color = soft with { W = 1 } }, 420).Height + 14;
            _hud.Text(x, y, left, new TextStyle(_ui, 11) { Color = new(1, .82f, .5f, 1) }); y += 30;
            string named = game.Named < 0 ? $"You never named it. It was a {n.Name}." : game.RightName ? "You gave it its right name." : $"You called it {Nature.All[game.Named].Name}. It was a {n.Name}.";
            foreach (string s in new[] { named, $"Signs read: {game.Trail.Read} of {game.Trail.Telling}", $"Time: {game.Clock / 3600}:{game.Clock / 60 % 60:00}      Falls: {game.Falls}", game.Verdict == Verdict.Killed ? $"The village pays {game.Fee} mon" : game.Verdict == Verdict.Bound ? $"The village pays {game.Fee / 2} mon. There is no body" : "The village pays nothing" })
            { _hud.Text(x, y, s, new TextStyle(_ui, 11) { Color = white }); y += 18; }
            _hud.Text(x, y + 18, "There is another beast in the next valley. It is not the same one.", new TextStyle(_voice, 13) { Color = soft with { W = 1 } });
            if (game.Since > 200) _hud.Text(x, y + 42, "Space or left mouse   Hunt again", new TextStyle(_ui, 11) { Color = new(1, .82f, .5f, 1) });
        }
    }
}
