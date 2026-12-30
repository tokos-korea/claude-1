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
            var used = new HashSet<ScriptableObject> { config, config.player, config.boss, config.feel };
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
                Assert.Greater(upgrade.value, 0);
            }
        }

        [Test]
        public void ThereAreEnoughUpgradesForTheWholeRun()
        {
            int picks = Config.chapters.Sum(c => c.waves.Length);
            Assert.GreaterOrEqual(Config.upgrades.Sum(u => u.maxStacks), picks + 3);
        }

        [Test]
        public void ChaptersArePlayable()
        {
            ChapterDefinition[] chapters = Config.chapters;
            for (int i = 0; i < chapters.Length; i++)
            {
                Assert.IsNotEmpty(chapters[i].title);
                Assert.Greater(chapters[i].waves.Length, 0);
                Assert.AreEqual(i == chapters.Length - 1, chapters[i].endsWithBoss, "보스는 마지막 장에만 나온다");
                foreach (WaveDefinition wave in chapters[i].waves)
                {
                    Assert.Greater(wave.TotalCount, 0);
                    foreach (WaveDefinition.Group group in wave.groups) Assert.AreNotEqual(EnemyKind.Boss, group.kind);
                }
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

        [Test]
        public void AttacksLeaveTimeToReact()
        {
            foreach (EnemyDefinition enemy in Config.enemies) Assert.GreaterOrEqual(enemy.windup, 0.4f, enemy.name);
            Assert.GreaterOrEqual(Config.boss.slamWindup / Config.boss.phaseTwoSpeed, 0.45f);
            Assert.GreaterOrEqual(Config.boss.chargeWindup / Config.boss.phaseTwoSpeed, 0.4f);
            Assert.GreaterOrEqual(Config.boss.eruptionDelay, 0.4f);
        }

        [Test]
        public void GameSceneIsTheFirstBuildScene()
        {
            EditorBuildSettingsScene first = EditorBuildSettings.scenes.First(s => s.enabled);
            Assert.AreEqual(ScenePath, first.path);
        }
    }
}
