// Extrai do HTML montado as folhas de vidro da mesa de corte (D02), rodando o MESMO código de textura(fm, oi, w, h) de
// gw10_mesaCorte com as funções REAIS da bancada (Ei, gw10_cor, GW10_OPC). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/cutting-sheets/<família>-<folha>-<cor>-<largura>x<altura>.png, para o teste do
// render da folha (CuttingSheetTests).
//
// Uso: node extract-cutting-sheets.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "cutting-sheets");
// família, folha (0 catedral, 1 opalescente, 2 martelado), cor de maior área, tamanho: a esteira (reduzida), a estante,
// a amostra da lista e a peça do monte.
const CASES = [
  ["vermelhos", 0, "#B8322E", 300, 200],
  ["azuis", 1, "#2F5FA8", 300, 200],
  ["amarelos", 0, "#E0A63A", 108, 300],
  ["verdes", 1, "#3F7A4A", 108, 300],
  ["azuis", 2, "#2F5FA8", 108, 300],
  ["roxos", 2, "#6B4A8C", 54, 54],
  ["neutros", 0, "#F0E6D2", 40, 24],
];

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
// HTML: textura, com rep[fm] = cor e k = 1.
const sheet = `gwFolha:(fm,oi,cor,w,h)=>{let o=GW10_OPC[oi],cvx=z2(w,h),x=cvx.getContext("2d"),fake={id:"FOLHA-"+fm,largura_chumbo:.6,regioes:[]};
  Ei(x,{pts:[[0,0],[w,0],[w,h],[0,h]],cor:gw10_cor(cor,o,fm),vidro:o.vidro||"catedral",tag:"folha"},1,true,fake,oi+3);
  let gr=x.createLinearGradient(0,0,w,h);gr.addColorStop(0,"rgba(255,255,255,.16)"),gr.addColorStop(.5,"rgba(255,255,255,0)"),gr.addColorStop(1,"rgba(0,0,0,.12)"),x.fillStyle=gr,x.fillRect(0,0,w,h);return cvx},`;
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", `__gwX={${sheet}f,L,R,U,`);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  mkdirSync(outDir, { recursive: true });
  for (const [family, option, color, w, h] of CASES) {
    const b64 = await bench.evaluate(`(async () => {
      const c = window.__gwX.gwFolha(${JSON.stringify(family)}, ${option}, ${JSON.stringify(color)}, ${w}, ${h});
      if (c.toDataURL) return c.toDataURL("image/png").split(",")[1];
      const s = new Uint8Array(await (await c.convertToBlob({ type: "image/png" })).arrayBuffer());
      let t = ""; for (const x of s) t += String.fromCharCode(x); return btoa(t);
    })()`);
    writeFileSync(resolve(outDir, `${family}-${option}-${color.slice(1)}-${w}x${h}.png`), Buffer.from(b64, "base64"));
  }
  console.log(`  Tests/Golden/cutting-sheets/: ${CASES.length} folhas`);
} finally {
  await browser.close();
}
