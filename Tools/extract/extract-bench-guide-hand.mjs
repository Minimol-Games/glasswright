// Extrai da bancada do HTML montado a mão-guia do montar (D10, M7): a peça que ela escolhe (_escolher), o tempo
// parado, o acender aos 5 s, o laço de 3,4 s (atualizar), o fim ao pegar uma peça (pegou) e o desenho (desenhar),
// gravado num contexto 2D falso (alfa, translate, scale, drawImage da peça acesa, o caminho da mão E7 e o anel 1 do
// radial, com e sem movimento reduzido). Monta a mesa e a mão com os construtores REAIS (new C7, new M7, como
// extract-bench-locator). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-guide-hand.json:
//   { source, cases: [ { name, window, cut, size, seed, placed, tray, steps: [ … ] } ] }
//   pieces: [ [i, x, y, tx, ty, borda, anel (−1 sem), chumbo, enc, bandeja] ] ao criar a mão.
//   placed: peças encaixadas antes de criar a mão; tray: peças guardadas num monte (bandeja) antes de criá-la.
//   Passos: { op: "new" | "advance" | "moved" | "snap" | "reduced" | "grab", dt?, piece?, snapped?,
//             hand: { piece, idle, active, t, ended }, draw: [ { call, … } ] }
//
// Uso: node extract-bench-guide-hand.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-guide-hand.json");
const SRC = "bancada · new C7 (_inicial), new M7 (mão-guia do montar: _escolher, atualizar, pegou, desenhar), " +
  "C7.tentarEncaixe, C7.pathAneis";

const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v01-radial-96", window: "V01", cut: "radial", size: 96, seed: 23 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "b01-classico-216", window: "B01", cut: "classico", size: 216 },
  // Borda toda no lugar: a mão cai na primeira peça solta.
  { name: "v04-classico-48-sem-borda", window: "V04", cut: "classico", size: 48, placeBorder: true },
  // As duas primeiras candidatas guardadas num monte: a mão as pula.
  { name: "v02-chumbo-48-monte", window: "V02", cut: "chumbo", size: 48, tray: 2 },
];

