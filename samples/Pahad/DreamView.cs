using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// What the dream adds to the village: rubble, rockets, fire and the thing on the shoulder.
internal sealed partial class View
{
    private readonly Dictionary<Coat, ShaderMaterial> _coats;
    /// <summary>The old tree with its flags (0), its seat (1) and the bridge (2).</summary>
    private readonly List<(int Which, Batch Batch)> _marks = [];
    private readonly Dictionary<Wreck, (int Version, Batch[] Batches)> _ruins = [];
    private readonly Dictionary<(Wreck, int), (Mesh Mesh, DynamicInstances At)[]> _pieces = [];
    private readonly Dictionary<int, (ParticleEmitter Sparks, ParticleEmitter Smoke)> _trails = [];
    private readonly HashSet<ulong> _seen = [];
    private readonly ImpactEffects _impacts = new();
    private readonly DynamicInstances[] _carried = [new(1), new(1), new(1)];
    private readonly Mesh[] _arms = new Mesh[3];
    private Raid? _dreamt;
    private float _swayX, _swayY, _lastYaw, _lastPitch;

    private static int Hurt(ProjectGame game) => game.Raid is not { } raid ? 0 : game.Raids * 1000 + raid.Wrecks.Count(w => w.Version > 0) + 1;
    private static Wreck? WreckOf(Raid? raid, Piece p)
    {
        if (raid != null)
            foreach (var w in raid.Wrecks) if (w.Piece == p) return w;
        return null;
    }
    private static float Share(Raid? raid, Piece p) => WreckOf(raid, p)?.Share ?? 1;
    private static bool Whole(Raid? raid, Piece p) => WreckOf(raid, p) is not { Version: > 0 };
    private static bool Whole(Raid raid, Piece? _, int which) => raid.Wrecks.All(w => w.Piece != null || w.Which != which || w.Version == 0);

    private static readonly ParticleEffect Petals = new()
    {
        Capacity = 90, Bursts = [new(0, 90)], Duration = .1f, Lifetime = new(1.2f, 3.2f), Shape = ParticleShape.Sphere, ShapeSize = new(.4f), Spread = 2.4f, Speed = new(3, 11), Gravity = new(0, -2.6f, 0), Drag = 1.7f,
        Size = new(.05f, .12f), Opacity = new(1, 1, .9f, 0), StartColor = new(1, .46f, .04f), EndColor = new(.9f, .2f, .03f), Look = ParticleLook.Lit
    };
    private static readonly ParticleEffect Stars = new()
    {
        Capacity = 260, Bursts = [new(0, 260)], Duration = .1f, Lifetime = new(1.1f, 2.3f), Shape = ParticleShape.Sphere, ShapeSize = new(.1f), Spread = PI, Speed = new(8, 13), Gravity = new(0, -2.4f, 0), Drag = 1.3f,
        Size = new(.09f, .17f), Opacity = new(1, 1, .7f, 0), StartColor = new(5, 2.2f, .5f), EndColor = new(4, .5f, .2f), Stretch = .03f, Look = ParticleLook.Glow
    };
    private static readonly ParticleEffect Fuse = new()
    {
        Capacity = 160, Rate = 130, Lifetime = new(.15f, .45f), Shape = ParticleShape.Sphere, ShapeSize = new(.04f), Spread = PI, Speed = new(.5f, 2.2f), Gravity = new(0, -3, 0), Drag = .6f,
        Size = new(.03f, .075f), Opacity = new(1, .9f, .5f, 0), StartColor = new(6, 3.2f, .9f), EndColor = new(4, .7f, .1f), Look = ParticleLook.Glow
    };
    private static readonly ParticleEffect Wake = new()
    {
        Capacity = 130, Rate = 75, Lifetime = new(.7f, 1.5f), Shape = ParticleShape.Sphere, ShapeSize = new(.05f), Spread = PI, Speed = new(.1f, .5f), Gravity = new(0, .3f, 0), Drag = 1,
        Size = new(.12f, .2f), SizeCurve = ParticleCurve.Line(.7f, 3), Opacity = new(.45f, .3f, .12f, 0), StartColor = new(.85f, .8f, .74f), EndColor = new(.8f, .8f, .82f), Look = ParticleLook.Lit
    };

