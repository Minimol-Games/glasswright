# Glasswright · Desvios em relação ao HTML

Toda diferença intencional entre o porte e o HTML v10.3 (`../Ref/26-nova-demo-v10.3.html`) entra aqui, com o ID da feature e o motivo (CONVENCOES §1). Desvio que muda o que o jogador vê também vai na seção `## Para o jogador` do PR.

| ID | Desvio | Motivo | Origem |
|---|---|---|---|
| A11 | O save guarda todo o estado, inclusive `de.prs`, `de.desp`, `de.vidHale`, `de.recibos` e as chaves que o HTML deixa fora de `NV.KEYS` | Corrigir a perda de progresso ao recarregar (R5) | Decisão 4 do plano |
| B15 | O livro-caixa guarda o **motivo** de cada linha (`LedgerReason` + ids), não o texto pronto; a UI monta o texto na língua atual | No HTML, trocar a língua deixa as linhas antigas na língua velha | PR do B15 |
| B15 | Cada regra que mexe na lata registra a linha na hora, com o motivo que o HTML inferiria; o HTML confere a lata a cada 0,9 s | Sem relógio no Core. O resultado é o mesmo, salvo duas mudanças dentro de 0,9 s, que o HTML juntaria numa linha | PR do B15 |
