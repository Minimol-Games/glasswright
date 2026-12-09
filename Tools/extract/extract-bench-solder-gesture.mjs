// Extrai da bancada do HTML montado o gesto da solda (D06), dirigindo a solda REAL (new V7 com o GWSoldaInstall) sobre
// a mesa real (new C7) por roteiros: mover o ferro (mover), apertar numa junta (baixo), segurar por quadros de 1/60 s
// (atualizar) e soltar (cima). Cobre a gota limpa e a boa, o toque curto, a pouca solda e a que escorre (com o erro e a
// sujeira da junta e a faixa que alarga), o aperto fora das juntas, a soltura sozinha no fim da volta, a cascata do
// resto, a luz e o fim, a solda por clique, a automática, o tutorial da primeira solda e o teclado (teclaChave: as setas
// escolhem a junta, Espaço, Enter e A seguram e soltam). Depois de cada passo guarda o estado da solda, o passo do
// tutorial e o que a tela da mesa mostra: o bilhete da Ada (_gwTutSet, o .gw-solda-tut) e a barra de dicas (_gwUI, o
// .gw-dicas-solda). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-solder-gesture.json:
//   { source, dt, cases: [ { name, window, cut, size, pieces, short, mode, click, tutorial, steps: [ { op, x, y, n, after } ] } ] }
//   op: "move" | "down" | "up" | "frames" (n quadros) | "key" (code, press, repeat); x, y em px da mesa.
//   after = { state, t, seq, held: [chave, t] ou null, hover, target, focus (índices das chaves ou −1), key (o que o
//   teclaChave devolveu), pointer, cascade, light, endTime, returnTime, iron: [x, y],
//   lightCenter, tutorial, down (o que o baixo devolveu), chips: [ [texto, q] ], keys: [ [t, q, err, suj, prim] ],
//   rest: [ [t, q] ], tut: [passo, fim] ou null, note: [texto, tecla] ou null (o bilhete na tela), hints: [ [textos] ]
//   (os itens da barra de dicas, cada um com os textos dos filhos) }. q: null, "limpo", "boa"; chips só os criados no
//   passo.
//
// Uso: node extract-bench-solder-gesture.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-solder-gesture.json");
const SRC = "bancada · V7 com GWSoldaInstall (baixo, mover, cima, _gwSolta, _gwSenta, _gwFechaSe, atualizar, " +
  "_terminar) sobre new C7, quadros de 1/60 s";
const DT = 1 / 60;

