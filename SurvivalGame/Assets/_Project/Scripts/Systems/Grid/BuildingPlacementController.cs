using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Factories;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển đặt công trình bám lưới 1x1 với bóng mờ xanh/đỏ & tiến trình nhấn giữ chuột trái để xây:
    /// - Đọc thời gian đặt buildDurationSeconds trực tiếp từ BuildingDataSO (Zero-Hardcode; nâng cấp tại chỗ vẫn 0s).
    /// - Khi nhấn giữ chuột trái trên ô hợp lệ: khóa ô đang xây, hiện thanh tiến trình ngang nhỏ trên ô & hai tay nhân vật vẩy lắp ráp.
    /// - Nếu nhả chuột trái sớm / đi quá tầm / bị choáng / bấm ESC hoặc chuột phải: hủy tiến trình ngay, không tốn vật phẩm.
    /// - Bảo toàn % HP cũ (hpRatio) khi đặt lại công trình vừa tháo & giữ Campfire ở trạng thái Tắt lửa sau tháo (FS-34).
    /// </summary>
    public class BuildingPlacementController : MonoBehaviour
    {
        private const float ConstructTapSfxInterval = 0.45f;

        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private BuildingFactory _buildingFactory;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerCharacterController _playerCharacter;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerTargetSelector _targetSelector;

        [Header("Bóng mờ hiển thị (Ghost Preview)")]
        [SerializeField] private SpriteRenderer _ghostRenderer;
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);
        [SerializeField] private Color _constructingGhostColor = new Color(0.35f, 1f, 0.55f, 0.78f);

        [Header("Thanh ngang tiến trình đặt công trình (World-Space — Strict MVP)")]
        [SerializeField] private Transform _progressBarRoot;
        [SerializeField] private SpriteRenderer _progressBgRenderer;
        [SerializeField] private SpriteRenderer _progressTrackRenderer;
        [SerializeField] private SpriteRenderer _progressFillRenderer;
        [SerializeField] private Vector3 _progressBarOffset = new Vector3(0f, 0.62f, 0f);
        [SerializeField] private Vector2 _progressBarSize = new Vector2(0.76f, 0.10f);
        [SerializeField] private Color _progressFillColor = new Color(0.30f, 0.96f, 0.38f, 0.96f);

        [Header("Công trình đang chọn để xây")]
        [SerializeField] private BuildingDataSO _selectedData;

        private static Sprite _runtimeUnitSquareSprite;
        private static Material _runtimeUnlitSpriteMaterial;

        private bool _isBuildMode;
        private bool _usingInventoryKit;
        private int _activeKitSlotIndex = -1;
        private ItemDataSO _activeKitItem;
        private ItemDataSO _lastObservedSelectedItem;
        private bool _manuallyCancelledCurrentKit;
        private Vector2Int _currentCell;
        private bool _canPlaceCurrentCell;

        // Trạng thái nhấn giữ chuột trái xây dựng
        private bool _isConstructing;
        private Vector2Int _constructingCell;
        private float _constructionElapsed;
        private float _constructionDuration;
        private float _nextConstructTapSfxTime;
        private float _nextBlockedToastTime;
        private bool _waitForLeftReleaseAfterFinish;

        public bool IsBuildModeActive => _isBuildMode;
        public bool IsConstructing => _isConstructing;
        public float ConstructionProgress =>
            (_isConstructing && _constructionDuration > 0.001f)
                ? Mathf.Clamp01(_constructionElapsed / _constructionDuration)
                : 0f;
        public int LastBuildModeChangedFrame { get; private set; } = -1;
        public int LastBuildPlacedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            if (_playerTransform == null && _playerInventory != null)
                _playerTransform = _playerInventory.transform;

            if (_playerController == null && _playerTransform != null)
                _playerTransform.TryGetComponent(out _playerController);

            if (_playerController == null)
                _playerController = FindFirstObjectByType<PlayerController>();

            if (_playerCharacter == null && _playerTransform != null)
                _playerTransform.TryGetComponent(out _playerCharacter);

            if (_playerCharacter == null)
                _playerCharacter = FindFirstObjectByType<PlayerCharacterController>();

            if (_targetSelector == null && _playerTransform != null)
                _playerTransform.TryGetComponent(out _targetSelector);

            EnsureWorldProgressBar();
            SetBuildMode(false);
        }

        private void OnEnable()
        {
            GameEvents.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
            CancelConstruction(logCancelled: false);
        }

        private void Start()
        {
            SyncFromSelectedHotbarSlot();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (mouse != null && !mouse.leftButton.isPressed)
            {
                _waitForLeftReleaseAfterFinish = false;
                if (_isConstructing)
                {
                    CancelConstruction(logCancelled: true);
                }
            }

            if (UnityEngine.Time.timeScale <= 0f) return;
            if (keyboard == null || mouse == null) return;

            if (InteractionUIEvents.IsAnyModalOpen)
            {
                if (_isConstructing) CancelConstruction(logCancelled: false);
                return;
            }

            if (_playerController != null && _playerController.IsMovementLocked)
            {
                if (_isConstructing) CancelConstruction(logCancelled: true);
                return;
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (_isBuildMode)
                {
                    CancelConstruction(logCancelled: false);
                    _manuallyCancelledCurrentKit = true;
                    SetBuildMode(false);
                }
                else
                {
                    _manuallyCancelledCurrentKit = false;
                    SyncFromSelectedHotbarSlot();
                    if (!_isBuildMode && _selectedData != null)
                        SetBuildMode(true);
                }
                return;
            }

            if (!_isBuildMode) return;

            if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                CancelConstruction(logCancelled: false);
                _manuallyCancelledCurrentKit = true;
                SetBuildMode(false);
                return;
            }

            // Đang trong tiến trình nhấn giữ chuột trái để đặt công trình
            if (_isConstructing)
            {
                TickActiveConstruction(mouse);
                return;
            }

            UpdateGhostPreview(mouse);

            if (_waitForLeftReleaseAfterFinish)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_canPlaceCurrentCell)
                {
                    float duration = _selectedData != null ? Mathf.Max(0f, _selectedData.buildDurationSeconds) : 0f;
                    if (duration <= 0.01f)
                    {
                        _waitForLeftReleaseAfterFinish = true;
                        TryPlaceSelectedBuildingAtCell(_currentCell);
                    }
                    else
                    {
                        StartConstruction(_currentCell, duration);
                    }
                }
                else if (UnityEngine.Time.time >= _nextBlockedToastTime)
                {
                    _nextBlockedToastTime = UnityEngine.Time.time + 0.85f;
                    RaiseInvalidPlacementToast(_currentCell);
                }
            }
        }

        public void SelectBuildingToPlace(BuildingDataSO data)
        {
            CancelConstruction(logCancelled: false);
            _usingInventoryKit = false;
            _activeKitSlotIndex = -1;
            _activeKitItem = null;
            _manuallyCancelledCurrentKit = false;
            _selectedData = data;
            SetBuildMode(data != null);
        }

        public void SetBuildMode(bool active)
        {
            bool nextState = active && _selectedData != null;
            if (!nextState && _isConstructing)
                CancelConstruction(logCancelled: false);

            if (nextState != _isBuildMode)
                LastBuildModeChangedFrame = UnityEngine.Time.frameCount;

            _isBuildMode = nextState;

            if (_ghostRenderer != null)
            {
                if (_isBuildMode && _selectedData != null && _selectedData.icon != null)
                    _ghostRenderer.sprite = _selectedData.icon;

                _ghostRenderer.gameObject.SetActive(_isBuildMode);
            }

            if (!_isBuildMode)
                SetProgressBarVisible(false);

            if (_targetSelector != null)
                _targetSelector.SetSelectionEnabled(!_isBuildMode);
        }

        private void StartConstruction(Vector2Int targetCell, float durationSeconds)
        {
            if (_gridSystem == null || _selectedData == null) return;
            if (!IsKitSelectionStillValid())
            {
                SyncFromSelectedHotbarSlot();
                return;
            }

            EnsureWorldProgressBar();

            _isConstructing = true;
            _constructingCell = targetCell;
            _constructionElapsed = 0f;
            _constructionDuration = Mathf.Max(0.05f, durationSeconds);
            _nextConstructTapSfxTime = UnityEngine.Time.time + 0.1f;

            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_constructingCell);
            if (_ghostRenderer != null)
            {
                _ghostRenderer.transform.position = snappedCenter;
                _ghostRenderer.color = _constructingGhostColor;
            }

            UpdateProgressBarVisual(snappedCenter, 0f);
            SetProgressBarVisible(true);

            if (_playerController != null)
                _playerController.SetBuildingConstructWave(true, snappedCenter);
        }

        private void TickActiveConstruction(Mouse mouse)
        {
            if (!mouse.leftButton.isPressed)
            {
                CancelConstruction(logCancelled: true);
                return;
            }

            if (_gridSystem == null || _selectedData == null || !IsKitSelectionStillValid() || !EvaluateCanPlaceAtCell(_constructingCell))
            {
                CancelConstruction(logCancelled: true);
                return;
            }

            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_constructingCell);

            if (_ghostRenderer != null)
            {
                _ghostRenderer.transform.position = snappedCenter;
                float pulse = 0.5f + 0.5f * Mathf.Sin(UnityEngine.Time.time * 10f);
                _ghostRenderer.color = Color.Lerp(_validColor, _constructingGhostColor, pulse);
            }

            if (_playerController != null)
                _playerController.SetBuildingConstructWave(true, snappedCenter);

            float stunMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float charBuildMult = _playerCharacter != null ? _playerCharacter.BuildSpeedMultiplier : 1f;
            float speedMult = stunMult * charBuildMult;

            if (UnityEngine.Time.time >= _nextConstructTapSfxTime)
            {
                _nextConstructTapSfxTime = UnityEngine.Time.time + (ConstructTapSfxInterval / speedMult);
                AudioEvents.RaiseSfx(SfxType.ResourceHit, 0.35f);
            }

            _constructionElapsed += UnityEngine.Time.deltaTime * speedMult;
            float ratio = Mathf.Clamp01(_constructionElapsed / _constructionDuration);
            UpdateProgressBarVisual(snappedCenter, ratio);

            if (_constructionElapsed >= _constructionDuration)
            {
                Vector2Int completedCell = _constructingCell;
                StopConstructionFeedbackOnly();
                _waitForLeftReleaseAfterFinish = true;
                TryPlaceSelectedBuildingAtCell(completedCell);
            }
        }

        private void CancelConstruction(bool logCancelled)
        {
            if (!_isConstructing)
            {
                SetProgressBarVisible(false);
                if (_playerController != null)
                    _playerController.SetBuildingConstructWave(false, Vector3.zero);
                return;
            }

            string cancelledName = _selectedData != null ? _selectedData.displayName : "Công trình";
            StopConstructionFeedbackOnly();

            if (logCancelled)
                Debug.Log($"[Placement] Đã hủy tiến trình đặt {cancelledName} (nhả chuột hoặc rời vùng đặt hợp lệ).");
        }

        private void StopConstructionFeedbackOnly()
        {
            _isConstructing = false;
            _constructionElapsed = 0f;
            SetProgressBarVisible(false);

            if (_playerController != null)
                _playerController.SetBuildingConstructWave(false, Vector3.zero);
        }

        private bool IsKitSelectionStillValid()
        {
            if (!_usingInventoryKit) return _selectedData != null;
            if (_playerInventory == null || _playerInventory.Model == null) return false;

            InventorySlot slot = _playerInventory.Model.GetSlot(_activeKitSlotIndex);
            return slot != null && !slot.IsEmpty && slot.item == _activeKitItem;
        }

        private void HandleHotbarSelectionChanged(int _)
        {
            CancelConstruction(logCancelled: false);
            _manuallyCancelledCurrentKit = false;
            SyncFromSelectedHotbarSlot();
        }

        private void HandleInventoryChanged()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventorySlot slot = _playerInventory.Model.SelectedSlot;
            ItemDataSO currentItem = (slot != null && !slot.IsEmpty) ? slot.item : null;

            if (currentItem != _lastObservedSelectedItem)
            {
                CancelConstruction(logCancelled: false);
                _manuallyCancelledCurrentKit = false;
                SyncFromSelectedHotbarSlot();
                return;
            }

            if (_isConstructing && !IsKitSelectionStillValid())
                CancelConstruction(logCancelled: false);

            if (!_manuallyCancelledCurrentKit && (_usingInventoryKit || _isBuildMode))
                SyncFromSelectedHotbarSlot();
        }

        private void SyncFromSelectedHotbarSlot()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventoryModel inv = _playerInventory.Model;
            InventorySlot slot = inv.SelectedSlot;
            ItemDataSO currentItem = (slot != null && !slot.IsEmpty) ? slot.item : null;
            _lastObservedSelectedItem = currentItem;

            if (currentItem != null &&
                currentItem.category == ItemCategory.BuildingKit &&
                currentItem.buildingToPlace != null)
            {
                if (_selectedData != currentItem.buildingToPlace || _activeKitSlotIndex != inv.SelectedHotbarIndex)
                    CancelConstruction(logCancelled: false);

                _usingInventoryKit = true;
                _activeKitSlotIndex = inv.SelectedHotbarIndex;
                _activeKitItem = currentItem;
                _selectedData = currentItem.buildingToPlace;

                if (!_manuallyCancelledCurrentKit)
                    SetBuildMode(true);
                else if (_isBuildMode && _ghostRenderer != null && _selectedData.icon != null)
                    _ghostRenderer.sprite = _selectedData.icon;
            }
            else if (_usingInventoryKit)
            {
                CancelConstruction(logCancelled: false);
                _usingInventoryKit = false;
                _activeKitSlotIndex = -1;
                _activeKitItem = null;
                _selectedData = null;
                SetBuildMode(false);
            }
        }

        private void UpdateGhostPreview(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null || _ghostRenderer == null || _selectedData == null) return;

            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, -_mainCamera.transform.position.z));
            mouseWorldPos.z = 0f;

            _currentCell = _gridSystem.WorldToCell(mouseWorldPos);
            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_currentCell);
            _ghostRenderer.transform.position = snappedCenter;

            _canPlaceCurrentCell = EvaluateCanPlaceAtCell(_currentCell);
            _ghostRenderer.color = _canPlaceCurrentCell ? _validColor : _invalidColor;
        }

        private bool EvaluateCanPlaceAtCell(Vector2Int cellPos)
        {
            if (_gridSystem == null || _selectedData == null) return false;

            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(cellPos);
            float maxRange = _worldConfig != null ? _worldConfig.maxBuildRange : 1f;
            bool inRange = _playerTransform == null ||
                           Vector2.Distance(_playerTransform.position, snappedCenter) <= maxRange + 0.55f;

            if (!inRange) return false;

            bool hasCap = _selectedData.defenseCapCost <= 0 ||
                          DefenseCapManager.Instance == null ||
                          DefenseCapManager.Instance.Model.CanAffordNew(_selectedData.defenseCapCost);

            if (!hasCap) return false;

            bool cellAvailable = _gridSystem.CanPlaceAt(cellPos, checkPhysicsObstacles: true, ignorePlayer: true);
            if (!cellAvailable) return false;

            bool playerCanPassThrough = _selectedData.zombiePassThrough || _selectedData.autoOpenForPlayer;
            if (!playerCanPassThrough && _playerTransform != null)
            {
                float clearance = _worldConfig != null ? _worldConfig.playerPushClearanceRadius : 0.35f;
                if (_gridSystem.IsPlayerOverlappingCell(cellPos, _playerTransform, clearance))
                    return _gridSystem.TryFindSafePushPosition(cellPos, _playerTransform, _worldConfig, out _);
            }

            return true;
        }

        private void RaiseInvalidPlacementToast(Vector2Int cellPos)
        {
            if (_gridSystem == null || _selectedData == null) return;

            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(cellPos);
            float maxRange = _worldConfig != null ? _worldConfig.maxBuildRange : 1f;
            if (_playerTransform != null && Vector2.Distance(_playerTransform.position, snappedCenter) > maxRange + 0.55f)
            {
                GameEvents.RaiseHudToast("Vị trí quá xa tầm tay đặt công trình!", isWarning: true);
                return;
            }

            if (_selectedData.defenseCapCost > 0 &&
                DefenseCapManager.Instance != null &&
                !DefenseCapManager.Instance.Model.CanAffordNew(_selectedData.defenseCapCost))
            {
                GameEvents.RaiseHudToast($"Thiếu điểm trần phòng thủ ({_selectedData.defenseCapCost}⚡)! Hãy xây/nâng Power Tower.", isWarning: true);
                return;
            }

            GameEvents.RaiseHudToast("Ô này bị chắn hoặc nằm trên mặt nước/đồi!", isWarning: true);
        }

        private void TryPlaceSelectedBuildingAtCell(Vector2Int targetCell)
        {
            if (_buildingFactory == null || _selectedData == null) return;

            float hpRatioToPlace = 1f;
            bool forceCampfireUnlit = false;

            if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
            {
                InventorySlot slot = _playerInventory.Model.GetSlot(_activeKitSlotIndex);
                if (slot == null || slot.IsEmpty || slot.item != _activeKitItem)
                {
                    SyncFromSelectedHotbarSlot();
                    return;
                }

                hpRatioToPlace = Mathf.Clamp(slot.savedBuildingHpRatio, 0.01f, 1f);
                forceCampfireUnlit = slot.savedCampfireUnlit;
            }

            BuildingDataSO placedData = _selectedData;

            BaseBuilding placed = _buildingFactory.CreateBuilding(placedData, targetCell, hpRatio: hpRatioToPlace);
            if (placed != null)
            {
                // Lửa trại sau khi tháo đặt lại phải ở trạng thái Tắt lửa (nạp 1 Gỗ để mồi cháy lại 7 ngày — FS-18 / FS-34)
                if (forceCampfireUnlit && placed is CampfireBuilding placedCampfire && !placedCampfire.IsPermanentLight)
                {
                    placedCampfire.RestoreCampfireState(lit: false, savedRemainingDays: 0f);
                }

                LastBuildPlacedFrame = UnityEngine.Time.frameCount;
                AudioEvents.RaiseSfx(SfxType.BuildPlace);

                if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
                    _playerInventory.Model.ConsumeFromSlot(_activeKitSlotIndex, 1);

                string stateLog = forceCampfireUnlit
                    ? " [Trạng thái: Tắt lửa]"
                    : (hpRatioToPlace < 0.999f ? $" [Bảo toàn {Mathf.RoundToInt(hpRatioToPlace * 100f)}% HP]" : string.Empty);

                Debug.Log($"[Placement] Đã xây xong {placedData.displayName} ({placedData.buildingId} — {placedData.buildDurationSeconds:F1}s) tại ô {targetCell}{stateLog}");
            }
        }

        // ==================== THANH TIẾN TRÌNH NGANG NHỎ (WORLD-SPACE 0 GC) ====================

        private void EnsureWorldProgressBar()
        {
            if (_progressBarRoot != null && _progressFillRenderer != null)
            {
                SetProgressBarVisible(false);
                return;
            }

            Sprite unitSprite = GetOrCreateUnitSquareSprite();
            Material unlitMat = GetOrCreateUnlitSpriteMaterial();

            int sortingLayerId = _ghostRenderer != null ? _ghostRenderer.sortingLayerID : 0;
            int baseOrder = _ghostRenderer != null ? _ghostRenderer.sortingOrder + 25 : 60;

            if (_progressBarRoot == null)
            {
                Transform existing = transform.Find("BuildProgressBarRoot");
                if (existing != null)
                {
                    _progressBarRoot = existing;
                }
                else
                {
                    GameObject rootObj = new GameObject("BuildProgressBarRoot");
                    rootObj.transform.SetParent(transform, false);
                    _progressBarRoot = rootObj.transform;
                }
            }

            _progressBarRoot.localScale = Vector3.one;

            _progressBgRenderer = EnsureBarChildRenderer(
                _progressBarRoot,
                "ProgressBg",
                unitSprite,
                unlitMat,
                new Color(0.08f, 0.06f, 0.05f, 0.92f),
                sortingLayerId,
                baseOrder);

            _progressTrackRenderer = EnsureBarChildRenderer(
                _progressBarRoot,
                "ProgressTrack",
                unitSprite,
                unlitMat,
                new Color(0.22f, 0.20f, 0.18f, 0.92f),
                sortingLayerId,
                baseOrder + 1);

            _progressFillRenderer = EnsureBarChildRenderer(
                _progressBarRoot,
                "ProgressFill",
                unitSprite,
                unlitMat,
                _progressFillColor,
                sortingLayerId,
                baseOrder + 2);

            SetProgressBarVisible(false);
        }

        private static SpriteRenderer EnsureBarChildRenderer(
            Transform parent,
            string childName,
            Sprite sprite,
            Material unlitMaterial,
            Color color,
            int sortingLayerId,
            int sortingOrder)
        {
            Transform child = parent.Find(childName);
            GameObject go;
            if (child != null)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(childName);
                go.transform.SetParent(parent, false);
            }

            if (!go.TryGetComponent(out SpriteRenderer sr))
                sr = go.AddComponent<SpriteRenderer>();

            if (sr.sprite == null)
                sr.sprite = sprite;

            if (unlitMaterial != null)
                sr.sharedMaterial = unlitMaterial;

            sr.color = color;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private void UpdateProgressBarVisual(Vector3 cellWorldCenter, float normalizedProgress)
        {
            if (_progressBarRoot == null || _progressFillRenderer == null) return;

            float clamped = Mathf.Clamp01(normalizedProgress);
            float innerW = Mathf.Max(0.2f, _progressBarSize.x);
            float innerH = Mathf.Max(0.04f, _progressBarSize.y);
            const float borderPad = 0.05f;

            _progressBarRoot.position = cellWorldCenter + _progressBarOffset;

            if (_progressBgRenderer != null)
            {
                _progressBgRenderer.transform.localPosition = Vector3.zero;
                _progressBgRenderer.transform.localScale = new Vector3(innerW + borderPad, innerH + borderPad, 1f);
            }

            if (_progressTrackRenderer != null)
            {
                _progressTrackRenderer.transform.localPosition = Vector3.zero;
                _progressTrackRenderer.transform.localScale = new Vector3(innerW, innerH, 1f);
            }

            float fillWidth = innerW * clamped;
            float leftAlignedCenterX = -innerW * 0.5f + fillWidth * 0.5f;
            _progressFillRenderer.transform.localPosition = new Vector3(leftAlignedCenterX, 0f, 0f);
            _progressFillRenderer.transform.localScale = new Vector3(fillWidth, innerH, 1f);
            _progressFillRenderer.color = _progressFillColor;
        }

        private void SetProgressBarVisible(bool visible)
        {
            if (_progressBarRoot != null && _progressBarRoot.gameObject.activeSelf != visible)
                _progressBarRoot.gameObject.SetActive(visible);
        }

        private static Sprite GetOrCreateUnitSquareSprite()
        {
            if (_runtimeUnitSquareSprite != null) return _runtimeUnitSquareSprite;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "Runtime_BuildBarSquare",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels = { white, white, white, white, white, white, white, white, white, white, white, white, white, white, white, white };
            tex.SetPixels32(pixels);
            tex.Apply();

            // 4x4 px với PPU = 4 -> kích thước gốc đúng 1.0 x 1.0 Unity Unit (dễ scale chính xác theo mét)
            _runtimeUnitSquareSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return _runtimeUnitSquareSprite;
        }

        private static Material GetOrCreateUnlitSpriteMaterial()
        {
            if (_runtimeUnlitSpriteMaterial != null) return _runtimeUnlitSpriteMaterial;

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
                _runtimeUnlitSpriteMaterial = new Material(unlitShader) { name = "Mat_BuildProgressBar_Unlit" };

            return _runtimeUnlitSpriteMaterial;
        }
    }
}