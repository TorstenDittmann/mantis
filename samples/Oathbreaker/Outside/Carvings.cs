using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The words on a gravestone, on the well and on the grave that is still open. <see cref="Script.Writings"/> tells what they mean, and Art/outside/carving.glsl lays them on the stones.</summary>
internal sealed class Carvings
{
    private const int Wide = 1024, Tall = 640; private const float Sight = 45;
    // What a word needs: its place in the picture in texels, the middle of it in the world, the way out of the stone, its height in metres and the depth of its box.
    private readonly record struct Words(int X, int Y, int Width, int Height, Vector3 At, Vector3 Out, float High, float Deep);
    private readonly Batch _all;

    public Carvings()
    {
        Words[] all = [new(0, 0, 512, 384, Ward.Headstone, Vector3.Normalize(new(-.04f, .07f, -1)), .36f, .07f), new(0, 384, Wide, 128, Well + new Vector3(0, .54f, 1.02f), Vector3.UnitZ, .135f, .15f), new(0, 512, Wide, 100, Ward.OpenGrave + new Vector3(-.035f, .165f, -1.15f), Vector3.Normalize(new(-.03f, 0, -1)), .094f, .05f)];
        _all = new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = StoneLook.Words }, [.. all.Select(Place)]) { Passes = RenderPass.Transparent, Data = [.. all.Select(w => new Vector4(w.At, w.Deep))], Bounds = new(new(-24, -1, -8), new(-8, 3, 26)) };
    }

    private static Instance Place(Words w)
    {
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, w.Out)); var up = Vector3.Cross(w.Out, right); float across = w.High * w.Width / w.Height, deep = w.Deep * 2;
        return new(new(right.X * across, right.Y * across, right.Z * across, 0, w.Out.X * deep, w.Out.Y * deep, w.Out.Z * deep, 0, up.X * w.High, up.Y * w.High, up.Z * w.High, 0, w.At.X, w.At.Y, w.At.Z, 1), new((float)w.X / Wide, (float)w.Y / Tall, (float)w.Width / Wide, (float)w.Height / Tall));
    }

    public static Atlas Bake(Font font)
    {
        var all = new Lettering(Wide, Tall, false, 2121); all.Print(font, "ANDREI", 40, 472, 104, 78); all.Print(font, "COOPER", 92, 420, 190, 56); all.Scratch("HE ASKED", 262, 284, 6.6f, 1.5f); all.Scratch("FOR WATER", 250, 348, 6.6f, 1.5f);
        all.Scratch("DO NOT DRINK", 512, 490, 13.2f, 3.6f); all.Scratch("FOR THE OTHERS", 512, 600, 11.8f, 3.0f); return all.Finish(-1, -.8f, 1.3f);
    }

    public void Draw(Scene scene, Vector3 eye) { if (Vector3.DistanceSquared(eye, Vector3.Clamp(eye, new(-19, 0, -4), new(-11, 1, 23))) < Sight * Sight) scene.Batches.Add(_all); }
}
