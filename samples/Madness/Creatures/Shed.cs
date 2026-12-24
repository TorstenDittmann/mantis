using System.Numerics;

namespace MantisProject;

/// <summary>What a shoggoth sheds: a lump the size of a dog that crawls by itself, on walls too, and calls with voices that it has heard. Fire kills it, light holds it off.</summary>
internal sealed class Shed(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw) { public override float Tall => .8f; public override Style Style => Style.Shed; protected override (float, Vector3) Grey => (.9f, new(.02f, .03f, .02f)); }
