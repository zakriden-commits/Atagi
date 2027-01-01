using UnityEngine;
using UnityEngine.UI;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Личность персонажа: ник («Имя_Фамилия») и текущий скин («Рыжик»).
    /// Рисует 3D-нейм-плейт над головой (world-space Canvas), как в KRP-клиентах.
    /// </summary>
    public sealed class PlayerIdentity : MonoBehaviour
    {
        [SerializeField] private string nickname = "Дени_Закри";
        [SerializeField] private string skinTitle = "Рыжик";
        [SerializeField] private Vector3 nameplateOffset = new Vector3(0f, 2.18f, 0f);
        [SerializeField] private float nameplateScale = 0.0038f;

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Text _nicknameText;
        private Text _skinText;
        private Camera _camera;

        public string Nickname => nickname;
        public string SkinTitle => skinTitle;

        private void Awake()
        {
            BuildNameplate();
        }

        public void SetNickname(string value)
        {
            if (!string.IsNullOrEmpty(value))
                nickname = value;

            if (_nicknameText != null)
                _nicknameText.text = nickname;

            if (_skinText != null)
                _skinText.text = skinTitle;
        }

        public void SetSkin(string newSkinId, string humanReadableTitle)
        {
            if (!string.IsNullOrEmpty(humanReadableTitle))
                skinTitle = humanReadableTitle;

            if (_skinText != null)
                _skinText.text = skinTitle;
        }

        private void BuildNameplate()
        {
            var canvasGo = new GameObject("Nameplate", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localScale = Vector3.one * nameplateScale;

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 10;

            _canvasRect = (RectTransform)canvasGo.transform;
            _canvasRect.sizeDelta = new Vector2(260f, 80f);
            _canvasRect.localPosition = Vector3.zero;

            // Тёмная плашка для читаемости на снегу.
            var plateGo = new GameObject("Plate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            plateGo.transform.SetParent(_canvasRect, false);
            var plate = plateGo.GetComponent<Image>();
            plate.sprite = UI.UiKit.RoundedSprite(12);
            plate.type = Image.Type.Sliced;
            plate.color = new Color(0.03f, 0.07f, 0.11f, 0.55f);
            plate.raycastTarget = false;

            var plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(0.5f, 0f);
            plateRect.anchorMax = new Vector2(0.5f, 0f);
            plateRect.pivot = new Vector2(0.5f, 0f);
            plateRect.anchoredPosition = new Vector2(0f, 4f);
            plateRect.sizeDelta = new Vector2(230f, 62f);

            _nicknameText = CreateLabel("Nickname", plateRect, new Vector2(0f, 14f), 30, Color.white, FontStyle.Bold);
            _skinText = CreateLabel("Skin", plateRect, new Vector2(0f, -18f), 20, UI.UiKit.Gold, FontStyle.Normal);

            _nicknameText.text = nickname;
            _skinText.text = skinTitle;
        }

        private static Text CreateLabel(string name, RectTransform parent, Vector2 position, int fontSize, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = UI.UiKit.DefaultFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(240f, 34f);

            return text;
        }

        private void LateUpdate()
        {
            if (_canvasRect == null)
                return;

            _canvasRect.position = transform.position + nameplateOffset;

            if (_camera == null)
                _camera = Camera.main;

            if (_camera != null)
                _canvasRect.rotation = _camera.transform.rotation;
        }
    }
}
