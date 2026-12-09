// Extrai da bancada do HTML montado o pano na mesa (D03): a função REAL l0 (o pano entre dois pontos da mesa, em
// passos de até 8 px, esfregando cada peça suja ao alcance pelo localUV dela) e o ia (a peça que passa de 95% fica
// limpa: e0.limparTudo, o núcleo do E5). O l0 mora num fecho da interface da bancada, então o extrator lê o código
// dele do próprio HTML e o roda com a mesa REAL (new C7, como extract-bench-opening), o c0 (raio do pano: 26, ou 40
// com o Pano macio) e o w2 do HTML; o resto do l0 (faíscas, som, ftxA_usou) fica de fora com baixoConsumo ligado.
// Os traços do pano seguem o caminho da limpeza automática da casa (Es: zigue-zague de 5 idas por cima da peça),
// mais traços soltos que cruzam várias peças. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-cloth.json:
//   { source, cases: [ { name, window, cut, size, seed, dirty, radius, placed: [ índices encaixados ],
//     dirtyPieces: [ { index, x, y, rot, back, placed } ],
//     uv: [ [índice, wx, wy, u, v] ], strokes: [ { points: [ [x, y] ], steps: [ { touched: [ índices ],
//       cleaned: [ índices ], clean: [ fração por suja ] } ], end: [ { index, mask } ] } ] } ] }
//   Cada traço começa com l0(p0, null) e segue com l0(p[k], p[k − 1]); cada passo traz as peças tocadas, as que o
//   ia limpou ao fim do passo e a fração limpa de cada suja (na ordem de dirtyPieces); end traz a sujeira (base64)
//   de cada suja no fim do traço.
//
// Uso: node extract-bench-cloth.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-cloth.json");
const SRC = "bancada · l0 (pano entre dois pontos), C7.localUV, c0 (26 ou 40 com o Pano macio), ia (fracaoLimpa >= ,95 " +
  "→ E5: limparTudo), Es (caminho da limpeza automática), new C7 (_inicial com as sujas)";
const CASES = [
  { name: "v04-classico-48", window: "V04", cut: "classico", size: 48, seed: 7, dirty: 4, radius: 26, place: [0] },
  { name: "v04-classico-48-pano-macio", window: "V04", cut: "classico", size: 48, seed: 7, dirty: 4, radius: 40,
    place: [] },
  { name: "v01-radial-60", window: "V01", cut: "radial", size: 60, seed: 123, dirty: 6, radius: 26, place: [1, 2] },
  { name: "v05-estrutura-48", window: "V05", cut: "estrutura", size: 48, seed: 99, dirty: 4, radius: 26, place: [0] },
  { name: "v02-chumbo", window: "V02", cut: "chumbo", size: 48, seed: 11, dirty: 5, radius: 40, place: [3] },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},f,L,R,U,");

