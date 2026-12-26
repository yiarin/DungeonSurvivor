namespace DungeonSurvivor
{
    public enum GameFlowState
    {
        MainMenu,
        RoleSelect,
        WeaponSelect,
        DifficultySelect,
        WaveCombat,
        LevelUpReward,
        CrateReward,
        Shop,
        GameOver
    }

    public enum WeaponCategory
    {
        Melee,
        Ranged
    }

    public enum EnemyKind
    {
        Melee,
        Ranged,
        Boss
    }

    public enum MainStatType
    {
        MaxHealth,
        Recovery,
        LifeSteal,
        DamagePercent,
        MeleeDamage,
        RangedDamage,
        ElementalDamage,
        AttackSpeed,
        CritChance,
        Engineering,
        Range,
        Armor,
        Dodge,
        MoveSpeed,
        Luck,
        Harvest
    }

    public enum SecondaryStatType
    {
        MaxWeapons,
        MapSize
    }
}
