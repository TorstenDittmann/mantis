const { chromium } = require("playwright-core");
const assert = require("node:assert/strict");
const fs = require("node:fs");
(async () => {
  const browser = await chromium.launch({
    executablePath: process.env.CHROMIUM_PATH,
  });
  try {
    const page = await browser.newPage({
      viewport: { width: 1250, height: 910 },
    });
    let requests = 0;
    page.on("request", (r) => {
      if (r.url().includes("/previews/")) requests++;
    });
    await page.goto(process.env.MANTIS_SITE || "http://127.0.0.1:4173/", {
      waitUntil: "domcontentloaded",
    });
    await page.addStyleTag({ content: "html{scroll-behavior:auto!important}" });
    await page.waitForSelector("#menu:enabled", { state: "attached" });
    assert.equal(requests, 0);
    await page.evaluate(() => {
      window.double = false;
      document.addEventListener(
        "playing",
        () => {
          if (
            [...document.querySelectorAll("video")].filter((v) => !v.paused)
              .length > 1
          )
            window.double = true;
        },
        true,
      );
    });
    assert.match(
      await page.locator(".intro h1").innerText(),
      /open-source game engine/,
    );
    await page
      .locator(".art .poster")
      .evaluateAll((images) =>
        Promise.all(images.map((image) => image.decode())),
      );
    const cards = page.locator("[data-preview]");
    assert.equal(await cards.count(), 9);
    assert.equal(await page.locator(".breach").count(), 0);
    assert.ok(
      await page
        .locator(".lamps")
        .evaluate(
          (card) => card.offsetWidth === card.parentElement.clientWidth,
        ),
    );
    for (const card of await cards.all()) {
      const name = await card.getAttribute("data-preview");
      await page.mouse.move(2, 2);
      await card.evaluate((e) => e.scrollIntoView({ block: "center" }));
      await card.hover();
      await page.waitForFunction(
        (n) => {
          const f = document.querySelector(".preview-film");
          return (
            f?.src.endsWith(n + ".mp4") &&
            f.currentTime > 0.35 &&
            !f.paused &&
            getComputedStyle(f).opacity === "1"
          );
        },
        name,
        { timeout: 30000 },
      );
      assert.equal(await page.locator(".preview-film").count(), 1);
      if (name === "Reload") {
        // Sample the center of the scene before and after the event.
        const changed = await card.locator("video").evaluate(async (v) => {
          const canvas = document.createElement("canvas");
          canvas.width = canvas.height = 32;
          const ctx = canvas.getContext("2d");
          async function sample(time) {
            while (v.currentTime < time) {
              await new Promise((resolve) =>
                v.requestVideoFrameCallback(resolve),
              );
            }
            ctx.drawImage(v, 400, 220, 400, 400, 0, 0, 32, 32);
            return ctx.getImageData(0, 0, 32, 32).data;
          }
          const before = await sample(0.2);
          const after = await sample(1.4);
          return before.filter((x, i) => Math.abs(x - after[i]) > 32).length;
        });
        console.log(name, changed, "changed channels");
        assert.ok(changed > 400, name + " should visibly change");
      }
      if (process.env.CAPTURE && name === "Pelagic") {
        fs.mkdirSync("../artifacts/website", { recursive: true });
        await card.screenshot({ path: "../artifacts/website/motion1.png" });
        await page.waitForTimeout(1250);
        await card.screenshot({ path: "../artifacts/website/motion2.png" });
      }
      console.log(
        name,
        await card
          .locator("video")
          .evaluate((v) => [v.videoWidth, v.currentTime]),
      );
      await page.mouse.move(1, 1);
      await page.waitForFunction(
        () => !document.querySelector(".preview-film"),
      );
    }
    assert.ok(!(await page.evaluate(() => window.double)));
    await page.emulateMedia({ reducedMotion: "reduce" });
    await cards.first().hover();
    assert.equal(await page.locator(".preview-film").count(), 0);
    console.log("All previews passed");
  } finally {
    await browser.close();
  }
})();
