# Glasswright · Porte HTML → Unity · Inventário de features e plano

Base analisada: `Ref/26-nova-demo-v10.3.html` (a especificação) e o código-fonte da tag `v10.3` do bundle (`src/app.js` montado, `src/demo.patched.html`, patches `tools/v10/gw10*/gw102*/gw103*`).
A tentativa anterior (branch `unity`, Fase 0) foi **ignorada**; este plano começa do zero.
Unity alvo: **6000.6.11f1 (Unity 6.6) + URP** (já instalada na máquina; trocada da 6.3 LTS em 01/12/2026).

---

## 0. Como o jogo HTML é feito (o que estamos portando)

| Parte | Fonte | Tecnologia | Tamanho |
|---|---|---|---|
| **A casa**: loja da frente, oficina, pátio, cômodos dos clientes, mapa, correio, caderno, memórias, caixote, gramofone, telas de papel | `app.js` (25,5 mil linhas, legível) | three.js + DOM/CSS/SVG + Canvas2D para texturas | ~150 primitivas, 16 luzes, nenhum modelo |
| **A bancada**: o quebra-cabeça do vitral (corte, limpar, montar, soldar, polir) | iframe minificado (3,4 MB) | Canvas 2D lógico 1920×1080 | 14 webp, 18 woff2 |
| **Áudio** | as duas partes | 100% WebAudio sintetizado (foley, eventos A01–A36, 10 músicas procedurais) | 0 arquivos de som |
| **Textos** | `GW_TX` (hash→en/es, PT inline), `textos.json`, `Ftue.S` | 3 línguas: pt-BR, en, es | ~8 mil linhas |
| **Save** | `localStorage`; o estado da casa (`de`) vive dentro do save da bancada (`f.s.flags.casa`) | envelope com checksum | — |

As duas metades conversam por ganchos (`GWhook`/`__gwHook`). **Na Unity isso vira um jogo só, com um único modelo de estado.**

---

## 1. Inventário de features

IDs servem para rastrear o porte (checklist de paridade). Linhas = `src/app.js` da v10.3.

### A. Fundação e sistemas transversais

