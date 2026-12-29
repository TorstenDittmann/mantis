#!/usr/bin/env dotnet
// Time the rules and check the camera and swing without a display.
// Usage: dotnet run -c Release samples/Deepglow/Art/rules.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=look
using System.Diagnostics;
using System.Numerics;
using Mantis.Game;
using MantisProject;

var clock = Stopwatch.StartNew();
int n = Cave.Sprouts.Length;
Console.WriteLine($"{n} crystals {Cave.Caps.Length} mushrooms {clock.ElapsedMilliseconds} ms");
clock.Restart();
var game = new ProjectGame();
game.Reset();
Console.WriteLine($"reset {clock.ElapsedMilliseconds} ms");
double worst = 0, sum = 0;
int loaded = 0;
for (int i = 0; i < 900; i++)
{
    long at = Stopwatch.GetTimestamp();
    game.StepCommand(default);
    double ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds;
    (worst, sum) = (Math.Max(worst, ms), sum + ms);
    if (!game.StillLoading && loaded == 0) Console.WriteLine($"loaded at {loaded = game.Tick}");
    if (game.Tick == 290 && game.Draw(true, 9f / 16, 0, 1).Batches.Any(b => b.Id == "pick"))
        throw new InvalidOperationException("The stowed pick was visible during the lift ride.");
    if (i % 100 == 99) { Console.WriteLine($"{game.Tick} worst {worst:F1} mean {sum / 100:F2} ms {game.State.ToJsonString()}"); worst = sum = 0; }
}
foreach (var s in Cave.Sprouts) Console.Write($"{s.Hue}:{s.At.X:F0},{s.At.Y:F0},{s.At.Z:F0}/{s.Size:F1} ");
Console.WriteLine();
var g = game.Ground;
foreach (var h in Cave.Hearts) Console.WriteLine($"heart {h} open {Cave.Shape.Distance(h):F2}");

// Across the heading seam the cave must stay in front and the pick must not
// jerk to the opposite side. Inspect interpolated draws without advancing time.
game.StepCommand(new(LookX: Math.PI - .01, AbsoluteLook: true));
float lag = game.Lag(1).X;
game.StepCommand(new(LookX: -Math.PI + .01, AbsoluteLook: true));
if (MathF.Abs(game.Lag(1).X - (lag * .84f + .007f)) > .0001f)
    throw new InvalidOperationException("The grip took the long turn.");
foreach (float aspect in new[] { 1f, 4f / 3, 16f / 9 })
{
    var scene = game.Draw(true, aspect, 0, .5f);
    if (!(scene.ViewProjection.M34 > .99f)) throw new InvalidOperationException("Lost the heading while crossing pi.");
    if (scene.Batches.Count(b => b.Id == "hands" && b.FirstPerson) != 2 ||
        !scene.Batches.Any(b => b.Id == "pick" && b.FirstPerson) ||
        !scene.Batches.Any(b => b.Id == "sleeves" && b.FirstPerson && b.Instances.Length == 2))
        throw new InvalidOperationException("The grip must share the pick's depth range.");
}

