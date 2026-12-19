namespace SurvivalGame.Core
{
    public enum ToolType
    {
        Unarmed,
        Axe,
        Pickaxe,
        Drill,
        Sword,
        Wrench,
        Hammer
    }

    public enum ResourceType
    {
        Wood,
        Stone,
        Sand,
        Iron,
        Silver,
        Gold,
        Diamond,
        MagicStone,
        Water,
        Plant,
        Coal
    }

    public enum TimePhase
    {
        Dawn,   // 05:00
        Day,    // 07:00
        Dusk,   // 17:30 - 18:00
        Night   // 20:00
    }

    public enum WeatherState
    {
        Clear,
        Rain
    }

    public enum Faction
    {
        Player,  // Nhân vật, Thú cưng và Công trình đồng minh
        Neutral, // Động vật hoang dã chưa bị chọc giận
        Enemy    // Zombie ban đêm
    }
}