using UnityEngine;

namespace SurvivalGame.Data
{
    public enum PetType
    {
        Mechanic,   // Thợ máy: tự động sửa công trình mất máu
        Combat,     // Chiến đấu: lao vào cắn Zombie hỗ trợ
        Collector,  // Thu thập: hút vật phẩm rơi từ xa về cho Player
        Support     // Hỗ trợ: sưởi ấm ban đêm & hồi nhẹ HP cho Player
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

        [Header("Mở khóa bằng điểm SP")]
        [Min(0)] public int unlockSpCost = 50;

        [Header("Di chuyển & Khoảng cách bám theo Player")]
        [Min(0.5f)] public float moveSpeed = 5.5f;
        [Min(0.5f)] public float followDistance = 1.4f;
        [Min(3f)] public float maxLeashDistance = 10f;

        [Header("Thông số Kỹ năng (Zero-Hardcode)")]
        [Min(1f)] public float scanRadius = 7f;
        [Min(0.3f)] public float actionRange = 1.1f;
        [Min(0.2f)] public float skillCooldown = 2f;
        [Min(0f)] public float skillPower = 15f;
        public bool providesNightWarmth;
    }
}