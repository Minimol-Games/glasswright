using System;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// O nome localizado de uma coisa que chega no correio, ligado no Inspector: uma ferramenta da Glass Co. (HTML:
    /// NV.pkgNome, f2.loja[].nome) ou um disco (NV.discoNome, NV.DISCOS[].titulo).
    /// </summary>
    [Serializable]
    public struct MailNameText
    {
        /// <summary>O id da ferramenta (L01…L05) ou do disco (padaria, sala…).</summary>
        public string Id;

        public LocalizedString Name;
    }
}
