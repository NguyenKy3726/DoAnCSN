using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Lều (Tent — FS-30 / AC-082 + Định vị La bàn Bật/Tắt):
    /// - Chuột phải vào Lều để BẬT / TẮT tín hiệu định vị dẫn đường về nhà:
    ///   + Khi BẬT: hiện nút La bàn trên HUD (nhấn La bàn sẽ hiện mũi tên cách chân nhân vật 1m trong 5s chỉ thẳng về Lều).
    ///   + Khi TẮT: ẩn hoàn toàn La bàn và mũi tên dẫn đường.
    /// - Cũng là điểm đáp cho Đá Dịch Chuyển (Item_Hearthstone); tuyệt đối KHÔNG phải điểm hồi sinh khi HP về 0.
    /// </summary>
    public class TentBuilding : BaseBuilding, ISaveableBuilding
    {
        private static readonly List<TentBuilding> _activeTents = new List<TentBuilding>();
        private static TentBuilding _primaryTent;

        [Header("Trạng thái Định vị Dẫn đường (Bật / Tắt)")]
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private bool _isBeaconActive = true;
        [SerializeField] private Color _beaconOnColor = Color.white;
        [SerializeField] private Color _beaconOffColor = new Color(0.62f, 0.64f, 0.68f, 1f);

        private bool _restoredPrimaryFlag;

        /// <summary>
        /// Lều đang BẬT định vị dùng cho La bàn HUD & Mũi tên dưới chân nhân vật.
        /// Nếu mọi Lều trên đảo đều đang TẮT (hoặc chưa đặt Lều) -> trả về null (ẩn La bàn & Mũi tên).
        /// </summary>
        public static TentBuilding ActiveBeaconTent
        {
            get
            {
                if (_primaryTent != null && _primaryTent.isActiveAndEnabled && _primaryTent._isBeaconActive)
                    return _primaryTent;

                for (int i = _activeTents.Count - 1; i >= 0; i--)
                {
                    TentBuilding t = _activeTents[i];
                    if (t == null)
                    {
                        _activeTents.RemoveAt(i);
                        continue;
                    }

                    if (t.isActiveAndEnabled && t._isBeaconActive)
                        return t;
                }

                return null;
            }
        }

        /// <summary>
        /// Lều chính dùng cho Đá Dịch Chuyển (ưu tiên Lều đang Bật định vị nếu có).
        /// </summary>
        public static TentBuilding PrimaryTent
        {
            get
            {
                TentBuilding activeBeacon = ActiveBeaconTent;
                if (activeBeacon != null)
                    return activeBeacon;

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

        public bool IsPrimaryHomeTent => _primaryTent == this;
        public bool IsBeaconActive => _isBeaconActive;

        private void Awake()
        {
            if (_visualRenderer == null)
            {
                if (!TryGetComponent(out _visualRenderer))
                    _visualRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            ApplyVisualState();
        }

        private void OnEnable()
        {
            if (!_activeTents.Contains(this))
                _activeTents.Add(this);

            _primaryTent = this;
            ApplyVisualState();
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

        public void SetBeaconActive(bool active)
        {
            _isBeaconActive = active;
            if (_isBeaconActive)
                _primaryTent = this;

            ApplyVisualState();
        }

        public void CaptureSaveState(BuildingSaveData data)
        {
            if (data == null) return;
            data.isPrimaryTent = IsPrimaryHomeTent;
            data.isTentBeaconActive = IsBeaconActive;
        }

        public void RestoreSaveState(BuildingSaveData data, SaveCatalogSO catalog)
        {
            if (data == null) return;
            RestoreTentState(data.isPrimaryTent, data.isTentBeaconActive);
        }

        public void RestoreTentState(bool isPrimary, bool beaconActive)
        {
            _isBeaconActive = beaconActive;
            _restoredPrimaryFlag = isPrimary;
            if (isPrimary)
            {
                _primaryTent = this;
            }
            else if (_primaryTent == this)
            {
                for (int i = 0; i < _activeTents.Count; i++)
                {
                    if (_activeTents[i] != null && _activeTents[i]._restoredPrimaryFlag)
                    {
                        _primaryTent = _activeTents[i];
                        break;
                    }
                }
            }

            ApplyVisualState();
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Lều";
            return _isBeaconActive
                ? $"{display} (Định vị: ĐANG BẬT) | Chuột phải: TẮT định vị La bàn"
                : $"{display} (Định vị: ĐANG TẮT) | Chuột phải: BẬT định vị La bàn";
        }

        public override void Interact(GameObject interactor)
        {
            SetBeaconActive(!_isBeaconActive);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);

            if (_isBeaconActive)
            {
                GameEvents.RaiseHudToast("Đã BẬT định vị Lều — Nhấn vào La bàn để hiện mũi tên chỉ đường (5s)!", isWarning: false);
            }
            else
            {
                GameEvents.RaiseHudToast("Đã TẮT định vị Lều — Đã ẩn La bàn dẫn đường!", isWarning: true);
            }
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

        private void ApplyVisualState()
        {
            if (_visualRenderer != null)
                _visualRenderer.color = _isBeaconActive ? _beaconOnColor : _beaconOffColor;
        }
    }
}