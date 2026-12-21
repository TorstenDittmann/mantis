export const scenes = [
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
    poster: "images/first-light.jpg",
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
