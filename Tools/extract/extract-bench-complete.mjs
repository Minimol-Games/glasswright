// Extrai da bancada do HTML montado a mesa completa (D13), chamando os métodos REAIS de uma mesa de verdade (new C7):
// com todas as peças encaixadas (completo), o desenhar põe por cima das camadas o vitral inteiro (j1 na escala da
// mesa) com o alfa K2(tCompleto / ,6) (1 no movimento reduzido) e, com a mesa acesa, o florescer (_florescer: o vitral
// a ,22, desfocado 7 px e saturado 1,4) em screen com o alfa min(,42, ,42·acesa), acesa = tCompleto / ,6. Nunca editar
// a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-complete.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, reduced, complete (tCompleto), glow
//     (acesa), open, cam: { z, tx, ty }, placedLead: [], placed: [ índices ], loose: [], felts: [] } ] }
// - Assets/_Glasswright/Tests/Golden/bench-complete/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D.
//
// Uso: node extract-bench-complete.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-complete.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-complete");
const SRC = "bancada · new C7, C7.desenhar com completo: o vitral inteiro (j1) com K2(tCompleto / ,6) e o florescer " +
  "(_florescer) em screen com min(,42, ,42·acesa), camadas";
const PXR = 0.5;
// complete: tCompleto em segundos; reduced: movimento reduzido (o vitral aparece inteiro de uma vez). cam: centro
// (cx, cy) em px da mesa e zoom z.
const CASES = [
  { name: "v04-acendendo", window: "V04", cut: "classico", size: 48, quality: 1, lit: true, light: 1, reduced: true,
    complete: 0.3, cam: { z: 1, cx: 960, cy: 540 } },
  { name: "v04-aceso-perto", window: "V04", cut: "classico", size: 48, quality: 1.5, lit: true, light: 1,
    reduced: true, complete: 1, cam: { z: 1.5, cx: 960, cy: 470 } },
  { name: "v01-surgindo", window: "V01", cut: "classico", size: 48, quality: 1, lit: true, light: 1, reduced: false,
    complete: 0.2, cam: { z: 1, cx: 960, cy: 540 } },
  { name: "v04-surgindo-apagada", window: "V04", cut: "classico", size: 48, quality: 1, lit: false, light: 0.5,
    reduced: false, complete: 0.45, cam: { z: 1.2, cx: 960, cy: 540 } },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e J nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const patch = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get J(){return J},f,L,R,U,");

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: patch });
try {
  mkdirSync(goldenDir, { recursive: true });
  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, c = ${JSON.stringify(c)};
      X.R.movReduzido = c.reduced;
      const opts = { "mesa.silhueta": "visivel", "mesa.luz": c.lit ? "ligada" : "desligada", "mesa.rotacao": "ligada",
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      for (const p of m.pecas) { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null; }
      // HTML: o passo da mesa com completo: tCompleto += dt, acesa = o2(tCompleto / ,6).
      // A caixa de onde as peças saem no começo (caixaSaida) é animação da abertura, fora desta fatia.
      m.caixaSaida = null;
      m.completo = true;
      m.tCompleto = c.complete;
      m.acesa = Math.min(1, Math.max(0, c.complete / .6));
      const z = c.cam.z;
      const cam = { z, tx: Math.round((960 - c.cam.cx * z) * 100) / 100, ty: Math.round((540 - c.cam.cy * z) * 100) / 100 };
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      m.desenhar(ctx, { pxr: ${PXR} });
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      return { png: await (${toPng})(cv), cam, glow: m.acesa, open: m.caixaAberta,
        placed: glass.map((p, i) => i) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, reduced: c.reduced, complete: c.complete, glow: r.glow, open: r.open, cam: r.cam,
      placedLead: [], placed: r.placed, loose: [], felts: [] });
    console.log(`  ${c.name}: tCompleto ${c.complete}, acesa ${r.glow}, ${r.placed.length} encaixadas`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-complete: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
