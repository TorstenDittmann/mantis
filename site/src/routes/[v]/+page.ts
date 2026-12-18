import { error } from '@sveltejs/kit';
import { variants, pad } from '#lib/variants.ts';
import type { EntryGenerator, PageLoad } from './$types';

export const entries: EntryGenerator = () => variants.map((_, i) => ({ v: pad(i + 1) }));

export const load: PageLoad = ({ params }) => {
	const i = Number(params.v) - 1;
	const v = variants[i];
	if (!v) error(404, 'No such variant');
	return { v, n: pad(i + 1) };
};
