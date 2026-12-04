// Extrai da bancada do HTML montado o desempilhar da mesa (D04): a peça solta em cima de outra procura, em anéis de
// 6 px, o lugar mais perto onde cubra no máximo 62% de cada peça de baixo (C7.desempilhar, com as máscaras
// _mascara(peça, 6) e a caixa caixaPeca). Monta a mesa com o construtor REAL (new C7, como extract-bench-scatter),
// termina as animações, põe a peça A sobre a B com um deslocamento, por cima de todas, e chama desempilhar(A). Nunca
// editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-unstack.json:
//   { source, cases: [ { name, window, cut, size, seed, top, under, offset: [dx, dy], moved, to: [x, y] | null,
//     dur | null, masks: { "<índice>": [cx0, cy0, cx1, cy1, …] } } ] }
//   top e under são índices de peça na ordem de it(); a peça top vai para (under.x + dx, under.y + dy). masks traz a
//   máscara (células de 6 px, pares x, y) das peças top e under com o giro e a virada sorteados.
//
// Uso: node extract-bench-unstack.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-unstack.json");
const SRC = "bancada · new C7 (_inicial), C7.desempilhar, _mascara(peça, 6), caixaPeca, mover";
const CASES = [
  { name: "v04-em-cima", window: "V04", cut: "classico", size: 48, top: 5, under: "auto", offset: [0, 0] },
  { name: "v04-quase", window: "V04", cut: "classico", size: 48, top: 12, under: "auto", offset: [7, -4] },
  { name: "v04-meio", window: "V04", cut: "classico", size: 48, top: 3, under: 40, offset: [30, 18] },
  { name: "v04-girada", window: "V04", cut: "classico", size: 48, top: 33, under: "auto", offset: [-5, 3] },
  { name: "v04-longe", window: "V04", cut: "classico", size: 48, top: 20, under: 21, offset: [70, 0] },
  { name: "v04-pilha", window: "V04", cut: "classico", size: 48, top: 1, under: "auto", offset: [0, 0],
    pile: [[3, 0, 40], [4, 0, -40], [6, 40, 0], [7, -40, 0]], minMargin: 3 },
  { name: "v01-radial", window: "V01", cut: "radial", size: 96, top: 50, under: "auto", offset: [2, 2], seed: 23 },
  { name: "v09-classico-192", window: "V09", cut: "classico", size: 192, top: 100, under: "auto", offset: [-3, 5] },
  { name: "v02-chumbo", window: "V02", cut: "chumbo", size: 48, top: 4, under: "auto", offset: [0, 6] },
  { name: "v05-estrutura-vidro", window: "V05", cut: "estrutura", size: 48, top: 64, under: "auto", offset: [0, 0],
    alsoMasks: [0, 1, 2, 3, 9] },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},f,L,R,U,");
