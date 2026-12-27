// Extrai da bancada do HTML montado o desenho da solda (D06): dirige a solda REAL (new V7 com o GWSoldaInstall) sobre
// a mesa real (new C7) por roteiros, como o extract-bench-solder-gesture, e depois de cada passo chama o desenhar dela
// sobre um contexto 2D falso que grava cada fill e stroke: o caminho (arcos, elipses, linhas e retângulos de cantos
// redondos), a transformação (translate e rotate, a do ferro), a tinta (cor ou gradiente radial), o globalAlpha, a
// largura do traço e a mistura (source-over ou lighter). Entram a base, o ferro e o vapor (_desenharBase,
// _desenharFerro, _vapor) e a rede acesa pela luz: o drawImage do _canvasJuntas em screen, recortado pelo círculo
// da luz, e o próprio _canvasJuntas (os caminhos do Path2D e cada stroke, espiados no canvas real). Os rótulos com texto
// (o "Pontos k de n", o do medidor e os chips das notas do _gwChips: o roundRect desenhado com a fonte ligada e o
// fillText, com a largura medida pelo canvas real na fonte da bancada) vão à parte, em labels, e o selo do fim (o div
// .gw-selo do gwSelo), em seal. Fica de fora o que é de outra fatia: a fumaça (_ftxFumos). Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-solder-art.json:
//   { source, dt, cases: [ { name, window, cut, size, pieces, short, mode, click, tutorial, reduced, low?, network, steps: [
//   { op, x, y, n, draw, labels, seal? } ] } ] }; labels: [ ["box", "f" | "s", x, y, w, h, r, tinta, largura, alfa] |
//   ["text", texto, x, y, fonte, alinhamento, linha de base, tinta, alfa, largura medida] ]; seal: [texto]; network = { pad, q, width, height, strokes: [ [largura, cor, filtro, junção, ponta] ],
//   paths: [ [ [x, y]… ] ], closed: [bool] } (o canvas da rede, em px da mesa); draw: [ [tipo, mistura, alfa, largura,
//   tinta, caminho, matriz?] ], tipo "f" (fill), "s" (stroke) ou "i" (drawImage da rede: tinta ["img", x, y, w, h] e
//   caminho o do recorte), mistura 0 (source-over), 1 (lighter) ou 2 (screen); tinta ["c", r, g, b, a], ["r", x0, y0, r0, x1, y1, r1, [o, r, g, b, a]…] ou ["l", x0, y0, x1, y1, [o, r, g, b, a]…];
//   caminho [ ["arc", x, y, r, a0, a1] | ["ellipse", x, y, rx, ry, rot, a0, a1] | ["move", x, y] | ["line", x, y] |
//   ["rrect", x, y, w, h, r] | ["close"] ], nas coordenadas locais; matriz [a, b, c, d, e, f] da transformação, só
//   quando não é a identidade.
//
// Uso: node extract-bench-solder-art.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-solder-art.json");
const SRC = "bancada · V7 com GWSoldaInstall (desenhar, _gwGota, _gwPo, _gwMedidor, _desenharBase, _desenharFerro, " +
  "_vapor, rótulos, _gwChips e gwSelo) sobre new C7, quadros de 1/60 s, " +
  "contexto 2D falso";
const DT = 1 / 60;

