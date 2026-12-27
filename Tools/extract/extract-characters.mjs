// F01, F02 · os personagens de corpo inteiro do HTML (GWRET.svgFull) em camadas, para o jogo ligar e desligar: o corpo,
// a cabeça de cada expressão (de olhos abertos e fechados) e o que vem na frente (o Davy). As transformações que o HTML
// põe por CSS (sobrancelhas, inclinação da cabeça, pálpebras) saem escritas em cada desenho. O quadro tem 40 a mais de
// cada lado, porque o braço do Davy passa dos 400 do HTML (svg.gwRet{overflow:visible}).
//
// O Sr. Hale só existe de busto, no balcão da Glass Co. (GWRET.svg), sem o fundo. O lápis dele fica na orelha: no HTML,
// o transform-box do CSS o põe flutuando ao lado da cabeça (Docs/desvios.md, E02).
//
// Saída: Assets/_Glasswright/Art/Vector/Characters/Figure_*.svg e Hale_*.svg
// Uso:   node extract-characters.mjs
import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";

const out = resolve(repoRoot, "Assets", "_Glasswright", "Art", "Vector", "Characters");
const people = { lucy: "Lucy", ellery: "Ellery", irene: "Irene", transportador: "Tobin", carteiro: "Pell" };
const faces = { neutra: "Neutral", sorriso: "Smile", preocupada: "Worried", surpresa: "Surprised" };

const { browser, page } = await openGame({ width: 1600, height: 900 });
const drawings = await page.evaluate(({ people, faces }) => {
  const still = document.createElement("style");
  still.textContent = "svg.gwRet,svg.gwRet *{animation:none!important;transition:none!important}";
  document.head.appendChild(still);
  const host = document.createElement("div");
  host.style.cssText = "position:fixed;left:0;top:0;width:400px;height:1000px";
  document.body.appendChild(host);

  const layer = (id, face, blink, part, bust = false) => {
    host.innerHTML = window.__blk.GWRET[bust ? "svg" : "svgFull"](id, face);
    const svg = host.querySelector("svg.gwRet");
    svg.classList.toggle("pisca", blink);
    // A matriz de cada elemento com transformação, em relação ao pai (inclui a do CSS).
    const pencil = (e) => bust && e.tagName === "rect" && /^rotate/.test(e.getAttribute("transform") ?? "");
    const moved = [...svg.querySelectorAll("*")].filter((e) => getComputedStyle(e).transform !== "none" && !pencil(e))
      .map((e) => [e, e.parentNode.getCTM().inverse().multiply(e.getCTM())]);
    const hidden = [...svg.querySelectorAll("*")].filter((e) => getComputedStyle(e).display === "none");
    // Pálpebras abertas têm altura zero: não se desenham.
    if (!blink) hidden.push(svg.querySelector("#palpebras"));
    const n = (v) => +v.toFixed(4);
    for (const [e, m] of moved) e.setAttribute("transform", `matrix(${[m.a, m.b, m.c, m.d, m.e, m.f].map(n).join(" ")})`);
    hidden.forEach((e) => e && e.remove());
    const pick = part === "front"
      ? [...svg.children].filter((e) => !["sombra", "corpo", "cabeca"].includes(e.id))
      : [svg.querySelector("#" + part)];
    pick.forEach((r) => [r, ...r.querySelectorAll("*")].forEach((e) => ["style", "id", "class"].forEach((a) => e.removeAttribute(a))));
    const inner = pick.map((e) => e.outerHTML).join("").replaceAll(' xmlns="http://www.w3.org/2000/svg"', "");
    if (bust) {
      const solid = inner.replace(/fill="rgba\((\d+),(\d+),(\d+),([\d.]+)\)"/g, 'fill="rgb($1,$2,$3)" fill-opacity="$4"');
      return `<svg width="400" height="480" viewBox="0 0 400 480" xmlns="http://www.w3.org/2000/svg">${solid}</svg>\n`;
    }
    return inner && `<svg width="480" height="1000" viewBox="-40 0 480 1000" xmlns="http://www.w3.org/2000/svg">${inner}</svg>\n`;
  };

  const files = { Figure_Shadow: layer("lucy", "neutra", false, "sombra") };
  for (const [id, name] of Object.entries(people)) {
    files[`Figure_${name}_Body`] = layer(id, "neutra", false, "corpo");
    const front = layer(id, "neutra", false, "front");
    if (front) files[`Figure_${name}_Front`] = front;
    for (const [face, english] of Object.entries(faces)) {
      files[`Figure_${name}_${english}`] = layer(id, face, false, "cabeca");
      // Sorrindo, os olhos já estão fechados (HTML: [data-ex=sorriso] #palpebras{display:none}).
      if (face !== "sorriso") files[`Figure_${name}_${english}_Blink`] = layer(id, face, true, "cabeca");
    }
  }
  files.Hale_Body = layer("hale", "neutra", false, "corpo", true);
  for (const [face, english] of Object.entries(faces)) {
    if (face === "surpresa") continue; // o balcão não usa
    files[`Hale_${english}`] = layer("hale", face, false, "cabeca", true);
    if (face !== "sorriso") files[`Hale_${english}_Blink`] = layer("hale", face, true, "cabeca", true);
  }
  return files;
}, { people, faces });
await browser.close();

mkdirSync(out, { recursive: true });
for (const [name, svg] of Object.entries(drawings)) writeFileSync(resolve(out, name + ".svg"), `<!-- HTML: GWRET.svg${name.startsWith("Hale") ? "" : "Full"} -->\n` + svg, "utf8");
console.log(`${Object.keys(drawings).length} desenhos: ${Object.keys(drawings).filter((n) => /Front|Shadow/.test(n)).join(" ")}`);
