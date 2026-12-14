// Extrai da bancada do HTML montado o localizador (D08, F10, loja L03): o localizar (quadrante, nono, o ponto), o
// tempo do pulso no atualizar, o fim no encaixe (tentarEncaixe) e o desenho do _desenharLocalizador, gravado num
// contexto 2D falso (roundRect, preenchimento, traço e larguras, com e sem movimento reduzido). Monta a mesa com o
// construtor REAL (new C7, como extract-bench-suggestions). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-locator.json:
//   { source, cases: [ { name, window, cut, size, seed, radii, steps: [ … ] } ] }
//   radii: [[i, _raio]…] (o raio do brilho da última peça, _visivel; um terço das peças)
//   Passos: { op: "locate" | "advance" | "snap" | "reduced", piece?, dt?, snapped?, loc: { piece, step, t },
//             draw: [ { call, args?, fill?, stroke?, width? } ] }
//
// Uso: node extract-bench-locator.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-locator.json");
const SRC = "bancada · new C7 (_inicial), C7.localizar, C7.atualizar (loc.t), C7.tentarEncaixe, " +
  "C7._desenharLocalizador (d6), J (o tabuleiro), C7._visivel (_raio)";

const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v01-radial-96", window: "V01", cut: "radial", size: 96, seed: 23 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "b01-classico-216", window: "B01", cut: "classico", size: 216 },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, ...c0 };
    const steps = await bench.evaluate((c) => {
      const X = window.__gwX;
      X.R.movReduzido = false;
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
        opcao: () => null });
      const P = m.pecas;
      for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      // O contexto falso: grava o que o _desenharLocalizador faz.
      const rec = [];
      const ctx = {
        fillStyle: "", strokeStyle: "", lineWidth: 1, lineJoin: "", lineCap: "",
        save() {}, restore() {}, beginPath() {},
        roundRect(...a) { rec.push({ call: "roundRect", args: a }); },
        fill() { rec.push({ call: "fill", fill: this.fillStyle }); },
        stroke(p) { rec.push({ call: p ? "strokePath" : "stroke", stroke: this.strokeStyle, width: this.lineWidth }); },
      };
      const draw = () => { rec.length = 0; m._desenharLocalizador(ctx); return rec.slice(); };
      const loc = () => ({ piece: m.loc.peca ? m.loc.peca.i : null, step: m.loc.passo, t: m.loc.t });
      const radii = P.filter((p, k) => k % 3 === 0).map((p) => { m._visivel(p); return [p.i, p._raio]; });
      const steps = [];
      const push = (o) => steps.push({ ...o, loc: loc(), draw: draw() });
      // Peças de vidro e de chumbo, soltas, espalhadas pelo tabuleiro (alvos em quadrantes diferentes).
      const loose = P.filter((p) => !p.enc);
      const pick = [loose[0], loose[Math.floor(loose.length / 3)], loose[Math.floor(2 * loose.length / 3)],
        loose[loose.length - 1]];
      const lead = loose.find((p) => p.tipo === "chumbo");
      const locate = (p) => { m.localizar(p); push({ op: "locate", piece: p ? p.i : null }); };
      const advance = (dt) => { m.atualizar(dt); push({ op: "advance", dt }); };

      locate(pick[0]);
      advance(0.1);
      locate(pick[0]);
      advance(0.37);
      locate(pick[0]);
      advance(0.2);
      locate(pick[0]);
      X.R.movReduzido = true;
      push({ op: "reduced" });
      X.R.movReduzido = false;
      for (const p of pick.slice(1)) { locate(p); locate(p); advance(0.05); }
      if (lead) { locate(lead); locate(lead); locate(lead); }
      locate(null);
      // Uma peça no lugar: localizar não faz nada.
      const target = pick[3];
      target.x = target.tx; target.y = target.ty; target.rot = 0; target.verso = false;
      const placed = m.tentarEncaixe(target);
      push({ op: "snap", piece: target.i, snapped: placed });
      locate(target);
      // O encaixe da peça localizada apaga o localizador.
      const p1 = pick[1];
      locate(p1);
      p1.x = p1.tx; p1.y = p1.ty; p1.rot = 0; p1.verso = false;
      push({ op: "snap", piece: p1.i, snapped: m.tentarEncaixe(p1) });
      return { radii, steps };
    }, c);
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, ...steps });
    console.log(c.name, steps.steps.length, "passos");
  }
  writeJson(goldenOut, { source: SRC, cases });
  console.log("escrito", goldenOut);
} finally {
  await browser.close();
}
