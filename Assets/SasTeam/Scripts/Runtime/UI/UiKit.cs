using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SasTeam.Core;
using SasTeam.Data;

namespace SasTeam.UI
{
    /// <summary>
    /// Набор функций для построения uGUI-интерфейса кодом.
    /// Весь интерфейс создаётся скриптами, поэтому его не нужно расставлять вручную.
    /// </summary>
    public static class UiKit
    {
        // Фирменная палитра SasTeam: чёрный, белый, красный.
        public static readonly Color Red = new Color(0.86f, 0.08f, 0.12f, 1f);
        public static readonly Color RedDark = new Color(0.45f, 0.03f, 0.05f, 1f);
        public static readonly Color Black = new Color(0.03f, 0.03f, 0.04f, 1f);
        public static readonly Color Panel = new Color(0.07f, 0.07f, 0.09f, 0.95f);
        public static readonly Color PanelLight = new Color(0.14f, 0.14f, 0.17f, 0.97f);
        public static readonly Color White = new Color(0.96f, 0.96f, 0.96f, 1f);
        public static readonly Color Grey = new Color(0.6f, 0.6f, 0.63f, 1f);
        public static readonly Color Gold = new Color(0.93f, 0.75f, 0.25f, 1f);
        public static readonly Color Green = new Color(0.15f, 0.7f, 0.3f, 1f);

        private static TMP_FontAsset fontCache;
        private static Sprite placeholderCache;
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        /// <summary>Шрифт с кириллицей: из GameConfig, иначе шрифт по умолчанию TMP.</summary>
        public static TMP_FontAsset DefaultFont
        {
            get
            {
                if (fontCache != null) return fontCache;
                GameConfig cfg = Resources.Load<GameConfig>("GameConfig");
                fontCache = cfg != null && cfg.Font != null ? cfg.Font : TMP_Settings.defaultFontAsset;
                return fontCache;
            }
        }

