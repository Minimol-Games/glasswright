// E02, E05 e E08 · as figuras das ferramentas (GWL8 DEMOS no instante 0,7, o quadro parado do HTML no icoCanvas e com
// movimento reduzido), sem os rótulos: o texto é da localização, nunca da imagem.
//
// Saída: Assets/_Glasswright/Art/Textures/Html/Tools/Tool_<id>.png (220 × 130, em 2×: o balcão e a prateleira)
//        Assets/_Glasswright/Art/Textures/Html/Tools/Demo_<demo>.png (510 × 300, em 1,5×: a ficha e o cartão)
// Uso:   node extract-tool-pictures.mjs
import { chromium } from "playwright-core";
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { findBrowser, htmlPath, repoRoot } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const from = html.indexOf("function rnd(seed){let t=seed;"), to = html.indexOf("const dmLbl =", from);
const cardsFrom = html.indexOf("Object.assign(DEMOS, {", to), cardsTo = html.indexOf("const CARTOES =", cardsFrom);
if (from < 0 || to < 0 || cardsFrom < 0 || cardsTo < 0) throw new Error("os desenhos das ferramentas não foram achados no HTML");
const out = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Tools");
mkdirSync(out, { recursive: true });

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const pictures = await page.evaluate((source) => {
  const demos = new Function("GWt", "dmLbl", `${source.replace(/function label\(/, "function label(){}\nfunction oldLabel(")}\nreturn DEMOS;`)(() => "", {});
  // O panoc desfaz a transformação com setTransform(1, 0, …): aqui ela volta à escala da figura.
  const draw = (dm, w, h, scale) => {
    const c = document.createElement("canvas");
    c.width = w * scale;
    c.height = h * scale;
    const g = c.getContext("2d"), set = g.setTransform.bind(g);
    g.setTransform = (a, b, x, d, e, f) => set(a * scale, b * scale, x * scale, d * scale, e * scale, f * scale);
    g.scale(scale, scale);
    demos[dm](g, 0.7, w, h);
    return c.toDataURL("image/png").split(",")[1];
  };
  const icons = [["L05", "pano"], ["L04", "lupa"], ["L02", "forma"], ["L01", "cor"], ["L03", "local"],
    ["mesa_de_luz", "luz"], ["filtro_de_chumbo", "chumbo"], ["peca_contra_a_luz", "contra"]];
  const cards = ["pano", "lupa", "forma", "cor", "local", "luz", "chumbo", "contra", "borda", "ref", "panoc", "espalhar", "montes", "ferro"];
  return Object.fromEntries([...icons.map(([id, dm]) => [`Tool_${id}`, draw(dm, 220, 130, 2)]),
    ...cards.map((dm) => [`Demo_${dm}`, draw(dm, 510, 300, 1.5)])]);
}, `${html.slice(from, to)}\n${html.slice(cardsFrom, cardsTo)}`);
await browser.close();
for (const [id, data] of Object.entries(pictures)) writeFileSync(resolve(out, `${id}.png`), Buffer.from(data, "base64"));
console.log(Object.keys(pictures).join(" "));
