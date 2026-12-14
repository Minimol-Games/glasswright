// Extrai da bancada do HTML montado as sugestões de montes (D08, "Sugerir montes…" e "Arrumar a mesa"): os grupos
// candidatos pela forma e pela cor deste vitral (o0, com qc, l6, Ic e ar), a partilha das peças entre os grupos
// marcados (z7), a prévia de cada grupo (W9) e o aplicar (aplicarSugestoes, com ftq_semBlocos, criarMonte e
// _limparAutoVazios), além do devolverTodas e do renomear, que mexem nos montes automáticos. Monta a mesa com o
// construtor REAL (new C7, como extract-bench-clusters) e roda o mesmo roteiro em cada caso. Nunca editar a saída à
// mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-suggestions.json:
//   { source, cases: [ { name, window, cut, size, seed, placed: [i…], colors: [[hex, tag, mista] | null…],
//     steps: [ … ] } ] }   (colors: o l6 de cada peça, para conferir as regras sem a aproximação das regiões)
//   Passos:
//     { op: "groups", cor, forma, candidates: [i…], aviso, groups: [ { base, marked, color, section, pattern,
//       matches: [i…] } ], assigned: [[i…]…], preview: [[i…]…] }   (assigned e preview com as marcas do passo)
//     { op: "mark", group, marked, assigned, preview }               (troca a marca de um grupo e refaz)
//     { op: "apply", applied, piles }                                (U2: só os marcados com peças)
//     { op: "user", pieces: [i…], piles }                            (novoMonte com estas peças)
//     { op: "rename", pile, name, piles }
//     { op: "returnAll", returned, piles }
//   piles: [ { id, base, color, auto, pattern, pieces: [i…] } ] (pecasDoMonte, na ordem da mesa)
//
// Uso: node extract-bench-suggestions.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-suggestions.json");
const SRC = "bancada · new C7 (_inicial), o0, qc, _t, Ic, l6, A7, U9, $t, ar, z7, W9, C7.aplicarSugestoes " +
  "(ftq_semBlocos, criarMonte, guardar, _limparAutoVazios), C7.novoMonte, C7.renomear, C7.devolverTodas, " +
  "dr: T2 (Arrumar a mesa) e U2 (Criar os montes)";

const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v04-classico-96", window: "V04", cut: "classico", size: 96, seed: 23 },
  { name: "v07-classico-48", window: "V07", cut: "classico", size: 48 },
  { name: "v06-classico-96", window: "V06", cut: "classico", size: 96 },
  { name: "v01-radial-96", window: "V01", cut: "radial", size: 96, seed: 23 },
  { name: "b02-radial-48", window: "B02", cut: "radial", size: 48 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v03-chumbo-96", window: "V03", cut: "chumbo", size: 96 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "b01-classico-216", window: "B01", cut: "classico", size: 216 },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={get C7(){return C7},get gwSug(){return {o0,z7,W9,l6}},get gwSemBlocos(){return ftq_semBlocos}," +
  "f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, ...c0 };
    const steps = await bench.evaluate((c) => {
      const X = window.__gwX, S = X.gwSug;
      X.R.movReduzido = true;
      const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada", "oficio.separacao": "auto" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
        opcao: (k) => opts[k] ?? null });
      const P = m.pecas;
      for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      // Algumas peças no lugar, que ficam fora das sugestões.
      const placed = [];
      for (const p of P) {
        if (placed.length >= 4) break;
        if (!p.enc && m.podeEncaixar(p)) { m.colocarDireto(p); placed.push(p.i); }
      }
      const ids = (list) => list.map((p) => p.i);
      const piles = () => m.montes.map((o) => ({ id: o.id, base: o.base, color: o.cor, auto: !!o.auto,
        pattern: o.padrao, pieces: ids(m.pecasDoMonte(o.id)) }));
      let cur = null;
      const parts = () => {
        const a = S.z7(cur.candidatas, cur.grupos), w = S.W9(cur.candidatas, cur.grupos);
        return { assigned: cur.grupos.map((g) => ids(a.get(g))), preview: cur.grupos.map((g) => ids(w.get(g))) };
      };
      const steps = [];
      const groups = (cor, forma) => {
        cur = S.o0(m, { cor, forma });
        steps.push({ op: "groups", cor, forma, candidates: ids(cur.candidatas), aviso: cur.aviso,
          groups: cur.grupos.map((g) => ({ base: g.base, marked: g.marcado, color: g.cor, section: g.secao,
            pattern: g.padrao, matches: ids(cur.candidatas.filter((p) => g.testa(p))) })), ...parts() });
      };
      const mark = (k) => {
        if (k >= cur.grupos.length) return;
        const g = cur.grupos[k];
        g.marcado = !g.marcado;
        steps.push({ op: "mark", group: k, marked: g.marcado, ...parts() });
      };
      // dr: U2, os marcados com peças viram sugestões e vão a aplicarSugestoes.
      const apply = () => {
        const a = S.z7(cur.candidatas, cur.grupos);
        const b = cur.grupos.filter((g) => g.marcado && a.get(g).length)
          .map((g) => ({ base: g.base, cor: g.cor, padrao: g.padrao, pecas: a.get(g) }));
        const applied = m.aplicarSugestoes(b);
        steps.push({ op: "apply", applied, piles: piles() });
      };

      // 1. Os dois juntos, com as marcas do HTML, depois trocando duas.
      groups(true, true);
      mark(0);
      mark(2);
      apply();
      // 2. Um monte do jogador: as peças dele ficam fora; o resto volta a ser sugerido.
      // Três peças tiradas dos montes automáticos (ou soltas) para um monte novo do jogador.
      const mine = P.filter((p) => !p.enc && !m.esmaecida(p)).slice(0, 3);
      if (mine.length) {
        m.novoMonte(mine);
        steps.push({ op: "user", pieces: ids(mine), piles: piles() });
      }
      // 3. Arrumar a mesa (T2): só a cor, todas as marcas do HTML. Os automáticos com a mesma base são reaproveitados.
      groups(true, false);
      apply();
      // 4. Pela forma só.
      groups(false, true);
      apply();
      // 5. Renomear um automático o tira dos automáticos: o arrumar seguinte cria outro.
      const auto = m.montes.find((o) => o.auto);
      if (auto) {
        m.renomear(auto.id, "Meu");
        steps.push({ op: "rename", pile: auto.id, name: "Meu", piles: piles() });
      }
      const back = m.devolverTodas();
      steps.push({ op: "returnAll", returned: back, piles: piles() });
      groups(true, false);
      apply();
      // 6. Aplicar de novo sem nada solto: nada a separar.
      groups(true, true);
      apply();
      // l6 de cada peça de vidro (null no chumbo): o hex, a etiqueta e se é de duas cores.
      const colors = P.map((p) => (p.tipo === "vidro" ? [S.l6(m.v, p).hex, S.l6(m.v, p).tag, S.l6(m.v, p).mista] : null));
      return { placed, colors, steps };
    }, c);
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, ...steps });
    console.log(c.name, steps.steps.length, "passos");
  }
  writeJson(goldenOut, { source: SRC, cases });
  console.log("escrito", goldenOut);
} finally {
  await browser.close();
}
