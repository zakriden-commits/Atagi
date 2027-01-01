using UnityEngine;
using UnityEngine.UI;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Минималистичный HUD в духе GTA/CRMP: круглая миникарта слева-внизу с подписью локации,
    /// компактный чип «ник + сервер» справа-сверху, тонкая подсказка и короткие тосты.
    /// Никаких широких плашек, перекрывающих обзор. Собирается кодом из UiKit.
    /// </summary>
    public sealed class AtagiHud : MonoBehaviour
    {
        [SerializeField] private string locationName = "Амбулаторная";
        [SerializeField] private string serverName = "Chechnya";

        [Header("Миникарта")]
        [SerializeField] private float mapSize = 176f;
        [SerializeField] private float mapMargin = 22f;

        [SerializeField] private bool buildOnAwake = true;

        private Canvas _canvas;
        private Text _nicknameText;
        private Text _serverText;
        private Text _locationText;
        private Text _zoomText;
        private Text _toastText;
        private CanvasGroup _toastGroup;
        private float _toastTimer;
        private bool _built;

        public MinimapController Minimap { get; private set; }

        private void Awake()
        {
            UiKit.EnsureEventSystem();

            if (buildOnAwake)
                Build();
        }

        public void Build()
        {
            if (_built)
                return;

            _built = true;

            _canvas = UiKit.CreateCanvas("HudCanvas", 10);
            _canvas.transform.SetParent(transform, false);

            BuildMinimap();
            BuildPlayerChip();
            BuildHint();
            BuildToast();
        }

        // --- Миникарта (слева-внизу, круглая) ---------------------------------
        private void BuildMinimap()
        {
            var mapObject = new GameObject("Minimap");
            mapObject.transform.SetParent(transform, false);
            Minimap = mapObject.AddComponent<MinimapController>();

            float size = Mathf.Max(120f, mapSize);

            RectTransform widget = UiKit.CreateRect("MinimapWidget", _canvas.transform);
            UiKit.Place(widget, Vector2.zero, Vector2.zero, new Vector2(mapMargin, mapMargin), new Vector2(size, size));

            // Тёмное кольцо-рамка: тонкая, «стеклянная», не мешает обзору.
            Image rim = UiKit.CreateImage("Rim", widget, UiKit.RingSprite(160, 0.045f), new Color(0.03f, 0.06f, 0.09f, 0.85f));
            UiKit.Stretch(rim.rectTransform, -2f, -2f, -2f, -2f);

            // Круглая маска: карта и метки обрезаются по кругу.
            Image maskImage = UiKit.CreateImage("Mask", widget, UiKit.CircleSprite(160), Color.white);
            UiKit.Stretch(maskImage.rectTransform, 3f, 3f, 3f, 3f);

            var mask = maskImage.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            RawImage viewport = UiKit.CreateRawImage("Viewport", maskImage.rectTransform,
                new Color(0.72f, 0.80f, 0.92f, 1f));
            UiKit.Stretch(viewport.rectTransform);
            viewport.raycastTarget = false;

            RectTransform blipRoot = UiKit.CreateRect("Blips", maskImage.rectTransform);
            UiKit.Stretch(blipRoot);

            // Внутренняя тень по краю — карта не «светится» белым пятном.
            Image vignette = UiKit.CreateImage("Vignette", maskImage.rectTransform, UiKit.RingSprite(192, 0.22f),
                new Color(0.04f, 0.07f, 0.11f, 0.55f));
            UiKit.Stretch(vignette.rectTransform, -6f, -6f, -6f, -6f);
            vignette.raycastTarget = false;

            Image arrow = UiKit.CreateImage("PlayerArrow", maskImage.rectTransform, UiKit.ArrowSprite(64), UiKit.Gold);
            arrow.raycastTarget = false;
            RectTransform arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(size * 0.11f, size * 0.11f);
            arrowRect.anchoredPosition = Vector2.zero;

            // Компас: MinimapController сам двигает эту подпись по краю карты.
            Text compass = UiKit.CreateText("Compass", widget, "С", 13, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            RectTransform compassRect = compass.rectTransform;
            compassRect.anchorMin = new Vector2(0.5f, 0.5f);
            compassRect.anchorMax = new Vector2(0.5f, 0.5f);
            compassRect.pivot = new Vector2(0.5f, 0.5f);
            compassRect.sizeDelta = new Vector2(24f, 18f);

            // Масштаб карты — мелко, в правом нижнем углу круга.
            _zoomText = UiKit.CreateText("Zoom", widget, "90 м", 11, new Color(1f, 1f, 1f, 0.45f), TextAnchor.LowerRight);
            UiKit.Place(_zoomText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 8f), new Vector2(70f, 16f));

            // Подпись локации — ВНУТРИ карты, мелко, на полупрозрачной полоске (стиль GTA/CRMP).
            Image locationStrip = UiKit.CreateRoundedPanel("LocationStrip", maskImage.rectTransform,
                new Color(0.03f, 0.06f, 0.09f, 0.62f), 6);
            UiKit.Place(locationStrip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(size * 0.78f, 17f));

            _locationText = UiKit.CreateText("Location", locationStrip.rectTransform, locationName,
                10, new Color(0.93f, 0.96f, 1f, 0.92f), TextAnchor.MiddleCenter);
            UiKit.Stretch(_locationText.rectTransform, 4f, 0f, 4f, 0f);
            _locationText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Minimap.BindUi(viewport, blipRoot, arrowRect, compass, _zoomText, _locationText);
            Minimap.SetLocationName(locationName.ToUpperInvariant());
        }

        // --- Чип игрока (справа-сверху, компактный) ---------------------------
        private void BuildPlayerChip()
        {
            Image border = UiKit.CreateRoundedPanel("PlayerChipBorder", _canvas.transform,
                new Color(0.50f, 0.83f, 1f, 0.16f), 11);
            UiKit.Place(border.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(206f, 46f));
            border.raycastTarget = false;

            Image chip = UiKit.CreateRoundedPanel("PlayerChip", border.rectTransform,
                new Color(0.03f, 0.06f, 0.09f, 0.66f), 10);
            UiKit.Stretch(chip.rectTransform, 1f, 1f, 1f, 1f);

            Image dot = UiKit.CreateImage("StatusDot", chip.rectTransform, UiKit.CircleSprite(32), UiKit.Good);
            UiKit.Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(13f, 0f), new Vector2(6f, 6f));
            dot.raycastTarget = false;

            _nicknameText = UiKit.CreateText("Nickname", chip.rectTransform, "—", 14, new Color(0.96f, 0.97f, 0.99f, 0.92f), TextAnchor.MiddleLeft);
            UiKit.Place(_nicknameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(25f, 7f), new Vector2(170f, 18f));

            _serverText = UiKit.CreateText("Server", chip.rectTransform, serverName, 10, new Color(0.62f, 0.73f, 0.84f, 0.80f), TextAnchor.MiddleLeft);
            UiKit.Place(_serverText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(25f, -8f), new Vector2(170f, 14f));
        }

        private void BuildHint()
        {
            Text hint = UiKit.CreateText("Hint", _canvas.transform,
                "WASD — движение   ·   Shift — бег   ·   Space — прыжок   ·   ЛКМ — удар   ·   M — карта",
                12, new Color(1f, 1f, 1f, 0.28f), TextAnchor.LowerRight);
            UiKit.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 16f), new Vector2(720f, 18f));
        }

        private void BuildToast()
        {
            Image panel = UiKit.CreateRoundedPanel("Toast", _canvas.transform, new Color(0.03f, 0.06f, 0.09f, 0.55f), 12);
            RectTransform rect = panel.rectTransform;
            UiKit.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(430f, 34f));

            _toastGroup = panel.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;

            _toastText = UiKit.CreateText("ToastText", rect, string.Empty, 13, new Color(0.96f, 0.97f, 0.99f, 0.95f), TextAnchor.MiddleCenter);
            UiKit.Stretch(_toastText.rectTransform, 12f, 2f, 12f, 2f);
        }

        // --- Публичный API (его вызывает GameBootstrap) -----------------------
        public void Show()
        {
            Build();

            if (_canvas != null)
                _canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(false);
        }

        public void BindPlayer(Transform player)
        {
            Build();

            if (Minimap != null)
                Minimap.SetTarget(player);
        }

        public void SetNickname(string nickname)
        {
            Build();

            if (_nicknameText != null)
                _nicknameText.text = string.IsNullOrEmpty(nickname) ? "—" : nickname;
        }

        /// <summary>Скин в минималистичном HUD не показываем — оставлено для совместимости API.</summary>
        public void SetSkin(string humanReadableTitle)
        {
        }

        public void SetServer(string name)
        {
            if (!string.IsNullOrEmpty(name))
                serverName = name;

            if (_serverText != null)
                _serverText.text = serverName;
        }

        public void SetLocation(string name)
        {
            if (!string.IsNullOrEmpty(name))
                locationName = name;

            if (_locationText != null)
                _locationText.text = locationName.ToUpperInvariant();

            if (Minimap != null)
                Minimap.SetLocationName(locationName.ToUpperInvariant());
        }

        /// <summary>Короткое сообщение сверху по центру.</summary>
        public void Toast(string message, float seconds = 3.5f)
        {
            Build();

            if (_toastText == null)
                return;

            _toastText.text = message;
            _toastTimer = Mathf.Max(0.5f, seconds);

            if (_toastGroup != null)
                _toastGroup.alpha = 1f;
        }

        private void Update()
        {
            if (_toastGroup == null || _toastTimer <= 0f)
                return;

            _toastTimer -= Time.deltaTime;

            if (_toastTimer <= 0f)
            {
                _toastGroup.alpha = 0f;
                return;
            }

            _toastGroup.alpha = Mathf.Min(1f, _toastTimer / 0.5f);
        }
    }
}