    private ImpactEffect Effect(Burst b, float glow)
    {
        float floor = Hill.Height(b.At.X, b.At.Z);
        switch (b.Bang)
        {
            case Bang.Blast:
                var blast = EffectLibrary.Explosion(1.5f, b.At.Y - floor < 3 ? floor : null).Brighten(glow);
                return blast with { Particles = [.. blast.Particles, new(Petals)], Light = blast.Light! with { Intensity = blast.Light.Intensity * .6f }, Debris = null };
            case Bang.Skyburst:
                return new() { Particles = [new(Stars), new(Petals)], Light = new ImpactLight(new(30, 16, 8), 22, .7f, 0) };
            case Bang.Crack:
                return EffectLibrary.Sparks(.7f).Brighten(glow * 2.2f) with { Debris = null };
            case Bang.Collapse:
                return EffectLibrary.Dust(b.Size, new(.5f, .42f, .33f), floor);
            default:
                return EffectLibrary.Dust(b.Size, new(.5f, .42f, .33f), floor);
        }
    }

    private void Forget()
    {
        _ruins.Clear();
        _pieces.Clear();
        _trails.Clear();
        _seen.Clear();
        _impacts.Clear();
    }

    /// <summary>Whatever stands or lies still in one mesh for each coat, in the frame of the building.</summary>
    private Batch[] Ruin(Wreck wreck)
    {
        List<Batch> batches = [];
        for (int skin = 0; skin < wreck.Rubble.Skins.Length; skin++)
        {
            var (coat, from) = wreck.Rubble.Skins[skin];
            var map = new int[from.Length];
            Array.Fill(map, -1);
            List<Vertex> vertices = [];
            List<uint> indices = [];
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var bit = wreck.Bits[i];
                if (bit.Hold is Hold.Loose or Hold.Gone) continue;
                var chunk = wreck.Rubble.Chunks[i];
                var at = bit.Hold == Hold.Rests ? CreateTranslation(-chunk.Center) * CreateFromQuaternion(bit.Turn) * CreateTranslation(bit.At) * wreck.Back : Identity;
                foreach (var (s, faces) in chunk.Faces)
                {
                    if (s != skin) continue;
                    foreach (uint k in faces)
                    {
                        if (map[k] < 0)
                        {
                            map[k] = vertices.Count;
                            var v = from[k];
                            vertices.Add(bit.Hold == Hold.Rests ? v with { Position = Vector3.Transform(v.Position, at), Normal = Vector3.TransformNormal(v.Normal, at) } : v);
                        }
                        indices.Add((uint)map[k]);
                    }
                }
            }
            if (indices.Count > 0) batches.Add(Still(new Mesh([.. vertices], [.. indices]) { Shading = _coats[coat] }, new Instance(wreck.Stand, Vector4.One)));
        }
        return [.. batches];
    }

    private (Mesh, DynamicInstances)[] Bit(Wreck wreck, int index)
    {
        if (_pieces.TryGetValue((wreck, index), out var known)) return known;
        var made = wreck.Rubble.Chunks[index].Faces.Select(f =>
        {
            var (coat, from) = wreck.Rubble.Skins[f.Skin];
            Dictionary<uint, uint> map = [];
            List<Vertex> vertices = [];
            var indices = new uint[f.Indices.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                if (!map.TryGetValue(f.Indices[i], out uint to))
                {
                    map[f.Indices[i]] = to = (uint)vertices.Count;
                    vertices.Add(from[f.Indices[i]]);
                }
                indices[i] = to;
            }
            return (new Mesh([.. vertices], indices) { Shading = _coats[coat] }, new DynamicInstances(1));
        }).ToArray();
        return _pieces[(wreck, index)] = made;
    }

    private void Dream(ProjectGame game, Scene scene, CameraPose camera, float blend, float tick, float time, float exposure)
    {
        if (_dreamt != game.Raid)
        {
            Forget();
            _dreamt = game.Raid;
        }
        if (game.Raid is not { } raid) return;
        foreach (var wreck in raid.Wrecks)
        {
            if (wreck.Version == 0) continue;
            if (!_ruins.TryGetValue(wreck, out var ruin) || ruin.Version != wreck.Version) _ruins[wreck] = ruin = (wreck.Version, Ruin(wreck));
            scene.Batches.AddRange(ruin.Batches);
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var bit = wreck.Bits[i];
                if (bit.Hold != Hold.Loose)
                {
                    if (bit.Hold == Hold.Gone) _pieces.Remove((wreck, i));
                    continue;
                }
                var at = CreateTranslation(-wreck.Rubble.Chunks[i].Center) * CreateFromQuaternion(Quaternion.Slerp(bit.LastTurn, bit.Turn, blend)) * CreateTranslation(Vector3.Lerp(bit.LastAt, bit.At, blend));
                foreach (var (mesh, instances) in Bit(wreck, i))
                {
                    instances[0] = new(at, Vector4.One);
                    scene.Batches.Add(instances.Bind(mesh));
                }
            }
        }
        // Fire should be bright against the scene and still keep its color, also when the night opens the exposure.
        float glow = Math.Clamp(.42f / Max(exposure, .01f), .02f, .6f) * (1 - .93f * Math.Clamp(_globals["mood"].X, 0, 1));
        // Set one of each off deep in the ground while the camera is still on its way, so the first real one does not wait for its shaders.
        if (tick - raid.Began < 40)
            foreach (var bang in Enum.GetValues<Bang>())
                if (_seen.Add(ulong.MaxValue - (ulong)bang))
                    _impacts.Record(new(ulong.MaxValue - (ulong)bang, raid.Began / 60f, new(0, -90, 0), Vector3.UnitY, Seed: 1), Effect(new(0, raid.Began, bang, new(0, -90, 0), Vector3.UnitY, 1), .1f));
        foreach (var b in raid.Bursts) if (_seen.Add(b.Id)) _impacts.Record(new(b.Id, b.Tick / 60f, b.At, b.Normal, Seed: (uint)b.Id), Effect(b, glow));
        foreach (ulong old in _seen.Where(id => tick - raid.Began >= 40 && raid.Bursts.All(b => b.Id != id)).ToArray())
        {
            _impacts.Remove(old);
            _seen.Remove(old);
        }
        _impacts.Advance(time);
        _impacts.Draw(scene);
        Rockets(raid, scene, blend, time);
        Arms(raid, scene, camera, blend, tick);
    }

    private static readonly Mesh?[] Shell = new Mesh?[1];

    private void Rockets(Raid raid, Scene scene, float blend, float time)
    {
        var shell = Shell[0] ??= Models.Rocket().Mesh(_craft);
        foreach (var rocket in raid.Rockets)
        {
            var at = Vector3.Lerp(rocket.Last, rocket.At, blend);
            var way = Vector3.Normalize(rocket.Velocity);
            Loose(shell, CreateRotationZ(time * 9) * Aim(way) * CreateTranslation(at), Vector4.One);
            if (!_trails.TryGetValue(rocket.Id, out var trail))
                _trails[rocket.Id] = trail = (new(Fuse, (uint)rocket.Id * 2 + 1, at, rocket.Born / 60f), new(Wake, (uint)rocket.Id * 2 + 2, at, rocket.Born / 60f));
            trail.Sparks.Position = trail.Smoke.Position = at - way * .25f;
        }
        foreach (int id in _trails.Keys.ToArray())
        {
            var (sparks, smoke) = _trails[id];
            if (raid.Rockets.All(r => r.Id != id))
            {
                if (sparks.Stopped == null)
                {
                    sparks.Stop(time);
                    smoke.Stop(time);
                }
                if (smoke.Finished(time))
                {
                    _trails.Remove(id);
                    continue;
                }
            }
            foreach (var emitter in (ReadOnlySpan<ParticleEmitter>)[sparks, smoke])
            {
                if (time < emitter.Time) continue;
                emitter.Advance(time);
                emitter.Draw(scene);
            }
        }
    }

    /// <summary>Turns -Z toward a direction.</summary>
    private static Matrix4x4 Aim(Vector3 way)
    {
        var right = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .99f ? Vector3.UnitX : Vector3.UnitY));
        var up = Vector3.Cross(right, way);
        return new(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -way.X, -way.Y, -way.Z, 0, 0, 0, 0, 1);
    }

    private void Arms(Raid raid, Scene scene, CameraPose camera, float blend, float tick)
    {
        float up = Math.Clamp((tick - raid.Began - 34) / 26, 0, 1);
        if (up <= 0) return;
        _arms[0] ??= Models.Launcher().Mesh(_craft);
        _arms[1] ??= Models.Hand(false).Mesh(_craft);
        _arms[2] ??= Models.Hand(true).Mesh(_craft);
        var way = Vector3.Normalize(camera.Target - camera.Eye);
        // It follows the eye a little late.
        float yaw = Atan2(way.X, -way.Z), pitch = Asin(way.Y);
        _swayX = _swayX * .82f + Math.Clamp(IEEERemainder(yaw - _lastYaw, Tau), -.1f, .1f) * .3f;
        _swayY = _swayY * .82f + Math.Clamp(pitch - _lastPitch, -.1f, .1f) * .3f;
        (_lastYaw, _lastPitch) = (yaw, pitch);
        float kick = raid.Kick(blend), step = raid.Step(blend), bob = raid.Bob(blend), low = 1 - up * up * (3 - 2 * up);
        var at = CreateRotationY(.05f) * CreateRotationX(kick * .11f - low * .9f - _swayY) * CreateRotationY(_swayX * 1.2f) * CreateRotationZ(-_swayX * .8f)
            * CreateTranslation(.225f + .012f * bob * Sin(step) - _swayX * .3f, -.215f - .014f * bob * Abs(Cos(step)) - low * .35f - _swayY * .2f, -.5f + kick * .13f)
            * Aim(way) * CreateTranslation(camera.Eye);
        for (int i = 0; i < 3; i++)
        {
            _carried[i][0] = new(at, new(1, 1, 1, 2));
            scene.Batches.Add(_carried[i].Bind(_arms[i], RenderPass.Color));
        }
    }

    private IEnumerable<LocalLight> DreamLights(ProjectGame game, float time)
    {
        if (game.Raid is not { } raid) return [];
        List<LocalLight> lights = [.. _impacts.Lights().Take(6)];
        foreach (var rocket in raid.Rockets) lights.Add(LocalLight.Point(rocket.At, new Vector3(2.4f, 1.3f, .5f) * (1 + .3f * Sin(time * 60)), 8));
        return lights;
    }
}

