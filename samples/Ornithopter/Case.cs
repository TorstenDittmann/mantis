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
        // A shallow engine-turned pattern under the open dial. The two cuts
        // run in opposite directions and disappear beneath the outer bezel.
        const float inner = .14f, outer = 2.18f;
        work.Grid(Steel, 256, 68, (u, v) =>
        {
            float a = u * Tau, r = float.Lerp(outer, inner, v);
            var radial = Polar(a);
            var tangent = new Vector3(-radial.Y, radial.X, 0);
            var (sr, cr) = SinCos(33 * r);
            var (sa, ca) = SinCos(24 * a);
            float height = .0035f * sr * ca;
            var normal = Vector3.Normalize(Z - .1155f * cr * ca * radial + (.084f * sr * sa / r) * tangent);
            float wash = Sin(PI * v) * (.55f + .45f * radial.Y);
            var dye = Vector4.Lerp(Dye(0x111c32), Dye(0x2b5674), wash);
            return new(center + radial * r + Z * (.014f + height), normal, dye, default);
        });
        Instance[] atOrigin = [new(Identity, Vector4.One)];
        foreach (var mesh in work.Finish())
            _scene.Batches.Add(new(mesh, atOrigin) { Passes = RenderPass.Color });
        foreach (var batch in dial.Instantiate(CreateTranslation(face)))
            _scene.Batches.Add(batch with { Passes = RenderPass.Color });
    }
}
