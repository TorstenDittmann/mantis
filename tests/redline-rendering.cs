#!/usr/bin/env dotnet
// CPU audit of all Redline cars, every stage and camera, and the graphics controls.
// Usage: dotnet run -c Release tests/redline-rendering.cs
#:project ../samples/Redline/Game.csproj
#:include Support/Check.cs
#:property PublishAot=false
using System.Numerics;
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
    string[] cars = ["Lynx RS", "Kestrel GT", "Strada 400", "Vortex RX", "Atlas Raid"];
    var shots = new HashSet<int>();
    for (int stage = 0; stage < 4; stage++)
    for (int model = 0; model < cars.Length; model++)
    {
        game.Reset();
        for (int i = 0; i < model; i++) game.StepCommand(new(Pressed: Vault));
        // Resolve the menu direction before applying throttle. Old replays
        // combine left and throttle at the first tick to launch Copper Ridge.
        if (stage != 0) game.StepCommand(stage switch
        {
            1 => new(MoveX: 1),
            2 => new(Lean: 1),
            _ => new(MoveX: -1)
        });
        game.StepCommand(new(MoveY: 1, Pressed: Sprint | Reload));
        for (int i = 1; i < 260; i++) game.StepCommand(new(MoveY: 1));
        for (int camera = 0; camera < 7; camera++)
        {
            if (camera > 0) game.StepCommand(new(MoveY: 1, Pressed: Interact));
            var state = game.VehicleState;
            string name = cars[model];
            string label = $"{name}, stage {stage}, camera {camera}";
            Check.Equal(name, (string)state["car"]!);
            Check.Equal(stage, (int)state["stage"]!);
            Check.Equal(camera, (int)state["camera"]!);
            Check.That((float)state["speed"]! > 0, label);

            var scene = Draw();
            Check.That(shots.Add(scene.CameraShot), $"Shared temporal history for {label}");
            Check.That(scene.SunShadows is { Cascades: 3 } && scene.Temporal != null, label);
            CheckShadowFade(scene);
            Check.That(stage == 2 ? scene.Weather is { Rain: > 0, Wetness: > 0 } : scene.Weather == null, label);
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
            var rain = Rain(scene);
            Check.Equal(stage == 2 && camera == 5 ? 2 : 0, rain.Length);
            if (rain.Length > 0)
            {
                Check.That(!RenderGraph.ForScene(scene).Produces(FrameResource.RefractionColor), label);
                Check.That(rain.Sum(b => b.Instances.Length) <= 2450, label);
                foreach (var batch in rain) CheckCards(scene, batch);
                // The buffers are live. Snapshot opacity so car motion alone cannot pass this check.
                var opacity = rain.ToDictionary(b => b.Mesh, b => b.Instances.Select(i => i.Color.W).ToArray());
                for (int i = 0; i < 12; i++) game.StepCommand(new(MoveY: 1));
                var later = Rain(Draw());
                Check.Equal(2, later.Length);
                foreach (var batch in later)
                    Check.That(!opacity[batch.Mesh].SequenceEqual(batch.Instances.Select(i => i.Color.W)), label);
            }
        }
        game.StepCommand(new(Pressed: Interact));
        Check.Equal(0, (int)game.VehicleState["camera"]!);
    }
    Console.WriteLine($"Audited {shots.Count} High views at {Width}x{Height}, including {shots.Count / 7} cockpits with live mirrors.");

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
            if (tick == 340) CheckCards(scene, scene.Batches.Single(b => b.SoftDistance > 0));
            Check.That(tick switch
            {
                342 => Ultra(scene),
                344 => scene.SunShadows is { Cascades: 2 } && scene.AmbientOcclusion == null && scene.Bloom == null,
                346 => scene.SunShadows is { Cascades: 2 } && scene.AmbientOcclusion is { HalfResolution: true },
                _ => scene.SunShadows is { Cascades: 3 } && scene.AmbientOcclusion is { HalfResolution: true }
            }, tick);
            Check.Equal(tick is not (344 or 350), scene.MotionBlur != null);
            CheckShadowFade(scene);
        }
        Check.That(JsonNode.DeepEquals(control.State, game.State), tick);
    }
    for (int i = 0; i < 8; i++) game.StepCommand(new(MoveY: -1));
    var braking = Draw();
    CheckCards(braking, braking.Batches.Single(b => b.Passes == RenderPass.Transparent &&
        b.Mesh.Maps?.BaseColor?.Image is { Width: 1, Height: 1 }));

    // Return to selection with Ultra, blur off and reduced steering assist.
    game.StepCommand(new(Pressed: Inventory | Prone));
    game.StepCommand(new(Pressed: Use));
    Check.Equal(-1, (int)game.VehicleState["countdown"]!);
    Check.Equal(1, (int)game.VehicleState["assist"]!);
    Check.That(Ultra(Draw()));
    for (int i = 0; i < 340; i++) game.StepCommand(new(MoveY: 1));
    Check.Equal(5, (int)game.VehicleState["camera"]!);
    Check.That((float)game.VehicleState["speed"]! > 14 && Draw().MotionBlur == null);
    game.StepCommand(new(MoveY: 1, Pressed: Aim | Prone));
    Check.That(Draw().MotionBlur != null);
    Check.Equal(2, (int)game.VehicleState["assist"]!);
    game.StepCommand(new(Pressed: Prone));
    Check.Equal(0, (int)game.VehicleState["assist"]!);
    Console.WriteLine("Verified all presets, motion blur, steering assist, retained selections and 360 identical driving states.");
    // Switch to the cockpit after the standard rollover impact. A plain
    // lit transparent mesh here used to compile on the first fracture.
    game.Reset();
    var rollover = JsonNode.Parse(File.ReadAllText("samples/Redline/Replays/rollover-inputs.json"))!.AsArray();
    foreach (var row in rollover.Take(456))
    {
        var input = row!["input"]!;
        game.StepCommand(PlayerCommand.Parse(input));
    }
    game.StepCommand(new(Pressed: Crouch));
    var cracked = Draw();
    Check.That((int)game.VehicleState["damage"]! >= 19 && (int)game.VehicleState["camera"]! == 5);
    Check.That(cracked.Batches.Any(b => b.Passes == RenderPass.Transparent &&
        b.Mesh.Maps is { Alpha: AlphaMode.Blend, DoubleSided: false, BaseColor: null } &&
        b.Instances.Length is > 10 and <= 60), "Fractures share the mapped glass pipeline");
    game.Reset();
    Check.Equal("casual", (string)game.VehicleState["handling"]!);
    Draw();
    // A hit on the panel resolves to the command the keyboard would have sent.
    string? Hit(int x, int y) => game.PointerAction(x / 640f, y / 360f);
    Check.That(Hit(320, 180) == null);
    Check.That(Hit(73, 292) == null && Hit(183, 292) == "Right" &&
        Hit(294, 292) == "LeanRight" && Hit(405, 292) == "Left");
    Check.That(Hit(205, 22) == "Backward" && Hit(76, 216) == "Sprint");
    Check.That(Hit(183, 216) == "Interact" && Hit(552, 292) == "Forward");
    Check.That(Hit(290, 22) == "Pause" && Hit(367, 22) == "Fire");
    var beforeHover = game.State;
    game.PointerHover(205 / 640f, 22 / 360f);
    Draw();
    Check.That(JsonNode.DeepEquals(beforeHover, game.State));
    game.StepCommand(new(MoveY: -1));
    game.StepCommand(default);
    Check.Equal("garage", (string)game.VehicleState["menu"]!);
    // These bindings usually control graphics, assists and handling.
    // In the garage each must select exactly one car, in any order.
    PlayerButtons[] shortcuts = [Inventory, Aim, Prone, Sprint, Reload];
    var sizes = new HashSet<(float Length, float Height)>();
    Draw();
    foreach (int model in new[] { 4, 2, 3, 1, 0 })
    {
        Check.That(Hit(143, 22) == "Backward" && Hit(290, 22) == "Pause");
        Check.Equal(shortcuts[model].ToString(), Hit(75 + 120 * model, 292));
        game.StepCommand(new(Pressed: shortcuts[model]));
        Check.Equal(cars[model], (string)game.VehicleState["car"]!);
        Check.Equal("casual", (string)game.VehicleState["handling"]!);
        Check.Equal(0, (int)game.VehicleState["assist"]!);
        Check.Equal(-1, (int)game.VehicleState["countdown"]!);
        var garage = Draw();
        Check.That(garage.LocalLights.Length > 0 && garage.Weather == null);
        var audit = GeometryAudit.Inspect(garage, Width, Height);
        Check.That(!audit.Incomplete && audit.Errors == 0 && audit.Warnings == 0,
            $"{cars[model]} garage {string.Join(", ", audit.Issues.Select(i => i.Code))}");
        // Measure the vehicle layer only. A paint swap cannot change these dimensions.
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (var batch in garage.Batches.Where(b => b.Layers == 2))
        foreach (var instance in batch.Instances)
        foreach (var vertex in batch.Mesh.Vertices)
        {
            var point = Vector3.Transform(vertex.Position, instance.Model);
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }
        var size = max - min;
        Check.That(size.Z > 3 && size.Y > 1 && sizes.Add((MathF.Round(size.Z, 2), MathF.Round(size.Y, 2))),
            $"{cars[model]} missing or duplicate body dimensions {size}");
        Console.WriteLine($"{cars[model]} garage dimensions {size.Z:F2} x {size.X:F2} x {size.Y:F2} m.");
    }
    var angles = new HashSet<int>();
    for (int i = 0; i < 4; i++)
    {
        Check.That(angles.Add(Draw().CameraShot));
        game.StepCommand(new(Pressed: Interact));
    }
    game.StepCommand(new(MoveX: -1));
    Check.Equal(cars[^1], (string)game.VehicleState["car"]!);
    game.StepCommand(new(Pressed: Vault));
    Check.Equal(cars[0], (string)game.VehicleState["car"]!);
    game.StepCommand(new(MoveY: -1));
    game.StepCommand(default);
    Check.Equal("stage", (string)game.VehicleState["menu"]!);
    game.StepCommand(new(Pressed: Pause));
    Draw();
    Check.That(Hit(128, 88) == "Inventory" && Hit(128, 145) == "Prone");
    game.StepCommand(new(Pressed: Fire));
    Check.Equal("controls", (string)game.VehicleState["menu"]!);
    game.StepCommand(new(Pressed: Pause));
    Check.Equal("setup", (string)game.VehicleState["menu"]!);
    game.StepCommand(new(Pressed: Pause));
    game.StepCommand(new(Pressed: Reload));
    Draw();
    Check.Equal(0, (int)game.VehicleState["camera"]!);
    Check.Equal("Forward", Hit(552, 292));
    game.StepCommand(new(Pressed: Use));
    game.StepCommand(new(MoveY: 1));
    Draw();
    Check.That(Hit(552, 292) == null && Hit(542, 24) == "Pause");
    for (int i = 1; i < 72; i++) game.StepCommand(default);
    Check.Equal(0, (int)game.VehicleState["countdown"]!);
    Check.Equal(5, (int)game.VehicleState["camera"]!);
    for (int i = 0; i < 60; i++) game.StepCommand(new(MoveY: 1));
    Check.That((float)game.VehicleState["speed"]! > 9);
    Check.Equal("casual", (string)game.VehicleState["handling"]!);
    Check.That(GeometryAudit.Inspect(Draw(), Width, Height) is { Errors: 0, Warnings: 0 });
    game.StepCommand(new(Pressed: Pause));
    var paused = game.State;
    for (int i = 0; i < 90; i++) game.StepCommand(new(1, 1, Held: Jump));
    Check.That(JsonNode.DeepEquals(paused, game.State));
    game.StepCommand(new(Pressed: Vault));
    Check.That((bool)game.VehicleState["compactHud"]!);
    game.StepCommand(new(Pressed: Pause));
    game.StepCommand(new(MoveY: 1));
    Check.Equal(61, (int)game.VehicleState["timeTicks"]!);
    game.StepCommand(new(Pressed: Pause));
    game.StepCommand(new(Pressed: Reload));
    Check.Equal(71, (int)game.VehicleState["countdown"]!);
    Check.Equal(0, (int)game.VehicleState["recoveries"]!);
    Check.Equal(5, (int)game.VehicleState["camera"]!);
    Check.That((bool)game.VehicleState["compactHud"]!);
    Console.WriteLine("Verified pointer targets, hover, controls, pause, resume and retry.");
    game.StepCommand(new(Pressed: Sprint));
    Check.Equal("casual", (string)game.VehicleState["handling"]!);
    game.StepCommand(new(Pressed: Use));
    game.StepCommand(new(Pressed: Sprint));
    Check.Equal("simulation", (string)game.VehicleState["handling"]!);
    game.StepCommand(new(Pressed: Use));
    Check.Equal("simulation", (string)game.VehicleState["handling"]!);
    return Task.CompletedTask;
});

