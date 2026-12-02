# Glasswright · Fluxo de trabalho com o Git

Como funcionam branches, commits, pull requests, versões e tags neste repositório. Vale para todos, pessoas e agentes de IA. As regras gerais do projeto estão em [CONVENCOES.md](CONVENCOES.md); o resumo para agentes está no [CLAUDE.md](../CLAUDE.md).

As branches seguem o modelo [Git flow](https://nvie.com/posts/a-successful-git-branching-model/). As mensagens de commit seguem o [Conventional Commits 1.0.0](https://www.conventionalcommits.org/pt-br/v1.0.0/), com a descrição em português.

---

## Sumário

1. [Branches](#1-branches)
2. [Nomes de branch](#2-nomes-de-branch)
3. [Mensagens de commit](#3-mensagens-de-commit)
4. [Pull requests e merge](#4-pull-requests-e-merge)
5. [Versões, releases e hotfixes](#5-versões-releases-e-hotfixes)
6. [Regras do dia a dia](#6-regras-do-dia-a-dia)

---

## 1. Branches

```
main      ──●──────────────●──────────────●──────►   tags v0.1.0, v0.1.1
             \            / \            / \
hotfix/       \          /   \   ●──●───┘   \        hotfix/0.1.1 (a partir da main)
               \        /     \ /            \
develop   ──●──●──●──●──●──────●──●──●──●─────●───►  PR de release sobe, merge de volta desce
             \  /      \  /
feature/      ●●        ●●
```

| Branch           | Vive       | Criada a partir de | Faz merge em                     | O que guarda                                                      |
| ---------------- | ---------- | ------------------ | -------------------------------- | ----------------------------------------------------------------- |
| `main`           | sempre     | —                  | —                                | Só código lançado. Todo commit nela tem tag de versão.            |
| `develop`        | sempre     | `main`             | —                                | A próxima versão. Sempre compila e abre no Editor sem erros.      |
| branch de tarefa | dias       | `develop`          | `develop`                        | Uma tarefa: feature, correção, refatoração, testes, docs ou manutenção. |
| `hotfix/*`       | horas      | `main`             | `main`, depois de volta à `develop` | Correção urgente de uma versão lançada.                        |
| `proto/*`        | à vontade  | `develop`          | nunca                            | Experimentos descartáveis. Nunca entram. Se algo deve ficar, refazer numa branch de tarefa. |

Ninguém faz commit direto na `main` nem na `develop`. Tudo chega a elas por pull request. A única exceção é o merge da `main` de volta na `develop` depois de uma release ([seção 5](#5-versões-releases-e-hotfixes)).

**Fases do porte não são branches.** As fases do [plano](PORTE-UNITY-PLANO.md) (0 a 9) organizam as tarefas; o trabalho de cada fase entra na `develop` tarefa por tarefa. O checkpoint de uma fase vira uma release ([seção 5.1](#51-versões)).

**Plataformas não são branches.** PC, Steam e Steam Deck (e, no futuro, Mobile e Web) saem do mesmo código da `develop`/`main`. Código de plataforma fica na `develop`, atrás de símbolos de compilação (`#if` do símbolo da plataforma) e só na pasta `Platform/` ([CONVENCOES §3](CONVENCOES.md#3-plataformas)). Assim uma correção entra uma vez para todas as plataformas. Configuração específica de loja é um *build profile*, não uma branch.

## 2. Nomes de branch

```
<prefixo>/<id>-<slug>        branch de tarefa com ID do plano (B06, D04…)
<prefixo>/<slug>             branch de tarefa sem ID
hotfix/<versão>              hotfix/0.1.1
proto/<slug>                 proto/vidro-shader
```

- **Prefixo** é o tipo do Conventional Commits da mudança principal ([seção 3.1](#31-tipos)), com uma exceção: `feat` usa o nome do Git flow, `feature/`. Prefixos: `feature/`, `fix/`, `refactor/`, `perf/`, `test/`, `docs/`, `chore/`, `build/`, `ci/`.
- **id** é o ID da feature no [plano](PORTE-UNITY-PLANO.md#1-inventário-de-features), em minúsculas (`b06`, `d04`). Quando a tarefa tiver um card no ClickUp, use o ID do card no lugar (a parte final da URL), para a integração ClickUp ↔ GitHub ligar a branch e o PR ao card.
- **slug** tem de 2 a 5 palavras em minúsculas, separadas por hífen, sem acentos: `feature/b06-custo-do-vidro`. Ele diferencia várias branches da mesma feature (`refactor/d12-cortes-radial`, `refactor/d12-cortes-chumbo`).
- Só letras minúsculas, dígitos, `-`, `.` e uma `/`. Sem espaços, acentos ou `_`.

## 3. Mensagens de commit

```
<tipo>[(<escopo>)][!]: <descrição>

[corpo]

[rodapés]
```

Exemplo:

```
fix(economy): arredonda o custo do vidro a 0,2 m²

O custo usava Math.Round do C#, que arredonda para o par. Agora usa
math.floor(x + 0.5), como o Math.round do JS (HTML: app.js NV.vidCusto).

Feature: B06
```

### 3.1 Tipos

| Tipo       | Usar para                                                                         |
| ---------- | --------------------------------------------------------------------------------- |
| `feat`     | Comportamento novo que o jogador ou quem usa uma ferramenta percebe: features, telas, conteúdo novo. |
| `fix`      | Correção de bug, inclusive de arte ou prefab (colisores, referências quebradas), e valor que não bate com o HTML. |
| `refactor` | Mudança de código que mantém o comportamento: extrair, dividir, renomear, mover.  |
| `perf`     | Mudança feita só para rodar mais rápido ou alocar menos.                          |
| `test`     | Só testes (incluindo golden).                                                     |
| `docs`     | `Docs/`, `CLAUDE.md`, `README.md`, comentários sem mudança de código.             |
| `build`    | Pacotes, `ProjectSettings/`, build profiles, versão da Unity, atualização de plugin (Feel, DOTween). |
| `ci`       | GitHub Actions e outras automações.                                               |
| `chore`    | O resto que não muda comportamento: `.gitignore`, reimportação de assets, limpeza de arquivos não usados. |
| `style`    | Só formatação, sem mudança de código. Raro: não misturar com mudanças reais.      |
| `revert`   | Reverter um commit anterior ([seção 3.4](#34-reverts)).                            |

Escolha o tipo pelo efeito, não pelo arquivo: um ajuste de balanceamento que o jogador sente é `feat` (ou `fix`, quando corrige um valor errado), mesmo que só mexa num ScriptableObject.

### 3.2 Escopo

Opcional. Uma palavra em minúsculas para o sistema, de preferência o nome do módulo ou da área do jogo:

- **Módulos** ([CONVENCOES §4](CONVENCOES.md#4-estrutura-de-pastas-e-assemblies)): `core`, `framework`, `audio`, `persistence`, `ui`, `bench`, `house`, `characters`, `app`, `platform`, `editor`, `data`, `localization`, `art`, `tools`.
- **Sistemas do jogo:** `calendar`, `orders`, `economy`, `glass`, `glassco`, `gallery`, `boards`, `titles`, `input`, `juice`, `music`, `accessibility`, `steam`.

Escopo novo é bem-vindo quando nenhum existente servir; use o termo em inglês do [glossário](CONVENCOES.md#língua). Deixe o escopo de fora quando a mudança atravessa vários sistemas.

### 3.3 Descrição, corpo e rodapés

- **Descrição:** em português, no presente, 3ª pessoa (`adiciona`, `corrige`, `arredonda`, não `adicionado` ou `adicionei`), primeira letra minúscula, sem ponto final. A primeira linha inteira cabe em 72 caracteres.
- **Corpo:** opcional. Separado por uma linha em branco. Diz *por que* e o que mudou no comportamento, não uma lista de arquivos. Quebra em 72 caracteres. Conta portada cita a origem no HTML, como nos comentários de código.
- **Rodapés**, cada um numa linha, depois de uma linha em branco, nesta ordem:
  - `Feature: <ID>` com o ID do plano (`Feature: B06`; várias: `Feature: B06, B07`). Todo commit que mexe numa feature do plano tem este rodapé ([CONVENCOES §1](CONVENCOES.md#1-princípios), item 6).
  - `Refs: CU-<id>` quando o commit pertence a um card do ClickUp. O prefixo `CU-` é o que a integração reconhece.
  - `Closes #<N>` quando o commit (ou o PR em squash) fecha uma issue do GitHub.
  - `BREAKING CHANGE: <o que quebra e o que fazer>` ([seção 3.5](#35-mudanças-que-quebram)).
  - Linhas `Co-Authored-By:` por último.

### 3.4 Reverts

```
revert: fix(economy): arredonda o custo do vidro a 0,2 m²

Reverte o commit a415c556. O arredondamento quebrou o golden do dia 3.

Feature: B06
```

Use `git revert <sha>` e edite a mensagem para essa forma. Nunca reescreva histórico compartilhado para desfazer algo.

### 3.5 Mudanças que quebram

Marque o commit com `!` depois do tipo/escopo e um rodapé `BREAKING CHANGE:` quando ele quebra algo fora do código que toca:

- Saves existentes deixam de carregar, ou o `saveVersion` muda sem migração ([CONVENCOES §8](CONVENCOES.md#8-persistência-platform-toolkit)).
- Um campo serializado é renomeado ou removido sem `[FormerlySerializedAs]`, e prefabs, cenas ou ScriptableObjects perdem valores.
- O formato do JSON extraído (`Data/`) ou dos golden (`Tests/Golden/`) muda e quebra os importadores ou o `Tools/extract`.
- Um item de menu, comando ou ferramenta que as pessoas usam é removido ou renomeado.

```
feat(persistence)!: guarda o estado da casa no GameState

BREAKING CHANGE: saves anteriores a este commit não carregam.
Comece um jogo novo.
```

## 4. Pull requests e merge

### 4.1 Pull requests

- Uma tarefa, uma branch, um PR. Tarefa grande é dividida em vários PRs (várias branches com slugs diferentes).
- **Título:** o cabeçalho Conventional Commits da mudança inteira: `fix(economy): arredonda o custo do vidro a 0,2 m²`. Ele vira o commit na `develop` quando o PR é feito em squash, então segue a [seção 3](#3-mensagens-de-commit).
- **Corpo:** começa com `Closes #N` (se houver issue), `Feature: <ID>` e `Refs: CU-<id>` (se houver card). Depois, o que a mudança precisa explicar e como foi verificada, seguindo a [definição de pronto](CONVENCOES.md#16-definição-de-pronto-por-feature): testes, números conferidos com o HTML, desvio registrado em `Docs/desvios.md`.
- **Cenas e prefabs:** uma seção `## Cenas e prefabs` listando cada cena e prefab que o PR edita e os overrides de instância que não sejam transform ou referência, com o motivo ([CONVENCOES §10](CONVENCOES.md#10-cenas-e-prefabs)). Dois PRs abertos não editam o mesmo arquivo da lista.
- **Para o jogador:** uma seção `## Para o jogador` com uma linha curta, em português e sem termos técnicos, para cada mudança que quem joga vai notar. Vazia quando não houver nada. Ela alimenta as notas da release.
- Abra como rascunho (*draft*) enquanto o trabalho não estiver pronto para revisão.
- Uma pessoa revisa e faz o merge. Ninguém faz merge do próprio PR sem revisão, e agentes nunca fazem merge. **Exceção única:** o merge de volta da `main` na `develop` depois de uma release ou hotfix ([seção 5.3](#53-release), passo 5) é automático: quem faz a release, pessoa ou agente, faz o merge logo depois da tag, sem esperar revisão, porque ele só traz o que já foi revisado no PR de release.

### 4.2 Método de merge

| De                                  | Para      | Método                     | Por quê                                                 |
| ----------------------------------- | --------- | -------------------------- | ------------------------------------------------------- |
| branch de tarefa                    | `develop` | **Squash and merge**       | Um commit Conventional Commits por PR na `develop`.     |
| `develop` (PR de release), `hotfix/*` | `main`  | **Create a merge commit**  | Mantém os PRs da versão, para o merge de volta na `develop` ser limpo. |
| `main` (depois de release ou hotfix) | `develop` | **Create a merge commit** | Traz a tag e os hotfixes de volta ([seção 5](#5-versões-releases-e-hotfixes)). |

Antes do squash, confira a mensagem que o GitHub propõe: o título tem de ser o título do PR, e o corpo deve manter os rodapés `Feature:`, `Refs:` e `Closes`.

Depois do merge, apague a branch (no GitHub e localmente).

### 4.3 Mantendo a branch atualizada

- Antes do primeiro push, faça rebase em `origin/develop` à vontade.
- Depois que a branch foi enviada, traga o trabalho novo da `develop` com `git merge origin/develop`, não com rebase, para ninguém precisar de force-push. O squash tira esses merges da `develop` de qualquer forma.
- Force-push numa branch compartilhada precisa do acordo de todos que a usam. `main` e `develop` nunca recebem force-push.

## 5. Versões, releases e hotfixes

O Git é a fonte da verdade: a versão vem da tag e o histórico de mudanças vem dos PRs. Ninguém digita a versão no Editor.

### 5.1 Versões

[Versionamento semântico](https://semver.org/lang/pt-BR/): `MAJOR.MINOR.PATCH`, calculado pelos commits Conventional Commits na `develop` desde a última tag `v*`:

| Incremento | Quando                                                                            | Exemplo         |
| ---------- | --------------------------------------------------------------------------------- | --------------- |
| `MAJOR`    | Marco de produto (lançamento 1.0). Decidido por uma pessoa.                       | `0.9.3 → 1.0.0` |
| `MINOR`    | Pelo menos um `feat`. Antes da 1.0, também uma mudança que quebra (`!` ou `BREAKING CHANGE:`). | `0.4.2 → 0.5.0` |
| `PATCH`    | Só `fix`, `perf` e os outros tipos.                                               | `0.5.0 → 0.5.1` |

- Durante o porte, **cada checkpoint de fase do [plano](PORTE-UNITY-PLANO.md#3-fases-do-porte) é uma release** `MINOR`: o checkpoint da Fase 1 sai como `v0.2.0`, o da Fase 2 como `v0.3.0`, e assim por diante. Releases intermediárias são possíveis quando houver algo para testar.
- Commits fora do Conventional Commits contam como `PATCH` e vão para a lista *Outros*.
- As tags são anotadas, na `main`, com o nome `v<versão>`: `v0.2.0`. A primeira release cria a tag base `v0.1.0` (Fase 0).
- Não editar **Version** nas Player Settings à mão. Quando houver script de build, ele recebe a versão da tag.

### 5.2 Notas da release

| Notas      | Fonte                                                         | Onde vão         |
| ---------- | ------------------------------------------------------------- | ---------------- |
| Técnicas   | Os títulos dos PRs (assuntos dos commits na `develop`), agrupados por tipo | GitHub Release |
| Jogador    | A seção `## Para o jogador` de cada PR, revisada no PR de release | GitHub Release (e, mais tarde, Steam e lojas) |

As notas para o jogador têm uma linha curta por mudança que alguém que testa vai notar, em português, sem termos técnicos. PR com a seção vazia não acrescenta nada.

### 5.3 Release

Por enquanto o processo é manual. Automatizar (rascunho de release, tag, build, envio à Steam) é uma tarefa `ci` futura; quando existir, esta seção é atualizada.

1. **Abrir o PR de release.** Quando a versão deve sair (checkpoint de fase ou marco), quem cuida da release abre um PR da `develop` para a `main`:

   ```powershell
   gh pr create --base main --head develop --title "release: v<versão>" --body "<notas técnicas e para o jogador>"
   ```

2. **Revisar.** O checkpoint da fase foi cumprido? Testes EditMode e PlayMode verdes? As notas para o jogador estão claras? Algum PR deve ficar de fora?
3. **Merge** com **Create a merge commit**, nunca squash.
4. **Tag e GitHub Release:**

   ```powershell
   git fetch origin
   git tag -a v<versão> origin/main -m "v<versão>"
   git push origin v<versão>
   gh release create v<versão> --title "v<versão>" --notes-file <notas.md>
   ```

5. **Merge de volta (automático):** logo depois da tag e da GitHub Release, abrir um PR da `main` para a `develop` e fazer o merge na hora, com **Create a merge commit**, sem esperar revisão. Vale para pessoas e agentes ([seção 4.1](#41-pull-requests)). Se houver conflito, o merge não é automático: resolver nesse PR e pedir revisão como em qualquer outro.

   ```powershell
   gh pr create --base develop --head main --title "chore: traz a release v<versão> de volta à develop" --body "Merge de volta depois da release v<versão>."
   gh pr merge --merge --subject "chore: traz a release v<versão> de volta à develop"
   ```

### 5.4 Hotfix

1. Criar `hotfix/<próxima versão de patch>` a partir da `main`.
2. Corrigir com commits `fix:` e abrir um PR para a `main`, com a seção `## Para o jogador` preenchida.
3. Merge com **Create a merge commit**, depois tag, GitHub Release e merge de volta na `develop`, como numa release.

### 5.5 Builds e plataformas

Uma base de código, uma versão, uma release para todas as lojas. Uma plataforma é uma **variante de build** da mesma tag, nunca uma branch ([seção 1](#1-branches)): `v0.5.0` na Steam é exatamente o `v0.5.0` do GitHub, com a camada da Steam ligada na hora do build.

| Peça | Onde mora | Como o build escolhe |
| ---- | --------- | -------------------- |
| Código de plataforma (Steam; no futuro mobile e Web) | `Assets/_Glasswright/Runtime/Platform/`, na `develop` | Compilado só com o símbolo da plataforma. O `App` escolhe a implementação pelo símbolo; nenhuma cena muda entre plataformas. |
| Persistência por plataforma | Adaptador em `Glasswright.Persistence` ([CONVENCOES §8](CONVENCOES.md#8-persistência-platform-toolkit)) | Platform Toolkit com a implementação da plataforma; onde faltar, implementação alternativa com a mesma interface. |
| Pacotes (Platform Toolkit e afins) | `Packages/manifest.json`, para todos os builds | Instalados uma vez; só agem quando o build os seleciona. |
| Diferenças de build | Build profiles da Unity | Cada profile define os símbolos da plataforma, sem mudar `ProjectSettings` no repositório. |

**Correções.** Toda correção vai para a `develop` por uma branch de tarefa e PR normais, seja o que for que ela toque. Correção só da Steam usa o escopo `steam`: `fix(steam): mantém o slot de save quando o nome da conta muda`. Ela sai na próxima release, ou num hotfix a partir da `main` ([seção 5.4](#54-hotfix)), e todas as plataformas recebem a mesma tag.

**No Editor** o projeto roda como a plataforma padrão (sem símbolo). Para testar o código de uma plataforma, use um build profile local com o símbolo, ou adicione o símbolo em **Player → Scripting Define Symbols** localmente sem commitar essa mudança.

## 6. Regras do dia a dia

### 6.1 Configuração única por clone

Rode uma vez em cada clone, e de novo depois de instalar uma versão nova da Unity. Os comandos estão no [README](../README.md#configuração-local-recomendada-do-git):

- `core.longpaths true`: alguns caminhos de plugins (Feel) passam do limite do Windows.
- O driver de merge `unityyamlmerge` para os arquivos da Unity listados no `.gitattributes`, apontando para o `UnityYAMLMerge.exe` da versão do Editor em `ProjectSettings/ProjectVersion.txt`.

Sem essa configuração nada quebra: os arquivos da Unity fazem merge como texto comum.

As mensagens de commit ainda não são verificadas automaticamente; quem revisa confere as mensagens e o título do PR.

### 6.2 Conflitos em arquivos da Unity

O UnityYAMLMerge faz merge de cenas, prefabs e outros arquivos YAML da Unity objeto por objeto, então duas pessoas mexendo em objetos ou campos diferentes do mesmo arquivo fazem merge sem conflito. Ele nunca abre janela de merge.

Quando os dois lados mudaram o **mesmo campo**, o merge para com conflito e o arquivo não fica com nenhuma das mudanças (a saída lista cada campo como `Left ... change to` e `Right ... change to`). Não edite à mão:

1. Fique com um lado inteiro: `git checkout --ours -- <arquivo>` (sua branch) ou `git checkout --theirs -- <arquivo>` (a branch que está entrando).
2. Abra o projeto e refaça a mudança do outro lado no Editor (pelo Unity CLI, quando der).
3. `git add <arquivo>` e termine o merge.

### 6.3 Regras

- `git status` e `git diff --stat` antes de todo commit. Commite só os arquivos da tarefa: a Unity mexe em arquivos sem relação (`ProjectSettings/`, assets de fonte, `packages-lock.json`, `.meta`). Desfaça esses com `git checkout -- <caminho>`.
- Todo asset novo vai com o seu `.meta`, e todo asset apagado vai com a remoção do `.meta`.
- Commits pequenos, cada um compilando e com os testes verdes ([CONVENCOES §11](CONVENCOES.md#11-tdd-e-testes)). Código e documentação em commits separados. O teste pode vir no mesmo commit do código que ele cobre, ou antes.
- Nunca commitar `Library/`, `Temp/`, `Logs/`, `UserSettings/`, builds, capturas, logs, segredos ou caminhos locais. O HTML de referência (`Ref/`) fica fora do repositório.
- Uma cena por PR, sempre que possível: conflito em cena custa caro para todo mundo. Combine antes de mexer numa cena que outra pessoa está editando.
- Atualize antes de começar (`git fetch` e crie a branch a partir de `origin/develop`, não de uma `develop` local antiga).
