using System;
using System.Threading.Tasks;
using Unity.PlatformToolkit;

namespace Glasswright.Persistence
{
    /// <summary>
    /// <see cref="ISaveStore"/> sobre o sistema de save do Platform Toolkit (CONVENCOES §8): cada espaço é um save do
    /// toolkit com um arquivo <c>state</c> (o toolkit só aceita nomes <c>[-a-z0-9]+</c>), gravado e confirmado (<c>Commit</c>) de uma vez.
    /// No PC é o Local Saving; na Steam, o saving da conta (pacote da Steam, por build profile).
    /// </summary>
    public sealed class PlatformToolkitSaveStore : ISaveStore
    {
        public const string FileName = "state";

        private readonly ISavingSystem _system;

        public PlatformToolkitSaveStore(ISavingSystem system)
        {
            _system = system ?? throw new ArgumentNullException(nameof(system));
        }

        /// <summary>Inicializa o Platform Toolkit e usa o Local Saving (Editor, Windows, macOS, Linux sem Steam).</summary>
        public static async Task<PlatformToolkitSaveStore> CreateLocal()
        {
            await PlatformToolkit.Initialize();
            if (!PlatformToolkit.Capabilities.LocalSaving)
                throw new NotSupportedException("Platform Toolkit sem Local Saving nesta plataforma");
            return new PlatformToolkitSaveStore(PlatformToolkit.LocalSaving);
        }

        public Task<bool> Exists(string slot) => _system.SaveExists(slot);

        public async Task<byte[]> Read(string slot)
        {
            await using var save = await _system.OpenSaveReadable(slot);
            return await save.ReadFile(FileName);
        }

        public async Task Write(string slot, byte[] data)
        {
            await using var save = await _system.OpenSaveWritable(slot);
            await save.WriteFile(FileName, data);
            await save.Commit();
        }

        public Task Delete(string slot) => _system.DeleteSave(slot);
    }
}
