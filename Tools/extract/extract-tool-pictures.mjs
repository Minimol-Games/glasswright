// E02 · as figuras das cinco ferramentas da Glass Co. (GWL8 DEMOS no instante 0,7, como o icoCanvas do balcão), em 2×
// e sem os rótulos: o texto é da localização, nunca da imagem.
//
// Saída: Assets/_Glasswright/Art/Textures/Html/Tools/Tool_<id>.png
// Uso:   node extract-tool-pictures.mjs
import { chromium } from "playwright-core";
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { findBrowser, htmlPath, repoRoot } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const from = html.indexOf("function rnd(seed){let t=seed;"), to = html.indexOf("const dmLbl =", from);
if (from < 0 || to < 0) throw new Error("os desenhos das ferramentas não foram achados no HTML");
const out = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Tools");
mkdirSync(out, { recursive: true });

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const pictures = await page.evaluate((source) => {
  const demos = new Function("GWt", "dmLbl", `${source.replace(/function label\(/, "function label(){}\nfunction oldLabel(")}\nreturn DEMOS;`)(() => "", {});
  return Object.fromEntries([["L05", "pano"], ["L04", "lupa"], ["L02", "forma"], ["L01", "cor"], ["L03", "local"]].map(([id, dm]) => {
    const c = document.createElement("canvas");
    c.width = 440;
    c.height = 260;
    const g = c.getContext("2d");
    g.scale(2, 2);
    demos[dm](g, 0.7, 220, 130);
    return [id, c.toDataURL("image/png").split(",")[1]];
  }));
}, html.slice(from, to));
await browser.close();
for (const [id, data] of Object.entries(pictures)) writeFileSync(resolve(out, `Tool_${id}.png`), Buffer.from(data, "base64"));
console.log(Object.keys(pictures).join(" "));
