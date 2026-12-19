// Run against a locally served build. Requires Playwright with Chromium.
const { chromium } = require("playwright-core");
const assert = require("node:assert/strict");

async function verify(browser) {
  const page = await browser.newPage({
    viewport: { width: 1280, height: 800 },
  });
  const url = process.env.MANTIS_SITE || "http://127.0.0.1:4173/";
  await page.goto(url);
  await page.addStyleTag({ content: "html{scroll-behavior:auto!important}" });
  await page.waitForFunction(
    () => document.querySelector("video").currentTime > 0,
  );
  assert.equal(await page.locator("iframe").count(), 0);
  assert.ok(
    (await page.locator(".intro .cta").getAttribute("href")).endsWith(
      "docs/beta-start.md",
    ),
  );
  assert.equal(
    await page.locator("#home .controls,video[controls]").count(),
    0,
  );
  await page.locator(".intro .ghost").click();
  await page.waitForURL("**/showcase.html");
  assert.equal(await page.locator("iframe,video").count(), 0);
  const links = await page
    .locator(".gallery a")
    .evaluateAll((items) => items.map((a) => a.href));
  assert.equal(links.length, 4);
  const knight = links.shift();
  await page.goto(knight);
  assert.equal(await page.locator("iframe").count(), 0);
  await page.locator(".launch").click();
  await page
    .frameLocator("iframe")
    .locator("body[data-ready] canvas")
    .waitFor({ timeout: 90000 });
  // Traverse the shared scene route in the same document. Each player must unmount.
  for (const link of links) {
    await page.locator(".scene-links a").last().click();
    await page.waitForURL(link);
    const scene = page.locator(".player");
    await page.waitForFunction(
      () =>
        Number(
          document.querySelector("iframe")?.contentDocument.body?.dataset.tick,
        ) > 0,
      null,
      { timeout: 60000 },
    );
    assert.equal(await page.locator("iframe,video").count(), 1);
    const tick = () =>
      scene.evaluate(
        (el) => el.querySelector("iframe").contentDocument.body.dataset.tick,
      );
    await scene.locator("button").click();
    const previous = await tick();
    await page.waitForTimeout(400);
    assert.equal(previous, await tick());
    await scene.locator("button").click();
    await page.waitForFunction(
      (n) =>
        document.querySelector("iframe").contentDocument.body.dataset.tick !==
        n,
      previous,
    );
    console.log(link, "resumed", previous, await tick());
  }
  await page.locator(".scene-links a").last().click();
  await page.waitForURL(knight);
  await page.locator(".launch").waitFor();
  assert.equal(await page.locator("iframe").count(), 0);
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto(url);
  await page.waitForFunction(
    () => document.querySelector("video").currentTime > 0,
  );
  assert.equal(await page.locator("video").evaluate((v) => v.videoWidth), 1440);
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto(url);
  assert.ok(await page.locator("video").evaluate((v) => v.paused));
  await page.locator("#menu").click();
  await page.locator('#nav a[href="showcase.html"]').click();
  await page.waitForURL("**/showcase.html");
  assert.equal(await page.locator("iframe,video").count(), 0);
  assert.ok(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  );
  await page.route("**/Pelagic/main.js", (route) => route.abort());
  await page.addInitScript(() => {
    Object.defineProperty(navigator, "gpu", {
      value: undefined,
      configurable: true,
    });
  });
  for (const link of links.slice(0, 2)) {
    await page.goto(link);
    const figure = page.locator("figure");
    assert.equal(await page.locator("iframe").count(), 0);
    await figure.locator("button").click();
    await figure.locator("small").waitFor({ timeout: 15000 });
    assert.ok(
      await figure.locator("img").evaluate((img) => img.naturalWidth > 0),
    );
    assert.equal(await figure.locator("iframe").count(), 0);
  }
  console.log("Mobile layout, reduced motion and both image fallbacks passed");
}
(async () => {
  const browser = await chromium.launch({
    executablePath: process.env.CHROMIUM_PATH,
    args: ["--enable-unsafe-webgpu", "--ignore-gpu-blocklist"],
  });
  try {
    await verify(browser);
  } finally {
    await browser.close();
  }
})();
