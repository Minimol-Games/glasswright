using System;
using System.Collections.Generic;
using Glasswright.Core.Calendar;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Content;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Glasswright.UI.House;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    /// <summary>
    /// Composition root da cena da casa (Fase 4, primeira fatia): cria o estado, a navegação entre cômodos, o dono do
    /// clique e o avanço de leitura; entra na loja; portas, Q/E (LB/RB) e Esc (B) trocam de cômodo por corte de câmera.
    /// As telas das estações ainda não existem: ativar uma estação que não é porta não faz nada.
    /// HTML: K0 (L25883), em (L25869), teclado da casa (L26310).
    /// </summary>
    public sealed partial class HouseBootstrap : MonoBehaviour
    {
        [SerializeField] private HouseView _house;
        [SerializeField] private SceneInputDriver _input;
        [SerializeField] private CaptionView _captions;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference _prevRoom;
        [SerializeField] private InputActionReference _nextRoom;
        [SerializeField] private InputActionReference _back;

        [Tooltip("Legenda quando Q/E não têm outro cômodo visitado (HTML: GWf 53f5c46b, com os glifos {0}{1}).")]
        [SerializeField] private LocalizedString _visitedOnly;

        [Tooltip("Legenda ao chacoalhar a lata (HTML: lata.saldo, GWt 7a40a6e8, com o saldo em {0}).")]
        [SerializeField] private LocalizedString _tinBalance;

        [Header("Legendas de perto (HTML: caption das estações zoom)")]
        [Tooltip("Texto já montado, sem tradução própria: {0}. Para legendas feitas de vários pedaços.")]
        [SerializeField] private LocalizedString _plainText;

        [Tooltip("Placa sem encomenda em produção (GWf 360f4265).")]
        [SerializeField] private LocalizedString _signCaption;

        [Tooltip("Placa com encomenda em produção (GWf 2ecd876a).")]
        [SerializeField] private LocalizedString _signCaptionOrder;

        [Tooltip("Linha do vidro pedido, depois da placa (GWt 9a3044ee).")]
        [SerializeField] private LocalizedString _signGlassComing;

        [Tooltip("Data longa do calendário: {0} dia da semana, {1} dia, {2} mês (GWf 6b889531).")]
        [SerializeField] private LocalizedString _calendarDate;

        [Tooltip("Linha da encomenda, depois da data: {0} título (cal.caption S-12, GWf c27670eb).")]
        [SerializeField] private LocalizedString _calendarOrder;

        [Tooltip("Vitrine: {0} a linha da vitrine (GWf e0391919).")]
        [SerializeField] private LocalizedString _windowCaption;

        [Tooltip("A vitrine inteira (T7TX vitr.inteira, GWt 92225cd8).")]
        [SerializeField] private LocalizedString _windowWhole;

        [Tooltip("Frente da foto, começo da legenda (GWt 214ee334).")]
        [SerializeField] private LocalizedString _photoFrontStart;

        [Tooltip("Frente da foto, a palavra no feminino (HTML: GWg agarrado/agarrada).")]
        [SerializeField] private LocalizedString _photoClinging;

        [Tooltip("Frente da foto, fim da citação (GWt 3bacd165).")]
        [SerializeField] private LocalizedString _photoFrontEnd;

        [Tooltip("Frente da foto, a linha pequena (T7TX foto.zoomPosto, GWt f9dc0dd1).")]
        [SerializeField] private LocalizedString _photoBehind;

        [Tooltip("Verso da foto: {0} e {1} na letra da Ada (GWf f6450035).")]
        [SerializeField] private LocalizedString _photoBack;

        [Tooltip("Verso, primeira frase (T7TX foto.verso, GWt b7ec80b0).")]
        [SerializeField] private LocalizedString _photoBackFirst;

        [Tooltip("Verso, segunda frase (T7TX foto.verso3, GWt 275b0a8c).")]
        [SerializeField] private LocalizedString _photoBackSecond;

        [Tooltip("Fogão a lenha (GWt 3cc5d7ed).")]
        [SerializeField] private LocalizedString _stoveCaption;

        [Tooltip("Estante: \"Chegou vidro · \" depois da descarga (GWt e74ca5a2).")]
        [SerializeField] private LocalizedString _rackJustArrived;

        [Tooltip("Estante com o vidro contado (GWVIDTX estante.legenda, GWt 65eaab33).")]
        [SerializeField] private LocalizedString _rackCounted;

        [Tooltip("Estante sem o vidro contado (GWt b47f4eef).")]
        [SerializeField] private LocalizedString _rackStock;

        [Tooltip("O que vem a caminho: {0} lista (GWVIDTX estante.pedido).")]
        [SerializeField] private LocalizedString _rackComing;

        [Tooltip("A frase da Ada sobre os retalhos (GWVIDTX ada.retalhos, GWt dfce7b84).")]
        [SerializeField] private LocalizedString _rackAdaOffcuts;

        [Tooltip("Sem desenho montado ainda (GWVIDTX estante.semMontados, GWt dbf9b3fa).")]
        [SerializeField] private LocalizedString _rackNothingBuilt;

        [Tooltip("Nomes das famílias de vidro, na ordem az, rb, am, vd, cl (GWVIDTX fam.*).")]
        [SerializeField] private LocalizedString[] _glassFamilies = new LocalizedString[5];

        [Tooltip("Charrete com carga: {0} lista (GWf c8f4ba18).")]
        [SerializeField] private LocalizedString _cartCargo;

        [Tooltip("Caixote na carroça (GWt a442a65c).")]
        [SerializeField] private LocalizedString _cartCrate;

        [Tooltip("A carroça leva os caixotes grandes (GWt b774b6bd).")]
        [SerializeField] private LocalizedString _cartDefault;

        [Tooltip("O vidro chega amanhã (GWVIDTX patio.semCarga, GWt 0da996db).")]
        [SerializeField] private LocalizedString _cartGlassTomorrow;

        [Tooltip("A égua espera a charrete (GW3 3ce1ea77 / d46ae5ae / 33afae56).")]
        [SerializeField] private LocalizedString _mareCaption;

        [Tooltip("As falas do carinho na égua, na ordem do HTML (NV.eguaCarinho, F).")]
        [SerializeField] private LocalizedString[] _marePatLines = new LocalizedString[4];

        [Tooltip("O título do muro dos despachos, com o <br> do fim (GWt 51602144).")]
        [SerializeField] private LocalizedString _dispatchWallTitle;

        [Tooltip("O lugar das vendas a Bath (GWt 6b355bf2).")]
        [SerializeField] private LocalizedString _bathGallery;

        [Tooltip("A data curta: {0} dia, {1} mês (HTML: NV.dataTxt(d).curto).")]
        [SerializeField] private LocalizedString _shortDate;

        [Tooltip("O lugar e o vitral de cada encomenda, para o muro dos despachos.")]
        [SerializeField] private OrderPlaceText[] _orderPlaces = new OrderPlaceText[0];

        [Tooltip("O nome de cada vitral (glass.name.*), para o muro dos despachos.")]
        [SerializeField] private StainedGlassNameText[] _stainedGlassNames = new StainedGlassNameText[0];

        [Tooltip("O conteúdo do jogo (encomendas, vidro pedido…), gerado dos dados do HTML.")]
        [SerializeField] private GameContentAsset _content;

        [Header("Correio (C11)")]
        [Tooltip("O papel da carta aberta, dentro da tela do correio.")]
        [SerializeField] private LetterPaperView _letterPaper;

        [Tooltip("A carta da Ada: local e data, saudação, corpo e assinatura (HTML: Ftue.S carta.ada.*).")]
        [SerializeField] private LocalizedString _adaPlace;

        [SerializeField] private LocalizedString _adaGreeting;

        [SerializeField] private LocalizedString _adaBody;

        [SerializeField] private LocalizedString _adaSignature;

        [Tooltip("Legenda depois de guardar a carta da Ada (GWt fd05aef8).")]
        [SerializeField] private LocalizedString _adaLetterKept;

        [Tooltip("O corpo e a assinatura da carta de cada encomenda (HTML: M2[eid].carta, .assinatura).")]
        [SerializeField] private OrderLetterText[] _orderLetters = new OrderLetterText[0];

        [Tooltip("Ficha da carta (HTML: NV.fichaLetter): encomenda por correio, {0} a cidade (59b43090).")]
        [SerializeField] private LocalizedString _cardByPost;

        [Tooltip("Ficha da carta da cidade: {0} o lugar, {1} a forma (703a677c).")]
        [SerializeField] private LocalizedString _cardInTown;

        [Tooltip("Ficha: \"Paga {0} xelins na entrega\" (b1d5eb20).")]
        [SerializeField] private LocalizedString _cardPays;

        [Tooltip("Ficha, vidro (HTML: NV.vidLetter): o título (2362b139).")]
        [SerializeField] private LocalizedString _cardGlassTitle;

        [Tooltip("Ficha, vidro: \"na estante\" (bf5fc117).")]
        [SerializeField] private LocalizedString _cardOnRack;

        [Tooltip("Ficha, vidro: {0} o que falta, {1} o preço na Glass Co. (6d77d37f).")]
        [SerializeField] private LocalizedString _cardShortPrice;

        [Tooltip("Ficha, vidro: tem tudo na estante (c3c0204e).")]
        [SerializeField] private LocalizedString _cardHasEverything;

        [Tooltip("Ficha, vidro no modo tranquilo (a097af55).")]
        [SerializeField] private LocalizedString _cardRelaxed;

        [Tooltip("A cor de cada família, na ordem az, rb, am, vd, cl (HTML: NV.FAMCOR).")]
        [SerializeField] private Color[] _glassFamilyColors = new Color[5];

        [Tooltip("Os carimbos das cartas por chave, com {0} a data (HTML: GWcarimbos).")]
        [SerializeField] private PostmarkText[] _postmarks = new PostmarkText[0];

        [Tooltip("O papel que vem junto da carta de encomenda, dentro da tela do correio (HTML: attP).")]
        [SerializeField] private AttachmentPaperView _attachmentPaper;

        [Tooltip("A planta azul das encomendas por correio, dentro da tela do correio (HTML: attL).")]
        [SerializeField] private PlanPaperView _planPaper;

        [Tooltip("O postal da Ada, dentro da tela do correio (HTML: S, drawPostal).")]
        [SerializeField] private PostcardPaperView _postcardPaper;

        [Header("Maço de pagamento (C11)")]
        [Tooltip("O banner da casa (HTML: #banner, Oe.banner).")]
        [SerializeField] private BannerView _banner;

        [Tooltip("Título do maço: um bilhete junto com as moedas (GWt d86c77d8).")]
        [SerializeField] private LocalizedString _paymentTitle;

        [Tooltip("Título do maço só da galeria: Vale postal · Galeria Pembroke (GWt 3b18270b).")]
        [SerializeField] private LocalizedString _galleryVoucherTitle;

        [Tooltip("O valor do banner: {0} o total, {1} \" · \" e os nomes das janelas (GWf 3760e76a, sem o HTML).")]
        [SerializeField] private LocalizedString _paymentTotal;

        [Tooltip("O botão do maço: Guardar na lata (GWt 1263b3d9).")]
        [SerializeField] private LocalizedString _paymentKeep;

        [Tooltip("O bilhete de cada cliente junto das moedas, com {0} o total (NV.RECIBO).")]
        [SerializeField] private OrderTitleText[] _receipts = new OrderTitleText[0];

        [Header("Virar o dia pela placa (C01, C18, E12; HTML: NV.vidCloseDay → NV.virarDia)")]
        [SerializeField] private DayCardView _dayCard;

        [Tooltip("A ação da placa: \"Virar a placa: Fechado\" (placa.verbo, GWt 5f162df3).")]
        [SerializeField] private LocalizedString _actCloseDay;

        [Tooltip("A confirmação da casa (HTML: NV.conf, #gwConf).")]
        [SerializeField] private ConfirmView _confirm;

        [Tooltip("A ação da placa antes da primeira entrega: \"Olhar\" (agenda.virar_a_folha.verbo_olhar, GWt 30fc6a99).")]
        [SerializeField] private LocalizedString _actLook;

        [Tooltip("\"A Lucy espera a janela. A folha só vira depois da primeira entrega.\" (GWt 5c0e8cfb).")]
        [SerializeField] private LocalizedString _turnLocked;

        [Tooltip("As frases da confirmação, na ordem de DayTurnMessage: 3c911d76, fff02e1c, 675e2fc0, ca98c69e, 51e9a325, b3fb3bd3, c7cd7769.")]
        [SerializeField] private LocalizedString[] _turnMessages = new LocalizedString[0];

        [Tooltip("\" O que está na mesa fica na mesa.\" (agenda.virar_a_folha.acrescimo_mesa, GWt cf96d8e0).")]
        [SerializeField] private LocalizedString _turnTableNote;

        [Tooltip("\"A caminho: {0}\" (agenda.calendario.a_caminho; no HTML só em português).")]
        [SerializeField] private LocalizedString _turnLater;

        [Tooltip("Os botões: Virar a folha (56a87f5f), Ainda não (bb05a970), Ver as cartas (7314d8a5), Ir ao pátio (9e231a8f), Ver no caderno (c97f5a4c), Virar mesmo assim (368034be).")]
        [SerializeField] private LocalizedString[] _turnButtons = new LocalizedString[0];

        [Tooltip("Os itens a caminho: vidro (a8244a66), pacote (31290564), disco · {0}, vale de {0} · {1} (0904cd4c), vale da Galeria Pembroke · {0} (61479903), amanhã.")]
        [SerializeField] private LocalizedString[] _arrivingTexts = new LocalizedString[0];

        [Header("Canto do HUD (E10; HTML: #gwHud)")]
        [SerializeField] private HudStatusView _status;

        [Tooltip("O \" xelins\" depois do saldo (HTML: #gwCoins b:after, só em português).")]
        [SerializeField] private LocalizedString _statusUnit;

        [Header("Pausa da casa (E11; HTML: #gwPause, NV.pause)")]
        [SerializeField] private PauseView _pause;

        [Tooltip("Título da pausa e texto da pílula (GW_DOM \"Pausa\").")]
        [SerializeField] private LocalizedString _pauseTitle;

        [Tooltip("Botões: Continuar (b8cb6f8b), Caderno (0e9b4b54), Arrumar a oficina (981997d8), Controles (GW_DOM).")]
        [SerializeField] private LocalizedString[] _pauseButtons = new LocalizedString[0];

        [Tooltip("Linha de estado: {0} saldo (GWf 19083f42, sem o HTML), {1} nome na cidade (GWf deab4fb6).")]
        [SerializeField] private LocalizedString[] _pauseMeta = new LocalizedString[0];

        [Tooltip("Os títulos da cidade, do Aprendiz ao Mestre da catedral (f2.titulos[].nome).")]
        [SerializeField] private LocalizedString[] _titleNames = new LocalizedString[0];

        [Tooltip("\"Sair é seguro. O jogo salva sozinho.\" (GW_DOM).")]
        [SerializeField] private LocalizedString _pauseSafe;

        [Tooltip("A ajuda das teclas que o Controles abre (#gwHelp, GW_DOM), em rich text.")]
        [SerializeField] private LocalizedString _pauseHelp;

        [Tooltip("Legenda depois de arrumar a oficina (GWt a1ed607e).")]
        [SerializeField] private LocalizedString _pauseTidied;

        [Header("Painel do calendário (E12; HTML: NV.calPainel)")]
        [Tooltip("Cabeçalhos e linhas: Hoje (ba008427), A caminho (8683f137), Nada a caminho. (c426f66b), Na mesa: {0} · {1} (2a46af81), Dia livre (a7929376), Virar a folha (56a87f5f), Fechar (7b2006fd).")]
        [SerializeField] private LocalizedString[] _panelTexts = new LocalizedString[0];

        [Tooltip("O selo de cada item a caminho, na ordem de ArrivingKind (no HTML, a chave em português: vidro, pacote, disco, vale).")]
        [SerializeField] private LocalizedString[] _panelItemKinds = new LocalizedString[0];

        [Tooltip("Conteúdo e quando: {0} de {1} (vidro), Amanhã cedo · no seu pátio (a768a972), Amanhã cedo, com o correio (a9964f70), Chega {0} (disco), de {0} (vale).")]
        [SerializeField] private LocalizedString[] _panelItemTexts = new LocalizedString[0];

        [Tooltip("As famílias da prancheta, na ordem az, rb, am, vd, cl: Azuis, Rubis, Âmbares, Verdes, Claros (GWL8TX estante.prancheta.familias).")]
        [SerializeField] private LocalizedString[] _panelFamilies = new LocalizedString[0];

        [Tooltip("A etapa curta de cada NextStepKind, na ordem do enum (HTML: NV.proximoPasso().curto).")]
        [SerializeField] private LocalizedString[] _stepNames = new LocalizedString[0];

        [Tooltip("A linha do correio no cartão: \"No correio: {0}\" (agenda.correio.prefixo, GWt ec7e10c0).")]
        [SerializeField] private LocalizedString _dayCardMail;

        [Tooltip("\"No pátio: a charrete do Sr. Tobin\" (agenda.correio.patio, GWt 36eecc27).")]
        [SerializeField] private LocalizedString _dayCardYard;

        [Tooltip("As palavras de cada grupo do correio, um e vários, na ordem de DayCardMail (HTML: cartaoDia, rot).")]
        [SerializeField] private LocalizedString[] _dayCardMailWords = new LocalizedString[0];

        [Tooltip("As frases da segunda depois do fim de semana (HTML: NV.FDS): f6cdbc77, 8400314b, f3c83a84.")]
        [SerializeField] private LocalizedString[] _weekendLines = new LocalizedString[0];

        [Tooltip("A dica de toque do cartão: \"clique para seguir\" (GWDLG.legenda, GWt 55182567).")]
        [SerializeField] private LocalizedString _dayCardTap;

        [Tooltip("A legenda da manhã, na ordem de MorningCaption: 2fd7d2d0, a99a7aee, c3712748 (NV.manhaLegenda).")]
        [SerializeField] private LocalizedString[] _morningCaptions = new LocalizedString[0];

        [Tooltip("A manhã com a charrete no pátio: \"A charrete chegou ao pátio: descarregue o vidro.\" (GWt e85db051).")]
        [SerializeField] private LocalizedString _morningGlass;

        [Header("Estações que só respondem com legenda (C01–C03, HTML: q_ e Mw)")]
        [Tooltip("Um texto por StationBlock, na ordem do enum a partir de NothingOutside: f21e1fe6, 19d98369, 03885f94, "
            + "0a193a2f, 130f7dc5, 6a7e512f, 9a65dfef, dec5332a, b74bd37b. Os de {0} recebem o lugar da encomenda.")]
        [SerializeField] private LocalizedString[] _blockTexts = new LocalizedString[0];

        [Tooltip("Um verbo por StationVerb, na ordem do enum a partir de PullSheet: e1a7a0e3, 88dfa79d, 1989a272, 71270b3b "
            + "(HTML: GWverboCasa).")]
        [SerializeField] private LocalizedString[] _verbTexts = new LocalizedString[0];

        [Tooltip("A etiqueta da estação em foco, uma por StationLabel a partir de PullSheet: 66e4baf0, ee9f58b3, be05d51f, "
            + "7555704d, f518a07a, f4b69b75, 0a08744f (HTML: st.dyn, GW.benchLabel).")]
        [SerializeField] private LocalizedString[] _labelTexts = new LocalizedString[0];

        [Tooltip("O \"Porta\" na frente do nome das passagens (9515b8f4).")]
        [SerializeField] private LocalizedString _doorTag;

        [Tooltip("O lugar de cada encomenda presencial (HTML: NV.lugar): E01, E02, E05.")]
        [SerializeField] private MailNameText[] _placeNames = new MailNameText[0];

        [Header("Pílulas de controle e botão de voltar (A08, HTML: If → Z0, #back)")]
        [SerializeField] private HudControlsView _controls;

        [Tooltip("O nome de cada cômodo, para a pílula e o botão de voltar (HTML: Ih).")]
        [SerializeField] private MailNameText[] _roomNames = new MailNameText[0];

        [Tooltip("\"{0}{1} Cômodos\" (GWf ad2d9d86); os glifos vão nas teclas da pílula.")]
        [SerializeField] private LocalizedString _pillRooms;

        [Tooltip("\"{0} Voltar\" de perto (GWf f67b8c65).")]
        [SerializeField] private LocalizedString _pillBack;

        [Tooltip("\"{0} Carinho\" nas estações de fazer carinho (GWf 6b1010bc).")]
        [SerializeField] private LocalizedString _pillPet;

        [Tooltip("\"Voltar\" do botão de voltar de perto (GWt 6da1db5a).")]
        [SerializeField] private LocalizedString _backButton;

        [Tooltip("A ação da lata: \"Chacoalhar\" (GWt c14b814b).")]
        [SerializeField] private LocalizedString _actShake;

        [Tooltip("A ação do retrato: \"Virar o retrato\" (GWt 5da8c73e).")]
        [SerializeField] private LocalizedString _actTurnPhoto;

        [Tooltip("A ação do retrato virado: \"Desvirar o retrato\" (GWt 6cffa40f).")]
        [SerializeField] private LocalizedString _actTurnPhotoBack;

        [Tooltip("A ação do quadro: \"Aceitar a encomenda\" (carta.btnAceitar, GWt 901e43b2).")]
        [SerializeField] private LocalizedString _actAccept;

        [Tooltip("A ação da estante de vidro: \"Ver o registro da estante\" (NV.t6EstLabel, GWt 02bafc96).")]
        [SerializeField] private LocalizedString _actRack;

        [Tooltip("A ação do fogão: \"Esquentar a chaleira\" (GWt 45a9eb45).")]
        [SerializeField] private LocalizedString _actKettle;

        [Tooltip("A chaleira no fogão: \"A água canta no fogão. …\" (GWchaleira, GWt df4be6d2).")]
        [SerializeField] private LocalizedString _kettle;

        [Tooltip("O carinho no gato: \"Rrrrr… pequeno prazer, sem recompensa.\" (j_, GWt 62f19ffe).")]
        [SerializeField] private LocalizedString _catPet;

        [Header("Dica da mesa do correio (C11, HTML: correio hint(n))")]
        [Tooltip("Uma por MailDeskHint, na ordem do enum (None fica vazio). As de {0} recebem o glifo do botão A.")]
        [SerializeField] private LocalizedString[] _mailHints = new LocalizedString[0];

        [Tooltip("O fim da dica do disco amarrado: \": puxe a ponta do barbante\" (GWt f9c41854).")]
        [SerializeField] private LocalizedString _mailHintRecordSuffix;

        [Tooltip("O glifo do botão A no teclado e no mouse (GWGLIF: Enter).")]
        [SerializeField] private LocalizedString _glyphAKeyboard;

        [Tooltip("O glifo do botão A no gamepad (GWGLIF: A).")]
        [SerializeField] private LocalizedString _glyphAPad;

        [Header("Pacote da Glass Co. e disco (C11)")]
        [Tooltip("O título do banner do pacote e do disco: Chegou o pacote (GWt c67db653).")]
        [SerializeField] private LocalizedString _parcelTitle;

        [Tooltip("{0} as ferramentas · da Merrowby Glass Co., para a prateleira da oficina (GWt a799410e).")]
        [SerializeField] private LocalizedString _packageLine;

        [Tooltip("A legenda do pacote, em itálico (GWt fda53e20).")]
        [SerializeField] private LocalizedString _packageCaption;

        [Tooltip("{0} o disco · do Anjo Escrevente… (GWt d5d1928a).")]
        [SerializeField] private LocalizedString _recordOne;

        [Tooltip("{0} os discos · do Anjo Escrevente… (GWt 54bb4089).")]
        [SerializeField] private LocalizedString _recordMany;

        [Tooltip("O bilhete da firma, em itálico e entre aspas (GWt 77cd211e).")]
        [SerializeField] private LocalizedString _recordNote;

        [Tooltip("O botão do pacote e do disco: Guardar (GWt a0b626d6).")]
        [SerializeField] private LocalizedString _parcelKeep;

        [Tooltip("O nome de cada ferramenta da Glass Co. (f2.loja[].nome).")]
        [SerializeField] private MailNameText[] _toolNames = new MailNameText[0];

        [Tooltip("O título de cada disco (NV.DISCOS[].titulo).")]
        [SerializeField] private MailNameText[] _recordNames = new MailNameText[0];

        [Header("Postal da Ada (C11)")]
        [Tooltip("O começo do texto do postal (Ftue.S postal.texto, a parte comum).")]
        [SerializeField] private LocalizedString _postcardText;

        [Tooltip("O fim do texto no jeito Aconchego: os presentes na vitrine (postal.texto com rel).")]
        [SerializeField] private LocalizedString _postcardGifts;

        [Tooltip("O fim do texto nos outros jeitos: a prateleira de ferramentas e os xelins (postal.texto sem rel).")]
        [SerializeField] private LocalizedString _postcardTools;

        [Tooltip("O endereço no verso: Oficina de vitrais (GWt e669f750).")]
        [SerializeField] private LocalizedString _postcardWorkshop;

        [Tooltip("O porte no pé do verso: Cartão-postal: meio penny. (GWt b4d75cc5).")]
        [SerializeField] private LocalizedString _postcardPostage;

        [Tooltip("O carimbo de Paris, com {0} a data (GWcarimbos.ada).")]
        [SerializeField] private LocalizedString _postcardPostmark;

        [Tooltip("Legenda ao virar o postal (GWt 59e31744).")]
        [SerializeField] private LocalizedString _postcardTurned;

        [Tooltip("Legenda ao guardar o postal (GWt f15494a7).")]
        [SerializeField] private LocalizedString _postcardKept;

        [Tooltip("Os textos da planta de cada encomenda por correio (HTML: gwTx(\"planta\", eid)).")]
        [SerializeField] private PlanText[] _plans = new PlanText[0];

        [Tooltip("Os rótulos da planta (HTML: gwT plantaCab, vao, caixilho, chumboH, vidro, moldura, massa, obra, local, des, data, escala).")]
        [SerializeField] private LocalizedString _planHeader;

        [SerializeField] private LocalizedString _planOpening;
        [SerializeField] private LocalizedString _planFrameDetail;
        [SerializeField] private LocalizedString _planLead;
        [SerializeField] private LocalizedString _planGlass;
        [SerializeField] private LocalizedString _planFrame;
        [SerializeField] private LocalizedString _planPutty;
        [SerializeField] private LocalizedString _planWorkLabel;
        [SerializeField] private LocalizedString _planPlaceLabel;
        [SerializeField] private LocalizedString _planDrawerLabel;
        [SerializeField] private LocalizedString _planDateLabel;
        [SerializeField] private LocalizedString _planScale;

        [Tooltip("O verbo da planta: ver e voltar (HTML: GWt ed57e55f, a1e9297e).")]
        [SerializeField] private LocalizedString _seePlanVerb;

        [SerializeField] private LocalizedString _backToLetterVerb;

        [Tooltip("Os desenhos dos vitrais, para a silhueta do esboço (HTML: Z2[vitral].silhueta).")]
        [SerializeField] private StainedGlassCatalog _stainedGlassCatalog;

        [Tooltip("O bilhete do Davy: as duas linhas e a legenda (HTML: drawDavy, GWt abdb77ac, 5fe66f4f, 40037479).")]
        [SerializeField] private LocalizedString _davyLine1;

        [SerializeField] private LocalizedString _davyLine2;

        [SerializeField] private LocalizedString _davyCaption;

        [Tooltip("Título do esboço, com {0} = primeiro nome do cliente (HTML: drawSketch, GWf 6e15604d).")]
        [SerializeField] private LocalizedString _sketchTitle;

        [Tooltip("As cartas avulsas (HTML: NV.carta).")]
        [SerializeField] private LooseLetterText[] _looseLetters = new LooseLetterText[0];

        [Tooltip("O corpo da notícia de Bath depois de uma venda à galeria (HTML: corpo_se_despachou).")]
        [SerializeField] private LocalizedString _bathSentBody;

        [Tooltip("Os agradecimentos das encomendas (HTML: NV.tx(\"agradece\", eid), GWagr).")]
        [SerializeField] private ThanksLetterText[] _thanksLetters = new ThanksLetterText[0];

        [Tooltip("Local da carta de encomenda da cidade: {0} a data curta (GWf bd0d84a6).")]
        [SerializeField] private LocalizedString _letterPlaceTown;

        [Tooltip("Local da carta de encomenda por correio: {0} a cidade, {1} a data curta (HTML: `${cidade}, ${d.curto} de 1907`).")]
        [SerializeField] private LocalizedString _letterPlaceCity;

        [Tooltip("Encomenda da cidade aceita: {0} o primeiro nome (GWf 7a13a12f).")]
        [SerializeField] private LocalizedString _orderAcceptedKept;

        [Tooltip("Aviso do aceite sem vidro com a Glass Co. aberta: {0} a lista (HTML: 12785023).")]
        [SerializeField] private LocalizedString _acceptShortGlassOpen;

        [Tooltip("Aviso do aceite sem vidro com a Glass Co. fechada: {0} a lista, {1} o motivo (HTML: 7ba13645).")]
        [SerializeField] private LocalizedString _acceptShortGlassClosed;

        [Tooltip("Motivos da Glass Co. fechada (HTML: NV.lojaMotivo): cartão do Hale no correio (4faa821a).")]
        [SerializeField] private LocalizedString _glassCoClosedHalesCard;

        [Tooltip("Abre amanhã (cec51810).")]
        [SerializeField] private LocalizedString _glassCoClosedTomorrow;

        [Tooltip("Abre amanhã, dito numa sexta: \"segunda\" (cec51810 com o NV.fds).")]
        [SerializeField] private LocalizedString _glassCoClosedMonday;

        [Tooltip("Só depois da primeira entrega (90aae023).")]
        [SerializeField] private LocalizedString _glassCoClosedFirstDelivery;

        [Tooltip("Encomenda por correio aceita: {0} a cidade (GWf 25f50fdc).")]
        [SerializeField] private LocalizedString _orderAcceptedByPostKept;

        [Tooltip("O bilhete da Ada na legenda: {0} o texto (GWf 9e08b7ed, NV.vidAda).")]
        [SerializeField] private LocalizedString _adaNote;

        [Tooltip("O bilhete da Ada sobre comprar vidro, com a E03 (GWt 0002650b, ada.vidroE03).")]
        [SerializeField] private LocalizedString _adaGlassE03;

        [Tooltip("Encomenda guardada no quadro, com vidro (GWt 9829b172).")]
        [SerializeField] private LocalizedString _orderGuardedKept;

        [Tooltip("Encomenda guardada sem vidro: {0} o que falta (quadro.guardada, GWt b84873f1).")]
        [SerializeField] private LocalizedString _orderGuardedShortKept;

        [Tooltip("A Glass Co. fica no mapa, depois da guarda sem vidro (GWt fe19a097).")]
        [SerializeField] private LocalizedString _glassCoOnTheMap;

        [Tooltip("Carta avulsa guardada no caderno (GWt 46b8a02f).")]
        [SerializeField] private LocalizedString _letterKept;

        [Tooltip("Agradecimento na parede: {0} a cidade (GWf dfe162bf).")]
        [SerializeField] private LocalizedString _thanksKept;

        [Tooltip("Encomenda presa no quadro: {0} cliente, {1} título (GWf 08c65534).")]
        [SerializeField] private LocalizedString _boardPinned;

        [Tooltip("Carta guardada com vidro: o vidro chegou (GWVIDTX quadro.pronta, GWt d29ed438).")]
        [SerializeField] private LocalizedString _boardReady;

        [Tooltip("Carta guardada sem vidro: {0} o que falta (GWVIDTX quadro.guardada, GWt b84873f1).")]
        [SerializeField] private LocalizedString _boardGuarded;

        [Tooltip("A charrete está no pátio (GWt d428a0e8).")]
        [SerializeField] private LocalizedString _boardCartInYard;

        [Tooltip("O vidro está a caminho (GWt 7a07d1e9).")]
        [SerializeField] private LocalizedString _boardGlassComing;

        [Tooltip("Compre na Glass Co. (GWt 6abb1ae6).")]
        [SerializeField] private LocalizedString _boardBuyGlass;

        [Tooltip("Quadro vazio depois de entregas: {0} as janelas entregues (GWVIDTX quadro.vazioAcao, GWt 08fd79c3).")]
        [SerializeField] private LocalizedString _boardDelivered;

        [Tooltip("Uma janela entregue (GWt c1bf581b).")]
        [SerializeField] private LocalizedString _boardDeliveredOne;

        [Tooltip("{0} janelas entregues (GWf 0a4120dc).")]
        [SerializeField] private LocalizedString _boardDeliveredMany;

        [Tooltip("Os números por extenso de dois a seis, na ordem (GWt 0554de0a…ed8a7983).")]
        [SerializeField] private LocalizedString[] _boardNumbers = new LocalizedString[5];

        [Tooltip("Carta por correio aceita no quadro: {0} a cidade (GWf 57c4e822).")]
        [SerializeField] private LocalizedString _boardAcceptedLetter;

        [Tooltip("Encomenda presencial aceita no quadro: {0} o primeiro nome do cliente (GWf 425f8b0e).")]
        [SerializeField] private LocalizedString _boardAcceptedCity;

        [Tooltip("Quadro vazio (GWt f44417a8).")]
        [SerializeField] private LocalizedString _boardEmpty;

        [Tooltip("Desenho antes da medida: {0} título, {1} e {2} o primeiro nome do cliente (GWf fea65933).")]
        [SerializeField] private LocalizedString _drawingNotMeasured;

        [Tooltip("Desenho com a medida: {0} título, {1} a medida, {2} quem mandou a medida (GWf 7a9bddc8).")]
        [SerializeField] private LocalizedString _drawingMeasured;

        [Tooltip("Medida enviada por {0} o cliente (GWf 97056a0b).")]
        [SerializeField] private LocalizedString _drawingSentBy;

        [Tooltip("Prancheta vazia (GWt aaa56e91).")]
        [SerializeField] private LocalizedString _drawingEmpty;

        [Tooltip("Arco pleno, arco abatido e ogiva, a 1ª parte de NV.arcoNome (GWt 4fd7e574, GWf 4a8a1ac9, ad8d975b).")]
        [SerializeField] private LocalizedString[] _archNames = new LocalizedString[3];

        [Tooltip("Dias da semana, de domingo a sábado (HTML: NV.semana).")]
        [SerializeField] private LocalizedString[] _weekdays = new LocalizedString[7];

        [Tooltip("Meses, de janeiro a dezembro (HTML: NV.meses).")]
        [SerializeField] private LocalizedString[] _months = new LocalizedString[12];

        [Tooltip("Títulos das encomendas (HTML: M2[eid].titulo).")]
        [SerializeField] private OrderTitleText[] _orderTitles = new OrderTitleText[0];

        [Tooltip("Cômodo em que o jogo começa (HTML: a casa abre na loja da frente).")]
        [SerializeField] private string _startRoom = RoomIds.Shop;

        internal GameState State { get; private set; }

        /// <summary>O conteúdo do jogo ligado no Inspector.</summary>
        internal GameContentAsset Content => _content;

        internal RoomNavigation Navigation { get; private set; }

        internal InputOwner Owner { get; private set; }

        /// <summary>O banner da casa (para os testes).</summary>
        internal BannerView Banner => _banner;

        /// <summary>A legenda, o verbo e a dica no alto da tela (para os testes).</summary>
        internal CaptionView Captions => _captions;

        internal BenchBackView BenchBack => _benchBack;

        internal ReadingAdvance Reading { get; private set; }

        internal HouseView House => _house;

        internal SceneInputDriver Input => _input;

        private void Awake()
        {
            State = TakeSavedState();
            ApplyShortcuts();
            StartAchievements();
            Navigation = new RoomNavigation(State);
            Owner = new InputOwner();
            Reading = new ReadingAdvance();

            _input.Init(Owner, Reading, new List<Hotspot>());
            _captions.Init(Reading, _input);
            _input.FocusChanged += _ => SyncFocusLabel();
            InitCharacters();
            _input.SetOffRule(IsOff);
            foreach (var room in _house.Rooms)
            foreach (var h in room.Hotspots)
                h.Activated += OnActivated;
            foreach (var screen in _house.Screens)
            foreach (var h in screen.Hotspots)
                h.Activated += OnActivated;

            _house.SetHour(State.Hour);
            if (_status != null)
            {
                _status.DateClicked += OnDateClicked;
                _status.PauseClicked += OpenPause;
                _status.SetPauseText(Text(_pauseTitle));
            }
            Navigation.RoomChanged += OnRoomChanged;
            Navigation.ScreenOpened += OnScreenOpened;
            Navigation.Enter(_startRoom);
        }

        private void OnDestroy()
        {
            DisposeSave();
            DisposeDisplay();
            DisposeLegibility();
            DisposeInstall();
            DisposeMemories();
            if (_status != null)
            {
                _status.DateClicked -= OnDateClicked;
                _status.PauseClicked -= OpenPause;
            }
            if (Navigation != null)
            {
                Navigation.RoomChanged -= OnRoomChanged;
                Navigation.ScreenOpened -= OnScreenOpened;
            }
            if (_house == null) return;
            foreach (var room in _house.Rooms)
            foreach (var h in room.Hotspots)
                if (h != null) h.Activated -= OnActivated;
            foreach (var screen in _house.Screens)
            foreach (var h in screen.Hotspots)
                if (h != null) h.Activated -= OnActivated;
        }

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _prevRoom;
            yield return _nextRoom;
            yield return _back;
            yield return _skip;
            yield return _previousHour;
            yield return _nextHour;
            yield return _notebookKey;
            yield return _benchPauseKey;
        }

        private (int coins, int day, bool folded, bool early, bool room, Locale locale) _statusKey = (-1, -1, false, false, false, null);

        /// <summary>O canto do HUD (para os testes).</summary>
        internal HudStatusView Status => _status;

        // HTML: NV.hud (o saldo, a data curta, o cantinho do nada pendente e o gwHudCedo), só quando algo muda.
        private void SyncStatus()
        {
            if (_status == null || State == null) return;
            var key = (State.Coins, State.Day, IdleWatch.NothingPending(State, _content), HudRules.Early(State),
                Navigation?.Screen == null, LocalizationSettings.SelectedLocale);
            if (key == _statusKey) return;
            _statusKey = key;
            _status.Show(key.Item1, Text(_statusUnit), ShortDate(State.Day), key.Item3, key.Item4);
            _status.SetPauseText(Text(_pauseTitle));
            _status.SetInRoom(key.Item5);
        }

        private IDisposable _pauseLayer;

        /// <summary>A pausa da casa (para os testes).</summary>
        internal PauseView Pause => _pause;

        /// <summary>
        /// Abre a pausa com a linha do saldo, do nome na cidade (fora do preset Aconchego) e da data curta, se nada estiver
        /// por cima. HTML: NV.pause(!0), #gwPauseMeta.
        /// </summary>
        internal void OpenPause()
        {
            if (_pause == null || _pause.Shown || Owner == null || Owner.Top != null) return;
            _pause.SetTexts(Text(_pauseTitle), Array.ConvertAll(_pauseButtons, Text), Text(_pauseSafe), Text(_pauseHelp));
            _pauseLayer ??= Owner.Open(InputLayer.Pause);
            _pause.Closed += OnPauseClosed;
            _pause.Show(PauseMetaText(), OnPauseChoice, BenchOpen);
        }

        // HTML: GWf 19083f42 com o saldo, o "Nome na cidade" (vazio no Aconchego, NV.relax) e a data curta, separados
        // pelo "·" latão-escuro do .meta>span+span:before.
        internal string PauseMetaText()
        {
            if (BenchOpen && BenchPauseMeta() is { } bench) return bench;
            const string dot = " <color=#9A7432><b>\u00B7</b></color> ";
            var parts = new List<string> { Format(_pauseMeta[0], State.Coins) };
            if (State.GlassMode != GlassMode.Relax && _titleNames.Length > 0)
            {
                var i = TitleRules.CurrentTitleIndex(State.Prestige, _content.TitleThresholds);
                parts.Add(Format(_pauseMeta[1], Text(_titleNames[Math.Clamp(i, 0, _titleNames.Length - 1)])));
            }
            parts.Add(ShortDate(State.Day));
            return string.Join(dot, parts);
        }

        private void OnPauseChoice(PauseChoice choice)
        {
            switch (choice)
            {
                case PauseChoice.Notebook:
                    OpenNotebook(); // HTML: St.go("caderno")
                    break;
                case PauseChoice.Options:
                    OpenOptions(); // HTML: opc → T10
                    break;
                case PauseChoice.Restart:
                    RestartBench(); // HTML: rec-sim → GW.benchRestart
                    break;
                case PauseChoice.LeaveTable:
                    CloseBench(); // HTML: GW.closeBench(!1)
                    break;
                case PauseChoice.Tidy:
                    // HTML: NV.arruma("pausa") e a legenda a1ed607e.
                    var repair = RepairFlow.Repair(State, _content);
                    Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = _pauseTidied },
                        Time.realtimeSinceStartupAsDouble);
                    ShowRepair(repair);
                    break;
            }
        }

        // A camada sai no quadro seguinte, para a tecla que fechou a pausa não chegar à casa.
        private async void OnPauseClosed()
        {
            _pause.Closed -= OnPauseClosed;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            _pauseLayer?.Dispose();
            _pauseLayer = null;
        }

        // HTML: o clique na pílula da data, só com a casa livre (NV.virarOk: cena "A", sem tela, painel ou cartão).
        private void OnDateClicked()
        {
            if (Owner == null || Owner.Top != null || Navigation.Screen != null) return;
            OpenCalendarPanel();
        }

        private void Update()
        {
            Achievements.Check();
            UpdateSave();
            WatchFullScreenKey();
            SyncDisplay();
            SyncLegibility();
            if (BenchOpen)
            {
                UpdateBench();
                return;
            }
            SyncVerbs();
            SyncFocusLabel();
            SyncControls();
            SyncStatus();
            SyncNail();
            SyncTobin();
            SyncDispatchWall();
            SyncYardOrder();
            SyncWorkshopTable();
            SyncDoorSign();
            SyncShopPapers();
            SyncShopGramophone();
            UpdateMap();
            WatchFirstPostman();
            UpdateMeasure();
            UpdateInstall();
            TickSpring();
            UpdateGramophone();
            WatchEnding();
            UpdateWatches();
            // Com fala aberta ou outra camada por cima, as teclas da casa não valem (HTML: NV.paused, NV.cine, cena "S").
            if (Owner == null) return;
            if (Owner.Top != null)
            {
                _ownerBusyAt = Time.realtimeSinceStartupAsDouble;
                return;
            }
            if (Navigation.Screen != null)
            {
                // Numa tela 3D, Q/E não trocam de cômodo e Esc (B) volta ao cômodo (HTML: K0 só na cena "A"; tv).
                if (Pressed(_back)) GoBack();
                else if (Navigation.Screen == ScreenIds.Install) UpdateInstallKeys();
                return;
            }
            if (_house.Zoomed != null)
            {
                // De perto, Q/E não trocam de cômodo e Esc (B) volta à vista do cômodo (HTML: K0 só no hub; em).
                if (Pressed(_back)) Unzoom();
                return;
            }
            if (Pressed(_prevRoom)) CycleRoom(-1);
            else if (Pressed(_nextRoom)) CycleRoom(1);
            else if (Pressed(_notebookKey) && Navigation.Current == RoomIds.Shop) OpenNotebook();
            else if (Pressed(_back))
            {
                // HTML: Esc na loja abre a pausa; nos outros cômodos volta à loja.
                if (Navigation.BackTarget == null) OpenPause();
                else GoBack();
            }
        }

        private static bool Pressed(InputActionReference a) => a != null && a.action.WasPressedThisFrame();

        internal void CycleRoom(int direction)
        {
            var target = Navigation.Cycle(direction);
            if (target == null)
            {
                var text = new LocalizedString(_visitedOnly.TableReference, _visitedOnly.TableEntryReference)
                {
                    // No HTML são dois glifos de tecla lado a lado; até os glifos por dispositivo (A08), texto "Q/E".
                    Arguments = new object[] { "Q/", "E" },
                };
                Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = text },
                    Time.realtimeSinceStartupAsDouble);
                return;
            }
            Navigation.Enter(target);
        }

        /// <summary>Sai da vista de perto (HTML: em): câmera do cômodo e as estações do cômodo de novo no foco.</summary>
        internal void Unzoom()
        {
            if (_house.Zoomed == null) return;
            _house.Unzoom();
            // HTML: em → Oe.caption(""). Só a legenda; uma fala aberta não chega aqui (Owner.Top).
            if (Reading.Active != null && Reading.Active.Kind == ReadingKind.Caption)
                Reading.Close(Time.realtimeSinceStartupAsDouble);
        }

        // Na loja, Esc é a pausa (E11), que ainda não existe.
        internal void GoBack()
        {
            // HTML: tv → Ls(n.backTo): a visita volta ao mapa, as outras telas ao cômodo.
            // HTML: tv com n.step 98 ou 99: depois da entrega, voltar é o mesmo que "Voltar para casa".
            if (Navigation.Screen == ScreenIds.Install && Installing is { IsMemory: false, Step: >= InstallStep.Revealed })
            {
                GoHomeFromInstall();
                return;
            }
            var screen = Navigation.BackScreen;
            if (screen != null)
            {
                if (screen == ScreenIds.Map) _mapCameFrom = State.CurrentOrder;
                Navigation.OpenScreen(screen);
                return;
            }
            var target = Navigation.BackTarget;
            if (target != null) Navigation.Enter(target);
        }

        private void OnScreenOpened(string id)
        {
            // HTML: a medição e a instalação usam a cena da visita (scene: H.scene), com outra câmera.
            var screen = _house.ShowScreen(id == ScreenIds.Measure || id == ScreenIds.Install ? ScreenIds.Visit : id);
            _captions.ShowScreenHint("");
            _characters.Hide(); // HTML: exit da tela, Oe.portrait(null)
            // A cena da casa não recebe cliques enquanto a tela está aberta (HTML: ie.scene === "S").
            _input.SetHotspots(Array.Empty<Hotspot>());
            if (id == ScreenIds.Mail && screen.GetComponent<MailDeskView>() is { } desk) EnterMail(desk);
            else if (id == ScreenIds.Map && screen.GetComponent<TownMapView>() is { } map) EnterMap(map);
            else if (id == ScreenIds.Visit && screen.GetComponent<ClientVisitView>() is { } visit) EnterVisit(visit);
            else if (id == ScreenIds.Measure && screen.GetComponent<MeasureView>() is { } measure) EnterMeasure(measure);
            else if (id == ScreenIds.Install && screen.GetComponent<InstallView>() is { } install)
                EnterInstall(install, screen.GetComponent<ClientVisitView>());
            else if (id == ScreenIds.Memories && screen.GetComponentInChildren<MemoryWallPaperView>(true) is { } wall) EnterMemories(wall, screen.GetComponent<MemoryWallView>());
            else if (id == ScreenIds.Gramophone && screen.GetComponent<GramophoneView>() is { } gramophone)
                EnterGramophone(gramophone, screen.GetComponentInChildren<GramophonePaperView>(true));
        }

        /// <summary>A mesa do correio aberta (null fora da tela). HTML: correio n.sub e de.mail[0].</summary>
        internal MailDeskSession MailSession { get; private set; }

        internal MailDeskView MailDeskView { get; private set; }

        // HTML: n.plantaZoom, a câmera na planta.

        private bool _planZoom;


        private MailDeskSession _mailLeaving;
        private IDisposable _bannerLayer;

        /// <summary>
        /// C11 · a mesa do correio abre com a pilha de cartas no canto e, depois de um instante, traz a primeira ao
        /// centro; sem cartas, o correio do dia está lido e a tela volta sozinha à loja.
        /// HTML: correio enter (Bt(0.45) → next ou finish), n.finish (Bt(1.4, St.leave)).
        /// </summary>
        private void EnterMail(MailDeskView desk)
        {
            MailDeskView = desk;
            MailSession = new MailDeskSession(State, _content);
            SyncMail();
            _ = NextMailLater(MailEnterDelay);
        }

        private async Awaitable NextMailLater(float delay)
        {
            var desk = MailSession;
            try
            {
                await Awaitable.WaitForSecondsAsync(delay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (Navigation.Screen != ScreenIds.Mail || MailSession != desk || desk.Step != MailDeskStep.Waiting) return;
            desk.Next();
            SyncMail();
        }

        /// <summary>
        /// A volta à loja depois da última carta: com a legenda do item na tela, ela vira modal e a tela sai 0,15 s
        /// depois de o jogador a fechar; sem legenda, sai em 1,4 s. HTML: n.finish (v8 D F-02: a carta da Lucy voltava
        /// em 1,4 s antes de a legenda ser lida).
        /// </summary>
        private async Awaitable LeaveMailLater()
        {
            var desk = MailSession;
            var caption = Reading.Active;
            if (caption != null && caption.Kind == ReadingKind.Caption)
            {
                caption.Modal = true;
                var then = caption.OnAdvance;
                caption.OnAdvance = () =>
                {
                    then?.Invoke();
                    _ = LeaveMailAfter(MailLeaveAfterCaption, desk);
                };
                return;
            }
            await LeaveMailAfter(MailLeaveDelay, desk);
        }

        private async Awaitable LeaveMailAfter(float delay, MailDeskSession desk)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(delay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (Navigation.Screen == ScreenIds.Mail && MailSession == desk) GoBack();
        }

        /// <summary>
        /// Clique na mesa: a carta fechada abre, o postal se vira, o maço abre o banner (pagamento, pacote ou disco) e a
        /// carta aberta é
        /// lida e guardada. HTML: correio rt "Abrir a carta" (prog hold/line da espátula) e o tap de "Ler e guardar".
        /// </summary>
        private void ActOnMail(Hotspot h)
        {
            var desk = MailSession;
            if (desk == null || MailDeskView == null) return;
            if (h == MailDeskView.Letter && desk.Step == MailDeskStep.Ready)
            {
                if (desk.Open()) WriteLetter(desk.Current);
                else KeepMail();
            }
            else if (h == MailDeskView.Bundle && desk.Step == MailDeskStep.Ready)
            {
                // HTML: rt "Puxar o barbante": o maço abre o banner do pagamento, do pacote ou do disco.
                var item = desk.Current;
                var banner = MailDesk.PaymentBannerFor(State, item);
                if (!desk.Open()) KeepMail();
                else if (banner != null) ShowPaymentBanner(desk, banner);
                else ShowParcelBanner(desk, item);
            }
            else if (h == MailDeskView.Postcard && desk.Step == MailDeskStep.Ready)
            {
                // HTML: rt "Virar o postal": n.sub = 2 e Oe.caption(59e31744); o verso vai sozinho ao caderno em 25 s.
                if (!desk.Open()) return;
                WritePostcard();
                ShowPlain(Text(_postcardTurned));
                _ = KeepPostcardLater(desk, desk.Current);
            }
            else if (h == MailDeskView.Postcard && desk.Step == MailDeskStep.Open) KeepMail();
            else if (h == MailDeskView.Paper && desk.Step == MailDeskStep.Open)
            {
                _planZoom = false;
                KeepMail();
            }
            // HTML: rt attL "Ver a planta" / "Voltar à carta": n.plantaZoom alterna o zoomRead "planta".
            else if (h == MailDeskView.Plan && desk.Step == MailDeskStep.Open) _planZoom = !_planZoom;
            else return;
            SyncMail();
        }

        private void KeepMail()
        {
            var item = MailSession.Keep();
            if (item == null) return;
            // HTML: n.done1(msg) → Oe.legenda(msg).
            var text = item.Kind == MailKind.Letter && Text(LooseLetter(item.LetterId).ReadCaption) is { Length: > 0 } read
                ? read
                : KeptMessageText(MailSession.LastMessage, MailSession.LastOrderId);
            if (!string.IsNullOrEmpty(text)) ShowPlain(text);
            if (MailSession.AdaGlassNoteDelay > 0) _ = AdaGlassNoteLater((float)MailSession.AdaGlassNoteDelay);
            if (MailSession.LastMessage is MailKeptMessage.OrderGuarded or MailKeptMessage.OrderGuardedShortOfGlass)
                _ = HelpWithoutGlassLater(MailSession.LastOrderId);
        }

        /// <summary>
        /// O banner do maço de pagamento: o título, o bilhete de cada cliente, o total com o nome das janelas e
        /// "Guardar na lata", que põe as moedas na lata. HTML: rt "Puxar o barbante" done → Oe.banner(…, GWrest, "66%").
        /// </summary>
        private void ShowPaymentBanner(MailDeskSession desk, PaymentBanner banner)
        {
            if (_banner == null)
            {
                KeepPayment(desk);
                return;
            }
            var receipts = new List<string>();
            foreach (var r in banner.Receipts)
                if (Receipt(r.Key) is { IsEmpty: false } text) receipts.Add(Format(text, r.Value));
            var windows = new List<string>();
            foreach (var id in banner.OrderIds)
                if (OrderTitle(id) is { } title && title != id) windows.Add(title);
            var total = Format(_paymentTotal, banner.Total, windows.Count > 0 ? " \u00B7 " + string.Join(" \u00B7 ", windows) : "");
            OpenBanner();
            _captions.ShowScreenHint(""); // HTML: b_ com Oe.bannerCb → Oe.hint("")
            _banner.Show(Text(banner.GalleryVoucher ? _galleryVoucherTitle : _paymentTitle), string.Join("\n", receipts),
                total, Text(_paymentKeep), () => KeepPayment(desk));
        }

        /// <summary>
        /// O banner do pacote da Glass Co. ou do disco: "Chegou o pacote", o que veio e para onde vai, a legenda ou o
        /// bilhete da firma em itálico, e "Guardar". HTML: done do barbante com pres (pkgL, GWL8discoDet).
        /// </summary>
        private void ShowParcelBanner(MailDeskSession desk, MailItem item)
        {
            if (_banner == null)
            {
                KeepPayment(desk);
                return;
            }
            string text;
            if (item.Kind == MailKind.Record)
            {
                Spring.Wind(); // HTML: o pacote aberto põe o disco novo para tocar (NV.playDisc)
                var names = Names(_recordNames, item.RecordIds);
                text = (names.Count > 1 ? Format(_recordMany, string.Join(", ", names)) : Format(_recordOne, names.Count > 0 ? names[0] : ""))
                       + "\n<i>\u201C" + Text(_recordNote) + "\u201D</i>";
            }
            else
            {
                var names = Names(_toolNames, item.Package);
                text = names.Count > 0 ? Format(_packageLine, string.Join(", ", names)) + "\n<i>" + Text(_packageCaption) + "</i>" : "";
            }
            OpenBanner();
            _captions.ShowScreenHint("");
            _banner.ShowText(Text(_parcelTitle), text, Text(_parcelKeep), () => KeepPayment(desk));
        }

        // HTML: NV.pkgNome / NV.discoNome: o nome pelo id, ou o próprio id.
        private static List<string> Names(MailNameText[] table, List<string> ids)
        {
            var names = new List<string>();
            if (ids == null) return names;
            foreach (var id in ids)
            {
                var name = id;
                foreach (var t in table)
                    if (t.Id == id && t.Name != null && !t.Name.IsEmpty) name = t.Name.GetLocalizedString();
                names.Add(name);
            }
            return names;
        }

        /// <summary>O texto da dica da mesa; as de {0} levam o glifo do botão A pelo último dispositivo (HTML: He("A")).</summary>
        private string MailHintText(MailDeskHint hint)
        {
            var i = (int)hint;
            if (hint == MailDeskHint.None || i >= _mailHints.Length || _mailHints[i] == null || _mailHints[i].IsEmpty) return "";
            if (hint == MailDeskHint.RecordPullTheString) return Text(_mailHints[i]) + Text(_mailHintRecordSuffix);
            if (hint == MailDeskHint.ThanksToTheWall || hint == MailDeskHint.PostcardToTheNotebook)
                return Format(_mailHints[i], GlyphA());
            return Text(_mailHints[i]);
        }

        private void KeepPayment(MailDeskSession desk)
        {
            _bannerLayer?.Dispose();
            _bannerLayer = null;
            if (MailSession != desk || desk.Step != MailDeskStep.Open) return;
            KeepMail();
            SyncMail();
        }

        private LocalizedString Receipt(string orderId)
        {
            foreach (var r in _receipts)
                if (r.OrderId == orderId) return r.Title;
            return null;
        }

        /// <summary>O verso do postal: o texto da Ada pelo jeito de jogar, o endereço e o carimbo de Paris. HTML: drawPostal(…, back).</summary>
        private void WritePostcard()
        {
            if (_postcardPaper == null) return;
            var end = MailDesk.PostcardMentionsGifts(State) ? _postcardGifts : _postcardTools;
            _postcardPaper.Write(Text(_postcardText) + " " + Text(end), Text(_postcardWorkshop), Text(_postcardPostage),
                Format(_postcardPostmark, MailDesk.PostmarkDate(State.Day)));
        }

        /// <summary>O verso parado vai sozinho para o caderno. HTML: T9 CART-03, Bt(25, () => n.GWguardar()).</summary>
        private async Awaitable KeepPostcardLater(MailDeskSession desk, MailItem item)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync((float)MailDesk.PostcardAutoKeep, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (MailSession != desk || desk.Step != MailDeskStep.Open || desk.Current != item) return;
            KeepMail();
            SyncMail();
        }

        /// <summary>O bilhete da Ada sobre o vidro, na legenda, depois do aviso da carta. HTML: Bt(4.5) → NV.vidAda.</summary>
        private IDisposable _dayLayer;

        /// <summary>O cartão do dia (para os testes).</summary>
        internal DayCardView DayCardScreen => _dayCard;

        private IDisposable _confirmLayer;

        /// <summary>A confirmação (para os testes).</summary>
        internal ConfirmView Confirm => _confirm;

        /// <summary>"Virar mesmo assim", o não da pergunta sem nada a caminho (para os testes).</summary>
        internal string TurnAnywayText => TurnButton(5);

        /// <summary>O sim do bilhete da Ada, que leva às opções (para os testes).</summary>
        internal string CraftNoteOptionsText => CraftNote(CraftNoteText.OpenOptions);

        /// <summary>
        /// A placa pede para virar a folha: antes da primeira entrega, a legenda da Lucy; com cartas por abrir ou a
        /// charrete carregada, o atalho para lá; amanhã sem nada e encomenda aberta, "Ver no caderno" ou "Virar mesmo
        /// assim"; senão a confirmação com o que chega. HTML: NV.proxDia, NV.virarPrev, NV.conf.
        /// </summary>
        internal void ProposeDayTurn()
        {
            if (_confirm == null || _confirm.Shown || _dayCard == null || _dayCard.Shown) return;
            if (!DayTurn.Unlocked(State))
            {
                ShowPlain(Text(_turnLocked));
                return;
            }
            var p = DayTurn.Preview(State, _content);
            var text = TurnMessageText(p);
            string ok, no;
            Action onOk, onNo = null;
            var focusOk = false;
            switch (p.Kind)
            {
                case DayTurnKind.Letters:
                    (ok, onOk, no) = (TurnButton(2), GoToTheMail, TurnButton(1));
                    break;
                case DayTurnKind.Cart:
                    (ok, onOk, no) = (TurnButton(3), GoToTheCart, TurnButton(1));
                    break;
                case DayTurnKind.Nothing:
                    (ok, onOk, no, onNo, focusOk) = (TurnButton(4), OpenNotebook, TurnButton(5), (Action)TurnDay, true);
                    break;
                default:
                    (ok, onOk, no) = (TurnButton(0), TurnDay, TurnButton(1));
                    break;
            }
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            _confirm.Show(text, ok, onOk, no, onNo, focusOk);
        }

        // A camada sai no quadro seguinte, para a tecla que fechou não chegar à casa (HTML: stopPropagation).
        private async void OnConfirmClosed()
        {
            _confirm.Closed -= OnConfirmClosed;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            _confirmLayer?.Dispose();
            _confirmLayer = null;
        }

        /// <summary>
        /// O painel do calendário: Hoje (a data, a encomenda na mesa e a etapa, ou dia livre), A caminho (cada item com
        /// o selo, o conteúdo e quando) e, se a folha já vira, a previsão com o botão da virada. HTML: NV.calPainel.
        /// </summary>
        internal void OpenCalendarPanel()
        {
            if (_confirm == null || _confirm.Shown || _dayCard == null || _dayCard.Shown) return;
            var p = DayTurn.Unlocked(State) ? DayTurn.Preview(State, _content) : null;
            var text = CalendarPanelText(p);
            string ok = null;
            Action onOk = null;
            if (p != null)
            {
                ok = p.Kind switch
                {
                    DayTurnKind.Letters => TurnButton(2),
                    DayTurnKind.Cart => TurnButton(3),
                    _ => TurnButton(0),
                };
                onOk = p.Kind switch
                {
                    DayTurnKind.Letters => GoToTheMail,
                    DayTurnKind.Cart => GoToTheCart,
                    DayTurnKind.Nothing => ProposeDayTurnLater,
                    _ => TurnDay,
                };
            }
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            _confirm.Show(text, ok, onOk, PanelText(6), null);
        }

        // HTML: "Virar a folha" com "nada" chama NV.proxDia, a confirmação de "nada", depois que o painel fecha.
        private async void ProposeDayTurnLater()
        {
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            ProposeDayTurn();
        }

        private string PanelText(int i) => i < _panelTexts.Length ? Text(_panelTexts[i]) : "";

        // HTML: .calp .cph, versalete #8a6a3a; aqui maiúsculas na mesma cor.
        private static string PanelHeader(string text) =>
            "<color=#8A6A3A>" + text.ToUpper(LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ??
                                             System.Globalization.CultureInfo.InvariantCulture) + "</color>";

        /// <summary>O texto do painel do calendário (HTML: NV.calPainel, html).</summary>
        internal string CalendarPanelText(DayTurnPreview p)
        {
            var lines = new List<string> { PanelHeader(PanelText(0)) + " \u00B7 <b>" + LongDate(State.Day) + "</b>" };
            var open = DayTurn.OpenOrder(State);
            lines.Add(open != null ? Format(_panelTexts[3], OrderTitle(open) ?? open, StepName()) : PanelText(4));
            lines.Add("");
            lines.Add(PanelHeader(PanelText(1)));
            var items = PanelItems();
            if (items.Count == 0) lines.Add(PanelText(2));
            else lines.AddRange(items);
            if (p != null)
            {
                lines.Add("");
                lines.Add(PanelHeader(PanelText(5)));
                lines.Add(StripTurnQuestion(TurnMessageText(p, false)));
            }
            return string.Join("\n", lines);
        }

        // HTML: pv.msg.replace(/^Virar a folha\? /, ""): sem a pergunta (o HTML só tira em português).
        private static string StripTurnQuestion(string text)
        {
            var i = text.IndexOf("? ", StringComparison.Ordinal);
            return i >= 0 && i < 30 ? text.Substring(i + 2) : text;
        }

        // HTML: li de NV.aCaminho sem os que chegaram: <i>k</i> conteúdo · quando (primeira letra minúscula).
        private List<string> PanelItems()
        {
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? System.Globalization.CultureInfo.InvariantCulture;
            var lines = new List<string>();
            var payments = new List<string>();
            foreach (var q in DayTurn.Arriving(State, _content))
            {
                string content, when;
                switch (q.Kind)
                {
                    case ArrivingKind.Glass:
                        content = GlassOnTheWay(State.Glass.Ordered);
                        when = Text(_panelItemTexts[1]);
                        break;
                    case ArrivingKind.Package:
                        content = string.Join(" \u00B7 ", Names(_toolNames, State.Package));
                        when = Text(_panelItemTexts[2]);
                        break;
                    case ArrivingKind.Record:
                        var ids = new List<string>();
                        foreach (var r in State.OrderedRecords)
                            if (!r.Mailed && r.ArrivalDay == q.Day) ids.Add(r.RecordId);
                        content = string.Join(" \u00B7 ", Names(_recordNames, ids));
                        when = Format(_panelItemTexts[3], ShortDate(q.Day));
                        break;
                    default:
                        // HTML: um vale só, com todos os nomes ("Sra. Pembroke" para a galeria).
                        payments.Add(q.Gallery ? "Sra. Pembroke" : ClientNames.First(OrderClient(q.OrderId)));
                        continue;
                }
                lines.Add(PanelItem(q.Kind, content, when, culture));
            }
            if (payments.Count > 0)
                lines.Add(PanelItem(ArrivingKind.Payment, Format(_panelItemTexts[4], string.Join(", ", payments)), Text(_panelItemTexts[2]), culture));
            return lines;
        }

        private string PanelItem(ArrivingKind kind, string content, string when, System.Globalization.CultureInfo culture)
        {
            var k = (int)kind < _panelItemKinds.Length ? Text(_panelItemKinds[(int)kind]) : "";
            // HTML: o quando do painel é GWt, sem o NV.fds da sexta.
            if (when.Length > 0) when = char.ToLower(when[0], culture) + when.Substring(1);
            return "\u2022 <i>" + k + "</i> " + content + " \u00B7 " + when;
        }

        private string TurnButton(int i) => i < _turnButtons.Length ? Text(_turnButtons[i]) : "";

        /// <summary>A frase da confirmação com os itens, o "A caminho" e a nota da mesa (HTML: NV.virarPrev, msg).</summary>
        internal string TurnMessageText(DayTurnPreview p, bool withLater = true)
        {
            var i = (int)p.Message;
            if (i >= _turnMessages.Length) return "";
            var items = ArrivingList(p.Items);
            string text = p.Message switch
            {
                DayTurnMessage.Nothing => Format(_turnMessages[i], ClientNames.First(OrderClient(p.OrderId)), StepName()),
                DayTurnMessage.OnTheWay or DayTurnMessage.NewLetterWithItems => Format(_turnMessages[i], items),
                _ => Text(_turnMessages[i]),
            };
            text = WeekendWording.Apply(text, Language, State.Day);
            if (p.Kind == DayTurnKind.Letters || p.Kind == DayTurnKind.Cart) return text;
            if (withLater && p.Later.Count > 0) text += " " + Format(_turnLater, ArrivingList(p.Later)) + ".";
            if (p.OnTheTable) text += Text(_turnTableNote);
            return text;
        }

        // HTML: etapaNome, a etapa curta do próximo passo sem o parêntese.
        private string StepName()
        {
            var i = (int)GuidanceRules.NextStep(State, _content).Kind;
            if (i >= _stepNames.Length) return "";
            var text = WeekendWording.Apply(Text(_stepNames[i]), Language, State.Day);
            var cut = text.IndexOf(" (", StringComparison.Ordinal);
            return cut < 0 ? text : text.Substring(0, cut);
        }

        // HTML: q.txt de cada item de NV.aCaminho, juntos por ", ".
        private string ArrivingList(IReadOnlyList<ArrivingItem> items)
        {
            var parts = new List<string>();
            foreach (var q in items)
            {
                string t = q.Kind switch
                {
                    ArrivingKind.Glass => ArrivingText(0),
                    ArrivingKind.Package => ArrivingText(1),
                    ArrivingKind.Record => _arrivingTexts.Length > 2 ? Format(_arrivingTexts[2], ShortDate(q.Day)) : "",
                    _ => PaymentItem(q),
                };
                if (!string.IsNullOrEmpty(t)) parts.Add(t);
            }
            return string.Join(", ", parts);
        }

        private string ArrivingText(int i) => i < _arrivingTexts.Length ? Text(_arrivingTexts[i]) : "";

        private string PaymentItem(ArrivingItem q)
        {
            if (_arrivingTexts.Length < 6) return "";
            var when = q.Day > 0 ? ShortDate(q.Day) : WeekendWording.Apply(Text(_arrivingTexts[5]), Language, State.Day);
            return q.Gallery ? Format(_arrivingTexts[4], when) : Format(_arrivingTexts[3], ClientNames.First(OrderClient(q.OrderId)), when);
        }

        // HTML: NV.irPara("cartas"): a loja, o foco na correspondência e ela aberta.
        private void GoToTheMail()
        {
            Unzoom();
            if (Navigation.Current != RoomIds.Shop) Navigation.Enter(RoomIds.Shop);
            var h = _house.Find(RoomIds.Shop).Station(MailStation);
            _input.Focus(h);
            h.Activate();
        }

        // HTML: NV.irPara("patio"): o pátio e o foco na charrete.
        private void GoToTheCart()
        {
            Unzoom();
            if (Navigation.Current != RoomIds.Yard) Navigation.Enter(RoomIds.Yard);
            _input.Focus(_house.Find(RoomIds.Yard).Station(CartStation));
        }

        /// <summary>
        /// Vira a folha: o dia novo (DayFlow), o cartão do dia com o que a manhã trouxe e, ao continuar, a loja de manhã
        /// com quem bate à porta e a legenda da manhã. HTML: NV.virarDia("folha"). O momento da loja ainda não existe
        /// no porte.
        /// </summary>
        internal void TurnDay()
        {
            if (_dayCard == null || _dayCard.Shown) return;
            var before = new HashSet<MailItem>(State.Mail);
            Unzoom();
            DayFlow.TurnDay(State, _content);
            _dayLayer ??= Owner.Open(InputLayer.Day);
            var date = CalendarRules.DateOfDay(State.Day);
            _dayCard.Show(date.Day.ToString(), null, LongDate(State.Day), DayCardLine(before), OnDayCardClosed);
            SetDayCardTap();
        }

        // HTML: He("A"), o botão A pelo último dispositivo, com o nome dele no controle em uso (A08).
        private string GlyphA() =>
            Reading.LastVia == InputVia.Gamepad ? PadButtons.Name(Text(_glyphAPad)) : Text(_glyphAKeyboard);

        // A camada do banner e a tecla que aperta o botão dele (HTML: He("A")).
        private void OpenBanner()
        {
            _bannerLayer ??= Owner.Open(InputLayer.Banner);
            _banner.SetKey(GlyphA(), WithGamepad);
        }

        private void SetDayCardTap() =>
            _dayCard.SetTap(GlyphA(), Reading.LastVia == InputVia.Gamepad, Text(_dayCardTap) + " \u25BE");

        private void OnDayCardClosed()
        {
            _dayLayer?.Dispose();
            _dayLayer = null;
            _house.SetHour(State.Hour);
            Navigation.Enter(RoomIds.Shop);
            _ = MorningLater();
            _ = SheetsNoteLater();
        }

        // HTML: Bt(0.6, …): a charrete no pátio ou a legenda da manhã.
        private async Awaitable MorningLater()
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(0.6f, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            // Quem bate à porta fala primeiro. A manhã do jornal é só do jornal: a legenda espera o recorte (HTML:
            // GW94.gzSolta).
            await AnswerTheDoor();
        }

        internal void ShowMorningCaption()
        {
            if (Owner.Top != null) return;
            if (DayCard.CartInTheYard(State)) ShowPlain(Text(_morningGlass));
            else if (!HelpWithoutGlass())
            {
                var i = (int)DayCard.Morning(State, _content);
                if (i < _morningCaptions.Length) ShowPlain(Text(_morningCaptions[i]));
            }
        }

        /// <summary>A data longa do dia (HTML: NV.dataTxt(dia).longo).</summary>
        private string LongDate(int day)
        {
            var date = CalendarRules.DateOfDay(day);
            return Format(_calendarDate, _weekdays[(int)date.DayOfWeek].GetLocalizedString(), date.Day,
                _months[date.Month - 1].GetLocalizedString());
        }

        /// <summary>
        /// A linha do cartão: a frase do fim de semana na segunda, e o que chegou no correio e no pátio, com " · "
        /// (HTML: NV.fdsLinha + NV.cartaoDia().linha).
        /// </summary>
        internal string DayCardLine(ICollection<MailItem> before)
        {
            var parts = new List<string>();
            var items = new List<string>();
            foreach (var p in DayCard.Mail(State, before))
            {
                var w = (int)p.Key * 2 + (p.Value > 1 ? 1 : 0);
                if (w < _dayCardMailWords.Length) items.Add(p.Value + " " + Text(_dayCardMailWords[w]));
            }
            if (items.Count > 0) parts.Add(Format(_dayCardMail, string.Join(", ", items)));
            if (DayCard.CartInTheYard(State)) parts.Add(Text(_dayCardYard));
            var line = string.Join(" \u00B7 ", parts);
            var weekend = CalendarRules.WeekendLineIndex(State.Day, _weekendLines.Length);
            if (weekend < 0) return line;
            var w2 = Text(_weekendLines[weekend]);
            return line.Length > 0 ? w2 + "\n" + line : w2;
        }

        private async Awaitable AdaGlassNoteLater(float delay)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(delay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            ShowPlain(Format(_adaNote, Text(_adaGlassE03)));
        }

        /// <summary>A legenda depois de guardar o item. HTML: o msg do tap de "Ler e guardar".</summary>
        internal string KeptMessageText(MailKeptMessage message, string orderId) => message switch
        {
            MailKeptMessage.AdaInTheNotebook => Text(_adaLetterKept),
            MailKeptMessage.OrderAccepted =>
                Format(_orderAcceptedKept, ClientNames.First(OrderClient(orderId))) + AcceptGlassNoteText(orderId),
            MailKeptMessage.OrderAcceptedByPost => Format(_orderAcceptedByPostKept, PlaceOf(orderId)),
            MailKeptMessage.OrderGuarded => Text(_orderGuardedKept),
            MailKeptMessage.OrderGuardedShortOfGlass =>
                Format(_orderGuardedShortKept, GlassList(GlassFlow.Shortfall(State, _content, orderId))) + Text(_glassCoOnTheMap),
            MailKeptMessage.LetterInTheNotebook => Text(_letterKept),
            MailKeptMessage.PostcardInTheNotebook => Text(_postcardKept),
            // A cidade das encomendas por correio; nas da cidade o HTML escreve "null" (NV.tx("cidade") vazio), o
            // porte põe o primeiro nome do cliente.
            MailKeptMessage.ThanksOnTheWall => Format(_thanksKept,
                _content.IsCityOrder(orderId) ? ClientNames.First(OrderClient(orderId)) : PlaceOf(orderId)),
            _ => "",
        };

        /// <summary>O aviso de vidro que se soma ao aceite. HTML: NV.vidAvisoAceite.</summary>
        private string AcceptGlassNoteText(string orderId)
        {
            var note = MailDesk.AcceptGlassNote(State, _content, orderId);
            if (note == AcceptGlassNote.None) return "";
            var list = GlassList(GlassFlow.Shortfall(State, _content, orderId));
            return note == AcceptGlassNote.ShortBuyAtTheGlassCo
                ? Format(_acceptShortGlassOpen, list)
                : Format(_acceptShortGlassClosed, list, GlassCoClosedText());
        }

        /// <summary>Por que a Glass Co. está fechada. HTML: NV.lojaMotivo (com o NV.fds na sexta).</summary>
        private string GlassCoClosedText() => GlassCoFlow.ClosedReason(State, _content) switch
        {
            GlassCoClosedReason.HalesCardInTheMail => Text(_glassCoClosedHalesCard),
            GlassCoClosedReason.OpensTomorrow => Text(CalendarRules.IsFriday(State.Day) ? _glassCoClosedMonday : _glassCoClosedTomorrow),
            GlassCoClosedReason.AfterTheFirstDelivery => Text(_glassCoClosedFirstDelivery),
            _ => "",
        };

        private string PlaceOf(string orderId)
        {
            var p = Array.Find(_orderPlaces, x => x.OrderId == orderId);
            return p.Place == null || p.Place.IsEmpty ? "" : p.Place.GetLocalizedString();
        }

        /// <summary>
        /// Escreve a carta aberta no papel. HTML: drawLetter(…, mailLetter(it)): a da Ada, as de encomenda, as avulsas
        /// (NV.carta) e os agradecimentos.
        /// </summary>
        private void WriteLetter(MailItem item)
        {
            if (_letterPaper == null) return;
            if (item.Kind == MailKind.Ada)
                _letterPaper.Show(Text(_adaPlace), Text(_adaGreeting), Text(_adaBody), Text(_adaSignature),
                    postmark: PostmarkOf(item));
            else if (item.Kind == MailKind.Order)
            {
                var id = item.OrderId;
                var letter = Array.Find(_orderLetters, x => x.OrderId == id);
                var place = LetterPlace(id, State.Day);
                var signature = Text(letter.Signature);
                _letterPaper.Show(place, "", Text(letter.Body), signature.Length > 0 ? signature : OrderClient(id),
                    card: OrderCardText(id, letter), postmark: PostmarkOf(item));
                WriteAttachment(id);
                WritePlan(id);
            }
            else if (item.Kind == MailKind.Letter)
            {
                var l = LooseLetter(item.LetterId);
                var day = CalendarRules.DateOfDay(MailDesk.LetterDay(item.Kind, State.Day));
                _letterPaper.Show(Format(l.Place, day.Day, _months[day.Month - 1].GetLocalizedString()),
                    Text(l.Greeting), LooseLetterBody(l), Text(l.Signature), postmark: PostmarkOf(item));
            }
            else if (item.Kind == MailKind.Thanks)
            {
                var id = item.OrderId;
                var t = Array.Find(_thanksLetters, x => x.OrderId == id);
                // HTML: `${NV.tx("cidade", eid)}, ${d.curto} de 1907`. Nas encomendas da cidade o HTML escreve "null"
                // (não há cidade); o porte usa o local das cartas da cidade, Merrowby-on-Sea.
                var place = LetterPlace(id, MailDesk.LetterDay(item.Kind, State.Day));
                _letterPaper.Show(place, "", Text(t.Body), Text(t.Signature), thanks: true, time: Text(t.Time),
                    postmark: PostmarkOf(item));
            }
            else _letterPaper.Show("", "", "", "");
        }

        /// <summary>O carimbo da carta, com a data de hoje. HTML: GWcarimbo (GWcarimbos[eid] || merrowby).</summary>
        private string PostmarkOf(MailItem item)
        {
            var key = MailDesk.PostmarkKey(item.Kind, item.OrderId);
            var p = Array.Find(_postmarks, x => x.Key == key);
            if (p.Text == null || p.Text.IsEmpty) p = Array.Find(_postmarks, x => x.Key == "merrowby");
            return p.Text == null || p.Text.IsEmpty ? "" : Format(p.Text, MailDesk.PostmarkDate(State.Day));
        }

        /// <summary>Os textos da ficha presa com clipe. HTML: NV.fichaLetter e NV.vidLetter.</summary>
        private LetterCard OrderCardText(string orderId, OrderLetterText letter)
        {
            var card = MailDesk.OrderCard(State, _content, orderId);
            var text = new LetterCard
            {
                Line1 = card.ByPost ? Format(_cardByPost, PlaceOf(orderId)) : Format(_cardInTown, PlaceOf(orderId), Text(letter.Shape)),
                Line2 = Format(_cardPays, card.PayPreview),
                Glass = card.Glass,
                GlassTitle = Text(_cardGlassTitle),
                GlassNote = card.Glass == OrderCardGlass.HasEverything ? "\u2713 " + Text(_cardHasEverything) : Text(_cardRelaxed),
            };
            if (card.Glass != OrderCardGlass.Needs) return text;
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo;
            var separator = culture != null ? culture.NumberFormat.NumberDecimalSeparator[0] : ',';
            var columns = new List<LetterCardColumn>();
            foreach (var f in card.Need.Families)
            {
                var i = Array.IndexOf(GlassFlow.Families, f);
                var name = i >= 0 && i < _glassFamilies.Length ? _glassFamilies[i].GetLocalizedString() : f;
                var color = FamilyColor(f);
                var label = name + " " + GlassRules.FormatSquareMeters(card.Need.Get(f), separator);
                var missing = card.Shortfall.Get(f);
                var shortText = missing > 0
                    ? Format(_cardShortPrice, GlassRules.FormatSquareMeters(missing, separator), MailDesk.ShortfallCost(_content, f, missing))
                    : "";
                columns.Add(new LetterCardColumn(color, label, shortText, "\u2713 " + Text(_cardOnRack)));
            }
            text.Columns = columns;
            return text;
        }

        private string LooseLetterBody(LooseLetterText l) =>
            l.LetterId == "bath" && MailDesk.BathNewsSent(State) ? Text(_bathSentBody) : Text(l.Body);

        private LooseLetterText LooseLetter(string id) => Array.Find(_looseLetters, x => x.LetterId == id);

        /// <summary>
        /// Desenha o papel que vem junto da carta de encomenda: o bilhete do Davy ou o esboço da janela. HTML: correio,
        /// n.att (drawDavy, drawSketch). A planta das encomendas por correio ainda não é desenhada.
        /// </summary>
        private void WriteAttachment(string orderId)
        {
            if (_attachmentPaper == null) return;
            switch (MailDesk.Attachment(_content, MailKind.Order, orderId))
            {
                case LetterAttachment.DavyNote:
                    _attachmentPaper.ShowDavyNote(Text(_davyLine1), Text(_davyLine2), Text(_davyCaption));
                    break;
                case LetterAttachment.Sketch when _stainedGlassCatalog != null:
                    var glass = _stainedGlassCatalog.Get(_content.OrderStainedGlass(orderId).ToUpperInvariant());
                    _attachmentPaper.ShowSketch(Format(_sketchTitle, ClientNames.First(OrderClient(orderId))),
                        glass.Silhouette, glass.Width, glass.Height);
                    break;
            }
        }

        /// <summary>Desenha a planta azul da encomenda por correio. HTML: correio, attL com o gwPlantaSVG.</summary>
        private void WritePlan(string orderId)
        {
            _planZoom = false;
            if (_planPaper == null || _stainedGlassCatalog == null) return;
            if (MailDesk.Attachment(_content, MailKind.Order, orderId) != LetterAttachment.Plan) return;
            var glass = _stainedGlassCatalog.Get(_content.OrderStainedGlass(orderId).ToUpperInvariant());
            var p = Array.Find(_plans, x => x.OrderId == orderId);
            var notes = p.Notes ?? new LocalizedString[0];
            var texts = new PlanPaperTexts
            {
                Header = Text(_planHeader),
                Work = Text(p.Work),
                Place = Text(p.Place),
                Drawer = Text(p.Drawer),
                Date = Text(p.Date),
                Notes = Array.ConvertAll(notes, Text),
                Opening = Text(_planOpening),
                FrameDetail = Text(_planFrameDetail),
                Lead = Text(_planLead),
                Glass = Text(_planGlass),
                Frame = Text(_planFrame),
                Putty = Text(_planPutty),
                WorkLabel = Text(_planWorkLabel),
                PlaceLabel = Text(_planPlaceLabel),
                DrawerLabel = Text(_planDrawerLabel),
                DateLabel = Text(_planDateLabel),
                ScaleLabel = Text(_planScale),
            };
            _planPaper.Show(new PlanSheet(glass.Shape, glass.Width, glass.Height, glass.Silhouette), texts);
        }

        /// <summary>Se a carta aberta traz a planta (HTML: n.att === attL).</summary>
        private bool CurrentHasPlan(MailDeskSession desk) =>
            _planPaper != null && desk.Current is { } item
            && MailDesk.Attachment(_content, item.Kind, item.OrderId) == LetterAttachment.Plan;

        /// <summary>O papel junto da carta aberta (HTML: n.att), ou nenhum.</summary>
        private LetterAttachment CurrentAttachment(MailDeskSession desk) =>
            _attachmentPaper == null || desk.Current is not { } item ? LetterAttachment.None
            : MailDesk.Attachment(_content, item.Kind, item.OrderId) is var a && a == LetterAttachment.Plan ? LetterAttachment.None : a;

        private static string Text(LocalizedString s) => s == null || s.IsEmpty ? "" : s.GetLocalizedString();

        /// <summary>
        /// Põe a mesa como a sessão diz: a pilha, o item do centro, o que se clica e a câmera (de perto com a carta
        /// aberta). HTML: n.refreshPile, n.next, n.fx (zoomRead "carta").
        /// </summary>
        private void SyncMail()
        {
            var desk = MailSession;
            var view = MailDeskView;
            _captions.ShowScreenHint(_banner != null && _banner.Shown ? "" : MailHintText(desk.Hint));
            view.ShowPile(desk.PileSheets);
            if (desk.Current is { } sealedBy && ColorUtility.TryParseHtmlString(MailDesk.SealColor(sealedBy), out var seal)) view.ShowSeal(seal);
            var plan = desk.Step == MailDeskStep.Open && CurrentHasPlan(desk);
            if (!plan) _planZoom = false;
            view.ShowCentre(desk.Step, desk.CurrentKeep, CurrentAttachment(desk) != LetterAttachment.None, plan, desk.CurrentObject);
            var postcard = desk.CurrentObject == MailDeskObject.Postcard;
            var bundle = desk.CurrentObject == MailDeskObject.Bundle;
            if (plan) view.Plan.SetVerb(_planZoom ? _backToLetterVerb : _seePlanVerb);
            var screen = _house.CurrentScreen;
            if (_planZoom && view.PlanView != null)
                _house.CutScreenCamera(view.PlanView, view.PlanSize);
            else if (postcard && view.PostcardTurned && view.PostcardView != null)
                _house.CutScreenCamera(view.PostcardView, view.PostcardSize);
            else if (desk.Step == MailDeskStep.Open && !postcard && !bundle && view.ReadView != null)
                _house.CutScreenCamera(view.ReadView, view.ReadSize);
            else if (screen != null) _house.CutScreenCamera(screen.CameraAnchor, screen.OrthographicSize);
            // O maço aberto espera o botão do banner, sem hotspot.
            var target = postcard && desk.Step != MailDeskStep.Done ? view.Postcard
                : bundle ? (desk.Step == MailDeskStep.Ready ? view.Bundle : null)
                : desk.Step switch
            {
                MailDeskStep.Ready => view.Letter,
                MailDeskStep.Open => view.Paper,
                _ => null,
            };
            _input.SetHotspots(target == null ? Array.Empty<Hotspot>()
                : plan ? new[] { target, view.Plan } : new[] { target });
            // HTML: Qn, a tela sem foco fica com o primeiro alvo: Enter ou A já abre a carta.
            if (target != null) _input.Focus(_planZoom ? view.Plan : target);
            if (desk.Step == MailDeskStep.Done && _mailLeaving != desk)
            {
                _mailLeaving = desk;
                _ = LeaveMailLater();
            }
        }

        private (string room, string screen, Hotspot zoomed, Hotspot focus, bool pad, int visited, bool flipped, bool accept, LocalizedString verb, InstallPill pill, bool CanChangeRecord, Locale locale, PadFamily family, (bool covered, bool hidden) off) _controlsKey;
        private readonly List<HudPill> _pills = new List<HudPill>();
        private static readonly string[] KeyA = { "A" };
        private static readonly string[] KeyB = { "B" };
        private static readonly string[] KeysRooms = { "LB", "RB" };

        /// <summary>
        /// As pílulas de controle e o botão de voltar, refeitos só quando o que mostram muda (HTML: If). No cômodo: A com o
        /// verbo da estação em foco, LB/RB com mais de um cômodo visitado e B com o cômodo anterior; de perto: A com a ação
        /// (ou o carinho) e B para voltar. Nas telas 3D, à esquerda, só as da própria tela (HTML: pills) e a do alvo sem
        /// etiqueta; o botão de voltar fica sempre.
        /// </summary>
        private void SyncControls()
        {
            if (_controls == null || Navigation == null) return;
            // HTML: body.gwNextOpen, o cartão que espera a resposta esconde a etiqueta, a moldura e as pílulas.
            var covered = _confirm != null && _confirm.Shown;
            _captions.SetCovered(covered);
            _captions.SetFraming(Navigation.Screen != null);
            var zoomed = _house.Zoomed;
            _captions.SetOverPaper(zoomed != null ? ZoomStation(zoomed) is BoardStation or PhotoStation
                : Navigation.Screen is ScreenIds.Map or ScreenIds.Memories);
            var photo = zoomed != null ? zoomed.GetComponent<PhotoView>() : null;
            var accept = zoomed != null && ZoomStation(zoomed) == BoardStation && ZoomCaptions.BoardAcceptable(State, _content) != null;
            var cargo = zoomed != null && ZoomStation(zoomed) == CartStation && DayCard.CartInTheYard(State);
            var key = (Navigation.Current, Navigation.Screen, zoomed, zoomed == null ? _input.Focused : null,
                Reading.LastVia == InputVia.Gamepad, State.VisitedRooms.Count, photo != null && photo.Flipped, accept || cargo,
                zoomed == null && FocusActs() ? _input.Focused?.Verb : null, CurrentInstallPill(), CanChangeRecord, LocalizationSettings.SelectedLocale, PadButtons.Family, (covered, _hudHidden));
            if (key.Equals(_controlsKey)) return;
            _controlsKey = key;
            var pad = key.Item5;
            _pills.Clear();
            // HTML: body.gwContempla e a trava do jornal (GW94.lock), sem o voltar e sem as pílulas.
            if (_hudHidden)
            {
                _controls.Hide();
                return;
            }
            if (Navigation.Screen != null)
            {
                if (!covered)
                {
                    var spot = _input.Focused;
                    if (spot != null && spot.LabelPlacement == LabelPlacement.CornerPill && spot.Verb != null && !spot.Verb.IsEmpty)
                        _pills.Add(new HudPill(KeyA, spot.Verb.GetLocalizedString(), spot.Activate));
                    if (key.CanChangeRecord) _pills.Add(new HudPill(KeysHour, Text(_pillChangeRecord), null));
                    AddInstallPill(_pills, key.Item10);
                }
                _controls.Show(_pills, pad, true);
                _controls.ShowBack(Text(_backButton), pad, OnScreenBackClicked);
                return;
            }
            var backTarget = Navigation.BackTarget;
            if (zoomed != null)
            {
                var act = ActLabel(zoomed, photo, accept);
                if (act != null) _pills.Add(new HudPill(KeyA, act, () => Act(zoomed)));
                else if (IsPet(zoomed)) _pills.Add(new HudPill(KeyA, Format(_pillPet, "").Trim(), () => Act(zoomed)));
                _pills.Add(new HudPill(KeyB, Format(_pillBack, "").Trim(), Unzoom));
                if (covered) _pills.Clear();
                _controls.Show(_pills, pad);
                _controls.ShowBack(Text(_backButton), pad, Unzoom);
                return;
            }
            var focus = _input.Focused;
            if (focus != null && FocusActs() && focus.Verb != null && !focus.Verb.IsEmpty)
                _pills.Add(new HudPill(KeyA, focus.Verb.GetLocalizedString(), focus.Activate));
            if (State.VisitedRooms.Count > 1) _pills.Add(new HudPill(KeysRooms, Format(_pillRooms, "", "").Trim(), null));
            // HTML: If: na loja, Y Caderno no lugar do B.
            if (_notebook != null && Navigation.Current == RoomIds.Shop)
                _pills.Add(new HudPill(KeyNotebook, Format(_pillNotebook, "").Trim(), OpenNotebook));
            if (backTarget != null) _pills.Add(new HudPill(KeyB, RoomName(backTarget), GoBack));
            if (covered) _pills.Clear();
            _controls.Show(_pills, pad);
            _controls.ShowBack(backTarget != null ? RoomName(backTarget) : null, pad, GoBack);
        }

        // O clique que só fechou a fala da frente não sai da tela.
        private const double BackAfterSpeechSeconds = .25;
        private double _ownerBusyAt = double.NegativeInfinity;

        // HTML: o clique no #back é o mesmo que o Esc (em → tv).
        private void OnScreenBackClicked()
        {
            if (Owner == null || Owner.Top != null || Time.realtimeSinceStartupAsDouble - _ownerBusyAt < BackAfterSpeechSeconds) return;
            GoBack();
        }

        private string ZoomStation(Hotspot h) => _house.Current != null ? _house.Current.StationId(h) : null;

        /// <summary>O rótulo da ação de perto (HTML: actLabel), só das estações que já têm a ação no porte.</summary>
        private string ActLabel(Hotspot h, PhotoView photo, bool accept)
        {
            if (h.GetComponent<CoinTinView>() != null) return Text(_actShake);
            if (photo != null) return Text(photo.Flipped ? _actTurnPhotoBack : _actTurnPhoto);
            var id = ZoomStation(h);
            if (Navigation.Current == RoomIds.Shop && id == BoardStation) return accept ? Text(_actAccept) : null;
            if (Navigation.Current == RoomIds.Yard && id == CartStation)
                return DayCard.CartInTheYard(State) ? Unloading(UnloadText.Unload) : null;
            if (Navigation.Current == RoomIds.Workshop && id == RackStation) return Text(_actRack);
            if (Navigation.Current == RoomIds.Workshop && id == StoveStation) return Text(_actKettle);
            if (Navigation.Current == RoomIds.Shop && id == CalendarStation && _confirm != null)
                return DayTurn.Unlocked(State) ? TurnButton(0) : Text(_actLook);
            if (Navigation.Current == RoomIds.Shop && id == SignStation && _dayCard != null)
                return Text(DayTurn.Unlocked(State) ? _actCloseDay : _actLook);
            return null;
        }

        /// <summary>As estações de fazer carinho (HTML: pet): o gato e a égua.</summary>
        private bool IsPet(Hotspot h) =>
            h.GetComponent<ShopCatView>() != null || (Navigation.Current == RoomIds.Yard && ZoomStation(h) == MareStation);

        private string RoomName(string room)
        {
            foreach (var r in _roomNames)
                if (r.Id == room) return Text(r.Name);
            return room;
        }

        /// <summary>Os textos das pílulas à vista (para os testes).</summary>
        internal HudControlsView Controls => _controls;

        /// <summary>A estação do cômodo à vista está desligada (C01, C03; HTML: off() da estação).</summary>
        private string BlockText(StationBlock block)
        {
            var i = (int)block - 1;
            if (i < 0 || i >= _blockTexts.Length) return "";
            if (block == StationBlock.MeasureFirst || block == StationBlock.CrateOnCart)
                return Format(_blockTexts[i], PlaceName(State.CurrentOrder));
            if (block == StationBlock.GlassMissing) return GlassMissingText(_blockTexts[i]);
            var text = Text(_blockTexts[i]);
            // HTML: NV.fds, "amanhã" vira "segunda" na sexta.
            return block == StationBlock.NoNewMail
                ? WeekendWording.Apply(text, LocalizationSettings.SelectedLocale?.Identifier.Code, State.Day)
                : text;
        }

        private readonly Dictionary<Hotspot, LocalizedString> _ownVerbs = new Dictionary<Hotspot, LocalizedString>();
        private readonly Dictionary<Hotspot, StationVerb> _shownVerbs = new Dictionary<Hotspot, StationVerb>();

        /// <summary>
        /// Os verbos que mudam com o estado, nas estações do cômodo atual (HTML: GWverboCasa, lido a cada quadro): o
        /// verbo próprio do prefab fica guardado para voltar a ele.
        /// </summary>
        private void SyncVerbs()
        {
            var room = _house != null ? _house.Current : null;
            if (room == null || State == null) return;
            var focused = _input != null ? _input.Focused : null;
            if (_captions != null)
                _captions.SetVerbDimmed(focused != null && StationBlocks.DimsTheLabel(State, _content, room.Id, room.StationId(focused)));
            var hotspots = room.Hotspots;
            for (var i = 0; i < hotspots.Count; i++)
            {
                var h = hotspots[i];
                if (h == null) continue;
                var verb = StationVerbs.For(State, _content, room.Id, room.StationId(h));
                if (!_shownVerbs.TryGetValue(h, out var shown))
                {
                    if (verb == StationVerb.Own) continue;
                    _ownVerbs[h] = h.Verb;
                    shown = StationVerb.Own;
                }
                if (verb == shown) continue;
                _shownVerbs[h] = verb;
                var index = (int)verb - 1;
                h.SetVerb(verb == StationVerb.Own || index >= _verbTexts.Length ? _ownVerbs[h] : _verbTexts[index]);
            }
        }

        // HTML: If, a pílula do A some na estação que não faz nada (dyn sem dynA).
        private bool FocusActs()
        {
            var id = FocusedStation();
            return id == null || StationLabels.ShowsTheKey(StationLabels.For(State, Navigation.Current, id));
        }

        // O id da estação do cômodo em foco; null nas telas e de perto.
        private string FocusedStation() =>
            State == null || Navigation == null || Navigation.Screen != null || _house.Zoomed != null || _house.Current == null
            || _input.Focused == null ? null : _house.Current.StationId(_input.Focused);

        private (Hotspot focus, StationLabel label, int a, int b, Locale locale) _labelKey;

        /// <summary>
        /// A etiqueta em cima da estação em foco: o nome dela ou o que o estado diz (HTML: st.name, st.dyn, GW.benchLabel).
        /// Refeita só quando muda.
        /// </summary>
        private void SyncFocusLabel()
        {
            var id = FocusedStation();
            if (id == null)
            {
                _labelKey = default;
                return;
            }
            var focus = _input.Focused;
            var label = StationLabels.For(State, Navigation.Current, id);
            var (a, b) = label == StationLabel.TinCoins ? (State.Coins, 0)
                : label == StationLabel.TableResume ? StationLabels.BenchCount(State) : (0, 0);
            var key = (focus, label, a, b, LocalizationSettings.SelectedLocale);
            if (key.Equals(_labelKey)) return;
            _labelKey = key;
            // O texto do prefab é o nome da estação; o verbo entra por cima dele no SyncVerbs.
            var name = Text(_ownVerbs.TryGetValue(focus, out var own) ? own : focus.Verb);
            var index = (int)label - 1;
            var text = index < 0 || index >= _labelTexts.Length ? name
                : label == StationLabel.PullSheet ? Format(_labelTexts[index], name)
                : label == StationLabel.CartToUnload ? Format(_labelTexts[index], Unloading(UnloadText.Unload))
                : Format(_labelTexts[index], a, b);
            var door = StationLabels.IsDoor(Navigation.Current, id) ? Text(_doorTag) : null;
            _captions.ShowStationLabel(text, door, StationLabels.ShowsTheKey(label));
        }

        private string PlaceName(string orderId)
        {
            foreach (var p in _placeNames)
                if (p.Id == orderId) return Text(p.Name);
            return "";
        }

        private bool IsOff(Hotspot h)
        {
            if (State == null || Navigation == null || _house == null || _house.Current == null) return false;
            var id = _house.Current.StationId(h);
            return id != null && StationOff.IsOff(State, Navigation.Current, id);
        }

        private void OnRoomChanged(string id)
        {
            GlassFlow.SettleAcceptedWithoutGlass(State, _content);
            _captions.ShowScreenHint("");
            _characters.Hide();
            var room = _house.Show(id);
            _input.SetHotspots(room.Hotspots);
            RefreshMarker();
            SyncTin();
            SyncShopWindow();
            SyncCat();
            SyncRack();
            SyncToolBoard();
            SyncSheets();
        }

        /// <summary>Põe o marcador na estação do próximo passo do cômodo atual (HTML: ev, chamado a cada troca de estado).</summary>
        internal void RefreshMarker() => _house.ShowMarker(NextStation.InRoom(State, Navigation.Current));

        private void OnActivated(Hotspot h)
        {
            if (Navigation.Screen == ScreenIds.Mail)
            {
                ActOnMail(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Map)
            {
                ActOnMap(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Visit)
            {
                ActOnVisit(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Measure)
            {
                ActOnMeasure(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Install)
            {
                ActOnInstall(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Memories)
            {
                ActOnMemories(h);
                return;
            }
            if (Navigation.Screen == ScreenIds.Gramophone)
            {
                ActOnGramophone(h);
                return;
            }
            // De perto, só a estação vista responde, com a ação dela (HTML: Pf só no hub; A faz o act do ie.zoom).
            if (_house.Zoomed != null)
            {
                if (h == _house.Zoomed) Act(h);
                return;
            }
            if (TryPullSheet(h)) return;
            if (TryGalleryTable(h)) return;
            if (TryGalleryYard(h)) return;
            GlassFlow.SettleAcceptedWithoutGlass(State, _content);
            // Estação que, por ora, só responde com legenda (HTML: Mw antes de atravessar, abrir tela ou dar zoom).
            var block = StationBlocks.For(State, _content, Navigation.Current, _house.Current.StationId(h));
            if (block != StationBlock.None)
            {
                ShowPlain(BlockText(block));
                return;
            }
            if (TryOpenBench(h)) return;
            if (TryCrate(h)) return;
            // HTML: a estação cad abre o caderno de papel (GWL8.open("cad")).
            if (_notebook != null && Navigation.Current == RoomIds.Shop && _house.Current.StationId(h) == NotebookStation)
            {
                OpenNotebook();
                return;
            }
            // HTML: galStation, o cavalete da oficina abre a estante de pranchas.
            if (_boardsView != null && Navigation.Current == RoomIds.Workshop && _house.Current.StationId(h) == FolderStation)
            {
                OpenBoards();
                return;
            }
            // HTML: as estações com to "T08" abrem as ferramentas (NV.openShop).
            if (_toolsView != null && OpensTheTools(_house.Current.StationId(h)))
            {
                OpenTools();
                return;
            }
            var door = h.GetComponent<RoomDoor>();
            if (door != null)
            {
                Navigation.Enter(door.Target);
                return;
            }
            // Estação "screen": abre a tela 3D por cima do cômodo (HTML: Pf → Ls(n.to, { push: n })).
            var screen = h.GetComponent<ScreenStation>();
            if (screen != null && _house.FindScreen(screen.Target) != null)
            {
                Navigation.OpenScreen(screen.Target);
                return;
            }
            // O muro vazio fica desligado (HTML: off da estação muro).
            if (Navigation.Current == RoomIds.Yard && _house.Current.StationId(h) == DispatchWallStation && IsOff(h)) return;
            if (!_house.Zoom(h)) return;
            // A legenda de perto (HTML: n.caption): por enquanto só as estações que já têm texto portado.
            if (h.GetComponent<CoinTinView>() != null) ShakeTin();
            else if (h.GetComponent<ShopCatView>() is { } cat) LookAtCat(cat);
            else if (Navigation.Current == RoomIds.Yard)
            {
                var id = _house.Current.StationId(h);
                if (id == CartStation)
                {
                    if (DayCard.CartInTheYard(State)) TobinAtTheCart(h, ShowCartCaption);
                    else ShowCartCaption();
                }
                else if (id == MareStation) ShowPlain(_mareCaption.GetLocalizedString());
                else if (id == DispatchWallStation) ShowPlain(DispatchWallCaptionText());
            }
            else if (Navigation.Current == RoomIds.Workshop)
            {
                var id = _house.Current.StationId(h);
                if (id == RackStation) ShowPlain(GlassRackCaptionText());
                else if (id == StoveStation) ShowPlain(_stoveCaption.GetLocalizedString());
            }
            else if (Navigation.Current == RoomIds.Shop)
            {
                var id = _house.Current.StationId(h);
                if (id == SignStation) ShowPlain(SignCaptionText());
                else if (id == BoardStation) ShowPlain(BoardCaptionText());
                else if (id == DrawingStation) ShowPlain(DrawingCaptionText());
                else if (id == CalendarStation) ShowPlain(CalendarCaptionText());
                else if (id == WindowStation) ShowPlain(WindowCaptionText());
                else if (h.GetComponent<PhotoView>() is { } photo) ShowPlain(PhotoCaptionText(photo));
            }
        }

        private void ShowCartCaption() => ShowPlain(CartCaptionText() + (State.ActiveBoard?.Stage == BoardStage.Crate
            ? "<br>" + GalleryCrate(GalleryCrateText.CartHasGlass) : ""));

        /// <summary>
        /// A ação da estação vista de perto (HTML: act). Chacoalhar a lata repete o saldo; o carinho no gato é Juice e
        /// áudio (decisão 6); as outras ações vêm com as telas.
        /// </summary>
        private void Act(Hotspot h)
        {
            if (h.GetComponent<CoinTinView>() != null) ShakeTin();
            else if (h.GetComponent<PhotoView>() is { } photo) FlipPhoto(photo);
            else if (Navigation.Current == RoomIds.Yard && _house.Current.StationId(h) == MareStation) PatMare();
            else if (Navigation.Current == RoomIds.Yard && _house.Current.StationId(h) == CartStation) UnloadTheCart();
            else if (h.GetComponent<ShopCatView>() != null) ShowPlain(Text(_catPet)); // HTML: j_ (o rabo e o ronronar ficam com o Juice)
            else if (Navigation.Current == RoomIds.Workshop && _house.Current.StationId(h) == StoveStation)
            {
                // HTML: GWchaleira (o balanço da chaleira fica com o Juice).
                h.GetComponent<StoveView>().Boil();
                ShowPlain(Text(_kettle));
            }
            else if (Navigation.Current == RoomIds.Shop && _house.Current.StationId(h) == BoardStation) AcceptFromBoard();
            else if (Navigation.Current == RoomIds.Shop && _house.Current.StationId(h) == SignStation) ProposeDayTurn();
            else if (Navigation.Current == RoomIds.Shop && _house.Current.StationId(h) == CalendarStation) OpenCalendarPanel();
            else if (Navigation.Current == RoomIds.Workshop && _house.Current.StationId(h) == RackStation)
            {
                // HTML: de.vid.novo = !1 e NV.t6Estante. A legenda espera embaixo do registro.
                ZoomCaptions.LookAtGlassRack(State);
                ShowPlain(GlassRackCaptionText());
                OpenRackLedger();
            }
        }

        /// <summary>
        /// Aceita de perto a carta guardada no quadro quando o vidro dela chegou (HTML: act do quadro, NV.accept). O
        /// carimbo, os sons e os alfinetes do quadro (vidRefreshQuadro) ficam com o Juice, o áudio e a vista do quadro.
        /// </summary>
        internal void AcceptFromBoard()
        {
            var id = ZoomCaptions.BoardAcceptable(State, _content);
            if (id == null) return;
            OrderFlow.Accept(State, _content, id);
            if (_content.IsCityOrder(id))
                ShowPlain(Format(_boardAcceptedCity, ClientNames.First(OrderClient(id))));
            else
            {
                var p = Array.Find(_orderPlaces, x => x.OrderId == id);
                ShowPlain(Format(_boardAcceptedLetter, p.Place != null && !p.Place.IsEmpty ? p.Place.GetLocalizedString() : ""));
            }
        }

        /// <summary>Vira o retrato e troca a legenda pela do outro lado (HTML: GWfotoVirar). O som A17 fica com o áudio.</summary>
        internal void FlipPhoto(PhotoView photo)
        {
            photo.Flip();
            ShowPlain(PhotoCaptionText(photo));
        }

        /// <summary>A pilha da lata segue o saldo (HTML: lataSync, chamado pelo sync da loja).</summary>
        internal void SyncTin()
        {
            var tin = _house.Find(RoomIds.Shop)?.Station(TinStation)?.GetComponent<CoinTinView>();
            if (tin != null) tin.Sync(State.Coins);
        }

        /// <summary>O peitoril do janelão mostra os vitrais entregues (HTML: ge.sillRefresh, chamado pelo sync da loja).</summary>
        internal void SyncShopWindow()
        {
            if (Navigation.Current != RoomIds.Shop) return;
            var window = _house.Find(RoomIds.Shop)?.GetComponentInChildren<ShopWindowView>(true);
            if (window != null) window.ShowDelivered(SillMini.Delivered(State, _content).ConvertAll<Texture>(WindowPicture));
        }

        /// <summary>
        /// Chacoalhar a lata mostra o saldo numa legenda (HTML: stl.act). A linha do desejo (wishLata) é da lista de
        /// desejos, fora do porte (decisão 3); o tremor e o som ficam para o Juice e o áudio.
        /// </summary>
        internal void ShakeTin()
        {
            SyncTin();
            var text = new LocalizedString(_tinBalance.TableReference, _tinBalance.TableEntryReference)
            {
                Arguments = new object[] { State.Coins },
            };
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = text },
                Time.realtimeSinceStartupAsDouble);
        }

        private const string SignStation = "placa";
        private const string MailStation = "cor";
        private const string NotebookStation = "cad";

        private static string Language => LocalizationSettings.SelectedLocale?.Identifier.Code;
        private const string CalendarStation = "cal";
        private const string WindowStation = "vitr";
        private const string StoveStation = "forno";
        private const string CartStation = "carroca";
        private const string MareStation = "egua";
        private const string BoardStation = "quadro";
        private const string DrawingStation = "vidi";
        private const string PhotoStation = "foto";

        // HTML: correio enter → Bt(0.45, next/finish); n.finish → Bt(1.4, St.leave).
        internal const float MailEnterDelay = 0.45f;
        internal const float MailLeaveDelay = 1.4f;

        // HTML: n.finish, ga.fim → Bt(0.15, sai).
        internal const float MailLeaveAfterCaption = 0.15f;
        private const string DispatchWallStation = "muro";

        /// <summary>A legenda de perto da placa (HTML: ge.st placa, caption).</summary>
        internal string SignCaptionText()
        {
            var c = ZoomCaptions.Sign(State);
            var text = (c.OrderInProgress ? _signCaptionOrder : _signCaption).GetLocalizedString();
            return c.GlassComing ? text + _signGlassComing.GetLocalizedString() : text;
        }

        /// <summary>A legenda de perto do calendário (HTML: cal.caption (S-12): data longa, encomenda e o que vem a caminho).</summary>
        internal string CalendarCaptionText()
        {
            var c = ZoomCaptions.Calendar(State);
            var date = new LocalizedString(_calendarDate.TableReference, _calendarDate.TableEntryReference)
            {
                Arguments = new object[]
                {
                    _weekdays[(int)c.Date.DayOfWeek].GetLocalizedString(), c.Date.Day,
                    _months[c.Date.Month - 1].GetLocalizedString(),
                },
            };
            var text = date.GetLocalizedString() + ".";
            var title = OrderTitle(c.OrderInProgress);
            if (title != null)
            {
                var order = new LocalizedString(_calendarOrder.TableReference, _calendarOrder.TableEntryReference)
                {
                    Arguments = new object[] { title },
                };
                text += order.GetLocalizedString();
            }
            if (_panelTexts.Length < 3) return text;
            // HTML: cal.caption (S-12), " A caminho: {itens}" ou " Nada a caminho.", com o q.txt de cada item.
            var arriving = DayTurn.Arriving(State, _content);
            return text + " " + (arriving.Count > 0
                ? WeekendWording.Apply(Format(_turnLater, ArrivingList(arriving)), Language, State.Day)
                : PanelText(2));
        }

        /// <summary>
        /// A legenda da vitrine (HTML: GW94vitrCaption). Sem o caco azul (decisão 3), NV.cacoPosto() é sempre verdade e
        /// a vitrine está sempre inteira.
        /// </summary>
        internal string WindowCaptionText() => Format(_windowCaption, _windowWhole.GetLocalizedString());

        /// <summary>
        /// A legenda da foto de 1889 (HTML: GW94fotoCaption, com cacoPosto sempre verdade): a citação na frente, ou as
        /// duas frases da Ada no verso.
        /// </summary>
        internal string PhotoCaptionText(PhotoView photo)
        {
            if (photo.Flipped)
                return Format(_photoBack, _photoBackFirst.GetLocalizedString(), _photoBackSecond.GetLocalizedString());
            // HTML: <br><small>…</small>; o rich text do UI Toolkit não tem <small>, então vai <size=83%>.
            return _photoFrontStart.GetLocalizedString() + _photoClinging.GetLocalizedString()
                + _photoFrontEnd.GetLocalizedString() + "<br><size=83%>" + _photoBehind.GetLocalizedString() + "</size>";
        }

        /// <summary>
        /// A legenda da estante de vidro (C02; HTML: ge.st vidros, caption). A lista do estoque que o HTML monta não
        /// aparece: o texto de estante.legenda não tem {lista}.
        /// </summary>
        internal string GlassRackCaptionText()
        {
            var c = ZoomCaptions.GlassRack(State);
            var text = c.JustArrived ? _rackJustArrived.GetLocalizedString() : "";
            if (c.Counted)
            {
                text += _rackCounted.GetLocalizedString();
                if (c.Coming != null) text += " · " + Format(_rackComing, GlassList(c.Coming));
                text += ".";
            }
            else text += _rackStock.GetLocalizedString();
            text += " <i>“" + _rackAdaOffcuts.GetLocalizedString() + "”</i> — A.";
            if (!c.AnyBuilt) text += " " + _rackNothingBuilt.GetLocalizedString() + ".";
            return text;
        }

        /// <summary>A legenda do quadro de encomendas (C01; HTML: ge.st quadro, caption).</summary>
        internal string BoardCaptionText()
        {
            var b = ZoomCaptions.Board(State, _content);
            if (b.PinnedOrder != null) return Format(_boardPinned, OrderClient(b.PinnedOrder), OrderTitle(b.PinnedOrder));
            if (b.GuardedOrder != null)
            {
                var head = "\u201C" + OrderTitle(b.GuardedOrder) + "\u201D \u00B7 ";
                if (b.Missing.Count == 0) return head + _boardReady.GetLocalizedString() + ".";
                var where = b.CargoInYard ? _boardCartInYard : b.GlassOrdered ? _boardGlassComing : _boardBuyGlass;
                return head + Format(_boardGuarded, GlassList(b.Missing)) + where.GetLocalizedString();
            }
            if (b.Delivered == 0) return _boardEmpty.GetLocalizedString();
            var count = b.Delivered == 1
                ? _boardDeliveredOne.GetLocalizedString()
                : Format(_boardDeliveredMany, b.Delivered - 2 < _boardNumbers.Length
                    ? _boardNumbers[b.Delivered - 2].GetLocalizedString() : b.Delivered.ToString());
            return Format(_boardDelivered, count);
        }

        /// <summary>A legenda do desenho da encomenda (C01; HTML: ge.st vidi, caption).</summary>
        internal string DrawingCaptionText()
        {
            var d = ZoomCaptions.Drawing(State, _content);
            if (d.OrderId == null) return _drawingEmpty.GetLocalizedString();
            if (d.NotMeasured)
            {
                var first = ClientNames.First(OrderClient(d.OrderId));
                return Format(_drawingNotMeasured, OrderTitle(d.OrderId), first, first);
            }
            return Format(_drawingMeasured, OrderTitle(d.OrderId), SizeText(d.Size),
                d.ByLetter ? Format(_drawingSentBy, OrderClient(d.OrderId)) : "");
        }

        // HTML: NV.dimTxt (com a medida tirada).
        private string SizeText(WindowSize s)
        {
            if (s.Round) return "\u00D8 " + s.Width + " cm";
            var text = s.Width + " \u00D7 " + s.Height + " cm";
            return s.Arch == ArchKind.None ? text : text + " \u00B7 " + _archNames[(int)s.Arch - 1].GetLocalizedString();
        }

        private string OrderClient(string orderId)
        {
            foreach (var t in _orderTitles)
                if (t.OrderId == orderId && t.Client != null && !t.Client.IsEmpty) return t.Client.GetLocalizedString();
            return "";
        }

        /// <summary>A legenda da charrete do Sr. Tobin (C03; HTML: ge.st carroca, caption).</summary>
        internal string CartCaptionText()
        {
            var c = ZoomCaptions.Cart(State);
            if (c.Cargo != null) return Format(_cartCargo, GlassList(c.Cargo));
            if (c.CrateOnCart) return _cartCrate.GetLocalizedString();
            var text = _cartDefault.GetLocalizedString();
            return c.GlassOrdered ? text + " " + _cartGlassTomorrow.GetLocalizedString() : text;
        }

        /// <summary>
        /// A legenda do muro dos despachos (C03; HTML: NV.muroTexto): o título e as 6 últimas etiquetas, da mais nova
        /// à mais velha, cada uma com o lugar, o vitral em itálico e a data curta.
        /// </summary>
        internal string DispatchWallCaptionText()
        {
            var lines = new List<string>();
            foreach (var label in ZoomCaptions.DispatchWallCaption(State))
            {
                var line = DispatchPlace(label);
                var name = StainedGlassName(label.OrderId != null
                    ? Array.Find(_orderPlaces, x => x.OrderId == label.OrderId).StainedGlass
                    : label.StainedGlass);
                if (!string.IsNullOrEmpty(name)) line += " · <i>" + name + "</i>";
                if (label.Day > 0) line += " · " + ShortDate(label.Day);
                lines.Add(line);
            }
            return _dispatchWallTitle.GetLocalizedString() + string.Join("<br>", lines);
        }

        private string StainedGlassName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            var n = Array.Find(_stainedGlassNames, x => string.Equals(x.StainedGlass, id, StringComparison.OrdinalIgnoreCase));
            return n.Name == null || n.Name.IsEmpty ? "" : n.Name.GetLocalizedString();
        }

        private string ShortDate(int day)
        {
            var date = CalendarRules.DateOfDay(day);
            return Format(_shortDate, date.Day, _months[date.Month - 1].GetLocalizedString());
        }

        private int _marePats;

        /// <summary>
        /// Carinho na égua: uma fala do Sr. Tobin (HTML: NV.eguaCarinho). O balanço de 2 s é Juice (decisão 6); a conta
        /// é da sessão, como NV._eguaN.
        /// </summary>
        internal void PatMare()
        {
            _marePats++;
            ShowPlain(_marePatLines[ZoomCaptions.MarePatLine(_marePats, State.Day)].GetLocalizedString());
        }

        /// <summary>"Rubis 0,6 m² · Azuis 0,2 m²" na ordem das chaves (HTML: NV.vidLista, NV.m2Txt).</summary>
        private string GlassList(GlassAmounts amounts)
        {
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo;
            var separator = culture != null ? culture.NumberFormat.NumberDecimalSeparator[0] : ',';
            var parts = new List<string>();
            foreach (var f in amounts.Families)
            {
                var i = Array.IndexOf(GlassFlow.Families, f);
                var name = i >= 0 && i < _glassFamilies.Length ? _glassFamilies[i].GetLocalizedString() : f;
                parts.Add(name + " " + GlassRules.FormatSquareMeters(amounts.Get(f), separator));
            }
            return string.Join(" · ", parts);
        }

        private static string Format(LocalizedString format, params object[] args) =>
            new LocalizedString(format.TableReference, format.TableEntryReference) { Arguments = args }.GetLocalizedString();

        private string OrderTitle(string orderId)
        {
            if (orderId == null) return null;
            foreach (var t in _orderTitles)
                if (t.OrderId == orderId && t.Title != null && !t.Title.IsEmpty) return t.Title.GetLocalizedString();
            return orderId;
        }

        /// <summary>
        /// Abre uma legenda já montada de vários pedaços. A língua só muda recarregando no HTML (A01), então montar na
        /// hora basta.
        /// </summary>
        private void ShowPlain(string text)
        {
            var body = new LocalizedString(_plainText.TableReference, _plainText.TableEntryReference)
            {
                Arguments = new object[] { text },
            };
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = body },
                Time.realtimeSinceStartupAsDouble);
        }

        private const string TinStation = "lata";
        private const string CatStation = "gato";
        private const string RackStation = "vidros";

        /// <summary>Os lençóis do cômodo seguem o estado (HTML: NV.makeSheets, chamado ao montar a casa).</summary>
        internal void SyncSheets()
        {
            var room = _house.Current;
            if (room == null) return;
            foreach (var h in room.Hotspots)
            {
                var sheet = h.GetComponent<DustSheetView>();
                if (sheet == null) continue;
                var id = room.StationId(h);
                sheet.Show(DustSheets.IsCovered(State, room.Id, id));
            }
        }

        /// <summary>
        /// Ativar uma estação coberta puxa o lençol em vez da ação dela (HTML: Pf → NV.pullSheet). O pano some na hora
        /// (a queda, a poeira e o som ficam para o Juice e o áudio) e o marcador do próximo passo é recalculado.
        /// </summary>
        private bool TryPullSheet(Hotspot h)
        {
            var sheet = h.GetComponent<DustSheetView>();
            var room = _house.Current;
            var id = room?.StationId(h);
            if (sheet == null || !DustSheets.IsCovered(State, room?.Id, id)) return false;
            ProductionFlow.PullSheet(State, id);
            sheet.Show(false);
            RefreshMarker();
            return true;
        }

        /// <summary>As folhas da estante de vidro seguem o estoque (HTML: T14 #10, lido a cada quadro no HTML).</summary>
        internal void SyncRack()
        {
            var rack = _house.Find(RoomIds.Workshop)?.Station(RackStation)?.GetComponent<GlassRackView>();
            if (rack != null) rack.Sync(State.Glass);
        }

        /// <summary>A prateleira sob o quadro mostra as ferramentas que já chegaram (HTML: NV.t6Tools).</summary>
        internal void SyncToolBoard()
        {
            var board = _house.Find(RoomIds.Workshop)?.Station(ToolBoardStation)?.GetComponent<ToolBoardView>();
            if (board != null) board.Sync(State);
        }

        /// <summary>O gato vai ao lugar da hora (HTML: catSync, chamado ao mudar a hora e ao montar a loja).</summary>
        internal void SyncCat()
        {
            var cat = _house.Find(RoomIds.Shop)?.Station(CatStation)?.GetComponent<ShopCatView>();
            if (cat != null) cat.Place(_house.Hour);
        }

        /// <summary>
        /// Olhar o gato mostra a legenda do canto da hora (HTML: caption da estação gato). O carinho (j_: animação e
        /// ronronar) é Juice e áudio, fora do porte (decisão 6).
        /// </summary>
        internal void LookAtCat(ShopCatView cat)
        {
            var caption = cat.Caption;
            if (caption == null || caption.IsEmpty) return;
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = caption },
                Time.realtimeSinceStartupAsDouble);
        }
    }
}
