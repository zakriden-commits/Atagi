using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Орбитальная камера третьего лица (как в KRP-клиентах): мышь — вращение,
    /// колесо — зум, коллизия — камера не влезает в стены, плавное следование.
    /// Не требует Cinemachine, но легко заменяется на него (см. docs/PLUGINS_AND_ASSETS.md).
    /// </summary>
    public sealed class PlayerCameraRig : MonoBehaviour
    {
        [Header("Цель")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] private float shoulderOffset = 0.35f;

        [Header("Орбита")]
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float minDistance = 1.4f;
        [SerializeField] private float maxDistance = 7f;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 68f;
        [SerializeField] private float followSmooth = 14f;

        [Header("Коллизия")]
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private bool lockCursorOnBind = true;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[8];
        private PlayerInputReader _input;
        private Camera _camera;
        private float _yaw;
        private float _pitch = 12f;
        private float _currentDistance;
        private Vector3 _smoothPivot;
        private bool _bound;
        private bool _cursorLocked;

        public Transform Target => target;
        public Camera Camera => _camera;
        public bool CursorLocked => _cursorLocked;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
                _camera = Camera.main;

            _currentDistance = distance;
        }

        /// <summary>Привязывает камеру к заспавненному персонажу.</summary>
        public void Bind(Transform newTarget)
        {
            target = newTarget;
            _input = target != null ? target.GetComponent<PlayerInputReader>() : null;

            if (target == null)
                return;

            _yaw = target.eulerAngles.y;
            _pitch = 12f;
            _smoothPivot = target.position + pivotOffset;
            _currentDistance = distance;
            _bound = true;

            Snap();

            if (lockCursorOnBind)
                SetCursorLocked(true);
        }

        public void Unbind()
        {
            _bound = false;
            target = null;
            _input = null;
            SetCursorLocked(false);
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetSensitivity(float value)
        {
            mouseSensitivity = Mathf.Clamp(value, 0.01f, 1f);
        }

        private void LateUpdate()
        {
            if (!_bound || target == null)
                return;

            float dt = Time.deltaTime;
            HandleInput();

            Vector3 pivot = target.position + pivotOffset;
            _smoothPivot = Vector3.Lerp(_smoothPivot, pivot, 1f - Mathf.Exp(-followSmooth * dt));

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 origin = _smoothPivot + rotation * Vector3.right * shoulderOffset;
            Vector3 direction = -(rotation * Vector3.forward);

            float desired = distance;
            float nearest = distance;
            int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, _hitBuffer, distance,
                collisionMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(target))
                    continue; // не цепляемся за собственного персонажа

                if (hit.distance < nearest && hit.distance > 0.01f)
                    nearest = hit.distance;
            }

            if (nearest < distance)
                desired = Mathf.Max(minDistance * 0.5f, nearest - 0.06f);

            _currentDistance = Mathf.Lerp(_currentDistance, desired, 1f - Mathf.Exp(-20f * dt));

            transform.SetPositionAndRotation(origin + direction * _currentDistance, rotation);

            if (_camera == null)
                _camera = Camera.main;
        }

        private void HandleInput()
        {
            if (_input == null || !_input.IsEnabled)
                return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _yaw += _input.Look.x * mouseSensitivity;
                _pitch -= _input.Look.y * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            }

            if (Mathf.Abs(_input.ZoomDelta) > 0.001f)
            {
                distance = Mathf.Clamp(distance - _input.ZoomDelta * 0.01f, minDistance, maxDistance);
            }

            if (_input.ToggleCursorPressed)
                SetCursorLocked(!_cursorLocked);
        }

        private void Snap()
        {
            if (target == null)
                return;

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 origin = _smoothPivot + rotation * Vector3.right * shoulderOffset;
            transform.SetPositionAndRotation(origin - rotation * Vector3.forward * _currentDistance, rotation);
        }
    }
}
