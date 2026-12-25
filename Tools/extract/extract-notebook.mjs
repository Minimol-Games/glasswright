// E07 · as páginas "Hoje", "Encomendas", "Cartas lidas" e "Ofício" do caderno da oficina em cada estado da jogada gravada (Golden/flow-trace.json), mais os
// estados com falta de vidro que a jogada não visita. Chama as funções do próprio caderno (SCR.cad: agora, depois,
// trilha e colaDe) e guarda o que elas devolvem e o texto das duas folhas.
//
// Saída: Assets/_Glasswright/Tests/Golden/notebook.json
// Uso:   node extract-notebook.mjs [pasta para prints]
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const golden = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden");
const trace = JSON.parse(readFileSync(resolve(golden, "flow-trace.json"), "utf8")).trace;
const shots = process.argv[2], prefix = "enc";

// O estado de depois de cada chamada de topo, sem repetir os iguais.
const cases = [], seen = new Set();
// O dia em que cada encomenda chegou e foi entregue na bancada (chegouDia e entregueDia, que o traço não guarda): o
// do primeiro estado em que ela deixou de estar bloqueada e em que ficou entregue.
const arrived = {}, delivers = {}, dates = new Map();
trace.forEach((call, index) => {
  if (call.depth !== 0 || !call.before) return;
  const state = structuredClone(call.before);
  for (const [k, v] of Object.entries(call.changes ?? {})) state[k.slice(0, 2)][k.slice(3)] = v;
  for (const [q, e] of Object.entries(state.fs.encomendas ?? {})) {
    if (e.estado !== "bloqueada") arrived[q] ??= state.fs.dia;
    if (e.estado === "entregue") delivers[q] ??= state.fs.dia;
  }
  dates.set(state, { arrived: { ...arrived }, delivers: { ...delivers } });
  const key = JSON.stringify(state);
  if (seen.has(key)) return;
  seen.add(key);
  cases.push({ index, set: {}, state });
});
// Falta de vidro: a estante vazia, sem e com xelins, com o pedido feito e com a charrete no pátio.
const base = [...cases];
const empty = { az: 0, rb: 0, am: 0, vd: 0, cl: 0 }, full = { az: 5, rb: 5, am: 5, vd: 5, cl: 5 };
const pick = (f) => base.find((c) => f(c.state.de));
const guardedFrom = (c) => c.state.de.mail.find((m) => m.k === "enc")?.eid;
const letter = pick((d) => !d.cur && d.mail.some((m) => m.k === "enc" && d.o[m.eid] === "carta") && d.beat >= 3);
const working = pick((d) => d.cur && d.o[d.cur] === "aceita" && !d.measured && d.beat >= 3);
const measured = pick((d) => d.cur && d.measured && !d.built && d.beat >= 3);
const variants = [[0, null, null], [900, null, null], [900, full, null], [900, null, full]];
for (const [coins, pedido, carga] of variants) {
  if (letter) {
    const e = guardedFrom(letter);
    cases.push({ index: letter.index, set: { coins, mail: [], vid: { ...letter.state.de.vid, stock: empty, guard: [e], pedido, carga } }, state: letter.state });
  }
  for (const c of [working, measured])
    if (c) cases.push({ index: c.index, set: { coins, vid: { ...c.state.de.vid, stock: empty, semV: c.state.de.cur, pedido, carga } }, state: c.state });
}
// "Depois": encomenda em andamento com carta no correio e com a prancha da galeria em cada etapa; carta guardada pronta.
const board = pick((d) => d.gal)?.state.de.gal;
if (working && board) {
  const d = working.state.de;
  for (const estado of ["cartao", "montado", "caixote"]) cases.push({ index: working.index, set: { gal: { ...board, estado } }, state: working.state });
  cases.push({ index: working.index, set: { mail: [{ k: "car", id: "hale" }], gal: { ...board, estado: "montado" } }, state: working.state });
  cases.push({ index: working.index, set: { o: { ...d.o, E06: "carta" }, vid: { ...d.vid, stock: full, guard: ["E06"] } }, state: working.state });
  // A carta de outra encomenda ainda no correio, com uma em andamento.
  cases.push({ index: working.index, set: { o: { ...d.o, E06: "carta" }, mail: [{ k: "enc", eid: "E06" }], vid: { ...d.vid, stock: full, guard: [] } }, state: working.state });
}
if (letter && board) {
  const e = guardedFrom(letter), d = letter.state.de;
  for (const [stock, pedido, carga, coins] of [[full, null, null, 0], [empty, null, null, 900], [empty, null, null, 0], [empty, full, null, 0], [empty, null, full, 0]])
    cases.push({ index: letter.index, set: { coins, mail: [{ k: "car", id: "hale" }], gal: { ...board, estado: "caixote" }, vid: { ...d.vid, stock, guard: [e], pedido, carga } }, state: letter.state });
}
// Com a conta aberta no Sr. Hale, o vidro que falta se pede do próprio caderno (NV.galPodePedir).
for (const c of cases.filter((c) => c.set.coins === 900 && c.set.vid && !c.set.vid.pedido && !c.set.vid.carga)) {
  cases.push({ ...c, set: { ...c.set, vidHale: 1 } });
  if (board) cases.push({ ...c, set: { ...c.set, vidHale: 1, mail: [{ k: "car", id: "hale" }] } });
}

// Encomendas entregues com o recibo guardado, com o vale por abrir e com o vale a caminho.
const delivered = base.findLast((c) => Object.values(c.state.de.o).filter((o) => o === "entregue").length >= 2);
if (delivered) {
  const ids = Object.entries(delivered.state.de.o).filter(([, o]) => o === "entregue").map(([q]) => q);
  cases.push({ index: delivered.index, set: {
    recibos: { [ids[0]]: { total: 30, det: "20 pela carta · 10 pelas peças" } },
    mail: [{ k: "pag", eids: [ids[1]] }],
  }, state: delivered.state });
}

