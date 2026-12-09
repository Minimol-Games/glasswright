// Extrai da bancada do HTML montado o desenho da sujeira das peças soltas (D03), chamando os métodos REAIS de uma mesa
// de verdade (new C7 com sujas): as texturas de cada tipo de sujeira (Lc, procedurais com a semente
// 77 + 13 · índice do tipo) e o quadro da mesa (desenhar) com peças sujas paradas, cada uma com o overlay do e0
// (desenharOverlay: a apagada sob a sujeira com a mesa acesa, a textura do tipo, o úmido e o brilho da célula limpa)
// e o brilho da peça recém-limpa (limpaBrilho). As sujas são esfregadas com o e0.esfregar real, e o roteiro vai no
// golden para o porte repetir. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Art/Textures/Html/Bench/Dirt_<Tipo>.png: a textura de cada tipo (Lc, 192 × 192).
// - Assets/_Glasswright/Tests/Golden/bench-dirt-frames.json:
//   { source, pxr, cases: [ { name, window, cut, size, seed, dirty, kind, quality, lit, light, cam: { z, tx, ty },
//     loose: [ [índice, x, y, ang, verso (0/1)] na ordem de desenho (z) ],
//     placed?: [índices das limpas encaixadas], crop?: [x, y, w, h] (a área comparada),
//     dirt: [ { index, ops: [ [op, ...args] ], glow, placed?, x?, y? (o alvo, encaixada) } ] } ] }
//   índices em it(vitral, corte, tamanho), só vidro (o corte clássico não tem tiras). ops repete o roteiro do e0
//   (esfregar, atualizar, limparTudo) sobre a máscara inicial da peça; glow é o limpaBrilho.
// - Assets/_Glasswright/Tests/Golden/bench-dirt-frames/<caso>.png: o quadro inteiro (pxr 0,5, 960 × 540), sem a mesa
//   3D, com movimento reduzido.
//
// Uso: node extract-bench-dirt-frames.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const texDir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Bench");
const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-dirt-frames.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-dirt-frames");
const SRC = "bancada · Lc (texturas da sujeira), new C7 (sujas, sujeiraTipo), e0.esfregar/atualizar/limparTudo, " +
  "C7.desenhar: _desenharPeca das soltas com o desenharOverlay do e0 e o limpaBrilho";
