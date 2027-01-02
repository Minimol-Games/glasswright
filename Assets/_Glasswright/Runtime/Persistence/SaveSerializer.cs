using System;
using System.Collections.Generic;
using System.Text;
using Glasswright.Core.State;
using Glasswright.Persistence.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence
{
    /// <summary>
    /// <see cref="GameState"/> ↔ bytes do save (A11): JSON UTF-8 <c>{ "saveVersion": N, "savedAt": ms, "state": { … } }</c>.
    /// O estado vai inteiro, propriedade por propriedade pelo nome em C# (R5: corrige as chaves que o HTML perde);
    /// enums vão pelo nome. Ao ler, aplica as migrações da versão do arquivo até a atual.
    /// </summary>
    public sealed class SaveSerializer
    {
        private const string VersionKey = "saveVersion";
        private const string SavedAtKey = "savedAt";
        private const string StateKey = "state";

        public static readonly SaveSerializer Default = new SaveSerializer(SaveMigrations.CurrentVersion, SaveMigrations.All);

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private readonly int _currentVersion;
        private readonly IReadOnlyDictionary<int, Action<JObject>> _migrations;
        private readonly JsonSerializer _json;

        /// <param name="migrations">Migração de cada versão de origem, de 1 até <paramref name="currentVersion"/> − 1.</param>
        public SaveSerializer(int currentVersion, IReadOnlyDictionary<int, Action<JObject>> migrations)
        {
            if (currentVersion < 1) throw new ArgumentOutOfRangeException(nameof(currentVersion));
            for (var v = 1; v < currentVersion; v++)
                if (!migrations.ContainsKey(v)) throw new ArgumentException($"falta a migração da versão {v} para a {v + 1}", nameof(migrations));

            _currentVersion = currentVersion;
            _migrations = migrations;
            _json = JsonSerializer.Create(new JsonSerializerSettings
            {
                Converters =
                {
                    new StringEnumConverter(),
                    new GlassAmountsConverter(),
                    new OrderedStagesConverter(),
                    new OrderPaymentConverter(),
                },
                ContractResolver = new SaveContractResolver(),
                MissingMemberHandling = MissingMemberHandling.Ignore,
                Formatting = Formatting.None,
            });
        }

        /// <param name="savedAt">A hora da gravação, guardada fora do estado (HTML: salvo).</param>
        public byte[] Serialize(GameState state, DateTimeOffset? savedAt = null)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var root = new JObject
            {
                [VersionKey] = _currentVersion,
            };
            if (savedAt.HasValue) root[SavedAtKey] = savedAt.Value.ToUnixTimeMilliseconds();
            root[StateKey] = JObject.FromObject(state, _json);
            return Utf8.GetBytes(root.ToString(Formatting.None));
        }

        public GameState Deserialize(byte[] data) => Deserialize(data, out _);

        /// <param name="savedAt">A hora da gravação; null se o save não a tem.</param>
        public GameState Deserialize(byte[] data, out DateTimeOffset? savedAt)
        {
            savedAt = null;
            if (data == null) throw new ArgumentNullException(nameof(data));

            JObject root;
            try
            {
                root = JObject.Parse(Utf8.GetString(data));
            }
            catch (JsonException e)
            {
                throw new SaveFormatException("o save não é JSON válido", e);
            }

            if (root[VersionKey] is not JValue { Type: JTokenType.Integer } versionToken)
                throw new SaveFormatException("o save não tem saveVersion");
            var version = versionToken.Value<int>();
            if (version < 1 || version > _currentVersion)
                throw new SaveFormatException($"save da versão {version}; este jogo lê até a {_currentVersion}");
            if (root[StateKey] is not JObject state)
                throw new SaveFormatException("o save não tem o objeto state");

            if (root[SavedAtKey] is JValue { Type: JTokenType.Integer } time)
                savedAt = DateTimeOffset.FromUnixTimeMilliseconds(time.Value<long>());

            for (var v = version; v < _currentVersion; v++) _migrations[v](state);

            try
            {
                using var reader = new JTokenReader(state);
                return _json.Deserialize<GameState>(reader) ?? throw new SaveFormatException("state vazio");
            }
            catch (JsonException e)
            {
                throw new SaveFormatException("o state do save não bate com o GameState", e);
            }
        }
    }
}
