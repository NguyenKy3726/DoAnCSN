using System;

namespace SurvivalGame.Core
{
    public enum BgmType
    {
        None,
        MainMenu,
        Day,
        Night
    }

    public enum SfxType
    {
        CannonExplosion,
        ElectricSpark,
        ResourceHit,
        ResourceDepleted,
        ZombieHit,
        ZombieDeath,
        MeleeSwing,
        BuildPlace,
        BuildingUpgrade,
        CraftSuccess,
        PlayerHurt,
        PlayerDeath,
        UiClick
    }

    /// <summary>
    /// Kênh sự kiện Observer tách biệt hoàn toàn lớp Gameplay/UI khỏi AudioManager.
    /// </summary>
    public static class AudioEvents
    {
        public static event Action<SfxType, float> OnSfxRequested;   // type, volumeScale
        public static event Action<BgmType> OnBgmRequested;

        public static void RaiseSfx(SfxType type, float volumeScale = 1f)
        {
            OnSfxRequested?.Invoke(type, volumeScale);
        }

        public static void RaiseBgm(BgmType type)
        {
            OnBgmRequested?.Invoke(type);
        }

        public static void ClearAll()
        {
            OnSfxRequested = null;
            OnBgmRequested = null;
        }
    }
}