import { guide, order } from "#lib/server/guides.ts";
import { error } from "@sveltejs/kit";
import type { EntryGenerator, PageServerLoad } from "./$types";

export const entries: EntryGenerator = () =>
  order.map(({ slug }) => ({ slug }));
export const load: PageServerLoad = ({ params }) =>
  guide(params.slug) ?? error(404, "Guide not found");
