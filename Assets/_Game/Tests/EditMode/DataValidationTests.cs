using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dawn.Tests
{
    /// <summary>수치 에셋이 빠지거나 말이 안 되는 값이 들어가면 실행하기 전에 알려 준다.</summary>
    public sealed class DataValidationTests
    {
        private const string Folder = "Assets/_Game/Data";
        private const string ScenePath = "Assets/_Game/Scenes/Dawn.unity";

        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>(Folder + "/GameConfig.asset");

        [Test]
        public void WebPlayerHasKoreanFontAndMatchingMusicLoops()
        {
            var font = Resources.Load<Font>("DawnWeb/NanumGothic-Bold");
            Assert.NotNull(font);
            foreach (char c in "시작하기전투") Assert.IsTrue(font.HasCharacter(c), c.ToString());
            Assert.NotNull(Resources.Load<TextAsset>("DawnWeb/OFL"));
            var loops = new HashSet<AudioClip>();
            int samples = 0;
            for (int i = 0; i < 4; i++)
            {
                var clip = Resources.Load<AudioClip>("DawnWeb/Loop" + i);
                Assert.NotNull(clip);
                Assert.IsTrue(loops.Add(clip));
                Assert.Greater(clip.samples, 0);
                if (i == 0) samples = clip.samples;
                Assert.AreEqual(samples, clip.samples);
            }
        }

        [Test]
        public void AllNewIconsAndBossPortraitsHaveDistinctCells()
        {
            var sheet = Resources.Load<Texture2D>("DawnArt/Sigils2");
            Assert.NotNull(sheet);
            var cells = new HashSet<Rect>();
            for (var kind = UpgradeKind.Ray; kind <= UpgradeKind.Supernova; kind++)
            {
                var sprite = UiKit.Icon(kind);
                Assert.AreSame(sheet, sprite.texture);
                Assert.IsTrue(cells.Add(sprite.rect), kind.ToString());
            }
            Assert.AreEqual(16, cells.Count);
            cells.Clear();
            foreach (var chapter in Config.chapters)
            {
                Assert.GreaterOrEqual(chapter.trapWarning, 1);
                Assert.Greater(chapter.trapRecovery, chapter.trapWarning);
                Assert.IsTrue(cells.Add(UiKit.BossArt(chapter.boss).rect));
            }
            Assert.AreEqual(6, cells.Count);
        }

        private static IEnumerable<ScriptableObject> Assets =>
            AssetDatabase.FindAssets("t:ScriptableObject", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ScriptableObject>);

        [Test]
        public void EveryConfigReferenceIsSet()
        {
            foreach (FieldInfo field in typeof(GameConfig).GetFields())
            {
                object value = field.GetValue(Config);
                if (value is Array array)
                {
                    Assert.Greater(array.Length, 0, field.Name);
                    foreach (object item in array) Assert.IsTrue(item as UnityEngine.Object, field.Name);
                }
                else if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType)) Assert.IsTrue(value as UnityEngine.Object, field.Name);
            }
        }

        [Test]
        public void EveryDataAssetIsUsedByTheConfig()
        {
            GameConfig config = Config;
            var used = new HashSet<ScriptableObject> { config, config.player, config.magic, config.feel, config.chat };
            used.UnionWith(config.bosses);
            used.UnionWith(config.enemies);
            used.UnionWith(config.chapters);
            used.UnionWith(config.upgrades);
            foreach (ScriptableObject asset in Assets) Assert.IsTrue(used.Contains(asset), $"{asset.name}이(가) GameConfig에 연결되지 않았습니다.");
        }

        [Test]
        public void ValuesRespectMinAndRange()
        {
            int count = 0;
            foreach (ScriptableObject asset in Assets) count += CheckFields(asset, asset.name);
            Assert.Greater(count, 150);
        }

        private static int CheckFields(object target, string path)
        {
            int count = 0;
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(target);
                string name = $"{path}.{field.Name}";
                if (value is float || value is int)
                {
                    float number = Convert.ToSingle(value);
                    Assert.IsFalse(float.IsNaN(number) || float.IsInfinity(number), name);
                    var min = field.GetCustomAttribute<MinAttribute>();
                    if (min != null) Assert.GreaterOrEqual(number, min.min, name);
                    var range = field.GetCustomAttribute<UnityEngine.RangeAttribute>();
                    if (range != null) Assert.That(number, Is.InRange(range.min, range.max), name);
                    count++;
                }
                else if (value is IEnumerable list && !(value is string))
                {
                    foreach (object item in list)
                        if (IsData(item)) count += CheckFields(item, name);
                }
                else if (IsData(value)) count += CheckFields(value, name);
            }
            return count;
        }

        private static bool IsData(object value) =>
            value != null && !(value is UnityEngine.Object) && value.GetType().Namespace == "Dawn" && !value.GetType().IsEnum;

        [Test]
        public void EveryEnemyKindHasOneDefinition()
        {
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind))) Assert.AreEqual(1, Config.enemies.Count(e => e.kind == kind), kind.ToString());
        }

        [Test]
        public void EveryUpgradeKindHasOneDefinitionWithText()
        {
            foreach (UpgradeKind kind in Enum.GetValues(typeof(UpgradeKind))) Assert.AreEqual(1, Config.upgrades.Count(u => u.kind == kind), kind.ToString());
            foreach (UpgradeDefinition upgrade in Config.upgrades)
            {
                Assert.IsNotEmpty(upgrade.title);
                Assert.IsNotEmpty(upgrade.description);
                Assert.That(upgrade.MaxLevel, Is.InRange(1, 4), upgrade.name);
                Assert.AreEqual(upgrade.slot == UpgradeSlot.Fusion, upgrade.needsLevel > 0, upgrade.name);
                if (upgrade.slot == UpgradeSlot.Spell) Assert.IsTrue(upgrade.levels.All(l => l.cooldown > 0), upgrade.name);
            }
        }

        [Test]
        public void EveryUpgradeLevelChangesSomethingOnTheCard()
        {
            foreach (UpgradeDefinition upgrade in Config.upgrades)
                for (int level = 0; level < upgrade.MaxLevel; level++)
                {
                    List<UpgradeText.Row> rows = UpgradeText.Rows(upgrade, level);
                    Assert.That(rows.Count, Is.InRange(1, 5), upgrade.name);
                    // 벼린 날은 사용자가 평타 공격력만 오르게 정했다.
                    Assert.GreaterOrEqual(rows.Count(r => r.Changed), upgrade.kind == UpgradeKind.Edge ? 1 : 2, $"{upgrade.name} {level + 1}단계");
                }
        }

        [Test]
        public void ThereAreEnoughUpgradesForTheWholeRun()
        {
            int picks = Config.chapters.Sum(c => c.waves.Length + (c.endsWithBoss ? 1 : 0));
            int others = Config.upgrades.Where(u => !u.locked && u.needsLevel == 0 && u.slot != UpgradeSlot.Spell).Sum(u => u.MaxLevel);
            int spells = Config.upgrades.Where(u => u.slot == UpgradeSlot.Spell).OrderBy(u => u.MaxLevel).Take(Config.magic.maxSpells).Sum(u => u.MaxLevel);
            Assert.GreaterOrEqual(others + spells, picks + 3);
        }

        [Test]
        public void CrescentIsLockedAndNeverOffered()
        {
            Assert.IsTrue(Config.Upgrade(UpgradeKind.Crescent).locked);
            for (int seed = 0; seed < 20; seed++)
            {
                var random = new System.Random(seed);
                var run = new RunState(Config.feel, Config.magic.maxSpells);
                for (int pick = 0; pick < 42; pick++)
                {
                    List<UpgradeDefinition> offer = run.Offer(Config.upgrades, 3, random);
                    Assert.AreEqual(3, offer.Count, $"{pick + 1}번째 선택");
                    Assert.IsFalse(offer.Any(u => u.locked || u.kind == UpgradeKind.Shatter || u.kind == UpgradeKind.SwordStorm));
                    run.Take(offer[random.Next(offer.Count)]);
                }
            }
        }

        [Test]
        public void PerfectDodgeIsStricterThanAPlainDodge()
        {
            Assert.Greater(Config.player.perfectWindow, 0.1f, "사람이 맞출 수 있어야 한다");
            Assert.LessOrEqual(Config.player.perfectWindow, Config.player.dashInvulnerable * 0.75f);
        }

        [Test]
        public void ParryIsStricterThanAPerfectDodgeAndCannotBeMashed()
        {
            PlayerStats stats = Config.player;
            Assert.GreaterOrEqual(stats.parryWindow, 0.1f, "사람이 맞출 수 있어야 한다");
            Assert.LessOrEqual(stats.parryWindow, stats.perfectWindow * 0.75f);
            Assert.LessOrEqual(stats.parryWindow / (stats.parryWindow + stats.parryMiss), 0.3f, "마구 눌러도 대부분 빗나간다");
            Assert.Greater(stats.parryDamage, stats.burstDamage, "더 어려우므로 완벽한 회피보다 세다");
            Assert.LessOrEqual(Config.feel.parryHitStop + Config.feel.parrySlowTime, 1, "너무 오래 느려지지 않는다");
        }

        [Test]
        public void ChatHasSecretPictures()
        {
            CollectionAssert.AreEqual(new[] { "523", "hammol", "bong", "kingbong", "panza", "pigddak", "leesex", "bongbongbong", "jiseung" }, Config.chat.secrets.Select(s => s.word));
            Assert.AreEqual(10, Config.chat.secretTime);
            foreach (ChatSecret secret in Config.chat.secrets)
            {
                Assert.IsTrue(secret.image, secret.word);
                Assert.LessOrEqual(secret.word.Length, Config.chat.maxLength);
            }
        }

        [Test]
        public void EverySpellSlotHasAKeyAndThereIsAChoiceOfSpells()
        {
            Assert.AreEqual(3, Config.magic.maxSpells);
            Assert.AreEqual(Config.magic.maxSpells, UpgradeText.SpellKeys.Length);
            Assert.Greater(Config.upgrades.Count(u => u.slot == UpgradeSlot.Spell), Config.magic.maxSpells);
        }

        [Test]
        public void ChaptersArePlayable()
        {
            ChapterDefinition[] chapters = Config.chapters;
            Assert.IsTrue(chapters[chapters.Length - 1].endsWithBoss);
            Assert.AreEqual(EnemyKind.Boss, chapters[chapters.Length - 1].boss);
            CollectionAssert.AllItemsAreUnique(chapters.Select(c => c.boss));
            foreach (ChapterDefinition chapter in chapters)
            {
                Assert.IsTrue(chapter.endsWithBoss, chapter.name);
                Assert.IsNotEmpty(chapter.title);
                Assert.Greater(chapter.waves.Length, 0);
                if (chapter.endsWithBoss) Assert.IsNotEmpty(Config.Boss(chapter.boss).subtitle);
                foreach (WaveDefinition wave in chapter.waves)
                {
                    Assert.Greater(wave.TotalCount, 0);
                    foreach (WaveDefinition.Group group in wave.groups) Assert.IsFalse(Config.IsBoss(group.kind), chapter.name);
                }
            }
        }

        [Test]
        public void EveryMonsterAndBossAppearsSomewhere()
        {
            var seen = new HashSet<EnemyKind> { EnemyKind.Splitling };
            foreach (ChapterDefinition chapter in Config.chapters)
            {
                if (chapter.endsWithBoss) seen.Add(chapter.boss);
                foreach (WaveDefinition wave in chapter.waves) seen.UnionWith(wave.groups.Select(g => g.kind));
            }
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(EnemyKind)), seen);
        }

        [Test]
        public void ThreeHitsKillAndThereIsTimeToRecover()
        {
            Assert.AreEqual(3, Config.player.hearts);
            Assert.GreaterOrEqual(Config.player.hurtInvulnerable, 1.5f);
            Assert.Less(Config.feel.guardEnding, Config.player.hurtInvulnerable);
            Assert.Less(Config.player.hurtRadius, Config.player.radius);
        }

        [Test]
        public void TouchingABossHurtsButThereIsTimeToStepAway()
        {
            foreach (BossStats boss in Config.bosses)
            {
                float reach = Config.Enemy(boss.kind).radius * boss.touchScale;
                Assert.Greater(reach, 0.5f, boss.name);
                CanWalkOut(reach, boss.touchGrace, $"{boss.name} 몸");
            }
        }

        [Test]
        public void ComboEndsWithTheStrongestHit()
        {
            AttackStep[] combo = Config.player.combo;
            Assert.GreaterOrEqual(combo.Length, 2);
            Assert.IsTrue(combo[combo.Length - 1].heavy);
            Assert.AreEqual(combo.Max(s => s.damage), combo[combo.Length - 1].damage);
        }

        /// <summary>예고가 뜬 뒤 0.25초 만에 알아채고 걷기만 해도 가운데에서 빠져나올 수 있어야 한다.</summary>
        private static void CanWalkOut(float distance, float time, string what)
        {
            const float reaction = 0.25f;
            float walk = Config.player.moveSpeed * (time - reaction);
            Assert.GreaterOrEqual(walk, distance + Config.player.hurtRadius, $"{what}: {time:0.00}초 안에 {distance:0.0}m를 벗어날 수 없다");
        }

        [Test]
        public void EveryAttackCanBeWalkedOutOf()
        {
            foreach (EnemyDefinition enemy in Config.enemies)
            {
                if (Config.IsBoss(enemy.kind)) continue;
                bool leaps = enemy.kind == EnemyKind.Splitter || enemy.kind == EnemyKind.Splitling;
                float extra = leaps ? enemy.strike : 0;
                CanWalkOut(enemy.attackRadius, enemy.windup + extra, enemy.name);
                if (enemy.repeats.Max() > 1) CanWalkOut(enemy.attackRadius, enemy.repeatWindup + extra, enemy.name + " 연속 공격");
                if (enemy.kind == EnemyKind.Brute) CanWalkOut(enemy.attackRadius * 0.5f, enemy.repeatWindup, enemy.name + " 균열");
            }
            foreach (BossStats boss in Config.bosses)
            {
                float pace = boss.phaseTwoSpeed;
                CanWalkOut(boss.eruptionRadius, boss.eruptionDelay, boss.name + " 발밑 폭발");
                CanWalkOut(ProjectileSystem.LaneWidth, boss.volleyWindup / pace, boss.name + " 탄막");
                CanWalkOut(boss.beamWidth, boss.beamWindup / pace, boss.name + " 빛줄기");
                CanWalkOut(boss.rainRadius, boss.rainWindup, boss.name + " 쏟아지는 폭발");
                CanWalkOut(boss.crackRadius, boss.crackWindup / pace, boss.name + " 균열");
                CanWalkOut(boss.ringWidth, boss.ringWindup / pace, boss.name + " 고리");
                CanWalkOut(boss.chargeWidth, boss.chargeWindup / pace, boss.name + " 돌진");
                CanWalkOut(boss.pressureRadius, boss.pressureWindup, boss.name + " 압박");
                CanWalkOut(ProjectileSystem.LaneWidth, boss.boomerangWindup / pace, boss.name + " 칼날");
                CanWalkOut(boss.curtainShift - boss.curtainGap, boss.curtainWindup / pace, boss.name + " 틈으로");
                CanWalkOut(boss.safeStep - boss.safeRadius, boss.safeWindup / pace, boss.name + " 안전한 빛으로");
                CanWalkOut(boss.blinkRadius, boss.blinkWindup / pace, boss.name + " 순간이동");
                CanWalkOut(boss.chaseRadius, boss.chaseWindup / pace, boss.name + " 가시");
                CanWalkOut(boss.pinWidth, boss.pinWindup / pace, boss.name + " 도는 빛");
                CanWalkOut(boss.checkerRadius, boss.checkerWindup / pace, boss.name + " 바닥");
                Assert.Greater(boss.checkerSpacing * Mathf.Sqrt(2) / 2, boss.checkerRadius + Config.player.hurtRadius, boss.name + " 바닥 사이에 설 자리");
            }
        }

        [Test]
        public void BossesGetHarderAndPhaseTwoBringsSomethingNew()
        {
            var used = new HashSet<BossPattern>();
            float before = 0;
            foreach (ChapterDefinition chapter in Config.chapters)
            {
                BossStats boss = Config.Boss(chapter.boss);
                Assert.Greater(Config.Enemy(chapter.boss).health, before, boss.name);
                before = Config.Enemy(chapter.boss).health;
                Assert.GreaterOrEqual(boss.phaseOne.Distinct().Count(), 5, boss.name);
                Assert.Greater(boss.phaseTwo.Length, boss.phaseOne.Length, boss.name);
                Assert.IsNotEmpty(boss.phaseTwo.Except(boss.phaseOne), boss.name);
                used.UnionWith(boss.phaseOne.Concat(boss.phaseTwo));
            }
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(BossPattern)), used);
        }

        /// <summary>보스의 내려치기는 커서 회피를 한 번 써야 하지만, 회피로는 반드시 빠져나올 수 있다.</summary>
        [Test]
        public void BossSlamCanBeDashedOutOf()
        {
            PlayerStats player = Config.player;
            float dash = player.dashSpeed * player.dashDuration;
            foreach (BossStats boss in Config.bosses)
            {
                float walk = player.moveSpeed * (boss.slamWindup / boss.phaseTwoSpeed - 0.25f - player.dashDuration);
                Assert.GreaterOrEqual(walk + dash, boss.slamRadius + player.hurtRadius, boss.name);
            }
        }

        [Test]
        public void GameSceneIsTheFirstBuildScene()
        {
            EditorBuildSettingsScene first = EditorBuildSettings.scenes.First(s => s.enabled);
            Assert.AreEqual(ScenePath, first.path);
        }
    }
}
