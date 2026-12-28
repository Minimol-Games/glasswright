// C01 · extrai a frente da foto de 1889, pintada pelo próprio código do HTML (GW94fotoDraw). O verso tem texto e é
// desenhado no jogo (PhotoBackPaperView).
//
//   Assets/_Glasswright/Art/Textures/Html/photo-1889.png   (600 × 488)
//
// Uso: node extract-photo-1889.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const cut = (from, to) => {
  const start = html.indexOf(from);
  const end = html.indexOf(to, start);
  if (start < 0 || end < 0) throw new Error(`${from} não encontrada no HTML`);
  return html.slice(start, end);
};
const source = cut("function GW94kite()", "function GW94kiteGeo(") + cut("function GW94fotoDraw(", "Object.assign(NV.T7TX");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((code) => {
  const canvas = Object.assign(document.createElement("canvas"), { width: 600, height: 488 });
  // A frente, sem o caco posto (nunca acontece na v10.3) e sem o destaque da foto de perto.
  const NV = { fotoVerso: false, fotoHL: 0, flagT7: () => undefined };
  new Function("NV", "c", `${code}; GW94fotoDraw(c, 600, 488);`)(NV, canvas.getContext("2d"));
  return canvas.toDataURL("image/png");
}, source);
await browser.close();

const out = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "photo-1889.png");
writeFileSync(out, Buffer.from(url.split(",")[1], "base64"));
console.log(out.replace(repoRoot, "").replaceAll("\\", "/"));
