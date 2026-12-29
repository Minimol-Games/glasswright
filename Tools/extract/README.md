# Tools/extract · extração do HTML de referência

Scripts Node que abrem o jogo HTML (`../Ref/26-nova-demo-v10.3.html`, fora do repositório) num navegador headless e exportam dados, textos e assets para dentro do projeto Unity. A saída é **gerada**: nunca editar à mão, sempre rodar de novo (CONVENCOES §11).

O navegador é o Edge ou o Chrome já instalados, via `playwright-core` (nada de navegador é baixado). Para outro caminho, defina `GW_BROWSER`. Para outro HTML, `GW_HTML`.

## Uso

```powershell
cd Tools/extract
npm ci
node extract-data.mjs     # dados do jogo rodando → Assets/_Glasswright/Data/Html/
node extract-texts.mjs    # textos da casa e da bancada → Data/Html/common/
node extract-assets.mjs   # fontes (woff2 → ttf) e imagens (webp → png) → Art/Fonts/Html, Art/Textures/Html
node extract-autochrome.mjs  # placa Autochrome da parede de memórias → Art/Textures/Html/autochrome.png
node extract-photo-1889.mjs   # frente da foto de 1889 da loja → Art/Textures/Html/photo-1889.png
node extract-memory-wall.mjs  # papéis da parede de memórias vista da loja → Art/Textures/Html/MemoryWall/
node extract-yard.mjs         # fundo da porta da oficina vista do pátio → Art/Textures/Html/yard-workshop-door.png
node extract-shop-window.mjs # vidraça, vitrais, miniaturas e luz do janelão da loja → Art/Textures/Html/ShopWindow/
node extract-workshop-window.mjs # rua, amostra da Ada e luz da janela da oficina → Art/Textures/Html/WorkshopWindow/
node extract-room-surfaces.mjs # tábuas dos pisos, pedra e tijolo do pátio → Art/Textures/Html/Rooms/
node extract-scene.mjs    # layout 3D dos cômodos da casa → Data/Html/scene/
node extract-screens.mjs  # layout 3D das telas da casa (correspondência) → Data/Html/scene/
node extract-golden.mjs   # valores dourados das funções reais → Tests/Golden/
node extract-glass-colors.mjs  # cores do vidro da bancada (V3, Ci) → Tests/Golden/glass-colors.json
node extract-bench-art.mjs     # padrões do vidro, juntas do chumbo e arte de referência da bancada
node extract-window-details.mjs  # detalhes do V01/V10 e motivo escondido → Tests/Golden/window-details.json
node extract-piece-sprites.mjs   # caixas, sprites e versos das peças de vidro → Tests/Golden/piece-sprites(.json), piece-backs
node extract-lead-strips.mjs     # tiras de chumbo do corte de estrutura → Tests/Golden/lead-strips(.json)
node extract-piece-effects.mjs   # sombra, relevo, luz, brilho e bloom das peças → Tests/Golden/piece-effects(.json)
node extract-bench-camera.mjs    # zoom, arrasto, limites, foco e inclinação da câmera da mesa → Tests/Golden/bench-camera.json
node extract-bench-table.mjs     # madeira do tampo, tabuleiro e fundo da mesa → Art/Textures/Html/Bench, Tests/Golden/bench-table(.json)
node extract-bench-pieces.mjs    # mesa com a silhueta e peças encaixadas → Tests/Golden/bench-pieces(.json)
node extract-bench-loose.mjs     # mesa com peças soltas (giradas, viradas, fora e dentro do tabuleiro) → Tests/Golden/bench-loose(.json)
node extract-bench-lead.mjs      # corte de estrutura: tiras de chumbo soltas e encaixadas, feltros → Tests/Golden/bench-lead(.json)
node extract-bench-box.mjs       # corte de estrutura: caixa de vidros fechada e abrindo, vidro no monte → Tests/Golden/bench-box(.json)
node extract-bench-shine.mjs     # corte de estrutura: brilho que corre a rede de chumbo (redeBrilho) → Tests/Golden/bench-shine(.json)
node extract-bench-fade.mjs      # soltas esmaecidas: radial com foco e vidro fora da caixa (alfa b) → Tests/Golden/bench-fade(.json)
node extract-bench-rings.mjs     # corte radial: contorno dos anéis e anel ativo em dourado → Tests/Golden/bench-rings(.json)
node extract-bench-complete.mjs  # mesa completa: o vitral inteiro por cima e o florescer → Tests/Golden/bench-complete(.json)
node extract-bench-lead-v10.mjs  # corte de chumbo v10: chumbo das encaixadas e perfil em U → Tests/Golden/bench-lead-v10(.json)
node extract-bench-scatter.mjs   # giros, viradas e espalhar das peças ao abrir a mesa → Tests/Golden/bench-scatter.json
node extract-bench-opening.mjs   # restauro parcial e peças sujas ao abrir a mesa → Tests/Golden/bench-opening.json
node extract-bench-order-opening.mjs   # a mesa aberta pela encomenda (sementes, parcial, sujas) → Tests/Golden/bench-order-opening.json
node extract-bench-unstack.mjs   # peça solta em cima de outra sai para o lado (desempilhar) → Tests/Golden/bench-unstack.json
node extract-bench-dirt.mjs      # sujeira das peças: carga, esfregar, secar, varrer, limpar e texto (e0) → Tests/Golden/bench-dirt.json
node extract-bench-cloth.mjs     # pano na mesa: l0 real, localUV e a peça limpa a 95% (ia) → Tests/Golden/bench-cloth.json
node extract-bench-cloth-input.mjs # pano no ponteiro: preparar, bandeja de limpeza, traço, clique, varrida, y6, sujaFade, a casa limpa → Tests/Golden/bench-cloth-input.json
node extract-bench-dirt-frames.mjs # sujeira desenhada: texturas Lc → Art/Textures/Html/Bench/Dirt_*.png, quadros → Tests/Golden/bench-dirt-frames
node extract-bench-clusters.mjs  # blocos: vizinhas certas grudam, giram, encaixam em cascata e se desfazem → Tests/Golden/bench-clusters.json
node extract-bench-solder.mjs    # solda: juntas-chave, resto, raio, duração, faixa dourada e notas (_gwInit, _gwDur, _gwFaixa, _gwNota) → Tests/Golden/bench-solder.json
node extract-bench-solder-gesture.mjs # solda por roteiros: segurar, soltar, notas, erros, cascata, luz, fim, clique, automática, tutorial (bilhete e barra de dicas, também no teclado) → Tests/Golden/bench-solder-gesture.json
node extract-bench-solder-art.mjs # desenho da solda nos mesmos roteiros: pó, marcas, gotas, base, ferro, vapor, medidor, brilho do ferro, rede acesa, rótulos com texto, chips das notas (chamadas do canvas e o _canvasJuntas) e o selo do fim (.gw-selo) → Tests/Golden/bench-solder-art.json
node extract-bench-polish.mjs     # polimento: o pó de giz real (gwPoPrepara) com os pontos da solda, as células, os cantos, as máscaras do raster em duas mesas e o pano por roteiros (escovar) → Tests/Golden/bench-polish.json
node extract-big-cursors.mjs      # cursores grande e enorme (H, A09) → Art/Textures/Html/Cursor_*.png
node extract-bench-cursors.mjs    # cursores em SVG da bancada (o pano do polimento) → Art/Vector/Bench/Cursor_*.svg
node extract-cutting.mjs         # mesa de corte: cor de cada folha (gw10_cor) e moldes arrumados na folha, rodando o código do HTML no Node → Tests/Golden/cutting.json
node extract-cutting-sheets.mjs  # folhas de vidro da mesa de corte (textura, com o Ei) → Tests/Golden/cutting-sheets/*.png
node extract-bench-presets.mjs   # jeito de jogar e nível da mesa: opções governadas e o escopo de cada uma, roteiros de aplicarPreset/aplicarMesa/setOpcao/restaurarPreset → Data/Html/common/options.json, Tests/Golden/bench-presets.json
node extract-options.mjs         # tela de Opções (T10) nas três línguas: abas, grupos, nomes, valores e ajudas → Data/Html/common/options-screen.json, Art/Vector/Paper/Options/Tab_*.svg
node extract-glassco.mjs         # balcão da Glass Co.: visitas sorteadas, passo a passo (SCR.loja) → Tests/Golden/glassco.json
node extract-tool-demos.mjs      # peças e legendas das demonstrações (DEMOS) em 105 instantes do laço → Tests/Golden/tool-demos.json
node extract-tool-pictures.mjs   # figuras das cinco ferramentas da Glass Co. (GWL8 DEMOS), sem os rótulos → Art/Textures/Html/Tools/Tool_*.png
node extract-characters.mjs      # personagens de corpo inteiro em camadas (GWFIG): corpo, rosto por expressão, olhos fechados → Art/Vector/Characters/Figure_*.svg
node extract-achievements.mjs    # conquistas (Y0) em estados sorteados → Tests/Golden/achievements.json
node capture-gallery.mjs  # galeria de prints da jogada completa → ../Ref/galeria/ (fora do repo, ~30 min)
```