const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c0 of CASES) {
    const c = { seed: 11, pile: [], alsoMasks: [], minMargin: 5, ...c0 };
    const r = await bench.evaluate((c) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      const opts = { "mesa.rotacao": "ligada", "mesa.viradas": "ligada", "oficio.separacao": "auto" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: c.seed, parcial: 0, sujas: 0, objetivo: false, pires: false, ftqReserva: false,
        opcao: (k) => opts[k] ?? null });
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const top = m.pecas[c.top];
      const home = m.pecas.map((p) => [p.x, p.y, p.z]);
      const place = (u) => {
        m.pecas.forEach((p, i) => { [p.x, p.y, p.z] = home[i]; p.anim = null; });
        const under = m.pecas[u];
        for (const [i, dx, dy] of c.pile) { const p = m.pecas[i]; p.x = under.x + dx; p.y = under.y + dy; p.z = ++m.zmax; }
        top.x = under.x + c.offset[0];
        top.y = under.y + c.offset[1];
        top.z = ++m.zmax;
        return m.desempilhar(top);
      };
      // Folga da decisão, em células: a menor distância de cada cobertura conferida até o limiar (0,7 no lugar, 0,62
      // nos anéis). As máscaras do porte divergem do canvas em ~1–2% das células da borda, então o golden só usa casos
      // com folga.
      const margin = () => {
        const o = 6, a = top, t = m._mascara(a, o), rx = Math.round(a.x / o), ry = Math.round(a.y / o);
        const s = m.caixaPeca(a), n = 26;
        const l = m.pecas.filter((h) => h !== a && !h.enc && h.z < a.z).filter((h) => {
          const g = m.caixaPeca(h);
          return g.x < s.x + s.w + n * o && g.x + g.w > s.x - n * o && g.y < s.y + s.h + n * o && g.y + g.h > s.y - n * o;
        }).map((h) => {
          const g = m._mascara(h, o), b = Math.round(h.x / o), y = Math.round(h.y / o), x = new Set();
          for (let k = 0; k < g.length; k += 2) x.add((g[k] + b) * 4096 + (g[k + 1] + y));
          return x;
        });
        // A maior fração coberta e o tamanho dessa peça de baixo: a folga vale em células.
        const d = (h, g) => {
          let b = 0, size = 1;
          for (const y of l) {
            let x = 0;
            for (let k = 0; k < t.length; k += 2) if (y.has((t[k] + rx + h) * 4096 + (t[k + 1] + ry + g))) x++;
            if (x / y.size > b) { b = x / y.size; size = y.size; }
          }
          return [b, size];
        };
        const [d0, n0] = d(0, 0);
        let gap = Math.abs(d0 - 0.7) * n0;
        if (d0 <= 0.7) return gap;
        const z = m.zCasa, x0 = -600 / z + 960, x1 = 960 + 840 / z, y0 = 540 - 460 / z, y1 = 540 + 500 / z;
        for (let h = 1; h <= n; h++) {
          const g = [];
          for (let b = -h; b <= h; b++) for (let y = -h; y <= h; y++) if (Math.max(Math.abs(b), Math.abs(y)) === h) g.push([b, y]);
          g.sort((b, y) => Math.hypot(...b) - Math.hypot(...y));
          for (const [b, y] of g) {
            const x = a.x + b * o, M = a.y + y * o;
            if (x < x0 || x > x1 || M < y0 || M > y1) continue;
            const [v, size] = d(b, y);
            gap = Math.min(gap, Math.abs(v - 0.62) * size);
            if (v <= 0.62) return gap;
          }
        }
        return gap;
      };
      const marginAt = (u) => {
        m.pecas.forEach((p, i) => { [p.x, p.y, p.z] = home[i]; p.anim = null; });
        const under = m.pecas[u];
        for (const [i, dx, dy] of c.pile) { const p = m.pecas[i]; p.x = under.x + dx; p.y = under.y + dy; p.z = ++m.zmax; }
        top.x = under.x + c.offset[0];
        top.y = under.y + c.offset[1];
        top.z = ++m.zmax;
        return margin();
      };
      let u = c.under;
      if (u === "auto") {
        u = m.pecas.findIndex((p, i) => i !== c.top && !c.pile.some(([k]) => k === i) && place(i) &&
          marginAt(i) >= c.minMargin);
        if (u < 0) throw new Error(c.name + ": nenhuma peça desempilha");
      }
      const gap = marginAt(u);
      const moved = place(u);
      const masks = {};
      for (const i of [c.top, u, ...c.alsoMasks]) masks[i] = [...m._mascara(m.pecas[i], 6)];
      const a = top.anim;
      return { under: u, moved, gap, to: a ? [a.x1, a.y1] : null, dur: a ? a.dur : null, masks,
        pile: c.pile.map(([i]) => [i, m.pecas[i].x, m.pecas[i].y]), topAt: [top.x, top.y] };
    }, c);
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, top: c.top, under: r.under,
      offset: c.offset, pile: c.pile, moved: r.moved, to: r.to && r.to.map(r6), dur: r.dur, masks: r.masks });
    if (r.gap < c.minMargin) throw new Error(`${c.name}: folga ${r.gap.toFixed(1)} < ${c.minMargin}`);
    console.log(`  ${c.name} (folga ${r.gap.toFixed(1)} células): ${r.moved ? "desempilhou para " + r.to.map((v) => v.toFixed(1)).join(", ") : "ficou"}`);
  }
  writeJson(goldenOut, { source: SRC, cases }, ["masks"]);
  console.log(`bench-unstack: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
