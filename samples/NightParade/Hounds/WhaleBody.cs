using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

internal static partial class WhaleBody
{
    public const float Nose = -7.1f, Long = 14.4f;
    private static ShaderMaterial Paint(MaterialState state) => Assets.Load(typeof(WhaleBody).Assembly).Surface("hounds_whale").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), state);
    private static readonly Lazy<ShaderMaterial> Look = new(() => Paint(new() { Blend = MaterialBlend.Opaque })),
        // The rain on a back that is not there. It comes after the water, and ends where the water begins.
        Thin = new(() => Paint(new() { Blend = MaterialBlend.Mix, Cull = MaterialCull.Back, Order = 8 }));
    private static readonly Lazy<(Mesh Skin, Mesh Film, Mesh Bones, Mesh Eyes)> Near = new(() => Load("near")), Afar = new(() => Load("far"));
    private static (Mesh, Mesh, Mesh, Mesh) Load(string level)
    {
        var parts = Kept.Load("whale-" + level); Mesh Of(string name, ShaderMaterial look) { var m = parts.First(p => p.Name == name).Mesh; return new(m.Vertices, m.Indices) { Shading = look }; }
        return (Of("skin", Look.Value), Of("film", Thin.Value), Of("bones", Look.Value), Of("eyes", Look.Value));
    }
    private static Task? _coming;
    /// <summary>It is made beside the game. True when it is there.</summary>
    public static bool Ahead() { if (OperatingSystem.IsBrowser()) return true; _coming ??= Backstage.Run(() => { _ = Near.Value; _ = Afar.Value; }); if (Show.Stage != null) _coming.Wait(); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); return _coming.IsCompleted; }

    public static Batch Laid(Mesh mesh, Matrix4x4 at, string id) => new(mesh, [new(at, default)]) { Id = id, ShadowCascades = 0b0011, StaticTransforms = true };
    /// <inheritdoc cref="Gate"/>
    public static Mesh Raised(Func<float, float, float> land, float detail) => Dressed(Gate(land, detail));
    /// <inheritdoc cref="Vertebra"/>
    public static Mesh Drum(float r, float high, float detail) => Dressed(Vertebra(r, high, detail));
    private static Mesh Dressed(Mesh m) => new(m.Vertices, m.Indices) { Shading = Look.Value };


    // ---------------------------------------------------------------- the picture

    /// <summary>A small one needs its details only from close by.</summary>
    private static bool Close(Matrix4x4 at, Vector3 eye) => Vector3.Distance(at.Translation, eye) < 45 * at.GetDeterminant() + 11;
    /// <summary>One whale in the scene. Beat is how often the tail has gone up and down, bend how it arches its back, flesh from 0 (bones in the rain) to 1.</summary>
    public static void Draw(Scene scene, Vector3 eye, Matrix4x4 at, float beat, float force, float bend, float flesh, string id)
    {
        var (skin, _, bones, eyes) = Close(at, eye) ? Near.Value : Afar.Value; var own = new Vector4((beat - Floor(beat)) * Tau, force, bend, flesh);
        bool whole = flesh >= .995f; if (!whole) scene.Batches.Add(new(bones, [new(at, own)]) { Id = id + "-bones", ShadowCascades = 1 }); scene.Batches.Add(new(eyes, [new(at, own)]) { Id = id + "-eyes", Passes = RenderPass.Color });
        if (flesh > .01f) scene.Batches.Add(new(skin, [new(at, own)]) { Id = id + "-skin", ShadowCascades = 1 });
    }
    /// <summary>The rain on a back that is not there. It belongs into the scene after the water, which would hide it.</summary>
    public static void Rain(Scene scene, Vector3 eye, Matrix4x4 at, float beat, float force, float bend, float flesh, string id, float rain)
    {
        if (rain < .02f || flesh >= .995f) return; var own = new Vector4((beat - Floor(beat)) * Tau, force, bend, flesh); var film = (Close(at, eye) ? Near.Value : Afar.Value).Film;
        scene.Batches.Add(new(film, [new(at, own with { W = 2 + rain * (1 - flesh) })]) { Id = id + "-film", Passes = RenderPass.Transparent });
    }

    public static void Shows()
    {
        void Add(string name, float flesh, float turn, float size) => Show.Add(name, c => { if (!Ahead()) return; var at = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, 2 * size, 0); Draw(c.Scene, c.Eye, at, c.Time * .12f, .5f, 0, flesh, "whale"); Rain(c.Scene, c.Eye, at, c.Time * .12f, .5f, 0, flesh, "whale", 1); });
        Add("whale", 1, 1.2f, .3f); Add("whale-bones", 0, 1.2f, .3f); Add("whale-rain", 0, 1.2f, .3f); Add("whale-half", .45f, 1.2f, .3f); Add("whale-big", 1, 1.2f, 1);
    }
}
