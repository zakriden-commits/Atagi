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
    /// Мини-фабрика UI: создаёт Canvas/панели/кнопки/инпуты и генерирует рисованные спрайты
    /// (скругленные плашки, круги, стрелки) прямо в рантайме — чтобы HUD собирался без
    /// единого импортированного ассета. Стиль: «рисованный» зимний интерфейс с референсов.
    /// </summary>
    public static class UiKit
    {
        // --- Палитра (см. docs/ART_STYLE_GUIDE.md) ---------------------------
        public static readonly Color Ink = new Color32(0x0E, 0x16, 0x22, 0xFF);
        public static readonly Color Panel = new Color32(0x16, 0x25, 0x36, 0xE6);
        public static readonly Color PanelSoft = new Color32(0x1E, 0x32, 0x47, 0xCC);
        public static readonly Color Accent = new Color32(0x7F, 0xD4, 0xFF, 0xFF);
        public static readonly Color Gold = new Color32(0xF2, 0xD6, 0x8E, 0xFF);
        public static readonly Color Good = new Color32(0x46, 0xE0, 0x8A, 0xFF);
        public static readonly Color Bad = new Color32(0xFF, 0x6B, 0x6B, 0xFF);
        public static readonly Color TextLight = new Color32(0xF2, 0xF6, 0xFA, 0xFF);
        public static readonly Color TextMuted = new Color32(0xA9, 0xBC, 0xCE, 0xFF);

        private static Font _font;
        private static Sprite _white;
        private static readonly Dictionary<int, Sprite> RoundedCache = new Dictionary<int, Sprite>();
        private static Sprite _circle;
        private static Sprite _ring;
        private static Sprite _arrow;

        public static Font DefaultFont
        {
            get
            {
                if (_font == null)
                    _font = LoadFont();

                return _font;
            }
        }

        private static Font LoadFont()
        {
            Font font = null;

            try
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch
            {
                font = null;
            }

            if (font == null)
            {
                try
                {
                    font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "DejaVu Sans" }, 16);
                }
                catch
                {
                    font = null;
                }
            }

            if (font == null)
                Debug.LogWarning("[Atagi.UI] Не удалось получить шрифт — текст в HUD может не отрисоваться.");

            return font;
        }

        // --- Создание объектов -----------------------------------------------
        /// <summary>Гарантирует наличие EventSystem (иначе кнопки и поля ввода не работают).</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
                return;

            var go = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            // Модуль обязан соответствовать Player Settings → Active Input Handling:
            // «Input System Package (New)» — только InputSystemUIInputModule (StandaloneInputModule там бросает исключение),
            // «Input Manager (Old)» и «Both» — legacy-модуль (он же гарантированно печатает текст в uGUI InputField).
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            // Компонент, добавленный из кода, сам получает DefaultInputActions в OnEnable.
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            UnityEngine.EventSystems.EventSystem.current = go.GetComponent<UnityEngine.EventSystems.EventSystem>();
        }

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null)
                go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>Растянуть на родителя с отступами.</summary>
        public static RectTransform Stretch(RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Поставить в точку по анкору с заданным размером.</summary>
        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (_white == null)
                {
                    var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(255, 255, 255, 255);

                    texture.SetPixels32(pixels);
                    texture.Apply();
                    texture.name = "Atagi_White";

                    _white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                    _white.name = "Atagi_White";
                }

                return _white;
            }
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color,
            Image.Type type = Image.Type.Simple)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.sprite = sprite != null ? sprite : WhiteSprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = false;

            if (type == Image.Type.Sliced)
                image.pixelsPerUnitMultiplier = 1f;

            return image;
        }

        /// <summary>Рисованная плашка со скруглёнными углами.</summary>
        public static Image CreateRoundedPanel(string name, Transform parent, Color color, int radius = 18)
        {
            return CreateImage(name, parent, RoundedSprite(radius), color, Image.Type.Sliced);
        }

        public static RawImage CreateRawImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);

            var raw = go.GetComponent<RawImage>();
            raw.color = color;
            raw.raycastTarget = false;
            return raw;
        }

        public static Text CreateText(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            text.raycastTarget = false;

            return text;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color background,
            Color labelColor, int fontSize = 26)
        {
            Image background2 = CreateRoundedPanel(name, parent, background, 16);
            background2.raycastTarget = true;

            var button = background2.gameObject.AddComponent<Button>();
            button.targetGraphic = background2;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text text = CreateText("Label", background2.transform, label, fontSize, labelColor);
            Stretch(text.rectTransform, 12f, 6f, 12f, 6f);

            return button;
        }

        /// <summary>Поле ввода на стандартном uGUI InputField (без TMP-ассетов).</summary>
        public static InputField CreateInputField(string name, Transform parent, string placeholder, bool masked,
            int fontSize = 24)
        {
            Image background2 = CreateRoundedPanel(name, parent, new Color32(0x0B, 0x14, 0x1E, 0xE6), 12);
            background2.raycastTarget = true;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textGo.transform.SetParent(background2.transform, false);
            var text = textGo.GetComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.color = TextLight;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Stretch(text.rectTransform, 14f, 4f, 14f, 4f);

            var placeholderGo = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            placeholderGo.transform.SetParent(background2.transform, false);
            var placeholderText = placeholderGo.GetComponent<Text>();
            placeholderText.font = DefaultFont;
            placeholderText.fontSize = fontSize;
            placeholderText.color = new Color(TextMuted.r, TextMuted.g, TextMuted.b, 0.55f);
            placeholderText.alignment = TextAnchor.MiddleLeft;
            placeholderText.text = placeholder;
            placeholderText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(placeholderText.rectTransform, 14f, 4f, 14f, 4f);

            var field = background2.gameObject.AddComponent<InputField>();
            field.targetGraphic = background2;
            field.textComponent = text;
            field.placeholder = placeholderText;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = masked ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.characterLimit = masked ? 64 : 33;
            field.caretColor = Accent;
            field.selectionColor = new Color(Accent.r, Accent.g, Accent.b, 0.35f);

            return field;
        }

        // --- Генерация спрайтов ----------------------------------------------
        /// <summary>Скруглённый прямоугольник под 9-slice (радиус в пикселях).</summary>
        public static Sprite RoundedSprite(int radius = 18)
        {
            radius = Mathf.Clamp(radius, 2, 96);

            Sprite cached;
            if (RoundedCache.TryGetValue(radius, out cached) && cached != null)
                return cached;

            int padding = 2;
            int size = radius * 2 + padding * 2;
            var pixels = new Color32[size * size];
            float r = radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, size - r);
                    float cy = Mathf.Clamp(py, r, size - r);
                    float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                    float alpha = Mathf.Clamp01(r - distance + 0.5f);

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Atagi_Rounded_" + radius
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            var border = new Vector4(radius + padding, radius + padding, radius + padding, radius + padding);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = "Atagi_Rounded_" + radius;

            RoundedCache[radius] = sprite;
            return sprite;
        }

        /// <summary>Круг с мягким краем (для точек на миникарте и маркеров).</summary>
        public static Sprite CircleSprite(int size = 64)
        {
            if (_circle != null)
                return _circle;

            size = Mathf.Max(8, size);
            var pixels = new Color32[size * size];
            float radius = size * 0.5f - 1f;
            float center = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Atagi_Circle"
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            _circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _circle.name = "Atagi_Circle";
            return _circle;
        }

        /// <summary>Кольцо (тонкая окружность) — рамка миникарты.</summary>
        public static Sprite RingSprite(int size = 128, float thickness = 0.06f)
        {
            if (_ring != null)
                return _ring;

            size = Mathf.Max(16, size);
            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            float outer = center - 1f;
            float inner = outer * (1f - Mathf.Clamp(thickness, 0.01f, 0.5f));

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // альфа = 1 между inner и outer, мягкий край 1 пиксель
                    float alpha = Mathf.Clamp01(Mathf.Min(outer - dist + 0.5f, dist - inner + 0.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Atagi_Ring"
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            _ring = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _ring.name = "Atagi_Ring";
            return _ring;
        }

        /// <summary>Стрелка игрока (смотрит вверх) для центра миникарты.</summary>
        public static Sprite ArrowSprite(int size = 64)
        {
            if (_arrow != null)
                return _arrow;

            size = Mathf.Max(16, size);
            var pixels = new Color32[size * size];
            float tipX = size * 0.5f, tipY = size * 0.94f;
            float leftX = size * 0.12f, leftY = size * 0.10f;
            float rightX = size * 0.88f, rightY = size * 0.10f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    // Полуплоскости треугольника: обход tip → left → right (против часовой),
                    // внутри все три значения положительные. Нормируем на длину ребра,
                    // чтобы мягкий край был ~1 пиксель независимо от размера спрайта.
                    float e0 = Edge(tipX, tipY, leftX, leftY, px, py) / Mathf.Max(1f, Dist(tipX, tipY, leftX, leftY));
                    float e1 = Edge(leftX, leftY, rightX, rightY, px, py) / Mathf.Max(1f, Dist(leftX, leftY, rightX, rightY));
                    float e2 = Edge(rightX, rightY, tipX, tipY, px, py) / Mathf.Max(1f, Dist(rightX, rightY, tipX, tipY));

                    float alpha = Mathf.Clamp01(Mathf.Min(Mathf.Min(e0, e1), e2) + 0.5f);

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Atagi_Arrow"
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            _arrow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _arrow.name = "Atagi_Arrow";
            return _arrow;
        }

        private static float Edge(float ax, float ay, float bx, float by, float px, float py)
        {
            return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        }

        private static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = bx - ax;
            float dy = by - ay;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
