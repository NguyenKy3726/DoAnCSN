using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour, IPlayerEntity
    {
        [Header("Dữ liệu & Tham chiếu")]
        [SerializeField] private EntityStatsSO _stats;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Transform _leftHand;
        [SerializeField] private Transform _rightHand;
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private SpriteRenderer _hatRenderer;
        [SerializeField] private Camera _mainCamera;

        [Header("Phản hồi thị giác khi Choáng (Đi chậm & đánh chậm 40%)")]
        [SerializeField] private Color _stunBodyTint = new Color(0.62f, 0.95f, 0.55f, 1f);

        [Header("Phản hồi thị giác khi Bị đánh / Mất HP")]
        [SerializeField] private Color _hurtFlashColor = new Color(1f, 0.24f, 0.24f, 1f);
        [SerializeField] private float _hurtFlashDuration = 0.22f;
        [SerializeField] private float _hurtJoltDistance = 0.11f;

        [Header("Trạng thái Runtime (Chỉ đọc)")]
        [SerializeField] private float _stunTimer;
        [SerializeField] private float _bonusMoveSpeed;
        [SerializeField] private bool _isConstructingWave;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private bool _isMovementLocked;

        private Vector3 _leftHandRestPos;
        private Vector3 _rightHandRestPos;
        private bool _hasLeftHand;
        private bool _hasRightHand;
        private float _constructWavePhase;
        private Vector3 _constructTargetWorldPos;
        private Color _originalBodyColor = Color.white;
        private Color _originalLeftHandColor = Color.white;
        private Color _originalRightHandColor = Color.white;
        private SpriteRenderer _leftHandRenderer;
        private SpriteRenderer _rightHandRenderer;
        private bool _hasBodyRenderer;
        private bool _wasStunnedVisual;

        private float _hurtFlashTimer;
        private Vector2 _hurtRecoilWorldDir;
        private float _hurtRecoilStrength = 1f;

        public Vector2 FacingDirection { get; private set; } = Vector2.up;
        public bool IsStunned => _stunTimer > 0f;
        public float RemainingStunTime => Mathf.Max(0f, _stunTimer);
        public bool IsMovementLocked => _isMovementLocked;

        /// <summary>
        /// Hệ số tốc độ hành động (bình thường = 1.0; khi bị Choáng giảm stunSlowPercent = 40% -> còn 0.60).
        /// Áp dụng đồng nhất cho tốc độ di chuyển, tốc độ vung đánh, tốc độ tương tác lặp và tốc độ giữ chuột đặt công trình.
        /// </summary>
        public float ActionSpeedMultiplier
        {
            get
            {
                if (!IsStunned) return 1f;
                float slowPct = _worldConfig != null ? Mathf.Clamp(_worldConfig.stunSlowPercent, 0.05f, 0.85f) : 0.40f;
                return Mathf.Clamp(1f - slowPct, 0.15f, 1f);
            }
        }

        public float EffectiveMoveSpeed => ((_stats != null ? _stats.moveSpeed : 4f) + _bonusMoveSpeed) * ActionSpeedMultiplier;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_mainCamera == null) _mainCamera = Camera.main;

            CacheHandAndBodyReferences();
        }

        private void OnEnable()
        {
            NightLightRegistry.RegisterPlayer(transform);
        }

        private void OnDisable()
        {
            NightLightRegistry.UnregisterPlayer(transform);
            ResetConstructWaveImmediate();
            ResetHurtVisualImmediate();
            RestoreBodyColorIfNeeded();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - dt);
            }

            UpdateStunAndHurtVisuals(dt);

            // Chỉ khóa cứng khi đang ở trạng thái đặc biệt (VD: ẩn vào Nhà vệ sinh 1s).
            // Khi bị Choáng (IsStunned), nhân vật VẪN di chuyển, đánh & tương tác được nhưng giảm 40% tốc độ.
            if (_isMovementLocked)
            {
                _moveInput = Vector2.zero;
                if (_isConstructingWave)
                    ResetConstructWaveImmediate();
                return;
            }

            ReadMoveInput();

            if (_isConstructingWave)
            {
                RotateVisualTowardWorldPoint(_constructTargetWorldPos);
                AnimateBuildingHandsWave(Time.deltaTime);
            }
            else
            {
                RotateVisualTowardMouse();
            }
        }

        private void FixedUpdate()
        {
            if (_isMovementLocked)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.linearVelocity = _moveInput.normalized * EffectiveMoveSpeed;
        }

        public void SetBonusMoveSpeed(float bonusSpeed)
        {
            _bonusMoveSpeed = Mathf.Max(0f, bonusSpeed);
        }

        /// <summary>
        /// Áp dụng ngoại hình Nhân vật (màu trang phục thân, màu hai bàn tay và lớp Mũ phụ kiện trên đầu).
        /// </summary>
        public void ApplyCharacterProfile(CharacterDataSO character)
        {
            if (character == null) return;
            CacheHandAndBodyReferences();

            if (_hasBodyRenderer && _bodyRenderer != null)
            {
                if (character.inGameBodySprite != null)
                    _bodyRenderer.sprite = character.inGameBodySprite;

                _originalBodyColor = character.bodyTint;
                if (!IsStunned)
                    _bodyRenderer.color = _originalBodyColor;
            }

            if (_leftHand != null && _leftHand.TryGetComponent(out SpriteRenderer leftSr))
            {
                _leftHandRenderer = leftSr;
                _originalLeftHandColor = character.handTint;
                if (_hurtFlashTimer <= 0f) leftSr.color = character.handTint;
            }

            if (_rightHand != null && _rightHand.TryGetComponent(out SpriteRenderer rightSr))
            {
                _rightHandRenderer = rightSr;
                _originalRightHandColor = character.handTint;
                if (_hurtFlashTimer <= 0f) rightSr.color = character.handTint;
            }

            EnsureHatRenderer();
            if (_hatRenderer != null)
            {
                _hatRenderer.sprite = character.hatAccessorySprite;
                _hatRenderer.color = Color.white;
                _hatRenderer.enabled = character.hatAccessorySprite != null;
                _hatRenderer.transform.localPosition = new Vector3(character.hatLocalOffset.x, character.hatLocalOffset.y, 0f);
                float s = Mathf.Max(0.2f, character.hatLocalScale);
                _hatRenderer.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetMovementLocked(bool locked)
        {
            _isMovementLocked = locked;
            if (_isMovementLocked)
            {
                _moveInput = Vector2.zero;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                ResetConstructWaveImmediate();
            }
        }

        public void ApplyStun(float durationSeconds)
        {
            if (durationSeconds <= 0f) return;

            _stunTimer = Mathf.Max(_stunTimer, durationSeconds);
            UpdateStunAndHurtVisuals(0f);
            GameEvents.RaisePlayerStunned(_stunTimer);
        }

        /// <summary>
        /// Kích hoạt nháy đỏ toàn thân + hai bàn tay và giật nảy nhẹ khi người chơi bị mất HP.
        /// </summary>
        public void PlayHurtFeedback(Vector2 hitRecoilWorldDir, float severity01 = 1f)
        {
            CacheHandAndBodyReferences();
            _hurtFlashTimer = Mathf.Max(0.08f, _hurtFlashDuration);
            _hurtRecoilWorldDir = hitRecoilWorldDir.sqrMagnitude > 0.001f ? hitRecoilWorldDir.normalized : Vector2.zero;
            _hurtRecoilStrength = Mathf.Clamp(severity01, 0.45f, 1.35f);
            UpdateStunAndHurtVisuals(0f);
        }

        /// <summary>
        /// Bật/tắt hiệu ứng 2 tay nhân vật vẩy lắp ráp hướng về ô lưới đang nhấn giữ xây dựng.
        /// </summary>
        public void SetBuildingConstructWave(bool active, Vector3 targetWorldPos)
        {
            if (!active)
            {
                ResetConstructWaveImmediate();
                return;
            }

            if (!_hasLeftHand && !_hasRightHand)
                CacheHandAndBodyReferences();

            if (!_isConstructingWave)
                _constructWavePhase = 0f;

            _isConstructingWave = true;
            _constructTargetWorldPos = targetWorldPos;
        }

        private void CacheHandAndBodyReferences()
        {
            if (_visualRoot != null)
            {
                if (_leftHand == null) _leftHand = _visualRoot.Find("LeftHand");
                if (_rightHand == null) _rightHand = _visualRoot.Find("RightHand");

                if (_bodyRenderer == null)
                {
                    Transform bodyTr = _visualRoot.Find("BodyVisual");
                    if (bodyTr != null) bodyTr.TryGetComponent(out _bodyRenderer);
                }
            }

            _hasLeftHand = _leftHand != null;
            _hasRightHand = _rightHand != null;
            _hasBodyRenderer = _bodyRenderer != null;

            if (_hasLeftHand)
            {
                _leftHandRestPos = _leftHand.localPosition;
                if (_leftHandRenderer == null && _leftHand.TryGetComponent(out _leftHandRenderer))
                    _originalLeftHandColor = _leftHandRenderer.color;
            }
            if (_hasRightHand)
            {
                _rightHandRestPos = _rightHand.localPosition;
                if (_rightHandRenderer == null && _rightHand.TryGetComponent(out _rightHandRenderer))
                    _originalRightHandColor = _rightHandRenderer.color;
            }
            if (_hasBodyRenderer) _originalBodyColor = _bodyRenderer.color;
            EnsureHatRenderer();
        }

        private void EnsureHatRenderer()
        {
            if (_hatRenderer != null || _visualRoot == null) return;

            Transform hatTr = _visualRoot.Find("HatVisual");
            if (hatTr == null)
            {
                GameObject hatObj = new GameObject("HatVisual");
                hatTr = hatObj.transform;
                hatTr.SetParent(_visualRoot, false);
                hatTr.localPosition = Vector3.zero;
                hatTr.localRotation = Quaternion.identity;
                hatTr.localScale = Vector3.one;
            }

            if (!hatTr.TryGetComponent(out _hatRenderer))
                _hatRenderer = hatTr.gameObject.AddComponent<SpriteRenderer>();

            if (_bodyRenderer != null)
            {
                _hatRenderer.sortingLayerID = _bodyRenderer.sortingLayerID;
                _hatRenderer.sortingOrder = _bodyRenderer.sortingOrder + 2;
                if (_bodyRenderer.sharedMaterial != null)
                    _hatRenderer.sharedMaterial = _bodyRenderer.sharedMaterial;
            }
        }

        private void UpdateStunAndHurtVisuals(float dt)
        {
            Color targetBaseBody = _originalBodyColor;
            if (IsStunned)
            {
                _wasStunnedVisual = true;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                targetBaseBody = Color.Lerp(_originalBodyColor, _stunBodyTint, 0.45f + 0.35f * pulse);
            }
            else if (_wasStunnedVisual)
            {
                _wasStunnedVisual = false;
            }

            if (_hurtFlashTimer > 0f)
            {
                _hurtFlashTimer = Mathf.Max(0f, _hurtFlashTimer - dt);
                float norm = Mathf.Clamp01(_hurtFlashTimer / Mathf.Max(0.01f, _hurtFlashDuration));
                float flashWeight = Mathf.Sin(norm * Mathf.PI * 0.5f);

                if (_hasBodyRenderer && _bodyRenderer != null)
                    _bodyRenderer.color = Color.Lerp(targetBaseBody, _hurtFlashColor, flashWeight);

                if (_leftHandRenderer != null)
                    _leftHandRenderer.color = Color.Lerp(_originalLeftHandColor, _hurtFlashColor, flashWeight * 0.9f);

                if (_rightHandRenderer != null)
                    _rightHandRenderer.color = Color.Lerp(_originalRightHandColor, _hurtFlashColor, flashWeight * 0.9f);

                if (_visualRoot != null)
                {
                    float joltCurve = Mathf.Sin(norm * Mathf.PI);
                    Vector3 worldOffset = (Vector3)(_hurtRecoilWorldDir * (_hurtJoltDistance * _hurtRecoilStrength * joltCurve));
                    _visualRoot.localPosition = worldOffset;

                    float squash = 1f + 0.10f * _hurtRecoilStrength * joltCurve;
                    float invSquash = 1f - 0.08f * _hurtRecoilStrength * joltCurve;
                    _visualRoot.localScale = new Vector3(squash, invSquash, 1f);
                }

                if (_hurtFlashTimer <= 0f)
                {
                    ResetHurtVisualImmediate();
                    if (_hasBodyRenderer && _bodyRenderer != null)
                        _bodyRenderer.color = targetBaseBody;
                }
            }
            else
            {
                if (_hasBodyRenderer && _bodyRenderer != null && _bodyRenderer.color != targetBaseBody)
                    _bodyRenderer.color = targetBaseBody;
            }
        }

        private void ResetHurtVisualImmediate()
        {
            _hurtFlashTimer = 0f;
            if (_leftHandRenderer != null)
                _leftHandRenderer.color = _originalLeftHandColor;
            if (_rightHandRenderer != null)
                _rightHandRenderer.color = _originalRightHandColor;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = Vector3.one;
            }
        }

        private void RestoreBodyColorIfNeeded()
        {
            _wasStunnedVisual = false;
            if (_hasBodyRenderer && _bodyRenderer != null)
                _bodyRenderer.color = _originalBodyColor;
        }

        private void AnimateBuildingHandsWave(float deltaTime)
        {
            float baseFreq = _worldConfig != null ? Mathf.Max(2f, _worldConfig.buildHandWaveFrequency) : 14f;
            float freq = baseFreq * ActionSpeedMultiplier;
            float amp = _worldConfig != null ? Mathf.Max(0.02f, _worldConfig.buildHandWaveAmplitude) : 0.14f;

            _constructWavePhase += deltaTime * freq;
            float forwardWave = Mathf.Sin(_constructWavePhase) * amp;
            float sideWave = Mathf.Cos(_constructWavePhase * 2f) * (amp * 0.4f);

            if (_hasLeftHand && _leftHand != null)
                _leftHand.localPosition = _leftHandRestPos + new Vector3(sideWave, forwardWave, 0f);

            if (_hasRightHand && _rightHand != null)
                _rightHand.localPosition = _rightHandRestPos + new Vector3(-sideWave, -forwardWave, 0f);
        }

        private void ResetConstructWaveImmediate()
        {
            if (!_isConstructingWave) return;
            _isConstructingWave = false;

            if (_hasLeftHand && _leftHand != null)
                _leftHand.localPosition = _leftHandRestPos;

            if (_hasRightHand && _rightHand != null)
                _rightHand.localPosition = _rightHandRestPos;
        }

        private void ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            _moveInput = new Vector2(x, y);
        }

        private void RotateVisualTowardMouse()
        {
            if (_visualRoot == null || _mainCamera == null || Mouse.current == null) return;

            Vector2 mouseScreen = Mouse.current.position.ReadValue();
            Vector3 mouseWorld = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_mainCamera.transform.position.z));
            RotateVisualTowardWorldPoint(mouseWorld);
        }

        private void RotateVisualTowardWorldPoint(Vector3 worldPoint)
        {
            if (_visualRoot == null) return;

            Vector2 dir = (Vector2)worldPoint - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                FacingDirection = dir.normalized;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                _visualRoot.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}