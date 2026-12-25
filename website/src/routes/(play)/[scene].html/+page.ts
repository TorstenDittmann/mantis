import { scenes } from "#lib/scenes.ts";
import { error } from "@sveltejs/kit";
import type { EntryGenerator, PageLoad } from "./$types";

export const entries: EntryGenerator = () =>
  scenes.map(({ slug }) => ({ scene: slug }));
export const load: PageLoad = ({ params }) => {
  const index = scenes.findIndex((s) => s.slug === params.scene);
  if (index < 0) error(404, "Scene not found");
  return { scene: scenes[index], next: scenes[(index + 1) % scenes.length] };
};
