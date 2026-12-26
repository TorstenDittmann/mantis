using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Workshop
{
    // Each moving assembly has a fixed number of copies. Bind once and update only the
    // transforms in each draw, including the rest transforms of the individual GLB parts.
    private sealed class Assembly
    {
        private readonly (DynamicInstances Copies, Matrix4x4 Local)[] _surfaces;

        public Assembly(Scene scene, ModelScene model, int count)
        {
            // Several materials can share a single node and its instance upload.
            var transforms = new Dictionary<Matrix4x4, DynamicInstances>();
            foreach (var part in model.Primitives)
            {
                var local = model.Nodes[part.NodeIndex].World;
                if (!transforms.TryGetValue(local, out var copies))
                    transforms[local] = copies = new(count);
                scene.Batches.Add(copies.Bind(part.Mesh));
            }
            _surfaces = [.. transforms.Select(pair => (pair.Value, pair.Key))];
        }

        public void Place(int index, Matrix4x4 placement)
        {
            foreach (var (copies, local) in _surfaces)
                copies[index] = new(local * placement, Vector4.One);
        }
    }

    private sealed class WingPair
    {
        public readonly DynamicInstances Metal = new(2), Enamel = new(2);
        public readonly Matrix4x4 Setting;

        public WingPair(Scene scene, bool fore)
        {
            var (panels, setting) = Wing(fore);
            Setting = setting;
            foreach (var mesh in panels)
            {
                bool tinted = mesh.Material == Satin || mesh.Material == Glaze;
                scene.Batches.Add((tinted ? Enamel : Metal).Bind(mesh));
            }
        }
    }

    private void Move(Drive drive, WingPair wing, Vector3 eye, int crank)
    {
        float angle = drive.Crank + crank * (PI / 2);
        _wheels.Place(crank, CreateRotationZ(angle) * CreateTranslation(drive.Hub));
        for (int i = 0; i < Signs.Length; i++)
        {
            int side = Signs[i], index = 2 * crank + i;
            var model = CreateScale(side, 1, 1) * CreateRotationY(-side * drive.Fold) * CreateTranslation(drive.Hinge(side));
            var middle = Vector3.Transform(X * 1.67f, model);
            float incidence = Abs(Vector3.Dot(Vector3.Normalize(eye - middle), Vector3.TransformNormal(Z, model)));
            wing.Metal[i] = new(model, Vector4.One);
            wing.Enamel[i] = new(model, Film(incidence));

            // Reverse the cross-axis of the symmetric ornament to retain its face winding.
            _jewels.Place(index, CreateScale(1, side, 1) * wing.Setting * model);
            var pin = drive.Pin(side);
            _rods.Place(index, CreateWorld(pin, pin - drive.Link(side), Y));
        }
    }
}
