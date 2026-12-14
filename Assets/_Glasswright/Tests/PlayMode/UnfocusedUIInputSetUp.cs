using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests
{
    /// <summary>
    /// Faz os painéis de runtime do UI Toolkit aceitarem input sem o Editor ter o foco do sistema, para todos os testes
    /// PlayMode deste assembly (o <c>SetUpFixture</c> vale para o namespace <c>Glasswright.PlayMode.Tests</c> inteiro).
    /// </summary>
    /// <remarks>
    /// No Editor rodando com <c>-batchmode</c> no Windows, <c>Application.isFocused</c> é falso, e o
    /// <c>DefaultEventSystem</c> do UI Toolkit descarta o input enquanto o app não tem foco
    /// (<c>ShouldIgnoreEventsOnAppNotFocused</c>): os cliques que os testes mandam pelo <c>InputTestFixture</c> nunca
    /// viram <c>PointerDownEvent</c>/<c>ClickEvent</c>, e os testes só passam quando a janela do Editor está em foco.
    /// Não há API pública para desligar essa checagem. A única saída que o UI Toolkit oferece é o gancho interno
    /// <c>DefaultEventSystem.IsEditorRemoteConnected</c> (usado pelo Unity Remote): com ele devolvendo verdadeiro, o
    /// sistema de eventos não ignora o input fora de foco. Por isso a troca é feita por reflexão, só aqui, e o valor
    /// original volta no fim da execução. Se o campo sumir numa versão nova da Unity, o setup falha com mensagem clara.
    /// </remarks>
    [SetUpFixture]
    public sealed class UnfocusedUIInputSetUp
    {
        private const string TypeName = "UnityEngine.UIElements.DefaultEventSystem";
        private const string FieldName = "IsEditorRemoteConnected";

        private FieldInfo _field;
        private Func<bool> _original;

        [OneTimeSetUp]
        public void AcceptInputWithoutFocus()
        {
            var type = typeof(VisualElement).Assembly.GetType(TypeName);
            _field = type?.GetField(FieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(_field,
                $"{TypeName}.{FieldName} não existe nesta versão da Unity: rever {nameof(UnfocusedUIInputSetUp)}.");
            _original = (Func<bool>)_field.GetValue(null);
            _field.SetValue(null, (Func<bool>)(() => true));
        }

        [OneTimeTearDown]
        public void RestoreFocusCheck()
        {
            _field?.SetValue(null, _original);
        }
    }
}
