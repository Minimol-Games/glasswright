# Glasswright · Convenções do projeto Unity

Valem para todo o trabalho no porte, feito por pessoas ou por agentes. Em caso de dúvida, este arquivo vence o hábito. Mudanças aqui são decididas com o time e registradas no fim (Histórico).

Documentos irmãos: [PORTE-UNITY-PLANO.md](PORTE-UNITY-PLANO.md) (inventário de features com IDs e fases) e [FLUXO-GIT.md](FLUXO-GIT.md) (branches, commits, PRs e releases).

---

## 1. Princípios

1. **O HTML v10.3 é a especificação.** Fluxo, números, textos e tempos vêm de `../Ref/26-nova-demo-v10.3.html` (código montado; a pasta `Ref/` fica ao lado do repositório). Quando o código e as notas divergirem, vale o código.
2. **Desvios são explícitos.** Toda diferença intencional em relação ao HTML (Kenney, persistência corrigida, código morto removido, limitações de plataforma) entra em `Docs/desvios.md`, com o ID da feature e o motivo. O que o HTML não tem e deveria ter (ex.: separar o bloco pelo gamepad) não é feito no porte: entra em `Docs/pos-porte.md`, para depois.
3. **Testes primeiro (TDD).** Nenhuma regra de jogo entra sem um teste que falhou antes.
4. **Core sem cena.** Regras e estado em C# puro (+ `Unity.Mathematics`); a Unity só apresenta, recebe input e persiste.
5. **Editor fora do runtime.** Nada de `UnityEditor` em código de jogo.
6. **Feature rastreável.** Commits, testes e PRs citam o ID do plano (ex.: `B06`, `D06`).

---

## 2. Ferramentas e quando usar cada uma

| Necessidade | Ferramenta | Regra |
|---|---|---|
| Interagir com o Editor (criar cena/GameObject/asset, configurar, importar, rodar testes, build, ler console) | **Unity CLI** (`unity …`) | Primeira opção sempre. Só escrever script de editor quando o CLI não fizer ou quando o passo precisa ser repetível (ver §9) |
| Montar cenas e objetos de jogo | **GameObjects e prefabs** montados no Editor | Componentes na cena/prefab, editáveis no Inspector; runtime só instancia prefabs (§10) |
| Save, conta, integração de plataforma | **Platform Toolkit** | Único caminho de persistência. Atrás de um adaptador (§8) |
| Juice: feedbacks, animações, efeitos, câmera, som de feedback | **Feel** (`MMF_Player`) | Padrão para todo game feel |
| Animação que o Feel não cobre | **DOTween** | Sempre embrulhado num componente configurável pelo Inspector (§6) |
| Animação autoral (sequências, personagens) | **Animator + AnimationClip** | Quando a animação é desenhada à mão ou precisa de timeline |
| Qualquer UI (HUD, telas de papel, menus, opções, balões) | **UI Toolkit** (UXML + USS) | uGUI e IMGUI proibidos em runtime |
| Textos e línguas | **Unity Localization** | PT-BR, EN, ES. Nenhuma string visível fixa no código |
| Input | **Input System** | Teclado, mouse e gamepad (Steam Deck incluído), por Input Actions |
| Personagens e desenhos SVG | **Vector Graphics** | SVGs exportados do HTML |
| Testes | **Unity Test Framework** | EditMode e PlayMode, rodados pelo CLI |

---

## 3. Plataformas

Alvos atuais: **PC Windows**, **Steam** e **Steam Deck**. Mobile (iOS/Android) e Web ficam **adiados**: nada de código, pacote ou teste específico para eles por enquanto, mas também nada que os impeça (código de plataforma isolado, como abaixo).

