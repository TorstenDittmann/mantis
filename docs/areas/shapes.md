# Shapes and curves

**Guide:** [Shapes and curves](../shapes.md).

**Read first:** [Solid](../../src/Mantis.Rendering/Solid.cs), [Curve](../../src/Mantis.Core/Curve.cs), [Outline](../../src/Mantis.Core/Outline.cs) and [collider parts](../../src/Mantis.Core/ShapeParts.cs). [Sculpted shapes](caves.md) have an area of their own.

**Checks:** Run `SolidTests` and `CurveTests`, then `dotnet run tests/solids-smoke.cs` and `dotnet run tests/marble-run-smoke.cs`. Use `ShapeMath` instead of `Math.Sin` or `Vector3.Dot`, or the browser builds other bytes.

For [low-poly games](../shapes.md#low-poly-games), read [Icosphere](../../src/Mantis.Rendering/SolidIcosphere.cs), [Geometry](../../src/Mantis.Rendering/Geometry.cs) and [InstanceBatcher](../../src/Mantis.Rendering/InstanceBatcher.cs). Run `IcosphereTests`, `LowPolyTests`, `InstanceBlocksTests`, `AssetGlbTests` and `dotnet run tests/low-poly-smoke.cs`.
