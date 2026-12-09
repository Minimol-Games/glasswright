// Extrai da bancada do HTML montado a máscara de sujeira das peças (D03): a classe REAL e0 (grade de 32 × 32
// células com a sujeira 0–255, o úmido e o brilho de quando a célula fica limpa), a carga inicial (gwCargaMascara,
// com o ruído gwVN e o sorteio C2(Q1(peça.id) ^ semente)), o dentro da peça (h9, pela caixa bb) e as operações
// esfregar, atualizar (secar), varrer, limparTudo e fracaoLimpa. Monta a mesa com o construtor REAL (new C7, como
// extract-bench-opening), lê a máscara de cada peça suja e roda, numa cópia nova da máscara da primeira (e de outra)
// peça suja, um roteiro de operações, guardando o estado depois de cada uma. Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-dirt.json:
//   { source, rooms: { <cômodo>: <tipo> }, cases: [ { name, window, cut, size, seed, dirty, kind,
//     pieces: [ { index, id, bb: [x, y, w, h], inside: "<hex>", mask: "<base64>", inCount, clean } ],
//     scripts: [ { piece, steps: [ { op, args, ret, active, cleanFlag, clean, mask, wet, live } ] } ] } ] }
//   inside: as 1024 células (linha a linha) em hex, 4 células por dígito, a 1ª célula no bit mais alto. mask: os
//   1024 bytes da sujeira em base64 (como o paraTexto). wet e live: as células não nulas, [célula, valor float32].
//   clean: fracaoLimpa(); cleanFlag: limpa; active: ativo; ret: o retorno de esfregar (null nas outras);
//   mask é também o paraTexto (conferido); textClean: o limpa de uma máscara nova depois do deTexto(mask).
//
// Uso: node extract-bench-dirt.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-dirt.json");
const SRC = "bancada · e0 (esfregar, atualizar, varrer, limparTudo, fracaoLimpa), gwCargaMascara, gwVN, h9, " +
  "new C7 (_inicial: d.suja = new e0(h9(d), Q1(d.id) ^ semente, false, sujeiraTipo)), gr (sujeiraTipo pelo cômodo)";
