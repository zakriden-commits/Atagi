using System.Collections.Generic;
using System.Text;
using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.World
{
    /// <summary>
    /// Вокзал «Амбулаторная» из МОДУЛЬНЫХ ассетов (Kenney City Kit, Quaternius, Poly Pizza).
    ///
    /// Ключевое: роль модуля определяется не только по имени файла, но и по ГЕОМЕТРИИ.
    /// Если в ките нет файла «building», вокзалом станет самый высокий модуль, перроном —
    /// самый плоский и широкий, колоннами — самые тонкие и высокие. Поэтому вокзал
    /// собирается из любого набора моделей, а не превращается в пустую плиту.
    ///
    /// Каждый модуль меряется по реальным габаритам (Bounds), прижимается низом к земле,
    /// мастится сеткой нужного размера, получает коллайдер и единую палитру кита (colormap).
    /// </summary>
    public sealed class StationKit : MonoBehaviour
    {
        public const string ResourceRoot = "Atagi/Station";

        [Header("Перрон")]
        [SerializeField] private float platformLength = 64f;
        [SerializeField] private float platformWidth = 16f;
        [SerializeField] private float platformOffsetY = 0.22f;

        [Header("Что ставим")]
        [SerializeField] private int buildingCount = 3;
        [SerializeField] private int benchCount = 5;
        [SerializeField] private int lampCount = 7;
        [SerializeField] private int propCount = 10;
        [SerializeField] private bool buildOnAwake = true;

        [Header("Вид")]
        [SerializeField] private bool useKitPalette = true;
        [SerializeField] private bool showSign = true;
        [SerializeField] private bool addLampLights = true;

        private readonly List<string> _missing = new List<string>();
        private Dictionary<string, GameObject> _index;
        private List<KitModule> _modules;
        private Material _palette;
        private readonly Dictionary<string, Material> _flatMaterials = new Dictionary<string, Material>();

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

        /// <summary>Модуль кита: либо целый FBX, либо одна деталь внутри «пака» (road-pack.fbx).</summary>
        private sealed class KitModule
        {
            public GameObject Pack;
            public string ChildPath;
            public string Name;
            public Vector3 Size;

            public float Area { get { return Size.x * Size.z; } }
            public float Footprint { get { return Mathf.Min(Size.x, Size.z); } }

            public string Label
            {
                get
                {
                    return Name + " (" + Size.x.ToString("0.0") + "×" + Size.y.ToString("0.0") + "×" + Size.z.ToString("0.0") + ")";
                }
            }
        }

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
            BuildModuleList();

            ModulesSpawned = 0;
            _missing.Clear();
            _palette = useKitPalette ? FindPaletteMaterial() : null;

            if (_modules.Count == 0)
            {
                BuildFallbackPlatform();
                AtagiLog.Warn("[Atagi] Кит вокзала пуст: в Resources/" + ResourceRoot + " нет моделей. " +
                              "Нажмите Atagi → 0.2, затем Atagi → 1.");
                return;
            }

            ReportKitContents();

            var used = new List<string>();

            KitModule building = Choose("station_building", used,
                m => m.Size.y >= 2.8f,
                m => m.Size.y * Mathf.Max(1f, m.Area));

            KitModule ground = Choose("ground", used,
                m => m.Size.y <= 1.8f && m.Area >= 4f,
                m => m.Area);

            KitModule column = Choose("column", used,
                m => m.Size.y >= 2.2f && m.Footprint <= 1.4f,
                m => m.Size.y);

            KitModule roof = Choose("canopy", used,
                m => m.Size.y <= 1.8f && m.Area >= 6f,
                m => m.Area);

            KitModule bench = Choose("bench", used,
                m => m.Size.y >= 0.25f && m.Size.y <= 1.9f && m.Area >= 1.2f && m.Area <= 20f,
                m => m.Area);

            KitModule lamp = Choose("lamp", used,
                m => m.Size.y >= 2.2f && Mathf.Max(m.Size.x, m.Size.z) <= 1.6f,
                m => m.Size.y);

            // Пути — только настоящий модуль пути (по имени): плитка/лавка вместо рельсов смотрится плохо.
            KitModule rail = Choose("rail", used, m => false, m => 0f);

            AtagiLog.Info("[Atagi] Кит вокзала: здание=" + Label(building) + ", перрон=" + Label(ground) +
                          ", колонна=" + Label(column) + ", навес=" + Label(roof) +
                          ", лавка=" + Label(bench) + ", фонарь=" + Label(lamp) + ", путь=" + Label(rail));

            BuildGround(ground);

            if (ground == null)
                BuildFallbackPlatform();

            if (rail != null)
                BuildRails(rail);

            BuildStationBuilding(building);
            BuildCanopy(column, roof);
            BuildFurniture(bench, lamp);
            BuildProps(used);

            if (showSign)
                BuildSign();

            AtagiLog.Info("[Atagi] Вокзал «Амбулаторная» собран: объектов " + ModulesSpawned +
                          (_missing.Count > 0 ? " · не нашлось ролей: " + string.Join(", ", _missing.ToArray()) : string.Empty));
        }

        private static string Label(KitModule module)
        {
            return module != null ? module.Label : "нет";
        }

        // --------------------------------------------------------------- выбор

        /// <summary>
        /// Ищет модуль под роль: сначала по имени файла, затем по геометрии среди не занятых.
        /// </summary>
        private KitModule Choose(string role, List<string> used, System.Func<KitModule, bool> fits,
            System.Func<KitModule, float> score)
        {
            GameObject named = ResolveName(role);

            if (named != null)
            {
                KitModule byName = Find(named);

                if (byName != null && !used.Contains(byName.Name))
                {
                    used.Add(byName.Name);
                    return byName;
                }
            }

            KitModule best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < _modules.Count; i++)
            {
                KitModule module = _modules[i];

                if (used.Contains(module.Name) || !fits(module))
                    continue;

                float value = score(module);

                if (value > bestScore)
                {
                    bestScore = value;
                    best = module;
                }
            }

            if (best != null)
            {
                used.Add(best.Name);
                return best;
            }

            if (!_missing.Contains(role))
                _missing.Add(role);

            return null;
        }

        private KitModule Find(GameObject prefab)
        {
            if (prefab == null)
                return null;

            for (int i = 0; i < _modules.Count; i++)
            {
                if (_modules[i].Pack == prefab || _modules[i].Name == prefab.name)
                    return _modules[i];
            }

            return null;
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

        private void BuildModuleList()
        {
            _modules = new List<KitModule>();

            foreach (KeyValuePair<string, GameObject> pair in _index)
            {
                GameObject pack = pair.Value;

                if (pack.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                    continue;

                GameObject probe = Instantiate(pack);
                probe.transform.position = Vector3.zero;
                probe.transform.rotation = Quaternion.identity;

                List<PartBounds> parts = CollectParts(probe);

                if (parts.Count <= 1)
                {
                    if (TryGetBounds(probe, out Bounds whole))
                    {
                        _modules.Add(new KitModule
                        {
                            Pack = pack,
                            ChildPath = string.Empty,
                            Name = pair.Key,
                            Size = Sanitize(whole.size)
                        });
                    }
                }
                else
                {
                    // Пак с несколькими деталями: каждая деталь — отдельный модуль вокзала.
                    for (int i = 0; i < parts.Count; i++)
                    {
                        PartBounds part = parts[i];
                        string path = RelativePath(probe.transform, part.Root);

                        if (string.IsNullOrEmpty(path))
                            continue;

                        string name = part.Root.name.ToLowerInvariant();

                        if (string.IsNullOrEmpty(name))
                            name = "part_" + i;

                        _modules.Add(new KitModule
                        {
                            Pack = pack,
                            ChildPath = path,
                            Name = name,
                            Size = Sanitize(part.Bounds.size)
                        });
                    }
                }

                if (Application.isPlaying)
                    Destroy(probe);
                else
                    DestroyImmediate(probe);
            }

            _modules.Sort(delegate(KitModule a, KitModule b) { return b.Area.CompareTo(a.Area); });
        }

        private struct PartBounds
        {
            public Transform Root;
            public Bounds Bounds;
        }

        /// <summary>Детали пака: верхнеуровневые объекты под корнем, у которых есть рендерер.</summary>
        private static List<PartBounds> CollectParts(GameObject root)
        {
            var result = new List<PartBounds>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            var map = new Dictionary<Transform, Bounds>();

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null || renderer is ParticleSystemRenderer || renderer is TrailRenderer)
                    continue;

                Transform owner = renderer.transform;
                Transform top = owner;

                while (top.parent != null && top.parent != root.transform)
                    top = top.parent;

                if (top == root.transform)
                    continue;

                Bounds bounds = renderer.bounds;

                if (map.ContainsKey(top))
                {
                    Bounds merged = map[top];
                    merged.Encapsulate(bounds);
                    map[top] = merged;
                }
                else
                {
                    map[top] = bounds;
                }
            }

            foreach (KeyValuePair<Transform, Bounds> pair in map)
            {
                result.Add(new PartBounds { Root = pair.Key, Bounds = pair.Value });
            }

            result.Sort(delegate(PartBounds a, PartBounds b) { return b.Bounds.size.sqrMagnitude.CompareTo(a.Bounds.size.sqrMagnitude); });
            return result;
        }

        private static string RelativePath(Transform root, Transform target)
        {
            if (target == null || target == root)
                return string.Empty;

            var stack = new List<string>();
            Transform current = target;

            while (current != null && current != root)
            {
                stack.Add(current.name);
                current = current.parent;
            }

            if (current != root)
                return string.Empty;

            stack.Reverse();
            return string.Join("/", stack.ToArray());
        }

        private static Vector3 Sanitize(Vector3 size)
        {
            return new Vector3(
                Mathf.Max(0.01f, Mathf.Abs(size.x)),
                Mathf.Max(0.01f, Mathf.Abs(size.y)),
                Mathf.Max(0.01f, Mathf.Abs(size.z)));
        }

        private void ReportKitContents()
        {
            var builder = new StringBuilder();
            int limit = Mathf.Min(20, _modules.Count);

            for (int i = 0; i < limit; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                builder.Append(_modules[i].Label);
            }

            AtagiLog.Info("[Atagi] Модулей кита: " + _modules.Count + " → " + builder +
                          (_modules.Count > limit ? ", …" : string.Empty));
        }

        /// <summary>Модуль по роли: точное имя, затем ключевые слова.</summary>
        private GameObject ResolveName(string role)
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
                case "ground":
                    return new[] { "sidewalk", "pavement", "tile", "plaza", "floor", "road-straight", "straight", "road" };
                case "rail":
                    return new[] { "rail", "track", "sleeper" };
                case "station_building":
                    return new[] { "building", "station", "hall", "shop", "store", "warehouse" };
                case "canopy":
                    return new[] { "overhang", "awning", "roof", "canopy", "shelter", "bus stop", "bus-stop" };
                case "column":
                    return new[] { "column", "pillar", "pole" };
                case "bench":
                    return new[] { "bench", "seat", "planter" };
                case "lamp":
                    return new[] { "street lamp", "streetlamp", "streetlight", "street light", "lamp", "light" };
                default:
                    return new string[0];
            }
        }

        // ------------------------------------------------------------ перрон

        private void BuildGround(KitModule ground)
        {
            if (ground == null)
                return;

            float cellX = Mathf.Max(1.5f, ground.Size.x);
            float cellZ = Mathf.Max(1.5f, ground.Size.z);

            int countX = Mathf.Clamp(Mathf.CeilToInt(platformLength / cellX), 1, 48);
            int countZ = Mathf.Clamp(Mathf.CeilToInt(platformWidth / cellZ), 1, 24);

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

        private void BuildRails(KitModule rail)
        {
            if (rail == null)
                return;

            float cellX = Mathf.Max(1.5f, rail.Size.x);

            int count = Mathf.Clamp(Mathf.CeilToInt(platformLength / cellX), 1, 48);
            float startX = -(count - 1) * cellX * 0.5f;

            for (int line = 0; line < 2; line++)
            {
                float z = -platformWidth * 0.5f - 3f - line * Mathf.Max(3f, rail.Size.z + 1.5f);

                for (int i = 0; i < count; i++)
                    SpawnModule(rail, new Vector3(startX + i * cellX, 0f, z), 0f, true);
            }
        }

        private void BuildStationBuilding(KitModule building)
        {
            if (building == null)
                return;

            int fit = Mathf.FloorToInt(platformLength / Mathf.Max(4f, building.Size.x + 2.5f));
            int count = Mathf.Clamp(Mathf.Min(buildingCount, fit), 1, 4);
            float z = platformWidth * 0.5f + building.Size.z * 0.5f - 1.5f;

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * (building.Size.x + 2.5f);
                SpawnModule(building, new Vector3(offset, 0f, z), 180f, true);
            }
        }

        private void BuildCanopy(KitModule column, KitModule roof)
        {
            if (column == null && roof == null)
                return;

            float columnHeight = column != null ? column.Size.y : 3.4f;

            int count = Mathf.Clamp(Mathf.RoundToInt(platformLength / 8f), 3, 16);
            float span = platformLength - 14f;
            float startX = -span * 0.5f;
            float z = platformWidth * 0.1f;

            for (int i = 0; i < count; i++)
            {
                float x = startX + span * (count > 1 ? (float)i / (count - 1) : 0.5f);

                if (column != null)
                {
                    SpawnModule(column, new Vector3(x, platformOffsetY, z - 2.8f), 0f, true);
                    SpawnModule(column, new Vector3(x, platformOffsetY, z + 2.8f), 0f, true);
                }

                if (roof != null)
                    SpawnModule(roof, new Vector3(x, platformOffsetY + columnHeight, z), 0f, false);
            }
        }

        private void BuildFurniture(KitModule bench, KitModule lamp)
        {
            if (bench != null)
            {
                int count = Mathf.Clamp(benchCount, 1, 12);
                float span = platformLength - 22f;

                for (int i = 0; i < count; i++)
                {
                    float x = -span * 0.5f + span * (count > 1 ? (float)i / (count - 1) : 0.5f);
                    SpawnModule(bench, new Vector3(x, platformOffsetY, platformWidth * 0.3f), 180f, true);
                }
            }

            if (lamp != null)
            {
                int count = Mathf.Clamp(lampCount, 1, 16);
                float span = platformLength - 16f;

                for (int i = 0; i < count; i++)
                {
                    float x = -span * 0.5f + span * (count > 1 ? (float)i / (count - 1) : 0.5f);
                    GameObject post = SpawnModule(lamp, new Vector3(x, platformOffsetY, platformWidth * 0.42f), 0f, true);

                    if (addLampLights && post != null && i % 2 == 0)
                        AddLampLight(post);
                }
            }
        }

        /// <summary>
        /// Мелкие предметы кита (ящики, конусы, урны, знаки, барьеры) — по краю перрона.
        /// Каждый тип ставится один раз, чтобы не засорять платформу.
        /// </summary>
        private void BuildProps(List<string> used)
        {
            int placed = 0;
            int limit = Mathf.Clamp(propCount, 0, 20);
            float span = platformLength - 10f;

            for (int i = 0; i < _modules.Count && placed < limit; i++)
            {
                KitModule module = _modules[i];

                if (used.Contains(module.Name))
                    continue;

                float maxDimension = Mathf.Max(module.Size.x, Mathf.Max(module.Size.y, module.Size.z));

                if (maxDimension > 2.6f || module.Size.y < 0.1f)
                    continue;

                float t = limit > 1 ? (float)placed / (limit - 1) : 0.5f;
                float x = -span * 0.5f + span * t;
                float z = platformWidth * 0.36f;

                if (SpawnModule(module, new Vector3(x, platformOffsetY, z), 180f * (placed % 2), true) != null)
                {
                    used.Add(module.Name);
                    placed++;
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
            light.range = 15f;
            light.intensity = 2.4f;
            light.color = new Color(1f, 0.86f, 0.62f);
            light.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ вывеска

        private void BuildSign()
        {
            var root = new GameObject("StationSign");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, platformWidth * 0.5f + 4.2f, platformWidth * 0.5f + 0.8f);
            root.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var plate = new GameObject("Plate");
            plate.transform.SetParent(root.transform, false);

            var filter = plate.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildBoxMesh(new Vector3(13f, 2f, 0.24f));

            var renderer = plate.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreatePlateMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var collider = plate.AddComponent<BoxCollider>();
            collider.size = new Vector3(13f, 2f, 0.24f);

            // Две плоскости с текстом навстречу друг другу: читается с любой стороны.
            CreateSignText(root.transform, -0.15f, 0f);
            CreateSignText(root.transform, 0.15f, 180f);

            ModulesSpawned++;
        }

        private static void CreateSignText(Transform parent, float localZ, float yaw)
        {
            var textGo = new GameObject("SignText");
            textGo.transform.SetParent(parent, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, localZ);
            textGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var text = textGo.AddComponent<TextMesh>();
            text.font = Atagi.Game.UI.UiKit.DefaultFont;
            text.fontSize = 72;
            text.characterSize = 0.24f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.97f, 0.98f, 1f, 1f);
            text.text = "АМБУЛАТОРНАЯ";

            var renderer = textGo.GetComponent<MeshRenderer>();

            if (renderer != null)
            {
                renderer.sharedMaterial = text.font != null ? text.font.material : renderer.sharedMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        // --------------------------------------------------------- размещение

        /// <summary>
        /// Ставит модуль: если это деталь пака — вырезает её из общего FBX,
        /// затем центрирует по габаритам и прижимает низом к нужной высоте.
        /// </summary>
        private GameObject SpawnModule(KitModule module, Vector3 localPosition, float yaw, bool snapToGround)
        {
            if (module == null || module.Pack == null)
                return null;

            GameObject instance;

            if (string.IsNullOrEmpty(module.ChildPath))
            {
                instance = Instantiate(module.Pack, transform, false);
            }
            else
            {
                var pack = Instantiate(module.Pack, transform, false);
                pack.transform.localPosition = Vector3.zero;
                pack.transform.localRotation = Quaternion.identity;
                pack.transform.localScale = Vector3.one;

                Transform part = pack.transform.Find(module.ChildPath);

                if (part == null)
                {
                    RemoveObject(pack);
                    AtagiLog.Warn("[Atagi] Не нашёл деталь «" + module.ChildPath + "» в паке " + module.Pack.name);
                    return null;
                }

                part.SetParent(transform, false);
                instance = part.gameObject;
                RemoveObject(pack);
            }

            instance.name = module.Name;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localPosition = localPosition;

            ApplyPalette(instance);
            PlaceByBounds(instance, localPosition, snapToGround);
            EnsureColliders(instance);

            var renderers = instance.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            ModulesSpawned++;
            return instance;
        }

        /// <summary>Центрирует модуль по XZ и (если нужно) прижимает низ к поверхности.</summary>
        private void PlaceByBounds(GameObject instance, Vector3 localPosition, bool snapToGround)
        {
            if (!TryGetBounds(instance, out Bounds bounds))
                return;

            Vector3 target = transform.position + localPosition;
            Vector3 delta = new Vector3(target.x - bounds.center.x, 0f, target.z - bounds.center.z);

            if (snapToGround)
                delta.y = target.y - bounds.min.y;

            instance.transform.position += delta;
        }

        private static void RemoveObject(GameObject go)
        {
            if (go == null)
                return;

            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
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

        private static bool Measure(GameObject prefab, out Vector3 size)
        {
            size = Vector3.one;

            GameObject probe = Instantiate(prefab);
            probe.transform.position = Vector3.zero;

            bool ok = TryGetBounds(probe, out Bounds bounds);

            if (Application.isPlaying)
                Destroy(probe);
            else
                DestroyImmediate(probe);

            if (!ok)
                return false;

            size = new Vector3(Mathf.Abs(bounds.size.x), Mathf.Abs(bounds.size.y), Mathf.Abs(bounds.size.z));

            if (size.x < 0.01f)
                size.x = 0.01f;

            if (size.y < 0.01f)
                size.y = 0.01f;

            if (size.z < 0.01f)
                size.z = 0.01f;

            return true;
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

        private static readonly Color[] FlatColors =
        {
            new Color(0.42f, 0.44f, 0.48f),
            new Color(0.34f, 0.38f, 0.45f),
            new Color(0.52f, 0.47f, 0.40f),
            new Color(0.38f, 0.44f, 0.40f),
            new Color(0.47f, 0.42f, 0.46f),
            new Color(0.30f, 0.33f, 0.37f)
        };

        /// <summary>
        /// Красит модули. Если в ките есть палитра — берём её, если нет (текстуры пака ещё
        /// не залиты) — плоский цвет по имени модуля, чтобы не было белых болванок.
        /// </summary>
        private void ApplyPalette(GameObject instance)
        {
            if (_palette == null)
            {
                ApplyFlatColors(instance);
                return;
            }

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

                bool changed = false;

                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null || materials[m].mainTexture == null)
                    {
                        materials[m] = _palette;
                        changed = true;
                    }
                }

                if (changed)
                    renderers[i].sharedMaterials = materials;
            }
        }

        private void ApplyFlatColors(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null || renderer is ParticleSystemRenderer)
                    continue;

                Material[] materials = renderer.sharedMaterials;

                if (materials.Length == 0)
                {
                    renderer.sharedMaterial = GetFlatMaterial(instance.name);
                    continue;
                }

                bool changed = false;

                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null || materials[m].mainTexture == null)
                    {
                        materials[m] = GetFlatMaterial(instance.name + "/" + m);
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        private Material GetFlatMaterial(string key)
        {
            Material material;

            if (_flatMaterials.TryGetValue(key, out material))
                return material;

            Shader shader = ShaderForLit();

            if (shader == null)
                return null;

            int hash = 0;

            for (int i = 0; i < key.Length; i++)
                hash = hash * 31 + key[i];

            Color color = FlatColors[Mathf.Abs(hash) % FlatColors.Length];

            material = new Material(shader) { name = "M_Kit_" + Mathf.Abs(hash) };

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.05f);

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.05f);

            _flatMaterials[key] = material;
            return material;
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
        /// MeshCollider намеренно не используется — FBX-меши не Read/Write, MeshCollider на них не работает.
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

        /// <summary>Перрон-плита, если кита нет вовсе (единственный не-FBX объект, с предупреждением).</summary>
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

            AtagiLog.Warn("[Atagi] Перрон — плита-заглушка (модулей кита нет). Нажмите Atagi → 0.2, затем Atagi → 1.");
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

            var color = new Color(0.62f, 0.65f, 0.70f, 1f);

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
                    Radius = 12f,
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