const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  // O código do l0 e do w2, lidos do HTML (o l0 é um fecho da interface, sem nome exposto).
  const code = await bench.evaluate(() => {
    const src = [...document.scripts].map((s) => s.textContent).join("\n");
    const i = src.indexOf("function l0(A,F){");
    if (i < 0) throw new Error("l0 não encontrado");
    let depth = 0, j = src.indexOf("{", i);
    for (; j < src.length; j++) { if (src[j] === "{") depth++; else if (src[j] === "}" && --depth === 0) break; }
    const w = src.match(/w2=\(e,a,o\)=>e\+\(a-e\)\*o/);
    if (!w) throw new Error("w2 não encontrado");
    return src.slice(i, j + 1);
  });
  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(({ c, code }) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      const tableSeed = (c.seed ^ 1540483477) >>> 0;
      const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada" };
      const v = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: c.seed,
        sementeMesa: tableSeed, parcial: 0, sujas: c.dirty, sujeiraTipo: "poeira", opcao: (k) => opts[k] ?? null });
      for (const p of v.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const dirty = v.pecas.filter((p) => p.suja);
      // Algumas sujas encaixadas, para o pano usar tx, ty sem giro nem verso.
      for (const k of c.place) { const p = dirty[k]; p.enc = true; p.x = p.tx; p.y = p.ty; }
      const l0 = Function("v", "c0", "w2", "va", "ftxA_usou", "R", "return " + code)(
        v, () => c.radius, (e, a, o) => e + (a - e) * o, () => {}, () => {}, { baixoConsumo: true });
      const b64 = (a) => { let s = ""; for (let i = 0; i < a.length; i++) s += String.fromCharCode(a[i]); return btoa(s); };
      const at = (p) => ({ x: p.enc ? p.tx : p.x, y: p.enc ? p.ty : p.y });
      // localUV de pontos em volta de cada suja (o centro e quatro cantos da caixa na mesa).
      const uv = [];
      for (const p of dirty) {
        const o = at(p), h = Math.max(p.bb.w, p.bb.h) * v.s * .5;
        for (const [dx, dy] of [[0, 0], [-h, -h], [h, -h], [h * .7, h * .3], [-h * .2, h]]) {
          const q = v.localUV(p, o.x + dx, o.y + dy);
          uv.push([v.pecas.indexOf(p), o.x + dx, o.y + dy, q.u, q.v]);
        }
      }
      // Traços: o zigue-zague da limpeza automática (Es) sobre duas sujas, um traço longo entre sujas e um clique.
      const zig = (p, n) => {
        const o = at(p), B = Math.max(p.bb.w, p.bb.h) * v.s * .5, pts = [];
        for (let k = 0; k <= n; k++) {
          const Z = k / n, F2 = Z * 5, Z1 = F2 % 1, Q3 = Math.floor(F2) % 2 === 0;
          pts.push([o.x + B * (Q3 ? -1 + 2 * Z1 : 1 - 2 * Z1) * .95, o.y + B * (-.85 + 1.7 * Z)]);
        }
        return pts;
      };
      const across = dirty.map((p) => { const o = at(p); return [o.x + 3, o.y - 2]; });
      const strokes = [zig(dirty[0], 60), zig(dirty[1], 25), across, [[at(dirty[2]).x, at(dirty[2]).y]],
        zig(dirty[dirty.length - 1], 120)];
      const out = [];
      for (const points of strokes) {
        const steps = [];
        for (let k = 0; k < points.length; k++) {
          const A = { x: points[k][0], y: points[k][1] }, F = k ? { x: points[k - 1][0], y: points[k - 1][1] } : null;
          const touched = [...l0(A, F)];
          // ia: a tocada que passou de ,95 fica limpa (E5: limparTudo).
          const cleaned = [];
          for (const p of touched) if (p.suja && !p.suja.limpa && p.suja.fracaoLimpa() >= .95) {
            p.suja.limparTudo(); cleaned.push(v.pecas.indexOf(p));
          }
          steps.push({ touched: touched.map((p) => v.pecas.indexOf(p)), cleaned,
            clean: dirty.map((p) => p.suja.fracaoLimpa()) });
        }
        out.push({ points, steps,
          end: dirty.map((p) => ({ index: v.pecas.indexOf(p), mask: b64(p.suja.m) })) });
      }
      return {
        placed: v.pecas.map((p, i) => (p.enc ? i : -1)).filter((i) => i >= 0),
        dirtyPieces: dirty.map((p) => ({ index: v.pecas.indexOf(p), x: p.x, y: p.y, rot: p.rot, back: !!p.verso,
          placed: !!p.enc })),
        uv, strokes: out,
      };
    }, { c, code });
    for (const s of r.strokes) {
      s.points = s.points.map((p) => p.map(r6));
      for (const st of s.steps) st.clean = st.clean.map(r6);
    }
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, dirty: c.dirty,
      radius: c.radius, placed: r.placed,
      dirtyPieces: r.dirtyPieces.map((p) => ({ ...p, x: r6(p.x), y: r6(p.y) })),
      uv: r.uv.map((q) => q.map(r6)), strokes: r.strokes });
    const cl = r.strokes.flatMap((s) => s.steps.flatMap((st) => st.cleaned));
    console.log(`  ${c.name}: ${r.strokes.length} traços, limpas pelo pano: [${cl.join(", ")}]`);
  }
  writeJson(goldenOut, { source: SRC, cases }, ["uv", "points"]);
  console.log(`bench-cloth: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
