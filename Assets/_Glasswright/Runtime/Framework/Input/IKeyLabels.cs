using Glasswright.Core.Options;

namespace Glasswright.Framework.Input
{
    /// <summary>H · uma tela que mostra teclas da bancada e segue a troca dos atalhos.</summary>
    public interface IKeyLabels
    {
        void SetKeyLabels(ShortcutLabels labels);
    }
}
