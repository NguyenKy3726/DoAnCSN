using UnityEngine;
using UnityEngine.InputSystem; // Sử dụng Unity Input System mới
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển việc nâng cấp công trình thực địa khi người chơi tương tác.
    /// </summary>
    public class BuildingUpgradeController : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private Transform _playerTransform;

        [Header("Cấu hình Tương tác")]
        [Tooltip("Khoảng cách tối đa Player có thể với tới để nâng cấp (2.5m = 2.5 ô)")]
        [SerializeField] private float _interactionRange = 2.5f;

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

            // Nhấn phím U khi rê chuột vào công trình để nâng cấp tại chỗ
            if (keyboard.uKey.wasPressedThisFrame)
            {
                TryUpgradeUnderCursor(mouse);
            }
        }

        /// <summary>
        /// Xác định công trình nằm dưới con trỏ chuột và tiến hành nâng cấp nếu đủ điều kiện khoảng cách.
        /// </summary>
        private void TryUpgradeUnderCursor(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null) return;

            // Đổi vị trí chuột sang ô lưới
            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            Vector2Int targetCell = _gridSystem.WorldToCell(mouseWorldPos);

            // Kiểm tra xem ô chuột chỉ có công trình hay không
            if (!_gridSystem.TryGetCellData(targetCell, out GridCellData cellData) || cellData.BuildingObject == null)
            {
                return;
            }

            // Kiểm tra khoảng cách từ người chơi tới công trình
            Vector3 buildingWorldPos = _gridSystem.CellToWorldCenter(targetCell);
            if (_playerTransform != null && Vector2.Distance(_playerTransform.position, buildingWorldPos) > _interactionRange)
            {
                Debug.LogWarning("[UpgradeController] Quá xa công trình, hãy lại gần hơn để nâng cấp!");
                return;
            }

            // Tìm component BaseBuilding trên công trình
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