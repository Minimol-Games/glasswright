// Extrai os dados do jogo rodando (não do documento de design) para Assets/_Glasswright/Data/Html/.
//
//   common/windows.json        Z2: os 12 vitrais (silhueta, regiões, pintura) já com os desenhos da v10.2
//   <lang>/orders.json         M2: encomendas E01–E12
//   common/ftue.json           Ftue: bilhetes e textos do tutorial (já traz pt/en/es)
//   <lang>/catalog.json        f2: catálogo (tamanhos, vidros, títulos, ferramentas, loja, opções, sons, músicas, telas…)
//                              sem f2.vitrais, que é a versão de design; os vitrais em uso são o Z2 (windows.json)
//   <lang>/rooms.json          F3: cômodos dos clientes (bancada)
//   <lang>/house.json          constantes da casa (NV.*: ordem, agenda, vidro, discos, falas, lençóis…)
//   <lang>/glassco.json        ferramentas da Glass Co. e do estojo da Ada, com o preço de venda (GWL8.FERR)
//
// Uso: node extract-data.mjs [pt-BR en es]
import { resolve } from "node:path";
import { openGame, repoRoot, htmlPath } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outRoot = resolve(repoRoot, "Assets", "_Glasswright", "Data", "Html");
const langs = process.argv.slice(2).length ? process.argv.slice(2) : ["pt-BR", "en", "es"];

// Chaves de NV que são estado/objeto vivo, não dados (ficam de fora).
const NV_SKIP = new Set(["X", "v", "eid", "audioLog", "keysDown", "ocioT", "confOn", "mapaVida", "vigiaN"]);

function write(path, data) {
  writeJson(path, data);
  console.log("  ", path.replace(repoRoot, "").replaceAll("\\", "/"));
}

console.log(`HTML: ${htmlPath}`);
for (const [i, lang] of langs.entries()) {
  console.log(`[${lang}]`);
  const { browser, page, bench } = await openGame({ lang });
  try {
    const b = await bench.evaluate(`(() => {
      const safe = ${safeJson.toString()};
      const X = window.__gwX;
      return { Z2: safe(X.Z2), M2: safe(X.M2), f2: safe(X.f2), F3: safe(X.F3), Ftue: safe(X.Ftue) };
    })()`);
    const nv = await page.evaluate(`(() => {
      const safe = ${safeJson.toString()};
      const NV = window.__blk.NV, skip = new Set(${JSON.stringify([...NV_SKIP])}), out = {};
      for (const k of Object.keys(NV)) if (typeof NV[k] !== "function" && !skip.has(k)) out[k] = safe(NV[k]);
      return out;
    })()`);
    // A Glass Co. vende pela tabela da loja (GWL8.FERR); o f2.loja só recebe esses preços quando a loja abre.
    const glassCo = await page.evaluate(`(() => (${safeJson.toString()})({ tools: window.__blk.GWL8.FERR }))()`);

    delete b.f2.vitrais;
    if (i === 0) {
      write(resolve(outRoot, "common", "windows.json"), b.Z2);
      write(resolve(outRoot, "common", "ftue.json"), b.Ftue);
    }
    write(resolve(outRoot, lang, "orders.json"), b.M2);
    write(resolve(outRoot, lang, "catalog.json"), b.f2);
    write(resolve(outRoot, lang, "rooms.json"), b.F3);
    write(resolve(outRoot, lang, "house.json"), nv);
    write(resolve(outRoot, lang, "glassco.json"), glassCo);
  } finally {
    await browser.close();
  }
}
