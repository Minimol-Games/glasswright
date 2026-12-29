# Glasswright · Correspondência HTML → Kenney

Liga cada estação e peça de cenário da casa 3D do HTML a um modelo Kenney (ou a um objeto procedural, quando não há equivalente), para a Fase 4 (C01–C04). Decisão 1 do plano: a paridade é de **layout, escala, câmera, luz e interação**, não de geometria (CONVENCOES §14).

- **Fonte dos números:** `Assets/_Glasswright/Data/Html/scene/<cômodo>.json`, gerado por `Tools/extract/extract-scene.mjs` (câmera, ambientes por hora, estações com caixa de mundo, luzes e todas as malhas). Unidades em metros, eixo Y para cima, como no three.js; tamanhos abaixo em L×A×P (x×y×z).
- **Kenney:** `Assets/Prototype_Assets/Kenney_<Kit>/Models/*.fbx`; tamanhos medidos no Editor (bounds do modelo importado).
- **Regra de encaixe:** o modelo é posicionado e escalado para ocupar a caixa da estação do HTML. Escala não uniforme até ~1,5× por eixo é aceitável; acima disso, preferir outro modelo, compor vários, ou procedural. A **caixa de clique** é sempre a do HTML (o `proxy`), nunca a do modelo.
- **Procedural** = recriar o objeto do HTML (primitivas e números do JSON), com material URP nosso. Obrigatório para o que é mecânica (decisão 1): janela com a silhueta do vitral, massa, pano, lençóis, cookie e feixe de luz, painéis, caixote/palha/pregos.
- Kits disponíveis: Furniture (140), Building (79), Modular Buildings (108), Prototype (145), City Kit Roads (95). O Furniture é contemporâneo; peças anacrônicas para 1907 (TV, micro-ondas, computador) não entram.

Status: **montado na Fase 4** (cena `Scenes/House`, prefabs em `Prefabs/House/` e `Prefabs/Props/`). Cada `Station_*` é uma variante do `Hotspot` no centro da caixa de clique do HTML; cada modelo usado é um `Prop_*` (variante do fbx) e as cores da casca são variantes com material próprio (`Prop_Wall_Plaster`, `Prop_Wall_Facade`…); os pisos e os muros de tijolo são primitivas com as texturas do HTML. As linhas marcadas *(montado)* registram o que ficou na cena; o que ficou procedural usa por enquanto as primitivas do three.js (ver `Docs/desvios.md`).

---

## Casca dos cômodos (paredes, piso, portas, janelas)

| Elemento | Kenney | Observação |
|---|---|---|
| Parede lisa | Building `wall` (0,1×2,4×2) | *(montado)* Uma célula de ~2 m por trecho, esticada até o pé-direito do HTML (loja 4,6 m, oficina 5,6 m; no pátio, duas fileiras de 3 m). Vãos de porta e janela são células a menos. Lambri até 1,0 m é shader (CONVENCOES/plano C05), não modelo |
| Parede com porta em arco | Building `wall-doorway-round` / `wall-doorway-wide-round` | Portas entre cômodos (frente↔oficina, oficina↔pátio) |
| Janelão em arco da loja / janela da oficina | Building `wall-window-wide-round` como casca | *(montado)* Célula de 4 m nas duas (loja x −2,55…1,45; oficina x −2,8…1,0). **O vão e o vitral são procedurais** (silhueta real, cookie de luz) |
| Piso | Building `floor` (2×0,1×2) | *(montado)* Grade de ~2 m (no pátio ~4,4 m; a rua, 5 m), também no teto; material nosso por cor do HTML |
| Lambri decorativo | Furniture `paneling` (1×1,19×0,06) | Opcional, se o shader não bastar |
| Fachada do pátio (oficina vista de fora) | Modular `building-door-window`, `building-window`, `building-corner`, `roof-slanted` | Módulos de 1×0,625×1: escalar ×~3,3 |
| Muro do pátio | Building `wall-low` / `border-high` | |

---

## Loja da frente (V02 · `frente`)

Câmera `(0,55; 3,1; 6,9)`, fov 50. 15 estações, 7 luzes (spot com cookie, hemisférica, direcional, 4 pontuais), 172 malhas de cenário sem estação.

