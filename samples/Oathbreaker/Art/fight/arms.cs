#!/usr/bin/env dotnet
// Go through everything a fighter does, without a picture, and measure how deep the steel of his arms and hands goes into his own trunk,
// and how long an arm is right before his face.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/fight/arms.cs -- [KIND...] [--all]   Kinds: ilie matei toma knight radu
// It needs the prepared models. --all prints every movement, not only those that go deeper than a centimetre and a half.
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

bool all = args.Contains("--all"); var names = args.Where(a => !a.StartsWith('-')).ToArray(); if (names.Length == 0) names = ["ilie", "matei", "toma"];
var lines = new string[names.Length]; foreach (string name in names) Sheet.Kinds[name](); var bodies = names.Select(n => new Body(n)).ToArray();
Parallel.For(0, names.Length, i => lines[i] = bodies[i].Tell(all)); foreach (string line in lines) Console.WriteLine(line);

/// <summary>One suit of armour: the outline of its trunk, and the points of its arms that must stay out of it.</summary>
sealed class Body
{
    private const int Around = 60, Rows = 40; private const float Low = .84f, Tall = .0175f, Middle = -.01f;
    // Which bone carries the trunk at a height. The hoops in between slide over each other.
    private static readonly (int Bone, float From, float To)[] Trunk = [(Rig.Chest, 1.14f, 1.52f), (Rig.Belly, 1.07f, 1.15f), (Rig.Hips, .86f, .98f)];
    private static readonly int[] Upper = [Rig.ArmL, Rig.ArmR, Rig.CouterL, Rig.CouterR], Fore = [Rig.ForeL, Rig.ForeR, Rig.CubitL, Rig.CubitR], Hand = [Rig.HandL, Rig.HandR];
    private readonly string _name; private readonly Kind _kind; private readonly float[,] _far = new float[Rows, Around]; private readonly List<(Vector3 At, int Bone, int Part)> _points = [];

    public Body(string name)
    {
        (_name, _kind) = (name, Sheet.Kinds[name]()); var model = Bodies.Models[name](); if (Suit.Lesser.TryGetValue(model, out var less)) model = less.Mid;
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
                int limb = Upper.Contains(bone) ? 0 : Fore.Contains(bone) ? 1 : Hand.Contains(bone) ? 2 : -1; if (limb >= 0 && at.Y < 1.36f) _points.Add((at, bone, limb));
            }
        }
    }
    private static int Slot(Vector3 at) => (int)((MathF.Atan2(at.X, at.Z - Middle) / MathF.Tau + 1) * Around) % Around;

    private (float Deep, int Part, bool Blind) Look(ReadOnlySpan<Bone> bones)
    {
        var joints = new JointPose[Rig.Count]; Rig.Resolve(bones, default, 0, 1, joints); (float, int) worst = (0, 0); bool blind = false;
        // An elbow or a forearm right before the visor.
        var face = joints[Rig.Head].Position + Vector3.Transform(new(0, .06f, .09f), joints[Rig.Head].Rotation);
        foreach (int fore in (int[])[Rig.ForeL, Rig.ForeR]) for (int k = 0; k < 3; k++) blind |= Vector3.Distance(Vector3.Lerp(joints[fore].Position, joints[fore + 1].Position, .3f * k), face) < .24f;
        foreach (var (at, bone, part) in _points)
        {
            var p = joints[bone].Position + Vector3.Transform(at - Rig.At(bone), joints[bone].Rotation);
            foreach (var (trunk, from, to) in Trunk)
            {
                var q = Vector3.Transform(p - joints[trunk].Position, Quaternion.Conjugate(joints[trunk].Rotation)) + Rig.At(trunk); if (q.Y < from || q.Y > to) continue;
                float deep = _far[(int)((q.Y - Low) / Tall), Slot(q)] - new Vector2(q.X, q.Z - Middle).Length(); if (deep > worst.Item1) worst = (deep, part);
            }
        }
        return (worst.Item1, worst.Item2, blind);
    }

    public string Tell(bool all)
    {
        var told = new List<string>(); float most = 0; int inside = 0, ticks = 0;
        foreach (string act in (string[])["stand", "calm", "walk", "run", "sprint", "strafe", "back", "guard", "guardwalk", "turn", "reel", "crush", "broken", "fell", "death", "deathside", .. _kind.Moves.Keys, .. Gestures.All.Where(g => _name != "ilie" || g == Gestures.Watch || g == Gestures.Wake).Select(g => "story/" + g.Name)])
        {
            var level = new Level([new Floor()]); level.Reset(); var world = new World(level); bool easy = act is "calm" or "walk" or "run" or "sprint" || act.StartsWith("story/"); var self = world.Hero = new("hero", default, 0, _kind) { Ready = !easy };
            var ahead = new Vector3(0, 0, 900); var will = act switch
            {
                "walk" => new(new(0, 1), Pace.Walk), "run" => new(new(0, 1), Pace.Run), "sprint" => new(new(0, 1), Pace.Sprint), "strafe" => new(new(1, 0), Pace.Run, ahead), "back" => new(new(0, -1), Pace.Run, ahead),
                "guard" => new(Guard: true), "guardwalk" => new(new(.7f, .7f), Pace.Run, ahead, Guard: true), "turn" => new(Face: new Vector3(-20, 0, -20)), _ => default(Intent)
            };
            if (act != "turn") for (int i = 0; i < 40; i++) self.Step(world, will);
            var gesture = act.StartsWith("story/") ? Gestures.All.First(g => "story/" + g.Name == act) : null; int length = 90; if (_kind.Moves.TryGetValue(act, out var move)) { self.Start(move); length = move.Length + 20; } if (gesture != null) length = Math.Min(gesture.Move.Length, 330);
            if (act is "reel" or "crush" or "broken") self.Knock(world, act == "reel" ? Heft.Light : Heft.Heavy, -Vector3.UnitZ, Vector3.UnitX, act == "broken"); if (act == "fell") self.Knock(world, Heft.Fell, -Vector3.UnitZ, Vector3.UnitX); if (act.StartsWith("death")) self.Die(world, act == "death" ? -Vector3.UnitZ * 2 : new(2.4f, 0, -.4f));
            (float Deep, int Part, bool Blind) worst = default; int when = 0, spent = 0, blind = 0;
            for (int t = 0; t < length; t++) { if (gesture != null) self.Acting = gesture.At(_kind, t); self.Step(world, will); var now = Look(self.Bones); ticks++; if (now.Blind) blind++; if (now.Deep > .015f) { inside++; spent++; } if (now.Deep > worst.Deep) (worst, when) = (now, t); }
            string limb = worst.Deep <= 0 ? "nothing" : worst.Part == 0 ? "upper arm" : worst.Part == 1 ? "forearm" : "hand"; most = MathF.Max(most, worst.Deep);
            if (all || worst.Deep > .015f || blind > 0) told.Add($"  {act,-16} {worst.Deep * 100,5:0.0} cm at tick {when,3}, {limb,-9}, inside for {spent} of {length} ticks{(blind > 0 ? $", before his face for {blind}" : "")}");
        }
        return $"{_name}: at most {most * 100:0.0} cm, inside for {100f * inside / ticks:0}% of all ticks\n{string.Join('\n', told)}";
    }
}

/// <summary>Plain ground without an end.</summary>
sealed class Floor : Place { public override void Lay(Level level) => level.Box(-500, 500, -1, 0, -500, 500); public override void Draw(Scene scene, World world, in Sight sight) { } }
