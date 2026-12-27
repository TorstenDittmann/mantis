#!/usr/bin/env dotnet
// Go through everything a fighter does, without a picture, and measure how deep the steel of his arms and hands goes into his own trunk,
// and how long an arm is right before his face.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/fight/arms.cs -- [KIND...] [--all] [--check]
// It needs the prepared models. --all prints every movement, not only those that go deeper than a centimetre and a half.
// --check runs the joint, armour, cloth and weapon clearance tests. Combine it with --all for the arm measurements too.
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject;

bool all = args.Contains("--all"), check = args.Contains("--check");
var names = args.Where(a => !a.StartsWith('-')).ToArray();
if (names.Length == 0) names = [.. Sheet.Kinds.Keys.Where(name => name != "partner")];
var lines = new string[names.Length]; var bodies = names.Select(n => new Body(n, !check || all, check)).ToArray();
Parallel.For(0, names.Length, i => lines[i] = bodies[i].Tell(all, check)); foreach (string line in lines) Console.WriteLine(line);
return bodies.Any(body => body.Failed) ? 1 : 0;

/// <summary>One suit of armour: the outline of its trunk, and the points of its arms that must stay out of it.</summary>
sealed class Body
{
    private const int Around = 60, Rows = 40; private const float Low = .84f, Tall = .0175f, Middle = -.01f;
    // Which bone carries the trunk at a height. The hoops in between slide over each other.
    private static readonly (int Bone, float From, float To)[] Trunk = [(Rig.Chest, 1.14f, 1.52f), (Rig.Belly, 1.07f, 1.15f), (Rig.Hips, .86f, .98f)];
    private static readonly int[] Upper = [Rig.ArmL, Rig.ArmR, Rig.CouterL, Rig.CouterR], Fore = [Rig.ForeL, Rig.ForeR, Rig.CubitL, Rig.CubitR], Hand = [Rig.HandL, Rig.HandR];
    private readonly string _name; private readonly Kind _kind; private readonly float[,] _far = new float[Rows, Around]; private readonly List<(Vector3 At, int Bone, int Part)> _points = [];

    private readonly Gesture[] _gestures;
    private readonly Cloak? _cloak;
    public Body(string name, bool measure = true, bool check = false)
    {
        (_name, _kind) = (name, Sheet.Kinds[name]());
        if (check && Bodies.Cuts.TryGetValue(_kind.Name, out var cut)) _cloak = new(cut);
        _gestures = name switch
        {
            "knight" => [Gestures.Upright, Gestures.LookUp, Gestures.Kneel, Gestures.Rise, Gestures.Relieve],
            "ilie" => [Gestures.Watch, Gestures.Wake],
            "radu" => [Gestures.Throned, Gestures.Ascend, Gestures.Unfold],
            "dawn" => [Gestures.LookUp, Gestures.Kneel],
            _ => []
        };
        // Populate the shared gesture films before measuring the bodies in parallel.
        foreach (var gesture in _gestures) gesture.At(_kind, 0);
        if (!measure) return;
        var model = Bodies.Models[_kind.Name](); if (Suit.Lesser.TryGetValue(model, out var less)) model = less.Mid;
        // Ilie's chain lies far off his breastplate, so his outline is that of Matei, whose trunk came from the same forge.
        if (name == "ilie") { var twin = new Body("matei"); _far = twin._far; }
        var bound = model.CreatePose(SkinningMode.Gpu);
        for (int k = 0; k < model.Parts.Count; k++)
        {
            var part = model.Parts[k]; if (bound.Meshes[k].Skin is not { } skin) continue;
            for (int i = 0; i < part.Mesh.Vertices.Length; i++)
            {
                var w = skin.Weights[i]; int bone = part.Palette[new[] { (w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W) }.MaxBy(p => p.Item2).Item1]; var at = part.Mesh.Vertices[i].Position;
                // Arrows, chains and candles stand off the plates and may be brushed against.
                if (part.Name is "wood" or "feather" or "wax" or "wick" or "ice" or "shield" or "leather") continue;
                if (name != "ilie" && bone is (Rig.Chest or Rig.Belly or Rig.Spine or Rig.Hips)) { int row = (int)((at.Y - Low) / Tall); if (row is >= 0 and < Rows) { ref float far = ref _far[row, Slot(at)]; far = MathF.Max(far, new Vector2(at.X, at.Z - Middle).Length()); } }
                int limb = Upper.Contains(bone) ? 0 : Fore.Contains(bone) ? 1 : Hand.Contains(bone) ? 2 : -1;
                var origin = _kind.Name == "strigoi" ? Frame.Strigoi.Joints[bone].At : Rig.At(bone);
                if (limb >= 0 && at.Y < 1.36f) _points.Add((at - origin, bone, limb));
            }
        }
    }
    private static int Slot(Vector3 at) => (int)((MathF.Atan2(at.X, at.Z - Middle) / MathF.Tau + 1) * Around) % Around;

