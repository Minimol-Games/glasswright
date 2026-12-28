// C01 · extrai as artes do janelão da loja, da bandeira da porta da rua (transom) e do estudo emoldurado (study), pintadas pelo próprio código do HTML (L0, x_, df, __ e o m das miniaturas).
//
//   Assets/_Glasswright/Art/Textures/Html/ShopWindow/*.png
//
// sun.png é o canvas que o sol projeta no chão (o M do construtor da loja): a vidraça com os painéis no lugar.
// Uso: node extract-shop-window.mjs
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright-core";
import { repoRoot, htmlPath, findBrowser } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const cut = (from, to, near = 0) => {
  const start = html.indexOf(from, near);
  const end = html.indexOf(to, start);
  if (start < 0 || end < 0) throw new Error(`trecho não encontrado no HTML: ${from}`);
  return html.slice(start, end);
};
const art = cut("var re = {\n      red:", "function v_(n, e) {");
const mini = cut("m = (y, T) => (E, P) => {", ";\n    ([", html.indexOf("ge.win = {"));
// A bandeira da porta da rua: o canvas de 260 × 110 e os sete raios (o E do bloco da porta).
const transom = cut("let E = en(260, 110)", "(ge.transomMat =").replace(/,\s*$/, "").replace(/\((P\.strokeRect)/, "$1");
const kite = cut("function GW94kite() {", "function GW94kiteGeo(");

const browser = await chromium.launch({ executablePath: findBrowser(), headless: true });
const page = await browser.newPage();
const images = await page.evaluate(([art, mini, kite, transom]) => {
  const en = (w, h) => Object.assign(document.createElement("canvas"), { width: w, height: h });
  const st = (a, b, t) => a + (b - a) * t;
  return new Function("en", "st", `${art}; ${kite}; let ${mini};
    const o = { cx: -0.75, sill: 0.85, w: 2.6, h: 3 }, u = 200, out = {};
    out["pane"] = L0(520, 600, "", true);
    const panels = [
      ["panel-amber", x_, o.cx - 0.84, 1.92, 0.62, 1.08],
      ["panel-blue", df, o.cx, 2.2, 0.72, 1.3],
      ["panel-green", __, o.cx + 0.84, 1.92, 0.62, 1.08],
    ];
    [[re.red, re.yellow], [re.teal, re.white], [re.violet, re.rose], [re.green, re.yellow], [re.blue, re.teal],
      [re.rose, re.white]].forEach((c, k) =>
      panels.push(["mini-" + (k + 1), m(c[0], c[1]), o.cx - 1 + k * 0.4, o.sill + 0.02, 0.28, 0.36]));
    const M = L0(520, 600, "#b9b1a3", false), x = M.getContext("2d");
    for (const [name, fn, px, py, w, h] of panels) {
      const T = fn(Math.round(w * 320), Math.round(h * 320));
      out[name] = T;
      x.drawImage(T, (px - w / 2 - (o.cx - o.w / 2)) * u, (o.sill + o.h - (py + h)) * u, w * u, h * u);
    }
    // GW94.solAzul: o vidro azul da rosácea entra na luz do chão.
    GW94kitePath(x, 1.3 * u, (o.sill + o.h - 2.85) * u, 2.86 * 1.5 * u); x.fillStyle = "#2f5fe8"; x.fill();
    out["sun"] = M;
    // GW94.pocaTex: a poça azul no chão.
    const pool = en(128, 128), q = pool.getContext("2d"), grad = q.createRadialGradient(64, 64, 0, 64, 64, 64);
    grad.addColorStop(0, "rgba(90,140,255,.95)"); grad.addColorStop(0.35, "rgba(60,110,240,.5)"); grad.addColorStop(1, "rgba(40,80,220,0)");
    q.fillStyle = grad; q.fillRect(0, 0, 128, 128); out["pool"] = pool;
    // GW94vitrineBuild: o miolo da rosácea (disco, aro e chumbo) e o vidro azul por cima, 0,4 m em 256 px.
    const R = 640, rosette = en(256, 256), glass = en(256, 256), r = rosette.getContext("2d"), g = glass.getContext("2d");
    r.fillStyle = "#e9c25a"; r.beginPath(); r.arc(128, 128, 0.17 * R, 0, 7); r.fill();
    r.strokeStyle = "#2a2622"; r.lineWidth = 0.022 * R; r.beginPath(); r.arc(128, 128, 0.179 * R, 0, 7); r.stroke();
    GW94kitePath(r, 128, 128, 2.86 * 1.2 * R); r.fillStyle = "#2a2622"; r.fill();
    GW94kitePath(g, 128, 128, 2.86 * R); g.fillStyle = "#3f6ee0"; g.fill();
    { ${transom}; out["transom"] = E; }
    // O estudo emoldurado da parede esquerda: o vitral azul desbotado no papel (bloco do gramofone).
    const study = en(250, 360), k = study.getContext("2d");
    k.fillStyle = "#e9e3d5"; k.fillRect(0, 0, 250, 360);
    k.filter = "grayscale(1) brightness(1.5) contrast(0.8)"; k.globalAlpha = 0.75; k.drawImage(df(210, 300), 20, 24, 210, 300);
    out["study"] = study;
    out["rosette"] = rosette; out["rosette-glass"] = glass;
    return Object.fromEntries(Object.entries(out).map(([k, c]) => [k, c.toDataURL("image/png")]));`)(en, st);
}, [art, mini, kite, transom]);
await browser.close();

const dir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "ShopWindow");
mkdirSync(dir, { recursive: true });
for (const [name, url] of Object.entries(images)) writeFileSync(resolve(dir, `${name}.png`), Buffer.from(url.split(",")[1], "base64"));
console.log(Object.keys(images).join(" "));
