import type { Attachment } from "svelte/attachments";
import { watchVisibility } from "../visibility";

export const picture = (name: string, small = false) =>
  `images/site/${name}${small ? "-small" : ""}.webp`;

declare const __CLIPS__: Record<string, { full: string; small: string | null }>;

// Choose once at playback start. Resizing shouldn't restart a clip.
export function footage(name: string, video: HTMLVideoElement) {
  const { small, full } = __CLIPS__[name];
  return small && video.clientWidth <= 768 ? small : full;
}

// Only one card decodes video at a time. Keep the current one until it
// leaves the viewport or a visitor points at or tabs to another card.
const visible = new Map<HTMLVideoElement, string>();
let playing: HTMLVideoElement | undefined;
let pending: ReturnType<typeof setTimeout>;
let suspended = false;

function select(video = visible.keys().next().value) {
  if (suspended) video = undefined;
  if (playing === video) return;
  clearTimeout(pending);
  playing?.pause();
  playing = video;
  if (!video) return;
  // Skip cards that are only passing through during a scroll.
  pending = setTimeout(() => {
    if (!video.src) video.src = footage(visible.get(video)!, video);
    video.play().catch(() => {}); // Autoplay may be disabled. Keep the poster.
  }, 180);
}

export function suspendPreviews(value: boolean) {
  suspended = value;
  select();
}

export const inView =
  (name: string): Attachment<HTMLVideoElement> =>
  (video) => {
    const card = video.closest("a,button") ?? video;
    function choose() {
      if (visible.has(video)) select(video);
    }
    function remove() {
      visible.delete(video);
      if (playing === video) select();
    }
    video.muted = true;
    card.addEventListener("pointerenter", choose);
    card.addEventListener("focus", choose);
    const stop = watchVisibility(
      video,
      (shown, reduced) => {
        if (!shown || reduced) return remove();
        visible.set(video, name);
        if (!playing || card.matches(":hover, :focus-visible")) choose();
      },
      0.35,
    );
    return () => {
      stop();
      card.removeEventListener("pointerenter", choose);
      card.removeEventListener("focus", choose);
      remove();
    };
  };
