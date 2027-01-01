using System;
using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Контроллер персонажа (третье лицо) на CharacterController:
    /// ходьба, бег, прыжок, coyote-time, jump-buffer, разворот по движению
    /// и прокидывание параметров в Animator (Humanoid).
    ///
    /// Работает и без Animator'а (пока не подключён риг Mixamo/Unity) —
    /// это позволяет тестировать спавн и управление на «Рыжике» из примитивов.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Animator animator;

        [Header("Скорости, м/с")]
        [SerializeField] private float walkSpeed = 2.0f;
        [SerializeField] private float runSpeed = 4.6f;
        [SerializeField] private float slowWalkSpeed = 1.1f;
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float deceleration = 26f;
        [SerializeField] private float airControl = 0.35f;
        [SerializeField] private float rotationSpeed = 14f;

        [Header("Прыжок и гравитация")]
        [SerializeField] private float jumpHeight = 1.05f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Параметры Animator")]
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string groundedParameter = "Grounded";
        [SerializeField] private string jumpParameter = "Jump";
        [SerializeField] private string motionSpeedParameter = "MotionSpeed";

        private CharacterController _controller;
        private Vector3 _planarVelocity;
        private Vector3 _lastPosition;
        private float _verticalVelocity;
        private float _lastVerticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _wasGrounded = true;
        private bool _jumpRequested;

        private int _speedHash;
        private int _groundedHash;
        private int _jumpHash;
        private int _motionSpeedHash;
        private bool _animatorReady;

        /// <summary>Скорость по горизонтали, м/с.</summary>
        public float PlanarSpeed => new Vector2(_planarVelocity.x, _planarVelocity.z).magnitude;

        /// <summary>Нормированная скорость 0..1 (для анимаций и шагов).</summary>
        public float Speed01 => Mathf.Clamp01(PlanarSpeed / Mathf.Max(0.01f, runSpeed));

        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsSprinting => PlanarSpeed > walkSpeed + 0.2f;
        public Vector3 Velocity => _planarVelocity + Vector3.up * _verticalVelocity;
        public float LastLandingImpact { get; private set; }

        /// <summary>Пройденная по горизонтали дистанция за кадр (для синхронизации шагов).</summary>
        public float HorizontalDistanceThisFrame { get; private set; }

        public event Action Jumped;
        public event Action<float> Landed;

        public Transform CameraTransform
        {
            get { return cameraTransform; }
            set { cameraTransform = value; }
        }

        public void SetInput(PlayerInputReader reader) => input = reader;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (input == null)
                input = GetComponent<PlayerInputReader>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _speedHash = Animator.StringToHash(speedParameter);
            _groundedHash = Animator.StringToHash(groundedParameter);
            _jumpHash = Animator.StringToHash(jumpParameter);
            _motionSpeedHash = Animator.StringToHash(motionSpeedParameter);

            _animatorReady = animator != null && animator.runtimeAnimatorController != null;

            _lastPosition = transform.position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            // Модель может появиться позже (PlayerView подставляет FBX уже после Awake).
            if (!_animatorReady)
                TryResolveAnimator();

            bool grounded = IsGrounded;

            // --- Таймеры прыжка ---
            _coyoteTimer = grounded ? coyoteTime : Mathf.Max(0f, _coyoteTimer - dt);
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

            if (input != null && input.IsEnabled && input.JumpPressed)
                _jumpBufferTimer = jumpBufferTime;

            // --- Желаемое направление (относительно камеры) ---
            Vector3 wish = Vector3.zero;
            Vector2 moveInput = input != null && input.IsEnabled ? input.Move : Vector2.zero;

            if (moveInput.sqrMagnitude > 0.0001f)
            {
                Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    forward = transform.forward;

                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward);

                wish = forward * moveInput.y + right * moveInput.x;
                if (wish.sqrMagnitude > 1f)
                    wish.Normalize();
            }

            // --- Целевая скорость ---
            float targetSpeed = 0f;
            if (moveInput.sqrMagnitude > 0.0001f)
            {
                targetSpeed = walkSpeed;

                if (input != null && input.SprintHeld)
                    targetSpeed = runSpeed;
                else if (input != null && input.WalkHeld)
                    targetSpeed = slowWalkSpeed;
            }

            Vector3 targetPlanar = wish * targetSpeed;
            float rate = targetPlanar.sqrMagnitude > _planarVelocity.sqrMagnitude ? acceleration : deceleration;

            if (!grounded)
                rate *= Mathf.Clamp01(airControl);

            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetPlanar, rate * dt);

            // --- Разворот персонажа по движению ---
            if (wish.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-rotationSpeed * dt));
            }

            // --- Прыжок ---
            _jumpRequested = _jumpBufferTimer > 0f && _coyoteTimer > 0f;

            if (_jumpRequested)
            {
                _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * Mathf.Abs(gravity));
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _jumpRequested = false;

                RaiseJumped();
            }
            else if (grounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = -2f; // прижимаем к земле на склонах и ступеньках
            }
            else
            {
                _verticalVelocity += gravity * dt;
            }

            _lastVerticalVelocity = _verticalVelocity;

            // --- Перемещение ---
            Vector3 motion = (_planarVelocity + Vector3.up * _verticalVelocity) * dt;
            _controller.Move(motion);

            Vector3 position = transform.position;
            Vector3 delta = position - _lastPosition;
            delta.y = 0f;
            HorizontalDistanceThisFrame = delta.magnitude;
            _lastPosition = position;

            // --- Приземление ---
            if (!_wasGrounded && IsGrounded)
            {
                LastLandingImpact = Mathf.Abs(_lastVerticalVelocity);
                Action<float> landed = Landed;
                if (landed != null)
                    landed(LastLandingImpact);

                _planarVelocity *= 0.94f;
            }

            _wasGrounded = IsGrounded;

            UpdateAnimator();
        }

        /// <summary>
        /// Повторная попытка найти Animator: модель «Рыжика» подставляется из PlayerView
        /// уже после Awake, поэтому ищем до первого успеха.
        /// </summary>
        private void TryResolveAnimator()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            animator.applyRootMotion = false;
            _animatorReady = true;
        }

        private void UpdateAnimator()
        {
            if (!_animatorReady)
                return;

            animator.SetFloat(_speedHash, Speed01, 0.08f, Time.deltaTime);
            animator.SetBool(_groundedHash, IsGrounded);
            animator.SetFloat(_motionSpeedHash, Mathf.Max(0.35f, Speed01), 0.08f, Time.deltaTime);

            // Компенсация скорости проигрывания: если в наборе нет отдельного клипа шага,
            // беговой клип замедляется на малой скорости — ноги перестают «скользить».
            animator.speed = Mathf.Lerp(0.62f, 1.05f, Speed01);
        }

        private void RaiseJumped()
        {
            if (_animatorReady)
                animator.SetTrigger(_jumpHash);

            Action jumped = Jumped;
            if (jumped != null)
                jumped();
        }

        /// <summary>Телепорт (используется спавном и будущим транспортом/телепортами станций).</summary>
        public void Teleport(Vector3 position, Quaternion rotation, bool resetVelocity = true)
        {
            if (_controller == null)
                _controller = GetComponent<CharacterController>();

            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;

            transform.SetPositionAndRotation(position, rotation);

            _controller.enabled = wasEnabled;
            _lastPosition = position;

            if (resetVelocity)
            {
                _planarVelocity = Vector3.zero;
                _verticalVelocity = -2f;
            }
        }

        /// <summary>Мгновенная остановка (на время диалогов/меню).</summary>
        public void Stop()
        {
            _planarVelocity = Vector3.zero;
            if (_animatorReady)
                animator.SetFloat(_speedHash, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.25f);
        }
    }
}
