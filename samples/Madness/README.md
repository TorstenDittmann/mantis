# At the Mountains of Madness

A first-person horror and action game that plays the whole of H. P. Lovecraft's story, from the landing on Ross Island to the look back from the plane. Fourteen chapters. An automatic player needs an hour and a half for them, and a person probably longer.

Play it in the browser: **<https://intelligent-storm-8f7c.yeet.page>**. It needs WebGPU and loads about 50 MB before the title.

| Keyboard and mouse | Gamepad | Action |
| --- | --- | --- |
| W A S D, mouse | Left and right stick | Walk and look |
| Left button, right button | RT, LT | Fire or strike, aim |
| R | X | Load |
| V | D-pad up | Next weapon |
| F | Y | Use, help, take |
| Shift | L3 | Run |
| C or Ctrl | B | Crouch and crawl |
| Space | A | Jump, climb |
| X | D-pad down | Torch |

From the repository root, play in a native window. The preparation makes the pictures, models and shaders and takes about ten minutes the first time. They are about 350 MB and stay out of Git.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run samples/Madness/Art/recipes.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Madness
dotnet run samples/Madness/Art/recipes.cs -- packs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Madness
```

## The chapters

The book leaves holes, and most of the action happens there. [DESIGN.md](DESIGN.md) says what is Lovecraft's and what was added.

| | Chapter | Who one is, and what one does |
| --- | --- | --- |
| 1 | The White South | Dyer. Row between ice floes that something hunts under, then drive the dogs up the barrier while it falls. |
| 2 | The Print | Dyer. Drill, blast, and get a team of dogs out of a crevasse. |
| 3 | The Cave | Gedney. Go down first into a hollow full of bones, because he is the smallest. |
| 4 | The Last Night | Gedney. Bring the last of the fourteen in, hold the lamp for Lake's knife, and hear the dogs. |
| 5 | Silence | Dyer. The wireless answers nobody. Fly there. |
| 6 | The Camp | Dyer. Read the traces, count the dead, decide what the world may know. |
| 7 | Over the Pass | Dyer. Get a plane that is too heavy through a gap that is too high. |
| 8 | The Dead City | Dyer. Down the ice, over the roofs, with something behind. |
| 9 | The Walls Remember | Dyer. Where the torch falls on a carving, it begins to move. |
| 10 | Petrol | Dyer. Somebody has camped here, and he comes back for his things. |
| 11 | Homecoming | Somebody else, on the last night, among animals that tear at him. |
| 12 | Blind Birds | Dyer. Stay behind the bird. It hears it before anybody else does. |
| 13 | Tekeli-li | Dyer. Run. |
| 14 | The Last Look | Dyer. Back to the plane, and Danforth looks back. |

## In the browser

The page for players has its own curtain in [Web](Web). After the same preparation, `dotnet run samples/Madness/Web/release.cs -- artifacts/madness` builds it. It needs the `wasm-tools` workload. A page should get by with 2 GB of memory for everything (`release.cs` lets it have 4 in need), so men, papers and tracks are smaller there, and `MAD_LIGHT=1` shows the same men on the desktop. For a host that takes only small sites, [split.cs](Web/split.cs) shares the page out over several.

## Look, listen and measure

| Command | What it says |
| --- | --- |
| `dotnet run tests/madness-prepared.cs` | Everything below together: prepares the assets, plays all chapters, rehearses the shaders and opens a save at each beat |
| `dotnet run samples/Madness/Art/play.cs` | Plays all chapters by their goals without a picture. How long each beat takes, and where one only walks or gets stuck |
| `MAD_LIGHT=1 MAD_ALONE=1 dotnet run -c Release samples/Madness/Art/live.cs` | Plays from the title to the last page the way a window does, waits while the game loads, and fails when it never goes on. `-- home:flight --until 11` plays only a stretch |
| `dotnet run samples/Madness/Art/cost.cs -c Release` | What each place and being costs the processor in a picture |
| `dotnet run samples/Madness/Art/weight.cs -c Release` | What each thing in a view costs the graphics card, in triangles |
| `dotnet run samples/Madness/Art/steps.cs -c Release` | How long each step of loading a chapter takes |
| `MAD_LIGHT=1 dotnet run samples/Madness/Art/memory.cs -c Release` | How much memory each chapter holds, and how much of it is from the ones before |
| `dotnet run samples/Madness/Art/rehearse.cs -c Release` | Whether each chapter names all assets that it shows |
| `dotnet run samples/Madness/Art/listen.cs -- OUT.wav night` | Records what a stretch of the game sounds like |

`MAD_STAGE=night:storm` begins the measuring tools and the game itself in a chapter or one of its beats. `MAD_RUN=1` lets the game play itself.

Everything is made in this repository or CC0, except a typeface. [ASSETS.md](ASSETS.md) lists all of it.
