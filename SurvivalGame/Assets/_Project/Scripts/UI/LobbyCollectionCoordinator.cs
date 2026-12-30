using System;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Điều phối riêng màn hình Sưu tập Hàng ngang 3 Tab (Nhân vật | Thú cưng | Máy quay Gacha SP).
    /// Tách khỏi MainMenuPresenter để mỗi Presenter chỉ đảm nhiệm đúng 1 vùng giao diện độc lập.
    /// </summary>
    public sealed class LobbyCollectionCoordinator
    {
        private readonly LobbyCollectionPanelView _view;
        private readonly LobbyCollectionService _service;
        private readonly Action _onLobbyStateChanged;

        private readonly List<CarouselEntryData> _carouselBuffer = new List<CarouselEntryData>(12);

        private LobbyCollectionTab _activeTab = LobbyCollectionTab.Characters;
        private int _characterFocusIndex;
        private int _petFocusIndex;
        private string _carouselHintNotice = string.Empty;
        private string _gachaNotice = string.Empty;
        private bool _lastRevealWasCharacter;
        private string _lastRevealWonId = string.Empty;

        public bool IsOpen => _view != null && _view.IsOpen;

        public LobbyCollectionCoordinator(
            LobbyCollectionPanelView view,
            LobbyCollectionService service,
            Action onLobbyStateChanged)
        {
            _view = view;
            _service = service;
            _onLobbyStateChanged = onLobbyStateChanged;
        }

        public void Bind()
        {
            if (_view == null) return;
            _view.OnCloseClicked += Close;
            _view.OnTabSelected += HandleTabSelected;
            _view.OnFocusIndexRequested += HandleFocusRequested;
            _view.OnSelectActionClicked += HandleSelectActionClicked;
            _view.OnRollCharacterGachaClicked += HandleRollCharacterGacha;
            _view.OnRollPetGachaClicked += HandleRollPetGacha;
            _view.OnRevealEquipNowClicked += HandleRevealEquipNow;
            _view.OnRevealContinueClicked += HandleRevealContinue;
        }

        public void Unbind()
        {
            if (_view == null) return;
            _view.OnCloseClicked -= Close;
            _view.OnTabSelected -= HandleTabSelected;
            _view.OnFocusIndexRequested -= HandleFocusRequested;
            _view.OnSelectActionClicked -= HandleSelectActionClicked;
            _view.OnRollCharacterGachaClicked -= HandleRollCharacterGacha;
            _view.OnRollPetGachaClicked -= HandleRollPetGacha;
            _view.OnRevealEquipNowClicked -= HandleRevealEquipNow;
            _view.OnRevealContinueClicked -= HandleRevealContinue;
        }

        public void SyncFocusToEquippedLoadout()
        {
            if (_service == null) return;

            _characterFocusIndex = _service.FindCharacterIndex(CharacterLoadoutSession.SelectedCharacterId);
            int petIdx = _service.FindPetIndex(PetLoadoutSession.SelectedPetId);
            if (petIdx >= 0)
                _petFocusIndex = petIdx;
        }

        public void Open()
        {
            if (_view == null) return;
            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            SyncFocusToEquippedLoadout();
            _view.Show(snapCarouselImmediate: true);
            Refresh();
        }

        public void HideSilently()
        {
            _view?.Hide();
        }

        public void Close()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            _view?.Hide();
            _onLobbyStateChanged?.Invoke();
        }

        public bool HandleEscapeKey()
        {
            if (!IsOpen) return false;

            if (_view.IsRevealPopupOpen)
                HandleRevealContinue();
            else
                Close();

            return true;
        }

        public void RefreshIfOpen()
        {
            if (IsOpen) Refresh();
        }

        public void Refresh()
        {
            if (_view == null || _service == null) return;

            _view.RenderHeader(GlobalWalletStore.CurrentSP, _activeTab);

            if (_activeTab == LobbyCollectionTab.Characters)
                RenderCharacterCarousel();
            else if (_activeTab == LobbyCollectionTab.Pets)
                RenderPetCarousel();
            else
                RenderGachaMachines();
        }

        private void RenderCharacterCarousel()
        {
            _carouselBuffer.Clear();
            int unlockedCount = 0;
            string selectedCharId = CharacterLoadoutSession.SelectedCharacterId;
            IReadOnlyList<CharacterDataSO> chars = _service.Characters;

            for (int i = 0; i < chars.Count; i++)
            {
                CharacterDataSO c = chars[i];
                if (c == null) continue;

                bool unlocked = LobbyCollectionService.IsCharacterUnlocked(c);
                if (unlocked) unlockedCount++;

                _carouselBuffer.Add(new CarouselEntryData
                {
                    Id = c.characterId,
                    DisplayTitle = c.displayName,
                    StatPillText = LobbyCollectionService.BuildCharacterStatPill(c),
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

            _view.RenderCarousel(
                _carouselBuffer,
                _characterFocusIndex,
                unlockedCount,
                actionLabel: focusedEquipped ? "ĐANG CHỌN" : "CHỌN",
                actionInteractable: !focusedEquipped,
                isLockedDimStyle: !focusedUnlocked,
                showEquippedCheckmark: focusedEquipped,
                hintNotice: _carouselHintNotice);
        }

        private void RenderPetCarousel()
        {
            _carouselBuffer.Clear();
            int unlockedCount = 0;
            string selectedPetId = PetLoadoutSession.SelectedPetId;
            IReadOnlyList<PetDataSO> pets = _service.Pets;

            for (int i = 0; i < pets.Count; i++)
            {
                PetDataSO p = pets[i];
                if (p == null) continue;

                bool unlocked = LobbyCollectionService.IsPetUnlocked(p);
                if (unlocked) unlockedCount++;

                _carouselBuffer.Add(new CarouselEntryData
                {
                    Id = p.petId,
                    DisplayTitle = p.displayName,
                    StatPillText = LobbyCollectionService.BuildPetStatPill(p),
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

            _view.RenderCarousel(
                _carouselBuffer,
                _petFocusIndex,
                unlockedCount,
                actionLabel: focusedEquipped ? "BỎ CHỌN" : "CHỌN",
                actionInteractable: true,
                isLockedDimStyle: !focusedUnlocked,
                showEquippedCheckmark: focusedEquipped,
                hintNotice: _carouselHintNotice);
        }

        private void RenderGachaMachines()
        {
            _service.GetCharacterGachaCounts(out int remChars, out int totalChars);
            _service.GetPetGachaCounts(out int remPets, out int totalPets);
            int charCost = _service.CharacterGachaSpCost;
            int petCost = _service.PetGachaSpCost;

            _view.RenderGachaTab(
                charCost,
                remChars,
                totalChars,
                GlobalWalletStore.HasEnough(charCost),
                petCost,
                remPets,
                totalPets,
                GlobalWalletStore.HasEnough(petCost),
                _gachaNotice);
        }

        private void HandleTabSelected(LobbyCollectionTab tab)
        {
            if (_activeTab == tab) return;
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _activeTab = tab;
            _carouselHintNotice = string.Empty;
            _gachaNotice = string.Empty;
            Refresh();
        }

        private void HandleFocusRequested(int newIndex)
        {
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            _carouselHintNotice = string.Empty;

            if (_activeTab == LobbyCollectionTab.Characters)
                _characterFocusIndex = Mathf.Clamp(newIndex, 0, Mathf.Max(0, _service.Characters.Count - 1));
            else if (_activeTab == LobbyCollectionTab.Pets)
                _petFocusIndex = Mathf.Clamp(newIndex, 0, Mathf.Max(0, _service.Pets.Count - 1));

            Refresh();
        }

        private void HandleSelectActionClicked()
        {
            if (_activeTab == LobbyCollectionTab.Characters)
            {
                if (_characterFocusIndex < 0 || _characterFocusIndex >= _service.Characters.Count) return;
                if (_service.TrySelectCharacter(_service.Characters[_characterFocusIndex], out string hint))
                {
                    AudioEvents.RaiseSfx(SfxType.UiClick);
                    _carouselHintNotice = string.Empty;
                    _onLobbyStateChanged?.Invoke();
                }
                else
                {
                    AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.45f);
                    _carouselHintNotice = hint;
                }
                Refresh();
            }
            else if (_activeTab == LobbyCollectionTab.Pets)
            {
                if (_petFocusIndex < 0 || _petFocusIndex >= _service.Pets.Count) return;
                if (_service.TryToggleOrSelectPet(_service.Pets[_petFocusIndex], out string hint))
                {
                    AudioEvents.RaiseSfx(SfxType.UiClick);
                    _carouselHintNotice = string.Empty;
                    _onLobbyStateChanged?.Invoke();
                }
                else
                {
                    AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.45f);
                    _carouselHintNotice = hint;
                }
                Refresh();
            }
        }

        private void HandleRollCharacterGacha()
        {
            if (!_service.TryRollCharacterGacha(out CharacterDataSO won, out string message))
            {
                AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.55f);
                _gachaNotice = message;
                Refresh();
                return;
            }

            _characterFocusIndex = _service.FindCharacterIndex(won.characterId);
            _lastRevealWasCharacter = true;
            _lastRevealWonId = won.characterId;
            _gachaNotice = message;

            AudioEvents.RaiseSfx(SfxType.CraftSuccess);
            _view.TriggerMachineBounce(isCharacterMachine: true);
            Refresh();
            _onLobbyStateChanged?.Invoke();

            _view.ShowRevealPopup(
                "NHÂN VẬT MỚI!",
                won.previewSprite,
                won.displayName,
                LobbyCollectionService.BuildCharacterStatPill(won));
        }

        private void HandleRollPetGacha()
        {
            if (!_service.TryRollPetGacha(out PetDataSO won, out string message))
            {
                AudioEvents.RaiseSfx(SfxType.PlayerHurt, 0.55f);
                _gachaNotice = message;
                Refresh();
                return;
            }

            int idx = _service.FindPetIndex(won.petId);
            if (idx >= 0) _petFocusIndex = idx;

            _lastRevealWasCharacter = false;
            _lastRevealWonId = won.petId;
            _gachaNotice = message;

            AudioEvents.RaiseSfx(SfxType.CraftSuccess);
            _view.TriggerMachineBounce(isCharacterMachine: false);
            Refresh();
            _onLobbyStateChanged?.Invoke();

            _view.ShowRevealPopup(
                "THÚ CƯNG MỚI!",
                won.icon,
                won.displayName,
                LobbyCollectionService.BuildPetStatPill(won));
        }

        private void HandleRevealEquipNow()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _view.HideRevealPopup();

            if (!string.IsNullOrEmpty(_lastRevealWonId))
            {
                _service.EquipWonReward(_lastRevealWasCharacter, _lastRevealWonId);
                _activeTab = _lastRevealWasCharacter ? LobbyCollectionTab.Characters : LobbyCollectionTab.Pets;
            }

            SyncFocusToEquippedLoadout();
            _view.Show(snapCarouselImmediate: true);
            Refresh();
            _onLobbyStateChanged?.Invoke();
        }

        private void HandleRevealContinue()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            _view.HideRevealPopup();
            Refresh();
        }
    }
}

