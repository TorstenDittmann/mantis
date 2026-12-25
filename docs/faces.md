# Faces and morph targets

A morph target, also called a blend shape or shape key, moves the vertices of a mesh by stored offsets. Rigs use them for expressions, for the mouth shapes of speech and for customization such as a wider nose. [Footlight](../samples/Footlight) is an old seafarer in close-up who speaks five lines with changing expressions.

Shapes are blended before the skeleton bends the mesh, so a smile stays on a turning head. The CPU and GPU [skinning modes](animation.md#skin-on-the-gpu) draw the same face on the desktop and in the browser.

## Import shapes

Export the character as a [rig](animation.md#import-a-character) with its shape keys. Blender's glTF exporter includes them by default. The loader reads position and normal offsets, dense or sparse, names from `extras.targetNames`, default weights and animated `weights` channels. `mantis check` lists the names in the asset's metadata as `morphs`.

- A shape is known by its name across all parts of the rig. If the head and the teeth both have `jawOpen`, one weight opens both. The loader reports parts that disagree about its default weight or its animation in `rig.Diagnostics` and uses the first.
- A shape without a name is called after its mesh and place, such as `head-shape-3`.
- When a file has no normal offsets for a shape, they follow from its triangles. Tangent offsets are ignored.
- A mesh holds up to 1,024 shapes, and a file up to 16 million vertex offsets. Only vertices that a shape moves are kept, so many small shapes cost little.

For a rig built in code, pass `MorphTarget` values with one offset per vertex to `SkinPart`:

```csharp
new SkinPart("head", vertices, indices, joints, inverseBinds, weights,
    new MorphTarget("smile", smileOffsets), new MorphTarget("jawOpen", jawOffsets));
```

## Set weights yourself

`rig.Morphs` lists the names and `rig.FindMorph("smile")` returns an index. Weights are usually between 0 and 1. Values outside exaggerate or invert a shape.

```csharp
Span<float> weights = stackalloc float[rig.Morphs.Count];
for (int i = 0; i < weights.Length; i++) weights[i] = rig.MorphDefaults[i];
weights[_wideNose] = .7f;
pose.SetMorphs(weights);          // Keeps the bones.
pose.SetLocal(bones, weights);    // Sets both and deforms once.
```

The bind pose uses `rig.MorphDefaults`. For a customized character, store its weights and start from them instead of the defaults every tick.

Clips carry shapes next to bones. `pose.Sample` and `pose.Blend` play both, and `clip.Sample(bones, weights, seconds)` writes both into your arrays. `clip.SampleMorphs` writes only the weights. A clip changes only the shapes it animates. An [animator](animation.md#state-machines) blends them with its layers and transitions. An upper layer with a `BoneMask` leaves shapes alone unless the mask sets `Morphs`:

```csharp
var talk = new BoneMask(rig, ("neck", .5f)) { Morphs = 1 };
```

[Retargeting](animation.md#retarget-clips) keeps the shapes that both rigs have by name.

## Expressions

`FaceRig` knows which shapes make an expression and which make a mouth. `Face` plays them for one character.

```csharp
private readonly FaceRig _shapes = new(rig);     // One per rig.
private readonly Face _face;                     // One per character.

_face = _shapes.CreateFace(new Blinking("blink", Every: 4, Seed: id), lines);

// In OnTick:
if (startled) _face.Express("surprised", weight: .8f, seconds: .15f);
_face.Update(1 / 60f);

// For the pose, after the animator or a clip has written bones and weights:
_animator.Evaluate(bones, weights);
_face.Evaluate(weights);
```

`Express` eases from the face as it is now, also in the middle of another change. `null` returns to rest. Blinks follow the seed and the face's time, so a crowd does not blink together and a replay blinks on the same ticks.

A rig with the 52 [ARKit names](https://docs.unity3d.com/Packages/com.unity.live-capture@2.0/api/Unity.LiveCapture.ARKitFaceCapture.FaceBlendShape.html), such as `mouthSmileLeft`, gets `smile`, `sad`, `angry`, `surprised`, `afraid`, `disgusted`, `think` and `blink` without setup. For other names, or your own expressions, pass a table:

```csharp
var expressions = new Dictionary<string, FaceShape>(FaceShapes.ArKitExpressions)
{
    ["smirk"] = new(("mouthSmileLeft", .7f), ("browOuterUpRight", .4f))
};
var face = new FaceRig(rig, expressions);
```

`_shapes.Act("greeting", new(0, null), new(.4f, "smile"), new(2, null))` bakes timed expressions into a clip for an animator or a [cutscene](timeline.md#characters).

## Dialogue

A line is a clip of mouth shapes that starts with its sound. Make it from cues, a time and one of fifteen `Viseme` values:

```csharp
MouthCue[] cues = MouthCues.ReadRhubarb(text);                              // Timed against a recording.
MouthCue[] guess = MouthCues.FromText("Nobody will say.", seconds: 1.6f);   // Estimated from English spelling.
MotionClip line = _shapes.Speak("nobody", cues);
```

[Rhubarb Lip Sync](https://github.com/wzpan/rhubarb-lip-sync) listens to a recording and writes TSV or JSON. Run it while preparing assets and ship its output. Its nine shapes map to the nearest visemes. `FromText` spreads the shapes of the letters over the given time. It suits placeholder voices and invented languages, but it does not know where the words fall in a recording.

Start the line and its sound on the same tick:

```csharp
_face.Say("nobody");
Emit(new("say", "nobody", "Nobody will say."));   // SoundFor returns the recording for this event.
```

- Each shape is reached at its cue and blends into the next over `blend`, .1 seconds by default. Lips meet on p, b and m even between open vowels.
- While a line plays, it owns the shapes of the mouth and the expression keeps the brows, eyes and cheeks. The mouth returns to the expression at the end of the line or on `Quiet()`. A new line takes over from the old one without a jump.
- The mouth is found by name for ARKit shapes and for shapes named `viseme_PP` or `viseme_aa`, in any case. Pass your own table for others.

## Replays and seeking

Update the face in the tick and evaluate it anywhere. Add `_face.Capture()` to your checkpoint and give it to `Restore`. A seek then lands in the middle of a word, a blink or a changing expression with the same face as an uninterrupted run. When you [draw between ticks](animation.md#blend-between-ticks), keep the weights of two ticks as you keep the bones and call `pose.Blend(from, to, fromWeights, toWeights, amount)`.

## Close-ups

- **Normals.** Shading follows the blended shape. Exported normal offsets keep the artist's smoothing. Computed ones turn the resting normals with the triangles that each shape moves.
- **Bounds.** CPU poses measure the deformed mesh. GPU poses extend each joint's box by the reach of the shapes at their current weights, so a stuck-out tongue is not culled.
- **Cost.** A vertex costs one step per shape that moves it, also at weight zero. The head should be its own mesh, so the body does not pay for it. A pose whose bones and weights did not change is not deformed again.

## A face that looks real

[Footlight](../samples/Footlight) shows how the parts work together:

- **Folds follow the expression.** The skin's surface reads the weights of the brow, frown and smile shapes from the instance color and blends in a second relief map with the lines each of them makes.
- **Hair moves with the skin.** Each strand is bound to a triangle of the face, and gets morph targets of its own from what the shapes do to that triangle.
- **A smoother shadow.** The skin casts no shadow. A copy that lies a few millimeters below it does, so that light which grazes the face shows no triangle edges.

## Check a face

`dotnet run tests/footlight-smoke.cs` plays Footlight and checks that the lips meet on every p, b and m, that no shape jumps, and that seeks match. `dotnet run tests/skinning-smoke.cs` compares the GPU with the CPU reference on the desktop and in the browser. `dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~MorphTests|FullyQualifiedName~FaceTests|FullyQualifiedName~AssetRigTests'` covers import, normals, bounds, clips, expressions and speech.