| Estação | Nome no HTML | Caixa no HTML (L×A×P @ centro) | Kenney | Observação |
|---|---|---|---|---|
| `ofi` | Porta da Oficina | 1,42×3,03×2,04 @ (-3,58; 1,52; -3,00) | Furniture `doorwayOpen` | *(montado)* O vão é uma célula a menos na parede da casca |
| `vit` | Gramofone | 1,72×1,86×1,83 @ (-3,83; 1,80; -0,05) | (procedural) | *(montado)* Todo em primitivas do HTML, na loja e na tela de perto (`Screen_Gramophone`, C17), que tem o gabinete de carvalho próprio com as 12 divisórias; o `sideTableDrawers` não é usado |
| `porta` | Porta da rua · Mapa | 1,46×3,10×0,20 @ (2,60; 1,55; -4,30) | procedural | *(montado)* Primitivas do HTML: o `doorwayFront` não tem a bandeira de vidro |
| `quadro` | Quadro de encomendas | 0,06×1,24×1,56 @ (3,95; 2,05; -3,25) | procedural | Cortiça com papéis (texturas em canvas) |
| `placa` | Placa da porta | 0,92×0,59×0,01 @ (1,22; 1,69; -4,30) | procedural | Texto ABERTO/FECHADO em textura |
| `cal` | Calendário | 0,04×0,95×0,75 @ (3,95; 2,30; -2,02) | procedural | Folha em canvas, "balançar" |
| `mem` | Parede de memórias | 1,45×1,19×0,06 @ (-3,00; 2,00; -4,33) | procedural | 6 molduras (C16) |
| `prat` | Prateleira de ferramentas | 0,50×1,50×1,50 @ (3,76; 0,75; 1,90) | Furniture `bookcaseOpen` ×2 (girado) | *(montado)* `Prop_BookcaseOpen_Dark`, na madeira do HTML; tampo, rolos de papel e caixa em primitivas (`Prop_ShelfTop`). Duas lado a lado para não esticar 1,9×. Ferramentas compradas aparecem nela |
| `foto` | Foto de 1889 | 0,96×0,80×0,04 @ (-3,00; 3,62; -4,34) | procedural | Vira para o verso |
| `cor` | Correspondência | 0,93×0,08×0,70 @ (-1,45; 1,02; 1,60) | procedural (pilha de cartas) | Fica sobre o balcão |
| `vidi` | Desenho da encomenda | 1,10×0,44×1,07 @ (0,16; 1,20; 1,22) | procedural | Croqui em canvas |
| `cad` | Caderno | 0,61×0,06×0,40 @ (1,49; 1,01; 1,50) | Furniture `books` | |
| `lata` | Lata de xelins | 0,17×0,18×0,17 @ (2,00; 1,07; 1,25) | procedural (cilindro) + Prototype `coin` | Moedas 0/5/11/18 conforme o saldo |
| `vitr` | Vitrine da loja | 0,74×1,34×0,08 @ (-0,75; 2,85; -4,36) | procedural | Vitral aceso |
| `gato` | Gato | 0,81×0,29×0,75 @ (-0,55; 0,14; -2,43) | procedural | Não há gato no Kenney; muda de lugar por hora |
| (cenário) | Balcão | 6,4×0,9×1,7 @ (0; 0,45; 1,85) | Furniture `kitchenCabinet` 7×2 | *(montado)* Madeira escura do HTML no material. Gavetas viradas para a câmera; tampo do HTML (6,5×0,08×1,9) em primitiva |
| (cenário) | Lâmpada de querosene | — | procedural | *(montado)* A lamparina do HTML (`Prop_OilLamp`); o `lampRoundTable` é um abajur elétrico. Vidro claro pela hora |
| (cenário) | Presentes dos clientes | — | procedural / Furniture `pottedPlant`, `books` | Pão, livro, concha, coroa, desenho, postal |

---

## Oficina (V20 · `oficina`)

Câmera `(-3,3; 3,7; 8,2)`, fov 44, alvo `(0,35; 1,0; -1,6)`. 7 estações, 8 luzes, 134 malhas de cenário.