const mark = "return {\n        get S() {\n          return S;\n        },\n        open(arg) {\n          CX.olha();\n          CAR.olha();\n          S = { tab: 0, se: null";
const { browser, page, bench } = await openGame({
  width: 1600, height: 900,
  patchHtml: (h) => {
    if (h.split(mark).length !== 2) throw new Error("SCR.cad mudou");
    return h.replace(mark, "window.__cad = { CX, CAR, cartas, lido, act: (a, v) => SCR.cad.act(a, v), S: () => S, agoraDe, agora, depois, trilha, passoNome, colaDe, doc: () => A.sh };\n      " + mark);
  },
});
await bench.click("text=Clique para começar", { timeout: 20000 });
await bench.click("text=Novo jogo", { timeout: 20000 });
await page.waitForFunction(() => window.__cad && window.__blk.GW.mode === "house" && window.__blk.game.vid && !window.__blk.state.switching, null, { timeout: 40000 });
await page.evaluate(() => window.__blk.NV.cadAbrir());
await page.waitForFunction(() => window.__cad.doc()?.querySelector("#pl")?.innerText, null, { timeout: 20000 });

const load = ({ de: from, fs, set, dates }) => {
  const B = window.__blk, de = B.game, NV = B.NV, s = NV.X.f.s, C = window.__cad;
  for (const k of Object.keys(de)) delete de[k];
  Object.assign(de, structuredClone(from), structuredClone(set));
  Object.assign(s, { dia: fs.dia, moedas: de.coins, prestigio: fs.prestigio, atual: fs.atual, galJa: fs.galJa, galVit: fs.galVit });
  for (const [k, v] of Object.entries(fs.encomendas || {})) Object.assign((s.encomendas[k] ||= {}), v, { chegouDia: dates.arrived[k] ?? null, entregueDia: dates.delivers[k] ?? null });
  C.CX.snap = null; // e a lata dele não vira linha no livro-caixa deste
  C.CAR.vistas = null; // as cartas do estado anterior não contam como lidas neste
  const text = (id) => C.doc().querySelector(id).innerText.split(/\n+/).map((t) => t.trim()).filter(Boolean);
  const a = C.agora(), later = C.depois(a);
  const orders = NV.ordem.filter((q) => de.o[q]).map((q) => ({ id: q, steps: C.trilha(q).st.map(Boolean), at: C.trilha(q).k, step: C.passoNome(q), pay: NV.pagaPrev(q) }));
  const list = a.eid ? C.colaDe(a.eid) : null;
  const arriving = NV.aCaminho().map((w) => ({ kind: w.k, arrived: !!w.chegou, what: w.conteudo, via: w.via, when: w.quando }));
  NV.cadAbrir(); // com o caderno já aberto, redesenha na hora
  const today = { left: text("#pl"), right: text("#pr"), tabs: text("#tabs9"), hint: text("#hint") };
  // A aba Encomendas: a lista e a folha de cada encomenda.
  C.act("tab", 1);
  const pages = { selected: C.S().se, left: text("#pl"), hint: text("#hint"), orders: {} };
  for (const { id } of orders) {
    C.act("se", id);
    const d = C.agoraDe(id);
    pages.orders[id] = { step: d && { title: d.tit, where: d.onde, detail: d.det.replace(/<[^>]*>/g, ""), button: d.go ? d.go.l : null }, right: text("#pr") };
  }
  if (!orders.length) pages.empty = text("#pr");
  // A aba Cartas lidas: a lista, as que ainda têm a marca de nova e a folha da primeira.
  NV.cadAbrir();
  const kept = C.cartas().map((c) => ({ key: c.key, from: c.de, subject: c.as, day: c.d, order: c.enc ?? null, read: C.lido(c) }));
  const tabLine = text("#tabs9");
  C.act("tab", 2);
  const letters = { kept, tabs: tabLine, left: text("#pl"), right: text("#pr"), hint: text("#hint") };
  // A aba Ofício: as rosetas, o título, as janelas feitas e as lições.
  C.act("tab", 3);
  const all = (q) => [...C.doc().querySelectorAll(q)];
  const craft = {
    rosettes: all(".ros").map((e) => e.classList.contains("on")),
    windows: all(".thumb").map((e) => (e.classList.contains("ok") ? "ok" : e.querySelector("i").innerText)),
    lessons: all(".sei").map((e) => e.innerText.split("\n")),
    left: text("#pl"), right: text("#pr"), hint: text("#hint"),
  };
  return {
    now: { order: a.eid, title: a.tit, where: a.onde, detail: a.det.replace(/<[^>]*>/g, ""), button: a.go ? a.go.l : null, free: !!a.livre },
    later: later.map((d) => ({ icon: d.ic, title: d.t, sub: d.s })),
    orders, list, arriving, ...today, pages, letters, craft,
  };
};
const out = [];
for (const [n, c] of cases.entries()) {
  out.push({ index: c.index, set: c.set, ...(await page.evaluate(load, { ...c.state, set: c.set, dates: dates.get(c.state) })) });
  if (shots && (n % 14 === 5 || n >= base.length)) await page.screenshot({ path: resolve(shots, `${prefix}-${n}.png`) });
}
await browser.close();
writeJson(resolve(golden, "notebook.json"), { source: "26-nova-demo-v10.3.html", cases: out });
console.log(`${out.length} estados (${out.length - base.length} com falta de vidro)`);
