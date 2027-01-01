using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Atagi.Game.EditorTools
{
    /// <summary>
    /// Привязка текстур к моделям кита по ИМЕНАМ файлов.
    ///
    /// Паки (PSX models pack, Kenney, road-pack) идут как «модель + пачка PNG/JPG»,
    /// где материал модели называется так же, как текстура (Wood → Wood.jpg).
    /// Unity при импорте часто не находит их (файлы лежат в другой подпапке),
    /// поэтому связываем сами: материал без текстуры ищет файл со своим именем.
    ///
    /// Вызывается после скачивания пака, из проверки вокзала и перед сборкой сцены.
    /// </summary>
    public static class AtagiKitTextures
    {
        public const string StationFolder = "Assets/Atagi/Resources/Atagi/Station";

        /// <summary>Связывает текстуры со всеми моделями кита. Возвращает число привязанных.</summary>
        public static int RelinkAll()
        {
            if (!AssetDatabase.IsValidFolder(StationFolder))
                return 0;

            var textures = CollectTextures();

            if (textures.Count == 0)
            {
                Debug.LogWarning("[Atagi] В " + StationFolder + " нет текстур — модели будут однотонными. " +
                                 "Нажмите Atagi → 1 (скачать ассеты из Drive).");
                return 0;
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { StationFolder });
            int linked = 0;
            int missing = 0;

            for (int i = 0; i < modelGuids.Length; i++)
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(modelGuids[i]);

                if (!modelPath.ToLowerInvariant().EndsWith(".fbx"))
                    continue;

                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);

                for (int a = 0; a < assets.Length; a++)
                {
                    var material = assets[a] as Material;

                    if (material == null)
                        continue;

                    if (material.mainTexture != null)
                        continue;

                    Texture2D texture = FindTexture(textures, material.name);

                    if (texture == null)
                    {
                        missing++;
                        continue;
                    }

                    material.mainTexture = texture;

                    if (material.HasProperty("_BaseMap"))
                        material.SetTexture("_BaseMap", texture);

                    if (material.HasProperty("_MainTex"))
                        material.SetTexture("_MainTex", texture);

                    EditorUtility.SetDirty(material);
                    linked++;
                }
            }

            if (linked > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("<b>[Atagi] Текстур привязано: " + linked + "</b>" +
                          (missing > 0 ? " · без текстуры осталось материалов: " + missing : string.Empty));
            }
            else
            {
                Debug.Log("[Atagi] Текстуры кита уже привязаны (или материалы их не требуют).");
            }

            return linked;
        }

        private static Dictionary<string, Texture2D> CollectTextures()
        {
            var result = new Dictionary<string, Texture2D>();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { StationFolder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                if (string.IsNullOrEmpty(name) || result.ContainsKey(name))
                    continue;

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

                if (texture != null)
                    result.Add(name, texture);
            }

            return result;
        }

        private static Texture2D FindTexture(Dictionary<string, Texture2D> textures, string materialName)
        {
            string name = Normalize(materialName);

            if (string.IsNullOrEmpty(name))
                return null;

            Texture2D exact;

            if (textures.TryGetValue(name, out exact))
                return exact;

            // «Wood_01» → «Wood», «Shelf_Store_02» → «Shelf_Store»
            string trimmed = TrimSuffix(name);

            if (!string.IsNullOrEmpty(trimmed) && textures.TryGetValue(trimmed, out exact))
                return exact;

            // Частичное совпадение: берём самый длинный ключ, который начинается с имени материала.
            string bestKey = null;
            int bestLength = 0;

            foreach (KeyValuePair<string, Texture2D> pair in textures)
            {
                if (pair.Key.StartsWith(trimmed) && pair.Key.Length > bestLength)
                {
                    bestLength = pair.Key.Length;
                    bestKey = pair.Key;
                }
            }

            return bestKey != null ? textures[bestKey] : null;
        }

        private static string Normalize(string materialName)
        {
            if (string.IsNullOrEmpty(materialName))
                return null;

            string name = materialName.ToLowerInvariant();

            int bracket = name.IndexOf(" (");

            if (bracket > 0)
                name = name.Substring(0, bracket);

            name = name.Replace("material", string.Empty).Replace("mat", string.Empty).Trim();

            if (name.StartsWith("m_"))
                name = name.Substring(2);

            return name.Trim('_', '-', ' ');
        }

        private static string TrimSuffix(string name)
        {
            int index = name.Length;

            while (index > 0)
            {
                char c = name[index - 1];

                if (char.IsDigit(c) || c == '_' || c == '-' || c == '.')
                    index--;
                else
                    break;
            }

            return index > 0 ? name.Substring(0, index) : name;
        }
    }
}