// Passos: { op: "move" | "down", key } vai à chave (ou { at: [x, y] }); { op: "up" }; { op: "frames", n };
// { op: "key", code, press, repeat } é a tecla apertada (press) ou solta.
const hold = (key, n) => [{ op: "move", key }, { op: "down", key }, { op: "frames", n }, { op: "up" }];
const key = (code, press = true, repeat = false) => ({ op: "key", code, press, repeat });
const CASES = [
  {
    name: "v04-gesto", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto",
    steps: [
      { op: "frames", n: 3 },
      { op: "move", at: [700, 900] },
      { op: "frames", n: 5 },
      // Fora das juntas: o aviso, e outro só depois de 1,2 s.
      { op: "down", at: [600, 950] }, { op: "up" },
      { op: "down", at: [602, 950] }, { op: "up" },
      { op: "frames", n: 75 },
      { op: "down", at: [604, 950] }, { op: "up" },
      // Limpa: 1 s de 1,5 → ,667.
      ...hold(0, 60),
      { op: "frames", n: 10 },
      // Toque curto: < ,1 da volta, sem erro.
      ...hold(1, 4),
      // Pouca solda: ,2 da volta; erro 1, sujeira ,5.
      ...hold(1, 18),
      // Boa depois do erro: faixa [,52; ,84], solta em ,9.
      ...hold(1, 81),
      { op: "frames", n: 20 },
      // Passa da volta: solta sozinha em 1,01 e escorre; erro 1, sujeira 1.
      { op: "move", key: 2 }, { op: "down", key: 2 }, { op: "frames", n: 95 }, { op: "up" },
      // Escorre de novo soltando tarde (,95 com a faixa [,52; ,84]).
      ...hold(2, 86),
      // Com dois erros a faixa é [,48; ,88]: limpa em ,6.
      ...hold(2, 54),
      ...hold(3, 50),
      { op: "frames", n: 30 },
      // A última chave fecha: cascata do resto, luz e fim.
      ...hold(4, 70),
      { op: "frames", n: 30 },
      { op: "frames", n: 40 },
      { op: "frames", n: 60 },
      { op: "frames", n: 60 },
      { op: "frames", n: 30 },
      // Depois do fim, apertar não faz nada.
      { op: "down", key: 0 }, { op: "up" },
    ],
  },
  {
    name: "v02-gesto-hover", window: "V02", cut: "chumbo", size: 48, short: true, mode: "gesto",
    steps: [
      { op: "move", key: 3 }, { op: "frames", n: 2 },
      { op: "move", at: [1400, 200] }, { op: "frames", n: 2 },
      { op: "move", key: 1 }, { op: "frames", n: 1 },
      // Apertar com uma junta seguida não troca de junta.
      { op: "down", key: 1 }, { op: "frames", n: 10 }, { op: "move", key: 2 }, { op: "down", key: 2 },
      { op: "frames", n: 50 }, { op: "up" },
      ...hold(0, 60), ...hold(2, 62), ...hold(3, 64), ...hold(4, 66),
      { op: "frames", n: 60 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
    ],
  },
  {
    name: "v01-clique", window: "V01", cut: "radial", size: 60, short: true, mode: "gesto", click: true,
    steps: [
      { op: "down", key: 2 }, { op: "up" }, { op: "frames", n: 5 },
      { op: "down", at: [500, 500] }, { op: "up" },
      { op: "down", key: 0 }, { op: "up" }, { op: "down", key: 1 }, { op: "up" },
      { op: "down", key: 3 }, { op: "up" }, { op: "down", key: 4 }, { op: "up" },
      { op: "frames", n: 30 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
    ],
  },
  {
    name: "v05-automatica", window: "V05", cut: "estrutura", size: 48, short: false, mode: "automatica",
    steps: [
      { op: "down", key: 0 }, { op: "up" },
      { op: "frames", n: 20 }, { op: "frames", n: 31 }, { op: "frames", n: 60 }, { op: "frames", n: 120 },
      { op: "frames", n: 300 }, { op: "frames", n: 300 }, { op: "frames", n: 40 }, { op: "frames", n: 60 },
      { op: "frames", n: 60 },
    ],
  },
  {
    name: "v02-teclado", window: "V02", cut: "chumbo", size: 48, short: true, mode: "gesto",
    steps: [
      { op: "frames", n: 2 },
      // Sem foco nem hover, a seta parte do ferro em descanso; sem junta nessa direção, a primeira aberta.
      key("ArrowRight"), key("ArrowRight", false),
      key("ArrowLeft"), key("ArrowUp"), key("ArrowUp"), key("ArrowDown"), key("ArrowLeft"), key("ArrowRight"),
      // Espaço segura a junta do foco; a repetição e as setas com o ferro seguro não fazem nada.
      key("Space"), { op: "frames", n: 30 }, key("Space", true, true), key("ArrowLeft"), { op: "frames", n: 30 },
      key("Space", false),
      { op: "frames", n: 20 },
      // O foco fechou: Enter vai ao hover aberto ou à primeira aberta.
      key("Enter"), { op: "frames", n: 62 }, key("Enter", false),
      // O mouse que anda tira o foco.
      key("ArrowDown"), { op: "move", at: [1400, 200] }, { op: "frames", n: 1 },
      key("KeyA"), { op: "frames", n: 64 }, key("KeyA", false),
      // Outra tecla não é da solda.
      key("KeyB"), key("KeyB", false),
      key("ArrowUp"), key("ArrowRight"), key("Enter"), { op: "frames", n: 66 }, key("Enter", false),
      key("ArrowLeft"), key("Space"), { op: "frames", n: 58 }, key("Space", false),
      { op: "frames", n: 60 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
      // Depois do fim a solda não pega as teclas.
      key("ArrowLeft"), key("Space"), key("Space", false),
    ],
  },
  {
    name: "v04-tutorial", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", tutorial: true,
    steps: [
      // Com o tutorial: volta de 2,1 s e faixa [,48; ,88]. O bilhete anda com o hover, o toque, a pouca solda e a que
      // escorre; ,476 é boa e encerra o tutorial.
      { op: "frames", n: 2 },
      { op: "move", key: 0 }, { op: "move", at: [1500, 200] }, { op: "move", key: 0 },
      { op: "down", key: 0 }, { op: "up" }, { op: "frames", n: 2 },
      ...hold(0, 30), { op: "frames", n: 2 },
      ...hold(0, 125), { op: "frames", n: 2 },
      ...hold(0, 60),
      ...hold(1, 60),
      ...hold(2, 70), ...hold(3, 70), ...hold(4, 70),
      { op: "frames", n: 60 }, { op: "frames", n: 60 }, { op: "frames", n: 60 },
    ],
  },
  {
    // No teclado o bilhete fala das setas e do Espaço (HTML: tec = _tecla || foco).
    name: "v04-tutorial-teclado", window: "V04", cut: "classico", size: 48, short: true, mode: "gesto", tutorial: true,
    steps: [
      { op: "frames", n: 2 },
      key("ArrowRight"), key("ArrowRight", false),
      key("Space"), { op: "frames", n: 30 }, key("Space", false), { op: "frames", n: 2 },
      key("Space"), { op: "frames", n: 70 }, key("Space", false), { op: "frames", n: 60 },
    ],
  },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e V7 nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get V7(){return V7},f,L,R,U,");

const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c of CASES) {
    const { pieces, steps } = await bench.evaluate(({ c, dt }) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      X.R.baixoConsumo = false;
      X.f.s.flags.gwSoldaTut = !c.tutorial;
      // O tutorial só anda (e acaba) com a tela da mesa no DOM (_gwTutSet procura .t06).
      let root = document.querySelector(".t06");
      if (!root) {
        root = document.createElement("div");
        root.className = "t06";
        document.body.append(root);
      }
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, opcao: () => null });
      let ended = 0;
      const v = new X.V7(m, { curto: !!c.short, modo: c.mode, clique: !!c.click, aoFim: () => ended++ });
      const g = v._gwInit();
      const idx = (j) => (j ? g.chaves.indexOf(j) : -1);
      const at = (s) => (s.at ? s.at : [g.chaves[s.key].x, g.chaves[s.key].y]);
      const out = [];
      for (const s of c.steps) {
        const chips0 = v.chips.slice();
        let down = null, keyOut = null;
        const step = { op: s.op };
        if (s.op === "move") { const p = at(s); step.x = p[0]; step.y = p[1]; v.mover(p[0], p[1]); }
        else if (s.op === "down") { const p = at(s); step.x = p[0]; step.y = p[1]; down = v.baixo(p[0], p[1]); }
        else if (s.op === "up") v.cima();
        else if (s.op === "key") {
          step.code = s.code; step.press = s.press; step.repeat = s.repeat;
          keyOut = v.teclaChave({ code: s.code, repeat: s.repeat }, s.press);
        }
        else { step.n = s.n; for (let k = 0; k < s.n; k++) v.atualizar(dt); }
        const note = root.querySelector(".gw-solda-tut");
        step.after = {
          state: v.estado, t: v.t, seq: v.seq, held: v.seg ? [idx(v.seg.j), v.seg.t] : null,
          hover: idx(v.hover), target: idx(v.alvo), focus: idx(v.foco), key: keyOut, pointer: v.ptr, cascade: v.casc ? v.casc.t : null,
          light: v.luz, endTime: v.tFim ?? null, returnTime: v.tVolta ?? null, iron: [v.fx_, v.fy_],
          lightCenter: v._luzC ?? null, tutorial: v._gwTutOn(), ended, down,
          chips: v.chips.filter((x) => !chips0.includes(x)).map((x) => [x.txt, x.q]),
          keys: g.chaves.map((j) => [j.t, j.q, j.err || 0, j.suj || 0, j.prim === undefined ? null : !!j.prim]),
          rest: g.resto.map((j) => [j.t, j.q]),
          tut: v._tut ? [String(v._tut.passo), !!v._tut.fim] : null,
          note: note ? [note.querySelector("p").textContent, note.querySelector(".ada-tag-tecla")?.textContent ?? null]
            : null,
          hints: [...root.querySelectorAll(".gw-dicas-solda .it")].map((e) => [...e.childNodes].map((n) => n.textContent)),
        };
        out.push(step);
      }
      root.remove();
      // O próximo caso começa com a tela limpa (o bilhete e a barra ficam no root).
      root.innerHTML = "";
      return { pieces: m.pecas.length, steps: out };
    }, { c, dt: DT });
    const round = (a) => ({ ...a, t: r6(a.t), held: a.held && [a.held[0], r6(a.held[1])], cascade: r6(a.cascade),
      light: r6(a.light), endTime: r6(a.endTime), returnTime: r6(a.returnTime), iron: a.iron.map(r6),
      pointer: a.pointer && a.pointer.map(r6), lightCenter: a.lightCenter && a.lightCenter.map(r6),
      keys: a.keys.map((k) => [r6(k[0]), k[1], k[2], k[3], k[4]]), rest: a.rest.map((k) => [r6(k[0]), k[1]]) });
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, pieces, short: !!c.short, mode: c.mode,
      click: !!c.click, tutorial: !!c.tutorial,
      steps: steps.map((s) => ({ ...s, x: r6(s.x), y: r6(s.y), after: round(s.after) })) });
    const last = steps.at(-1).after;
    console.log(`  ${c.name}: ${steps.length} passos, fim em "${last.state}", ${last.keys.length} chaves, ` +
      `${last.rest.length} no resto, aoFim ${last.ended}×`);
  }
  writeJson(goldenOut, { source: SRC, dt: DT, cases }, ["keys", "rest", "chips", "hints"]);
  console.log(`bench-solder-gesture: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
