using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Lửa trại & Đuốc (FS-17, FS-18, FS-20):
    /// - Đuốc (isPermanentLight = true): cháy vĩnh viễn, không cần nhiên liệu, không nướng thịt.
    /// - Lửa trại: cháy tối đa 7 ngày, hết giờ tự tắt; nạp 1 Gỗ đầy lại 7 ngày kể cả khi đã tắt;
    ///   nhấn hoặc GIỮ chuột phải khi cầm Thịt sống sẽ nướng chín tức thì (0s) và rơi Thịt chín tự hút (~0.5s).
    /// </summary>
    public class CampfireBuilding : BaseBuilding
    {
        private const float SecondsPerGameDay = 86400f;

        private static readonly HashSet<CampfireBuilding> _activeLitSources = new HashSet<CampfireBuilding>();
        public static IReadOnlyCollection<CampfireBuilding> ActiveLitSources => _activeLitSources;

        [Header("Thành phần hình ảnh, ánh sáng & ItemDrop (Auto-pickup)")]
        [SerializeField] private Light2D _fireLight;
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private GameObject _itemDropPrefab;
        [SerializeField] private bool _startLit = true;

        [Header("Màu trạng thái bật / tắt lửa")]
        [SerializeField] private Color _litColor = Color.white;
        [SerializeField] private Color _unlitColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        [Header("Trạng thái cháy Runtime (Chỉ đọc)")]
        [SerializeField] private bool _isLit;
        [SerializeField] private float _remainingBurnDays;

        private PlayerSurvivalController _playerSurvival;
        private bool _playerInWarmZone;
        private bool _stateInitialized;
        private float _baseLightIntensity = 1.2f;

        public bool IsLit => _isLit;
        public bool IsPermanentLight => _data != null && _data.isPermanentLight;
        public float MaxBurnDays => _data != null ? Mathf.Max(0f, _data.campfireMaxBurnDays) : 7f;
        public float RemainingBurnDays => IsPermanentLight ? 0f : _remainingBurnDays;
        public float HeatRadius => _data != null ? Mathf.Max(0.5f, _data.heatRadius) : 5f;

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            CacheLightBaseline();

            if (IsPermanentLight)
            {
                _remainingBurnDays = 0f;
                SetLit(true);
            }
            else
            {
                _remainingBurnDays = _startLit ? MaxBurnDays : 0f;
                SetLit(_startLit && _remainingBurnDays > 0f);
            }

            _stateInitialized = true;
        }

        protected override void Start()
        {
            base.Start();
            _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();
            CacheLightBaseline();

            if (!_stateInitialized)
            {
                if (IsPermanentLight)
                {
                    _remainingBurnDays = 0f;
                    SetLit(true);
                }
                else
                {
                    _remainingBurnDays = _startLit ? MaxBurnDays : 0f;
                    SetLit(_startLit && _remainingBurnDays > 0f);
                }

                _stateInitialized = true;
            }
        }

        protected override void Update()
        {
            base.Update();
            UpdateBurnTimer();
            UpdateHeatZone();
            UpdateLightFlicker();
        }

        private void OnDisable()
        {
            _activeLitSources.Remove(this);
            ReleaseHeatFromPlayer();
        }

        private void OnDestroy()
        {
            _activeLitSources.Remove(this);
            ReleaseHeatFromPlayer();
        }

        public void RestoreCampfireState(bool lit, float savedRemainingDays)
        {
            CacheLightBaseline();

            if (IsPermanentLight)
            {
                _remainingBurnDays = 0f;
                SetLit(true);
            }
            else
            {
                float days = savedRemainingDays < 0f
                    ? (lit ? MaxBurnDays : 0f)
                    : Mathf.Clamp(savedRemainingDays, 0f, MaxBurnDays);

                _remainingBurnDays = days;
                SetLit(lit && _remainingBurnDays > 0f);
            }

            _stateInitialized = true;
        }

        public override bool CanHoldRepeatInteract(GameObject interactor)
        {
            if (!_isLit || IsPermanentLight || interactor == null || _data == null || _data.campfireRawFoodItem == null)
                return false;

            if (!interactor.TryGetComponent(out PlayerInventoryController inv))
                inv = interactor.GetComponentInParent<PlayerInventoryController>();

            if (inv == null || inv.Model == null) return false;

            InventorySlot held = inv.Model.SelectedSlot;
            return held != null && !held.IsEmpty && held.item == _data.campfireRawFoodItem;
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Lửa trại";

            if (IsPermanentLight)
                return $"{display} (Cháy vĩnh viễn — Bán kính {HeatRadius:F0}m)";

            string fuelName = (_data != null && _data.campfireFuelItem != null) ? _data.campfireFuelItem.displayName : "Gỗ";
            int fuelCost = _data != null ? Mathf.Max(1, _data.campfireFuelCost) : 1;

            if (!_isLit)
                return $"Chuột phải: Nạp {fuelCost} {fuelName} mồi lại {display} ({MaxBurnDays:F0} ngày)";

            string rawName = (_data != null && _data.campfireRawFoodItem != null) ? _data.campfireRawFoodItem.displayName : "Thịt sống";
            return $"{display} ({_remainingBurnDays:F1}/{MaxBurnDays:F0} ngày) | Chuột phải: Nướng {rawName} / Nạp {fuelCost} {fuelName}";
        }

        public override void Interact(GameObject interactor)
        {
            if (IsPermanentLight)
            {
                Debug.Log($"[Torch] {(_data != null ? _data.displayName : "Đuốc")} cháy vĩnh viễn (Bán kính sáng/sưởi: {HeatRadius:F1}m).");
                return;
            }

            if (interactor == null || _data == null) return;

            if (!interactor.TryGetComponent(out PlayerInventoryController inv))
                inv = interactor.GetComponentInParent<PlayerInventoryController>();

            if (inv == null || inv.Model == null) return;

            InventoryModel model = inv.Model;
            InventorySlot heldSlot = model.SelectedSlot;
            bool holdingRawFood = heldSlot != null && !heldSlot.IsEmpty
                                  && _data.campfireRawFoodItem != null
                                  && heldSlot.item == _data.campfireRawFoodItem;

            if (holdingRawFood)
            {
                if (!_isLit)
                {
                    GameEvents.RaiseHudToast("Lửa trại đang tắt! Hãy nạp 1 Gỗ để mồi lửa trước.", isWarning: true);
                    Debug.Log("[Campfire] Lửa trại đang tắt, không thể nướng thịt! Hãy nạp 1 Gỗ để mồi lửa trước.");
                    return;
                }

                TryInstantCookHeldRawFood(model, interactor.transform);
                return;
            }

            TryRefuelCampfire(model);
        }

        public void SetLit(bool lit)
        {
            _isLit = IsPermanentLight || lit;

            if (_isLit && isActiveAndEnabled)
                _activeLitSources.Add(this);
            else
                _activeLitSources.Remove(this);

            if (_fireLight != null)
            {
                _fireLight.enabled = _isLit;
                _fireLight.pointLightOuterRadius = HeatRadius;
                _fireLight.pointLightInnerRadius = HeatRadius * 0.35f;
            }

            if (_visualRenderer != null)
                _visualRenderer.color = _isLit ? _litColor : _unlitColor;

            if (!_isLit)
                ReleaseHeatFromPlayer();
        }

        private void TryInstantCookHeldRawFood(InventoryModel invModel, Transform collector)
        {
            ItemDataSO cookedItem = _data.campfireCookedFoodItem;
            if (cookedItem == null)
            {
                Debug.LogWarning("[Campfire] Building_Campfire chưa gán campfireCookedFoodItem!");
                return;
            }

            if (!invModel.ConsumeFromSlot(invModel.SelectedHotbarIndex, 1))
                return;

            SpawnCookedMeatDrop(cookedItem, collector, invModel);

            AudioEvents.RaiseSfx(SfxType.CraftSuccess, 0.85f);
            VfxEvents.Raise(VfxType.ResourceHit, transform.position, 0.7f);
            Debug.Log($"[Campfire] Nướng chín tức thì (0s): 1 {_data.campfireRawFoodItem.displayName} -> 1 {cookedItem.displayName}!");
        }

        private void SpawnCookedMeatDrop(ItemDataSO cookedItem, Transform collector, InventoryModel fallbackInv)
        {
            if (_itemDropPrefab != null)
            {
                float scatter = _data != null ? _data.campfireCookDropScatter : 0.35f;
                Vector3 dropPos = transform.position + (Vector3)(Random.insideUnitCircle * scatter);
                dropPos.z = 0f;

                GameObject dropObj = ObjectPoolManager.Instance != null
                    ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, dropPos, Quaternion.identity)
                    : Instantiate(_itemDropPrefab, dropPos, Quaternion.identity);

                if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
                {
                    pickup.Initialize(cookedItem, 1, collector);
                    return;
                }
            }

            fallbackInv?.AddItem(cookedItem, 1);
        }

        private void TryRefuelCampfire(InventoryModel invModel)
        {
            ItemDataSO fuelItem = _data.campfireFuelItem;
            int fuelCost = Mathf.Max(1, _data.campfireFuelCost);

            if (fuelItem == null)
            {
                Debug.LogWarning("[Campfire] Building_Campfire chưa gán campfireFuelItem!");
                return;
            }

            if (_isLit && _remainingBurnDays >= MaxBurnDays - 0.001f)
            {
                string rawName = _data.campfireRawFoodItem != null ? _data.campfireRawFoodItem.displayName : "Thịt sống";
                GameEvents.RaiseHudToast($"Lửa trại đang đầy {MaxBurnDays:F0} ngày! Cầm {rawName} chuột phải để nướng.", isWarning: false);
                Debug.Log($"[Campfire] Lửa trại đang đầy ({_remainingBurnDays:F1}/{MaxBurnDays:F0} ngày). Cầm {rawName} rồi chuột phải để nướng chín tức thì!");
                return;
            }

            bool consumed;
            InventorySlot held = invModel.SelectedSlot;
            if (held != null && !held.IsEmpty && held.item == fuelItem && held.quantity >= fuelCost)
                consumed = invModel.ConsumeFromSlot(invModel.SelectedHotbarIndex, fuelCost);
            else
                consumed = invModel.RemoveItem(fuelItem, fuelCost);

            if (!consumed)
            {
                GameEvents.RaiseHudToast($"Cần {fuelCost} {fuelItem.displayName} để nạp/mồi lại Lửa trại!", isWarning: true);
                Debug.Log($"[Campfire] Cần {fuelCost} {fuelItem.displayName} để nạp/mồi lại lửa trại (Hiện còn: {_remainingBurnDays:F2}/{MaxBurnDays:F0} ngày).");
                return;
            }

            _remainingBurnDays = MaxBurnDays;
            SetLit(true);

            AudioEvents.RaiseSfx(SfxType.BuildPlace, 0.85f);
            GameEvents.RaiseHudToast($"Đã nạp {fuelCost} {fuelItem.displayName} — Lửa trại cháy đủ {MaxBurnDays:F0} ngày!", isWarning: false);
            Debug.Log($"[Campfire] Đã nạp {fuelCost} {fuelItem.displayName} -> Lửa trại cháy đầy {_remainingBurnDays:F1}/{MaxBurnDays:F0} ngày!");
        }

        private void UpdateBurnTimer()
        {
            if (!_isLit || IsPermanentLight) return;

            float timeScale = _worldConfig != null ? _worldConfig.timeScale : 120f;
            float elapsedGameDays = (Time.deltaTime * timeScale) / SecondsPerGameDay;
            _remainingBurnDays = Mathf.Max(0f, _remainingBurnDays - elapsedGameDays);

            if (_remainingBurnDays <= 0f)
            {
                SetLit(false);
                Debug.Log("[Campfire] Lửa trại đã cháy hết chu kỳ 7 ngày và tự tắt! Chuột phải để nạp 1 Gỗ mồi cháy lại.");
            }
        }

        private void CacheLightBaseline()
        {
            if (_fireLight != null && _fireLight.intensity > 0.01f)
                _baseLightIntensity = _fireLight.intensity;
        }

        private void UpdateHeatZone()
        {
            if (!_isLit) return;

            if (_playerSurvival == null)
                _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();

            if (_playerSurvival == null) return;

            float dist = Vector2.Distance(transform.position, _playerSurvival.transform.position);
            bool inRange = dist <= HeatRadius;

            if (inRange && !_playerInWarmZone)
            {
                _playerInWarmZone = true;
                _playerSurvival.RegisterHeatSource(this);
            }
            else if (!inRange && _playerInWarmZone)
            {
                _playerInWarmZone = false;
                _playerSurvival.UnregisterHeatSource(this);
            }
        }

        private void UpdateLightFlicker()
        {
            if (!_isLit || _fireLight == null) return;
            float flicker = Mathf.Sin(Time.time * 9f) * 0.08f;
            _fireLight.intensity = Mathf.Max(0.2f, _baseLightIntensity + flicker);
        }

        private void ReleaseHeatFromPlayer()
        {
            if (_playerInWarmZone && _playerSurvival != null)
                _playerSurvival.UnregisterHeatSource(this);

            _playerInWarmZone = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, HeatRadius);
        }

#if UNITY_EDITOR
        [ContextMenu("Test 12.4a: Tua còn 0.005 ngày cháy (~3.6s thực)")]
        private void DebugAlmostExtinguish()
        {
            if (IsPermanentLight) return;
            _remainingBurnDays = 0.005f;
            SetLit(true);
            Debug.Log("[Campfire Test] Đã tua còn 0.005 ngày cháy (~3.6s thực sẽ tự tắt).");
        }

        [ContextMenu("Test 12.4a: Tua còn 3.5 ngày cháy (Test nạp 1 Gỗ Clamp trần 7 ngày)")]
        private void DebugSetHalfFuel()
        {
            if (IsPermanentLight) return;
            _remainingBurnDays = MaxBurnDays * 0.5f;
            SetLit(true);
            Debug.Log($"[Campfire Test] Đã đặt còn {_remainingBurnDays:F1}/{MaxBurnDays:F0} ngày cháy.");
        }
#endif
    }
}