// Everything the site says about the engine: features, samples, releases and plans.
export const REPO = "https://github.com/TorstenDittmann/mantis";
export const VERSION = "0.4.0-beta.14";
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
        "Waves, tides, rivers and waterfalls. Crates float, hulls fill and characters swim, and the view works from below too.",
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
        "caves",
        "Caves",
        "Smooth tunnels, overhangs and floating islands that players can dig and fill.",
        "deepglow",
        "caves",
      ),
      f(
        "loose-ground",
        "Sand, snow and mud",
        "Wheels and feet sink in and push it aside. It piles up, slides where it is steep and keeps its ruts.",
        "slipface-ruts",
        "loose-ground",
      ),
      f(
        "levels",
        "Levels from a seed",
        "Dungeons, towns and tile layouts. Every room, key and exit is checked to be within reach.",
        "castellan",
        "levels",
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
        "clouds",
        "Fog and clouds",
        "Clouds with depth that shadow the ground, fog that lamps shine through, and shafts of sunlight.",
        "clouds-day",
        "atmosphere",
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
        "Sun shadows in cascades, area lights, and point lights and spotlights that cast shadows of their own, also through fog.",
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
        "Wet streets and polished metal reflect the scene. Floor mirrors also show what is outside the picture.",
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
        "2D games",
        "Tile maps, sprite clips, 2D physics and lamps with shadows. Imports from Aseprite, Tiled and LDtk.",
        "emberdeep",
        "2d",
      ),
      f(
        "split-screen",
        "Split screen",
        "Two to four players at one screen, each with their own controls, view and interface.",
        "kerfuffle",
        "split-screen",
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
        "Light shines through ears and fur from behind. Long hair moves and collides, and distant characters use cheaper versions.",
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
        "Behavior trees, sight, and hearing around corners. A replay shows why a guard changed its mind.",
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
        "soft-bodies",
        "Soft bodies",
        "Jelly, tires and creatures that squash, keep their volume and spring back.",
        "gloop",
        "soft-bodies",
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
        "cutting",
        "Cutting",
        "Slice a solid with a blade or break it with a hard hit, then cut the pieces again.",
        "halves",
        "cutting",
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
        "Steps, ramps, moving platforms and rough geometry, with climbing, hanging and mantling.",
        "c-daylight-460",
        "physics",
        { anchor: "climb-hang-and-mantle" },
      ),
      f(
        "rewind",
        "Rewind",
        "Go back a few seconds and play on, watch an instant replay, race a ghost or stop the world for a photo.",
        "switchback",
        "rewind",
      ),
      f(
        "game-feel",
        "Game feel",
        "Camera shake, hit stop, slow motion, easing and springs that repeat exactly in a replay.",
        "haymaker",
        "game-feel",
      ),
      f(
        "network",
        "Multiplayer",
        "Browser and desktop players share online rooms. A server decides, and each client predicts its own moves.",
        "boules",
        "online",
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
        "dialogue",
        "Dialogue and translations",
        "Conversations with choices and conditions, subtitles, and warnings for missing texts.",
        "nightcap-japanese",
        "dialogue",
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
        "playtest",
        "Playtests",
        "One command plays the whole game and reports flicker, broken sound, slow spots and a stuck player.",
        "playtest",
        "playtest",
      ),
      f(
        "passes",
        "Render passes",
        "Capture color, normals, depth, shadows and more, and ask which object drew a pixel.",
        "b-normals",
        "render-debug",
      ),
      f(
        "debug-drawing",
        "Debug drawing",
        "Show colliders, joints, routes, sight cones and sounds over any frame.",
        "debug",
        "debug-drawing",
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
        "shapes",
        "Shapes from code",
        "Capsules, pipes, bowls and solid text, each with a collider that fits.",
        "marble-run",
        "shapes",
      ),
      f(
        "ship",
        "Export",
        "Desktop builds for Windows, macOS and Linux, a package for the Xbox app on PC, and a static site for the browser.",
        "threshold",
        "shipping",
      ),
      f(
        "phones",
        "Android and iOS",
        "The same game as an app with touch controls. Tested in an emulator and a simulator so far, not yet on a real phone.",
        "phone",
        "phones",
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
    "night-parade",
    "Night Parade",
    "Game",
    "You hunt yokai on a painted island in old Japan, with a sword, a bow and a dog that finds the trail. Track a giant ape, work out what it is and decide how it ends. The game is still in progress.",
    "night-parade",
    {
      src: "NightParade",
      shots: [
        "night-parade-street",
        "night-parade-satori",
        "night-parade-armour",
        "night-parade-gate",
        "night-parade-snow-town",
        "night-parade-grave",
      ],
      uses: ["seasons", "weather", "ai", "audio"],
    },
  ),
  s(
    "madness",
    "At the Mountains of Madness",
    "Game",
    "Lovecraft's whole story as a first-person horror game in fourteen chapters. Row, drill, fly, climb and run from Ross Island to the city behind the mountains and back.",
    "madness",
    {
      play: "https://wise-fish-163f.yeet.page",
      src: "Madness",
      uses: ["ai", "fur", "dialogue", "audio"],
    },
  ),
  s(
    "hush",
    "Hush",
    "Game",
    "Men with lanterns break into a dark house, and you are what lives there. Crawl over walls and ceilings, put out their lights and take them one by one.",
    "hush",
    { src: "Hush", uses: ["ai", "lights", "audio"] },
  ),
  s(
    "expedition",
    "The Expedition",
    "Game",
    "Climb through a snowstorm and up a scanned cliff to a flag above the clouds. The camera comes close to the climber's face, and you can take over at any moment.",
    "expedition-climb",
    {
      play: "https://clever-wind-a632.yeet.page",
      src: "Expedition",
      shots: ["expedition-ridge", "expedition-face", "expedition-flag"],
      uses: ["climbing", "cloth", "faces", "scans"],
    },
  ),
  s(
    "storm",
    "The Storm",
    "Game",
    "Carry a case of medicine over 170 m of deck on a container ship in a hurricane. Hold on when a wave comes.",
    "storm",
    {
      play: "https://cool-tree-72cd.yeet.page",
      src: "Storm",
      shots: ["storm-bridge"],
      uses: ["water", "weather", "physics"],
    },
  ),
  s(
    "kerfuffle",
    "Kerfuffle",
    "Game",
    "A kart race around the tomatoes for one to four players at one screen. Friends can join in the middle of a lap.",
    "kerfuffle",
    { src: "Kerfuffle", uses: ["split-screen", "physics"] },
  ),
  s(
    "switchback",
    "Switchback",
    "Game",
    "A stunt race on a deck high above a desert, with jumps, a spiral and a loop. After a mistake, go back a few seconds and try again.",
    "switchback",
    { src: "Switchback", uses: ["rewind", "physics"] },
  ),
  s(
    "holdfast",
    "Holdfast",
    "Game",
    "Climb to the bell of a clock tower while it falls apart.",
    "holdfast",
    { src: "Holdfast", uses: ["climbing", "physics"] },
  ),
  s(
    "deepglow",
    "Deepglow",
    "Game",
    "Dig through a glowing cave, find the three hearts of the mountain and bring them back to the lift.",
    "deepglow",
    { src: "Deepglow", uses: ["caves", "lights", "water"] },
  ),
  s(
    "slipface",
    "Slipface",
    "Game",
    "Drive the last truck of the year over dunes, a drying lake and a snowy pass. Let air out of the tires on sand, and dig when it is stuck.",
    "slipface-dunes",
    {
      src: "Slipface",
      shots: ["slipface-sand", "slipface-ruts", "slipface-camp"],
      uses: ["loose-ground", "terrain", "physics"],
    },
  ),
  s(
    "emberdeep",
    "Emberdeep",
    "Game",
    "A 2D platformer in a mine that has gone dark. Light six braziers before your torch burns down.",
    "emberdeep",
    { src: "Emberdeep", uses: ["sprites"] },
  ),
  s(
    "halves",
    "Halves",
    "Game",
    "One sword against fruit, statues and a stone gate. Cut everything exactly in half.",
    "halves",
    { src: "Halves", uses: ["cutting"] },
  ),
  s(
    "gloop",
    "Gloop",
    "Game",
    "Raspberry jelly wants out of the plumbing and onto a plate. It is wider than the pipes, so it has to squeeze.",
    "gloop",
    { src: "Gloop", uses: ["soft-bodies"] },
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
    "metropolis",
    "The Metropolis",
    "Sample",
    "An evening trip through a city, on foot over a crowded crossing and by scooter to the waterfront. It plays like a film until you press a key.",
    "metropolis",
    {
      src: "Metropolis",
      shots: ["metropolis-avenue", "metropolis-skyline"],
      uses: ["traffic", "lights", "reflections"],
    },
  ),
  s(
    "boules",
    "Boules",
    "Sample",
    "A round of boules on a gravel lane, alone or online with up to three other people. The closest one to the jack wins.",
    "boules",
    { src: "Boules", shots: ["boules-lane"], uses: ["network", "physics"] },
  ),
  s(
    "castellan",
    "Castellan",
    "Sample",
    "A new castle for every seed, with a village at its gate, two keys in its keep and a crown on its highest floor.",
    "castellan",
    { src: "Castellan", uses: ["levels"] },
  ),
  s(
    "nightcap",
    "Nightcap",
    "Sample",
    "A traveller with two coins needs a room that costs three. Talk to the innkeeper in English, German or Japanese.",
    "nightcap-night",
    {
      src: "Nightcap",
      shots: ["nightcap-talk", "nightcap-german", "nightcap-japanese"],
      uses: ["dialogue", "faces"],
    },
  ),
  s(
    "gauntlet",
    "Gauntlet",
    "Sample",
    "An explorer crosses a corridor of gates, lasers and swinging blades.",
    "gauntlet-laser",
    {
      src: "Gauntlet",
      shots: ["gauntlet-plate", "gauntlet-block", "gauntlet-exit"],
      uses: ["physics"],
    },
  ),
  s(
    "marble-run",
    "Marble Run",
    "Sample",
    "Eight marbles race through a coil, down stairs, around a bowl and through a glass pipe. The track is built from code.",
    "marble-run",
    { src: "MarbleRun", uses: ["shapes", "physics"] },
  ),
  s(
    "haymaker",
    "Haymaker",
    "Sample",
    "One sword cut through a roll of straw, shown plain and then with every effect.",
    "haymaker",
    { src: "Haymaker", uses: ["game-feel"] },
  ),
  s(
    "kerbside",
    "Kerbside",
    "Scene",
    "A taxi calls at a hotel after the rain. The camera looks down, and the taxi shows only in the puddle and the polished stone.",
    "kerbside",
    { src: "Kerbside", uses: ["reflections"] },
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

const RAW = "https://raw.githubusercontent.com/TorstenDittmann/mantis/main";
export const installUnix = `curl -fsSL ${RAW}/install.sh | sh`;
export const installWindows = `irm ${RAW}/install.ps1 | iex`;
export const install: {
  t: string;
  p: string;
  code?: string;
  more?: { p: string; code?: string }[];
}[] = [
  {
    t: "Install the .NET 11 SDK",
    p: 'Get it <a href="https://dotnet.microsoft.com/download/dotnet/11.0">from Microsoft</a>, or run <code>mise use -g dotnet@11</code> if you use mise.',
  },
  {
    t: "Install Mantis",
    p: "On macOS and Linux, run this in any folder.",
    code: installUnix,
    more: [
      { p: "On Windows, run this in PowerShell.", code: installWindows },
      {
        p: `Both fetch the newest release from <a href="${REPO}/releases">GitHub</a>, check it and put <code>mantis</code> on your PATH. Run the same command again to update. You can also <a href="guide-beta-start.html#install-with-mise">install with mise</a>.`,
      },
    ],
  },
  {
    t: "Create a game and play it",
    p: "<code>new</code> writes a small playable game to <code>MyGame/Game.cs</code>. <code>--watch</code> reloads assets as you edit them. For a plain base instead, add <code>--template</code> with <code>first-person</code>, <code>third-person</code>, <code>platformer</code>, <code>top-down</code> or <code>driving</code>.",
    code: "mantis new MyGame\nmantis play --project MyGame --watch",
  },
  {
    t: "Export it",
    p: "The desktop build runs on its own. The web build is a folder for any static host.",
    code: "mantis export desktop --project MyGame --out desktop\nmantis export web --project MyGame --out web",
  },
];
// The same prompt is in docs/beta-start.md. tests/install.cs compares the two.
export const setupPrompt = `Set up Mantis, a C# game engine, on this computer and make a first game with it.

1. Run \`dotnet --list-sdks\`. If no 11.x SDK is listed, install the .NET 11 SDK: with \`mise use -g dotnet@11\` if I use mise, otherwise from https://dotnet.microsoft.com/download/dotnet/11.0. Ask me before anything that needs administrator rights.
2. Install the \`mantis\` command. On macOS and Linux run \`curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh\`. In PowerShell on Windows run \`irm https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.ps1 | iex\`. If it says that it changed the PATH, use the new PATH for your next commands too.
3. Run \`mantis doctor --json\`. Go on when \`ready\` is true, otherwise fix what it reports.
4. Ask me for a name and whether I want the small duck rescue game or a plain base: first-person, third-person, platformer, top-down or driving. Create it with \`mantis new NAME\`, plus \`--template BASE\` for a plain base.
5. Read NAME/AGENTS.md, then run \`mantis check --project NAME\`.
6. Add a local MCP server called mantis to your own settings, unless the project already has one. Its command is \`mantis\` and its arguments are \`mcp\`, \`--project\` and the absolute path of the game. Tell me if I have to restart you to load it.
7. Tell me that \`mantis play --project NAME --watch\` starts the game, and ask what we should build. Look things up with \`mantis docs\`.`;
export const agentConfig = `[mcp_servers.mygame]
command = "/absolute/path/to/kit/tools/mantis"
args = ["mcp", "--project", "/absolute/path/to/kit/MyGame"]
cwd = "/absolute/path/to/kit"`;
export const agentPrompt =
  "Read AGENTS.md in MyGame. Check the project through MCP. Run with seed 17 and verification enabled. Inspect duck-1 at tick 15. Change RescueRange from 1 to 2 and run again on the same server. Compare the two runs and explain the first difference.";

export const releases = (
  [
    [
      "0.4.0-beta.14",
      "27 December 2026",
      [
        "Night Parade, a yokai hunter on a painted island, still in progress",
        "Terrain and plants that prepare in small steps during play",
        "Fewer shader builds in the middle of play",
        "Clouds, rain, snow and smoke in brush strokes, and a Milky Way",
        "Far trees that keep the color of near ones",
      ],
    ],
    [
      "0.4.0-beta.13",
      "27 December 2026",
      [
        "At the Mountains of Madness, a horror game in fourteen chapters, and more than 20 other new games and samples",
        "Split-screen play for up to four people and online rooms for desktop and browser players",
        "A 2D kit with tile maps, physics and lamps",
        "Caves to dig, ground that holds ruts, and levels from a seed",
        "Rewind, instant replays and photo mode",
        "Soft bodies that spring back and solids that break into pieces",
        "Dialogue, subtitles and translations",
        "Android and iOS apps",
        "Playtests, guides and playable examples in the installed tool",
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
      "Rendering",
      [
        [560, "Clear coats, patterned lamps and lens flares"],
        [266, "Better reconstruction from lower resolutions"],
        [1650, "Cheaper fog in scenes with many lamps"],
      ],
    ],
    [
      "Large worlds",
      [
        [1647, "Terrain and plants that stream without long frames"],
        [1646, "Culling on the GPU for mirrors and extra cameras"],
        [1648, "Fewer shader variants and stalls between scenes"],
      ],
    ],
    [
      "Platforms",
      [
        [1649, "Fewer calls between WebAssembly and WebGPU"],
        [241, "Exported builds tried on each operating system"],
        [202, "Results from real controllers, sound devices and screens"],
      ],
    ],
  ] as [string, [number, string][]][]
).map(([area, items]) => ({
  area,
  items: items.map(([n, t]) => ({ n, t, url: `${REPO}/issues/${n}` })),
}));
