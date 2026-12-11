// Extrai do HTML as opções que o jeito de jogar e o nível da mesa governam (D09) e os valores dourados das regras
// reais da bancada. Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída:
// - Assets/_Glasswright/Data/Html/common/options.json: cada opção com valores por jeito (presets) e por mesa (mesas),
//   e o escopo dela, descoberto no jogo rodando:
//     "preset"  → entra no aplicarPreset e no "Personalizado" (I5);
//     "table"   → entra no aplicarPreset, no aplicarMesa e no "Personalizado" (n4, chaves de M0);
//     "late"    → opção registrada pelo ftq_novaOpcao com presets/mesas: o ftq_padroesOpcoes a refaz quando o jeito
//                 ou a mesa mudam, mas ela não conta para o "Personalizado";
//     "newGame" → só o padrão do jogo novo (ce): opções com presets que nenhum dos dois toca depois (gw10 NOVAS).
// - Assets/_Glasswright/Tests/Golden/bench-presets.json: roteiros de f.aplicarPreset, f.aplicarMesa, f.setOpcao e
//   f.restaurarPreset a partir de um jogo zerado (f.apagar), com o estado depois de cada passo.
//
// Uso: node extract-bench-presets.mjs
import { resolve } from "node:path";
import { readFileSync } from "node:fs";
import { openGame, repoRoot, htmlPath } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