        /// <summary>Создать холст с масштабированием и гарантировать наличие EventSystem.</summary>
        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Прямоугольник на весь родитель.</summary>
        public static RectTransform Box(Transform parent, string name, Color color)
        {
            RectTransform rt = NewRect(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Stretch(rt);
            return rt;
        }

        /// <summary>Прямоугольник фиксированного размера в точке привязки.</summary>
        public static RectTransform Place(Transform parent, string name, Color color, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            RectTransform rt = NewRect(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Anchor(rt, anchor, size, pos);
            return rt;
        }

        /// <summary>Текст на весь родитель.</summary>
        public static TextMeshProUGUI Label(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            RectTransform rt = NewRect(parent, name);
            TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            ConfigureText(tmp, text, fontSize, color, align);
            Stretch(rt);
            return tmp;
        }

        /// <summary>Текст в точке привязки с заданным размером.</summary>
        public static TextMeshProUGUI LabelAt(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            RectTransform rt = NewRect(parent, name);
            TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            ConfigureText(tmp, text, fontSize, color, align);
            Anchor(rt, anchor, size, pos);
            return tmp;
        }

        /// <summary>Текст с переносом строк и автоматическим уменьшением (для длинных описаний).</summary>
        public static TextMeshProUGUI Paragraph(Transform parent, string name, string text, float fontSize, Color color, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            TextMeshProUGUI tmp = LabelAt(parent, name, text, fontSize, color, TextAlignmentOptions.TopLeft, anchor, size, pos);
            tmp.enableWordWrapping = true;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = fontSize * 0.6f;
            tmp.fontSizeMax = fontSize;
            return tmp;
        }

        /// <summary>Кнопка в точке привязки. Цвет — фон, подсветка при наведении.</summary>
        public static Button ButtonAt(Transform parent, string name, string text, Action onClick, Vector2 anchor, Vector2 size, Vector2 pos, Color color, int fontSize = 26)
        {
            RectTransform rt = NewRect(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            Button btn = rt.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.1f, 1.1f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;
            Anchor(rt, anchor, size, pos);

            TextMeshProUGUI label = Label(rt, "Text", text, fontSize, White, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = fontSize * 0.6f;
            label.fontSizeMax = fontSize;

            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>Изображение (фото, логотип) в точке привязки.</summary>
        public static Image ImageAt(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 size, Vector2 pos, Color color)
        {
            RectTransform rt = NewRect(parent, name);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Anchor(rt, anchor, size, pos);
            return img;
        }

        /// <summary>Прокручиваемый список с вертикальной раскладкой. Возвращает содержимое для добавления элементов.</summary>
        public static RectTransform ScrollList(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos, float spacing = 8f)
        {
            RectTransform root = Place(parent, name, new Color(0f, 0f, 0f, 0.25f), anchor, size, pos);
            root.gameObject.GetComponent<Image>().raycastTarget = true;
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 40f;

            RectTransform viewport = NewRect(root, "Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = NewRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>Строка-карточка для списка: фон и вертикальная раскладка внутри.</summary>
        public static RectTransform ListRow(Transform content, float height, Color color)
        {
            RectTransform row = NewRect(content, "Row");
            row.gameObject.AddComponent<Image>().color = color;
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return row;
        }

        /// <summary>Полоска характеристики (0..100): название слева, полоса по центру, значение справа.</summary>
        public static void StatBar(Transform parent, string title, int value, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            RectTransform container = Place(parent, "StatRow_" + title, new Color(0f, 0f, 0f, 0f), anchor, size, pos);
            float half = size.x * 0.5f;
            float barW = size.x - 330f;
            LabelAt(container, "Title", title, 22, White, TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(230f, size.y), new Vector2(-half + 115f, 0f));
            RectTransform back = Place(container, "Back", new Color(0.2f, 0.2f, 0.24f), new Vector2(0.5f, 0.5f), new Vector2(barW, 14f), new Vector2(-half + 230f + barW * 0.5f, 0f));
            RectTransform fill = Place(back, "Fill", Red, new Vector2(0f, 0.5f), new Vector2(barW * Mathf.Clamp01(value / 100f), 14f), Vector2.zero);
            fill.pivot = new Vector2(0f, 0.5f);
            LabelAt(container, "Value", value.ToString(), 22, Gold, TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f), new Vector2(80f, size.y), new Vector2(half - 40f, 0f));
        }

        /// <summary>Модальный диалог «Да / Нет» поверх всего.</summary>
        public static RectTransform Dialog(Transform canvasRoot, string text, string yesText, string noText, Action onYes, Action onNo)
        {
            RectTransform overlay = Box(canvasRoot, "DialogOverlay", new Color(0f, 0f, 0f, 0.7f));
            overlay.gameObject.GetComponent<Image>().raycastTarget = true;
            RectTransform box = Place(overlay, "DialogBox", Panel, new Vector2(0.5f, 0.5f), new Vector2(760f, 300f), Vector2.zero);
            Place(box, "TopLine", Red, new Vector2(0.5f, 1f), new Vector2(760f, 6f), new Vector2(0f, -3f));
            Paragraph(box, "Text", text, 32, White, new Vector2(0.5f, 0.5f), new Vector2(680f, 170f), new Vector2(0f, 30f));
            ButtonAt(box, "Yes", yesText, () => { UnityEngine.Object.Destroy(overlay.gameObject); onYes?.Invoke(); },
                new Vector2(0.3f, 0f), new Vector2(260f, 64f), new Vector2(0f, 40f), Red, 28);
            ButtonAt(box, "No", noText, () => { UnityEngine.Object.Destroy(overlay.gameObject); onNo?.Invoke(); },
                new Vector2(0.7f, 0f), new Vector2(260f, 64f), new Vector2(0f, 40f), PanelLight, 28);
            return overlay;
        }

        /// <summary>Удалить всех детей объекта.</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Фото из файла или серая заглушка с силуэтом.</summary>
        public static Sprite PhotoOrPlaceholder(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                Sprite s = PhotoCapture.SpriteFromPath(path);
                if (s != null) return s;
            }
            return PlaceholderSprite();
        }

        /// <summary>Заглушка «нет фото»: тёмно-серый прямоугольник с силуэтом.</summary>
        public static Sprite PlaceholderSprite()
        {
            if (placeholderCache != null) return placeholderCache;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool head = (x - 32) * (x - 32) + (y - 40) * (y - 40) < 90;
                    bool body = y < 18 && Mathf.Abs(x - 32) < 20 - y / 3;
                    Color c = head || body ? new Color(0.35f, 0.35f, 0.38f) : new Color(0.12f, 0.12f, 0.14f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            placeholderCache = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return placeholderCache;
        }

        // ------------------------- Вспомогательные -------------------------

        private static RectTransform NewRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void ConfigureText(TextMeshProUGUI tmp, string text, float fontSize, Color color, TextAlignmentOptions align)
        {
            tmp.font = DefaultFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = true;
        }
    }
}
