// Everything the site says about the engine: features, samples, releases and plans.
export const REPO = "https://github.com/TorstenDittmann/mantis";
export const VERSION = "0.4.0-beta.13";
export const RELEASE = `${REPO}/releases/tag/v${VERSION}`;
export const ROADMAP = "https://github.com/users/TorstenDittmann/projects/2";

export interface Feature {
  id: string;
  name: string;
  text: string;
  img: string;
  doc: string;
  clip?: string;
  anchor?: string;
}
const f = (
  id: string,
  name: string,
  text: string,
  img: string,
  doc: string,
  o: { clip?: string; anchor?: string } = {},
): Feature => ({ id, name, text, img, doc, ...o });
export const groups = [
  {
    id: "worlds",
    name: "Worlds",
    text: "Ground, water, sky and weather, from a seed or by hand.",
    items: [
      f(
        "terrain",
        "Terrain",
        "Seeded heightmaps with roads, blended materials and scattered plants. Areas stream in as the player moves, and dug ground stays dug.",
        "wild-ridge",
        "terrain",
      ),
      f(
        "water",
        "Water",
        "Waves, tides and rivers that crates and boats float on. The view works from above and from below.",
        "water",
        "water",
        { clip: "Water" },
      ),
      f(
        "voxels",
        "Voxels",
        "Worlds that players can dig into and build on. Chunks stream, and edits are saved.",
        "outpost",
        "voxels",
      ),
      f(
        "sky",
        "Day and night",
        "A physical sky for any hour and latitude, with sun, moon, stars and exposure to match.",
        "c-sunset-1860",
        "day-night",
        { clip: "sunset" },
      ),
      f(
        "weather",
        "Weather",
        "Rain, puddles, snow, fog and lightning. Roofs and trees keep the ground under them dry.",
        "c-rain-1860",
        "weather",
        { clip: "rain" },
      ),
      f(
        "seasons",
        "Seasons",
        "Leaves turn, fall and sprout again, on trees nearby and on the ones far away.",
        "year-autumn",
        "seasons",
        { clip: "year" },
      ),
    ],
  },
  {
    id: "picture",
    name: "Picture",
    text: "One WebGPU renderer, written in C#, for desktop and browser.",
    items: [
      f(
        "lights",
        "Lights and shadows",
        "Sun shadows in cascades, plus point lights and spotlights that cast their own.",
        "lamplighter",
        "local-lights",
      ),
      f(
        "bounce",
        "Bounce light",
        "Light that reaches a room by reflecting off its walls, traced live on the GPU or baked ahead of time.",
        "c-daylight-2600",
        "live-light",
      ),
      f(
        "materials",
        "Materials",
        "Metal, glass, leaves and cloth from glTF files, or surface shaders of your own in GLSL.",
        "ornithopter",
        "materials",
        { clip: "Ornithopter" },
      ),
      f(
        "reflections",
        "Reflections",
        "Wet streets and polished metal reflect the scene through probes and screen-space rays.",
        "rain-street",
        "reflections",
      ),
      f(
        "fire",
        "Fire and smoke",
        "Campfires, explosions, sparks and dust are ready to use, and they light the scene around them.",
        "tinderbox",
        "fire-and-smoke",
        { clip: "Fire" },
      ),
      f(
        "lens",
        "Lens effects",
        "HDR exposure, bloom, color grading, depth of field and motion blur.",
        "clerestory",
        "post-effects",
      ),
      f(
        "sprites",
        "2D",
        "Sprites, atlases and screen effects in the same engine as 3D.",
        "starfall",
        "assets",
      ),
    ],
  },
  {
    id: "characters",
    name: "Characters",
    text: "Bodies that move, speak and make decisions.",
    items: [
      f(
        "animation",
        "Animation",
        "State machines, blend spaces, and feet that find uneven ground.",
        "pelagic",
        "animation",
        { clip: "Pelagic" },
      ),
      f(
        "motion",
        "Motion matching",
        "Starts, stops and turns picked from recorded clips while the character moves.",
        "motion",
        "motion-matching",
        { clip: "motion" },
      ),
      f(
        "faces",
        "Faces",
        "Expressions, blinking, and mouths that follow spoken lines.",
        "face-1",
        "faces",
        { clip: "face" },
      ),
      f(
        "fur",
        "Hair, fur and skin",
        "Light shines through ears and fur from behind. Distant characters use cheaper versions.",
        "onsen",
        "hair-fur-skin",
        { clip: "onsen" },
      ),
      f(
        "cloth",
        "Cloth and wind",
        "Capes, flags and nets that move with the body and the weather.",
        "gorge",
        "cloth",
        { clip: "Cloth" },
      ),
      f(
        "ai",
        "Game AI",
        "Behavior trees, sight and hearing. A replay shows why a guard changed its mind.",
        "ob-thralls",
        "ai",
      ),
    ],
  },
  {
    id: "gameplay",
    name: "Gameplay",
    text: "Rules that give the same result on every run.",
    items: [
      f(
        "physics",
        "Physics",
        "Rigid bodies, hinges, springs, ropes and vehicles with suspension.",
        "overland",
        "physics",
        { clip: "Vehicle" },
      ),
      f(
        "destruction",
        "Destruction",
        "Buildings carry their own weight and fall when a support breaks.",
        "ruin",
        "structures",
        { clip: "pillar" },
      ),
      f(
        "traffic",
        "Crowds and traffic",
        "People find their way around each other. Cars keep to lanes, stop at lights and brake for people.",
        "crosstown",
        "traffic",
      ),
      f(
        "climbing",
        "Movement",
        "Steps, ramps and moving platforms, with climbing, hanging and mantling.",
        "c-daylight-460",
        "physics",
        { anchor: "climb-hang-and-mantle" },
      ),
      f(
        "network",
        "Multiplayer",
        "A server decides, and each client predicts its own moves so that play feels immediate.",
        "breakwater",
        "network",
      ),
      f(
        "saves",
        "Saves",
        "Player profiles that migrate between versions and recover from a backup.",
        "locked-gate",
        "saves",
      ),
    ],
  },
  {
    id: "sound",
    name: "Sound and interface",
    text: "What the player hears, reads and holds.",
    items: [
      f(
        "audio",
        "Audio",
        "Sound with position, distance and echo. Walls muffle it and open doors let it through.",
        "c-dry-2003",
        "audio",
      ),
      f(
        "ui",
        "Menus and HUDs",
        "Layouts, themes, dialogs and form controls that work with keyboard and gamepad.",
        "spanbreaker",
        "ui",
        { clip: "race" },
      ),
      f(
        "input",
        "Input",
        "Keyboard, mouse, gamepad with rumble, and touch. Players can change every control.",
        "tumbledown",
        "bindings",
      ),
    ],
  },
  {
    id: "tools",
    name: "Tools",
    text: "Everything runs from the command line. There is no editor to install.",
    items: [
      f(
        "replay",
        "Replay",
        "The same seed and inputs play the same game, so you can return to any tick.",
        "review",
        "replay",
      ),
      f(
        "agents",
        "Coding agents",
        "An MCP server lets an agent build, run, inspect, compare and export a game.",
        "views",
        "agents",
      ),
      f(
        "passes",
        "Render passes",
        "Capture color, normals, depth, shadows and more, and ask which object drew a pixel.",
        "b-normals",
        "render-debug",
      ),
      f(
        "reload",
        "Hot reload",
        "Meshes, textures, materials and shaders update in the running game.",
        "foundry",
        "hot-reload",
      ),
      f(
        "scans",
        "Photo scans",
        "Scanned objects load in parts, as detailed as their size on the screen needs.",
        "kopje",
        "scans",
      ),
      f(
        "ship",
        "Export",
        "Desktop builds for Windows, macOS and Linux, and a static site for the browser.",
        "threshold",
        "shipping",
      ),
    ],
  },
];
export const features = groups.flatMap((g) =>
  g.items.map((i) => ({ ...i, group: g.id, groupName: g.name })),
);
export const F = Object.fromEntries(features.map((x) => [x.id, x]));

