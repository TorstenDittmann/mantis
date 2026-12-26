# A page for players

A normal web export is a workbench: it has a replay bar, buttons to pause, step and restart, the game's bindings and an address that records your choices. For a page that you give to players, export the game alone:

```sh
mantis export web --player --out artifacts/site
```

This page:

- shows the game with its name while it loads, then only buttons for sound and fullscreen, which hide while nobody moves the pointer
- never changes its address, and ignores settings in it, so every link opens the game from its start
- leaves P, R, Backspace, Period, 2 and 3 to the game. The engine's page uses them to pause, restart, step and change the view
- offers **Play again** when the game reports `IsComplete`
- takes the pointer again when somebody goes on with a key instead of a click, in a game that looks around with the mouse
- asks before it closes while the game holds the pointer, because Ctrl+W is close to Ctrl for crouching. In fullscreen, browsers that allow it give the letters to the game

`mantis review --web` and tests need the workbench, so export without `--player` for them.

## Your own page

Put the files of your page into a `Web/` folder in the project. `Web/index.html` replaces the page, `Web/style.css` replaces its style, and every other file lies beside them, such as a cover picture. C# files and names that start with a dot stay out. A file cannot take the name of one of the engine's, such as `main.js`.

This is the smallest page that works:

```html
<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><title>My game</title><link rel="stylesheet" href="./style.css"></head>
<body class="loading">
  <main><canvas tabindex="0"></canvas></main>
  <div id="notice"><span id="loaded"></span></div>
  <script type="module" src="./main.js"></script>
</body>
</html>
```

`#notice` shows the progress and any error. Copy [the engine's page](../src/Mantis.Web/wwwroot/player.html) and [its style](../src/Mantis.Web/wwwroot/player.css) for a complete start. Everything below is optional. The page works without the elements that you leave out:

| Element | What it does |
| --- | --- |
| `#start` | The loaded game waits for a click on it. That click also lets the sound play and, with a mouse in a [CommandGame](commands.md), takes the pointer |
| `#again` | Appears when the game is complete and starts a new one. Without it the game starts again by itself |
| `#mute`, `#full` | Turn the sound off and fill the screen. `#mute` holds an icon that uses the symbols `#speaker` and `#silent` |
| `#loaded` with `data-preparing` | Shows your own words instead of "Preparing" while the game builds its first scene |
| `canvas` with `data-pointer="free"` | Never takes the pointer, for a CommandGame that does not look around with the mouse |
| `canvas` with `data-pointer="follow"` | Passes on mouse movement before the first click too, for a game that draws its own pointer in its menus |
| `#look-hint` | Tells the player to click to look around, in games that take the pointer |
| `[data-input]`, `[data-command]` | Buttons inside an element with the class `touch`, for a direction such as `north` or a command such as `Jump` |
| `[data-buttons]` | Filled with the `TouchButtons` of a CommandGame, in order, and again whenever the game changes them. Each one has its place, counted from 0, in the CSS variable `--place` |
| `[data-stick]` | A thumb on the left of the picture moves the player. The element moves under the thumb and has the class `held` meanwhile, and its first child follows the tilt |

Style the page with these classes on `body`: `loading`, `waiting` for the click on `#start`, `idle` after 2.5 seconds without the pointer, `looked` once the player has taken the pointer, and `completed`.

## Licenses

The export copies license texts from `Assets/`, and from beside fonts in `Art/`, into `licenses/`. The name must contain `OFL` or `LICENSE`, such as `ui-OFL.txt`. Credits from the asset recipe go into `ASSETS.txt`. With `--player`, the project's `ASSETS.md` also goes beside the page as `CREDITS.txt`.

## Examples

[The Expedition](../samples/Expedition/Web) has a page of its own. [Spanbreaker](../samples/Spanbreaker/Web/release.cs) and [Oathbreaker](../samples/Oathbreaker/Web/release.cs) also make their textures or models smaller for the web, in a script that calls the same export.

Serve `.wasm` files as `application/wasm` and compressed. Browsers keep the compiled game for the next visit only with that type. The program of even a small game is about 25 MB, or 8 MB with gzip and less with Brotli. Let the host keep the compressed files. One that compresses again for each visitor needs enough processor time, or the game waits for it.