    private readonly JointPose[] _joints = new JointPose[Rig.Count];
    private (float Deep, int Part, bool Blind) Look()
    {
        var joints = _joints; (float, int) worst = (0, 0); bool blind = false;
        // An elbow or a forearm right before the visor.
        var face = joints[Rig.Head].Position + Vector3.Transform(new(0, .06f, .09f), joints[Rig.Head].Rotation);
        foreach (int fore in (int[])[Rig.ForeL, Rig.ForeR]) for (int k = 0; k < 3; k++) blind |= Vector3.Distance(Vector3.Lerp(joints[fore].Position, joints[fore + 1].Position, .3f * k), face) < .24f;
        foreach (var (at, bone, part) in _points)
        {
            var p = joints[bone].Position + Vector3.Transform(at, joints[bone].Rotation);
            foreach (var (trunk, from, to) in Trunk)
            {
                var q = Vector3.Transform(p - joints[trunk].Position, Quaternion.Conjugate(joints[trunk].Rotation)) + Rig.At(trunk); if (q.Y < from || q.Y > to) continue;
                float deep = _far[(int)((q.Y - Low) / Tall), Slot(q)] - new Vector2(q.X, q.Z - Middle).Length(); if (deep > worst.Item1) worst = (deep, part);
            }
        }
        return (worst.Item1, worst.Item2, blind);
    }

    public bool Failed { get; private set; }

