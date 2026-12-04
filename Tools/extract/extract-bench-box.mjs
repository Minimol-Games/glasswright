// Extrai da bancada do HTML montado a caixa de vidros do corte de estrutura na mesa (D13), chamando os métodos REAIS
// de uma mesa de verdade (new C7): o fundo da caixa (_desenharCaixaVidros "fundo", antes das soltas), as peças de vidro
// no monte dentro dela e a tampa de quatro ripas (_desenharCaixaVidros "tampa", depois das soltas e antes da que está
// sendo arrastada), que some e sobe enquanto a caixa abre (caixaAberta, com K2). O rótulo "VIDROS" da tampa é tirado do
// HTML antes de desenhar: a Unity ainda não desenha texto na mesa (fica para a localização dos textos da bancada). O
// brilho da rede (redeBrilho) fica de fora: os casos usam redeBrilho = 1. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-box.json:
//   { source, pxr, box: [x, y, w, h], cases: [ { name, window, cut, size, quality, lit, light, open, cam: { z, tx, ty },
//     placedLead: [ índices ], loose: [ [tira (0/1), índice, x, y, ang, verso (0/1)] na ordem de desenho (z) ],
//     felts: [ [x, y, w, h] ] } ] }
//   índices das tiras entre as peças de tipo "chumbo" e do vidro entre as de tipo "vidro"; x, y em px da mesa.
// - Assets/_Glasswright/Tests/Golden/bench-box/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-box.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-box.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-box");
const SRC = "bancada · new C7 (estrutura, rotação e viradas ligadas), C7.desenhar: _desenharCaixaVidros (fundo e " +
  "tampa, sem o rótulo), _desenharPeca das soltas, _desenharFeltro, camada do chumbo";
const PXR = 0.5;
// lead: "soltas" = como o construtor deixa; "par" = as de índice par encaixadas; "todas" = todas encaixadas. open é o
// caixaAberta. cam: centro (cx, cy) em px da mesa e zoom z.
const CASES = [
  { name: "v05-caixa-fechada", window: "V05", size: 48, quality: 1, lit: true, light: 1, lead: "soltas", open: 0,
    cam: { z: 1.2, cx: 1546, cy: 530 } },
  { name: "v05-caixa-abrindo-perto", window: "V05", size: 48, quality: 2, lit: true, light: 1, lead: "todas",
    open: 0.5, cam: { z: 2, cx: 1546, cy: 530 } },
  { name: "v05-caixa-apagada", window: "V05", size: 48, quality: 1.5, lit: false, light: 0.5, lead: "par",
    open: 0.25, cam: { z: 0.9, cx: 1250, cy: 540 } },
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// C7 e J nascem depois do __gwX (inicialização preguiçosa): expostos por getter. O rótulo da tampa sai do desenho.
const patch = (html) => replaceOnce(
  replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={get C7(){return C7},get J(){return J},f,L,R,U,"),
  'a.fillText("VIDROS",t.x+t.w/2,t.y+t.h-12),', "");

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
      const m = new X.C7({ v: X.Z2[c.window], corte: "estrutura", tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const lead = m.pecas.filter((p) => p.tipo === "chumbo"), glass = m.pecas.filter((p) => p.tipo === "vidro");
      if (!lead.length) throw new Error(c.name + ": corte sem tiras de chumbo");
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const put = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null; };
      const placedLead = [];
      lead.forEach((p, i) => {
        if (c.lead === "todas" || (c.lead === "par" && i % 2 === 0)) { put(p); placedLead.push(i); }
      });
      m.caixaAberta = c.open;
      m.redeBrilho = 1;
      m._abrirCaixa = undefined;
      const z = c.cam.z;
      const cam = { z, tx: Math.round((960 - c.cam.cx * z) * 100) / 100, ty: Math.round((540 - c.cam.cy * z) * 100) / 100 };
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      const loose = m.pecas.filter((p) => !p.enc && !p.oculta);
      // O relevo (cvSolta) é feito aos poucos, 6 ms por quadro; gwChumboRel gera o relevo no primeiro quadro.
      const ready = () => loose.every((p) => p.tipo === "chumbo" || p.verso || p.cvSolta || !m._visivel(p));
      for (let n = 0; n < 400 && !ready(); n++) m.desenhar(ctx, { pxr: ${PXR} });
      if (!ready()) throw new Error("relevo das peças soltas incompleto");
      m.desenhar(ctx, { pxr: ${PXR} });
      if (m.caixaAberta !== c.open) throw new Error(c.name + ": a caixa mudou ao desenhar");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placedLead, felts: m.feltros.map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => p.tipo === "chumbo" ? [1, lead.indexOf(p), p.x, p.y, p.ang, 0]
          : [0, glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "estrutura", size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, open: c.open, cam: r.cam, placedLead: r.placedLead, loose: r.loose, felts: r.felts });
    console.log(`  ${c.name}: ${r.loose.length} soltas, ${r.placedLead.length} tiras encaixadas`);
  }
  // HTML: v5, a caixa de vidros (a mesma de TableScatter.GlassBox).
  const box = [1396, 380, 300, 300];
  writeJson(goldenOut, { source: SRC, pxr: PXR, box, cases }, ["loose", "felts", "box"]);
  console.log(`bench-box: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
