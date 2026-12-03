// Extrai da bancada do HTML montado a sombra, o relevo, a luz colorida, o brilho especular e o bloom das peças de
// vidro (D13), chamando as funções REAIS. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/piece-effects.json:
//   { source, quality, sheet: { width, gap },
//     cases: { "<vitral>-<corte>-<tamanho>": { scale, k, pieces: [ { W, H, a } ],
//       effects: { "<efeito>": { width, height, sprites: [ { w, h, margin, slot } ] } } } },
//     specular: [ { input, drawn, alpha, op, sprite: [w, h], gradient: [x0, y0, x1, y1] } ],
//     bloom: { case, size: [w, h], alphas: [ { luz, glass, pulse, alpha } ] } }
//   efeitos: lift = ct (sombra da peça erguida), loose = gwSombraC (sombra da peça solta), thickness = gwSilueta
//   (espessura da peça solta), glow = lt (luz colorida da peça erguida), relief = Hc (relevo da peça solta, com
//   a = W / (bb.w · s), como a mesa chama). Cada sprite: o tamanho do canvas, a margem (margem) e o lugar na folha.
// - Assets/_Glasswright/Tests/Golden/piece-effects/<caso>-<efeito>.png: a folha com o canvas de cada peça no seu
//   slot, em px inteiros. As peças são as de piece-sprites (it + a6), acesas.
// - Assets/_Glasswright/Tests/Golden/piece-effects/<caso>-bloom.png: o bloom da mesa (ftq_bloom) sobre os sprites
//   acesos de todas as peças no lugar (o mesmo canvas de piece-sprites/<caso>-aceso.png).
//
// O brilho (gwBrilho) depende da câmera e do ângulo: sai como números (alfa, tamanho do sprite e as pontas do
// gradiente no sprite) para entradas fixas, com um contexto que só anota.
//
// Uso: node extract-piece-effects.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-effects.json");
const pngDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-effects");
const SRC = "bancada · ct, lt, Hc, gwSombraC, gwSilueta, gwBrilho e ftq_bloom sobre a6(vitral, peça, s, q, corte)";
const QUALITY = 0.6;
const SHEET_WIDTH = 1024;
const GAP = 2;
const CASES = [["V04", "classico", 108], ["V08", "estrutura", 0]];
const BLOOM_CASE = "V04-classico-108";

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,",
  "__gwX={it,a6,ct,lt,Hc,gwSombraC,gwSilueta,gwBrilho,ftq_bloom,f,L,R,U,");

const toPng = `async (c) => c.toDataURL("image/png").split(",")[1]`;

