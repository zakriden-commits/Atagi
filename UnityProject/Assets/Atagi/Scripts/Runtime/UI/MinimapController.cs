using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_5_3_OR_NEWER
// UAL0010/UAL0013 — информационные проверки нового анализатора Unity 6.7 (статическое состояние).
// На игру не влияют; вне Unity (например, в лаунчере) этот блок не компилируется.
#pragma warning disable UAL0010, UAL0013
#endif

namespace Atagi.Game.UI
{
    /// <summary>
    /// Рисованная 2D-миникарта (радар) в левом нижнем углу.
    ///
    /// Как работает:
    ///  1. Отдельная ортографическая камера смотрит сверху на игрока и рендерит в RenderTexture.
    ///  2. RenderTexture выводится в RawImage с шейдером Atagi/UI/MinimapMask —
    ///     он делает круг, двойное кольцо и лёгкую стилизацию «под рисунок».
    ///  3. Метки (MinimapBlip) проецируются в координаты круга вручную — это дешевле,
    ///     чем второй Canvas с камерой, и работает при любом повороте карты.
    ///
    /// Режимы: «север сверху» и «по направлению игрока» (как в KRP).
    /// </summary>
    public sealed class MinimapController : MonoBehaviour
    {
        [Header("Камера")]
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private Transform target;
        [SerializeField] private float height = 60f;
        [SerializeField] private float viewRadius = 45f;
        [SerializeField] private float minViewRadius = 18f;
        [SerializeField] private float maxViewRadius = 120f;
        [SerializeField] private int textureSize = 320;
        [SerializeField] private LayerMask cullingMask = ~0;
        [SerializeField] private Color backgroundColor = new Color32(0x14, 0x22, 0x30, 0xFF);

        [Header("Поведение")]
        [SerializeField] private bool northUp = true;
        [SerializeField] private float yawSmooth = 7f;
        [SerializeField] private float targetSearchInterval = 0.75f;

        private RenderTexture _renderTexture;
        private Material _maskMaterial;
        private RawImage _viewport;
        private RectTransform _blipRoot;
        private RectTransform _playerArrow;
        private Text _compassLabel;
        private Text _zoomLabel;
        private Text _locationLabel;

        private readonly List<Image> _blipPool = new List<Image>(16);
        private float _mapYaw;
        private float _currentViewRadius;
        private float _searchTimer;
        private bool _initialized;

        public static MinimapController Instance { get; private set; }

        public Transform Target => target;
        public float MapYaw => _mapYaw;
        public float CurrentViewRadius => _currentViewRadius;
        public bool NorthUp => northUp;

        private void Awake()
        {
            Instance = this;
            _currentViewRadius = viewRadius;
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }

            if (_maskMaterial != null)
                Destroy(_maskMaterial);

            if (minimapCamera != null && minimapCamera.targetTexture == _renderTexture)
                minimapCamera.targetTexture = null;

            if (Instance == this)
                Instance = null;
        }

        /// <summary>Подключение UI, который создаёт AtagiHud.</summary>
        public void BindUi(RawImage viewport, RectTransform blipRoot, RectTransform playerArrow,
            Text compassLabel = null, Text zoomLabel = null, Text locationLabel = null)
        {
            _viewport = viewport;
            _blipRoot = blipRoot;
            _playerArrow = playerArrow;
            _compassLabel = compassLabel;
            _zoomLabel = zoomLabel;
            _locationLabel = locationLabel;

            EnsureInitialized();
        }

        public void SetTarget(Transform value)
        {
            target = value;
            _searchTimer = 0f;
        }

        public void SetLocationName(string name)
        {
            if (_locationLabel != null)
                _locationLabel.text = name;
        }

        public void ToggleNorthUp()
        {
            northUp = !northUp;
        }

        public void ZoomIn()
        {
            SetViewRadius(_currentViewRadius - 8f);
        }

        public void ZoomOut()
        {
            SetViewRadius(_currentViewRadius + 8f);
        }

        public void SetViewRadius(float value)
        {
            _currentViewRadius = Mathf.Clamp(value, minViewRadius, maxViewRadius);

            if (_zoomLabel != null)
                _zoomLabel.text = Mathf.RoundToInt(_currentViewRadius * 2f) + " м";
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                if (_viewport != null)
                {
                    _viewport.texture = _renderTexture;
                    if (_maskMaterial != null)
                        _viewport.material = _maskMaterial;
                }

                return;
            }

            _initialized = true;
            _currentViewRadius = Mathf.Clamp(_currentViewRadius <= 0f ? viewRadius : _currentViewRadius, minViewRadius, maxViewRadius);

            CreateCamera();
            ApplyUiBinding();

            if (_zoomLabel != null)
                _zoomLabel.text = Mathf.RoundToInt(_currentViewRadius * 2f) + " м";

