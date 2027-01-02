using System.Collections.Generic;
using Glasswright.Core.Achievements;
using Glasswright.Core.Glass;
using Glasswright.Core.Options;

namespace Glasswright.Core.State
{
    /// <summary>
    /// Estado único do jogo: junta o estado da casa (HTML: <c>de</c>) e o que a casa usa do estado da bancada
    /// (HTML: <c>f.s</c>). Mutado só pelas regras (OrderFlow, DayFlow…); a apresentação só lê.
    /// Fase 1: campos do ciclo das encomendas, agenda, correio e vidro. Os demais entram com as suas features.
    /// </summary>
    public sealed class GameState
    {
        // ---------- tempo ----------

        /// <summary>Dia do jogo, a partir de 1 (f.s.dia).</summary>
        public int Day { get; set; } = 1;

        /// <summary>Batida da agenda (de.beat); null em save antigo, migra pelo número de entregas.</summary>
        public int? Beat { get; set; }

        /// <summary>Hora do dia: 0 manhã, 1 tarde, 2 noite (de.hour).</summary>
        public int Hour { get; set; }

        /// <summary>Segundos de jogo, sem o tempo parado (f.s.tempoDeJogo; ver <see cref="PlayClock"/>).</summary>
        public double PlaySeconds { get; set; }

        /// <summary>A demo terminou: as seis janelas acesas já foram vistas (de.fim).</summary>
        public bool End { get; set; }

        /// <summary>O último postal da Ada, sobre as seis janelas, já foi guardado (flags.gwT7.postalFinal).</summary>
        public bool FinalPostcardRead { get; set; }

        /// <summary>Etapa do tutorial da casa: 0 antes da carta da Ada, 1 depois (de.ftue).</summary>
        public int Ftue { get; set; }

        /// <summary>Bilhetes da Ada já guardados no caderno, por id (de.bil).</summary>
        public List<string> Notes { get; } = new List<string>();

        /// <summary>
        /// Cortes em que o jogador já pegou uma peça com a mão-guia do montar: ela não aparece mais neles, ids do HTML
        /// (f.s.flags.maoGuia).
        /// </summary>
        public HashSet<string> GuideHandCuts { get; } = new HashSet<string>();

        /// <summary>
        /// D10 · as ferramentas que a Ada já apresentou na mesa, por id do HTML, com o uso ou o pulo
        /// (f.s.flags.ftue.ferr).
        /// </summary>
        public Dictionary<string, ToolIntroRecord> ToolIntros { get; } = new Dictionary<string, ToolIntroRecord>();

        /// <summary>E08 · os cartões de ferramenta nova já vistos, por id do HTML (de.ferrCard).</summary>
        public HashSet<string> ToolCardsSeen { get; } = new HashSet<string>();

        /// <summary>D10 · o tutorial de 3 peças do "só montar" já acabou (f.s.flags.ftue.ferr._tut).</summary>
        public bool ToolTutorialDone { get; set; }

        /// <summary>D10 · o objetivo do tutorial de 3 peças já sumiu na primeira peça (f.s.flags.objetivoVisto).</summary>
        public bool ObjectiveSeen { get; set; }

        /// <summary>
        /// D06 · a primeira solda do jogo já passou: as próximas têm todas as juntas (f.s.flags.primeiraSolda, ao
        /// contrário).
        /// </summary>
        public bool FirstSolderDone { get; set; }

        /// <summary>D06 · o tutorial da solda acabou na primeira gota boa (f.s.flags.gwSoldaTut).</summary>
        public bool SolderTutorialDone { get; set; }

        /// <summary>H · o aviso que sugere o baixo consumo já apareceu (f.s.flags.sugeriuBaixoConsumo).</summary>
        public bool LowPowerSuggested { get; set; }

        /// <summary>D11 · os recordes de tempo, pela chave "vitral|corte|peças" (f.s.recordes).</summary>
        public Dictionary<string, TimeRecord> Records { get; } = new Dictionary<string, TimeRecord>();

        /// <summary>D11 · os selos de latão do Desafio, por id do vitral (f.s.selos).</summary>
        public Dictionary<string, SealRecord> Seals { get; } = new Dictionary<string, SealRecord>();

        /// <summary>D11 · o relógio da mesa está escondido (f.s.flags.relogioOculto).</summary>
        public bool ClockHidden { get; set; }

        /// <summary>D11 · os segredos achados, por id do vitral (f.s.segredos).</summary>
        public Dictionary<string, SecretRecord> Secrets { get; } = new Dictionary<string, SecretRecord>();

