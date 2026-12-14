// Extrai do HTML os cursores desenhados em SVG da bancada (A09, D07). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Art/Vector/Bench/Cursor_PolishCloth.svg: o pano do polimento (HTML: ftq_polir,
//   cv.style.cursor = url("data:image/svg+xml,…") 20 20, grab), 40 × 40. A Unity o importa como Vector Image do UI
//   Toolkit (Vector Graphics); o ponto quente (20, 20) fica na view que desenha o cursor.
//
// O SVG é lido do texto do HTML (não da página rodando): o cursor só existe com o polimento aberto.
//
// Uso: node extract-bench-cursors.mjs
import { resolve } from "node:path";
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { htmlPath, repoRoot } from "./lib/game.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Vector", "Bench");
const CURSORS = [{ anchor: "function ftq_polir", name: "Cursor_PolishCloth" }];

const html = readFileSync(htmlPath, "utf8");
mkdirSync(outDir, { recursive: true });
for (const c of CURSORS) {
  const at = html.indexOf(c.anchor);
  if (at < 0) throw new Error("trecho do HTML não encontrado: " + c.anchor);
  const m = /cursor="url\(\\"(data:image\/svg\+xml,[^"\\]+)\\"\)/.exec(html.slice(at, at + 4000));
  if (!m) throw new Error("cursor SVG não encontrado depois de " + c.anchor);
  const svg = decodeURIComponent(m[1].slice("data:image/svg+xml,".length));
  writeFileSync(resolve(outDir, c.name + ".svg"), svg + "\n");
  console.log(c.name, svg.length + " caracteres");
}
