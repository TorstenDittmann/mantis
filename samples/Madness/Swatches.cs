using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// One piece of every kind of surface that the looks of a chapter hold. A last look shows all of them under everything that light, water and clouds do anywhere in the
/// chapter. That needs the richest shader of each, and it draws all the plainer pictures as well. So what one beat shows in the snow is also there for a beat at the water.
/// </summary>
internal sealed class Swatches
{
    private readonly Dictionary<(object?, MaterialState, Surface, RenderPass, int), Batch> _all = []; private ScreenReflections? _mirror; private LocalLight? _lamp; private CloudLayer? _clouds; private Atmosphere? _air; private SmokeShadows? _smoke;
    public int Count => _all.Count;
    /// <summary>This look is for the shaders only: also draw who sits beside or stands behind the player, because he will turn his head later.</summary>
    public static bool Whole { get; set; }

    public void Take(Scene scene)
    {
        _mirror ??= scene.Reflections; _smoke ??= scene.SmokeShadows; if (scene.LocalLights.Length > 0) _lamp ??= scene.LocalLights[0]; if (scene.Atmosphere is { Clouds: { } clouds } air) (_air, _clouds) = (air, clouds);
        foreach (var batch in scene.Batches)
        {
            if (batch.Instances.Length == 0) continue; var mesh = batch.Mesh; var stuff = mesh.Material;
            int kind = (mesh.Skin != null ? 1 : 0) | (mesh.Uv1 != null ? 2 : 0) | (mesh.Maps != null ? 4 : 0) | (mesh.Impostor != null ? 8 : 0) | (stuff?.Hair != null ? 16 : 0) | (stuff is { } m && m.Scatter != default ? 32 : 0) | (batch.SoftDistance > 0 ? 64 : 0) | (batch.Data != null ? 128 : 0) | (batch.FirstPerson ? 256 : 0) | (batch.ReceiveSunShadow ? 512 : 0) | (stuff == null ? 1024 : 0);
            // The towns and the rocks of the pass stay whole, because nobody may change the pieces of a ResidentScene, or draw one twice.
            _all.TryAdd((mesh.Shading?.Shader, mesh.Shading?.State ?? default, mesh.Surface, batch.Passes, kind), batch.StaticTransforms ? batch : batch with { Instances = [batch.Instances[0]], Data = batch.Data is { Length: > 0 } data ? [data[0]] : batch.Data });
        }
    }

    /// <summary>The richest look of all. It has a lamp in every chapter, because the torch can be lit anywhere.</summary>
    public Scene Put(Scene scene)
    {
        scene.Reflections ??= _mirror; scene.SmokeShadows ??= _smoke; if (scene.LocalLights.Length == 0) { var eye = scene.Lighting is { } at ? new Vector3(at.EyeTime.X, at.EyeTime.Y, at.EyeTime.Z) : default; scene.LocalLights = [_lamp ?? LocalLight.Spot(eye, Vector3.One, 30, -Vector3.UnitY, .1f, .6f, shadows: true)]; } if (_clouds != null) scene.Atmosphere = scene.Atmosphere is { } air ? air with { Clouds = air.Clouds ?? _clouds } : _air;
        var there = scene.Batches.Select(b => b.Instances).ToHashSet(); scene.Batches.AddRange(_all.Values.Where(b => !there.Contains(b.Instances))); return scene;
    }
}
