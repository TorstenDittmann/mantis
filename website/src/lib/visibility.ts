// Keep explicit user choices separate from tab and viewport suspension.
export function watchVisibility(
  node: HTMLElement,
  update: (shown: boolean, reduced: boolean) => void,
  threshold = 0,
) {
  const motion = matchMedia("(prefers-reduced-motion: reduce)");
  const connection = (
    navigator as Navigator & {
      connection?: EventTarget & { saveData?: boolean };
    }
  ).connection;
  const reduced = () => motion.matches || !!connection?.saveData;
  let visible = false;
  const sync = () => update(visible && !document.hidden, reduced());
  const hide = () => update(false, reduced());
  const observer = new IntersectionObserver(
    ([entry]) => {
      visible = entry.isIntersecting && entry.intersectionRatio >= threshold;
      sync();
    },
    { threshold },
  );
  observer.observe(node);
  const controller = new AbortController();
  const options = { signal: controller.signal };
  motion.addEventListener("change", sync, options);
  connection?.addEventListener("change", sync, options);
  document.addEventListener("visibilitychange", sync, options);
  window.addEventListener("pagehide", hide, options);
  window.addEventListener("pageshow", sync, options);
  return () => {
    controller.abort();
    observer.disconnect();
  };
}
