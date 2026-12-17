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
            float glow = Exp(-.135f * offset.LengthSquared());
            return new(center + offset, Z, Vector4.Lerp(Dye(0x060b17), Dye(0x153455), glow), default);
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