export interface Work {
  id: string;
  name: string;
  kind: "Game" | "Film" | "Scene" | "Sample";
  text: string;
  img: string;
  play?: string;
  src: string;
  clip?: string;
  shots?: string[];
  uses?: string[];
  controls?: string[][];
}
const s = (
  id: string,
  name: string,
  kind: Work["kind"],
  text: string,
  img: string,
  o: Omit<Work, "id" | "name" | "kind" | "text" | "img">,
): Work => ({ id, name, kind, text, img, ...o });
export const games: Work[] = [
  s(
    "oathbreaker",
    "Oathbreaker",
    "Game",
    "A sword fighting game in a vampire's castle. Get in over the walls or through the cellars, and face its lord in the great hall. It takes 10 to 20 minutes and needs a computer with a graphics card.",
    "radu",
    {
      play: "oathbreaker.html",
      src: "Oathbreaker",
      clip: "castle",
      shots: [
        "ob-pass",
        "ob-ward",
        "ob-crypt",
        "ob-duel",
        "ob-throne",
        "ob-ruins",
      ],
      uses: ["cloth", "destruction", "lights", "ai", "audio", "saves"],
      controls: [
        ["W A S D, mouse", "Walk and look"],
        ["Left button", "Strike, hold for a heavy blow"],
        ["Right button", "Guard, raise it in time to parry"],
        ["Space", "Step aside, climb"],
        ["Q", "Face a foe"],
        ["R", "Drink from a flask"],
        ["F", "Use, rest, read"],
      ],
    },
  ),
  s(
    "spanbreaker",
    "Spanbreaker",
    "Game",
    "Race five riders over a bridge for three laps while the machine under it tears the road apart. The game has lightning and one bright flash.",
    "spanbreaker",
    {
      play: "spanbreaker.html",
      src: "Spanbreaker",
      clip: "race",
      shots: ["b-poster", "b-awaken", "b-visor"],
      uses: ["reflections", "lens", "ui", "physics"],
      controls: [
        ["A and D", "Steer"],
        ["W and S", "Throttle and brake"],
        ["Space", "Boost, start the race"],
        ["C", "Look back"],
        ["V", "Change the camera"],
        ["R", "Restart"],
      ],
    },
  ),
  s(
    "bridge",
    "The Bridge Wakes",
    "Film",
    "A lone rider crosses a suspension bridge as a storm rolls in. The film is 75 seconds long and drawn live in the browser.",
    "b-poster",
    {
      play: "bridge-wakes.html",
      src: "BridgeWakes",
      shots: ["b-visor", "b-release", "b-jump", "b-roar"],
      uses: ["reflections", "fire", "lens"],
    },
  ),
  s(
    "touchdown",
    "Touchdown",
    "Film",
    "A tornado crosses a prairie town in five shots and 30 seconds. One wind field drives the funnel, the dust, the rain, the trees and every loose board.",
    "tornado",
    {
      src: "Touchdown",
      clip: "tornado",
      uses: ["weather", "destruction", "audio"],
    },
  ),
  s(
    "first-light",
    "First Light",
    "Scene",
    "A knight walks out of a misty forest, stops at the edge of a gorge and watches the sun come up over a waterfall.",
    "sunrise",
    {
      play: "armor.html",
      src: "FirstLight",
      clip: "Cloth",
      shots: ["forest", "gorge", "hero"],
      uses: ["cloth", "fur", "sky"],
    },
  ),
  s(
    "pelagic",
    "Pelagic",
    "Scene",
    "A reef manta swims through a coral garden. The camera follows six wingbeats in one 24-second loop.",
    "pelagic",
    {
      play: "pelagic.html",
      src: "Pelagic",
      clip: "Pelagic",
      uses: ["animation", "lens"],
    },
  ),
  s(
    "ornithopter",
    "Ornithopter",
    "Scene",
    "A clockwork dragonfly in a studio whose lights turn around it.",
    "ornithopter",
    {
      play: "ornithopter.html",
      src: "Ornithopter",
      clip: "Ornithopter",
      uses: ["materials", "lens"],
    },
  ),
  s(
    "clerestory",
    "Clerestory",
    "Scene",
    "A camera moves down a library aisle until the colors of the rose window appear.",
    "clerestory",
    { play: "clerestory.html", src: "Clerestory", uses: ["lens", "lights"] },
  ),
  s(
    "courtyard",
    "Courtyard",
    "Sample",
    "A small European square to walk, climb and look around in. One recorded route plays in daylight, at sunset and in rain with the same input.",
    "c-daylight-1860",
    {
      src: "Courtyard",
      clip: "day",
      shots: ["c-sunset-2003", "c-rain-1860", "c-dry-2240", "c-daylight-460"],
      uses: ["weather", "climbing", "bounce"],
    },
  ),
  s(
    "wilderness",
    "Wilderness",
    "Sample",
    "An 845 m walk through fir forest, a clearing and a wooded slope to a mountain ridge. The ground loads around the traveller.",
    "wild-path",
    {
      src: "Wilderness",
      shots: ["wild-meadow", "wild-slope", "wild-ridge"],
      uses: ["terrain", "seasons"],
    },
  ),
  s(
    "rain",
    "After the Rain",
    "Sample",
    "A walk down a wet cobbled street at night. The rain has put one lantern out, and you light it again.",
    "rain-street",
    {
      src: "AfterTheRain",
      shots: ["rain-lane", "rain-lamps", "rain-square"],
      uses: ["reflections", "lights", "weather"],
    },
  ),
  s(
    "ridgeway",
    "Ridgeway",
    "Sample",
    "A courier carries mail over seeded hills, and the errand takes a whole year.",
    "year-autumn",
    {
      src: "Ridgeway",
      clip: "year",
      shots: ["year-spring", "year-summer", "year-winter"],
      uses: ["terrain", "seasons"],
    },
  ),
  s(
    "outpost",
    "Outpost",
    "Sample",
    "Recover a medical case from a mountain station built from voxels.",
    "outpost",
    { src: "Outpost", uses: ["voxels", "input", "audio"] },
  ),
  s(
    "onsen",
    "Onsen",
    "Scene",
    "A snow monkey bathes in a hot spring for 25 seconds while the light walks around it.",
    "onsen",
    { src: "Onsen", clip: "onsen", uses: ["fur"] },
  ),
  s(
    "starfall",
    "Starfall",
    "Sample",
    "A 2D shooter. Clear two drone formations and destroy the Crown.",
    "starfall",
    { src: "Starfall", uses: ["sprites"] },
  ),
  s(
    "breakwater",
    "Breakwater",
    "Sample",
    "Sneak into a lighthouse harbor, steal a radio case and get back to your boat.",
    "breakwater",
    { src: "Breakwater", uses: ["ai"] },
  ),
  s(
    "tidewater",
    "Tidewater",
    "Sample",
    "Crates wait behind a boom at the top of a river. A boat lies stranded on the beach until the tide comes in.",
    "tide-boat",
    {
      src: "Tidewater",
      clip: "Water",
      shots: ["tide-half", "tide-under", "tide-buoy"],
      uses: ["water", "physics"],
    },
  ),
  s(
    "overland",
    "Overland",
    "Sample",
    "A pickup hauls six loose crates from a quarry to a yard. Nothing ties the load down.",
    "overland",
    { src: "Overland", clip: "Vehicle", uses: ["physics"] },
  ),
  s(
    "crosstown",
    "Crosstown",
    "Sample",
    "Carry a parcel through a busy town with 84 vehicles and 190 people. The cars brake for you.",
    "crosstown",
    { src: "Crosstown", uses: ["traffic"] },
  ),
  s(
    "lamplighter",
    "Lamplighter",
    "Scene",
    "A brass lantern swings across a courtyard and sweeps the shadow of a railing over the cobblestones.",
    "lamplighter",
    { src: "Lamplighter", uses: ["lights"] },
  ),
  s(
    "glasshouse",
    "Glasshouse",
    "Scene",
    "A brass sphere turns in a tropical conservatory.",
    "glasshouse",
    { src: "Glasshouse", uses: ["materials", "lens"] },
  ),
  s(
    "footlight",
    "Footlight",
    "Scene",
    "An old seafarer in a knitted cap tells an 18-second story to the front row.",
    "face-1",
    {
      src: "Footlight",
      clip: "face",
      shots: ["face-3", "face-5", "face-9"],
      uses: ["faces"],
    },
  ),
  s(
    "kopje",
    "Kopje",
    "Scene",
    "Fifteen stones from one photo scan, 1.47 million triangles together.",
    "kopje",
    { src: "Kopje", uses: ["scans"] },
  ),
];
export const G = Object.fromEntries(games.map((x) => [x.id, x]));
export const playUrl = (g: Work) =>
  g.play ?? `${REPO}/tree/main/samples/${g.src}`;
