// Extrai da bancada do HTML montado a lupa (D08, F11, loja L04): a etiqueta com o nome do vidro e a cor da peça sob a
// lupa (ftq_nomeVidro, nas três línguas) e a peça que a etiqueta escolhe (pecaEm com o filtro da ftq_etiquetaLupa:
// encaixadas também, sem as ocultas, as guardadas e as tiras de chumbo). Monta a mesa com o construtor REAL (new C7,
// como extract-bench-locator). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-magnifier.json:
//   { source, cases: [ { name, window, cut, size, seed, placed: [i…], labels: { "pt-BR": [txt | null…], en, es },
//     picks: [ { x, y, piece } ] } ] }   (labels: uma por peça, na ordem da mesa; picks no mundo, piece ou null)
//
// Uso: node extract-bench-magnifier.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-magnifier.json");
const SRC = "bancada · new C7 (_inicial), ftq_nomeVidro (FTQ_CORES, f2.vidros), ftq_etiquetaLupa (pecaEm com filtro)";

const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48 },
  { name: "v01-radial-96", window: "V01", cut: "radial", size: 96, seed: 23 },
  { name: "v02-chumbo-48", window: "V02", cut: "chumbo", size: 48 },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48 },
  { name: "v06-classico-96", window: "V06", cut: "classico", size: 96 },
  { name: "b02-radial-48", window: "B02", cut: "radial", size: 48 },
];
const LANGS = ["pt-BR", "en", "es"];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={get C7(){return C7},get gwNome(){return ftq_nomeVidro},f,L,R,U,");

const run = (c) => {
  const X = window.__gwX;
  X.R.movReduzido = true;
  const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada", "oficio.separacao": "auto" };
  const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
    sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
    opcao: (k) => opts[k] ?? null });
  const P = m.pecas;
  for (const p of P) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
  const placed = [];
  for (const p of P) {
    if (placed.length >= 6) break;
    if (!p.enc && m.podeEncaixar(p)) { m.colocarDireto(p); placed.push(p.i); }
  }
  const labels = P.map((p) => X.gwNome(m, p));
  const filter = (q) => !q.oculta && !q.bandeja && q.tipo !== "chumbo";
  const picks = [];
  const at = (x, y) => { const p = m.pecaEm(x, y, filter); picks.push({ x, y, piece: p ? p.i : null }); };
  for (const p of P.filter((_, k) => k % 4 === 0)) at(p.enc ? p.tx : p.x, p.enc ? p.ty : p.y);
  for (const i of placed) at(P[i].tx, P[i].ty);
  for (let x = 580; x < 1360; x += 97) for (let y = 160; y < 940; y += 113) at(x, y);
  return { placed, labels, picks };
};

const cases = CASES.map((c0) => ({ seed: 11, ...c0, labels: {} }));
for (const lang of LANGS) {
  const { browser, bench } = await openGame({ lang, patchHtml: expose });
  try {
    for (const c of cases) {
      const r = await bench.evaluate(run, c);
      c.labels[lang] = r.labels;
      if (lang === "pt-BR") { c.placed = r.placed; c.picks = r.picks; }
      console.log(lang, c.name, r.labels.filter(Boolean).slice(0, 3));
    }
  } finally {
    await browser.close();
  }
}
writeJson(goldenOut, { source: SRC, cases: cases.map(({ name, window, cut, size, seed, placed, labels, picks }) =>
  ({ name, window, cut, size, seed, placed, labels, picks })) });
console.log("escrito", goldenOut);
