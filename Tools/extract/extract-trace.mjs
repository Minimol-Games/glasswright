// Traço das funções de estado da casa (Fase 1): joga a demo inteira com o roteiro da v10.3
// (flows/auto3-v10.cjs) e registra cada chamada das funções que mudam o estado (NV.accept, NV.deliver,
// NV.newDay, NV.virarDia…), com argumentos, profundidade (chamadas aninhadas) e o que mudou no estado
// da casa (de) e da bancada (f.s). Como os patches embrulham essas funções várias vezes, o traço mostra
// a semântica FINAL, que é a que o Core precisa reproduzir. Chamadas de topo (depth 0) levam o estado
// de antes (`before`), para cada uma virar um caso de teste isolado.
//
// Saída: Assets/_Glasswright/Tests/Golden/flow-trace.json  (dourado dos testes de fluxo do Core)
// Uso:   node extract-trace.mjs     (~30 min; rode em segundo plano)
import { createRequire } from "node:module";
import { resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const require = createRequire(import.meta.url);
const flow = require("./flows/auto3-v10.cjs");
const outPath = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "flow-trace.json");

// Funções de NV que mudam estado de jogo (não de apresentação). Chamadas aninhadas também entram.
const TRACED = [
  "arrive", "accept", "deliver", "newDay", "diaAvanca", "vidInit", "vidDebit", "vidGuard", "vidChega", "vidUnloadDo",
  "vidCloseDay", "vidSemVResolve", "vidMigraGuard", "galLevar", "galDone", "galGuarda", "galCaixoteFim", "galDespachar",
  "galLiberar", "galDevolver", "galDebitar", "galDevolverVidro", "galPedirFalta", "galNova", "prsLevar", "prsDesfazer",
  "discoPedir", "discoChega", "discoAbrir", "discosInit", "agendaVira", "beatEntra", "beatMigra", "virarDia", "cartaLida",
  "markBil", "pullSheet", "clearSheet", "soltarLencois", "arruma", "depart", "memory", "pedTick",
];

// Instala os ganchos dentro da página assim que a casa abre.
function installHooks(traced, safeSrc) {
  const safe = eval("(" + safeSrc + ")");
  const timer = setInterval(() => {
    const B = window.__blk;
    if (!B || !B.NV || !B.GW || B.GW.mode !== "house" || window.__gwTrace) return;
    clearInterval(timer);
    const NV = B.NV, de = B.game, X = NV.X, f = X.f;
    const log = (window.__gwTrace = []);
    let depth = 0;
    const benchState = () => {
      const s = f.s, enc = {};
      for (const [k, v] of Object.entries(s.encomendas || {})) enc[k] = { estado: v.estado, tamanho: v.tamanho, escala: v.escala, pecas: v.pecas };
      return { dia: s.dia, moedas: s.moedas, prestigio: s.prestigio, atual: s.atual, encomendas: enc, galJa: s.galJa, galVit: s.galVit, discos: s.vitrola };
    };
    const snap = () => ({ de: safe(de), fs: safe(benchState()) });
    const diff = (a, b) => {
      const out = {};
      for (const part of ["de", "fs"]) {
        const keys = new Set([...Object.keys(a[part] || {}), ...Object.keys(b[part] || {})]);
        for (const k of keys) if (JSON.stringify(a[part][k]) !== JSON.stringify(b[part][k])) out[part + "." + k] = b[part][k] === undefined ? null : b[part][k];
      }
      return out;
    };
    log.push({ op: "@inicio", state: snap() });
    for (const name of traced) {
      const fn = NV[name];
      if (typeof fn !== "function") continue;
      NV[name] = function (...args) {
        const before = snap(), d = depth++;
        let ret, err;
        try { ret = fn.apply(this, args); } catch (e) { err = String(e && e.message || e); throw e; }
        finally {
          depth--;
          const changes = diff(before, snap());
          // Chamadas de topo levam o estado de antes (cada uma vira um caso de teste isolado do Core) e o que o HTML
          // deriva do estado de depois: próximo passo, saídas possíveis e incoerências (A12, B11).
          let derived;
          if (d === 0) {
            try {
              derived = { next: NV.proximoPasso().curto, exits: NV.saida().map((q) => q.k), incoherences: NV.incoerencias() };
            } catch (e) { derived = { error: String(e && e.message || e) }; }
          }
          log.push({ op: name, depth: d, args: safe(args), ret: ret && typeof ret.then === "function" ? "<promise>" : safe(ret), err, before: d === 0 ? before : undefined, changes, derived });
        }
        return ret;
      };
    }
  }, 200);
}

