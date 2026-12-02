# Glasswright · Desvios em relação ao HTML

Toda diferença intencional entre o porte e o HTML v10.3 (`../Ref/26-nova-demo-v10.3.html`) entra aqui, com o ID da feature e o motivo (CONVENCOES §1). Desvio que muda o que o jogador vê também vai na seção `## Para o jogador` do PR.

| ID | Desvio | Motivo | Origem |
|---|---|---|---|
| A11 | O save guarda todo o estado, inclusive `de.prs`, `de.desp`, `de.vidHale`, `de.recibos` e as chaves que o HTML deixa fora de `NV.KEYS` | Corrigir a perda de progresso ao recarregar (R5) | Decisão 4 do plano |
| B15 | O livro-caixa guarda o **motivo** de cada linha (`LedgerReason` + ids), não o texto pronto; a UI monta o texto na língua atual | No HTML, trocar a língua deixa as linhas antigas na língua velha | PR do B15 |
| B15 | Cada regra que mexe na lata registra a linha na hora, com o motivo que o HTML inferiria; o HTML confere a lata a cada 0,9 s | Sem relógio no Core. O resultado é o mesmo, salvo duas mudanças dentro de 0,9 s, que o HTML juntaria numa linha | PR do B15 |
| D12 | Nas peças figurativas do clássico, a ordem em que as disposições dos raios são tentadas segue sempre o `sort` "frio" do Chrome (inserção binária) | O HTML embaralha com `sort(() => rnd() - .5)`, e com comparador aleatório o Chrome 158 muda de algoritmo quando o JIT esquenta (depois de milhares de cortes), escolhendo outra disposição para o mesmo vitral e tamanho. Numa sessão de jogo, que abre poucas mesas, vale o frio; o porte fica determinístico. O golden (`extract-cuts.mjs`) fixa o mesmo comportamento e foi conferido contra páginas novas | PR das figuras do D12 |
| D12 | O corte de chumbo não porta o agrupamento da v10 por alvo (`gw10_grupos` sem `v10.fixo`) nem o `ftxA_mergeChumbo` | Código morto na demo (decisão 3): todo desenho com `v10` é fixo (uma peça por região), e o `ftxA_mergeChumbo` só age no V03, que é fixo e nunca chega ao `Wa` | PR do chumbo do D12 |
