using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    public class RoleConfig
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string IconPath;
        public string SpritePath;
        public bool DefaultUnlocked;
        public string LockHint;
        public Dictionary<MainStatType, float> InitMain = new Dictionary<MainStatType, float>();
        public Dictionary<MainStatType, float> BonusPercentMain = new Dictionary<MainStatType, float>();
        public Dictionary<SecondaryStatType, float> InitSecondary = new Dictionary<SecondaryStatType, float>();
        public List<(string weaponId, int level)> StartingWeaponChoices = new List<(string, int)>();
    }

    public class WeaponConfig
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public WeaponCategory Category;
        public string IconPath;
        public string SpritePath;
        public int MinLevel = 1;
        public int MaxLevel = 5;
        public int BasePrice;

        public float BaseDamage;
        public float DamageStep;
        public float BaseCooldown;
        public float CooldownStep;
        public float BaseRange;
        public float RangeStep;
        public float BaseKnockback;
        public float KnockbackStep;
        public float BaseCritRate;
        public float CritRateStep;
        public float CritMultiplier = 1.75f;

        // 受角色属性影响的缩放系数 (基础系数, 每级递增)
        public Dictionary<MainStatType, (float init, float step)> DamageScaling = new Dictionary<MainStatType, (float, float)>();
    }

    public class ItemConfig
    {
        public string Id;
        public string DisplayName;
        public string IconPath;
        public int Tier; // 1..5
        public int BasePrice;
        public Dictionary<MainStatType, float> MainModifiers = new Dictionary<MainStatType, float>();
        public Dictionary<SecondaryStatType, float> SecondaryModifiers = new Dictionary<SecondaryStatType, float>();
    }

    public class UpgradeConfig
    {
        public string Id;
        public string DisplayName;
        public string IconPath;
        public MainStatType TargetStat;
        public float InitValue;
        public float StepValue; // 每高一级品质增加量
    }

    public class DifficultyConfig
    {
        public int Level; // 1..5
        public string DisplayName;
        public string Description;
        public string IconPath;
        public float EnemyHpMultiplier;
        public float EnemyDamageMultiplier;
        public float SpawnCountMultiplier;
    }

    public class EnemyConfig
    {
        public string Id;
        public string DisplayName;
        public EnemyKind Kind;
        public string SpritePath;
        public float MaxHealth;
        public float AttackPower;
        public float PatrolSpeed;
        public float ChaseSpeed;
        public float DetectRange;
        public float AttackRange;
        public float AttackCooldown;
        public float DashOrBulletSpeed;
        public float VisualScale;
        public int CoinDropMin;
        public int CoinDropMax;
    }

    public class BalanceConfig
    {
        public float NormalEnemyCoinDropChance = 0.50f;
        public float ExpRequirementMultiplier = 1.5f;
        public float NormalEnemyBaseCrateChance = 0.025f;
        public float NormalEnemyCrateLuckPerPoint = 0.0015f;
        public float NormalEnemyMaxCrateChance = 0.14f;
        public float NormalEnemyCrateChanceScale = 0.30f;
    }

    public class WaveConfig
    {
        public int WaveNumber;
        public float DurationSeconds;
        public int MeleeCount;
        public int RangedCount;
        public int BossCount;
        public int TreeCount;
    }

    /// <summary>
    /// 集中存放全部游戏数据（3 角色、3 种 5 级武器、16 道具、16 升级项、5 难度、3 敌人、4 波次）。
    /// </summary>
    public static class GameDatabase
    {
        public static readonly BalanceConfig Balance = new BalanceConfig();
        public static readonly List<RoleConfig> Roles;
        public static readonly List<WeaponConfig> Weapons;
        public static readonly List<ItemConfig> Items;
        public static readonly List<UpgradeConfig> Upgrades;
        public static readonly List<DifficultyConfig> Difficulties;
        public static readonly List<EnemyConfig> Enemies;
        public static readonly List<WaveConfig> Waves;

        static GameDatabase()
        {
            Roles = BuildRoles();
            Weapons = BuildWeapons();
            Items = BuildItems();
            Upgrades = BuildUpgrades();
            Difficulties = BuildDifficulties();
            Enemies = BuildEnemies();
            Waves = BuildWaves();
        }

        public static RoleConfig GetRole(string id) => Roles.Find(r => r.Id == id) ?? Roles[0];
        public static WeaponConfig GetWeapon(string id) => Weapons.Find(w => w.Id == id) ?? Weapons[0];
        public static ItemConfig GetItem(string id) => Items.Find(i => i.Id == id);
        public static DifficultyConfig GetDifficulty(int level) => Difficulties.Find(d => d.Level == level) ?? Difficulties[0];
        public static EnemyConfig GetEnemy(string id) => Enemies.Find(e => e.Id == id) ?? Enemies[0];
        public static WaveConfig GetWave(int waveNum) => Waves.Find(w => w.WaveNumber == waveNum) ?? Waves[Waves.Count - 1];

        private static List<RoleConfig> BuildRoles()
        {
            return new List<RoleConfig>
            {
                new RoleConfig
                {
                    Id = "Almighty",
                    DisplayName = "见习骑士",
                    Description = "攻守均衡的地牢骑士，拥有额外生命、再生与幸运值。",
                    IconPath = "Role/Almighty",
                    SpritePath = "Role/Almighty_role",
                    DefaultUnlocked = true,
                    LockHint = "",
                    InitMain = new Dictionary<MainStatType, float>
                    {
                        { MainStatType.MaxHealth, 7f },
                        { MainStatType.Recovery, 1f },
                        { MainStatType.Luck, 10f }
                    },
                    StartingWeaponChoices = new List<(string, int)>
                    {
                        ("Fist", 1),
                        ("Pistol", 1),
                        ("SubmachineGun", 1)
                    }
                },
                new RoleConfig
                {
                    Id = "generalist",
                    DisplayName = "多面冒险者",
                    Description = "可同时装备更多武器（+3 武器槽），远程与元素属性收益提高 20%。",
                    IconPath = "Role/generalist",
                    SpritePath = "Role/generalist_role",
                    DefaultUnlocked = false,
                    LockHint = "任意难度通关一次解锁",
                    InitMain = new Dictionary<MainStatType, float>
                    {
                        { MainStatType.DamagePercent, 10f }
                    },
                    BonusPercentMain = new Dictionary<MainStatType, float>
                    {
                        { MainStatType.RangedDamage, 20f },
                        { MainStatType.ElementalDamage, 20f }
                    },
                    InitSecondary = new Dictionary<SecondaryStatType, float>
                    {
                        { SecondaryStatType.MaxWeapons, 3f }
                    },
                    StartingWeaponChoices = new List<(string, int)>
                    {
                        ("Fist", 2),
                        ("Pistol", 2)
                    }
                },
                new RoleConfig
                {
                    Id = "knightErrant",
                    DisplayName = "地牢游侠",
                    Description = "远程火力与机动专家，远程伤害收益 +25%、移速收益 +10%，地牢战场更宽阔。",
                    IconPath = "Role/knightErrant",
                    SpritePath = "Role/knightErrant_role",
                    DefaultUnlocked = false,
                    LockHint = "任意难度通关一次解锁",
                    InitMain = new Dictionary<MainStatType, float>
                    {
                        { MainStatType.RangedDamage, 3f },
                        { MainStatType.Dodge, 10f },
                        { MainStatType.MoveSpeed, 5f },
                        { MainStatType.Range, 3f }
                    },
                    BonusPercentMain = new Dictionary<MainStatType, float>
                    {
                        { MainStatType.RangedDamage, 25f },
                        { MainStatType.MoveSpeed, 10f }
                    },
                    InitSecondary = new Dictionary<SecondaryStatType, float>
                    {
                        { SecondaryStatType.MapSize, 50f }
                    },
                    StartingWeaponChoices = new List<(string, int)>
                    {
                        ("Pistol", 2),
                        ("SubmachineGun", 2)
                    }
                }
            };
        }

        private static List<WeaponConfig> BuildWeapons()
        {
            return new List<WeaponConfig>
            {
                new WeaponConfig
                {
                    Id = "Fist",
                    DisplayName = "骑士铁剑",
                    Description = "强力近战突刺，击退效果出众，受近战伤害与最大生命加成。",
                    Category = WeaponCategory.Melee,
                    IconPath = "Prefabs/Weapon/Fist",
                    SpritePath = "Weapon/Melee/Fist",
                    BasePrice = 15,
                    BaseDamage = 8f,
                    DamageStep = 3f,
                    BaseCooldown = 0.85f,
                    CooldownStep = -0.06f,
                    BaseRange = 3.2f,
                    RangeStep = 0.15f,
                    BaseKnockback = 8f,
                    KnockbackStep = 1.2f,
                    BaseCritRate = 10f,
                    CritRateStep = 5f,
                    DamageScaling = new Dictionary<MainStatType, (float, float)>
                    {
                        { MainStatType.MeleeDamage, (1.0f, 0.15f) },
                        { MainStatType.MaxHealth, (0.1f, 0.02f) }
                    }
                },
                new WeaponConfig
                {
                    Id = "Pistol",
                    DisplayName = "手枪",
                    Description = "稳定精准的远程单发武器，单发伤害扎实，受远程伤害加成。",
                    Category = WeaponCategory.Ranged,
                    IconPath = "Prefabs/Weapon/Pistol",
                    SpritePath = "Weapon/Ranged/Pistrol",
                    BasePrice = 18,
                    BaseDamage = 10f,
                    DamageStep = 3f,
                    BaseCooldown = 0.72f,
                    CooldownStep = -0.05f,
                    BaseRange = 6.5f,
                    RangeStep = 0.35f,
                    BaseKnockback = 4.5f,
                    KnockbackStep = 0.8f,
                    BaseCritRate = 10f,
                    CritRateStep = 5f,
                    DamageScaling = new Dictionary<MainStatType, (float, float)>
                    {
                        { MainStatType.RangedDamage, (1.0f, 0.2f) }
                    }
                },
                new WeaponConfig
                {
                    Id = "SubmachineGun",
                    DisplayName = "冲锋枪",
                    Description = "超高射速的连发远程武器，配合远程伤害与暴击可倾泻恐怖弹幕。",
                    Category = WeaponCategory.Ranged,
                    IconPath = "Prefabs/Weapon/Submachine gun",
                    SpritePath = "Prefabs/Weapon/Ranged/SubmachieGun/SubmachineGun",
                    BasePrice = 22,
                    BaseDamage = 3.5f,
                    DamageStep = 1.2f,
                    BaseCooldown = 0.32f,
                    CooldownStep = -0.04f,
                    BaseRange = 6.2f,
                    RangeStep = 0.3f,
                    BaseKnockback = 1.5f,
                    KnockbackStep = 0.25f,
                    BaseCritRate = 5f,
                    CritRateStep = 4f,
                    DamageScaling = new Dictionary<MainStatType, (float, float)>
                    {
                        { MainStatType.RangedDamage, (0.85f, 0.15f) }
                    }
                }
            };
        }

        private static List<ItemConfig> BuildItems()
        {
            ItemConfig Make(string id, string name, int tier, int price,
                Dictionary<MainStatType, float> main = null,
                Dictionary<SecondaryStatType, float> sec = null)
            {
                return new ItemConfig
                {
                    Id = id,
                    DisplayName = name,
                    IconPath = "Item/" + id,
                    Tier = tier,
                    BasePrice = price,
                    MainModifiers = main ?? new Dictionary<MainStatType, float>(),
                    SecondaryModifiers = sec ?? new Dictionary<SecondaryStatType, float>()
                };
            }

            return new List<ItemConfig>
            {
                Make("coffee", "迅捷药剂", 1, 16, new Dictionary<MainStatType, float> { { MainStatType.AttackSpeed, 10 }, { MainStatType.DamagePercent, -2 } }),
                Make("crack", "坚韧符石", 1, 16, new Dictionary<MainStatType, float> { { MainStatType.MaxHealth, 5 }, { MainStatType.Recovery, -1 } }),
                Make("helmet", "生锈铁盔", 1, 18, new Dictionary<MainStatType, float> { { MainStatType.Armor, 2 }, { MainStatType.DamagePercent, -3 } }),
                Make("ToxicSludge", "剧毒魔药", 1, 15, new Dictionary<MainStatType, float> { { MainStatType.Dodge, 2 } }),
                Make("butterfly", "猩红血瓶", 1, 18, new Dictionary<MainStatType, float> { { MainStatType.LifeSteal, 2 }, { MainStatType.Luck, -1 } }),
                Make("flag", "远征战旗", 2, 26, new Dictionary<MainStatType, float> { { MainStatType.Range, 20 }, { MainStatType.AttackSpeed, 10 } }),
                Make("plant", "治愈草药", 2, 24, new Dictionary<MainStatType, float> { { MainStatType.Recovery, 3 }, { MainStatType.LifeSteal, -1 } }),
                Make("telescope", "猎手长弓", 2, 28, new Dictionary<MainStatType, float> { { MainStatType.Range, 20 }, { MainStatType.RangedDamage, 2 } }),
                Make("leech", "嗜血魔花", 3, 34, new Dictionary<MainStatType, float> { { MainStatType.Recovery, 1 }, { MainStatType.LifeSteal, 1 }, { MainStatType.Harvest, -2 } }),
                Make("vest", "游侠皮甲", 3, 32, new Dictionary<MainStatType, float> { { MainStatType.Armor, 1 }, { MainStatType.Dodge, 2 } }),
                Make("muscle", "狂战护手", 4, 46, new Dictionary<MainStatType, float> { { MainStatType.MaxHealth, 5 }, { MainStatType.MeleeDamage, 3 }, { MainStatType.Range, -15 } }),
                Make("map", "地牢古图", 4, 42, null, new Dictionary<SecondaryStatType, float> { { SecondaryStatType.MapSize, 20 } }),
                Make("KnightHelmet", "骑士板甲", 5, 60, new Dictionary<MainStatType, float> { { MainStatType.MaxHealth, 5 }, { MainStatType.Armor, 1 }, { MainStatType.MoveSpeed, 5 } }),
                Make("missile", "烈焰法球", 5, 62, new Dictionary<MainStatType, float> { { MainStatType.DamagePercent, 10 }, { MainStatType.AttackSpeed, -4 } }),
                Make("RoundHat", "黄金王冠", 5, 58, new Dictionary<MainStatType, float> { { MainStatType.Luck, 15 }, { MainStatType.Harvest, 18 } }),
                Make("magazine", "武器魔典", 5, 68, null, new Dictionary<SecondaryStatType, float> { { SecondaryStatType.MaxWeapons, 3 } })
            };
        }

        private static List<UpgradeConfig> BuildUpgrades()
        {
            UpgradeConfig Make(string id, string name, MainStatType stat, float init, float step) => new UpgradeConfig
            {
                Id = id,
                DisplayName = name,
                IconPath = "UI/UpReward/" + id,
                TargetStat = stat,
                InitValue = init,
                StepValue = step
            };

            return new List<UpgradeConfig>
            {
                Make("arm", "强壮臂膀", MainStatType.DamagePercent, 3, 2),
                Make("back", "敏捷脊背", MainStatType.Dodge, 3, 2),
                Make("brain", "元素头脑", MainStatType.ElementalDamage, 3, 1),
                Make("chest", "厚实胸膛", MainStatType.Armor, 1, 1),
                Make("eye", "鹰眼视野", MainStatType.Range, 2, 2),
                Make("finger", "幸运指尖", MainStatType.Luck, 3, 2),
                Make("forearm", "稳定前臂", MainStatType.RangedDamage, 1, 1),
                Make("head", "工程智慧", MainStatType.Engineering, 3, 1),
                Make("heart", "活力心脏", MainStatType.MaxHealth, 3, 2),
                Make("leg", "致命飞腿", MainStatType.CritChance, 3, 2),
                Make("lungs", "充沛肺活", MainStatType.Recovery, 1, 1),
                Make("nose", "嗅宝灵鼻", MainStatType.Harvest, 4, 2),
                Make("palm", "疾风手掌", MainStatType.AttackSpeed, 4, 3),
                Make("reaction", "闪电反应", MainStatType.MoveSpeed, 3, 2),
                Make("tooth", "吸血獠牙", MainStatType.LifeSteal, 2, 1),
                Make("triceps", "重击肱肌", MainStatType.MeleeDamage, 2, 1)
            };
        }

        private static List<DifficultyConfig> BuildDifficulties()
        {
            return new List<DifficultyConfig>
            {
                new DifficultyConfig { Level = 1, DisplayName = "难度 1 · 新手热身", Description = "标准敌人血量与数量，适合熟悉操作与构筑。", IconPath = "UI/DGPanel/One", EnemyHpMultiplier = 1.0f, EnemyDamageMultiplier = 1.0f, SpawnCountMultiplier = 1.0f },
                new DifficultyConfig { Level = 2, DisplayName = "难度 2 · 稳步进阶", Description = "敌人生命 +25%，伤害 +15%，刷怪量小幅提升。", IconPath = "UI/DGPanel/Two", EnemyHpMultiplier = 1.25f, EnemyDamageMultiplier = 1.15f, SpawnCountMultiplier = 1.15f },
                new DifficultyConfig { Level = 3, DisplayName = "难度 3 · 危机四伏", Description = "敌人生命 +55%，伤害 +30%，潮水般的攻势。", IconPath = "UI/DGPanel/Three", EnemyHpMultiplier = 1.55f, EnemyDamageMultiplier = 1.30f, SpawnCountMultiplier = 1.30f },
                new DifficultyConfig { Level = 4, DisplayName = "难度 4 · 绝境求生", Description = "敌人生命 +90%，伤害 +50%，需要合理合成高阶武器。", IconPath = "UI/DGPanel/Four", EnemyHpMultiplier = 1.90f, EnemyDamageMultiplier = 1.50f, SpawnCountMultiplier = 1.45f },
                new DifficultyConfig { Level = 5, DisplayName = "难度 5 · 深渊炼狱", Description = "敌人生命 +130%，伤害 +75%，极限生存挑战！", IconPath = "UI/DGPanel/Five", EnemyHpMultiplier = 2.30f, EnemyDamageMultiplier = 1.75f, SpawnCountMultiplier = 1.60f }
            };
        }

        private static List<EnemyConfig> BuildEnemies()
        {
            return new List<EnemyConfig>
            {
                new EnemyConfig
                {
                    Id = "xiami",
                    DisplayName = "地牢哥布林",
                    Kind = EnemyKind.Melee,
                    SpritePath = "Enemy/Melee/Enemy_Melee_xiami",
                    MaxHealth = 15f,
                    AttackPower = 3f,
                    PatrolSpeed = 2.6f,
                    ChaseSpeed = 3.8f,
                    DetectRange = 16f,
                    AttackRange = 1.25f,
                    AttackCooldown = 1.0f,
                    DashOrBulletSpeed = 6.5f,
                    VisualScale = 0.85f,
                    CoinDropMin = 1,
                    CoinDropMax = 2
                },
                new EnemyConfig
                {
                    Id = "dapan",
                    DisplayName = "骷髅法师",
                    Kind = EnemyKind.Ranged,
                    SpritePath = "Enemy/Ranged/Enemy_Ranged_dapan 1",
                    MaxHealth = 12f,
                    AttackPower = 2f,
                    PatrolSpeed = 2.4f,
                    ChaseSpeed = 3.2f,
                    DetectRange = 22f,
                    AttackRange = 8.5f,
                    AttackCooldown = 1.6f,
                    DashOrBulletSpeed = 8.0f,
                    VisualScale = 0.9f,
                    CoinDropMin = 2,
                    CoinDropMax = 3
                },
                new EnemyConfig
                {
                    Id = "MouseDog",
                    DisplayName = "深渊恶魔 Boss",
                    Kind = EnemyKind.Boss,
                    SpritePath = "Enemy/Boss/MouseDog",
                    MaxHealth = 900f,
                    AttackPower = 4.5f,
                    PatrolSpeed = 3.6f,
                    ChaseSpeed = 4.6f,
                    DetectRange = 40f,
                    AttackRange = 7.5f,
                    AttackCooldown = 2.2f,
                    DashOrBulletSpeed = 10.5f,
                    VisualScale = 2.1f,
                    CoinDropMin = 25,
                    CoinDropMax = 35
                }
            };
        }

        private static List<WaveConfig> BuildWaves()
        {
            // 四波基础普通怪物总数分别为 32、72、130、175（介于前两版之间），保持偏近战占比并保留难度倍率
            return new List<WaveConfig>
            {
                new WaveConfig { WaveNumber = 1, DurationSeconds = 40f, MeleeCount = 24, RangedCount = 8, BossCount = 0, TreeCount = 4 },
                new WaveConfig { WaveNumber = 2, DurationSeconds = 55f, MeleeCount = 54, RangedCount = 18, BossCount = 0, TreeCount = 5 },
                new WaveConfig { WaveNumber = 3, DurationSeconds = 75f, MeleeCount = 96, RangedCount = 34, BossCount = 0, TreeCount = 6 },
                new WaveConfig { WaveNumber = 4, DurationSeconds = 90f, MeleeCount = 130, RangedCount = 45, BossCount = 1, TreeCount = 6 }
            };
        }
    }
}
