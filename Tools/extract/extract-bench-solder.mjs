// Extrai da bancada do HTML montado as regras da solda (D06), chamando a solda REAL (new V7 com o GWSoldaInstall)
// sobre a mesa real (new C7): as juntas-chave que o ferro fecha (_gwInit: N = clamp(round(peças · ,65), 5, 20), ou 5
// na solda curta; as juntas com 3+ regiões antes das de 2; a primeira a mais perto de (J.x + ,2·J.w, J.y + ,62·J.h)
// e as outras pela maior distância às já escolhidas), o resto em ordem de distância ao centro do tabuleiro, o raio da
// gota (_gwR); a duração de uma volta do medidor (_gwDur), a faixa dourada (_gwFaixa) e a nota de cada soltura
// (_gwNota), com o tempo dos gestos, o tutorial e os erros da junta. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-solder.json:
//   { source, joints: [ { name, window, cut, size, short, pieces, radius, keys: [ [x, y, regiões] ],
//     rest: [ [x, y, regiões] ] } ],
//     timing: [ { gestures, tutorial, errors, duration, band: [a, b], grades: [ [fr, nota] ] } ] }
//   x, y em px da mesa (ox + x·s). Nota: "pouca", "boa", "limpa" ou "escorreu".
//
// Uso: node extract-bench-solder.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-solder.json");
const SRC = "bancada · V7 com GWSoldaInstall (_gwInit com v0, _gwR, _gwDur, _gwFaixa, _gwNota) sobre new C7";
const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v04-classico-48-curta", window: "V04", cut: "classico", size: 48, short: true },
  { name: "v01-radial-60", window: "V01", cut: "radial", size: 60 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "v06-classico-96", window: "V06", cut: "classico", size: 96 },
  { name: "v07-classico-16", window: "V07", cut: "classico", size: 16 },
  { name: "v08-chumbo-12", window: "V08", cut: "chumbo", size: 12 },
  { name: "v09-classico-192", window: "V09", cut: "classico", size: 192 },
  { name: "v10-radial-31", window: "V10", cut: "radial", size: 31 },
  { name: "b02-radial-25", window: "B02", cut: "radial", size: 25 },
  { name: "v03-chumbo-108", window: "V03", cut: "chumbo", size: 108 },
];
// As frações do medidor em que a nota é conferida: as bordas de cada faixa e os dois lados de cada borda.
const FRACTIONS = [0, .1, .2, .3, .31, .39, .4, .43, .47, .48, .5, .52, .55, .56, .6, .7, .8, .84, .85, .88, .89,
  .93, .95, .97, .98, .99, 1, 1.01, 1.08, 1.09];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e V7 nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get V7(){return V7},f,L,R,U,");

const r6 = (x) => Math.round(x * 1e6) / 1e6;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const joints = [];
  for (const c of CASES) {
    const r = await bench.evaluate((c) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      // Sem o tutorial da primeira solda (gwFerrCard mexe no DOM): a escolha das juntas não depende dele.
      X.f.s.flags.gwSoldaTut = true;
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, opcao: () => null });
      const v = new X.V7(m, { curto: !!c.short, modo: "gesto", clique: false });
      const g = v._gwInit();
      const row = (j) => [j.x, j.y, j.g];
      return { pieces: m.pecas.length, radius: v._gwR, keys: g.chaves.map(row), rest: g.resto.map(row) };
    }, c);
    joints.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, short: !!c.short, pieces: r.pieces,
      radius: r6(r.radius), keys: r.keys.map((p) => [r6(p[0]), r6(p[1]), p[2]]),
      rest: r.rest.map((p) => [r6(p[0]), r6(p[1]), p[2]]) });
    console.log(`  ${c.name}: ${r.pieces} peças, ${r.keys.length} chaves, ${r.rest.length} no resto`);
  }

  const timing = await bench.evaluate((fractions) => {
    const X = window.__gwX;
    X.f.s.flags.gwSoldaTut = true;
    const m = new X.C7({ v: X.Z2.V04, corte: "classico", tamanho: 48, escala: "real", semente: 7, sementeMesa: 11,
      opcao: () => null });
    const v = new X.V7(m, { modo: "gesto", clique: false });
    v._gwInit();
    const opcao = X.f.opcao;
    const out = [];
    try {
      for (const gestures of ["normal", "folgado", "sem_pressa"]) {
        X.f.opcao = (k) => (k === "acesso.tempo_gestos" ? gestures : opcao.call(X.f, k));
        for (const tutorial of [false, true]) {
          v._tut = tutorial ? { passo: 0, fim: false } : null;
          for (const errors of [0, 1, 2, 3]) {
            const j = { err: errors };
            out.push({ gestures, tutorial, errors, duration: v._gwDur(j), band: v._gwFaixa(j),
              grades: fractions.map((fr) => [fr, v._gwNota(j, fr)]) });
          }
        }
      }
    } finally {
      X.f.opcao = opcao;
    }
    return out;
  }, FRACTIONS);

  writeJson(goldenOut, { source: SRC, joints, timing }, ["keys", "rest", "grades"]);
  console.log(`bench-solder: ${joints.length} mesas, ${timing.length} combinações de tempo -> ${goldenOut}`);
} finally {
  await browser.close();
}
