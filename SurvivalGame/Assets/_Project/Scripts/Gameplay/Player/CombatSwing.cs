using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Xử lý thao tác Chuột trái đơn mục tiêu (Đánh, Chặt/Đào, Sửa bằng Cờ lê, Tháo dỡ bằng Búa).
    /// Chống tự động vung tay gõ nhầm sau khi đặt công trình hoặc đang kéo-thả vật phẩm UI.
    /// </summary>
    public class CombatSwing : MonoBehaviour
    {
        [Header("Dữ liệu & Tham chiếu")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private BuildingPlacementController _placementController;
        [SerializeField] private EquipmentDataSO _equippedTool;
        [SerializeField] private Transform _rightHand;

        private float _cooldownTimer;
        private Vector3 _rightHandRestPos;
        private Coroutine _swingAnimRoutine;
        private bool _waitForLeftMouseRelease;
        private bool _leftPressStartedOnUI;

        public EquipmentDataSO EquippedTool => _equippedTool;

        private void Awake()
        {
            if (_targetSelector == null)
                _targetSelector = GetComponent<PlayerTargetSelector>();

            if (_playerInventory == null)
                _playerInventory = GetComponent<PlayerInventoryController>();

            if (_playerController == null)
                _playerController = GetComponent<PlayerController>();

            if (_placementController == null)
                _placementController = FindFirstObjectByType<BuildingPlacementController>();

            if (_rightHand != null)
                _rightHandRestPos = _rightHand.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged += SyncEquippedToolFromHotbar;
        }

        private void OnDisable()
        {
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged -= SyncEquippedToolFromHotbar;
        }

        private void Start()
        {
            SyncEquippedToolFromHotbar();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
                _cooldownTimer -= Time.deltaTime;

            if (Time.timeScale <= 0f) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            // Theo dõi xem cú nhấn chuột trái có bắt đầu từ UI (VD: đang kéo-thả ô đồ) hay không
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _leftPressStartedOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            }
            if (!mouse.leftButton.isPressed)
            {
                _leftPressStartedOnUI = false;
            }

            // Chặn tuyệt đối khi đang Build Mode hoặc vừa đặt công trình / vừa thoát Build Mode trong cùng frame
            if (_placementController != null &&
                (_placementController.IsBuildModeActive ||
                 _placementController.LastBuildModeChangedFrame == Time.frameCount ||
                 _placementController.LastBuildPlacedFrame == Time.frameCount))
            {
                if (mouse.leftButton.isPressed)
                    _waitForLeftMouseRelease = true;
                return;
            }

            // Chờ người chơi nhả hẳn chuột trái sau khi đặt nhà mới cho phép vung tay ở cú click tiếp theo
            if (_waitForLeftMouseRelease)
            {
                if (!mouse.leftButton.isPressed)
                    _waitForLeftMouseRelease = false;
                return;
            }

            if (_leftPressStartedOnUI)
                return;

            if (_playerController != null && (_playerController.IsStunned || _playerController.IsMovementLocked))
                return;

            if (!mouse.leftButton.isPressed || _cooldownTimer > 0f)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            PerformSwing();
        }

        public void SetEquippedTool(EquipmentDataSO newTool)
        {
            _equippedTool = newTool;
        }

        private void HandleHotbarSelectionChanged(int selectedIndex)
        {
            SyncEquippedToolFromHotbar();
        }

        private void SyncEquippedToolFromHotbar()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventorySlot slot = _playerInventory.Model.SelectedSlot;
            if (slot != null && !slot.IsEmpty &&
                slot.item is EquipmentDataSO equipment &&
                equipment.slotType == EquipmentSlotType.HandTool)
            {
                _equippedTool = equipment;
            }
            else
            {
                _equippedTool = null;
            }
        }

        private void PerformSwing()
        {
            float cooldown = _equippedTool != null
                ? _equippedTool.cooldown
                : (_worldConfig != null ? _worldConfig.swingCooldown : 0.5f);
            _cooldownTimer = cooldown;

            AudioEvents.RaiseSfx(SfxType.MeleeSwing, 0.8f);

            if (_rightHand != null)
            {
                if (_swingAnimRoutine != null) StopCoroutine(_swingAnimRoutine);
                _swingAnimRoutine = StartCoroutine(SwingHandAnimation());
            }

            if (_targetSelector == null || _targetSelector.CurrentTargetObject == null)
                return;

            GameObject targetObj = _targetSelector.CurrentTargetObject;
            ToolType toolType = _equippedTool != null ? _equippedTool.toolType : ToolType.Unarmed;

            // 1. Công trình đồng minh -> Sửa chữa (Cờ lê) hoặc Tháo dỡ (Búa / Tay thường)
            if (targetObj.GetComponentInParent<BaseBuilding>() != null)
            {
                HandleBuildingToolAction(toolType);
                return;
            }

            // 2. Zombie, Tài nguyên hoặc Thú -> Gây sát thương đơn mục tiêu
            IDamageable target = _targetSelector.CurrentDamageable;
            if (target != null && target.CurrentHP > 0f)
            {
                float baseStr = _worldConfig != null ? _worldConfig.playerBaseStrength : 20f;
                float toolBonus = _equippedTool != null ? _equippedTool.powerOrDefense : 0f;
                Vector2 hitPoint = _targetSelector.CurrentTargetCollider != null
                    ? (Vector2)_targetSelector.CurrentTargetCollider.bounds.center
                    : (Vector2)targetObj.transform.position;

                var info = new DamageInfo(baseStr + toolBonus, toolType, gameObject, true, hitPoint);
                target.TakeDamage(info);

                if (_equippedTool != null && _playerInventory != null && _playerInventory.Model != null)
                {
                    _playerInventory.Model.DamageSelectedTool(1);
                }
            }
        }

        private void HandleBuildingToolAction(ToolType toolType)
        {
            if (toolType == ToolType.Wrench)
            {
                IRepairable repairable = _targetSelector.CurrentRepairable;
                if (repairable != null && repairable.NeedsRepair())
                {
                    float repairPercent = _worldConfig != null ? _worldConfig.wrenchRepairPercent : 0.15f;
                    repairable.RepairByPercent(repairPercent);
                    _playerInventory?.Model?.DamageSelectedTool(1);
                }
                return;
            }

            IDismantlable dismantlable = _targetSelector.CurrentDismantlable;
            if (dismantlable == null) return;

            if (toolType == ToolType.Hammer)
            {
                dismantlable.ApplyDismantleHit(1f, isHammer: true);
                _playerInventory?.Model?.DamageSelectedTool(1);
            }
            else
            {
                float pointsPerHit = _worldConfig != null ? _worldConfig.dismantlePointsPerHit : 40f;
                dismantlable.ApplyDismantleHit(pointsPerHit, isHammer: false);
            }
        }

        private IEnumerator SwingHandAnimation()
        {
            Vector3 punchPos = _rightHandRestPos + new Vector3(0f, 0.25f, 0f);
            float halfDur = 0.075f;

            float t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                _rightHand.localPosition = Vector3.Lerp(_rightHandRestPos, punchPos, t / halfDur);
                yield return null;
            }

            t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                _rightHand.localPosition = Vector3.Lerp(punchPos, _rightHandRestPos, t / halfDur);
                yield return null;
            }

            _rightHand.localPosition = _rightHandRestPos;
        }
    }
}