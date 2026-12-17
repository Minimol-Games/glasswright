// Extrai da bancada as mãos dos gestos (D10, HTML: A5, criadas pelo k7): o tempo parado que as acende (atraso de 3,5 s
// no limpar e no varrer, 2,5 s no soldar, ,9 s no girar), o relógio do laço e o desenho de cada uma (o círculo do pano
// no limpar, a faixa larga no varrer, o pontilhado até a primeira junta no soldar, o arco, a seta e a pílula no girar,
// e a mão), com e sem movimento reduzido. A classe roda de verdade, com peças e mesa de mentira (ela só lê x, y, bb,
// escalaVis, s e os pontos) e um contexto de canvas que grava as chamadas. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-gesture-hands.json
//   { source, cases: [ { name, tipo, atraso, opts, steps: [ { op, dt?, reduzido?, parado, t, ativa, encerrada,
//     draws? } ] } ] }
//   draws: uma entrada por stroke/fill, com o estado do canvas: { kind: "stroke"|"fill"|"hand", alpha, style,
//     lineWidth, cap, dash, path: [ ["move", x, y] | ["line", x, y] | ["arc", x, y, r, a0, a1] | ["roundRect", x, y, w,
//     h, r] ], tx, ty, scale, fillStyle, strokeStyle, text? }
//
// Uso: node extract-bench-gesture-hands.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-gesture-hands.json");
const SRC = "bancada · A5 (atualizar, ativa, desenhar, _mao), k7 (atrasos), I1 (área do varrer)";

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get A5(){return A5},f,L,R,U,");

// Os pontos do soldar: 21 pontos da base do ferro até a primeira junta-chave (GWSoldaInstall: this.pts).
const base = [560 + 800 + 78, 140 + 800 - 150];
const key = [812.5, 611.25];
const solderPts = Array.from({ length: 21 }, (_, i) => [base[0] + (key[0] - base[0]) * i / 20, base[1] + (key[1] - base[1]) * i / 20]);

// Passos: avança até acender e depois em pedaços que cobrem os laços (2,4 s no limpar, 2,6 s no varrer, 3 s no soldar,
// 1,6 s no girar), desenhando a cada passo; o reduzido desenha o mesmo quadro de novo com R.movReduzido.
const ticks = (delay, loop) => {
  const out = [{ op: "advance", dt: delay * .5 }, { op: "draw" }, { op: "advance", dt: delay * .5 - .01 }, { op: "draw" },
    { op: "advance", dt: .01 }, { op: "draw" }];
  for (let k = 0; k < 14; k++) {
    out.push({ op: "advance", dt: loop / 11 + .013 * k });
    out.push({ op: "draw" });
    if (k % 4 === 1) out.push({ op: "draw", reduzido: true });
  }
  out.push({ op: "end" }, { op: "advance", dt: 1 }, { op: "draw" });
  return out;
};

