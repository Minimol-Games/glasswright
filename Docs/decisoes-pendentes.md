# Glasswright · Decisões pendentes

Perguntas que pedem uma pessoa, anotadas pelos agentes durante o porte para não parar o trabalho. Cada item diz o que
o HTML faz, as opções e o que o agente fez enquanto isso. Quando alguém decidir, o item sai daqui e a decisão vai para
o lugar certo (plano, convenções ou `desvios.md`).

---

## 1. Conquistas de teste (D11, MT09)

**O que o HTML faz.** A v10.3 tem 16 "conquistas de teste" (`Y0`, `G0`, `p.conquistas`): saem do ofício e da história
(entregar a cozinha, montar no corte Pelo chumbo, as encomendas da cidade…), nenhuma de preset, tempo ou pontuação.
Ao salvar, cada uma nova vira um aviso "Conquista de teste: …" (o `d2` com o selo, 3,6 s), fica em `f.s.conquistas`
e vale para todos os espaços de save. A lista completa só aparece no painel de playtest (R01).

**A dúvida.** O nome diz que são de teste, e o plano tira do porte o painel e as notas de dev; mas o aviso aparece
para quem joga. Opções:

1. Portar como estão (regra no Core, aviso na UI, guardadas fora do espaço de save).
2. Portar só a regra, já pensando nas conquistas da Steam (a camada `Platform/`), sem o aviso "de teste".
3. Deixar de fora como ferramenta de playtest e registrar em `pos-porte.md`.

**Enquanto isso.** Nada foi portado; o agente seguiu para a casa (Fase 4).

## 2. Gestos manuais do caixote (C15)

**O que o HTML faz.** A tela da expedição ainda tem os gestos jogados: guardar os painéis, forrar com palha, fechar a
tampa e pregar os 4 pregos no compasso (anel de 600 ms, janela de 150 ms que vira 210 ms depois de dois erros, selo
"pregado no compasso"), pegar o carimbo FRÁGIL e carimbar onde o cursor estiver. Mas desde a v10 C2 `NV.auto("cx")` é
sempre verdadeiro: 0,9 s depois de a tela abrir, a casa toca "Embalar tudo de uma vez" sozinha. Os gestos só aparecem
se o jogador clicar nos painéis antes disso.

**A dúvida.** Pela decisão 3 vale só o comportamento efetivo da v10.3, e por ele os gestos estão mortos. Por outro lado,
o plano lista o martelo no compasso e o carimbo no C15. Opções:

1. Portar só o comportamento efetivo: a casa embala tudo (escolha atual).
2. Portar os gestos também, ligados a uma opção do Ofício para o caixote, como as outras etapas.
3. Deixar os gestos para depois do porte (`pos-porte.md`).

**Enquanto isso.** O `CrateSession` do Core embala tudo de uma vez (`PackAll`); os gestos não foram portados.
