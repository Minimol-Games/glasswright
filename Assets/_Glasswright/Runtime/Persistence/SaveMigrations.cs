using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence
{
    /// <summary>
    /// Versão do save e migrações (A11). Cada migração leva o objeto <c>state</c> da versão N para a N+1, chaveada
    /// pela versão de origem. Mudar o formato do estado (renomear ou remover propriedade do <c>GameState</c>, mudar
    /// o tipo de um campo) exige subir <see cref="CurrentVersion"/> e escrever a migração, com teste.
    /// </summary>
    public static class SaveMigrations
    {
        /// <summary>
        /// v1: primeiro formato do porte, com todo o estado (R5). v2 (D09): as etapas "A casa faz" saem de
        /// <c>AutoStages</c> e viram as opções <c>oficio.*</c> de <c>Options</c>.
        /// </summary>
        public const int CurrentVersion = 2;

        public static readonly IReadOnlyDictionary<int, Action<JObject>> All = new Dictionary<int, Action<JObject>>
        {
            [1] = AutoStagesToOptions,
        };

        // v1 → v2: cada etapa de AutoStages vira a opção da aba Ofício com o valor "a casa faz" dela (HTML: NV.OFKEY;
        // limpeza e instalação usam "pular"). O caixote e o pano são sempre da casa e não têm opção. Uma etapa que a
        // Oficina joga (visita, medição, limpeza, instalação: I5) deixa o jogo "Personalizado".
        private static void AutoStagesToOptions(JObject state)
        {
            var stages = state["AutoStages"] as JArray;
            state.Remove("AutoStages");
            if (stages == null || stages.Count == 0) return;
            var options = state["Options"] as JObject ?? new JObject();
            var custom = false;
            foreach (var token in stages)
            {
                var (id, value, tracked) = token.Value<string>() switch
                {
                    "Visit" => ("oficio.visita", "automatica", true),
                    "Measure" => ("oficio.medicao", "automatica", true),
                    "Install" => ("oficio.instalacao", "pular", true),
                    "Cleaning" => ("oficio.limpeza", "pular", true),
                    "Easel" => ("oficio.cavalete", "automatica", false),
                    "Putty" => ("oficio.massa", "automatica", false),
                    "Cut" => ("oficio.corte", "automatica", false),
                    "Unload" => ("oficio.descarga", "automatica", false),
                    _ => (null, null, false),
                };
                if (id == null) continue;
                options[id] = value;
                custom |= tracked;
            }
            state["Options"] = options;
            if (custom) state["CustomPreset"] = true;
        }
    }
}
