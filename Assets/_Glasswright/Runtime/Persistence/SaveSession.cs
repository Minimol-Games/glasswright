using System;
using System.Threading.Tasks;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Persistence
{
    /// <summary>
    /// A11 · a partida aberta e o save dela: continua o jogo salvo ou começa um novo, e grava sem travar o jogo. Pedidos
    /// feitos durante uma gravação viram uma só gravação depois dela. HTML: f.salvar, NV.save, NV.load.
    /// </summary>
    public sealed class SaveSession
    {
        private readonly SaveService _service;
        private readonly SharedProfileStore _shared;
        private bool _requested;
        private Task _writing = Task.CompletedTask;

        private SaveSession(SaveService service, GameState state, bool isNew, Exception loadError,
            SharedProfileStore shared = null, SharedProfile profile = null, int slot = 1)
        {
            _service = service;
            _shared = shared;
            Slot = slot;
            profile?.ApplyTo(state);
            State = state;
            IsNew = isNew;
            LoadError = loadError;
        }

        public GameState State { get; }

        /// <summary>O espaço desta partida, de 1 a 3.</summary>
        public int Slot { get; }

        /// <summary>O jogo começou agora, sem save para continuar (HTML: NV.load → true).</summary>
        public bool IsNew { get; private set; }

        /// <summary>O jogo novo já começou: a casa que recarrega não mostra a chegada de novo.</summary>
        public void MarkStarted() => IsNew = false;

        /// <summary>Falso quando não dá para gravar sem perder um save que não abriu.</summary>
        public bool CanSave => _service != null;

        /// <summary>O que deu errado ao abrir o save, ou null.</summary>
        public Exception LoadError { get; }

        /// <summary>Uma gravação falhou; a próxima mudança tenta de novo.</summary>
        public event Action<Exception> SaveFailed;

        /// <summary>
        /// Continua o jogo salvo ou começa um novo. Um save que não abre é copiado para outro espaço antes de o jogo novo
        /// gravar por cima; sem a cópia, a partida não grava.
        /// </summary>
        public static async Task<SaveSession> Open(SaveService service, IGameContent content, SharedProfileStore shared = null,
            SharedProfile profile = null, int slot = 1)
        {
            GameState state;
            try
            {
                state = await service.Load();
            }
            catch (Exception e)
            {
                var kept = await service.TrySetAside();
                return new SaveSession(kept ? service : null, NewGameFactory.Create(content), true, e, shared, profile, slot);
            }
            if (state == null) return new SaveSession(service, NewGameFactory.Create(content), true, null, shared, profile, slot);
            try
            {
                ResumeFlow.Resume(state, content);
            }
            catch (Exception e)
            {
                // HTML: console.warn("carga", e): o jogo segue com o que foi lido.
                return new SaveSession(service, state, false, e, shared, profile, slot);
            }
            return new SaveSession(service, state, false, null, shared, profile, slot);
        }

        /// <summary>
        /// Começa um jogo novo por cima do que houver no espaço. Um save que não abre é copiado antes; sem a cópia, a
        /// partida não grava.
        /// </summary>
        public static async Task<SaveSession> StartNew(SaveService service, IGameContent content, SharedProfileStore shared = null,
            SharedProfile profile = null, int slot = 1)
        {
            Exception error = null;
            var canSave = true;
            try
            {
                await service.Load();
            }
            catch (Exception e)
            {
                error = e;
                canSave = await service.TrySetAside();
            }
            return new SaveSession(canSave ? service : null, NewGameFactory.Create(content), true, error, shared, profile, slot);
        }

        /// <summary>Um jogo novo que não grava, quando a plataforma não tem onde guardar.</summary>
        public static SaveSession WithoutStore(IGameContent content, Exception error) =>
            new SaveSession(null, NewGameFactory.Create(content), true, error);

        /// <summary>Pede uma gravação; ela sai no próximo <see cref="Tick"/>.</summary>
        public void Request() => _requested = true;

        /// <summary>Começa a gravação pedida, se nenhuma estiver em curso. Chamado a cada quadro.</summary>
        public void Tick()
        {
            if (_requested && CanSave && _writing.IsCompleted) _writing = WriteRequested();
        }

        /// <summary>Grava já o estado atual e espera acabar (HTML: salvar(!0), ao esconder ou fechar a página).</summary>
        public Task Flush()
        {
            Request();
            Tick();
            return _writing;
        }

        private async Task WriteRequested()
        {
            while (_requested)
            {
                _requested = false;
                try
                {
                    await _service.Save(State);
                    if (_shared != null) await _shared.Save(SharedProfile.Of(State, Slot));
                }
                catch (Exception e)
                {
                    SaveFailed?.Invoke(e);
                    return;
                }
            }
        }
    }
}