static bool Ultra(Scene scene) => scene.SunShadows is { Cascades: 4 } &&
    scene.AmbientOcclusion is { HalfResolution: false } && scene.Reflections != null;

static void CheckShadowFade(Scene scene)
{
    var settings = scene.SunShadows!;
    var light = scene.Lighting!.Value;
    static Vector3 Xyz(Vector4 v) => new(v.X, v.Y, v.Z);
    Span<ShadowCascade> slices = stackalloc ShadowCascade[SunShadows.MaxCascades];
    int n = SunCascades.Fit(scene.ViewProjection, Xyz(light.EyeTime), Xyz(light.SunExposure), settings, slices);
    // The shader measures the last transition between split ends, excluding overlap.
    float fade = (slices[n - 1].Far - slices[n - 2].Far) * settings.Transition;
    Check.That(fade >= (n == 2 ? 24 : 30), $"Only {fade:F1} m of sun fade");
    if (n == 3)
    {
        Check.That(slices[1].Near >= 10.8f, "Close car must stay in the first shadow tile");
        Check.That(slices[2].Far - fade >= 78, "High must keep full shade through the old cutoff");
    }
}

static Batch[] Rain(Scene scene) => [.. scene.Batches.Where(b => b.Passes == RenderPass.Transparent &&
    b.Mesh.Maps is { Normal: not null, Emissive: not null })];

