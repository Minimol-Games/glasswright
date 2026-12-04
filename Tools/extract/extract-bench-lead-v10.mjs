// Extrai da bancada do HTML montado o chumbo do corte de chumbo dos desenhos da v10 na mesa (D13), chamando os métodos
// REAIS de uma mesa de verdade (new C7): gw10_chumbo fecha o chumbo em volta de cada peça encaixada (gw10_traco no
// pathAlvo: O6 1,06·g, #4B4954 ,44·g e o brilho branco ,16 deslocado −,12·g com max(,6, ,14·g); g = largura_chumbo·s)
// e desenha o perfil em U da moldura na silhueta (O6 2,6·g, #4B4954 1,1·g, branco ,14 com max(,6, ,3·g)), depois da
// camada do vidro e antes do bloom. Todas as encaixadas já assentadas (o primeiro quadro marca todas como antigas, sem
// o traço crescendo). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-lead-v10.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, open, cam: { z, tx, ty }, placedLead: [],
//     placed: [ índices ], loose: [ [0, índice, x, y, ang, verso (0/1), alfa] na ordem de desenho (z) ], felts: [] } ] }
// - Assets/_Glasswright/Tests/Golden/bench-lead-v10/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-lead-v10.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-lead-v10.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-lead-v10");
const SRC = "bancada · new C7 (corte de chumbo, desenho v10), C7.desenhar: camadas, gw10_chumbo (chumbo das " +
  "encaixadas e perfil em U da moldura), soltas";
const PXR = 0.5;
// placed: "metade" (índices pares), "nenhuma" ou "quase" (todas menos uma a cada 7). cam: centro (cx, cy) em px da mesa
// e zoom z.
const CASES = [
  { name: "v01-metade", window: "V01", quality: 1, lit: true, light: 1, placed: "metade",
    cam: { z: 1, cx: 960, cy: 540 } },
  { name: "v05-vazia-apagada", window: "V05", quality: 1, lit: false, light: 0.5, placed: "nenhuma",
    cam: { z: 1.2, cx: 960, cy: 540 } },
  { name: "v02-quase-perto", window: "V02", quality: 2, lit: true, light: 1, placed: "quase",
    cam: { z: 2.4, cx: 900, cy: 420 } },
  { name: "v09-metade-perto-apagada", window: "V09", quality: 1.5, lit: false, light: 0.5, placed: "metade",
    cam: { z: 1.8, cx: 1000, cy: 600 } },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e J nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const patch = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get J(){return J},gw10_ativo:(m)=>gw10_ativo(m),f,L,R,U,");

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
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: "chumbo", tamanho: 48, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      if (!X.gw10_ativo(m)) throw new Error("não é um desenho da v10 no corte de chumbo: " + c.window);
      // O assentar (settle) é do encaixe (D04): a peça já está assentada.
      const put = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null;
        p.settle = null; };
      const placed = [];
      glass.forEach((p, i) => {
        if (p.fixa || (c.placed === "metade" && i % 2 === 0) || (c.placed === "quase" && i % 7 !== 3)) {
          put(p); placed.push(i);
        }
      });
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
      return { png: await (${toPng})(cv), cam, placed, open: m.caixaAberta, size: glass.length,
        felts: (m.feltros || []).map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => [0, glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0, 1]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "chumbo", size: 48, quality: c.quality,
      lit: c.lit, light: c.light, open: r.open, cam: r.cam, placedLead: [],
      placed: r.placed, loose: r.loose, felts: r.felts });
    console.log(`  ${c.name}: ${r.size} peças, ${r.placed.length} encaixadas, ${r.loose.length} soltas`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-lead-v10: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
