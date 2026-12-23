using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Lều (Tent — FS-30 / AC-082):
    /// - Đặt tại căn cứ làm mốc định vị nhà & điểm đáp cho Đá Dịch Chuyển (Item_Hearthstone).
    /// - Chuột phải vào Lều để đặt Lều đó làm điểm đáp chính (nếu người chơi xây nhiều Lều trên Đảo 12x).
    /// - Tuyệt đối KHÔNG phải điểm hồi sinh khi HP về 0 (vẫn Game Over & kết toán SP theo FS-01).
    /// </summary>
    public class TentBuilding : BaseBuilding
    {
        private static readonly List<TentBuilding> _activeTents = new List<TentBuilding>();
        private static TentBuilding _primaryTent;

        public static TentBuilding PrimaryTent
        {
            get
            {
                if (_primaryTent != null && _primaryTent.isActiveAndEnabled)
                    return _primaryTent;

                for (int i = _activeTents.Count - 1; i >= 0; i--)
                {
                    if (_activeTents[i] != null && _activeTents[i].isActiveAndEnabled)
                    {
                        _primaryTent = _activeTents[i];
                        return _primaryTent;
                    }
                    _activeTents.RemoveAt(i);
                }

                return null;
            }
        }

        public bool IsPrimaryHomeTent => PrimaryTent == this;

        private void OnEnable()
        {
            if (!_activeTents.Contains(this))
                _activeTents.Add(this);

            _primaryTent = this;
        }

        private void OnDisable()
        {
            _activeTents.Remove(this);
            if (_primaryTent == this)
                _primaryTent = _activeTents.Count > 0 ? _activeTents[_activeTents.Count - 1] : null;
        }

        private void OnDestroy()
        {
            _activeTents.Remove(this);
            if (_primaryTent == this)
                _primaryTent = _activeTents.Count > 0 ? _activeTents[_activeTents.Count - 1] : null;
        }

        public void SetAsPrimaryHomeTent()
        {
            _primaryTent = this;
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Lều";
            return IsPrimaryHomeTent
                ? $"{display} (Điểm dịch chuyển chính của Hearthstone)"
                : $"Chuột phải: Chọn {display} làm điểm dịch chuyển chính";
        }

        public override void Interact(GameObject interactor)
        {
            SetAsPrimaryHomeTent();
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
            Debug.Log($"[Tent] Đã đặt Lều tại ô {CellPosition} làm điểm dịch chuyển về nhà cho Đá Dịch Chuyển (Hearthstone)!");
        }

        /// <summary>
        /// Tìm ô đất trống an toàn ngay cạnh Lều để Player đáp xuống không bị kẹt vào Collider Lều.
        /// </summary>
        public Vector3 GetSafeTeleportPosition(GridSystem gridSystem, Transform playerTransform, WorldConfigSO worldConfig)
        {
            if (gridSystem != null)
            {
                Vector2Int cell = gridSystem.WorldToCell(transform.position);
                if (gridSystem.TryFindSafePushPosition(cell, playerTransform != null ? playerTransform : transform, worldConfig, out Vector2 safePos))
                    return new Vector3(safePos.x, safePos.y, 0f);
            }

            return new Vector3(transform.position.x, transform.position.y - 1f, 0f);
        }
    }
}