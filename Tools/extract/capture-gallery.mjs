// Galeria de referência (Fase 0, item 5): joga a demo inteira com o roteiro automático da v10.3
// (flows/auto3-v10.cjs) e tira um print a cada passo em que a tela muda.
//
// Saída FORA do repositório (são centenas de imagens): ../Ref/galeria/<lang>/NNNN-<lugar>.jpg
// e um índice index.json com o estado do jogo em cada print (dia, cômodo/tela, passo, legenda, xelins).
// Para outro destino: GW_GALLERY=<pasta>. Fim esperado do roteiro: dia 10 com 595 xelins.
//
// O roteiro usa textos em PT (botões e verbos), então a jogada completa roda em pt-BR.
// Uso: node capture-gallery.mjs            (leva ~30 min; rode em segundo plano)
import { createRequire } from "node:module";
import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";
import { pathToFileURL } from "node:url";

const require = createRequire(import.meta.url);
const flow = require("./flows/auto3-v10.cjs");

const lang = "pt-BR";
const outDir = resolve(process.env.GW_GALLERY ?? resolve(repoRoot, "..", "Ref", "galeria"), lang);
mkdirSync(outDir, { recursive: true });

const browser = await chromium.launch({
  executablePath: findBrowser(),
  headless: true,
  args: ["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist", "--autoplay-policy=no-user-gesture-required"],
});
const p = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
const errs = [];
p.on("pageerror", (e) => errs.push("PAGE " + e.message));
await p.goto(pathToFileURL(htmlPath).href);
const fr = () => p.frames().find((f) => f !== p.mainFrame());

// ---------- prints ----------
const index = [];
let n = 0, lastSig = "";
const stateNow = () => p.evaluate(() => {
  try {
    const s = __blk.state, n = s.scr, d = __blk.game;
    return {
      mode: __blk.GW.mode, scene: s.scene, room: s.room, scr: n && n.id, step: n && n.step, sub: n && n.sub,
      dia: __blk.GW.X.f.s.dia, coins: d.coins, cur: d.cur,
      caption: (document.querySelector("#caption")?.textContent || "").slice(0, 120),
      banner: document.querySelector("#banner.on") ? document.querySelector("#banner").textContent.slice(0, 120) : "",
      paper: document.documentElement.classList.contains("gwL8On"),
      day: !!document.querySelector("#gwDay.on"),
    };
  } catch { return null; }
});
async function shot(reason) {
  const st = await stateNow();
  if (!st) return;
  const sig = JSON.stringify({ ...st, coins: undefined });
  if (sig === lastSig) return;
  lastSig = sig;
  const place = (st.mode === "bench" ? "bancada" : st.scene === "S" ? st.scr : st.room) || st.mode;
  const name = `${String(++n).padStart(4, "0")}-${place}${st.step != null ? "-p" + st.step : ""}.jpg`;
  await p.screenshot({ path: resolve(outDir, name), type: "jpeg", quality: 82 });
  index.push({ file: name, reason, ...st });
}

// ---------- harness compatível com tests/t_flow.js, com print antes de cada ação ----------
const h = {
  wait: (ms) => p.waitForTimeout(ms),
  shot: async (name) => { await shot("roteiro:" + name); },
  ev: (fn, a) => p.evaluate(fn, a),
  fev: (fn, a) => fr().evaluate(fn, a),
  key: async (k) => { await shot("tecla:" + k); await p.keyboard.press(k); },
  state: () => p.evaluate(() => ({ mode: __blk.GW.mode, scene: __blk.state.scene, room: __blk.state.room, scr: __blk.state.scr && __blk.state.scr.id, hint: document.querySelector("#hint").textContent, cap: document.querySelector("#caption").textContent, label: document.querySelector("#label").textContent, de: JSON.stringify({ cur: __blk.game.cur, panels: __blk.game.panels, mail: __blk.game.mail, o: __blk.game.o, ftue: __blk.game.ftue, coins: __blk.game.coins }) })),
  errs,
  until: async (fn, ms = 60000, arg) => { const t0 = Date.now(); while (Date.now() - t0 < ms) { try { if (await p.evaluate(fn, arg)) return true; } catch {} await p.waitForTimeout(250); } console.log("TIMEOUT until", String(fn).slice(0, 120)); return false; },
  ready: () => p.evaluate(() => { const s = __blk.state; if (s.switching) return false; if (s.scene === "A") return true; const n = s.scr; return n && !n.busy && !document.querySelector("#banner.on"); }),
  act: async (verbRe, ms = 60000) => {
    const ok = await h.until((re) => { const s = __blk.state; if (s.switching || s.scene !== "S") return false; const n = s.scr; if (!n || n.busy) return false; const f = n.focus; if (!f) return false; const v = typeof f.verb == "function" ? f.verb() : f.verb; return new RegExp(re).test(v) && (!f.on || f.on()); }, ms, verbRe);
    if (ok) { await shot("acao:" + verbRe); await p.keyboard.press("Enter"); await p.waitForTimeout(300); }
    return ok;
  },
  banner: async (ms = 60000) => { const ok = await h.until(() => document.querySelector("#banner.on") && document.querySelector("#bannerBtn").style.display !== "none", ms); if (ok) { await shot("banner"); await p.keyboard.press("Enter"); await p.waitForTimeout(400); } return ok; },
  go: async (id) => { await shot("ir:" + id); await p.evaluate((id) => __blk.activate(id), id); await p.waitForTimeout(400); await h.until(() => !__blk.state.switching, 20000); await p.waitForTimeout(500); await shot("chegou:" + id); },
  ts: (v) => p.evaluate((v) => { __blk.state.ts = v; }, v),
};

const t0 = Date.now();
try {
  await flow(p, fr, h);
} catch (e) {
  console.log("ERRO NO ROTEIRO:", e.message);
}
await shot("fim");
const fim = await stateNow();
writeFileSync(resolve(outDir, "index.json"), JSON.stringify({ html: htmlPath, lang, minutes: Math.round((Date.now() - t0) / 60000), end: fim, errors: errs.slice(0, 50), shots: index }, null, 1));
console.log(`prints: ${n} em ${outDir}; fim: dia ${fim && fim.dia}, ${fim && fim.coins} xelins`);
await browser.close();
