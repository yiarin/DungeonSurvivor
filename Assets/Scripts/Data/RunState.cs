using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    public class WeaponInstance
    {
        public string WeaponId;
        public int Level; // 1..5
        public WeaponConfig Config => GameDatabase.GetWeapon(WeaponId);
    }

    public class ShopOffer
    {
        public bool IsWeapon;
        public string ConfigId;
        public int Level; // 武器等级或道具品质
        public int Price;
        public bool IsLocked;
        public bool IsPurchased;
    }

    public class UpgradeOffer
    {
        public UpgradeConfig Config;
        public int Tier; // 1..4
        public float Value;
    }

    /// <summary>
    /// 完整管理当前单局进度、属性汇总、武器槽位、背包道具、升级队列、宝箱队列、商店商品与统计。
    /// </summary>
    public class RunState
    {
        public RoleConfig SelectedRole { get; private set; } = GameDatabase.Roles[0];
        public string SelectedStartWeaponId { get; private set; } = "Fist";
        public int SelectedStartWeaponLevel { get; private set; } = 1;
        public DifficultyConfig SelectedDifficulty { get; private set; } = GameDatabase.Difficulties[0];

        public int CurrentWave { get; set; } = 1;
        public int Coins { get; private set; }
        public int StoredCoins { get; private set; } // 上一波未拾取的储蓄袋金币
        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }
        public int ExpToNext => Mathf.Max(1, Mathf.RoundToInt((12 + (Level - 1) * 8) * GameDatabase.Balance.ExpRequirementMultiplier));

        public int PendingLevelUps { get; set; }
        public Queue<int> PendingCrates { get; } = new Queue<int>(); // 1=绿箱, 2=红箱

        public List<WeaponInstance> EquippedWeapons { get; } = new List<WeaponInstance>();
        public List<string> OwnedItemIds { get; } = new List<string>();
        public Dictionary<MainStatType, float> UpgradeStatBonuses { get; } = new Dictionary<MainStatType, float>();

        public StatBlock ComputedStats { get; private set; } = StatBlock.CreateBaseDefaults();

        // 商店状态
        public ShopOffer[] ShopOffers { get; } = new ShopOffer[4];
        public int ShopRefreshCount { get; private set; }
        public int UpgradeRefreshCount { get; private set; }
        public UpgradeOffer[] CurrentUpgradeOffers { get; } = new UpgradeOffer[4];

        // 统计
        public int KillsThisRun { get; set; }
        public float TotalDamageDealt { get; set; }
        public bool LastRunVictory { get; set; }
        public List<string> NewlyUnlockedRoles { get; set; } = new List<string>();

        public int MaxWeaponSlots => Mathf.Clamp(Mathf.RoundToInt(ComputedStats.Get(SecondaryStatType.MaxWeapons)), 1, 12);

        public void SelectRole(string roleId)
        {
            SelectedRole = GameDatabase.GetRole(roleId);
            if (SelectedRole.StartingWeaponChoices.Count > 0)
            {
                SelectedStartWeaponId = SelectedRole.StartingWeaponChoices[0].weaponId;
                SelectedStartWeaponLevel = SelectedRole.StartingWeaponChoices[0].level;
            }
        }

        public void SelectStartWeapon(string weaponId, int level)
        {
            SelectedStartWeaponId = weaponId;
            SelectedStartWeaponLevel = Mathf.Clamp(level, 1, 5);
        }

        public void SelectDifficulty(int level)
        {
            SelectedDifficulty = GameDatabase.GetDifficulty(level);
        }

        public void BeginNewRun()
        {
            CurrentWave = 1;
            Coins = 0;
            StoredCoins = 0;
            Level = 1;
            Exp = 0;
            PendingLevelUps = 0;
            PendingCrates.Clear();
            EquippedWeapons.Clear();
            OwnedItemIds.Clear();
            UpgradeStatBonuses.Clear();
            KillsThisRun = 0;
            TotalDamageDealt = 0f;
            LastRunVictory = false;
            NewlyUnlockedRoles.Clear();
            ShopRefreshCount = 0;
            UpgradeRefreshCount = 0;
            for (int i = 0; i < ShopOffers.Length; i++) ShopOffers[i] = null;

            EquippedWeapons.Add(new WeaponInstance
            {
                WeaponId = SelectedStartWeaponId,
                Level = SelectedStartWeaponLevel
            });

            RecalculateStats();
            GameEvents.RaiseInventoryChanged();
            GameEvents.RaiseCurrencyChanged();
            GameEvents.RaisePlayerExpChanged(Level, Exp, ExpToNext);
        }

        public void RecalculateStats()
        {
            var stats = StatBlock.CreateBaseDefaults();

            // 1. 角色初始属性
            foreach (var kv in SelectedRole.InitMain) stats.Add(kv.Key, kv.Value);
            foreach (var kv in SelectedRole.InitSecondary) stats.Add(kv.Key, kv.Value);

            // 2. 道具属性
            foreach (var itemId in OwnedItemIds)
            {
                var item = GameDatabase.GetItem(itemId);
                if (item == null) continue;
                foreach (var kv in item.MainModifiers) stats.Add(kv.Key, kv.Value);
                foreach (var kv in item.SecondaryModifiers) stats.Add(kv.Key, kv.Value);
            }

            // 3. 升级奖励属性
            foreach (var kv in UpgradeStatBonuses) stats.Add(kv.Key, kv.Value);

            // 4. 角色百分比收益加成（如多面手远程/元素 +20%，游侠远程 +25%/移速 +10%）
            foreach (var kv in SelectedRole.BonusPercentMain)
            {
                float cur = stats.Get(kv.Key);
                if (cur > 0f)
                    stats.Set(kv.Key, cur * (1f + kv.Value / 100f));
            }

            // 安全下限
            stats.Set(MainStatType.MaxHealth, Mathf.Max(5f, stats.Get(MainStatType.MaxHealth)));
            stats.Set(MainStatType.Dodge, Mathf.Clamp(stats.Get(MainStatType.Dodge), 0f, 60f));
            stats.Set(MainStatType.MoveSpeed, Mathf.Clamp(stats.Get(MainStatType.MoveSpeed), -40f, 120f));
            stats.Set(MainStatType.AttackSpeed, Mathf.Clamp(stats.Get(MainStatType.AttackSpeed), -50f, 200f));
            stats.Set(SecondaryStatType.MaxWeapons, Mathf.Clamp(stats.Get(SecondaryStatType.MaxWeapons), 1f, 12f));
            stats.Set(SecondaryStatType.MapSize, Mathf.Clamp(stats.Get(SecondaryStatType.MapSize), 80f, 200f));

            ComputedStats = stats;
            GameEvents.RaiseStatsChanged();
        }

        public void AddCoinAndExp(int baseAmount)
        {
            int bonusFromStorage = 0;
            if (StoredCoins > 0)
            {
                bonusFromStorage = Mathf.Min(StoredCoins, baseAmount);
                StoredCoins -= bonusFromStorage;
            }

            int totalCoins = baseAmount + bonusFromStorage;
            Coins += totalCoins;
            Exp += baseAmount;

            while (Exp >= ExpToNext)
            {
                Exp -= ExpToNext;
                Level++;
                PendingLevelUps++;
                AudioManager.Instance?.PlaySfx("UpLevel");
            }

            GameEvents.RaiseCurrencyChanged();
            GameEvents.RaisePlayerExpChanged(Level, Exp, ExpToNext);
        }

        public void AddStoredCoins(int amount)
        {
            if (amount <= 0) return;
            StoredCoins += amount;
            GameEvents.RaiseCurrencyChanged();
        }

        public void ApplyHarvestAtWaveEnd()
        {
            int harvest = Mathf.RoundToInt(ComputedStats.Get(MainStatType.Harvest));
            if (harvest > 0)
            {
                Coins += harvest;
                Exp += harvest;
                while (Exp >= ExpToNext)
                {
                    Exp -= ExpToNext;
                    Level++;
                    PendingLevelUps++;
                }
                GameEvents.RaiseCurrencyChanged();
                GameEvents.RaisePlayerExpChanged(Level, Exp, ExpToNext);
            }
        }

        public bool SpendCoins(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            GameEvents.RaiseCurrencyChanged();
            return true;
        }

        public void AddCoinsOnly(int amount)
        {
            Coins += amount;
            GameEvents.RaiseCurrencyChanged();
        }

        public void AddItem(string itemId)
        {
            OwnedItemIds.Add(itemId);
            RecalculateStats();
            GameEvents.RaiseInventoryChanged();
        }

        public void ApplyUpgrade(UpgradeOffer offer)
        {
            if (offer == null) return;
            if (!UpgradeStatBonuses.ContainsKey(offer.Config.TargetStat))
                UpgradeStatBonuses[offer.Config.TargetStat] = 0f;
            UpgradeStatBonuses[offer.Config.TargetStat] += offer.Value;
            RecalculateStats();
        }

        /// <summary>
        /// 尝试装备武器：有空槽直接放入；若满槽且存在同名同级（未满5级）武器则自动合并升级。
        /// </summary>
        public bool TryAddWeapon(string weaponId, int level)
        {
            if (EquippedWeapons.Count < MaxWeaponSlots)
            {
                EquippedWeapons.Add(new WeaponInstance { WeaponId = weaponId, Level = level });
                GameEvents.RaiseInventoryChanged();
                return true;
            }

            if (level < 5)
            {
                var same = EquippedWeapons.Find(w => w.WeaponId == weaponId && w.Level == level);
                if (same != null)
                {
                    same.Level++;
                    GameEvents.RaiseInventoryChanged();
                    return true;
                }
            }

            return false;
        }

        public bool CanCombineWeaponAt(int index)
        {
            if (index < 0 || index >= EquippedWeapons.Count) return false;
            var target = EquippedWeapons[index];
            if (target.Level >= 5) return false;
            for (int i = 0; i < EquippedWeapons.Count; i++)
            {
                if (i != index && EquippedWeapons[i].WeaponId == target.WeaponId && EquippedWeapons[i].Level == target.Level)
                    return true;
            }
            return false;
        }

        public bool CombineWeaponAt(int index)
        {
            if (!CanCombineWeaponAt(index)) return false;
            var target = EquippedWeapons[index];
            for (int i = 0; i < EquippedWeapons.Count; i++)
            {
                if (i != index && EquippedWeapons[i].WeaponId == target.WeaponId && EquippedWeapons[i].Level == target.Level)
                {
                    target.Level++;
                    EquippedWeapons.RemoveAt(i);
                    GameEvents.RaiseInventoryChanged();
                    return true;
                }
            }
            return false;
        }

        public int GetWeaponSellPrice(WeaponInstance weapon)
        {
            if (weapon == null) return 0;
            return Mathf.Max(5, Mathf.RoundToInt(GetWeaponShopPrice(weapon.Config, weapon.Level) * 0.55f));
        }

        public bool SellWeaponAt(int index)
        {
            if (index < 0 || index >= EquippedWeapons.Count) return false;
            if (EquippedWeapons.Count <= 1) return false; // 至少保留 1 把武器
            int refund = GetWeaponSellPrice(EquippedWeapons[index]);
            EquippedWeapons.RemoveAt(index);
            AddCoinsOnly(refund);
            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public int GetWeaponShopPrice(WeaponConfig cfg, int level)
        {
            float waveFactor = 1f + (CurrentWave - 1) * 0.12f;
            float tierFactor = Mathf.Pow(1.75f, level - 1);
            return Mathf.RoundToInt(cfg.BasePrice * tierFactor * waveFactor);
        }

        public int GetItemShopPrice(ItemConfig cfg)
        {
            float waveFactor = 1f + (CurrentWave - 1) * 0.12f;
            return Mathf.RoundToInt(cfg.BasePrice * waveFactor);
        }

        public int GetShopRefreshCost() => 4 + CurrentWave * 2 + ShopRefreshCount * 3;
        public int GetUpgradeRefreshCost() => 3 + CurrentWave + UpgradeRefreshCount * 2;

        public void PrepareShopForNewWave()
        {
            ShopRefreshCount = 0;
            RollShopOffers(respectLocks: true);
        }

        public bool HasRefreshableShopOffer()
        {
            for (int i = 0; i < ShopOffers.Length; i++)
            {
                var offer = ShopOffers[i];
                if (offer == null || offer.IsPurchased || !offer.IsLocked)
                    return true;
            }
            return false;
        }

        public bool TryRefreshShop()
        {
            if (!HasRefreshableShopOffer()) return false;
            int cost = GetShopRefreshCost();
            if (!SpendCoins(cost)) return false;
            ShopRefreshCount++;
            RollShopOffers(respectLocks: true);
            return true;
        }

        public void RollShopOffers(bool respectLocks)
        {
            float luck = ComputedStats.Get(MainStatType.Luck);
            for (int i = 0; i < ShopOffers.Length; i++)
            {
                if (respectLocks && ShopOffers[i] != null && ShopOffers[i].IsLocked && !ShopOffers[i].IsPurchased)
                    continue;

                bool makeWeapon = i < 2 ? Random.value < 0.65f : Random.value < 0.35f;
                if (makeWeapon)
                {
                    var w = GameDatabase.Weapons[Random.Range(0, GameDatabase.Weapons.Count)];
                    int lvl = RollTier(luck, 5);
                    ShopOffers[i] = new ShopOffer
                    {
                        IsWeapon = true,
                        ConfigId = w.Id,
                        Level = lvl,
                        Price = GetWeaponShopPrice(w, lvl)
                    };
                }
                else
                {
                    var item = RollItemByLuck(luck);
                    ShopOffers[i] = new ShopOffer
                    {
                        IsWeapon = false,
                        ConfigId = item.Id,
                        Level = item.Tier,
                        Price = GetItemShopPrice(item)
                    };
                }
            }
        }

        public void PrepareUpgradeOffers(bool resetRefresh = true)
        {
            if (resetRefresh) UpgradeRefreshCount = 0;
            float luck = ComputedStats.Get(MainStatType.Luck);
            var pool = new List<UpgradeConfig>(GameDatabase.Upgrades);
            for (int i = 0; i < CurrentUpgradeOffers.Length; i++)
            {
                int idx = Random.Range(0, pool.Count);
                var cfg = pool[idx];
                pool.RemoveAt(idx);
                int tier = RollTier(luck, 4);
                CurrentUpgradeOffers[i] = new UpgradeOffer
                {
                    Config = cfg,
                    Tier = tier,
                    Value = cfg.InitValue + (tier - 1) * cfg.StepValue
                };
            }
        }

        public bool TryRefreshUpgrades()
        {
            int cost = GetUpgradeRefreshCost();
            if (!SpendCoins(cost)) return false;
            UpgradeRefreshCount++;
            PrepareUpgradeOffers(resetRefresh: false);
            return true;
        }

        public ItemConfig RollCrateItem(int crateType)
        {
            float luck = ComputedStats.Get(MainStatType.Luck) + (crateType >= 2 ? 35f : 10f);
            return RollItemByLuck(luck);
        }

        private ItemConfig RollItemByLuck(float luck)
        {
            int desiredTier = RollTier(luck, 5);
            var candidates = GameDatabase.Items.FindAll(it => it.Tier <= desiredTier);
            if (candidates.Count == 0) candidates = GameDatabase.Items;
            // 优先倾向高一档品质
            var exact = candidates.FindAll(it => it.Tier == desiredTier);
            if (exact.Count > 0 && Random.value < 0.65f)
                return exact[Random.Range(0, exact.Count)];
            return candidates[Random.Range(0, candidates.Count)];
        }

        private int RollTier(float luck, int maxTier)
        {
            float bonus = Mathf.Clamp(luck * 0.006f + (CurrentWave - 1) * 0.08f, 0f, 0.65f);
            float r = Random.value;
            int tier = 1;
            if (maxTier >= 5 && r < 0.04f + bonus * 0.14f) tier = 5;
            else if (maxTier >= 4 && r < 0.12f + bonus * 0.28f) tier = 4;
            else if (maxTier >= 3 && r < 0.30f + bonus * 0.45f) tier = 3;
            else if (maxTier >= 2 && r < 0.58f + bonus * 0.50f) tier = 2;
            return Mathf.Clamp(tier, 1, maxTier);
        }

        /// <summary>
        /// 计算某把武器在当前角色属性下的实际伤害、冷却、射程、暴击率。
        /// ElementalDamage 为所有武器提供元素附魔伤害（+0.5/点），
        /// Engineering 提供机械调校效能（+0.35 伤害、+1.5% 攻速、+0.2 击退/点）。
        /// </summary>
        public void ComputeWeaponFinalStats(WeaponInstance inst, out float damage, out float cooldown, out float range, out float knockback, out float critRate)
        {
            var cfg = inst.Config;
            int step = Mathf.Max(0, inst.Level - 1);

            float rawDmg = cfg.BaseDamage + cfg.DamageStep * step;
            foreach (var kv in cfg.DamageScaling)
            {
                float ratio = kv.Value.init + kv.Value.step * step;
                rawDmg += ComputedStats.Get(kv.Key) * ratio;
            }

            float elemental = Mathf.Max(0f, ComputedStats.Get(MainStatType.ElementalDamage));
            float engineering = Mathf.Max(0f, ComputedStats.Get(MainStatType.Engineering));
            rawDmg += elemental * 0.5f + engineering * 0.35f;

            float dmgPercent = 1f + ComputedStats.Get(MainStatType.DamagePercent) / 100f;
            damage = Mathf.Max(1f, rawDmg * dmgPercent);

            float atkSpdMult = 1f + (ComputedStats.Get(MainStatType.AttackSpeed) + engineering * 1.5f) / 100f;
            cooldown = Mathf.Max(0.08f, (cfg.BaseCooldown + cfg.CooldownStep * step) / Mathf.Max(0.3f, atkSpdMult));

            float extraRange = ComputedStats.Get(MainStatType.Range) * 0.05f;
            range = Mathf.Max(1.6f, cfg.BaseRange + cfg.RangeStep * step + extraRange);

            knockback = Mathf.Max(0f, cfg.BaseKnockback + cfg.KnockbackStep * step + engineering * 0.2f);
            critRate = Mathf.Clamp(cfg.BaseCritRate + cfg.CritRateStep * step + ComputedStats.Get(MainStatType.CritChance) + ComputedStats.Get(MainStatType.Luck) * 0.2f, 0f, 95f);
        }
    }
}
