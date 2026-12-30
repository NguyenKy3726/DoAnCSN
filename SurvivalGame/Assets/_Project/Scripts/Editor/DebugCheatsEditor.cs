#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;
using SurvivalGame.UI;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Gom toàn bộ các lệnh hỗ trợ Kiểm thử (Debug Cheats) từ 16 file Runtime về duy nhất 1 menu trong Editor.
    /// Giúp code chạy game (Runtime) hoàn toàn sạch bóng [ContextMenu] test.
    /// </summary>
    public static class DebugCheatsEditor
    {
        // ==================== 1. VÍ ĐIỂM SP & BỘ SƯU TẬP SẢNH CHỜ ====================

        [MenuItem("SurvivalGame/Debug/Wallet: +1,000 SP", false, 100)]
        public static void Add1000SP() => ModifyGlobalSP(1000);

        [MenuItem("SurvivalGame/Debug/Wallet: +5,000 SP (Test Gacha)", false, 101)]
        public static void Add5000SP() => ModifyGlobalSP(5000);

        [MenuItem("SurvivalGame/Debug/Wallet: Reset SP & Khóa lại Nhân vật/Pet", false, 102)]
        public static void ResetSpAndCollection()
        {
            GlobalWalletStore.SetSP(0);
            PetLoadoutSession.RestoreFromSave(null, string.Empty);
            CharacterLoadoutSession.RestoreFromSave(null, CharacterLoadoutSession.DefaultCharacterId);

            MainMenuPresenter menuPres = Object.FindFirstObjectByType<MainMenuPresenter>();
            if (menuPres != null)
            {
                menuPres.SaveLobbyMetaToJson();
                menuPres.RefreshAllViewsFromExternal();
            }
            Debug.Log("[DebugCheats] Đã reset Ví SP về 0 & khóa lại bộ sưu tập Nhân vật/Thú cưng mặc định.");
        }

        private static void ModifyGlobalSP(int amount)
        {
            GlobalWalletStore.AddSP(amount);
            MainMenuPresenter menuPres = Object.FindFirstObjectByType<MainMenuPresenter>();
            if (menuPres != null)
            {
                menuPres.SaveLobbyMetaToJson();
                menuPres.RefreshAllViewsFromExternal();
            }
            Debug.Log($"[DebugCheats] Đã cộng +{amount:N0} SP -> Tổng số dư hiện tại: {GlobalWalletStore.CurrentSP:N0} SP");
        }

        // ==================== 2. CHỈ SỐ SINH TỒN & CẤP ĐỒ TEST TRONG TRẬN ====================

        [MenuItem("SurvivalGame/Debug/Player: Hồi đầy 100% Máu & 5 Chỉ số Sinh tồn", false, 120)]
        public static void FillAllPlayerStats()
        {
            if (!RequirePlayMode()) return;
            PlayerSurvivalController survival = Object.FindFirstObjectByType<PlayerSurvivalController>();
            if (survival == null || survival.Model == null) return;

            survival.RestoreSurvivalStats(survival.MaxHP, survival.Model.MaxStat, survival.Model.MaxStat, survival.Model.MaxStat, 0f);
            Debug.Log("[DebugCheats] Đã hồi đầy 100% HP, Đói, Khát, Nhiệt độ & làm sạch Vệ sinh!");
        }

        [MenuItem("SurvivalGame/Debug/Player: Hạ Nhiệt độ xuống 20/150 (Test Lạnh đêm)", false, 121)]
        public static void SetLowTemperature()
        {
            if (!RequirePlayMode()) return;
            PlayerSurvivalController survival = Object.FindFirstObjectByType<PlayerSurvivalController>();
            if (survival == null || survival.Model == null) return;

            survival.Model.ModifyTemperature(20f - survival.Model.CurrentTemperature);
            Debug.Log("[DebugCheats] Đã hạ Nhiệt độ người chơi xuống 20/150.");
        }

        [MenuItem("SurvivalGame/Debug/Items: Cấp gói Nguyên liệu & Công cụ Test (Gỗ/Đá/Sắt/Vàng)", false, 122)]
        public static void GiveStarterResourceAndToolPack()
        {
            if (!RequirePlayMode()) return;
            PlayerInventoryController invCtrl = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (invCtrl == null || invCtrl.Model == null) return;

            List<ItemDataSO> allItems = EditorAssetHelper.FindAllAssets<ItemDataSO>();
            string[] grantIds = { "wood", "stone", "iron_ore", "iron_bar", "gold_bar", "coal", "cooked_meat", "clean_water_bottle" };

            for (int i = 0; i < allItems.Count; i++)
            {
                ItemDataSO item = allItems[i];
                if (item == null || string.IsNullOrEmpty(item.itemId)) continue;

                for (int k = 0; k < grantIds.Length; k++)
                {
                    if (item.itemId == grantIds[k])
                    {
                        int qty = item.maxStack > 1 ? Mathf.Min(20, item.maxStack) : 1;
                        invCtrl.Model.AddItem(item, qty);
                    }
                }
            }
            Debug.Log("[DebugCheats] Đã cấp gói nguyên liệu & lương thực test vào Túi đồ!");
        }

        // ==================== 3. THỜI GIAN, ĐÊM ZOMBIE, MƯA & SINH THÁI ====================

        [MenuItem("SurvivalGame/Debug/Time: Nhảy tới Hoàng hôn (17:30)", false, 140)]
        public static void JumpToDusk() => SetGameHour(17.5f);

        [MenuItem("SurvivalGame/Debug/Time: Nhảy tới Ban đêm (22:00)", false, 141)]
        public static void JumpToNight() => SetGameHour(22f);

        [MenuItem("SurvivalGame/Debug/Time: Nhảy tới Trước Bình minh (04:58)", false, 142)]
        public static void JumpToBeforeDawn() => SetGameHour(4f + 58f / 60f);

        [MenuItem("SurvivalGame/Debug/Weather: Kích hoạt Mưa nhanh (4 giây)", false, 143)]
        public static void TriggerQuickRain()
        {
            if (!RequirePlayMode()) return;
            WeatherManager wm = Object.FindFirstObjectByType<WeatherManager>();
            wm?.StartRain(4f);
        }

        [MenuItem("SurvivalGame/Debug/Ecosystem: Tái sinh toàn bộ Mỏ tài nguyên, Thú hoang & Hồ nước", false, 144)]
        public static void RespawnEcosystemNow()
        {
            if (!RequirePlayMode()) return;
            ResourceRespawnManager respawn = Object.FindFirstObjectByType<ResourceRespawnManager>();
            respawn?.RespawnDepletedResourcesRandomly();
            respawn?.RespawnHuntedAnimalsRandomly();

            LakeWaterManager lakes = Object.FindFirstObjectByType<LakeWaterManager>();
            lakes?.RefillAllLakes();
            Debug.Log("[DebugCheats] Đã tái sinh toàn bộ tài nguyên cạn, thú hoang bị săn & làm đầy 100% hồ nước.");
        }

        // ==================== 4. LƯU TRỮ JSON ====================

        [MenuItem("SurvivalGame/Debug/Save: Lưu ván chơi ngay lập tức (JSON)", false, 160)]
        public static void ForceSaveNow()
        {
            if (!RequirePlayMode()) return;
            GameSaveManager.Instance?.SaveMatch(alsoWriteDawnBackup: true);
            Debug.Log($"[DebugCheats] Đã lưu JSON thủ công tại: {Application.persistentDataPath}");
        }

        [MenuItem("SurvivalGame/Debug/Save: Mở thư mục chứa File Save JSON", false, 161)]
        public static void RevealSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        private static void SetGameHour(float hour)
        {
            if (!RequirePlayMode()) return;
            TimeManager tm = Object.FindFirstObjectByType<TimeManager>();
            tm?.SetTime(hour);
        }

        private static bool RequirePlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DebugCheats] Lệnh này chỉ dùng khi đang chạy Play Mode trong Scene 02_Gameplay.");
                return false;
            }
            return true;
        }
    }
}
#endif