internal sealed partial class Interface
{
    private void Dream(ProjectGame game, Raid raid)
    {
        float middle = _hud.Width / 2, since = _tick - raid.Began;
        var ink = new Vector4(.12f, .06f, .03f, .5f);
        void Line(string text, float y, float shown, TextStyle style)
        {
            Center(middle + .6f, y + .8f, text, style with { Color = Fade(ink, shown) }, 640);
            Center(middle, y, text, style with { Color = Fade(White, shown) }, 640);
        }
        if (raid.Paused)
        {
            _hud.Panel(new(0, 0, _hud.Width, 360), new(new(.1f, .05f, .03f, .45f), default, 0, 0));
            Line("Take a breath", 142, 1, _strong with { Size = 26 });
            Line("Click to go on. Press Escape again, or type fps, to wake up", 182, 1, _text with { Size = 11 });
            return;
        }
        // A cross that opens with every shot, and marigold ticks for a hit.
        float open = 4.5f + 7 * Max(0, 1 - (_tick - raid.LastShot) / 16), hit = Max(0, 1 - (_tick - raid.LastHit) / 14), aim = Ease((since - 40) / 20);
        for (int i = 0; i < 4; i++)
        {
            Vector2 way = i switch { 0 => new(1, 0), 1 => new(-1, 0), 2 => new(0, 1), _ => new(0, -1) };
            var at = new Vector2(middle, 180) + way * (open + 2.5f);
            float wide = way.X != 0 ? 5 : 1.3f, high = way.X != 0 ? 1.3f : 5;
            _hud.Panel(new(at.X - wide / 2 - .5f, at.Y - high / 2 - .5f, wide + 1, high + 1), new(Fade(ink, aim), default, 0, 1));
            _hud.Panel(new(at.X - wide / 2, at.Y - high / 2, wide, high), new(Fade(White, aim), default, 0, .6f));
            if (hit > 0) Dot(new Vector2(middle, 180) + new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1) * (7 + 3 * (1 - hit)), 1.7f, Fade(Gold, hit));
        }
        Dot(new(middle, 180), .9f, Fade(White, aim));