// Entradas do brilho: câmera (z, tx, ty), centro da peça na mesa (d, m), ângulo hh, caixa local (V, v, S, z),
// alfa b, erguida (s) e inclinação (tilt). A peça é a de índice `piece` do caso BLOOM_CASE.
const SPECULAR = [
  { cam: [1, 0, 0], d: 420, m: 372, hh: 0, b: 1, s: false, tilt: 0, piece: 10 },
  { cam: [1, 0, 0], d: 470, m: 400, hh: 0, b: 1, s: false, tilt: 0, piece: 10 },
  { cam: [1.6, -220, 35], d: 640, m: 380, hh: 0.4, b: 1, s: false, tilt: 0, piece: 20 },
  { cam: [0.7, 180, -40], d: 520, m: 470, hh: -1.1, b: 0.45, s: false, tilt: 0, piece: 30 },
  { cam: [1.2, 90, 15], d: 700, m: 530, hh: 2.3, b: 1, s: true, tilt: 0.02, piece: 40 },
  { cam: [1, 0, 0], d: 430, m: 380, hh: 0.1, b: 1, s: true, tilt: -0.05, piece: 50 },
  { cam: [1, 0, 0], d: 860, m: 400, hh: 0, b: 1, s: false, tilt: 0, piece: 10 }, // longe da faixa: não desenha
];
const BLOOM = [
  { luz: 0, glass: "catedral", pulse: null },
  { luz: 1, glass: "catedral", pulse: null },
  { luz: 0.5, glass: "opalescente", pulse: null },
  { luz: 1, glass: "joia", pulse: null },
  { luz: 1, glass: "joia", pulse: 0.3 },
  { luz: 0.2, glass: "martelado", pulse: 0.05 },
  { luz: 1, glass: "pintado", pulse: 1.2 },
];

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(pngDir, { recursive: true });
  const cases = {};
  for (const [id, cut, size] of CASES) {
    const name = `${id}-${cut}-${size}`;
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, w = X.Z2[${JSON.stringify(id)}], q = ${QUALITY};
      const s = Math.min(760 / w.W, 760 / w.H);
      const pieces = X.it(w, ${JSON.stringify(cut)}, ${size}, "real").pecas.filter((p) => p.tipo !== "chumbo");
      const sprites = pieces.map((p) => X.a6(w, p, s, q, ${JSON.stringify(cut)}));
      const k = sprites[0].k;
      (window.__gwFx ||= {})[${JSON.stringify(name)}] = { w, pieces, sprites, k, s };
      const a = pieces.map((p, i) => sprites[i].W / (p.bb.w * s));
      const make = {
        lift: (i) => X.ct(sprites[i].lit, q),
        loose: (i) => X.gwSombraC(sprites[i].lit, q),
        thickness: (i) => X.gwSilueta(sprites[i].lit),
        glow: (i) => X.lt(sprites[i].lit, q),
        relief: (i) => X.Hc(sprites[i].lit, a[i]),
      };
      const effects = {}, pngs = {};
      for (const [fx, f] of Object.entries(make)) {
        const canvases = pieces.map((_, i) => f(i));
        let x = 0, y = 0, rowH = 0, width = 0;
        const slots = canvases.map((c) => {
          if (x > 0 && x + c.width > ${SHEET_WIDTH}) { y += rowH + ${GAP}; x = 0; rowH = 0; }
          const slot = [x, y];
          x += c.width + ${GAP}; rowH = Math.max(rowH, c.height); width = Math.max(width, x - ${GAP});
          return slot;
        });
        const height = y + rowH;
        const sheet = document.createElement("canvas");
        sheet.width = width; sheet.height = height;
        const ctx = sheet.getContext("2d");
        canvases.forEach((c, i) => ctx.drawImage(c, slots[i][0], slots[i][1]));
        pngs[fx] = await (${toPng})(sheet);
        effects[fx] = { width, height,
          sprites: canvases.map((c, i) => ({ w: c.width, h: c.height, margin: c.margem ?? 0, slot: slots[i] })) };
      }
      return { scale: s, k, pngs, effects, pieces: pieces.map((p, i) => ({ W: sprites[i].W, H: sprites[i].H, a: a[i] })) };
    })()`);
    for (const [fx, b64] of Object.entries(r.pngs)) writeFileSync(resolve(pngDir, `${name}-${fx}.png`), Buffer.from(b64, "base64"));
    delete r.pngs;
    cases[name] = r;
    console.log(`  ${name}: ${r.pieces.length} peças, ` +
      Object.entries(r.effects).map(([fx, e]) => `${fx} ${e.width}×${e.height}`).join(", "));
  }

  // Brilho especular: um contexto que só anota; as pontas do gradiente saem do createLinearGradient do sprite.
  const specular = await bench.evaluate(`(() => {
    const X = window.__gwX, { pieces, sprites, s } = window.__gwFx[${JSON.stringify(BLOOM_CASE)}];
    const proto = CanvasRenderingContext2D.prototype, orig = proto.createLinearGradient;
    let grad = null;
    proto.createLinearGradient = function (...args) { grad = args; return orig.apply(this, args); };
    try {
      return ${JSON.stringify(SPECULAR)}.map((e) => {
        const p = pieces[e.piece], sp = sprites[e.piece];
        const S = p.bb.w * s, z = p.bb.h * s, V = -S / 2, v = -z / 2;
        const log = { drawn: false, alpha: null, op: null };
        const a = { save() {}, restore() {}, set globalAlpha(x) { log.alpha = x; }, get globalAlpha() { return log.alpha; },
          set globalCompositeOperation(x) { log.op = x; }, get globalCompositeOperation() { return log.op; },
          drawImage() { log.drawn = true; } };
        const me = { cam: { z: e.cam[0], tx: e.cam[1], ty: e.cam[2] } }, o = { tilt: e.tilt };
        grad = null;
        X.gwBrilho(me, a, o, { lit: sp.lit }, V, v, S, z, e.b, e.s, e.d, e.m, e.hh);
        return { input: { ...e, V, v, S, z, W: sp.W, H: sp.H }, drawn: log.drawn, alpha: log.drawn ? log.alpha : null,
          op: log.drawn ? log.op : null, sprite: o.cvBr ? [o.cvBr.width, o.cvBr.height] : null, gradient: grad };
      });
    } finally { proto.createLinearGradient = orig; }
  })()`);
  console.log(`  brilho: ${specular.filter((x) => x.drawn).length}/${specular.length} desenhados`);

  // Bloom: a mesa só precisa do que o ftq_bloom lê. O drawImage final usa J (a mesa), que aqui não existe: o alfa
  // já foi posto antes dele.
  const bloom = await bench.evaluate(`(async () => {
    const X = window.__gwX, { w, pieces, sprites, k } = window.__gwFx[${JSON.stringify(BLOOM_CASE)}];
    const c = document.createElement("canvas");
    c.width = Math.ceil(w.W * k); c.height = Math.ceil(w.H * k);
    const x = c.getContext("2d");
    pieces.forEach((p, i) => x.drawImage(sprites[i].lit, p.bb.x * k, p.bb.y * k));
    const run = (luz, glass, pulse) => {
      const log = { alpha: null };
      const a = { save() {}, restore() {}, set globalAlpha(v) { log.alpha = v; }, get globalAlpha() { return log.alpha; },
        globalCompositeOperation: "", drawImage() {} };
      const mesa = { _naCamada: { size: 3 }, luzMesa: luz, v: { vidro_principal: glass },
        _ftqPulso: pulse == null ? null : X.R.tempo - pulse };
      X.ftq_bloom(mesa, a, { vidro: c, q: ${QUALITY}, pad: 0 }, c.width, c.height, true);
      return { mesa, alpha: log.alpha };
    };
    const first = run(1, "catedral", null);
    const png = await (${toPng})(first.mesa._ftqBloom);
    return { size: [first.mesa._ftqBloom.width, first.mesa._ftqBloom.height], png,
      alphas: ${JSON.stringify(BLOOM)}.map((b) => ({ ...b, alpha: run(b.luz, b.glass, b.pulse).alpha })) };
  })()`);
  writeFileSync(resolve(pngDir, `${BLOOM_CASE}-bloom.png`), Buffer.from(bloom.png, "base64"));
  delete bloom.png;
  console.log(`  bloom: ${bloom.size.join("×")}`);

  writeJson(out, { source: SRC, quality: QUALITY, sheet: { width: SHEET_WIDTH, gap: GAP }, cases, specular,
    bloom: { case: BLOOM_CASE, ...bloom } }, ["pieces", "sprites", "specular", "alphas"]);
} finally {
  await browser.close();
}
