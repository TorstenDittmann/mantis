import { guide } from "$lib/server/guides";
import type { PageServerLoad } from "./$types";

// The guides open on the one that builds a first game.
export const load: PageServerLoad = () => guide("projects")!;