// A single-sided card must also face the eye. A winding regression makes the
// effect invisible even though the material, instance and triangle counts pass.
static void CheckCards(Scene scene, Batch batch)
{
    Check.That(batch.Passes == RenderPass.Transparent && batch.InstanceRevision > 0);
    // The rounded dust silhouette skips the corners of its transparent atlas.
    int vertices = batch.SoftDistance > 0 ? 16 : 4;
    Check.Equal(vertices, batch.Mesh.Vertices.Length);
    Check.Equal((vertices - 2) * 3, batch.Mesh.IndexCount);
    Check.That(batch.Mesh.Maps is { Alpha: AlphaMode.Blend, BaseColor: not null, DoubleSided: false, Transmits: false });
    var eye = scene.Lighting!.Value.EyeTime;
    Check.That(batch.Instances.Any(i =>
    {
        var p = i.Model.Translation;
        var clip = Vector4.Transform(new Vector4(p, 1), scene.ViewProjection);
        if (i.Color.W <= .05f || clip.Z < 0 || clip.Z > clip.W || MathF.Max(MathF.Abs(clip.X), MathF.Abs(clip.Y)) > clip.W) return false;
        Vector3 Point(int k) => Vector3.Transform(batch.Mesh.Vertices[batch.Mesh.Indices[k]].Position, i.Model);
        for (int k = 0; k < batch.Mesh.IndexCount; k += 3)
        {
            var normal = Vector3.Cross(Point(k + 1) - Point(k), Point(k + 2) - Point(k));
            if (Vector3.Dot(normal, new Vector3(eye.X, eye.Y, eye.Z) - p) <= 0) return false;
        }
        return true;
    }), "Visible front-facing card");
}
