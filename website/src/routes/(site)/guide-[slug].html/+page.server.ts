import { guide, order } from "#lib/server/guides.ts";
import { error, redirect } from "@sveltejs/kit";
import type { EntryGenerator, PageServerLoad } from "./$types";

// Pages that had another name. Links from elsewhere still lead to them.
const renamed: Record<string, string> = {
  "beta-start": "install",
  "beta-compatibility": "changes",
  "beta-feedback": "feedback",
};

export const entries: EntryGenerator = () =>
  [...order.map(({ slug }) => slug), ...Object.keys(renamed)].map((slug) => ({
    slug,
  }));
export const load: PageServerLoad = ({ params }) => {
  if (params.slug in renamed)
    redirect(308, `/guide-${renamed[params.slug]}.html`);
  return guide(params.slug) ?? error(404, "Guide not found");
};
