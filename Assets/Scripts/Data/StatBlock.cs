using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 角色完整属性集合（16 项主属性 + 2 项次级属性），支持直接叠加与百分比增益系数计算。
    /// </summary>
    public class StatBlock
    {
        public readonly Dictionary<MainStatType, float> Main = new Dictionary<MainStatType, float>();
        public readonly Dictionary<SecondaryStatType, float> Secondary = new Dictionary<SecondaryStatType, float>();

        public StatBlock()
        {
            foreach (MainStatType t in System.Enum.GetValues(typeof(MainStatType)))
                Main[t] = 0f;
            foreach (SecondaryStatType t in System.Enum.GetValues(typeof(SecondaryStatType)))
                Secondary[t] = 0f;
        }

        public float Get(MainStatType type) => Main.TryGetValue(type, out var v) ? v : 0f;
        public float Get(SecondaryStatType type) => Secondary.TryGetValue(type, out var v) ? v : 0f;

        public void Set(MainStatType type, float value) => Main[type] = value;
        public void Set(SecondaryStatType type, float value) => Secondary[type] = value;

        public void Add(MainStatType type, float delta) => Main[type] = Get(type) + delta;
        public void Add(SecondaryStatType type, float delta) => Secondary[type] = Get(type) + delta;

        public StatBlock Clone()
        {
            var copy = new StatBlock();
            foreach (var kv in Main) copy.Main[kv.Key] = kv.Value;
            foreach (var kv in Secondary) copy.Secondary[kv.Key] = kv.Value;
            return copy;
        }

        public static StatBlock CreateBaseDefaults()
        {
            var s = new StatBlock();
            s.Set(MainStatType.MaxHealth, 14f);
            s.Set(MainStatType.DamagePercent, 0f);
            s.Set(MainStatType.Range, 3f);
            s.Set(SecondaryStatType.MaxWeapons, 6f);
            s.Set(SecondaryStatType.MapSize, 100f);
            return s;
        }

        public static string GetDisplayName(MainStatType type)
        {
            switch (type)
            {
                case MainStatType.MaxHealth: return "最大生命";
                case MainStatType.Recovery: return "生命再生";
                case MainStatType.LifeSteal: return "生命窃取%";
                case MainStatType.DamagePercent: return "伤害%";
                case MainStatType.MeleeDamage: return "近战伤害";
                case MainStatType.RangedDamage: return "远程伤害";
                case MainStatType.ElementalDamage: return "元素伤害";
                case MainStatType.AttackSpeed: return "攻击速度%";
                case MainStatType.CritChance: return "暴击率%";
                case MainStatType.Engineering: return "工程学";
                case MainStatType.Range: return "范围";
                case MainStatType.Armor: return "护甲";
                case MainStatType.Dodge: return "闪避%";
                case MainStatType.MoveSpeed: return "移动速度%";
                case MainStatType.Luck: return "幸运";
                case MainStatType.Harvest: return "收获";
                default: return type.ToString();
            }
        }

        public static string GetDisplayName(SecondaryStatType type)
        {
            switch (type)
            {
                case SecondaryStatType.MaxWeapons: return "最大武器槽";
                case SecondaryStatType.MapSize: return "战场尺寸";
                default: return type.ToString();
            }
        }

        public static string FormatModifier(MainStatType type, float delta)
        {
            string sign = delta >= 0 ? "+" : "";
            string unit = IsPercentStat(type) ? "%" : "";
            return $"{sign}{Mathf.RoundToInt(delta)}{unit} {GetDisplayName(type)}";
        }

        public static string FormatModifier(SecondaryStatType type, float delta)
        {
            string sign = delta >= 0 ? "+" : "";
            return $"{sign}{Mathf.RoundToInt(delta)} {GetDisplayName(type)}";
        }

        public static bool IsPercentStat(MainStatType type)
        {
            return type == MainStatType.LifeSteal ||
                   type == MainStatType.DamagePercent ||
                   type == MainStatType.AttackSpeed ||
                   type == MainStatType.CritChance ||
                   type == MainStatType.Dodge ||
                   type == MainStatType.MoveSpeed;
        }
    }
}
