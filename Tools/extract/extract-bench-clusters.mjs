// Extrai da bancada do HTML montado os blocos da mesa (D04, opção "Blocos fora da moldura", mesa.blocos): duas peças
// vizinhas soltas na posição certa uma da outra grudam ao soltar (ftq_unirAoSoltar), o bloco anda, gira
// (ftq_girarBloco) e encaixa junto (ftq_encaixarBloco + ftq_cascata), e Shift + clique duplo o desfaz
// (ftq_desfazerBloco). Monta a mesa com o construtor REAL (new C7, como extract-bench-scatter), liga a opção, e roda
// cenários de passos primitivos; o soltar repete a ordem do pointerup da bancada (A6): encaixe de uma peça,
// encaixe do bloco, unir e desempilhar as peças sem bloco. Antes de cada passo termina as animações (o porte move
// por corte). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-clusters.json:
//   { source, cases: [ { name, window, cut, size, seed, reduced, steps: [ { op, i, …, pieces } ] } ] }
//   op: "at" (i, x, y: põe a peça), "rot" (i, to: giro da peça sozinha), "flip" (i, back), "drop" (i: pega o bloco
//   da peça e solta onde está), "rotate" (i: girar com a peça na mão ou sob o ponteiro), "break" (i: desfaz o
//   bloco sob a peça). pieces: depois do passo, de cada peça [x, y (para onde vai: o alvo da encaixada ou o fim do
//   movimento), rot, verso, enc, g (−1 sem bloco), z, movimento [x1, y1, dur, atraso] | null, atraso do assentar |
//   null].
//
// Uso: node extract-bench-clusters.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-clusters.json");
const SRC = "bancada · new C7 (_inicial), ftq_unirAoSoltar, ftq_expandirBloco, ftq_encaixarBloco, ftq_cascata, " +
  "ftq_girarBloco (C7.girar), ftq_desfazerBloco, C7.tentarEncaixe, C7.colocarDireto, C7.desempilhar, pointerup (A6)";

