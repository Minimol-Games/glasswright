// Extrai da bancada do HTML montado a câmera da mesa (D13), chamando os métodos REAIS da mesa (C7) sobre uma mesa
// mínima: zoom no ponto (zoomEm), arrasto (deslocar), limites (_limitarCam e ftq_limitarCam da mesa grande),
// focar o tabuleiro, centralizar, focar um tapete, a suavização por quadro (atualizar), a qualidade pelo zoom
// (qualidadeDesejada) e a inclinação da mesa 3D (GWTILT). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-camera.json
//   { source, board, scenarios: [ { name, start: { cam, zCasa, grande, refJanela, tilt }, steps: [ { op, args,
//     cam: { z, tx, ty, zAlvo, txA, tyA } } ] } ], quality: [ { z, zAlvo, pxr, teto, q } ],
//     tilt: [ { x, y, fwd: [x, y], inv: [x, y] } ] }
//   Cada passo guarda a câmera inteira depois da operação. "grande" é a mesa grande (_ftqGrande.zl); "refJanela"
//   a referência aberta em janela (margem direita maior).
//
// Uso: node extract-bench-camera.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-camera.json");
const SRC = "bancada · C7.prototype (zoomEm, deslocar, _limitarCam, focarTabuleiro, centralizar, focarTapete, " +
  "atualizar, qualidadeDesejada, telaParaMundo, mundoParaTela), ftq_limitarCam, ftq_zMin e GWTILT";

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e J nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get J(){return J},f,L,R,U,");

// Operações: [nome, ...argumentos]. "zoom" = zoomEm(x, y, fator); "pan" = deslocar(dx, dy); "frame" =
// atualizar(dt); "reduced" liga ou desliga o movimento reduzido; "board" = focarTabuleiro(imediato);
// "center" = centralizar(imediato); "rug" = focarTapete com o tapete {x, y, w, h}; "probe" anota telaParaMundo e
// mundoParaTela de um ponto (sem mudar a câmera).
const SCENARIOS = [
  { name: "normal", start: { zCasa: 1 }, ops: [
    ["zoom", 1200, 700, 1.15], ["zoom", 1200, 700, 1.15], ["zoom", 300, 200, 1.15], ["zoom", 960, 540, 1 / 1.15],
    ["pan", -400, 250], ["pan", 3000, -3000], ["zoom", 1500, 900, 10], ["pan", -5000, -5000], ["zoom", 200, 100, 0.01],
    ["pan", 700, 300], ["zoom", 960, 540, Math.pow(1.0015, 120)], ["zoom", 600, 300, Math.pow(1.012, -40)],
    ["probe", 700, 400], ["board", false], ["frame", 0.016], ["board", true],
  ] },
  { name: "casa", start: { zCasa: 0.78 }, ops: [
    ["center", false], ["frame", 0.016], ["frame", 0.016], ["frame", 0.1], ["frame", 0.5], ["zoom", 1000, 600, 1.6],
    ["frame", 0.033], ["reduced", true], ["frame", 0.016], ["reduced", false], ["center", true],
    ["rug", { x: 1450, y: 200, w: 300, h: 180 }], ["frame", 1], ["rug", { x: 100, y: 820, w: 900, h: 400 }],
  ] },
  { name: "grande", start: { zCasa: 0.7, grande: 0.45 }, ops: [
    ["center", true], ["zoom", 960, 540, 0.1], ["pan", 4000, 0], ["pan", -9000, 3000], ["zoom", 300, 900, 3],
    ["pan", 800, -900], ["zoom", 1700, 120, 1.15], ["pan", -100000, -100000], ["pan", 100000, 100000],
  ] },
  { name: "grande-ref", start: { zCasa: 0.7, grande: 0.5, refJanela: true }, ops: [
    ["center", true], ["zoom", 960, 540, 2], ["pan", -100000, 0], ["pan", 100000, 0], ["zoom", 960, 540, 0.5],
  ] },
  { name: "inclinada", start: { zCasa: 1, tilt: true }, ops: [
    ["probe", 960, 540], ["probe", 200, 100], ["zoom", 1500, 950, 1.15], ["zoom", 300, 120, 1.15], ["probe", 1800, 1000],
    ["pan", -250, 140], ["zoom", 700, 500, 1 / 1.15],
  ] },
];
const QUALITY = [[1, 1, 1, 4], [1.05, 1, 1, 4], [1.06, 1, 2, 4], [1.2, 1.7, 2, 4], [2.1, 1, 1.5, 4], [2.2, 2.5, 2, 4],
  [2.5, 2.5, 2, 2], [0.6, 0.6, 3, 4], [1.6, 1.61, 1.25, 4]];
