**Night Parade · the first hunt, in grey boxes**

[Night Parade](../../samples/NightParade) is step 1 of a planned first-person open world in the Japan of old monster books. It is a test of whether the hunt is fun, so nothing in it is pretty.

- One hunt runs from the bridal litter to a verdict: fight, track with the dog, choose a name from the signs, ambush, den, and three ways to end it. Three beasts take turns.
- Every capsule in the picture is the one that the blade cuts and that hits you.
- `Pilot.cs` plays with the same buttons as a person and is the recorded replay.

```sh
dotnet run tests/examples-smoke.cs -- NightParade
dotnet run -c Release samples/NightParade/Art/rounds.cs -- all 480
```

The replay ends at the same state twice. The pilot finished all of 480 runs (`-- all 480`), at four levels of skill and against all three beasts. The first long table found two ways to get stuck, both fixed: the ape could press against a boulder forever and now leaps over it, and it could kneel with a boulder between it and you.

Not measured: whether a person finds it fun, how long a person takes, frame rates on a graphics card, and how the sound mix is on speakers. The pictures come from software Vulkan.

Next: Torsten plays it. Step 2 starts only if Torsten wants to go again.
