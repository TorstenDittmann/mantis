**Nine more games to play on the website**

No roadmap ID. Hush, Kerfuffle, Switchback, Holdfast, Deepglow, Slipface, Emberdeep, Halves and Gloop have their own pages on the [website](../../website/README.md), as Oathbreaker and Spanbreaker do. Their showcase entries link there. All nine ask for a computer, because none has touch controls of its own yet.

- `website/export.cs --game NAME` exports one game. The deploy workflow runs one job for each game and one for the scenes, each with its own cache, because all of them in a row would take about an hour.
- Hush presses its textures for the web, which took its export from the 223 MB of its [first version](2026-12-24-show-04-hush.md) to 112 MB.
- A game page without a recording shows its picture and no **Watch preview** button.

Each game was exported with `--player --aot`, opened in headless Chromium with software WebGPU, played with keys and mouse, and then run through its recorded play twice. There were no page or WebGPU errors. Milliseconds are processor time on a 4-core cloud container, on the second pass. A tick has 16.7 ms. The picture is the page's share of one frame, without the graphics card's work.

| Game | Download, gzip | Mean tick | 99% of ticks below | Slowest | Picture |
| --- | ---: | ---: | ---: | ---: | ---: |
| Emberdeep | 9 MB | 0.03 | 0.2 | 4 | 1 |
| Gloop | 10 MB | 2.5 | 7.8 | 15 | 5 to 9 |
| Halves | 10 MB | 0.7 | 5.7 | 9 | 5 to 9 |
| Holdfast | 10 MB | 0.7 | 4.2 | 6 | 4 to 13 |
| Switchback | 10 MB | 2.1 | 14 | 22 | 4 to 6 |
| Kerfuffle | 10 MB | 0.9 | 4.9 | 20 | 13 to 20 |
| Slipface | 16 MB | 1.2 | 5.3 | 10 | 9 to 15 |
| Deepglow | 26 MB | 1.2 | 11 | 85 | 8 to 22 |
| Hush, first pass | 91 MB | 0.7 | 4.6 | 26 | 10 to 14 |

At tick 7040 of Hush, the browser with pressed textures and the desktop show the same picture.

`dotnet run tests/website-previews.cs -- website/build` passes with the nine players in the build and launches and closes each one.

**Not verified.** Frame rates on a graphics card, Firefox and Safari. Try Hush first: it has the largest download and up to 9 million triangles, and its first picture of another room took 25 s on the software adapter. Then Deepglow, Slipface and Kerfuffle with four players.

**Deploy.** The [first run](https://github.com/TorstenDittmann/mantis/actions/runs/52209720888) exported ten games and the scenes in 13 minutes and stopped at Hush, because the job had no Pillow. The job installs it now, as the headless one does.
