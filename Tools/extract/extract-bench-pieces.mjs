// Extrai da bancada do HTML montado a mesa com peças encaixadas (D13), chamando os métodos REAIS de uma mesa de
// verdade (new C7): a silhueta do vitral no tabuleiro (_desenharTabuleiro com mesa.silhueta visível: halo de
// _sombrasTabuleiro, preenchimento e traço tracejado) e as peças no lugar (_atualizarCamadas: a camada do vidro e o
// fio de luz nas bordas, recortado pela silhueta; ftq_bloom e gwBrilhoMesa por cima). As peças soltas ficam
// escondidas (oculta), porque o espalhamento é do D04. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-pieces.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, cam: { z, tx, ty }, board: { s, ox, oy },
//     placed: [ índices ], targets: [ [tx, ty] das peças encaixadas, na ordem de placed ] } ] }
//   quality é o q da mesa (renderizar); light é luzMesa; placed são os índices em it(vitral, corte, tamanho), só
//   vidro.
// - Assets/_Glasswright/Tests/Golden/bench-pieces/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido (o fio de luz fica parado em 0,9).
//
// Uso: node extract-bench-pieces.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-pieces.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-pieces");
const SRC = "bancada · new C7 (peças oculta), C7.desenhar: _desenharTabuleiro com a silhueta, _sombrasTabuleiro, " +
  "_atualizarCamadas (vidro e fio), ftq_bloom, gwBrilhoMesa";
const PXR = 0.5;
// Quais peças ficam encaixadas: "par" = índices pares, "todas-menos-uma" = todas menos a última.
const CASES = [
  { name: "v04-metade", window: "V04", cut: "classico", size: 48, quality: 1, lit: true, light: 1, placed: "par",
    cam: { z: 0.88, tx: 115.2, ty: 64.8 } },
  { name: "v04-perto-apagada", window: "V04", cut: "classico", size: 48, quality: 2, lit: false, light: 1,
    placed: "par", cam: { z: 2.1, tx: -1230.5, ty: -480.25 } },
  { name: "v01-quase", window: "V01", cut: "classico", size: 48, quality: 1.5, lit: true, light: 0.5,
    placed: "todas-menos-uma", cam: { z: 1.2, tx: -192, ty: -108 } },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e J nascem depois do __gwX (inicialização preguiçosa): expostos por getter.
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get J(){return J},f,L,R,U,");

const toPng = `async (c) => {
  if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
  const b = await c.convertToBlob({ type: "image/png" });
  const s = new Uint8Array(await b.arrayBuffer()); let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
}`;

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(goldenDir, { recursive: true });
  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(`(async () => {
      const X = window.__gwX, c = ${JSON.stringify(c)};
      X.R.movReduzido = true;
      const opts = { "mesa.silhueta": "visivel", "mesa.luz": c.lit ? "ligada" : "desligada", "mesa.rotacao": "desligada",
        "mesa.viradas": "desligada", "acesso.contraste_ui": "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7, sementeMesa: 11,
        parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      const placed = [];
      glass.forEach((p, i) => {
        const enc = c.placed === "par" ? i % 2 === 0 : i < glass.length - 1;
        if (enc) { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; placed.push(i); } else p.oculta = true;
      });
      m.renderizar(c.quality);
      m.cam = { z: c.cam.z, tx: c.cam.tx, ty: c.cam.ty, zAlvo: c.cam.z, txA: c.cam.tx, tyA: c.cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      m.desenhar(cv.getContext("2d"), { pxr: ${PXR} });
      return { png: await (${toPng})(cv), board: { s: m.s, ox: m.ox, oy: m.oy }, placed,
        targets: placed.map((i) => [glass[i].tx, glass[i].ty]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, cam: c.cam, board: r.board, placed: r.placed, targets: r.targets });
    console.log(`  ${c.name}: ${r.placed.length} peças encaixadas`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["targets"]);
} finally {
  await browser.close();
}