        string count = $"{raid.Down} of {raid.Buildings}", more = "in ruins";
        float width = 34 + Wide(count, _strong) + Wide(more, _text) + 14, pop = Max(0, 1 - (_tick - raid.LastDown) / 24);
        Paper_(new(10, 10, width, 24), 12, aim);
        Marigold(new(24, 22), 6.5f * (1 + .6f * pop), aim);
        _hud.Text(35, 14.8f, count, _strong with { Color = Fade(Ink, aim) });
        _hud.Text(43 + Wide(count, _strong), 16, more, _text with { Color = Fade(Quiet, aim) });

        float help = Ease((since - 50) / 25) * Ease((620 - since) / 60);
        if (raid.Down == raid.Buildings && raid.Buildings > 0)
        {
            float shown = Ease((_tick - raid.LastDown - 60) / 50);
            Line("Not one stone on another", 66, shown, _strong with { Size = 25 });
            Line("Luckily it was only a dream. Type fps to wake up", 102, shown, _text with { Size = 12 });
        }
        else if (help > 0)
        {
            Line("You had too many momos and dream of the village", 58, help * Ease((330 - since) / 40), _strong with { Size = 17 });
            Hint("WASD to walk   Shift to run   Space to jump   Click for a rocket   Right click for firecrackers", 312, help);
        }
        Line("Type fps to wake up", 340, .8f * aim, _text with { Size = 8.5f });
    }
}
