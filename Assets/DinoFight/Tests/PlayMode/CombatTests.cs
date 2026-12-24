using System.Collections;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Input;
using DinoFight.Items;
using DinoFight.Match;
using DinoFight.Stage;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace DinoFight.Tests
{
    public sealed class CombatTests : PlayHarness
    {
        private sealed class Script : ICommandSource
        {
            public FighterCommand Command;

            /// <summary>Como una persona: cada pulsación se entrega una sola vez y no se pierde en las pausas de impacto.</summary>
            public FighterCommand Read(float deltaTime)
            {
                FighterCommand read = Command;
                Command.AttackPressed = Command.JumpPressed = Command.DashPressed = false;
                return read;
            }
        }

        private static IEnumerator StartFight(string scene, MatchMode mode, int players = 2)
        {
            yield return Load("MainMenu");
            // La sesión es un asset compartido: se prepara antes de entrar en el escenario.
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            session.Prepare(mode);
            for (int slot = 0; slot < players; slot++) if (session.GetKind(slot) == SlotKind.Empty) session.SetCpu(slot);
            foreach (StageDefinition stage in session.Catalog.Stages) if (stage.SceneName == scene) session.Stage = stage;
            session.Cpu = session.Catalog.CpuProfiles[2];
            yield return Load(scene);
            yield return Until(() => Match.Phase == MatchPhase.Fighting, 10f, "No terminó la cuenta atrás");
            yield return RealSeconds(1.1f);
        }

        private static IEnumerator Place(Fighter fighter, float x, int facing)
        {
            fighter.Motor.Teleport(new Vector3(x, 0f, 0f));
            fighter.Face(facing);
            fighter.ChangeState(fighter.States.Ground);
            yield return Frames(20);
        }

        [UnityTest]
        public IEnumerator GamepadMovesJumpsAttacksAndGuards()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);

            float start = hero.transform.position.x;
            yield return Hold(Vector2.right);
            yield return Frames(20);
            Assert.Greater(hero.transform.position.x, start + 0.8f, "No camina");
            yield return Hold(Vector2.zero);

            yield return Hold(Vector2.zero, GamepadButton.South);
            yield return Frames(12);
            Assert.Greater(hero.transform.position.y, 1f, "No salta");
            yield return Hold(Vector2.zero);
            yield return Until(() => hero.Motor.IsGrounded, 10f, "No aterriza");

            foreach ((string name, Vector2 stick) in new[] { ("neutral", Vector2.zero), ("side", Vector2.right), ("up", Vector2.up), ("down", Vector2.down) })
            {
                yield return Place(dummy, 1f, -1);
                yield return Place(hero, 0f, 1);
                yield return Frames(30);
                float before = dummy.Damage.Percent;
                yield return Hold(stick, GamepadButton.West);
                yield return Frames(8);
                yield return Shot("attack_" + name);
                yield return Hold(Vector2.zero);
                yield return Frames(20);
                Assert.Greater(dummy.Damage.Percent, before, "No golpea: " + name);
                yield return Until(() => dummy.Motor.IsGrounded && hero.Motor.IsGrounded, 10f, "No aterrizan");
                yield return Frames(40);
            }

            yield return Hold(Vector2.zero, GamepadButton.LeftTrigger);
            yield return Frames(15);
            Assert.IsInstanceOf<DinoFight.Fighters.States.GuardState>(hero.State, "No bloquea");
            yield return Shot("guard");
        }

        [UnityTest]
        public IEnumerator GuardingReducesDamageAndATimedGuardParries()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter attacker = Match.GetFighter(0), defender = Match.GetFighter(1);
            Script attack = new(), guard = new();
            attacker.SetCommandSource(attack);
            defender.SetCommandSource(guard);

            yield return Place(defender, 1f, -1);
            yield return Place(attacker, 0f, 1);
            guard.Command = new FighterCommand { GuardHeld = true };
            yield return Frames(20);
            attack.Command = new FighterCommand { AttackPressed = true };
            yield return Frames(2);
            attack.Command = default;
            yield return Frames(30);
            Assert.Less(defender.Damage.Percent, 2f, "El bloqueo no protege");
            Assert.Greater(defender.Damage.Percent, 0f, "El golpe no llegó");
            Assert.Less(defender.Guard.Ratio, 0.95f);

            guard.Command = default;
            yield return Frames(20);
            yield return Place(defender, 1f, -1);
            yield return Place(attacker, 0f, 1);
            float percent = defender.Damage.Percent;
            attack.Command = new FighterCommand { AttackPressed = true };
            yield return Frames(3);
            attack.Command = default;
            guard.Command = new FighterCommand { GuardHeld = true };
            yield return Frames(12);
            Assert.AreEqual(percent, defender.Damage.Percent, "Desviar no debe hacer daño");
            Assert.IsInstanceOf<DinoFight.Fighters.States.StunnedState>(attacker.State, "El desvío no aturde");
            yield return Shot("parry");
        }

        private static IEnumerator Press(Script script, FighterCommand command)
        {
            script.Command = command;
            yield return Frames(1);
        }

        private static IEnumerator UntilCanCancel(Fighter fighter, string step) =>
            Until(() => fighter.State is DinoFight.Fighters.States.AttackState { CanCancel: true }, 5f, "No conecta: " + step);

        [UnityTest]
        public IEnumerator BasicChainLandsThreeHits()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            yield return Place(dummy, 0.9f, -1);
            yield return Place(hero, 0f, 1);
            Script script = new();
            hero.SetCommandSource(script);
            for (int i = 1; i <= 3; i++)
            {
                yield return Press(script, new FighterCommand { AttackPressed = true });
                int hits = i;
                yield return Until(() => dummy.ComboTaken.Hits >= hits, 5f, $"El golpe {i} no encadena (lleva {dummy.ComboTaken.Hits})");
            }
            yield return Shot("combo_chain");
        }

        /// <summary>La ruta que enseña el juego: coletazo, salto, giro, salto, patada voladora.</summary>
        [UnityTest]
        public IEnumerator SweepJumpSpinJumpKickIsATrueCombo()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            foreach (float percent in new[] { 0f, 30f })
            {
                yield return Place(dummy, -2f, -1);
                yield return Place(hero, -2.8f, 1);
                dummy.Damage.Clear();
                dummy.Damage.Add(percent);
                Script script = new();
                hero.SetCommandSource(script);

                yield return Press(script, new FighterCommand { Move = Vector2.down, AttackPressed = true });
                yield return UntilCanCancel(hero, "coletazo");
                yield return Press(script, new FighterCommand { Move = Vector2.right, JumpPressed = true, JumpHeld = true });
                yield return Frames(7);
                yield return Press(script, new FighterCommand { AttackPressed = true, JumpHeld = true });
                yield return UntilCanCancel(hero, "giro");
                yield return Press(script, new FighterCommand { Move = Vector2.right, JumpPressed = true, JumpHeld = true });
                yield return Frames(3);
                yield return Press(script, new FighterCommand { Move = Vector2.right, AttackPressed = true, JumpHeld = true });
                yield return UntilCanCancel(hero, "patada voladora");
                Assert.GreaterOrEqual(dummy.ComboTaken.Hits, 3, $"El rival pudo defenderse entre golpes al {percent}%");
                yield return Shot($"combo_air_{percent}");
                script.Command = default;
                yield return Until(() => dummy.Motor.IsGrounded && hero.Motor.IsGrounded, 10f, "No aterrizan");
                yield return Frames(30);
            }
        }

        [UnityTest]
        public IEnumerator SimultaneousHitsHurtBoth()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter first = Match.GetFighter(0), second = Match.GetFighter(1);
            yield return Place(first, 0f, 1);
            yield return Place(second, 0.9f, -1);
            Script a = new(), b = new();
            first.SetCommandSource(a);
            second.SetCommandSource(b);
            a.Command = b.Command = new FighterCommand { AttackPressed = true };
            yield return Frames(20);
            Assert.Greater(first.Damage.Percent, 0f, "El jugador 1 tiene ventaja");
            Assert.Greater(second.Damage.Percent, 0f, "El jugador 2 tiene ventaja");
        }

        [UnityTest]
        public IEnumerator OnlyHighPercentSendsTheRivalOutOfTheStage()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            foreach (float percent in new[] { 0f, 160f })
            {
                yield return Place(dummy, 0.9f, -1);
                yield return Place(hero, 0f, 1);
                dummy.Damage.Clear();
                dummy.Damage.Add(percent);
                Script script = new();
                hero.SetCommandSource(script);
                yield return Press(script, new FighterCommand { Move = Vector2.right, AttackPressed = true });
                script.Command = default;
                yield return Until(() => dummy.State is DinoFight.Fighters.States.HurtState, 5f, "La patada no llega");
                if (percent > 0f) yield return Shot("launch");
                yield return Frames(percent > 0f ? 150 : 90);
                if (percent > 0f) Assert.Less(dummy.Damage.Percent, 1f, "Al 160% debería haber salido y reaparecido a 0%");
                else Assert.Greater(dummy.Damage.Percent, 5f, "Al 0% no debería salir del escenario");
            }
        }

        [UnityTest]
        public IEnumerator FallingOffTheStageRespawnsFromAnEgg()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0);
            hero.Motor.Teleport(new Vector3(-12f, 2f, 0f));
            yield return Until(() => hero.IsKnockedOut, 10f, "No cae al vacío");
            yield return Until(() => !hero.IsKnockedOut, 10f, "No reaparece");
            yield return Shot("respawn");
            yield return Until(() => hero.Motor.IsGrounded && hero.State.CanBeHit, 10f, "No sale del huevo");
        }

        [UnityTest]
        public IEnumerator CpusFightUntilSomeoneWins([Values("Stage_Jungle", "Stage_Volcano", "Stage_Glacier")] string scene)
        {
            LogAssert.ignoreFailingMessages = false;
            yield return StartFight(scene, MatchMode.Solo);
            MatchController match = Match;
            match.GetFighter(0).SetCommandSource(match.CreateCpu(match.GetFighter(0)));

            float limit = Time.realtimeSinceStartup + 90f;
            int shot = 0, longest = 0;
            var outs = new System.Text.StringBuilder();
            foreach (int slot in new[] { 0, 1 })
            {
                Fighter fighter = match.GetFighter(slot);
                fighter.Events.KnockedOut += _ => outs.Append($" {fighter.Damage.Percent:0}%");
                fighter.Events.HitReceived += _ => longest = Mathf.Max(longest, fighter.ComboTaken.Hits);
            }
            while (match.Phase == MatchPhase.Fighting && Time.realtimeSinceStartup < limit)
            {
                if (shot < 6 && 180f - match.TimeLeft > 3f + shot * 7f) yield return Shot($"{scene}_{shot++}");
                yield return null;
            }
            Debug.Log($"DinoFight: {scene} ganador {match.Winner}, vidas {match.Score.GetStocks(0)}-{match.Score.GetStocks(1)}, quedan {match.TimeLeft:0}s, eliminados al{outs}, combo mayor {longest}");
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            yield return Frames(300);
            yield return Shot(scene + "_results");
        }

        [UnityTest]
        public IEnumerator FourFightersPlayUntilOneRemains()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Solo, 4);
            MatchController match = Match;
            Assert.AreEqual(4, match.Fighters.Count);
            match.GetFighter(0).SetCommandSource(match.CreateCpu(match.GetFighter(0)));
            float limit = Time.realtimeSinceStartup + 100f;
            int shot = 0;
            while (match.Phase == MatchPhase.Fighting && Time.realtimeSinceStartup < limit)
            {
                if (shot < 5 && 180f - match.TimeLeft > 2f + shot * 9f) yield return Shot($"four_{shot++}");
                yield return null;
            }
            Debug.Log($"DinoFight: a cuatro gana {match.Winner}, quedan {match.TimeLeft:0}s");
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            yield return Frames(300);
            yield return Shot("four_results");
        }

        /// <summary>Mantener atacar enlaza el golpe normal con el especial de cada dinosaurio.</summary>
        [UnityTest]
        public IEnumerator HoldingAttackChainsIntoEachSpecial()
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            FighterDefinition original = session.GetFighter(0);
            foreach (FighterDefinition fighter in session.Catalog.Fighters)
            {
                session.SetFighter(0, fighter);
                yield return StartFight("Stage_Jungle", MatchMode.Training);
                Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
                yield return Place(dummy, 1f, -1);
                yield return Place(hero, 0f, 1);
                Script script = new() { Command = new FighterCommand { AttackPressed = true, AttackHeld = true } };
                hero.SetCommandSource(script);
                yield return Until(() => !hero.IsSpecialReady, 5f, $"{fighter.DisplayName}: no sale el especial");
                float before = dummy.Damage.Percent;
                Assert.Greater(before, 0f, $"{fighter.DisplayName}: el golpe normal no salió antes");
                yield return Frames(14);
                yield return Shot("special_" + fighter.DisplayName);
                yield return Until(() => dummy.Damage.Percent > before, 5f, $"{fighter.DisplayName}: el especial no golpea");
                yield return Frames(12);
                yield return Shot("special_" + fighter.DisplayName + "_hit");
                Debug.Log($"DinoFight: especial de {fighter.DisplayName}, {dummy.ComboTaken.Hits} golpes, {dummy.Damage.Percent:0}%");
                Assert.GreaterOrEqual(dummy.ComboTaken.Hits, 2, $"{fighter.DisplayName}: el especial no enlaza en combo");
            }
            session.SetFighter(0, original);
        }

        [UnityTest]
        public IEnumerator SpecialsWorkInTheAirToo()
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            FighterDefinition original = session.GetFighter(0);
            foreach (FighterDefinition fighter in session.Catalog.Fighters)
            {
                session.SetFighter(0, fighter);
                yield return StartFight("Stage_Jungle", MatchMode.Training);
                Fighter hero = Match.GetFighter(0);
                Script script = new() { Command = new FighterCommand { JumpPressed = true, JumpHeld = true } };
                hero.SetCommandSource(script);
                yield return Frames(14);
                script.Command = new FighterCommand { AttackPressed = true, AttackHeld = true };
                yield return Until(() => !hero.IsSpecialReady, 5f, $"{fighter.DisplayName}: no sale en el aire");
                script.Command = default;
                yield return Until(() => hero.Motor.IsGrounded && hero.State is DinoFight.Fighters.States.GroundState, 5f, $"{fighter.DisplayName}: se queda atascado");
            }
            session.SetFighter(0, original);
        }

        private static IEnumerator StartTrainingWith(string name)
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            FighterDefinition original = session.GetFighter(0);
            session.SetFighter(0, System.Linq.Enumerable.First(session.Catalog.Fighters, fighter => fighter.DisplayName == name));
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            session.SetFighter(0, original);
        }

        private static IEnumerator LaunchSpecial(Fighter hero, Script script, Vector2 move = default)
        {
            yield return Until(() => hero.IsSpecialReady, 10f, "No se recarga");
            script.Command = new FighterCommand { AttackPressed = true, AttackHeld = true, Move = move };
            yield return Until(() => !hero.IsSpecialReady, 5f, "No sale el especial");
            script.Command = default;
        }

        /// <summary>La segunda carrera de VITA se pide con otra pulsación, puede volver atrás y no hay tercera.</summary>
        [UnityTest]
        public IEnumerator VitaCanChainASecondBolt()
        {
            yield return StartTrainingWith("VITA");
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            Script script = new();
            hero.SetCommandSource(script);
            var attacks = new System.Collections.Generic.List<string>();
            hero.Events.AttackStarted += attack => attacks.Add(attack.name);
            yield return Place(dummy, 5f, -1);
            yield return Place(hero, 0f, 1);

            yield return LaunchSpecial(hero, script);
            yield return Frames(24);
            float far = hero.transform.position.x;
            Assert.Greater(far, 2.5f, "La primera carrera no avanza");
            script.Command = new FighterCommand { AttackPressed = true, Move = Vector2.left };
            yield return Frames(12);
            yield return Shot("special_VITA_second");
            yield return Frames(12);
            Assert.Less(hero.transform.position.x, far - 2f, "La segunda carrera no vuelve");
            script.Command = new FighterCommand { AttackPressed = true };
            yield return Frames(30);
            Assert.AreEqual(1, attacks.FindAll(name => name == "BoltDash").Count, string.Join(",", attacks));
            Assert.AreEqual(1, attacks.FindAll(name => name == "BoltReturn").Count, string.Join(",", attacks));

            // Sin volver a pulsar solo hay una carrera.
            yield return Place(hero, 0f, 1);
            attacks.Clear();
            yield return LaunchSpecial(hero, script);
            yield return Frames(50);
            Assert.IsFalse(attacks.Contains("BoltReturn"), "La segunda carrera sale sola");
        }

        [UnityTest]
        public IEnumerator OnlyOneDashPerJump()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0);
            Script script = new();
            hero.SetCommandSource(script);
            int dashes = 0, airDashes = 0;
            hero.Events.Dashed += () =>
            {
                if (hero.Motor.IsGrounded) dashes++;
                else airDashes++;
            };
            for (int jump = 1; jump <= 2; jump++)
            {
                airDashes = 0;
                yield return Place(hero, 0f, 1);
                hero.Motor.Teleport(new Vector3(-3f, 9f, 0f));
                yield return Frames(4);
                script.Command = new FighterCommand { DashPressed = true };
                yield return Frames(42);
                Assert.IsFalse(hero.Motor.IsGrounded, "La prueba necesita seguir en el aire");
                Assert.IsTrue(hero.States.Dash.IsReady);
                script.Command = new FighterCommand { DashPressed = true };
                yield return Frames(6);
                Assert.AreEqual(1, airDashes, $"Embestidas en el salto {jump}");
                script.Command = default;
                yield return Until(() => hero.Motor.IsGrounded, 5f, "No aterriza");
                yield return Frames(30);
            }
            // En el suelo no hay límite, solo la pausa de siempre.
            dashes = 0;
            for (int i = 0; i < 2; i++)
            {
                yield return Place(hero, 0f, 1);
                script.Command = new FighterCommand { DashPressed = true };
                yield return Frames(40);
            }
            Assert.AreEqual(2, dashes);
        }

        [UnityTest]
        public IEnumerator ColeBoneComesBackAndHitsTwice()
        {
            yield return StartTrainingWith("COLE");
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            Script script = new();
            hero.SetCommandSource(script);
            int hits = 0;
            hero.Events.AttackLanded += (attack, report) => hits += attack.name == "BoneThrow" ? 1 : 0;
            yield return Place(dummy, 3f, -1);
            yield return Place(hero, 0f, 1);
            yield return LaunchSpecial(hero, script);
            for (int i = 0; i < 100; i++)
            {
                if (i == 14) yield return Shot("special_COLE_far");
                // Se mantiene quieto al muñeco para que el hueso lo encuentre también a la vuelta.
                dummy.Motor.Teleport(new Vector3(3f, dummy.transform.position.y > 0.3f ? 0f : dummy.transform.position.y, 0f));
                yield return Frames(1);
            }
            Assert.AreEqual(2, hits);
            Assert.IsNull(Object.FindFirstObjectByType<Projectile>(), "El hueso no desaparece al volver");
        }

        [UnityTest]
        public IEnumerator KiraRoarPushesAwayOnBothSides()
        {
            yield return StartTrainingWith("KIRA");
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            Script script = new();
            hero.SetCommandSource(script);
            foreach (int side in new[] { 1, -1 })
            {
                yield return Place(dummy, side * 1.2f, -side);
                // Siempre mira a la derecha: a la segunda, el muñeco está a su espalda.
                yield return Place(hero, 0f, 1);
                yield return LaunchSpecial(hero, script);
                yield return Until(() => dummy.State is DinoFight.Fighters.States.HurtState && Mathf.Abs(dummy.Motor.Velocity.x) > 1f, 5f, "El rugido no golpea");
                if (side < 0) yield return Shot("special_KIRA_back");
                Assert.AreEqual(side, (int)Mathf.Sign(dummy.Motor.Velocity.x), "No empuja hacia fuera");
                yield return Until(() => dummy.Motor.IsGrounded, 5f, "No aterriza");
            }
        }

        [UnityTest]
        public IEnumerator KuroAppearsBehindTheRival()
        {
            yield return StartTrainingWith("KURO");
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            Script script = new();
            hero.SetCommandSource(script);
            yield return Place(dummy, 3.5f, -1);
            yield return Place(hero, 0f, 1);
            yield return LaunchSpecial(hero, script);
            yield return Until(() => dummy.Damage.Percent > 0f, 5f, "No golpea por la espalda");
            yield return Shot("special_KURO_behind");
            Assert.Greater(hero.transform.position.x, 3.5f);
            Assert.AreEqual(-1, hero.Facing);

            // Al borde del escenario nunca aparece sobre el vacío.
            float edge = Object.FindFirstObjectByType<BattleArena>().FloorRight - 0.2f;
            yield return Until(() => dummy.Motor.IsGrounded, 5f, "No aterriza");
            yield return Place(dummy, edge, -1);
            yield return Place(hero, edge - 3f, 1);
            yield return LaunchSpecial(hero, script);
            yield return Frames(60);
            Assert.IsTrue(hero.Motor.IsGrounded, "Se ha caído del escenario");
        }

        [UnityTest]
        public IEnumerator MonoFreezesInsteadOfLaunching()
        {
            yield return StartTrainingWith("MONO");
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            Script script = new();
            hero.SetCommandSource(script);
            yield return Place(dummy, 1.9f, -1);
            yield return Place(hero, 0f, 1);
            yield return LaunchSpecial(hero, script);
            yield return Until(() => dummy.State is DinoFight.Fighters.States.StunnedState, 5f, "No congela");
            yield return Shot("special_MONO_frozen");
            float x = dummy.transform.position.x;
            yield return Frames(30);
            Assert.AreEqual(x, dummy.transform.position.x, 0.1f);
            Assert.IsInstanceOf<DinoFight.Fighters.States.StunnedState>(dummy.State);
            yield return Until(() => !dummy.State.IsHelpless, 5f, "No se descongela");
        }

        [UnityTest]
        public IEnumerator EveryItemDoesItsJob()
        {
            yield return StartFight("Stage_Jungle", MatchMode.Training);
            Fighter hero = Match.GetFighter(0), dummy = Match.GetFighter(1);
            var spawner = Object.FindFirstObjectByType<ItemSpawner>();
            hero.SetCommandSource(new Script());
            // Solo los objetos de la prueba, sin los que caen solos.
            spawner.SetRunning(false);
            foreach (ItemEffect item in spawner.Rules.Items)
            {
                yield return Until(() => !hero.IsKnockedOut && !dummy.IsKnockedOut && hero.Motor.IsGrounded && dummy.Motor.IsGrounded, 10f, "No vuelven");
                yield return Place(dummy, 1.2f, -1);
                yield return Place(hero, 0f, 1);
                hero.Damage.Clear();
                hero.Damage.Add(50f);
                dummy.Damage.Clear();
                spawner.Spawn(item, hero.Center);
                yield return Frames(6);
                Assert.IsEmpty(spawner.Active, item.name + ": no se recoge");
                yield return Frames(14);
                yield return Shot("item_" + item.name);
                switch (item)
                {
                    case HealEffect: Assert.Less(hero.Damage.Percent, 25f); break;
                    case InvulnerabilityEffect: Assert.IsTrue(hero.IsInvulnerable); break;
                    case FreezeEffect: Assert.IsInstanceOf<DinoFight.Fighters.States.StunnedState>(dummy.State); break;
                    case StatEffect: Assert.IsTrue(hero.Stats.Has(item), item.name + ": no cambia nada"); break;
                    default:
                        yield return Until(() => dummy.Damage.Percent > 0f, 8f, item.name + ": no daña al rival");
                        break;
                }
                // Que un efecto no se mezcle con el siguiente.
                yield return Frames(item is OrbitingBonesEffect ? 440 : 100);
            }
        }

        /// <summary>Medición, no prueba: enfrenta a todos contra todos en ambos lados. Solo se lanza a mano.</summary>
        [UnityTest, Explicit]
        public IEnumerator MeasureBalance()
        {
            yield return Load("MainMenu");
            MatchSession session = Resources.FindObjectsOfTypeAll<MatchSession>()[0];
            session.Prepare(MatchMode.Solo);
            // A una vida caben muchos más combates en el mismo tiempo.
            var stocks = typeof(MatchSession).GetField("stocks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            object originalStocks = stocks.GetValue(session);
            stocks.SetValue(session, 1);
            var played = new int[session.Catalog.Fighters.Count];
            var wins = new int[session.Catalog.Fighters.Count];
            var sides = new int[2];
            var outs = new System.Collections.Generic.List<float>();
            float seconds = 0f;
            float limit = Time.realtimeSinceStartup + 75f;
            for (int round = 0; Time.realtimeSinceStartup < limit; round++)
            {
                int a = Random.Range(0, wins.Length), b = (a + Random.Range(1, wins.Length)) % wins.Length;
                session.SetFighter(0, session.Catalog.Fighters[a]);
                session.SetFighter(1, session.Catalog.Fighters[b]);
                session.Stage = session.Catalog.Stages[round % 3];
                session.Cpu = session.Catalog.CpuProfiles[2];
                yield return Load(session.Stage.SceneName);
                yield return Until(() => Match.Phase == MatchPhase.Fighting, 10f, "No empieza");
                MatchController match = Match;
                match.GetFighter(0).SetCommandSource(match.CreateCpu(match.GetFighter(0)));
                foreach (Fighter fighter in match.Fighters)
                {
                    string last = "";
                    fighter.Events.AttackStarted += attack => last = $"{attack.name} en {fighter.transform.position.x:0.0},{fighter.transform.position.y:0.0}";
                    fighter.Events.Dashed += () => last = $"embestida en {fighter.transform.position.x:0.0},{fighter.transform.position.y:0.0}";
                    fighter.Events.HitReceived += report => last = $"golpe recibido, {report.Damage.Knockback}";
                    fighter.Events.KnockedOut += where =>
                    {
                        outs.Add(fighter.Damage.Percent);
                        // Caer con poco daño suele ser un error de la CPU, no un golpe.
                        if (fighter.Damage.Percent < 50f) Debug.Log($"DinoFight: {fighter.Definition.DisplayName} cae al {fighter.Damage.Percent:0} en {session.Stage.name} {where}; antes: {last}");
                    };
                }
                float begin = Time.realtimeSinceStartup;
                while (match.Phase == MatchPhase.Fighting && Time.realtimeSinceStartup < begin + 20f) yield return null;
                if (match.Phase != MatchPhase.Finished || match.Winner < 0) continue;
                wins[match.Winner == 0 ? a : b]++;
                played[a]++;
                played[b]++;
                sides[match.Winner]++;
                seconds += 180f - match.TimeLeft;
            }
            stocks.SetValue(session, originalStocks);
            Debug.Log($"DinoFight: victorias {string.Join(" ", wins)} de {string.Join(" ", played)}, lados {sides[0]}-{sides[1]}, {seconds / (sides[0] + sides[1]):0}s por vida");
            outs.Sort();
            Debug.Log($"DinoFight: eliminados al {string.Join(" ", outs.ConvertAll(percent => percent.ToString("0")))}");
        }
    }
}
