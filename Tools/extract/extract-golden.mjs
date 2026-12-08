// Gera os valores dourados chamando as funções REAIS do HTML montado (CONVENCOES §10).
// Saída: Assets/_Glasswright/Tests/Golden/<grupo>.json, cada um com { source, cases: [{ args, result }] }.
// Os testes EditMode do Core comparam o porte com estes arquivos. Nunca editar à mão.
//
// Grupos:
//   house-geometry  NV.cm, NV.geo, NV.cotas, NV.arcoNome, NV.dimTxt, NV.redondo (por vitral)
//   calendar        NV.dataD, NV.dataTxt (dias 1–60)
//   glass           NV.r1, NV.vidArea, NV.vidNeed (por encomenda), NV.vidCusto (grade de pedidos)
//   gallery         NV.galArea/galTamNome/galNeed (peças) e f.galValor (estreia, já exposto, cópia)
//   payment         f.pagamento (encomenda × peças, com e sem a limpeza) e f.pagamentoPedido (tamanho)
//   titles          f.titulo (prestígio 0–220)
//   pieces          __gwX.z1: número de peças por vitral × corte × tamanho × escala
//
// Uso: node extract-golden.mjs   (sempre em PT-BR: os textos dourados são da língua-base)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { safeJson } from "./lib/json.mjs";
import { writeJson } from "./lib/write.mjs";

const outDir = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden");
const HOUSE_SRC = "app.js (casa) · window.__blk.NV";
const BENCH_SRC = "bancada · window.__gwX";

function save(name, data) {
  writeJson(resolve(outDir, `${name}.json`), data);
  const n = Object.values(data).reduce((s, g) => s + (g.cases ? g.cases.length : 0), 0);
  console.log(`  ${name}.json: ${n} casos`);
}