    // Test the visible ends, which extend past the parts that can deal damage.
    private string? Check(Fighter self, JointPose[] joints, string act, bool falling)
    {
        var weapon = joints[Rig.Sword];
        Vector3 On(float z) => weapon.Position + Vector3.Transform(new(0, 0, z), weapon.Rotation);
        if (joints.Any(j => !float.IsFinite(j.Position.LengthSquared() + j.Rotation.LengthSquared()))) return "invalid joint";
        if (_kind.Name == "strigoi")
        {
            foreach (int tail in (ReadOnlySpan<int>)[Frame.TailL, Frame.TailR])
            {
                var linen = self.Bones[tail]; var arm = joints[linen.Parent];
                var knot = arm.Position + Vector3.Transform(linen.Translation, arm.Rotation);
                var end = knot + Vector3.Transform(new(0, -.20f, 0), arm.Rotation * linen.Rotation);
                if (end.Y < -.01f) return "wrist linen below ground";
            }
        }
        // A falling fighter can release a weapon. The rest must keep a hand on it, even during a swing.
        if (falling)
        {
            if (!_kind.Plated) return null;
            foreach (int foot in (ReadOnlySpan<int>)[Rig.FootL, Rig.FootR])
            {
                float Height(int bone, Vector3 offset) => self.Joint(bone).Position.Y / _kind.Scale + Vector3.Transform(offset, self.Joint(bone).Rotation).Y;
                float heel = Height(foot, new(0, -.086f, -.082f)), toe = Height(foot + 1, new(0, -.026f, .088f));
                if (MathF.Min(heel, toe) < -.01f) return $"boot below ground by {-100 * MathF.Min(heel, toe):0.0} cm";
                if (Height(foot - 1, default) < .07f) return "knee plate below ground";
            }
            return null;
        }
        bool stance = act is "stand" or "calm" or "guard" or "walk" or "run" or "sprint" or "strafe" or "strafe-right" or "back" or "guardwalk";
        if (stance && joints[Rig.ShinL].Position.X < joints[Rig.ShinR].Position.X) return "knees crossed";
        if (_kind.Paired)
        {
            var hand = joints[Rig.HandL]; var palm = hand.Position + Vector3.Transform(new(0, -Rig.Palm, 0), hand.Rotation);
            float miss = Vector3.Distance(palm, On(_kind.Span));
            if (miss > (stance ? .035f : .05f)) return $"left hand off the grip by {100 * miss:0.0} cm";
        }
        if (_kind.WeaponEnds != default && (stance || act is "story/watch" or "story/wake" or "broken") &&
            MathF.Min(On(_kind.WeaponEnds.Butt).Y, On(_kind.WeaponEnds.Tip).Y) < -.01f) return "weapon below the floor";
        if (_kind.Plated)
        {
            var helm = joints[Rig.Head]; var center = helm.Position + Vector3.Transform(new(0, .05f, .02f), helm.Rotation);
            var steel = new Cuirass(joints[Rig.Hips], joints[Rig.Belly], joints[Rig.Chest]);
            foreach (int fist in (ReadOnlySpan<int>)[Rig.HandL, Rig.HandR])
            {
                var palm = joints[fist].Position + Vector3.Transform(new(0, -Rig.Palm, 0), joints[fist].Rotation);
                if (steel.Out(palm, Cuirass.Fist).Length() > .025f) return "gauntlet through armour";
            }
            for (float z = _kind.WeaponEnds.Butt; z < _kind.WeaponEnds.Tip; z += .03f)
            {
                if (Vector3.DistanceSquared(On(z), center) < .145f * .145f) return "weapon through helmet";
                if (steel.Out(On(z), .015f).Length() > .015f) return "weapon through armour";
            }
        }
        if (_kind.HasShield && act is "cut1" or "cut2")
        {
            var shield = joints[Rig.Shield];
            for (float z = .09f; z < _kind.WeaponEnds.Tip; z += .012f)
            {
                var p = Vector3.Transform(On(z) - shield.Position, Quaternion.Conjugate(shield.Rotation));
                if (p.Y is > -.40f and < .285f && MathF.Abs(p.X) < Heater.Half(p.Y) && p.Z - Heater.Back(p.X, p.Y) is > 0 and < .025f) return "sword through shield";
            }
        }
        return null;
    }

    // The cloth is drawn in world space, while the plate is fitted to the local rig. Leave the sewn collar out.
    private string? CheckCloak(Fighter self, Scene scene)
    {
        scene.Batches.Clear();
        _cloak!.Draw(scene, 1);
        Matrix4x4.Invert(self.PlacementAt(1), out var local);
        var steel = new Cuirass(_joints[Rig.Hips], _joints[Rig.Belly], _joints[Rig.Chest]);
        foreach (var vertex in scene.Batches[0].Mesh.Vertices)
        {
            if (!float.IsFinite(vertex.Position.LengthSquared())) return "invalid cloak vertex";
            if (vertex.Position.Y < 0) return $"cloak below ground by {-100 * vertex.Position.Y:0.0} cm";
            // A fallen body can press the hem flat between the hip plates and the floor.
            if (vertex.Position.Y > .025f && vertex.UV.Y > .10f && steel.Out(Vector3.Transform(vertex.Position, local), 0).Length() > .025f) return "cloak through armour";
        }
        return null;
    }

