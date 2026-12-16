using System;
using UnityEngine;

namespace SurvivalGame.Core
{
    public enum VfxType
    {
        CannonExplosion,
        ElectricSpark,
        ResourceHit,
        ResourceDepleted,
        ZombieHit,
        ZombieDeath
    }

    /// <summary>
    /// Kênh sự kiện Observer tách biệt hoàn toàn lớp Gameplay khỏi VfxManager và ParticleSystem.
    /// </summary>
    public static class VfxEvents
    {
        public static event Action<VfxType, Vector3, float> OnVfxRequested; // type, worldPos, scaleMultiplier

        public static void Raise(VfxType type, Vector3 worldPosition, float scaleMultiplier = 1f)
        {
            OnVfxRequested?.Invoke(type, worldPosition, scaleMultiplier);
        }

        public static void ClearAll()
        {
            OnVfxRequested = null;
        }
    }
}