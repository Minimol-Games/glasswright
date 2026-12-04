// Extrai da bancada do HTML montado as tiras de chumbo do corte de estrutura na mesa (D13), chamando os métodos REAIS
// de uma mesa de verdade (new C7): a tira solta (_desenharPeca com tipo "chumbo": só o sprite a6, sem sombra, relevo
// nem brilho), os feltros sob as colunas (_desenharFeltro) e as tiras encaixadas (_atualizarCamadas: a camada do chumbo, composta por gwChumboRel com a sombra
// desfocada e o realce, depois do bloom e do brilho). As peças de vidro que não estão no caso ficam escondidas
// (oculta) e a caixa de vidros fica aberta (caixaAberta = 1), porque a caixa é de outra fatia. Nunca editar a saída à
// mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-lead.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, cam: { z, tx, ty }, placedLead: [ índices ],
//     placed: [ índices ], loose: [ [índice, x, y, ang] das tiras soltas na ordem de desenho (z) ],
//     felts: [ [x, y, w, h] dos feltros sob as colunas das tiras (_feltroSob), em px da mesa ] } ] }
//   índices das tiras entre as peças de tipo "chumbo" (a ordem dos painéis do corte) e do vidro entre as de tipo
//   "vidro"; x, y é o centro da tira em px da mesa, ang em radianos.
// - Assets/_Glasswright/Tests/Golden/bench-lead/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-lead.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-lead.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-lead");
const SRC = "bancada · new C7 (estrutura, rotação ligada), C7.desenhar: _desenharPeca das tiras soltas (a6), " +
  "_desenharFeltro, _atualizarCamadas (camada do chumbo), gwChumboRel, ftq_bloom, gwBrilhoMesa";
const PXR = 0.5;
// lead: "soltas" = todas onde o construtor deixa; "par" = as de índice par encaixadas, as outras escondidas; "todas" =
// todas encaixadas. glass: "nenhuma" ou "par" (as outras escondidas). cam: sem tx = centrada nas soltas (ou no
// tabuleiro, sem soltas) com o zoom z. Zoom perto de 1 (ex.: 1,05) evitado: lá a madeira reduzida pelo Chrome e a da
// Unity ficam meio pixel defasadas e a diferença da madeira encobre a do chumbo.
const CASES = [
  { name: "v05-tiras-soltas", window: "V05", size: 48, quality: 1, lit: true, light: 1, lead: "soltas",
    glass: "nenhuma", cam: { z: 0.9 } },
  { name: "v05-rede-metade-perto-apagada", window: "V05", size: 48, quality: 2, lit: false, light: 1, lead: "par",
    glass: "nenhuma", cam: { z: 1.6 } },
  { name: "v05-rede-e-vidro", window: "V05", size: 48, quality: 1.5, lit: true, light: 0.5, lead: "todas",
    glass: "par", cam: { z: 1.2 } },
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
      const m = new X.C7({ v: X.Z2[c.window], corte: "estrutura", tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      m.caixaAberta = 1;
      const lead = m.pecas.filter((p) => p.tipo === "chumbo"), glass = m.pecas.filter((p) => p.tipo === "vidro");
      if (!lead.length) throw new Error(c.name + ": corte sem tiras de chumbo");
      const put = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null; };
      const placedLead = [], placed = [];
      lead.forEach((p, i) => {
        if (c.lead === "todas" || (c.lead === "par" && i % 2 === 0)) { put(p); placedLead.push(i); }
        else if (c.lead === "par") p.oculta = true;
      });
      glass.forEach((p, i) => {
        if (c.glass === "par" && i % 2 === 0) { put(p); placed.push(i); } else p.oculta = true;
      });
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const loose = lead.filter((p) => !p.enc && !p.oculta);
      let cam = c.cam;
      if (cam.tx === undefined) {
        let mx = J.x + J.w / 2, my = J.y + J.h / 2;
        if (loose.length) {
          const xs = loose.map((p) => p.x).sort((a, b) => a - b), ys = loose.map((p) => p.y).sort((a, b) => a - b);
          mx = xs[xs.length >> 1]; my = ys[ys.length >> 1];
        }
        cam = { z: cam.z, tx: Math.round((960 - mx * cam.z) * 100) / 100, ty: Math.round((540 - my * cam.z) * 100) / 100 };
      }
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      m.desenhar(ctx, { pxr: ${PXR} });
      // gwChumboRel gera o relevo no primeiro quadro com a camada pronta; o segundo quadro já o usa.
      if (placedLead.length && !m._camadas?._gwRel) throw new Error(c.name + ": relevo do chumbo não gerado");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placedLead, placed, felts: m.feltros.map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => [lead.indexOf(p), p.x, p.y, p.ang]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "estrutura", size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, cam: r.cam, placedLead: r.placedLead, placed: r.placed, loose: r.loose, felts: r.felts });
    console.log(`  ${c.name}: ${r.loose.length} tiras soltas, ${r.placedLead.length} encaixadas, ` +
      `${r.placed.length} vidros encaixados`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-lead: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