const browser = await chromium.launch({
  executablePath: findBrowser(), headless: true,
  args: ["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist", "--autoplay-policy=no-user-gesture-required"],
});
const p = await browser.newPage({ viewport: { width: 1600, height: 900 } });
const errs = [];
p.on("pageerror", (e) => errs.push("PAGE " + e.message));
await p.addInitScript(`(${installHooks.toString()})(${JSON.stringify(TRACED)}, ${JSON.stringify(safeJson.toString())})`);
await p.goto(pathToFileURL(htmlPath).href);
const fr = () => p.frames().find((f) => f !== p.mainFrame());

// Harness compatível com tests/t_flow.js (sem prints).
const h = {
  wait: (ms) => p.waitForTimeout(ms),
  shot: async () => {},
  ev: (fn, a) => p.evaluate(fn, a),
  fev: (fn, a) => fr().evaluate(fn, a),
  key: (k) => p.keyboard.press(k),
  state: () => p.evaluate(() => ({ mode: __blk.GW.mode, scene: __blk.state.scene, room: __blk.state.room, scr: __blk.state.scr && __blk.state.scr.id, hint: document.querySelector("#hint").textContent, cap: document.querySelector("#caption").textContent, label: document.querySelector("#label").textContent, de: JSON.stringify({ cur: __blk.game.cur, panels: __blk.game.panels, mail: __blk.game.mail, o: __blk.game.o, ftue: __blk.game.ftue, coins: __blk.game.coins }) })),
  errs,
  until: async (fn, ms = 60000, arg) => { const t0 = Date.now(); while (Date.now() - t0 < ms) { try { if (await p.evaluate(fn, arg)) return true; } catch {} await p.waitForTimeout(250); } console.log("TIMEOUT until", String(fn).slice(0, 120)); return false; },
  ready: () => p.evaluate(() => { const s = __blk.state; if (s.switching) return false; if (s.scene === "A") return true; const n = s.scr; return n && !n.busy && !document.querySelector("#banner.on"); }),
  act: async (verbRe, ms = 60000) => { const ok = await h.until((re) => { const s = __blk.state; if (s.switching || s.scene !== "S") return false; const n = s.scr; if (!n || n.busy) return false; const f = n.focus; if (!f) return false; const v = typeof f.verb == "function" ? f.verb() : f.verb; return new RegExp(re).test(v) && (!f.on || f.on()); }, ms, verbRe); if (ok) { await p.keyboard.press("Enter"); await p.waitForTimeout(300); } return ok; },
  banner: async (ms = 60000) => { const ok = await h.until(() => document.querySelector("#banner.on") && document.querySelector("#bannerBtn").style.display !== "none", ms); if (ok) { await p.keyboard.press("Enter"); await p.waitForTimeout(400); } return ok; },
  go: async (id) => { await p.evaluate((id) => __blk.activate(id), id); await p.waitForTimeout(400); await h.until(() => !__blk.state.switching, 20000); await p.waitForTimeout(500); },
  ts: (v) => p.evaluate((v) => { __blk.state.ts = v; }, v),
};

try {
  await flow(p, fr, h);
} catch (e) {
  console.log("ERRO NO ROTEIRO:", e.message);
}
const trace = await p.evaluate(() => window.__gwTrace || []);
const end = await p.evaluate(() => ({ dia: __blk.GW.X.f.s.dia, coins: __blk.game.coins, o: __blk.game.o }));
writeJson(outPath, { source: "jogada automática da v10.3 (tests/v10/auto3.js) com NV.* instrumentadas", end, errors: errs.slice(0, 50), calls: trace.length, trace });
console.log(`traço: ${trace.length} chamadas; fim: dia ${end.dia}, ${end.coins} xelins -> ${outPath}`);
await browser.close();
