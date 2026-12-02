// Gera os valores dourados dos cortes da bancada (D12) chamando os geradores REAIS do HTML montado.
// Nunca editar à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/cuts/<corte>/<vitral>.json, um arquivo por vitral e corte:
//   { source, window, cut, cases: [{ size, info, pecas: [...], chumbos?: [...], figuras?: {...} }] }
// - pecas e chumbos: uma peça por linha, em JSON compacto, sem campos nulos e sem o id (o id é
//   "<vitral>-<letra do corte><tamanho>-<índice>", B6).
// - figuras (só no clássico): o mesmo corte com a opção mesa.figuras ligada. Tem o mesmo número de peças;
//   guarda só as que mudam, como { i: índice, ...peça }. Sem a chave, as figuras não mudam nada naquele tamanho.
// - size 0 no chumbo e na estrutura, que não têm tabela de tamanhos.
//
// Os geradores (B6 e auxiliares) vivem no escopo do módulo da bancada e não estão no __gwX. Para chamá-los,
// o HTML é aberto numa cópia temporária em que o __gwX também recebe B6 (lib/game.mjs, patchHtml).
//
// Campos de cada peça:
//   polys (cada polígono achatado em [x0,y0,x1,y1…]), celula, anel, abas, retos, figura
//                                        geometria (qs/ja/Ja/Qs + ftq_figurasAplicar): exata, arredondada a 0,1
//   area, forma                          _7 (área e "pequenas/alongadas/largas")
//   fam, borda, detalhe, regs, cx, cy,   qa: rasterização em canvas de 380 px; servem de referência para o porte,
//   viz, chumbo                          que rasteriza por conta própria (comparação com tolerância)
//
// Uso: node extract-cuts.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { existsSync, readdirSync, rmSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "cuts");
const SRC = "bancada · B6(vitral, corte, tamanho); figuras: mesa.figuras = ligadas";

// Tamanhos por corte: escala curta e real (S5, D5) e os especiais do clássico (Ta). Os maiores (192+ no
// clássico, 252+ no radial, gigantes 600–1000) ficam só na contagem (pieces.json), para o golden caber no Git.
const SIZES = {
  classico: [9, 12, 16, 20, 25, 30, 36, 48, 72, 108],
  radial: [9, 13, 19, 25, 31, 60, 108, 180],
  chumbo: [0],
  estrutura: [0],
};

// As figuras (ftq_figBloco) embaralham as disposições dos raios com sort(() => rnd() - .5). Com comparador
// aleatório, o resultado do sort do Chrome depende do estado do JIT: frio (as poucas mesas que uma sessão abre)
// ele é uma inserção binária; quente (depois de milhares de cortes seguidos, como aqui) muda de algoritmo e
// escolhe outra disposição. O golden fixa o comportamento frio trocando o sort por essa mesma inserção binária
// (verificado contra páginas novas; Docs/desvios.md, D12).
const COLD_SORT = "((a,r)=>{for(let s=1;s<a.length;s++){let l=0,h=s,p=a[s];while(l<h){let m=l+((h-l)>>1);r()-.5<0?h=m:l=m+1}for(let q=s;q>l;q--)a[q]=a[q-1];a[l]=p}return a})";
const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={B6,f,L,R,U,"),
  "D=lay.slice(0,4).sort(()=>rnd()-.5),A42=lay.slice(4).sort(()=>rnd()-.5)",
  `D=${COLD_SORT}(lay.slice(0,4),rnd),A42=${COLD_SORT}(lay.slice(4),rnd)`);

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const safe = safeJson.toString();
  // Apaga só os JSON antigos: os .meta da Unity ficam (o mesmo conjunto de arquivos é regerado).
  for (const cut of Object.keys(SIZES)) {
    const dir = resolve(outDir, cut);
    if (existsSync(dir)) for (const f of readdirSync(dir)) if (f.endsWith(".json")) rmSync(resolve(dir, f));
  }
  for (const [cut, sizes] of Object.entries(SIZES)) {
    const byWindow = await bench.evaluate(`(() => {
      const safe = ${safe};
      const X = window.__gwX, ops = X.f.s.opcoes, fig0 = ops["mesa.figuras"], out = {};
      const flat = (ps) => ps && ps.map((poly) => poly.flat());
      const keys = ["polys", "celula", "anel", "abas", "retos", "figura", "area", "forma", "fam", "borda", "detalhe",
        "regs", "cx", "cy", "viz", "chumbo"];
      const piece = (p) => { const o = {}; for (const k of keys) { const v = k === "polys" ? flat(p.polys) : p[k]; if (v != null) o[k] = v; } return safe(o); };
      const lead = (c) => { const o = {}; for (const k of Object.keys(c)) if (k !== "id" && c[k] != null) o[k] = k === "polys" ? flat(c.polys) : c[k]; return safe(o); };
      const run = (v, t, fig) => { ops["mesa.figuras"] = fig; return X.B6(X.Z2[v], ${JSON.stringify(cut)}, t); };
      for (const v of Object.keys(X.Z2)) {
        out[v] = [];
        for (const t of ${JSON.stringify(sizes)}) {
          const r = run(v, t, "desligadas");
          const c = { size: t, info: safe(r.info), pecas: r.pecas.map(piece) };
          if (r.chumbos) c.chumbos = r.chumbos.map(lead);
          if (${JSON.stringify(cut)} === "classico") {
            const f = run(v, t, "ligadas");
            if (f.pecas.length !== r.pecas.length) throw new Error("figuras mudaram o número de peças: " + v + " " + t);
            const base = c.pecas.map((p) => JSON.stringify(p)), trocadas = [];
            f.pecas.forEach((p, i) => { const q = piece(p); if (JSON.stringify(q) !== base[i]) trocadas.push({ i, ...q }); });
            if (JSON.stringify(f.info) !== JSON.stringify(r.info)) throw new Error("figuras mudaram o info: " + v + " " + t);
            if (trocadas.length) c.figuras = { trocadas };
          }
          out[v].push(c);
        }
      }
      ops["mesa.figuras"] = fig0;
      return out;
    })()`);
    let files = 0, pieces = 0;
    for (const [win, cases] of Object.entries(byWindow)) {
      writeJson(resolve(outDir, cut, `${win}.json`), { source: SRC, window: win, cut, cases }, ["pecas", "chumbos", "trocadas"]);
      files++; pieces += cases.reduce((s, c) => s + c.pecas.length, 0);
    }
    console.log(`  cuts/${cut}/: ${files} arquivos, ${pieces} peças`);
  }
} finally {
  await browser.close();
}
