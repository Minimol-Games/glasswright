// Gera os valores dourados das cores do vidro da bancada (D13) chamando as funções REAIS do HTML montado.
// Nunca editar à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/glass-colors.json
//   { source, tints: { <vitral>: ["#rrggbb", …] }, mixes: [[a, b, t, resultado], …] }
// - tints: a cor de cada região do desenho depois da variação por peça (Ci), na ordem das regiões; a semente é
//   o índice da região, como o Le passa ao Ei.
// - mixes: amostras da mistura linear de bytes (V3), que o D1 (clarear) e o X2 (escurecer) usam.
//
// Ci e V3 vivem no escopo do módulo da bancada; o HTML é aberto numa cópia temporária em que o __gwX também os
// recebe (lib/game.mjs, patchHtml).
//
// Uso: node extract-glass-colors.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "glass-colors.json");
const SRC = "bancada · Ci(vitral, região, índice) e V3(a, b, t)";

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={Ci,V3,f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const data = await bench.evaluate(`(() => {
    const X = window.__gwX, tints = {};
    for (const v of Object.keys(X.Z2)) tints[v] = X.Z2[v].regioes.map((r, i) => X.Ci(X.Z2[v], r, i));
    // Casos de borda do arredondamento (Math.round sobe no ,5) e cores curtas (#rgb).
    const pairs = [["#000000", "#ffffff"], ["#ffffff", "#000000"], ["#1a2b3c", "#ffffff"], ["#c0392b", "#000000"],
      ["#abc", "#E4DCD0"], ["#7f7f7f", "#808080"], ["#E8D6B0", "#FFFDF6"]];
    const ts = [0, .05, .06, .11, .16, .5, .55, .6, .7, 1];
    const mixes = [];
    for (const [a, b] of pairs) for (const t of ts) mixes.push([a, b, t, X.V3(a, b, t)]);
    return { tints, mixes };
  })()`);
  writeJson(out, { source: SRC, ...data });
  console.log(`  glass-colors.json: ${Object.keys(data.tints).length} vitrais, ${data.mixes.length} misturas`);
} finally {
  await browser.close();
}