export const playLabel = (g: Work) =>
  g.play
    ? g.kind === "Film"
      ? "Watch"
      : g.kind === "Game"
        ? "Play in the browser"
        : "Open in the browser"
    : "View the source";

export const modules = (
  [
    [
      "Core",
      "Ticks, replay, physics, character movement, navigation, AI and voxels",
    ],
    ["Game", "The Game class, sessions, assets, audio, saves and multiplayer"],
    [
      "Rendering",
      "Scenes, cameras, materials, lighting, animation, particles and UI",
    ],
    ["Graphics", "The WebGPU renderer shared by desktop and browser"],
    ["Platform", "Desktop windows, input, gamepads and audio output"],
    ["Headless", "Runs a game on a CPU without a screen"],
    ["Native", "Runs a game on the desktop"],
    ["Web", "Runs a game in the browser"],
    ["Cli", "The mantis command and its MCP server"],
  ] as const
).map(([name, text]) => ({
  name,
  text,
  url: `${REPO}/tree/main/src/Mantis.${name}`,
}));

export const install: { t: string; p: string; code?: string }[] = [
  {
    t: "Install the .NET 11 SDK",
    p: `Then download <a href="${RELEASE}">Mantis ${VERSION}</a>, check the ZIP against its SHA-256 and extract it.`,
  },
  {
    t: "Install the tool",
    p: "Run this in the extracted folder.",
    code: `dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version ${VERSION}`,
  },
  {
    t: "Create a game and play it",
    p: "<code>new</code> writes a small playable game to <code>MyGame/Game.cs</code>. <code>--watch</code> reloads assets as you edit them.",
    code: "./tools/mantis new MyGame\n./tools/mantis play --project MyGame --watch",
  },
  {
    t: "Export it",
    p: "The desktop build runs on its own. The web build is a folder for any static host.",
    code: "./tools/mantis export desktop --project MyGame --out desktop\n./tools/mantis export web --project MyGame --out web",
  },
];
export const agentConfig = `[mcp_servers.mygame]
command = "/absolute/path/to/kit/tools/mantis"
args = ["mcp", "--project", "/absolute/path/to/kit/MyGame"]
cwd = "/absolute/path/to/kit"`;
export const agentPrompt =
  "Read AGENTS.md in MyGame. Check the project through MCP. Run with seed 17 and verification enabled. Inspect duck-1 at tick 15. Change RescueRange from 1 to 2 and run again on the same server. Compare the two runs and explain the first difference.";

