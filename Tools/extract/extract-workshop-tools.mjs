// C02 · extrai o desenho do quadro de ferramentas da oficina com o código do próprio HTML (tw, textura 720 × 445).
//
//   Assets/_Glasswright/Art/Textures/Html/workshop-tool-board.png
//
// Uso: node extract-workshop-tools.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const start = html.indexOf("function tw(n, e, t)");
const end = html.indexOf('var me = U0("oficina"', start);
if (start < 0 || end < 0) throw new Error("o desenho do quadro de ferramentas não foi encontrado no HTML");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((code) => {
  const c = Object.assign(document.createElement("canvas"), { width: 1440, height: 890 });
  const x = c.getContext("2d");
  x.scale(2, 2);
  new Function("x", `${code}\ntw(x, 720, 445);`)(x);
  return c.toDataURL("image/png");
}, html.slice(start, end));
await browser.close();
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "workshop-tool-board.png"),
  Buffer.from(url.split(",")[1], "base64"));
