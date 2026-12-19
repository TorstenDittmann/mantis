const $ = (selector) => document.querySelector(selector);
const reduced = matchMedia("(prefers-reduced-motion: reduce)");
const menu = $("#menu");
function closeMenu() {
  $("#nav").classList.remove("open");
  menu.setAttribute("aria-expanded", "false");
}
menu.onclick = () =>
  menu.setAttribute("aria-expanded", $("#nav").classList.toggle("open"));
$("#nav").onclick = closeMenu;
document.addEventListener("keydown", (event) => {
  if (event.key === "Escape") closeMenu();
});

function label(button, playing, name) {
  button.setAttribute("aria-label", (playing ? "Pause " : "Play ") + name);
  button
    .querySelector("use")
    .setAttribute("href", playing ? "#pause" : "#play");
}

// Keep user intent separate from automatic suspension when scrolling.
function playback(element, button, update) {
  let enabled = element.classList.contains("manual") || !reduced.matches,
    visible = false;
  const sync = () => update(enabled && visible && !document.hidden);
  if (button)
    button.onclick = () => {
      enabled = !enabled;
      sync();
    };
  reduced.addEventListener("change", () => {
    enabled = element.classList.contains("manual") || !reduced.matches;
    sync();
  });
  document.addEventListener("visibilitychange", sync);
  window.addEventListener("pagehide", () => update(false));
  window.addEventListener("pageshow", sync);
  new IntersectionObserver(([entry]) => {
    visible = entry.isIntersecting;
    sync();
  }).observe(element);
  return {
    sync,
    stop() {
      enabled = false;
      sync();
    },
  };
}

// The home page has one video, a scene page has one player, and the gallery has neither.
const video = $(".hero video");
const figure = $("figure[data-scene]");
if (video) {
  let preview = null;
  const hero = playback(video, null, (active) => {
    if (!active || preview) return video.pause();
    video.play().catch((error) => {
      if (error.name !== "AbortError") hero.stop();
    });
  });

  // A single preview owns playback until the pointer or keyboard focus leaves.
  const visibility = new IntersectionObserver((entries) => {
    for (const entry of entries) {
      if (entry.target === preview?.card && !entry.isIntersecting)
        stopPreview();
    }
  });
  function stopPreview() {
    if (!preview) return;
    const { card, film } = preview;
    preview = null;
    visibility.unobserve(card);
    film.pause();
    film.removeAttribute("src");
    film.load();
    film.remove();
    hero.sync();
  }
  function startPreview(card) {
    if (reduced.matches || document.hidden || preview?.card === card) return;
    stopPreview();
    const film = document.createElement("video");
    preview = { card, film };
    video.pause();
    visibility.observe(card);
    film.className = "preview-film";
    film.setAttribute("aria-hidden", "true");
    film.muted = film.loop = film.playsInline = true;
    film.disablePictureInPicture = true;
    film.src = "previews/" + card.dataset.preview + ".mp4";
    (card.querySelector(".camera-pair") || card).append(film);
    const failed = () => {
      if (preview?.film === film) stopPreview();
    };
    film.addEventListener("error", failed, { once: true });
    film
      .play()
      .then(() => film.classList.add("playing"))
      .catch(failed);
  }
  for (const card of document.querySelectorAll("[data-preview]")) {
    card.addEventListener("pointerenter", (e) => {
      if (e.pointerType === "mouse" || e.pointerType === "pen")
        startPreview(card);
    });
    card.addEventListener("focus", () => {
      if (card.matches(":focus-visible")) startPreview(card);
    });
    for (const event of ["pointerleave", "pointercancel", "blur"])
      card.addEventListener(event, () => {
        if (preview?.card === card) stopPreview();
      });
  }
  document.addEventListener("visibilitychange", () => {
    if (document.hidden) stopPreview();
  });
  window.addEventListener("pagehide", stopPreview);
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") stopPreview();
  });
  reduced.addEventListener("change", stopPreview);
} else if (figure) {
  const name = figure.dataset.scene;
  const player = figure.querySelector(".player"),
    button = player.querySelector("button");
  let frame,
    timeout,
    failed = false;
  const controller = playback(player, button, (active) => {
    if (failed) return;
    if (active && !frame) {
      frame = document.createElement("iframe");
      frame.title = name + " WebGPU scene";
      frame.tabIndex = -1;
      frame.src = "public/films/" + name + "/index.html";
      player.append(frame);
      timeout = setTimeout(fallback, 45000);
    }
    frame?.contentWindow?.playFilm?.(active);
    label(button, active, name);
  });
  function fallback() {
    failed = true;
    clearTimeout(timeout);
    frame.remove();
    button.remove();
    const note = document.createElement("small");
    note.textContent = "Still image · Live preview unavailable";
    figure.querySelector("figcaption div").append(note);
  }
  window.addEventListener("message", (event) => {
    if (
      failed ||
      !frame ||
      event.source !== frame.contentWindow ||
      event.origin !== location.origin
    )
      return;
    if (event.data === "film-error") fallback();
    if (event.data !== "film-ready") return;
    clearTimeout(timeout);
    frame.contentDocument
      .querySelector("canvas")
      .addEventListener("webglcontextlost", fallback, { once: true });
    player.classList.add("ready");
    controller.sync();
  });
}

// First two Use inputs in templates/game/Game.cs, before and after changing RescueRange.
const scrub = $("#scrub");
function compareRuns() {
  const tick = scrub.valueAsNumber;
  $(".compare output").value = "Tick " + tick;
  const results = [];
  document.querySelectorAll(".lane").forEach((lane, index) => {
    const saved = tick >= (index ? 15 : 45);
    const result = saved ? "Rescued" : tick < 15 ? "Waiting" : "Missed";
    lane.querySelector("b").textContent = result;
    lane.classList.toggle("saved", saved);
    results.push("Range " + (index + 1) + ": " + result);
  });
  scrub.setAttribute(
    "aria-valuetext",
    "Tick " + tick + ". " + results.join(". "),
  );
}
if (scrub) {
  scrub.addEventListener("input", compareRuns);
  compareRuns();
}

const armor = $(".armor .player");
if (armor) {
  const frame = document.createElement("iframe");
  frame.title = "First Light — knight and waterfall";
  frame.allowFullscreen = true;
  const url = new URL("public/armor/index.html", document.baseURI);
  const show = (active) =>
    frame.contentWindow?.postMessage({ mantisVisible: active }, url.origin);
  const controller = playback(armor, null, show);
  frame.onload = controller.sync;
  armor.querySelector("button").onclick = () => {
    frame.src = url.href;
    armor.replaceChildren(frame);
  };
}
