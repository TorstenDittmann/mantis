import { asset } from '$app/paths';

export const GH = 'https://github.com/TorstenDittmann/mantis';
export const BETA = `${GH}/blob/main/docs/beta-start.md`;
export const DOCS = `${GH}/tree/main/docs`;
export const AGENTS = `${GH}/blob/main/docs/agents.md`;
export const RELEASE = `${GH}/releases/tag/v0.4.0-beta.4`;

export type Demo = {
	id: string;
	image: string;
	/** Live WebGL 2 build. Missing when the scene has no hosted build yet. */
	url?: string;
	alt: string;
};

/** First Light is filled in once its browser build is hosted. */
export const FIRST_LIGHT_URL = 'https://cool-storm-df7e.yeet.page/index.html';

export const demos: Record<string, Demo> = {
	firstlight: {
		id: 'firstlight',
		image: 'firstlight',
		url: FIRST_LIGHT_URL || undefined,
		alt: 'A knight walks through a misty forest at sunrise'
	},
	crossing: {
		id: 'crossing',
		image: 'crossing',
		url: 'https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html',
		alt: 'A courier crosses a stone bridge'
	},
	outpost: {
		id: 'outpost',
		image: 'outpost',
		url: 'https://brilliant-wind-f8de.yeet.page/outpost-973caa09d85c/index.html',
		alt: 'A first-person view of a snowy mountain station'
	},
	arcade: {
		id: 'arcade',
		image: 'starfall',
		url: 'https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/index.html',
		alt: 'An arcade shooter with waves of drones'
	},
	pelagic: {
		id: 'pelagic',
		image: 'pelagic',
		url: 'https://wise-sun-d2e7.yeet.page/pelagic-7dcfe1c9e2fa/index.html',
		alt: 'A manta swims over a coral reef'
	},
	ornithopter: {
		id: 'ornithopter',
		image: 'ornithopter',
		url: 'https://bright-fish-669f.yeet.page/ornithopter-78bce282c524/index.html',
		alt: 'A brass dragonfly with enamel wings'
	},
	clerestory: {
		id: 'clerestory',
		image: 'clerestory',
		url: 'https://genius-cat-a829.yeet.page/clerestory-386063043b4e/index.html',
		alt: 'A rose window lights a vaulted library'
	},
	glasshouse: {
		id: 'glasshouse',
		image: 'glasshouse',
		url: 'https://brilliant-fish-bffc.yeet.page/glasshouse-83a713e3236c/index.html',
		alt: 'A brass armillary in a glass conservatory'
	},
	lamplighter: {
		id: 'lamplighter',
		image: 'lamplighter',
		url: 'https://wise-moon-9793.yeet.page/lamplighter-9a90fe96a7e4/index.html',
		alt: 'A lantern over a moonlit courtyard'
	},
	threshold: {
		id: 'threshold',
		image: 'threshold',
		url: 'https://learned-dog-9eee.yeet.page/threshold-dae13d7343c2/index.html',
		alt: 'A carved blue door under a stone arch'
	},
	astrolabe: {
		id: 'astrolabe',
		image: 'astrolabe',
		url: 'https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html',
		alt: 'A gilded clockwork solar system'
	},
	foundry: {
		id: 'foundry',
		image: 'foundry',
		url: 'https://intelligent-storm-d402.yeet.page/foundry-797683985be2/index.html',
		alt: 'Metal, marble and wood spheres'
	},
	verdigris: { id: 'verdigris', image: 'verdigris', alt: 'Polished and weathered copper urns' },
	meridian: { id: 'meridian', image: 'meridian', alt: 'Pergola slats cast striped shadows' },
	gaslight: { id: 'gaslight', image: 'gaslight', alt: 'Colored lamps line a night market street' },
	breach: { id: 'breach', image: 'breach', alt: 'A breach in a fortified gatehouse' }
};

export type Feature = { demo: string; title: string; caption: string };

/** Each screenshot shows one engine feature. Scenes are not named. */
export const features: Feature[] = [
	{ demo: 'firstlight', title: 'Cinematics', caption: 'Hair, cloth, water and mist, all moving.' },
	{ demo: 'outpost', title: 'First-person games', caption: 'Character physics and editable voxels.' },
	{ demo: 'arcade', title: '2D and 3D', caption: 'Switch cameras in the same game.' },
	{ demo: 'clerestory', title: 'HDR rendering', caption: 'Bright colors survive exposure changes.' },
	{ demo: 'pelagic', title: 'Skeletal animation', caption: 'Rigged models with blended clips.' },
	{ demo: 'threshold', title: 'glTF import', caption: 'Blender scenes keep their materials.' },
	{ demo: 'lamplighter', title: 'Lights and shadows', caption: 'Point and spot lights cast shadows.' },
	{ demo: 'foundry', title: 'PBR materials', caption: 'Metal, marble and wood from one shader.' },
	{ demo: 'glasshouse', title: 'Translucent glass', caption: 'Glass, foliage and sunlight.' },
	{ demo: 'astrolabe', title: 'Models from text', caption: 'Your agent writes the model, not just the code.' },
	{ demo: 'ornithopter', title: 'Environment lighting', caption: 'Reflections on polished metal.' },
	{ demo: 'verdigris', title: 'Surface shaders', caption: 'Program a copper patina.' },
	{ demo: 'gaslight', title: 'Hundreds of lights', caption: 'A street lit by colored lamps.' },
	{ demo: 'meridian', title: 'Sun shadows', caption: 'Stable shadows at noon.' },
	{ demo: 'breach', title: 'Destructible walls', caption: 'Collision follows the geometry.' }
];

export const img = (name: string) => asset(`images/${name}.webp` as Parameters<typeof asset>[0]);
