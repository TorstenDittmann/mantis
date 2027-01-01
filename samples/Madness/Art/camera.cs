#!/usr/bin/env dotnet
// Usage: dotnet run -c Release samples/Madness/Art/camera.cs
#:project ../../../src/Mantis.Rendering/Mantis.Rendering.csproj
#:include ../Sight.cs
#:property PublishAot=false
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

// The camera and the things in the hands must agree even halfway through
// a sharp turn. This check needs no chapter assets.
var start = new CameraPose(new(2, 1, 3), new(2, 1, 2), 1.1f, -.4f);
var end = new CameraPose(new(3, 2, 3), new(3, 2, 4), 1.1f, .7f);
foreach (float part in new[] { 0f, .25f, .5f, .75f, 1f })
{
    var pose = Sight.Interpolate(start, end, part);
    var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), 1, part, [], pose.Roll);
    if (part == .5f && !(MathF.Abs(sight.Forward.X) > .99f))
        throw new InvalidOperationException("Lost the horizon during a half turn.");
    foreach (float aspect in new[] { 9f / 16, 1f, 4f / 3, 16f / 9 })
    {
        Vector4 wrist = new(.2f, -.15f, -.5f, 1);
        var actual = Vector4.Transform(wrist, sight.Frame * pose.ViewProjection(aspect));
        var expected = Vector4.Transform(wrist, Matrix4x4.CreatePerspectiveFieldOfView(pose.FieldOfView, aspect, .05f, 500));
        if (!(Vector4.Distance(actual, expected) < .0001f))
            throw new InvalidOperationException("The grip moved in camera space during a lean.");
    }
}
Console.WriteLine("Camera and hands aligned.");
