// C02 · extrai as artes da janela da oficina, pintadas pelo próprio código do HTML (me.paneMat e df).
//
//   Assets/_Glasswright/Art/Textures/Html/WorkshopWindow/{pane,sample,sun}.png
//
// sun.png é o que o sol projeta no chão: a luz do canvas M da oficina com a sombra das travessas (no HTML, das malhas).
// Uso: node extract-workshop-window.mjs
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const cut = (from, to, near = 0) => {
  const start = html.indexOf(from, near);
  const end = html.indexOf(to, start);
  if (start < 0 || end < 0) throw new Error(`trecho não encontrado no HTML: ${from}`);
  return html.slice(start, end);
};
const art = cut("var re = {\n      red:", "function v_(n, e) {");
const street = cut("(x, _, w) => {", "),\n      })", html.indexOf("(me.paneMat = "));

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const images = await page.evaluate(([art, street]) => {
  const en = (w, h) => Object.assign(document.createElement("canvas"), { width: w, height: h });
  const st = (a, b, t) => a + (b - a) * t;
  return new Function("en", "st", `${art};
    const pane = en(340, 390); (${street})(pane.getContext("2d"), 340, 390);
    const w = 3.4, h = 3.6, u = 200, sun = en(w * u, h * u), x = sun.getContext("2d");
    x.fillStyle = "#e6ebf2"; x.fillRect(0, 0, w * u, h * u); x.fillStyle = "#000";
    for (let i = 0; i <= 4; i++) { const t = (i % 4 ? 0.045 : 0.09) * u; x.fillRect((i / 4) * w * u - t / 2, 0, t, h * u); }
    for (let i = 0; i <= 5; i++) { const t = (i % 5 ? 0.045 : 0.09) * u; x.fillRect(0, (i / 5) * h * u - t / 2, w * u, t); }
    return Object.fromEntries(Object.entries({ pane, sample: df(450, 600), sun }).map(([k, c]) => [k, c.toDataURL("image/png")]));`)(en, st);
}, [art, street]);
await browser.close();

const dir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "WorkshopWindow");
mkdirSync(dir, { recursive: true });
for (const [name, url] of Object.entries(images)) writeFileSync(resolve(dir, `${name}.png`), Buffer.from(url.split(",")[1], "base64"));
console.log(Object.keys(images).join(" "));
