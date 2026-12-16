using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter nối PlayerPetController (PetRosterModel) với PetRosterPanelView.
    /// </summary>
    public class PetRosterPresenter : MonoBehaviour
    {
        [Header("Chỉ bật ở Scene Sảnh chờ (01_MainMenu) — Khóa trong trận")]
        [SerializeField] private bool _allowInMatchHotkey = false;

        [Header("Tham chiếu MVP")]
        [SerializeField] private PetRosterPanelView _view;
        [SerializeField] private PlayerPetController _playerPets;
        [SerializeField] private PlayerCraftingController _playerCrafting;

        private readonly List<PetRowData> _rowBuffer = new List<PetRowData>();
        private int _openedFrame = -1;
        private bool _subscribed;

        private static readonly Color UnlockReadyColor = new Color(0.75f, 0.52f, 0.14f, 1f);
        private static readonly Color LockedColor = new Color(0.32f, 0.34f, 0.38f, 1f);
        private static readonly Color SummonColor = new Color(0.2f, 0.52f, 0.3f, 1f);
        private static readonly Color ActiveColor = new Color(0.24f, 0.46f, 0.72f, 1f);

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.OnPetRowActionClicked += HandleRowActionClicked;
                _view.OnDismissClicked += HandleDismissClicked;
                _view.OnCloseClicked += ClosePanel;
            }
            TrySubscribeModels();
        }

        private void Start()
        {
            if (_playerPets == null)
                _playerPets = FindFirstObjectByType<PlayerPetController>();

            if (_playerCrafting == null && _playerPets != null)
                _playerCrafting = _playerPets.GetComponent<PlayerCraftingController>();

            TrySubscribeModels();
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.OnPetRowActionClicked -= HandleRowActionClicked;
                _view.OnDismissClicked -= HandleDismissClicked;
                _view.OnCloseClicked -= ClosePanel;
            }
            UnsubscribeModels();
        }

        private void Update()
        {
            if (_view == null || !_allowInMatchHotkey) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.pKey.wasPressedThisFrame)
                {
                    if (_view.IsOpen) ClosePanel();
                    else OpenPanel();
                    return;
                }

                if (_view.IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    ClosePanel();
                    return;
                }
            }

            if (!_view.IsOpen || Time.frameCount == _openedFrame) return;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (!_view.IsScreenPointInsidePanel(Mouse.current.position.ReadValue()))
                    ClosePanel();
            }
        }

        public void OpenPanel()
        {
            if (_view == null) return;

            TrySubscribeModels();
            _openedFrame = Time.frameCount;
            _view.Show();
            RefreshView();
        }

        public void ClosePanel()
        {
            if (_view != null) _view.Hide();
        }

        private void HandleRowActionClicked(int index)
        {
            if (_playerPets == null || _playerPets.Roster == null) return;

            PetRosterModel roster = _playerPets.Roster;
            if (index < 0 || index >= roster.AllPets.Count) return;

            PetDataSO pet = roster.AllPets[index];
            if (!roster.IsUnlocked(pet))
            {
                roster.TryUnlockPet(pet);
            }
            else if (roster.ActivePet == pet)
            {
                roster.DismissPet();
            }
            else
            {
                roster.SummonPet(pet);
            }
        }

        private void HandleDismissClicked()
        {
            _playerPets?.Roster?.DismissPet();
        }

        private void RefreshView()
        {
            if (_view == null || _playerPets == null || _playerPets.Roster == null) return;

            PetRosterModel roster = _playerPets.Roster;
            int sp = (_playerCrafting != null && _playerCrafting.Wallet != null) ? _playerCrafting.Wallet.CurrentSP : 0;
            string activeLabel = roster.ActivePet != null ? roster.ActivePet.displayName : "Chưa triệu hồi";

            _rowBuffer.Clear();
            for (int i = 0; i < roster.AllPets.Count; i++)
            {
                PetDataSO pet = roster.AllPets[i];
                bool unlocked = roster.IsUnlocked(pet);
                bool isActive = roster.ActivePet == pet;
                bool canUnlock = roster.CanUnlock(pet);

                string status = isActive ? "<color=#6BFF8B>Đang đồng hành</color>"
                              : unlocked ? "<color=#8AD4FF>Đã mở khóa</color>"
                              : $"<color=#FFE066>Giá mở khóa: {pet.unlockSpCost} SP</color>";

                string btnLabel = isActive ? "Thu hồi"
                                : unlocked ? "Triệu hồi"
                                : canUnlock ? $"Mở khóa ({pet.unlockSpCost} SP)"
                                : $"Thiếu SP ({pet.unlockSpCost})";

                Color btnColor = isActive ? ActiveColor
                               : unlocked ? SummonColor
                               : canUnlock ? UnlockReadyColor
                               : LockedColor;

                _rowBuffer.Add(new PetRowData
                {
                    Icon = pet.icon,
                    Title = $"{pet.displayName} [{GetTypeLabel(pet.petType)}]",
                    Description = pet.description,
                    StatusText = status,
                    ButtonInteractable = unlocked || canUnlock,
                    ButtonLabel = btnLabel,
                    ButtonColor = btnColor
                });
            }

            _view.Render($"PET ĐỒNG HÀNH — Đang gọi: {activeLabel}", sp, roster.ActivePet != null, _rowBuffer);
        }

        private void HandleSpChanged(int _)
        {
            if (_view != null && _view.IsOpen)
                RefreshView();
        }

        private void TrySubscribeModels()
        {
            if (_subscribed) return;

            if (_playerPets != null && _playerPets.Roster != null)
            {
                _playerPets.Roster.OnRosterChanged += RefreshView;
                if (_playerCrafting != null && _playerCrafting.Wallet != null)
                    _playerCrafting.Wallet.OnSPChanged += HandleSpChanged;

                _subscribed = true;
            }
        }

        private void UnsubscribeModels()
        {
            if (!_subscribed) return;

            if (_playerPets != null && _playerPets.Roster != null)
                _playerPets.Roster.OnRosterChanged -= RefreshView;

            if (_playerCrafting != null && _playerCrafting.Wallet != null)
                _playerCrafting.Wallet.OnSPChanged -= HandleSpChanged;

            _subscribed = false;
        }

        private static string GetTypeLabel(PetType type)
        {
            switch (type)
            {
                case PetType.Mechanic: return "Thợ máy";
                case PetType.Combat: return "Chiến đấu";
                case PetType.Collector: return "Thu thập";
                case PetType.Support: return "Hỗ trợ";
                case PetType.Miner: return "Khai thác";
                case PetType.Lucky: return "May mắn";
                default: return type.ToString();
            }
        }
    }
}