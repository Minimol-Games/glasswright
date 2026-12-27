using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// A12 · sem o vidro da encomenda e sem xelins para comprá-lo, a Ada aponta a galeria, que se libera na hora.
    /// HTML: NV.vidCheckStuck e NV.galLiberar(porSeguranca).
    /// </summary>
    public static class GlassSafety
    {
        private const string PembrokeLetter = "pembroke";

        /// <summary>Falta vidro, nada está a caminho e a lata não paga o que falta.</summary>
        public static bool IsStuck(GameState s, IGameContent c)
        {
            var order = GuidanceRules.GlassTarget(s);
            if (order == null || GlassFlow.HasGlassFor(s, c, order)) return false;
            if (s.Glass.Ordered != null || s.Glass.Cargo != null) return false;
            return s.Coins < GlassRules.Cost(GlassFlow.Shortfall(s, c, order), c.FamilyPrices);
        }

        /// <summary>
        /// Abre a pasta da galeria antes da hora, com a carta da Sra. Pembroke no correio. Devolve se a carta veio agora:
        /// é o Sr. Tobin quem a traz.
        /// </summary>
        public static bool UnlockGallery(GameState s)
        {
            if (s.GalleryUnlocked) return false;
            s.GalleryUnlocked = true;
            if (HasPembrokeLetter(s)) return false;
            s.Mail.Add(MailItem.LetterFrom(PembrokeLetter));
            s.MailDone = false;
            return true;
        }

        /// <summary>A carta da Sra. Pembroke está no correio ou já foi lida.</summary>
        public static bool HasPembrokeLetter(GameState s) =>
            s.Mail.Exists(m => m.Kind == MailKind.Letter && m.LetterId == PembrokeLetter)
            || s.KeptLetters.Exists(k => k.LetterId == PembrokeLetter);
    }
}