// Follow the hands in the actual pick's coordinate system, including on
// interpolated frames. One hand anchors the haft, the other slides down.
var carry = game.Draw(true, 16f / 9, 0, 1);
var points = carry.Batches.Where(b => b.Id == "pick").SelectMany(b => b.Mesh.Vertices).Select(v => v.Position).ToArray();
var tip = points.MaxBy(p => p.X);
float butt = points.Min(p => p.Y);
var fixedGrip = Vector3.Zero;
float[] folded = [1, 1, 1, 1];
for (int tick = 0; tick < ProjectGame.SwingTicks; tick++)
{
    game.StepCommand(new(Held: PlayerButtons.Fire));
    if (game.Swing != tick) throw new InvalidOperationException("Expected a single uninterrupted swing.");
    foreach (float aspect in new[] { 9f / 16, 16f / 9 })
    foreach (float blend in new[] { .5f, 1f })
    {
        var frame = game.Draw(true, aspect, 0, blend);
        var pick = frame.Batches.First(b => b.Id == "pick").Instances[0].Model;
        if (!Matrix4x4.Invert(pick, out var inverse)) throw new InvalidOperationException("Missing pick transform.");
        var hands = frame.Batches.Where(b => b.Id == "hands").Select(b => b.Instances[0].Model).ToArray();
        var sleeves = frame.Batches.Single(b => b.Id == "sleeves").Instances;
        var arms = frame.Batches.Where(b => b.Id == "canvas" && b.FirstPerson).ToArray();
        var upper = hands[0] * inverse;
        var lower = hands[1] * inverse;
        float span = upper.Translation.Y - lower.Translation.Y;
        float heel = lower.Translation.Y - butt;
        var across = Vector3.TransformNormal(Vector3.UnitX, lower);
        if (tick == 0) fixedGrip = across;
        if (heel is < .07f or > .10f || Vector3.Distance(across, fixedGrip) > .001f)
            throw new InvalidOperationException("The handle slipped in the lower fist.");
        bool impact = tick == ProjectGame.BlowAt && blend == 1;
        if (span < .10f || tick == 0 && span < .40f || impact && span > .14f)
            throw new InvalidOperationException($"Unexpected hand spacing {span} at tick {tick}.");
        for (int i = 0; i < hands.Length; i++)
        {
            var centre = Vector4.Transform(new Vector4(hands[i].Translation, 1), frame.ViewProjection);
            if (centre.W <= 0 || MathF.Abs(centre.X) > .85f * centre.W || MathF.Abs(centre.Y) > centre.W)
                throw new InvalidOperationException($"Grip {i} went out of frame at tick {tick}.");
            var grip = Vector3.Transform(hands[i].Translation, inverse);
            if (new Vector2(grip.X, grip.Z).Length() > .01f)
                throw new InvalidOperationException($"Grip {i} left the shaft at tick {tick}.");
            var offset = Glove.Wrist with { X = (i == 0 ? 1 : -1) * Glove.Wrist.X };
            var wrist = Vector3.Transform(offset, hands[i]);
            var forearm = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, sleeves[i].Model));
            var palm = Vector3.Normalize(wrist - hands[i].Translation);
            if (Vector3.Distance(wrist, sleeves[i].Model.Translation) > .001f || Vector3.Dot(palm, forearm) < .80f)
                throw new InvalidOperationException($"Wrist {i} bends away from the sleeve at {tick} / {blend} ({Vector3.Dot(palm, forearm)}).");

            // The last ring of cloth surrounds the shoulder. In cuff space
            // the elbow is on +Y, so its angle opens as upperArm.Y rises.
            var shoulder = Vector3.Zero;
            foreach (var v in arms[i].Mesh.Vertices.AsSpan(^Glove.Around))
                shoulder += v.Position / Glove.Around;
            var upperArm = shoulder - Glove.Forearm * Vector3.UnitY;
            if (arms[i].Instances[0].Model != sleeves[i].Model || MathF.Abs(upperArm.Length() - Glove.UpperArm) > .001f)
                throw new InvalidOperationException($"Sleeve {i} stretched or separated at tick {tick}.");
            int arm = i + (aspect < 1 ? 2 : 0);
            if (tick < ProjectGame.BlowAt) folded[arm] = MathF.Min(folded[arm], upperArm.Y);
            if (impact && upperArm.Y - folded[arm] < .08f)
                throw new InvalidOperationException($"Elbow {i} stayed rigid through the strike.");
        }
        if (impact)
        {
            var p = Vector4.Transform(new Vector4(tip, 1), pick * frame.ViewProjection);
            if (p.W <= 0 || new Vector2(p.X, p.Y).Length() > .0015f * p.W)
                throw new InvalidOperationException("The point of the pick missed the reticle.");
        }
    }
}
Console.WriteLine("Camera, grip and strike checks passed.");
