using System.Collections.Generic;
using System.IO;
using Atagi.Game.Boot;
using Atagi.Game.Character;
using Atagi.Game.UI;
using Atagi.Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atagi.Game.EditorTools
{
    /// <summary>
    /// Генератор playable-сцены: земля-«пустыня», вокзал «Амбулаторная»,
    /// префаб «Рыжика», камера, HUD с миникартой и GameBootstrap.
    ///
    /// Меню: Atagi → 3. Собрать сцену.
    /// Скрипт идемпотентен: сцена и префаб пересоздаются с нуля.
    /// </summary>
    public static class AtagiSceneBuilder
    {
        public const string ScenePath = "Assets/Atagi/Scenes/Bootstrap.unity";
        public const string PrefabPath = "Assets/Atagi/Prefabs/Player_Ryzhik.prefab";
        private const string MaterialsFolder = "Assets/Atagi/Materials";
        private const string ResourcesFolder = "Assets/Atagi/Resources";

        private const string PlayerLayerName = "Player";
        private const string IgnoreMinimapLayerName = "IgnoreMinimap";

        [MenuItem("Atagi/3. Собрать сцену", false, 2)]
        public static void BuildBootstrapScene()
        {
            if (!EditorUtility.DisplayDialog(
                    "Atagi · Bootstrap",
                    "Будет пересоздана сцена " + ScenePath + " и префаб " + PrefabPath + ".\nПродолжить?",
                    "Создать", "Отмена"))
                return;

            EnsureFolders();
            EnsureLayer(PlayerLayerName);
            EnsureLayer(IgnoreMinimapLayerName);

            // Если FBX «Рыжика» уже лежит в Art/Characters/Ryzhik — собираем префаб автоматически,
            // чтобы от игрока не требовалось отдельного шага меню.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(AtagiArtSetup.CharacterPrefabPath) == null)
                AtagiArtSetup.EnsureRyzhikPrefab(false);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndFog();
            CreateGround();
            Transform stationRoot = CreateStation(new Vector3(0f, 0f, 0f));
            SpawnPointMarker spawnPoint = CreateSpawnPoint(new Vector3(0f, 0.45f, -4.5f)); // над настилом перрона
            GameObject playerPrefab = BuildPlayerPrefab();
            PlayerCameraRig cameraRig = CreateCamera(spawnPoint.transform);
            AtagiHud hud = CreateHud();
            CreateWeather();
            CreateBootstrap(playerPrefab, cameraRig, hud, spawnPoint);

            // Метки на миникарте: ориентиры вокзала + точка спавна.
            var stationKit = stationRoot.GetComponent<StationKit>();
            if (stationKit != null)
            {
                var landmarks = stationKit.GetLandmarks();
                for (int i = 0; i < landmarks.Length; i++)
                    CreateBlip("Blip_" + landmarks[i].Name, landmarks[i].Position, landmarks[i].Color, landmarks[i].Radius);
            }

            CreateBlip("Blip_Spawn", spawnPoint.transform.position + Vector3.up * 0.5f, new Color(0.28f, 0.88f, 0.54f, 1f), 14f);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<b>[Atagi]</b> Сцена собрана: " + ScenePath +
                      "\nНажмите Play — откроется экран создания пароля, затем спавн на «Амбулаторной».");

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        // --- Окружение --------------------------------------------------------
        private static void SetupLightingAndFog()
        {
            var sunObject = new GameObject("Sun", typeof(Light));
            var sun = sunObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sunObject.transform.rotation = Quaternion.Euler(28f, -35f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.42f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.3f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.16f, 0.22f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0065f;
            RenderSettings.fogColor = new Color(0.55f, 0.66f, 0.8f);

            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.4f;

            // Камера по умолчанию сама создаётся ниже (MainCamera).
        }

        private static void CreateGround()
        {
            Material snow = CreateMaterial("M_Ground_Snow", new Color(0.82f, 0.86f, 0.93f), 0.05f);

            // Текстура снега (Poly Haven / любая) — кладётся в Assets/Atagi/Resources/Atagi/Textures,
            // подхватывается по слову «snow» в имени файла.
            Texture2D snowTexture = FindTexture("snow");

            if (snowTexture != null)
            {
                snow.mainTexture = snowTexture;
                snow.mainTextureScale = new Vector2(48f, 48f);
                EditorUtility.SetDirty(snow);
                Debug.Log("[Atagi] Текстура снега: " + snowTexture.name);
            }

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Plane_1200m";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(120f, 1f, 120f); // 1200 x 1200 м
            ground.GetComponent<MeshRenderer>().sharedMaterial = snow;

            var surface = ground.AddComponent<FootstepSurfaceTag>();
            SetPrivateField(surface, "surface", FootstepSurface.Snow);

            // Всё пространство вокруг вокзала — пустая плоскость под будущую застройку.
            // Кварталы/дороги добавим отдельными генераторами (см. docs/ROADMAP.md).
        }

        // --- Вокзал -----------------------------------------------------------
        private static Transform CreateStation(Vector3 origin)
        {
            var root = new GameObject("Station_Ambulatornaya").transform;
            root.position = origin;

            // Вокзал собирается из МОДУЛЬНЫХ ассетов (FBX/префабы) в
            // Assets/Atagi/Resources/Atagi/Station — см. docs/ASSET_IMPORT_PLAYBOOK.md.
            // Никаких зданий из кубов: если кита нет, останется только перрон-площадка.
            AtagiKitTextures.RelinkAll();

            var kit = root.gameObject.AddComponent<StationKit>();
            SetPrivateField(kit, "buildOnAwake", false);
            kit.Build();

            Debug.Log("[Atagi] Вокзал: " + kit.Describe());
            return root;
        }

        private static SpawnPointMarker CreateSpawnPoint(Vector3 position)
        {
            var go = new GameObject("SpawnPoint");
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity; // лицом к вокзалу

            var marker = go.AddComponent<SpawnPointMarker>();
            SetPrivateField(marker, "stationName", "Амбулаторная");
            SetPrivateField(marker, "description", "вокзал");
            return marker;
        }

        // --- Персонаж ---------------------------------------------------------
        // --- Персонаж ---------------------------------------------------------
        private static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Player_Ryzhik");
            root.tag = "Player";
            int playerLayer = LayerMask.NameToLayer(PlayerLayerName);
            if (playerLayer >= 0)
                root.layer = playerLayer;

            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 48f;
            controller.stepOffset = 0.38f;
            controller.skinWidth = 0.02f;
            controller.minMoveDistance = 0f;

            PlayerInputReader input = root.AddComponent<PlayerInputReader>();
            PlayerMotor motor = root.AddComponent<PlayerMotor>();

            // Визуал целиком отдан PlayerView: он подставит Humanoid-модель из
            // Resources/Atagi/Characters/Ryzhik (FBX из Mixamo/CC0) вместе с Animator,
            // а пока модели нет — покажет нейтральную капсулу-заглушку.
            // Кубического «тела из примитивов» в проекте больше нет.
            var combat = root.AddComponent<PlayerCombat>();
            SetPrivateField(combat, "input", input);
            SetPrivateField(combat, "motor", motor);

            var view = root.AddComponent<PlayerView>();
            SetPrivateField(view, "modelResource", PlayerView.DefaultModelResource);

            var feet = new GameObject("FeetAnchor").transform;
            feet.SetParent(root.transform, false);
            feet.localPosition = new Vector3(0f, 0.06f, 0f);

            var footsteps = root.AddComponent<FootstepPlayer>();
            SetPrivateField(footsteps, "motor", motor);
            SetPrivateField(footsteps, "feetAnchor", feet);

            FootstepLibrary library = EnsureFootstepLibrary();
            if (library != null)
                SetPrivateField(footsteps, "library", library);

            SetPrivateField(motor, "input", input);

            var identity = root.AddComponent<PlayerIdentity>();
            SetPrivateField(identity, "nickname", "Дени_Закри");

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath) ?? "Assets");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log("[Atagi] Префаб персонажа создан: " + PrefabPath);
            return prefab;
        }

        private static void CreatePart(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material,
            PrimitiveType primitive = PrimitiveType.Cube)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);

            if (parent != null)
                part.layer = parent.gameObject.layer;
        }

        // --- Камера, HUD, погода, bootstrap -----------------------------------
        private static PlayerCameraRig CreateCamera(Transform spawn)
        {
            var go = new GameObject("MainCamera");
            go.tag = "MainCamera";
            // Стартовая позиция «для редактора»: за спиной игрока, взгляд на вокзал.
            // В игре PlayerCameraRig.Bind() всё равно пересчитает камеру под цель.
            go.transform.SetPositionAndRotation(spawn.position + new Vector3(0f, 2f, -4f), Quaternion.Euler(12f, 0f, 0f));

            Camera camera = go.AddComponent<Camera>();
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 900f;
            camera.allowHDR = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.14f, 0.24f); // зимние сумерки

            go.AddComponent<AudioListener>();

            PlayerCameraRig rig = go.AddComponent<PlayerCameraRig>();

            int mask = 0;
            for (int i = 0; i < 32; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                if (layerName == PlayerLayerName || layerName == IgnoreMinimapLayerName)
                    continue;

                mask |= 1 << i;
            }

            SetPrivateField(rig, "collisionMask", (LayerMask)mask);
            return rig;
        }

        private static AtagiHud CreateHud()
        {
            var go = new GameObject("HUD");
            AtagiHud hud = go.AddComponent<AtagiHud>();
            SetPrivateField(hud, "locationName", "Амбулаторная");
            SetPrivateField(hud, "serverName", "Chechnya");
            return hud;
        }

        private static void CreateWeather()
        {
            var go = new GameObject("Weather");
            go.AddComponent<SnowfallController>();
        }

        private static void CreateBootstrap(GameObject playerPrefab, PlayerCameraRig rig, AtagiHud hud, SpawnPointMarker spawnPoint)
        {
            var go = new GameObject("GameBootstrap");
            GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();

            GameObject spawnerObject = new GameObject("PlayerSpawner");
            PlayerSpawner spawner = spawnerObject.AddComponent<PlayerSpawner>();
            spawnerObject.transform.position = spawnPoint.transform.position;
            spawnerObject.transform.rotation = spawnPoint.transform.rotation;

            SetPrivateField(spawner, "playerPrefab", playerPrefab);
            SetPrivateField(spawner, "spawnPoint", spawnPoint.transform);

            SetPrivateField(bootstrap, "playerSpawner", spawner);
            SetPrivateField(bootstrap, "cameraRig", rig);
            SetPrivateField(bootstrap, "hud", hud);
            SetPrivateField(bootstrap, "spawnPoint", spawnPoint);
        }

        private static void CreateBlip(string name, Vector3 position, Color color, float size)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer(IgnoreMinimapLayerName) >= 0
                ? LayerMask.NameToLayer(IgnoreMinimapLayerName)
                : 0;

            MinimapBlip blip = go.AddComponent<MinimapBlip>();
            SetPrivateField(blip, "color", color);
            SetPrivateField(blip, "size", size);
        }

        // --- Утилиты ----------------------------------------------------------
        private static GameObject CreateBox(string name, Transform parent, Vector3 localPosition, Vector3 scale,
            Material material, FootstepSurface surface)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (surface != FootstepSurface.Snow)
            {
                var tag = box.AddComponent<FootstepSurfaceTag>();
                SetPrivateField(tag, "surface", surface);
            }

            return box;
        }

        private static void CreateCylinder(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = localPosition;
            cylinder.transform.localScale = scale;
            cylinder.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateTextMesh(string name, Transform parent, Vector3 localPosition, Quaternion rotation,
            string content, int fontSize, float characterSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation;

            var text = go.AddComponent<TextMesh>();
            text.text = content;
            text.fontSize = fontSize;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontStyle = FontStyle.Bold;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && text.font != null)
                renderer.sharedMaterial = text.font.material;
        }

        private static Material CreateMaterial(string name, Color color, float smoothness, Color? emission = null)
        {
            var material = new Material(LitShader()) { name = name };

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);

            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);

            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");

                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", emission.Value);
            }

            string path = MaterialsFolder + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        /// <summary>Создаёт пустую библиотеку шагов (сюда кладутся .wav/.ogg записи по поверхностям).</summary>
        private static FootstepLibrary EnsureFootstepLibrary()
        {
            string path = ResourcesFolder + "/FootstepLibrary.asset";
            FootstepLibrary library = AssetDatabase.LoadAssetAtPath<FootstepLibrary>(path);

            if (library == null)
            {
                library = ScriptableObject.CreateInstance<FootstepLibrary>();
                AssetDatabase.CreateAsset(library, path);
                AssetDatabase.SaveAssets();
                Debug.Log("[Atagi] Создана библиотека шагов: " + path +
                          " (пока пустая — звуки синтезируются процедурно).");
            }

            return library;
        }

        /// <summary>
        /// Выбирает шейдер под активный пайплайн: URP Lit, если URP назначен в Graphics Settings,
        /// иначе Standard. Так материалы не становятся «розовыми» ни в одном из режимов.
        /// </summary>
        /// <summary>Первая текстура в Resources/Atagi/Textures, в имени которой есть ключевое слово.</summary>
        /// <summary>
        /// Ищет ЦВЕТНУЮ текстуру (альбедо). Карты шероховатости/нормалей/прозрачности
        /// (rough, nor, disp, translucent, ao, spec) не годятся — из-за них земля
        /// превращалась в «поле кругов».
        /// </summary>
        public static Texture2D FindTexture(string keyword)
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>("Atagi/Textures");
            Texture2D fallback = null;

            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] == null)
                    continue;

                string name = textures[i].name.ToLowerInvariant();

                if (!name.Contains(keyword))
                    continue;

                if (name.Contains("rough") || name.Contains("nor") || name.Contains("normal") ||
                    name.Contains("disp") || name.Contains("height") || name.Contains("translucent") ||
                    name.Contains("alpha") || name.Contains("_ao") || name.Contains("spec") ||
                    name.Contains("metal") || name.Contains("bump") || name.Contains("mask"))
                    continue;

                if (name.Contains("diff") || name.Contains("albedo") || name.Contains("basecolor") ||
                    name.Contains("base_color") || name.Contains("color") || name.Contains("colour"))
                    return textures[i];

                if (fallback == null)
                    fallback = textures[i];
            }

            return fallback;
        }

        private static Shader LitShader()
        {
            bool urpActive = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;

            Shader shader = urpActive
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Simple Lit");

            return shader;
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Atagi");
            CreateFolderIfMissing("Assets/Atagi", "Scenes");
            CreateFolderIfMissing("Assets/Atagi", "Prefabs");
            CreateFolderIfMissing("Assets/Atagi", "Materials");
            CreateFolderIfMissing("Assets/Atagi", "Resources");
        }

        private static void CreateFolderIfMissing(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void EnsureLayer(string layerName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;

            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty element = layers.GetArrayElementAtIndex(i);

                if (element.stringValue == layerName)
                    return;

                if (string.IsNullOrEmpty(element.stringValue))
                {
                    element.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    Debug.Log("[Atagi] Создан слой: " + layerName + " (index " + i + ")");
                    return;
                }
            }

            Debug.LogWarning("[Atagi] Нет свободного слота для слоя " + layerName);
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path)
                    return;
            }

            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Записывает значение в private-поле сериализуемого объекта без рефлексии на рантайме.</summary>
        private static void SetPrivateField(Object target, string fieldName, object value)
        {
            if (target == null)
                return;

            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogWarning("[Atagi] Поле «" + fieldName + "» не найдено у " + target.GetType().Name);
                return;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    property.intValue = System.Convert.ToInt32(value);
                    break;
                case SerializedPropertyType.Float:
                    property.floatValue = System.Convert.ToSingle(value);
                    break;
                case SerializedPropertyType.Boolean:
                    property.boolValue = System.Convert.ToBoolean(value);
                    break;
                case SerializedPropertyType.String:
                    property.stringValue = value as string ?? string.Empty;
                    break;
                case SerializedPropertyType.Color:
                    property.colorValue = value is Color c ? c : Color.white;
                    break;
                case SerializedPropertyType.Enum:
                    property.enumValueIndex = System.Convert.ToInt32(value);
                    break;
                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue = value as Object;
                    break;
                case SerializedPropertyType.LayerMask:
                    property.intValue = value is LayerMask mask ? mask.value : System.Convert.ToInt32(value);
                    break;
                default:
                    Debug.LogWarning("[Atagi] Неподдерживаемый тип поля «" + fieldName + "»: " + property.propertyType);
                    break;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
