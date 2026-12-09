// Extrai da bancada do HTML montado o pano no ponteiro (D03), na tela REAL da bancada (gr, montada à mão, sem o laço
// do navegador: cada quadro é um atualizar (Vs) com dt fixo): a etapa de preparar (ts: as sujas na bandeja de limpeza,
// escalaAlvo, as outras ocultas), o pointerdown/pointermove/pointerup do canvas (traço do pano, gesto por clique
// com acesso.gestos_clique, varrer com oficio.limpeza "rapida"), a peça limpa indo para as vagas das limpas (rs), o
// montar sozinho ,6 s depois da última (v6, y6, com o _layout das que estavam na bandeja), o "Montar já" com sujas
// ainda (y6) e o pano no montar (L2). Os eventos vão no golden em px da mesa e da tela, para o porte repetir.
// Nunca editar a saída à mão (CONVENCOES §11).
//
// Saída: Assets/_Glasswright/Tests/Golden/bench-cloth-input.json:
//   { source, dt, tray: { x, y, w, h }, cleanSlots: { x, y, w, h }, cases: [ { name, order, window, cut, size, scale,
//     seed, tableSeed, dirty, kind, options, steps: [ passo ] } ] }
//   passo: { op: "abrir" | "down" | "move" | "up" | "tick" | "montarJa" | "pano", w: [x, y] (mesa), s: [x, y] (tela),
//     n (quadros, no tick), snap? } e snap = { stage, cloth (B), stroke: null | { quick, touched: [índices] },
//     sweep (_2 ativo), auto (Q2.auto), held: índice | null, hidden: [índices], pieces: [ { index, id, x, y, scale,
//     tray, hidden, clean, fraction, click, glow } ] (sujas e as que estiveram na bandeja) }
//   índices em v.pecas; x, y é o destino da peça (anim.x1, y1 se está andando). assemble: o que o _layout do y6 leu
//   ao entrar (homeZoom = zCasa, zones: _zonasMundo(zCasa), flags: as opções da mesa que mudam as zonas, pieces: [ { x, y, rot, back, placed, scale } ], gridMasks: as células da _mascara).
//
// houseCleans: a opção "A casa faz" na limpeza (oficio.limpeza = pular) trocada no preparar (bs).
// completeDirty: "Montar já" com sujas, todas as peças direto no lugar (colocarDireto) e o sujaFade do ns.
// Uso: node extract-bench-cloth-input.mjs   (GW_BROWSER para escolher o navegador)
import { resolve } from "node:path";
import { openGame, repoRoot } from "./lib/game.mjs";
import { writeJson } from "./lib/write.mjs";

const goldenOut = resolve(repoRoot, "Assets", "_Glasswright", "Tests", "Golden", "bench-cloth-input.json");
const SRC = "bancada · gr (tela real, montada à mão), ts, pointerdown/ha/A6 do canvas (K, ss, l0, ia, " +
  "limpandoClique, q7, _2), E5 com rs, v6/Q2.auto, y6 (_layout com C2(semente ^ 99)), L2, Vs com dt fixo";
const DT = 1 / 60;

const rep = (h, a, b) => {
  if (!h.includes(a)) throw new Error("trecho do HTML não encontrado: " + a);
  return h.replace(a, b);
};
const patch = (h) => {
  h = rep(h, "__gwX={f,L,R,U,", "__gwX={get gr(){return gr},get M2(){return M2},get I1(){return I1},get y5(){return y5},f,L,R,U,");
  h = rep(h, 'function ts(){S="preparar"',
    "window.__gwT={get S(){return S},get B(){return B},get K(){return K},get Q2(){return Q2},get _2(){return _2}," +
    "get q(){return q},get v(){return v},get H2(){return H2},y6:()=>y6(),L2:()=>L2(),Vs:(A)=>Vs(A),bs:(A,F)=>bs(A,F)};" +
    'function ts(){S="preparar"');
  // O que o _layout do y6 lê: as posições, o zCasa e as máscaras (_mascara, com a escala vista do momento).
  h = rep(h, 'function y6(){if(S==="montar")return;', 'function y6(){if(S==="montar")return;window.__gwY6&&window.__gwY6(v);');
  return h;
};

