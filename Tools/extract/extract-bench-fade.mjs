// Extrai da bancada do HTML montado as peças soltas esmaecidas na mesa (D13), chamando os métodos REAIS de uma mesa de
// verdade (new C7): no _desenharPeca, a peça solta leva o alfa b em todos os passos (sombra, espessura, relevo, arte,
// brilho); b = ,32 nos anéis do radial depois do ativo com a opção "Radial com foco" (mesa.radial_foco) e no máximo ,45
// no vidro do corte de estrutura antes de a rede fechar e a caixa abrir (esmaecida). O alfa de cada solta é calculado
// pela mesma conta do HTML e sai no golden. O rótulo "VIDROS" da tampa sai do desenho, como em extract-bench-box. Nunca
// editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Tests/Golden/bench-fade.json:
//   { source, pxr, cases: [ { name, window, cut, size, focus, quality, lit, light, open, active (anel ativo do
//     radial, −1 fora dele), cam: { z, tx, ty },
//     placedLead: [ índices ], placed: [ índices do vidro ], loose: [ [tira (0/1), índice, x, y, ang, verso (0/1),
//     alfa] na ordem de desenho (z) ], felts: [ [x, y, w, h] ] } ] }
//   índices das tiras entre as peças de tipo "chumbo" e do vidro entre as de tipo "vidro"; x, y em px da mesa.
// - Assets/_Glasswright/Tests/Golden/bench-fade/<caso>.png: o quadro inteiro da mesa (desenhar) com pxr 0,5
//   (960 × 540), sem a mesa 3D, com movimento reduzido.
//
// Uso: node extract-bench-fade.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-fade.json");
const goldenDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-fade");
const SRC = "bancada · new C7, C7.desenhar: _desenharPeca das soltas com o alfa b (mesa.radial_foco, esmaecida), " +
  "camadas, caixa de vidros sem o rótulo";
const PXR = 0.5;
// cut: "estrutura" ou "radial"; focus liga mesa.radial_foco. placedRing: anéis encaixados inteiros (até ele); halfRing:
// anel com as peças de índice par encaixadas. out: quantas peças de vidro saem da caixa para a mesa (estrutura). cam:
// centro (cx, cy) em px da mesa e zoom z.
const CASES = [
  { name: "v05-estrutura-vidro-fora", window: "V05", cut: "estrutura", size: 48, focus: false, quality: 1, lit: true,
    light: 1, out: 8, cam: { z: 2.6, cx: 1540, cy: 250 } },
  { name: "v04-radial-foco", window: "V04", cut: "radial", size: 60, focus: true, quality: 1, lit: true, light: 1,
    placedRing: -1, halfRing: 0, cam: { z: 0.9, cx: 960, cy: 540 } },
  { name: "v04-radial-foco-anel1-apagada", window: "V04", cut: "radial", size: 60, focus: true, quality: 1.5,
    lit: false, light: 0.5, placedRing: 0, halfRing: 1, cam: { z: 1.2, cx: 760, cy: 600 } },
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
        "mesa.viradas": "ligada", "acesso.contraste_ui": "desligado",
        "mesa.radial_foco": c.focus ? "ligado" : "desligado" };
      const m = new X.C7({ v: X.Z2[c.window], corte: c.cut, tamanho: c.size, escala: "real", semente: 7,
        sementeMesa: 11, parcial: 0, sujas: 0, opcao: (k) => opts[k] ?? null });
      m.luzMesa = c.light;
      const lead = m.pecas.filter((p) => p.tipo === "chumbo"), glass = m.pecas.filter((p) => p.tipo === "vidro");
      for (const p of m.pecas) if (p.anim) { p.x = p.anim.x1; p.y = p.anim.y1; p.anim = null; }
      const put = (p) => { p.enc = true; p.x = p.tx; p.y = p.ty; p.ang = 0; p.rot = 0; p.verso = false; p.anim = null; };
      const placed = [];
      if (c.cut === "radial") {
        glass.forEach((p, i) => {
          if (p.anel <= c.placedRing || (p.anel === c.halfRing && i % 2 === 0)) { put(p); placed.push(i); }
        });
      } else {
        // Algumas peças de vidro saem da caixa para a mesa, em duas fileiras, acima e abaixo dela.
        glass.slice(0, c.out).forEach((p, k) => {
          p.x = 1430 + (k % 4) * 70; p.y = k < 4 ? 250 : 830; p.z = 1000 + k;
        });
      }
      const z = c.cam.z;
      const cam = { z, tx: Math.round((960 - c.cam.cx * z) * 100) / 100, ty: Math.round((540 - c.cam.cy * z) * 100) / 100 };
      m.renderizar(c.quality);
      m.cam = { z: cam.z, tx: cam.tx, ty: cam.ty, zAlvo: cam.z, txA: cam.tx, tyA: cam.ty };
      const cv = document.createElement("canvas");
      cv.width = 1920 * ${PXR}; cv.height = 1080 * ${PXR};
      const ctx = cv.getContext("2d");
      const loose = m.pecas.filter((p) => !p.enc && !p.oculta);
      const ready = () => loose.every((p) => p.tipo === "chumbo" || p.verso || p.cvSolta || !m._visivel(p));
      for (let n = 0; n < 400 && !ready(); n++) m.desenhar(ctx, { pxr: ${PXR} });
      if (!ready()) throw new Error("relevo das peças soltas incompleto");
      ctx.clearRect(0, 0, cv.width, cv.height);
      m.desenhar(ctx, { pxr: ${PXR} });
      // HTML: _desenharPeca, o alfa b da solta.
      const foco = c.cut === "radial" ? m.anelAtivo() : -1;
      const alpha = (p) => {
        let b = 1;
        if (c.cut === "radial" && p.anel > foco && c.focus) b = .32;
        if (m.esmaecida(p)) b = Math.min(b, .45);
        return b;
      };
      const order = [...loose].sort((a, b) => a.z - b.z);
      return { png: await (${toPng})(cv), cam, placed, open: m.caixaAberta, active: foco,
        placedLead: lead.map((p, i) => p.enc ? i : -1).filter((i) => i >= 0),
        felts: (m.feltros || []).map((f) => [f.x, f.y, f.w, f.h]),
        loose: order.map((p) => p.tipo === "chumbo" ? [1, lead.indexOf(p), p.x, p.y, p.ang, 0, alpha(p)]
          : [0, glass.indexOf(p), p.x, p.y, p.ang, p.verso ? 1 : 0, alpha(p)]) };
    })()`);
    writeFileSync(resolve(goldenDir, `${c.name}.png`), Buffer.from(r.png, "base64"));
    cases.push({ name: c.name, window: c.window, cut: c.cut, size: c.size, focus: c.focus, quality: c.quality,
      lit: c.lit, light: c.light, open: r.open, active: r.active, cam: r.cam, placedLead: r.placedLead, placed: r.placed, loose: r.loose,
      felts: r.felts });
    const faded = r.loose.filter((l) => l[6] < 1).length;
    console.log(`  ${c.name}: ${r.loose.length} soltas, ${faded} esmaecidas, ${r.placed.length} vidros encaixados`);
  }
  writeJson(goldenOut, { source: SRC, pxr: PXR, cases }, ["loose", "felts"]);
  console.log(`bench-fade: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
