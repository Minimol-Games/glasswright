// C11 · extrai o feltro da mesa do correio, pintado pelo próprio código do HTML (textura 512 × 362, com ruído e vinheta).
//
//   Assets/_Glasswright/Art/Textures/Html/mail-felt.png
//
// Uso: node extract-mail-felt.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const from = "ft(512, 362, (W, ae, X) => {";
const first = html.indexOf('vn(W, ae, X, "#253A2B");');
const start = html.lastIndexOf(from, first);
const last = "W.fillRect(0, 0, ae, X));";
const end = html.indexOf(last, first);
if (first < 0 || start < 0 || end < 0) throw new Error("o feltro da mesa do correio não foi encontrado no HTML");
const body = html.slice(start + "ft(512, 362, ".length, end + last.length);

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((code) => {
  const c = Object.assign(document.createElement("canvas"), { width: 512, height: 362 });
  const x = c.getContext("2d");
  const vn = (g, w, h, color) => { g.fillStyle = color; g.fillRect(0, 0, w, h); };
  new Function("x", "vn", `(${code})(x, 512, 362);`)(x, vn);
  return c.toDataURL("image/png");
}, `${body} }`);
await browser.close();
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "mail-felt.png"),
  Buffer.from(url.split(",")[1], "base64"));
