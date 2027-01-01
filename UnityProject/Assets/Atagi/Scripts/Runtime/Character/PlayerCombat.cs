using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Удар рукой по ЛКМ: дергает триггер <c>Attack</c> в Animator.
    /// Клип удара (Mixamo «Hook Punch») назначается автоматически в
    /// Atagi → 2, если в папке персонажа есть FBX со словом punch/hook/attack.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private string attackTrigger = "Attack";
        [Tooltip("Минимальный интервал между ударами, сек.")]
        [SerializeField] private float cooldown = 0.6f;
        [Tooltip("Сколько секунд персонаж считается «в ударе» (для будущих проверок попадания).")]
        [SerializeField] private float actionTime = 0.35f;

        private Animator _animator;
        private int _triggerHash;
        private float _nextAttackTime;
        private float _actionUntil;

        public bool IsAttacking { get { return Time.time < _actionUntil; } }

        private void Awake()
        {
            if (input == null)
                input = GetComponent<PlayerInputReader>();

            if (motor == null)
                motor = GetComponent<PlayerMotor>();

            _triggerHash = Animator.StringToHash(attackTrigger);
        }

        private void Update()
        {
            if (input == null || !input.IsEnabled || !input.AttackPressed)
                return;

            if (Time.time < _nextAttackTime)
                return;

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();

            if (_animator == null || _animator.runtimeAnimatorController == null)
                return;

            _animator.applyRootMotion = false;
            _animator.SetTrigger(_triggerHash);

            _nextAttackTime = Time.time + Mathf.Max(0.1f, cooldown);
            _actionUntil = Time.time + Mathf.Max(0.05f, actionTime);
        }
    }
}