// Cenários: cada um recebe a API do passo a passo e escolhe as peças pela vizinhança do corte.
const CASES = [
  { name: "v04-junta-gira-encaixa", window: "V04", cut: "classico", size: 48, script: "joinRotateSnap" },
  { name: "v04-junta-encaixa-animado", window: "V04", cut: "classico", size: 48, reduced: false, script: "joinRotateSnap" },
  { name: "v04-nao-junta", window: "V04", cut: "classico", size: 48, script: "noJoin" },
  { name: "v04-desfaz", window: "V04", cut: "classico", size: 48, reduced: false, script: "joinBreak" },
  { name: "v01-radial-junta", window: "V01", cut: "radial", size: 96, seed: 23, script: "joinRotateSnap" },
  { name: "v02-chumbo-junta", window: "V02", cut: "chumbo", size: 48, script: "joinRotateSnap" },
  { name: "v05-estrutura-nao-junta", window: "V05", cut: "estrutura", size: 48, script: "structure" },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={get C7(){return C7},get gwBlocos(){return {unir:ftq_unirAoSoltar,encaixar:ftq_encaixarBloco," +
  "desfazer:ftq_desfazerBloco,expandir:ftq_expandirBloco,vizinhas:ftq_vizinhas,rotV:ftq_rotV," +
  "embrulhar:ftq_embrulharMesa}},f,L,R,U,");
const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, reduced: true, ...c0 };
    const steps = await bench.evaluate((c) => {
      const X = window.__gwX, B = X.gwBlocos;
      X.R.movReduzido = c.reduced;
      X.f.s.opcoes["mesa.blocos"] = "ligados";
      B.embrulhar(); // a cascata vem do tentarEncaixe embrulhado
      const wrapped = !!X.C7.prototype._ftqOk;
      if (!wrapped) throw new Error("C7 sem os embrulhos do ftq");
      const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada", "oficio.separacao": "auto" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
        opcao: (k) => opts[k] ?? null });
      const P = m.pecas;
      const finish = () => {
        for (const p of P) {
          if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
          if (p.settle) { p.x = p.tx; p.y = p.ty; p.settle = null; }
        }
      };
      finish();
      // A posição é para onde a peça vai: o alvo da encaixada (o assentar a leva até lá) ou o fim do movimento, como
      // no porte, que move por corte.
      const snap = () => P.map((p) => [p.enc ? p.tx : p.anim ? p.anim.x1 : p.x, p.enc ? p.ty : p.anim ? p.anim.y1 : p.y,
        p.rot, p.verso ? 1 : 0, p.enc ? 1 : 0, p.g ?? -1, p.z,
        p.anim ? [p.anim.x1, p.anim.y1, p.anim.dur, -p.anim.t] : null,
        p.settle ? Math.max(0, -p.settle.t) : null]);
      const steps = [];
      const rec = (op) => steps.push({ ...op, pieces: snap() });
      const at = (p, x, y) => { finish(); p.x = x; p.y = y; p.anim = null; rec({ op: "at", i: p.i, x, y }); };
      const rot = (p, to) => { finish(); p.rot = to; p.ang = to * Math.PI / 2; p.girarPara = undefined; rec({ op: "rot", i: p.i, to }); };
      const flip = (p, back) => { finish(); p.verso = back; rec({ op: "flip", i: p.i, back }); };
      const drop = (p) => {
        finish();
        const O = B.expandir(m, [p]);
        for (const o of O) { o.z = ++m.zmax; o.anim = null; }
        // HTML: A6, sem montes nem trilho.
        if (!(O.length === 1 && m.tentarEncaixe(O[0])) && !B.encaixar(m, O)) {
          B.unir(m, O);
          for (const o of O) if (o.g == null) m.desempilhar(o);
        }
        rec({ op: "drop", i: p.i });
      };
      const rotate = (p) => { finish(); m.girar(p); rec({ op: "rotate", i: p.i }); };
      const brk = (p) => { finish(); B.desfazer(m, { x: p.x, y: p.y }); rec({ op: "break", i: p.i }); };
      const members = (p) => (p.g == null ? [p] : P.filter((q) => q.g === p.g && !q.enc));
      // Põe a peça b onde fica em relação a a (giro de a), com um erro (ex, ey).
      const beside = (a, b, ex, ey) => {
        if (b.rot !== a.rot) rot(b, a.rot);
        if (b.verso) flip(b, false);
        const [dx, dy] = B.rotV(b.tx - a.tx, b.ty - a.ty, a.rot);
        at(b, a.x + dx + ex, a.y + dy + ey);
      };
      const moveGroup = (p, x, y) => {
        const dx = x - p.x, dy = y - p.y;
        for (const q of members(p)) at(q, q.x + dx, q.y + dy);
      };
      // Uma peça de vidro solta com pelo menos duas vizinhas de vidro soltas.
      const glass = P.filter((p) => p.tipo === "vidro" && !p.enc);
      const pick = () => {
        for (const a of glass) {
          const v = B.vizinhas(m, a).filter((q) => !q.enc);
          if (v.length >= 2 && (c.cut === "estrutura" || m.podeEncaixar(a))) return [a, v[0], v[1]];
        }
        throw new Error(c.name + ": sem peça com duas vizinhas");
      };
      const [a, b, d] = pick();
      if (a.verso) flip(a, false);
      const S = {
        joinRotateSnap() {
          beside(a, b, 3, -2);
          drop(b);
          beside(a, d, -4, 5);
          drop(d);
          rotate(b);
          rotate(a);
          while (a.rot !== 0) rotate(a);
          moveGroup(a, a.tx + 5, a.ty - 4);
          drop(a);
        },
        noJoin() {
          beside(a, b, 30, 0);
          drop(b);
          rot(d, (a.rot + 1) % 4);
          if (d.verso) flip(d, false);
          const [dx, dy] = B.rotV(d.tx - a.tx, d.ty - a.ty, a.rot);
          at(d, a.x + dx, a.y + dy);
          drop(d);
          beside(a, b, 2, 2);
          flip(b, true);
          drop(b);
        },
        joinBreak() {
          beside(a, b, 3, -2);
          drop(b);
          beside(a, d, -4, 5);
          drop(d);
          brk(a);
          drop(b);
        },
        structure() {
          beside(a, b, 3, -2);
          drop(b);
        },
      };
      S[c.script]();
      return steps;
    }, c);
    for (const s of steps)
      s.pieces = s.pieces.map((p) => [r6(p[0]), r6(p[1]), ...p.slice(2, 7), p[7] && p[7].map(r6), r6(p[8])]);
    const last = steps[steps.length - 1].pieces;
    const groups = new Set(last.map((p) => p[5]).filter((g) => g >= 0)).size;
    const placed = last.filter((p) => p[4]).length;
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, reduced: c.reduced, steps });
    console.log(`  ${c.name}: ${steps.length} passos, ${groups} blocos e ${placed} encaixadas no fim`);
  }
  writeJson(goldenOut, { source: SRC, cases }, ["pieces"]);
  console.log(`bench-clusters: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
