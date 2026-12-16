using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Data
{
    [CreateAssetMenu(fileName = "NewEntityStats", menuName = "SurvivalGame/Data/Entity Stats")]
    public class EntityStatsSO : ScriptableObject
    {
        [Header("Định danh & Phe")]
        public string entityId;
        public string displayName;
        public Faction faction;
        public bool isImmortal; // True cho 4 Thú cưng

        [Header("Chỉ số Chiến đấu & Di chuyển")]
        public float maxHP = 150f;
        public float moveSpeed = 4f;
        public float catchUpSpeed = 4.5f; // Tốc độ Pet đuổi theo khi cách chủ > 10m
        public float attackDamage = 20f;
        public float attackRange = 1.2f;
        public float attackCooldown = 0.5f;

        [Header("Tầm AI & Bám chủ")]
        public float aggroRange = 6f;
        public float followMinDistance = 1.5f;
        public float followMaxDistance = 3f;
        public float teleportOrCatchUpDistance = 10f;

        [Header("Vật phẩm rơi & Thưởng SP khi hạ gục")]
        public ItemDataSO dropItem;
        public int dropAmount = 1;
        public int boneDropAmount; // Động vật nhỏ: 1, lớn: 2, Zombie: 0
        [Min(0)] public int spReward = 15; // [MỚI 11.5] Điểm SP cộng vào ví khi tiêu diệt thực thể này

        [Header("Né vật cản (Steering AI)")]
        [Min(0.2f)] public float obstacleCheckDistance = 1.25f;
        [Min(0.1f)] public float obstacleCheckRadius = 0.4f;
        [Min(0.1f)] public float avoidDirectionLockSeconds = 0.45f;
    }
}