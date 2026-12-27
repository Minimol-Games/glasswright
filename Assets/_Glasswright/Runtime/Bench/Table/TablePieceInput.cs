using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D04 · pega, arrasta e solta as peças da mesa com o mouse e com o cursor do gamepad, como a bancada do HTML
    /// (pointerdown, Q7, pointermove, A6): o botão esquerdo (ou A, no cursor) pega a peça sob o ponteiro (ou a até
    /// 14 px de tela) e ela segue esse ponteiro até soltar, quando tenta encaixar; botão direito, R, LB ou RB giram a
    /// peça na mão ou a do ponteiro (o cursor, nos botões do gamepad), a roda (ou gatilhos, pela câmera) com a peça na mão gira no
    /// máximo a cada 160 ms, e o clique duplo (X no gamepad) vira a peça; com Shift, o clique duplo desfaz o bloco
    /// (HTML: ftq_desfazerBloco). Peça de um bloco leva o bloco junto (<see cref="BenchTable.HeldPieces"/>). O cursor
    /// parado é puxado para a peça mais perto. Girar e virar seguem as opções da mesa. As ações vêm do mapa Bench, ligadas no Inspector; a mesa vem
    /// por <see cref="Init"/>.
    /// D03 · com a limpeza (<see cref="TableCleaning"/>), o aperto vai primeiro ao pano (HTML: pointerdown, o ramo de
    /// K antes de pecaEm): no preparar e com o pano ligado, o botão esquerdo (ou A, no cursor) passa o pano, e o
    /// ponteiro que apertou leva o traço até soltar.
    /// D06 · com a solda (<see cref="SetSolder"/>), o aperto vai ao ferro e as peças ficam paradas (HTML: pointerdown,
    /// pointermove e pointerup com S = "soldar"): o botão esquerdo (ou A, no cursor) segura o ferro na junta, o
    /// ponteiro que apertou marca a junta sob ele, e soltar o botão solta a gota.
    /// </summary>
    public sealed class TablePieceInput : MonoBehaviour, ISuspendable
    {
        [SerializeField] private TableCameraRig _rig;

        [Tooltip("O cursor do gamepad; vazio = só o mouse.")]
        [SerializeField] private TableGamepadCursor _cursor;

        [Header("Input Actions (mapa Bench)")]
        [Tooltip("D07, D08 · as telas por cima da mesa: o aperto sobre um elemento delas (o botão de pular, a barra de " +
                 "ferramentas) não pega o pano nem a peça.")]
        [SerializeField] private UIDocument[] _overlays;

        [SerializeField] private InputActionReference _point;
        [SerializeField] private InputActionReference _press;
        [SerializeField] private InputActionReference _rotate;
        [SerializeField] private InputActionReference _scroll;
        [SerializeField] private InputActionReference _padFlip;
        [SerializeField] private InputActionReference _clusterModifier;

        [Tooltip("D06 · as setas escolhem a junta da solda (HTML: teclaChave).")]
        [SerializeField] private InputActionReference _solderArrow;

        [Tooltip("D06 · Espaço, Enter e A seguram e soltam o ferro (HTML: teclaChave).")]
        [SerializeField] private InputActionReference _solderKey;

        [Header("D08 · ferramentas pelas teclas (HTML: vs)")]
        [Tooltip("B: \"Ver só: borda\", só na montagem.")]
        [SerializeField] private InputActionReference _borderFilter;

        [Tooltip("K: \"Ver só: chumbo\", só na montagem.")]
        [SerializeField] private InputActionReference _leadFilter;

        [Tooltip("E: espalhar as peças soltas (fora da solda).")]
        [SerializeField] private InputActionReference _spread;

        [Tooltip("J: juntar as peças soltas, só na montagem.")]
        [SerializeField] private InputActionReference _gather;

        [Tooltip("Q: mostrar ou esconder o desenho de referência.")]
        [SerializeField] private InputActionReference _reference;

        [Header("D08 · seleção (HTML: pointerdown com Shift/Ctrl/Alt, es)")]
        [Tooltip("Shift ou Ctrl: o clique alterna a peça na seleção; arrastar na mesa vazia faz o retângulo.")]
        [SerializeField] private InputActionReference _selectModifier;

        [Tooltip("Alt: arrastar na mesa vazia faz o laço.")]
        [SerializeField] private InputActionReference _lassoModifier;

        [Tooltip("Esc ou B: solta a seleção (HTML: esc, selecao.clear()).")]
        [SerializeField] private InputActionReference _cancel;

        [Tooltip("Gatilho esquerdo: o cursor do gamepad pinta a seleção (HTML: pintarSelecao).")]
        [SerializeField] private InputActionReference _padPaint;

        [Header("D08 · montes (HTML: bandejas e novo_monte)")]
        [Tooltip("T ou Y: mostrar ou esconder o trilho de montes.")]
        [SerializeField] private InputActionReference _piles;

        [Tooltip("N: novo monte com a seleção, ou com a peça sob o ponteiro.")]
        [SerializeField] private InputActionReference _newPile;
        [SerializeField] private InputActionReference _undo;

        [Header("D08 · localizador (HTML: k2, F10)")]
        [Tooltip("F: localiza a peça na mão, ou a última sob o ponteiro.")]
        [SerializeField] private InputActionReference _locator;

        [Header("D08 · lupa (HTML: w, F11)")]
        [Tooltip("L: liga e desliga a lupa.")]
        [SerializeField] private InputActionReference _magnifier;

        [Header("D08 · peça contra a luz (HTML: contra_luz, F12)")]
        [Tooltip("Espaço (R3 no gamepad), segurado: ergue a peça sob o ponteiro contra a luz.")]
        [SerializeField] private InputActionReference _closeUp;

        [Tooltip("D03 · o pano na mão, com vidro sujo na mesa (HTML: pano, C).")]
        [SerializeField] private InputActionReference _cloth;

        [Tooltip("HTML: acesso.alternar: um toque ergue a peça e outro desce. Na mesa do jogo vem das opções.")]
        [SerializeField] private bool _toggleHold;

        /// <summary>D08 · um toque ergue a peça contra a luz e outro desce (HTML: acesso.alternar).</summary>
        public bool ToggleHold
        {
            get => _toggleHold;
            set => _toggleHold = value;
        }

        private readonly PieceClickTiming _timing = new PieceClickTiming();
        private readonly List<double2> _targets = new List<double2>();
        private BenchTable _table;
        private bool _canMagnify;
        private TableCleaning _cleaning;
        private bool _heldByPad;
        private bool _clothByPad;
        private double2 _clothAt;
        private TableSolder _solder;
        private bool _solderByPad;
        private double2? _solderAt;
        private double2? _solderPadAt;
        private Vector2 _solderArrowAt;
        private TablePolish _polish;
        private double2 _polishOrigin;
        private bool _polishByPad;
        private double2? _polishAt;
        private TableSelection _selection;
        private double2? _boxFrom;
        private double2 _boxTo;
        private readonly List<double2> _lasso = new List<double2>();

        // D08 · HTML: c2, a aba de um tapete apertada (o monte, o ponto da tela e do mundo, as peças que vão junto).
        private sealed class MatDrag
        {
            public TablePile Pile;
            public double2 From;
            public double2 World;
            public IReadOnlyList<TablePiece> Members;
            public bool Moved;
            public bool ByPad;
        }

        private MatDrag _matDrag;
        private const double MatDragStart = 5; // HTML: ha, 5 px antes de mexer o tapete

        // HTML: pa, o ponto do tapete na mão fica entre (120, 100) e (1700, 1060) da tela.
        private const double MatClampX0 = 120, MatClampX1 = 1700, MatClampY0 = 100, MatClampY1 = 1060;
        private bool _lassoOn;

        // HTML: t2, um ponto novo no laço quando o ponteiro anda mais de 6 px.
        private const double LassoStep = 6;
        private const double ReturnDistance = 6; // HTML: A6, a peça tirada do trilho e solta a até 6 px volta à mesa

        // D08 · HTML: q.doTrilho, a peça na mão veio da grade de um monte: o monte e o ponto da tela onde saiu.
        private string _fromPile;
        private double2 _fromPileAt;

        /// <summary>Alguma peça mudou de lugar, de giro, de face ou de ordem (para redesenhar as soltas).</summary>
        public event Action Changed;

        /// <summary>
        /// D11 · um desfazer pedido: o nome do passo desfeito (HTML: o nome do lembrar), ou null quando o Ctrl+Z não
        /// tinha o que desfazer (HTML: d2(desfeito.nada)).
        /// </summary>
        public event Action<string> Undone;

        /// <summary>
        /// D10 · o jogador usou uma ferramenta, com o id do HTML (<see cref="ToolIntro"/>): o botão da barra, a tecla, o
        /// "Novo monte" pela tecla e as sugestões dos montes (HTML: ftxA_usou nos cliques, nas teclas, no novo_monte e
        /// no uso "sugerir").
        /// </summary>
        public event Action<string> ToolUsed;

        /// <summary>A mesa que o jogador mexe e a limpeza dela (D03, opcional); null desliga.</summary>
        public void Init(BenchTable table, TableCleaning cleaning = null)
        {
            if (_table?.Held != null) _table.Drop();
            _cleaning?.Release();
            _table = table;
            _cleaning = cleaning;
            _selection = table != null ? new TableSelection(table) : null;
            _boxFrom = null;
            _lassoOn = false;
            _lasso.Clear();
            _solder?.Release();
            _solder = null;
            _polish?.Release();
            _polish = null;
            _fromPile = null;
            PilesShown = false;
            Suggestions = null;
            _matDrag = null;
            HoverHandle = null;
            HoverPiece = null;
            CloseUp.Clear();
        }

        /// <summary>D08 · o trilho de montes na tela, para soltar peças nele e perguntar onde cairiam.</summary>
        public IBenchPiles Piles { get; set; }

        /// <summary>D08 · o trilho de montes está ligado (HTML: x2.visivel), mudado pela tecla, pelo botão e pelo N.</summary>
        public bool PilesShown { get; set; }

        /// <summary>D08 · há Montes pela cor (L01; HTML: f.disponivel("bandejasCor")).</summary>
        public bool SuggestByColor { get; set; }

        /// <summary>D08 · há Montes pela forma (L02; HTML: f.disponivel("bandejasForma")).</summary>
        public bool SuggestByShape { get; set; }

        /// <summary>D08 · as sugestões do diálogo aberto (HTML: a1), ou null.</summary>
        public PileSuggestions Suggestions { get; private set; }

        /// <summary>D08 · o monte cuja aba de tapete está sob o ponteiro, sem peça sob ele (HTML: alcaHover).</summary>
        public string HoverHandle { get; private set; }

        /// <summary>D08 · a última peça solta sob o ponteiro na mesa, ou null (HTML: W).</summary>
        public TablePiece HoverPiece { get; private set; }

        /// <summary>D08 · o localizador está à mão (HTML: f.disponivel("localizador")).</summary>
        public bool CanLocate { get; set; }

        /// <summary>D08 · a lupa está à mão (HTML: f.disponivel("lupa")); sem ela a lupa desliga.</summary>
        public bool CanMagnify
        {
            get => _canMagnify;
            set
            {
                _canMagnify = value;
                if (!value) MagnifierOn = false;
            }
        }

        /// <summary>D08 · a peça contra a luz (HTML: P e I).</summary>
        public TableCloseUp CloseUp { get; } = new TableCloseUp();

        /// <summary>D11 · o nome da tecla da peça contra a luz, para a dica do segredo (HTML: S1("contra_luz")).</summary>
        public string CloseUpKey => _closeUp != null && _closeUp.action != null
            ? _closeUp.action.GetBindingDisplayString()
            : null;

        /// <summary>D08 · a lupa ligada (HTML: w), pela tecla L e pelo botão; só aparece na montagem.</summary>
        public bool MagnifierOn { get; set; }

        /// <summary>
        /// D08 · o ponteiro na tela lógica: o cursor do gamepad à vista, ou o mouse sobre a mesa; null fora dela (HTML:
        /// R.mouse, com x ou y negativo fora do canvas).
        /// </summary>
        public double2? Pointer { get; private set; }

        /// <summary>
        /// D10 · o ponteiro andou ou apertou sobre a mesa neste quadro (HTML: pointermove e pointerdown do canvas, que
        /// zeram o parado da mão-guia).
        /// </summary>
        public event Action PointerActive;

        /// <summary>
        /// D11 · uma ajuda que tira o "sem ajuda" do recorde foi usada (HTML: o1): "borda", "lupa" (só ao ligar),
        /// "localizador" (só ao achar) e "sugestoes" (só com sugestões aplicadas ou a mesa arrumada).
        /// </summary>
        public event Action<string> AidUsed;

        private double2? _lastPointer;

        /// <summary>D08 · uma aba de tapete está sendo arrastada (HTML: c2 com moveu).</summary>
        public bool DraggingMat => _matDrag != null && _matDrag.Moved;

        /// <summary>
        /// D06 · liga a solda: o aperto passa ao ferro (HTML: ca, S = "soldar"); null volta às peças. A peça na mão
        /// cai.
        /// </summary>
        public void SetSolder(TableSolder solder)
        {
            if (_table?.Held != null)
            {
                _table.Drop();
                Changed?.Invoke();
            }
            _cleaning?.Release();
            _solder?.Release();
            _solder = solder;
            // D08 · HTML: ca, a solda esconde o trilho (x2.mostrar(false)).
            if (solder != null) PilesShown = false;
            _solderAt = null;
            _solderPadAt = null;
        }

        /// <summary>
        /// D07 · liga o polimento: o aperto passa ao pano do pó de giz, em px do tabuleiro a partir de
        /// <paramref name="boardOrigin"/> (HTML: o canvas .ftq-giz com pointerdown, pointermove e pointerup). A solda
        /// sai do input; null volta às peças.
        /// </summary>
        public void SetPolish(TablePolish polish, double2 boardOrigin)
        {
            _solder?.Release();
            _solder = null;
            _polish?.Release();
            _polish = polish;
            _polishOrigin = boardOrigin;
            _polishAt = null;
        }

        /// <summary>
        /// D03 · liga ou desliga o pano no montar (HTML: L2, o botão do pano). Devolve false fora do montar ou sem a
        /// limpeza.
        /// </summary>
        public bool ToggleCloth() => _cleaning != null && _cleaning.ToggleCloth();

        /// <summary>D08 · a seleção de peças da mesa (HTML: mesa.selecao); null sem mesa.</summary>
        public TableSelection Selection => _selection;

        /// <summary>D08 · o retângulo em curso, de um canto ao outro em px lógicos da tela (HTML: G), ou null.</summary>
        public (double2 From, double2 To)? Marquee => _boxFrom is double2 f ? (f, _boxTo) : null;

        /// <summary>D08 · os pontos do laço em curso, em px lógicos da tela (HTML: t2); vazio sem laço.</summary>
        public IReadOnlyList<double2> Lasso => _lasso;

        /// <summary>
        /// D08 · a barra da seleção pode aparecer: 2 ou mais peças, nada na mão, sem retângulo nem laço, na montagem
        /// (HTML: as).
        /// </summary>
        public bool SelectionBarVisible => _selection != null && _selection.Count >= 2 && _table.Held == null &&
                                           _boxFrom == null && !_lassoOn && Assembling;

        /// <summary>D08 · uma tela por cima (o Estojo) segura o input da mesa.</summary>
        public bool Blocked { get; set; }

        /// <summary>D08 · um botão da barra da seleção (HTML: .t06-selbar).</summary>
        public void SpreadSelectionHere()
        {
            if (_selection == null || !Assembling) return;
            _selection.SpreadHere();
            Changed?.Invoke();
        }

        /// <summary>D08 · "Juntar aqui" da barra da seleção (HTML: juntarEm(D, L7(D), 40)).</summary>
        public void GatherSelectionHere()
        {
            if (_selection == null || !Assembling) return;
            _selection.GatherHere();
            Changed?.Invoke();
        }

        /// <summary>D08 · o ✕ da barra da seleção (HTML: selecao.clear()).</summary>
        public void ClearSelection() => _selection?.Clear();

        /// <summary>Há peça na mão (HTML: q).</summary>
        public bool Holding => _table?.Held != null;

        /// <summary>A roda gira a peça na mão (rotação ligada); senão, com a peça na mão, ela ainda dá zoom.</summary>
        public bool RotatesWithWheel => _table != null && _table.Setup.Rotation;

        /// <summary>
        /// O ponteiro em <paramref name="screen"/> (px lógicos da tela) é das peças: há peça na mão ou sob ele, e a
        /// mesa não deve ser arrastada (HTML: pointerdown só arrasta a mesa vazia).
        /// </summary>
        public bool Claims(double2 screen)
        {
            if (_table == null || _rig == null) return false;
            if (_table.Held != null) return true;
            // D08 · o aperto numa tela por cima (barra, trilho de montes) não arrasta a mesa (HTML: o DOM fica com ele).
            if (OverUi(_rig.Viewport.ToPixel(screen))) return true;
            // D06 · HTML: pointerdown com S = "soldar" volta antes de arrastar a mesa; D07 · e no polir também.
            if (_solder != null || _polish != null) return true;
            // D08 · HTML: na montagem, Shift/Ctrl e Alt na mesa vazia fazem o retângulo e o laço, não arrastam a mesa.
            if (_boxFrom != null || _lassoOn || _matDrag != null) return true;
            if (Assembling && (IsHeld(_selectModifier) || IsHeld(_lassoModifier))) return true;
            // D03 · HTML: no preparar e com o pano ligado, o aperto nunca arrasta a mesa.
            if (_cleaning != null && (_cleaning.Stage == BenchStage.Prepare || _cleaning.ClothOn ||
                _cleaning.Stroking)) return true;
            var cam = _rig.Model;
            var world = cam.ScreenToWorld(screen);
            // D08 · HTML: pointerdown, a aba do tapete pega antes de arrastar a mesa.
            if (Assembling && _table.Piles.HandleAt(world, cam.Zoom) != null) return true;
            return _table.PieceNear(world, cam.Zoom) != null;
        }

        /// <summary>
        /// Um giro da roda com a peça na mão (HTML: wheel com q): gira, no máximo a cada 160 ms. Para a roda do
        /// gamepad (gatilhos), que a câmera lê.
        /// </summary>
        public void WheelRotate()
        {
            if (_table?.Held == null || !_table.Setup.Rotation || !_timing.WheelRotate(Time.unscaledTimeAsDouble))
                return;
            _table.Rotate(_table.Held);
            Changed?.Invoke();
        }

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
            if (_table?.Held != null)
            {
                _table.Drop();
                Changed?.Invoke();
            }
            _cleaning?.Release();
            _solder?.Release();
            _polish?.Release();
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _point;
            yield return _press;
            yield return _rotate;
            yield return _scroll;
            yield return _padFlip;
            yield return _clusterModifier;
            yield return _solderArrow;
            yield return _solderKey;
            yield return _borderFilter;
            yield return _leadFilter;
            yield return _spread;
            yield return _gather;
            yield return _reference;
            yield return _selectModifier;
            yield return _lassoModifier;
            yield return _cancel;
            yield return _padPaint;
            yield return _piles;
            yield return _newPile;
            yield return _undo;
            yield return _locator;
            yield return _magnifier;
            yield return _closeUp;
            yield return _cloth;
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (_table == null || _rig == null || Blocked || Suspended) return;
            var cam = _rig.Model;
            var time = Time.unscaledTimeAsDouble;
            var changed = false;

            var pixel = Read<Vector2>(_point);
            var mouseOnTable = _rig.Viewport.Contains(new double2(pixel.x, pixel.y));
            var mouse = _rig.ToLogical(pixel);
            var pad = _cursor != null && _cursor.isActiveAndEnabled;
            Pointer = pad && _cursor.Visible ? _cursor.Position : mouseOnTable ? mouse : (double2?)null;

            // HTML: dc/lc, o cursor parado vai à peça solta mais perto, ou à junta aberta da solda (D06, soldaAlvos).
            if (pad && !_cursor.MovedThisFrame)
            {
                _targets.Clear();
                foreach (var p in _table.Pieces)
                    if (!p.Placed && !p.Held && !p.OffTable)
                        _targets.Add(cam.WorldToScreen(p.Position));
                if (_solder != null && _solder.State == SolderState.Waiting)
                    foreach (var j in _solder.Plan.Keys)
                        if (!j.Seated)
                            _targets.Add(cam.WorldToScreen(j.Position));
                _cursor.Model.Attract(_targets, Time.unscaledDeltaTime, _cursor.Pressed);
            }

            if (_polish != null)
            {
                Polish(mouse, mouseOnTable, pad, cam);
                return;
            }
            if (_solder != null)
            {
                Solder(mouse, mouseOnTable, pad, cam);
                return;
            }

            changed |= Tools(cam);

            // D08 · HTML: as, a seleção perde as encaixadas, as escondidas e as travadas; Esc ou B a soltam (esc).
            _selection.Prune();
            if (Pressed(_cancel) && _table.Held == null && _selection.Count > 0) _selection.Clear();

            // D03 · o pano: o traço segue o ponteiro que apertou, só quando ele anda (HTML: ha com K), e termina ao
            // soltar (HTML: A6).
            if (_cleaning != null && _cleaning.Stroking)
            {
                var at = _clothByPad ? (pad ? _cursor.Position : _clothAt) : mouse;
                if (!at.Equals(_clothAt))
                {
                    _clothAt = at;
                    changed |= _cleaning.Move(cam.ScreenToWorld(at), at);
                }
                var up = _clothByPad ? !pad || _cursor.ReleasedThisFrame : Released(_press);
                if (up) changed |= _cleaning.Release();
            }

            // Mouse: o pano primeiro; senão pegar, com o clique duplo que vira (com Shift, desfaz o bloco: HTML
            // ftq_desfazerBloco).
            // D08 · o aperto sobre a barra de ferramentas, a faixa ou o Estojo fica com a UI.
            var mouseDown = Pressed(_press) && mouseOnTable && !OverUi(pixel);
            var padDown = pad && _cursor.PressedThisFrame && !OverUi(_rig.Viewport.ToPixel(_cursor.Position));
            if (mouseDown || padDown || Pointer.HasValue && !Nullable.Equals(Pointer, _lastPointer)) PointerActive?.Invoke();
            _lastPointer = Pointer;
            if (mouseDown && Cloth(mouse, cam, false))
                changed = true;
            else if (mouseDown)
            {
                var world = cam.ScreenToWorld(mouse);
                if (_timing.Click(time, mouse))
                {
                    if (IsHeld(_clusterModifier) && _table.BreakCluster(_table.PieceAt(world))) changed = true;
                    else if (_table.Setup.Flips) changed |= Flip(_table.Held ?? _table.PieceAt(world));
                }

                if (_table.Held == null) changed |= Press(world, mouse, cam, false);
            }

            // D08 · o retângulo e o laço seguem o mouse até soltar (HTML: ha e A6 com G e t2).
            changed |= Marks(mouse, cam);

            // D08 · a aba do tapete na mão leva o tapete; o clique sem arrastar abre o menu dele (HTML: ha e A6 com c2).
            changed |= DragMat(mouse, pixel, pad, cam);
            HoverHandle = HandleUnder(pad && _cursor.Visible ? _cursor.Position : mouse, cam);
            // D08 · HTML: W = pecaEm no pointermove da mesa; fora dela (na barra, por exemplo) fica a última.
            if (pad && _cursor.Visible)
            {
                if (!OverUi(_rig.Viewport.ToPixel(_cursor.Position)))
                    HoverPiece = _table.PieceAt(cam.ScreenToWorld(_cursor.Position));
            }
            else if (mouseOnTable && !OverUi(pixel))
                HoverPiece = _table.PieceAt(cam.ScreenToWorld(mouse));

            // Gamepad: A passa o pano ou pega no cursor; X vira a peça sob ele (HTML: dblclick no cursor).
            if (padDown && _table.Held == null)
                changed |= Cloth(_cursor.Position, cam, true) ||
                           Press(cam.ScreenToWorld(_cursor.Position), _cursor.Position, cam, true);
            // D08 · HTML: es, com o gatilho esquerdo e o cursor à vista, a peça sob ele entra na seleção.
            if (pad && _cursor.Visible && Read<float>(_padPaint) > .5f && Assembling && _table.Held == null)
                _selection.Paint(_table.PieceAt(cam.ScreenToWorld(_cursor.Position)));
            if (pad && Pressed(_padFlip) && _table.Setup.Flips)
            {
                _cursor.Model.Show();
                changed |= Flip(_table.PieceAt(cam.ScreenToWorld(_cursor.Position)));
            }

            if (_table.Held != null)
            {
                var before = _table.Held.Position;
                var by = _heldByPad && pad ? _cursor.Position : mouse;
                _table.Drag(cam.ScreenToWorld(by), cam);
                changed |= !before.Equals(_table.Held.Position);
            }

            // D08 · HTML: ha, a peça na mão acende o monte (ou o "+ Novo monte") sob o ponteiro.
            var heldPixel = _heldByPad && pad ? ToVector(_rig.Viewport.ToPixel(_cursor.Position)) : pixel;
            if (_table.Held != null && Piles != null) Piles.MarkTarget(Piles.TargetAt(heldPixel));

            var released = _heldByPad ? pad && _cursor.ReleasedThisFrame || !pad : Released(_press);
            if (released && _table.Held != null)
            {
                Release(heldPixel, _heldByPad && pad ? _cursor.Position : mouse, cam);
                changed = true;
            }

            // HTML: botão direito, R, LB ou RB giram a peça na mão, ou a do ponteiro (o cursor, se veio do gamepad),
            // com a rotação ligada.
            if (Pressed(_rotate) && _table.Setup.Rotation)
            {
                var byPad = pad && _rotate.action.activeControl?.device is Gamepad;
                var piece = _table.Held ?? _table.PieceAt(cam.ScreenToWorld(byPad ? _cursor.Position : mouse));
                if (piece != null)
                {
                    _table.Rotate(piece);
                    changed = true;
                }
            }

            // HTML: wheel com q: gira a peça na mão, uma vez a cada 160 ms.
            var scroll = Read<Vector2>(_scroll);
            if (scroll.y != 0 && _table.Held != null && _table.Setup.Rotation && _timing.WheelRotate(time))
            {
                _table.Rotate(_table.Held);
                changed = true;
            }

            if (changed) Changed?.Invoke();
        }

        // D06 · HTML: baixo, mover e cima, com o ponto do mundo sob o ponteiro que apertou (ou o último que andou).
        private void Solder(double2 mouse, bool mouseOnTable, bool pad, TableCamera cam)
        {
            // Teclado (HTML: teclaChave): cada seta que desce leva o foco à junta naquela direção; Espaço, Enter e A
            // seguram o ferro na junta do foco e soltam.
            var arrow = Read<Vector2>(_solderArrow);
            if (arrow.x > .5f && _solderArrowAt.x <= .5f) _solder.Arrow(new int2(1, 0), true);
            if (arrow.x < -.5f && _solderArrowAt.x >= -.5f) _solder.Arrow(new int2(-1, 0), true);
            if (arrow.y > .5f && _solderArrowAt.y <= .5f) _solder.Arrow(new int2(0, -1), true);
            if (arrow.y < -.5f && _solderArrowAt.y >= -.5f) _solder.Arrow(new int2(0, 1), true);
            _solderArrowAt = arrow;
            if (Pressed(_solderKey))
            {
                _solderByPad = false;
                _solder.KeyPress(false);
                return;
            }
            if (Released(_solderKey))
            {
                _solder.KeyRelease();
                return;
            }

            if (_solder.Held != null)
            {
                var up = _solderByPad ? !pad || _cursor.ReleasedThisFrame : Released(_press);
                if (up)
                {
                    _solder.Release();
                    return;
                }
            }
            if (Pressed(_press) && mouseOnTable && _solder.Held == null)
            {
                _solderByPad = false;
                _solderAt = mouse;
                _solder.Press(cam.ScreenToWorld(mouse));
                return;
            }
            if (pad && _cursor.PressedThisFrame && _solder.Held == null)
            {
                _solderByPad = true;
                _solder.Press(cam.ScreenToWorld(_cursor.Position));
                return;
            }
            // O ponteiro que andou marca a junta sob ele (HTML: pointermove, também o do cursor do gamepad).
            if (pad && _cursor.Visible && !_cursor.Position.Equals(_solderPadAt))
            {
                _solderPadAt = _cursor.Position;
                _solder.Move(cam.ScreenToWorld(_cursor.Position));
            }
            else if (mouseOnTable && !mouse.Equals(_solderAt))
            {
                _solderAt = mouse;
                _solder.Move(cam.ScreenToWorld(mouse));
            }
        }

        // D07 · o pano do polimento: o aperto só pega dentro do vitral no tabuleiro (o canvas do pó tem o tamanho dele),
        // e o ponteiro que apertou segue escovando até soltar, mesmo fora (setPointerCapture). No rápido, o pano já
        // vem seguro e o mouse que anda escova até o primeiro soltar, como no HTML.
        private void Polish(double2 mouse, bool mouseOnTable, bool pad, TableCamera cam)
        {
            double2 Local(double2 screen) => cam.ScreenToWorld(screen) - _polishOrigin;
            bool OnDust(double2 local) => local.x >= 0 && local.y >= 0 && local.x <= _polish.Dust.Width &&
                                          local.y <= _polish.Dust.Height;

            if (_polish.Held)
            {
                var up = _polishByPad ? !pad || _cursor.ReleasedThisFrame : Released(_press);
                if (up)
                {
                    _polish.Release();
                    return;
                }
                var at = _polishByPad ? _cursor.Position : mouse;
                if (!at.Equals(_polishAt))
                {
                    _polishAt = at;
                    _polish.Move(Local(at));
                }
                return;
            }
            if (Pressed(_press) && mouseOnTable && OnDust(Local(mouse)) && !OverUi(Read<Vector2>(_point)))
            {
                _polishByPad = false;
                _polishAt = mouse;
                _polish.Press(Local(mouse));
                return;
            }
            if (pad && _cursor.PressedThisFrame && OnDust(Local(_cursor.Position)) &&
                !OverUi(_rig.Viewport.ToPixel(_cursor.Position)))
            {
                _polishByPad = true;
                _polishAt = _cursor.Position;
                _polish.Press(Local(_cursor.Position));
            }
        }

        // O pixel da janela (y para cima) cai num elemento de uma das telas por cima da mesa.
        private bool OverUi(Vector2 pixel)
        {
            if (_overlays == null) return false;
            foreach (var doc in _overlays)
            {
                var root = doc != null ? doc.rootVisualElement : null;
                if (root?.panel == null) continue;
                var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(pixel.x, Screen.height - pixel.y));
                var picked = root.panel.Pick(at);
                if (picked != null && picked != root) return true;
            }
            return false;
        }

        private bool OverUi(double2 pixel) => OverUi(new Vector2((float)pixel.x, (float)pixel.y));

        /// <summary>
        /// D08 · o ponto <paramref name="screen"/> (px lógicos da tela) cai numa tela por cima da mesa (barra, trilho
        /// de montes): a roda fica com ela (HTML: o wheel do DOM não chega ao canvas).
        /// </summary>
        public bool OverInterface(double2 screen) => _rig != null && OverUi(_rig.Viewport.ToPixel(screen));

        // D03 · o aperto vai ao pano (HTML: pointerdown, o ramo de K); true se o pano usou o aperto.
        private bool Cloth(double2 screen, TableCamera cam, bool byPad)
        {
            if (_cleaning == null || _cleaning.Stroking) return false;
            var press = _cleaning.Press(cam.ScreenToWorld(screen), screen);
            if (press == ClothPress.None) return false;
            _clothByPad = byPad;
            _clothAt = screen;
            return true;
        }

        // D08 · HTML: pointerdown na montagem. Na peça: Shift/Ctrl alterna (só o mouse), senão pega (o grupo, se ela
        // está selecionada com outras). Na mesa vazia: Alt começa o laço, Shift/Ctrl o retângulo, senão a seleção se
        // esvazia (e a câmera arrasta a mesa).
        private bool Press(double2 world, double2 screen, TableCamera cam, bool byPad)
        {
            if (!Assembling) return Grab(world, cam, byPad);
            var piece = _table.PieceNear(world, cam.Zoom);
            var select = !byPad && IsHeld(_selectModifier);
            if (piece != null)
            {
                if (select)
                {
                    _selection.Toggle(piece);
                    return false;
                }
                _table.Grab(piece, _selection.ToGrab(piece), world);
                _heldByPad = byPad;
                _timing.NewGrab();
                return true;
            }

            // HTML: pointerdown, na montagem sem Shift/Ctrl a aba de um tapete o pega (alcaEm).
            if (!select && _table.Piles.HandleAt(world, cam.Zoom) is TablePile mat)
            {
                _matDrag = new MatDrag
                {
                    Pile = mat, From = screen, World = world, Members = _table.Piles.PiecesOnMat(mat), ByPad = byPad,
                };
                _table.History.Remember(_matDrag.Members, TableHistory.MoveMat); // D11 · HTML: lembrar(B2, "moverTapete")
                return false;
            }

            if (!byPad && IsHeld(_lassoModifier))
            {
                _lassoOn = true;
                _lasso.Clear();
                _lasso.Add(screen);
            }
            else if (select)
            {
                _boxFrom = screen;
                _boxTo = screen;
            }
            else
                _selection.Clear();
            return false;
        }

        private bool Marks(double2 mouse, TableCamera cam)
        {
            if (_boxFrom is double2 from)
            {
                _boxTo = mouse;
                if (Released(_press))
                {
                    _selection.SelectBox(from, mouse, cam);
                    _boxFrom = null;
                }
            }

            if (_lassoOn)
            {
                if (math.distance(_lasso[_lasso.Count - 1], mouse) > LassoStep) _lasso.Add(mouse);
                if (Released(_press))
                {
                    _selection.SelectLasso(_lasso, cam);
                    _lassoOn = false;
                    _lasso.Clear();
                }
            }
            return false;
        }

        // D08 · HTML: ha e A6 com c2. O tapete só anda depois de 5 px; o ponto fica dentro da área de pa. Soltar depois
        // de andar assenta o tapete (soltarTapete); sem andar, abre o menu do tapete no ponteiro.
        private bool DragMat(double2 mouse, Vector2 pixel, bool pad, TableCamera cam)
        {
            var d = _matDrag;
            if (d == null) return false;
            var byPad = d.ByPad && pad;
            var at = byPad ? _cursor.Position : mouse;
            var changed = false;
            if (d.Moved || math.distance(at, d.From) >= MatDragStart)
            {
                d.Moved = true;
                var world = cam.ScreenToWorld(math.clamp(cam.WorldToScreen(cam.ScreenToWorld(at)),
                    new double2(MatClampX0, MatClampY0), new double2(MatClampX1, MatClampY1)));
                if (!world.Equals(d.World))
                {
                    _table.Piles.MoveMat(d.Pile, world - d.World, d.Members);
                    d.World = world;
                    changed = true;
                }
            }

            var up = d.ByPad ? !pad || _cursor.ReleasedThisFrame : Released(_press);
            if (!up) return changed;
            _matDrag = null;
            if (d.Moved) _table.Piles.DropMat(d.Pile, d.Members, cam);
            else
            {
                _table.History.Forget(TableHistory.MoveMat); // D11 · HTML: esquecer("moverTapete")
                Piles?.OpenMatMenu(d.Pile.Id, byPad ? ToVector(_rig.Viewport.ToPixel(at)) : pixel);
            }
            return true;
        }

        // HTML: ha, a aba sob o ponteiro quando nenhuma peça está sob ele (_ = !W && montar ? alcaEm : null).
        private string HandleUnder(double2 screen, TableCamera cam)
        {
            if (!Assembling || _table.Held != null) return _matDrag?.Pile.Id;
            var world = cam.ScreenToWorld(screen);
            if (_table.PieceAt(world) != null) return null;
            return _table.Piles.HandleAt(world, cam.Zoom)?.Id;
        }

        private bool Grab(double2 world, TableCamera cam, bool byPad)
        {
            // HTML: no preparar só pecaEm; o gw103_pecaPerto é do montar.
            var piece = _cleaning != null && _cleaning.Stage == BenchStage.Prepare
                ? _table.PieceAt(world)
                : _table.PieceNear(world, cam.Zoom);
            if (piece == null) return false;
            _table.Grab(piece, world);
            _heldByPad = byPad;
            _timing.NewGrab();
            return true;
        }

        private bool Flip(TablePiece piece)
        {
            if (piece == null) return false;
            _table.Flip(piece);
            return true;
        }

        // D08 · HTML: vs, as teclas das ferramentas. A solda e o polimento já saíram antes.
        private bool Tools(TableCamera cam)
        {
            // D08 · o renomear e o menu do monte ficam com o teclado (HTML: ocupado).
            if (Piles != null && Piles.Busy) return false;
            var changed = false;
            if (Pressed(_spread)) changed |= Key(BenchTool.Spread, cam);
            if (Pressed(_borderFilter)) changed |= Key(BenchTool.Border, cam);
            if (Pressed(_leadFilter)) changed |= Key(BenchTool.Lead, cam);
            if (Pressed(_gather)) changed |= Key(BenchTool.Gather, cam);
            if (Pressed(_reference)) changed |= Key(BenchTool.Reference, cam);
            if (Pressed(_piles)) changed |= Key(BenchTool.Piles, cam);
            if (Pressed(_locator)) changed |= Key(BenchTool.Locator, cam);
            if (Pressed(_magnifier)) changed |= Key(BenchTool.Magnifier, cam);
            if (Assembling && Pressed(_cloth)) changed |= Key(BenchTool.Cloth, cam);
            // D08 · HTML: contra_luz no keydown e ys no keyup; W, ou a encaixada sob o ponteiro.
            if (Pressed(_closeUp))
                CloseUp.Press(_table, HoverPiece, Pointer != null ? cam.ScreenToWorld(Pointer.Value) : (double2?)null,
                    Assembling, _toggleHold);
            if (Released(_closeUp)) CloseUp.Release(_toggleHold);
            // HTML: novo_monte, só sem Ctrl (Ctrl+N é do navegador).
            if (Pressed(_newPile) && !(Keyboard.current != null && Keyboard.current.ctrlKey.isPressed))
            {
                // D10 · HTML: novo_monte, ftxA_usou("bandejas") só no montar.
                if (Assembling) ToolUsed?.Invoke(ToolIntro.Piles);
                changed |= NewPileFromKey(cam);
            }
            // D11 · HTML: desfazer, Z só com Ctrl (a ação é o composto Ctrl+Z) e na montagem; sem passo, o aviso
            // "Nada para desfazer".
            if (Pressed(_undo) && Assembling) changed |= Undo(true);
            return changed;
        }

        // D10 · HTML: vs, ftxA_usou na tecla da ferramenta, antes de fazê-la.
        private bool Key(BenchTool tool, TableCamera cam)
        {
            ToolUsed?.Invoke(ToolIntro.IdOf(tool));
            return Use(tool, false, cam);
        }

        /// <summary>
        /// A montagem: fora da preparação, da solda e do polimento (HTML: S === "montar").
        /// </summary>
        public bool Assembling => _table != null && _solder == null && _polish == null &&
                                  (_cleaning == null || _cleaning.Stage == BenchStage.Assemble);

        /// <summary>A solda: a mesa não anda com o botão do meio (HTML: pointerdown com S === "soldar").</summary>
        public bool Soldering => _solder != null;

        /// <summary>A mesa tem vidro sujo: o pano entra na barra (HTML: z()).</summary>
        public bool HasDirt => _cleaning != null && _cleaning.AnyDirty;

        /// <summary>O pano da limpeza está na mão (HTML: B, o botão Pano apertado).</summary>
        public bool ClothOn => _cleaning != null && _cleaning.ClothOn;

        /// <summary>
        /// D08 · o botão da barra de ferramentas (HTML: o click do botão de R1). O da borda passa de borda a cantos e
        /// desliga (HTML: gw103_cicloBorda); a tecla B só liga e desliga a borda.
        /// </summary>
        public void UseTool(BenchTool tool)
        {
            if (_table != null) ToolUsed?.Invoke(ToolIntro.IdOf(tool));
            if (_table != null && _rig != null && Use(tool, true, _rig.Model)) Changed?.Invoke();
        }

        /// <summary>D08 · "Ver todas" na faixa do filtro: desliga o filtro (HTML: T(A) com o filtro atual).</summary>
        public void ShowAllPieces()
        {
            if (_table == null || _table.Filter == TableFilter.None) return;
            _table.ToggleFilter(_table.Filter);
            Changed?.Invoke();
        }

        // HTML: T, v2, V2, L2: borda e chumbo e juntar só na montagem; espalhar fora da solda; o pano com limpeza.
        private bool Use(BenchTool tool, bool button, TableCamera cam)
        {
            switch (tool)
            {
                case BenchTool.Spread:
                    if (_solder != null || _polish != null) return false;
                    _table.Respread(cam);
                    return true;
                case BenchTool.Border when Assembling:
                    AidUsed?.Invoke(TableTimer.Border);
                    if (button) _table.CycleBorderFilter();
                    else _table.ToggleFilter(TableFilter.Border);
                    return true;
                case BenchTool.Lead when Assembling:
                    _table.ToggleFilter(TableFilter.Lead);
                    return true;
                case BenchTool.Gather when Assembling:
                    _table.Gather(cam);
                    return true;
                case BenchTool.Cloth:
                    return _cleaning != null && _cleaning.ToggleCloth();
                case BenchTool.Reference:
                    // HTML: b2, em qualquer etapa; com a opção desligada não faz nada.
                    return _table.ToggleReference();
                case BenchTool.Locator when Assembling && CanLocate:
                    // HTML: k2, a primeira peça na mão ou a última sob o ponteiro na mesa (W).
                    var piece = _table.Held ?? HoverPiece;
                    if (piece == null || piece.Placed) return false;
                    _table.Locator.Locate(piece);
                    AidUsed?.Invoke(TableTimer.Locator);
                    return true;
                case BenchTool.Magnifier when CanMagnify:
                    // HTML: lupa, f.disponivel("lupa") && (w = !w), em qualquer etapa; só desenha na montagem.
                    MagnifierOn = !MagnifierOn;
                    if (MagnifierOn) AidUsed?.Invoke(TableTimer.Magnifier);
                    return true;
                case BenchTool.Piles:
                    // HTML: n1, fora da solda.
                    if (_solder != null || _polish != null) return false;
                    PilesShown = !PilesShown;
                    return true;
                default:
                    return false;
            }
        }

        // D08 · HTML: A6 com doTrilho e alvoSob. A peça tirada de um monte e solta perto de onde saiu (até 6 px), ou
        // solta no fundo do trilho, volta à mesa; solta no mesmo monte, volta a ele; num monte ou no "+ Novo monte",
        // é guardada; fora do trilho cai na mesa como sempre.
        private void Release(Vector2 pixel, double2 screen, TableCamera cam)
        {
            var target = Piles != null && Assembling ? Piles.TargetAt(pixel) : PileDropTarget.None;
            Piles?.MarkTarget(PileDropTarget.None);
            var from = _fromPile;
            _fromPile = null;
            var piles = _table.Piles;
            if (from != null && math.distance(screen, _fromPileAt) <= ReturnDistance || target.Kind == PileDropKind.Rail)
                piles.ReturnPieces(_table.ReleaseHeld(), cam);
            else if (target.Kind == PileDropKind.Pile && piles.Find(target.PileId) is TablePile pile)
            {
                // D11 · HTML: A6, a peça tirada que volta ao mesmo monte é guardada sem passo, e o "tirar" se esquece.
                var same = from != null && from == pile.Id;
                piles.StoreIn(_table.ReleaseHeld(), pile, !same);
                if (same) _table.History.Forget(TableHistory.Take);
            }
            else if (target.Kind == PileDropKind.New)
            {
                piles.Create(_table.ReleaseHeld());
                PilesShown = true;
            }
            else
                _table.Drop();
            _selection?.Prune();
        }

        /// <summary>
        /// D08 · uma peça da grade de um monte foi apertada (HTML: R2): sai do monte no ponto do mundo sob o
        /// ponteiro e vai para a mão, que a leva até soltar.
        /// </summary>
        public void TakeFromPile(int pieceIndex, Vector2 screenPixel, bool byPad)
        {
            if (_table == null || _rig == null || !Assembling || _table.Held != null) return;
            if (pieceIndex < 0 || pieceIndex >= _table.Pieces.Count) return;
            var piece = _table.Pieces[pieceIndex];
            if (piece.Pile == null || piece.Placed) return;
            var cam = _rig.Model;
            var screen = byPad && _cursor != null ? _cursor.Position : _rig.ToLogical(screenPixel);
            var world = cam.ScreenToWorld(screen);
            _fromPile = piece.Pile.Id;
            _fromPileAt = screen;
            _table.History.Remember(new[] { piece }, TableHistory.Take); // D11 · HTML: R2, lembrar([A], "tirar")
            _table.Piles.Take(piece, world);
            _table.Grab(piece, new List<TablePiece> { piece }, world);
            _heldByPad = byPad;
            _timing.NewGrab();
            Changed?.Invoke();
        }

        /// <summary>
        /// D11 · desfaz o último passo da mesa (HTML: d1, só na montagem): as peças que voltaram saem da seleção e
        /// <see cref="Undone"/> avisa o nome. Sem passo, só o Ctrl+Z (<paramref name="fromKey"/>) avisa, com null.
        /// Devolve se desfez.
        /// </summary>
        public bool Undo(bool fromKey)
        {
            if (_table == null || _rig == null || !Assembling || _table.Held != null) return false;
            _undone.Clear();
            var name = _table.History.Undo(_rig.Model, _undone);
            _selection?.Remove(_undone);
            if (name == null)
            {
                if (fromKey) Undone?.Invoke(null);
                return false;
            }
            Undone?.Invoke(name);
            Changed?.Invoke();
            return true;
        }

        private readonly List<TablePiece> _undone = new List<TablePiece>();

        /// <summary>D08 · um pedido do trilho de montes (HTML: os handlers de dr).</summary>
        public void PileCommand(PileCommand command)
        {
            if (_table == null || _rig == null) return;
            var cam = _rig.Model;
            var piles = _table.Piles;
            var pile = command.PileId != null ? piles.Find(command.PileId) : null;
            switch (command.Kind)
            {
                case PileCommandKind.New:
                    NewPile(_selection != null ? _selection.Pieces : Array.Empty<TablePiece>());
                    break;
                case PileCommandKind.ReturnAll:
                    piles.ReturnAll(cam);
                    break;
                case PileCommandKind.Undo:
                    Undo(false);
                    break;
                case PileCommandKind.Return when pile != null:
                    piles.Return(pile, cam);
                    break;
                case PileCommandKind.Spread when pile != null:
                    piles.Spread(pile, cam);
                    break;
                case PileCommandKind.Delete when pile != null:
                    piles.Delete(pile, cam);
                    break;
                case PileCommandKind.Rename when pile != null:
                    piles.Rename(pile, command.Text);
                    break;
                case PileCommandKind.Paint when pile != null:
                    piles.Paint(pile, command.Text);
                    break;
                case PileCommandKind.MoveUp when pile != null:
                    piles.MoveBy(pile, -1);
                    break;
                case PileCommandKind.MoveDown when pile != null:
                    piles.MoveBy(pile, 1);
                    break;
                case PileCommandKind.Merge when pile != null:
                    if (piles.Find(command.Target) is TablePile into) piles.Merge(pile, into);
                    break;
                case PileCommandKind.ExtendMat when pile != null:
                    // HTML: J1, o tapete fora da tela traz a câmera até ele.
                    if (piles.ExtendMat(pile, cam) > 0 && !piles.MatVisible(pile, cam)) cam.FocusRect(pile.Mat.Value);
                    break;
                case PileCommandKind.FocusMat when pile?.Mat != null:
                    cam.FocusRect(pile.Mat.Value);
                    break;
                case PileCommandKind.TidyMat when pile != null:
                    piles.TidyMat(pile, cam);
                    break;
                case PileCommandKind.GatherMat when pile != null:
                    piles.GatherMat(pile);
                    break;
                case PileCommandKind.StoreMat when pile != null:
                    piles.StoreMat(pile);
                    break;
                case PileCommandKind.RemoveMat when pile != null:
                    piles.RemoveMat(pile);
                    break;
                case PileCommandKind.ShowRail:
                    PilesShown = true;
                    break;
                case PileCommandKind.Suggest:
                    // HTML: a1, o diálogo com o que as ferramentas compradas sabem separar.
                    if (!Assembling || !SuggestByColor && !SuggestByShape || _table.Held != null) return;
                    Suggestions = PileSuggestions.For(_table, SuggestByColor, SuggestByShape);
                    // D10 · HTML: o uso "sugerir" dos montes, ftxA_usou("sugerir") e ftxA_usou("montesCor").
                    ToolUsed?.Invoke(ToolIntro.Suggest);
                    ToolUsed?.Invoke(ToolIntro.PilesByColor);
                    Piles?.ShowSuggestions(Suggestions);
                    break;
                case PileCommandKind.CreateSuggested:
                    // HTML: U2 com as marcas do diálogo; o trilho aparece na lista.
                    if (Suggestions == null) return;
                    if (_table.Held == null && piles.ApplySuggestions(Suggestions) > 0)
                        AidUsed?.Invoke(TableTimer.Suggestions); // D11 · HTML: uso("sugerir") → o1("sugestoes")
                    CloseSuggestions();
                    PilesShown = true;
                    break;
                case PileCommandKind.Tidy:
                    // HTML: T2, só pela cor, de uma vez.
                    if (!Assembling || !SuggestByColor || _table.Held != null) return;
                    if (piles.Tidy().pieces > 0) AidUsed?.Invoke(TableTimer.Suggestions); // D11 · HTML: uso("arrumar")
                    PilesShown = true;
                    break;
                case PileCommandKind.ReturnPiece:
                    // HTML: s1, a peça apertada pelo teclado volta à mesa.
                    if (int.TryParse(command.Text, out var i) && i >= 0 && i < _table.Pieces.Count &&
                        _table.Pieces[i].Pile != null && _table.Held == null)
                    {
                        _table.History.Remember(new[] { _table.Pieces[i] }, TableHistory.Take); // D11 · HTML: s1
                        piles.ReturnPieces(new[] { _table.Pieces[i] }, cam);
                    }
                    break;
                default:
                    return;
            }
            _selection?.Prune();
            Changed?.Invoke();
        }

        /// <summary>D08 · fecha o diálogo das sugestões sem guardar (HTML: fechar).</summary>
        public void CloseSuggestions()
        {
            if (Suggestions == null) return;
            Suggestions = null;
            Piles?.ShowSuggestions(null);
        }

        /// <summary>D08 · "Novo monte" da barra da seleção (HTML: t06-sel-novo, x2.novoMonte(f6())).</summary>
        public void NewPileFromSelection()
        {
            if (_selection == null || !Assembling) return;
            NewPile(_selection.Pieces);
            Changed?.Invoke();
        }

        // HTML: novo_monte, a seleção (fora as encaixadas e as guardadas), ou a peça sob o ponteiro.
        private bool NewPileFromKey(TableCamera cam)
        {
            if (!Assembling || _table.Held != null) return false;
            var chosen = new List<TablePiece>();
            if (_selection != null)
                foreach (var p in _selection.Pieces)
                    if (!p.Placed && p.Pile == null)
                        chosen.Add(p);
            if (chosen.Count == 0)
            {
                var pad = _cursor != null && _cursor.isActiveAndEnabled && _cursor.Visible;
                var at = pad ? _cursor.Position : _rig.ToLogical(Read<Vector2>(_point));
                var under = _table.PieceAt(cam.ScreenToWorld(at));
                if (under != null && !under.Placed) chosen.Add(under);
            }
            NewPile(chosen);
            return true;
        }

        // HTML: p3, cria o monte, mostra o trilho; a seleção perde as guardadas.
        private void NewPile(IReadOnlyList<TablePiece> pieces)
        {
            if (!Assembling) return;
            var chosen = new List<TablePiece>();
            foreach (var p in pieces)
                if (!p.Placed && p.Pile == null && !p.Held)
                    chosen.Add(p);
            _table.Piles.Create(chosen);
            PilesShown = true;
            _selection?.Prune();
        }

        private static Vector2 ToVector(double2 v) => new Vector2((float)v.x, (float)v.y);

        private static T Read<T>(InputActionReference a) where T : struct =>
            a != null && a.action != null ? a.action.ReadValue<T>() : default;

        private static bool Pressed(InputActionReference a) =>
            a != null && a.action != null && a.action.WasPressedThisFrame();

        private static bool IsHeld(InputActionReference a) => a != null && a.action != null && a.action.IsPressed();

        private static bool Released(InputActionReference a) =>
            a != null && a.action != null && a.action.WasReleasedThisFrame();
    }
}
