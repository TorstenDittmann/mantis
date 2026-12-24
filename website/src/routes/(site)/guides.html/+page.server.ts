import { sections } from "$lib/server/guides";
import type { PageServerLoad } from "./$types";

export const load: PageServerLoad = () => ({ sections });
