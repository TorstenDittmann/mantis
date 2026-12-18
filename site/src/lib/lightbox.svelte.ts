/** The demo currently open in the full-screen player, if any. */
export const lightbox = $state<{ id: string | null }>({ id: null });

export function open(id: string) {
	lightbox.id = id;
}

export function close() {
	lightbox.id = null;
}
