using TMPro;
using UnityEngine;
using SasTeam.UI;
using SasTeam.Characters;
using SasTeam.Core;

namespace SasTeam.Gym
{
    /// <summary>
    /// Управление тренером: WASD — движение, мышь — камера, Shift — быстрее, E — взаимодействие.
    /// Использует старый Input Manager (Horizontal/Vertical — это WASD и стрелки).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(CharacterRig))]
    public class TrainerController : MonoBehaviour
    {
        public static TrainerController Instance { get; private set; }

        [SerializeField] private float walkSpeed = 3.0f;
        [SerializeField] private float runSpeed = 5.0f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float interactRange = 2.4f;

        private CharacterController controller;
        private CharacterRig rig;
        private Transform pivot;
        private float yaw;
        private float pitch = 8f;
        private float verticalVelocity;
        private bool inputBlocked;
        private bool cursorLocked = true;
        private TextMeshProUGUI prompt;

        /// <summary>Ближайший объект, с которым можно взаимодействовать.</summary>
        public Interactable Nearest { get; private set; }

        /// <summary>Тренер может двигаться (не в катсцене, не в тренировке, не в меню).</summary>
        public bool IsControllable => !inputBlocked && !(GameManager.Instance != null && GameManager.Instance.ControlLocked)
            && !(GameManager.Instance != null && GameManager.Instance.IsPaused) && !(GameManager.Instance != null && GameManager.Instance.IsComputerOpen);

        private void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            rig = GetComponent<CharacterRig>();
            yaw = transform.eulerAngles.y;
        }

        private void Start()
        {
            Canvas canvas = UiKit.CreateCanvas("PromptCanvas", 120);
            prompt = UiKit.LabelAt(canvas.transform, "Prompt", "", 26f, UiKit.White, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(900f, 50f), new Vector2(0f, 150f));
            prompt.fontStyle = TMPro.FontStyles.Bold;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Заблокировать ввод (тренировка, катсцена, диалог).</summary>
        public void SetInputBlocked(bool blocked)
        {
            inputBlocked = blocked;
            if (blocked) rig.SetMoveSpeed(0f);
        }

        /// <summary>Курсор захвачен для камеры или свободен для интерфейса.</summary>
        public void SetCursorLocked(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Плавно перейти к точке станции (во время тренировки ввод заблокирован).</summary>
        public System.Collections.IEnumerator GlideTo(Vector3 target, Quaternion rotation, float seconds)
        {
            controller.enabled = false;
            Vector3 start = transform.position;
            Quaternion startRot = transform.rotation;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                transform.position = Vector3.Lerp(start, target, k);
                transform.rotation = Quaternion.Slerp(startRot, rotation, k);
                yield return null;
            }
            transform.position = target;
            transform.rotation = rotation;
            yaw = rotation.eulerAngles.y;
            controller.enabled = true;
        }

        /// <summary>Мгновенно установить направление взгляда (например, на ринг).</summary>
        public void LookAt(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            yaw = Quaternion.LookRotation(dir.normalized).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void Update()
        {
            // Точку камеры берём здесь, а не в Awake: CharacterRig находит кости в своём Awake и AutoBind,
            // порядок Awake между компонентами не определён.
            if (pivot == null) pivot = rig.CameraPivot != null ? rig.CameraPivot : transform;
            if (!IsControllable)
            {
                rig.SetMoveSpeed(0f);
                Nearest = null;
                if (prompt != null) prompt.text = "";
                return;
            }

            HandleLook();
            HandleMovement();
            Nearest = Interactable.Nearest(transform.position, interactRange);
            if (prompt != null) prompt.text = Nearest != null ? Nearest.Prompt : "";

            if (Nearest != null && Input.GetKeyDown(KeyCode.E) && cursorLocked)
            {
                Nearest.Use();
            }
        }

        private void HandleLook()
        {
            if (!cursorLocked) return;
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            float invert = GameManager.Instance != null && GameManager.Instance.Save != null && GameManager.Instance.Save.Settings.InvertY ? -1f : 1f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity * invert, -30f, 35f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            Vector3 move = transform.right * input.x + transform.forward * input.z;
            if (move.sqrMagnitude > 1f) move.Normalize();

            bool running = Input.GetKey(KeyCode.LeftShift);
            float speed = running ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((move * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
            rig.SetMoveSpeed(move.magnitude * (running ? 1f : 0.5f));
        }
    }
}
