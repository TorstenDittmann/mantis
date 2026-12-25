import { sections } from "#lib/server/guides.ts";
import type { PageServerLoad } from "./$types";

export const load: PageServerLoad = () => ({ sections });
