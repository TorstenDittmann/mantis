import { card, names } from "#lib/server/cards.ts";
import { error } from "@sveltejs/kit";
import type { EntryGenerator, RequestHandler } from "./$types";

export const prerender = true;
export const entries: EntryGenerator = () => names.map((name) => ({ name }));
export const GET: RequestHandler = async ({ params }) => {
  const picture = (await card(params.name)) ?? error(404, "Picture not found");
  return new Response(new Uint8Array(picture), {
    headers: { "content-type": "image/jpeg" },
  });
};
