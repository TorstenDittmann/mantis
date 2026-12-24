# Fonts and text

[HUDs and interfaces](ui.md) · [Game assets](assets.md) · [Roadmap items PLAY-13 and PLAY-14](maintainers.md#playable-games-and-input)

Mantis reads TrueType and OpenType fonts and lays out Unicode text in C#. The desktop and browser hosts draw the same glyphs from a shared distance-field atlas, so a German, Russian or Chinese line looks the same on both. Layout runs on the CPU, so headless tests can measure, wrap and hit-test text without a GPU.

## Load a font

Declare each face in `Assets/manifest.json` and load it by ID. TTF, OTF (TrueType or CFF outlines, including CID-keyed CJK fonts), WOFF and WOFF2 files are accepted. [Asset preparation](preparation.md) copies a `fonts` section from `Art/prepare.json` the same way.

```json
{
  "fonts": {
    "body": "fonts/NotoSans-Regular.ttf",
    "bold": "fonts/NotoSans-Bold.woff2",
    "cjk": "fonts/NotoSansSC-Regular.otf"
  }
}
```

```csharp
private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
private static readonly Typeface Face = new(
    new FontFamily(Files.Font("body"), Files.Font("bold")),
    new FontFamily(Files.Font("cjk")));
```

`Font.Load(bytes, face)` reads a file directly, and `Font.CountFaces(bytes)` counts the faces of a TrueType collection. A font exposes its family, style, weight, stretch, italic flag and vertical metrics in font units.

- A `FontFamily` holds the faces of one family and picks the closest one for a weight, stretch and italic request, like CSS font matching.
- A `Typeface` is a fallback chain of families. Each character uses the first family with a glyph for it, so a Latin face followed by a CJK face draws mixed text. Characters no family covers draw the first face's missing-glyph box.
- Asking for 200 or more weight above the best face emboldens it, and asking for italic from an upright face slants it.

Fonts are redistributed with your game. Record their license beside them. The test fixtures use Noto Sans under the SIL Open Font License, described in [the fixture notes](../tests/fixtures/fonts/README.md).

## Lay out text

`TextLayout.Create(text, style, maxWidth)` shapes and wraps text in logical units. `TextStyle` holds the typeface, size, color, weight, stretch, italic flag, line height, letter spacing and alignment.

```csharp
var style = new TextStyle(Face, 12) { Color = new(1, .9f, .7f, 1), Align = TextAlign.Center };
var layout = TextLayout.Create("Willkommen im Dorf. 欢迎来到村庄。", style, maxWidth: 200);
```

- Lines break at spaces and after hyphens. CJK text can break between any two characters, except before closing punctuation such as `。` and `」` or after opening punctuation, following the common kinsoku rules. `\n` always breaks. A word longer than the line breaks where it must.
- `Width` and `Height` measure the laid-out text. `BoxWidth` is the wrapping width, or the text's width when nothing wraps. `Lines` lists each line's character range, left edge, width and baseline.
- Pass a list of `TextSpan` values to color runs differently, such as a gold price inside a sentence.
- `Caret(index)` gives a caret position, `LineOf(index)` its line and `IndexAt(point)` the nearest character boundary to a point. Text fields use these for editing.
- Kerning comes from the font's GPOS pair adjustments or its legacy kern table. Complex shaping, such as Arabic joining, Indic reordering and ligatures, is not implemented.

`TextLayout.Fit(spans, style, width, height)` makes text smaller until it fits a box, for [translations](dialogue.md) of any length.

## Draw text

Draw a layout into a [Hud](ui.md#draw-a-hud) at a top-left position, or let the HUD lay it out:

```csharp
_hud.Begin(aspect);
_hud.Panel(new(8, 8, 216, 60), new PanelStyle(new(.05f, .07f, .1f, .9f), new(.4f, .45f, .55f, 1), 1, 6));
_hud.PushClip(new(14, 12, 204, 52));
_hud.Text(14, 12, "Größenänderung · Настройки · 设置", style, maxWidth: 204);
_hud.PopClip();
_hud.AppendTo(scene);
```

Glyphs are rasterized on demand into signed distance fields of 48 pixels per em by default, so one entry stays sharp from small labels to large headings. The HUD's `GlyphAtlas` packs them into 1024 × 1024 pages. Pass your own atlas to `new Hud(glyphs: ...)` to share it between HUDs or change the page size, em size or memory budget. When the resident pages exceed the budget (16 MiB by default), the least recently drawn page is evicted at the next frame and its glyphs rasterize again when they return. Pages drawn in the current frame are never evicted. `Pages`, `ResidentBytes`, `Rasterized` and `Evictions` report the atlas state.

## Test text

The [font tests](../tests/Mantis.Tests/FontTests.cs) compare metrics, outlines and glyph areas of every container format with references from fontTools, and check wrapping, CJK line breaking, spans, carets and atlas eviction. [fonts-smoke.cs](../tests/fonts-smoke.cs) draws German, Russian and Chinese lines on Vulkan and WebGPU. Each line's ink must be within 5% of a CPU rasterizer of the same glyphs, and the two captures must match.

```sh
dotnet test -c Release --filter "FullyQualifiedName~FontTests|FullyQualifiedName~BrotliTests"
dotnet run tests/fonts-smoke.cs -- --out /tmp/fonts
```
