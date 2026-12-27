// Extrai da bancada do HTML montado como a mesa espalha as peças (D04), chamando o construtor REAL da mesa (new C7)
// e o espalhar(): os giros (_sortearGiros) e as viradas (_sortearVersos) sorteados com a sementeMesa, a casa escolhida
// pelo empacotador nas zonas livres da tela (_escolherCasa, _empacotar, _zonasMundo; mesa grande do ftq_escolherCasa),
// o monte da separação manual e do vidro do corte de estrutura (_monte), as colunas do chumbo com os feltros
// (_feltroSob), a arrumação em grade quando as peças não cabem nas faixas (_layout, _gradeLivre, zCasa ,6), a saída da
// caixa sem movimento reduzido (mover com atraso) e a ordem de empilhar (z). O corte é o do
// it() com as opções padrão (tamanho da mesa a3, peças figurativas do clássico ligadas). Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-scatter.json:
//   { source, cases: [ { name, window, cut, size, seed, options: { rotation, flips, manual, reduced, objective,
//     saucer, reserve }, respread, zHome, big: { zl, zHome } | null, cam: { z, tx, ty }, felts: [ [x, y, w, h] ],
//     pieces: [ [x, y, rot, verso (0/1), z, x0, y0, delay, dur] ], gridMasks: [ [cx, cy, …] ] | null } ] }
//   pieces na ordem de it(vitral, corte, tamanho) (chumbo antes do vidro); x, y é onde a peça fica (o fim da animação),
//   x0, y0 de onde ela sai, delay e dur da animação (null sem animação). respread = quantas vezes o espalhar() rodou
//   depois de abrir. gridMasks (só quando a grade rodou): as células de 10 px de cada peça (_mascara), relativas a
//   round(centro / 10), no giro e verso finais. O antisserrilhado do canvas decide as células da borda, e uma célula a
//   mais muda o lugar escolhido: os testes usam estas para conferir a grade em si (Docs/desvios.md, D04).
//
// Uso: node extract-bench-scatter.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-scatter.json");
const SRC = "bancada · new C7 (_inicial: _sortearGiros, _sortearVersos, _espalharColunas, _escolherCasa, " +
  "ftq_escolherCasa, _empacotar, _zonasMundo, _layout, _gradeLivre, _mascara, _monte, _feltroSob, mover), espalhar";
const O = { rotation: true, flips: true, manual: false, reduced: true, objective: false, saucer: false, reserve: false };
const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v04-classico-48-saida", window: "V04", cut: "classico", size: 48, options: { reduced: false } },
  { name: "v04-classico-48-sem-giros", window: "V04", cut: "classico", size: 48, options: { rotation: false, flips: false } },
  { name: "v04-classico-48-zonas", window: "V04", cut: "classico", size: 48,
    options: { objective: true, saucer: true, reserve: true } },
  // H · streamer.canto: o canto da câmera, que as peças evitam (ftq_zonasExtra).
  { name: "v04-classico-48-canto-inf-dir", window: "V04", cut: "classico", size: 48, options: { corner: "inf_dir" } },
  { name: "v04-classico-48-canto-inf-esq", window: "V04", cut: "classico", size: 48, options: { corner: "inf_esq" }, respread: 1 },
  { name: "v04-classico-48-canto-sup-dir", window: "V04", cut: "classico", size: 48, options: { corner: "sup_dir" } },
  { name: "v04-classico-48-espalhar-2", window: "V04", cut: "classico", size: 48, respread: 2 },
  { name: "v04-classico-48-manual", window: "V04", cut: "classico", size: 48, options: { manual: true } },
  { name: "v01-radial-96", window: "V01", cut: "radial", size: 96, seed: 23 },
  { name: "v02-chumbo", window: "V02", cut: "chumbo", size: 48 },
  { name: "v07-chumbo-grande", window: "V07", cut: "chumbo", size: 48 },
  { name: "v05-estrutura", window: "V05", cut: "estrutura", size: 48 },
  { name: "v05-estrutura-saida", window: "V05", cut: "estrutura", size: 48, options: { reduced: false } },
  { name: "v09-classico-192", window: "V09", cut: "classico", size: 192, seed: 3 },
  { name: "v05-radial-192-grande", window: "V05", cut: "radial", size: 192 },
  { name: "b01-classico-432-grande", window: "B01", cut: "classico", size: 432, options: { reduced: false } },
  { name: "v06-classico-1000-grande", window: "V06", cut: "classico", size: 1000, respread: 1 },
  // O empacotador acha casa no último zoom (,6), sem a grade.
  { name: "v02-chumbo-casa-06", window: "V02", cut: "chumbo", size: 48, seed: 2 },
  // Sem casa nas faixas livres: zCasa = ,6 e a arrumação em grade (_layout com C2(7) nas zonas a ,6).
  { name: "v01-chumbo-grade", window: "V01", cut: "chumbo", size: 48, seed: 1 },
  { name: "v02-chumbo-grade", window: "V02", cut: "chumbo", size: 48, seed: 9 },
  { name: "v03-chumbo-grade-saida", window: "V03", cut: "chumbo", size: 48, seed: 3, options: { reduced: false } },
  { name: "v02-chumbo-grade-espalhar", window: "V02", cut: "chumbo", size: 48, seed: 6, respread: 1 },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 nasce depois do __gwX (inicialização preguiçosa): exposto por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},f,L,R,U,");

