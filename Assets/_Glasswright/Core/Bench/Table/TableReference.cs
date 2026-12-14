using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a referência da mesa (HTML: E, v.refModo, b2, C5, gwRCr): a opção diz o modo (o desenho a 25% no
    /// tabuleiro, um cartão no canto ou nenhum), a mesa abre com ele à vista, e a ferramenta (a tecla Q, o botão da
    /// barra e a legenda do canto) o esconde e mostra de novo. Com o cartão aberto, as peças evitam o canto
    /// (<see cref="TableSetup.ReferenceWindow"/>) e a mesa grande tem a margem direita maior
    /// (<see cref="TableCamera.ReferenceWindowOpen"/>).
    /// </summary>
    public sealed class TableReference
    {
        /// <summary>O alfa do desenho sobre o tabuleiro (HTML: _desenharFundo, globalAlpha ,25).</summary>
        public const double BoardAlpha = .25;

        /// <summary>A largura do contorno das peças de vidro no chumbo e na estrutura (HTML: pathGabarito, 2 px).</summary>
        public const double TemplateWidth = 2;

        /// <summary>A cor do contorno das peças de vidro (HTML: rgba(38,36,44,,5)).</summary>
        public static readonly ArtColor TemplateColor = ArtColor.Rgba(38, 36, 44, .5);

        /// <summary>
        /// O cartão no canto: x, y, largura e altura na tela lógica (HTML: .t06 .t06-ref, left 1404, top 752, largura
        /// 296; altura = 9 + 172 + 7 de enchimento e conteúdo mais 2 de borda).
        /// </summary>
        public static readonly double4 Card = new double4(1404, 752, 296, 190);

        /// <summary>O giro do cartão e do canto, em graus (HTML: rotate(−1,1deg)).</summary>
        public const double CardTilt = -1.1;

        /// <summary>O tamanho do canvas do desenho no cartão, em px lógicos (HTML: C5, F = 300, D = 172).</summary>
        public static readonly double2 Thumb = new double2(300, 172);

        /// <summary>
        /// A largura em que o canvas aparece no cartão (HTML: canvas com width 100% dentro de 296 − 9 − 9 − 2): o
        /// desenho de 300 px fica espremido em x.
        /// </summary>
        public const double ThumbShownWidth = 276;

        /// <summary>O fundo do canvas do desenho (HTML: C5, #F2E2C2).</summary>
        public static readonly ArtColor ThumbPaper = ArtColor.Rgba(242, 226, 194, 1);

        public TableReference(ReferenceMode option)
        {
            Option = option;
            Shown = option;
        }

        /// <summary>O modo da opção (HTML: mesa.referencia).</summary>
        public ReferenceMode Option { get; private set; }

        /// <summary>O que está à vista agora; <see cref="ReferenceMode.Off"/> quando escondida (HTML: E).</summary>
        public ReferenceMode Shown { get; private set; }

        /// <summary>O botão da barra aparece (HTML: R1, E !== null || mesa.referencia !== "desligada").</summary>
        public bool ButtonVisible => Shown != ReferenceMode.Off || Option != ReferenceMode.Off;

        /// <summary>O botão da barra está apertado (HTML: N1, E !== null).</summary>
        public bool Pressed => Shown != ReferenceMode.Off;

        /// <summary>O desenho está no tabuleiro (HTML: refModo === "mesa").</summary>
        public bool OnBoard => Shown == ReferenceMode.Table;

        /// <summary>O cartão está aberto (HTML: refModo === "janela"; o minimizar não existe na v10.3).</summary>
        public bool WindowOpen => Shown == ReferenceMode.Window;

        /// <summary>
        /// Mostra ou esconde a referência (HTML: b2: E = E ? null : opção). Com a opção desligada não faz nada e
        /// devolve false.
        /// </summary>
        public bool Toggle()
        {
            if (Option == ReferenceMode.Off) return false;
            Shown = Shown != ReferenceMode.Off ? ReferenceMode.Off : Option;
            return true;
        }

        /// <summary>A opção mudou: o modo novo fica à vista (HTML: case "mesa.referencia", E = opção).</summary>
        public void SetOption(ReferenceMode option)
        {
            Option = option;
            Shown = option;
        }

        /// <summary>
        /// O canto do cartão (a moldura tracejada com "desenho" e a legenda com a tecla) aparece: só na montagem e com
        /// a opção ligada (HTML: gwRCr, on).
        /// </summary>
        public bool CornerVisible(bool assembling) => assembling && Option != ReferenceMode.Off;

        /// <summary>A moldura tracejada do canto aparece: no modo do cartão, com ele fechado (HTML: data-estado).</summary>
        public bool CornerFrame(bool assembling) =>
            CornerVisible(assembling) && Option == ReferenceMode.Window && Shown == ReferenceMode.Off;

        /// <summary>O cartão com o desenho aparece: aberto e na montagem (HTML: C5, x4.hidden).</summary>
        public bool CardVisible(bool assembling) => assembling && WindowOpen;

        /// <summary>O contorno das peças de vidro acompanha o desenho no tabuleiro (HTML: pathGabarito).</summary>
        public static bool HasTemplate(CutKind cut) => cut == CutKind.Lead || cut == CutKind.Structure;

        /// <summary>
        /// Onde fica o desenho de um vitral <paramref name="width"/> × <paramref name="height"/> no canvas do cartão,
        /// já na largura mostrada: x, y, largura e altura em px lógicos (HTML: C5, Z = min((F − 24) / W,
        /// (D − 16) / H), centrado).
        /// </summary>
        public static double4 ThumbRect(double width, double height)
        {
            var z = ThumbScale(width, height);
            double w = width * z, h = height * z, sx = ThumbShownWidth / Thumb.x;
            return new double4((Thumb.x - w) / 2 * sx, (Thumb.y - h) / 2, w * sx, h);
        }

        /// <summary>A escala do vitral no canvas do cartão (HTML: C5, Z).</summary>
        public static double ThumbScale(double width, double height) =>
            math.min((Thumb.x - 24) / width, (Thumb.y - 16) / height);
    }
}
