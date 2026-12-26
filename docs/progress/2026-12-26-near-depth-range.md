**Rendering · The world stays behind a first-person surface that discards**

Since [discarded pixels leave the camera depth](2026-12-26-discard-and-rivers.md), a [first-person](../cameras.md) mesh whose surface function discards could take the world with it. Such a mesh draws into the near part of the depth range. When it drew last, the pass kept that range, and the motion vectors of the world behind went into the wrong depth. The world then failed the depth test, and only the clear color showed. `DrawBatches` now gives the whole range back when it ends. Found and repaired in Night Parade.

```sh
dotnet run tests/cut-smoke.cs
dotnet run tests/first-person-smoke.cs
```

The cut test now draws the first-person sheet after the world. Without the repair, 21,175 of 24,576 pixels differ. With it none do, on the desktop and in the browser.
