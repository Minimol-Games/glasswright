// Exporta os textos das cartas da mesa do correio para Assets/_Glasswright/Data/Html/<língua>/letters.json (C11).
//
// - "letters": as cartas avulsas (NV.carta: hale, catalogo, pembroke, lucy, ada2, bath, adaPostal2) com local,
//   saudação, corpo e assinatura. No local, a data que o jogo põe ("ontem", NV.dataTxt(dia − 1)) vira os marcadores
//   {0} (dia) e {1} (mês), para o porte formatar com a data do jogo. O jogo é lido no dia 1, então "ontem" é 3 de
//   abril. Em inglês o NV.carta só troca a data do cartão do Sr. Hale (a regex do dt só reconhece "de abril de").
// - "bathSent": o corpo da notícia de Bath quando já houve venda à galeria (de.galN > 0).
// - "read": a legenda ao guardar cada carta avulsa (NV.cartaLida).
// - "thanks": o agradecimento de cada encomenda (NV.tx("agradece", eid): texto, assina, tempo, papel) e a cidade
//   (NV.tx("cidade", eid), nula nas encomendas da cidade).
//
// Uso: node extract-letters.mjs
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const LANGS = ["pt-BR", "en", "es"];
const LETTERS = ["hale", "catalogo", "pembroke", "lucy", "ada2", "bath", "adaPostal2"];
const ORDERS = ["E01", "E02", "E03", "E05", "E06", "E09"];

for (const lang of LANGS) {
  const { browser, page } = await openGame({ lang });
  try {
    await page.evaluate(() => { try { window.GW && window.GW.toHouse && window.GW.toHouse(); } catch {} });
    const data = await page.evaluate(({ LETTERS, ORDERS }) => {
      const NV = window.__blk.NV;
      if (NV.dia() !== 1) throw new Error("o extrator espera o dia 1, achou " + NV.dia());
      const ont = NV.dataTxt(1);
      // A data que o jogo escreveu no local, nas formas do NV.dataTxt (PT/ES: "3 de abril"; EN: "3 April").
      // Sem dígito antes: "13 April" não é o "3 April" de ontem.
      const marks = [[new RegExp(`(?<!\\d)${ont.n} de ${ont.mes}`), "{0} de {1}"], [new RegExp(`(?<!\\d)${ont.n} ${ont.mes}`), "{0} {1}"]];
      const place = (loc) => {
        const s = String(loc || "");
        for (const [re, to] of marks) if (re.test(s)) return s.replace(re, to);
        return s;
      };
      const pick = (c) => ({ place: place(c.loc), greeting: c.saud || "", body: c.corpo || "", signature: c.ass || "" });
      const letters = {};
      for (const id of LETTERS) letters[id] = pick(NV.carta(id));
      // A notícia de Bath tem dois corpos: o de quem ainda não despachou e o de quem já vendeu à galeria.
      const de = window.__blk.GWdbg().de;
      let bathSent = null;
      if (de) {
        const was = de.galN;
        de.galN = 1;
        bathSent = NV.carta("bath").corpo;
        de.galN = was;
      }
      const read = {};
      for (const id of LETTERS) read[id] = NV.cartaLida(id) || "";
      const thanks = {};
      for (const e of ORDERS) {
        const a = NV.tx("agradece", e) || {};
        thanks[e] = { city: NV.tx("cidade", e) || "", body: a.texto || "", signature: a.assina || "", time: a.tempo || "", paper: a.papel || "" };
      }
      return { letters, bathSent, read, thanks };
    }, { LETTERS, ORDERS });
    if (data.bathSent == null) console.warn(`[${lang}] sem acesso ao estado (de.galN): bathSent fica vazio`);
    writeJson(resolve(repoRoot, "Assets", "_Glasswright", "Data", "Html", lang, "letters.json"), data);
    console.log(`${lang}: ${Object.keys(data.letters).length} cartas, ${Object.keys(data.thanks).length} agradecimentos`);
  } finally {
    await browser.close();
  }
}
