**ANIM-06 · A lifelike storyteller for Footlight**

Guide: [Faces and morph targets](../faces.md#a-face-that-looks-real).

- [Footlight](../../samples/Footlight) replaces its clay puppet with an old seafarer: a CC0 MakeHuman head, aged and painted by `Art/sitter/sitter.cs`, with bound hair strands, refracting eyes and knitted wool.
- The story, its timing, the moods and the voice did not change. The state's `puppet` is now called `storyteller`.
- The clay puppet moved to [Nightcap](../../samples/Nightcap), its last user.
- The engine did not change. Its head has no shapes for a sideways jaw, the tongue or a rolled upper lip, so `FaceShapes` leaves those out.

```sh
dotnet run tests/footlight-smoke.cs
dotnet run tests/nightcap-smoke.cs
```
