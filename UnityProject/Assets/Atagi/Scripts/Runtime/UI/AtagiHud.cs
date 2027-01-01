using UnityEngine;
using UnityEngine.UI;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Игровой HUD: рисованная миникарта слева-внизу, плашка локации/сервера,
    /// ник + скин справа-сверху, подсказки управления и всплывающие сообщения.
    /// Собирается кодом из UiKit — не зависит от префабов.
    /// </summary>
    public sealed class AtagiHud : MonoBehaviour
    {
        [SerializeField] private string locationName = "Амбулаторная";
        [SerializeField] private string serverName = "Chechnya";
        [SerializeField] private bool buildOnAwake = true;

        private Canvas _canvas;
        private Text _locationLabel;
        private Text _serverLabel;
        private Text _nicknameLabel;
        private Text _skinLabel;
        private CanvasGroup _toastGroup;
        private Text _toastLabel;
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

            BuildLocationPanel();
            BuildPlayerPanel();
            BuildMinimap();
            BuildHint();
            BuildToast();
        }

        // --- Панели -----------------------------------------------------------
        private void BuildLocationPanel()
        {
            Image panel = UiKit.CreateRoundedPanel("LocationPanel", _canvas.transform, new Color32(0x10, 0x1C, 0x28, 0xD9), 16);
            UiKit.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(420f, 92f));

            Image stripe = UiKit.CreateImage("Stripe", panel.rectTransform, UiKit.RoundedSprite(6), UiKit.Gold);
            UiKit.Place(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(4f, 58f));

            Text caption = UiKit.CreateText("Caption", panel.rectTransform, "СТАНЦИЯ", 15, UiKit.TextMuted, TextAnchor.UpperLeft);
            UiKit.Place(caption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -14f), new Vector2(360f, 20f));

            _locationLabel = UiKit.CreateText("Location", panel.rectTransform, "«" + locationName + "»", 30, UiKit.TextLight, TextAnchor.UpperLeft, FontStyle.Bold);
            UiKit.Place(_locationLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -34f), new Vector2(370f, 38f));

            _serverLabel = UiKit.CreateText("Server", panel.rectTransform, serverName + " · зимний сезон", 16, UiKit.Accent, TextAnchor.UpperLeft);
            UiKit.Place(_serverLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -70f), new Vector2(370f, 22f));
        }

        private void BuildPlayerPanel()
        {
            Image panel = UiKit.CreateRoundedPanel("PlayerPanel", _canvas.transform, new Color32(0x10, 0x1C, 0x28, 0xD9), 16);
            UiKit.Place(panel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(380f, 92f));

            _nicknameLabel = UiKit.CreateText("Nickname", panel.rectTransform, "—", 28, UiKit.TextLight, TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.Place(_nicknameLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -16f), new Vector2(340f, 36f));

            _skinLabel = UiKit.CreateText("Skin", panel.rectTransform, "Скин: Рыжик", 17, UiKit.Gold, TextAnchor.MiddleRight);
            UiKit.Place(_skinLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -54f), new Vector2(340f, 24f));
        }

        private void BuildMinimap()
        {
            var mapObject = new GameObject("Minimap");
            mapObject.transform.SetParent(transform, false);
            Minimap = mapObject.AddComponent<MinimapController>();

            RectTransform mapRoot = UiKit.CreateRect("MinimapWidget", _canvas.transform);
            UiKit.Place(mapRoot, Vector2.zero, Vector2.zero, new Vector2(32f, 40f), new Vector2(320f, 320f));

            RawImage viewport = UiKit.CreateRawImage("Viewport", mapRoot, Color.white);
            UiKit.Stretch(viewport.rectTransform);

            RectTransform blipRoot = UiKit.CreateRect("Blips", mapRoot);
            UiKit.Stretch(blipRoot);

            Image arrow = UiKit.CreateImage("PlayerArrow", mapRoot, UiKit.ArrowSprite(64), new Color32(0xF2, 0xD6, 0x8E, 0xFF));
            RectTransform arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(34f, 34f);
            arrowRect.anchoredPosition = Vector2.zero;

            Text compass = UiKit.CreateText("Compass", mapRoot, "С", 20, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            RectTransform compassRect = compass.rectTransform;
            compassRect.anchorMin = new Vector2(0.5f, 0.5f);
            compassRect.anchorMax = new Vector2(0.5f, 0.5f);
            compassRect.pivot = new Vector2(0.5f, 0.5f);
            compassRect.sizeDelta = new Vector2(34f, 34f);

            // Подпись локации под картой.
            Image captionPanel = UiKit.CreateRoundedPanel("MapCaption", mapRoot, new Color32(0x0C, 0x16, 0x20, 0xC0), 12);
            UiKit.Place(captionPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(260f, 34f));

            Text mapCaption = UiKit.CreateText("Caption", captionPanel.rectTransform, "«Амбулаторная» · вокзал", 17, UiKit.TextMuted);
            UiKit.Stretch(mapCaption.rectTransform, 10f, 2f, 10f, 2f);

            Text zoomLabel = UiKit.CreateText("Zoom", captionPanel.rectTransform, "90 м", 15, UiKit.Accent, TextAnchor.MiddleRight);
            UiKit.Place(zoomLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(80f, 22f));

            mapCaption.rectTransform.offsetMax = new Vector2(-78f, mapCaption.rectTransform.offsetMax.y);

            // Кнопки управления картой (в углу квадрата, за пределами круга).
            Button modeButton = UiKit.CreateButton("Mode", mapRoot, "С", new Color32(0x1B, 0x2B, 0x3C, 0xF0), UiKit.Gold, 18);
            UiKit.Place(modeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(38f, 38f));
            modeButton.onClick.AddListener(() =>
            {
                if (Minimap != null)
                    Minimap.ToggleNorthUp();
            });

            Button zoomIn = UiKit.CreateButton("ZoomIn", mapRoot, "+", new Color32(0x1B, 0x2B, 0x3C, 0xF0), UiKit.TextLight, 22);
            UiKit.Place(zoomIn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -50f), new Vector2(38f, 38f));
            zoomIn.onClick.AddListener(() =>
            {
                if (Minimap != null)
                    Minimap.ZoomIn();
            });

            Button zoomOut = UiKit.CreateButton("ZoomOut", mapRoot, "–", new Color32(0x1B, 0x2B, 0x3C, 0xF0), UiKit.TextLight, 22);
            UiKit.Place(zoomOut.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -94f), new Vector2(38f, 38f));
            zoomOut.onClick.AddListener(() =>
            {
                if (Minimap != null)
                    Minimap.ZoomOut();
            });

            Minimap.BindUi(viewport, blipRoot, arrowRect, compass, zoomLabel, mapCaption);
            Minimap.SetLocationName("«" + locationName + "» · вокзал");
        }

        private void BuildHint()
        {
            Text hint = UiKit.CreateText("Hint", _canvas.transform,
                "WASD — движение   ·   Shift — бег   ·   Space — прыжок   ·   M — карта   ·   Esc — курсор",
                17, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerRight);
            UiKit.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(760f, 26f));
        }

        private void BuildToast()
        {
            Image panel = UiKit.CreateRoundedPanel("Toast", _canvas.transform, new Color32(0x10, 0x1C, 0x28, 0xE6), 14);
            RectTransform rect = panel.rectTransform;
            UiKit.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(820f, 54f));

            _toastGroup = panel.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;

            _toastLabel = UiKit.CreateText("ToastText", rect, string.Empty, 20, UiKit.TextLight);
            UiKit.Stretch(_toastLabel.rectTransform, 16f, 4f, 16f, 4f);
        }

        // --- Публичный API ----------------------------------------------------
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
            if (_nicknameLabel != null)
                _nicknameLabel.text = string.IsNullOrEmpty(nickname) ? "—" : nickname;
        }

        public void SetSkin(string humanReadableTitle)
        {
            if (_skinLabel != null)
                _skinLabel.text = "Скин: " + humanReadableTitle;
        }

        public void SetServer(string name)
        {
            if (_serverLabel != null)
                _serverLabel.text = name + " · зимний сезон";
        }

        public void SetLocation(string name)
        {
            if (_locationLabel != null)
                _locationLabel.text = "«" + name + "»";

            if (Minimap != null)
                Minimap.SetLocationName("«" + name + "» · вокзал");
        }

        /// <summary>Всплывающее сообщение вверху экрана.</summary>
        public void Toast(string message, float seconds = 3.5f)
        {
            Build();

            if (_toastLabel == null)
                return;

            _toastLabel.text = message;
            _toastTimer = Mathf.Max(0.5f, seconds);

            if (_toastGroup != null)
                _toastGroup.alpha = 1f;
        }

        private void Update()
        {
            if (_toastGroup == null || _toastTimer <= 0f)
                return;

            _toastTimer -= Time.deltaTime;
            float fade = Mathf.Clamp01(_toastTimer / 0.6f);
            _toastGroup.alpha = Mathf.Min(1f, fade);
        }
    }
}
