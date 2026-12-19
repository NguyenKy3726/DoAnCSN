using UnityEngine;

namespace SurvivalGame.Data
{
    public enum AnimalTemperament
    {
        Passive,    // Hiền lành (Gà, Thỏ): bị đánh lập tức chạy trốn
        Neutral,    // Trung lập (Hươu, Lợn rừng): chỉ tấn công trả đũa khi bị đánh
        Aggressive  // Hung dữ (Sói, Gấu): chủ động rượt đuổi khi Player vào tầm phát hiện
    }

    [CreateAssetMenu(fileName = "NewAnimalData", menuName = "SurvivalGame/Data/Animal Data")]
    public class AnimalDataSO : ScriptableObject
    {
        [Header("Định danh & Tính cách (FS-20 / FS-21)")]
        public string animalId;
        public string displayName;
        public AnimalTemperament temperament = AnimalTemperament.Passive;
        public Sprite icon;

        [Header("Chỉ số Sinh tồn & Chiến đấu (Zero-Hardcode)")]
        [Min(1f)] public float maxHP = 60f;
        [Min(0.2f)] public float walkSpeed = 1.6f;
        [Min(0.5f)] public float runSpeed = 3.6f;
        [Min(0f)] public float attackDamage = 10f;
        [Min(0.4f)] public float attackRange = 1.1f;
        [Min(0.2f)] public float attackCooldown = 1.2f;

        [Header("Phạm vi AI (Đi lang thang / Trốn chạy / Truy đuổi)")]
        [Min(1f)] public float wanderRadius = 4f;
        [Min(1f)] public float wanderInterval = 3.5f;
        [Min(1f)] public float detectRange = 5.5f;
        [Min(2f)] public float maxChaseRange = 10f;
        [Min(0.5f)] public float fleeDuration = 4f;

        [Header("Chiến lợi phẩm rơi khi bị hạ gục (FS-20)")]
        public ItemDataSO meatDropItem;
        [Min(0)] public int meatDropAmount = 1;
        public ItemDataSO leatherDropItem;
        [Min(0)] public int leatherDropAmount = 0;
        public ItemDataSO boneDropItem;
        [Min(0)] public int boneDropAmount = 1; // Nhỏ (Gà/Thỏ): 1 Bone; Lớn (Hươu/Lợn/Sói/Gấu): 2 Bone
    }
}