# Glasswright · Checklist de paridade com o HTML v10.3

O estado de cada ID do [plano](PORTE-UNITY-PLANO.md#1-inventário-de-features), pedido pela Fase 8. O detalhe de cada diferença está em [desvios.md](desvios.md); o que o próprio HTML não tem está em [pos-porte.md](pos-porte.md).

| Estado | Quer dizer |
|---|---|
| **Igual** | Regra, números e textos batem com o HTML, com teste. Nenhuma diferença conhecida que o jogador note |
| **Afinada** | Faz o mesmo que no HTML, com diferença de apresentação (corte no lugar de tween, luz, fonte, papel sem textura) registrada em `desvios.md` |
| **Diferente** | O comportamento muda de propósito, por uma decisão citada na linha |
| **Falta** | Uma parte que o HTML tem ainda não está no jogo; a linha diz qual |
| **Fora** | Sem fase no porte, por decisão |

O estado vem do código, dos testes e dos desvios. A comparação lado a lado com as imagens da galeria de referência (`Ref/galeria`) **está em curso** (já feita no mapa, na loja, na oficina, no pátio, nas casas dos clientes, na instalação, no correio, no cartão do dia, na mesa de corte, nas faixas de aviso e na legenda), e não houve partida com gamepad físico nem no Steam Deck: "igual" e "afinada" não garantem isso.

## A · Fundação

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| A01 | Idioma | Afinada | A troca vale na hora ou ao recarregar a casa; os textos que o HTML só tem em português ganharam tradução, que pede revisão nativa |
| A02 | Tweens e timers | Fora | Decisão 6 |
| A03 | Juice | Fora | Decisão 6 |
| A04 | Dono do clique | Igual | |
| A05 | Avanço de leitura | Igual | |
| A06 | Picking e foco | Igual | |
| A07 | Gestos contínuos | Afinada | Sem os sons contínuos (decisão 6) |
| A08 | Input | Diferente | Os nomes dos botões seguem o controle (Xbox, PlayStation, Nintendo) no jogo todo; no HTML, só na bancada. As frases das Opções citam os do Xbox, como lá |
| A09 | Cursor | Igual | O do sistema, com as opções grande e enorme. A mão da Ada nunca aparece na v10.3 |
| A10 | Movimento reduzido | Afinada | A preferência do sistema operacional não é lida |
| A11 | Save | Diferente | Save completo pelo Platform Toolkit (decisão 4). Os 3 espaços existem; falta o menu inicial que os escolhe; quando o save falha, só o console avisa |
| A12 | Auto-reparo | Afinada | O vigia de 3 s e a saída de quem fica sem vidro e sem xelins estão na casa; o Sr. Tobin só aparece na loja e no pátio, nos outros lugares a fala dele vem na legenda |
| A13 | Trava de cena | Igual | |

## B · Campanha e economia

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| B01 | Calendário | Igual | |
| B02 | Agenda de 10 batidas | Igual | Jogada na cena nas 3 línguas (`CampaignTests`) |
| B03 | Ciclo da encomenda | Igual | |
| B04 | Encomendas | Igual | |
| B05 | Pagamento | Igual | 595 xelins no dia 10 |
| B06 | Vidro como recurso | Afinada | A encomenda aceita sem vidro gasta o dela na descarga ou ao trocar de cômodo |
| B07 | Glass Co. | Igual | |
| B08 | Carta guardada | Igual | |
| B09 | Galeria de Bath | Afinada | Embalar é na hora, sem a barra de 2 s |
| B10 | Estante de pranchas | Igual | |
| B11 | Encomenda × galeria | Igual | |
| B12 | Ferramentas | Igual | |
| B13 | Discos | Igual | |
| B14 | Títulos | Igual | |
| B15 | Livro-caixa | Diferente | Guarda o motivo e não o texto, para acompanhar a língua |
| B16 | "A casa faz" | Igual | |
| B17 | Ócio | Igual | |
| B18 | Fim da demo | Afinada | Sem a lista de desejos e a pesquisa na tela final, por decisão do time; o "Menu principal" espera o menu |

## C · A casa

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| C01 | Loja | Afinada | O canto da oficina visto pela porta, o gramofone com a corneta, a lamparina a óleo, o mural de memórias, o gato, a porta da rua com a bandeira, a cadeira, a mesa do gramofone, o banco, a arandela, o estudo emoldurado, o janelão, o piso, as vigas, os rodapés, os lambris, as placas, o calendário, o quadro de encomendas, a foto de 1889 e o desenho da encomenda estão prontos. Modelos Kenney no resto (decisão 1). Os presentes dos clientes não entram: a lista deles (`de.gifts`) nunca é preenchida na v10.3. O momento em que a loja da Glass Co. abre (`lojaMomento`) nunca acontece na v10.3 |
| C02 | Oficina | Afinada | As peças do cenário, a mesa com o cartão e o carrinho, a pasta da galeria, as pranchas, o fogão com a brasa que respira e o vapor da chaleira, e o pátio visto pela porta estão prontos. Kenney nos móveis (o fogão, as portas e os bancos esperam uma decisão) |
| C03 | Pátio | Diferente | Casas da rua do Kenney (decisão 1); a charrete chega e sai por corte |
| C04 | Hora do dia | Afinada | Troca por corte. A claridade vem da conta do HTML, com o mesmo tom final e a vinheta |
| C05 | Luz do vitral | Afinada | Só a opacidade dos feixes foi afinada a olho |
| C06 | Lençóis | Afinada | O lençol some por corte |
| C07 | Cômodo do cliente | Afinada | |
| C08 | Visita | Afinada | |
| C09 | Medição | Afinada | |
| C10 | Instalação | Afinada | O gesto de puxar o pano não entra: na v10.3 ele cai sozinho |
| C11 | Correspondência | Afinada | |
| C12 | Mapa | Afinada | A Ada troca de lugar por corte, sem a rota a tinta pelas ruas |
| C13 | Mesa de montagem | Afinada | A bancada abre por corte; o cartão 1:1 segue o vitral em curso |
| C14 | Descarga do vidro | Afinada | Sem os maços correndo |
| C15 | Caixote | Diferente | A casa embala tudo; os gestos ficam para depois do porte, por decisão do time |
| C16 | Caderno 3D e memórias | Diferente | Só o caderno de papel, que na v10.3 sempre cobre o 3D |
| C17 | Gramofone | Afinada | Sem música (decisão 6) |
| C18 | Carteiro e chegadas | Afinada | Sem os toques na porta |

## D · Bancada

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| D01 | Abertura da mesa | Afinada | |
| D02 | Mesa de corte | Afinada | |
| D03 | Limpar | Afinada | |
| D04 | Montar | Afinada | |
| D05 | Momento de janela | Afinada | A câmera enquadra por corte |
| D06 | Soldar | Afinada | |
| D07 | Polir | Afinada | |
| D08 | Ferramentas | Afinada | |
| D09 | Mesas e presets | Igual | |
| D10 | Tutorial | Afinada | |
| D11 | Extras | Afinada | A conquista da decoração não é alcançável, como no HTML |
| D12 | Geração de cortes | Igual | Sem o que é código morto na demo |
| D13 | Render do vidro | Afinada | Pintado pela GPU; cerca de 1 nível por canal de diferença média na arte |

## E · Telas de papel e HUD

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| E01 | Palco de papel | Igual | |
| E02 | Glass Co. | Afinada | |
| E03 | Registro da estante | Afinada | |
| E04 | Discos e catálogo | Afinada | A prévia de 12 s não toca (decisão 6) |
| E05 | Ferramentas da Ada | Afinada | As sombras da demonstração são aproximadas |
| E06 | Estante de pranchas | Afinada | |
| E07 | Caderno da oficina | Afinada | |
| E08 | Cartão de ferramenta | Afinada | As sombras da demonstração são aproximadas; o papel entra por corte |
| E09 | Pasta da galeria | Afinada | |
| E10 | HUD | Afinada | |
| E11 | Pausa e opções | Diferente | Sem a aba Testes e as opções que não mudam nada na v10.3; a aba Áudio espera o áudio; o registro de jogo não entra, por decisão do time |
| E12 | Virar o dia | Afinada | |
| E13 | Gazeta e cena final | Afinada | Sem a tesoura e o recorte voando |

## F, G e H

| ID | Feature | Estado | O que falta ou muda |
|---|---|---|---|
| F01 | Personagens SVG | Afinada | |
| F02 | Figura no cenário | Afinada | Entra e sai por corte |
| F03 | Falas | Afinada | |
| G01–G07 | Áudio | Fora | Decisão 6 |
| H | Acessibilidade e opções | Falta | Legendas de som (esperam o áudio) e vibração (Juice); as demais estão no jogo |

## O que falta, por ordem

1. Comparar cada tela com a galeria de referência e jogar com gamepad físico e no Steam Deck.
