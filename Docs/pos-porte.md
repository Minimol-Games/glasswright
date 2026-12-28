# Glasswright · Lacunas do HTML para depois do porte

O porte reproduz o HTML v10.3 (`../Ref/26-nova-demo-v10.3.html`), inclusive o que falta nele. Este arquivo junta as features que **o próprio HTML não tem** e que o jogo deve ganhar **depois** do porte. Exemplo: o HTML não tem como separar um bloco de peças pelo gamepad.

Durante o porte, nada daqui é implementado: a regra continua sendo o HTML ([CONVENCOES §1](CONVENCOES.md#1-princípios)). O que diverge do HTML de propósito durante o porte vai para [desvios.md](desvios.md). Aqui fica o que entra depois, como melhoria.

## Como usar

- **Quem acrescenta:** quem achar a lacuna ao portar uma feature, pessoa ou agente, no mesmo PR. Uma linha por lacuna, com o ID da feature do [plano](PORTE-UNITY-PLANO.md#1-inventário-de-features) e onde ela aparece no HTML.
- **O que entra:** só o que o HTML não faz e o jogo deveria fazer, como acesso pelo gamepad, acessibilidade, atalho que falta, informação que o jogador não tem, ou erro de design. Bug de paridade do porte não entra aqui: ele é um `fix`.
- **Depois do porte:** cada linha vira uma tarefa (card ou issue), e a coluna **Situação** passa a apontar para ela.

## Controles e gamepad

O gamepad da bancada no HTML (`pointerdown` sintético no cursor) cobre: A pega e solta, X faz o clique duplo (virar), LB/RB giram, Y abre as bandejas, L3 ajusta, R3 mostra contra a luz, LT pinta a seleção, LT/RT e o analógico direito dão zoom, e B/Start fazem o Esc. O resto só existe no teclado e no mouse.

| ID | Lacuna | Onde, no HTML | Proposta | Situação |
|---|---|---|---|---|
| D04, A08 | Não dá para separar um bloco de peças pelo gamepad: desfazer o bloco é só Shift + clique duplo | `dblclick` com `shiftKey` → `ftq_desfazerBloco`; o X do gamepad manda `dblclick` sem modificador | Um botão (ou X segurado) que desfaz o bloco sob o cursor, com a dica na barra de botões | Aberta |
| D11, A08 | Desfazer não tem botão no gamepad: é só a tecla Z (remapeável) | atalho `desfazer: ["KeyZ"]`; nenhum botão do mapa do gamepad chega a ele | Um botão livre do gamepad para desfazer na bancada, com a dica na barra | Aberta |
| D08, A08 | No gamepad, pôr e tirar uma peça da seleção é só pintar com LT; o Shift/Ctrl + clique (alternar), o retângulo e o laço não têm equivalente | `pointerdown` com `shiftKey`/`ctrlKey` → `ftq_alternarSelecao`; LT → `pintarSelecao` | Alternar a peça sob o cursor com um botão + A, e um modo de retângulo pelo analógico | Aberta |
| D10, A01 | O bilhete do Pano macio (`ada.panoMacio`) só tem texto em PT; em EN e ES o jogo mostra o português | `Object.assign(Ftue.S.pt, {"ada.panoMacio": …})`, sem o EN e o ES; o `ftx_t` cai no PT | Traduzir o bilhete para EN e ES | Aberta |
| E08, A01 | No "Como se usa" do cartão do espalhar e juntar, o " e " entre as teclas não é traduzido ("Key E e J" em EN) | `GWt("211941e9","Tecla ") + KEY(c.tecla) + (c.tecla2 ? " e " + KEY(c.tecla2) : "")` | Traduzir o " e " ("and", "y") | Aberta |
| E05, E08 | Na demonstração do Pano macio, o quadrado tracejado que mostra o alcance do pano comum nunca aparece: é desenhado inteiro debaixo do pano novo. O porte não o desenha | `DEMOS.pano`: o tracejado sai antes do pano opaco, que é maior | Desenhar o alcance do pano comum por cima, para a comparação ser vista | Aberta |
| E08, A01 | O cartão "Sugerir montes" em EN e ES termina com as cores em português ("rubis · âmbares · verdes · azuis · claros") | `I.L01.demo` sem tradução no `textos.json` de EN e ES | Traduzir a lista de cores | Aberta |
| D08, A08 | "Mover a mesa" com Espaço + mouse na peça contra a luz não tem versão no gamepad | `keydown` Espaço durante o contra a luz | Analógico direito arrasta a mesa enquanto R3 está ativo | Aberta |

## Pendências do próprio HTML

As notas da entrega v10.3 (`../Ref/26-nova-demo-v10.3-notas.md`, "Ficou para a próxima") deixaram estes itens da proposta P2 e da oficina sem fazer. Os números são os da proposta `v10.3-proposta.md` do repositório do HTML; o detalhe de cada um está lá.

| ID | Lacuna | Onde | Proposta | Situação |
|---|---|---|---|---|
| A04, E11 | Esc duplicado (P2 #4) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| C11 | Pilha de cartas (P2 #6) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| C08 | Fala da visita (P2 #10) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| C09 | Medição num gesto, transição e lupa (P2 #11–13) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| D08 | Borda desde a primeira peça (P2 #16) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| C10, C15 | Pano e martelo (P2 #20–21) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| D13 | Moldura fraca sob as peças (P2 #23) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| D04 | Peça errada volta (P2 #25) | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| — | P2 #30, #32 e #33 | Notas v10.3 | Ver a proposta v10.3 | Aberta |
| C02 | Caixote de retalhos e varas de chumbo novas na oficina | Notas v10.3 | Objetos novos na oficina | Aberta |
| D02, A08 | "A casa corta" na mesa de corte não tem tecla nem botão do gamepad: só o clique | `gw10_mesaCorte`: `tec` lê 1, 2, 3, setas e Enter; "A casa corta" só em `bts` (mouse) | Um botão do gamepad (Y ou X) para "A casa corta" | Aberta |
| C10, A08 | "Pular" na instalação (jeito Aconchego) não tem botão do gamepad: só a tecla S | `instal.key`: lê só "s" e "S" | Um botão do gamepad (X) para "Pular" | Aberta |
| C03 | A charrete sai pelo portão nas encomendas por carta, mas não nas entregas locais | Notas v10.3 | Mesma saída nas entregas locais | Aberta |
| E07, C11 | O postal da Ada diz que foi guardado em "Cartas lidas", mas a aba não o mostra | `correio`: `de.bil.push("postal")`; `SCR.cad` `cartas()` só lê `carta` e `ada.*` | Listar o postal, com a frente e o verso | Aberta |
| C15 | Os gestos do caixote (guardar os painéis, palha, tampa, os 4 pregos no compasso e o carimbo FRÁGIL onde o cursor estiver) existem no código, mas a casa embala tudo sozinha 0,9 s depois de a tela abrir | `NV.auto("cx")`, sempre verdadeiro desde a v10 C2 | Devolver os gestos, ligados a uma opção do Ofício como as outras etapas (anel de 600 ms, janela de 150 ms que vira 210 ms depois de dois erros) | Aberta |
| C12 | A fumaça da padaria e da oficina sai do meio da fachada, e o sino da capela fica sobre a porta e quase some: as posições são de antes de as casas serem desenhadas maiores | `GWmv`: `fumo(E01 −42, +2)`, `fumo(casa −42, −4)`, `BELL`; casas em `GWcasa`, escala 1,32 | Levar a fumaça às chaminés e o sino ao campanário | Aberta |
| C12, A08 | Só o mouse mexe com as gaivotas e o sino do mapa | `GWmv.brincar`, no `pointerdown` | Um botão do gamepad ou o foco por setas | Aberta |
| D11 | A conquista "A oficina é sua" pede três lugares da oficina decorados, mas a v10.3 não vende decoração | `Y0` `oficina`: `f.slot("tapete")`, `planta`, `luminaria`, `gato`, `parede` | Decidir se a decoração volta; sem ela, trocar ou tirar a conquista | Aberta |
| B09, B10 | Clicar na mesa com uma encomenda em produção devolve a prancha à pasta, e o vidro que ela já gastou não volta, apesar de a legenda dizer que nada se perdeu | `NV.galStation` com `NV.galCede` → `NV.galDevolver`: só `de.gal = null` | Mandar a prancha para a estante, ou devolver o vidro como no "Desfazer" | Aberta |

## Histórico

- 26/12/2026 · o vidro perdido ao devolver a prancha da mesa (B09), achado ao portar a mesa da galeria.
- 26/12/2026 · gestos do caixote (C15), por decisão do time, e a conquista da decoração (D11), achada ao portar as outras.
- 04/12/2026 · versão inicial: lacunas de gamepad achadas no porte do D04 e pendências das notas da v10.3.
