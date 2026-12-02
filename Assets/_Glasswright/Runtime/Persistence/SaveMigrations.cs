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
        /// <summary>v1: primeiro formato do porte, com todo o estado (R5).</summary>
        public const int CurrentVersion = 1;

        public static readonly IReadOnlyDictionary<int, Action<JObject>> All = new Dictionary<int, Action<JObject>>();
    }
}