        /// <summary>D11 · a dica do segredo já apareceu uma vez (f.s.flags.dicaSegredo).</summary>
        public bool SecretHintShown { get; set; }

        /// <summary>
        /// D10 · gestos que o jogador já fez com a mão do gesto acesa ou depois dela: a mão não ensina mais, nomes do HTML
        /// ("limpar", "soldar", "girar"; f.s.flags.maoGesto).
        /// </summary>
        public HashSet<string> GestureHandsDone { get; } = new HashSet<string>();

        /// <summary>Dia em que a janela da encomenda atual foi medida (de.measuredDia).</summary>
        public int? MeasuredDay { get; set; }

        /// <summary>O grau de cada cota medida da encomenda atual, pela chave da cota (de.medG: w, h, n, f, r).</summary>
        public Dictionary<string, MeasureGrade> MeasureGrades { get; } = new Dictionary<string, MeasureGrade>();

        /// <summary>Vitrais que já passaram pela bancada; libera as ferramentas por nível (de.ferrNiv).</summary>
        public int ToolLevel { get; set; }

        /// <summary>Recibos dos pagamentos lidos, por encomenda (de.recibos).</summary>
        public Dictionary<string, int> Receipts { get; } = new Dictionary<string, int>();

        /// <summary>As partes de cada recibo guardado: carta, peças, limpeza e nível (de.recibos[].det).</summary>
        public Dictionary<string, Economy.OrderPayment> ReceiptParts { get; } = new Dictionary<string, Economy.OrderPayment>();

        /// <summary>As cartas avulsas lidas, com o dia da leitura (de.cadCar).</summary>
        public List<KeptLetter> KeptLetters { get; } = new List<KeptLetter>();

        /// <summary>As cartas do caderno sem a marca de nova, pela chave; null antes de ele abrir (de.cadLido).</summary>
        public List<string> LettersSeen { get; set; }

        /// <summary>Cômodos da casa já visitados; Q/E só alternam entre eles (de.visited).</summary>
        public HashSet<string> VisitedRooms { get; } = new HashSet<string>();

        /// <summary>O cartão do Sr. Hale foi lido (de.haleLido).</summary>
        public bool HaleCardRead { get; set; }

        /// <summary>Ferramentas que chegaram no pacote e ainda não foram vistas (de.ferrNova).</summary>
        public List<string> NewTools { get; } = new List<string>();

        // ---------- dinheiro e prestígio ----------

        /// <summary>Xelins na lata (de.coins). O que ainda vem pelo correio fica em <see cref="Pending"/>.</summary>
        public int Coins { get; set; }

        /// <summary>Prestígio acumulado (f.s.prestigio).</summary>
        public int Prestige { get; set; }

        /// <summary>Pagamentos a caminho pelo correio (de.pend).</summary>
        public List<PendingPayment> Pending { get; } = new List<PendingPayment>();

        // ---------- encomendas ----------

        /// <summary>Etapa de cada encomenda que já chegou, na ordem de chegada (de.o).</summary>
        public OrderedStages Orders { get; } = new OrderedStages();

        /// <summary>Registro de cada encomenda na bancada (f.s.encomendas): tamanho, escala, peças.</summary>
        public Dictionary<string, BenchOrderRecord> BenchOrders { get; } = new Dictionary<string, BenchOrderRecord>();

        /// <summary>A encomenda em produção (de.cur).</summary>
        public string CurrentOrder { get; set; }

        /// <summary>Encomenda presencial ("cidade") ou por carta ("carta") (de.kind).</summary>
        public OrderKind CurrentKind { get; set; }

        /// <summary>O último destino escolhido no mapa, onde a lupa abre da próxima vez (de.lastDest; null = a oficina).</summary>
        public string LastDestination { get; set; }

        /// <summary>Progresso da encomenda em produção (de.accepted/measured/built/lit/shipped/installed).</summary>
        public bool Accepted { get; set; }
        public bool Measured { get; set; }
        public bool Built { get; set; }
        public bool Lit { get; set; }
        public bool Shipped { get; set; }
        public bool Installed { get; set; }

        /// <summary>Onde estão os painéis (de.panels).</summary>
        public PanelsLocation Panels { get; set; }

        /// <summary>Dia em que cada encomenda foi despachada (de.desp; o muro dos despachos).</summary>
        public Dictionary<string, int> DispatchDay { get; } = new Dictionary<string, int>();

        // ---------- correio ----------

        /// <summary>Fila do correio da manhã (de.mail); o item [0] é o próximo.</summary>
        public List<MailItem> Mail { get; } = new List<MailItem>();

