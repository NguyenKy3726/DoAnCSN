using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Resources;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Xử lý thao tác Chuột trái đơn mục tiêu theo đúng luật FS-11, FS-22, D-12 & D-14:
    /// - Công trình bản thân:
    ///   + Kiếm (Sword): trừ 20 HP thực & -1 độ bền (HP về 0 vỡ vĩnh viễn, không tháo dỡ).
    ///   + Cờ lê (Wrench): sửa +15% MaxHP & -1 độ bền.
    ///   + Búa (Hammer): tháo nhanh cố định số nhát & -1 độ bền.
    ///   + Tay không / Rìu / Cuốc / Khoan: tích 40 điểm tháo/nhát, 0 trừ HP & 0 hao độ bền.
    /// - Mỏ tài nguyên: truyền đủ lực để ResourceNode đối chiếu đúng/sai preferredTool; công cụ vẫn -1 độ bền.
    /// - Quái (Zombie) & Động vật: chỉ Kiếm cộng powerOrDefense; công cụ sai chức năng gây STR gốc (20) & vẫn -1 độ bền.
    /// </summary>
    public class CombatSwing : MonoBehaviour
    {
        [Header("Dữ liệu & Tham chiếu")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerCharacterController _playerCharacter;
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

            if (_playerCharacter == null)
                TryGetComponent(out _playerCharacter);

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

            if (_playerController != null && _playerController.IsMovementLocked)
                return;

            bool isFreshClick = mouse.leftButton.wasPressedThisFrame;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Ưu tiên nhấp Chuột trái Đóng/Mở Cửa ngay lập tức (không bị trễ bởi cooldown vung vũ khí)
            if (isFreshClick && TryInstantToggleTargetedDoor())
                return;

            if (!mouse.leftButton.isPressed || _cooldownTimer > 0f)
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

        private bool TryInstantToggleTargetedDoor()
        {
            if (_targetSelector == null || _targetSelector.CurrentTargetObject == null)
                return false;

            DoorBuilding door = _targetSelector.CurrentTargetObject.GetComponentInParent<DoorBuilding>();
            if (door == null)
                return false;

            ToolType toolType = _equippedTool != null ? _equippedTool.toolType : ToolType.Unarmed;

            // Nhường cho Búa tháo dỡ nhanh hoặc Cờ lê sửa chữa khi Cửa đang mất máu
            if (toolType == ToolType.Hammer)
                return false;
            if (toolType == ToolType.Wrench && door.NeedsRepair())
                return false;

            door.ToggleDoor(transform);

            float speedMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float baseCooldown = _worldConfig != null ? _worldConfig.swingCooldown : 0.5f;
            _cooldownTimer = baseCooldown / speedMult;
            return true;
        }

        private void PerformSwing()
        {
            float speedMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float baseCooldown = _equippedTool != null
                ? _equippedTool.cooldown
                : (_worldConfig != null ? _worldConfig.swingCooldown : 0.5f);
            _cooldownTimer = baseCooldown / speedMult;

            AudioEvents.RaiseSfx(SfxType.MeleeSwing, 0.8f);

            if (_rightHand != null)
            {
                if (_swingAnimRoutine != null) StopCoroutine(_swingAnimRoutine);
                _swingAnimRoutine = StartCoroutine(SwingHandAnimation(speedMult));
            }

            if (_targetSelector == null || _targetSelector.CurrentTargetObject == null)
                return;

            GameObject targetObj = _targetSelector.CurrentTargetObject;
            ToolType toolType = _equippedTool != null ? _equippedTool.toolType : ToolType.Unarmed;
            Vector2 hitPoint = _targetSelector.CurrentTargetCollider != null
                ? (Vector2)_targetSelector.CurrentTargetCollider.bounds.center
                : (Vector2)targetObj.transform.position;

            // 1. Công trình đồng minh -> Kiếm chém trừ HP thực / Cờ lê sửa / Búa & Dụng cụ khác tháo dỡ
            BaseBuilding building = targetObj.GetComponentInParent<BaseBuilding>();
            if (building != null)
            {
                HandleBuildingToolAction(building, toolType, hitPoint);
                return;
            }

            // 2. Mỏ tài nguyên, Zombie hoặc Động vật -> Gây sát thương đơn mục tiêu chuẩn D-12
            IDamageable target = _targetSelector.CurrentDamageable;
            if (target == null || target.CurrentHP <= 0f)
                return;

            float baseStr = _worldConfig != null ? _worldConfig.playerBaseStrength : 20f;
            float charMeleeBonus = _playerCharacter != null ? _playerCharacter.BonusMeleeStrength : 0f;
            float toolBonus = _equippedTool != null ? _equippedTool.powerOrDefense : 0f;

            bool isResourceNode = targetObj.TryGetComponent(out ResourceNode _)
                               || targetObj.GetComponentInParent<ResourceNode>() != null;

            // - Mỏ tài nguyên: ResourceNode.TakeDamage tự so khớp preferredTool & nhân hệ số đào mỏ của Nhân vật (nếu có).
            // - Quái (Zombie) & Động vật: cộng nội tại cận chiến Nhân vật; CHỈ Kiếm (ToolType.Sword) cộng thêm toolBonus!
            float meleeBase = baseStr + charMeleeBonus;
            float finalDamage = isResourceNode
                ? (baseStr + toolBonus)
                : (toolType == ToolType.Sword ? (meleeBase + toolBonus) : meleeBase);

            var info = new DamageInfo(finalDamage, toolType, gameObject, true, hitPoint);
            target.TakeDamage(info);

            // Mọi công cụ cầm trên tay đánh trúng tài nguyên/quái/thú (kể cả sai chức năng) đều trừ 1 độ bền
            if (_equippedTool != null && _playerInventory != null && _playerInventory.Model != null)
            {
                _playerInventory.Model.DamageSelectedTool(1);
            }
        }

        private void HandleBuildingToolAction(BaseBuilding building, ToolType toolType, Vector2 hitPoint)
        {
            // A. Kiếm chém công trình bản thân: gây 20 DMG thực & -1 độ bền, HP về 0 vỡ vĩnh viễn (KHÔNG tháo dỡ — D-14)
            if (toolType == ToolType.Sword)
            {
                if (building.HasHealth && building.CurrentHP > 0f)
                {
                    float baseStr = _worldConfig != null ? _worldConfig.playerBaseStrength : 20f;
                    var dmgInfo = new DamageInfo(baseStr, toolType, gameObject, true, hitPoint);
                    building.TakeDamage(dmgInfo);
                    AudioEvents.RaiseSfx(SfxType.ResourceHit, 0.85f);

                    if (_playerInventory != null && _playerInventory.Model != null)
                        _playerInventory.Model.DamageSelectedTool(1);
                }
                return;
            }

            // B. Cờ lê: sửa +15% MaxHP & -1 độ bền
            if (toolType == ToolType.Wrench)
            {
                IRepairable repairable = _targetSelector.CurrentRepairable;
                if (repairable != null && repairable.NeedsRepair())
                {
                    float repairPercent = _worldConfig != null ? _worldConfig.wrenchRepairPercent : 0.15f;
                    repairable.RepairByPercent(repairPercent);

                    if (_playerInventory != null && _playerInventory.Model != null)
                        _playerInventory.Model.DamageSelectedTool(1);
                }
                return;
            }

            // C. Tháo dỡ công trình: Búa (-1 độ bền) hoặc Tay/Rìu/Cuốc/Khoan (0 độ bền, 0 sát thương HP)
            IDismantlable dismantlable = _targetSelector.CurrentDismantlable;
            if (dismantlable == null) return;

            if (toolType == ToolType.Hammer)
            {
                dismantlable.ApplyDismantleHit(1f, isHammer: true);
                if (_playerInventory != null && _playerInventory.Model != null)
                    _playerInventory.Model.DamageSelectedTool(1);
            }
            else
            {
                float pointsPerHit = _worldConfig != null ? _worldConfig.dismantlePointsPerHit : 40f;
                dismantlable.ApplyDismantleHit(pointsPerHit, isHammer: false);
            }
        }

        private IEnumerator SwingHandAnimation(float speedMult)
        {
            Vector3 punchPos = _rightHandRestPos + new Vector3(0f, 0.25f, 0f);
            float halfDur = 0.075f / Mathf.Max(0.15f, speedMult);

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