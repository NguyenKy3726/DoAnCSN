using System;
using System.Collections.Generic;

namespace SurvivalGame.Systems.Defense
{
    /// <summary>
    /// Model thuần C# (MVP) quản lý Trần điểm phòng thủ (Gốc 120 đ + Power Tower 120 đ/Phase).
    /// Luật (D-18): Chỉ Tháp Điện và Pháo AoE tốn điểm; mất Power Tower không tắt tháp đang đứng
    /// nhưng khóa đặt mới & khóa nâng cấp cho đến khi tổng điểm dùng <= trần điểm.
    /// </summary>
    public class DefenseCapModel
    {
        private readonly int _baseCap; // Điểm trần gốc mặc định (120 điểm)

        // Lưu danh sách điểm cộng từ từng Power Tower (Key = InstanceID của tháp, Value = điểm cộng)
        private readonly Dictionary<int, int> _bonusSources = new();

        // Lưu danh sách điểm tiêu tốn từ từng Tháp Điện / Pháo (Key = InstanceID của tháp, Value = điểm tốn)
        private readonly Dictionary<int, int> _usedSources = new();

        public int BaseCap => _baseCap;
        public int BonusCap { get; private set; }     // Tổng điểm cộng thêm từ tất cả Power Tower đang sống
        public int MaxCap => _baseCap + BonusCap;     // Trần điểm tối đa hiện tại (VD: 120 + 120 = 240)
        public int UsedCap { get; private set; }      // Tổng điểm các Tháp Điện / Pháo đang chiếm dụng
        public int RemainingCap => MaxCap - UsedCap;  // Điểm còn dư (có thể âm nếu Power Tower vừa bị phá)
        public bool IsOverCap => UsedCap > MaxCap;    // True nếu đang vượt trần (khóa xây mới & khóa nâng cấp)

        // Sự kiện Observer phát ra mỗi khi UsedCap hoặc MaxCap thay đổi (để UI HUD ở Bước 10 tự cập nhật)
        public event Action<int, int> OnDefenseCapChanged;

        public DefenseCapModel(int baseCap = 120)
        {
            _baseCap = baseCap > 0 ? baseCap : 120;
            Recalculate();
        }

        // ==================== KIỂM TRA ĐIỀU KIỆN XÂY / NÂNG CẤP ====================

        /// <summary>
        /// Kiểm tra có đủ điểm trần để đặt mới 1 tháp tốn 'cost' điểm không.
        /// </summary>
        public bool CanAffordNew(int cost)
        {
            if (cost <= 0) return true;          // Tường, Cửa, Bẫy, Tháp Đá tốn 0 điểm -> luôn được đặt
            if (IsOverCap) return false;         // Đang âm điểm trần -> khóa đặt mới
            return UsedCap + cost <= MaxCap;
        }

        /// <summary>
        /// Kiểm tra có đủ điểm trần để nâng cấp tháp từ bậc cũ (oldCost) lên bậc mới (newCost) không.
        /// VD: Tháp Điện T1 (15 đ) lên T2 (25 đ) cần thêm phần chênh lệch là +10 đ.
        /// </summary>
        public bool CanAffordUpgrade(int oldCost, int newCost)
        {
            int deltaCost = newCost - oldCost;
            if (deltaCost <= 0) return true;     // Không tốn thêm điểm -> luôn cho nâng cấp
            if (IsOverCap) return false;         // Đang mất điện vượt trần -> khóa nâng cấp
            return UsedCap + deltaCost <= MaxCap;
        }

        // ==================== ĐĂNG KÝ / GỠ BỎ ĐIỂM TỪ POWER TOWER ====================

        /// <summary>
        /// Đăng ký hoặc cập nhật mức cộng điểm trần từ 1 Power Tower.
        /// </summary>
        public void RegisterBonusSource(int sourceId, int bonusAmount)
        {
            if (bonusAmount <= 0) return;
            _bonusSources[sourceId] = bonusAmount;
            Recalculate();
        }

        /// <summary>
        /// Gỡ bỏ điểm cộng khi Power Tower bị phá hủy hoặc tháo dỡ.
        /// </summary>
        public void UnregisterBonusSource(int sourceId)
        {
            if (_bonusSources.Remove(sourceId))
            {
                Recalculate();
            }
        }

        // ==================== ĐĂNG KÝ / GỠ BỎ ĐIỂM TỪ THÁP TẤN CÔNG ====================

        /// <summary>
        /// Ghi nhận điểm tiêu tốn của 1 Tháp Điện hoặc Pháo AoE đang đứng trên bản đồ.
        /// </summary>
        public void RegisterUsedSource(int sourceId, int cost)
        {
            if (cost <= 0) return;
            _usedSources[sourceId] = cost;
            Recalculate();
        }

        /// <summary>
        /// Trả lại điểm khi Tháp Điện hoặc Pháo AoE bị phá hủy hoặc tháo dỡ.
        /// </summary>
        public void UnregisterUsedSource(int sourceId)
        {
            if (_usedSources.Remove(sourceId))
            {
                Recalculate();
            }
        }

        /// <summary>
        /// Tính lại tổng BonusCap và UsedCap từ 2 bảng lưu trữ rồi báo cho người nghe (UI/Log).
        /// </summary>
        private void Recalculate()
        {
            int totalBonus = 0;
            foreach (int val in _bonusSources.Values)
                totalBonus += val;

            int totalUsed = 0;
            foreach (int val in _usedSources.Values)
                totalUsed += val;

            BonusCap = totalBonus;
            UsedCap = totalUsed;

            OnDefenseCapChanged?.Invoke(UsedCap, MaxCap);
        }
    }
}