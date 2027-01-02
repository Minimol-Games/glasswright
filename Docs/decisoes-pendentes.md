# Glasswright · Decisões pendentes

Perguntas que pedem uma pessoa, anotadas pelos agentes durante o porte para não parar o trabalho. Cada item diz o que
o HTML faz, as opções e o que o agente fez enquanto isso. Quando alguém decidir, o item sai daqui e a decisão vai para
o lugar certo (plano, convenções ou `desvios.md`).

---

- 26/12/2026 · **Menu inicial** (A11). O HTML abre num menu com Continuar, Novo jogo (3 espaços de save), Modo livre, Opções e
  Créditos. Ele não está no inventário do plano. Opções: (a) portar o menu com os 3 espaços; (b) um menu simples, com
  Continuar e Novo jogo; (c) sem menu. Enquanto isso, o jogo abre direto na casa, continua o único save e **não há como
  começar de novo** pelo jogo.
  Decisão: Portar o menu inicial
- 26/12/2026 · **Nome da empresa e do produto** (A11). O `ProjectSettings` ainda diz `DefaultCompany` e `Standalone`, e a pasta do
  save no PC usa os dois nomes. Trocar depois de distribuir um build faz os saves de quem testou sumirem. Quais nomes
  usar? Enquanto isso, nada foi mudado.
  Decisão: Minimol Games para empresa e GlassWright para o jogo
- 26/12/2026 · **Botões da tela final** (B18). A tela do obrigado do HTML tem "Lista de desejos", que só mostra o aviso "no jogo
  real, abre a página da Steam", e "Cinco perguntas", uma pesquisa cujas respostas ficam só no save. Opções: (a) a lista
  de desejos abre a página da Steam, e falta o endereço dela; (b) também a pesquisa, e falta dizer para onde vão as
  respostas; (c) nenhum dos dois. Enquanto isso, a tela tem só "Continuar no modo livre" e "Voltar à oficina".
  Decisão: Opção C
- 27/12/2026 · **Registro de jogo** (H, `acesso.registro`). O HTML guarda no save, sem nome, o tempo de cada etapa e as ajudas
  usadas, para o jogador exportar um arquivo e mandar a quem testa. Opções: (a) portar o registro e a exportação; (b) usar
  um serviço de estatísticas depois do porte; (c) não ter. Enquanto isso, a opção não aparece e nada é registrado.
  Decisão: Opção C
- 28/12/2026 · **Móveis Kenney na oficina** (C02). Pela decisão 1 do plano, o fogão, as portas, os banquinhos e a mesa da
  oficina são modelos Kenney. Em foto, o fogão parece um fogão de cozinha moderno e a porta tem vidro e maçaneta atuais,
  enquanto o HTML mostra um fogão a lenha de tijolo e uma porta de madeira de 1907. Opções: (a) trocar só o fogão e as
  portas pelas primitivas do HTML; (b) trocar todos os móveis da oficina; (c) manter os Kenney. Enquanto isso, eles
  ficam como estão.
  Decisão: Opção B
- 29/12/2026 · **A letra Georgia das telas de papel** (E01–E09, E13). No HTML, os textos, as abas e os botões do caderno, da
  Glass Co. e das outras telas de papel usam a Georgia instalada no computador. Ela não vem no jogo nem pode ser
  distribuída sem licença, e o porte usa a Cormorant Garamond um pouco maior, que é mais fina e clara mesmo no peso mais
  forte. Opções: (a) incluir a Gelasio, livre (licença OFL) e com as mesmas medidas da Georgia; (b) comprar a licença da
  Georgia; (c) manter a Cormorant. Enquanto isso, fica a Cormorant.
  Decisão: Opção A

## Decididas

- 26/12/2026 · Conquistas de teste (D11, MT09): portar só a regra, disparando o aviso de que a conquista foi adquirida, para
  a Steam poder desbloquear a conquista real no futuro. Em [desvios.md](desvios.md).
- 26/12/2026 · Gestos manuais do caixote (C15): para depois do porte. Em [pos-porte.md](pos-porte.md).
