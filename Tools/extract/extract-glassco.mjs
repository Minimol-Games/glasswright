// E02 · o balcão da Merrowby Glass Co. do HTML (SCR.loja) em visitas sorteadas com semente fixa: a cada comando guarda o
// que está escolhido, o livro de pedidos, a lata, a fala do Sr. Hale e a colinha.
//
// Saída: Assets/_Glasswright/Tests/Golden/glassco.json
// Uso:   node extract-glassco.mjs
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const golden = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden");
const trace = JSON.parse(readFileSync(resolve(golden, "flow-trace.json"), "utf8")).trace;

const after = (call) => {
  const state = structuredClone(call.before);
  for (const [k, v] of Object.entries(call.changes ?? {})) state[k.slice(0, 2)][k.slice(3)] = v;
  return state;
};
const find = (f) => {
  const index = trace.findIndex((c) => c.depth === 0 && c.before && f(after(c)));
  if (index < 0) throw new Error("estado não achado no traço");
  return { index, state: after(trace[index]) };
};
const open = (s) => s.de.lojaDia && s.fs.dia > s.de.lojaDia && !s.de.mail.some((m) => m.id === "hale");
const idle = find((s) => open(s) && !s.de.cur);
const working = find((s) => open(s) && s.de.cur && s.de.o[s.de.cur] === "aceita" && !s.de.built);
const built = find((s) => open(s) && s.de.cur && s.de.built && s.de.panels === "mesa");

const none = { az: 0, rb: 0, am: 0, vd: 0, cl: 0 }, little = { az: 0.2, rb: 0.1, am: 0.3, vd: 0, cl: 0.1 };
const guarded = (order, coins, extra = {}) => {
  const { vid, ...rest } = extra;
  return { ...idle, set: { coins, o: { ...idle.state.de.o, [order]: "carta" }, mail: [], vid: { ...idle.state.de.vid, stock: none, guard: [order], semV: null, pedido: null, carga: null, ...vid }, ...rest } };
};
// Cada visita: o estado, o que muda nele, os itens da bancada (ferramentas) e a ferramenta pedida na entrada.
const visits = [
  guarded("E03", 900), guarded("E05", 900, { galLib: 0 }), guarded("E06", 140), guarded("E09", 60, { galLib: 0 }), guarded("E09", 0),
  guarded("E03", 400, { vid: { stock: little, pedido: { rb: 0.2 }, carga: null } }),
  guarded("E05", 400, { vid: { stock: little, pedido: null, carga: { am: 0.3, az: 5 } } }),
  guarded("E06", 700, { lista8: [{ g: 1, i: 5, q: 0.4 }, { id: "L04" }, { id: "L01" }], items: ["L01"] }),
  { ...idle, set: { coins: 500 } },
  { ...idle, set: { coins: 95, galLib: 1 } },
  { ...idle, set: { coins: 600, pacote: ["L05"], pacoteMail: ["L03"] }, items: ["L05", "L03", "L02"], tool: "L03" },
  { ...idle, set: { coins: 30, lista8: [{ g: 1, i: 0, q: 0.6 }] } },
  { ...working, set: { coins: 300, vid: { ...working.state.de.vid, stock: little, semV: working.state.de.cur, pedido: null, carga: null } } },
  { ...built, set: { coins: 50, galLib: 1 } },
].map((v) => {
  if (v.set.items) { v.items = v.set.items; delete v.set.items; }
  return v;
});

const { browser, page, bench } = await openGame({
  width: 1600, height: 900,
  patchHtml: (h) => {
    const swap = (a, b) => { if (h.split(a).length !== 2) throw new Error("SCR.loja mudou: " + a); h = h.replace(a, b); };
    swap("const HL = TX.loja.hale,", "const HL = (window.__hale = TX.loja.hale),");
    swap('GWRET.expr($("#haleP"), ex || "neutra");\n        } catch (e) {}\n      }\n      function semX', 'GWRET.expr($("#haleP"), (window.__face = ex || "neutra"));\n        } catch (e) {}\n      }\n      function semX');
    return h;
  },
});
await bench.click("text=Clique para começar", { timeout: 20000 });
await bench.click("text=Novo jogo", { timeout: 20000 });
await page.waitForFunction(() => window.__blk.GW.mode === "house" && window.__blk.game.vid && !window.__blk.state.switching, null, { timeout: 40000 });

