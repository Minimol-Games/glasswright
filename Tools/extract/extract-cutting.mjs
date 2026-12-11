// Extrai do HTML os valores dourados da mesa de corte (D02). Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/cutting.json
// - colors: a cor de cada folha (HTML: gw10_cor, com gw10_hsl e gw10_hex) para toda cor das regiões dos desenhos da
//   v10 (gw10_dados), nas 3 folhas (GW10_OPC) e nas 6 famílias.
// - layouts: os moldes de uma cor arrumados na folha (HTML: gw10_mesaCorte, "até 16 moldes por cor na folha"):
//   escala, posição de cada molde, altura usada e quanto da folha vai, para conjuntos de moldes sintéticos (LCG fixo).
//
// O código é lido do texto do HTML e rodado no Node (não na página): a mesa de corte só abre na bancada, e as funções
// usadas são puras.
//
// Uso: node extract-cutting.mjs
import { resolve } from "node:path";
import { readFileSync } from "node:fs";
import { htmlPath, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const html = readFileSync(htmlPath, "utf8");
const slice = (from, to) => {
  const a = html.indexOf(from);
  if (a < 0) throw new Error("trecho do HTML não encontrado: " + from);
  const b = html.indexOf(to, a);
  if (b < 0) throw new Error("fim do trecho não encontrado: " + to);
  return html.slice(a, b);
};

// As folhas e as cores: de "var GW10_FAM" até gw10_aplicarFolhas (exclusive).
const colorsCode = slice("var GW10_FAM=", "function gw10_aplicarFolhas");
const sheets = new Function(colorsCode + "\nreturn {GW10_OPC, gw10_cor};")();

// As cores das regiões da v10.
const data = slice("function gw10_dados(e)", "for(let[id,n,d,ne,de]of NOVAS)");
const regionColors = [...new Set([...data.matchAll(/"cor":"(#[0-9A-Fa-f]{6})"/g)].map((m) => m[1].toUpperCase()))].sort();
const families = ["vermelhos", "amarelos", "verdes", "azuis", "roxos", "neutros"];
const colors = [];
for (const hex of regionColors)
  for (let option = 0; option < sheets.GW10_OPC.length; option++)
    for (const family of families)
      colors.push({ hex, option, family, color: sheets.gw10_cor(hex, sheets.GW10_OPC[option], family) });

// O arrumar dos moldes, com pec/fams/FOL de entrada e emp de saída.
const layoutCode = slice("/* até 16 moldes por cor na folha", "/* cor representativa");
const arrange = new Function("pec", "fams", "FOL", "let emp={};\n" + layoutCode + "\nreturn emp;");
const FOL = { x: 500, y: 178, w: 900, h: 560 };
let seed = 20260412;
const rnd = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
const layouts = [];
for (const count of [1, 3, 6, 11, 16, 17, 24, 40]) {
  for (const spread of [40, 140]) {
    const pieces = [];
    for (let i = 0; i < count; i++) {
      const w = Math.round((8 + rnd() * spread) * 10) / 10, h = Math.round((8 + rnd() * spread) * 10) / 10;
      const bb = { x: Math.round(rnd() * 600 * 10) / 10, y: Math.round(rnd() * 600 * 10) / 10, w, h };
      // a área fica abaixo da caixa (o polígono não enche a caixa), com empates de propósito
      const area = Math.round(w * h * (0.45 + Math.floor(rnd() * 4) * 0.15) * 10) / 10;
      pieces.push({ fam: "azuis", area, bbBruto: bb, index: i });
    }
    const emp = arrange(pieces, ["azuis"], FOL).azuis;
    layouts.push({
      pieces: pieces.map((p) => ({ area: p.area, bounds: [p.bbBruto.x, p.bbBruto.y, p.bbBruto.w, p.bbBruto.h] })),
      scale: emp.sc,
      usage: emp.usa,
      count: emp.n,
      preCut: emp.pre,
      total: emp.total,
      height: emp.alt,
      items: emp.itens.map((o) => ({ piece: o.q.p.index, x: o.x, y: o.y, w: o.w, h: o.h })),
    });
  }
}

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "cutting.json");
writeJson(out, {
  sheet: FOL,
  options: sheets.GW10_OPC.map((o) => ({ id: o.id, glass: o.vidro, dh: o.dh, ds: o.ds, dl: o.dl })),
  colors,
  layouts,
});
console.log("cores", colors.length, "· arranjos", layouts.length);
