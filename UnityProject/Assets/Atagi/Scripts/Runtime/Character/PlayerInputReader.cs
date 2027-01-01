using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Единая точка ввода игрока. Работает и на новом Input System,
    /// и на старом Input Manager (через дефайны), поэтому проект не «падает»
    /// при смене Active Input Handling в Player Settings.
    ///
    /// Управление: WASD — движение, мышь — камера, Space — прыжок,
    /// LeftShift — бег, CapsLock — шаг, M — режим миникарты, колесо — зум.
    /// </summary>
    [DefaultExecutionOrder(-50)] // читаем ввод раньше, чем его используют мотор и камера
    public sealed class PlayerInputReader : MonoBehaviour
    {
        /// <summary>Разрешить обработку ввода (выключается на время авторизации).</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>Направление движения в локальных осях камеры: x = вправо, y = вперёд.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Дельта мыши за кадр (в «пикселях»).</summary>
        public Vector2 Look { get; private set; }

        public bool JumpPressed { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool WalkHeld { get; private set; }
        public float ZoomDelta { get; private set; }
        public bool MinimapModePressed { get; private set; }
        public bool ToggleCursorPressed { get; private set; }

        /// <summary>Удар (ЛКМ).</summary>
        public bool AttackPressed { get; private set; }

        private void Update()
        {
            if (!IsEnabled)
            {
                Move = Vector2.zero;
                Look = Vector2.zero;
                JumpPressed = false;
                SprintHeld = false;
                WalkHeld = false;
                ZoomDelta = 0f;
                MinimapModePressed = false;
                ToggleCursorPressed = false;
                AttackPressed = false;
                return;
            }

            ReadInput();
        }

        private void ReadInput()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;

                JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
                SprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                WalkHeld = keyboard.capsLockKey.isPressed;
                MinimapModePressed = keyboard.mKey.wasPressedThisFrame;
                ToggleCursorPressed = keyboard.escapeKey.wasPressedThisFrame;
            }
            else
            {
                JumpPressed = false;
                SprintHeld = false;
                WalkHeld = false;
                MinimapModePressed = false;
                ToggleCursorPressed = false;
            }

            Move = move.sqrMagnitude > 1f ? move.normalized : move;

            if (mouse != null)
            {
                Look = mouse.delta.ReadValue();
                ZoomDelta = mouse.scroll.ReadValue().y;
                AttackPressed = mouse.leftButton.wasPressedThisFrame;
            }
            else
            {
                Look = Vector2.zero;
                ZoomDelta = 0f;
                AttackPressed = false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Move.sqrMagnitude > 1f)
                Move = Move.normalized;

            Look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 12f;
            ZoomDelta = Input.GetAxis("Mouse ScrollWheel") * 120f;

            JumpPressed = Input.GetKeyDown(KeyCode.Space);
            SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            WalkHeld = Input.GetKey(KeyCode.CapsLock);
            MinimapModePressed = Input.GetKeyDown(KeyCode.M);
            ToggleCursorPressed = Input.GetKeyDown(KeyCode.Escape);
            AttackPressed = Input.GetMouseButtonDown(0);
#else
            Move = Vector2.zero;
            Look = Vector2.zero;
            ZoomDelta = 0f;
            JumpPressed = false;
            SprintHeld = false;
            WalkHeld = false;
            MinimapModePressed = false;
            ToggleCursorPressed = false;
            AttackPressed = false;
            Debug.LogWarning("[Atagi] Не включён ни один модуль ввода (Input System / Input Manager).");
#endif
        }

        /// <summary>Сброс «однокадровых» флагов (например, после открытия меню).</summary>
        public void ConsumeFrameFlags()
        {
            JumpPressed = false;
            MinimapModePressed = false;
            ToggleCursorPressed = false;
            AttackPressed = false;
            ZoomDelta = 0f;
        }
    }
}
