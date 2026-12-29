#!/usr/bin/env dotnet
// Refresh the four location covers and five cars from the actual scenes, without overlays.
// dotnet run -c Release tools/redline-tiles.cs
#:project ../samples/Redline/Game.csproj
#:project ../src/Mantis.Graphics/Mantis.Graphics.csproj
#:property PublishAot=false
using System.Numerics;
using System.IO.Compression;
using Mantis.Game;
using Mantis.Graphics;
using Mantis.Rendering;
using MantisProject;
using static Mantis.Game.PlayerButtons;
using static System.Numerics.Matrix4x4;

const int width = 384, height = 168;
const float aspect = (float)width / height;
var game = new ProjectGame { Output = new(width, height) };
using var gpu = new GpuHost(width, height);
using var images = new MemoryStream();
string output = "samples/Redline/Assets/programme.bin";
string png = Path.Combine(Path.GetTempPath(), $"redline-{Guid.NewGuid():N}.png");
try
{
    for (int i = 0; i < 9; i++)
    {
        game.Reset();
        bool vehicle = i >= 4;
        if (vehicle)
        {
            game.StepCommand(new(MoveY: -1));
            for (int v = 4; v < i; v++) game.StepCommand(new(Pressed: Vault));
        }
        else
        {
            // The three Mount Hood routes share the South Traverse cover.
            if (i == 3) game.StepCommand(new(Pressed: Jump));
            game.StepCommand(new(MoveX: i == 2 ? -1 : i == 1 ? 1 : 0, MoveY: 1, Pressed: Reload));
            for (int j = 0; j < 3; j++) game.StepCommand(new(Pressed: Interact));
            while (game.Tick < (i == 3 ? 104 : 210)) game.StepCommand(new(MoveY: 1));
        }
        Scene scene = game.DrawFrame(true, aspect, 0, 1);
        scene.Batches.RemoveAll(b => b.Passes == RenderPass.Overlay || (!vehicle && b.Layers == 2));
        scene.Temporal = null;
        scene.MotionBlur = null;
        scene.DepthOfField = null;
        if (vehicle)
        {
            var eye = new Vector3(7.7f, 1.15f, -3.9f);
            scene.ViewProjection = CreateLookAt(eye, new(0, .8f, 0), Vector3.UnitY)
                * CreatePerspectiveFieldOfView(.27f, aspect, .035f, 80);
            scene.Lighting = scene.Lighting!.Value with { EyeTime = new(eye, 0) };
        }
        gpu.Draw(scene, png);
        // The native PNG writer emits one unfiltered RGBA8 IDAT after IHDR.
        using var input = File.OpenRead(png);
        input.Position = 41;
        using var z = new ZLibStream(input, CompressionMode.Decompress);
        byte[] line = new byte[width * 4];
        for (int y = 0; y < height; y++)
        {
            if (z.ReadByte() != 0) throw new InvalidDataException("Unexpected PNG row filter.");
            z.ReadExactly(line);
            images.Write(line);
        }
        int stage = (int)game.VehicleState["stage"]!;
        if (!vehicle && i != stage) throw new InvalidOperationException($"Wrong stage {stage} for tile {i}.");
        Console.WriteLine($"Tile {i} from {game.VehicleState["car"]}, stage {stage}.");
    }
    using var file = File.Create(output);
    using var compressed = new ZLibStream(file, CompressionLevel.SmallestSize);
    images.WriteTo(compressed);
}
finally { File.Delete(png); }