Depois de rodar, gere os `.meta` pelo Editor (Unity CLI) e confira o `git diff`: mudança na saída sem mudança no HTML é bug do extrator.

## O que sai

| Arquivo | Origem no HTML | Conteúdo |
|---|---|---|
| `Data/Html/common/windows.json` | bancada `__gwX.Z2` | os 12 vitrais em uso (silhueta, regiões, pintura), já com os desenhos da v10.2 |
| `Data/Html/common/ftue.json` | bancada `__gwX.Ftue` | bilhetes e textos do tutorial (pt/en/es) |
| `Data/Html/common/house-texts.json` | casa `GWt`/`GWf` + `GW_TX` + `GW_DOM` | textos da casa por hash, com pt/en/es; 42 existem só em PT no próprio HTML |
| `Data/Html/common/bench-texts.json` | bancada `GWD().txt` | textos de interface da bancada (pt/en/es) |
| `Data/Html/<lang>/orders.json` | `__gwX.M2` | encomendas E01–E12 |
| `Data/Html/<lang>/catalog.json` | `__gwX.f2` | catálogo, sem `vitrais` (versão de design; os vitrais em uso são o Z2) |
| `Data/Html/<lang>/rooms.json` | `__gwX.F3` | cômodos dos clientes |
| `Data/Html/<lang>/house.json` | casa `__blk.NV` | constantes da casa (ordem, agenda, vidro, discos, falas, lençóis, cortes…) |
| `Data/Html/scene/<cômodo>.json` | casa `__blk.ROOMS` | frente, oficina e pátio: câmera, ambientes por hora, estações com caixa de mundo, luzes e malhas (base de `Docs/correspondencia-kenney.md`) |
| `Tests/Golden/*.json` | funções reais da casa (`NV.*`) e da bancada (`f.*`, `z1`) | casos `{ args, result }` para os testes do Core: geometria e cotas, calendário, vidro, galeria, pagamento, títulos e número de peças |
| `Tests/Golden/glass-colors.json` | bancada `Ci` e `V3` | a cor de cada região de cada vitral com a variação por peça, e amostras da mistura de bytes |
| `Tests/Golden/lead-joints.json` | bancada `v0` | o grafo das juntas da rede de chumbo de cada vitral: vértices fundidos e juntas com nó de solda |
| `Art/Textures/Html/Bench/Pattern_*.png` | bancada `bi`, `zi`, `xi`, `vi`, `Ai`, `yi` | as 6 texturas de padrão do vidro (nuvens e estrias do opalescente, martelado, hachura do pintado, catedral, luz suave) |
| `../Ref/bench-art/<vitral>-<aceso\|apagado>.png` (fora do repo) | bancada `j1` | a arte do vitral inteiro com 1520 px no lado maior, para comparar com o render da Unity |
| `Tests/Golden/bench-art/<vitral>-<aceso\|apagado>.png` | bancada `j1` | a mesma arte com 400 px, de B01, V01, V04, V08 e V10, para o teste de regressão do render |
| `Tests/Golden/window-details.json` | bancada `Ve`, `Se` e `L0` | o lugar do motivo escondido de cada vitral e o registro, na ordem, das chamadas de canvas dos detalhes especiais (V01, V10) e do motivo |
| `Tests/Golden/piece-sprites.json` | bancada `it`, `a6` e `gw10_bordas` | as peças de vidro de V04 clássico 108, V02 chumbo (desenho v10) e V08 estrutura: polígonos, caixa com folga, tamanho do sprite na qualidade 0,6, o raio do desfoque do verso e, no v10, o número de arestas externas; e o grão do verso (`qn`) sorteado com a semente 1907 do `C2` no lugar do `Math.random` (tamanho, soma do cinza, pixels com alfa e os 8 primeiros) |
| `Tests/Golden/piece-sprites/<caso>-<aceso\|apagado>.png` | bancada `a6` | os sprites de todas as peças do caso desenhados no lugar, do tamanho da arte do vitral. O reamostrado do `drawImage` muda um pouco entre sessões do Chrome; o teste compara borrado |
| `Tests/Golden/piece-backs/<caso>-<aceso\|apagado>.png` | bancada `f9` e `qn` | o verso de todas as peças do caso (f9 do sprite) desenhado no lugar, com o grão da semente 1907 |
| `Tests/Golden/lead-strips.json` | bancada `it` e `a6` (tipo "chumbo") | as tiras de chumbo de V08 e V04 no corte de estrutura: linhas do painel, caixa com folga, tamanho do sprite na qualidade 0,6 e o lugar (slot) de cada sprite na folha (prateleiras de 1024 px, folga de 2 px, a mesma regra do `PieceSpriteSheet`) |
| `Tests/Golden/lead-strips/<caso>.png` | bancada `a6` | a folha com o sprite de cada tira no seu slot, em px inteiros (sem reamostrar) |
| `Tests/Golden/piece-effects.json` | bancada `ct`, `gwSombraC`, `gwSilueta`, `lt`, `Hc`, `gwBrilho`, `ftq_bloom` | para V04 (clássico 108) e V08 (estrutura), o tamanho e a margem do canvas de cada efeito de cada peça e o slot dele na folha (prateleiras de 1024 px, folga de 2 px); o alfa, o tamanho do sprite e as pontas do gradiente do brilho para câmeras fixas; o tamanho e os alfas do bloom |
| `Tests/Golden/piece-effects/<caso>-<efeito>.png` | bancada `ct`, `gwSombraC`, `gwSilueta`, `lt`, `Hc`, `ftq_bloom` | a folha com o canvas de cada peça no seu slot (lift, loose, thickness, glow, relief) e o bloom da mesa sobre os sprites acesos no lugar (bloom) |
| `Tests/Golden/bench-camera.json` | bancada `C7.cam` (`zoomEm`, `deslocar`, `_limitarCam`, `ftq_limitarCam`, `focarTabuleiro`, `centralizar`, `focarTapete`, `atualizar`, `qualidadeDesejada`), `GWTILT` | cenários (mesa normal, de casa, grande, grande com a referência em janela, inclinada) com a câmera inteira depois de cada passo; a qualidade dos sprites por zoom; pontos da inclinação para a frente e de volta; o tabuleiro |
| `Art/Textures/Html/Bench/Table_Wood.png` | bancada `ir` | a madeira do tampo (1024 × 768; a demo não traz a textura-madeira, então é a procedural com semente 31) |
| `Art/Textures/Html/Bench/Board_<Lit\|LitDim\|Unlit>.png` | bancada `C7._desenharTabuleiro` | o tabuleiro sem a silhueta do vitral, com sombra e margem de 150 px, em q = 2 (2200 × 2200): aceso com a luz cheia, aceso com a luz no começo e apagado |
| `Tests/Golden/bench-table.json`, `Tests/Golden/bench-table/<caso>.png` | bancada `C7._desenharFundo`, `gwTampoLuz` | o fundo da mesa (madeira, luz do tampo e tabuleiro) com pxr 0,5 (960 × 540) para quatro câmeras, acesa e apagada |
| `Tests/Golden/bench-pieces.json`, `Tests/Golden/bench-pieces/<caso>.png` | bancada `new C7`, `C7.desenhar` (`_desenharTabuleiro` com a silhueta, `_sombrasTabuleiro`, `_atualizarCamadas`, `ftq_bloom`, `gwBrilhoMesa`) | numa mesa de verdade (V04 e V01, clássico 48) com metade ou quase todas as peças encaixadas e as soltas escondidas: a qualidade, a luz, a câmera, o encaixe do desenho (s, ox, oy), as peças encaixadas e o centro de cada uma, e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-loose.json`, `Tests/Golden/bench-loose/<caso>.png` | bancada `new C7` (rotação e viradas ligadas), `espalhar`, `C7.desenhar` (`_desenharPeca` das soltas: `gwRelPeca`, `Hc`, `ftq_imgPeca`, `f9`, `gwBrilho`) | numa mesa de verdade (V04 e V01, clássico 48), com as peças soltas no monte inicial ou espalhadas e duas dentro do tabuleiro: a qualidade, a luz, a câmera, as encaixadas, cada solta (índice, x, y, ângulo, virada) na ordem do desenho, e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-lead.json`, `Tests/Golden/bench-lead/<caso>.png` | bancada `new C7` (estrutura, rotação e viradas ligadas), `C7.desenhar` (`_desenharFeltro`, `_desenharPeca` das tiras, `_atualizarCamadas` com a camada do chumbo, `gwChumboRel`, `ftq_bloom`, `gwBrilhoMesa`) | numa mesa de verdade (V05, estrutura 48, sementeMesa 11, caixa de vidros aberta e vidro não usado escondido): as tiras soltas, metade da rede encaixada e a rede inteira com metade do vidro; a qualidade, a luz, a câmera, as tiras e peças encaixadas, cada tira solta (índice, x, y, ângulo), os feltros e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-box.json`, `Tests/Golden/bench-box/<caso>.png` | bancada `new C7` (estrutura, rotação e viradas ligadas), `C7.desenhar` (`_desenharCaixaVidros` fundo e tampa, sem o rótulo "VIDROS"; `_desenharPeca` das soltas; feltros; camada do chumbo) | numa mesa de verdade (V05, estrutura 48, sementeMesa 11) com o vidro no monte dentro da caixa: caixa fechada com as tiras soltas, abrindo pela metade de perto com a rede inteira e a um quarto com a mesa apagada; a caixa (v5), a abertura (caixaAberta), a qualidade, a luz, a câmera, as tiras encaixadas, cada solta (tira ou vidro, índice, x, y, ângulo, verso) e os feltros, e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-shine.json`, `Tests/Golden/bench-shine/<caso>.png` | bancada `new C7` (estrutura), `C7.desenhar` (`_brilhoRede` com redeBrilho, camada do chumbo, caixa de vidros sem o rótulo, soltas) | numa mesa de verdade (V05, estrutura 48, sementeMesa 11) com todas as tiras encaixadas e a caixa fechada: o brilho no começo (,2), no meio (,45) e de perto com a mesa apagada (,8); a abertura, o brilho, a qualidade, a luz, a câmera, as tiras encaixadas, cada solta e os feltros, e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-fade.json`, `Tests/Golden/bench-fade/<caso>.png` | bancada `new C7` (estrutura e radial, `mesa.radial_foco`), `C7.desenhar` (`_desenharPeca` das soltas com o alfa b, camadas, caixa de vidros sem o rótulo) | numa mesa de verdade (sementeMesa 11): V05 estrutura 48 com 8 peças de vidro fora da caixa fechada, de perto; V04 radial 60 com o foco, com o centro encaixado, e com o anel 0 e metade do anel 1 encaixados e a mesa apagada; o corte, o foco, a abertura, o anel ativo, a qualidade, a luz, a câmera, as tiras e o vidro encaixados, cada solta (tira ou vidro, índice, x, y, ângulo, verso, alfa) e os feltros, e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-rings.json`, `Tests/Golden/bench-rings/<caso>.png` | bancada `new C7` (radial, sem o foco), `C7.desenhar` (`_desenharFundo` com o contorno dos anéis fora do ativo; `pathAneis[anelAtivo]` em dourado, pulso ,5; camadas; soltas) | numa mesa de verdade (sementeMesa 11, radial 60): V04 sem nada encaixado, V04 com os anéis 0–1 e metade do 2 de perto, V01 com o anel 0 e metade do 1 com a mesa apagada, V04 com o anel 0 bem de perto (zoom 3) e V04 completo; o anel ativo e o número de anéis, a qualidade, a luz, a câmera, o vidro encaixado, cada solta e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-complete.json`, `Tests/Golden/bench-complete/<caso>.png` | bancada `new C7` (clássico 48), `C7.desenhar` com `completo` (`j1` com K2(tCompleto / ,6), `_florescer` em screen com min(,42, ,42·acesa), camadas) | numa mesa de verdade (sementeMesa 11) com todas as peças encaixadas: V04 acendendo (tCompleto ,3) e aceso de perto (1, qualidade 1,5), com movimento reduzido; V01 surgindo (,2) acesa e V04 surgindo (,45) apagada com luz ,5, sem movimento reduzido; o tCompleto, a acesa, a qualidade, a luz, a câmera, o vidro encaixado e o quadro inteiro com pxr 0,5 (960 × 540) |
| `Tests/Golden/bench-lead-v10.json`, `Tests/Golden/bench-lead-v10/<caso>.png` | bancada `new C7` (corte de chumbo, desenho v10), `C7.desenhar` (camadas, `gw10_chumbo`: chumbo das encaixadas e perfil em U da moldura, soltas) | numa mesa de verdade (sementeMesa 11) com as encaixadas já assentadas: V01 com metade encaixada, V05 vazia e apagada, V02 quase toda encaixada de perto (zoom 2,4, qualidade 2) e V09 com metade de perto e apagada; a qualidade, a luz, a câmera, o vidro encaixado, cada solta e o quadro inteiro com pxr 0,5 (960 × 540), movimento reduzido |
| `Tests/Golden/bench-scatter.json` | bancada `new C7` (`_inicial`: `_sortearGiros`, `_sortearVersos`, `_espalharColunas`, `_escolherCasa`, `ftq_escolherCasa`, `_empacotar`, `_zonasMundo`, `_layout`, `_gradeLivre`, `_mascara`, `_monte`, `_feltroSob`, `mover`), `espalhar` | ao abrir a mesa (V04, V01, V02, V03, V07, V05, V09, B01, V06; os quatro cortes; de 48 a 1000 peças, com a mesa grande e com a arrumação em grade quando as peças não cabem nas faixas) e depois de espalhar de novo: zoom de casa, mesa grande, câmera, feltros e, de cada peça, onde fica, giro, virada, ordem de empilhar e a saída da caixa (de onde, atraso e duração), com e sem movimento reduzido, separação manual e zonas ocupadas pela interface; nos casos da grade, as máscaras de 10 px do canvas de cada peça |
| `Tests/Golden/bench-opening.json` | bancada `new C7` (`_inicial`: parcial com `viz` e `P0`/`L0`, sujas com `borda`, `C2(semente)`; giros, viradas e `_espalharColunas` com a sementeMesa), `M2` (parcial, sujas) | V04 clássico com 30%, V01 radial com 50% e 6 sujas, V05 estrutura com 25% e 4 sujas, V02 chumbo com 10 sujas, V06 clássico 96 com 12 sujas, V09 clássico 192 com 75% e 3 sujas, e as 8 encomendas da demo com restauro ou sujeira (vitral, corte e tamanho do M2, semente fixa); as peças no lugar, as sujas e onde cada peça fica (x, y, giro, verso, z), movimento reduzido |
| `Tests/Golden/bench-order-opening.json` | bancada `f.aceitar` (`e5`, sementeMesa, `t5`) e `gr({enc})` até o `new C7` (`r3`, escala, sementeMesa, `oficio.limpeza`, `M2.sujas`, `M2.parcial`); o reiniciar (`sementeMesa = e5()`) é repetido no extrator, porque mora dentro do `gr` | as 12 encomendas do `M2`, com e sem a limpeza, com o `Math.random` trocado por valores fixos (0, ,5 e perto de 1 incluídos): semente e sementeMesa ao aceitar, o que vai ao `new C7` e a sementeMesa depois de reiniciar |
| `Tests/Golden/bench-unstack.json` | bancada `new C7` (rotação e viradas ligadas), `C7.desempilhar`, `_mascara(peça, 6)`, `caixaPeca`, `mover` | numa mesa de verdade (V04, V01, V09, V02, V05; os quatro cortes), uma peça posta sobre outra (às vezes no meio de uma pilha), por cima de todas: se desempilhou, para onde e em quanto tempo, e as máscaras de 6 px da peça de cima, da de baixo e de algumas tiras de chumbo. Só entram casos com folga de pelo menos 5 células (3 na pilha) entre cada cobertura conferida e o limiar (0,7 e 0,62), porque as máscaras do porte divergem do antisserrilhado do canvas em algumas células da borda |
| `Tests/Golden/bench-clusters.json` | bancada `new C7` com `mesa.blocos` ligada, `ftq_unirAoSoltar`, `ftq_expandirBloco`, `ftq_encaixarBloco`, `ftq_cascata`, `ftq_girarBloco` (`girar`), `ftq_desfazerBloco`, `tentarEncaixe`, `colocarDireto`, `desempilhar` e a ordem do soltar (A6) | numa mesa de verdade (V04, V01, V02, V05; os quatro cortes), cenários passo a passo (pôr, girar e virar uma peça, soltar, girar o bloco, desfazer) com e sem movimento reduzido, e depois de cada passo, de cada peça: para onde vai, giro, virada, encaixe, bloco, ordem de empilhar, movimento e atraso do assentar |
| `Tests/Golden/bench-dirt.json` | bancada `e0` (`esfregar`, `atualizar`, `varrer`, `limparTudo`, `fracaoLimpa`, `paraTexto`, `deTexto`), `gwCargaMascara`, `gwVN`, `h9`, `new C7` (`_inicial`, as sujas) e o mapa de sujeira por cômodo do `gr` | numa mesa de verdade (seis vitrais, os quatro cortes, os cinco tipos), cada peça suja: id, caixa `bb`, as células dentro, a sujeira inicial e a fração limpa; e um roteiro (esfregar parado e com movimento, secar, zigue-zague do pano até 95%, varrer, limpar tudo) com a grade inteira (sujeira, úmido e brilho) depois de cada passo |
| `Tests/Golden/bench-cloth.json` | bancada `l0` (o código lido do HTML e rodado com a mesa real), `C7.localUV`, `c0`, `ia` (com o `limparTudo` do `E5`) e o caminho do `Es` | numa mesa de verdade (V04 com os dois raios do pano, V01 radial, V05 estrutura, V02 chumbo; giros, viradas e algumas sujas encaixadas), o uv de pontos em volta de cada suja e traços do pano (zigue-zague da limpeza da casa, um traço entre as sujas, um clique): a cada passo, as tocadas, as limpas e a fração limpa de cada suja; no fim do traço, a sujeira de cada uma |
| `Tests/Golden/bench-cloth-input.json` | bancada `gr` (a tela real, montada à mão e com `Vs` em quadros de 1/60 s), `ts`, `pointerdown`/`ha`/`A6` do canvas (`K`, `ss`, `l0`, `ia`, `limpandoClique`, `q7`, `_2`), `E5` com `rs`, `v6`/`Q2.auto`, `y6` (`_layout`), `L2`, `colocarDireto` e `ns` (`sujaFade`), `bs` (`oficio.limpeza` = pular) | encomendas E02, E05, E10 e E07 com as opções de limpeza (completa, gestos por clique, rápida) e eventos de ponteiro em px da mesa e da tela: a cada passo, a etapa, o pano, o traço, a varrida, o montar sozinho, a peça na mão, as ocultas e o estado de cada suja; no `y6`, as posições, o `zCasa`, as zonas e as máscaras do canvas que o `_layout` leu; E02 com sujas posta toda no lugar, e o sumir da sujeira quadro a quadro; E07 com "A casa faz" na limpeza trocada no preparar |
| `Tests/Golden/bench-dirt-frames.json`, `Tests/Golden/bench-dirt-frames/*.png`, `Art/Textures/Html/Bench/Dirt_*.png` | bancada `Lc` (texturas da sujeira), `new C7` com sujas e `sujeiraTipo`, `e0` (`esfregar`, `atualizar`, `limparTudo`, `desenharOverlay`), `limpaBrilho`, `C7.desenhar` | as cinco texturas (192 × 192); numa mesa de verdade (V04 acesa e apagada, V01, V06 com três tipos), seis sujas no tabuleiro esfregadas, úmidas, com brilho, uma recém-limpa acesa; no V04 (acesa e apagada) também cinco sujas encaixadas entre 14 limpas encaixadas: o roteiro das máscaras, as encaixadas e o quadro inteiro (960 × 540, pxr 0,5) |
| `Art/Fonts/Html/*.ttf` | `@font-face` | Caveat, Cormorant Garamond, DM Sans; subconjuntos `latin` (PT/EN/ES) e `latin-ext` |
| `Art/Textures/Html/*.png` | mapa de imagens da bancada | cômodos e reações do T05 e a textura de papel |

`<lang>` é `pt-BR`, `en` e `es`: cada língua roda o jogo com `?lang=`, porque parte dos dados vem traduzida.

## Galeria de referência

`capture-gallery.mjs` joga a demo inteira com o roteiro automático da v10.3 (`flows/auto3-v10.cjs`, cópia de `tests/v10/auto3.js` do repositório do HTML) e tira um print em 1920×1080 a cada passo em que a tela muda (cômodo, tela, passo, legenda, banner). A saída fica **fora do repositório**, em `../Ref/galeria/pt-BR/`, com um `index.json` que liga cada print ao estado do jogo (dia, tela, passo, xelins). O roteiro usa textos em PT, então a jogada completa é só em pt-BR. Ele pula a bancada (chama `benchDone`) e usa atalhos de vidro (`vidCheat`), como o teste original; prints da bancada e de EN/ES ficam para quando as fases correspondentes precisarem.

## Garantias

- **Determinístico:** duas execuções seguidas produzem arquivos idênticos (estado de runtime como contadores fica de fora).
- **Ordem de chaves preservada** (a ordem aparece na tela; CONVENCOES §5).
- Literais JS lidos estaticamente do HTML são avaliados num `vm` isolado, sem acesso ao Node.
- `probe.mjs` mostra a forma dos objetos expostos pelo jogo (`window.__blk` na casa, `window.__gwX` na bancada), para orientar extratores novos.
