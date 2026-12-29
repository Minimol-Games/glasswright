// C02 · extrai a régua de um metro da mesa de montagem com o código de desenho do próprio HTML (textura 600 × 30).
//
//   Assets/_Glasswright/Art/Textures/Html/workshop-ruler.png
//
// Uso: node extract-workshop-ruler.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const last = "W.fillText(fe, fe * 6 - 16, 28);";
const end = html.indexOf(last);
const start = html.lastIndexOf("ft(600, 30, (W, ae, X) => {", end);
if (start < 0 || end < 0) throw new Error("a régua da mesa não foi encontrada no HTML");
const body = html.slice(start + "ft(600, 30, ".length, end + last.length);

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((code) => {
  const c = Object.assign(document.createElement("canvas"), { width: 1200, height: 60 });
  const x = c.getContext("2d");
  x.scale(2, 2);
  new Function("x", `(${code})(x, 600, 30);`)(x);
  return c.toDataURL("image/png");
}, `${body} }`);
await browser.close();
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "workshop-ruler.png"),
  Buffer.from(url.split(",")[1], "base64"));
