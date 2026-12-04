// Extrai da bancada do HTML montado a abertura da mesa com restauro parcial e peças sujas (D01), chamando o construtor
// REAL da mesa (new C7, _inicial): com parcial > 0, a região de peças que já vêm no lugar (fixa) cresce a partir de uma
// peça sorteada pelas vizinhas (viz), sem a peça do motivo escondido (P0 com L0), com o sorteio da semente da
// encomenda (C2(semente)); com sujas > 0, as peças sujas são as primeiras das não fixas embaralhadas, as do meio antes
// das da borda, com o mesmo sorteio. Depois os giros, as viradas e o espalhar com a sementeMesa. Os casos das
// encomendas da demo usam o vitral, o corte, o tamanho, o parcial e o sujas do M2. Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-opening.json:
//   { source, cases: [ { name, order, window, cut, size, seed, tableSeed, partial, dirty, fixed: [ índices da mesa ],
//     dirtyPieces: [ índices da mesa ], pieces: [ [x, y, rot, verso (0/1), z] ] } ] }
//   Índices na ordem de it(vitral, corte, tamanho) (chumbo antes do vidro); x, y é onde a peça fica (o fim da
//   animação). Movimento reduzido, giros e viradas ligados.
//
// Uso: node extract-bench-opening.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-opening.json");
const SRC = "bancada · new C7 (_inicial: parcial com viz e P0/L0, sujas com borda, C2(semente); _sortearGiros, " +
  "_sortearVersos, _espalharColunas com a sementeMesa), M2 (parcial, sujas)";
const CASES = [
  { name: "v04-classico-48-parcial-30", window: "V04", cut: "classico", size: 48, seed: 7, partial: 30, dirty: 0 },
  { name: "v01-radial-60-parcial-50-sujas-6", window: "V01", cut: "radial", size: 60, seed: 123, partial: 50,
    dirty: 6 },
  { name: "v05-estrutura-48-parcial-25-sujas-4", window: "V05", cut: "estrutura", size: 48, seed: 99, partial: 25,
    dirty: 4 },
  { name: "v02-chumbo-sujas-10", window: "V02", cut: "chumbo", size: 48, seed: 11, partial: 0, dirty: 10 },
  { name: "v06-classico-96-sujas-12", window: "V06", cut: "classico", size: 96, seed: 123456789, partial: 0,
    dirty: 12 },
  { name: "v09-classico-192-parcial-75", window: "V09", cut: "classico", size: 192, seed: 4000000000, partial: 75,
    dirty: 3 },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e M2 nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get M2(){return M2},f,L,R,U,");

const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  // As encomendas da demo com restauro parcial ou sujeira, com uma semente fixa (a do jogo é sorteada ao aceitar).
  const orders = await bench.evaluate(() => Object.entries(window.__gwX.M2)
    .filter(([, e]) => (e.parcial || 0) > 0 || (e.sujas || 0) > 0)
    .map(([id, e]) => ({ id, window: String(e.vitral).toUpperCase(), cut: e.corte, size: e.tamanho,
      partial: e.parcial || 0, dirty: e.sujas || 0 })));
  const all = [...CASES, ...orders.map((e, k) => ({ name: `${e.id.toLowerCase()}-encomenda`, order: e.id,
    window: e.window, cut: e.cut, size: e.size, seed: 31337 + k * 1013, partial: e.partial, dirty: e.dirty }))];
  const cases = [];
  for (const c of all) {
    // HTML: aceitar, sementeMesa = (semente ^ 1540483477) >>> 0.
    const tableSeed = (c.seed ^ 1540483477) >>> 0;
    const r = await bench.evaluate((c) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: c.seed,
        sementeMesa: c.tableSeed, parcial: c.partial, sujas: c.dirty, opcao: (k) => opts[k] ?? null });
      return {
        fixed: m.pecas.map((p, i) => (p.fixa ? i : -1)).filter((i) => i >= 0),
        dirty: m.pecas.map((p, i) => (p.suja ? i : -1)).filter((i) => i >= 0),
        pieces: m.pecas.map((p) => {
          const a = p.anim;
          return [a ? a.x1 : p.x, a ? a.y1 : p.y, p.rot, p.verso ? 1 : 0, p.z];
        }),
      };
    }, { ...c, tableSeed });
    cases.push({ name: c.name, order: c.order ?? null, window: c.window, cut: c.cut, size: c.size, seed: c.seed,
      tableSeed, partial: c.partial, dirty: c.dirty, fixed: r.fixed, dirtyPieces: r.dirty,
      pieces: r.pieces.map((p) => p.map(r6)) });
    console.log(`  ${c.name}: ${r.pieces.length} peças, ${r.fixed.length} no lugar, ${r.dirty.length} sujas`);
  }
  writeJson(goldenOut, { source: SRC, cases }, ["pieces"]);
  console.log(`bench-opening: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
