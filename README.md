# Glasswright

Porte do jogo HTML *Glasswright* (demo v10.3) para Unity 6 + URP. Uma vidraceira em Merrowby, 1907: encomendas de vitrais, a casa em 3D e o quebra-cabeça do vitral na bancada.

- **Especificação:** `../Ref/26-nova-demo-v10.3.html` (fica fora do repositório).
- **Plano e inventário de features (IDs):** [Docs/PORTE-UNITY-PLANO.md](Docs/PORTE-UNITY-PLANO.md).
- **Fluxo do Git (branches, commits, PRs, releases):** [Docs/FLUXO-GIT.md](Docs/FLUXO-GIT.md).
- **Convenções do projeto:** [Docs/CONVENCOES.md](Docs/CONVENCOES.md). Valem para pessoas e agentes.
- **Instruções para agentes:** [CLAUDE.md](CLAUDE.md).

## Requisitos

| Ferramenta | Versão |
|---|---|
| Unity | `6000.6.11f1` (ver `ProjectSettings/ProjectVersion.txt`) |
| Git | 2.40+ |
| Unity CLI | 1.x (opcional, usado pelos agentes e pela automação) |

Plataformas alvo: PC Windows, Steam e Steam Deck. Mobile e Web estão adiados.

## Primeira vez

```powershell
git clone https://github.com/fanzorena-minimol/glasswright.git
```

Depois abra a pasta no Unity Hub (ou `unity open .`) com a versão acima.

### Configuração local recomendada do Git

Rodar uma vez em cada clone (não vai para o repositório):

```powershell
git config core.longpaths true
git config core.autocrlf false
git config core.fscache true
git config feature.manyFiles true
```

**Merge semântico do YAML da Unity (UnityYAMLMerge).** O `.gitattributes` marca cenas, prefabs, assets e `.meta` com `merge=unityyamlmerge`. Aponte o driver para o `UnityYAMLMerge.exe` da sua instalação:

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'<PASTA_DO_EDITOR>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

Sem o driver configurado, o Git faz merge de texto comum nesses arquivos.

## Estrutura

```
Assets/
  _Glasswright/        nosso código e conteúdo (Core, Runtime, Editor, Data, Art, UI, Audio, Tests…)
  Feel/                plugin Feel (MoreMountains), commitado como instalado, sem as demos
  Plugins/Demigiant/   DOTween, commitado como instalado
  Prototype_Assets/    kits Kenney (building, city roads, furniture, modular buildings, prototype)
  Settings/            assets do URP (PC e Mobile)
Packages/              manifest do UPM
ProjectSettings/       configurações do projeto (versionadas)
Docs/                  convenções, plano do porte, fluxo do Git, desvios, glossário
```

A organização interna de `Assets/_Glasswright/` e as regras de dependência entre assemblies estão em `Docs/CONVENCOES.md` §4.

## Git: o que vai e o que não vai

- **Versionado:** `Assets/`, `Packages/`, `ProjectSettings/` e todos os `.meta`.
- **Ignorado:** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, builds, `*.csproj`/`*.sln*` e pastas de IDE (gerados pela Unity).
- **Sem Git LFS por enquanto.** Binários (modelos, texturas, áudio, fontes, DLLs…) entram no Git normal, marcados como `binary` no `.gitattributes`. Veja o arquivo antes de adicionar um tipo novo.
- O Editor usa **Force Text** e **Visible Meta Files**. Não mude isso.

## Fluxo de trabalho

Detalhes em [Docs/FLUXO-GIT.md](Docs/FLUXO-GIT.md).

- **Branches (Git flow):** `main` só com releases; `develop` com a próxima versão; uma branch por tarefa a partir da `develop` (`feature/b06-custo-do-vidro`), com merge por PR em squash.
- **Commits** em [Conventional Commits](https://www.conventionalcommits.org/pt-br/v1.0.0/), descrição em português e rodapé com o ID da feature: `fix(economy): arredonda o custo do vidro a 0,2 m²` + `Feature: B06`.
- **Releases:** cada checkpoint de fase do plano vira uma tag `v0.x.0` na `main`.
- **TDD:** teste antes do código. EditMode para o Core, PlayMode para integração.
- Nunca commitar com testes vermelhos ou erro de compilação.

### Testes

```powershell
unity test . --mode EditMode
unity test . --mode PlayMode
```

## Plugins de terceiros

Feel e DOTween ficam nas pastas onde se instalam e são commitados. Atualizar um plugin é um commit próprio. As licenças deles valem para os arquivos em `Assets/Feel/` e `Assets/Plugins/Demigiant/`.

## Jogar no Editor

- **Jogo de verdade:** abra `Assets/_Glasswright/Scenes/Boot.unity` e dê Play. Ele continua o save ou começa um jogo novo.
- **Só a casa:** `House.unity` aberta direto começa com o estado vazio e não grava nada.
- No Editor o Platform Toolkit guarda o save dentro de `Assets/_Glasswright/Settings/PlayModeControlsSettings.asset`. Não
  commite essa mudança.