        /// <summary>A remessa do dia foi toda lida (de.mailDone).</summary>
        public bool MailDone { get; set; }

        /// <summary>Dia da última batida do Sr. Pell; uma por dia (de.gwBatidaDia).</summary>
        public int? PostmanDay { get; set; }

        /// <summary>Agradecimentos das encomendas por carta, esperando o dia seguinte (de.thanksQ).</summary>
        public List<ThanksNote> ThanksQueue { get; } = new List<ThanksNote>();

        /// <summary>Parede de memórias: fotos e cartas (de.wall).</summary>
        public List<WallItem> Wall { get; } = new List<WallItem>();

        /// <summary>Postal da Ada depois da E01 já foi para o correio (de.adaPostal).</summary>
        public bool AdaPostcardSent { get; set; }

        /// <summary>Cartão do Sr. Hale já foi para o correio (de.haleCartao).</summary>
        public bool HaleCardSent { get; set; }

        /// <summary>A pasta da galeria foi liberada (de.galLib).</summary>
        public bool GalleryUnlocked { get; set; }

        /// <summary>Dia da 1ª entrega; a Glass Co. abre na manhã seguinte (de.lojaDia).</summary>
        public int? ShopOpenDay { get; set; }

        // ---------- lençóis ----------

        /// <summary>Lençóis que ainda cobrem cada estação (de.sheets: id → 1 coberto, 0 descoberto).</summary>
        public Dictionary<string, int> Sheets { get; } = new Dictionary<string, int>();

        // ---------- opções que mudam regras ----------

        /// <summary>Como o vidro conta (NV.vidMode: "só montar" desliga; preset Aconchego relaxa).</summary>
        public GlassMode GlassMode { get; set; } = GlassMode.On;

        /// <summary>A economia paga em xelins (f.economia === "moedas"); o preset Purista joga por recordes.</summary>
        public bool EconomyEnabled { get; set; } = true;

        // ---------- jeito de jogar e nível da mesa (D09) ----------

        /// <summary>O jeito de jogar do jogo salvo (HTML: f.s.presetBase).</summary>
        public PlayStyle PlayStyle { get; set; } = PlayStyle.Workshop;

        /// <summary>O nível da mesa (HTML: f.s.mesa).</summary>
        public TableLevel TableLevel { get; set; } = TableLevel.Normal;

        /// <summary>Alguma opção está fora do jeito e da mesa (HTML: f.s.preset === "personalizado").</summary>
        public bool CustomPreset { get; set; }

        /// <summary>
        /// O jeito e a mesa com que as opções tardias foram refeitas pela última vez (HTML: flags.f4.baseAplicada);
        /// null até o primeiro jeito ou mesa aplicados.
        /// </summary>
        public PlayStyle? AppliedPlayStyle { get; set; }

        /// <summary>A mesa de <see cref="AppliedPlayStyle"/>.</summary>
        public TableLevel? AppliedTableLevel { get; set; }

        /// <summary>Opções de ofício e de mesa do jogo salvo: id → valor, ids e valores do HTML (f.s.opcoes).</summary>
        public Dictionary<string, string> Options { get; } = new Dictionary<string, string>();

        /// <summary>H · as teclas de cada ação da bancada, vazio enquanto forem as de fábrica (HTML: s.atalhos).</summary>
        public Dictionary<string, List<string>> Shortcuts { get; } = new Dictionary<string, List<string>>();

        // ---------- vidro ----------

        /// <summary>Vidro na estante, pedido, na charrete e cartas guardadas (de.vid).</summary>
        public GlassState Glass { get; set; }

        // ---------- títulos ----------

        /// <summary>Título novo esperando a Gazeta da manhã seguinte (flags.gwT7.tituloPend).</summary>
        public int? PendingTitleIndex { get; set; }

        /// <summary>Encomenda que rendeu o título novo (flags.gwT7.tituloEid).</summary>
        public string PendingTitleOrder { get; set; }

        /// <summary>Os recortes da Gazeta no caderno, do mais antigo ao mais novo (flags.gwT7.recortes).</summary>
        public List<GazetteCutting> GazetteCuttings { get; } = new List<GazetteCutting>();

        // ---------- galeria de Bath e estante de pranchas ----------

        /// <summary>A prancha da galeria na mesa (de.gal); null se nenhuma.</summary>
        public GalleryBoard ActiveBoard { get; set; }

        /// <summary>Pranchas esperando na estante (de.prs).</summary>
        public List<GalleryBoard> BoardRack { get; } = new List<GalleryBoard>();