| Estação | Nome no HTML | Caixa no HTML (L×A×P @ centro) | Kenney | Observação |
|---|---|---|---|---|
| `mesa` | Mesa de montagem | 2,40×0,95×3,41 @ (-0,50; 0,47; 1,39) | Furniture `table` ×2 (girado) | *(montado)* Duas mesas lado a lado no tampo 2,4×2,3 a 0,86 m (escala ~1,35); banquinhos Furniture `stoolBar` no cenário. Em cima, primitivas do HTML: o cartão 1:1, as ferramentas e, ao lado, o carrinho de peças. Abre a bancada (câmera desce até ela) |
| `vidros` | Estante de vidro | 0,81×2,70×4,16 @ (4,08; 1,43; -1,95) | Furniture `bookcaseOpen` ×3 em fila | *(montado)* A estante tem 2,5 m; os 4,16 m da caixa incluem a prateleira das compras, que no HTML é do mesmo grupo. Esticadas ~1,5× na altura. **Folhas de vidro procedurais** (até 8 níveis por família) |
| `cav` | Estante de pranchas | 1,25×1,24×0,96 @ (-1,76; 0,62; -2,90) | Furniture `bookcaseOpenLow` ×2 | *(montado)* Até 0,69 m, a altura do tampo do HTML. Em cima, primitivas do HTML: a pasta da galeria e, atrás, até 3 pranchas |
| `quadro` | Quadro de ferramentas | 0,03×0,95×1,50 @ (4,46; 1,75; -0,60) | procedural | *(montado)* Tábua, desenho das ferramentas (textura do HTML) e prateleirinha com as compras; o desenho cobre a tábua inteira, e o `paneling` não apareceria |
| `forno` | Fogão a lenha | 1,42×5,60×1,37 @ (-3,75; 2,80; -3,77) | Furniture `kitchenStove` + chaminé do HTML | *(montado)* A chaminé e a chaleira são os cilindros do HTML. Brasa e vapor procedurais |
| `loja` | Porta para a Loja | 0,89×2,79×1,16 @ (4,06; 1,40; 1,00) | Furniture `doorwayFront` | *(montado)* Porta fechada na parede, como no HTML |
| `patio` | Porta para o Pátio | 2,20×3,22×0,99 @ (3,15; 1,61; -4,03) | Building `wall-doorway-wide-round` | |
| (cenário) | Escadas, bancada de chumbo, lâmpada, rolos, avental e folhas encostadas | — | procedural | *(montado)* Primitivas do HTML; o `ladder` do Prototype não é usado |
| (cenário) | Janela com o vitral no chão | — | Building `wall-window-round` (casca) | Cookie `lightK` procedural |

---

## Pátio de expedição (V21 · `patio`)

Câmera `(3,6; 1,8; 6,4)`, fov 42. 6 estações, 5 luzes, 228 malhas de cenário (inclui o fundo da rua).

| Estação | Nome no HTML | Caixa no HTML (L×A×P @ centro) | Kenney | Observação |
|---|---|---|---|---|
| `oficina` | Porta da Oficina | 1,21×3,46×4,20 @ (-4,08; 1,73; -1,55) | procedural | *(montado)* Primitivas do HTML no vão de 1,9×2,75 da fachada (Building `wall`, duas fileiras): folhas de tábua, batente e o fundo pintado. O `doorwayOpen` não tem as folhas |
| `portao` | Portão da rua · Mapa | 3,47×4,69×1,90 @ (-0,60; 2,39; -4,53) | Building `column` (pilares, na casca) | *(montado)* Folhas, arco e lampião em primitivas do HTML. Vão do portão também é clicável |
| `carroca` | Charrete do Sr. Tobin | 5,81×2,29×2,66 @ (0,47; 1,14; -2,03) | procedural | *(montado)* Primitivas do HTML, com a égua. Não há charrete; entra 2,2 s, sai 1,6 s; carga de vidro e caixote |
| `egua` | A égua do Sr. Tobin | 2,64×1,70×1,34 @ (-1,13; 1,25; -1,33) | procedural | *(montado)* Só a caixa do clique, sem modelo: a égua que se vê é a da charrete, em primitivas, como no HTML |
| `caixote` | Caixote · expedição | 1,90×0,92×0,84 @ (-0,20; 0,46; 1,20) | procedural | *(montado)* Caixote aberto de tábuas, com as divisórias e a tampa no chão. O `crate` é uma grade de metal, sem relação com a do HTML |
| `muro` | Muro dos despachos | 2,60×0,90×0,00 @ (2,75; 1,85; -4,38) | (parede do muro) | Etiquetas em canvas, até 12 |
| (cenário) | Lâmpadas do portão e da porta | — | procedural | *(montado)* Lampiões do HTML no portão, na parede e na rua (`Prop_WallLantern`, `Prop_StreetLamp`), claros por hora |
| (cenário) | Rua ao fundo | — | Building `floor` (cinza) + Modular `building-sample-house-a/b/c` | *(montado)* Quatro casas nas caixas do HTML (z −15,2…−13,2) |
| (cenário) | Cavalete de painéis | — | procedural | *(montado)* `Prop_YardEasel`, com os painéis da encomenda enquanto esperam o caixote |

---

## Sem equivalente no Kenney (procedural, ou modelo próprio depois)

Gato, gramofone (corneta, prato, braço), charrete, lata de xelins, folhas de vidro, caixote com divisórias e palha, quadros de cortiça, calendário, placa, foto, croqui da encomenda, vitrais e janelas com silhueta, lençóis, massa, pano, feixes e poeira.

## Pendências

- Cômodos dos clientes (cozinha da Lucy, sala dos Ellery, capela da Irene; C07) são montados a partir da encomenda; exportar a cena da tela `visita` por encomenda e mapear aqui na Fase 4.
- As 534 malhas de cenário sem estação precisam ser identificadas pelos prints de referência e somadas às tabelas acima.
- Tons e materiais: os modelos Kenney usam atlas de cor; definir material URP próprio por cômodo para chegar na paleta do HTML (`GWPAL`).
