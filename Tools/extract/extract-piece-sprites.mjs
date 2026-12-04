// Extrai da bancada do HTML montado os sprites das peças de vidro (D13), chamando as funções REAIS.
// Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/piece-sprites.json:
//   { source, quality, cases: { "<vitral>-<corte>-<tamanho>": { scale, k, pieces: [ { polys, bb, W, H, edges } ] } } }
//   as peças de vidro da mesa (it), na ordem; polys em px do desenho; bb = a caixa com folga de 4 px lógicos
//   (a6); W, H = o tamanho do sprite; edges = número de arestas externas (gw10_bordas), só no corte de chumbo v10.
// - Assets/_Glasswright/Tests/Golden/piece-sprites/<caso>-<aceso|apagado>.png: os sprites de todas as peças de
//   vidro do caso desenhados no lugar (drawImage em bb.x·k, bb.y·k), do tamanho da arte do vitral; é o que a mesa
//   mostra com as peças encaixadas.
// - Assets/_Glasswright/Tests/Golden/piece-backs/<caso>-<aceso|apagado>.png: o verso de cada peça (f9 do sprite)
//   desenhado no lugar, do mesmo jeito. O grão do verso (qn) usa Math.random no HTML; aqui ele sai do C2 com a
//   semente NOISE_SEED, a mesma que o porte usa, para a comparação ser pixel a pixel.
// - piece-sprites.json também guarda noise: o tamanho do grão (qn) com essa semente, a soma do cinza de todos os
//   pixels, quantos têm alfa e os 8 primeiros [cinza, alfa], como sorteados; e blur, o raio do desfoque do verso
//   de cada peça.
//
// Uso: node extract-piece-sprites.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-sprites.json");
const pngDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-sprites");
const backDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "piece-backs");
// Semente do grão do verso (qn), no lugar do Math.random do HTML. Igual a PieceBackNoise.Seed no porte.
const NOISE_SEED = 1907;
const SRC = "bancada · it(vitral, corte, tamanho, \"real\") e a6(vitral, peça, s, q, corte), s = min(760/W, 760/H)";
// Qualidade fora de 1 para pegar onde o HTML mistura px lógicos e px do sprite (2,6·q, max(1, q)…).
const QUALITY = 0.6;
// Clássico (borda de corte), chumbo num desenho v10 (gw10_a6) e estrutura (borda de chumbo).
const CASES = [["V04", "classico", 108], ["V02", "chumbo", 0], ["V08", "estrutura", 0]];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => {
  html = replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={it,a6,gw10_bordas,f9,qn,C2,f,L,R,U,");
  // O grão do verso sai de window.__gwQnRandom quando houver (sorteio na mesma ordem do Math.random).
  html = replaceOnce(html, "function qn(){if(u9)return u9;",
    "function qn(){if(u9)return u9;let __gwRnd=window.__gwQnRandom||Math.random;window.__gwQnSeeded=!!window.__gwQnRandom;window.__gwQnRaw=[];");
  html = replaceOnce(html, "let s=200+Math.floor(Math.random()*55);", "let s=200+Math.floor(__gwRnd()*55);");
  // Guarda os valores sorteados: o getImageData devolve o cinza do alfa 60 com perda (pré-multiplicação).
  return replaceOnce(html, "t.data[r*4+3]=Math.random()<.5?60:0}",
    "t.data[r*4+3]=__gwRnd()<.5?60:0,window.__gwQnRaw.push([s,t.data[r*4+3]])}");
};

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(pngDir, { recursive: true });
  mkdirSync(backDir, { recursive: true });
  // Primeiro a frente de todos os casos, antes de qualquer filtro ou grão: depois deles o Chrome passa a desenhar
  // os canvases por outro caminho, que reamostra o drawImage um pouco diferente. Os sprites ficam guardados para o
  // verso (window.__gwSprites).
  const cases = {};
  for (const [id, cut, size] of CASES) {
    const name = `${id}-${cut}-${size}`;
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, w = X.Z2[${JSON.stringify(id)}], cut = ${JSON.stringify(cut)}, q = ${QUALITY};
      const s = Math.min(760 / w.W, 760 / w.H);
      const pieces = X.it(w, cut, ${size}, "real").pecas.filter((p) => p.tipo !== "chumbo");
      const v10 = !!(w.v10 && cut === "chumbo");
      const sprites = pieces.map((p) => X.a6(w, p, s, q, cut));
      const k = sprites[0].k;
      (window.__gwSprites ||= {})[${JSON.stringify(name)}] = { w, pieces, sprites, k };
      const pngs = {};
      for (const lit of [true, false]) {
        const c = document.createElement("canvas");
        c.width = Math.ceil(w.W * k); c.height = Math.ceil(w.H * k);
        const x = c.getContext("2d");
        pieces.forEach((p, i) => x.drawImage(lit ? sprites[i].lit : sprites[i].unlit, p.bb.x * k, p.bb.y * k));
        pngs[lit ? "aceso" : "apagado"] = await (${toPng})(c);
      }
      return {
        scale: s, k, pngs,
        pieces: pieces.map((p, i) => {
          const o = { polys: p.polys.map((poly) => poly.flat()), bb: [p.bb.x, p.bb.y, p.bb.w, p.bb.h],
            W: sprites[i].W, H: sprites[i].H, blur: Math.max(1, Math.round(sprites[i].W / 140)) };
          if (v10) o.edges = X.gw10_bordas(w, p).length;
          return o;
        }),
      };
    })()`);
    for (const [lit, b64] of Object.entries(r.pngs)) writeFileSync(resolve(pngDir, `${name}-${lit}.png`), Buffer.from(b64, "base64"));
    delete r.pngs;
    cases[name] = r;
    console.log(`  ${name}: ${r.pieces.length} peças, k ${r.k.toFixed(4)}, maior sprite ${Math.max(...r.pieces.map((p) => p.W))} px`);
  }

  // O grão é gerado uma vez e guardado (u9); tem de nascer da semente, antes de qualquer verso.
  const noise = await bench.evaluate(`(() => {
    const X = window.__gwX;
    window.__gwQnRandom = X.C2(${NOISE_SEED});
    const c = X.qn();
    if (!window.__gwQnSeeded) throw new Error("o grão do verso já existia antes da semente");
    const raw = window.__gwQnRaw;
    let graySum = 0, opaque = 0;
    for (const [g, a] of raw) { graySum += g; if (a) opaque++; }
    return { size: c.width, graySum, opaque, first: raw.slice(0, 8) };
  })()`);

  // O verso de cada peça (f9 do sprite), no lugar.
  for (const name of Object.keys(cases)) {
    const backs = await bench.evaluate(`(async () => {
      const X = window.__gwX, { w, pieces, sprites, k } = window.__gwSprites[${JSON.stringify(name)}];
      const out = {};
      for (const lit of [true, false]) {
        const c = document.createElement("canvas");
        c.width = Math.ceil(w.W * k); c.height = Math.ceil(w.H * k);
        const x = c.getContext("2d");
        pieces.forEach((p, i) => x.drawImage(X.f9(lit ? sprites[i].lit : sprites[i].unlit), p.bb.x * k, p.bb.y * k));
        out[lit ? "aceso" : "apagado"] = await (${toPng})(c);
      }
      return out;
    })()`);
    for (const [lit, b64] of Object.entries(backs)) writeFileSync(resolve(backDir, `${name}-${lit}.png`), Buffer.from(b64, "base64"));
  }
  writeJson(out, { source: SRC, quality: QUALITY, noiseSeed: NOISE_SEED, noise, cases }, ["pieces", "first"]);
} finally {
  await browser.close();
}