const hold = (key, n) => [{ op: "move", key }, { op: "down", key }, { op: "frames", n }, { op: "up" }];
// O gesto inteiro, com o medidor em cada trecho da volta: antes da faixa, dentro, passou e tarde. Antes, os avisos
// dos chips: o aperto fora das juntas (de novo antes de 1,2 s, sem aviso, e depois, na beira da direita) e o toque.
const GESTURE = [
  { op: "frames", n: 3 },
  { op: "move", at: [700, 900] },
  { op: "frames", n: 5 },
  { op: "down", at: [700, 900] }, { op: "up" }, { op: "frames", n: 4 }, { op: "frames", n: 10 },
  { op: "down", at: [720, 880] }, { op: "up" }, { op: "frames", n: 70 },
  { op: "down", at: [1700, 500] }, { op: "up" }, { op: "frames", n: 30 },
  { op: "move", key: 0 }, { op: "frames", n: 2 },
  { op: "down", key: 0 }, { op: "up" }, { op: "frames", n: 8 },
  { op: "down", key: 0 }, { op: "frames", n: 30 }, { op: "frames", n: 30 }, { op: "up" },
  { op: "frames", n: 4 }, { op: "frames", n: 6 }, { op: "frames", n: 30 },
  ...hold(1, 18),
  { op: "frames", n: 6 }, { op: "frames", n: 12 },
  { op: "move", key: 1 }, { op: "down", key: 1 }, { op: "frames", n: 60 }, { op: "frames", n: 20 },
  { op: "frames", n: 10 }, { op: "up" },
  { op: "frames", n: 10 },
  { op: "move", key: 2 }, { op: "down", key: 2 }, { op: "frames", n: 95 }, { op: "frames", n: 10 },
  ...hold(2, 60), ...hold(3, 50),
  { op: "frames", n: 30 },
  { op: "move", at: [1300, 300] }, { op: "frames", n: 2 },
  ...hold(4, 70),
  { op: "frames", n: 20 }, { op: "frames", n: 20 }, { op: "frames", n: 40 }, { op: "frames", n: 30 },
  { op: "frames", n: 30 }, { op: "frames", n: 30 }, { op: "frames", n: 40 }, { op: "frames", n: 60 },
];
const CASES = [
  { name: "v04-gesto", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", steps: GESTURE },
  { name: "v04-gesto-baixo-consumo", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", low: true,
    steps: GESTURE },
  { name: "v04-gesto-reduzido", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", reduced: true,
    steps: GESTURE },
  {
    name: "v01-clique", window: "V01", cut: "radial", size: 60, short: true, mode: "gesto", click: true,
    steps: [
      { op: "move", key: 2 }, { op: "frames", n: 2 },
      { op: "down", key: 2 }, { op: "up" }, { op: "frames", n: 5 }, { op: "frames", n: 40 },
      { op: "down", key: 0 }, { op: "up" }, { op: "down", key: 1 }, { op: "up" },
      { op: "down", key: 3 }, { op: "up" }, { op: "down", key: 4 }, { op: "up" },
      { op: "frames", n: 30 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
    ],
  },
  {
    name: "v05-automatica", window: "V05", cut: "estrutura", size: 48, short: false, mode: "automatica",
    steps: [
      { op: "frames", n: 20 }, { op: "frames", n: 31 }, { op: "frames", n: 60 }, { op: "frames", n: 300 },
      { op: "frames", n: 300 }, { op: "frames", n: 40 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
    ],
  },
  {
    name: "v04-tutorial", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", tutorial: true,
    steps: [
      { op: "frames", n: 2 },
      { op: "move", key: 1 }, { op: "frames", n: 2 },
      ...hold(0, 60), { op: "frames", n: 10 },
      ...hold(1, 60),
    ],
  },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get V7(){return V7},f,L,R,U,");

const r6 = (x) => Math.round(x * 1e6) / 1e6;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c of CASES) {
    // As fontes dos rótulos, para o measureText medir como na mesa.
    await bench.evaluate(() => Promise.all(["700 17px 'DM Sans'", "700 19px 'DM Sans'", "bold 22px 'DM Sans'"].map((f) => document.fonts.load(f))));
    const { pieces, steps, network } = await bench.evaluate(({ c, dt }) => {
      const X = window.__gwX;
      X.R.movReduzido = !!c.reduced;
      X.R.baixoConsumo = !!c.low;
      X.f.s.flags.gwSoldaTut = !c.tutorial;
      let root = document.querySelector(".t06");
      if (!root) {
        root = document.createElement("div");
        root.className = "t06";
        document.body.append(root);
      }
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, opcao: () => null });
      const v = new X.V7(m, { curto: !!c.short, modo: c.mode, clique: !!c.click, aoFim: () => {} });
      const g = v._gwInit();
      // O que é de outra fatia não desenha.
      for (const k of ["_ftxFumos"]) v[k] = () => {};
      // O canvas da rede, feito uma vez pelo _canvasJuntas real, com o Path2D e o stroke espiados.
      const P = Path2D.prototype, C = CanvasRenderingContext2D.prototype;
      const saved = { m: P.moveTo, l: P.lineTo, c: P.closePath, s: C.stroke };
      const netPaths = [], netStrokes = [];
      P.moveTo = function (x, y) { netPaths.push({ pts: [[x, y]], closed: false }); return saved.m.call(this, x, y); };
      P.lineTo = function (x, y) { netPaths.at(-1).pts.push([x, y]); return saved.l.call(this, x, y); };
      P.closePath = function () { netPaths.at(-1).closed = true; return saved.c.call(this); };
      C.stroke = function (...a) {
        netStrokes.push([this.lineWidth, this.strokeStyle, this.filter, this.lineJoin, this.lineCap]);
        return saved.s.apply(this, a);
      };
      // Fora da tela o q da mesa é 0 (canvas 1 × 1); 1,5 exercita o ceil do tamanho do canvas.
      m.q = 1.5;
      let net;
      try { net = v._canvasJuntas(); } finally { P.moveTo = saved.m; P.lineTo = saved.l; P.closePath = saved.c; C.stroke = saved.s; }

      // O contexto falso: guarda o estado do canvas e grava cada fill/stroke com o caminho atual.
      const color = (s) => {
        if (typeof s !== "string") return s;
        s = s.trim();
        if (s[0] === "#") {
          let h = s.slice(1);
          if (h.length === 3) h = h.split("").map((x) => x + x).join("");
          return [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16), 1];
        }
        const n = s.slice(s.indexOf("(") + 1, s.indexOf(")")).split(",").map(Number);
        return [n[0], n[1], n[2], n.length > 3 ? n[3] : 1];
      };
      const paint = (s) => s && s.radial ? ["r", ...s.radial, ...s.stops] : s && s.linear ? ["l", ...s.linear, ...s.stops]
        : ["c", ...color(s)];
      const make = () => {
        let st = { globalAlpha: 1, fillStyle: "#000", strokeStyle: "#000", lineWidth: 1,
          globalCompositeOperation: "source-over", lineCap: "butt", font: "", textAlign: "", textBaseline: "" };
        const stack = [];
        let path = [], label = false, box = null, clipped = 0, clip = null, m = [1, 0, 0, 1, 0, 0];
        const draws = [], labels = [];
        const blend = () => ({ lighter: 1, screen: 2 })[st.globalCompositeOperation] || 0;
        const rec = (kind) => {
          if (label && box && !clipped) {
            labels.push(["box", kind, ...box, paint(kind === "f" ? st.fillStyle : st.strokeStyle),
              kind === "s" ? st.lineWidth : 0, st.globalAlpha]);
            return;
          }
          if (label || clipped) return;
          const d = [kind, blend(), st.globalAlpha,
            kind === "s" ? st.lineWidth : 0, paint(kind === "f" ? st.fillStyle : st.strokeStyle), path.slice()];
          if (m.join() !== "1,0,0,1,0,0") d.push(m.slice());
          draws.push(d);
        };
        const ctx = {
          save() { stack.push({ ...st, clipped, clip, m: m.slice() }); },
          restore() {
            const s = stack.pop();
            if (s) { clipped = s.clipped; clip = s.clip; m = s.m; delete s.clipped; delete s.clip; delete s.m; st = s; }
          },
          translate(x, y) { m[4] += m[0] * x + m[2] * y; m[5] += m[1] * x + m[3] * y; },
          rotate(r) {
            const c = Math.cos(r), s = Math.sin(r), [a, b, cc, d] = m;
            m[0] = a * c + cc * s; m[1] = b * c + d * s; m[2] = cc * c - a * s; m[3] = d * c - b * s;
          },
          beginPath() { path = []; label = false; box = null; },
          arc(x, y, r, a0, a1) { path.push(["arc", x, y, r, a0, a1]); },
          ellipse(x, y, rx, ry, rot, a0, a1) { path.push(["ellipse", x, y, rx, ry, rot, a0, a1]); },
          moveTo(x, y) { path.push(["move", x, y]); },
          lineTo(x, y) { path.push(["line", x, y]); },
          // O roundRect dos rótulos vem com a fonte ligada (o "Pontos k de n"); o da base e o do ferro, sem.
          roundRect(x, y, w, h, r) {
            if (st.font) { label = true; box = [x, y, w, h, r]; } else path.push(["rrect", x, y, w, h, r]);
          },
          closePath() { path.push(["close"]); },
          rect() { label = true; },
          fill() { rec("f"); },
          stroke() { rec("s"); },
          clip() { clipped = 1; clip = path.slice(); },
          drawImage(img, x, y, w, h) {
            if (img === net) draws.push(["i", blend(), st.globalAlpha, 0, ["img", x, y, w, h], clip || []]);
          },
          // O texto do rótulo, com a largura medida pelo canvas real na mesma fonte.
          fillText(t, x, y) {
            if (clipped) return;
            measure.font = st.font;
            labels.push(["text", String(t), x, y, st.font, st.textAlign, st.textBaseline, paint(st.fillStyle),
              st.globalAlpha, measure.measureText(String(t)).width]);
          },
          strokeText() {},
          measureText(t) { measure.font = st.font; return measure.measureText(String(t)); },
          setLineDash() {},
          createRadialGradient(x0, y0, r0, x1, y1, r1) {
            const gr = { radial: [x0, y0, r0, x1, y1, r1], stops: [] };
            gr.addColorStop = (o, s) => gr.stops.push([o, ...color(s)]);
            return gr;
          },
          createLinearGradient(x0, y0, x1, y1) {
            const gr = { linear: [x0, y0, x1, y1], stops: [] };
            gr.addColorStop = (o, s) => gr.stops.push([o, ...color(s)]);
            return gr;
          },
        };
        for (const k of Object.keys(st))
          Object.defineProperty(ctx, k, { get: () => st[k], set: (x) => { st[k] = x; } });
        return { ctx, draws, labels };
      };
      const measure = document.createElement("canvas").getContext("2d");

      const at = (s) => (s.at ? s.at : [g.chaves[s.key].x, g.chaves[s.key].y]);
      const out = [];
      for (const s of c.steps) {
        const step = { op: s.op };
        if (s.op === "move") { const p = at(s); step.x = p[0]; step.y = p[1]; v.mover(p[0], p[1]); }
        else if (s.op === "down") { const p = at(s); step.x = p[0]; step.y = p[1]; v.baixo(p[0], p[1]); }
        else if (s.op === "up") v.cima();
        else { step.n = s.n; for (let k = 0; k < s.n; k++) v.atualizar(dt); }
        const { ctx, draws, labels } = make();
        v.desenhar(ctx);
        step.draw = draws;
        step.labels = labels;
        // O selo do fim (gwSelo): o div .gw-selo que a solda põe na tela da bancada.
        const seals = [...root.querySelectorAll(".gw-selo")];
        if (seals.length) step.seal = seals.map((e) => e.textContent);
        for (const e of seals) e.remove();
        out.push(step);
      }
      root.remove();
      return { pieces: m.pecas.length, steps: out, network: { pad: net.pad, q: m.q, width: net.width,
        height: net.height, strokes: netStrokes, paths: netPaths.map((p) => p.pts), closed: netPaths.map((p) => p.closed) } };
    }, { c, dt: DT });
    const rp = (p) => p[0] === "c" ? ["c", ...p.slice(1).map(r6)] : p[0] === "img" ? ["img", ...p.slice(1).map(r6)]
      : p[0] === "l" ? ["l", ...p.slice(1, 5).map(r6), ...p.slice(5).map((s) => s.map(r6))]
      : ["r", ...p.slice(1, 7).map(r6), ...p.slice(7).map((s) => s.map(r6))];
    const rd = (d) => [d[0], d[1], r6(d[2]), r6(d[3]), rp(d[4]), d[5].map((s) => [s[0], ...s.slice(1).map(r6)]),
      ...(d[6] ? [d[6].map(r6)] : [])];
    // Rótulo: ["box", tipo, x, y, w, h, r, tinta, largura, alfa] ou ["text", texto, x, y, fonte, alinhamento,
    // linha de base, tinta, alfa, largura medida].
    const rl = (l) => l[0] === "box" ? ["box", l[1], ...l.slice(2, 7).map(r6), rp(l[7]), r6(l[8]), r6(l[9])]
      : ["text", l[1], r6(l[2]), r6(l[3]), l[4], l[5], l[6], rp(l[7]), r6(l[8]), r6(l[9])];
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, pieces, short: !!c.short, mode: c.mode,
      click: !!c.click, tutorial: !!c.tutorial, reduced: !!c.reduced, ...(c.low && { low: true }),
      network: { ...network, paths: network.paths.map((p) => p.map((q) => q.map(r6))) },
      steps: steps.map((s) => ({ op: s.op, x: s.x == null ? undefined : r6(s.x), y: s.y == null ? undefined : r6(s.y),
        n: s.n, draw: s.draw.map(rd), labels: s.labels.map(rl), seal: s.seal })) });
    const total = steps.reduce((a, s) => a + s.draw.length, 0);
    console.log(`  ${c.name}: ${steps.length} passos, ${total} desenhos`);
  }
  writeJson(goldenOut, { source: SRC, dt: DT, cases }, ["draw", "labels"]);
  console.log(`bench-solder-art: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
