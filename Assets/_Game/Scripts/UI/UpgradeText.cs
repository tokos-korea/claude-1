using System.Collections.Generic;

namespace Dawn
{
    /// <summary>카드와 능력 목록에 적을 효과. 게임이 실제로 쓰는 수치에서 그대로 만든다.</summary>
    public static class UpgradeText
    {
        public readonly struct Row
        {
            public readonly string Name;
            /// <summary>아직 없는 능력이면 비어 있다.</summary>
            public readonly string Now;
            public readonly string Next;
            public bool Changed => Now != Next;

            public Row(string name, string now, string next)
            {
                Name = name;
                Now = now;
                Next = next;
            }
        }

        /// <param name="level">지금 단계. 0이면 아직 없다.</param>
        public static List<Row> Rows(UpgradeDefinition upgrade, int level)
        {
            UpgradeLevel now = level > 0 ? upgrade.levels[level - 1] : null;
            UpgradeLevel next = upgrade.levels[level < upgrade.MaxLevel ? level : level - 1];
            var rows = new List<Row>();
            Add(rows, upgrade.countName, now?.count, next.count, upgrade.countUnit);
            Add(rows, upgrade.damageName, now?.damage, next.damage, "");
            Add(rows, upgrade.radiusName, now?.radius, next.radius, "m");
            Add(rows, upgrade.secondsName, now?.seconds, next.seconds, "초");
            Add(rows, upgrade.cooldownName, now?.cooldown, next.cooldown, "초");
            Add(rows, upgrade.percentName, now?.percent, next.percent, "%");
            return rows;
        }

        private static void Add(List<Row> rows, string name, float? now, float next, string unit)
        {
            if (string.IsNullOrEmpty(name) || (next <= 0 && !(now > 0))) return;
            rows.Add(new Row(name, now.HasValue ? Format(now.Value, unit) : "", Format(next, unit)));
        }

        private static string Format(float value, string unit) => value <= 0 ? "없음" : value.ToString("0.#") + unit;

        /// <summary>마법 칸의 키. PlayerInput과 같은 순서다.</summary>
        public static readonly string[] SpellKeys = { "Q", "E", "R" };

        /// <param name="spellSlot">마법이면 들어갈 칸.</param>
        public static string Slot(UpgradeSlot slot, int spellSlot = 0) => slot switch
        {
            UpgradeSlot.Spell => SpellKeys[spellSlot] + "키 마법",
            UpgradeSlot.Attack => "공격",
            UpgradeSlot.Dash => "회피",
            UpgradeSlot.Aura => "자동",
            UpgradeSlot.Burst => "새벽빛",
            UpgradeSlot.Passive => "패시브",
            _ => "합체"
        };
    }
}