const PXR = 0.5;
const KINDS = { poeira: "Dust", fuligem: "Soot", musgo: "Moss", sal: "Salt", cera: "Wax" };
// Roteiro de cada suja, pela ordem das sujas: [op, ...args]; glow é o limpaBrilho.
const SCRIPTS = [
  { ops: [["esfregar", .35, .4, .2, .2, 9, 4], ["esfregar", .45, .45, .2, .2, 9, 4]], glow: 0 },
  { ops: [], glow: 0 },
  { ops: [["esfregar", .5, .5, .3, .25], ["atualizar", .25]], glow: 0 },
  { ops: [["limparTudo"]], glow: .6 },
  { ops: [["esfregar", .6, .3, .25, .25, -6, 8], ["esfregar", .62, .4, .25, .25, -6, 8], ["atualizar", .6]], glow: 0 },
  { ops: [], glow: 0 },
];
// Nas encaixadas, a recém-limpa foi esfregada antes (fica ativa, fora da camada, como no jogo: sem esfregar, o
// limparTudo não a ativa e o desenhar a põe na camada do vidro com o brilho congelado nela).
const PLACED_SCRIPTS = SCRIPTS.map((sc, k) => (k === 3 ? { ops: [["esfregar", .5, .5, .3, .3], ["limparTudo"]], glow: .6 } : sc));
const CASES = [
  { name: "v04-fuligem-perto", window: "V04", size: 48, seed: 7, dirty: 6, kind: "fuligem", quality: 2, lit: true,
    light: 1, z: 2 },
  { name: "v04-fuligem-apagada", window: "V04", size: 48, seed: 7, dirty: 6, kind: "fuligem", quality: 2, lit: false,
    light: 1, z: 2 },
  { name: "v01-cera", window: "V01", size: 48, seed: 123, dirty: 6, kind: "cera", quality: 1, lit: true, light: 1,
    z: 1.5 },
  { name: "v06-sal-musgo-poeira", window: "V06", size: 48, seed: 99, dirty: 6, kind: "sal", quality: 1, lit: true,
    light: .5, z: 1.5, kinds: ["sal", "musgo", "poeira", "sal", "musgo", "poeira"] },
  // Encaixadas ainda sujas: as cinco primeiras sujas no alvo, com 14 peças limpas encaixadas em volta (camada do
  // vidro e fio de luz); o desenhar as tira das camadas e as desenha uma a uma.
  { name: "v04-encaixadas", window: "V04", size: 48, seed: 7, dirty: 6, kind: "fuligem", quality: 2, lit: true,
    light: 1, z: 1, placedDirty: 5, placedClean: 14, crop: [280, 70, 400, 400], scripts: PLACED_SCRIPTS },
  { name: "v04-encaixadas-apagada", window: "V04", size: 48, seed: 7, dirty: 6, kind: "fuligem", quality: 2,
    lit: false, light: 1, z: 1, placedDirty: 5, placedClean: 14, crop: [280, 70, 400, 400], scripts: PLACED_SCRIPTS },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={get C7(){return C7},get J(){return J},get Lc(){return Lc},get e0(){return e0},get h9(){return h9}," +
  "get Q1(){return Q1},f,L,R,U,");

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(texDir, { recursive: true });
  mkdirSync(goldenDir, { recursive: true });
  for (const [kind, name] of Object.entries(KINDS)) {
    const b64 = await bench.evaluate(`(async () => (${toPng})(window.__gwX.Lc(${JSON.stringify(kind)})))()`);
    writeFileSync(resolve(texDir, `Dirt_${name}.png`), Buffer.from(b64, "base64"));
  }
  console.log(`  texturas: ${Object.values(KINDS).map((k) => "Dirt_" + k).join(", ")}`);

  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, J = X.J, c = ${JSON.stringify(c)}, S = c.scripts || ${JSON.stringify(SCRIPTS)};
      X.R.movReduzido = true;
      const opts = { "mesa.silhueta": "visivel", "mesa.luz": c.lit ? "ligada" : "desligada", "mesa.rotacao": "ligada",
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado" };
      const tableSeed = (c.seed ^ 1540483477) >>> 0;
      const m = new X.C7({ v: X.Z2[c.window], corte: "classico", tamanho: c.size, escala: "real", semente: c.seed,
        sementeMesa: tableSeed, parcial: 0, sujas: c.dirty, sujeiraTipo: c.kind, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      const dirty = glass.filter((p) => p.suja);
      // Outros tipos por peça: a máscara nova com o mesmo dentro e a mesma semente (Q1(id) ^ semente).
      if (c.kinds) dirty.forEach((p, k) => { p.suja = new X.e0(X.h9(p), X.Q1(p.id) ^ c.seed, false, c.kinds[k]); });
      // As sujas em duas fileiras no meio do tabuleiro (arte acesa), a última fora dele (mistura).
      const cx = J.x + J.w / 2, cy = J.y + J.h / 2;
      const place = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.rot = 0; p.ang = 0; p.verso = false; };
      const placedClean = glass.filter((p) => !p.suja).slice(0, c.placedClean || 0);
      placedClean.forEach(place);
      dirty.forEach((p, k) => {
        if (k < (c.placedDirty || 0)) { place(p); return; }
        const col = k % 3, row = Math.floor(k / 3);
        p.x = cx + (col - 1) * 150 + (k === dirty.length - 1 ? J.w * 0.55 : 0);
        p.y = cy + (row - .5) * 150;
        p.z = ++m.zmax;
      });
      const out = [];
      dirty.forEach((p, k) => {
        const sc = S[k % S.length];
        for (const [op, ...a] of sc.ops) {
          if (op === "esfregar") p.suja.esfregar(...a);
          else if (op === "atualizar") p.suja.atualizar(a[0]);
          else if (op === "limparTudo") p.suja.limparTudo();
        }
        if (sc.glow) p.limpaBrilho = sc.glow;
        out.push({ index: glass.indexOf(p), ops: sc.ops, glow: sc.glow, kind: p.suja.tipo,
          ...(p.enc ? { placed: true, x: p.tx, y: p.ty } : {}) });
      });
      const cam = { z: c.z, tx: Math.round((960 - cx * c.z) * 100) / 100, ty: Math.round((540 - cy * c.z) * 100) / 100 };
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      const loose = glass.filter((p) => !p.enc);
      const ready = () => loose.every((p) => p.verso || p.cvSolta || !m._visivel(p));
      for (let n = 0; n < 400 && !ready(); n++) m.desenhar(ctx, { pxr: ${PXR} });
      if (!ready()) throw new Error("relevo das peças soltas incompleto");
      // O desenhar não mexe na sujeira nem no limpaBrilho (só o laço da interface): o quadro sai com o estado acima.
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, dirt: out, placed: placedClean.map((p) => glass.indexOf(p)),
        loose: order.map((p) => [glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "classico", size: c.size, seed: c.seed, dirty: c.dirty,
      kind: c.kind, quality: c.quality, lit: c.lit, light: c.light, cam: r.cam, loose: r.loose,
      ...(c.crop ? { placed: r.placed, crop: c.crop } : {}), dirt: r.dirt });
    console.log(`  ${c.name}: ${r.loose.length} soltas, ${r.dirt.length} sujas ` +
      `(${r.dirt.map((d) => d.kind).join(", ")}; viradas: ${r.loose.filter((l) => l[4] && r.dirt.some((d) => d.index === l[0])).length})`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "placed", "crop"]);
  console.log(`bench-dirt-frames: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
