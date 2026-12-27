// Extrai do HTML os cursores grandes da opção "Tamanho do cursor" (H, A09). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Art/Textures/Html/Cursor_Large.png (48 px, ponta em 4, 2) e Cursor_Huge.png (72 px, ponta
// em 6, 3), dos SVG das regras .gw102-cur-grande e .gw102-cur-enorme. O cursor do mouse da Unity só aceita textura.
//
// Uso: node extract-big-cursors.mjs
import { resolve } from "node:path";
import { readFileSync, writeFileSync } from "node:fs";
import { chromium } from "playwright-core";
import { findBrowser, htmlPath, repoRoot } from "./lib/game.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html");
const CURSORS = [
  { rule: ".gw102-cur-grande *{cursor:url(", name: "Cursor_Large", size: 48, hotspot: "4 2" },
  { rule: ".gw102-cur-enorme *{cursor:url(", name: "Cursor_Huge", size: 72, hotspot: "6 3" },
];

const html = readFileSync(htmlPath, "utf8");
const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
for (const c of CURSORS) {
  const at = html.indexOf(c.rule + '\\"data:');
  if (at < 0) throw new Error("regra não encontrada: " + c.rule);
  const m = /url\(\\"data:image\/svg\+xml,([^"\\]+)\\"\) (\d+ \d+)/.exec(html.slice(at, at + 800));
  if (!m || m[2] !== c.hotspot) throw new Error("cursor inesperado em " + c.rule);
  const png = await page.evaluate(async ({ svg, size }) => {
    const image = new Image();
    image.src = "data:image/svg+xml," + encodeURIComponent(svg);
    await image.decode();
    const canvas = Object.assign(document.createElement("canvas"), { width: size, height: size });
    canvas.getContext("2d").drawImage(image, 0, 0);
    return canvas.toDataURL("image/png");
  }, { svg: decodeURIComponent(m[1]), size: c.size });
  writeFileSync(resolve(outDir, c.name + ".png"), Buffer.from(png.split(",")[1], "base64"));
  console.log(c.name, c.size + " px, ponta em " + m[2]);
}
await browser.close();
