using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Player
{
    public class CombatSwing : MonoBehaviour
    {
        [Header("Dữ liệu & Tham chiếu")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private EquipmentDataSO _equippedTool; // Để trống = Tay không (Unarmed)
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Transform _rightHand;

        [Header("Vùng quét đánh phía trước")]
        [SerializeField] private float _attackOffset = 0.85f;
        [SerializeField] private float _attackRadius = 0.7f;

        private float _cooldownTimer;
        private Vector3 _rightHandRestPos;
        private Coroutine _swingAnimRoutine;

        private void Awake()
        {
            if (_rightHand != null) _rightHandRestPos = _rightHand.localPosition;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            if (Mouse.current != null && Mouse.current.leftButton.isPressed && _cooldownTimer <= 0f)
            {
                PerformSwing();
            }
        }

        private void PerformSwing()
        {
            float cooldown = _equippedTool != null
                ? _equippedTool.cooldown
                : (_worldConfig != null ? _worldConfig.swingCooldown : 0.5f);
            _cooldownTimer = cooldown;

            if (_rightHand != null)
            {
                if (_swingAnimRoutine != null) StopCoroutine(_swingAnimRoutine);
                _swingAnimRoutine = StartCoroutine(SwingHandAnimation());
            }

            Vector2 forward = _visualRoot != null ? (Vector2)_visualRoot.up : Vector2.up;
            Vector2 hitCenter = (Vector2)transform.position + forward * _attackOffset;

            float baseStr = _worldConfig != null ? _worldConfig.playerBaseStrength : 20f;
            float toolBonus = _equippedTool != null ? _equippedTool.powerOrDefense : 0f;
            ToolType toolType = _equippedTool != null ? _equippedTool.toolType : ToolType.Unarmed;

            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, _attackRadius);
            foreach (Collider2D col in hits)
            {
                if (col.gameObject == gameObject) continue;
                if (col.TryGetComponent(out IDamageable target))
                {
                    var info = new DamageInfo(baseStr + toolBonus, toolType, gameObject, true, hitCenter);
                    target.TakeDamage(info);
                }
            }
        }

        private IEnumerator SwingHandAnimation()
        {
            Vector3 punchPos = _rightHandRestPos + new Vector3(0f, 0.25f, 0f);
            float halfDur = 0.075f; // Tổng hoạt ảnh giật tay ~0.15s

            float t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                _rightHand.localPosition = Vector3.Lerp(_rightHandRestPos, punchPos, t / halfDur);
                yield return null;
            }

            t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                _rightHand.localPosition = Vector3.Lerp(punchPos, _rightHandRestPos, t / halfDur);
                yield return null;
            }

            _rightHand.localPosition = _rightHandRestPos;
        }
    }
}