- **Input:** tudo jogável com **mouse+teclado** e **gamepad** (o Steam Deck é gamepad). Gestos do HTML (segurar, arrastar, círculo) têm versão no gamepad; hover (fichas, etiquetas) tem alternativa por foco. Glifos de botão seguem o dispositivo ativo (teclado, Xbox, PlayStation, Steam Deck).
- **Steam Deck:** tela 1280×800 (16:10). Texto legível nessa resolução (alvo do selo *Steam Deck Verified*: menor texto ≥ 9 px a 1280×800), teclado virtual da Steam onde houver entrada de texto, 30 fps estáveis na bancada com as maiores mesas. Roda o build Windows pelo Proton; build Linux nativo só se o Proton der problema.
- **Resolução:** referência 1920×1080 (bancada) e 1600×900 (telas de papel), escaladas. Suportar de 16:10 (Deck) a 21:9.
- **Desempenho:** orçamento da bancada (432–1000 peças) medido cedo no Steam Deck; o modo "baixo consumo" do HTML é o perfil de bateria do Deck.
- **Código de plataforma** só em adaptadores na pasta `Platform/` (Steam atrás do símbolo da Steam).

---

## 4. Estrutura de pastas e assemblies

```
Assets/
  _Glasswright/
    Core/                  Glasswright.Core            regras e estado; só Unity.Mathematics (ver abaixo)
    Runtime/
      Framework/           Glasswright.Framework       input, câmera, picking, foco, leitura de texto, wrappers de DOTween
      Audio/               Glasswright.Audio           catálogo de sons, player de música adaptativa, ponte com o MMSoundManager
      Persistence/         Glasswright.Persistence     adaptador do Platform Toolkit; serializa o save (Newtonsoft JSON)
      UI/                  Glasswright.UI              UI Toolkit: controladores, UXML, USS
      Bench/               Glasswright.Bench           bancada (quebra-cabeça 2D)
      House/               Glasswright.House           casa 3D, telas 3D
      Characters/          Glasswright.Characters      personagens, balões
      App/                 Glasswright.App             bootstrap, composition root, fluxo de cenas
      Platform/            Glasswright.Platform        código específico de plataforma
    Editor/                Glasswright.Editor          (includePlatforms: Editor) importadores, inspetores, validadores
    Data/                  JSON extraído do HTML e ScriptableObjects gerados
    Art/                   Materials/, Shaders/, Textures/, Fonts/, Vector/
    UI/                    UXML, USS, PanelSettings, temas
    Audio/                 Recipes/ (receitas extraídas), Baked/ (wavs gerados), mixers, configurações do MMSoundManager
    Localization/          tabelas e locales
    Settings/              configuração de editor dos pacotes (Play Mode Controls do Platform Toolkit)
    Scenes/                só instâncias de prefab (§10)
    Prefabs/               House/<Cômodo>/, Bench/, Characters/, UI/, Props/, Shared/ (§10)
    Tests/
      EditMode/            Glasswright.Core.Tests, Glasswright.Persistence.Tests …  (includePlatforms: Editor)
      PlayMode/            Glasswright.PlayMode.Tests
  Feel/, Plugins/Demigiant/   plugins de terceiros, nas pastas onde se instalam (não mover)
  Prototype_Assets/Kenney_*/  kits Kenney, importados como vieram
Tools/extract/             scripts Node que extraem dados e valores dourados do HTML
Docs/                      desvios.md, glossário, decisões
```

### Regras de dependência

```
Core  ←  Framework  ←  { Audio, Persistence, UI, Bench, House, Characters }  ←  App
Editor → qualquer um        Tests → o assembly testado
```

- `Core` referencia **só** `Unity.Mathematics`. Como esse pacote depende do `UnityEngine`, o asmdef do Core não usa `noEngineReferences`; em troca, a regra é: no `Core` **não** se usa `MonoBehaviour`, `GameObject`, `ScriptableObject`, `Resources`, `Time`, `Debug` nem qualquer API de cena — só tipos C# e `Unity.Mathematics`. Um teste EditMode de arquitetura verifica isso por reflexão.
- Módulos de feature (`Bench`, `House`, `UI`…) **não se referenciam entre si**. Conversam pelo estado/eventos do `Core` ou por interfaces declaradas no `Framework`. Só o `App` conhece todos.
- `Glasswright.Editor` e todo assembly de teste EditMode têm `includePlatforms: ["Editor"]`. Código de editor nunca fica em pasta de runtime, nem dentro de `#if UNITY_EDITOR` em script de runtime (exceção: `[Conditional("UNITY_EDITOR")]` para gizmos/validação, e só em `OnValidate`/`OnDrawGizmos`).
- Plugins com asmdef próprio (Feel: `MoreMountains.*`; DOTween: gerar asmdef pelo DOTween Utility Panel) são referenciados explicitamente, nunca via `Assembly-CSharp`.
- `autoReferenced: false` nos nossos asmdefs; referências sempre declaradas.
- Asmdef novo exige atualizar este diagrama.