// Os tempos do laço: atravessa os 5 s parados e cada trecho do desenho (,5 / 2 / 2,4 / 2,9 / 3,4) e a volta.
const DTS = [1, 2, 1.9, 0.05, 0.1, 0.3, 0.2, 0.25, 0.4, 0.5, 0.3, 0.2, 0.15, 0.2, 0.3, 0.25, 0.3, 0.2, 0.1, 0.4];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) =>
  replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get M7(){return M7},f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, ...c0 };
    const out = await bench.evaluate(({ c, DTS }) => {
      const X = window.__gwX;
      X.R.movReduzido = false;
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
        opcao: (k) => ({ "mesa.rotacao": "ligada", "mesa.viradas": "ligada" })[k] ?? null });
      const P = m.pecas;
      for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      // O canvas aceso de cada peça (o desenhar da mão usa o cv.lit da peça escolhida).
      for (const p of P) if (!p.cv) m._renderPeca(p);
      const snap = (p) => { p.x = p.tx; p.y = p.ty; p.rot = 0; p.verso = false; return m.tentarEncaixe(p); };
      for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const placed = [];
      if (c.placeBorder) for (const p of P.filter((p) => p.borda && p.tipo === "vidro" && !p.enc)) {
        if (snap(p)) placed.push(p.i);
      }
      for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const tray = [];
      const ring1 = m.pathAneis?.[1] ?? null;
      // O contexto falso: grava o que o desenhar da mão-guia faz.
      const rec = [];
      const ctx = {
        globalAlpha: 1, fillStyle: "", strokeStyle: "", lineWidth: 1, shadowColor: "", shadowBlur: 0,
        shadowOffsetY: 0,
        _stack: [],
        save() {
          rec.push({ call: "save" });
          this._stack.push([this.globalAlpha, this.fillStyle, this.strokeStyle, this.lineWidth, this.shadowColor,
            this.shadowBlur, this.shadowOffsetY]);
        },
        restore() {
          rec.push({ call: "restore" });
          [this.globalAlpha, this.fillStyle, this.strokeStyle, this.lineWidth, this.shadowColor, this.shadowBlur,
            this.shadowOffsetY] = this._stack.pop();
        },
        translate(x, y) { rec.push({ call: "translate", args: [x, y] }); },
        scale(x, y) { rec.push({ call: "scale", args: [x, y] }); },
        drawImage(img, x, y, w, h) {
          const p = P.find((q) => q.cv && q.cv.lit === img);
          rec.push({ call: "drawImage", piece: p ? p.i : null, lit: !!p, args: [x, y, w, h], alpha: this.globalAlpha });
        },
        fill(path) {
          rec.push({ call: "fill", path: path === ring1 && ring1 ? "ring1" : "hand", fill: this.fillStyle,
            alpha: this.globalAlpha, shadow: this.shadowColor, blur: this.shadowBlur, offsetY: this.shadowOffsetY });
        },
        stroke(path) {
          rec.push({ call: "stroke", path: path === ring1 && ring1 ? "ring1" : "hand", stroke: this.strokeStyle,
            width: this.lineWidth, alpha: this.globalAlpha, shadow: this.shadowColor });
        },
      };
      let h = null;
      const draw = () => { rec.length = 0; h.desenhar(ctx); return rec.slice(); };
      const hand = () => ({ piece: h.peca ? h.peca.i : null, idle: h.parado, active: h.ativa, t: h.t,
        ended: h.encerrada });
      const steps = [];
      const push = (o) => steps.push({ ...o, hand: hand(), draw: draw() });
      // As candidatas que vão para um monte antes de a mão nascer (a mão pula as peças com bandeja).
      if (c.tray) {
        for (let k = 0; k < c.tray; k++) {
          const probe = new X.M7(m);
          if (!probe.peca) break;
          probe.peca.bandeja = "monte:teste";
          tray.push(probe.peca.i);
        }
      }
      h = new X.M7(m);
      // As peças como a mão as vê ao nascer: onde estão, o lugar, borda, anel, tipo, encaixe e monte.
      const pieces = P.map((p) => [p.i, p.x, p.y, p.tx, p.ty, p.borda ? 1 : 0, p.anel ?? -1, p.tipo === "chumbo" ? 1 : 0,
        p.enc ? 1 : 0, p.bandeja ? 1 : 0]);
      push({ op: "new" });
      // Mexer antes dos 5 s zera o tempo parado.
      h.atualizar(3); push({ op: "advance", dt: 3 });
      h.parado = 0; push({ op: "moved" });
      for (const dt of DTS) { h.atualizar(dt); push({ op: "advance", dt }); }
      // Acesa, mexer não apaga a mão: só zera o tempo parado.
      h.parado = 0; push({ op: "moved" });
      h.atualizar(0.2); push({ op: "advance", dt: 0.2 });
      X.R.movReduzido = true;
      for (const dt of [0.3, 0.6, 0.9]) { h.atualizar(dt); push({ op: "reduced", dt }); }
      X.R.movReduzido = false;
      // A peça da mão encaixa: na próxima atualização ela escolhe outra.
      const first = h.peca;
      if (first) {
        push({ op: "snap", piece: first.i, snapped: snap(first) });
        for (const dt of [0.1, 0.5, 1.2]) { h.atualizar(dt); push({ op: "advance", dt }); }
      }
      // Pegar uma peça encerra a mão.
      h.pegou(); push({ op: "grab" });
      h.atualizar(1); push({ op: "advance", dt: 1 });
      return { placed, tray, pieces, steps };
    }, { c, DTS });
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, ...out });
    console.log(c.name, out.steps.length, "passos", "encaixadas", out.placed.length, "monte", out.tray.length);
  }
  writeJson(goldenOut, { source: SRC, cases });
  console.log("escrito", goldenOut);
} finally {
  await browser.close();
}
