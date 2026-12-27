using TMPro;
using UnityEngine;
using SasTeam.UI;

namespace SasTeam.Computer
{
    /// <summary>Общие элементы анкет и окон приложений: строки, пары «название — значение», фото.</summary>
    public static class DossierKit
    {
        /// <summary>Строка текста в координатах центра окна.</summary>
        public static TextMeshProUGUI Line(Transform parent, string text, float size, Color color, float x, float y, float width = 640f, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            return UiKit.LabelAt(parent, "Line", text, size, color, align, new Vector2(0.5f, 0.5f), new Vector2(width, size * 1.7f), new Vector2(x, y));
        }

        /// <summary>Пара «ключ — значение»: ключ в точке x, значение правее.</summary>
        public static void Pair(Transform parent, string key, string value, float x, float y)
        {
            Line(parent, key, 24, UiKit.Grey, x, y, 260f);
            Line(parent, value, 26, UiKit.White, x + 300f, y, 380f);
        }

        /// <summary>Фото бойца (или заглушка) в квадрате size×size.</summary>
        public static void Photo(Transform parent, string path, float x, float y, float size)
        {
            UiKit.Place(parent, "PhotoFrame", UiKit.Red, new Vector2(0.5f, 0.5f), new Vector2(size + 8f, size + 8f), new Vector2(x, y));
            UiKit.ImageAt(parent, "Photo", UiKit.PhotoOrPlaceholder(path), new Vector2(0.5f, 0.5f), new Vector2(size, size), new Vector2(x, y), Color.white);
        }

        /// <summary>Заголовок раздела.</summary>
        public static void Heading(Transform parent, string text, float x, float y, float width = 640f)
        {
            Line(parent, text, 32, UiKit.Gold, x, y, width).fontStyle = FontStyles.Bold;
        }
    }
}
