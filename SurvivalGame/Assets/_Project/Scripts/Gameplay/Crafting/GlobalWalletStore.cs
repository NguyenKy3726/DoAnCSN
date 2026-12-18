using System;
using UnityEngine;

namespace SurvivalGame.Gameplay.Crafting
{
    /// <summary>
    /// Lưu trữ Ví Điểm Sinh Tồn (SP) dùng chung toàn game (D-11):
    /// Đồng bộ trực tiếp giữa Sảnh chờ (mua Pet 1.000 SP) và Trong trận (chế tạo T3, diệt Zombie, Game Over).
    /// Sẵn sàng để Bước 12.2 (JSON Save) đọc/ghi qua SetSP().
    /// </summary>
    public static class GlobalWalletStore
    {
        private const string PrefWalletSpKey = "SG_Global_Wallet_SP";

        private static int _cachedSP;
        private static bool _loaded;

        public static event Action<int> OnGlobalSPChanged;

        public static int CurrentSP
        {
            get
            {
                EnsureLoaded();
                return _cachedSP;
            }
        }

        public static bool HasEnough(int amount) => amount <= 0 || CurrentSP >= amount;

        public static void AddSP(int amount)
        {
            if (amount <= 0) return;
            SetSP(CurrentSP + amount);
        }

        public static bool TrySpendSP(int amount)
        {
            if (amount <= 0) return true;
            if (CurrentSP < amount) return false;

            SetSP(CurrentSP - amount);
            return true;
        }

        public static void SetSP(int newValue)
        {
            EnsureLoaded();
            int clamped = Mathf.Max(0, newValue);
            if (_cachedSP == clamped) return;

            _cachedSP = clamped;
            PlayerPrefs.SetInt(PrefWalletSpKey, _cachedSP);
            PlayerPrefs.Save();
            OnGlobalSPChanged?.Invoke(_cachedSP);
        }

        public static void ClearListeners()
        {
            OnGlobalSPChanged = null;
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _cachedSP = Mathf.Max(0, PlayerPrefs.GetInt(PrefWalletSpKey, 0));
        }
    }
}
