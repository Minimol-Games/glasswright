// Extrai da bancada do HTML montado o fundo da mesa (D13), chamando os métodos REAIS da mesa (C7) sobre uma mesa
// mínima: a madeira do tampo (ir), o tabuleiro (_desenharTabuleiro) e o fundo inteiro da mesa (_desenharFundo:
// madeira que acompanha a câmera, luz do tampo gwTampoLuz e tabuleiro). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Art/Textures/Html/Bench/Table_Wood.png: a madeira do tampo (ir, 1024 × 768; a demo não
//   traz a textura-madeira, então é a madeira procedural com semente 31).
// - Assets/_Glasswright/Art/Textures/Html/Bench/Board_<Lit|LitDim|Unlit>.png: o tabuleiro sem a silhueta do vitral
//   (mesa.silhueta escondido), com a sombra e a margem de 150 px, em q = 2 (2200 × 2200): mesa de luz acesa com a luz
//   cheia (luzMesa 1), acesa com a luz no começo (luzMesa 0) e apagada.
// - Assets/_Glasswright/Tests/Golden/bench-table.json: { source, pxr, quality, cases: [ { name, lit, contrast?, cam } ] }
// - Assets/_Glasswright/Tests/Golden/bench-table/<caso>.png: o fundo da mesa (_desenharFundo) com pxr 0,5
//   (960 × 540) para cada câmera, para comparar o render da Unity.
//
// Uso: node extract-bench-table.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const texDir = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Bench");
const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-table.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-table");
const SRC = "bancada · ir (madeira), C7._desenharTabuleiro (silhueta escondida), C7._desenharFundo, gwTampoLuz";
const BOARD_Q = 2;
const PXR = 0.5;
const BOARDS = [["Lit", true, 1], ["LitDim", true, 0], ["Unlit", false, 1]];
const CASES = [
  { name: "inicio", lit: true, cam: { z: 1, tx: 0, ty: 0 } },
  { name: "casa", lit: true, cam: { z: 0.78, tx: 211.2, ty: 118.8 } },
  { name: "perto", lit: true, cam: { z: 2.1, tx: -1350.5, ty: -610.25 } },
  { name: "longe-apagada", lit: false, cam: { z: 0.6, tx: 440, ty: 300.5 } },
  { name: "alto-contraste", lit: true, contrast: true, cam: { z: 0.78, tx: 211.2, ty: 118.8 } },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 nasce depois do __gwX (inicialização preguiçosa): exposto por getter, como no extract-bench-camera.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},ir,f,L,R,U,");

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

// Uma mesa mínima: sem feltros, sem referência na mesa, corte clássico, silhueta escondida e contraste desligado, salvo se pedido.
const table = `(q, luz, alto) => {
  const m = Object.create(window.__gwX.C7.prototype);
  m.q = q; m.luzMesa = luz; m.feltros = []; m.refModo = null; m.corte = "classico"; m.v = {};
  m.silPath = new Path2D();
  m.o = { opcao: (k) => k === "mesa.silhueta" ? "escondido" : k === "acesso.contraste_ui" ? (alto ? "ligado" : "desligado") : null };
  return m;
}`;

const write = (path, b64) => writeFileSync(path, Buffer.from(b64, "base64"));

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(texDir, { recursive: true });
  write(resolve(texDir, "Table_Wood.png"), await bench.evaluate(`(async () => (${toPng})(window.__gwX.ir()))()`));
  for (const [name, lit, luz] of BOARDS)
    write(resolve(texDir, `Board_${name}.png`), await bench.evaluate(`(async () => {
      const m = (${table})(${BOARD_Q}, ${luz});
      return (${toPng})(m._desenharTabuleiro(${lit}, ${luz}));
    })()`));
  console.log(`  Art/Textures/Html/Bench/: madeira e ${BOARDS.length} tabuleiros`);

  mkdirSync(goldenDir, { recursive: true });
  for (const c of CASES)
    write(resolve(goldenDir, `${c.name}.png`), await bench.evaluate(`(async () => {
      const m = (${table})(${BOARD_Q}, 1, ${!!c.contrast});
      m.cam = { ...${JSON.stringify(c.cam)}, zAlvo: ${c.cam.z}, txA: ${c.cam.tx}, tyA: ${c.cam.ty} };
      m._desenharFundo(${PXR}, ${c.lit}, -1);
      return (${toPng})(m._fundo);
    })()`));
  writeJson(goldenOut, { source: SRC, pxr: PXR, quality: BOARD_Q, cases: CASES }, ["cam"]);
  console.log(`  Tests/Golden/bench-table/: ${CASES.length} fundos`);
} finally {
  await browser.close();
}
