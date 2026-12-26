// D11 · as "conquistas de teste" do HTML (Y0) em estados sorteados com semente fixa: quais estão cumpridas em cada um.
//
// Saída: Assets/_Glasswright/Tests/Golden/achievements.json
// Uso:   node extract-achievements.mjs
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const mark = "ro=false;function io(){";
const { browser, bench } = await openGame({
  width: 1280, height: 720,
  patchHtml: (h) => {
    if (h.split(mark).length !== 2) throw new Error("G0 mudou");
    return h.replace(mark, "ro=false;window.__conquistas={Y0,U3,f};function io(){");
  },
});
await bench.click("text=Clique para começar", { timeout: 20000 });
const cases = await bench.evaluate(() => {
  const { Y0, U3, f } = window.__conquistas;
  let t = 7;
  const rnd = () => (t = (t * 9301 + 49297) % 233280) / 233280;
  const orders = Object.keys(f.s.encomendas), cuts = ["classico", "chumbo", "estrutura", "radial"];
  const run = (delivered, built, secrets, records) => {
    for (const id of orders) f.s.encomendas[id].estado = delivered.includes(id) ? "entregue" : "bloqueada";
    f.s.livre = {};
    for (const b of built) { const [v, c] = b.split("|"); (f.s.livre[v] ||= {})[c] = true; }
    f.s.segredos = Object.fromEntries(secrets.map((v) => [v, { dia: 1 }]));
    f.s.inventario.itens = Array.from({ length: records }, (_, i) => "L1" + i);
    return { delivered, built, secrets, records, met: Y0.filter((y) => y.teste()).map((y) => y.id) };
  };
  const out = [run([], [], [], 0), run(orders, [], U3, 9)];
  for (const id of orders) out.push(run([id], [], [], 0), run(orders.filter((o) => o !== id), [], [], 0));
  for (const v of U3) out.push(run([], cuts.map((c) => v + "|" + c), [v], 2), run([], [], U3.filter((x) => x !== v), 3));
  // Um corte da encomenda entregue completa os três da galeria.
  for (const id of orders) for (const v of U3) {
    const c = run([id], cuts.slice(1).map((x) => v + "|" + x), [], 0);
    c.met.includes("quatro_cortes") && out.push(c);
  }
  for (let i = 0; i < 60; i++) {
    const p = rnd(), some = (list, q) => list.filter(() => rnd() < q);
    out.push(run(some(orders, p), some(U3.flatMap((v) => cuts.map((c) => v + "|" + c)), p * p), some(U3, p), Math.floor(rnd() * 6)));
  }
  return out;
});
await browser.close();
writeJson(resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "achievements.json"), { source: "26-nova-demo-v10.3.html", cases }, ["cases"]);
console.log(`${cases.length} estados; cumpridas em algum: ${[...new Set(cases.flatMap((c) => c.met))].join(" ")}`);
