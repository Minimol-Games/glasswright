// C16 · extrai a placa Autochrome da parede de memórias, pintada pelo próprio código do HTML (função mw, com semente fixa).
//
//   Assets/_Glasswright/Art/Textures/Html/autochrome.png   (180 × 240)
//
// Uso: node extract-autochrome.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const start = html.indexOf("function mw() {");
const end = html.indexOf('ln("memorias"', start);
if (start < 0 || end < 0) throw new Error("função mw() não encontrada no HTML");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((source) => {
  const en = (w, h) => Object.assign(document.createElement("canvas"), { width: w, height: h });
  return new Function("en", `${source}; return mw();`)(en).toDataURL("image/png");
}, html.slice(start, end));
await browser.close();

const out = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "autochrome.png");
writeFileSync(out, Buffer.from(url.split(",")[1], "base64"));
console.log(out.replace(repoRoot, "").replaceAll("\\", "/"));
