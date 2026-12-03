// Extrai da bancada do HTML montado os sprites das peças de vidro (D13), chamando as funções REAIS.
// Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/piece-sprites.json:
//   { source, quality, cases: { "<vitral>-<corte>-<tamanho>": { scale, k, pieces: [ { polys, bb, W, H, edges } ] } } }
//   as peças de vidro da mesa (it), na ordem; polys em px do desenho; bb = a caixa com folga de 4 px lógicos
//   (a6); W, H = o tamanho do sprite; edges = número de arestas externas (gw10_bordas), só no corte de chumbo v10.
// - Assets/_Glasswright/Tests/Golden/piece-sprites/<caso>-<aceso|apagado>.png: os sprites de todas as peças de
//   vidro do caso desenhados no lugar (drawImage em bb.x·k, bb.y·k), do tamanho da arte do vitral; é o que a mesa
//   mostra com as peças encaixadas.
//
// Uso: node extract-piece-sprites.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-sprites.json");
const pngDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-sprites");
const SRC = "bancada · it(vitral, corte, tamanho, \"real\") e a6(vitral, peça, s, q, corte), s = min(760/W, 760/H)";
// Qualidade fora de 1 para pegar onde o HTML mistura px lógicos e px do sprite (2,6·q, max(1, q)…).
const QUALITY = 0.6;
// Clássico (borda de corte), chumbo num desenho v10 (gw10_a6) e estrutura (borda de chumbo).
const CASES = [["V04", "classico", 108], ["V02", "chumbo", 0], ["V08", "estrutura", 0]];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={it,a6,gw10_bordas,f,L,R,U,");

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(pngDir, { recursive: true });
  const cases = {};
  for (const [id, cut, size] of CASES) {
    const name = `${id}-${cut}-${size}`;
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, w = X.Z2[${JSON.stringify(id)}], cut = ${JSON.stringify(cut)}, q = ${QUALITY};
      const s = Math.min(760 / w.W, 760 / w.H);
      const pieces = X.it(w, cut, ${size}, "real").pecas.filter((p) => p.tipo !== "chumbo");
      const v10 = !!(w.v10 && cut === "chumbo");
      const sprites = pieces.map((p) => X.a6(w, p, s, q, cut));
      const k = sprites[0].k;
      const pngs = {};
      for (const lit of [true, false]) {
        const c = document.createElement("canvas");
        c.width = Math.ceil(w.W * k); c.height = Math.ceil(w.H * k);
        const x = c.getContext("2d");
        pieces.forEach((p, i) => x.drawImage(lit ? sprites[i].lit : sprites[i].unlit, p.bb.x * k, p.bb.y * k));
        pngs[lit ? "aceso" : "apagado"] = await (${toPng})(c);
      }
      return {
        scale: s, k, pngs,
        pieces: pieces.map((p, i) => {
          const o = { polys: p.polys.map((poly) => poly.flat()), bb: [p.bb.x, p.bb.y, p.bb.w, p.bb.h],
            W: sprites[i].W, H: sprites[i].H };
          if (v10) o.edges = X.gw10_bordas(w, p).length;
          return o;
        }),
      };
    })()`);
    for (const [lit, b64] of Object.entries(r.pngs)) writeFileSync(resolve(pngDir, `${name}-${lit}.png`), Buffer.from(b64, "base64"));
    delete r.pngs;
    cases[name] = r;
    console.log(`  ${name}: ${r.pieces.length} peças, k ${r.k.toFixed(4)}`);
  }
  writeJson(out, { source: SRC, quality: QUALITY, cases }, ["pieces"]);
} finally {
  await browser.close();
}
