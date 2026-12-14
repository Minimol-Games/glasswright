// Extrai da bancada do HTML montado o pó de giz do polimento (D07), chamando o gwPoPrepara REAL sobre a mesa real
// (new C7) com os pontos da solda real (V7._gwInit, como o _terminar grava em mesa._gwPontos): o tamanho do raster
// (GS = ,4), a grade de células de 22 px, o pó de cada célula nas três camadas (dA, dB, dC), a parte da borda (cf),
// os pixels de dentro de cada célula (ncell), as células dos cantos e o total inicial (S0). Depois passa o pano real
// (P.escovar, como o escovar do ftq_polir: o primeiro ponto do traço escova só ele) por roteiros e grava o progresso,
// a limpeza sob o pano, os cantos, o pó que sobra por camada e as partículas de poeira (ftx_poeira a cada 60 px).
// Em duas mesas grava também as máscaras do raster (chumbo, fora da silhueta e o alfa do blur), para o Core conferir
// a conta exata do pó separada do raster do canvas. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-polish.json:
//   { source, tables: [ { name, window, cut, size, width, height, origin: [ox, oy], scale, points: [ [x, y, chave,
//     boa, suj] ], raster: [gw, gh], grid: [cols, rows], total, cornerTotal, corners: [i], cells: { a, b, c, edge,
//     count }, masks?: { lead, outside, blur }, strokes: [ { name, calls: [ [i, x, y, prog, limpo] ], dust, corners,
//     cornersLeft, left: [a, b, c] } ] } ] }
//   x, y dos pontos e dos traços em px do tabuleiro (a origem é a do tabuleiro, como o local do ftq_polir).
//   O pó das células sai arredondado a 1e-6, menos nas mesas com máscaras (float32 exato).
//   Máscaras: lead e outside em RLE "valor:n,…" linha a linha; blur em base64 dos bytes de alfa.
//
// Uso: node extract-bench-polish.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-polish.json");
const SRC = "bancada · gwPoPrepara (comp, estampa, escovar, cantos) sobre new C7 com os _gwPontos do V7._gwInit";
const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48, masks: true },
  { name: "b02-radial-25", window: "B02", cut: "radial", size: 25, masks: true },
  { name: "v01-radial-60", window: "V01", cut: "radial", size: 60 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "v09-classico-192", window: "V09", cut: "classico", size: 192 },
  { name: "v07-classico-16-sem-solda", window: "V07", cut: "classico", size: 16, noSolder: true },
];
// Traços em frações do tabuleiro (W, H); cada ponto é um pointermove (o primeiro, o pointerdown).
const line = (x0, y0, x1, y1, step) => (W, H) => {
  const a = [x0 * W, y0 * H], b = [x1 * W, y1 * H], n = Math.max(1, Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / step));
  return Array.from({ length: n + 1 }, (_, k) => [a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n]);
};
const zigzag = (rowsGap, step) => (W, H) => {
  const out = [];
  for (let y = 20, k = 0; y < H; y += rowsGap, k++) {
    const row = line(0, 0, 1, 0, step)(W, H).map(([x]) => [k % 2 ? W - x : x, y]);
    out.push(...row);
  }
  return out;
};
const STROKES = [
  { name: "linha", path: line(.1, .5, .9, .5, 15) },
  { name: "pulo", path: (W, H) => [[.2 * W, .2 * H], [.8 * W, .8 * H], [.8 * W, .2 * H]] },
  { name: "canto", path: (W, H) => [[6, 6], [40, 20], [12, 44], [30, 70], [8, 90]] },
  { name: "ziguezague", path: zigzag(46, 18) },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7, V7 e gwPoPrepara vivem no escopo da bancada: expostos por getter. O pó das células e o que sobra são variáveis
// locais do gwPoPrepara: expostos num _d. As partículas de poeira são contadas antes de chamar o ftx_poeira.
const patch = (html) => {
  html = replaceOnce(html, "__gwX={f,L,R,U,",
    "__gwX={get C7(){return C7},get V7(){return V7},get gwPoPrepara(){return gwPoPrepara},f,L,R,U,");
  html = replaceOnce(html, "AL,reset(){",
    "AL,_d:()=>({dA,dB,dC,cf,ncell,canto,cantoS0,S0,gw,gh,cols,rows,blur,mL,mO,rem}),reset(){");
  html = replaceOnce(html, 'ftx_poeira(st.x,st.y,2,"#eae5db")',
    '(window.__gwPoeira=(window.__gwPoeira||0)+1,ftx_poeira(st.x,st.y,2,"#eae5db"))');
  return html;
};

const r6 = (x) => Math.round(x * 1e6) / 1e6;

const { browser, bench } = await openGame({ patchHtml: patch });
try {
  const tables = [];
  for (const c of CASES) {
    const W0 = await bench.evaluate((c) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      X.R.baixoConsumo = false;
      X.f.s.flags.gwSoldaTut = true;
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, opcao: () => null });
      m._gwPontos = undefined;
      if (!c.noSolder) {
        const v = new X.V7(m, { curto: false, modo: "gesto", clique: false });
        const g = v._gwInit();
        // Notas e sujeira variadas nas chaves (como depois de uma solda à mão), na forma do _terminar.
        g.chaves.forEach((j, i) => { j.q = i % 3 === 1 ? "boa" : "limpo"; j.suj = i % 4 === 3 ? 1.5 : i % 4; });
        m._gwPontos = g.chaves.concat(g.resto).map((j) => ({ x: j.x, y: j.y, q: j.q || "limpo", chave: !!j.chave,
          suj: j.suj || 0 }));
      }
      window.__gwPoMesa = m;
      return [m.v.W * m.s, m.v.H * m.s];
    }, c);
    const strokes = STROKES.map((s) => ({ name: s.name, path: s.path(W0[0], W0[1]) }));
    const r = await bench.evaluate(({ c, strokes }) => {
      const X = window.__gwX, m = window.__gwPoMesa, v = m.v, s = m.s, W = v.W * s, H = v.H * s;
      const cv = document.createElement("canvas");
      cv.width = Math.round(W);
      cv.height = Math.round(H);
      const g = cv.getContext("2d");
      const sil = v.silhueta.map((q) => [q[0] * s, q[1] * s]);
      const P = X.gwPoPrepara(m, g, W, H, 1, sil);
      const d = P._d();
      const out = {
        width: W, height: H, origin: [m.ox, m.oy], scale: s,
        points: (m._gwPontos || []).map((p) => [p.x - m.ox, p.y - m.oy, p.chave, p.q === "boa", p.suj]),
        raster: [d.gw, d.gh], grid: [d.cols, d.rows], total: d.S0, cornerTotal: d.cantoS0, corners: [...d.canto],
        cells: { a: [...d.dA], b: [...d.dB], c: [...d.dC], edge: [...d.cf], count: [...d.ncell] },
      };
      if (c.masks) {
        const rle = (get) => {
          const parts = [];
          let cur = get(0), n = 0;
          for (let i = 0; i < d.gw * d.gh; i++) {
            const x = get(i);
            if (x === cur) n++;
            else { parts.push(cur + ":" + n); cur = x; n = 1; }
          }
          parts.push(cur + ":" + n);
          return parts.join(",");
        };
        let bin = "";
        for (let i = 0; i < d.gw * d.gh; i++) bin += String.fromCharCode(d.blur[i * 4 + 3]);
        out.masks = { lead: rle((i) => d.mL[i]), outside: rle((i) => d.mO[i]), blur: btoa(bin) };
      }
      out.strokes = strokes.map((st) => {
        P.reset();
        window.__gwPoeira = 0;
        let ult = null;
        const calls = st.path.map(([x, y]) => {
          const a = ult || [x, y], res = P.escovar(a, [x, y]);
          ult = [x, y];
          return [x, y, res.prog, res.limpo];
        });
        const sum = (arr) => arr.reduce((t, x) => t + x, 0);
        return { name: st.name, calls, dust: window.__gwPoeira, corners: P.cantos(), cornersLeft: m._gwPo.cantosRem(),
          left: [sum(d.rem[0]), sum(d.rem[1]), sum(d.rem[2])] };
      });
      return out;
    }, { c, strokes });
    const t = { name: c.name, window: c.window, cut: c.cut, size: c.size, ...r };
    // O ziguezague guarda uma chamada a cada 8 (e a última); as outras chamadas são conferidas pelo pó que sobra.
    t.strokes = t.strokes.map((st) => ({ ...st, calls: st.calls.map((k, i) => ({ i, x: r6(k[0]), y: r6(k[1]),
      prog: k[2], clean: k[3] })).filter((k) => st.name !== "ziguezague" || k.i % 8 === 7 || k.i === st.calls.length - 1)
      .map((k) => [k.i, k.x, k.y, k.prog, k.clean]) }));
    if (!c.masks) for (const k of Object.keys(t.cells)) t.cells[k] = t.cells[k].map(r6);
    tables.push(t);
    const last = t.strokes.map((st) => `${st.name} ${st.calls.at(-1)[3].toFixed(3)}`).join(", ");
    console.log(`  ${c.name}: raster ${t.raster.join("×")}, ${t.grid.join("×")} células, S0 ${t.total.toFixed(2)}, ` +
      `${t.corners.length} nos cantos; ${last}`);
  }
  writeJson(goldenOut, { source: SRC, tables }, ["calls", "points"]);
  console.log(`bench-polish: ${tables.length} mesas -> ${goldenOut}`);
} finally {
  await browser.close();
}