const TILT = [[960, 540], [0, 0], [1920, 1080], [300, 900], [1700, 150], [1234.5, 678.9]];

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const r = await bench.evaluate(`(() => {
    const X = window.__gwX, C7 = X.C7, R = X.R, G = window.GWTILT;
    const tiltEl = { isConnected: true, classList: { contains: (c) => c === "on" } };
    const savedEl = G.el, savedReduced = R.movReduzido, savedPxr = R.pxr, savedTeto = R.tetoMesa;
    const cam = (m) => { const c = m.cam; return { z: c.z, tx: c.tx, ty: c.ty, zAlvo: c.zAlvo, txA: c.txA, tyA: c.tyA }; };
    try {
      R.movReduzido = false;
      const scenarios = ${JSON.stringify(SCENARIOS)}.map((sc) => {
        const m = Object.create(C7.prototype);
        m.cam = { z: 1, tx: 0, ty: 0, zAlvo: 1, txA: 0, tyA: 0 };
        m.zCasa = sc.start.zCasa; m.pecas = []; m.fx = []; m.verificarQualidade = () => {};
        m._ftqGrande = sc.start.grande ? { zl: sc.start.grande, zHome: sc.start.zCasa } : null;
        m.refModo = sc.start.refJanela ? "janela" : null; m.refMinimizada = false;
        G.el = sc.start.tilt ? tiltEl : null;
        let rug = null;
        m.monte = () => ({ tapete: rug });
        const steps = sc.ops.map(([op, ...args]) => {
          const step = { op, args };
          if (op === "zoom") m.zoomEm(...args);
          else if (op === "pan") m.deslocar(...args);
          else if (op === "frame") {
            // A câmera é a primeira coisa do atualizar; o resto (peças, efeitos, luz) não existe nesta mesa mínima.
            try { m.atualizar(...args); } catch { /* o resto do quadro */ }
          }
          else if (op === "reduced") R.movReduzido = args[0];
          else if (op === "board") m.focarTabuleiro(...args);
          else if (op === "center") m.centralizar(...args);
          else if (op === "rug") { rug = args[0]; m.focarTapete("x"); }
          else if (op === "probe") {
            const w = m.telaParaMundo(args[0], args[1]), s = m.mundoParaTela(w.x, w.y);
            step.world = [w.x, w.y]; step.screen = [s.x, s.y];
          }
          step.cam = cam(m);
          return step;
        });
        return { name: sc.name, start: sc.start, steps };
      });
      R.movReduzido = false;
      const quality = ${JSON.stringify(QUALITY)}.map(([z, zAlvo, pxr, teto]) => {
        R.pxr = pxr; R.tetoMesa = teto;
        const m = Object.create(C7.prototype);
        m.cam = { z, zAlvo };
        return { z, zAlvo, pxr, teto, q: m.qualidadeDesejada() };
      });
      G.el = tiltEl;
      const tilt = ${JSON.stringify(TILT)}.map(([x, y]) => {
        const f = G.fwd(x, y), i = G.inv(x, y);
        return { x, y, fwd: [f.x, f.y], inv: [i.x, i.y] };
      });
      return { board: [X.J.x, X.J.y, X.J.w, X.J.h], tiltParams: { angle: G.A, scale: G.S, perspective: G.P },
        scenarios, quality, tilt };
    } finally {
      G.el = savedEl; R.movReduzido = savedReduced; R.pxr = savedPxr; R.tetoMesa = savedTeto;
    }
  })()`);
  for (const sc of r.scenarios) console.log(`  ${sc.name}: ${sc.steps.length} passos, fim z ${sc.steps.at(-1).cam.zAlvo.toFixed(3)}`);
  writeJson(out, { source: SRC, ...r }, ["steps", "quality", "tilt"]);
} finally {
  await browser.close();
}
