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
    /// Tầng Presenter của Sảnh chờ 01_MainMenu:
    /// - Điều phối chuyển Scene, Cài đặt âm lượng, Hướng dẫn và Hộp thoại bảo vệ Save.
    /// - Điều phối Màn hình Sưu tập Hàng ngang 3 Tab (Nhân vật | Thú cưng | Máy quay Gacha SP không trùng) chuẩn Mine Survival.
    /// </summary>
    public class MainMenuPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP & Cấu hình Flyweight")]
        [SerializeField] private MainMenuView _menuView;
        [SerializeField] private LobbyCollectionPanelView _collectionView;
        [SerializeField] private PetRosterPanelView _petShopView; // Giữ tương thích ngược nếu Scene cũ chưa chạy Tool 12.5d
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Bộ sưu tập 6 Nhân vật & 4 Thú cưng tại Sảnh chờ")]
        [SerializeField] private List<CharacterDataSO> _lobbyCharacters = new List<CharacterDataSO>();
        [SerializeField] private List<PetDataSO> _lobbyPets = new List<PetDataSO>();

        private readonly List<CarouselEntryData> _carouselBuffer = new List<CarouselEntryData>(12);
        private readonly List<CharacterDataSO> _lockedCharactersPool = new List<CharacterDataSO>(8);
        private readonly List<PetDataSO> _lockedPetsPool = new List<PetDataSO>(8);
        private readonly List<PetRowData> _petRowsBuffer = new List<PetRowData>();

        private LobbyCollectionTab _activeTab = LobbyCollectionTab.Characters;
        private int _characterFocusIndex;
        private int _petFocusIndex;
        private string _carouselHintNotice = string.Empty;
        private string _gachaNotice = string.Empty;
        private string _petShopNotice = string.Empty;
        private bool _pendingCreateCleanSave;

        // Trạng thái món vừa trúng Gacha để nút "TRANG BỊ NGAY" kích hoạt liền tay
        private bool _lastRevealWasCharacter;
        private string _lastRevealWonId = string.Empty;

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

            if (_collectionView != null)
            {
                _collectionView.OnCloseClicked += HandleCloseCollection;
                _collectionView.OnTabSelected += HandleCollectionTabSelected;
                _collectionView.OnFocusIndexRequested += HandleCarouselFocusRequested;
                _collectionView.OnSelectActionClicked += HandleCarouselSelectClicked;
                _collectionView.OnRollCharacterGachaClicked += HandleRollCharacterGacha;
                _collectionView.OnRollPetGachaClicked += HandleRollPetGacha;
                _collectionView.OnRevealEquipNowClicked += HandleRevealEquipNow;
                _collectionView.OnRevealContinueClicked += HandleRevealContinue;
            }

            if (_petShopView != null)
            {
                _petShopView.OnPetRowActionClicked += HandleLegacyPetRowClicked;
                _petShopView.OnDismissClicked += HandleUnequipPet;
                _petShopView.OnCloseClicked += HandleCloseCollection;
            }
        }

        private void OnDisable()
        {
            GlobalWalletStore.OnGlobalSPChanged -= HandleGlobalSpChanged;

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

            if (_collectionView != null)
            {
                _collectionView.OnCloseClicked -= HandleCloseCollection;
                _collectionView.OnTabSelected -= HandleCollectionTabSelected;
                _collectionView.OnFocusIndexRequested -= HandleCarouselFocusRequested;
                _collectionView.OnSelectActionClicked -= HandleCarouselSelectClicked;
                _collectionView.OnRollCharacterGachaClicked -= HandleRollCharacterGacha;
                _collectionView.OnRollPetGachaClicked -= HandleRollPetGacha;
                _collectionView.OnRevealEquipNowClicked -= HandleRevealEquipNow;
                _collectionView.OnRevealContinueClicked -= HandleRevealContinue;
            }

            if (_petShopView != null)
            {
                _petShopView.OnPetRowActionClicked -= HandleLegacyPetRowClicked;
                _petShopView.OnDismissClicked -= HandleUnequipPet;
                _petShopView.OnCloseClicked -= HandleCloseCollection;
            }
        }

        private void Start()
        {
            UnityEngine.Time.timeScale = 1f;
            CharacterLoadoutSession.ClearMatchOverride();
            PetLoadoutSession.ClearMatchOverride();
            LoadMetaFromJsonSave();
            SyncFocusIndicesToSelectedLoadout();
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

            if (_collectionView != null && _collectionView.IsOpen)
            {
                if (_collectionView.IsRevealPopupOpen)
                    HandleRevealContinue();
                else
                    HandleCloseCollection();
                return;
            }

            if (_petShopView != null && _petShopView.IsOpen)
            {
                HandleCloseCollection();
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
                _collectionView?.Hide();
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
                CharacterLoadoutSession.RestoreFromSave(null, CharacterLoadoutSession.DefaultCharacterId);
                SyncFocusIndicesToSelectedLoadout();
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
            data.unlockedCharacterIds = CharacterLoadoutSession.GetUnlockedCharacterIds();
            data.selectedCharacterId = CharacterLoadoutSession.SelectedCharacterId;
            JsonSaveService.Save(data, alsoWriteDawnBackup: false);
        }

        // ==================== CÀI ĐẶT ÂM LƯỢNG & HƯỚNG DẪN ====================

        private void HandleOpenSettings()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _collectionView?.Hide();
            _petShopView?.Hide();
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
            _collectionView?.Hide();
            _petShopView?.Hide();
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

        // ==================== MÀN HÌNH SƯU TẬP HÀNG NGANG 3 TAB & GACHA ====================

        private void HandleOpenCollection()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _menuView?.SetSettingsVisible(false);
            _menuView?.SetHelpVisible(false);

            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            _petShopNotice = string.Empty;

            if (_collectionView != null)
            {
                SyncFocusIndicesToSelectedLoadout();
                _collectionView.Show(snapCarouselImmediate: true);
                RefreshCollectionView();
                return;
            }

            if (_petShopView != null)
            {
                _petShopView.Show();
                RefreshLegacyPetShopView();
            }
        }

        private void HandleCloseCollection()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            _petShopNotice = string.Empty;
            _collectionView?.Hide();
            _petShopView?.Hide();
            RefreshLobbyView();
        }

        private void HandleCollectionTabSelected(LobbyCollectionTab tab)
        {
            if (_activeTab == tab) return;
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _activeTab = tab;
            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            RefreshCollectionView();
        }

        private void HandleCarouselFocusRequested(int newIndex)
        {
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            _carouselHintNotice = string.Empty;

            if (_activeTab == LobbyCollectionTab.Characters)
                _characterFocusIndex = Mathf.Clamp(newIndex, 0, Mathf.Max(0, _lobbyCharacters.Count - 1));
            else if (_activeTab == LobbyCollectionTab.Pets)
                _petFocusIndex = Mathf.Clamp(newIndex, 0, Mathf.Max(0, _lobbyPets.Count - 1));

            RefreshCollectionView();
        }

        private void HandleCarouselSelectClicked()
        {
            if (_activeTab == LobbyCollectionTab.Characters)
            {
                if (_characterFocusIndex < 0 || _characterFocusIndex >= _lobbyCharacters.Count) return;
                CharacterDataSO c = _lobbyCharacters[_characterFocusIndex];
                if (c == null) return;

                if (!IsCharacterUnlocked(c))
                {
                    AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.45f);
                    _carouselHintNotice = "Chưa sở hữu! Hãy chuyển sang Tab Xúc xắc (Gacha) ở trên để quay mở khóa.";
                    RefreshCollectionView();
                    return;
                }

                if (CharacterLoadoutSession.SelectedCharacterId != c.characterId)
                {
                    CharacterLoadoutSession.SelectCharacterForMatch(c.characterId);
                    AudioEvents.RaiseSfx(SfxType.UiClick);
                    _carouselHintNotice = string.Empty;
                    SaveLobbyMetaToJson();
                }

                RefreshCollectionView();
                RefreshLobbyView();
            }
            else if (_activeTab == LobbyCollectionTab.Pets)
            {
                if (_petFocusIndex < 0 || _petFocusIndex >= _lobbyPets.Count) return;
                PetDataSO p = _lobbyPets[_petFocusIndex];
                if (p == null) return;

                if (!IsPetUnlocked(p))
                {
                    AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.45f);
                    _carouselHintNotice = "Chưa sở hữu! Hãy chuyển sang Tab Xúc xắc (Gacha) ở trên để quay mở khóa.";
                    RefreshCollectionView();
                    return;
                }

                // Bấm vào Pet đang chọn -> bỏ chọn về 0/1; bấm vào Pet khác -> chuyển chọn trực tiếp (giữ trần 1/1)
                if (PetLoadoutSession.SelectedPetId == p.petId)
                    PetLoadoutSession.ClearSelectedPet();
                else
                    PetLoadoutSession.SelectPetForMatch(p.petId);

                AudioEvents.RaiseSfx(SfxType.UiClick);
                _carouselHintNotice = string.Empty;
                SaveLobbyMetaToJson();
                RefreshCollectionView();
                RefreshLobbyView();
            }
        }

        private void HandleRollCharacterGacha()
        {
            CollectLockedCharacters(_lockedCharactersPool);
            if (_lockedCharactersPool.Count == 0)
            {
                AudioEvents.RaiseSfx(SfxType.UiClick);
                _gachaNotice = "Bạn đã mở khóa trọn bộ Nhân vật!";
                RefreshCollectionView();
                return;
            }

            int spCost = GetCharacterGachaCost();
            if (!GlobalWalletStore.TrySpendSP(spCost))
            {
                AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.55f);
                _gachaNotice = $"Chưa đủ SP! Cần {spCost:N0} SP (Sinh tồn qua mỗi ngày & tiêu diệt Zombie để nhận SP).";
                RefreshCollectionView();
                return;
            }

            CharacterDataSO won = _lockedCharactersPool[Random.Range(0, _lockedCharactersPool.Count)];
            CharacterLoadoutSession.MarkUnlockedInLobby(won.characterId);
            SaveLobbyMetaToJson();

            int wonIdx = _lobbyCharacters.IndexOf(won);
            if (wonIdx >= 0) _characterFocusIndex = wonIdx;

            _lastRevealWasCharacter = true;
            _lastRevealWonId = won.characterId;
            _gachaNotice = $"Mở khóa thành công Nhân vật: {won.displayName}!";

            AudioEvents.RaiseSfx(SfxType.CraftSuccess);
            _collectionView?.TriggerMachineBounce(isCharacterMachine: true);
            RefreshCollectionView();
            RefreshLobbyView();

            _collectionView?.ShowRevealPopup(
                "NHÂN VẬT MỚI!",
                won.previewSprite,
                won.displayName,
                BuildCharacterStatPill(won));
        }

        private void HandleRollPetGacha()
        {
            CollectLockedPets(_lockedPetsPool);
            if (_lockedPetsPool.Count == 0)
            {
                AudioEvents.RaiseSfx(SfxType.UiClick);
                _gachaNotice = "Bạn đã mở khóa trọn bộ Thú cưng!";
                RefreshCollectionView();
                return;
            }

            int spCost = GetPetGachaCost();
            if (!GlobalWalletStore.TrySpendSP(spCost))
            {
                AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.55f);
                _gachaNotice = $"Chưa đủ SP! Cần {spCost:N0} SP (Sinh tồn qua mỗi ngày & tiêu diệt Zombie để nhận SP).";
                RefreshCollectionView();
                return;
            }

            PetDataSO won = _lockedPetsPool[Random.Range(0, _lockedPetsPool.Count)];
            PetLoadoutSession.MarkUnlockedInLobby(won.petId);
            if (string.IsNullOrEmpty(PetLoadoutSession.SelectedPetId))
                PetLoadoutSession.SelectPetForMatch(won.petId);

            SaveLobbyMetaToJson();

            int wonIdx = _lobbyPets.IndexOf(won);
            if (wonIdx >= 0) _petFocusIndex = wonIdx;

            _lastRevealWasCharacter = false;
            _lastRevealWonId = won.petId;
            _gachaNotice = $"Mở khóa thành công Thú cưng: {won.displayName}!";

            AudioEvents.RaiseSfx(SfxType.CraftSuccess);
            _collectionView?.TriggerMachineBounce(isCharacterMachine: false);
            RefreshCollectionView();
            RefreshLobbyView();

            _collectionView?.ShowRevealPopup(
                "THÚ CƯNG MỚI!",
                won.icon,
                won.displayName,
                BuildPetStatPill(won));
        }

        private void HandleRevealEquipNow()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _collectionView?.HideRevealPopup();

            if (!string.IsNullOrEmpty(_lastRevealWonId))
            {
                if (_lastRevealWasCharacter)
                {
                    CharacterLoadoutSession.SelectCharacterForMatch(_lastRevealWonId);
                    _activeTab = LobbyCollectionTab.Characters;
                }
                else
                {
                    PetLoadoutSession.SelectPetForMatch(_lastRevealWonId);
                    _activeTab = LobbyCollectionTab.Pets;
                }

                SaveLobbyMetaToJson();
            }

            SyncFocusIndicesToSelectedLoadout();
            if (_collectionView != null)
            {
                _collectionView.Show(snapCarouselImmediate: true);
                RefreshCollectionView();
            }
            RefreshLobbyView();
        }

        private void HandleRevealContinue()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _collectionView?.HideRevealPopup();
            RefreshCollectionView();
        }

        private void RefreshCollectionView()
        {
            if (_collectionView == null) return;

            int sp = GlobalWalletStore.CurrentSP;
            _collectionView.RenderHeader(sp, _activeTab);

            if (_activeTab == LobbyCollectionTab.Characters)
            {
                _carouselBuffer.Clear();
                int unlockedCount = 0;
                string selectedCharId = CharacterLoadoutSession.SelectedCharacterId;

                for (int i = 0; i < _lobbyCharacters.Count; i++)
                {
                    CharacterDataSO c = _lobbyCharacters[i];
                    if (c == null) continue;

                    bool unlocked = IsCharacterUnlocked(c);
                    if (unlocked) unlockedCount++;

                    _carouselBuffer.Add(new CarouselEntryData
                    {
                        Id = c.characterId,
                        DisplayTitle = c.displayName,
                        StatPillText = BuildCharacterStatPill(c),
                        PreviewSprite = c.previewSprite,
                        IsUnlocked = unlocked,
                        IsEquipped = unlocked && c.characterId == selectedCharId
                    });
                }

                _characterFocusIndex = _carouselBuffer.Count > 0
                    ? Mathf.Clamp(_characterFocusIndex, 0, _carouselBuffer.Count - 1)
                    : 0;

                bool focusedUnlocked = _carouselBuffer.Count > 0 && _carouselBuffer[_characterFocusIndex].IsUnlocked;
                bool focusedEquipped = _carouselBuffer.Count > 0 && _carouselBuffer[_characterFocusIndex].IsEquipped;

                string btnLabel = focusedEquipped ? "ĐANG CHỌN" : "CHỌN";
                bool interactable = !focusedEquipped;

                _collectionView.RenderCarousel(
                    _carouselBuffer,
                    _characterFocusIndex,
                    unlockedCount,
                    btnLabel,
                    interactable,
                    isLockedDimStyle: !focusedUnlocked,
                    showEquippedCheckmark: focusedEquipped,
                    hintNotice: _carouselHintNotice);
            }
            else if (_activeTab == LobbyCollectionTab.Pets)
            {
                _carouselBuffer.Clear();
                int unlockedCount = 0;
                string selectedPetId = PetLoadoutSession.SelectedPetId;

                for (int i = 0; i < _lobbyPets.Count; i++)
                {
                    PetDataSO p = _lobbyPets[i];
                    if (p == null) continue;

                    bool unlocked = IsPetUnlocked(p);
                    if (unlocked) unlockedCount++;

                    _carouselBuffer.Add(new CarouselEntryData
                    {
                        Id = p.petId,
                        DisplayTitle = p.displayName,
                        StatPillText = BuildPetStatPill(p),
                        PreviewSprite = p.icon,
                        IsUnlocked = unlocked,
                        IsEquipped = unlocked && p.petId == selectedPetId
                    });
                }

                _petFocusIndex = _carouselBuffer.Count > 0
                    ? Mathf.Clamp(_petFocusIndex, 0, _carouselBuffer.Count - 1)
                    : 0;

                bool focusedUnlocked = _carouselBuffer.Count > 0 && _carouselBuffer[_petFocusIndex].IsUnlocked;
                bool focusedEquipped = _carouselBuffer.Count > 0 && _carouselBuffer[_petFocusIndex].IsEquipped;

                string btnLabel = focusedEquipped ? "BỎ CHỌN" : "CHỌN";

                _collectionView.RenderCarousel(
                    _carouselBuffer,
                    _petFocusIndex,
                    unlockedCount,
                    btnLabel,
                    actionInteractable: true,
                    isLockedDimStyle: !focusedUnlocked,
                    showEquippedCheckmark: focusedEquipped,
                    hintNotice: _carouselHintNotice);
            }
            else
            {
                CollectLockedCharacters(_lockedCharactersPool);
                CollectLockedPets(_lockedPetsPool);

                int totalGachaChars = CountGachaUnlockableCharacters();
                int totalGachaPets = CountGachaUnlockablePets();
                int charCost = GetCharacterGachaCost();
                int petCost = GetPetGachaCost();

                _collectionView.RenderGachaTab(
                    charCost,
                    _lockedCharactersPool.Count,
                    totalGachaChars,
                    GlobalWalletStore.HasEnough(charCost),
                    petCost,
                    _lockedPetsPool.Count,
                    totalGachaPets,
                    GlobalWalletStore.HasEnough(petCost),
                    _gachaNotice);
            }
        }

        private void SyncFocusIndicesToSelectedLoadout()
        {
            string selectedCharId = CharacterLoadoutSession.SelectedCharacterId;
            for (int i = 0; i < _lobbyCharacters.Count; i++)
            {
                if (_lobbyCharacters[i] != null && _lobbyCharacters[i].characterId == selectedCharId)
                {
                    _characterFocusIndex = i;
                    break;
                }
            }

            string selectedPetId = PetLoadoutSession.SelectedPetId;
            for (int i = 0; i < _lobbyPets.Count; i++)
            {
                if (_lobbyPets[i] != null && _lobbyPets[i].petId == selectedPetId)
                {
                    _petFocusIndex = i;
                    break;
                }
            }
        }

        private void RefreshLobbyView()
        {
            if (_menuView == null) return;

            PetDataSO selectedPet = GetSelectedPetData();
            string selectedPetName = selectedPet != null ? selectedPet.displayName : string.Empty;
            Sprite selectedPetSprite = selectedPet != null ? selectedPet.icon : null;
            bool hasSave = JsonSaveService.HasActiveMatchSave();

            _menuView.RenderLobbySummary(GlobalWalletStore.CurrentSP, selectedPetName, selectedPetSprite, canContinueSave: hasSave);

            CharacterDataSO selectedChar = GetSelectedCharacterData();
            if (selectedChar != null)
            {
                _menuView.RenderLobbyCharacter(
                    selectedChar.displayName,
                    BuildCompactLobbyCharacterLine(selectedChar),
                    selectedChar.previewSprite);
            }
        }

        private CharacterDataSO GetSelectedCharacterData()
        {
            string id = CharacterLoadoutSession.SelectedCharacterId;
            CharacterDataSO fallback = null;
            for (int i = 0; i < _lobbyCharacters.Count; i++)
            {
                CharacterDataSO c = _lobbyCharacters[i];
                if (c == null) continue;
                if (c.isDefaultUnlocked || c.characterId == CharacterLoadoutSession.DefaultCharacterId)
                    fallback = c;
                if (c.characterId == id && IsCharacterUnlocked(c))
                    return c;
            }
            return fallback != null ? fallback : (_lobbyCharacters.Count > 0 ? _lobbyCharacters[0] : null);
        }

        private PetDataSO GetSelectedPetData()
        {
            string id = PetLoadoutSession.SelectedPetId;
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _lobbyPets.Count; i++)
                if (_lobbyPets[i] != null && _lobbyPets[i].petId == id) return _lobbyPets[i];
            return null;
        }

        private static bool IsCharacterUnlocked(CharacterDataSO c)
        {
            return c != null && (c.isDefaultUnlocked || CharacterLoadoutSession.IsUnlockedInLobby(c.characterId));
        }

        private static bool IsPetUnlocked(PetDataSO p)
        {
            return p != null && (p.unlockSpCost <= 0 || PetLoadoutSession.IsUnlockedInLobby(p.petId));
        }

        private void CollectLockedCharacters(List<CharacterDataSO> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < _lobbyCharacters.Count; i++)
            {
                CharacterDataSO c = _lobbyCharacters[i];
                if (c != null && !IsCharacterUnlocked(c))
                    buffer.Add(c);
            }
        }

        private void CollectLockedPets(List<PetDataSO> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < _lobbyPets.Count; i++)
            {
                PetDataSO p = _lobbyPets[i];
                if (p != null && !IsPetUnlocked(p))
                    buffer.Add(p);
            }
        }

        private int CountGachaUnlockableCharacters()
        {
            int count = 0;
            for (int i = 0; i < _lobbyCharacters.Count; i++)
            {
                if (_lobbyCharacters[i] != null && !_lobbyCharacters[i].isDefaultUnlocked)
                    count++;
            }
            return count;
        }

        private int CountGachaUnlockablePets()
        {
            int count = 0;
            for (int i = 0; i < _lobbyPets.Count; i++)
            {
                if (_lobbyPets[i] != null && _lobbyPets[i].unlockSpCost > 0)
                    count++;
            }
            return count;
        }

        private int GetCharacterGachaCost()
        {
            return _worldConfig != null ? Mathf.Max(0, _worldConfig.characterGachaSpCost) : 1000;
        }

        private int GetPetGachaCost()
        {
            return _worldConfig != null ? Mathf.Max(0, _worldConfig.petGachaSpCost) : 1000;
        }

        private static string BuildCharacterStatPill(CharacterDataSO c)
        {
            if (c == null) return string.Empty;
            if (!string.IsNullOrEmpty(c.statPillSummary))
                return c.statPillSummary;

            return "Chỉ số cân bằng gốc (150 HP • 20 DMG)";
        }

        private static string BuildCompactLobbyCharacterLine(CharacterDataSO c)
        {
            if (c == null) return string.Empty;
            if (!string.IsNullOrEmpty(c.statPillSummary))
                return c.statPillSummary.Replace("\n", "  •  ");
            return "Chỉ số cân bằng chuẩn";
        }

        private static string BuildPetStatPill(PetDataSO pet)
        {
            if (pet == null) return string.Empty;
            switch (pet.petType)
            {
                case PetType.Miner:
                    return $"Khai thác: Đào phụ cùng chủ nhân\nSức đào {pet.skillPower:F0} • Nhịp {pet.skillCooldown:F1}s";
                case PetType.Lucky:
                    return $"May mắn: Định kỳ rơi quà ngẫu nhiên\nChu kỳ rớt vật phẩm {pet.skillCooldown:F0}s";
                case PetType.Mechanic:
                    return $"Thợ máy: Tự sửa công trình hư hại\nHồi máu nhà mỗi {pet.skillCooldown:F1}s (Bán kính {pet.scanRadius:F0}m)";
                case PetType.Combat:
                    return $"Vệ sĩ: Hộ tống & tấn công Zombie\nSát thương {pet.skillPower:F0} • Nhịp {pet.skillCooldown:F1}s";
                default:
                    return pet.description;
            }
        }

        private void HandleGlobalSpChanged(int _)
        {
            RefreshLobbyView();
            if (_collectionView != null && _collectionView.IsOpen)
                RefreshCollectionView();
            if (_petShopView != null && _petShopView.IsOpen)
                RefreshLegacyPetShopView();
        }

        // ==================== TƯƠNG THÍCH NGƯỢC BẢNG CŨ (TRƯỚC KHI CHẠY TOOL 12.5D) ====================

        private void HandleUnequipPet()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _petShopNotice = string.Empty;
            PetLoadoutSession.ClearSelectedPet();
            RefreshLegacyPetShopView();
            RefreshLobbyView();
            SaveLobbyMetaToJson();
        }

        private void HandleLegacyPetRowClicked(int index)
        {
            if (index < 0 || index >= _lobbyPets.Count) return;
            PetDataSO pet = _lobbyPets[index];
            if (pet == null) return;

            bool isUnlocked = IsPetUnlocked(pet);
            string selectedId = PetLoadoutSession.SelectedPetId;

            if (!isUnlocked)
            {
                if (GlobalWalletStore.TrySpendSP(pet.unlockSpCost))
                {
                    PetLoadoutSession.MarkUnlockedInLobby(pet.petId);
                    AudioEvents.RaiseSfx(SfxType.CraftSuccess);
                    _petShopNotice = $"Đã mở khóa {pet.displayName}!";
                    if (string.IsNullOrEmpty(PetLoadoutSession.SelectedPetId))
                        PetLoadoutSession.SelectPetForMatch(pet.petId);
                }
            }
            else if (selectedId == pet.petId)
            {
                PetLoadoutSession.ClearSelectedPet();
                AudioEvents.RaiseSfx(SfxType.UiClick);
            }
            else
            {
                PetLoadoutSession.SelectPetForMatch(pet.petId);
                AudioEvents.RaiseSfx(SfxType.UiClick);
            }

            RefreshLegacyPetShopView();
            RefreshLobbyView();
            SaveLobbyMetaToJson();
        }

        private void RefreshLegacyPetShopView()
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

                bool unlocked = IsPetUnlocked(pet);
                bool isEquipped = unlocked && selectedId == pet.petId;
                bool canBuy = !unlocked && GlobalWalletStore.HasEnough(pet.unlockSpCost);

                _petRowsBuffer.Add(new PetRowData
                {
                    Icon = pet.icon,
                    Title = pet.displayName,
                    Description = pet.description,
                    StatusText = isEquipped ? "<color=#6BFF8B>Đang chọn (1/1)</color>" : (unlocked ? "<color=#8AD4FF>Đã sở hữu</color>" : $"<color=#FFE066>Giá: {pet.unlockSpCost} SP</color>"),
                    ButtonInteractable = unlocked || canBuy,
                    ButtonLabel = isEquipped ? "Bỏ chọn" : (unlocked ? "Chọn" : $"Mua ({pet.unlockSpCost} SP)"),
                    ButtonColor = isEquipped ? EquippedColor : (unlocked ? EquipColor : (canBuy ? UnlockReadyColor : LockedColor))
                });
            }

            _petShopView.Render(_petShopNotice, sp, hasEquipped, _petRowsBuffer);
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Cộng +1.000 SP vào Ví Sảnh chờ")]
        private void DebugAdd1000SP()
        {
            GlobalWalletStore.AddSP(1000);
            SaveLobbyMetaToJson();
            Debug.Log($"[Test Lobby] Đã cộng +1.000 SP -> Tổng ví: {GlobalWalletStore.CurrentSP} SP");
        }

        [ContextMenu("Test: Cộng +5.000 SP để test Quay Gacha")]
        private void DebugAdd5000SP()
        {
            GlobalWalletStore.AddSP(5000);
            SaveLobbyMetaToJson();
            Debug.Log($"[Test Lobby] Đã cộng +5.000 SP -> Tổng ví: {GlobalWalletStore.CurrentSP} SP");
        }

        [ContextMenu("Test: Reset Ví SP & Khóa lại Nhân vật/Pet về mặc định")]
        private void DebugResetCollectionAndSP()
        {
            GlobalWalletStore.SetSP(0);
            PetLoadoutSession.RestoreFromSave(null, string.Empty);
            CharacterLoadoutSession.RestoreFromSave(null, CharacterLoadoutSession.DefaultCharacterId);
            SyncFocusIndicesToSelectedLoadout();
            SaveLobbyMetaToJson();
            RefreshLobbyView();
            if (_collectionView != null && _collectionView.IsOpen) RefreshCollectionView();
            Debug.Log("[Test Lobby] Đã reset Ví SP & bộ sưu tập Nhân vật/Thú cưng về mặc định.");
        }
#endif
    }
}
