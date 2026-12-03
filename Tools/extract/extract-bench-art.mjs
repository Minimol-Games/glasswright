// Extrai da bancada do HTML montado o que o desenho da arte do vitral usa (D13), chamando as funções REAIS.
// Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Art/Textures/Html/Bench/Pattern_<nome>.png: as 6 texturas de padrão do vidro, desenhadas
//   uma vez pelo HTML com semente fixa (bi nuvens do opalescente, zi estrias, xi martelado, vi hachura do pintado,
//   Ai ondas e bolhas da catedral, yi ruído da luz suave).
// - Assets/_Glasswright/Tests/Golden/lead-joints.json: { source, windows: { <vitral>: { nodes, joints: [x0,y0,…] } } }
//   o grafo das juntas da rede de chumbo (v0): nodes = número de vértices fundidos, joints = os que levam nó de
//   solda (juncao), na ordem do HTML.
// - ../Ref/bench-art/<vitral>-<aceso|apagado>.png (fora do repositório): a arte do vitral inteiro (j1) com 1520 px
//   no lado maior, referência para comparar o render da Unity.
// - Assets/_Glasswright/Tests/Golden/bench-art/<vitral>-<aceso|apagado>.png: a mesma arte com 400 px no lado maior,
//   só de alguns vitrais (GOLDEN_WINDOWS), para o teste de regressão do render (WindowArtRendererTests).
//
// As funções vivem no escopo do módulo da bancada; o HTML é aberto numa cópia temporária em que o __gwX também as
// recebe (lib/game.mjs, patchHtml).
//
// Uso: node extract-bench-art.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const texDir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Bench");
const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "lead-joints.json");
const refDir = resolve(repoRoot, "..", "Ref", "bench-art");
const SRC = "bancada · v0(vitral): vértices fundidos a < 1,6 e juntas com nó de solda";
const PATTERNS = { bi: "OpalescentClouds", zi: "OpalescentStreaks", xi: "Hammered", vi: "PaintedHatch", Ai: "Cathedral", yi: "SoftLight" };
const REF_SIDE = 1520;
const GOLDEN_SIDE = 400;
const GOLDEN_WINDOWS = ["B01", "V04", "V08"]; // sem os detalhes especiais do V01/V10, que o porte ainda não desenha
const goldenArtDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-art");

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", `__gwX={${Object.keys(PATTERNS).join(",")},v0,j1,f,L,R,U,`);

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(texDir, { recursive: true });
  for (const [fn, name] of Object.entries(PATTERNS)) {
    const b64 = await bench.evaluate(`(async () => (${toPng})(window.__gwX.${fn}()))()`);
    writeFileSync(resolve(texDir, `Pattern_${name}.png`), Buffer.from(b64, "base64"));
  }
  console.log(`  Art/Textures/Html/Bench/: ${Object.keys(PATTERNS).length} padrões`);

  const windows = await bench.evaluate(`(() => {
    const X = window.__gwX, out = {};
    for (const v of Object.keys(X.Z2)) {
      const g = X.v0(X.Z2[v]);
      out[v] = { nodes: g.length, joints: g.filter((n) => n.juncao).flatMap((n) => [n.x, n.y]) };
    }
    return out;
  })()`);
  writeJson(goldenOut, { source: SRC, windows });
  console.log(`  lead-joints.json: ${Object.keys(windows).length} vitrais`);

  const art = (v, side, lit) => bench.evaluate(`(async () => {
    const X = window.__gwX, w = X.Z2[${JSON.stringify(v)}];
    return (${toPng})(X.j1(w, ${side} / Math.max(w.W, w.H), ${lit}));
  })()`);
  mkdirSync(refDir, { recursive: true });
  for (const v of Object.keys(windows))
    for (const lit of [true, false])
      writeFileSync(resolve(refDir, `${v}-${lit ? "aceso" : "apagado"}.png`), Buffer.from(await art(v, REF_SIDE, lit), "base64"));
  console.log(`  ../Ref/bench-art/: ${Object.keys(windows).length * 2} artes de referência`);

  mkdirSync(goldenArtDir, { recursive: true });
  for (const v of GOLDEN_WINDOWS)
    for (const lit of [true, false])
      writeFileSync(resolve(goldenArtDir, `${v}-${lit ? "aceso" : "apagado"}.png`), Buffer.from(await art(v, GOLDEN_SIDE, lit), "base64"));
  console.log(`  Tests/Golden/bench-art/: ${GOLDEN_WINDOWS.length * 2} artes`);
} finally {
  await browser.close();
}
