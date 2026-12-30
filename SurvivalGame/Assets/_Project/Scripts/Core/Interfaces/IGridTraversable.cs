using UnityEngine;

namespace SurvivalGame.Core
{
    /// <summary>
    /// Hợp đồng nhẹ giúp dịch vụ lưới nền (GridSystem) kiểm tra vật cản cho phép Player đi xuyên
    /// và hướng nhìn của Player mà tuyệt đối không cần phụ thuộc ngược vào tầng Gameplay.
    /// </summary>
    public interface IPlayerPassableObstacle
    {
        bool AllowsPlayerPassThrough { get; }
    }

    public interface IPlayerEntity
    {
        Vector2 FacingDirection { get; }
    }
}

