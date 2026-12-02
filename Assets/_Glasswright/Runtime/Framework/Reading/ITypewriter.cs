namespace Glasswright.Framework.Reading
{
    /// <summary>A máquina de escrever do texto (A03: 45 cps): o avanço de leitura completa a digitação no 1º clique.</summary>
    public interface ITypewriter
    {
        /// <summary>Todas as letras já apareceram (cur.feito).</summary>
        bool Done { get; }

        /// <summary>Mostra o resto do texto de uma vez (cur.fim).</summary>
        void Finish();
    }
}
