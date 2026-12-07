// Extrai da bancada do HTML montado a abertura da mesa a partir da encomenda (D01): para cada encomenda da demo,
// aceita pelo f.aceitar REAL (semente = e5(), sementeMesa = (semente ^ 1540483477) >>> 0, tamanho = t5, escala) com o
// Math.random trocado por uma sequência fixa, e abre a mesa pelo gr({enc}) REAL, capturando o objeto passado ao
// new C7 (vitral, corte, tamanho, escala, semente, sementeMesa, parcial e sujas, que vêm 0 com oficio.limpeza
// "pular"). Depois o reiniciar da mesa: a sementeMesa é sorteada de novo e a semente fica. Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-order-opening.json:
//   { source, cases: [ { name, order, skipCleaning, random: [ os valores do Math.random, em ordem ],
//     accepted: { seed, tableSeed, size, scale }, opening: { window, cut, size, scale, seed, tableSeed, partial,
//     dirty }, restartTableSeed } ] }
//
// Uso: node extract-bench-order-opening.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-order-opening.json");
const SRC = "bancada · f.aceitar (e5, sementeMesa, t5), gr({enc}) até o new C7 (r3, escala, sementeMesa, " +
  "oficio.limpeza, M2.sujas, M2.parcial), sementeMesa = e5() ao reiniciar";

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// gr e M2 nascem depois do __gwX (inicialização preguiçosa): expostos por getter. O new C7 do gr entrega os
// argumentos ao __gwCap e para ali (a tela da mesa não precisa montar).
const patch = (html) => replaceOnce(
  replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get gr(){return gr},get M2(){return M2},f,L,R,U,"),
  "let v=new C7({v:t,corte:r,tamanho:s,escala:i,sujeiraTipo:V,semente:n,sementeMesa:c,sujas:l,parcial:d,",
  "if(window.__gwCap){window.__gwCap({v:t.id,corte:r,tamanho:s,escala:i,semente:n,sementeMesa:c,sujas:l," +
    "parcial:d});throw new Error('__gwCap')}" +
    "let v=new C7({v:t,corte:r,tamanho:s,escala:i,sujeiraTipo:V,semente:n,sementeMesa:c,sujas:l,parcial:d,");

// Valores do Math.random por caso: o e5 do aceitar e o do reiniciar (Math.random()*4294967295 >>> 0).
const RANDOM = [[0.123456789, 0.5], [0.987654321, 0.000001], [0.5, 0.75], [0.0, 0.31337], [0.999999999, 0.25],
  [0.271828, 0.161803], [0.42, 0.58]];

const { browser, bench } = await openGame({ patchHtml: patch });
try {
  const orders = await bench.evaluate(() => Object.keys(window.__gwX.M2));
  const cases = [];
  let k = 0;
  for (const order of orders) {
    for (const skipCleaning of [false, true]) {
      const random = RANDOM[k++ % RANDOM.length];
      const r = await bench.evaluate(({ order, skipCleaning, random }) => {
        const X = window.__gwX, f = X.f, M2 = X.M2;
        const seq = [...random];
        const real = Math.random;
        Math.random = () => {
          if (!seq.length) throw new Error("Math.random a mais");
          return seq.shift();
        };
        try {
          f.s.opcoes["oficio.limpeza"] = skipCleaning ? "pular" : "completa";
          const enc = f.s.encomendas[order];
          enc.semente = null;
          enc.sementeMesa = null;
          enc.escala = undefined;
          f.aceitar(order, M2[order].corte, M2[order].tamanho);
          const accepted = { seed: enc.semente, tableSeed: enc.sementeMesa, size: enc.tamanho, scale: enc.escala };
          let cap = null;
          window.__gwCap = (o) => { cap = o; };
          try { X.gr({ enc: order }); } catch (e) { if (!cap) throw e; }
          window.__gwCap = null;
          // HTML: o reiniciar da mesa (F.sementeMesa = e5()), com a semente da encomenda mantida.
          enc.sementeMesa = (Math.random() * 4294967295) >>> 0;
          return { accepted, opening: cap, restartTableSeed: enc.sementeMesa, left: seq.length };
        } finally {
          Math.random = real;
        }
      }, { order, skipCleaning, random });
      if (r.left !== 0) throw new Error(`${order}: sobraram ${r.left} valores do Math.random`);
      const o = r.opening;
      cases.push({ name: `${order.toLowerCase()}${skipCleaning ? "-sem-limpeza" : ""}`, order, skipCleaning, random,
        accepted: r.accepted,
        opening: { window: o.v, cut: o.corte, size: o.tamanho, scale: o.escala, seed: o.semente,
          tableSeed: o.sementeMesa, partial: o.parcial, dirty: o.sujas },
        restartTableSeed: r.restartTableSeed });
      console.log(`  ${order}${skipCleaning ? " sem limpeza" : ""}: ${JSON.stringify(cases.at(-1).opening)}`);
    }
  }
  writeJson(goldenOut, { source: SRC, cases }, ["random"]);
  console.log(`bench-order-opening: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
