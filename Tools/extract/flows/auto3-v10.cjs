// Cópia de tests/v10/auto3.js do repositório do HTML (tag v10.3), sem mudanças: o roteiro que joga
// os dias 1–10 da demo (fim esperado: 595 xelins). Usado por ../capture-gallery.mjs para tirar os prints.
// v9 auto3 (trilha F): base v8.1 + calendario +1 por virada (sem saltos), caixote de 1 clique, correio com cartao do Sr. Hale e catalogo, E03 aceita sem vidro.
// medicao com fita de linho (G), bancada via GW.benchDone (B). Confere NV.saida() nunca vazio a cada volta.
// Env novas: GW_V9_COMPRA=1 (E03 aceita sem vidro: compra, vira a folha, charrete no patio, descarrega). Env: GW_V8_START=beat2 (pula E01/E02 por estado), GW_V8_STOPDIA=n (para no dia n), GW_V8_NOGAL=1 (nao faz o ciclo da galeria)
module.exports=async(p,fr,h)=>{
 const dias=new Set(); const saidaVazia=[]; const saltos=[]; let diaAnt=null;
 const S=async(n)=>{const s=await h.state(); const x=await h.ev(()=>({dia:__blk.GW.X.f.s.dia,beat:__blk.game.beat,gal:__blk.game.gal&&__blk.game.gal.estado,coins:__blk.game.coins,saida:__blk.NV.saida().map(q=>q.k).join('+'),inc:__blk.NV.incoerencias().join(',')})); dias.add(x.dia); if(diaAnt!==null && x.dia-diaAnt>1) saltos.push(n+": "+diaAnt+"->"+x.dia); diaAnt=x.dia; if(!x.saida) saidaVazia.push(n+' dia '+x.dia); console.log(new Date().toISOString().slice(11,19), n, s.scr||s.room, JSON.parse(s.de).cur, JSON.parse(s.de).panels, JSON.stringify(JSON.parse(s.de).o), 'dia',x.dia,'beat',x.beat,'gal',x.gal,'$',x.coins,'saida',x.saida||'VAZIA',x.inc?'INCOER '+x.inc:'');};
 // D (F-02/F-05): todo texto espera o clique. lerTudo() le (Enter) cada fala/banner/legenda aberta ate nao sobrar nenhuma.
 let lidos=0;
 const lerTudo=async(ms=40000)=>{ const t0=Date.now(); while(Date.now()-t0<ms){ const a=await h.ev(()=>{if(document.querySelector('#gwDay.on')) return {m:true,t:'dia'}; if(document.querySelector('.gw94Ov')) return {m:true,t:'takeover94'}; if(__blk.GWL8&&__blk.GWL8.SCR&&__blk.GWL8.SCR.cartao&&__blk.GWL8.SCR.cartao.S) return {m:true,t:'cartaoFerr'}; const a=__blk.GWLE&&__blk.GWLE.ativo(); return a?{m:!!a.modal,t:a.tipo}:null}); if(!a) return true; lidos++; if(a.m) await h.key('Enter'); else await h.ev(()=>__blk.GWLE.toque()); await h.wait(450);} if(ms>=20000) console.log('lerTudo: texto nao fechou', await h.ev(()=>{const a=__blk.GWLE.ativo(),n=__blk.state.scr; return JSON.stringify({t:a&&a.tipo,m:a&&a.modal,lido:a&&a.tLido,cur:a&&a.cur&&a.cur.feito,day:!!document.querySelector('#gwDay.on'),scr:n&&n.id,step:n&&n.step,cap:document.querySelector('#caption').textContent.slice(0,80),bub:[...document.querySelectorAll('.bubble,.gwBal')].map(b=>b.textContent.slice(0,60)),ban:document.querySelector('#banner.on')&&document.querySelector('#banner').textContent.slice(0,80),paused:__blk.NV.paused,mode:__blk.GW.mode})})); return false; };
 const focoOk=(re)=>h.ev((re)=>{const s=__blk.state; if(s.switching||s.scene!=='S')return false; const n=s.scr; if(!n||n.busy) return false; const f=n.focus; if(!f) return false; const v=typeof f.verb=='function'?f.verb():f.verb; return new RegExp(re).test(v) && (!f.on||f.on());},re);
 h.act=async(re,ms=60000)=>{ const t0=Date.now(); while(Date.now()-t0<ms){ await lerTudo(8000); let ok=false; try{ok=await focoOk(re);}catch(e){} if(ok){ await h.key('Enter'); await h.wait(300); return true;} await h.wait(250);} console.log('TIMEOUT act',re, await h.ev(()=>{const n=__blk.state.scr,f=n&&n.focus,a=__blk.GWLE.ativo(); return JSON.stringify({scene:__blk.state.scene,sw:__blk.state.switching,scr:n&&n.id,sub:n&&n.sub,step:n&&n.step,busy:n&&n.busy,verb:f&&(typeof f.verb=='function'?f.verb():f.verb),on:f&&f.on?f.on():null,le:a&&{t:a.tipo,m:a.modal},day:!!document.querySelector('#gwDay.on'),ban:!!document.querySelector('#banner.on'),cap:document.querySelector('#caption').textContent.slice(0,60),mail:__blk.game.mail.map(m=>m.k)})})); return false; };
 h.banner=async(ms=60000)=>{ const t0=Date.now(); while(Date.now()-t0<ms){ const b=await h.ev(()=>{const on=document.querySelector('#banner.on'); if(!on) return 0; return document.querySelector('#bannerBtn').style.display!=='none'?2:1;}); if(b===2){ await h.key('Enter'); await h.wait(400); return true;} if(b===1||!(await h.ev(()=>!__blk.GWLE.ativo()))) await lerTudo(4000); await h.wait(250);} console.log('TIMEOUT banner'); return false; };

 h.hold = async (ms) => { await p.keyboard.down('Enter'); await h.wait(ms); await p.keyboard.up('Enter'); };
 const comoFoco = (acc) => h.ev((acc) => { const n = __blk.state.scr, D = __blk.GWdbg(); D.As(n, acc === 'massa' ? n.hM : n.GWhP); }, acc);
 const bate = async () => { while (await h.ev(() => { const n = __blk.state.scr; return n && n.id === 'expedicao' && n.step === 4 && n.GWs.lid; })) { const w = await h.ev(() => { const S = __blk.state.scr.GWs; if (!S.on) return 0; const ph = (performance.now() - S.bt) % 600; return (600 - ph) % 600; }); if (w) await h.wait(w); await h.key('Enter'); await h.wait(150); } };
 await h.wait(4000);
 await fr().click('text=Clique para começar'); await h.wait(2500);
 await fr().click('text=Novo jogo'); await h.wait(2500);
 /* v10 B2: sem a tela 'Como voce quer jogar' o Novo jogo ja entra na casa */ try{ if(!(await h.until(()=>__blk.GW.mode==='house',15000))) await fr().getByRole('button',{name:'Começar',exact:true}).click({noWaitAfter:true,timeout:60000}); }catch(e){} await h.until(()=>__blk.GW.mode==='house',120000); await h.wait(3500);
 await h.ts(5); await h.ev(()=>__blk.vidCheat());
 /* v10 D: GW_OPC='{"oficio.massa":"automatica",...}' liga as opcoes da matriz de QA */
 if(process.env.GW_OPC){ const O=JSON.parse(process.env.GW_OPC); await h.ev((O)=>{const f=__blk.GW.X.f; for(const k in O) f.setOpcao(k,O[k]); f.salvar&&f.salvar(true);},O); console.log('OPCOES', JSON.stringify(await h.ev((ks)=>ks.map(k=>k+'='+__blk.GW.X.f.opcao(k)),Object.keys(O)))); }
 if(process.env.GW_V8_START==='beat2'){ await h.ev(()=>{const NV=__blk.NV,d=__blk.game; d.sheets={}; for(const e of ['E01','E02']){ d.o[e]='carta'; NV.accept(e); d.measured=true; d.built=true; d.panels='mesa'; d.installed=true; NV.deliver(e); NV.newDay('entrega'); } d.mail=d.mail.filter(m=>m.k!=='postal'&&m.k!=='ada'); d.ftue=2; }); await h.wait(1500); }
 const st=()=>p.evaluate(()=>{const d=__blk.game; return {mail:d.mail.length, cur:d.cur, kind:d.kind, measured:d.measured, built:d.built, panels:d.panels, installed:d.installed, fim:d.fim, mode:__blk.GW.mode, ftue:d.ftue}});
 const doMail=async()=>{ await lerTudo(); await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(1500); await lerTudo(); await h.go('cor');
   for (let i=0;i<10;i++){ await lerTudo(); const it=await h.ev(()=>__blk.game.mail[0]&&__blk.game.mail[0].k); if(!it) break;
     if(await h.ev(()=>!(__blk.state.scene==='S'&&__blk.state.scr&&__blk.state.scr.id==='correio'))){ await h.until(()=>!__blk.state.switching,20000); await lerTudo(); if(await h.ev(()=>__blk.state.scene==='S')){ await h.key('Escape'); await h.wait(1500);} await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(1500); await lerTudo(); await h.go('cor'); await lerTudo(); }
     if(it==='pag'||it==='pres'||it==='disco'){ await h.act('barbante'); for(let w=0;w<40;w++){ if(await h.ev((k)=>__blk.game.mail[0]?.k!==k||__blk.game.mail.length===0,it)) break; await lerTudo(4000); if(await h.ev(()=>!!document.querySelector('#banner.on'))){ await h.key('Enter'); } else if(await h.ev(()=>{const n=__blk.state.scr; const f=n&&n.focus; const v=f&&(typeof f.verb=='function'?f.verb():f.verb); return /lata|Guardar|barbante/.test(v||'');})) { await h.key('Enter'); } await h.wait(1000);} await h.wait(500);}
     else if(it==='postal'){ await h.act('postal'); await h.until(()=>__blk.game.mail[0]?.k!=='postal'||__blk.state.scr.sub===2,40000); if(await h.ev(()=>__blk.game.mail[0]?.k==='postal')) await h.act('Guardar o postal',30000); await h.until(()=>__blk.game.mail[0]?.k!=='postal',40000);}
     else { const n0=await h.ev(()=>__blk.game.mail.length); if(process.env.GW_V9_COMPRA && await h.ev(()=>__blk.game.mail[0]&&__blk.game.mail[0].eid==='E03')) await h.ev(()=>{const d=__blk.game; for(const k of Object.keys(d.vid.stock)) d.vid.stock[k]=0; __blk.NV.save();}); await h.act('Abrir'); await h.until(()=>__blk.state.scr.sub===2||__blk.game.mail.length<n0,60000); if(!(process.env.GW_V9_COMPRA && await h.ev(()=>__blk.game.mail[0]&&__blk.game.mail[0].eid==='E03'))) await h.ev(()=>__blk.vidCheat()); if(await h.ev((n0)=>__blk.game.mail.length>=n0,n0)) await h.act('Aceitar|guardar|Guardar|Prender|parede|caderno|Fechar|Ler'); await h.until((n0)=>__blk.game.mail.length<n0,30000,n0);} }
   await lerTudo(); await h.until(()=>__blk.state.scene==='A',30000); await h.wait(1500); await lerTudo(); };
 let viradas=0, galFeita=0;
 const dayEnd=async()=>{ await h.wait(1500); await lerTudo(); await h.until(()=>!document.querySelector('#gwDay.on'),40000); await h.wait(1200); await h.until(()=>__blk.state.scene==='A'&&!__blk.state.switching,20000); await h.wait(800); await lerTudo(); };
 const virarFolha=async()=>{ await lerTudo(); await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(1500); await lerTudo();
   const d0=await h.ev(()=>__blk.NV.dia()); await h.ev(()=>__blk.NV.proxDia()); await h.until(()=>!!document.querySelector('#gwConf'),8000); await h.wait(600);
   console.log('confirma:', await h.ev(()=>document.querySelector('#gwConf p')?.textContent));
   await h.ev(()=>{const b=[...document.querySelectorAll('#gwConf button')].find(b=>/Virar|Ver as cartas/.test(b.textContent)); b&&b.click();});
   if(!(await h.until(()=>document.querySelector('#gwDay.on'),20000))) return; await h.wait(1200); console.log('cartao do dia:', await h.ev(()=>document.querySelector('#gwDay').innerText.replace(/\n/g,' | '))); await dayEnd(); const d1=await h.ev(()=>__blk.NV.dia()); console.log('virada: dia',d0,'->',d1,d1-d0===1?'':'SALTO!'); if(d1-d0!==1) saltos.push('virarFolha '+d0+'->'+d1); };
 const galCiclo=async()=>{ console.log('--- galeria: pasta -> mesa -> caixote -> charrete');
   await lerTudo(); await h.ev(()=>__blk.walk('oficina',{instant:true})); await h.wait(1500); await lerTudo();
   await h.ev(()=>__blk.NV.pastaAbrir()); await h.until(()=>__blk.state.scene==='S'||__blk.GW.mode==='menu',15000); await h.wait(2500);
   await h.fev(()=>document.querySelector('#t07-montar').click()); await h.until(()=>__blk.game.gal,20000); await h.wait(3500); await lerTudo();
   await h.go('mesa'); await h.until(()=>__blk.GW.mode==='bench',30000); await h.wait(3500);
   await h.ev(()=>{const g=__blk.game.gal; return window.GWhook.galDone({valor:g.valor,pecas:g.pecas||12})}); await h.until(()=>__blk.game.gal&&__blk.game.gal.estado==='montado'&&__blk.GW.mode==='house',20000); await h.wait(3500); await lerTudo();
   await h.ev(()=>__blk.NV.galIrCaixote()); await h.until(()=>__blk.state.room==='patio'&&!__blk.state.switching,20000); await h.wait(1500); await lerTudo();
   await h.go('caixote'); /* v9 V-04: um clique; a embalagem (2 s) corre sozinha */ await h.until(()=>__blk.game.gal&&__blk.game.gal.estado==='caixote',12000); await h.wait(500);
   if(await h.ev(()=>__blk.game.gal.estado!=='caixote')){ console.log('ERRO V-04: o clique unico nao fechou o caixote'); saltos.push('caixote nao fechou'); await h.ev(()=>{__blk.NV.galHoldOff&&__blk.NV.galHoldOff(); __blk.NV.galCaixoteFim();}); }
   await lerTudo(); const d0=await h.ev(()=>__blk.GW.X.f.s.dia); await h.go('carroca'); await h.until(()=>!!document.querySelector('#gwConf'),8000); await h.wait(600);
   await h.ev(()=>{const b=[...document.querySelectorAll('#gwConf button')].find(b=>/Despachar/.test(b.textContent)); b&&b.click();});
   for(let i=0;i<60 && !(await h.ev((d0)=>__blk.GW.X.f.s.dia>d0&&!document.querySelector('#gwDay.on')&&__blk.state.scene==='A',d0));i++){ await lerTudo(3000); await h.wait(500);} await dayEnd(); };
 const compraE03=async()=>{ if(!(await h.ev(()=>{const NV=__blk.NV,d=__blk.game; return d.cur==='E03' && NV.vidAlvo() && !NV.vidOk('E03');}))) return;
   console.log('E03 aceita sem vidro:', await h.ev(()=>JSON.stringify({guard:__blk.game.vid.guard,passo:__blk.NV.proximoPasso().curto,mesa:__blk.NV.vidMesaMsg(),saida:__blk.NV.saida().map(q=>q.k),inc:__blk.NV.incoerencias()})));
   await h.ev(()=>{const d=__blk.game,NV=__blk.NV; d.coins=Math.max(d.coins,500); const f=NV.vidFalta('E03'); d.vid.pedido=Object.assign({},f); d.coins-=NV.vidCusto(f); NV.save();});
   await virarFolha();
   console.log('charrete:', await h.ev(()=>JSON.stringify({carga:__blk.game.vid.carga,passo:__blk.NV.proximoPasso().curto})));
   /* v9.4 I-10: descarga de um gesto (charrete -> Enter), depois a escolha "Ver na estante" / "Ir para a mesa" */
   await lerTudo(); await h.ev(()=>__blk.walk('patio',{instant:true})); await h.wait(1500); await lerTudo(); await h.go('carroca'); await h.wait(800); await lerTudo(4000); await h.key('Enter');
   if(!(await h.until(()=>{const g=document.querySelector('#gwNext'); return g&&g.style.display!=='none'&&/estante/.test(g.textContent);},15000))){ console.log('ERRO I-10: sem a escolha depois da descarga'); saltos.push('descarga sem escolha'); await h.ev(()=>__blk.NV.vidUnloadDo(true)); }
   else { console.log('escolha:', await h.ev(()=>document.querySelector('#gwNext').innerText.replace(/\n/g,' | '))); await h.ev(()=>{const b=[...document.querySelectorAll('#gwNext button')].find(b=>/estante/.test(b.textContent)); b&&b.click();}); await h.banner(20000); await h.wait(1500); await lerTudo(); }
   console.log('descarregado:', await h.ev(()=>JSON.stringify({ok:__blk.NV.vidOk('E03'),mesa:__blk.NV.vidMesaMsg()}))); };
 const fimBanner=async()=>{ /* v9.4: postal da Ada (takeover) -> caco 'Levar a vitrine' (cena) -> P.S. -> 'As seis janelas acesas' */ if(await h.ev(()=>__blk.NV.allDone()&&!__blk.NV.cacoPosto()&&!__blk.game.fim)){ await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(2500); await lerTudo(15000); await h.until(()=>!__blk.NV.cine,20000); await lerTudo(8000); await h.go('caco'); await h.wait(800); await h.key('Enter'); console.log('caco: cena', await h.until(()=>__blk.NV.cacoPosto(),120000)); await h.until(()=>!__blk.NV.cine,60000); for(let i=0;i<20&&!(await h.ev(()=>!!document.querySelector('#banner.on'))); i++){ await lerTudo(4000); await h.wait(1000);} await h.until(()=>/seis janelas/.test(document.querySelector('#banner.on')?.textContent||''),30000);} if(await h.ev(()=>document.querySelector('#banner.on'))){ await h.shot('auto-fim'); await h.banner(); await h.wait(6000); await h.shot('auto-d01'); console.log('FIM: D01', await h.ev(()=>__blk.GW.mode)); return true;} return false; };
 for (let loop=0; loop<70; loop++){
   await lerTudo();
   const s=await st(); await S('loop'+loop);
   if(process.env.GW_V8_STOPDIA && (await h.ev(()=>__blk.GW.X.f.s.dia))>=Number(process.env.GW_V8_STOPDIA)){ console.log('parou no dia pedido'); break; }
   if(s.mode!=='house'){ console.log('mode',s.mode); break; }
   if(s.fim) break;
   if(s.mail>0 && !s.cur){ await doMail(); if(process.env.GW_V9_COMPRA) await compraE03(); if(await fimBanner()) break; continue; }
   if(s.ftue===1){ await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(5000); continue; }
   if(!s.cur){ console.log('sem encomenda e sem correio: dia livre / virar a folha');
     if(await fimBanner()) break;
     if(!galFeita && !process.env.GW_V8_NOGAL && await h.ev(()=>__blk.game.galLib && __blk.NV.livreHoje())){ galFeita=1; await galCiclo(); continue; }
     if(++viradas>12){ console.log('muitas viradas sem avancar'); break; }
     await virarFolha(); continue; }
   if(s.kind==='cidade' && !s.measured){ await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(1200); await lerTudo(); await h.go('porta'); await h.wait(1200); await h.act('Ir'); await h.until(()=>__blk.state.scr&&__blk.state.scr.id==='visita',30000); await h.wait(1500);
     // D: le as falas (cada uma espera o clique) e so entao mede
     await h.act('Medir a janela'); await h.until(()=>__blk.state.scr&&__blk.state.scr.id==='medicao',30000); await h.wait(1000);
     // G: fita de linho (atalho GWquick do harness)
     /* v10 D: medicao 'A casa faz' mede sozinha; o harness so espera a ficha e volta */
     await h.until(()=>{const n=__blk.state.scr; return (n&&n.GWcotas&&n.GWcotas.length)||__blk.game.measured;},60000);
     await h.wait(1500); if(await h.ev(()=>{const n=__blk.state.scr; return __blk.game.measured||!(n&&n.id==='medicao'&&n.GWcotas&&n.GWcotas.length);})){ console.log('medicao automatica'); for(let w=0;w<40&&!(await h.ev(()=>__blk.state.scene==='A'));w++){ await lerTudo(3000); if(await h.ev(()=>__blk.state.scene==='A')) break; const ok=await focoOk('Guardar|Voltar|Seguir'); if(ok) await h.key('Enter'); else await h.key('Escape'); await h.wait(800);} continue; }
     await h.until(()=>{const n=__blk.state.scr; return n.step>=n.GWcotas.length||!(n.tA&&n.tA.on&&n.tA.on());},20000);
     const ks=await h.ev(()=>__blk.state.scr.GWcotas.map(c=>c.k));
     for(let i=0;i<ks.length;i++){ if(await h.ev(()=>__blk.state.scr.step>=__blk.state.scr.GWcotas.length)) break; await h.until(()=>!__blk.state.scr.busy,15000); await h.ev((k)=>{const n=__blk.state.scr; if(!n.GWpreso){const t=[n.tP,n.tPr,n.tPc].find(x=>x&&x.on&&x.on()); t&&t.tap();} n.GWquick(k);}, ks[i]); await h.until((i)=>__blk.state.scr.step>i,15000,i); }
     await h.until(()=>__blk.state.scr.step>=__blk.state.scr.GWcotas.length,15000);
     await h.act('Guardar'); await h.until(()=>__blk.state.scene==='A',30000); continue; }
   if(!s.built){ await h.ev(()=>__blk.walk('oficina',{instant:true})); await h.wait(1200); await lerTudo(); await h.go('mesa'); await h.wait(800); if(await h.ev(()=>__blk.GW.mode!=='bench'&&!__blk.GW.opening)){await lerTudo(); await h.go('mesa'); await h.wait(800);} await h.until(()=>__blk.GW.mode==='bench',20000); await h.wait(3000); await h.ev(()=>__blk.GW.benchDone(__blk.game.cur)); await h.until(()=>__blk.GW.mode==='house',20000); await h.wait(1500); continue; }
   /* v9.4 I-07: o forno saiu do jogo; mesa -> caixote para todas as encomendas */
   if(s.panels==='mesa'){ await h.ev(()=>__blk.walk('oficina',{instant:true})); await h.wait(1000); await lerTudo(); await h.go('mesa'); await h.until(()=>__blk.state.room==='patio'&&__blk.state.scene==='A'&&!__blk.state.switching,20000); await h.wait(800); if(await h.ev(()=>__blk.game.panels==='cavalete')) console.log('ERRO: passou pelo cavalete'); continue; }
   if(s.panels==='patio'||s.panels==='caixote'){ await h.ev(()=>__blk.walk('patio',{instant:true})); await h.wait(1000); await lerTudo(); await h.go('caixote'); await h.wait(800);
     const pump=async(stop,ms)=>{const t0=Date.now(); while(Date.now()-t0<ms){ if(await h.ev(stop)) return true; if(await h.ev(()=>!!__blk.GWLE.ativo())){ await lerTudo(5000); continue;} const st2=await h.ev(()=>{const n=__blk.state.scr; if(document.querySelector('#banner.on')) return 'b'; if(!n||n.busy||__blk.state.switching) return ''; const f=n.focus; if(!f) return ''; if(f.on&&!f.on()) return ''; return 'f';}); if(await h.ev(()=>{const n=__blk.state.scr; return n&&n.id==='expedicao'&&n.step===4&&n.GWs&&n.GWs.lid;})){ await bate(); continue;} if(st2) await h.key('Enter'); await h.wait(1200);} return false; };
     await pump(()=>{const n=__blk.state.scr; return !n||n.id!=='expedicao'||n.step>=6||__blk.game.panels==='carroca';},300000); /* v9: o martelo no compasso leva ~90 s com Enter a cada 1,2 s (igual na v8.1) */
     if(s.kind==='carta'){ if(!(await h.ev(()=>!!document.querySelector('#banner.on')))) await h.act('Despachar',15000); for(let i=0;i<60 && !(await h.ev(()=>document.querySelector('#banner.on')&&document.querySelector('#bannerBtn').style.display!=='none'));i++){ await lerTudo(3000); await h.wait(500);} await h.banner(); await h.until(()=>__blk.state.scene==='A'&&!document.querySelector('#gwDay.on'),30000); await h.wait(1000);}
     else { await pump(()=>__blk.game.panels==='carroca',25000); await h.wait(1500); }
     continue; }
   if(s.panels==='carroca' && s.kind==='cidade'){ await h.ev(()=>__blk.walk('frente',{instant:true})); await h.wait(1200); await lerTudo(); await h.go('porta'); await h.wait(1200); await h.act('Ir'); /* v10 G: aviso de que a entrega fecha o dia (so na 1a vez) */ await h.wait(700); await h.ev(()=>{const b=[...document.querySelectorAll('#gwConf button')].find(b=>/Ir entregar/.test(b.textContent)); b&&b.click()}); await h.until(()=>__blk.state.scr&&__blk.state.scr.id==='instal',30000); await h.wait(1500);
     await h.act('Encaixar',20000);
     for(let i=0;i<8 && (await h.ev(()=>__blk.state.scr&&__blk.state.scr.id==='instal'&&__blk.state.scr.step<98));i++){ await lerTudo(4000); const f=await h.ev(()=>{const n=__blk.state.scr,f=n&&n.focus; return {busy:n&&n.busy,fell:n&&n.GWfell,step:n&&n.step,np:__blk.NV.np(),on:f&&f.on?f.on():true,v:f&&(typeof f.verb=='function'?f.verb():f.verb)};});
       if(f.busy||f.fell){ await h.wait(1500); continue; }
       if(/A casa passa|Descobrir a janela/.test(f.v||'')){ await h.key('Enter'); await h.wait(1500); } else if(/Massa/.test(f.v||'')){ await comoFoco('massa'); await h.hold(2500); } else if(f.step===f.np+1){ await comoFoco('pano'); await h.hold(3000); } else await h.wait(1000);
       await h.wait(600);}
     // D: falas da cliente na revelacao, depois o banner
     for(let i=0;i<80 && !(await h.ev(()=>document.querySelector('#banner.on')&&document.querySelector('#bannerBtn').style.display!=='none'));i++){ await lerTudo(3000); await h.wait(500);}
     await h.banner(); await h.act('Voltar para casa'); for(let i=0;i<60 && (await h.ev(()=>__blk.state.scene!=='A'||!!document.querySelector('#gwDay.on')));i++){ await lerTudo(2000); await h.wait(500);} await h.wait(1000); continue; }
   console.log('estado inesperado', JSON.stringify(s)); break;
 }
 await S('final'); const ds=[...dias].sort((a,b)=>a-b); console.log('DIAS VISITADOS', ds.join(','), '(esperado no jogo ideal: 1..10, consecutivos)'); console.log('SALTOS DE CALENDARIO:', saltos.length?saltos.join(' ; '):'nenhum'); console.log('SAIDA VAZIA:', saidaVazia.length?saidaVazia.join(' ; '):'nunca');
 console.log('TEXTOS LIDOS', lidos, 'SAIDA VAZIA', saidaVazia.length?saidaVazia.join(' ; '):'nunca');
};
