# Glasswright · Regra de animação (os 12 princípios)

Toda animação do projeto passa por esta regra: movimento de objeto 3D, peça da bancada, câmera, UI, personagem, partícula ou feedback do Feel. Pessoas e agentes a consultam **antes** de criar ou ajustar uma animação, e a checklist da [seção 4](#4-checklist-antes-de-entregar) entra no PR.

Base: os doze princípios de Ollie Johnston e Frank Thomas, *The Illusion of Life: Disney Animation* (1981), no resumo do artigo [Twelve basic principles of animation](https://en.wikipedia.org/wiki/Twelve_basic_principles_of_animation) da Wikipedia. Nasceram para desenho à mão, mas valem para animação por computador e para objetos, não só personagens (ver também Lasseter, *Principles of traditional animation applied to 3D computer animation*, SIGGRAPH 1987).

Documentos irmãos: [CONVENCOES.md §6](CONVENCOES.md#6-juice-e-animação) (ferramentas: Feel → DOTween em componente → Animator) e [PORTE-UNITY-PLANO.md](PORTE-UNITY-PLANO.md) (IDs).

---

## 1. Hierarquia: o HTML manda, os princípios orientam

1. **Números do HTML vencem.** Duração, easing, amplitude, atraso e ordem vêm do `../Ref/26-nova-demo-v10.3.html` (ex.: tween de câmera 1,6 s, charrete entra em 2,2 s e sai em 1,6 s, balanço 2,5 Hz, hit-stop ≤90 ms, tremor ≤0,012, assentar a peça 0,42 s, momento de janela 3,3 s). Copie e cite a origem no `Label` do feedback ou no comentário (`// HTML: GWJUICE pop (L812)`).
2. **Os princípios decidem o que o HTML não diz.** Curva de um movimento que o HTML faz linear por limitação do CSS, como um modelo Kenney se deforma, como um gesto de toque responde, a forma do arco de um objeto novo. Nesses casos aplique a [seção 2](#2-os-12-princípios-aplicados-ao-glasswright).
3. **Melhorar além do HTML é desvio.** Se um princípio pede mudar um número ou o comportamento do HTML (ex.: acrescentar antecipação a uma ação que lá é instantânea), registre em `Docs/desvios.md` com o ID e o motivo, e diga no PR. Nunca mude em silêncio.
4. **Movimento reduzido sempre** (A10). Toda animação tem a versão curta ou pulada, ligada à opção global ([CONVENCOES §6](CONVENCOES.md#feel)). Squash, tremor, exagero e ação secundária são os primeiros a sair; a informação (o que mudou, onde está a peça) nunca sai.
5. **Animação não bloqueia o jogador sem motivo.** Respeite o dono do clique (A04), a leitura (A05: nada some por tempo) e o flush de tweens ao sair da tela (A02).

---

## 2. Os 12 princípios aplicados ao Glasswright

| # | Princípio | O que significa | Como aplicar aqui |
|---|---|---|---|
| 1 | **Comprimir e esticar** (*squash and stretch*) | Deformar para dar peso e flexibilidade. Em trabalho realista o **volume se mantém**: esticar num eixo encolhe os outros. Em excesso fica cômico. | Squash/pop do `GWJUICE` (A03), carimbo, moeda na lata, botões da UI. Use `MMSpringSquashAndStretch` ou escala com volume constante (`x·y·z ≈ 1`). **Vidro e chumbo não deformam** (são rígidos); quem "comprime" é o contato: palha, feltro, massa, pano, papel. |
| 2 | **Antecipação** (*anticipation*) | Um movimento de preparo antes da ação principal; pode ser só um olhar ou a atenção indo ao objeto. | Martelo do caixote sobe antes de bater (C15), espátula entra antes de romper o lacre (C11), mão recua antes do carimbo, gato olha antes de pular, outline/hover antes do clique (A06). Curta (≈10–20% da ação) e só onde o HTML não exige resposta instantânea ao input. |
| 3 | **Encenação** (*staging*) | Apresentar uma ideia de forma completa e inequivocamente clara; foco no que importa, sem detalhe sobrando. | **Uma coisa importante se move por vez.** Momento de janela (D05) some a UI e enquadra o vitral; takeover (A13) esconde o HUD; câmera, luz e enquadramento dos cômodos seguem o three.js. Durante um movimento-chave, pausar ou baixar animações de fundo (mapa vivo, poeira). |
| 4 | **Direto × pose a pose** (*straight ahead / pose to pose*) | Pose a pose: definir as poses-chave e preencher depois; direto: quadro a quadro, fluido e orgânico. Combinam-se. O computador faz o intervalo, mas alguém supervisiona. | **Pose a pose é o padrão:** chaves no `AnimationClip`, tween entre estados no Feel/DOTween. **Direto** = simulação: partículas, pano, massa, lençóis, mola do Feel. Sempre conferir os intervalos gerados (sem atravessar objetos, sem ultrapassar limites). |
| 5 | **Continuidade e sobreposição** (*follow through / overlapping action*) | Partes soltas continuam e voltam ao centro de massa (oscilação amortecida); partes se movem em tempos diferentes; partes moles atrasam (*drag*). Personagem parado ainda respira (*moving hold*). | Painéis assentam com peso e quique (C10), placa balança ao virar, lençóis caem em sequência (C06), fita de medição ondula, carta desdobra por dobras, égua balança (2 s). **Nada fica morto:** personagens respiram (3,6 s) e piscam (F01); use `MMSpring*` com amortecimento em vez de parar seco. Escalone grupos (moedas, maços, etiquetas) com atraso. |
| 6 | **Aceleração e desaceleração** (*slow in / slow out*) | Objetos precisam de tempo para acelerar e frear; mais quadros perto dos extremos, menos no meio. | Padrão `inOutCubic` do HTML (A02). **Nunca `Ease.Linear` em movimento de objeto** — linear só para rotação contínua (prato do gramofone 8,17 rad/s), rolagem, contadores e fades de áudio. Curvas `peso` e `mola` do HTML são `AnimationCurve` compartilhadas. Entrada em tela: `OutCubic`; saída: `InCubic`. |
| 7 | **Arcos** (*arcs*) | Ação natural segue arcos (articulações giram, objetos lançados fazem parábola); **movimento mecânico vai em linha reta**. Mais rápido, arco mais achatado. Sair do arco sem motivo parece errático. | Objetos levados à mão vão em arco (`TweenArc`, tween com arco do A02): peça pega na bancada, carta para o caderno, recorte da Gazeta, moeda para a lata. **Em linha reta:** gaveta, régua, charrete na rua, câmera em trilho, painéis no cavalete. Câmera muda de cômodo por curva suave, sem quina. |
| 8 | **Ação secundária** (*secondary action*) | Ações extras que reforçam a principal; se roubam a atenção, saem. Expressão no meio de um gesto dramático passa despercebida: ponha no início ou no fim. | Poeira, palha, faíscas da solda, vapor da chaleira, partículas do pool (A03), gaivotas e fumaça do mapa vivo. Sempre menores, mais lentas ou menos contrastadas que a ação principal, e respeitando os limites do pool (96 em 3D, 120 em 2D). Fala e expressão do personagem antes ou depois do gesto, não durante. |
| 9 | **Tempo** (*timing*) | Quantos quadros uma ação dura define a velocidade, o peso aparente e a emoção. Leve reage rápido; pesado, devagar. | Durações vêm do HTML, em segundos, **independentes de frame rate** (tempo real, `Time.unscaledDeltaTime` onde o HTML não pausa; ver R7). Peso coerente: caco e carta rápidos, painel e caixote lentos. Feedback de input em ≤100 ms. Não alongar animação que o jogador vai ver centenas de vezes (encaixe da peça, D04). |
| 10 | **Exagero** (*exaggeration*) | Imitação perfeita da realidade parece parada; exagerar, mas fiel à realidade e **em equilíbrio** entre os elementos da cena. | Tom do jogo: aconchegante e artesanal, exagero **contido**. Respeitar os tetos do HTML (tremor ≤0,012, hit-stop ≤90 ms, ≤120 partículas 2D). Exagerar mais nos momentos raros (selo final, promoção na Gazeta, revelação na instalação), menos no que repete. Nunca dois exageros fortes ao mesmo tempo. |
| 11 | **Desenho sólido** (*solid drawing*) | Formas com volume, peso, equilíbrio, luz e sombra. Evitar os "gêmeos": lados espelhados e sincronizados parecem sem vida. | Na casa 3D: rotações e escalas a partir do pivô certo (dobradiça, base), sombras e luz por hora coerentes (C04), nada atravessando malha. **Quebrar a simetria e a sincronia:** objetos iguais com fase/atraso diferentes (piscar com 25% duplo, poeira com semente, moedas em cascata). Figuras de papel (F02) mantêm o pé no chão. |
| 12 | **Apelo** (*appeal*) | O equivalente ao carisma: o que se vê é real e interessante; pose, desenho ou movimento confuso perde apelo. | Silhuetas e poses legíveis em qualquer resolução (mobile incluído); movimentos com intenção, nenhum "porque sim". O objeto mais importante da tela é o mais agradável de olhar. Na dúvida entre "mais" e "mais claro", escolha mais claro. |

---

## 3. Onde implementar cada coisa

| Necessidade | Ferramenta |
|---|---|
| Squash/stretch, pop, quique, balanço, continuidade (1, 5) | Feel: springs (`MMSpringScale`, `MMSpringSquashAndStretch`, `MMSpringPosition`) ou feedbacks de escala/posição no `MMF_Player` |
| Antecipação + ação + continuidade numa sequência (2, 5) | Um `MMF_Player` com os passos em ordem (pausas e atrasos no Inspector), não três scripts |
| Movimento em arco (7) | Componente `TweenArc` em `Framework/Tweening/` (DOTween embrulhado, CONVENCOES §6) |
| Curvas `peso`, `mola`, slow in/out próprios (6) | `AnimationCurve` em asset compartilhado, referenciada pelos feedbacks e componentes |
| Poses-chave autorais, personagens, cena final, Gazeta, charrete (4) | `AnimationClip` + Animator/Timeline |
| Partículas e ação secundária (8) | Feedbacks de partícula do Feel usando o pool do A03 |
| Câmera e encenação (3) | Tween de câmera do Framework; tremor/zoom pelo Feel (`feel-screen-shake`) |

Parâmetros ficam no Inspector, nunca fixos no código. Agentes: carreguem a skill do Feel adequada (`feel-add-feedbacks`, `feel-springs`, `feel-screen-shake`) antes de mexer em feedback.

---

## 4. Checklist antes de entregar

Copie no PR de toda mudança que cria ou altera animação e responda cada item:

- [ ] Números (duração, easing, amplitude) conferidos com o HTML e citados; diferença registrada em `Docs/desvios.md`.
- [ ] **Encenação:** está claro o que o jogador deve olhar? Só uma ação principal por vez?
- [ ] **Slow in/out:** nenhum movimento de objeto em linear; linear só onde a seção 2 permite.
- [ ] **Arcos:** coisa levada à mão faz arco; coisa mecânica vai reta.
- [ ] **Peso e tempo:** a duração combina com o peso do objeto e não depende do frame rate.
- [ ] **Antecipação e continuidade:** o objeto prepara (quando cabe) e assenta com amortecimento, sem parar seco.
- [ ] **Squash/stretch:** volume preservado; vidro e chumbo não se deformam.
- [ ] **Ação secundária e exagero:** não competem com a ação principal e respeitam os tetos do HTML.
- [ ] **Sem gêmeos:** elementos repetidos têm fase ou atraso variados.
- [ ] **Movimento reduzido:** versão curta ou pulada, ligada à opção global, testada.
- [ ] Não bloqueia input além do que o HTML bloqueia; completa no flush ao sair da tela.
- [ ] Funciona em mouse+teclado, gamepad e toque, e roda bem no mobile e na Web.

---

## Histórico

- 01/12/2026 · versão inicial: os 12 princípios de animação como regra para toda animação do projeto.