const play = async ({ de: from, fs, set, items, tool, returning, seed, steps }) => {
  const B = window.__blk, de = B.game, NV = B.NV, L = B.GWL8, s = NV.X.f.s, H = window.__hale;
  L.kind && L.close();
  for (const k of Object.keys(de)) delete de[k];
  Object.assign(de, structuredClone(from), structuredClone(set));
  Object.assign(s, { dia: fs.dia, moedas: de.coins, prestigio: fs.prestigio, atual: fs.atual, galJa: fs.galJa, galVit: fs.galVit });
  s.livre = {};
  s.inventario.itens = [...(items || [])];
  L.CX.snap = null;
  de.vid.seen = returning ? { ...de.vid.seen, forn8: 1 } : {};
  let t = seed;
  const rnd = () => (t = (t * 9301 + 49297) % 233280) / 233280;

  const names = {};
  const walk = (o, path) => typeof o === "string" ? (names[o] = path) : Object.entries(o).forEach(([k, v]) => walk(v, path ? path + "." + k : k));
  walk(H, "");
  const esc = (x) => x.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  const tpl = (x) => new RegExp("^" + esc(x).replace("\\{item\\}", "(.+)").replace("\\{m2\\}", "(.+)") + "$");
  const speech = (x) => {
    if (names[x]) return names[x];
    let m = tpl(H.anotar_vidro).exec(x);
    if (m) return "anotar_vidro|" + m[1] + "|" + m[2];
    m = tpl(H.anotar).exec(x);
    return m ? "anotar|" + m[1] : "sem_galeria";
  };
  const shot = (cmd) => {
    if (!L.kind) return { cmd, left: true, book: structuredClone(de.lista8), coins: de.coins };
    const S = L.state(), q = (x) => L.sh.querySelector(x);
    return {
      cmd, tools: S.t === "t", sel: S.sel, tool: S.tool, qty: S.qty, level: S.lvl, line: S.li, leave: S.lvl === "ask" ? S.askI : null,
      book: structuredClone(de.lista8), coins: de.coins, paid: S.pago ? S.pago.total : null,
      speech: speech(S.fala), face: window.__face, more: S.falas.length,
      gallery: !!q('#bookp [data-a="mostrar"]'), bell: !q("#bell").disabled,
      list: q("#cola").innerText.split(/\n+/).map((x) => x.trim()).filter(Boolean),
    };
  };
  L.open("loja", tool ? { tool } : null);
  if (L.kind !== "loja") return null;
  const out = [shot("open")];
  const keys = ["ArrowRight", "ArrowRight", "ArrowRight", "ArrowLeft", "ArrowUp", "ArrowDown", "ArrowDown", "Enter", "Enter", "Enter", "Tab", "Tab", "+", "-", "Delete", "Escape", " ", "p"];
  for (let i = 0; i < steps && L.kind; i++) {
    const S = L.state(), r = rnd(), pick = (n) => Math.floor(rnd() * n);
    let cmd;
    if (r < 0.62) cmd = keys[pick(keys.length)];
    else if (r < 0.76) cmd = "sh:" + pick(14);
    else if (r < 0.86) cmd = "dr:" + pick(5);
    else if (r < 0.9) cmd = "sq:" + (1 + pick(10));
    else if (r < 0.95) cmd = "add:0";
    else cmd = "rm:" + pick(4);
    // As respostas da pergunta da saída: quase sempre volta ao balcão, para a visita seguir.
    if (S.lvl === "ask" && rnd() < 0.6) cmd = "Escape";
    if (S.lvl === "ask" && (cmd === "Enter" || cmd === " ") && S.askI === 1 && i < steps - 10) cmd = "Escape";
    if (cmd === "Escape" && S.lvl === "shop" && !de.lista8.length && i < steps - 10) cmd = "ArrowRight";
    if (cmd.includes(":")) L.SCR.loja.act(...cmd.split(":"));
    else L.SCR.loja.key(cmd);
    out.push(shot(cmd));
  }
  return { steps: out, glass: structuredClone(de.vid), package: structuredClone(de.pacote || []), items: [...s.inventario.itens] };
};

const cases = [];
for (const [n, v] of visits.entries())
  for (const [seed, returning] of [[11, false], [137, true]]) {
    const r = await page.evaluate(play, { ...v.state, set: v.set, items: v.items, tool: v.tool, returning, seed: seed + n * 1009, steps: 70 });
    if (!r) throw new Error("a loja não abriu na visita " + n);
    cases.push({ index: v.index, set: v.set, owned: v.items ?? [], tool: v.tool ?? null, returning, ...r });
  }
await browser.close();
writeJson(resolve(golden, "glassco.json"), { source: "26-nova-demo-v10.3.html", cases }, ["steps"]);
console.log(`${cases.length} visitas, ${cases.reduce((a, c) => a + c.steps.length, 0)} passos; falas: ${[...new Set(cases.flatMap((c) => c.steps.map((s) => (s.speech || "").split("|")[0])))].join(" ")}`);
