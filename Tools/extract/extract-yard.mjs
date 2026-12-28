// C03 · extrai o fundo pintado da porta da oficina, vista do pátio, com o código de desenho do próprio HTML (t.inMat).
//
//   Assets/_Glasswright/Art/Textures/Html/yard-workshop-door.png
//
// Uso: node extract-yard.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const start = html.indexOf("t.inMat = new C.MeshBasicMaterial");
const head = /ft\(300, 420, (\((\w+), (\w+), (\w+)\) => \{)/g;
head.lastIndex = start;
const match = head.exec(html);
const last = "fillRect(0, 20, 220, 260)";
const end = html.indexOf(last, start);
if (start < 0 || !match || end < 0) throw new Error("o fundo da porta não foi encontrado no HTML");
const body = html.slice(match.index + match[0].length - match[1].length, end + last.length);

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const url = await page.evaluate((code) => {
  const c = Object.assign(document.createElement("canvas"), { width: 600, height: 840 });
  const x = c.getContext("2d");
  x.scale(2, 2);
  new Function("x", `(${code})(x, 300, 420);`)(x);
  return c.toDataURL("image/png");
}, `${body}); }`);
await browser.close();
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "yard-workshop-door.png"),
  Buffer.from(url.split(",")[1], "base64"));