export const releases = (
  [
    [
      "0.4.0-beta.13",
      "27 December 2026",
      [
        "Cars that follow traffic lights and stop for pedestrians in Crosstown",
        "Split-screen play for up to four people and online rooms for desktop and browser players",
        "Rewind, instant replays and photo mode",
        "Soft bodies that spring back and solids that break into pieces",
        "Guides and playable examples in the installed tool",
      ],
    ],
    [
      "0.4.0-beta.12",
      "23 December 2026",
      [
        "Oathbreaker, a sword fighting game in a vampire's castle",
        "Live bounce light that follows walls, lamps and moving objects",
        "A cinematic timeline that players can skip",
        "Facial animation and dialogue mouths",
        "Seasons in which leaves turn, fall and sprout again",
      ],
    ],
    [
      "0.4.0-beta.11",
      "22 December 2026",
      [
        "Spanbreaker, a race across the bridge of the film",
        "Mesh and texture detail that streams within memory budgets",
        "Levels of detail that blend on terrain and plants",
        "Cheaper reflections, rain fog and lamp glow",
      ],
    ],
    [
      "0.4.0-beta.10",
      "22 December 2026",
      [
        "Ready-made fire, smoke, explosions, sparks and dust",
        "One wind through plants, rain and smoke",
        "Rain and snow that stop at roofs",
        "Crash reports, and play that goes on through sound errors",
        "Frame traces that name the cause of a slow frame",
      ],
    ],
    [
      "0.4.0-beta.9",
      "22 December 2026",
      [
        "Navigation meshes and crowds",
        "Hinges, springs, ropes and joint limits",
        "Full-body IK and foot placement",
        "Breakable structures",
        "Seeded heightmap terrain",
        "Baked indirect light",
      ],
    ],
    [
      "0.4.0-beta.7",
      "21 December 2026",
      [
        "Rigid bodies",
        "Climbing, ledge hangs and mantles",
        "Animation state machines and blend spaces",
        "Camera rigs that avoid walls",
      ],
    ],
    [
      "0.4.0-beta.6",
      "21 December 2026",
      [
        "The Bridge Wakes, a film drawn in real time",
        "Scenes that the GPU culls by itself",
        "Asset checks and hot reload for games with their own main loop",
      ],
    ],
    [
      "0.4.0-beta.5",
      "20 December 2026",
      [
        "Rain, snow, wet surfaces and lightning",
        "Temporal anti-aliasing",
        "Render debug captures and pixel tracing",
        "Projected decals",
        "Exposure, grading, depth of field and motion blur",
      ],
    ],
    [
      "0.4.0-beta.4",
      "18 December 2026",
      [
        "Surface shaders written by the project",
        "First Light",
        "Object picking and camera bookmarks",
        "Up to 1,024 local lights",
      ],
    ],
  ] as [string, string, string[]][]
).map(([v, date, items]) => ({
  v,
  date,
  items,
  url: `${REPO}/releases/tag/v${v}`,
}));
export const roadmap = (
  [
    [
      "Gameplay",
      [
        [562, "Soft bodies that squash and spring back"],
        [557, "Cut and break any solid object, more than once"],
        [555, "Two to four players on one screen"],
        [556, "Dialogue, subtitles and translations"],
        [553, "A 2D kit with tile maps, 2D physics and 2D lights"],
        [552, "Rewind play, with instant replays and ghosts"],
      ],
    ],
    [
      "Worlds",
      [
        [561, "Dungeons, towns and rooms from a seed"],
        [554, "Smooth caves and overhangs that players can dig"],
        [558, "Sand, snow and mud that slide and hold ruts"],
        [541, "Water that falls, fills hulls and carries swimmers"],
        [544, "Clouds with real three-dimensional shapes"],
      ],
    ],
    [
      "Characters",
      [
        [540, "Simulated hair, and cloth that does not pass through itself"],
        [539, "Agents that jump, climb and hear around corners"],
        [549, "Characters that walk on and against any geometry"],
      ],
    ],
    [
      "Rendering",
      [
        [264, "Very dense meshes, streamed in clusters"],
        [265, "Optional hardware ray tracing"],
        [543, "Lamp shadows through fog, and shadows from smoke"],
        [559, "Real places captured as Gaussian splats"],
      ],
    ],
    ["Networking", [[538, "One game played together from several browsers"]]],
  ] as [string, [number, string][]][]
).map(([area, items]) => ({
  area,
  items: items.map(([n, t]) => ({ n, t, url: `${REPO}/issues/${n}` })),
}));
