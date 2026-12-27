// Extrai a tela de Opções do HTML (E11; T10 da bancada): as abas, os grupos e, por opção, o nome, a descrição, a
// ajuda, os valores com os rótulos e o padrão, nas três línguas, como a tela rodando os mostra. Nunca editar a saída
// à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Data/Html/common/options-screen.json e os ícones das abas em
// Assets/_Glasswright/Art/Vector/Paper/Options/Tab_*.svg (o currentColor vira a cor do ícone na aba, #5A4630).
// Uso: node extract-options.mjs [captura.png]
import { mkdirSync, writeFileSync } from "node:fs";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const LANGS = ["pt-BR", "en", "es"];
const TABS = ["Ofício", "Mesa", "Acessibilidade", "Visual e acesso", "Áudio", "Controles", "Idioma", "Testes"];
const read = async (lang) => {
  const { browser, bench, page } = await openGame({ lang });
  try {
    const out = await bench.evaluate(async (TABS) => {
      const X = window.__gwX, wait = (ms) => new Promise((r) => setTimeout(r, ms));
      const f = X.f, L = X.L;
      f.s.iniciado = true;
      const tabs = [];
      for (const aba of TABS) {
        await L.ir("T10", { aba });
        await wait(700);
        const root = [...document.querySelectorAll(".t10")].pop();
        const rows = [];
        for (const el of root.querySelector(".t10-lista").children) {
          const t = (q) => el.querySelector(q)?.textContent.trim() ?? null;
          if (el.matches("h3")) rows.push({ kind: "group", text: el.textContent.trim() });
          else if (el.matches("p")) rows.push({ kind: "intro", text: el.textContent.trim() });
          else if (el.dataset.op) {
            const o = f2o(X, el.dataset.op);
            el.dispatchEvent(new Event("mouseenter"));
            const help = [...root.querySelectorAll(".t10-ajuda p")].map((p) => p.textContent.trim());
            rows.push({ kind: "option", id: el.dataset.op, name: t(".txt b"), desc: t(".txt span"), help,
              values: o?.valores ?? null, def: o?.padrao ?? null, now: o ? String(f.opcao(o.id)) : null,
              labels: [...el.querySelectorAll('[role="radio"]')].map((b) => b.textContent.trim()) });
          }
        }
        const svg = root.querySelector(".t10-aba.ativa svg")?.cloneNode(true);
        svg?.setAttribute("xmlns", "http://www.w3.org/2000/svg");
        tabs.push({ icon: svg?.outerHTML, id: aba, name: root.querySelector(".t10-aba.ativa")?.textContent.trim(), rows });
      }
      function f2o(X, id) { return X.f2.opcoes.find((o) => o.id === id); }
      await L.ir("T10", { aba: "Acessibilidade" });
      await wait(700);
      return tabs;
    }, TABS);
    if (lang === "pt-BR" && process.argv[2]) await page.screenshot({ path: process.argv[2] });
    return out;
  } finally { await browser.close(); }
};
const all = Object.fromEntries(await Promise.all(LANGS.map(async (l) => [l.slice(0, 2), await read(l)])));
const NAMES = { "Ofício": "Craft", "Mesa": "Table", "Acessibilidade": "Accessibility", "Visual e acesso": "Display", "Controles": "Controls", "Idioma": "Language" };
const iconDir = repoRoot + "/Assets/_Glasswright/Art/Vector/Paper/Options";
mkdirSync(iconDir, { recursive: true });
for (const t of all.pt)
  if (NAMES[t.id]) writeFileSync(`${iconDir}/Tab_${NAMES[t.id]}.svg`, t.icon.replaceAll("currentColor", "#5A4630") + "\n", "utf8");
for (const tabs of Object.values(all)) for (const t of tabs) delete t.icon;
await writeJson(repoRoot + "/Assets/_Glasswright/Data/Html/common/options-screen.json", { _source: "extract-options.mjs", tabs: all });
for (const t of all.pt) console.log(t.id, "=", t.name, t.rows.length);
