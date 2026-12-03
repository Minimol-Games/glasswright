// Extrai da bancada do HTML montado os sprites das tiras de chumbo do corte de estrutura (D13), chamando as funções
// REAIS. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/lead-strips.json:
//   { source, quality, sheet: { width, gap }, cases: { "<vitral>-estrutura-<tamanho>": { scale, k, width, height,
//     strips: [ { lines, bb, W, H, slot } ] } } }
//   as tiras de chumbo da mesa (it, peças tipo "chumbo"), na ordem; lines = as linhas do painel em px do desenho;
//   bb = a caixa com folga de 4 px lógicos (a6); W, H = o tamanho do sprite; slot = onde o sprite fica na folha.
// - Assets/_Glasswright/Tests/Golden/lead-strips/<caso>.png: a folha com o sprite de cada tira (a6) no seu slot,
//   em px inteiros (sem reamostrar). A tira é igual com a mesa de luz acesa ou apagada.
//
// A folha não existe no HTML (cada tira é um canvas): é a arrumação que o porte usa, prateleiras da esquerda para a
// direita na ordem das tiras, até SHEET_WIDTH px, com GAP px entre sprites (PieceSpriteSheet no Core).
//
// Uso: node extract-lead-strips.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "lead-strips.json");
const pngDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "lead-strips");
const SRC = "bancada · it(vitral, \"estrutura\", tamanho, \"real\") e a6(vitral, tira, s, q, \"estrutura\"), s = min(760/W, 760/H)";
const QUALITY = 0.6;
const SHEET_WIDTH = 1024;
const GAP = 2;
const CASES = [["V08", 0], ["V04", 0]];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={it,a6,f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(pngDir, { recursive: true });
  const cases = {};
  for (const [id, size] of CASES) {
    const name = `${id}-estrutura-${size}`;
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, w = X.Z2[${JSON.stringify(id)}], q = ${QUALITY};
      const s = Math.min(760 / w.W, 760 / w.H);
      const strips = X.it(w, "estrutura", ${size}, "real").pecas.filter((p) => p.tipo === "chumbo");
      const sprites = strips.map((p) => X.a6(w, p, s, q, "estrutura"));
      // Prateleiras: da esquerda para a direita, nova linha quando passa da largura.
      let x = 0, y = 0, rowH = 0, width = 0;
      const slots = sprites.map((m) => {
        if (x > 0 && x + m.W > ${SHEET_WIDTH}) { y += rowH + ${GAP}; x = 0; rowH = 0; }
        const slot = [x, y];
        x += m.W + ${GAP}; rowH = Math.max(rowH, m.H); width = Math.max(width, x - ${GAP});
        return slot;
      });
      const height = y + rowH;
      const c = document.createElement("canvas");
      c.width = width; c.height = height;
      const ctx = c.getContext("2d");
      sprites.forEach((m, i) => {
        if (m.lit !== m.unlit) throw new Error("a tira mudou com a mesa de luz");
        ctx.drawImage(m.lit, slots[i][0], slots[i][1]);
      });
      return {
        scale: s, k: sprites[0].k, width, height, png: c.toDataURL("image/png").split(",")[1],
        strips: strips.map((p, i) => ({ lines: p.linhas.map((l) => l.flat()), bb: [p.bb.x, p.bb.y, p.bb.w, p.bb.h],
          W: sprites[i].W, H: sprites[i].H, slot: slots[i] })),
      };
    })()`);
    writeFileSync(resolve(pngDir, `${name}.png`), Buffer.from(r.png, "base64"));
    delete r.png;
    cases[name] = r;
    console.log(`  ${name}: ${r.strips.length} tiras, k ${r.k.toFixed(4)}, folha ${r.width}×${r.height}`);
  }
  writeJson(out, { source: SRC, quality: QUALITY, sheet: { width: SHEET_WIDTH, gap: GAP }, cases }, ["strips"]);
} finally {
  await browser.close();
}