const CASES = [
  { name: "v04-classico-48-fuligem", window: "V04", cut: "classico", size: 48, seed: 7, dirty: 4, kind: "fuligem" },
  { name: "v01-radial-60-poeira", window: "V01", cut: "radial", size: 60, seed: 123, dirty: 6, kind: "poeira" },
  { name: "v05-estrutura-48-musgo", window: "V05", cut: "estrutura", size: 48, seed: 99, dirty: 4, kind: "musgo" },
  { name: "v02-chumbo-sal", window: "V02", cut: "chumbo", size: 48, seed: 11, dirty: 5, kind: "sal" },
  { name: "v06-classico-96-cera", window: "V06", cut: "classico", size: 96, seed: 123456789, dirty: 3, kind: "cera" },
  { name: "v09-classico-192-poeira", window: "V09", cut: "classico", size: 192, seed: 4000000000, dirty: 3,
    kind: "poeira" },
];
// O roteiro: [nome, ...args]. esfregar(u, v, ru, rv, dx, dy, força), atualizar(dt), varrer(t), limparTudo().
// "zigue" esfrega em zigue-zague (passos de ,08 com raio ,12) até a fração limpa passar de ,95, como o pano.
const SCRIPT = [
  ["esfregar", .5, .5, .15, .15],
  ["esfregar", .3, .6, .12, .2, 8, -3],
  ["esfregar", .32, .62, .12, .2, 8, -3],
  ["atualizar", .1],
  ["esfregar", .6, .4, .3, .3, -20, 0],
  ["esfregar", .7, .7, .25, .1, 0, 0, .6],
  ["esfregar", -.5, -.5, .1, .1],
  ["atualizar", .3],
  ["atualizar", .3],
  ["zigue"],
  ["atualizar", .5],
  ["atualizar", 1],
  ["varrer", .35],
  ["atualizar", .25],
  ["varrer", 1.2],
  ["limparTudo"],
];
const SWEEP = [["varrer", -.2], ["varrer", .5], ["atualizar", .4], ["varrer", .999], ["atualizar", 2]];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e e0 nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={get C7(){return C7},get e0(){return e0},get h9(){return h9},get Q1(){return Q1},f,L,R,U,");

const r6 = (x) => (x == null ? null : Math.round(x * 1e6) / 1e6);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(({ c, SCRIPT, SWEEP }) => {
      const X = window.__gwX;
      X.R.movReduzido = true;
      const tableSeed = (c.seed ^ 1540483477) >>> 0;
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: c.seed,
        sementeMesa: tableSeed, parcial: 0, sujas: c.dirty, sujeiraTipo: c.kind, opcao: () => null });
      const hex = (a) => { let s = ""; for (let i = 0; i < a.length; i += 4)
        s += ((a[i] << 3) | (a[i + 1] << 2) | (a[i + 2] << 1) | a[i + 3]).toString(16); return s; };
      const b64 = (a) => { let s = ""; for (let i = 0; i < a.length; i++) s += String.fromCharCode(a[i]); return btoa(s); };
      const sparse = (a) => { const out = []; for (let i = 0; i < a.length; i++) if (a[i]) out.push([i, a[i]]); return out; };
      const dirty = m.pecas.filter((p) => p.suja);
      const pieces = dirty.map((p) => ({ index: m.pecas.indexOf(p), id: p.id, bb: [p.bb.x, p.bb.y, p.bb.w, p.bb.h],
        inside: hex(p.suja.dentro), mask: b64(p.suja.m), inCount: p.suja.nDentro, clean: p.suja.fracaoLimpa(),
        kind: p.suja.tipo, seed: (X.Q1(p.id) ^ c.seed) >>> 0 }));
      const run = (p, script) => {
        const d = new X.e0(X.h9(p), X.Q1(p.id) ^ c.seed, false, c.kind);
        const steps = [];
        // O save da mesa guarda a máscara pelo paraTexto (o mesmo base64 de mask); o deTexto numa máscara nova
        // devolve as células e marca limpa com ,999 (textClean).
        const text = () => {
          const t = d.paraTexto();
          if (t !== b64(d.m)) throw new Error("paraTexto difere do base64 da máscara");
          const e = new X.e0(X.h9(p), X.Q1(p.id) ^ c.seed, false, c.kind);
          e.deTexto(t);
          if (b64(e.m) !== t) throw new Error("deTexto não devolve a máscara");
          return e.limpa;
        };
        const snap = (op, args, ret) => steps.push({ op, args, ret, active: d.ativo, cleanFlag: d.limpa,
          clean: d.fracaoLimpa(), mask: b64(d.m), textClean: text(), wet: sparse(d.umido), live: sparse(d.vivo) });
        for (const [op, ...args] of script) {
          if (op === "esfregar") snap(op, args, d.esfregar(...args));
          else if (op === "atualizar") { d.atualizar(args[0]); snap(op, args, null); }
          else if (op === "varrer") { d.varrer(args[0]); snap(op, args, null); }
          else if (op === "limparTudo") { d.limparTudo(); snap(op, args, null); }
          else if (op === "zigue") {
            // Pano em zigue-zague, linha a linha, até ,95 limpo (no máximo 400 passadas).
            let n = 0, u = .06, v = .06, dir = 1, pu = u, pv = v;
            while (d.fracaoLimpa() < .95 && n < 400) {
              d.esfregar(u, v, .12, .12, (u - pu) * 100, (v - pv) * 100);
              pu = u; pv = v; n++; u += .08 * dir;
              if (u > .94 || u < .06) { dir = -dir; u = Math.min(.94, Math.max(.06, u)); v += .08; if (v > .94) v = .06; }
            }
            snap(op, [n], null);
          }
        }
        return { piece: m.pecas.indexOf(p), steps };
      };
      const scripts = [run(dirty[0], SCRIPT)];
      if (dirty.length > 1) scripts.push(run(dirty[dirty.length - 1], SWEEP));
      return { pieces, scripts };
    }, { c, SCRIPT, SWEEP });
    for (const p of r.pieces) {
      if (p.kind !== c.kind) throw new Error(`tipo de sujeira ${p.kind} na peça ${p.id}`);
      delete p.kind;
      p.bb = p.bb.map(r6);
    }
    for (const s of r.scripts) for (const st of s.steps) {
      st.args = st.args.map(r6);
      st.clean = r6(st.clean);
    }
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, seed: c.seed, dirty: c.dirty, kind: c.kind,
      pieces: r.pieces.map((p) => ({ ...p, clean: r6(p.clean) })), scripts: r.scripts });
    console.log(`  ${c.name}: ${r.pieces.length} sujas, roteiro com ${r.scripts.map((s) => s.steps.length).join("+")} passos`);
  }
  // HTML: gr, V = { biblioteca: "fuligem", estufa: "musgo", lanterna: "sal", capela: "cera", nave: "cera",
  // estacao: "fuligem" }[cômodo] || "poeira" (um literal dentro do gr, lido do código-fonte).
  const rooms = await bench.evaluate(() => {
    const src = [...document.scripts].map((s) => s.textContent).join("\n");
    const m = src.match(/V=(\{biblioteca:"fuligem"[^}]*\})\[M\]\|\|"poeira"/);
    if (!m) throw new Error("mapa de sujeira por cômodo não encontrado");
    return Function("return " + m[1])();
  });
  writeJson(goldenOut, { source: SRC, fallback: "poeira", rooms, cases });
  console.log(`bench-dirt: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
