// Extrai os assets embutidos em base64 no HTML de referência, já em formatos que a Unity importa.
//
//   Assets/_Glasswright/Art/Fonts/Html/<Família>-<peso>[-italic]-<subconjunto>.ttf   (woff2 → ttf)
//   Assets/_Glasswright/Art/Textures/Html/<nome>.png                                (webp → png)
//
// As fontes vêm em dois subconjuntos do Google Fonts: "latin" (cobre PT/EN/ES) e "latin-ext".
// As imagens são decodificadas pelo próprio navegador (o mesmo decodificador que o jogo usa).
//
// Uso: node extract-assets.mjs
import { readFileSync, mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { createRequire } from "node:module";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const require = createRequire(import.meta.url);
const wawoff2 = require("wawoff2");

const fontsOut = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Fonts", "Html");
const texOut = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html");
const html = readFileSync(htmlPath, "utf8");

function save(dir, name, bytes) {
  mkdirSync(dir, { recursive: true });
  writeFileSync(resolve(dir, name), bytes);
  console.log("  ", resolve(dir, name).replace(repoRoot, "").replaceAll("\\", "/"), `${bytes.length} B`);
}

// ---------- fontes ----------
console.log("Fontes");
const seen = new Set();
for (const m of html.matchAll(/@font-face\{([^}]*)\}/g)) {
  const block = m[1];
  const b64 = /data:font\/woff2;base64,([A-Za-z0-9+/=]+)/.exec(block)?.[1];
  if (!b64) continue;
  const family = /font-family:'?([^;']+)'?/.exec(block)[1].trim();
  const style = /font-style:(\w+)/.exec(block)[1];
  const weight = /font-weight:(\d+)/.exec(block)[1];
  const range = /unicode-range:([^;]+)/.exec(block)?.[1] ?? "";
  const subset = range.startsWith("U+0000-00FF") ? "latin" : range.startsWith("U+0100-024F") ? "latin-ext" : "other";
  const name = `${family.replaceAll(" ", "")}-${weight}${style === "italic" ? "-italic" : ""}-${subset}.ttf`;
  if (seen.has(name)) continue; // o HTML repete as fontes na casa e na bancada
  seen.add(name);
  const ttf = Buffer.from(await wawoff2.decompress(Buffer.from(b64, "base64")));
  save(fontsOut, name, ttf);
}

// ---------- imagens ----------
console.log("Imagens");
const images = [];
for (const m of html.matchAll(/"([a-z0-9-]+)":"data:image\/webp;base64,([A-Za-z0-9+/=]+)"/g)) images.push({ name: m[1], b64: m[2] });

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
try {
  const page = await browser.newPage();
  for (const { name, b64 } of images) {
    const pngB64 = await page.evaluate(async (src) => {
      const img = new Image();
      img.src = src;
      await img.decode();
      const c = document.createElement("canvas");
      c.width = img.naturalWidth;
      c.height = img.naturalHeight;
      c.getContext("2d").drawImage(img, 0, 0);
      return c.toDataURL("image/png").split(",")[1];
    }, `data:image/webp;base64,${b64}`);
    save(texOut, `${name}.png`, Buffer.from(pngB64, "base64"));
  }
} finally {
  await browser.close();
}
