using System;
using System.Threading.Tasks;
using Glasswright.Framework.Content;
using Glasswright.Persistence;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace Glasswright.App
{
    /// <summary>
    /// A11 · a entrada do jogo (cena <c>Boot</c>): abre o save, ou começa um jogo novo, e carrega a casa, que recebe a
    /// partida por <see cref="Session"/>. HTML: GW.toHouse → NV.load, NV.boot.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("O conteúdo do jogo, extraído do HTML.")]
        [SerializeField] private GameContentAsset _content;

        [Tooltip("A cena da casa, aberta quando a partida está pronta.")]
        [SerializeField] private string _houseScene = "House";

        /// <summary>A partida aberta; null quando a casa é aberta direto no Editor, que então não grava nada.</summary>
        internal static SaveSession Session { get; private set; }

        /// <summary>De onde vem o save. Os testes trocam, para nunca tocar no save de quem joga.</summary>
        internal static Func<Task<ISaveStore>> OpenStore { get; set; } = OpenLocalStore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            Session = null;
            OpenStore = OpenLocalStore;
        }

        // CONVENCOES §8: o Local Saving do Platform Toolkit; a conta da Steam entra com o pacote dela.
        private static async Task<ISaveStore> OpenLocalStore() => await PlatformToolkitSaveStore.CreateLocal();

        private async void Start()
        {
            SaveSession session;
            try
            {
                session = await SaveSession.Open(new SaveService(await OpenStore()), _content);
            }
            catch (Exception e)
            {
                session = SaveSession.WithoutStore(_content, e);
            }
            if (session.LoadError != null) Debug.LogException(session.LoadError);
            await LocalizationSettings.InitializationOperation.Task;
            if (this == null) return;
            Session = session;
            SceneManager.LoadScene(_houseScene);
        }
    }
}
