# Exports carry their fonts' licenses

`mantis export` never wrote a font's license as a file that a player can read. A license in `Assets/` traveled only inside the game's data, and one in `Art/`, as in Spanbreaker and Oathbreaker, did not travel at all.

Every export now copies license texts into `licenses/`: beside the page on the web, beside the other notices on Windows and Linux, and in `Contents/Resources` on macOS. It takes the texts in `Assets/` and those in `Art/` beside a font, and keeps their path. See [shipping](../shipping.md#licenses).

`tests/cross-export-smoke.cs` checks every desktop target, including the universal Mac app. `tests/packs-web-smoke.cs` checks web exports with separate files, packs and embedded assets.

An export does not warn about a font without a license text.
