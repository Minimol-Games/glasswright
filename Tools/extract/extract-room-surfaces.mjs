// C01, C02, C03, C07 · extrai as texturas de tábua e de alvenaria da casa, pintadas pelo próprio código do HTML (Sh e N0).
//
//   Assets/_Glasswright/Art/Textures/Html/Rooms/{planks,masonry}.png
//
// O tom de cada tábua é sorteado no HTML a cada abertura; aqui o sorteio tem semente fixa (o gerador do próprio N0).
// Uso: node extract-room-surfaces.mjs
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const cut = (from, to) => {
  const start = html.indexOf(from);
  const end = html.indexOf(to, start);
  if (start < 0 || end < 0) throw new Error(`trecho não encontrado no HTML: ${from}`);
  return html.slice(start, end);
};
const planks = cut("function Sh() {\n", "let t = ai(n);");
const masonry = cut("function N0() {\n", "let s = ai(n);");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const images = await page.evaluate(([planks, masonry]) => {
  const en = (w, h) => Object.assign(document.createElement("canvas"), { width: w, height: h });
  let seed = 7;
  Math.random = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
  const draw = (code, name) => new Function("en", `${code} return n; } return ${name}();`)(en).toDataURL("image/png");
  return { planks: draw(planks, "Sh"), masonry: draw(masonry, "N0") };
}, [planks, masonry]);
await browser.close();

const dir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Rooms");
mkdirSync(dir, { recursive: true });
for (const [name, url] of Object.entries(images)) writeFileSync(resolve(dir, `${name}.png`), Buffer.from(url.split(",")[1], "base64"));
console.log(Object.keys(images).join(" "));
