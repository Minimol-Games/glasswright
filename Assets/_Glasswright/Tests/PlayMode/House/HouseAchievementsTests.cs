using System.Collections;
using System.Collections.Generic;
using Glasswright.App.House;
using Glasswright.Core.Achievements;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>D11 · a casa avisa da conquista quando a encomenda é entregue, uma vez só, sem nada na tela (HTML: G0).</summary>
    public sealed class HouseAchievementsTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator Delivery_UnlocksTheAchievement_Once_WithoutCaption()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Glasswright/Scenes/House.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var boot = Object.FindAnyObjectByType<HouseBootstrap>();
            var heard = new List<AchievementId>();
            boot.Achievements.Unlocked += heard.Add;
            yield return null;
            CollectionAssert.IsEmpty(heard);

            boot.State.Orders["E02"] = OrderStage.Delivered;
            yield return null;
            yield return null;
            // O vitral dos Ellery é no corte Pelo chumbo: as duas saem juntas, como no HTML.
            CollectionAssert.AreEqual(new[] { AchievementId.BirdsInTheParlour, AchievementId.AlongTheLead }, heard);
            Assert.IsTrue(boot.State.Achievements.ContainsKey(AchievementId.BirdsInTheParlour));
            Assert.IsNull(boot.Reading.Active);
        }
    }
}
