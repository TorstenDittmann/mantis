**Oathbreaker and Spanbreaker on the website**

No roadmap ID. [Oathbreaker](../../samples/Oathbreaker) and [Spanbreaker](../../samples/Spanbreaker) have their own pages on the [website](../../website/README.md), with the game, its controls and a link to the source. The home page shows Oathbreaker below the features and links to Spanbreaker beside The Bridge Wakes. Both lead the showcase.

The home page opens on Oathbreaker's knight before the castle, in place of the First Light knight. Tumbledown is no longer playable there, and `website/export.cs` no longer builds it.

`website/export.cs` builds both games with their own release scripts into `static/public/games`. `--games` builds only those two. Oathbreaker has no touch controls, so its page asks for a computer when there is no mouse.

Verification, from the repository root:

```sh
dotnet run website/export.cs -- --games
cd website
bun run check
bun run build
```

`check` reports no errors or warnings and the build passes. The home page, showcase and game pages fit without sideways scrolling at 390, 820, 1440 and 1920 pixels. Both games start from the Play button in Chromium with a software WebGPU adapter.

Not checked: both games in the page on a hardware GPU, Safari and Firefox.
