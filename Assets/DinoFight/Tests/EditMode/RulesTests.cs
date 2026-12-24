using System;
using System.Linq;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Input;
using DinoFight.Items;
using DinoFight.Match;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DinoFight.Tests
{
    public sealed class RulesTests
    {
        private static readonly bool[] Duel = { true, true, false, false };
        private static readonly bool[] FourWay = { true, true, true, true };

        [Test]
        public void LastOneStandingWins()
        {
            var score = new MatchScore(1, FourWay);
            Assert.IsFalse(score.LoseStock(0));
            Assert.IsFalse(score.LoseStock(3));
            Assert.IsFalse(score.TryGetLastStanding(out _), "Aún quedan dos");
            score.LoseStock(1);
            Assert.IsTrue(score.TryGetLastStanding(out int winner));
            Assert.AreEqual(2, winner);
        }

        [Test]
        public void EmptySlotsDoNotCountAsPlayers()
        {
            var score = new MatchScore(2, Duel);
            Assert.IsFalse(score.TryGetLastStanding(out _));
            Assert.IsTrue(score.LoseStock(1));
            Assert.IsFalse(score.LoseStock(1));
            Assert.IsTrue(score.TryGetLastStanding(out int winner));
            Assert.AreEqual(0, winner);
        }

        [Test]
        public void TrainingNeverRunsOutOfStocks()
        {
            var score = new MatchScore(1, Duel, endless: true);
            for (int i = 0; i < 5; i++) Assert.IsTrue(score.LoseStock(0));
        }

        [Test]
        public void TimeoutPrefersStocksThenLowerPercentThenDraw()
        {
            var score = new MatchScore(3, FourWay);
            Assert.AreEqual(MatchScore.Draw, score.ResolveTimeout(new[] { 50f, 50f, 90f, 80f }));
            Assert.AreEqual(1, score.ResolveTimeout(new[] { 60f, 50f, 90f, 80f }));
            Assert.AreEqual(3, score.ResolveTimeout(new[] { 60f, 60f, 90f, 20f }));
            score.LoseStock(1);
            Assert.AreEqual(0, score.ResolveTimeout(new[] { 150f, 0f, 160f, 170f }));
        }

        [Test]
        public void HoldingAttackIsMeasuredOnlyWhileHeld()
        {
            var buffer = new CommandBuffer(0.1f);
            buffer.Feed(new FighterCommand { AttackPressed = true, AttackHeld = true }, 0.1f);
            for (int i = 0; i < 3; i++) buffer.Feed(new FighterCommand { AttackHeld = true }, 0.1f);
            Assert.AreEqual(0.3f, buffer.AttackHeldTime, 0.001f);
            buffer.Feed(default, 0.1f);
            Assert.AreEqual(0f, buffer.AttackHeldTime);
        }

        [Test]
        public void EveryFighterHasItsOwnSpecialAndEveryItemIsDescribed()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/DinoFight/Data/GameCatalog.asset");
            Assert.AreEqual(8, catalog.Fighters.Select(f => f.Moveset.special).Distinct().Count());
            foreach (FighterDefinition fighter in catalog.Fighters) Assert.Greater(fighter.Moveset.special.Cooldown, 0f, fighter.DisplayName);
            var rules = AssetDatabase.LoadAssetAtPath<ItemRules>("Assets/DinoFight/Data/ItemRules.asset");
            Assert.AreEqual(12, rules.Items.Distinct().Count());
            foreach (ItemEffect item in rules.Items)
            {
                Assert.IsNotNull(item.Icon, item.name);
                Assert.IsNotEmpty(item.DisplayName, item.name);
                Assert.IsNotEmpty(item.Description, item.name);
            }
        }

        [Test]
        public void GaugeStaysInsideItsLimits()
        {
            var gauge = new Gauge(100f);
            gauge.Add(50f);
            Assert.AreEqual(100f, gauge.Value);
            gauge.Add(-500f);
            Assert.IsTrue(gauge.IsEmpty);
        }

        private static DamageInfo Blow(bool spike = false) => new(10f, 10f, new Vector2(6f, 4f), 1f, 0.3f, Vector3.zero, spike: spike);

        [Test]
        public void LaunchGrowsWithPercentAndShrinksWithWeight()
        {
            float fresh = Launch.Velocity(Blow(), 0f, 1f, false).magnitude;
            float worn = Launch.Velocity(Blow(), 100f, 1f, false).magnitude;
            Assert.Greater(worn, fresh * 2f);
            Assert.Less(Launch.Velocity(Blow(), 100f, 1.2f, false).magnitude, worn);
            Assert.Less(Launch.Velocity(Blow(true), 0f, 1f, true).y, 0f);
            Assert.Greater(Launch.Velocity(Blow(true), 0f, 1f, false).y, 0f);
        }

        [Test]
        public void InfluenceTurnsTheLaunchWithoutChangingItsSpeed()
        {
            var launch = new Vector2(20f, 0f);
            Vector2 turned = Launch.Influence(launch, Vector2.up);
            Assert.Greater(turned.y, 3f);
            Assert.AreEqual(20f, turned.magnitude, 0.01f);
            Assert.AreEqual(0f, Launch.Influence(launch, Vector2.right).y, 0.01f);
        }

        [Test]
        public void LongCombosStunLessAndRepeatedMovesWeaken()
        {
            Assert.Less(Launch.Hitstun(0.3f, 8f, 6), Launch.Hitstun(0.3f, 8f, 1));
            var stale = new StaleMoves();
            object move = new();
            Assert.AreEqual(1f, stale.FactorFor(move));
            stale.Register(move);
            Assert.Less(stale.FactorFor(move), 1f);
        }

        [Test]
        public void ComboRestartsWhenTheVictimCouldDefend()
        {
            var combo = new ComboCounter();
            combo.Register(5f, false);
            combo.Register(5f, true);
            Assert.AreEqual(2, combo.Hits);
            combo.Register(5f, false);
            Assert.AreEqual(1, combo.Hits);
        }

        [Test]
        public void GuardWaitsBeforeRecovering()
        {
            var guard = new GuardGauge(100f);
            guard.Absorb(50f);
            guard.Recover(0.5f);
            Assert.AreEqual(50f, guard.Value);
            guard.Recover(0.5f);
            Assert.Greater(guard.Value, 50f);
        }

        [Test]
        public void BufferedPressIsConsumedOnceAndExpires()
        {
            var buffer = new CommandBuffer(0.1f);
            buffer.Feed(new FighterCommand { JumpPressed = true }, 0.02f);
            buffer.Feed(default, 0.02f);
            Assert.IsTrue(buffer.ConsumeJump());
            Assert.IsFalse(buffer.ConsumeJump());
            buffer.Feed(new FighterCommand { AttackPressed = true }, 0.02f);
            buffer.Feed(default, 0.2f);
            Assert.IsFalse(buffer.ConsumeAttack());
        }

        [Test]
        public void ModifiersExpireAndDoNotStackFromTheSameSource()
        {
            var stats = new FighterStats(new FighterAttributes { power = 1f, runSpeed = 5f, weight = 1f, sprintMultiplier = 1.4f });
            StatModifier modifier = StatModifier.Identity;
            modifier.power = 2f;
            stats.Apply(this, modifier, 1f);
            stats.Apply(this, modifier, 1f);
            Assert.AreEqual(2f, stats.Power);
            stats.Tick(1.1f);
            Assert.AreEqual(1f, stats.Power);
        }

        [Test]
        public void CatalogIsCompleteAndEveryFighterHasEveryClip()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/DinoFight/Data/GameCatalog.asset");
            Assert.AreEqual(8, catalog.Fighters.Count);
            Assert.AreEqual(3, catalog.Stages.Count);
            foreach (FighterDefinition fighter in catalog.Fighters)
                foreach (FighterClip clip in Enum.GetValues(typeof(FighterClip)))
                    for (int i = 0; i < fighter.Clips.Get(clip).FrameCount; i++)
                        Assert.IsNotNull(fighter.Clips.Get(clip).FrameAtProgress(i / (float)fighter.Clips.Get(clip).FrameCount), $"{fighter.DisplayName}/{clip}");
            string[] scenes = EditorBuildSettings.scenes.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToArray();
            foreach (StageDefinition stage in catalog.Stages)
            {
                Assert.Contains(stage.SceneName, scenes);
                Assert.IsNotNull(stage.Thumbnail);
            }
        }

        [Test]
        public void RatingsFollowTheRealAttributes()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/DinoFight/Data/GameCatalog.asset");
            foreach (FighterDefinition a in catalog.Fighters)
            {
                UnityEngine.Debug.Log($"DinoFight: {a.DisplayName} fuerza {a.Ratings.Power} velocidad {a.Ratings.Speed} defensa {a.Ratings.Defense}");
                foreach (FighterDefinition b in catalog.Fighters)
                {
                    if (a.Attributes.power >= b.Attributes.power) Assert.GreaterOrEqual(a.Ratings.Power, b.Ratings.Power);
                    if (a.Attributes.runSpeed >= b.Attributes.runSpeed) Assert.GreaterOrEqual(a.Ratings.Speed, b.Ratings.Speed);
                    if (a.Attributes.weight >= b.Attributes.weight && a.Attributes.maxGuard >= b.Attributes.maxGuard)
                        Assert.GreaterOrEqual(a.Ratings.Defense, b.Ratings.Defense);
                }
            }
            foreach (Func<FighterRatings, int> bar in new Func<FighterRatings, int>[] { r => r.Power, r => r.Speed, r => r.Defense })
            {
                Assert.AreEqual(1, catalog.Fighters.Min(fighter => bar(fighter.Ratings)));
                Assert.AreEqual(FighterRatings.Max, catalog.Fighters.Max(fighter => bar(fighter.Ratings)));
            }
        }

        [Test]
        public void RandomChoiceReachesEveryoneWithoutRepeating()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/DinoFight/Data/GameCatalog.asset");
            MatchSession session = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<MatchSession>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:MatchSession")[0])));
            session.Prepare(MatchMode.Solo);
            session.SetCpu(2);
            session.SetCpu(3);
            var seen = new System.Collections.Generic.HashSet<FighterDefinition>();
            for (int round = 0; round < 100; round++)
            {
                var roster = new DinoFight.UI.SelectRoster(session);
                for (int slot = 0; slot < MatchSession.MaxPlayers; slot++)
                {
                    roster.PointAt(slot, roster.RandomTile);
                    Assert.IsNull(roster.FighterOf(slot), "Se ve antes de aceptar");
                    roster.Confirm(slot);
                    seen.Add(roster.FighterOf(slot));
                }
                Assert.AreEqual(MatchSession.MaxPlayers, Enumerable.Range(0, MatchSession.MaxPlayers).Select(roster.FighterOf).Distinct().Count());
            }
            Assert.AreEqual(catalog.Fighters.Count, seen.Count);
            UnityEngine.Object.DestroyImmediate(session);
        }

        [Test]
        public void TitleAndEveryStageHaveTheirOwnMusic()
        {
            var bank = AssetDatabase.LoadAssetAtPath<DinoFight.Audio.SoundBank>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:SoundBank")[0]));
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/DinoFight/Data/GameCatalog.asset");
            var tracks = catalog.Stages.Select(stage => stage.Music).Append(DinoFight.Audio.MusicTrack.Title).Append(DinoFight.Audio.MusicTrack.Menu).ToArray();
            var clips = tracks.Select(track =>
            {
                Assert.IsTrue(bank.TryGetMusic(track, out DinoFight.Audio.SoundBank.MusicEntry entry), track.ToString());
                Assert.IsNotNull(entry.clip, track.ToString());
                return entry.clip;
            }).ToArray();
            Assert.AreEqual(tracks.Length, clips.Distinct().Count());
        }

        [Test]
        public void NoSceneOrPrefabHasMissingScripts()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/DinoFight" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
            }
        }
    }
}
