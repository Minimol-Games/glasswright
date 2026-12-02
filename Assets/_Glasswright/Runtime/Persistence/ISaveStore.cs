using System.Threading.Tasks;

namespace Glasswright.Persistence
{
    /// <summary>
    /// Onde os bytes do save moram (A11). O jogo só vê esta interface; o <c>App</c> escolhe a implementação pela
    /// plataforma (CONVENCOES §8). As operações seguem as do Platform Toolkit, que devolvem <see cref="Task"/>.
    /// </summary>
    /// <remarks>Nomes de espaço: <c>[-a-z0-9]+</c>, a regra do Platform Toolkit.</remarks>
    public interface ISaveStore
    {
        Task<bool> Exists(string slot);

        /// <summary>Lê o save do espaço; o espaço tem de existir.</summary>
        Task<byte[]> Read(string slot);

        /// <summary>Grava o save inteiro de uma vez (substitui o anterior só depois de gravar tudo).</summary>
        Task Write(string slot, byte[] data);

        Task Delete(string slot);
    }
}