const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, respread: 0, ...c0, options: { ...O, ...(c0.options || {}) } };
    const r = await bench.evaluate((c) => {
      const X = window.__gwX, o = c.options;
      X.R.movReduzido = o.reduced;
      X.f.s.opcoes["streamer.canto"] = o.corner ?? "nenhum";
      // Conta as arrumações em grade (_layout) do caso: zCasa ,6 também sai do empacotador.
      const P = X.C7.prototype, layout = P.__layout0 || (P.__layout0 = P._layout);
      let grid = 0;
      P._layout = function (...a) { grid++; return layout.apply(this, a); };
      const opts = { "mesa.rotacao": o.rotation ? "ligada" : "desligada", "mesa.viradas": o.flips ? "ligada" : "desligada",
        "oficio.separacao": o.manual ? "manual" : "auto" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: o.objective, pires: o.saucer, ftqReserva: o.reserve,
        opcao: (k) => opts[k] ?? null });
      const big = m._ftqGrande ? { zl: m._ftqGrande.zl, zHome: m._ftqGrande.zHome } : null;
      for (let n = 0; n < c.respread; n++) m.espalhar(true); // o jogo sempre anima o espalhar (v2, botão Espalhar)
      const cam = m.cam;
      return {
        zHome: m.zCasa, big, cam: { z: cam.zAlvo, tx: cam.txA, ty: cam.tyA },
        felts: m.feltros.map((f) => [f.x, f.y, f.w, f.h]),
        // Na grade, as máscaras do canvas (_mascara, 10 px) de cada peça, no giro e verso finais.
        gridMasks: grid ? m.pecas.map((p) => Array.from(m._mascara(p))) : null,
        pieces: m.pecas.map((p) => {
          const a = p.anim;
          return [a ? a.x1 : p.x, a ? a.y1 : p.y, p.rot, p.verso ? 1 : 0, p.z,
            a ? a.x0 : null, a ? a.y0 : null, a ? -a.t : null, a ? a.dur : null];
        }),
      };
    }, c);
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, options: c.options,
      respread: c.respread, zHome: r.zHome, big: r.big, cam: { z: r6(r.cam.z), tx: r6(r.cam.tx), ty: r6(r.cam.ty) },
      felts: r.felts.map((f) => f.map(r6)), pieces: r.pieces.map((p) => p.map(r6)), gridMasks: r.gridMasks });
    console.log(`  ${c.name}: ${r.pieces.length} peças, casa ${r.zHome}${r.big ? ` (grande, zl ${r.big.zl})` : ""}`);
  }
  writeJson(goldenOut, { source: SRC, cases }, ["pieces", "gridMasks"]);
  console.log(`bench-scatter: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
