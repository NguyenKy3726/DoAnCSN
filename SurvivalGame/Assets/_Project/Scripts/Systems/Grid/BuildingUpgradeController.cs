using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển nâng cấp công trình thực địa khi người chơi rê chuột và nhấn phím U.
    /// Đọc tầm tương tác từ WorldConfigSO (không hardcode).
    /// </summary>
    public class BuildingUpgradeController : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private WorldConfigSO _worldConfig; // Đọc upgradeInteractionRange (2.5m)
        [SerializeField] private Transform _playerTransform;

        private void Awake()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            if (keyboard.uKey.wasPressedThisFrame)
            {
                TryUpgradeUnderCursor(mouse);
            }
        }

        private void TryUpgradeUnderCursor(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null) return;

            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            Vector2Int targetCell = _gridSystem.WorldToCell(mouseWorldPos);

            if (!_gridSystem.TryGetCellData(targetCell, out GridCellData cellData) || cellData.BuildingObject == null)
                return;

            // Đọc tầm tương tác từ WorldConfigSO
            float range = _worldConfig != null ? _worldConfig.upgradeInteractionRange : 2.5f;
            Vector3 buildingWorldPos = _gridSystem.CellToWorldCenter(targetCell);
            if (_playerTransform != null && Vector2.Distance(_playerTransform.position, buildingWorldPos) > range)
            {
                Debug.LogWarning($"[UpgradeController] Quá xa công trình (tối đa {range}m), hãy lại gần hơn!");
                return;
            }

            BaseBuilding building = cellData.BuildingObject.GetComponent<BaseBuilding>();
            if (building == null) return;

            if (building.CanUpgrade)
            {
                building.UpgradeInPlace();
            }
            else
            {
                Debug.Log($"[UpgradeController] {cellData.BuildingId} tại {targetCell} đã đạt cấp tối đa!");
            }
        }
    }
}