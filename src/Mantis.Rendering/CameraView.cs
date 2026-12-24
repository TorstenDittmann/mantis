using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A color image drawn on the GPU by a <see cref="CameraView"/>. Show it through a
/// <see cref="TextureMap"/> of <see cref="Image"/>, normally the base color or emissive slot, or on the screen with
/// <see cref="Hud.Image(HudRect, RenderTexture, HudRect?, Vector4?)"/>.
/// A new texture is black. It keeps its last image on frames where no view draws it.
/// </summary>
public sealed class RenderTexture
{
    public const int MaxSize = 2048;

    public RenderTexture(int width, int height)
    {
        if (width is < 1 or > MaxSize || height is < 1 or > MaxSize)
            throw new ArgumentOutOfRangeException(nameof(width), $"Expected a size from 1 to {MaxSize} pixels.");
        Width = width;
        Height = height;
        var pixels = new byte[width * height * 4];
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        Image = new Atlas(width, height, pixels) { Feed = this };
    }

    public int Width { get; }
    public int Height { get; }
    public float Aspect => (float)Width / Height;

    /// <summary>
    /// Material image for this texture. Hosts sample the GPU copy. CPU tools see opaque black.
    /// The image holds display colors, so sample it in an sRGB slot such as BaseColor or Emissive.
    /// </summary>
    public Atlas Image { get; }

    // UiTexture.FromView.
    internal UiTexture? Interface;
}

/// <summary>
/// Full-screen camera effects. They apply after exposure and tint, in display space.
/// PixelSize groups the image into square blocks of that many pixels. Zero and one disable it.
/// Scanlines darkens every other row of blocks by the given amount. Vignette darkens the corners.
/// </summary>
public readonly record struct Lens(int PixelSize = 1, float Scanlines = 0, float Vignette = 0)
{
    public const int MaxPixelSize = 64;
    public const int MaxRows = 4320;

    /// <summary>
    /// Number of block rows across the output height, such as 360. It overrides PixelSize, so
    /// leave PixelSize at zero or one. Blocks are output height / Rows pixels and need not be a
    /// whole number of pixels. Zero uses PixelSize.
    /// </summary>
    public int Rows { get; init; }

    /// <summary>Optional project screen function. It runs on every output pixel after the built-in effects.</summary>
    public ScreenEffect? Screen { get; init; }

    /// <summary>Seconds passed to the screen function as <c>i.time</c>, for grain or flicker.</summary>
    public float Time { get; init; }

    /// <summary>Block size, or a negative row count, then the scanline and vignette amounts.</summary>
    public Vector4 Uniforms => new(Rows > 0 ? -Rows : Math.Max(1, PixelSize), Scanlines, Vignette, 0);

    /// <summary>Pixels per block on an output of the given height, as the hosts compute it.</summary>
    public float BlockSize(int height) => Rows > 0 ? Math.Max(1f, (float)height / Rows) : Math.Max(1, PixelSize);

    internal void Validate()
    {
        if (PixelSize is < 0 or > MaxPixelSize)
            throw new ArgumentOutOfRangeException(nameof(PixelSize), $"Expected a pixel size from 0 to {MaxPixelSize}.");
        if (Rows is < 0 or > MaxRows)
            throw new ArgumentOutOfRangeException(nameof(Rows), $"Expected a row count from 0 to {MaxRows}.");
        if (Rows > 0 && PixelSize > 1)
            throw new ArgumentException("Set either PixelSize or Rows on a lens, not both.");
        if (Scanlines is not (>= 0 and <= 1) || Vignette is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Scanlines), "Expected scanline and vignette amounts in [0, 1].");
        if (!float.IsFinite(Time))
            throw new ArgumentOutOfRangeException(nameof(Time), "Expected a finite lens time.");
    }
}

/// <summary>
/// A secondary camera. It draws the scene's world into <paramref name="Target"/> before the main
/// camera, with the scene's lighting, shadows and batches. HUD overlays are not drawn. A draw whose
/// maps sample the view's own target is skipped in that view. Eye is the camera position for
/// specular light and haze.
/// </summary>
public sealed record CameraView(RenderTexture Target, Matrix4x4 ViewProjection, Vector3 Eye)
{
    public const int Limit = 8;

    /// <summary>Background for this view. Null uses the scene's clear color.</summary>
    public Vector4? ClearColor { get; init; }
    /// <summary>RGB multiplier in [0, 1]. The scene's PostTint does not apply to views.</summary>
    public Vector3? Tint { get; init; }
    /// <summary>Optional effect such as a pixelated or scanlined lens, or a project screen function.</summary>
    public Lens? Lens { get; init; }

    /// <summary>Point a perspective camera with the target's aspect ratio.</summary>
    public static CameraView Look(RenderTexture target, CameraPose pose, float near = .05f, float far = 500)
    {
        ArgumentNullException.ThrowIfNull(target);
        return new(target, pose.ViewProjection(target.Aspect, near, far), pose.Eye);
    }

    /// <summary>The scene's lighting with this view's eye. Hosts use it for the view's draws.</summary>
    public Lighting LightingFor(Lighting lighting) =>
        lighting with { EyeTime = new Vector4(Eye, lighting.EyeTime.W) };

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Target);
        if (!Finite(ViewProjection) || !float.IsFinite(Eye.X) || !float.IsFinite(Eye.Y) || !float.IsFinite(Eye.Z))
            throw new ArgumentException("A camera view needs a finite camera and eye.");
        if (ClearColor is { } clear && !(float.IsFinite(clear.X) && float.IsFinite(clear.Y)
                && float.IsFinite(clear.Z) && float.IsFinite(clear.W)))
            throw new ArgumentException("A camera view needs a finite clear color.");
        if (Tint is { } tint && !(tint.X is >= 0 and <= 1 && tint.Y is >= 0 and <= 1 && tint.Z is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Tint), "Expected finite RGB values in [0, 1].");
        Lens?.Validate();
        if (Lens?.Screen is { } screen && screen.Samples(Target))
            throw new ArgumentException("The screen effect of a camera view cannot sample the view's own texture.");
    }

    private static bool Finite(in Matrix4x4 m) =>
        float.IsFinite(m.M11 + m.M12 + m.M13 + m.M14 + m.M21 + m.M22 + m.M23 + m.M24
            + m.M31 + m.M32 + m.M33 + m.M34 + m.M41 + m.M42 + m.M43 + m.M44);
}
