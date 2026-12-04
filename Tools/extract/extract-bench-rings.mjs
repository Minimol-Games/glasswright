// Extrai da bancada do HTML montado os anéis do corte radial na mesa (D13), chamando os métodos REAIS de uma mesa de
// verdade (new C7): no fundo (_desenharFundo), o contorno das peças de cada anel que não é o ativo (rgba(90,70,50,,28),
// 1 px); depois das camadas (desenhar), o anel ativo preenchido e contornado em dourado (pathAneis[anelAtivo]), com o
// pulso fixo em ,5 pelo movimento reduzido. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-rings.json:
//   { source, pxr, cases: [ { name, window, cut, size, focus, quality, lit, light, open, active, rings,
//     cam: { z, tx, ty }, placedLead: [], placed: [ índices ], loose: [ [0, índice, x, y, ang, verso (0/1), alfa] na
//     ordem de desenho (z) ], felts: [] } ] }
//   active é o anel ativo (anelAtivo; rings quando todos estão completos).
// - Assets/_Glasswright/Tests/Golden/bench-rings/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-rings.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-rings.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-rings");
const SRC = "bancada · new C7, C7.desenhar: _desenharFundo (contorno dos anéis fora do ativo), pathAneis[anelAtivo] " +
  "(preenchimento e traço dourados, pulso ,5), camadas, soltas";
const PXR = 0.5;
// placedRings: anéis encaixados inteiros (até ele); halfRing: anel com as peças de índice par encaixadas. cam: centro
// (cx, cy) em px da mesa e zoom z.
const CASES = [
  { name: "v04-anel0", window: "V04", size: 60, quality: 1, lit: true, light: 1, placedRing: -1, halfRing: -1,
    cam: { z: 1, cx: 960, cy: 540 } },
  { name: "v04-anel2-perto", window: "V04", size: 60, quality: 1.5, lit: true, light: 1, placedRing: 1, halfRing: 2,
    cam: { z: 1.6, cx: 960, cy: 500 } },
  { name: "v01-anel1-apagada", window: "V01", size: 60, quality: 1, lit: false, light: 0.5, placedRing: 0,
    halfRing: 1, cam: { z: 1.2, cx: 960, cy: 540 } },
  { name: "v04-anel1-de-perto", window: "V04", size: 60, quality: 2, lit: true, light: 1, placedRing: 0,
    halfRing: -1, cam: { z: 3, cx: 960, cy: 520 } },
  { name: "v04-completo", window: "V04", size: 60, quality: 1, lit: true, light: 1, placedRing: 99, halfRing: -1,
    cam: { z: 1, cx: 960, cy: 540 } },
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
      X.R.movReduzido = true;
      const opts = { "mesa.silhueta": "visivel", "mesa.luz": c.lit ? "ligada" : "desligada", "mesa.rotacao": "ligada",
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado", "mesa.radial_foco": "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: "radial", tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const put = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null; };
      const placed = [];
      glass.forEach((p, i) => {
        if (p.anel <= c.placedRing || (p.anel === c.halfRing && i % 2 === 0)) { put(p); placed.push(i); }
      });
      // A mesa completa desenha o vitral inteiro por cima e o florescer (fora desta fatia): só os anéis interessam.
      m.completo = false;
      const z = c.cam.z;
      const cam = { z, tx: Math.round((960 - c.cam.cx * z) * 100) / 100, ty: Math.round((540 - c.cam.cy * z) * 100) / 100 };
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      const loose = m.pecas.filter((p) => !p.enc && !p.oculta);
      const ready = () => loose.every((p) => p.verso || p.cvSolta || !m._visivel(p));
      for (let n = 0; n < 400 && !ready(); n++) m.desenhar(ctx, { pxr: ${PXR} });
      if (!ready()) throw new Error("relevo das peças soltas incompleto");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placed, open: m.caixaAberta, active: m.anelAtivo(), rings: m.nAneis,
        felts: (m.feltros || []).map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => [0, glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0, 1]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "radial", size: c.size, focus: false, quality: c.quality,
      lit: c.lit, light: c.light, open: r.open, active: r.active, rings: r.rings, cam: r.cam, placedLead: [],
      placed: r.placed, loose: r.loose, felts: r.felts });
    console.log(`  ${c.name}: anel ativo ${r.active} de ${r.rings}, ${r.placed.length} encaixadas, ${r.loose.length} soltas`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-rings: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
