# Font fixtures

Subsets of [Noto Sans](https://notofonts.github.io/) used by the [font tests](../../Mantis.Tests/FontTests.cs) and [fonts-smoke.cs](../../fonts-smoke.cs). They are licensed under the SIL Open Font License 1.1, included as [OFL.txt](OFL.txt). Each file keeps its OFL name and copyright records.

| File | Source | Container |
| --- | --- | --- |
| `NotoSans-Regular.ttf` | Noto Sans 2.015, notofonts/latin-greek-cyrillic release, `NotoSans-Regular.ttf` | TrueType outlines |
| `NotoSans-Regular.woff` | The same subset | WOFF 1 (zlib) |
| `NotoSans-Bold.otf` | Noto Sans 2.015, `NotoSans-Bold.otf` | CFF outlines |
| `NotoSans-CondensedBold.woff2` | Noto Sans 2.015, `NotoSans-CondensedBold.ttf` | WOFF2 with transformed glyf, loca and hmtx tables |
| `NotoSansSC-Regular.otf` | Noto Sans CJK SC 2.004, notofonts/noto-cjk `SubsetOTF/SC/NotoSansSC-Regular.otf` | CID-keyed CFF |

Every file was subset with fontTools `pyftsubset` to the characters of these lines plus ASCII, keeping the `kern` and `GPOS` features and glyph names:

```text
Größenänderung: Äpfel, Öfen & Übungen — Straße
Съешь же ещё этих мягких французских булок, да выпей чаю
村庄的夜晚很安静。我们明天早上出发，去山里寻找失落的钟声！
设置 开始游戏 继续 退出 音量 语言 返回 确定 取消 存档 载入 选项 图形 声音 控制「村民」（铁匠）
```

The WOFF and WOFF2 files use `--flavor=woff` and `--flavor=woff2`. [reference.json](reference.json) was written with fontTools from the same files: units per em, weight and width classes, family name, vertical metrics, and for each test character its glyph ID, advance, control-point bounds and outline area. The tests compare the engine's reader against it.

The Brotli dictionary and transform tables in [brotli-tables.gz](../../../src/Mantis.Rendering/Text/brotli-tables.gz) come from [google/brotli](https://github.com/google/brotli) under the MIT license.
