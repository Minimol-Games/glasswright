// C12 · o mapa vivo (GWmv): onde estão a carroça, o trem, as gaivotas e as pessoas ao longo do ciclo de 48 s, o que fica
// livre dos alfinetes, a fumaça, as janelas que acendem à noite e as quatro reações da gaivota.
//
// Saída: Assets/_Glasswright/Tests/Golden/living-map.json
// Uso:   node extract-living-map.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { htmlPath, repoRoot } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const from = html.indexOf("var GWmv = (() => {"), to = html.indexOf("NV.mapaVida = GWmv;", from);
if (from < 0 || to < 0) throw new Error("o mapa vivo não foi achado no HTML");
const scene = { hour: 0, day: 2 };
const pins = [["casa", -0.4, -0.1], ["E01", 0.1, 0.14], ["E02", -0.18, -0.3], ["forn", 0.46, -0.2], ["E05", 0.62, 0.2]]
  .map(([id, x, z]) => ({ id, x, z, g: { visible: true } }));
const GWmv = new Function("V0", "H0", "Sf", "de", "NV", "St", "GWJUICE", "GWt", "Ch", `${html.slice(from, to)}\nreturn GWmv;`)(
  1.5, 0.92, pins, { vid: {} }, { dia: () => scene.day }, { hour: () => scene.hour }, { red: () => false }, (_, pt) => pt, () => false);

// Um canvas que só anota os círculos e os retângulos.
const canvas = () => {
  const log = { arcs: [], rects: [], style: "" };
  const gradient = { addColorStop() {} };
  const c = new Proxy({}, {
    get: (_, k) => k === "createRadialGradient" ? () => gradient : k === "arc" ? (x, y, r) => log.arcs.push([x, y, r, log.style])
      : k === "fillRect" ? (x, y, w, h) => log.rects.push([x, y, w, h, log.style]) : () => {},
    set: (_, k, v) => { if (k === "fillStyle") log.style = String(v); return true; },
  });
  return { c, log };
};
const draw = (n, hour) => { scene.hour = hour; const { c, log } = canvas(); GWmv.desenha(n, c, 750, 460); return log; };

const times = Array.from({ length: 140 }, (_, i) => i * 0.7);
const track = times.map((t) => ({
  t, cart: GWmv.pos.cart(t), train: GWmv.pos.train(t),
  gulls: [0, 1, 2].map((i) => { const g = GWmv.pos.gull(i, t, null); return [...g.p, g.pousada ? 1 : 0]; }),
  people: [0, 1, 2, 3].map((i) => GWmv.pos.pessoa(i, t)),
}));
const free = [];
for (let y = 20; y < 614; y += 37) for (let x = 15; x < 1000; x += 41) free.push([x, y, GWmv.livre(x, y) ? 1 : 0]);
const alpha = (s) => +s.match(/([\d.e-]+)\)$/)[1];
const smoke = draw({ vt: 20 }, 0).arcs.filter((a) => a[2] >= 3.5 && a[3].startsWith("rgba(98,74,44")).map(([x, y, r, s]) => [x, y, r, alpha(s)]);
const windows = draw({ vt: 90, vhT: 0 }, 2).rects.filter((r) => r[2] === 3 && r[3] === 3 && r[4].startsWith("rgba(255,206,70")).map((r) => [r[0], r[1]]);
// As reações: k = 1, 2, 3 e 0, nesta ordem, na gaivota 1.
const toys = [];
const n = { vt: 10 };
for (let round = 0; round < 4; round++) {
  draw(n, 0);
  const [x, y] = n.vgp[1];
  GWmv.brincar(n, x, y);
  const at = n.vt;
  toys.push({ at, k: n.vGull.k, feather: !!(n.vPena && n.vPena.t0 === at), path: [0.2, 0.7, 1.3, 2.5, 4.4, 6.5, 7.5].map((u) => [u, ...GWmv.pos.gull(1, at + u, n).p]) });
  n.vt += 8;
}
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "living-map.json"), JSON.stringify({ track, free, smoke, windows, toys }) + "\n");
console.log(track.length, free.length, smoke.length, windows.length, toys.map((t) => t.k + ":" + t.feather).join(" "));