        /// <summary>
        /// A mesa de cada prancha da galeria, pela chave dela (HTML: flags.f4.mesas e f.s.livreMesa). A prancha volta da estante
        /// com o que já foi montado.
        /// </summary>
        public Dictionary<string, BenchOrderRecord> GalleryTables { get; } = new Dictionary<string, BenchOrderRecord>();

        /// <summary>Vendas a Bath por vitral|corte|peças → dia (f.s.galJa).</summary>
        public Dictionary<string, int> GallerySold { get; } = new Dictionary<string, int>();

        /// <summary>O dia em que a pasta da galeria foi aberta pela 1ª vez, o do bilhete da Ada (de.galBil).</summary>
        public int? GalleryFolderFirstDay { get; set; }

        /// <summary>Desenhos que já estrearam em Bath (f.s.galVit).</summary>
        public HashSet<string> GalleryShownDesigns { get; } = new HashSet<string>();

        /// <summary>
        /// Os cortes em que cada vitral já foi montado para a galeria, mesmo sem venda (HTML: f.s.livre[vitral][corte]).
        /// </summary>
        public Dictionary<string, HashSet<string>> GalleryCuts { get; } = new Dictionary<string, HashSet<string>>();

        /// <summary>D11 · as conquistas adquiridas, com o dia de cada uma (HTML: f.s.conquistas).</summary>
        public Dictionary<AchievementId, int> Achievements { get; } = new Dictionary<AchievementId, int>();

        /// <summary>Caixotes já despachados para Bath (de.galN).</summary>
        public int GalleryShipments { get; set; }

        // ---------- Glass Co. e ferramentas ----------

        /// <summary>A conta na Glass Co. foi aberta pela 1ª compra de vidro; libera o pedido rápido (de.vidHale).</summary>
        public bool GlassCoAccount { get; set; }

        /// <summary>O livro de pedidos do balcão, ainda não pago: espera a próxima visita (de.lista8).</summary>
        public List<OrderBookLine> OrderBook { get; } = new List<OrderBookLine>();

        /// <summary>Ferramentas compradas (f.s.inventario.itens).</summary>
        public List<string> OwnedTools { get; } = new List<string>();

        /// <summary>Ferramentas pagas que vão no pacote do correio de amanhã (de.pacote).</summary>
        public List<string> Package { get; } = new List<string>();

        /// <summary>Ferramentas que já foram ao correio (de.pacoteMail).</summary>
        public List<string> PackagesMailed { get; } = new List<string>();

        // ---------- livro-caixa, ofício e ócio ----------

        /// <summary>Livro-caixa: cada entrada e saída da lata, até 60 linhas (de.caixa).</summary>
        public List<LedgerEntry> Ledger { get; } = new List<LedgerEntry>();

        /// <summary>Quantas vezes cada etapa foi completada (de.reps).</summary>
        public Dictionary<string, int> StageRepeats { get; } = new Dictionary<string, int>();

        /// <summary>O bilhete da Ada sobre "A casa faz" já foi mostrado (flags.gwT7.bilheteOficio10).</summary>
        public bool CraftNoteShown { get; set; }

        /// <summary>O bilhete da Ada preso no lençol, na manhã do dia 2, já apareceu (flags.gwT7.bilheteLencois).</summary>
        public bool SheetsNoteShown { get; set; }

        /// <summary>A sugestão da 1ª manhã livre já apareceu (de.ocioPrim).</summary>
        public bool IdleFirstShown { get; set; }

        /// <summary>Lembretes de "nada pendente" já mostrados; no máximo 3 no jogo (de.ocioN).</summary>
        public int IdleReminders { get; set; }

        /// <summary>Dia do último lembrete do ócio; um por dia (de.ocioDia).</summary>
        public int? IdleDay { get; set; }

        // ---------- discos ----------

        /// <summary>Discos no gabinete, o da casa primeiro (de.discos.tem).</summary>
        public List<string> OwnedRecords { get; } = new List<string>();

        /// <summary>O disco no prato do gramofone (de.disc e f.s.vitrola.disco); o da casa no jogo novo.</summary>
        public string RecordOnPlatter { get; set; } = "oficina";

        /// <summary>A agulha está no disco (f.s.vitrola.tocando); o jogo novo já começa tocando.</summary>
        public bool RecordPlaying { get; set; } = true;

        /// <summary>Discos pedidos pelo catálogo, a caminho (de.discos.ped).</summary>
        public List<RecordOrder> OrderedRecords { get; } = new List<RecordOrder>();
    }
}
