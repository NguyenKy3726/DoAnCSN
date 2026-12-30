using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter chính của Sảnh chờ 01_MainMenu (gọn ~250 dòng):
    /// Điều phối chuyển Scene, Cài đặt âm lượng, Hướng dẫn & Hộp thoại bảo vệ Save;
    /// ủy quyền toàn bộ nghiệp vụ Bộ sưu tập 3 Tab & Gacha sang LobbyCollectionService + LobbyCollectionCoordinator.
    /// </summary>
    public class MainMenuPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP & Cấu hình Flyweight")]
        [SerializeField] private MainMenuView _menuView;
        [SerializeField] private LobbyCollectionPanelView _collectionView;
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Bộ sưu tập 6 Nhân vật & 4 Thú cưng tại Sảnh chờ")]
        [SerializeField] private List<CharacterDataSO> _lobbyCharacters = new List<CharacterDataSO>();
        [SerializeField] private List<PetDataSO> _lobbyPets = new List<PetDataSO>();

        private LobbyCollectionService _collectionService;
        private LobbyCollectionCoordinator _collectionCoordinator;
        private bool _pendingCreateCleanSave;

        private void Awake()
        {
            _collectionService = new LobbyCollectionService(_worldConfig, _lobbyCharacters, _lobbyPets);
            _collectionCoordinator = new LobbyCollectionCoordinator(_collectionView, _collectionService, RefreshLobbyView);
        }

        private void OnEnable()
        {
            if (_collectionService == null)
                _collectionService = new LobbyCollectionService(_worldConfig, _lobbyCharacters, _lobbyPets);
            if (_collectionCoordinator == null)
                _collectionCoordinator = new LobbyCollectionCoordinator(_collectionView, _collectionService, RefreshLobbyView);

            GlobalWalletStore.OnGlobalSPChanged += HandleGlobalSpChanged;
            _collectionCoordinator.Bind();

            if (_menuView != null)
            {
                _menuView.OnPlayClicked += HandlePlayClicked;
                _menuView.OnContinueClicked += HandleContinueClicked;
                _menuView.OnPetShopClicked += HandleOpenCollection;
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
        }

        private void OnDisable()
        {
            GlobalWalletStore.OnGlobalSPChanged -= HandleGlobalSpChanged;
            _collectionCoordinator?.Unbind();

            if (_menuView != null)
            {
                _menuView.OnPlayClicked -= HandlePlayClicked;
                _menuView.OnContinueClicked -= HandleContinueClicked;
                _menuView.OnPetShopClicked -= HandleOpenCollection;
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
        }

        private void Start()
        {
            UnityEngine.Time.timeScale = 1f;
            CharacterLoadoutSession.ClearMatchOverride();
            PetLoadoutSession.ClearMatchOverride();
            LoadMetaFromJsonSave();
            _collectionCoordinator?.SyncFocusToEquippedLoadout();
            AudioEvents.RaiseBgm(BgmType.MainMenu);
            SyncAudioSlidersFromManager();
            RefreshLobbyView();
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

            if (_collectionCoordinator != null && _collectionCoordinator.HandleEscapeKey())
                return;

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

        public void SaveLobbyMetaToJson() => _collectionService?.SaveMetaToJson();

        public void RefreshAllViewsFromExternal()
        {
            _collectionCoordinator?.SyncFocusToEquippedLoadout();
            RefreshLobbyView();
            _collectionCoordinator?.RefreshIfOpen();
        }

        private void LoadMetaFromJsonSave()
        {
            _pendingCreateCleanSave = false;
            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData data);
            if ((status == SaveLoadStatus.LoadedPrimary || status == SaveLoadStatus.RestoredFromBackup) && data != null)
            {
                GlobalWalletStore.SetSP(data.globalSP);
                PetLoadoutSession.RestoreFromSave(data.unlockedPetIds, data.selectedPetId);
                CharacterLoadoutSession.RestoreFromSave(data.unlockedCharacterIds, data.selectedCharacterId);

                if (status == SaveLoadStatus.RestoredFromBackup)
                {
                    Debug.LogWarning("[MainMenu] File lưu chính bị lỗi -> đã tự động khôi phục từ bản backup 05:00!");
                    _menuView?.ShowSaveNotice(
                        "ĐÃ KHÔI PHỤC TỪ SAO LƯU 05:00",
                        "Phát hiện file lưu chính bị lỗi dữ liệu.\nHệ thống đã tự động khôi phục Ví SP, Nhân vật, Thú cưng và tiến trình ván chơi tại mốc 05:00 gần nhất!",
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

        // ==================== ĐIỀU HƯỚNG SẢNH CHỜ ====================

        private void HandlePlayClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);

            if (JsonSaveService.HasActiveMatchSave() && _menuView != null && _menuView.HasConfirmNewGamePanel)
            {
                _menuView.SetSettingsVisible(false);
                _menuView.SetHelpVisible(false);
                _collectionCoordinator?.HideSilently();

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
                CharacterLoadoutSession.RestoreFromSave(null, CharacterLoadoutSession.DefaultCharacterId);
                _collectionCoordinator?.SyncFocusToEquippedLoadout();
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

        private void HandleOpenCollection()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
            _menuView?.SetHelpVisible(false);
            _collectionCoordinator?.Open();
        }

        // ==================== CÀI ĐẶT ÂM LƯỢNG & HƯỚNG DẪN ====================

        private void HandleOpenSettings()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _collectionCoordinator?.HideSilently();
            _menuView?.SetHelpVisible(false);

            SyncAudioSlidersFromManager();
            _menuView?.SetSettingsVisible(true);
        }

        private void HandleCloseSettings()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
        }

        private void HandleOpenHelp()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
            _collectionCoordinator?.HideSilently();
            _menuView?.SetHelpVisible(true);
        }

        private void HandleCloseHelp()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetHelpVisible(false);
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

        private void RefreshLobbyView()
        {
            if (_menuView == null || _collectionService == null) return;

            PetDataSO selectedPet = _collectionService.GetSelectedPet();
            string selectedPetName = selectedPet != null ? selectedPet.displayName : string.Empty;
            Sprite selectedPetSprite = selectedPet != null ? selectedPet.icon : null;
            bool hasSave = JsonSaveService.HasActiveMatchSave();

            _menuView.RenderLobbySummary(GlobalWalletStore.CurrentSP, selectedPetName, selectedPetSprite, canContinueSave: hasSave);

            CharacterDataSO selectedChar = _collectionService.GetSelectedCharacter();
            if (selectedChar != null)
            {
                _menuView.RenderLobbyCharacter(
                    selectedChar.displayName,
                    LobbyCollectionService.BuildCompactLobbyCharacterLine(selectedChar),
                    selectedChar.previewSprite);
            }
        }

        private void HandleGlobalSpChanged(int _)
        {
            RefreshLobbyView();
            _collectionCoordinator?.RefreshIfOpen();
        }
    }
}
