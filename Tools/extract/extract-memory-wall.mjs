// C01, C16 · extrai os seis papéis da parede de memórias vista da loja, pintados pelo próprio código do HTML (Th nas
// fotos, vn e Ri nas cartas), no dobro do tamanho do canvas.
//
//   Assets/_Glasswright/Art/Textures/Html/MemoryWall/paper-1.png … paper-6.png   (na ordem do HTML)
//
// O arco da foto de família (NV.fotoArco) fica de fora: o HTML pinta a parede antes de ele existir (B-13).
// Uso: node extract-memory-wall.mjs
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const cut = (from, to) => {
  const start = html.indexOf(from);
  const end = html.indexOf(to, start);
  if (start < 0 || end < 0) throw new Error(`${from} não encontrado no HTML`);
  return html.slice(start, end);
};
const source = [
  cut("function Ri(n, e, t, i, s = 1", "function ko("), // Ri e vn
  `var ${cut('Rs = ["#cfc5b0"', "];")}];`,
  cut("function Th(n, e, t, i = 0", "function O0("),
].join("\n");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const images = await page.evaluate((code) => {
  const scale = 2;
  const paint = (w, h, draw) => {
    const c = Object.assign(document.createElement("canvas"), { width: w * scale, height: h * scale });
    const x = c.getContext("2d");
    x.scale(scale, scale);
    draw(x, w, h);
    return c.toDataURL("image/png");
  };
  return new Function("NV", "paint", `${code}
    return [0, -1, 2, -2, 1, -3].map((kind, k) => kind < 0
      ? paint(150, 200, (x, w, h) => {
          vn(x, w, h, "#e6dfd0");
          for (let i = 0; i < 6; i++) Ri(x, 14, 34 + i * 26, 120 - (i % 3) * 20, k + i, 3, "#6a6254");
        })
      : paint(220, 180, (x, w, h) => Th(x, w, h, kind)));`)({}, paint);
}, source);
await browser.close();

const dir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "MemoryWall");
mkdirSync(dir, { recursive: true });
images.forEach((url, k) => writeFileSync(resolve(dir, `paper-${k + 1}.png`), Buffer.from(url.split(",")[1], "base64")));
console.log(`${images.length} papéis`);
