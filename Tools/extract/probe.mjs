// Sonda: mostra a forma dos objetos expostos pelo jogo (para orientar os extratores).
import { openGame } from "./lib/game.mjs";

const { browser, page, bench } = await openGame();
try {
  function shape(o, depth = 1) {
    if (o === null || typeof o !== "object") return typeof o;
    if (Array.isArray(o)) return `Array(${o.length})`;
    const out = {};
    for (const k of Object.keys(o).slice(0, 60)) out[k] = depth > 0 ? shape(o[k], depth - 1) : typeof o[k];
    return out;
  }
  const benchShape = await bench.evaluate(`(${shape.toString()})(window.__gwX, 1)`);
  const houseShape = await page.evaluate(`(${shape.toString()})(window.__blk, 0)`);
  console.log(JSON.stringify({ bench: benchShape, house: houseShape }, null, 1));
} finally {
  await browser.close();
}
