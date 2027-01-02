# Glasswright · Glossário PT → código

Termos do jogo e o nome que eles têm no código (CONVENCOES §5: identificadores em inglês). Termo novo entra aqui **antes** de virar código. A coluna "HTML" mostra como aparece no código de referência, para cruzar com o `app.js` e a bancada.

| Termo (PT) | Código (EN) | HTML | Nota |
|---|---|---|---|
| Encomenda | `Order` | `enc`, `M2[eid]`, `E01`… | id `E01`–`E12` |
| Vitral (o desenho) | `StainedGlass` | `vitral`, `Z2[V01]` | id `V01`–`V10`, `B01`, `B02` |
| Janela (o vão do cliente) | `Window` | `janela`, silhueta | |
| Vidro (recurso) | `Glass` | `vid`, `NV.vid*` | |
| Família de vidro | `GlassFamily` | `az`, `rb`, `am`, `vd`, `cl` | Azuis, Rubis, Âmbares, Verdes, Claros; o código guarda o id do HTML |
| Folha de vidro | `GlassSheet`, `GlassSheets` | folha, `Rh`, `NV.FAMOF` | 14 no catálogo da Glass Co.; o preço é o da família |
| Necessidade de vidro | `GlassNeed` | `vidNeed` | m² por família |
| Estoque / a caminho | `GlassStock` / `GlassOrder` | `vid.stock` / `vid.pedido`, `vid.carga` | |
| Repartição (das cores) | `GlassSplit` | `VIDSPLIT` | fração por família |
| Metro quadrado | `SquareMeters` | `m²` | |
| Xelim | `Shilling` | `coins`, `moedas` | |
| Lata (de xelins) | `CoinTin` | `lata` | |
| Pagamento | `Payment` | `pagamento`, `A0` | |
| Pedido (avulso, modo livre) | `CommissionRequest` | `pedido`, `P01`…, `Xa` | |
| Galeria (de Bath) / Pembroke | `Gallery` | `gal`, `galValor` | |
| Prancha | `Board` | `prs`, `gal` | encomenda (fita vermelha) ou galeria (fita verde) |
| Cartão 1:1 | `Cartoon` | `r.cartT`, `r.cartIn` | C13: o desenho do vitral no tamanho real, na mesa de montagem; não é o cartão de ferramenta (`ToolCard`) |
| Estante de pranchas | `BoardRack` | `PRS_MAX` | |
| Etapa da prancha | `BoardStage` (`Card`, `Built`, `Crate`) | `gal.estado`: cartao, montado, caixote | |
| Prancha da galeria | `GalleryBoard` | `de.gal`, itens de `de.prs` | chave da estante `vitral\|corte\|tamanho\|escala`; chave da venda `vitral\|corte\|peças` |
| Pedido rápido (do vidro que falta) | `GalleryFlow.QuickOrder` | `galPedirFalta` | |
| Conta na Glass Co. | `GlassCoAccount` | `vidHale` | aberta pela 1ª compra de vidro |
| Livro de pedidos / linha | `GlassCoLine` | `lista8` | vidro (m²) ou ferramenta |
| Pacote (de ferramentas) | `Package` | `pacote`, `pres` | chega no correio da manhã |
| Bancada | `Bench` | iframe `T06` | |
| Jeito de jogar (preset) | `PlayStyle` (`Cozy`, `Workshop`, `Purist`) | `presetBase`, `E0`: aconchego, oficina, purista | Aconchego é o "Relaxar", Oficina "A oficina completa", Purista "Só montar"; o Mestre antigo é a Oficina na mesa de Desafio |
| Nível da mesa | `TableLevel` (`Calm`, `Normal`, `Challenge`) | `f.s.mesa`, `H3`: tranquila, normal, desafio | |
| Personalizado | `GameState.CustomPreset` | `preset === "personalizado"` | alguma opção fora do jeito e da mesa |
| Opção (de ofício ou de mesa) | `GameOptionDefinition`, `GameState.Options` | `f2.opcoes`, `f.s.opcoes`, `Ftq.ops` | ids e valores ficam os do HTML (`mesa.encaixe` = `exato`) |
| Opções (tela) | `OptionsCatalog`, `OptionsMenu`, `OptionsView`, `Screen_Options` | T10, `nl` | as abas são `OptionTab`; "A casa faz" segue no `CraftFlow` |
| Mesa (de montagem) | `Table` | `mesa` | |
| Peça | `Piece` | `peca`, `pecas` | |
| Corte | `Cut`, `CutKind` | `corte`: `classico`, `radial`, `chumbo`, `estrutura` | `Classic`, `Radial`, `Lead`, `Structure` |
| Mesa cortada (corte pronto para a bancada) | `BenchCut`, `BenchPiece`, `CutGenerator`, `CutCache` | `B6`, `E4` | peças com id, dados e contorno principal; o HTML guarda as 10 últimas |
| Contorno principal (da peça) | `Outline` | `pts` (`Ya`) | o maior polígono da peça |
| Tamanho | `Size` | `tamanho` | número de peças nominal |
| Silhueta (do vitral) | `Silhouette` | `silhueta` | polígono do contorno, em px do desenho |
| Região (do desenho) | `StainedGlassRegion` | `regioes[]` | polígono de uma cor/vidro com `tag` |
| Grade (do corte clássico) | `Grid` | `info.grade`, `cols`/`rows` | colunas × linhas de células |
| Célula | `Cell` | `celula` | índice `linha·colunas + coluna`; a peça guarda a célula-semente |
| Aba (do encaixe) | `Tab` | `abas`, `Ps` | lingueta das bordas internas do clássico |
| Anel (do corte radial) | `Ring` | `anel`, `info.aneis` | coroa de setores em volta do centro; o anel 0 é o miolo |
| Figura (peça figurativa) | `Figure`, `FigureSet` | `figura`, `FTQ_FIG`, `ftq_figPts`, `FTQ_FIG_VITRAL` | estrela, folha, coração…; no clássico com mesa.figuras ligada, um bloco 2×2 vira 3 peças em volta da figura |
| Escala | `Scale` | `curta`, `real` | `Short`, `Real` |
| Chumbo | `Lead` | `chumbo` | |
| Sujeira (da peça) | `Dirt` / `DirtMask` | `suja`, `e0` | grade 32 × 32 sobre a caixa da peça |
| Tipo de sujeira | `DirtKind` | `sujeiraTipo` | Poeira `Dust`, Fuligem `Soot`, Musgo `Moss`, Sal `Salt`, Cera `Wax`; vem do cômodo |
| Cômodo (do cliente) | `Room` | `comodo` | cozinha, capela…; o código guarda o id do HTML |
| Rede de chumbo | `LeadNetwork` | `Ns`, `_rede` | as linhas de chumbo do desenho (silhueta e bordas das regiões), sem trechos repetidos |
| Largura do chumbo | `LeadWidth` | `largura_chumbo` | em px do desenho, por vitral |
| Nó da rede / junta com nó de solda | `LeadNode`, `IsJoint`, `LeadJoints` | `v0`, `_grafoJuntas`, `juncao` | vértice da rede com os próximos (< 1,6) fundidos; leva nó de solda onde 3+ regiões se encontram, ou 2 na borda da silhueta |
| Traço redondo (malha) | `StrokeGeometry` | `lineJoin`/`lineCap` `"round"` | a área de um traço do canvas como união de cápsulas |
| Catálogo de vitrais | `StainedGlassCatalog` | `Z2` | os desenhos de vitral como ScriptableObject, importados de `windows.json` |
| Padrão do vidro | `GlassPattern`, `GlassPatternLayers` | `bi`, `zi`, `xi`, `vi`, `Ai`, `yi` | textura de superfície por tipo de vidro (nuvens, estrias, martelado, hachura, catedral, luz suave) e as camadas que cada região desenha, com o deslocamento do HTML |
| Arte do vitral | `WindowArtRenderer`, `WindowArtStyle` | `Le`, `j1`, `Ei` | o vitral inteiro pintado numa textura (vidro, grisalha, chumbo, moldura); as peças recortam dela |
| Detalhes especiais | `WindowDetails` | `Ve` (`ui`, `pi`) | o que o V01 e o V10 pintam por cima do vidro conforme a etiqueta da região (sol, trigo, pétala, trevo…) |
| Motivo escondido | `HiddenMotifs`, `HiddenMotifPlacement`, `HiddenMotifKind` | `Se`, `L0`, `Fe` | desenho pequeno em grisalha (gato, chave, sino…) num lugar fixo de cada vitral, para o jogador achar |
| Canvas da arte | `IArtCanvas`, `ArtPathCanvas`, `ArtShape` | contexto 2D do canvas | a parte do canvas que o Core chama para desenhar; o `ArtPathCanvas` transforma cada fill e stroke numa malha |
| Sprite da peça | `PieceSpriteLayout`, `WindowArtRenderer.RenderPieces` | `a6`, `gw10_a6`, `gw10_bordas`, `peca.bb` | a imagem de uma peça de vidro na mesa: a arte do vitral recortada pelos polígonos da peça, com a borda de corte (ou de chumbo) e uma folga de 4 px lógicos |
| Verso da peça | `WindowArtRenderer.RenderPieceBacks`, `PieceBackBatches`, `PieceBackNoise` | `f9`, `qn`, `peca.verso`, `cvVerso` | o lado de trás de uma peça virada na mesa: o sprite desfocado, escurecido, com um véu claro e grão, desenhado espelhado |
| Tira de chumbo | `LeadPanel`, `WindowArtRenderer.RenderLeadStrips`, `PieceSpriteLayout.ForLines` | peça `tipo: "chumbo"`, `linhas`, `a6`, `Pn` | no corte de estrutura, a peça de chumbo de um painel, que o jogador assenta antes do vidro: as linhas de chumbo do painel com halo, sombra e fio de luz |
| Folha de sprites | `PieceSpriteSheet` | — (o HTML usa um canvas por sprite) | uma textura com vários sprites lado a lado, em prateleiras, cada um no seu lugar (slot) |
| Efeito da peça | `PieceEffect`, `PieceEffectLayout`, `WindowArtRenderer.RenderPieceEffects` | `ct`, `gwSombraC`, `gwSilueta`, `lt`, `Hc`; `cvSombra`, `cvCor`, `cvSolta`, `cvSil` | o que a mesa desenha junto da peça a partir do sprite dela: sombra (erguida ou solta), espessura, luz colorida na mesa e relevo |
| Brilho especular | `SpecularBand` | `gwBrilho`, `gwBrilhoMesa`, `cvBr` | a faixa de luz que corre a 45° pelo vidro conforme a câmera anda, uma a cada 560 px de tela |
| Bloom | `BoardBloom`, `WindowArtRenderer.RenderBloom` | `ftq_bloom`, `_ftqBloom`, `FTQ_FATOR_VIDRO` | o halo do vidro aceso na mesa: a camada do vidro reduzida, desfocada e somada em screen |
| Câmera da mesa | `TableCamera` | `C7.cam` (`z`, `tx`, `ty`, `zAlvo`, `txA`, `tyA`), `zoomEm`, `deslocar`, `_limitarCam` | zoom e translação da bancada em px lógicos; as ações mexem no alvo e a câmera chega a ele suavemente |
| Tabuleiro | `TableLayout.Board` | `J` | o quadrado de 800 px onde o vitral é montado; a câmera nunca o tira da faixa central da tela |
| Mesa grande | `TableCamera.BigTableZoom` | `_ftqGrande`, `ftq_limitarCam`, `ftq_zMin` | mesa com muitas peças e mesas legíveis ligadas: o mundo é a tela vista com zoom menor, e o zoom mínimo desce junto |
| Mesa 3D (inclinação) | `TableTilt` | `GWTILT` | a bancada inclinada 13° para trás em perspectiva; o mouse passa pela conta inversa |
| Vista da mesa | `Bench/Table` (prefab), `TableCameraRig`, `TableSurface`, `TableCameraInput`, `TableProjection` | `C7.desenhar`, canvas da bancada | a câmera da Unity guiada pela câmera da mesa, o fundo desenhado e os controles de zoom e arrasto |
| Mão-guia (do montar) | `TableGuideHand`, `GuideHandFrame` | `M7`, `s2`, `flags.maoGuia`, `mesa.mao_guia` | D10: a mão que leva o fantasma de uma peça ao lugar depois de 5 s parado; some ao pegar uma peça e não volta naquele corte |
| Mão do gesto | `TableGestureHand`, `GestureKind`, `GestureTarget`, `GestureHandPose` | `A5`, `H`, `k7`, `n0`, `flags.maoGesto` | D10: a mão que ensina um gesto (limpar ou varrer com o pano, soldar, girar) depois de um tempo parado; some quando o jogador faz o gesto, e o gesto não a traz de novo |
| Rótulo do girar | `GestureLabel`, `IBenchGestureLabel`, `BenchGestureLabelView` | `A5` (`rotulo`), `girarDica` | D10: a pílula "R · botão direito" ou "LB · RB" acima do arco do girar |
| Bilhete de ferramenta (da Ada, na mesa) | `ToolIntro`, `ToolIntroSetup`, `ToolIntroRecord` | `ftxA`, `ftxA_FILA`, `ftxA_TAG`, `ftx_st().ferr` | D10: a Ada apresenta as ferramentas da mesa uma a uma, com o cartão e um bilhete ao lado do botão até o primeiro uso ou um minuto |
| Cartão de ferramenta nova | `ToolCard`, `ToolCards`, `ToolCardQueue`, `ToolCardView` | `GWL8.cartao`, `CARTOES`, `CART_ORD`, `de.ferrCard` | E08: o papel que apresenta a ferramenta antes do primeiro bilhete; um por vez, uma vez por ferramenta |
| Rolagem pela borda (mesa grande) | `TableEdgeScroll`, `EdgeArrow` | `ftq_rolarBorda`, `Ftq.rol`, `ftq_setaBorda`, `.ftq-seta` | D11: a peça arrastada até a borda leva a mesa |
| Mapa da mesa (mesa grande) | `TableMinimap`, `MinimapTransform`, `MinimapPicture`, `BenchMapView` | `ftq_mapa`, `Ftq.mapaT`, `.ftq-mapa` | D11: o mapa no canto que leva a câmera |
| Desfazer (mesa) | `TableHistory` | `lembrar`, `esquecer`, `desfazer`, `pilha` | D11: Ctrl+Z e o link "Desfazer" do trilho, até 10 passos |
| Aviso (canto da tela) | `TableNotices`, `TableNotice`, `IBenchNotices`, `BenchNoticesView` | `d2`, `pe`, `.aviso`, `#camada-avisos` | D11: o bilhete de papel no canto de baixo à direita |
| Segredo (do vitral) | `TableSecret`, `SecretRecord`, `GameState.Secrets`, `IBenchSecret`, `BenchSecretView` | `segredos`, `E3`, `us`, `ps`, `fs`, `ms` | D11: o motivo escondido achado contra a luz ou com a lupa; fica no álbum |
| Papelzinho | `TablePaperNotes`, `TablePaperNote` | `ftx_papelzinho`, `.ftx-papel` | D11: o papel solto na mesa, preso num ponto da tela, que some sozinho |
| Recorde (de tempo) | `TimeRecord`, `BenchRecords`, `GameState.Records` | `recordes`, `registrarTempo` | D11: o melhor tempo de um vitral num corte e tamanho, com ou sem ajuda |
| Relógio da mesa | `TableTimer` | `h1`, `F1`, `#t06-relogio` | D11: o tempo de montagem e as ajudas usadas |
| Painel do fim (da mesa) | `TableEndSummary`, `IBenchEndPanel`, `BenchEndPanelView` | `ua`, `ds`, `.t06-fim` | D11: "Vitral montado" com o tempo, o recorde e o selo |
| Barra do topo (da mesa) | `TableTopBar`, `TableCounter`, `IBenchTopBar`, `BenchTopBarView` | `.t06-topo`, `T2` (relógio), `Y2` (contador) | D11: o vitral, o corte, o relógio e o contador |
| Barra de fases (da mesa) | `TablePhases`, `PhaseStep`, `AssembleSub`, `IBenchPhases`, `BenchPhasesView` | `.t06-fases`, `o4`, `ra`, `subfase` | D04: Limpar · Montar · Soldar · Polir, com o passo aceso |
| Tela do preparar (da mesa) | `IBenchPrepare`, `BenchPrepareView`, `TableCleaning.CleanAll` | `.t06-prep`, `ts`, `q7`, `y6` | D03: os rótulos da bandeja e das limpas, "Limpar tudo" e "Montar já" |
| Barra de dicas (da mesa) | `TableHints`, `TableHintItem`, `IBenchHints`, `BenchHintsView` | `.gw-dicas`, `gwD`, `gwDicasRender` | D04: os controles da montagem nas primeiras peças |
| Dica de limpar | `TableCleanHint` | `gw103_dicaLimpar` | D03: o papel "Primeiro o pano…" ao apertar uma peça da bandeja |
| Selo de latão | `SealRecord`, `GameState.Seals`, `BenchRecords.Seal` | `selos`, `selar`, `selo` | D11: o vitral montado na mesa Desafio |
| Conquista | `AchievementId`, `AchievementRules`, `AchievementWatch`, `GameState.Achievements` | `conquistas`, `Y0`, `G0` | D11: só a regra e o aviso para a plataforma |
| Tutorial de 3 peças | `ToolIntroSetup.Tutorial`, `ToolIntro.ShowObjective` | `ftxTut`, `objetivoVisto`, `na`, `is` | D10: na primeira encomenda, o objetivo no alto da mesa até a primeira peça e a borda só depois da terceira |
| Palco da mesa | `TableViewport` | `R.ajustar`, `#moldura` | a tela lógica de 1920 × 1080 encaixada na janela, com faixas onde sobra |
| Silhueta no tabuleiro | `TableSurface`, `WindowArtRenderer.RenderSilhouetteMask`, `RenderSilhouetteHalo` | `silPath`, `_desenharTabuleiro`, `_sombrasTabuleiro` | o contorno do vitral no tabuleiro, onde as peças encaixam: preenchimento claro, traço tracejado e halo |
| Encaixe no tabuleiro | `TableBoardFit` | `s`, `ox`, `oy`, `tx`, `ty` | o desenho cabe em 760 × 760 no meio do tabuleiro; cada peça encaixada fica com o centro no ponto correspondente |
| Camadas das peças encaixadas (vidro e fio de luz) | `WindowArtRenderer.RenderPlacedLayers` | `_camadas`, `vidro`, `fio`, `_atualizarCamadas` | as peças encaixadas numa imagem só, e o fio de luz quente em volta delas, recortado pela silhueta |
| Peça solta | `LoosePiece`, `LoosePieceDraws`, `LooseDraw` | `soltas()`, `_desenharPeca`, `gwRelPeca`, `cvSolta` | peça fora do lugar, deitada na mesa: sombra, espessura, relevo e brilho, ou o verso se virada |
| Mesa (estado e regras) | `BenchTable`, `TablePiece`, `TablePieceShape`, `TableSetup` | `C7` (`x`, `y`, `rot`, `ang`, `verso`, `enc`, `fixa`, `z`), `sementeMesa` | as peças de um vitral cortado na mesa e as regras de espalhar, girar, virar e encaixar |
| Espalhar (as peças em volta do tabuleiro) | `BenchTable.Respread`, `TableScatter`, `ScatterZone`, `ScatterHome` | `espalhar`, `_espalharColunas`, `_escolherCasa`, `_empacotar`, `_zonasTela`, `zCasa` | colunas de peças nas faixas livres da tela, no maior zoom em que todas cabem (o zoom de casa) |
| Saída da caixa | `BenchTable.ExitedBox`, `PieceMove` | `caixaSaida`, `mover`, `anim` | ao abrir a mesa sem movimento reduzido, as peças saem do monte para as colunas |
| Monte da separação manual | `BenchTable.ManualPile`, `TableScatter.ManualPile` | `monteManual`, `p1`, `_monte` | com a separação à mão, as peças chegam num monte à direita do tabuleiro |
| Caixa do vidro e feltros (estrutura) | `BenchTable.GlassBoxOpen`, `TableScatter.GlassBox`, `BenchTable.Felts` | `caixaAberta`, `v5`, `feltros`, `_feltroSob` | no corte de estrutura, o vidro espera numa caixa até a rede de chumbo ficar pronta; as tiras ficam sobre feltros |
| Encaixe (da peça solta) e assentar | `BenchTable.TrySnap`, `SnapTolerance`, `PieceSettle` | `tentarEncaixe`, `distEncaixe`, `mesa.encaixe`, `_assentar`, `settle` | a peça de frente e sem giro a menos de 36/22/10 px do alvo vai ao lugar: puxão e quique |
| Mistura (arte fora do tabuleiro) | `LooseArt.Mixed` | `ftq_mix`, `FTQ_PISO_LUZ`, `ftq_dentroMesa` | a arte apagada com 40% da acesa por cima: a peça solta fora do tabuleiro com a mesa acesa |
| Qualidade dos sprites | `TableQuality`, `TableCamera.Quality` | `q`, `verificarQualidade`, `qualidadeDesejada` | px por px da mesa em que as peças estão desenhadas; muda com o zoom depois de 0,25 s |
| Tampo (madeira e luz) | `TableSurface`, `Table_Wood` | `ir`, `gwTampoLuz`, `_desenharFundo` | a madeira da mesa, que acompanha a câmera a 95% do zoom, e a luz quente do alto à esquerda |
| Painel de chumbo (corte de estrutura) | `LeadPanel` | `chumbos[]`, `linhas`, `info.grade_chumbo` | um retângulo da grade com as linhas de chumbo que caem nele |
| Dados da peça | `PieceTraits`, `CutTraits` | `fam`, `borda`, `detalhe`, `regs`, `cx`, `cy`, `viz`, `chumbo`, `area`, `forma` (`qa`, `Ws`, `_7`) | o que a bancada sabe da peça além da geometria |
| Família de cor | `ColorFamily` | `vermelhos`, `amarelos`, `verdes`, `azuis`, `roxos`, `neutros` (`Na`) | `Reds`, `Yellows`, `Greens`, `Blues`, `Purples`, `Neutrals`; não confundir com a família de vidro |
| Forma da peça | `PieceShape` | `pequenas`, `alongadas`, `largas` (`_7`) | `Small`, `Elongated`, `Wide`, para os montes por forma |
| Vizinha (peça) | `Neighbors` | `viz` | peças que encostam nesta |
| Pintura (grisalha) | `PaintStroke` | `pintura[]` = `{ w, pts }` | traço pintado sobre o vidro do desenho |
| Malha da peça (triangulação) | `Triangulator`, `TriangleMesh` | — (o HTML recorta o canvas pelo caminho, `e.clip`) | triângulos que cobrem os polígonos da peça, para desenhar o vidro na Unity |
| Cores do vidro | `GlassColors` | `V3`, `D1`, `X2`, `Ci` | mistura de bytes, clarear, escurecer e a variação de cor de cada região (`RegionTint`) |
| Solda | `Solder` | `solda` | |
| Junta-chave / resto (da solda) | `SolderJoint.IsKey`, `SolderPlan.Keys` / `Rest` | `chave`, `chaves`, `resto` (`_gwInit`) | as juntas que o ferro fecha uma a uma; o resto fecha em cascata depois |
| Medidor e faixa dourada (da solda) | `SolderMeter`, `Band` | `_gwDur`, `_gwFaixa` | o ponteiro dá uma volta enquanto o ferro está seguro; soltar na faixa dá gota limpa |
| Nota da gota: pouca, boa, limpa, escorreu | `SolderGrade`: `Little`, `Good`, `Clean`, `Runny` | `_gwNota` | |
| Tempo dos gestos: normal, folgado, sem pressa | `GestureTime`: `Normal`, `Relaxed`, `NoRush` | `acesso.tempo_gestos` | opção de acessibilidade (H) |
| Ferro (de solda) / estado da solda | `TableSolder`, `Iron`, `SolderState`: `Waiting`, `Auto`, `Light`, `End` | `V7`, `fx_`/`fy_`, `estado`: "esperando", "auto", "luz", "fim" | |
| Selo da solda: firme, limpa, de mestre | `SolderSeal`: `Firm`, `Clean`, `Master` | `gwSelo` no `_terminar` | |
| Massa | `Putty` | `massa` | |
| Polir | `Polish` | `polir` | |
| Medição / cota | `Measurement` / `Dimension` | `medicao`, `cotas` | |
| Calendário / dia | `Calendar` / `Day` | `NV.dia`, `dataD` | dia 1 = qua 03/04/1907 |
| Agenda / batida | `Agenda` / `Beat` | `AGENDA`, `beat` | |
| Correspondência / item do correio | `Mail` / `MailItem` (`MailKind`) | `mail`, `k`: ada, enc, agr, pag, pres, postal, car, disco | |
| Agradecimento | `ThanksNote` | `thanksQ`, `agr` | encomendas por carta |
| Parede de memórias | `Wall` / `WallItem` | `wall` | foto ou carta |
| Pagamento a caminho | `PendingPayment` | `pend` | vira carta `pag` na manhã seguinte |
| Etapa da encomenda | `OrderStage` | `de.o`: carta, aceita, medida, montada, entregue | |
| Onde estão os painéis | `PanelsLocation` | `panels`: none, mesa, patio, caixote, carroca, inst | |
| Encomenda presencial / por carta | `OrderKind.City` / `OrderKind.Letter` | `kind`: cidade / carta | |
| Carta guardada (no quadro) | `GlassState.Guarded` | `vid.guard` | |
| Lençol | `Sheets` | `sheets` | |
| Livro-caixa / linha | `Ledger` / `LedgerEntry` | `de.caixa`, `GWL8.CX` | motivo em `LedgerReason` |
| Acerto da lata | `LedgerReason.TinAdjustment` | "Acerto da lata" | |
| Ofício ("A casa faz") | `CraftFlow`, `CraftStage`, `AutoStages` | `oficio.*`, `NV.auto` | etapa da casa que a opção pode tocar sozinha |
| Ócio / lembrete | `IdleWatch` / `IdleReminder` | `ocioT`, `ocioN`, `nadaPendente` | |
| Título / prestígio | `Title` / `Prestige` | `titulos`, `prestigio` | |
| Ferramenta | `Tool` | `ferramentas`, `FERR` | |
| Disco / gramofone | `Record` / `Gramophone` | `discos`, `vitrola` | |
| Caixote / charrete | `Crate` / `Cart` | `caixote`, `carroca` | |
| Caderno | `Notebook` | `cad` | |
| Glass Co. (Merrowby Glass Co.) | `GlassCo` | `forn`, `loja` | |
| Balcão da Glass Co. / livro de pedidos | `GlassCounter` / `OrderBook`, `OrderBookLine` | `SCR.loja` / `lista8` | E02: o livro espera, sem pagar, a próxima visita |
| Tela do balcão / vão da estante / gaveta | `GlassCoView`, `GlassCoPage` / `GlassCoBay` / `GlassCoDrawer` | `.k-loja`, `.bay`, `.dr` | E02: a tela só mostra a página que o App monta |
| Próximo passo | `NextStep` (`NextStepKind`) | `proximoPasso().curto` | o texto fica com a localização |
| Saída (o que dá para fazer agora) | `ExitKind` | `saida()[].k` | sem nenhuma = travado |
| Incoerência / auto-reparo | `Incoherence` / `RepairFlow` | `incoerencias`, `arruma`, `vigia` | |
| Vidro fiado | `RepairResult.GlassOnCredit` | bilhete do Sr. Hale no `arruma` | |
| Gabinete de discos / corda | `RecordCabinet`, `RecordSlotKind` / `GramophoneSpring` | `GWL8slotTx`, `discoCont` / `GWgramS` | C17: 12 divisórias numeradas e a capa do disco da casa; a corda dura 10 minutos |
| Registro da estante / risco / veredito | `RackLedger`, `RackLedgerView` / `Marks` / `RackVerdict` | `SCR.est` / `tally` / `veredito` | E03: cada risco e cada folha em pé valem 0,1 m² |
| Ferramentas da Ada / estojo / lição da bancada | `ToolShelf`, `ToolShelfView` / `Kit` / `Lessons` | `SCR.ferr` / `kit` / `cartVistos`, `rever` | E05: o que está na prateleira, em uso ou guardado; a lição reabre o cartão já visto (E08) |
| Estante de pranchas (a tela) / em que pé está | `BoardShelf`, `BoardShelfView` / `BoardShelfPlace` | `SCR.pran` / `estadoEnc`, `estadoGal` | E06: a encomenda, as da galeria e a vaga da nova; a lista guardada é o `BoardRack` |
| Pasta da galeria / corte fechado | `GalleryFolder`, `GalleryFolderView` / `FolderCutLock` | T07, `NV.pastaVestir` / `NV.pastaCortes` | E09: escolhe o desenho, o corte e o tamanho da próxima prancha |
| Gazeta de Merrowby / recorte | `GazetteFlow`, `GazetteIssue`, `GazetteView` / `GazetteCutting` | `GW94.gazeta` / `recortes` | E13: a notícia do título novo e o pedaço dela no caderno |
| Cena que toma a tela | `InputLayer.Takeover` | `NV.cine`, `GW94.lock` | A13 |
| Fim da demo / cena final / obrigado | `EndingFlow`, `EndingView` / `Finale` / `Thanks` | `NV.checkEnd` / `NV.cenaFinal` / D01 | B18, E13 |
| Figura do personagem (corpo inteiro) | `CharacterStageView`, `CharacterArt`, `FigurePlacement` | `GWFIG`, `H.fig` | F01, F02; não confundir com `Figure`, a peça figurativa |
| Opções de leitura (letra de forma, espaço, fundo) | `TextLegibility`: `PrintLettering`, `WideSpacing`, `SolidBackground` | `gw102-forma`, `gw102-amplo`, `gw102-opaco` | H |
| Tamanho do texto | `TextLegibility.TextPercent`; folhas geradas por `TextSizeSheets` | `acesso.texto`, `--ts` | H |
| Papel que rola | `PaperScroll`; tamanho dos papéis em `TextLegibility.PaperPercentOf` | `overflow:auto`, `zL8` | H |
| Alto contraste | `HighContrast` (`TextLegibility`, `TableSurface`, `BenchTableOptions`), classe `gw-contraste` | `acesso.contraste_ui`, `alto-contraste`, `p9` | H |
| Baixo consumo | `LowPower` (`BenchTableOptions`, `TableSurface`, `TableCameraRig`, `TableSolderLayer`) | `acesso.baixo_consumo`, `R.baixoConsumo` | H |
| Aviso do baixo consumo | `LowPowerHint`, `GameState.LowPowerSuggested` | `_e`, `quedaQuadros`, `sugeriuBaixoConsumo` | H: sugere o modo uma vez, quando a bancada fica lenta |
| Brilho de acerto | `RightSpotGlow` | `mesa.brilho`, `brilhoAlvo`, `_ftxAlvo` | D04: o lugar certo acende com a peça perto |
| Canto da câmera | `CameraCorner` | `streamer.canto` | O canto da mesa que as peças evitam, para a câmera de quem transmite |
| Atalhos de teclado | `Shortcuts` | `controles.atalhos`, `c4` | As teclas das ações da bancada, que o jogador troca nas Opções |
| Correção de cor (daltonismo) e brilho | `ScreenCorrection` | `GW102_CB`, `gw102_aplica` | H |
| Luz do vitral aos pés do cliente | `WindowLight`, `SetFloorLight` | `GWBinst.cor`, `tinge` | F01 |
| Expressão | `CharacterExpression` | `ex` | neutra, sorriso, preocupada, surpresa |
| Quem aparece em casa (Sr. Tobin, Sr. Pell) / onde pisa | `VisitorRules` / `Room.VisitorSpot` | `tobinPresente`, `vidTobin`, `GWbatida`, `NV.carteiro` / `GWFIG.onde` | F02, C18; não confundir com a visita ao cliente (`Visit`) |
| Balão de fala | `gw-balloon`, `SpeechTypewriter` | `Oe.say` | F03 |
| Prego "a caminho" | `HudNailView`, `HudRules.Nail` | `GWL8prego` | E10 |
| Catálogo de discos / cupom / canhoto | `RecordCatalogue`, `RecordCatalogueView` / `Coupon` / `CouponReceipt` | `SCR.discos` / `cupom` / `env` | E04: até três discos por cupom; o vale postal sai da lata na hora |
| Disco pedido | `RecordOrder` | `discos.ped` | chega pela agenda em 2 dias |
| Bilhete da Ada (no caderno) | `Notes` | `bil` | |
| Recibo | `Receipts` | `recibos` | |
| Nível de ferramentas | `ToolLevel` | `ferrNiv` | vitrais que passaram pela bancada |
| Jogador roteirizado | `ScriptedPlayer` (testes) | `tests/v10/auto3.js` | |
| Estado do jogo | `GameState` | `de` + `f.s` | |
| Miniatura do peitoril | `SillMini` | `ge.sillMinis`, `sillRefresh` | C01: as seis do janelão da loja, que viram os vitrais entregues |
| Escada de mão | `StepLadder` | o grupo ao lado da janela em `buildClient` | C07: nos três cômodos dos clientes |
| Espaço de save (jogo salvo) | `SaveSlots`, `SlotSummary` | `espaco`, `espacos()`, `S6` | A11: os três jogos salvos |
| Perfil comum | `SharedProfile` | `glasswright.novademo.global`, `_global` | A11: opções gerais, teclas e conquistas dos três jogos |
| Tempo de jogo | `PlayClock`, `PlaySeconds` | `tempoDeJogo`, `notarEntrada` | A11: sem as pausas de mais de um minuto |
