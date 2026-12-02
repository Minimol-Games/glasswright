// Abre o HTML de referência num navegador headless (Edge ou Chrome já instalados, via playwright-core)
// e espera a casa (window.__blk) e a bancada (iframe, window.__gwX) ficarem prontas.
import { chromium } from "playwright-core";
import { existsSync, readFileSync, writeFileSync, mkdtempSync } from "node:fs";
import { tmpdir } from "node:os";
import { resolve, dirname, join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));

/** Raiz do repositório (Standalone/). */
export const repoRoot = resolve(here, "..", "..", "..");

/** Caminho do HTML de referência; GW_HTML sobrescreve. */
export const htmlPath = resolve(process.env.GW_HTML ?? resolve(repoRoot, "..", "Ref", "26-nova-demo-v10.3.html"));

const browserCandidates = [
  process.env.GW_BROWSER,
  "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe",
  "C:/Program Files/Microsoft/Edge/Application/msedge.exe",
  "C:/Program Files/Google/Chrome/Application/chrome.exe",
  "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
  "/usr/bin/google-chrome",
].filter(Boolean);

export function findBrowser() {
  const found = browserCandidates.find((p) => existsSync(p));
  if (!found) throw new Error("Nenhum Chrome/Edge encontrado. Defina GW_BROWSER com o caminho do executável.");
  return found;
}

/**
 * Abre o jogo e devolve { browser, page, bench } prontos.
 * @param {{lang?: "pt-BR"|"en"|"es", width?: number, height?: number, fresh?: boolean}} opts
 */
export async function openGame({ lang = "pt-BR", width = 1920, height = 1080, fresh = true, patchHtml = null } = {}) {
  if (!existsSync(htmlPath)) throw new Error(`HTML de referência não encontrado: ${htmlPath} (defina GW_HTML).`);
  // patchHtml(texto) devolve uma cópia alterada do HTML (ex.: expor funções internas da bancada no __gwX).
  // A cópia vai para a pasta temporária do sistema; o HTML de referência nunca é alterado.
  let source = htmlPath;
  if (patchHtml) {
    const original = readFileSync(htmlPath, "utf8");
    const patched = patchHtml(original);
    if (patched === original) throw new Error("patchHtml não alterou o HTML (o trecho procurado mudou?).");
    source = join(mkdtempSync(join(tmpdir(), "gw-extract-")), "demo.html");
    writeFileSync(source, patched, "utf8");
  }
  const browser = await chromium.launch({ executablePath: findBrowser(), headless: true, args: ["--autoplay-policy=no-user-gesture-required"] });
  const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: 1 });
  const page = await context.newPage();
  page.on("pageerror", (e) => console.warn("[página] erro:", e.message));

  const url = pathToFileURL(source).href + (lang === "pt-BR" ? "" : `?lang=${lang}`);
  if (fresh) {
    // Cada execução começa de um jogo novo: limpa o localStorage antes de qualquer script do jogo.
    await page.addInitScript(() => { try { if (!sessionStorage.getItem("gwx")) { localStorage.clear(); sessionStorage.setItem("gwx", "1"); } } catch {} });
  }
  await page.goto(url, { waitUntil: "load" });
  await page.waitForFunction(() => window.__blk && window.__blk.NV && window.__blk.GW, null, { timeout: 60000 });
  await page.waitForFunction(() => {
    const f = document.getElementById("gwFrame");
    return !!(f && f.contentWindow && f.contentWindow.__gwX && f.contentWindow.__gwX.f2);
  }, null, { timeout: 60000 });

  const frameHandle = await page.$("#gwFrame");
  const bench = await frameHandle.contentFrame();
  return { browser, page, bench };
}