const { browser, page, bench } = await openGame();
try {
  const safe = safeJson.toString();

  // ---------- casa ----------
  const house = await page.evaluate(`(() => {
    const safe = ${safe};
    const NV = window.__blk.NV, X = NV.X, out = {};
    const call = (fn, ...args) => { try { return safe(fn(...args)); } catch (e) { return { error: String(e.message || e) }; } };
    const vitrais = Object.keys(X.Z2);

    out.geometry = {
      source: "${HOUSE_SRC}: cm, geo, cotas, arcoNome, dimTxt(v, true), redondo",
      cases: vitrais.map((id) => { const v = X.Z2[id]; return { args: [id], result: {
        cm: call(NV.cm, v), geo: call(NV.geo, v), redondo: call(NV.redondo, v),
        cotas: (call(NV.cotas, v) || []).map((c) => ({ k: c.k, rot: c.rot, inst: c.inst, real: c.real })),
        arcoNome: call(NV.arcoNome, v), dimTxt: call(NV.dimTxt, v, true) } }; }),
    };

    out.calendar = {
      source: "${HOUSE_SRC}: dataD, dataTxt",
      cases: Array.from({ length: 60 }, (_, i) => i + 1).map((dia) => {
        const d = NV.dataD(dia), t = NV.dataTxt(dia);
        return { args: [dia], result: { y: d.getFullYear(), m: d.getMonth() + 1, d: d.getDate(), weekday: d.getDay(), curto: t.curto, longo: t.longo } };
      }),
    };

    const r1Inputs = [0, 0.04, 0.05, 0.049999, 0.15, 0.25, 0.35, 0.45, 1.05, 1.15, 2.25, 0.1 + 0.2, 0.7 * 3, 1.0049, 3.95];
    out.r1 = { source: "${HOUSE_SRC}: r1 (arredonda a 0,1 com +1e-6)", cases: r1Inputs.map((x) => ({ args: [x], result: NV.r1(x) })) };
    out.m2Txt = { source: "${HOUSE_SRC}: m2Txt (pt-BR)", cases: r1Inputs.map((x) => ({ args: [x], result: NV.m2Txt(x) })) };

    const orders = Object.keys(X.M2);
    out.vidArea = { source: "${HOUSE_SRC}: vidArea", cases: orders.map((e) => ({ args: [e], result: NV.vidArea(e) })) };
    out.vidNeed = { source: "${HOUSE_SRC}: vidNeed (ordem das famílias preservada)", cases: orders.map((e) => ({ args: [e], result: safe(NV.vidNeed(e)) })) };

    const fams = Object.keys(NV.FAMPRECO), qs = [0, 0.05, 0.1, 0.15, 0.2, 0.21, 0.3, 0.45, 0.5, 0.95, 1, 1.3, 2.05];
    const custo = [];
    for (const f of fams) for (const q of qs) custo.push({ args: [{ [f]: q }], result: NV.vidCusto({ [f]: q }) });
    for (const e of orders) { const n = NV.vidNeed(e); custo.push({ args: [safe(n)], result: NV.vidCusto(n) }); }
    out.vidCusto = { source: "${HOUSE_SRC}: vidCusto (ceil a 0,2 m² × FAMPRECO, round)", cases: custo };

    const pecas = [0, 1, 12, 24, 47, 48, 49, 60, 61, 100, 120, 121, 192, 200, 201, 300, 320, 321, 432, 450, 451, 600, 800, 1000];
    out.galArea = { source: "${HOUSE_SRC}: galArea", cases: pecas.map((p) => ({ args: [p], result: NV.galArea(p) })) };
    out.galTamNome = { source: "${HOUSE_SRC}: galTamNome (pt-BR)", cases: pecas.map((p) => ({ args: [p], result: NV.galTamNome(p) })) };
    out.galNeed = { source: "${HOUSE_SRC}: galNeed", cases: vitrais.flatMap((v) => [48, 108, 192, 300, 432].map((p) => ({ args: [v, p], result: safe(NV.galNeed(v, p)) }))) };
    return out;
  })()`);

  // ---------- bancada ----------
  const benchOut = await bench.evaluate(`(() => {
    const safe = ${safe};
    const X = window.__gwX, f = X.f, out = {};
    const clone = (o) => JSON.parse(JSON.stringify(o || {}));

    // galValor: estado controlado (estreia, desenho já exposto, cópia de um já vendido) e restaurado no fim.
    const galJa0 = clone(f.s.galJa), galVit0 = clone(f.s.galVit);
    const cortes = ["classico", "radial", "chumbo", "estrutura"];
    const pecas = [12, 24, 48, 60, 61, 108, 120, 121, 192, 200, 201, 300, 320, 321, 432, 450, 451, 600, 1000];
    const gv = [];
    for (const v of Object.keys(X.Z2)) for (const c of cortes) for (const p of pecas) {
      f.s.galJa = {}; f.s.galVit = {};
      const estreia = f.galValor(v, c, p);
      f.s.galVit = { [v]: 1 };
      const exposto = f.galValor(v, c, p);
      f.s.galJa = { [f.galChave(v, c, p)]: 1 };
      const copia = f.galValor(v, c, p);
      gv.push({ args: [v, c, p], result: { estreia, exposto, copia } });
    }
    f.s.galJa = galJa0; f.s.galVit = galVit0;
    out.galValor = { source: "${BENCH_SRC}.f.galValor (gw103_galValor)", cases: gv };

    const pay = [];
    for (const e of Object.keys(X.M2)) {
      pay.push({ args: [e, null], result: f.pagamento(e) });
      for (const p of [0, 12, 24, 48, 49, 50, 60, 100, 108, 125, 192, 300, 432]) pay.push({ args: [e, p], result: f.pagamento(e, p) });
    }
    out.pagamento = { source: "${BENCH_SRC}.f.pagamento (A0), jogo novo, limpeza padrão", cases: pay };
    // Com a limpeza feita pela casa (oficio.limpeza "pular"), f.pagamento conta 0 folhas sujas.
    const limpeza0 = f.s.opcoes["oficio.limpeza"];
    f.s.opcoes["oficio.limpeza"] = "pular";
    const paySem = [];
    for (const e of Object.keys(X.M2)) {
      paySem.push({ args: [e, null], result: f.pagamento(e) });
      for (const p of [0, 48, 108, 192]) paySem.push({ args: [e, p], result: f.pagamento(e, p) });
    }
    f.s.opcoes["oficio.limpeza"] = limpeza0;
    out.pagamentoSemLimpeza = { source: "${BENCH_SRC}.f.pagamento (A0), jogo novo, oficio.limpeza pular", cases: paySem };
    out.pagamentoPedido = { source: "${BENCH_SRC}.f.pagamentoPedido (Xa)", cases: [null, 0, 1, 12, 40, 48, 59, 60, 61, 100, 108, 192, 300, 432, 600, 1000].map((t) => ({ args: [t], result: f.pagamentoPedido(t == null ? {} : { tamanho: t }) })) };

    out.titulo = { source: "${BENCH_SRC}.f.titulo", cases: Array.from({ length: 45 }, (_, i) => i * 5).map((p) => { const t = f.titulo(p); return { args: [p], result: { nome: t.nome, pontos: t.pontos, prox: t.prox ? { nome: t.prox.nome, pontos: t.prox.pontos } : null } }; }) };

    const tam = { classico: [48, 108, 192, 300, 432], radial: [60, 108, 180, 252, 360], chumbo: [48, 108, 192, 300, 432], estrutura: [48, 108, 192, 300, 432] };
    const pc = [];
    for (const v of Object.keys(X.Z2)) for (const c of cortes) for (const t of tam[c]) for (const esc of ["curta", "real"]) {
      let r; try { r = X.z1(X.Z2[v], c, t, esc); } catch (e) { r = { error: String(e.message || e) }; }
      pc.push({ args: [v, c, t, esc], result: r ?? null });
    }
    out.pieces = { source: "${BENCH_SRC}.z1 (vitral, corte, tamanho, escala)", cases: pc };
    return safe(out);
  })()`);

  console.log("Dourados:");
  save("house-geometry", { geometry: house.geometry });
  save("calendar", { calendar: house.calendar });
  save("glass", { r1: house.r1, m2Txt: house.m2Txt, vidArea: house.vidArea, vidNeed: house.vidNeed, vidCusto: house.vidCusto });
  save("gallery", { galArea: house.galArea, galTamNome: house.galTamNome, galNeed: house.galNeed, galValor: benchOut.galValor });
  save("payment", { pagamento: benchOut.pagamento, pagamentoSemLimpeza: benchOut.pagamentoSemLimpeza, pagamentoPedido: benchOut.pagamentoPedido });
  save("titles", { titulo: benchOut.titulo });
  save("pieces", { pieces: benchOut.pieces });
} finally {
  await browser.close();
}
