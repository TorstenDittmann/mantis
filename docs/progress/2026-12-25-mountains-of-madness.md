**At the Mountains of Madness: a whole story by Lovecraft as a game**

Torsten asked for another long playable game that tells a full Lovecraft story, with the look, sound and play of a game one pays for, and with no bought or downloaded models, textures or animations. [At the Mountains of Madness](../../samples/Madness/README.md) is that game: fourteen chapters from the first ice floe to the last look back, in first person, on the desktop and in a browser.

- [DESIGN.md](../../samples/Madness/DESIGN.md) says what each chapter is for, what comes from the book and what fills its holes. One plays Dyer, for two chapters the student Gedney, and for one chapter one of the others.
- The places, the city, the men and their faces, the creatures, their skins and how they move are computed by code in the repository. Sounds begin as CC0 recordings or are made there, and the voices come from an open speech model. [ASSETS.md](../../samples/Madness/ASSETS.md) names every source.
- A rig can let go of its vertices, weights and shapes once they are on the GPU ([mesh memory](../mesh-memory.md)), and a page uploads sharper textures before the frame that needs them. The first chapter went from 800 to 513 MB in the page's memory.
- Texture levels are stored in a lossy form for downloads, see [small web downloads](2026-12-25-small-web-downloads.md).

`dotnet run tests/madness-prepared.cs` makes all assets, verifies the replay, plays all chapters by their goals, rehearses the shaders and opens a save at each beat:

```text
 91:03 in all
```

That is the time an automatic player needs, without a fall and without getting stuck. A person needs about twice as long.

## Still open

- No frame times on a real graphics card yet.
- Nobody has heard the voices in their scenes with an ear, only with a speech recognizer.
- Torsten Dittmann's approval of the game.
