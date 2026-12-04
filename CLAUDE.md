# Glasswright · instruções para agentes

Porte do jogo HTML (`../Ref/26-nova-demo-v10.3.html`, fora do repositório) para Unity 6.6 (`6000.6.11f1`) + URP.

Siga sempre as convenções do projeto: @Docs/CONVENCOES.md
Plano, inventário de features (IDs) e fases: @Docs/PORTE-UNITY-PLANO.md

Lembretes rápidos:
- Interação com o Editor pelo Unity CLI (carregue a skill `unity-cli`); script de editor só nos casos de CONVENCOES §9.
- Cenas e objetos montados no Editor em prefabs (CONVENCOES §10): runtime só instancia prefabs, cena só com instâncias, edite o prefab e não a instância, confira nos PRs abertos se o prefab/cena já tem dono.
- TDD: teste primeiro, EditMode para o Core, PlayMode para integração.
- Juice com Feel; DOTween só em componente configurável; UI só com UI Toolkit.
- Antes de criar ou ajustar qualquer animação, leia e siga @Docs/ANIMACAO.md (12 princípios + checklist no PR).
- Save só pelo adaptador do Platform Toolkit (`Glasswright.Persistence`).
- Diferença intencional do HTML vai em `Docs/desvios.md`; feature que falta no próprio HTML (ex.: separar o bloco pelo gamepad) não entra no porte: registre em `Docs/pos-porte.md`.
- Código em inglês, comentários/commits em português, citando o ID da feature.
- Git: @Docs/FLUXO-GIT.md (Git flow a partir da `develop`, Conventional Commits com `Feature: <ID>`, PR para tudo; agentes nunca fazem merge, salvo o merge de volta da `main` na `develop` depois de release ou hotfix, que é automático).
