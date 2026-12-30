using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Core
{
    public interface INightLightEmitter
    {
        bool IsEmittingNightLight { get; }
        Vector3 WorldPosition { get; }
        float LightHeatRadius { get; }
    }

    /// <summary>
    /// Sổ đăng ký nguồn sáng ban đêm ở tầng Core (0 GC khi đọc):
    /// Giúp NightFogController (Systems/Time) thu thập vị trí Player và Lửa trại/Đuốc đang cháy
    /// mà không cần tham chiếu ngược lên tầng Gameplay.
    /// </summary>
    public static class NightLightRegistry
    {
        private static readonly HashSet<INightLightEmitter> Emitters = new HashSet<INightLightEmitter>();

        public static Transform PlayerTransform { get; private set; }
        public static IReadOnlyCollection<INightLightEmitter> ActiveEmitters => Emitters;

        public static void RegisterPlayer(Transform playerTransform)
        {
            PlayerTransform = playerTransform;
        }

        public static void UnregisterPlayer(Transform playerTransform)
        {
            if (PlayerTransform == playerTransform)
                PlayerTransform = null;
        }

        public static void RegisterEmitter(INightLightEmitter emitter)
        {
            if (emitter != null)
                Emitters.Add(emitter);
        }

        public static void UnregisterEmitter(INightLightEmitter emitter)
        {
            if (emitter != null)
                Emitters.Remove(emitter);
        }

        public static void Clear()
        {
            PlayerTransform = null;
            Emitters.Clear();
        }
    }
}

