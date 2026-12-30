using UnityEngine;

namespace SurvivalGame.Data
{
    /// <summary>
    /// Dữ liệu Flyweight (Zero-Hardcode) cho từng Nhân vật có thể chơi.
    /// Lưu đầy đủ ngoại hình (màu trang phục, Sprite xem trước, phụ kiện Mũ trên đầu)
    /// và các chỉ số nội tại cộng dồn sạch cùng Áo giáp / Giày trong trận.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterData", menuName = "SurvivalGame/Data/Character Data")]
    public class CharacterDataSO : ScriptableObject
    {
        [Header("Định danh & Mở khóa")]
        public string characterId;
        public string displayName;
        public bool isDefaultUnlocked;

        [Header("Ngoại hình Sảnh chờ & Trong trận (Chuẩn bị sẵn cho Bước 13.1 Chibi Art)")]
        public Sprite previewSprite;
        public Sprite inGameBodySprite;
        public Color bodyTint = Color.white;
        public Color handTint = new Color(0.96f, 0.80f, 0.66f, 1f);
        public Sprite hatAccessorySprite;
        public Vector2 hatLocalOffset = Vector2.zero;
        [Min(0.2f)] public float hatLocalScale = 1f;

        [Header("Nội tại Sinh tồn & Chiến đấu (Zero-Hardcode)")]
        public float bonusMaxHP;
        public float bonusMeleeStrength;
        public float bonusMoveSpeed;
        [Range(0.2f, 2f)] public float hungerThirstDrainMultiplier = 1f;
        [Range(0.2f, 2f)] public float nightTempDrainMultiplier = 1f;
        [Range(0.5f, 2.5f)] public float buildSpeedMultiplier = 1f;
        [Range(0.5f, 2.5f)] public float resourceMiningDamageMultiplier = 1f;

        [Header("Chuỗi hiển thị trong Viên thuốc Chỉ số (Sảnh chọn Hàng ngang)")]
        [TextArea(2, 3)] public string statPillSummary;
    }
}

