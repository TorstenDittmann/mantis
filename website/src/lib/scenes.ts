export const scenes = [
  {
    slug: "oathbreaker",
    name: "Oathbreaker",
    poster: "images/oathbreaker.webp",
    alt: "Radu spreads his cloak like red wings under a stained glass rose window",
    feature: "Sword fighting game",
    description:
      "Get into a vampire's castle over the walls or through the cellars, and face its lord in the great hall. It takes 10 to 20 minutes and needs a computer with a graphics card.",
    computer: true,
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
  {
    slug: "spanbreaker",
    name: "Spanbreaker",
    poster: "images/spanbreaker.webp",
    alt: "A red motorcycle rides at a giant mechanical mantis that stands over a broken bridge",
    feature: "Motorcycle racing game",
    description:
      "Race five riders over the bridge from The Bridge Wakes for three laps, while the machine under it tears the road apart. The game has lightning and one bright flash.",
    computer: false,
    controls: [
      ["A and D", "Steer"],
      ["W and S", "Throttle and brake"],
      ["Space", "Boost, start the race"],
      ["C", "Look back"],
      ["V", "Change the camera"],
      ["R", "Restart"],
    ],
  },
  {
    slug: "bridge-wakes",
    name: "The Bridge Wakes",
    poster: "images/bridge/poster.webp",
    feature: "Real-time film · 75 seconds",
    description:
      "Follow a lone rider across a suspension bridge as a storm rolls in.",
  },
  {
    slug: "armor",
    name: "First Light",
    poster: "public/first-light.jpg",
    feature: "Armor, cloth and waterfalls",
    description:
      "Walk with the knight through the forest to the falls and watch the sun rise over the gorge.",
  },
  {
    slug: "pelagic",
    name: "Pelagic",
    poster: "images/Pelagic.webp",
    feature: "Skeletal animation",
    description: "Blend two swim cycles on a skinned manta ray.",
  },
  {
    slug: "ornithopter",
    name: "Ornithopter",
    poster: "images/Ornithopter.webp",
    feature: "Image-based lighting",
    description: "A rotating HDR environment lights polished brass and enamel.",
  },
  {
    slug: "clerestory",
    name: "Clerestory",
    poster: "images/Clerestory.webp",
    feature: "HDR exposure",
    description: "Watch tone mapping preserve detail as exposure changes.",
  },
] as const;
export type Scene = (typeof scenes)[number];
