#!/usr/bin/env dotnet
// CPU audit of both Redline cars, every stage and camera, and the graphics controls.
// Usage: dotnet run -c Release tests/redline-rendering.cs
#:project ../samples/Redline/Game.csproj
#:include Support/Check.cs
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;
using static Mantis.Game.PlayerButtons;

const int Width = 1920, Height = 1080;
return await Check.Run(() =>
{
    var game = new ProjectGame { Output = new(Width, Height) };
    Scene Draw(float blend = 1) => game.DrawFrame(true, (float)Width / Height, 0, blend);
    int count = 0;
    for (int stage = 0; stage < 3; stage++)
    foreach (bool coupe in new[] { false, true })
    {
        game.Reset();
        game.StepCommand(new(MoveX: stage == 2 ? -1 : stage, MoveY: 1, Pressed: coupe ? Vault : None));
        while (game.Tick < 260) game.StepCommand(new(MoveY: 1));
        for (int camera = 0; camera < 7; camera++)
        {
            if (camera > 0) game.StepCommand(new(MoveY: 1, Pressed: Interact));
            var state = game.VehicleState;
            string name = coupe ? "Kestrel GT" : "Lynx RS";
            string label = $"{name}, stage {stage}, camera {camera}";
            Check.Equal(name, (string)state["car"]!);
            Check.Equal(stage, (int)state["stage"]!);
            Check.Equal(camera, (int)state["camera"]!);
            Check.That((float)state["speed"]! > 0, label);

            var scene = Draw();
            Check.That(scene.SunShadows is { Cascades: 3 } && scene.Temporal != null, label);
            Check.That(stage switch
            {
                1 => scene.Weather is { Snow: > 0 },
                2 => scene.Weather is { Rain: > 0, Wetness: > 0 },
                _ => scene.Weather == null
            }, label);
            Check.Equal(camera == 5 ? 1 : 0, scene.Views.Count);
            if (camera == 5)
            {
                var mirror = scene.Views.Single();
                Check.That(mirror.ViewProjection != scene.ViewProjection && mirror.ViewProjection != default, label);
                // The centre and nearside panes share one rear camera.
                Check.That(scene.Batches.Count(b => b.Mesh.Maps?.Emissive?.Image == mirror.Target.Image) >= 2, label);
            }
            var audit = GeometryAudit.Inspect(scene, Width, Height);
            Check.That(!audit.Incomplete && audit.Errors == 0 && audit.Warnings == 0 && audit.FullyVisibleTriangles > 0,
                $"{label} {string.Join(", ", audit.Issues.Select(i => i.Code))}");
            Check.That(JsonNode.DeepEquals(state, game.VehicleState), label);
            count++;
        }
        game.StepCommand(new(Pressed: Interact));
        Check.Equal(0, (int)game.VehicleState["camera"]!);
    }
    Console.WriteLine($"Audited {count} High views at {Width}x{Height}, including six cockpits with live mirrors.");

    // Replay identical driving commands with and without changing quality.
    // Deliberately leave the comparison game undrawn throughout the run.
    game.Reset();
    var control = new ProjectGame();
    control.Reset();
    var tape = game.CommandReplay.Inputs;
    int next = 0;
    for (int tick = 1; tick <= 360; tick++)
    {
        PlayerCommand input = tape[next].Tick == tick ? tape[next++].Input : default;
        var button = tick switch { 342 or 344 or 346 or 348 => Inventory, 350 => Aim, _ => None };
        control.StepCommand(input);
        game.StepCommand(input with { Pressed = input.Pressed | button });
        if (tick % 15 == 0) Draw(.5f);
        if (tick is 340 or 342 or 344 or 346 or 348 or 350)
        {
            var scene = Draw();
            Check.That((float)game.VehicleState["speed"]! > 14, tick);
            Check.That(tick switch
            {
                342 => Ultra(scene),
                344 => scene.SunShadows is { Cascades: 2 } && scene.AmbientOcclusion == null && scene.Bloom == null,
                346 => scene.SunShadows is { Cascades: 2 } && scene.AmbientOcclusion is { HalfResolution: true },
                _ => scene.SunShadows is { Cascades: 3 } && scene.AmbientOcclusion is { HalfResolution: true }
            }, tick);
            Check.Equal(tick is not (344 or 350), scene.MotionBlur != null);
        }
        Check.That(JsonNode.DeepEquals(control.State, game.State), tick);
    }
    // Return to selection with Ultra, blur off and reduced steering assist.
    game.StepCommand(new(Pressed: Inventory | Prone));
    game.StepCommand(new(Pressed: Use));
    Check.Equal(-1, (int)game.VehicleState["countdown"]!);
    Check.Equal(1, (int)game.VehicleState["assist"]!);
    Check.That(Ultra(Draw()));
    for (int i = 0; i < 340; i++) game.StepCommand(new(MoveY: 1));
    Check.That((float)game.VehicleState["speed"]! > 14 && Draw().MotionBlur == null);
    game.StepCommand(new(MoveY: 1, Pressed: Aim | Prone));
    Check.That(Draw().MotionBlur != null);
    Check.Equal(2, (int)game.VehicleState["assist"]!);
    game.StepCommand(new(Pressed: Prone));
    Check.Equal(0, (int)game.VehicleState["assist"]!);
    Console.WriteLine("Verified all presets, motion blur, steering assist, retained selections and 360 identical driving states.");
    return Task.CompletedTask;
});

static bool Ultra(Scene scene) => scene.SunShadows is { Cascades: 4 } &&
    scene.AmbientOcclusion is { HalfResolution: false } && scene.Reflections != null;