---

## 5. Código C#

### Língua
- **Identificadores em inglês** (classes, métodos, campos, arquivos, asmdefs, cenas, prefabs).
- **Comentários, XML docs, docs, commits e PRs em português.**
- Termos do jogo seguem o **glossário** em `Docs/glossario.md` (ex.: Encomenda → `Order`, Vitral → `StainedGlass`/`Window`, Prancha → `Board`, Bancada → `Bench`, Chumbo → `Lead`, Massa → `Putty`, Xelim → `Shilling`, Glass Co. → `GlassCo`). Termo novo entra no glossário antes de virar código.
- Comentário que referencia o HTML cita a origem: `// HTML: app.js NV.vidCusto (L15700)` ou `// HTML: bancada gw103_galValor`.

### Estilo
- Padrão Microsoft C#: `PascalCase` para tipos, métodos e propriedades; `camelCase` para locais e parâmetros; `_camelCase` para campos privados; `[SerializeField] private` em vez de campo público.
- Namespace = assembly + pasta (`Glasswright.Core.Economy`).
- Um tipo público por arquivo; nome do arquivo = nome do tipo.
- `sealed` por padrão; `readonly`/`record`/`struct` imutável para dados de regra.
- Sem `FindObjectOfType`, `GameObject.Find`, `SendMessage` ou strings mágicas para tags/camadas.
- Sem singletons estáticos. Exceção única: o bootstrap do `App`.
- Async com `Awaitable` (Unity 6) e `CancellationToken`; nada de coroutines em código novo, salvo quando o Feel/Animator exigir.
- Nada de alocação por frame em `Update` de caminhos quentes (bancada, mapa vivo, partículas).

