// Extrai da bancada do HTML montado o brilho que corre a rede de chumbo do corte de estrutura quando ela fecha (D13,
// _brilhoRede), chamando os métodos REAIS de uma mesa de verdade (new C7) com todas as tiras encaixadas e a caixa de
// vidros fechada: um traço só com todas as linhas das tiras, 2,6 × a largura do chumbo, com o gradiente dourado de 320
// px que anda da esquerda para a direita do tabuleiro (redeBrilho 0 → 1), somado (lighter). O rótulo "VIDROS" da tampa
// sai do desenho, como em extract-bench-box. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-shine.json:
//   { source, pxr, cases: [ { name, window, cut, size, quality, lit, light, open, shine, cam: { z, tx, ty },
//     placedLead: [ índices ], loose: [ [tira (0/1), índice, x, y, ang, verso (0/1)] na ordem de desenho (z) ],
//     felts: [ [x, y, w, h] ] } ] }
//   índices das tiras entre as peças de tipo "chumbo" e do vidro entre as de tipo "vidro"; x, y em px da mesa.
// - Assets/_Glasswright/Tests/Golden/bench-shine/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-shine.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-shine.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-shine");
const SRC = "bancada · new C7 (estrutura, rotação e viradas ligadas), C7.desenhar: _brilhoRede (redeBrilho), camada " +
  "do chumbo, _desenharCaixaVidros (sem o rótulo), _desenharPeca das soltas";
const PXR = 0.5;
// Todas as tiras encaixadas e a caixa fechada (open 0); shine é o redeBrilho. cam: centro (cx, cy) em px da mesa e
// zoom z.
const CASES = [
  { name: "v05-brilho-comeco", window: "V05", size: 48, quality: 1, lit: true, light: 1, lead: "todas", open: 0,
    shine: 0.2, cam: { z: 1, cx: 960, cy: 540 } },
  { name: "v05-brilho-meio", window: "V05", size: 48, quality: 1.5, lit: true, light: 1, lead: "todas", open: 0,
    shine: 0.45, cam: { z: 1.3, cx: 900, cy: 520 } },
  { name: "v05-brilho-perto-apagada", window: "V05", size: 48, quality: 2, lit: false, light: 0.5, lead: "todas",
    open: 0, shine: 0.8, cam: { z: 1.9, cx: 1050, cy: 470 } },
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
      m.redeBrilho = c.shine;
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
      if (m.caixaAberta !== c.open || m.redeBrilho !== c.shine) throw new Error(c.name + ": a mesa andou ao desenhar");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placedLead, felts: m.feltros.map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => p.tipo === "chumbo" ? [1, lead.indexOf(p), p.x, p.y, p.ang, 0]
          : [0, glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: "estrutura", size: c.size, quality: c.quality, lit: c.lit,
      light: c.light, open: c.open, shine: c.shine, cam: r.cam, placedLead: r.placedLead, loose: r.loose, felts: r.felts });
    console.log(`  ${c.name}: ${r.loose.length} soltas, ${r.placedLead.length} tiras encaixadas`);
  }
  // HTML: v5, a caixa de vidros (a mesma de TableScatter.GlassBox).
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-shine: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
