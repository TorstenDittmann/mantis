#!/usr/bin/env dotnet
// After the usual asset preparation, run dotnet run -c Release samples/Madness/Art/grip.cs
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

// The cave has a larger ice face and a different approach from the practice ground.
Check("gym:chip");
Check("cave:ice");

static void Check(string stage)
{
    var world = new World();
    var journey = new Journey(world);
    journey.Reset(stage);
    for (int t = 0; t < 4800 && world.Role is not Chip; t++)
    {
        world.Cues.Clear();
        journey.Tick(journey.Guide());
    }
    // Measure the steel in the submitted picture, including the last blow when
    // the camera starts to pull back. The game removes a layer at release.
    int check = -1, strikes = 0;
    float worst = 0, sum = 0;
    bool last = false;
    Vector3 target = default;
    for (int tick = 1; tick <= 900 && world.Role is Chip chip; tick++)
    {
        world.Cues.Clear();
        var before = (int[,])chip.Ice.Clone();
        journey.Tick(journey.Guide());
        foreach (var cue in world.Cues.Where(c => c.Name == "chip" && c.What != "miss"))
        {
            var (r, c) = chip.Aim(world);
            if (r < 0 || chip.Cell(r, c) != cue.At) throw new InvalidOperationException("Lost the struck ice block.");
            target = cue.At + cue.Direction * (.07f * before[r, c]);
            check = tick + 6;
        }
        if (tick != check) continue;
        var eyes = chip.Eyes(world);
        var sight = new Sight(eyes.Eye, Vector3.Normalize(eyes.Target - eyes.Eye), tick, 1, [], eyes.Roll);
        var scene = new Scene();
        chip.Draw(scene, world, sight);
        // Both versions draw the ice along local Z. Its front face must
        // still be there on the impact frame, even for a cleared block.
        bool present = scene.Batches.Any(b => b.Id is "work" or "ice-lump" &&
            Vector3.Distance(target, Vector3.Transform(new(0, 0, .5f), b.Instances[0].Model)) < .001f);
        if (!present) throw new InvalidOperationException($"At tick {tick} the ice disappeared before contact.");
        var model = scene.Batches.First(b => b.Id == "ice-axe").Instances[0].Model;
        float offset = Vector3.Distance(target, Vector3.Transform(IceAxe.Point, model));
        if (!(offset < .010f)) throw new InvalidOperationException($"At tick {tick} the point missed by {offset * 1000:F1} mm.");
        worst = MathF.Max(worst, offset);
        sum += offset;
        strikes++;
        last = chip.Share >= 1;
    }
    if (!last) throw new InvalidOperationException("Did not see the last blow land.");
    Console.WriteLine($"{stage}  {strikes} strikes, mean error {sum * 1000 / strikes:F2} mm, worst {worst * 1000:F2} mm.");
}
