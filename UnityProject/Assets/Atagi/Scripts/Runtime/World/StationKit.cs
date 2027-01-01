using System.Collections.Generic;
using System.Text;
using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.World
{
    /// <summary>
    /// Вокзал «Амбулаторная» из МОДУЛЬНЫХ ассетов (Kenney City Kit / Roads, Quaternius, Poly Pizza).
    ///
    /// Главное отличие от первой версии: модули не «ставятся на глаз по центру пивота»,
    /// а измеряются по реальным габаритам (Bounds) и:
    ///  • перрон замащивается сеткой плиток ровно по размеру модуля;
    ///  • каждый объект прижимается низом к поверхности перрона (ничего не висит и не тонет);
    ///  • здание, навес на колоннах, фонари, лавки и вывеска собираются вокруг точки спавна;
    ///  • на все модули вешается единая палитра кита (colormap), поэтому они не серые.
    ///
    /// Если кита нет — ставится только перрон-плита (с предупреждением), никаких зданий из кубов.
    /// </summary>
    public sealed class StationKit : MonoBehaviour
    {
        public const string ResourceRoot = "Atagi/Station";

        [Header("Перрон")]
        [SerializeField] private float platformLength = 96f;
        [SerializeField] private float platformWidth = 22f;
        [SerializeField] private float platformOffsetY = 0.22f;

        [Header("Что ставим")]
        [SerializeField] private int buildingCount = 3;
        [SerializeField] private int benchCount = 6;
        [SerializeField] private int lampCount = 8;
        [SerializeField] private bool buildOnAwake = true;

        [Header("Вид")]
        [SerializeField] private bool useKitPalette = true;
        [SerializeField] private bool showSign = true;
        [SerializeField] private bool addLampLights = true;

        private readonly List<string> _missing = new List<string>();
        private Dictionary<string, GameObject> _index;
        private Material _palette;

        /// <summary>Сколько объектов реально установлено.</summary>
        public int ModulesSpawned { get; private set; }

        public bool HasKit { get { return ModulesSpawned > 0; } }
        public IList<string> MissingModules { get { return _missing; } }
        public float PlatformLength { get { return platformLength; } }
        public float PlatformWidth { get { return platformWidth; } }

        /// <summary>Центр перрона — точка спавна игроков и метка на миникарте.</summary>
        public Vector3 PlatformCenter { get { return transform.position + new Vector3(0f, platformOffsetY, 0f); } }

        /// <summary>Здание вокзала (метка на миникарте).</summary>
        public Vector3 BuildingCenter { get { return transform.position + new Vector3(0f, 0f, platformWidth * 0.62f); } }

        private void Awake()
        {
            if (buildOnAwake)
                Build();
        }

        /// <summary>Собрать вокзал (вызывается из Awake и из генератора сцены).</summary>
        public void Build()
        {
            ClearChildren();
            BuildIndex();

            ModulesSpawned = 0;
            _missing.Clear();
            _palette = useKitPalette ? FindPaletteMaterial() : null;

            if (_index.Count == 0)
            {
                BuildFallbackPlatform();
                AtagiLog.Warn("[Atagi] Кит вокзала не найден в Resources/" + ResourceRoot +
                              ". Нажмите Atagi → 0.2 (скачать вокзал) и Atagi → 3, затем Atagi → 1.");
                return;
            }

            ReportKitContents();

            BuildGround();
            BuildRails();
            BuildStationBuilding();
            BuildCanopy();
            BuildFurniture();

            if (showSign)
                BuildSign();

            AtagiLog.Info("[Atagi] Вокзал «Амбулаторная»: объектов " + ModulesSpawned +
                          (_missing.Count > 0
                              ? ", не найдено: " + string.Join(", ", _missing.ToArray())
                              : string.Empty));
        }

        // ---------------------------------------------------------------- киты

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

        private void ReportKitContents()
        {
            if (_index.Count == 0)
                return;

            var names = new List<string>(_index.Keys);
            names.Sort();

            int limit = Mathf.Min(24, names.Count);
            var preview = new StringBuilder();

            for (int i = 0; i < limit; i++)
            {
                if (i > 0)
                    preview.Append(", ");

                preview.Append(names[i]);
            }

            AtagiLog.Info("[Atagi] Моделей кита: " + names.Count + " → " + preview +
                          (names.Count > limit ? ", …" : string.Empty));
        }

        /// <summary>Модуль по роли: точное имя, затем ключевые слова.</summary>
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

            NoteMissing(role);
            return null;
        }

        private void NoteMissing(string role)
        {
            if (!_missing.Contains(role))
                _missing.Add(role);
        }

        private static string[] KeywordsFor(string role)
        {
            switch (role)
            {
                case "ground": return new[] { "tile", "pavement", "sidewalk", "plaza", "square", "floor", "ground", "road-straight", "road" };
                case "rail": return new[] { "rail", "track", "sleeper", "train" };
                case "station_building": return new[] { "building-a", "building-b", "building", "station", "hall", "depot" };
                case "canopy": return new[] { "overhang", "awning", "roof", "canopy", "shelter" };
                case "column": return new[] { "column", "pillar" };
                case "bench": return new[] { "bench", "seat", "planter" };
                case "lamp": return new[] { "streetlight", "street-light", "light", "lamp", "lamp-post" };
                case "bin": return new[] { "bin", "trash", "barrel" };
                default: return new string[0];
            }
        }

        // ------------------------------------------------------------ перрон

        private void BuildGround()
        {
            GameObject ground = Resolve("ground");

            if (ground == null)
            {
                BuildFallbackPlatform();
                return;
            }

            float cellX, cellZ;

            if (!Measure(ground, out cellX, out cellZ))
            {
                cellX = 8f;
                cellZ = 8f;
            }

            int countX = Mathf.Clamp(Mathf.CeilToInt(platformLength / cellX), 1, 40);
            int countZ = Mathf.Clamp(Mathf.CeilToInt(platformWidth / cellZ), 1, 20);

            float startX = -(countX - 1) * cellX * 0.5f;
            float startZ = -(countZ - 1) * cellZ * 0.5f;

            for (int x = 0; x < countX; x++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    var position = new Vector3(startX + x * cellX, platformOffsetY, startZ + z * cellZ);
                    SpawnModule(ground, position, 0f, true);
                }
            }
        }

        private void BuildRails()
        {
            GameObject rail = Resolve("rail");

            if (rail == null)
                return;

            float cellX, cellZ;

            if (!Measure(rail, out cellX, out cellZ))
            {
                cellX = 8f;
                cellZ = 4f;
            }

            int count = Mathf.Clamp(Mathf.CeilToInt(platformLength / cellX), 1, 40);
            float startX = -(count - 1) * cellX * 0.5f;

            for (int line = 0; line < 2; line++)
            {
                float z = -platformWidth * 0.5f - 3f - line * Mathf.Max(3f, cellZ + 1.5f);

                for (int i = 0; i < count; i++)
                    SpawnModule(rail, new Vector3(startX + i * cellX, 0f, z), 0f, true);
            }
        }

        private void BuildStationBuilding()
        {
            GameObject building = Resolve("station_building");

            if (building == null)
                return;

            float sizeX, sizeZ;

            if (!Measure(building, out sizeX, out sizeZ))
            {
                sizeX = 14f;
                sizeZ = 12f;
            }

            int count = Mathf.Clamp(buildingCount, 1, 5);
            float z = platformWidth * 0.5f + sizeZ * 0.5f - 2f;

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * (sizeX + 3f);
                SpawnModule(building, new Vector3(offset, 0f, z), 180f, true);
            }
        }

        private void BuildCanopy()
        {
            GameObject column = Resolve("column");
            GameObject roof = Resolve("canopy");

            if (column == null && roof == null)
                return;

            float columnHeight = column != null ? MeasureHeight(column, 3.4f) : 3.4f;

            int count = Mathf.Clamp(Mathf.RoundToInt(platformLength / 9f), 3, 24);
            float span = platformLength - 16f;
            float startX = -span * 0.5f;
            float z = platformWidth * 0.18f;

            for (int i = 0; i < count; i++)
            {
                float x = startX + span * (count > 1 ? (float)i / (count - 1) : 0.5f);

                if (column != null)
                {
                    SpawnModule(column, new Vector3(x, platformOffsetY, z - 3.4f), 0f, true);
                    SpawnModule(column, new Vector3(x, platformOffsetY, z + 3.4f), 0f, true);
                }

                if (roof != null)
                    SpawnModule(roof, new Vector3(x, platformOffsetY + columnHeight, z), 0f, false);
            }
        }

        private void BuildFurniture()
        {
            GameObject bench = Resolve("bench");

            if (bench != null)
            {
                int count = Mathf.Clamp(benchCount, 1, 16);
                float span = platformLength - 24f;

                for (int i = 0; i < count; i++)
                {
                    float x = -span * 0.5f + span * (count > 1 ? (float)i / (count - 1) : 0.5f);
                    SpawnModule(bench, new Vector3(x, platformOffsetY, platformWidth * 0.34f), 180f, true);
                }
            }

            GameObject lamp = Resolve("lamp");

            if (lamp != null)
            {
                int count = Mathf.Clamp(lampCount, 1, 20);
                float span = platformLength - 20f;

                for (int i = 0; i < count; i++)
                {
                    float x = -span * 0.5f + span * (count > 1 ? (float)i / (count - 1) : 0.5f);
                    var position = new Vector3(x, platformOffsetY, platformWidth * 0.42f);
                    GameObject post = SpawnModule(lamp, position, 0f, true);

                    if (addLampLights && post != null && i % 2 == 0)
                        AddLampLight(post);
                }
            }

            GameObject bin = Resolve("bin");

            if (bin != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 12f;
                    SpawnModule(bin, new Vector3(x, platformOffsetY, platformWidth * 0.28f), 0f, true);
                }
            }
        }

        private static void AddLampLight(GameObject post)
        {
            if (post == null || post.GetComponentInChildren<Light>(true) != null)
                return;

            var lightGo = new GameObject("LampLight");
            lightGo.transform.SetParent(post.transform, false);

            if (TryGetBounds(post, out Bounds bounds))
            {
                Vector3 local = post.transform.InverseTransformPoint(bounds.center);
                lightGo.transform.localPosition = new Vector3(local.x, local.y + bounds.size.y * 0.45f, local.z);
            }
            else
            {
                lightGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            }

            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 16f;
            light.intensity = 2.6f;
            light.color = new Color(1f, 0.86f, 0.62f);
            light.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ вывеска

        private void BuildSign()
        {
            var root = new GameObject("StationSign");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, platformWidth * 0.5f + 4.6f, platformWidth * 0.5f + 1.2f);
            root.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var plate = new GameObject("Plate");
            plate.transform.SetParent(root.transform, false);

            var filter = plate.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildBoxMesh(new Vector3(17f, 2.4f, 0.28f));

            var renderer = plate.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreatePlateMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var collider = plate.AddComponent<BoxCollider>();
            collider.size = new Vector3(17f, 2.4f, 0.28f);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(root.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.17f);

            var text = textGo.AddComponent<TextMesh>();
            text.font = Atagi.Game.UI.UiKit.DefaultFont;
            text.fontSize = 72;
            text.characterSize = 0.3f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.97f, 0.98f, 1f, 1f);
            text.text = "АМБУЛАТОРНАЯ";

            var textRenderer = textGo.GetComponent<MeshRenderer>();

            if (textRenderer != null)
            {
                textRenderer.sharedMaterial = text.font != null ? text.font.material : textRenderer.sharedMaterial;
                textRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                textRenderer.receiveShadows = false;
            }

            ModulesSpawned++;
        }

        // --------------------------------------------------------- размещение

        private GameObject SpawnModule(GameObject prefab, Vector3 localPosition, float yaw, bool snapToGround)
        {
            if (prefab == null)
                return null;

            var instance = Instantiate(prefab, transform, false);
            instance.name = prefab.name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            ApplyPalette(instance);

            if (snapToGround && TryGetBounds(instance, out Bounds bounds))
            {
                float groundY = transform.position.y + localPosition.y;
                instance.transform.position += Vector3.up * (groundY - bounds.min.y);
            }

            EnsureColliders(instance);

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            ModulesSpawned++;
            return instance;
        }

        private static bool TryGetBounds(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool any = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null || renderer is ParticleSystemRenderer || renderer is TrailRenderer)
                    continue;

                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return any;
        }

        private static bool Measure(GameObject prefab, out float sizeX, out float sizeZ)
        {
            sizeX = 0f;
            sizeZ = 0f;

            GameObject probe = Instantiate(prefab);

            bool ok = TryGetBounds(probe, out Bounds bounds);

            if (Application.isPlaying)
                Destroy(probe);
            else
                DestroyImmediate(probe);

            if (!ok)
                return false;

            sizeX = Mathf.Max(1f, bounds.size.x);
            sizeZ = Mathf.Max(1f, bounds.size.z);
            return true;
        }

        private static float MeasureHeight(GameObject prefab, float fallback)
        {
            GameObject probe = Instantiate(prefab);

            bool ok = TryGetBounds(probe, out Bounds bounds);

            if (Application.isPlaying)
                Destroy(probe);
            else
                DestroyImmediate(probe);

            return ok ? Mathf.Max(1f, bounds.size.y) : fallback;
        }

        // ----------------------------------------------------------- палитра

        private Material FindPaletteMaterial()
        {
            Texture2D palette = FindKitTexture();

            if (palette == null)
                return null;

            Shader shader = ShaderForLit();

            if (shader == null)
                return null;

            var material = new Material(shader) { name = "M_StationKit" };
            ApplyTexture(material, palette);

            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.08f);

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.08f);

            return material;
        }

        private Texture2D FindKitTexture()
        {
            var textures = Resources.LoadAll<Texture2D>(ResourceRoot);

            Texture2D fallback = null;

            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] == null)
                    continue;

                string name = textures[i].name.ToLowerInvariant();

                if (name.Contains("colormap") || name.Contains("palette") || name.Contains("color-map"))
                    return textures[i];

                if (fallback == null && (name.Contains("texture") || name.Contains("atlas")))
                    fallback = textures[i];
            }

            return fallback;
        }

        private void ApplyPalette(GameObject instance)
        {
            if (_palette == null)
                return;

            var renderers = instance.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i] is ParticleSystemRenderer)
                    continue;

                Material[] materials = renderers[i].sharedMaterials;

                if (materials.Length == 0)
                {
                    renderers[i].sharedMaterial = _palette;
                    continue;
                }

                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null || materials[m].mainTexture == null)
                        materials[m] = _palette;
                }

                renderers[i].sharedMaterials = materials;
            }
        }

        private static void ApplyTexture(Material material, Texture2D texture)
        {
            material.mainTexture = texture;

            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
        }

        private static Shader ShaderForLit()
        {
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
            {
                Shader urp = Shader.Find("Universal Render Pipeline/Lit");

                if (urp != null)
                    return urp;
            }

            Shader standard = Shader.Find("Standard");

            if (standard != null)
                return standard;

            return Shader.Find("Legacy Shaders/Diffuse");
        }

        // ---------------------------------------------------------- коллайдеры

        /// <summary>
        /// Физика модулей: BoxCollider по габаритам каждого меша.
        /// MeshCollider намеренно не используется — FBX-меши не Read/Write и MeshCollider на них не работает.
        /// </summary>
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

                Bounds local = filter.sharedMesh.bounds;

                var box = filter.gameObject.AddComponent<BoxCollider>();
                box.center = local.center;
                box.size = Vector3.Max(local.size, new Vector3(0.05f, 0.05f, 0.05f));
            }
        }

        // ------------------------------------------------------------ заглушка

        /// <summary>Перрон-плита, если кита ещё нет (единственный разрешённый не-FBX объект).</summary>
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

            AtagiLog.Warn("[Atagi] Перрон стоит плитой-заглушкой: модулей кита нет. " +
                          "Нажмите Atagi → 0.2, затем Atagi → 1.");
        }

        private static Mesh BuildBoxMesh(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var vertices = new[]
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
                new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z),
                new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z),
                new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };

            var triangles = new[]
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7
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
            Shader shader = ShaderForLit();

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            material.name = "Platform_Concrete";

            var color = new Color(0.58f, 0.60f, 0.63f, 1f);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            return material;
        }

        private static Material CreatePlateMaterial()
        {
            Shader shader = ShaderForLit();

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            material.name = "StationSignPlate";

            var color = new Color(0.07f, 0.12f, 0.18f, 1f);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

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

        // ----------------------------------------------------------- метки/лог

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

        /// <summary>Строка-отчёт для меню и лога.</summary>
        public string Describe()
        {
            var builder = new StringBuilder();
            builder.Append("объектов ").Append(ModulesSpawned);

            if (_missing.Count > 0)
                builder.Append(" · нет: ").Append(string.Join(", ", _missing.ToArray()));

            return builder.ToString();
        }
    }
}