| ID | Feature | Detalhes que precisam bater |
|---|---|---|
| A01 | Idioma PT/EN/ES | `?lang`/opção; trocar recarrega; `GWt(hash,pt)`, `GWf` com `{0}`; `GWg` sempre feminino; decimal com vírgula (PT/ES) ou ponto (EN) (L1–77) |
| A02 | Tweens e timers | fila global, easing inOutCubic, tweens com dono que **finalizam ao sair da tela** (`GWflush`), tween de câmera e de objeto com arco (L79–128, 2692–2775) |
| A03 | Juice (`GWJUICE`) | squash, pop, balanço 2,5 Hz, hit-stop ≤90 ms, tremor ≤0,012, vibração do gamepad, partículas 3D (pool 96: poeira, palha, vidro, cera, serragem, tinta, giz, brasa) e 2D (≤120), carimbo `.gwSelo`, máquina de escrever 45 cps com blip a cada 3 letras (L770–1017) |
| A04 | Dono do clique (`GWINPUT`) | pilha de camadas de UI que absorvem o clique; cena só clicável com câmera parada; arrasto >14 px não é clique (L1018–1073) |
| A05 | Avanço de leitura (`GWLE`) | nenhum texto some por tempo; 1º clique completa, 2º avança; dica após 1,5 s; ignora duplo clique <220 ms; fila de legendas com 120 ms (L1074–1186) |
| A06 | Picking e foco | raycast só em malhas visíveis; alvo mais próximo em tela com tolerância 10+…px; calha de 10 px entre porta e objeto; foco por setas em cone; outline pós-processado (cor #fff5df) (L2300–2691, 17827) |
| A07 | Gestos contínuos | `prog`: linha, círculo (voltas), livre, segurar (`hold`, `gain`), `release`, som contínuo (`somK`) |
| A08 | Input | teclado (setas, Enter/A, Esc/B, Q/E cômodos, Y caderno, P pausa), mouse, **gamepad** com glifos trocáveis (A/B/Y/LB/RB), remapeamento |
| A09 | Cursor tematizado | mão da Ada com dedal; 4 estados; 32/40 px; grande 48 / enorme 72 (L10680) |
| A10 | Movimento reduzido | quase toda animação tem versão curta/pulada |
| A11 | Save e migração | save único via **Platform Toolkit**, com todo o estado (corrige as chaves que o HTML perde); versionado com migração; auto-save nos mesmos pontos do HTML |
| A12 | Auto-reparo / anti-soft-lock | `NV.saida()`, `incoerencias`, `arruma`, `vigia` a cada 3 s; vidro fiado do Sr. Hale (L16960–17148) |
| A13 | Trava de cena (`NV.cine`/`GW94.lock`) | takeover esconde HUD, bloqueia input 3D, Enter/Espaço no botão principal |

### B. Campanha, economia e regras (lógica pura)

| ID | Feature | Regras-chave |
|---|---|---|
| B01 | Calendário | dia 1 = qua 03/04/1907; pula sáb/dom; linha especial de segunda; "amanhã" vira "na segunda" na sexta |
| B02 | Agenda de 10 batidas | E01, E02, livre, E03, E05, livre, E06, livre, E09, fim; correio de cada batida (cartão do Hale, Pembroke+Lucy, ada2, Bath + postal 2); dia extra se a história não foi entregue (L22979–23479) |
| B03 | Ciclo da encomenda | `de.o[eid]`: carta → aceita → medida → montada → entregue; `de.panels`: none → mesa → patio → caixote → carroca → inst |
| B04 | Encomendas | 6 na demo (E01 Lucy/cozinha, E02 Ellery/sala, E05 Irene/capela presenciais; E03, E06, E09 por carta/postal); `M2` tem E01–E12 |
| B05 | Pagamento | `A0` = carta + 40% das peças + 5/folha suja + 10/nível, arredonda a 5; dinheiro chega no correio do dia seguinte (`de.pend`) |
| B06 | Vidro como recurso | 5 famílias (az 60, rb 100, am 70, vd 55, cl 40 xelins/m²); repartição por encomenda (`VIDSPLIT`); área = W·0,0015 × H·0,0015; estoque inicial; custo arredonda a 0,2 m²; modos on/relax/off (L15616) |
| B07 | Glass Co. | abre após a 1ª entrega/cartão do Hale/carta sem vidro; pedido → chega de manhã na charrete → descarga → estante |
| B08 | Carta guardada | nova encomenda com outra em curso vai ao quadro (`guard`); aceitar sem vidro (`semV`) |
| B09 | Galeria de Bath (v10.3) | preço por peças (45/100/170/270/400/560, ×1,1 fora do clássico, cópia 60%, +10 estreia); tamanhos abrem 1 por venda; vidro por prancha; pedido rápido do que falta |
| B10 | Estante de pranchas | até 3 + a da mesa; levar à mesa troca sem perder progresso; desfazer devolve vidro; sem pranchas idênticas |
| B11 | Prioridade encomenda × galeria | `galCede`, `proximoPasso()` (árvore única de prioridade) |
| B12 | Ferramentas | 5 da Glass Co. (Pano macio 60, Lupa 80, Montes pela forma 90, Montes pela cor 110, Localizador 150) chegam pelo correio; kit da Ada; nível = vitrais que passaram pela bancada |
| B13 | Discos | 13 (casa + N.º 1–12; demo vende 1–3); prazo de 2 dias pela agenda; chegam no correio |
| B14 | Títulos e prestígio | Aprendiz 0 … Mestre da catedral 190; promoção gera a Gazeta |
| B15 | Livro-caixa | ≤60 linhas, motivo inferido, "Acerto da lata" |
| B16 | "A casa faz" (Ofício) | etapas automáticas por opção; bilhete da Ada na 2ª repetição |
| B17 | Ócio | lembrete "nada pendente": 1ª vez na B2, depois 90 s parado, 1/dia, 3 no jogo |
| B18 | Fim da demo | após a E09: cena das seis janelas → D01 |

### C. A casa 3D (cômodos e telas)

| ID | Tela/cômodo | Conteúdo |
|---|---|---|
| C01 | Loja da frente (V02) | janelão em arco com cookie do vitral, placa ABERTO/FECHADO (fecha o dia), calendário (balançar), quadro, parede de memórias, prateleira de ferramentas, foto de 1889 (vira), correspondência, desenho da encomenda, caderno, lata (0/5/11/18 moedas, chacoalhar), gato que muda de lugar por hora, peitoril com miniaturas, presentes dos clientes, lâmpada, gramofone (L3892–4867) |
| C02 | Oficina (V20) | mesa 2,4×2,3 (abre a bancada), estante de vidro por família (níveis por estoque), quadro de ferramentas, estante de pranchas, fogão com brasa/chaleira/vapor, escada, sol com vitral no chão (L5037–6262) |
| C03 | Pátio (V21) | portão (mapa), charrete do Sr. Tobin (entra 2,2 s, sai 1,6 s), descarga do vidro, caixote, cavalete de painéis, etiqueta, lâmpadas; **égua** (4 falas, balanço 2 s) e **muro dos despachos** (≤12 etiquetas) (L6264–7041, 21611) |
| C04 | Hora do dia | 3 ambientes (manhã/tarde/noite) por cômodo: sol, hemi, fill, lâmpada, feixe, poeira; tween 1,6 s |
| C05 | Luz do vitral | spot com cookie desenhado da arte do vitral por homografia, feixe aditivo, poeira em suspensão, shader de lambri |
| C06 | Lençóis | cobrem móveis no início; puxar 0,8 s; caem em sequência |
| C07 | Cômodo do cliente | gerado da encomenda: janela com silhueta real (extrusão com furo), cozinha/sala/capela com mobília e "história", janela quebrada/tapada, reação ao final (L7061–7720) |
| C08 | Visita (V04) | falas por cliente com expressões; "Medir a janela" e "Olhar…" |
| C09 | Medição (V05) | fita de linho, régua de buxo, compasso de vara; cotas por forma (retângulo, óculo, meia-lua, arco, lanceta); tolerâncias justa/boa/aceita; ímã, modo fino, fita torta; lupa; croqui lápis→tinta |
| C10 | Instalação (V07) | painéis com peso e quique; **massa** (malha dinâmica 384×8, velocidade, 97%); pano que cai; revelação com câmera, cliente reage, cartão de entrega |
| C11 | Correspondência (V03) | pilha de cartas; abrir lacre com espátula (segurar, 60% completa sozinho); carta desdobra; aceitar/guardar; pagamento com barbante e moedas; postal vira; texto desenhado em canvas (Caveat), selos, carimbos, lacre por cliente (L9780–10679) |
| C12 | Mapa de Merrowby (V22) | textura procedural 1500×920 (LCG fixo), alfinetes por estado, rota a tinta (Dijkstra nas ruas), carroça, estação e cais, postais de fora; **mapa vivo** (nuvens, maré, barco, fumaça, janelas acesas, gaivotas clicáveis, sino, trem, pessoas, pena) (L10843, 22095–22978) |
| C13 | Mesa de montagem (V06) | zoom e abre a bancada; "ver contra a luz"; "levar ao caixote" |
| C14 | Descarga do vidro | maços por família para o cavalete de feltro (~1,2 s) |
| C15 | Expedição/caixote (V09) | guardar painéis, palha, tampa e **martelo no compasso** (600 ms, janela 150/210 ms), carimbo FRÁGIL que segue o cursor, carregar na carroça |
| C16 | Caderno 3D (V12) e Parede de memórias (V13) | 6 vagas (3 fotos, 3 cartas), foto sépia, "Lembrar em cor" reabre a instalação, placa Autochrome |
| C17 | Gramofone (V02z) | gabinete de carvalho, escolher envelope, dar corda (3 voltas), agulha, prato 8,17 rad/s; corda dura 10 min e desacelera; peças 3D extras (catálogo, cavalete "tocando agora") |
| C18 | Carteiro e chegadas | 3 batidas na porta, Sr. Pell à porta; cartão do dia (folha de calendário que cai) |

**Fora do escopo (código morto/desligado na v10.3, decisão 3):** caco azul (I-11), cavalete V23 (variantes A/B/C), descarga manual, loja 3D A/B/C da v7, lista de desejos, pedidos da cidade (`PEDOFF`), painel GWVAR e notas de dev. Onde o código vivo ainda depende deles (ex.: postal final "sem caco" antes da cena final, frase da lata com desejo), porta-se só o comportamento efetivo da v10.3.

### D. Bancada (quebra-cabeça)

| ID | Feature | Regras-chave |
|---|---|---|
| D01 | Abertura da mesa | encomenda ou modo livre (vitral, corte, tamanho, escala); sujeira por cômodo (fuligem, musgo, sal, cera, poeira); restauro parcial |
| D02 | Mesa de corte (v10) | escolher folha por família (catedral/opalescente/martelado); riscar e destacar até 16 moldes por cor; "A casa corta" |
| D03 | Limpar | pano raio 26 (40 com Pano macio); máscara por peça; limpa a 95%; "Limpar tudo" |
| D04 | Montar | encaixe 36/22/10 px; rotação/verso; blocos que grudam; peças figurativas; radial anel por anel; estrutura chumbo→vidro; assentar com chumbo 0,42 s |
| D05 | Momento de janela | na última peça a UI some e a câmera enquadra o vitral aceso por 3,3 s |
| D06 | Soldar | N juntas = clamp(peças×0,65, 5, 20); segurar e soltar na faixa dourada [.56,.80] (alarga com erros/acessibilidade); notas limpa/boa/pouca/escorreu; faíscas, acorde; cascata de luz |
| D07 | Polir | pó de giz, escova, conclui a 90%; rápido 1,7 s; selo final |
| D08 | Ferramentas | Borda (bordas → cantos → off), Referência, Zoom 0,6–2,5× e seleção (retângulo/laço), Espalhar/Juntar, Mesa de luz, Montes (livres, por cor, por forma, sugerir), Filtro de chumbo, Localizador (3 passos), Lupa 2,5×, Peça contra a luz, girar/virar, pan; **? Estojo**; trancadas com preço |
| D09 | Mesas e presets | Tranquila/Normal/Desafio; Purista/Aconchego/Oficina/Mestre/Personalizado |
| D10 | Tutorial/FTUE | 18 bilhetes da Ada, objetivo, mão-guia após 5 s, tutorial de solda, tutorial de 3 peças, cartões de ferramenta nova |
| D11 | Extras | minimapa em mesas grandes, rolagem pela borda, barra de seleção, Ctrl+Z com mensagens, recordes, selo de latão, 12 segredos, conquistas |
| D12 | Geração de cortes | clássico (grade com abas), radial, chumbo (células), estrutura; tamanhos 48–432 e gigantes 600/800/1000; semente determinística |
| D13 | Render do vidro | catedral, opalescente, martelado, pintado (grisalha), joia, dupla face; chumbo em 3 traços com nós; brilho especular, bloom, sombra da peça |

### E. Telas de papel (DOM → UI), HUD e meta

| ID | Tela | Conteúdo |
|---|---|---|
| E01 | Palco de papel (GWL8) | 1600×900 lógico (até 1000 de altura), atalhos entre telas (`irLoja`, `irMapa`, `irCasa`, `mostrarPasta`) |
| E02 | Merrowby Glass Co. | 14 folhas, gaveteiro de ferramentas, livro de pedidos (4 linhas, teclado), sineta, recibo, Sr. Hale com falas, colinha do vidro |
| E03 | Registro da estante | estante SVG, prancheta, riscos de contagem (0,1 m²), veredito |
| E04 | Gabinete de discos + catálogo por correio | 2 páginas de 6, cupom até 3, prévia 12 s |
| E05 | Ferramentas da Ada | prateleira, ficha com demo animada (loop 5,2 s), em uso/guardada, lições da bancada |
| E06 | Estante de pranchas | fitas vermelha/verde, ficha com arte, levar/desfazer, teclado |
| E07 | Caderno da oficina | Hoje (próximo passo, pedir vidro), Encomendas (trilha de 8 passos, vão em SVG, colinha, recibo), Cartas lidas, Ofício (livro-caixa, títulos, recortes) |
| E08 | Cartão de ferramenta nova | 11 cartões com demo animada em canvas |
| E09 | Pasta da galeria (T07) | 20 cortes, tamanhos, preço, vidro necessário, pedir o que falta |
| E10 | HUD | lata (contador animado), título, pílula da data, prego "a caminho" (≤3), próximo objetivo pulsante, cartão `#gwNext` |
| E11 | Pausa e Opções | pausa da casa e da bancada; abas Jogabilidade, Mesa, Acessibilidade, Imagem, Áudio, Controles, Idioma |
| E12 | Calendário / virar o dia | confirmação, "No correio / No pátio", bloqueios (cartas não lidas, charrete carregada) |
| E13 | Takeovers | Gazeta de Merrowby (manchete por título, tesoura, recorte voa ao caderno); cena final das seis janelas (tempos exatos) |

### F. Personagens e falas

| ID | Feature | Detalhes |
|---|---|---|
| F01 | Retratos e corpo inteiro SVG | Lucy, Ellery (+Davy), Irene, Sr. Tobin, Sr. Pell, Sr. Hale; 4 expressões; piscar (120 ms, 25% duplo); respirar 3,6 s; tingido pela cor do vitral |
| F02 | Figura no cenário 3D | figura de papel projetada (pé no chão, altura em metros), entrada rotateX 0,34 s, tom por hora, balão preso |
| F03 | Falas | balão com digitação por personagem (velocidades próprias), aspas curvas, rich text |

### G. Áudio

| ID | Feature | Detalhes |
|---|---|---|
| G01 | Foley sintetizado | ~30 tipos (lacre, papel, barbante, palha, martelo, carimbo, moeda, sino, vidro, lençol, portão…) |
| G02 | Eventos A01–A36 | catálogo `sons` + runtime |
| G03 | Sons contínuos | `somK` (fita, rangido, pano, lápis, massa, raspa), `somPasta` |
| G04 | Som do vidro | altura pelo tamanho da peça, timbre por tipo, **quantizado ao tom da música**, pan por x |
| G05 | Música procedural | 10 temas (tom, bpm, acordes, timbres, camadas); gramofone toca o tema do disco; corda desacelera até +14% |
| G06 | Ambiente | oficina por clima; mar no mapa; gaivota, sino, trem |
| G07 | Mix | buses geral/música/efeitos/ambiente; ducking; mudo fora de foco; mono; legendas de som |

### H. Acessibilidade e opções (~60)

Tamanho do texto 100–200%, letra de forma (DM Sans), espaço amplo, fundo opaco, daltonismo protan/deutan/tritan (matrizes do arquivo), alto contraste, símbolos de cor, cursor grande/enorme, tempo dos gestos (normal/folgado/sem pressa), alternar em vez de segurar, gestos por clique, movimento reduzido, baixo consumo, brilho 80–120, tela cheia, legendas, volumes, inverter roda, gamepad, vibração, idioma.

---

## 2. Arquitetura proposta

```
Assets/_Glasswright/
  Core/            Glasswright.Core.asmdef  (C# puro, sem UnityEngine)
    Estado/        EstadoJogo (unifica `de` + `f.s`), Save, Migração
    Regras/        Calendario, Agenda, Encomendas, Vidro, GlassCo, Galeria, Pranchas,
                   Pagamento, Titulos, Ferramentas, Discos, LivroCaixa, ProximoPasso, Saida/Reparo
    Bancada/       Cortes (geradores determinísticos), Encaixe, Solda, regras de mesa
    Util/          JsMath (Math.round do JS, toFixed), Lcg, OrderedMap
  Runtime/
    Framework/     Tween (com dono e flush), Juice, Input (camadas), Leitura (GWLE),
                   Picking/Foco/Outline, Gestos, Cursor, Câmera
    Casa/          Cômodos, Estações/Hotspots, Telas 3D (correio, mapa, medição, instalação…)
    Bancada/       Mesa 2D, peças, ferramentas, solda, polimento, render de vidro
    UI/            UI Toolkit: papel, HUD, telas E01–E13, pausa/opções
    Personagens/   retratos e figuras (Vector Graphics), balões
    Audio/         Synth (DSP em C#), foley, música procedural, mixer
    Texturas/      "Canvas2D" em C# (Painter2D → RenderTexture) para cartas, mapa, calendário
  Data/            JSON extraído do HTML → ScriptableObjects (importadores de editor)
  Localization/    Unity Localization (tabelas geradas a partir de GW_TX/textos.json)
  Tests/           EditMode (golden), PlayMode (fluxo dos dias 1–10)
Tools/extract/     scripts Node que extraem dados e valores dourados do HTML
```

Decisões técnicas recomendadas:

- **Estado único.** O iframe some; `de` e `f.s` viram um `EstadoJogo` só. As regras moram no Core, que é testável sem Unity.
- **Dados tirados do jogo rodando, não do design.** Um script Node/Playwright abre o HTML e exporta `M2`, `Z2`, `f2`, os desenhos v10.2, os cortes pré-calculados e as tabelas de texto. Depois chama as funções reais (`f.pagamento`, `galValor`, geradores de corte) para gerar valores dourados.
- **Bancada em 2D dentro da Unity.** Usar câmera ortográfica e espaço lógico de 1920×1080. Peças são malhas trianguladas dos polígonos. O vidro usa shader por tipo; o chumbo, malha de linha com nós. Sujeira e giz são máscaras em RenderTexture, com a cobertura lida por compute/AsyncGPUReadback.
- **Casa 3D com Kenney.** Os cômodos viram prefabs montados com os kits Kenney (importados como FBX/GLB para `Art/Kenney/`). Uma **tabela de correspondência** liga cada estação/objeto do three.js ao modelo Kenney (ou a um procedural, se não houver equivalente), com a posição, escala e caixa de clique do HTML. Câmeras, luzes por hora e tempos vêm dos números do three.js. Cookie do vitral em RenderTexture; outline por Renderer Feature do URP; lambri em Shader Graph (se combinar com o Kenney).
- **Save com Platform Toolkit.** O Core serializa `EstadoJogo` (JSON versionado, sem UnityEngine); a camada de runtime grava e lê pelo sistema de saves do Platform Toolkit, o que dá o mesmo código para PC e futuras plataformas.
- **Texturas de canvas** (cartas, mapa, calendário, etiquetas, caderno) com uma pequena API estilo Canvas2D sobre `Painter2D` + TMP, renderizada em RenderTexture. O mapa mantém o LCG `9301/49297/233280`.
- **UI em UI Toolkit**, no palco lógico de 1600×900 escalado. Os SVGs (estante, vãos) viram `VectorImage`/Painter2D.
- **Personagens:** pacote `com.unity.vectorgraphics` importa os SVGs gerados (exportados do HTML); expressões são camadas ligadas e desligadas; piscar e respirar por script.
- **Áudio:** receitas do HTML renderizadas em wav no editor; Feel em runtime para tocar e mixar; player próprio de camadas com `PlayScheduled` (CONVENCOES §7).
- **Juice:** Feel (`MMF_Player`) para todo feedback; DOTween só em componentes configuráveis; Animator/AnimationClip para sequências autorais (CONVENCOES §6).
- **Plataformas:** PC Windows (Steam), Mobile e Web — todo gesto tem versão por toque.
- Assemblies, pastas, TDD, Git e definição de pronto: ver [CONVENCOES.md](CONVENCOES.md).
- **Localização:** Unity Localization, com chave = hash do `GW_TX`; formato com Smart Strings.
- **Input:** Input System, com camadas de consumo replicando o `GWINPUT`.

---

## 3. Fases do porte

Cada fase termina num **checkpoint jogável/verificável**. A ordem segue as dependências: dados e regras antes, depois o framework, a bancada (o núcleo do jogo), a casa, e por fim a camada de polimento.

### Fase 0 · Projeto e extração (fundação)
1. Criar o **repositório git novo** (sem LFS por enquanto, binários marcados no `.gitattributes`; `.gitignore` da Unity; `Ref/` fora do repo) e o projeto Unity 6.6 URP (Input System, Localization, Vector Graphics, TMP, Test Framework, **Platform Toolkit**).
2. Importar os 4 kits Kenney e escrever a tabela de correspondência estação → modelo.
3. Escrever `Tools/extract`: exportar do HTML montado M2, Z2, f2, desenhos v10.2, cortes curtos, textos (GW_TX, textos.json, Ftue.S, GWL8TX), receitas de som/música, SVGs dos personagens, fontes (Caveat, Cormorant Garamond, DM Sans) e os 14 webp.
4. Gerar valores dourados chamando as funções reais.
5. Capturar uma **galeria de referência**: prints do HTML em cada tela e passo, PT/EN/ES, 1920×1080.

**Checkpoint:** projeto abre limpo; todos os dados em `Data/` com importadores; golden JSON versionados.

### Fase 1 · Core lógico (B01–B18, A11, A12)
- Estado unificado, save e migração; calendário e agenda; ciclo da encomenda; vidro; Glass Co.; galeria; pranchas; pagamento; títulos; ferramentas; discos; livro-caixa; `proximoPasso`/`saida`/reparo.
- Reconstruir **a semântica final** dos monkey-patches (ver R1). Não portar versão por versão.
- Simulador headless: um "jogador roteirizado" que percorre os dias 1–10 só pelas regras.

**Checkpoint:** testes golden verdes; a simulação chega ao dia 10 com **595 xelins**, como o `auto3.js`.

### Fase 2 · Framework de runtime (A01–A10, A13)
- Tween com dono e flush, Juice, partículas, câmera com tweens, picking com tolerância em tela, foco direcional, outline URP, gestos contínuos, camadas de input, leitura de texto (GWLE), cursor, movimento reduzido, localização ligada, áudio base (buses).
- Uma cena de teste com hotspots e legendas.

**Checkpoint:** cena de teste navegável por mouse, teclado e gamepad, nas 3 línguas.

### Fase 3 · Bancada (D01–D13)
1. Geração de cortes em C# (clássico, radial, chumbo, estrutura) com testes contra os IDs e polígonos exportados. Os cortes "curtos" vêm direto dos dados.
2. Render do vidro e do chumbo; câmera da mesa (zoom 0,6–2,5, limites).
3. Mesa de corte → limpar → montar (encaixe, blocos, figuras, radial/estrutura) → momento de janela → soldar → polir.
4. Ferramentas e Estojo; mesas e presets; tutorial e cartões; minimapa, desfazer, seleção; modo livre/galeria; desempenho com 432+ peças.

**Checkpoint:** montar o vitral da Lucy (E01) do início ao fim; depois todos os 7 desenhos em todos os cortes; mesa gigante a 60 fps.

### Fase 4 · Casa 3D (C01–C18)
1. Prefabs dos 3 cômodos e dos cômodos dos clientes com Kenney (layout e escala do HTML), lambri, luzes por hora, cookie do vitral, feixe e poeira; navegação entre cômodos com crossfade.
2. Estações/hotspots com verbos e regras de visibilidade; lençóis; gato; lata; calendário; placa.
3. Telas: correio (com texturas de carta), mapa (+ mapa vivo), visita, medição, instalação (massa, pano, revelação), cômodo do cliente gerado, caixote (martelo e carimbo), descarga, gramofone, memórias, caderno 3D, charrete/égua/muro.
4. Integração com a bancada (abrir/fechar com a câmera descendo à mesa).

**Checkpoint:** **dia 1 inteiro jogável** (carta da Ada → E01 → entrega); depois os dias 1–10 com UI provisória.

### Fase 5 · Telas de papel, HUD e meta (E01–E13)
- Palco de papel, Glass Co., registro da estante, discos, ferramentas, estante de pranchas, caderno (4 abas), cartões de ferramenta, pasta da galeria, HUD, pausa/opções, calendário, confirmações, Gazeta, cena final.

**Checkpoint:** jogo completo 1–10 sem UI provisória, em PT.

### Fase 6 · Personagens e falas (F01–F03)
- Importar SVGs, montar expressões, piscar e respirar, tingimento; figuras no 3D com tom por hora; balões com digitação e velocidades por personagem.

**Checkpoint:** todas as cenas de visita, porta, pátio e Glass Co. com personagens iguais ao HTML.

### Fase 7 · Áudio (G01–G07)
- Renderizador de receitas (editor) → wavs de foley, eventos A01–A36, sons contínuos, notas do vidro por tom e stems/stingers/acordes dos 10 temas; MMSoundManager com as faixas do HTML; player de música adaptativa; ambiente; ducking; legendas de som.

**Checkpoint:** comparação A/B por ouvido de cada evento e de cada música contra o HTML.

### Fase 8 · Acessibilidade e opções (H)
- Todas as ~60 opções: texto, fonte, daltonismo (pós-processo com as mesmas matrizes), cursor, tempos de gesto, alternar, baixo consumo, brilho, controles.

**Checkpoint:** cada opção verificada contra o HTML.

### Fase 9 · Paridade e QA
- Teste PlayMode automatizado dos dias 1–10 em PT/EN/ES (595 xelins no fim).
- Comparação de prints com a galeria de referência da Fase 0; lista de afinação (luz, vidro, fonte, câmera, tempo de animação).
- Checklist de IDs deste documento: cada feature marcada como "igual", "afinada" ou "diferente (aprovada)".

---

## 4. Riscos

| # | Risco | Mitigação |
|---|---|---|
| R1 | Regras espalhadas em patches empilhados (`accept`, `newDay`, `virarDia`, `proximoPasso` são embrulhados 2–4×); vários valores do catálogo são sobrescritos em runtime | Usar o **HTML montado** como verdade e chamar as funções reais para gerar golden; nunca confiar só no `f2` |
| R2 | Arredondamento JS × C# (`Math.round` 2,5 → 3), ordem de chaves, `-0`, defaults escondidos (`+pecas \|\| 48`) | `Unity.Mathematics` em `double` com `math.floor(x + 0.5)` (CONVENCOES §5), listas ordenadas, testes golden |
| R3 | Áudio e música 100% procedurais | Bake das receitas no editor + Feel; comparar evento a evento com o HTML; desvios (corda muda o tom, variações congeladas) em `Docs/desvios.md` |
| R10 | Kenney muda o visual e pode não ter equivalentes (gramofone, charrete, égua, lata, caixote, estante de vidro) | Tabela de correspondência na Fase 0; o que faltar fica procedural ou vira modelo próprio |
| R11 | Platform Toolkit: disponibilidade e API na 6.6 | Verificar o pacote no primeiro dia da Fase 0; o Core não depende dele (adaptador fino) |
| R4 | Muitas texturas desenhadas em Canvas2D com texto | Mini-API Canvas2D em Painter2D + TMP → RT; comparar com prints |
| R5 | **Persistência**: `de.prs`, `de.desp`, `de.vidHale`, `de.recibos` etc. não estão em `NV.KEYS` no HTML | Decidido: corrigir; o save do porte guarda todo o estado (teste: salvar/recarregar em cada passo do dia) |
| R6 | Desempenho da bancada (432–1000 peças com sombra, brilho e bloom) | Atlas/instancing, render das peças em lote, perfil cedo na Fase 3 |
| R7 | Input fino (tolerâncias em px, janelas de ritmo em ms) | Testes de input; medir tempos em `Time.realtimeSinceStartupAsDouble` |
| R8 | Escopo grande de acessibilidade | Fase própria; opções desde o início no modelo de estado |
| R9 | Divergência 170 × 180 na 1ª Janela clássica da galeria | Seguir o código até o Raphael decidir |

---

## 5. Decisões tomadas (01/12/2026)

1. **Arte 3D: pacotes Kenney.** Os cômodos (loja, oficina, pátio, cômodos dos clientes) usam `kenney_building-kit`, `kenney_modular-buildings` e `kenney_furniture-kit`. O `kenney_city-kit-roads` é opcional, para objetos de rua no pátio. A paridade 3D passa a ser **de layout, escala, câmera, luz e interação**, não de geometria: cada estação fica na mesma posição e tamanho que no three.js, com o mesmo enquadramento de câmera. Continuam procedurais, porque são mecânica: janela com a silhueta real, massa, pano, lençóis, cookie do vitral, feixe e poeira, painéis, caixote/palha/pregos e o que o Kenney não tiver.
2. **Áudio híbrido: bake + Feel** (revisto após a análise do Feel, que não gera som). As receitas do HTML são renderizadas em wav por uma ferramenta de editor; o Feel (`MMSoundManager`) toca e mistura; um player próprio sincroniza as camadas da música adaptativa. Notas do vidro pré-geradas por tom.
3. **Código morto removido.** Não entram: caco azul (I-11), cavalete V23 (variantes A/B/C), descarga manual, loja 3D A/B/C da v7, lista de desejos, pedidos da cidade (`PEDOFF`), painel GWVAR e notas de dev.
4. **Persistência corrigida, via Unity Platform Toolkit.** Todo o estado (incluindo `prs`, `desp`, `vidHale`, `recibos`, `wish`… que o HTML não salva) entra no save. Um save único, versionado, com migração. Sem importador do save do HTML.
5. **Repositório novo**, separado do bundle. O HTML e o bundle ficam como referência fora do repo (ou só o `.html` em `Ref/`).

Questão ainda aberta: a divergência 170 × 180 na 1ª Janela clássica da galeria (R9), com o Raphael.
