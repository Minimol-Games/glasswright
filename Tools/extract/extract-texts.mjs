// Extrai os textos das duas metades do jogo para Assets/_Glasswright/Data/Html/common/.
//
//   house-texts.json  casa: cada GWt/GWf(hash, pt) com o PT inline e EN/ES do GW_TX, na ordem em que
//                     aparecem no código; "dom" traz os textos fixos do HTML (GW_DOM: pt → [en, es]).
//   bench-texts.json  bancada: GWD().txt (pt/en/es por grupo), lido do jogo rodando.
//
// Os literais JS do HTML são avaliados num contexto vm vazio (sem acesso a nada do Node).
// Uso: node extract-texts.mjs
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";
import { openGame, repoRoot, htmlPath } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Data", "Html", "common");
const html = readFileSync(htmlPath, "utf8");

/** Avalia um literal JS (objeto ou string) isolado, sem globais. */
const literal = (src) => vm.runInNewContext(`(${src})`, Object.create(null), { timeout: 5000 });

/** Recorta o literal de objeto que começa em `start` (o "{"), respeitando strings e aninhamento. */
function sliceObject(text, start) {
  let depth = 0, quote = null;
  for (let i = start; i < text.length; i++) {
    const c = text[i];
    if (quote) {
      if (c === "\\") i++;
      else if (c === quote) quote = null;
    } else if (c === '"' || c === "'" || c === "`") quote = c;
    else if (c === "{") depth++;
    else if (c === "}" && --depth === 0) return text.slice(start, i + 1);
  }
  throw new Error("literal sem fim");
}

function objectAfter(marker) {
  const at = html.indexOf(marker);
  if (at < 0) throw new Error(`não achei ${marker}`);
  return literal(sliceObject(html, html.indexOf("{", at)));
}

// ---------- casa ----------
const tx = objectAfter("var GW_TX = ");
const dom = objectAfter("var GW_DOM = ");

const house = {};
const call = /\bGW([tf])\("([0-9a-f]{8})",\s*("(?:[^"\\]|\\.)*"|\[)/g;
for (const m of html.matchAll(call)) {
  const [, kind, id, ptLiteral] = m;
  if (house[id]) continue;
  const e = tx[id] ?? [];
  // GWt traz o PT inline; GWf traz o modelo PT no 3º item do GW_TX (com {0}, {1}…).
  const pt = kind === "t" && ptLiteral !== "[" ? literal(ptLiteral) : e[2] ?? null;
  house[id] = { kind: kind === "t" ? "text" : "format", pt, en: e[0] ?? null, es: e[1] ?? null };
}
// Entradas do GW_TX que nenhuma chamada usa diretamente (montadas por outras funções).
for (const [id, e] of Object.entries(tx))
  if (!house[id]) house[id] = { kind: e.length > 2 ? "format" : "text", pt: e[2] ?? null, en: e[0] ?? null, es: e[1] ?? null };

const domOut = Object.fromEntries(Object.entries(dom).map(([pt, [en, es]]) => [pt, { en, es }]));
writeJson(resolve(outDir, "house-texts.json"), { texts: house, dom: domOut });
console.log(`casa: ${Object.keys(house).length} textos, ${Object.keys(domOut).length} textos fixos do HTML`);

// ---------- bancada ----------
const { browser, bench } = await openGame();
try {
  const txt = await bench.evaluate(`(() => (${safeJson.toString()})(window.__gwX.GWD().txt))()`);
  writeJson(resolve(outDir, "bench-texts.json"), txt);
  console.log(`bancada: línguas ${Object.keys(txt).join(", ")}`);
} finally {
  await browser.close();
}