const cases = [
  { name: "limpar", tipo: "limpar", opts: { atraso: 3.5, raio: 26, peca: { x: 300, y: 420, bb: { w: 120, h: 86 }, escalaVis: 1 } }, s: 1.25, loop: 2.4 },
  { name: "limpar-pano-macio", tipo: "limpar", opts: { atraso: 3.5, raio: 40, peca: { x: 260, y: 640, bb: { w: 64, h: 150 }, escalaVis: .6 } }, s: .8, loop: 2.4 },
  { name: "limpar-sem-peca", tipo: "limpar", opts: { atraso: 3.5, raio: 26, peca: null }, s: 1, loop: 2.4 },
  { name: "varrer", tipo: "varrer", opts: { atraso: 3.5, ret: { x: 560, y: 200, w: 800, h: 560 } }, s: 1, loop: 2.6 },
  { name: "soldar", tipo: "soldar", opts: { atraso: 2.5, pts: solderPts }, s: 1, loop: 3 },
  { name: "soldar-sem-pontos", tipo: "soldar", opts: { atraso: 2.5, pts: null }, s: 1, loop: 3 },
  { name: "girar", tipo: "girar", opts: { atraso: .9, peca: { x: 1500, y: 380, bb: { w: 90, h: 140 } }, rotulo: "R · botão direito" }, s: 1.1, loop: 1.6 },
  { name: "girar-gamepad", tipo: "girar", opts: { atraso: .9, peca: { x: 700, y: 900, bb: { w: 200, h: 60 } }, rotulo: "LB · RB" }, s: .7, loop: 1.6 },
];

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const out = [];
  for (const c of cases) {
    const steps = ticks(c.opts.atraso, c.loop);
    const rows = await bench.evaluate(({ c, steps }) => {
      const X = window.__gwX;
      X.R.movReduzido = false;
      const o = { atraso: c.opts.atraso };
      if ("raio" in c.opts) o.raio = c.opts.raio;
      if ("peca" in c.opts) o.peca = () => c.opts.peca;
      if ("ret" in c.opts) o.ret = c.opts.ret;
      if ("pts" in c.opts) o.pts = () => c.opts.pts;
      if ("rotulo" in c.opts) o.rotulo = () => c.opts.rotulo;
      const h = new X.A5(c.tipo, { s: c.s }, o);
      const measure = document.createElement("canvas").getContext("2d");
      const ctx = () => {
        const st = [];
        let s = { alpha: 1, fillStyle: "#000", strokeStyle: "#000", lineWidth: 1, cap: "butt", dash: [], tx: 0, ty: 0, scale: 1, font: "" };
        let path = [];
        const draws = [];
        const rec = (kind, extra = {}) => draws.push({ kind, alpha: s.alpha, style: kind === "stroke" ? s.strokeStyle : s.fillStyle,
          lineWidth: s.lineWidth, cap: s.cap, dash: s.dash.slice(), path: path.slice(), tx: s.tx, ty: s.ty, scale: s.scale, ...extra });
        const a = {
          save() { st.push({ ...s, dash: s.dash.slice() }); },
          restore() { s = st.pop(); },
          translate(x, y) { s.tx += x * s.scale; s.ty += y * s.scale; },
          scale(k) { s.scale *= k; },
          beginPath() { path = []; },
          moveTo(x, y) { path.push(["move", x, y]); },
          lineTo(x, y) { path.push(["line", x, y]); },
          arc(x, y, r, a0, a1) { path.push(["arc", x, y, r, a0, a1]); },
          roundRect(x, y, w, h, r) { path.push(["roundRect", x, y, w, h, r]); },
          setLineDash(d) { s.dash = d.slice(); },
          stroke(p) { if (p) draws[draws.length - 1].handStroke = s.strokeStyle; else rec("stroke"); },
          fill(p) { if (p) rec("hand", { fillStyle: s.fillStyle, strokeStyle: s.strokeStyle, path: [] }); else rec("fill"); },
          measureText(t) { measure.font = s.font; return measure.measureText(t); },
          fillText(t, x, y) { draws.push({ kind: "text", text: t, x, y, style: s.fillStyle, alpha: s.alpha, font: s.font, align: s.align, baseline: s.baseline }); },
        };
        const props = { globalAlpha: "alpha", fillStyle: "fillStyle", strokeStyle: "strokeStyle", lineWidth: "lineWidth", lineCap: "cap", font: "font", textAlign: "align", textBaseline: "baseline" };
        for (const [k, v] of Object.entries(props))
          Object.defineProperty(a, k, { get: () => s[v], set: (x) => { s[v] = x; } });
        return { a, draws };
      };
      const rows = [];
      for (const step of steps) {
        if (step.op === "advance") h.atualizar(step.dt);
        if (step.op === "end") h.encerrar();
        const row = { op: step.op, parado: h.parado, t: h.t, ativa: h.ativa, encerrada: h.encerrada };
        if (step.op === "advance") row.dt = step.dt;
        if (step.op === "draw") {
          X.R.movReduzido = !!step.reduzido;
          const { a, draws } = ctx();
          h.desenhar(a);
          X.R.movReduzido = false;
          row.reduzido = !!step.reduzido;
          row.draws = draws;
        }
        rows.push(row);
      }
      return rows;
    }, { c, steps });
    out.push({ name: c.name, tipo: c.tipo, atraso: c.opts.atraso, s: c.s, opts: c.opts, steps: rows });
  }
  writeJson(goldenOut, { source: SRC, cases: out });
  console.log("escrito", goldenOut, out.length, "casos");
} finally {
  await browser.close();
}
