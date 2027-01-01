using System.Collections.Generic;
using System.Text;
using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.World
{
    /// <summary>
    /// Вокзал «Амбулаторная» из МОДУЛЬНЫХ ассетов.
    ///
    /// Модули ищутся в <c>Resources/Atagi/Station/&lt;имя&gt;</c> — это могут быть как готовые
    /// префабы, так и FBX-модели (Unity отдаёт их как GameObject), скачанные из:
    /// Quaternius (CC0), Kenney, Poly Pizza, Unity Asset Store (Essentials), Sketchfab (CC0).
    ///
    /// Если кита в проекте нет — ставится только перрон-площадка (ровная плита),
    /// никаких «зданий из кубов». Список ожидаемых модулей пишется в Console.
    /// </summary>
    public sealed class StationKit : MonoBehaviour
    {
        public const string ResourceRoot = "Atagi/Station";

        [Header("Размеры перронной зоны")]
        [SerializeField] private float platformLength = 92f;
        [SerializeField] private float platformWidth = 18f;
        [SerializeField] private float platformOffsetY = 0.25f;

        [Header("Раскладка")]
        [SerializeField] private int benchCount = 8;
        [SerializeField] private int lampCount = 10;
        [SerializeField] private int binCount = 6;
        [SerializeField] private bool buildOnAwake = true;

        private readonly List<string> _missing = new List<string>();
        private Dictionary<string, GameObject> _index;

        /// <summary>Сколько модулей реально установлено.</summary>
        public int ModulesSpawned { get; private set; }

        /// <summary>Кит найден хотя бы частично.</summary>
        public bool HasKit { get { return ModulesSpawned > 0; } }

        /// <summary>Модули, которых не нашлось в Resources (для отчёта и подсказки).</summary>
        public IList<string> MissingModules { get { return _missing; } }

        public float PlatformLength { get { return platformLength; } }
        public float PlatformWidth { get { return platformWidth; } }

        /// <summary>Точка «центр перрона» — подходит для спавна игроков и метки на миникарте.</summary>
        public Vector3 PlatformCenter { get { return transform.position + new Vector3(0f, platformOffsetY, 0f); } }

        /// <summary>Позиция здания вокзала (для метки на миникарте).</summary>
        public Vector3 BuildingCenter { get { return transform.position + new Vector3(0f, 0f, platformWidth * 1.5f); } }

        private void Awake()
        {
            if (buildOnAwake)
                Build();
        }

        /// <summary>Собрать вокзал. Вызывается из генератора сцены и из Awake.</summary>
        public void Build()
        {
            ClearChildren();
            BuildIndex();

            ModulesSpawned = 0;
            _missing.Clear();

            var layout = BuildLayout();

            for (int i = 0; i < layout.Count; i++)
                Spawn(layout[i]);

            if (!HasKit)
                BuildFallbackPlatform();
            else
                AtagiLog.Info("[Atagi] Вокзал собран из кита: модулей " + ModulesSpawned +
                              (_missing.Count > 0 ? ", не найдено: " + string.Join(", ", _missing.ToArray()) : string.Empty));

            if (_missing.Count > 0)
                AtagiLog.Warn("[Atagi] Отсутствуют модули вокзала: " + string.Join(", ", _missing.ToArray()) +
                              ". Положите FBX/префабы в Assets/Atagi/Resources/" + ResourceRoot + "/ (см. docs/ASSET_IMPORT_PLAYBOOK.md).");
        }

        /// <summary>Список модулей: имя в Resources, позиция, поворот.</summary>
        private List<Slot> BuildLayout()
        {
            var layout = new List<Slot>();
            float halfLength = platformLength * 0.5f;

            // --- Перрон и пути -------------------------------------------------
            layout.Add(new Slot("platform", new Vector3(0f, platformOffsetY, 0f), 0f));
            layout.Add(new Slot("canopy", new Vector3(0f, platformOffsetY, 6f), 0f));
            layout.Add(new Slot("rail", new Vector3(0f, 0f, -11f), 0f));
            layout.Add(new Slot("rail", new Vector3(0f, 0f, -16.5f), 0f));

            // --- Здание вокзала и вывеска --------------------------------------
            layout.Add(new Slot("station_building", new Vector3(0f, 0f, platformWidth), 180f));
            layout.Add(new Slot("sign", new Vector3(0f, platformOffsetY, platformWidth * 0.45f), 0f));

            // --- Скамейки вдоль перрона ----------------------------------------
            for (int i = 0; i < benchCount; i++)
            {
                float t = benchCount > 1 ? (float)i / (benchCount - 1) : 0.5f;
                float x = Mathf.Lerp(-halfLength + 10f, halfLength - 10f, t);
                layout.Add(new Slot("bench", new Vector3(x, platformOffsetY, 8.5f), 180f));
            }

            // --- Фонари по краю перрона ----------------------------------------
            for (int i = 0; i < lampCount; i++)
            {
                float t = lampCount > 1 ? (float)i / (lampCount - 1) : 0.5f;
                float x = Mathf.Lerp(-halfLength + 6f, halfLength - 6f, t);
                layout.Add(new Slot("lamp", new Vector3(x, platformOffsetY, 10.2f), 0f));
            }

            // --- Урны между скамейками -----------------------------------------
            for (int i = 0; i < binCount; i++)
            {
                float t = binCount > 1 ? (float)i / (binCount - 1) : 0.5f;
                float x = Mathf.Lerp(-halfLength + 14f, halfLength - 14f, t);
                layout.Add(new Slot("bin", new Vector3(x, platformOffsetY, 7.2f), 0f));
            }

            // --- Дороги/проезд перед вокзалом (кит Kenney City Kit Roads) ----------
            for (int i = 0; i < 6; i++)
            {
                float z = platformWidth + 6f + i * 8f;
                layout.Add(new Slot("road", new Vector3(0f, 0f, z), 0f));
            }

            return layout;
        }

        private void Spawn(Slot slot)
        {
            GameObject prefab = Resolve(slot.Prefab);

            if (prefab == null)
            {
                if (!_missing.Contains(slot.Prefab))
                    _missing.Add(slot.Prefab);

                return;
            }

            var instance = Instantiate(prefab, transform, false);
            instance.name = slot.Prefab;
            instance.transform.localPosition = slot.Position;
            instance.transform.localRotation = Quaternion.Euler(0f, slot.Yaw, 0f);

            EnsureColliders(instance);

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            ModulesSpawned++;
        }

        /// <summary>Индекс всех префабов/моделей кита по имени в нижнем регистре.</summary>
        private void BuildIndex()
        {
            _index = new Dictionary<string, GameObject>();

            GameObject[] all = Resources.LoadAll<GameObject>(ResourceRoot);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null)
                    continue;

                string key = all[i].name.ToLowerInvariant();

                if (!_index.ContainsKey(key))
                    _index.Add(key, all[i]);
            }
        }

        /// <summary>Модуль по роли: сначала точное имя, потом ключевые слова.</summary>
        private GameObject Resolve(string role)
        {
            if (_index == null)
                BuildIndex();

            GameObject exact;

            if (_index.TryGetValue(role, out exact))
                return exact;

            string[] keywords = KeywordsFor(role);

            for (int k = 0; k < keywords.Length; k++)
            {
                foreach (KeyValuePair<string, GameObject> pair in _index)
                {
                    if (pair.Key.Contains(keywords[k]))
                        return pair.Value;
                }
            }

            return null;
        }

        private static string[] KeywordsFor(string role)
        {
            switch (role)
            {
                case "platform": return new[] { "platform", "perron", "pavement", "floor" };
                case "rail": return new[] { "rail", "track", "sleeper", "train" };
                case "station_building": return new[] { "building", "station", "depot", "hall" };
                case "canopy": return new[] { "canopy", "roof", "awning", "shelter" };
                case "sign": return new[] { "sign", "billboard", "panel" };
                case "bench": return new[] { "bench", "seat" };
                case "lamp": return new[] { "lamp", "light", "post" };
                case "bin": return new[] { "bin", "trash", "barrel" };
                case "road": return new[] { "road", "street", "asphalt", "sidewalk" };
                default: return new string[0];
            }
        }

        /// <summary>Гарантирует физику: у каждого меша модуля появляется коллайдер.</summary>
        public static void EnsureColliders(GameObject root)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter filter = filters[i];

                if (filter == null || filter.sharedMesh == null)
                    continue;

                if (filter.GetComponent<Collider>() != null)
                    continue;

                var meshCollider = filter.gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = filter.sharedMesh;
                meshCollider.convex = false;
            }

            var skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            for (int i = 0; i < skinned.Length; i++)
            {
                if (skinned[i] == null || skinned[i].GetComponent<Collider>() != null)
                    continue;

                var capsule = skinned[i].gameObject.AddComponent<CapsuleCollider>();
                Bounds bounds = skinned[i].bounds;
                capsule.center = skinned[i].transform.InverseTransformPoint(bounds.center);
                capsule.height = Mathf.Max(0.2f, bounds.size.y);
                capsule.radius = Mathf.Max(0.1f, Mathf.Max(bounds.size.x, bounds.size.z) * 0.5f);
            }
        }

        /// <summary>Перрон-площадка, если кита ещё нет: ровная плита + бортик-коллайдеры.</summary>
        private void BuildFallbackPlatform()
        {
            var slab = new GameObject("Platform_Slab");
            slab.transform.SetParent(transform, false);
            slab.transform.localPosition = new Vector3(0f, platformOffsetY * 0.5f, 0f);

            var meshFilter = slab.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = BuildBoxMesh(new Vector3(platformLength, platformOffsetY, platformWidth));

            var meshRenderer = slab.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = CreateConcreteMaterial();

            var boxCollider = slab.AddComponent<BoxCollider>();
            boxCollider.size = new Vector3(platformLength, platformOffsetY, platformWidth);

            AtagiLog.Warn("[Atagi] Кит вокзала пуст — стоит только перрон-площадка. " +
                          "Проверьте, что папка Assets/Atagi/Resources/" + ResourceRoot + " существует и содержит модули.");
        }

        private static Mesh BuildBoxMesh(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var vertices = new Vector3[]
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
                new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z),
                new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z),
                new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };

            var triangles = new int[]
            {
                0, 2, 1, 0, 3, 2,       // низ
                4, 5, 6, 4, 6, 7,       // верх
                0, 1, 5, 0, 5, 4,       // перед
                1, 2, 6, 1, 6, 5,       // право
                2, 3, 7, 2, 7, 6,       // зад
                3, 0, 4, 3, 4, 7        // лево
            };

            var mesh = new Mesh { name = "Atagi_PlatformBox" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material CreateConcreteMaterial()
        {
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Shader shader = pipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader != null ? shader : Shader.Find("Hidden/InternalErrorShader"));
            material.name = "Platform_Concrete";

            var color = new Color(0.58f, 0.60f, 0.63f, 1f);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.12f);

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.12f);

            return material;
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);

                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>Метка на миникарте: имя, позиция, радиус и цвет.</summary>
        public struct Landmark
        {
            public string Name;
            public Vector3 Position;
            public float Radius;
            public Color Color;
        }

        public Landmark[] GetLandmarks()
        {
            var result = new List<Landmark>();

            if (HasKit)
            {
                result.Add(new Landmark
                {
                    Name = "Вокзал",
                    Position = BuildingCenter,
                    Radius = 14f,
                    Color = new Color(0.95f, 0.84f, 0.56f, 1f)
                });

                result.Add(new Landmark
                {
                    Name = "Перрон",
                    Position = PlatformCenter,
                    Radius = platformLength * 0.5f,
                    Color = new Color(0.50f, 0.83f, 1f, 1f)
                });
            }

            return result.ToArray();
        }

        /// <summary>Строка-отчёт для меню/лога.</summary>
        public string Describe()
        {
            var builder = new StringBuilder();
            builder.Append("Модулей: ").Append(ModulesSpawned);

            if (_missing.Count > 0)
                builder.Append(" · нет: ").Append(string.Join(", ", _missing.ToArray()));

            return builder.ToString();
        }

        private struct Slot
        {
            public readonly string Prefab;
            public readonly Vector3 Position;
            public readonly float Yaw;

            public Slot(string prefab, Vector3 position, float yaw)
            {
                Prefab = prefab;
                Position = position;
                Yaw = yaw;
            }
        }
    }
}
