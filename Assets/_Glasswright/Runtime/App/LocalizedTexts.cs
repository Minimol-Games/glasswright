using UnityEngine.Localization;

namespace Glasswright.App
{
    /// <summary>A01 · o texto de agora de um <see cref="LocalizedString"/> do Inspector, sozinho ou numa lista.</summary>
    internal static class LocalizedTexts
    {
        /// <summary>O texto, ou vazio sem a entrada ligada.</summary>
        internal static string Of(LocalizedString text) => text == null || text.IsEmpty ? "" : text.GetLocalizedString();

        /// <summary>O texto com os valores no lugar de {0}, {1}… (HTML: GWf).</summary>
        internal static string Format(LocalizedString format, params object[] args) =>
            new LocalizedString(format.TableReference, format.TableEntryReference) { Arguments = args }.GetLocalizedString();

        /// <summary>O texto de índice <paramref name="i"/> da lista, ou vazio fora dela.</summary>
        internal static string At(LocalizedString[] list, int i, params object[] args) =>
            i < 0 || i >= list.Length ? "" : args.Length > 0 ? Format(list[i], args) : list[i].GetLocalizedString();
    }
}
