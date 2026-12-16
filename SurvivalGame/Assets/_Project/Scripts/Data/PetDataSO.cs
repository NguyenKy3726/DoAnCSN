using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    public enum PetType
    {
        Miner,      // Thú Khai Thác (FS-25): Bắt chước đào cùng điểm tài nguyên Player đang đập
        Lucky,      // Thú May Mắn (FS-26): Định kỳ làm rơi gói vật phẩm ngẫu nhiên ra đất
        Mechanic,   // Thú Thợ Máy (FS-27): Tự động sửa công trình bị hư hại (+5% MaxHP / 1.5s)
        Combat,     // Thú Vệ Sĩ (FS-28): Hộ tống & tấn công Zombie trong tầm bảo vệ
        Collector,  // Giữ tương thích enum cũ
        Support     // Giữ tương thích enum cũ
    }

    [CreateAssetMenu(fileName = "NewPetData", menuName = "SurvivalGame/Data/Pet Data")]
    public class PetDataSO : ScriptableObject
    {
        [Header("Định danh & Hiển thị")]
        public string petId;
        public string displayName;
        public PetType petType;
        public Sprite icon;
        public GameObject prefab;
        [TextArea(2, 3)] public string description;

        [Header("Mở khóa bằng điểm SP (Chỉ mua & chọn ở Sảnh chờ)")]
        [Min(0)] public int unlockSpCost = 1000;

        [Header("Di chuyển & Bám chủ (1.5m - 3m, đuổi khi > 10m)")]
        [Min(0.5f)] public float moveSpeed = 3.2f;
        [Min(1f)] public float catchUpSpeed = 4.5f;
        [Min(0.5f)] public float followMinDistance = 1.5f;
        [Min(1f)] public float followMaxDistance = 3.0f;
        [Min(3f)] public float maxLeashDistance = 10f;

        [Header("Thông số Kỹ năng (Zero-Hardcode)")]
        [Min(1f)] public float scanRadius = 6f;
        [Min(0.3f)] public float actionRange = 1.1f;
        [Min(0.2f)] public float skillCooldown = 1.5f;
        [Min(0f)] public float skillPower = 20f;
        public bool providesNightWarmth;

        [Header("Vật phẩm rơi ngẫu nhiên (Dành cho Thú May Mắn)")]
        public GameObject luckyDropItemPrefab;
        public List<ItemDataSO> luckyDropPool = new List<ItemDataSO>();
    }
}