            if (_locationLabel != null && string.IsNullOrEmpty(_locationLabel.text))
                _locationLabel.text = "Амбулаторная";
        }

        private void CreateCamera()
        {
            if (minimapCamera == null)
            {
                var go = new GameObject("MinimapCamera");
                go.transform.SetParent(transform, false);
                minimapCamera = go.AddComponent<Camera>();
            }

            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = _currentViewRadius;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = backgroundColor;
            minimapCamera.nearClipPlane = 1f;
            minimapCamera.farClipPlane = height * 2f + 60f;
            minimapCamera.allowHDR = false;
            minimapCamera.allowMSAA = false;
            minimapCamera.depth = -20;

            int mask = cullingMask.value;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                mask &= ~(1 << playerLayer);

            int ignoreLayer = LayerMask.NameToLayer("IgnoreMinimap");
            if (ignoreLayer >= 0)
                mask &= ~(1 << ignoreLayer);

            minimapCamera.cullingMask = mask;

            _renderTexture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "Atagi_MinimapRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1
            };
            _renderTexture.Create();
            minimapCamera.targetTexture = _renderTexture;

            Shader shader = Shader.Find("Atagi/UI/MinimapMask");
            if (shader != null)
            {
                _maskMaterial = new Material(shader) { name = "Atagi_MinimapMask" };
                _maskMaterial.SetFloat("_Radius", 0.48f);
                _maskMaterial.SetFloat("_RingWidth", 0.018f);
            }
            else
            {
                Debug.LogWarning("[Atagi] Шейдер Atagi/UI/MinimapMask не найден — рамка миникарты будет прямоугольной.");
            }
        }

        private void ApplyUiBinding()
        {
            if (_viewport != null)
            {
                // Круглую форму даёт UI-Mask в HUD (спрайт-маска), поэтому шейдерный
                // материал на RawImage не назначаем: иначе uGUI ругается на _Stencil.
                _viewport.texture = _renderTexture;
            }
        }

        private void LateUpdate()
        {
            EnsureInitialized();

            if (target == null)
            {
                _searchTimer -= Time.deltaTime;
                if (_searchTimer <= 0f)
                {
                    _searchTimer = targetSearchInterval;
                    var motor = FindAnyObjectByType<Atagi.Game.Character.PlayerMotor>();
                    if (motor != null)
                        target = motor.transform;
                }

                if (target == null)
                    return;
            }

            float dt = Time.deltaTime;
            float desiredYaw = northUp ? 0f : target.eulerAngles.y;
            _mapYaw = Mathf.LerpAngle(_mapYaw, desiredYaw, 1f - Mathf.Exp(-yawSmooth * dt));

            if (minimapCamera != null)
            {
                minimapCamera.orthographicSize = _currentViewRadius;
                minimapCamera.transform.SetPositionAndRotation(
                    target.position + Vector3.up * height,
                    Quaternion.Euler(90f, _mapYaw, 0f));
            }

            UpdatePlayerArrow();
            UpdateBlips();
            UpdateCompass();
        }

        private void UpdatePlayerArrow()
        {
            if (_playerArrow == null || target == null)
                return;

            float angle = northUp ? target.eulerAngles.y : 0f;
            _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        private void UpdateCompass()
        {
            if (_compassLabel == null)
                return;

            _compassLabel.text = northUp ? "С" : "С↑";

            if (_blipRoot == null)
                return;

            float yaw = _mapYaw * Mathf.Deg2Rad;
            Vector2 north = new Vector2(-Mathf.Sin(yaw), Mathf.Cos(yaw));
            Vector2 half = _blipRoot.rect.size * 0.5f;

            ((RectTransform)_compassLabel.transform).anchoredPosition = new Vector2(
                north.x * half.x * 0.86f,
                north.y * half.y * 0.86f);
        }

        private void UpdateBlips()
        {
            if (_blipRoot == null)
                return;

            List<MinimapBlip> blips = MinimapBlip.All;
            EnsureBlipPool(blips.Count);

            for (int i = 0; i < _blipPool.Count; i++)
            {
                Image image = _blipPool[i];

                if (i >= blips.Count)
                {
                    image.enabled = false;
                    continue;
                }

                MinimapBlip blip = blips[i];
                if (blip == null || blip.Target == null || !blip.isActiveAndEnabled)
                {
                    image.enabled = false;
                    continue;
                }

                Vector2 normalized;
                bool inside;
                TryWorldToMap(blip.Target.position, out normalized, out inside);

                if (!inside && !blip.ClampToEdge)
                {
                    image.enabled = false;
                    continue;
                }

                if (!inside)
                    normalized = normalized.normalized * 0.96f;

                Vector2 half = _blipRoot.rect.size * 0.5f;

                image.enabled = true;
                image.rectTransform.anchoredPosition = new Vector2(normalized.x * half.x, normalized.y * half.y);
                image.rectTransform.sizeDelta = Vector2.one * blip.Size;
                image.sprite = blip.Icon != null ? blip.Icon : UiKit.CircleSprite();
                image.color = blip.Color;
            }
        }

        private void EnsureBlipPool(int count)
        {
            while (_blipPool.Count < count)
            {
                Image image = UiKit.CreateImage("Blip", _blipRoot, UiKit.CircleSprite(), Color.white);
                RectTransform rect = image.rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(16f, 16f);
                rect.anchoredPosition = Vector2.zero;
                image.enabled = false;
                _blipPool.Add(image);
            }
        }

        /// <summary>
        /// Переводит мировую точку в координаты миникарты ([-1..1], где 1 — край круга).
        /// </summary>
        public bool TryWorldToMap(Vector3 worldPosition, out Vector2 normalized, out bool inside)
        {
            normalized = Vector2.zero;
            inside = false;

            if (target == null)
                return false;

            Vector3 delta = worldPosition - target.position;
            float yaw = _mapYaw * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yaw);
            float sin = Mathf.Sin(yaw);

            float u = delta.x * cos - delta.z * sin;
            float v = delta.x * sin + delta.z * cos;

            normalized = new Vector2(u / _currentViewRadius, v / _currentViewRadius);
            inside = normalized.sqrMagnitude <= 1f;
            return true;
        }
    }
}