// order: a encomenda; options: opcoes do jogo; script(ctx): os passos.
const CASES = [
  { name: "e02-traco", order: "E02", seed: 1234567, options: {}, script: "strokes" },
  { name: "e05-clique", order: "E05", seed: 7654321, options: { "acesso.gestos_clique": "ligado" }, script: "clicks" },
  { name: "e10-rapida", order: "E10", seed: 424242, options: { "oficio.limpeza": "rapida" }, script: "quick" },
  { name: "e07-montar-ja", order: "E07", seed: 99991, options: {}, script: "assembleNow" },
  { name: "e02-completa-suja", order: "E02", seed: 2468, options: {}, script: "completeDirty" },
  { name: "e07-casa-limpa", order: "E07", seed: 13579, options: {}, script: "houseCleans" },
];

const { browser, bench } = await openGame({ patchHtml: patch });
try {
  const meta = await bench.evaluate(() => ({ tray: window.__gwX.I1, cleanSlots: window.__gwX.y5 }));
  const cases = [];
  for (const c of CASES) {
    const r = await bench.evaluate(async ({ c, DT }) => {
      const X = window.__gwX, f = X.f;
      X.R.movReduzido = true;
      Object.assign(f.s.opcoes, { "oficio.limpeza": "completa", "acesso.gestos_clique": "desligado",
        "mesa.rotacao": "ligada", "mesa.viradas": "ligada", "mesa.mao_guia": "desligada", "mesa.blocos": "desligada" },
      c.options);
      const M = X.M2[c.order];
      f.aceitar(c.order, M.corte, M.tamanho);
      const enc = f.enc(c.order);
      enc.semente = c.seed;
      enc.sementeMesa = (c.seed ^ 1540483477) >>> 0;
      const scr = X.gr({ enc: c.order });
      document.body.append(scr.el);
      scr.entrar?.();
      const T = window.__gwT, v = T.v, H2 = T.H2;
      // A tela lógica → cliente: R.logico é afim; inverte por dois pontos.
      const a = X.R.logico({ clientX: 0, clientY: 0 }), b = X.R.logico({ clientX: 1000, clientY: 1000 });
      const toClient = (s) => ({ x: (s.x - a.x) * 1000 / (b.x - a.x), y: (s.y - a.y) * 1000 / (b.y - a.y) });
      const steps = [];
      const idx = (p) => v.pecas.indexOf(p);
      const trayEver = new Set();
      const tx = (p) => (p.anim ? p.anim.x1 : p.x), ty = (p) => (p.anim ? p.anim.y1 : p.y);
      const snap = () => {
        for (const p of v.pecas) if (p.naBandejaLimpeza) trayEver.add(p);
        const pieces = v.pecas.filter((p) => p.suja || trayEver.has(p)).map((p) => ({
          index: idx(p), id: p.id, x: tx(p), y: ty(p), rot: p.rot, back: !!p.verso, scale: p.escalaAlvo ?? 1, tray: !!p.naBandejaLimpeza,
          hidden: !!p.oculta, clean: !p.suja || p.suja.limpa, fraction: p.suja ? p.suja.fracaoLimpa() : 1,
          click: p.limpandoClique ?? null, glow: p.limpaBrilho ?? 0, placed: !!p.enc, fade: p.sujaFade ?? null }));
        return { stage: T.S, cloth: T.B, stroke: T.K ? { quick: !!T.K.rapida,
          touched: T.K.tocadas ? [...T.K.tocadas].map(idx) : [] } : null, sweep: !!T._2,
          auto: T.Q2?.auto ?? null, held: T.q ? idx(T.q.pecas[0]) : null,
          hidden: v.pecas.map((p, i) => (p.oculta ? i : -1)).filter((i) => i >= 0), pieces };
      };
      const ev = (type, w) => {
        const s = v.mundoParaTela(w.x, w.y), cl = toClient(s);
        H2.dispatchEvent(new PointerEvent(type, { clientX: cl.x, clientY: cl.y, button: 0, buttons: type === "pointerup" ? 0 : 1,
          pointerId: 1, pointerType: "mouse", isPrimary: true, bubbles: true, cancelable: true }));
        return { w: [w.x, w.y], s: [s.x, s.y] };
      };
      const down = (w, record = true) => { const e = ev("pointerdown", w); steps.push({ op: "down", ...e, snap: record ? snap() : undefined }); };
      const move = (w, record = false) => { const e = ev("pointermove", w); steps.push({ op: "move", ...e, snap: record ? snap() : undefined }); };
      const up = (w) => { const e = ev("pointerup", w); steps.push({ op: "up", ...e, snap: snap() }); };
      const tick = (n, record = true) => { for (let i = 0; i < n; i++) T.Vs(DT); steps.push({ op: "tick", n, snap: record ? snap() : undefined }); };
      let assemble = null;
      window.__gwY6 = (m) => {
        assemble = { homeZoom: m.zCasa, zones: m._zonasMundo(m.zCasa).map((z) => [z.x, z.y, z.w, z.h]),
          flags: { objective: !!m.o.objetivo, saucer: !!m.o.pires, reserve: !!m.o.ftqReserva, ref: m.refModo ?? null,
            refMin: !!m.refMinimizada }, pieces: m.pecas.map((p) => ({ x: p.x, y: p.y, rot: p.rot, back: !!p.verso,
          placed: !!p.enc, scale: p.escalaVis ?? 1 })), gridMasks: m.pecas.map((p) => (p.enc ? [] : Array.from(m._mascara(p)))) };
      };
      steps.push({ op: "abrir", snap: snap() });
      tick(60);
      // A peça em zigue-zague, como a limpeza da casa (Es): 5 passadas, 6 pontos por passada, um quadro entre elas.
      const zigzag = (p) => {
        const s = Math.max(p.bb.w, p.bb.h) * v.s * (p.escalaVis || 1) * .5, x0 = p.x, y0 = p.y;
        const pts = [];
        for (let k = 0; k <= 30; k++) {
          const z = k / 30, f2 = z * 5, z1 = f2 % 1, even = Math.floor(f2) % 2 === 0;
          pts.push({ x: x0 + s * (even ? -1 + 2 * z1 : 1 - 2 * z1) * .95, y: y0 + s * (-.85 + 1.7 * z) });
        }
        return pts;
      };
      const dirtyLeft = () => v.pecas.filter((p) => p.suja && !p.suja.limpa && !p.oculta);
      if (c.script === "strokes") {
        for (let n = 0; n < 6 && dirtyLeft().length; n++) {
          const p = dirtyLeft()[0];
          const pts = zigzag(p);
          down(pts[0]);
          for (let k = 1; k < pts.length; k++) { move(pts[k], k % 10 === 0); tick(1, false); }
          up(pts.at(-1));
          tick(6);
        }
        // Um clique fora das sujas, no tabuleiro: não pega nada (a peça limpa está nas vagas).
        tick(50);
      } else if (c.script === "clicks") {
        const ps = dirtyLeft();
        for (const p of ps) { down({ x: p.x, y: p.y }); up({ x: p.x, y: p.y }); tick(10); }
        tick(30);
        tick(50);
      } else if (c.script === "quick") {
        const I1 = X.I1;
        // Um clique numa peça limpa visível fora da bandeja não existe (estão ocultas): começa no vão da bandeja.
        const start = v.telaParaMundo(I1.x + 30, I1.y + I1.h - 30);
        down(start);
        for (let k = 1; k <= 24; k++) {
          const s = v.mundoParaTela(start.x, start.y);
          move(v.telaParaMundo(s.x + k * 25, s.y - k * 3), k % 6 === 0);
          tick(1, false);
        }
        up(v.telaParaMundo(I1.x + 30 + 24 * 25, I1.y + I1.h - 30 - 72));
        tick(20);
        tick(40);
        tick(40);
      } else if (c.script === "assembleNow") {
        T.y6();
        steps.push({ op: "montarJa", snap: snap() });
        tick(60);
        // Sem o pano, apertar numa suja pega a peça.
        const p = dirtyLeft()[0];
        down({ x: p.x, y: p.y });
        up({ x: p.x, y: p.y });
        tick(30);
        T.L2();
        steps.push({ op: "pano", snap: snap() });
        const q2 = dirtyLeft()[0];
        const pts = zigzag(q2);
        down(pts[0]);
        for (let k = 1; k < pts.length; k++) { move(pts[k], k % 10 === 0); tick(1, false); }
        up(pts.at(-1));
        tick(6);
        T.L2();
        steps.push({ op: "pano", snap: snap() });
      } else if (c.script === "houseCleans") {
        // Uma suja meio esfregada e, no preparar, a opção "A casa faz" na limpeza (bs, oficio.limpeza = pular): todas
        // limpas na hora, sem o E5, e o montar sozinho ,6 s depois (v6).
        const p = dirtyLeft()[0];
        const pts = zigzag(p).slice(0, 12);
        down(pts[0]);
        for (let k = 1; k < pts.length; k++) { move(pts[k], k % 6 === 0); tick(1, false); }
        up(pts.at(-1));
        tick(6);
        f.s.opcoes["oficio.limpeza"] = "pular";
        T.bs("oficio.limpeza", "pular");
        steps.push({ op: "casaLimpa", snap: snap() });
        tick(12);
        tick(24);
        tick(1);
        tick(30);
      } else if (c.script === "completeDirty") {
        // "Montar já" com as sujas e todas as peças direto no lugar (colocarDireto): a última fecha a janela (ns), que
        // dá o sujaFade às ainda sujas; o laço apaga a sujeira em ,8 s e limpa a máscara.
        T.y6();
        steps.push({ op: "montarJa", snap: snap() });
        tick(30);
        for (const p of v.pecas) if (!p.enc) v.colocarDireto(p);
        steps.push({ op: "colocarTudo", snap: snap() });
        for (let n = 0; n < 4; n++) tick(12);
        tick(1);
        tick(1);
      }
      window.__gwY6 = null;
      scr.sair?.();
      scr.el.remove();
      return { window: M.vitral.toUpperCase(), cut: enc.corte, size: enc.tamanho, scale: enc.escala ?? null,
        seed: enc.semente, tableSeed: enc.sementeMesa, dirty: v.pecas.filter((p) => p.suja).length,
        kind: v.pecas.find((p) => p.suja)?.suja.tipo ?? null, assemble, steps };
    }, { c: { name: c.name, order: c.order, seed: c.seed, options: c.options, script: c.script }, DT });
    cases.push({ name: c.name, order: c.order, ...r, options: c.options });
    const last = r.steps.filter((s) => s.snap).at(-1).snap;
    console.log(`  ${c.name}: ${r.steps.length} passos, ${r.dirty} sujas (${r.kind}), etapa final ${last.stage}, ` +
      `limpas ${last.pieces.filter((p) => p.clean).length}/${last.pieces.length}`);
  }
  writeJson(goldenOut, { source: SRC, dt: DT, tray: meta.tray, cleanSlots: meta.cleanSlots, cases }, ["w", "s", "hidden", "touched", "gridMasks", "zones"]);
  console.log(`bench-cloth-input: ${cases.length} casos -> ${goldenOut}`);
} finally {
  await browser.close();
}
