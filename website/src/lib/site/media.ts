import type { Attachment } from "svelte/attachments";

export const picture = (name: string, small = false) =>
  `images/site/${name}${small ? "-small" : ""}.webp`;

/** The hash of every clip, from vite.config.ts. */
declare const __CLIPS__: Record<string, string>;
export const footage = (name: string) =>
  `previews/${name}.mp4?v=${__CLIPS__[name]}`;

/** Plays a muted clip while it is on screen. The file loads when it first comes into view. */
export const inView =
  (src: string): Attachment<HTMLVideoElement> =>
  (video) => {
    const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting && !calm) {
          if (video.getAttribute("src") !== src) video.src = src;
          video.play().catch(() => {});
        } else video.pause();
      },
      { rootMargin: "80px" },
    );
    video.muted = true;
    observer.observe(video);
    return () => observer.disconnect();
  };
