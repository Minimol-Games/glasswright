// Extrai do canvas do navegador a mão da mão-guia do montar (D10, M7.desenhar e E7): o caminho E7 da bancada,
// escalado 1,15 como no desenhar, rasterizado em 2× numa textura de cobertura com três canais: R o preenchimento, G o
// contorno de 2,2 px e B a sombra (shadowBlur 10, shadowOffsetY 4, em px da tela; aqui 20 e 8 por causa do 2×). A
// cor, o alfa e a ordem (sombra, preenchimento, contorno) ficam no shader da camada. Nunca editar a saída à mão
// (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Art/Textures/Html/Bench/GuideHand.png (bytes crus, sem sRGB) e
//        Assets/_Glasswright/Tests/Golden/bench-guide-hand-art.json: { source, scale, box: [x, y, w, h], width, height }
//        box é a área da textura em px do canvas da mesa a partir do translate(i − 18, n − 8) da mão.
//
// Uso: node extract-bench-guide-hand-art.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const pngOut = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Textures", "Html", "Bench", "GuideHand.png");
const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-guide-hand-art.json");
const SRC = "bancada · E7 (Path2D da mão), M7.desenhar (scale 1,15, lineWidth 2,2, shadowBlur 10, shadowOffsetY 4)";

const SCALE = 2;
// A área em px do canvas da mesa, a partir da origem da mão: a mão vai de ~9 a ~66 em x e de 0 a ~72 em y; a sombra
// desfocada (σ = 5 px) e deslocada 4 px para baixo pede ~16 px de folga.
const BOX = [-16, -16, 100, 112];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get E7(){return E7},f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const png = await bench.evaluate(({ SCALE, BOX }) => {
    const E7 = window.__gwX.E7;
    const W = BOX[2] * SCALE, H = BOX[3] * SCALE;
    // Cada canal num canvas próprio, branco opaco sobre transparente: a cobertura é o alfa.
    const layer = (draw) => {
      const cv = document.createElement("canvas");
      cv.width = W; cv.height = H;
      const a = cv.getContext("2d");
      a.setTransform(SCALE, 0, 0, SCALE, -BOX[0] * SCALE, -BOX[1] * SCALE);
      a.scale(1.15, 1.15);
      draw(a);
      return a.getImageData(0, 0, W, H).data;
    };
    const fill = layer((a) => { a.fillStyle = "#fff"; a.fill(E7); });
    const stroke = layer((a) => { a.strokeStyle = "#fff"; a.lineWidth = 2.2; a.stroke(E7); });
    // A sombra sozinha: a forma vai para longe e a sombra volta pelo deslocamento (em px do canvas, sem a escala).
    const far = 4000;
    const shadow = layer((a) => {
      a.shadowColor = "#000"; a.shadowBlur = 10 * SCALE;
      a.shadowOffsetX = far * SCALE * 1.15; a.shadowOffsetY = 4 * SCALE;
      a.translate(-far, 0);
      a.fillStyle = "#000"; a.fill(E7);
    });
    const out = document.createElement("canvas");
    out.width = W; out.height = H;
    const o = out.getContext("2d");
    const img = o.createImageData(W, H);
    for (let i = 0; i < W * H; i++) {
      img.data[i * 4] = fill[i * 4 + 3];
      img.data[i * 4 + 1] = stroke[i * 4 + 3];
      img.data[i * 4 + 2] = shadow[i * 4 + 3];
      img.data[i * 4 + 3] = 255;
    }
    o.putImageData(img, 0, 0);
    return out.toDataURL("image/png");
  }, { SCALE, BOX });
  writeFileSync(pngOut, Buffer.from(png.split(",")[1], "base64"));
  writeJson(goldenOut, { source: SRC, scale: SCALE, box: BOX, width: BOX[2] * SCALE, height: BOX[3] * SCALE });
  console.log("escrito", pngOut);
} finally {
  await browser.close();
}
