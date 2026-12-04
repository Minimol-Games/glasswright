// Extrai da bancada do HTML montado as peças soltas na mesa (D13), chamando os métodos REAIS de uma mesa de verdade
// (new C7) com rotação e peças viradas ligadas: o desenho de cada peça solta parada (_desenharPeca): a sombra e a
// espessura (gwRelPeca), o relevo (Hc, cvSolta) da arte acesa, da mistura fora do tabuleiro (ftq_imgPeca, ftq_mix) ou
// da apagada, o verso (f9) espelhado, e o brilho (gwBrilho). As peças ficam onde o jogo as pôs: no monte inicial ou
// espalhadas (espalhar, já no fim da animação); duas vão para dentro do tabuleiro, para a arte acesa. O espalhamento
// em si é do D04. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-loose.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, cam: { z, tx, ty }, placed: [ índices ],
//     loose: [ [índice, x, y, ang, verso (0/1)] na ordem de desenho (z) ] } ] }
//   índices em it(vitral, corte, tamanho), só vidro; x, y é o centro da peça em px da mesa, ang em radianos.
// - Assets/_Glasswright/Tests/Golden/bench-loose/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-loose.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-loose.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-loose");
const SRC = "bancada · new C7 (rotação e viradas ligadas), espalhar, C7.desenhar: _desenharPeca das soltas " +
  "(gwRelPeca, Hc, ftq_imgPeca, f9, gwBrilho)";
const PXR = 0.5;
// layout: "monte" = onde o construtor deixa; "espalhadas" = depois do espalhar. placed: "par", "quarto" ou "nenhuma".
// cam: null = centrada nas peças soltas, com o zoom z.
const CASES = [
  { name: "v04-monte", window: "V04", size: 48, quality: 1, lit: true, light: 1, layout: "monte", placed: "par",
    cam: { z: 0.84, tx: 153.6, ty: 86.4 } },
  { name: "v04-espalhadas-perto-apagada", window: "V04", size: 48, quality: 2, lit: false, light: 1,
    layout: "espalhadas", placed: "nenhuma", cam: { z: 1.6 } },
  { name: "v01-espalhadas", window: "V01", size: 48, quality: 1, lit: true, light: 0.5, layout: "espalhadas",
    placed: "quarto", cam: { z: 0.62 } },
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
      const X = window.__gwX, J = X.J, c = ${JSON.stringify(c)};
      X.R.movReduzido = true;
      const opts = { "mesa.silhueta": "visivel", "mesa.luz": c.lit ? "ligada" : "desligada", "mesa.rotacao": "ligada",
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: "classico", tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const glass = m.pecas.filter((p) => p.tipo === "vidro");
      const placed = [];
      glass.forEach((p, i) => {
        const enc = c.placed === "par" ? i % 2 === 0 : c.placed === "quarto" ? i % 4 === 0 : false;
        if (enc) { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; placed.push(i); }
      });
      if (c.layout === "espalhadas") {
        m.espalhar();
        for (const p of glass) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      }
      // Duas soltas dentro do tabuleiro, longe da borda (ftq_dentroMesa): a arte acesa em vez da mistura.
      const loose = glass.filter((p) => !p.enc);
      if (loose.length > 3) {
        loose[1].x = J.x + J.w * 0.3; loose[1].y = J.y + J.h * 0.7;
        loose[3].x = J.x + J.w * 0.72; loose[3].y = J.y + J.h * 0.28;
      }
      let cam = c.cam;
      if (cam.tx === undefined) {
        const xs = loose.map((p) => p.x).sort((a, b) => a - b), ys = loose.map((p) => p.y).sort((a, b) => a - b);
        const mx = xs[xs.length >> 1], my = ys[ys.length >> 1];
        cam = { z: cam.z, tx: Math.round((960 - mx * cam.z) * 100) / 100, ty: Math.round((540 - my * cam.z) * 100) / 100 };
      }
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      // O relevo (cvSolta) é feito aos poucos, 6 ms por quadro: desenha até todas as soltas na tela terem o seu.
      const ready = () => loose.every((p) => p.verso || p.cvSolta || !m._visivel(p));
      for (let n = 0; n < 400 && !ready(); n++) m.desenhar(ctx, { pxr: ${PXR} });
      if (!ready()) throw new Error("relevo das peças soltas incompleto");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placed,
        loose: order.map((p) => [glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "classico", size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, cam: r.cam, placed: r.placed, loose: r.loose });
    console.log(`  ${c.name}: ${r.loose.length} soltas (${r.loose.filter((l) => l[4]).length} viradas), ` +
      `${r.placed.length} encaixadas`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose"]);
  console.log(`bench-loose: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