### Arquitetura (sem framework de DI)
- **Composition root** no `App` (`GameBootstrap`): cria o estado, os serviços e injeta por construtor (classes C#) ou por método `Init(...)` (MonoBehaviours). Referências entre objetos da cena (câmera, hotspots, `MMF_Player`, âncoras) não passam pelo bootstrap: são `[SerializeField]` ligados no Inspector (§10).
- **Estado único** `GameState` no `Core`, mutado só por **serviços de regra** (ex.: `OrderService`, `GlassService`, `CalendarService`). Views leem e reagem a **eventos C#** emitidos pelos serviços.
- MonoBehaviours são **views/adaptadores**: recebem input, chamam serviços, tocam feedbacks. Não guardam regra.
- Configuração tunável vai para **ScriptableObjects** de dados (gerados do JSON extraído), não para constantes espalhadas.
### Matemática
- **Usar só as bibliotecas de matemática da Unity**: `Unity.Mathematics` (`math`, `double`/`float`, `int2`, `float3`…) no `Core` e onde houver precisão `double`; `Mathf`/`Vector*` no runtime de apresentação. **Não criar biblioteca de matemática própria** (nada de `JsMath`).
- Contas portadas do JS usam **`double`** (o JS só tem double), para os valores dourados baterem.
- Arredondamento do JS: `Math.round(x)` do JS = `math.floor(x + 0.5)` (sobe no ,5, inclusive negativos: −2,5 → −2). **Nunca** usar `Mathf.Round`/`Math.Round` padrão, que arredondam para o par (2,5 → 2). O mesmo para `toFixed(1)`: `math.floor(x * 10 + 0.5) / 10` antes de formatar.
- Ordem de chaves do JS que aparece na tela (listas de vidro etc.) é preservada com listas ordenadas (`List<KeyValuePair<…>>` ou array de structs), não `Dictionary`.
- Cada conta portada cita a origem no comentário.

---

## 6. Juice e animação

**Ordem de escolha:** Feel → DOTween em componente → AnimationClip/Animator.

**Regra de animação:** toda animação (objeto, câmera, UI, personagem, partícula, feedback) segue os 12 princípios de animação conforme [ANIMACAO.md](ANIMACAO.md), e o PR traz a checklist de lá. Os números do HTML continuam mandando; os princípios decidem o que o HTML não diz.

### Feel
- Todo feedback (pop, squash, tremor de câmera, partículas, flash, som de feedback, hit-stop, vibração) é um `MMF_Player` no prefab, com nome descritivo (`Feedback_PieceSnap`).
- O código só chama `PlayFeedbacks()`/`StopFeedbacks()`; parâmetros ficam no Inspector.
- Valores do HTML (durações, amplitudes, easings) são copiados para o feedback e comentados no campo `Label`/descrição.
- Movimento reduzido: cada `MMF_Player` respeita a opção global (canal/flag único lido pelo Feel), não checagens espalhadas.

### DOTween (quando o Feel não cobre)
- Nunca `transform.DOMove(...)` solto em script de jogo. Criar um **componente de tween** reutilizável em `Framework/Tweening/` (ex.: `TweenArc`, `TweenFollowPath`, `TweenCameraRig`) com parâmetros `[SerializeField]` (duração, ease, curva, delay) ajustáveis no Inspector, e API `Play()/Complete()/Kill()`.
- Tweens têm **dono** (a tela/cômodo); ao sair, o dono chama `Complete()` em todos (equivale ao `GWflush` do HTML). Usar `SetLink`/`SetId` para isso.
- Easings do HTML sem equivalente direto (`peso`, `mola`) viram `AnimationCurve` em asset compartilhado.

### Animator / AnimationClip
- Para sequências autorais (personagens, cena final, Gazeta, charrete) criar `AnimationClip` e controlar pelo Animator ou Timeline; eventos de animação chamam métodos de view, nunca regra.

---

## 7. Áudio (híbrido: bake no editor + Feel)

Nenhuma síntese em runtime. Os sons do HTML são gerados **no editor** e viram assets; o **Feel** toca e mistura tudo.

- **Receitas → wav (editor).** Um renderizador das receitas do HTML (osciladores, ruído, filtros, envelopes) fica em `Glasswright.Editor/Audio`. Ele gera `.wav` em `Assets/_Glasswright/Audio/Baked/`. As receitas são dados extraídos do HTML (JSON → ScriptableObject); o renderizador nunca entra no build.
  - Foleys, eventos A01–A36 e sons contínuos (`somK`, `somPasta`): um clip por receita. Onde a receita tem aleatoriedade, gerar 3–5 variações.
  - **Vidro:** conjunto de notas pré-geradas por tipo de vidro × tom de cada tema; em runtime o código escolhe a nota pela regra do HTML (altura pelo tamanho, quantizada ao tom).
  - **Música:** cada tema gera **camadas em loop** (stems), **stingers** e **acorde da tônica**, todos com o mesmo bpm e duração de compasso.
  - Regerar os wavs é um comando de menu repetível; os wavs gerados são commitados (sem LFS por enquanto, ver §15). Nunca editar wav gerado à mão: mudar a receita e regerar.
- **Reprodução e mix (runtime): Feel.** `MMSoundManager` com as faixas do HTML (geral, música, efeitos/SFX, UI, ambiente + faixa personalizada `musicaPausa`). Volumes, mudo e mudo fora de foco pelas faixas. Ducking por fade de faixa ou snapshot do mixer. Variação de altura, pan estéreo e filtros pelos feedbacks do Feel. Som ligado a um feedback mora no `MMF_Player`.
- **Música adaptativa (runtime):** um player nosso pequeno (`Glasswright.Audio`) inicia as camadas juntas com `AudioSource.PlayScheduled` no `AudioSettings.dspTime`, liga/desliga camadas pelo progresso (o `progresso()` do HTML) e agenda stinger/acorde no próximo tempo. Ele toca pela faixa de música do Feel.
- Desaceleração da corda do gramofone: fade de altura da faixa de música (desvio registrado: baixa o tom junto com o andamento).
- Teste: EditMode compara cada render com o golden da receita (duração, envelope, fundamental); PlayMode verifica sincronia das camadas e escolha das notas do vidro.

---

## 8. Persistência (Platform Toolkit)

- O save é o `GameState` inteiro em JSON UTF-8 **versionado** (`{ "saveVersion": N, "state": {…} }`), com migrações testadas. Como o `Core` só depende de `Unity.Mathematics`, quem serializa é o `Glasswright.Persistence` (`SaveSerializer`, Newtonsoft JSON): cada propriedade pública do estado vai pelo nome em C#, enums pelo nome. **O nome das propriedades do `GameState` é contrato do save**: renomear, remover ou mudar o tipo exige subir `SaveMigrations.CurrentVersion` e escrever a migração (que recebe o objeto `state` da versão anterior), com teste. Valores calculados (só `get`) ficam fora do save; coleções só de leitura são preenchidas no lugar.
- `Glasswright.Persistence` é o **único** assembly que fala com o Platform Toolkit (sistema de save do pacote). Nenhum outro código toca em arquivo, `PlayerPrefs` ou `localStorage`.
- `PlayerPrefs` só para preferências de máquina que não são progresso (ex.: última resolução), e mesmo assim via o mesmo adaptador.
- Pontos de save = os mesmos do HTML (fim de cada etapa, virar o dia, compras, opções) + ao sair/pausar.
- Todo o estado é salvo (desvio intencional R5). Testes: EditMode salva e recarrega a demo inteira (dias 1–10) a cada passo, sem perda, e preenche por reflexão toda propriedade do estado (propriedade nova entra sozinha no teste); PlayMode grava e lê pelo Local Saving real do Platform Toolkit.
- **Editor:** o Platform Toolkit só roda em Play Mode com um *Play Mode Controls Settings*; o do projeto é `Assets/_Glasswright/Settings/PlayModeControlsSettings.asset`, com a plataforma *Generic Local Saving*. Nomes de save e de arquivo seguem a regra do toolkit, `[-a-z0-9]+`.
- **Implementação por plataforma** (verificado na Fase 0, Platform Toolkit 1.3.0; o time tem Unity Pro, exigido pelos pacotes de plataforma):

  | Plataforma | Save | Pacote |
  |---|---|---|
  | Editor, Windows, macOS, Linux (sem Steam) | Local Saving do Platform Toolkit | `com.unity.platformtoolkit` |
  | Steam | Saving da conta Steam | `com.unity.platformtoolkit.steam` |
  | Steam Deck | o mesmo da Steam (build Windows pelo Proton) | `com.unity.platformtoolkit.steam` |
  | *Adiado:* Android / iOS | Play Games Services / GameKit + Local Saving | `…playgamesservices` / `…gamekit` |
  | *Adiado:* Web | não suportado pelo Platform Toolkit; exigiria implementação própria com a mesma interface | — |

- O código de jogo vê só uma interface (`ISaveStore` no `Glasswright.Persistence`); o `App` escolhe a implementação pela plataforma. O pacote da Steam entra quando a persistência for implementada (Fase 1), configurado por build profile.

---

## 9. Unity CLI e scripts de editor

- Operações no Editor passam pelo **Unity CLI** (`unity command …`, `unity recompile`, `unity test`, `unity build`, `unity status`). Agentes carregam a skill `unity-cli` antes.
- Antes de considerar uma tarefa pronta: `unity recompile` sem erros e console sem warnings novos.
- **Script de editor só quando:** (a) o CLI não faz a operação; ou (b) o passo precisa ser repetido de forma determinística (importadores JSON → ScriptableObject, geradores de prefabs a partir de dados, geradores de tabelas de localização, validadores de projeto, menus de build de dados).
- Script de editor que monta prefabs ou cenas **salva o asset** e termina ali; nunca é um atalho para montar a cena em runtime (§10).
- Scripts de editor ficam em `Assets/_Glasswright/Editor/` (asmdef Editor-only), nunca em pastas de runtime.
- Nada de script "descartável" commitado para uma operação pontual feita pelo CLI.

---

## 10. Cenas e prefabs

O jogo é montado **no Editor**, com GameObjects e componentes salvos em prefabs e cenas. Assim uma pessoa abre o arquivo, vê tudo na Hierarchy e ajusta no Inspector, sem ler código. Prefabs pequenos também dividem o trabalho em arquivos separados, e pessoas e agentes editam em paralelo sem conflito de cena.

### Construção
- **Nada de montar estrutura em runtime.** Script de jogo não cria hierarquia com `new GameObject`, `AddComponent` ou objetos gerados em `Awake`/`Start`. Câmeras, luzes, hotspots, colisores, `MMF_Player`, `UIDocument` e pontos de ancoragem já estão no prefab, configurados no Inspector.
- **Conteúdo que vem de dados só instancia prefabs.** Peças da bancada, cômodo do cliente (C07), alfinetes do mapa, etiquetas do muro, moedas da lata, partículas do pool (A03): o runtime instancia um prefab pronto e o preenche com dados. A variação vem de Prefab Variants ou de dados, nunca de componentes acrescentados por código.
- **Malha procedural mora num prefab.** Janela com a silhueta real, massa, pano, lençóis, cookie do vitral: um componente gera a malha ou a textura, mas o GameObject, o material, o colisor e os parâmetros ficam no prefab, editáveis.
- **Prefab gerado de dados** (ex.: um por desenho de vitral) sai de um script de editor repetível (§9). Ajuste nele entra no gerador ou numa Prefab Variant, para não se perder ao regerar.

### Cenas
- A cena contém **só instâncias de prefab** (cômodos, sistemas, câmera, luz global, `GameBootstrap`), mais objetos vazios de organização. Um objeto com componente de jogo solto na cena vira prefab.
- Editar uma cena é adicionar, remover ou posicionar instâncias e ligar referências entre elas. Mudança de conteúdo vai para o prefab.

### Organização dos prefabs

```
Prefabs/
  House/
    Shop/          Room_Shop (aninha as estações), Station_Calendar, Station_Tin…
    Workshop/      Room_Workshop, Station_Bench, Station_GlassRack…
    Yard/          Room_Yard, Station_Gate, Prop_Cart…
    ClientRooms/   base do cômodo do cliente + variantes (Kitchen, Parlour, Chapel)
  Bench/           Piece, Board, ferramentas da bancada
  Characters/      Character_Lucy, Character_Hale…
  UI/              Screen_GlassCo, Screen_Notebook, Hud… (UIDocument + controlador)
  Props/           Prefab Variants dos modelos Kenney (§14), um por modelo usado
  Shared/          o que mais de uma área usa: Hotspot, Lamp, Fx_Dust…
  Sandbox/         cenas de teste de sistemas (Sandbox_Systems, Sandbox_Room…); nunca entram no jogo
```

- **Aninhados:** cômodo → estação → objeto. Cada estação (um hotspot com verbo) é um prefab próprio, para duas tarefas em estações diferentes não tocarem o mesmo arquivo.
- **Variação é Prefab Variant**, nunca cópia de prefab.
- **Nomes** em inglês, PascalCase, com prefixo do papel: `Room_`, `Station_`, `Prop_`, `Character_`, `Screen_`, `Fx_`. Termos do glossário (§5).

### Edições: no prefab, não na instância
- Toda mudança é feita **no asset do prefab** (Prefab Mode), no nível mais fundo que faz sentido: mudança de uma estação vai no prefab da estação, não no cômodo nem na cena.
- **Overrides permitidos** numa instância: o transform da raiz e referências a objetos de fora do prefab (cena ou prefab pai).
- Qualquer outro override só quando o valor vale **apenas para aquela instância**, e o PR explica por quê. Se vale para todas, aplicar no prefab (*Apply*); se vale para um grupo, criar uma Prefab Variant.
- Antes de commitar, conferir os overrides de cada instância tocada e reverter os acidentais.
- Nunca desempacotar (*Unpack*) uma instância.

### Referências
- Entre objetos (câmera, hotspot, `MMF_Player`, âncoras, `UIDocument`): `[SerializeField] private` ligado no Inspector, dentro do próprio prefab sempre que der. Referência que cruza prefabs é ligada no prefab pai ou na cena.
- Estado e serviços do `Core`: injetados pelo `GameBootstrap` por `Init(...)` (§5). Nunca procurados em runtime.

### Trabalho em paralelo
- Cada tarefa declara, no início e no corpo do PR, quais **cenas e prefabs** vai editar ([FLUXO-GIT §4.1](FLUXO-GIT.md#41-pull-requests)).
- **Um dono por arquivo:** dois PRs abertos não editam o mesmo prefab ou cena. Antes de editar, confira nos PRs abertos; se o arquivo já está em outro, combine ou espere.
- Uma cena por PR sempre que possível, de preferência num PR só para ela ([FLUXO-GIT §6.3](FLUXO-GIT.md#63-regras)).

### Ferramentas
- Agentes criam e editam cenas e prefabs pelo **Unity CLI** (ou pelo MCP do Editor), em Prefab Mode, salvando o asset.
- **Nunca editar à mão o YAML** de `.unity`, `.prefab` ou `.asset`.
- Script de editor só nos casos do §9.

---

## 11. TDD e testes

- Ciclo **vermelho → verde → refatorar**. O teste vem no mesmo commit ou antes do código que ele cobre.
- **EditMode** (rápido, padrão): todo o `Core` (regras, economia, calendário, cortes, save/migração), lógica pura do `Framework`, render do sintetizador, importadores.
- **PlayMode**: integração (input → serviço → view), fluxos de tela, save/load, e o teste de campanha dias 1–10 (fim com **595 xelins**) nas 3 línguas.
- **Golden tests**: valores extraídos do HTML (`Tools/extract`) ficam em `Tests/Golden/*.json`; o teste compara o porte com eles. Nunca editar golden à mão; regenerar pelo script.
- Nomes: `Metodo_Condicao_Resultado` (ex.: `GalleryPrice_CopyOfSoldWindow_Pays60Percent`). Uma classe de teste por classe testada.
- Rodar: `unity test --platform EditMode` e `--platform PlayMode` (ver `unity test --help`). Todos verdes antes de merge.
- Views simples (só ligam UI a serviço) podem ter teste PlayMode de fumaça em vez de unitário.

---

## 12. UI Toolkit

- Uma tela = um `UXML` + `USS` + um controlador C# em `Glasswright.UI` (`OrderNotebookScreen`, `GlassCoScreen`…).
- Tradução do HTML: estrutura DOM → UXML, CSS → USS (variáveis `--gw-*` viram variáveis USS no tema), mantendo nomes de classe do HTML quando ajudar a cruzar (`gw-papel`, `gw-tinta`).
- `PanelSettings` com referência 1600×900 (telas de papel) e 1920×1080 (HUD da bancada), modo *Scale With Screen Size*.
- Desenhos do HTML em SVG/canvas → `VectorImage` ou `generateVisualContent`/`Painter2D`.
- Textos sempre por Localization (binding de `LocalizedString`), fonte por tema (Caveat, Cormorant Garamond, DM Sans) com fallback para a opção "letra de forma".
- Navegação por teclado/gamepad e foco visível em toda tela; legível no Steam Deck (1280×800).
- Camadas de input (o `GWINPUT` do HTML) implementadas num serviço do `Framework` que a UI respeita.

---

## 13. Localização

- Tabelas: `UI`, `Dialogue`, `Letters`, `Tutorial`, `Glass`, `System` (ajustar se necessário).
- Chave = id estável extraído do HTML (hash do `GW_TX`/`textos.json`) + nome legível no comentário da entrada.
- Formatação por Smart Strings; números com cultura da língua (vírgula PT/ES, ponto EN).
- Nenhum texto em textura assada: cartas, mapa e calendário desenham texto em runtime.

---

## 14. Arte (Kenney)

- Modelos Kenney em `Assets/Prototype_Assets/Kenney_<Kit>/`, importados como estão; variações em prefabs/materiais nossos, nunca editando o original.
- `Docs/correspondencia-kenney.md`: tabela estação/objeto do HTML → modelo Kenney (ou procedural), com posição, escala e caixa de clique do HTML.
- Materiais URP próprios em `Art/Materials/`; luz e câmera por cômodo seguem os números do three.js.

---

## 15. Git

- Repositório novo; `Ref/` (HTML, bundle, zips) fica **fora** do repo (`.gitignore`).
- **Sem Git LFS por enquanto.** Binários (modelos, texturas, áudio, fontes, DLLs) entram no Git normal, marcados como `binary` no `.gitattributes`. Reavaliar quando o tamanho do repositório pesar.
- YAML da Unity (`.unity`, `.prefab`, `.asset`, `.meta`…) com `merge=unityyamlmerge`; cada clone configura o driver (ver README).
- Documentos do projeto ficam em `Docs/` (este arquivo, o plano, desvios, glossário); `CLAUDE.md` na raiz.
- `.meta` sempre commitados; Unity com *Visible Meta Files* e *Force Text*.
- **Plugins de terceiros (Feel, DOTween) commitados** nas pastas onde se instalam. Atualização de plugin = commit próprio.
- **Branches, commits, PRs e releases:** seguem o [FLUXO-GIT.md](FLUXO-GIT.md). Resumo: Git flow (`main` só com releases, `develop` com a próxima versão, uma branch por tarefa como `feature/b06-custo-do-vidro`, merge por PR em squash); commits em Conventional Commits com descrição em português e rodapé `Feature: <ID>` (`fix(economy): arredonda o custo do vidro a 0,2 m²`); cada checkpoint de fase vira uma release `v0.x.0`.
- Nunca commitar com testes vermelhos ou erro de compilação.

---

## 16. Definição de pronto (por feature)

- [ ] Testes (EditMode e/ou PlayMode) escritos antes e verdes
- [ ] Números e textos conferidos com o HTML (golden ou print de referência)
- [ ] Funciona com mouse+teclado e gamepad, e roda no Steam Deck
- [ ] Textos via Localization nas 3 línguas
- [ ] Respeita movimento reduzido e opções de acessibilidade relevantes
- [ ] Estado salvo e recarregado corretamente
- [ ] Objetos em prefabs editáveis no Inspector, cena só com instâncias, sem overrides além de transform e referências (ou justificados no PR)
- [ ] `unity recompile` limpo, sem warnings novos
- [ ] Desvio, se houver, registrado em `Docs/desvios.md`
- [ ] Checklist de paridade do plano atualizado (ID marcado)

---

## Histórico

- 04/12/2026 · §1: lacunas do próprio HTML ficam para depois do porte, listadas em `Docs/pos-porte.md`.
- 02/12/2026 · §10: pasta `Prefabs/Sandbox/` para as cenas de teste de sistemas (a primeira é a `Scenes/Sandbox_Input`, checkpoint da Fase 2).
- 02/12/2026 · §8: o save é serializado no `Glasswright.Persistence` (Newtonsoft JSON), já que o `Core` só depende de `Unity.Mathematics`; nomes das propriedades do `GameState` viram contrato do save; Play Mode Controls Settings em `Settings/` (§4).
- 02/12/2026 · nova §10 (Cenas e prefabs): tudo montado no Editor em prefabs editáveis, runtime só instancia prefabs, cena só com instâncias, edições no prefab e não na instância, um dono por prefab/cena por PR. Seções seguintes renumeradas (TDD passa a §11, Definição de pronto a §16).
- 01/12/2026 · plataformas atuais: PC Windows, Steam e Steam Deck (§3); Mobile e Web adiados. Save por plataforma no §8 (Platform Toolkit local no PC e Steam; time com Unity Pro).
- 01/12/2026 · regra de animação em `Docs/ANIMACAO.md` (os 12 princípios de animação aplicados ao projeto, com checklist de PR), referenciada no §6.
- 01/12/2026 · fluxo do Git em `Docs/FLUXO-GIT.md`: Git flow (`main`/`develop`/branches de tarefa) e Conventional Commits em português com rodapé `Feature:`, no lugar das branches por fase.
- 01/12/2026 · Unity alvo passa a ser a 6000.6.11f1 (6.6), a versão do projeto.
- 01/12/2026 · sem Git LFS por enquanto (binários como `binary` no Git normal); documentos movidos para `Docs/` dentro do projeto; demos do Feel e pacotes não usados removidos.
- 01/12/2026 · matemática só com bibliotecas da Unity (`Unity.Mathematics`/`Mathf`); áudio híbrido (receitas assadas em wav no editor + Feel em runtime), substituindo o sintetizador em runtime.
- 01/12/2026 · versão inicial (decisões: Kenney, sintetizador portado, código morto removido, save via Platform Toolkit, repo novo; Feel + DOTween; UI Toolkit; TDD; Unity CLI; código EN/comentários PT; sem DI; plataformas PC/Steam, Mobile, Web; plugins commitados, branch por fase).
