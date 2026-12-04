// Extrai da bancada do HTML montado os detalhes desenhados por cima do vidro (D13), chamando as funções REAIS.
// Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/window-details.json
// {
//   source, scale,
//   motifs: { <vitral>: { x, y, r, light, motif } | null }   o lugar do motivo escondido (L0)
//   calls:  { "<vitral>/details" | "<vitral>/motif": [ [nome, ...args], … ] }
// }
// As chamadas são o registro, na ordem, do que Ve (detalhes especiais do V01/V10) e Se (motivo escondido) fazem no
// contexto 2D, com escala `scale`: métodos viram [nome, ...args] e atribuições viram ["=prop", valor]. Um gradiente
// atribuído vira o valor "gradient"; os addColorStop dele aparecem como chamadas.
//
// Uso: node extract-window-details.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "window-details.json");
const SRC = "bancada · Ve(ctx, vitral, k, aceso) e Se(ctx, vitral, k) num contexto que registra as chamadas; L0(vitral)";
// Escala fora de 1 para pegar onde o HTML mistura px da arte e px do desenho (Math.max(.8, 1.6*k) etc.).
const SCALE = 0.7;

const replaceOnce = (html, from, to) => {
  if (!html.includes(from)) throw new Error("trecho do HTML não encontrado: " + from);
  return html.replace(from, to);
};
const expose = (html) => replaceOnce(html, "__gwX={f,L,R,U,", "__gwX={Ve,Se,L0,f,L,R,U,");

const { browser, bench } = await openGame({ patchHtml: expose });
try {
  const result = await bench.evaluate(`(() => {
    const X = window.__gwX, k = ${SCALE};
    const recorder = (log) => {
      const gradient = { addColorStop: (o, c) => log.push(["addColorStop", o, c]) };
      const target = {};
      return new Proxy(target, {
        get(_, prop) {
          if (prop in target) return target[prop];
          return (...args) => {
            log.push([prop, ...args]);
            if (prop === "createRadialGradient" || prop === "createLinearGradient") return gradient;
          };
        },
        set(_, prop, value) {
          log.push(["=" + prop, value === gradient ? "gradient" : value]);
          target[prop] = value;
          return true;
        },
      });
    };
    const motifs = {}, calls = {};
    for (const id of Object.keys(X.Z2)) {
      const w = X.Z2[id], m = X.L0(w);
      motifs[id] = m && { x: m.x, y: m.y, r: m.r, light: m.claro, motif: m.motivo };
      const d = []; X.Ve(recorder(d), w, k, true);
      if (d.length) calls[id + "/details"] = d;
      const s = []; X.Se(recorder(s), w, k);
      if (s.length) calls[id + "/motif"] = s;
    }
    return { motifs, calls };
  })()`);
  writeJson(out, { source: SRC, scale: SCALE, ...result });
  console.log(`  window-details.json: ${Object.keys(result.motifs).length} motivos, ${Object.keys(result.calls).length} registros`);
} finally {
  await browser.close();
}
