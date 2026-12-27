#!/usr/bin/env dotnet
// Sculpt the arm of somebody who drowned nine years ago: the hand that the hunter's was made from, on an arm that is thinner and longer than one should be,
// with skin that has been in the water for too long and a strand of weed around it. It ends above the elbow, where the sea begins.
// Usage: dotnet run -c Release --file samples/NightParade/Art/yokai/drowned.cs     Writes drowned.glb next to this file.
// One right arm lies along -Z with its palm down: +Y is the back of the hand, -X the side of the thumb. The game mirrors it for a left one.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../../Oathbreaker/Art/foes/Clay.cs
#:include ../../../Oathbreaker/Art/foes/Mesher.cs
#:include ../../../Oathbreaker/Art/foes/Sheet.cs
#:include ../blade/Kiln.cs
#:include ../blade/Hand.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using static System.MathF;
using static Forms;
using static Hand;

const float Root = .22f, Bend = -.18f, Turns = -.36f; string[] lower = ["upper", "fore", "twist"];
(string, int, Vector3)[] joints = [("upper", -1, V(0, 0, Root)), ("fore", 0, V(0, 0, Bend)), ("twist", 1, V(0, 0, Turns)), .. Joints().Skip(3)];
Marrow[] marrow = [new("upper", V(0, 0, Root + .06f), V(0, 0, Bend), .038f), new("fore", V(0, 0, Bend), V(0, 0, (Bend + Turns) / 2), .036f), new("twist", V(0, 0, (Bend + Turns) / 2), W + V(0, 0, .03f), .028f), .. Bones().Skip(3)];

var arm = Bare();
arm.Add(new Tube([new(V(0, 0, -.527f), .0262f), new(V(0, 0, -.480f), .0246f), new(V(0, 0, -.42f), .0272f), new(V(0, .001f, -.34f), .0345f), new(V(0, .001f, -.27f), .0378f), new(V(0, 0, -.215f), .0350f), new(V(0, -.002f, Bend), .0335f), new(V(0, 0, -.13f), .0322f), new(V(0, .001f, -.03f), .0365f), new(V(0, .001f, .09f), .0385f), new(V(0, 0, Root + .02f), .0380f)], 6, Vector3.UnitY, .80f), .010f);
// Two bones and little on them: the ridge of the ulna from the elbow to the wrist, the hollow beside it, and what is left of the muscles.
arm.Ball(V(.002f, -.0265f, Bend + .006f), .0150f, .014f); arm.Ball(V(-.024f, -.004f, Bend - .004f), .0125f, .014f); arm.Ball(V(.026f, -.006f, Bend - .002f), .0125f, .014f);
arm.Line(.0036f, .0075f, V(.003f, -.032f, -.195f), V(.012f, -.029f, -.29f), V(.018f, -.021f, -.40f), V(.021f, -.010f, -.505f)); arm.Line(-.0046f, .0100f, V(.022f, -.018f, -.24f), V(.024f, -.008f, -.33f), V(.019f, .004f, -.43f), V(.010f, .014f, -.50f)); arm.Line(-.0036f, .0090f, V(-.018f, -.020f, -.25f), V(-.012f, -.023f, -.34f), V(-.004f, -.019f, -.45f));
arm.Line(.0030f, .0042f, V(-.004f, -.0190f, -.545f), V(-.004f, -.0195f, -.49f), V(-.006f, -.022f, -.41f)); arm.Line(.0026f, .0038f, V(.005f, -.0180f, -.545f), V(.004f, -.0190f, -.49f), V(.002f, -.022f, -.42f));
arm.Line(.0018f, .0040f, V(.012f, .0195f, -.500f), V(.004f, .0215f, -.44f), V(.010f, .0265f, -.36f), V(-.002f, .0300f, -.28f), V(-.010f, .027f, -.20f)); arm.Line(.0016f, .0036f, V(-.016f, .0150f, -.49f), V(-.018f, .0190f, -.42f), V(-.006f, .0240f, -.36f));
// Wrinkles as one gets them in a bath, only deeper: along the pads of the fingers, across the palm, and loose skin at the wrist and the elbow.
arm.Skin(.0022f, p =>
{
    float tips = 0; for (int f = 0; f < 5; f++) { var q = Finger(f); tips = Max(tips, Bell(Vector3.Distance(p, Vector3.Lerp(q[2], q[3], .55f)), .017f)); }
    float palm = p.Z < Wrist && p.Y < 0 ? .55f : 0, loose = Bell(p.Z - Bend, .045f) + .7f * Bell(p.Z - Wrist - .012f, .020f); float run = Noise(V(p.X * 330 + 2.5f * Noise(p * 90), p.Y * 120, p.Z * 85)), ring = Noise(V(p.X * 34 + 5, p.Y * 34, p.Z * 230 + 3 * Noise(p * 45)));
    return -(1 - Abs(2 * run - 1)) * .0012f * (tips + palm * .5f) - Pow(1 - Abs(2 * ring - 1), 2) * .0017f * loose + (Cloud(p * 46, 3) - .5f) * .0016f;
});

var kiln = new Kiln("drowned", joints, marrow);
kiln.Clay("arm", "skin", arm, .0010f, 11000, [.. lower, .. All.Skip(1)], .022f, care: p => p.Z < Wrist - .05f ? 2.4f : p.Z > -.1f ? .5f : 1, paint: Nails);
// Weed that has caught there, flat on the skin.
Vector3 Lies(float turn, float z, float off = -.0012f) { var way = V(Sin(turn), Cos(turn), 0); float r = .06f; for (int i = 0; i < 24; i++) r -= arm.At(V(0, 0, z) + way * r) * .8f; return V(0, 0, z) + way * (r + off); }
Clay Strand(float turn, float speed, float from, float to, float wide, int n) => new Clay().Add(new Tube([.. Enumerable.Range(0, n).Select(i => { float t = i / (n - 1f); return new Vector4(Lies(turn + speed * t + .25f * Sin(t * 9), Mix(from, to, t) + .006f * Sin(t * 13)), wide * (1 - .6f * t) * (.85f + .15f * Sin(t * 23))); })], 3), 0);
var weed = new Clay(); foreach (var s in new[] { Strand(.4f, 7.6f, -.300f, -.470f, .0058f, 26), Strand(.9f, 6.9f, -.312f, -.455f, .0040f, 26), Strand(2.2f, -4.6f, -.250f, -.420f, .0050f, 22) }) weed.Add(new Joined(s, Matrix4x4.Identity), .001f);
kiln.Clay("weed", "skin", weed, .0011f, 1900, ["fore", "twist"], .05f, paint: (_, _) => .5f);
kiln.Fire(Path.GetDirectoryName(Here())!);
static string Here([CallerFilePath] string path = "") => path;
