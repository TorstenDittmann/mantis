// Keep explicit user choices separate from tab and viewport suspension.
export function watchVisibility(
  node: HTMLElement,
  update: (shown: boolean, reduced: boolean) => void,
) {
  const motion = matchMedia("(prefers-reduced-motion: reduce)");
  let visible = false;
  const sync = () => update(visible && !document.hidden, motion.matches);
  const hide = () => update(false, motion.matches);
  const observer = new IntersectionObserver(([entry]) => {
    visible = entry.isIntersecting;
    sync();
  });
  observer.observe(node);
  const controller = new AbortController();
  const options = { signal: controller.signal };
  motion.addEventListener("change", sync, options);
  document.addEventListener("visibilitychange", sync, options);
  window.addEventListener("pagehide", hide, options);
  window.addEventListener("pageshow", sync, options);
  return () => {
    controller.abort();
    observer.disconnect();
  };
}
