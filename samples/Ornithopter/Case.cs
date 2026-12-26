using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Workshop
{
    private void InstallCase(ModelScene dial)
    {
        var work = new Lathe();
        var center = -1.62f * Z;
        work.Grid(Velvet, 56, 34, (u, v) =>
        {
            var offset = (u - .5f) * 32 * X + (v - .5f) * 28 * Y;
            // A soft pool above the movement picks out the brass rim and tapers into ink.
            float glow = Exp(-.095f * offset.X * offset.X - .17f * Pow(offset.Y - .72f, 2));
            var velvet = Vector4.Lerp(Dye(0x04091c), Dye(0x15517b), glow);
            return new(center + offset, Z, velvet, default);
        });
        var face = center + Z * .064f;
        work.Tube(Steel, face, new(0, .49f, .02f), .177f, Blue);
        Instance[] atOrigin = [new(Identity, Vector4.One)];
        foreach (var mesh in work.Finish())
            _scene.Batches.Add(new(mesh, atOrigin) { Passes = RenderPass.Color });
        foreach (var batch in dial.Instantiate(CreateTranslation(face)))
            _scene.Batches.Add(batch with { Passes = RenderPass.Color });
    }
}
