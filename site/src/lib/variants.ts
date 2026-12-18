export type Hero =
	| 'split' // text beside a live demo
	| 'theater' // wide live demo above the text
	| 'backdrop' // live demo fills the hero behind the text
	| 'centered' // centered text, wide demo below
	| 'collage' // text beside a mosaic of screenshots
	| 'marquee' // centered text over a moving strip of screenshots
	| 'code' // text beside Game.cs
	| 'chat' // text beside an agent conversation
	| 'giant' // very large headline, three screenshots
	| 'wordmark'; // just the name over a full-bleed demo

export type Layout = 'bento' | 'grid' | 'strip' | 'rows' | 'gallery';

export type Theme = 'green' | 'teal' | 'light' | 'paper' | 'midnight' | 'mono' | 'brass' | 'violet';
export type Font = 'system' | 'geist' | 'serif' | 'mono';

export type Variant = {
	name: string;
	theme: Theme;
	font: Font;
	hero: Hero;
	heroDemo: string;
	layout: Layout;
	agent: boolean;
	kicker: string;
	headline: string;
	sub: string;
};

const sub = {
	core: 'An open-source C# engine with no editor. Your agent writes the game, runs it and checks the result.',
	noEditor: 'Mantis has no editor. Everything is code, so your agent can build, run and test the whole game.',
	ask: 'Ask Claude Code, Cursor or Codex for a game. Mantis gives them what they need to build and test it.',
	places: 'Your agent writes C#. Mantis runs it on desktop and in the browser.',
	short: 'Open-source C# engine. No editor. Runs on desktop and in the browser.'
};

export const variants: Variant[] = [
	{ name: 'Split, live', theme: 'green', font: 'system', hero: 'split', heroDemo: 'firstlight', layout: 'bento', agent: true,
		kicker: 'Game engine for the agentic era', headline: 'Build games with your coding agent.', sub: sub.core },
	{ name: 'Theater', theme: 'mono', font: 'geist', hero: 'theater', heroDemo: 'firstlight', layout: 'bento', agent: true,
		kicker: '', headline: 'The game engine your agent can use.', sub: sub.noEditor },
	{ name: 'Backdrop', theme: 'green', font: 'geist', hero: 'backdrop', heroDemo: 'firstlight', layout: 'bento', agent: false,
		kicker: 'Open-source C# game engine', headline: 'A game engine for coding agents.', sub: sub.ask },
	{ name: 'Centered', theme: 'teal', font: 'geist', hero: 'centered', heroDemo: 'crossing', layout: 'bento', agent: true,
		kicker: 'Game engine for the agentic era', headline: 'Make games by asking for them.', sub: sub.places },
	{ name: 'Collage', theme: 'midnight', font: 'system', hero: 'collage', heroDemo: 'outpost', layout: 'grid', agent: true,
		kicker: 'Mantis', headline: 'Games, written by agents.', sub: sub.core },
	{ name: 'Marquee', theme: 'mono', font: 'mono', hero: 'marquee', heroDemo: 'firstlight', layout: 'strip', agent: false,
		kicker: 'mantis', headline: 'Games, built by agents.', sub: sub.short },
	{ name: 'Code first', theme: 'teal', font: 'geist', hero: 'code', heroDemo: 'arcade', layout: 'bento', agent: true,
		kicker: 'Open-source C# game engine', headline: 'No editor. Just code and an agent.', sub: 'A game is a folder of C# files. Your agent edits them, runs the game and tells you what changed.' },
	{ name: 'Chat first', theme: 'violet', font: 'system', hero: 'chat', heroDemo: 'firstlight', layout: 'bento', agent: false,
		kicker: 'Game engine for the agentic era', headline: 'Describe the game. Your agent builds it.', sub: 'Mantis ships an MCP server, so your agent can build, run and test the game without an editor.' },
	{ name: 'Giant type', theme: 'green', font: 'system', hero: 'giant', heroDemo: 'firstlight', layout: 'bento', agent: false,
		kicker: '', headline: 'Games your agent can build.', sub: sub.short },
	{ name: 'Paper', theme: 'paper', font: 'serif', hero: 'split', heroDemo: 'threshold', layout: 'rows', agent: true,
		kicker: 'A game engine for the agentic era', headline: 'Let your agent make the game.', sub: 'An open-source C# engine without an editor, so the whole game is code your agent can read and change.' },
	{ name: 'Light', theme: 'light', font: 'geist', hero: 'centered', heroDemo: 'firstlight', layout: 'grid', agent: true,
		kicker: 'Open-source C# game engine', headline: 'Game development, handed to your agent.', sub: 'Your agent writes the code, runs the game and checks the result. You decide what to build.' },
	{ name: 'Brass', theme: 'brass', font: 'serif', hero: 'backdrop', heroDemo: 'clerestory', layout: 'rows', agent: false,
		kicker: 'Mantis', headline: 'An engine agents can test.', sub: 'Mantis runs the game without a screen, so your agent can play it, check it and fix it before you look.' },
	{ name: 'Agents named', theme: 'teal', font: 'geist', hero: 'split', heroDemo: 'pelagic', layout: 'bento', agent: true,
		kicker: 'Works with Claude Code, Cursor and Codex', headline: 'Built for coding agents.', sub: 'Point your agent at a Mantis project. It can build the game, run it and compare two versions.' },
	{ name: 'Prompt to playable', theme: 'violet', font: 'geist', hero: 'theater', heroDemo: 'outpost', layout: 'strip', agent: true,
		kicker: 'Game engine for the agentic era', headline: 'From prompt to playable.', sub: 'Ask for a game. Your agent writes it in C#, tests it and exports a page anyone can play.' },
	{ name: 'Agent plays', theme: 'midnight', font: 'geist', hero: 'backdrop', heroDemo: 'crossing', layout: 'bento', agent: true,
		kicker: 'Open-source C# game engine', headline: 'Games your agent can play.', sub: 'Mantis runs your game without a screen, so your agent can play it after every change.' },
	{ name: 'Three things', theme: 'mono', font: 'geist', hero: 'giant', heroDemo: 'firstlight', layout: 'gallery', agent: true,
		kicker: '', headline: 'One folder of C#. One agent. One game.', sub: 'Mantis is an open-source game engine with no editor.' },
	{ name: 'Agent first', theme: 'green', font: 'geist', hero: 'collage', heroDemo: 'firstlight', layout: 'bento', agent: true,
		kicker: 'Mantis', headline: 'Open-source game engine. Agent first.', sub: 'Built so coding agents can build, run and test games. No editor needed.' },
	{ name: 'No editor', theme: 'light', font: 'system', hero: 'split', heroDemo: 'arcade', layout: 'gallery', agent: true,
		kicker: 'Game engine for the agentic era', headline: 'Ship a game without opening an editor.', sub: sub.places },
	{ name: 'Wordmark', theme: 'brass', font: 'geist', hero: 'wordmark', heroDemo: 'firstlight', layout: 'bento', agent: false,
		kicker: '', headline: 'Mantis', sub: 'A game engine for coding agents. Open source, written in C#, no editor.' },
	{ name: 'Chat, midnight', theme: 'midnight', font: 'geist', hero: 'chat', heroDemo: 'glasshouse', layout: 'rows', agent: false,
		kicker: 'Game engine for the agentic era', headline: 'Your agent can run it, see it and fix it.', sub: 'Mantis gives coding agents a game they can build, play and inspect without a screen.' }
];

export const pad = (n: number) => String(n).padStart(2, '0');