    public string Tell(bool all, bool check)
    {
        var told = new List<string>(); float most = 0; int inside = 0, ticks = 0;
        var scene = new Scene();
        foreach (string act in (string[])["stand", "calm", "walk", "run", "sprint", "strafe", "strafe-right", "back", "guard", "guardwalk", "turn", "reel", "crush", "broken", "fell", "fellfront", "death", "deathside", "deathback", .. _kind.Moves.Keys, .. _gestures.Select(g => "story/" + g.Name)])
        {
            var level = new Level([new Floor()]); level.Reset(); var world = new World(level); bool easy = act is "calm" or "walk" or "run" or "sprint" || act.StartsWith("story/"); var self = world.Hero = new("hero", default, 0, _kind) { Ready = !easy };
            var ahead = new Vector3(0, 0, 900); var will = act switch
            {
                "walk" => new(new(0, 1), Pace.Walk), "run" => new(new(0, 1), Pace.Run), "sprint" => new(new(0, 1), Pace.Sprint), "strafe" => new(new(1, 0), Pace.Run, ahead), "strafe-right" => new(new(-1, 0), Pace.Run, ahead), "back" => new(new(0, -1), Pace.Run, ahead),
                "guard" => new(Guard: true), "guardwalk" => new(new(.7f, .7f), Pace.Run, ahead, Guard: true), "turn" => new(Face: new Vector3(-20, 0, -20)), _ => default(Intent)
            };
            bool falling = act is "fell" or "fellfront" or "death" or "deathside" or "deathback";
            var cloak = falling || act is "sprint" or "strafe" or "heavy" or "cut2" or "wings" or "mow" ? _cloak : null;
            cloak?.Reset();
            if (act != "turn") for (int i = 0; i < 40; i++)
            {
                self.Step(world, will);
                cloak?.Tick(self, WindField.Steady(new(.4f, .3f), .5f, i / 60.0));
            }
            var gesture = act.StartsWith("story/") ? _gestures.First(g => "story/" + g.Name == act) : null; int length = 90; if (_kind.Moves.TryGetValue(act, out var move)) { self.Start(move); length = move.Length + 20; } if (gesture != null) length = Math.Min(gesture.Move.Length, 330);
            if (act is "reel" or "crush" or "broken") self.Knock(world, act == "reel" ? Heft.Light : Heft.Heavy, -Vector3.UnitZ, Vector3.UnitX, act == "broken");
            if (falling) length = 175;
            if (act is "fell" or "fellfront") self.Knock(world, Heft.Fell, act == "fell" ? -Vector3.UnitZ : Vector3.UnitZ, Vector3.UnitX);
            if (act.StartsWith("death")) self.Die(world, act switch { "death" => -Vector3.UnitZ * 2, "deathback" => Vector3.UnitZ * 3, _ => new(2.4f, 0, -.4f) });
            (float Deep, int Part, bool Blind) worst = default; int when = 0, spent = 0, blind = 0;
            bool reported = false;
            for (int t = 0; t < length; t++)
            {
                if (gesture != null) self.Acting = gesture.At(_kind, t);
                self.Step(world, will);
                Rig.Resolve(self.Bones, default, 0, 1, _joints); ticks++;
                cloak?.Tick(self, WindField.Steady(new(.4f, .3f), .5f, (t + 40) / 60.0));
                if (check && !reported && (Check(self, _joints, act, falling) ?? (cloak == null ? null : CheckCloak(self, scene))) is { } fault)
                {
                    reported = Failed = true;
                    told.Add($"  FAIL {act} at tick {t}: {fault}");
                }
                if (check && !all) continue;
                var now = Look();
                if (now.Blind) blind++; if (now.Deep > .015f) { inside++; spent++; } if (now.Deep > worst.Deep) (worst, when) = (now, t);
            }
            string limb = worst.Deep <= 0 ? "nothing" : worst.Part == 0 ? "upper arm" : worst.Part == 1 ? "forearm" : "hand"; most = MathF.Max(most, worst.Deep);
            if (all || worst.Deep > .015f || blind > 0) told.Add($"  {act,-16} {worst.Deep * 100,5:0.0} cm at tick {when,3}, {limb,-9}, inside for {spent} of {length} ticks{(blind > 0 ? $", before his face for {blind}" : "")}");
        }
        if (check && !all) return $"{_name}: {ticks} ticks" + (Failed ? "\n" + string.Join('\n', told) : ", passed");
        return $"{_name}: at most {most * 100:0.0} cm, inside for {100f * inside / ticks:0}% of all ticks\n{string.Join('\n', told)}";
    }
}

/// <summary>Plain ground without an end.</summary>
sealed class Floor : Place { public override void Lay(Level level) => level.Box(-500, 500, -1, 0, -500, 500); public override void Draw(Scene scene, World world, in Sight sight) { } }
