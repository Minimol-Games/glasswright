// E05 e E08 · as peças e as legendas das demonstrações das ferramentas (GWL8 DEMOS): as 15 peças do desenho (mkPieces)
// e, em 105 instantes do laço, qual legenda aparece (pela ordem em que surgem; −1 sem legenda).
//
// Saída: Assets/_Glasswright/Tests/Golden/tool-demos.json
// Uso:   node extract-tool-demos.mjs
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { htmlPath, repoRoot } from "./lib/game.mjs";

const html = readFileSync(htmlPath, "utf8");
const from = html.indexOf("function rnd(seed){let t=seed;"), to = html.indexOf("const dmLbl =", from);
const cardsFrom = html.indexOf("Object.assign(DEMOS, {", to), cardsTo = html.indexOf("const CARTOES =", cardsFrom);
if (from < 0 || to < 0 || cardsFrom < 0 || cardsTo < 0) throw new Error("os desenhos das ferramentas não foram achados no HTML");

// Um canvas que não desenha nada: só as legendas interessam.
const gradient = { addColorStop() {} };
const canvas = new Proxy({}, {
  get: (_, name) => (name === "createRadialGradient" ? () => gradient : name === "measureText" ? () => ({ width: 0 }) : () => {}),
  set: () => true,
});
let said = [];
const source = `${html.slice(from, to)}\n${html.slice(cardsFrom, cardsTo)}`.replace(/function label\(c,txt/, "function label(c,txt){say(txt)}\nfunction oldLabel(c,txt");
const { DEMOS, PCS } = new Function("GWt", "dmLbl", "say", `${source}\nreturn { DEMOS, PCS };`)(
  (_, pt) => pt, { lupa: "lupa", contra: "contra" }, (t) => said.push(t));

const captions = {};
for (const demo of Object.keys(DEMOS).filter((d) => d !== "_sort")) {
  const order = [];
  captions[demo] = Array.from({ length: 105 }, (_, i) => {
    said = [];
    DEMOS[demo](canvas, i / 105, 510, 300);
    if (!said.length) return -1;
    const text = said.join("|");
    if (!order.includes(text)) order.push(text);
    return order.indexOf(text);
  });
}
writeFileSync(resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "tool-demos.json"),
  JSON.stringify({ pieces: PCS, captions }, null, 1) + "\n");
console.log(PCS.length, Object.keys(captions).join(" "));