// As opções do ftq_novaOpcao (Ftq.ops fica dentro do bundle, fora do alcance da página): os presets e as mesas que o
// ftq_padroesOpcoes usa, lidos do texto do HTML.
const html = readFileSync(htmlPath, "utf8");
const ftqOps = [];
for (const m of html.matchAll(/ftq_novaOpcao\(\{id:"([^"]+)"/g)) {
  const chunk = html.slice(m.index, m.index + 1500);
  const obj = (key) => {
    const k = chunk.match(new RegExp(key + ":(\\{[^}]*\\})"));
    return k ? new Function("return " + k[1])() : null;
  };
  ftqOps.push({ id: m[1], presets: obj("presets"), mesas: obj("mesas") });
}

const { browser, bench } = await openGame();
try {
  const out = await bench.evaluate((ftqOps) => {
    const X = window.__gwX, f = X.f, f2 = X.f2;
    const ftqById = Object.fromEntries(ftqOps.map((d) => [d.id, d]));
    const governed = f2.opcoes.filter((o) => o.presets || o.mesas || (ftqById[o.id] && (ftqById[o.id].presets || ftqById[o.id].mesas)));
    const ids = governed.map((o) => o.id);

    const reset = () => { f.apagar(); f.s.iniciado = true; };
    const snap = () => ({
      preset: f.s.preset,
      presetBase: f.s.presetBase,
      mesa: f.s.mesa,
      applied: f.s.flags.f4?.baseAplicada ?? null,
      opcoes: Object.fromEntries(ids.map((id) => [id, f.s.opcoes[id] ?? null])),
    });

    // O escopo de cada opção: muda o valor e vê se vira "Personalizado"; aplica o jeito/a mesa e vê quem volta.
    const options = governed.map((o) => {
      const d = ftqById[o.id];
      const presets = d?.presets ?? o.presets ?? null;
      const mesas = d?.mesas ?? o.mesas ?? null;
      reset();
      const other = o.valores.find((v) => v !== f.s.opcoes[o.id]);
      let tracked = false;
      if (other !== undefined) { f.setOpcao(o.id, other, true); tracked = f.s.preset === "personalizado"; }
      let scope;
      // opção de um valor só (oficio.caixote: "automatica"): nada a medir, nenhum jeito a muda
      if (other === undefined) scope = mesas ? "table" : "preset";
      else if (tracked) {
        // na mesa: o aplicarMesa refaz a opção em algum nível
        let byTable = false;
        for (const m of ["tranquila", "normal", "desafio"]) {
          reset(); f.setOpcao(o.id, other, true); f.aplicarMesa(m);
          if (f.s.opcoes[o.id] !== other) byTable = true;
        }
        scope = byTable ? "table" : "preset";
      } else {
        // tardia: o aplicarPreset (que dispara o ftq_padroesOpcoes) a refaz
        let late = false;
        for (const p of ["aconchego", "oficina", "purista"]) {
          reset(); f.setOpcao(o.id, other, true); f.aplicarPreset(p);
          if (f.s.opcoes[o.id] !== other) late = true;
        }
        scope = late ? "late" : "newGame";
      }
      return { id: o.id, values: o.valores.slice(), presets: presets && { ...presets }, mesas: mesas && { ...mesas }, scope };
    });

    const P = ["aconchego", "oficina", "purista"], M = ["tranquila", "normal", "desafio"];
    const run = (name, steps) => {
      reset();
      const out = { name, start: snap(), steps: [] };
      for (const s of steps) {
        if (s.op === "preset") f.aplicarPreset(s.preset, s.mesa);
        else if (s.op === "mesa") f.aplicarMesa(s.mesa);
        else if (s.op === "opcao") f.setOpcao(s.id, s.value, true);
        else if (s.op === "restaurar") f.restaurarPreset();
        out.steps.push({ ...s, after: snap(), diferentes: f.s.preset === "personalizado" ? options.filter((o) => (o.scope === "preset" && f.s.opcoes[o.id] !== o.presets?.[f.s.presetBase]) || (o.scope === "table" && f.s.opcoes[o.id] !== o.mesas?.[f.s.mesa])).length : 0 });
      }
      return out;
    };

    const scenarios = [];
    for (const p of [...P, "mestre", "nenhum"])
      for (const m of [...M, undefined, "nenhuma"])
        scenarios.push(run(`preset ${p} ${m ?? "-"}`, [{ op: "preset", preset: p, mesa: m ?? null }]));
    for (const m of [...M, "nenhuma"]) scenarios.push(run(`mesa ${m}`, [{ op: "mesa", mesa: m }]));
    scenarios.push(run("mesa e volta", [{ op: "mesa", mesa: "desafio" }, { op: "mesa", mesa: "normal" }, { op: "mesa", mesa: "tranquila" }]));
    for (const o of options) {
      for (const v of o.values) scenarios.push(run(`opcao ${o.id}=${v}`, [{ op: "opcao", id: o.id, value: v }]));
    }
    scenarios.push(run("personalizado e volta", [
      { op: "opcao", id: "mesa.lupa", value: "desligada" },
      { op: "opcao", id: "mesa.encaixe", value: "exato" },
      { op: "opcao", id: "mesa.lupa", value: "comprada" },
      { op: "mesa", mesa: "desafio" },
      { op: "opcao", id: "mesa.referencia", value: "mesa" },
      { op: "restaurar" },
    ]));
    scenarios.push(run("tardias refeitas", [
      { op: "preset", preset: "oficina", mesa: "normal" },
      { op: "opcao", id: "mesa.blocos", value: "ligados" },
      { op: "opcao", id: "oficio.polimento", value: "rapido" },
      { op: "opcao", id: "oficio.corte", value: "automatica" },
      { op: "preset", preset: "oficina", mesa: "normal" },
      { op: "mesa", mesa: "normal" },
      { op: "preset", preset: "aconchego", mesa: null },
      { op: "opcao", id: "mesa.blocos", value: "ligados" },
      { op: "mesa", mesa: "desafio" },
      { op: "preset", preset: "purista", mesa: "desafio" },
      { op: "restaurar" },
    ]));
    scenarios.push(run("purista e restaurar", [
      { op: "preset", preset: "purista", mesa: null },
      { op: "opcao", id: "oficio.solda", value: "gesto" },
      { op: "opcao", id: "mesa.rotacao", value: "ligada" },
      { op: "restaurar" },
      { op: "mesa", mesa: "tranquila" },
    ]));

    reset();
    return { options, newGame: snap(), scenarios };
  }, ftqOps);

  const { options, ...golden } = out;
  writeJson(resolve(repoRoot, "Assets/_Glasswright/Data/Html/common/options.json"), {
    _source: "bancada · f2.opcoes + Ftq.ops, escopo medido com f.setOpcao/f.aplicarMesa",
    options,
  });
  writeJson(resolve(repoRoot, "Assets/_Glasswright/Tests/Golden/bench-presets.json"), {
    _source: "bancada · f.aplicarPreset, f.aplicarMesa, f.setOpcao, f.restaurarPreset (f.apagar antes de cada roteiro)",
    ...golden,
  });
  console.log(options.length, "opções;", golden.scenarios.length, "roteiros");
  for (const o of options) console.log(o.scope.padEnd(8), o.id);
} finally {
  await browser.close();
}
