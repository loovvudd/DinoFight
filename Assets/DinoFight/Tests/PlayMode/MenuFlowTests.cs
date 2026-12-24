using System.Collections;
using System.Linq;
using DinoFight.Data;
using DinoFight.Items;
using DinoFight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DinoFight.Tests
{
    public sealed class MenuFlowTests : PlayHarness
    {
        private static string Selected => EventSystem.current.currentSelectedGameObject.name;
        private static string Scene => SceneManager.GetActiveScene().name;

        [UnityTest]
        public IEnumerator EveryMenuPanelOpensAndClosesWithGamepad()
        {
            yield return Load("MainMenu");
            yield return Shot("menu_main");
            foreach ((int steps, string shot) in new[] { (3, "menu_controls"), (4, "menu_settings"), (5, "menu_credits") })
            {
                for (int i = 0; i < steps; i++) yield return Tap(GamepadButton.DpadDown);
                yield return Tap(GamepadButton.South);
                yield return Frames(10);
                Assert.IsFalse(Selected.EndsWith("JUGADOR"), shot);
                yield return Shot(shot);
                yield return Tap(GamepadButton.East);
                Assert.AreEqual("Button 1 JUGADOR", Selected);
            }
        }

        [UnityTest]
        public IEnumerator SoloPlayerReachesAFightAndCanPauseUsingOnlyAGamepad()
        {
            yield return Load("MainMenu");
            // La sesión recuerda las últimas elecciones: se parte siempre de las mismas.
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            for (int slot = 0; slot < 2; slot++) session.SetFighter(slot, session.Catalog.Fighters[slot]);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "CharacterSelect", 10f, "No se abrió la selección");
            yield return Frames(40);
            yield return Tap(GamepadButton.DpadRight);
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.DpadRight);
            yield return Shot("select_fighters");
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            yield return Shot("select_stage");
            yield return Tap(GamepadButton.DpadRight);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "Stage_Volcano", 10f, "No empezó el combate");
            yield return Frames(20);
            Assert.AreEqual("MORT", Match.GetFighter(0).Definition.DisplayName);
            Assert.AreEqual("TARD", Match.GetFighter(1).Definition.DisplayName);
            yield return Until(() => Match.Phase == DinoFight.Match.MatchPhase.Fighting, 10f, "No terminó la cuenta atrás");
            yield return Tap(GamepadButton.Start);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Frames(10);
            yield return Shot("pause");
            yield return Tap(GamepadButton.South);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator TheSurpriseEggPicksARandomDinosaur()
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            for (int slot = 0; slot < 2; slot++) session.SetFighter(slot, session.Catalog.Fighters[0]);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "CharacterSelect", 10f, "No se abrió la selección");
            yield return Frames(40);
            // Está al final, así que desde el primero basta un paso a la izquierda.
            yield return Tap(GamepadButton.DpadLeft);
            yield return Shot("select_random");
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.DpadLeft);
            yield return Shot("select_random_ready");
            FighterDefinition mine = session.GetFighter(0);
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            FighterDefinition rival = session.GetFighter(1);
            Assert.AreNotEqual(mine, rival, "El azar repite dinosaurio");
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene.StartsWith("Stage_"), 10f, "No empezó el combate");
            yield return Frames(20);
            Assert.AreEqual(mine, Match.GetFighter(0).Definition);
            Assert.AreEqual(rival, Match.GetFighter(1).Definition);
        }

        /// <summary>Dos mandos y una CPU: cada persona se une, elige y todos llegan al combate.</summary>
        [UnityTest]
        public IEnumerator PlayersJoinWithTheirOwnControllerAndCpusFillTheRest()
        {
            Gamepad second = InputSystem.AddDevice<Gamepad>();
            yield return Load("MainMenu");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "CharacterSelect", 10f, "No se abrió la selección");
            yield return Frames(40);
            yield return Shot("select_empty");
            yield return Tap(GamepadButton.South);
            yield return Tap(second, GamepadButton.South);
            yield return Tap(second, GamepadButton.DpadRight);
            yield return Tap(GamepadButton.DpadUp);
            yield return Shot("select_multiplayer");
            yield return Tap(GamepadButton.South);
            yield return Tap(second, GamepadButton.South);
            yield return Tap(GamepadButton.South);
            yield return Shot("select_all_ready");
            yield return Tap(second, GamepadButton.South);
            yield return Frames(10);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "Stage_Jungle", 10f, "No empezó el combate");
            yield return Frames(20);
            Assert.AreEqual(3, Match.Fighters.Count);
            Assert.IsTrue(Match.Session.IsHuman(0) && Match.Session.IsHuman(1) && !Match.Session.IsHuman(2));
            yield return Until(() => Match.Phase == DinoFight.Match.MatchPhase.Fighting, 10f, "No terminó la cuenta atrás");
            float first = Match.GetFighter(0).transform.position.x, other = Match.GetFighter(1).transform.position.x;
            InputSystem.QueueStateEvent(second, new GamepadState { leftStick = Vector2.left });
            yield return Frames(20);
            Assert.Less(Match.GetFighter(1).transform.position.x, other - 0.5f, "El segundo mando no mueve al jugador 2");
            Assert.AreEqual(first, Match.GetFighter(0).transform.position.x, 0.4f, "El segundo mando mueve al jugador 1");
            InputSystem.RemoveDevice(second);
        }

        [UnityTest]
        public IEnumerator ItemsAreChosenInsideTheStageSelection()
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == "CharacterSelect", 10f, "No se abrió la selección");
            yield return Frames(40);
            ItemRules rules = Resources.FindObjectsOfTypeAll<ItemRules>()[0];
            bool[] before = rules.Items.Select(rules.IsEnabled).ToArray();
            ItemFrequency frequency = rules.Frequency;
            rules.SetAll(true);
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            // Arriba desde los escenarios da la vuelta hasta la fila de objetos.
            yield return Tap(GamepadButton.DpadUp);
            yield return Shot("select_stage_items");
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            Assert.IsTrue(rules.IsEnabled(rules.Items[0]), "Abrir el panel ha tocado el primer objeto");
            yield return Tap(GamepadButton.DpadRight);
            yield return Tap(GamepadButton.South);
            Assert.IsFalse(rules.IsEnabled(rules.Items[1]));
            Assert.IsTrue(rules.IsEnabled(rules.Items[0]));
            yield return Tap(GamepadButton.DpadDown);
            yield return Shot("menu_items_off");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Assert.IsNull(rules.Pick(), "Quitar todos deja objetos activos");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            Assert.AreEqual("CharacterSelect", Scene);
            Assert.IsFalse(Object.FindObjectsByType<ItemToggle>(FindObjectsSortMode.None).Any(), "VOLVER no cierra el panel");
            yield return Tap(GamepadButton.South);
            yield return Frames(10);
            yield return Tap(GamepadButton.East);
            yield return Frames(10);
            yield return Shot("select_stage_no_items");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            yield return Until(() => Scene == session.Stage.SceneName, 10f, "No empezó el combate tras volver de los objetos");
            for (int i = 0; i < before.Length; i++) rules.SetEnabled(rules.Items[i], before[i]);
            rules.Frequency = frequency;
        }
    }
}
