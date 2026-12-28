using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của Sảnh chờ 01_MainMenu:
    /// Quản lý chuyển Scene, Cài đặt âm lượng (AudioManager) và Cửa hàng Thú cưng + Loadout 1/1.
    /// </summary>
    public class MainMenuPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private MainMenuView _menuView;
        [SerializeField] private PetRosterPanelView _petShopView;

        [Header("Danh sách 4 Thú cưng tại Sảnh chờ (1.000 SP/con)")]
        [SerializeField] private List<PetDataSO> _lobbyPets = new List<PetDataSO>();

        private readonly List<PetRowData> _petRowsBuffer = new List<PetRowData>();
        private string _petShopNotice = string.Empty;
        private bool _pendingCreateCleanSave;

        private static readonly Color UnlockReadyColor = new Color(0.75f, 0.52f, 0.14f, 1f);
        private static readonly Color LockedColor = new Color(0.32f, 0.34f, 0.38f, 1f);
        private static readonly Color EquipColor = new Color(0.20f, 0.52f, 0.30f, 1f);
        private static readonly Color EquippedColor = new Color(0.24f, 0.46f, 0.72f, 1f);

        private void OnEnable()
        {
            GlobalWalletStore.OnGlobalSPChanged += HandleGlobalSpChanged;

            if (_menuView != null)
            {
                _menuView.OnPlayClicked += HandlePlayClicked;
                _menuView.OnContinueClicked += HandleContinueClicked;
                _menuView.OnPetShopClicked += HandleOpenPetShop;
                _menuView.OnSettingsClicked += HandleOpenSettings;
                _menuView.OnHelpClicked += HandleOpenHelp;
                _menuView.OnQuitClicked += HandleQuitClicked;
                _menuView.OnCloseSettingsClicked += HandleCloseSettings;
                _menuView.OnCloseHelpClicked += HandleCloseHelp;
                _menuView.OnConfirmNewGameAccepted += HandleConfirmNewGameAccepted;
                _menuView.OnConfirmNewGameCancelled += HandleConfirmNewGameCancelled;
                _menuView.OnSaveNoticeConfirmed += HandleSaveNoticeConfirmed;
                _menuView.OnMasterVolumeChanged += HandleMasterChanged;
                _menuView.OnBgmVolumeChanged += HandleBgmChanged;
                _menuView.OnSfxVolumeChanged += HandleSfxChanged;
            }

            if (_petShopView != null)
            {
                _petShopView.OnPetRowActionClicked += HandlePetRowClicked;
                _petShopView.OnDismissClicked += HandleUnequipPet;
                _petShopView.OnCloseClicked += HandleClosePetShop;
            }
        }

        private void OnDisable()
        {
            GlobalWalletStore.OnGlobalSPChanged -= HandleGlobalSpChanged;

            if (_menuView != null)
            {
                _menuView.OnPlayClicked -= HandlePlayClicked;
                _menuView.OnContinueClicked -= HandleContinueClicked;
                _menuView.OnPetShopClicked -= HandleOpenPetShop;
                _menuView.OnSettingsClicked -= HandleOpenSettings;
                _menuView.OnHelpClicked -= HandleOpenHelp;
                _menuView.OnQuitClicked -= HandleQuitClicked;
                _menuView.OnCloseSettingsClicked -= HandleCloseSettings;
                _menuView.OnCloseHelpClicked -= HandleCloseHelp;
                _menuView.OnConfirmNewGameAccepted -= HandleConfirmNewGameAccepted;
                _menuView.OnConfirmNewGameCancelled -= HandleConfirmNewGameCancelled;
                _menuView.OnSaveNoticeConfirmed -= HandleSaveNoticeConfirmed;
                _menuView.OnMasterVolumeChanged -= HandleMasterChanged;
                _menuView.OnBgmVolumeChanged -= HandleBgmChanged;
                _menuView.OnSfxVolumeChanged -= HandleSfxChanged;
            }

            if (_petShopView != null)
            {
                _petShopView.OnPetRowActionClicked -= HandlePetRowClicked;
                _petShopView.OnDismissClicked -= HandleUnequipPet;
                _petShopView.OnCloseClicked -= HandleClosePetShop;
            }
        }

        private void Start()
        {
            UnityEngine.Time.timeScale = 1f;
            LoadMetaFromJsonSave();
            AudioEvents.RaiseBgm(BgmType.MainMenu);
            SyncAudioSlidersFromManager();
            RefreshLobbyView();
        }
        private void LoadMetaFromJsonSave()
        {
            _pendingCreateCleanSave = false;
            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData data);
            if ((status == SaveLoadStatus.LoadedPrimary || status == SaveLoadStatus.RestoredFromBackup) && data != null)
            {
                GlobalWalletStore.SetSP(data.globalSP);
                PetLoadoutSession.RestoreFromSave(data.unlockedPetIds, data.selectedPetId);

                if (status == SaveLoadStatus.RestoredFromBackup)
                {
                    Debug.LogWarning("[MainMenu] File lưu chính bị lỗi -> đã tự động khôi phục từ bản backup 05:00!");
                    _menuView?.ShowSaveNotice(
                        "ĐÃ KHÔI PHỤC TỪ SAO LƯU 05:00",
                        "Phát hiện file lưu chính bị lỗi dữ liệu.\nHệ thống đã tự động khôi phục Ví SP, Thú cưng và tiến trình ván chơi tại mốc 05:00 gần nhất!",
                        "ĐÃ HIỂU");
                }
            }
            else if (status == SaveLoadStatus.BothCorrupted)
            {
                Debug.LogWarning("[MainMenu] Cả file lưu chính và backup đều hỏng -> yêu cầu xác nhận tạo file lưu mới (AC-101)!");
                if (_menuView != null && _menuView.HasSaveNoticePanel)
                {
                    _pendingCreateCleanSave = true;
                    _menuView.ShowSaveNotice(
                        "LỖI FILE LƯU CỤC BỘ",
                        "Cả file lưu chính và bản sao lưu 05:00 đều bị hỏng không thể đọc được.\nBấm nút bên dưới để tạo mới file lưu sạch và vào game bình thường.",
                        "TẠO FILE LƯU MỚI");
                }
                else
                {
                    JsonSaveService.CreateCleanSave();
                }
            }
        }
        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (_menuView != null && _menuView.IsSaveNoticeOpen)
            {
                if (!_pendingCreateCleanSave)
                    HandleSaveNoticeConfirmed();
                return;
            }

            if (_menuView != null && _menuView.IsConfirmNewGameOpen)
            {
                HandleConfirmNewGameCancelled();
                return;
            }

            if (_petShopView != null && _petShopView.IsOpen)
            {
                HandleClosePetShop();
                return;
            }

            if (_menuView != null && _menuView.IsSettingsOpen)
            {
                HandleCloseSettings();
                return;
            }

            if (_menuView != null && _menuView.IsHelpOpen)
            {
                HandleCloseHelp();
                return;
            }
        }

        // ==================== ĐIỀU HƯỚNG SẢNH CHỜ ====================

        private void HandlePlayClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);

            if (JsonSaveService.HasActiveMatchSave() && _menuView != null && _menuView.HasConfirmNewGamePanel)
            {
                _menuView.SetSettingsVisible(false);
                _menuView.SetHelpVisible(false);
                _petShopView?.Hide();

                string dayHint = string.Empty;
                if (JsonSaveService.TryLoad(out GameSaveData saved) == SaveLoadStatus.LoadedPrimary &&
                    saved != null && saved.activeMatch != null)
                {
                    dayHint = $" (Đang ở Ngày {saved.activeMatch.currentDay})";
                }

                _menuView.SetConfirmNewGameVisible(
                    true,
                    $"Bạn đang có một ván sinh tồn chưa kết thúc{dayHint}.\nBắt đầu CHƠI MỚI sẽ ghi đè tiến trình ván đang lưu.\nBạn có chắc chắn muốn bắt đầu ván mới không?");
                return;
            }

            SceneFlowManager.StartNewGame();
        }

        private void HandleConfirmNewGameAccepted()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetConfirmNewGameVisible(false);
            SceneFlowManager.StartNewGame();
        }

        private void HandleConfirmNewGameCancelled()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetConfirmNewGameVisible(false);
        }

        private void HandleSaveNoticeConfirmed()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            if (_pendingCreateCleanSave)
            {
                _pendingCreateCleanSave = false;
                JsonSaveService.CreateCleanSave();
                GlobalWalletStore.SetSP(0);
                PetLoadoutSession.RestoreFromSave(null, string.Empty);
            }

            _menuView?.HideSaveNotice();
            RefreshLobbyView();
        }

        private void HandleContinueClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            if (!SceneFlowManager.ContinueSavedGame())
            {
                Debug.LogWarning("[MainMenu] Không tìm thấy file lưu ván chơi hợp lệ!");
                RefreshLobbyView();
            }
        }

        private void HandleQuitClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            SceneFlowManager.QuitGame();
        }
        private void SaveLobbyMetaToJson()
        {
            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData existing);
            GameSaveData data = ((status == SaveLoadStatus.LoadedPrimary || status == SaveLoadStatus.RestoredFromBackup) && existing != null)
                ? existing
                : new GameSaveData { hasActiveMatch = false };

            data.globalSP = GlobalWalletStore.CurrentSP;
            data.unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds();
            data.selectedPetId = PetLoadoutSession.SelectedPetId;
            JsonSaveService.Save(data, alsoWriteDawnBackup: false);
        }
        // ==================== CÀI ĐẶT ÂM LƯỢNG ====================

        private void HandleOpenSettings()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            if (_petShopView != null) _petShopView.Hide();

            SyncAudioSlidersFromManager();
            _menuView?.SetSettingsVisible(true);
        }

        private void HandleCloseSettings()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
        }

        private void HandleMasterChanged(float value)
        {
            AudioManager.Instance?.SetMasterVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleBgmChanged(float value)
        {
            AudioManager.Instance?.SetBgmVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleSfxChanged(float value)
        {
            AudioManager.Instance?.SetSfxVolume(value);
            RefreshVolumeLabels();
        }

        private void SyncAudioSlidersFromManager()
        {
            if (_menuView == null || AudioManager.Instance == null) return;
            _menuView.SyncVolumeSliders(
                AudioManager.Instance.MasterVolume,
                AudioManager.Instance.BgmVolume,
                AudioManager.Instance.SfxVolume);
        }

        private void RefreshVolumeLabels()
        {
            if (_menuView == null || AudioManager.Instance == null) return;
            _menuView.UpdateVolumeLabels(
                AudioManager.Instance.MasterVolume,
                AudioManager.Instance.BgmVolume,
                AudioManager.Instance.SfxVolume);
        }

        // ==================== CỬA HÀNG THÚ CƯNG & LOADOUT 1/1 ====================

        private void HandleOpenPetShop()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
            _petShopNotice = string.Empty;

            if (_petShopView != null)
            {
                _petShopView.Show();
                RefreshPetShopView();
            }
        }

        private void HandleClosePetShop()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _petShopNotice = string.Empty;
            _petShopView?.Hide();
            RefreshLobbyView();
        }

        private void HandleUnequipPet()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _petShopNotice = string.Empty;
            PetLoadoutSession.ClearSelectedPet();
            RefreshPetShopView();
            RefreshLobbyView();
            SaveLobbyMetaToJson();
        }

        private void HandlePetRowClicked(int index)
        {
            if (index < 0 || index >= _lobbyPets.Count) return;

            PetDataSO pet = _lobbyPets[index];
            if (pet == null) return;

            bool isUnlocked = pet.unlockSpCost <= 0 || PetLoadoutSession.IsUnlockedInLobby(pet.petId);
            string selectedId = PetLoadoutSession.SelectedPetId;

            if (!isUnlocked)
            {
                // Mua mở khóa bằng 1.000 SP từ Ví SP chung (FS-02)
                if (GlobalWalletStore.TrySpendSP(pet.unlockSpCost))
                {
                    PetLoadoutSession.MarkUnlockedInLobby(pet.petId);
                    AudioEvents.RaiseSfx(SfxType.CraftSuccess);
                    _petShopNotice = $"Đã mở khóa {pet.displayName}!";

                    // Nếu Loadout đang trống (0/1) thì tự trang bị ngay
                    if (string.IsNullOrEmpty(PetLoadoutSession.SelectedPetId))
                        PetLoadoutSession.SelectPetForMatch(pet.petId);
                }
            }
            else if (selectedId == pet.petId)
            {
                // Bỏ chọn khỏi Loadout (về 0/1)
                PetLoadoutSession.ClearSelectedPet();
                AudioEvents.RaiseSfx(SfxType.UiClick);
                _petShopNotice = string.Empty;
            }
            else if (string.IsNullOrEmpty(selectedId))
            {
                // Trang bị vào Loadout (1/1)
                PetLoadoutSession.SelectPetForMatch(pet.petId);
                AudioEvents.RaiseSfx(SfxType.UiClick);
                _petShopNotice = string.Empty;
            }
            else
            {
                // Chặn chọn con thứ 2 theo luật Loadout tối đa 1/1 (FS-03 / AC-007)
                _petShopNotice = "Chỉ được mang tối đa 1 Thú cưng! Hãy bỏ chọn con hiện tại trước.";
                AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.5f);
            }

            RefreshPetShopView();
            RefreshLobbyView();
            SaveLobbyMetaToJson();
        }

        private void HandleGlobalSpChanged(int _)
        {
            RefreshLobbyView();
            if (_petShopView != null && _petShopView.IsOpen)
                RefreshPetShopView();
        }
        private void HandleOpenHelp()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
            _petShopView?.Hide();
            _menuView?.SetHelpVisible(true);
        }

        private void HandleCloseHelp()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetHelpVisible(false);
        }

        private void RefreshLobbyView()
        {
            if (_menuView == null) return;
            PetDataSO selectedPet = GetSelectedPetData();
            string selectedName = selectedPet != null ? selectedPet.displayName : string.Empty;
            Sprite selectedSprite = selectedPet != null ? selectedPet.icon : null;
            bool hasSave = JsonSaveService.HasActiveMatchSave();
            _menuView.RenderLobbySummary(GlobalWalletStore.CurrentSP, selectedName, selectedSprite, canContinueSave: hasSave);
        }
        private PetDataSO GetSelectedPetData()
        {
            string id = PetLoadoutSession.SelectedPetId;
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _lobbyPets.Count; i++)
                if (_lobbyPets[i] != null && _lobbyPets[i].petId == id) return _lobbyPets[i];
            return null;
        }

        private void RefreshPetShopView()
        {
            if (_petShopView == null) return;

            int sp = GlobalWalletStore.CurrentSP;
            string selectedId = PetLoadoutSession.SelectedPetId;
            bool hasEquipped = !string.IsNullOrEmpty(selectedId);

            _petRowsBuffer.Clear();
            for (int i = 0; i < _lobbyPets.Count; i++)
            {
                PetDataSO pet = _lobbyPets[i];
                if (pet == null) continue;

                bool unlocked = pet.unlockSpCost <= 0 || PetLoadoutSession.IsUnlockedInLobby(pet.petId);
                bool isEquipped = unlocked && selectedId == pet.petId;
                bool canBuy = !unlocked && GlobalWalletStore.HasEnough(pet.unlockSpCost);

                string status = isEquipped ? "<color=#6BFF8B>Đang chọn (1/1)</color>"
                              : unlocked ? "<color=#8AD4FF>Đã sở hữu</color>"
                              : $"<color=#FFE066>Giá: {pet.unlockSpCost} SP</color>";

                string btnLabel = isEquipped ? "Bỏ chọn"
                                : unlocked ? (hasEquipped ? "Đã đủ 1/1" : "Mang vào trận")
                                : canBuy ? $"Mua ({pet.unlockSpCost} SP)"
                                : $"Thiếu SP ({pet.unlockSpCost})";

                bool interactable = isEquipped || (unlocked && !hasEquipped) || canBuy;

                Color btnColor = isEquipped ? EquippedColor
                               : unlocked ? (hasEquipped ? LockedColor : EquipColor)
                               : canBuy ? UnlockReadyColor
                               : LockedColor;

                _petRowsBuffer.Add(new PetRowData
                {
                    Icon = pet.icon,
                    Title = $"{pet.displayName} [{GetPetTypeLabel(pet.petType)}]",
                    Description = pet.description,
                    StatusText = status,
                    ButtonInteractable = interactable,
                    ButtonLabel = btnLabel,
                    ButtonColor = btnColor
                });
            }

            string equippedName = GetSelectedPetDisplayName();
            string header = !string.IsNullOrEmpty(_petShopNotice)
                ? _petShopNotice
                : (hasEquipped
                    ? $"CỬA HÀNG THÚ CƯNG (1/1) — Đang mang: {equippedName}"
                    : "CỬA HÀNG THÚ CƯNG (0/1) — Chọn tối đa 1 con");

            _petShopView.Render(header, sp, hasEquipped, _petRowsBuffer);
        }

        private string GetSelectedPetDisplayName()
        {
            string id = PetLoadoutSession.SelectedPetId;
            if (string.IsNullOrEmpty(id)) return string.Empty;

            for (int i = 0; i < _lobbyPets.Count; i++)
            {
                if (_lobbyPets[i] != null && _lobbyPets[i].petId == id)
                    return _lobbyPets[i].displayName;
            }
            return string.Empty;
        }

        private static string GetPetTypeLabel(PetType type)
        {
            switch (type)
            {
                case PetType.Miner: return "Khai thác";
                case PetType.Lucky: return "May mắn";
                case PetType.Mechanic: return "Thợ máy";
                case PetType.Combat: return "Vệ sĩ";
                default: return type.ToString();
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Cộng +1.000 SP vào Ví Sảnh chờ")]
        private void DebugAdd1000SP()
        {
            GlobalWalletStore.AddSP(1000);
            Debug.Log($"[Test Lobby] Đã cộng +1.000 SP -> Tổng ví: {GlobalWalletStore.CurrentSP} SP");
        }

        [ContextMenu("Test: Reset Ví SP về 0")]
        private void DebugResetSP()
        {
            GlobalWalletStore.SetSP(0);
            Debug.Log("[Test Lobby] Đã reset Ví SP về 0.");
        }
#endif
    }
}
