using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using TMPro;
using Cinemachine;
using Unity.AI.Navigation;
using SasTeam.Characters;
using SasTeam.Data;
using SasTeam.Gym;
using SasTeam.Core;
using SasTeam.Computer;
using SasTeam.Post;
using SasTeam.Menu;

namespace SasTeam.EditorTools
{
    /// <summary>
    /// Сборщик проекта SasTeam: создаёт ассеты конфигурации, шрифт, URP, заглушки персонажей с аниматором,
    /// четыре сцены (меню, зал, арена, самолёт), запекает навигацию и настраивает сборку.
    /// Меню: SasTeam → Собрать проект. Всё создаётся заново и безопасно повторяется.
    /// </summary>
    public static class SasTeamBuilder
    {
        // ------------------------- Пути -------------------------

        private const string Root = "Assets/SasTeam";
        private const string ScenesDir = "Assets/Scenes";
        private const string PrefabsDir = "Assets/SasTeam/Prefabs";
        private const string MaterialsDir = "Assets/SasTeam/Materials";
        private const string AnimDir = "Assets/SasTeam/Animations";
        private const string DataDir = "Assets/SasTeam/Data";
        private const string LeaguesDir = "Assets/SasTeam/Data/Leagues";
        private const string TrainingsDir = "Assets/SasTeam/Data/Trainings";
        private const string ResourcesDir = "Assets/SasTeam/Resources";
        private const string FontsDir = "Assets/SasTeam/Fonts";
        private const string UrpDir = "Assets/Settings";

        private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

        /// <summary>Точка входа меню: собрать весь проект.</summary>
        [MenuItem("SasTeam/Собрать проект")]
        public static void BuildProject()
        {
            try
            {
                EnsureFolders();
                CreateUrp();
                TMP_FontAsset font = CreateFont();
                GameConfig config = CreateConfig(font);
                CreateCharacterAnimator();
                GameObject trainer = CreateCharacterPrefab("Trainer", true, false);
                GameObject student = CreateCharacterPrefab("Student", false, true);
                GameObject opponent = CreateCharacterPrefab("Opponent", false, false);
                GameObject crowd = CreateCrowdPrefab();
                config.TrainerPrefab = trainer;
                config.StudentPrefab = student;
                config.OpponentPrefab = opponent;
                config.CrowdPersonPrefab = crowd;
                EditorUtility.SetDirty(config);

                BuildMenuScene();
                BuildGymScene(font);
                BuildArenaScene();
                BuildAirplaneScene();
                ConfigureBuildSettings();
                ConfigurePlayerSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[SasTeam] Сборка проекта завершена. Проверьте Console на ошибки компиляции и предупреждения.");
                EditorUtility.DisplayDialog("SasTeam", "Проект собран: сцены, префабы, ассеты и настройки созданы.\n\nПроверьте Console.", "Понятно");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[SasTeam] Сборка остановлена: " + ex);
                EditorUtility.DisplayDialog("SasTeam", "Сборка остановлена с ошибкой. Подробности в Console.", "Понятно");
            }
        }

        // ------------------------- Папки и материалы -------------------------

        private static void EnsureFolders()
        {
            foreach (string dir in new[] { ScenesDir, PrefabsDir, MaterialsDir, AnimDir, DataDir, LeaguesDir, TrainingsDir, ResourcesDir, FontsDir, UrpDir, Root + "/Documentation", Root + "/Resources/Audio" })
            {
                EnsureFolder(dir);
            }
        }

        /// <summary>Создать папку (вместе с родительскими), если её нет.</summary>
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Материал URP Lit с заданным цветом (создаётся один раз и переиспользуется).</summary>
        private static Material Mat(string name, Color color, float smoothness = 0.3f)
        {
            if (materialCache.TryGetValue(name, out Material cached)) return cached;
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            materialCache[name] = mat;
            return mat;
        }

        private static Color Grey(float v) => new Color(v, v, v, 1f);

        // ------------------------- URP -------------------------

        private static void CreateUrp()
        {
            string assetPath = UrpDir + "/SasTeamURP.asset";
            string rendererPath = UrpDir + "/SasTeamURP_Renderer.asset";
            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipeline == null)
            {
                UniversalRendererData renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, assetPath);
            }
            GraphicsSettings.renderPipelineAsset = pipeline;
            EditorUtility.SetDirty(pipeline);
        }

        // ------------------------- Шрифт с кириллицей -------------------------

        /// <summary>
        /// Шрифт TMP с кириллицей. Берётся системный шрифт Arial (есть на Windows, содержит кириллицу),
        /// атлас динамический: символы добавляются по мере появления в тексте.
        /// </summary>
        private static TMP_FontAsset CreateFont()
        {
            string path = FontsDir + "/SasTeamSDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            Font source = FindImportedFont();
            if (source == null)
            {
                Debug.LogWarning("[SasTeam] В Assets/SasTeam/Fonts нет .ttf/.otf с кириллицей. Пробую системный шрифт. Для надёжности импортируйте свой шрифт (см. Documentation/README.md).");
                source = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica" }, 90);
            }
            if (source == null)
            {
                Debug.LogError("[SasTeam] Нет шрифта с кириллицей. Импортируйте .ttf в Assets/SasTeam/Fonts и запустите сборку снова.");
                return TMP_Settings.defaultFontAsset;
            }
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 90, 5, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (asset == null)
            {
                Debug.LogError("[SasTeam] TMP_FontAsset не создан. Проверьте, что установлен пакет TextMeshPro.");
                return TMP_Settings.defaultFontAsset;
            }
            asset.name = "SasTeamSDF";
            AssetDatabase.CreateAsset(asset, path);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            if (asset.atlasTextures != null)
            {
                foreach (Texture2D tex in asset.atlasTextures)
                {
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, asset);
                }
            }
            return asset;
        }

        /// <summary>Первый импортированный шрифт в папке Fonts (ttf или otf).</summary>
        private static Font FindImportedFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:Font", new[] { FontsDir });
            foreach (string guid in guids)
            {
                Font f = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (f != null) return f;
            }
            return null;
        }

        // ------------------------- Конфигурация и данные -------------------------

        private static GameConfig CreateConfig(TMP_FontAsset font)
        {
            string path = ResourcesDir + "/GameConfig.asset";
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(config, path);
            }
            config.Font = font;
            config.Trainings = CreateTrainings();
            config.Leagues = CreateLeagues();
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>Упражнения. Первые три доступны сразу, остальные открываются на 2, 4, 6 и 8 победах (TrainingData.UnlockWins).</summary>
        private static List<TrainingData> CreateTrainings()
        {
            var list = new List<TrainingData>();
            var defs = new (TrainingType type, int unlock, string icon, Color accent)[]
            {
                (TrainingType.Pads, 0, "icon_pads", Grey(0.95f)),
                (TrainingType.Sparring, 0, "icon_sparring", Grey(0.8f)),
                (TrainingType.HeavyBag, 0, "icon_bag", Grey(0.7f)),
                (TrainingType.JumpRope, 2, "icon_rope", Grey(0.9f)),
                (TrainingType.Defense, 4, "icon_defense", Grey(0.85f)),
                (TrainingType.Running, 6, "icon_running", Grey(0.75f)),
                (TrainingType.Strength, 8, "icon_strength", Grey(0.65f))
            };
            foreach (var d in defs)
            {
                string path = TrainingsDir + "/" + d.type + ".asset";
                TrainingData t = AssetDatabase.LoadAssetAtPath<TrainingData>(path);
                if (t == null)
                {
                    t = ScriptableObject.CreateInstance<TrainingData>();
                    AssetDatabase.CreateAsset(t, path);
                }
                t.Id = d.type.ToString();
                t.Type = d.type;
                t.Duration = 60f;
                t.UnlockWins = d.unlock;
                t.IconName = d.icon;
                t.Accent = d.accent;
                t.StatWeights = TrainingManager.DefaultWeights(d.type);
                EditorUtility.SetDirty(t);
                list.Add(t);
            }
            return list;
        }

        /// <summary>Пять лиг от местной до мировой. Чем выше уровень, тем больше публика и масштаб арены.</summary>
        private static List<LeagueData> CreateLeagues()
        {
            var list = new List<LeagueData>();
            var defs = new (string id, string name, int tier, int viewers, int prize, string desc)[]
            {
                ("local", "Местная лига", 5, 800, 500, "Школьные залы и клубные вечера. Публика знакомая, призы скромные."),
                ("regional", "Региональная лига", 4, 3000, 1500, "Областные турниры с настоящим судейством и небольшой трибуной."),
                ("national", "Национальная лига", 3, 12000, 6000, "Большие арены, телевидение и первые спонсоры."),
                ("international", "Международная лига", 2, 40000, 20000, "Бои на больших площадках, пресса и прямые эфиры."),
                ("world", "Мировая лига", 1, 120000, 90000, "Вершина бокса: переполненные арены и титульные бои.")
            };
            foreach (var d in defs)
            {
                string path = LeaguesDir + "/" + d.id + ".asset";
                LeagueData l = AssetDatabase.LoadAssetAtPath<LeagueData>(path);
                if (l == null)
                {
                    l = ScriptableObject.CreateInstance<LeagueData>();
                    AssetDatabase.CreateAsset(l, path);
                }
                l.Id = d.id;
                l.Name = d.name;
                l.Tier = d.tier;
                l.Description = d.desc;
                l.BaseViewers = d.viewers;
                l.PrizeBase = d.prize;
                l.IsTop = d.tier == 1;
                EditorUtility.SetDirty(l);
                list.Add(l);
            }
            return list;
        }

        // ------------------------- Персонажи -------------------------

        /// <summary>Контроллер аниматора: параметры скорости и триггер на каждое действие. Клипы Mixamo назначаются позже.</summary>
        private static AnimatorController CreateCharacterAnimator()
        {
            string path = AnimDir + "/Character.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(AnimParamNames.MoveSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimParamNames.IsMoving, AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState(AnimNames.Idle);
            sm.defaultState = idle;
            foreach (string action in AnimNames.All)
            {
                controller.AddParameter(action, AnimatorControllerParameterType.Trigger);
                AnimatorState state = sm.AddState(action);
                AnimatorStateTransition t = sm.AddAnyStateTransition(state);
                t.hasExitTime = false;
                t.duration = 0.1f;
                t.AddCondition(AnimatorConditionMode.If, 0f, action);
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>
        /// Префаб персонажа из примитивов: скелет с именами костей Mixamo, части тела с префиксами Skin/Shorts/Gloves/Hair/Beard
        /// (внешность раскрашивается по этим именам). После импорта Mixamo префаб заменяется, имена костей совпадают.
        /// </summary>
        private static GameObject CreateCharacterPrefab(string name, bool isTrainer, bool isStudent)
        {
            string path = PrefabsDir + "/" + name + ".prefab";
            var go = new GameObject(name);
            try
            {
                AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Character.controller");
                Animator animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                go.AddComponent<CharacterRig>();

                Transform root = Bone(go.transform, BoneNames.Root, Vector3.zero);
                Transform hips = Bone(root, BoneNames.Hips, new Vector3(0f, 0.95f, 0f));
                Transform spine = Bone(hips, BoneNames.Spine, new Vector3(0f, 0.18f, 0f));
                Transform chest = Bone(spine, BoneNames.Chest, new Vector3(0f, 0.22f, 0f));
                Transform neck = Bone(chest, BoneNames.Neck, new Vector3(0f, 0.26f, 0f));
                Transform head = Bone(neck, BoneNames.Head, new Vector3(0f, 0.1f, 0f));

                Part(chest, "Skin_Torso", PrimitiveType.Capsule, new Vector3(0f, -0.1f, 0f), new Vector3(0.36f, 0.34f, 0.22f), Grey(0.8f));
                Part(hips, "Shorts_Hips", PrimitiveType.Capsule, new Vector3(0f, -0.05f, 0f), new Vector3(0.36f, 0.2f, 0.2f), Grey(0.5f));
                Part(head, "Skin_Head", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.2f, Grey(0.8f));
                Part(head, "Hair_Top", PrimitiveType.Sphere, new Vector3(0f, 0.2f, -0.01f), new Vector3(0.22f, 0.12f, 0.22f), Grey(0.2f));
                Part(head, "Beard_Jaw", PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0.05f), new Vector3(0.16f, 0.1f, 0.14f), Grey(0.7f)).SetActive(isTrainer);
                Part(neck, "Skin_Neck", PrimitiveType.Capsule, new Vector3(0f, 0.04f, 0f), new Vector3(0.1f, 0.06f, 0.1f), Grey(0.8f));

                BuildArm(chest, "L", -0.22f);
                BuildArm(chest, "R", 0.22f);
                BuildLeg(hips, "L", -0.12f);
                BuildLeg(hips, "R", 0.12f);

                // Точка камеры на уровне глаз: дочерняя у корня, поворот по высоте — через pitch контроллера.
                var pivot = new GameObject("CameraPivot").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3(0f, 1.55f, 0f);

                if (isTrainer)
                {
                    var cc = go.AddComponent<CharacterController>();
                    cc.height = 1.8f;
                    cc.radius = 0.3f;
                    cc.center = new Vector3(0f, 0.9f, 0f);
                    go.AddComponent<TrainerController>();
                    CreatePlayerCamera(pivot);
                }
                if (isStudent)
                {
                    NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
                    agent.radius = 0.3f;
                    agent.height = 1.8f;
                    agent.speed = 2.2f;
                    agent.acceleration = 8f;
                    agent.stoppingDistance = 0.4f;
                    go.AddComponent<CharacterMover>();
                }
                StripColliders(go);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static Transform Bone(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat("Char_" + name.Split('_')[0] + "_" + ColorKey(color), color, 0.45f);
            return go;
        }

        private static string ColorKey(Color c) => ((int)(c.r * 255f)).ToString("X2") + ((int)(c.g * 255f)).ToString("X2") + ((int)(c.b * 255f)).ToString("X2");

        private static void BuildArm(Transform chest, string side, float x)
        {
            Transform shoulder = Bone(chest, "Shoulder_" + side, new Vector3(x, 0.2f, 0f));
            Transform upper = Bone(shoulder, "UpperArm_" + side, Vector3.zero);
            Transform fore = Bone(upper, "Forearm_" + side, new Vector3(0f, -0.3f, 0f));
            Transform hand = Bone(fore, "Hand_" + side, new Vector3(0f, -0.27f, 0f));
            Part(upper, "Skin_UpperArm_" + side, PrimitiveType.Capsule, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.15f, 0.12f), Grey(0.8f));
            Part(fore, "Skin_Forearm_" + side, PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f), new Vector3(0.1f, 0.14f, 0.1f), Grey(0.8f));
            Part(hand, "Gloves_" + side, PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0f), Vector3.one * 0.13f, Grey(0.12f));
        }

        private static void BuildLeg(Transform hips, string side, float x)
        {
            Transform thigh = Bone(hips, "Thigh_" + side, new Vector3(x, -0.1f, 0f));
            Transform calf = Bone(thigh, "Calf_" + side, new Vector3(0f, -0.45f, 0f));
            Part(thigh, "Shorts_Thigh_" + side, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.25f, 0.14f), Grey(0.5f));
            Part(calf, "Skin_Calf_" + side, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.12f, 0.24f, 0.12f), Grey(0.8f));
        }

        /// <summary>Камера игрока — дочерняя у точки камеры, Cinemachine 2.x, приоритет по умолчанию.</summary>
        private static void CreatePlayerCamera(Transform pivot)
        {
            var camGo = new GameObject("CamPlayer");
            camGo.transform.SetParent(pivot, false);
            camGo.transform.localPosition = new Vector3(0.35f, 0.25f, -2.6f);
            camGo.transform.localRotation = Quaternion.identity;
            CinemachineVirtualCamera vcam = camGo.AddComponent<CinemachineVirtualCamera>();
            vcam.Priority = 10;
            vcam.m_Lens.FieldOfView = 60f;
        }

        private static GameObject CreateCrowdPrefab()
        {
            string path = PrefabsDir + "/CrowdPerson.prefab";
            var go = new GameObject("CrowdPerson");
            try
            {
                Part(go.transform, "Body", PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.36f, 0.5f, 0.36f), Grey(0.18f));
                Part(go.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.8f, 0f), Vector3.one * 0.22f, Grey(0.7f));
                StripColliders(go);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c is CharacterController) continue;
                Object.DestroyImmediate(c);
            }
        }

        // ------------------------- Сцены: общие элементы -------------------------

        private static NewSceneSetup Setup() => NewSceneSetup.DefaultGameObjects;

        private static void SaveScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            EnsureFolder(ScenesDir);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + name + ".unity");
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, bool collide = true, float smooth = 0.25f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat("Env_" + ColorKey(color), color, smooth);
            if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<Renderer>().sharedMaterial = Mat("Quad_" + ColorKey(color), color, 0.1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject Anchor(Transform parent, string name, Vector3 pos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            return go;
        }

        private static Light AddLight(string name, Vector3 pos, LightType type, float intensity, float range, Vector3 eulers, Color color)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.eulerAngles = eulers;
            Light l = go.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.range = range;
            l.color = color;
            l.spotAngle = 60f;
            l.shadows = LightShadows.Soft;
            return l;
        }

        private static CinemachineVirtualCamera CutCam(Transform parent, string name, Vector3 pos, Vector3 lookAt, float fov = 45f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.LookAt(lookAt);
            CinemachineVirtualCamera vcam = go.AddComponent<CinemachineVirtualCamera>();
            vcam.Priority = 10;
            vcam.m_Lens.FieldOfView = fov;
            return vcam;
        }

        private static void AddBrain(Camera cam)
        {
            cam.gameObject.tag = "MainCamera";
            if (cam.GetComponent<CinemachineBrain>() == null) cam.gameObject.AddComponent<CinemachineBrain>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        private static void Environment(Color ambient)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = false;
        }

        private static void BakeNavigation(Transform envRoot)
        {
            var surface = envRoot.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();
        }

        /// <summary>Ринг: платформа, четыре стойки и по три каната на сторону.</summary>
        private static void BuildRing(Transform parent, Vector3 center, float half, float height, Color rope, Color floor)
        {
            Transform ring = new GameObject("Ring").transform;
            ring.SetParent(parent, false);
            ring.position = center;
            Box(ring, "Platform", new Vector3(0f, height * 0.5f, 0f), new Vector3(half * 2f + 0.4f, height, half * 2f + 0.4f), floor, true, 0.4f);
            Box(ring, "Apron", new Vector3(0f, height + 0.01f, 0f), new Vector3(half * 2f, 0.02f, half * 2f), Grey(0.12f), false, 0.6f);
            float[] corners = { -half, half };
            foreach (float x in corners)
            {
                foreach (float z in corners)
                {
                    Box(ring, "Post", new Vector3(x, height + 0.9f, z), new Vector3(0.1f, 1.8f, 0.1f), Grey(0.6f), false, 0.8f);
                }
            }
            for (int r = 0; r < 3; r++)
            {
                float y = height + 0.4f + r * 0.35f;
                Box(ring, "RopeX_a" + r, new Vector3(0f, y, -half), new Vector3(half * 2f, 0.04f, 0.04f), rope, false, 0.5f);
                Box(ring, "RopeX_b" + r, new Vector3(0f, y, half), new Vector3(half * 2f, 0.04f, 0.04f), rope, false, 0.5f);
                Box(ring, "RopeZ_a" + r, new Vector3(-half, y, 0f), new Vector3(0.04f, 0.04f, half * 2f), rope, false, 0.5f);
                Box(ring, "RopeZ_b" + r, new Vector3(half, y, 0f), new Vector3(0.04f, 0.04f, half * 2f), rope, false, 0.5f);
            }
        }

        // ------------------------- Меню -------------------------

        private static void BuildMenuScene()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(Setup(), NewSceneMode.Single);
            Environment(Grey(0.12f));
            GameObject env = new GameObject("Environment");
            Box(env.transform, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(40f, 0.2f, 40f), Grey(0.08f));
            BuildRing(env.transform, Vector3.zero, 3f, 0.9f, Grey(0.95f), Grey(0.18f));
            AddLight("Key", new Vector3(0f, 6f, -4f), LightType.Spot, 180f, 20f, new Vector3(70f, 0f, 0f), Color.white);
            AddLight("Rim", new Vector3(-6f, 3f, 6f), LightType.Spot, 60f, 16f, new Vector3(20f, 30f, 0f), Grey(0.85f));
            BakeNavigation(env.transform);

            Camera cam = Object.FindObjectOfType<Camera>();
            cam.transform.position = new Vector3(0f, 2.6f, -7.5f);
            cam.transform.LookAt(new Vector3(0f, 1.7f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var menuGo = new GameObject("[Menu]");
            menuGo.AddComponent<MenuController>();
            SaveScene(scene, "SasTeam_Menu");
        }

        // ------------------------- Зал -------------------------

        private static void BuildGymScene(TMP_FontAsset font)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(Setup(), NewSceneMode.Single);
            Environment(Grey(0.3f));
            GameObject env = new GameObject("Environment");
            Transform e = env.transform;
            Color wall = Grey(0.82f);
            Color concrete = Grey(0.2f);
            Box(e, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(26f, 0.2f, 26f), concrete, true, 0.2f);
            Box(e, "WallBack", new Vector3(0f, 3f, 13f), new Vector3(26f, 6f, 0.4f), wall);
            Box(e, "WallFront", new Vector3(0f, 3f, -13f), new Vector3(26f, 6f, 0.4f), wall);
            Box(e, "WallLeft", new Vector3(-13f, 3f, 0f), new Vector3(0.4f, 6f, 26f), wall);
            Box(e, "WallRight", new Vector3(13f, 3f, 0f), new Vector3(0.4f, 6f, 26f), wall);
            Box(e, "Door", new Vector3(-10f, 1.5f, -12.7f), new Vector3(2.2f, 3f, 0.1f), Grey(0.05f), false);
            Box(e, "Stripe", new Vector3(0f, 0.9f, -12.75f), new Vector3(26f, 0.12f, 0.05f), Grey(0.06f), false);

            // Логотип SasTeam на задней стене и крупная надпись.
            var logo = new GameObject("Logo_SasTeam");
            logo.transform.SetParent(e, false);
            logo.transform.position = new Vector3(0f, 4.6f, 12.75f);
            TextMeshPro tm = logo.AddComponent<TextMeshPro>();
            tm.font = font;
            tm.text = "SasTeam";
            tm.fontSize = 14;
            tm.alignment = TextAlignmentOptions.Center;
            tm.color = Color.white;
            tm.fontStyle = FontStyles.Bold;
            tm.rectTransform.sizeDelta = new Vector2(20f, 4f);
            Box(e, "LogoBar", new Vector3(0f, 3.4f, 12.73f), new Vector3(8f, 0.08f, 0.02f), Grey(0.06f), false);

            // Ринг в центре зала.
            BuildRing(e, new Vector3(0f, 0f, 4f), 3f, 0.6f, Grey(0.95f), Grey(0.3f));

            // Мешок и стойка.
            GameObject bag = Box(e, "HeavyBag", new Vector3(6f, 1.9f, -3.4f), new Vector3(0.7f, 1.2f, 0.7f), Grey(0.12f));
            bag.name = "HeavyBag";
            bag.AddComponent<PunchingBag>();
            Box(e, "BagChain", new Vector3(6f, 3.6f, -3.4f), new Vector3(0.03f, 1.2f, 0.03f), Grey(0.6f), false);

            // Лапы.
            Box(e, "Pad_Left", new Vector3(-5.5f, 1.3f, -1.4f), new Vector3(0.5f, 0.45f, 0.14f), Grey(0.9f), false);
            Box(e, "Pad_Right", new Vector3(-4.5f, 1.3f, -1.4f), new Vector3(0.5f, 0.45f, 0.14f), Grey(0.9f), false);
            Box(e, "Pad_Uppercut", new Vector3(-5f, 1.7f, -1.4f), new Vector3(0.5f, 0.45f, 0.14f), Grey(0.85f), false);

            // Компьютер тренера у правой стены.
            Box(e, "Desk", new Vector3(11.2f, 0.75f, 6f), new Vector3(1.6f, 0.08f, 0.8f), Grey(0.1f));
            Box(e, "Monitor", new Vector3(11.2f, 1.35f, 6.3f), new Vector3(0.9f, 0.55f, 0.05f), Grey(0.04f), false);
            Box(e, "Board", new Vector3(-11.8f, 1.8f, 2f), new Vector3(0.1f, 1.6f, 2.2f), Grey(0.9f), false);

            // Стена памяти на задней стене.
            for (int i = 0; i < 8; i++)
            {
                float x = -7.7f + i * 2.2f;
                Quad(e, "Wall_Frame_" + i, new Vector3(x, 2.4f, 12.78f), new Vector2(1.6f, 1.2f), Grey(0.25f));
            }
            Box(e, "MemoryWallTrim", new Vector3(0f, 1.0f, 12.7f), new Vector3(17f, 0.06f, 0.05f), Grey(0.05f), false);

            // Беговая дорожка и станции.
            Box(e, "Track", new Vector3(-9f, 0.02f, -6f), new Vector3(2.4f, 0.04f, 8f), Grey(0.12f), false);
            BuildStation(e, "Station_Pads", new Vector3(-5f, 0f, -2f), 0f, new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, -0.8f));
            BuildStation(e, "Station_Sparring", new Vector3(0f, 0.6f, 4f), 0f, new Vector3(-1.2f, 0f, 0f), new Vector3(1.2f, 0f, 0f));
            BuildStation(e, "Station_HeavyBag", new Vector3(6f, 0f, -4.6f), 0f, new Vector3(1.0f, 0f, 0.2f), new Vector3(0f, 0f, 0f));
            BuildStation(e, "Station_JumpRope", new Vector3(-8f, 0f, 7f), 0f, new Vector3(0.8f, 0f, 0f), new Vector3(-0.8f, 0f, 0f));
            BuildStation(e, "Station_Defense", new Vector3(8f, 0f, 8f), 0f, new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, -0.8f));
            BuildStation(e, "Station_Running", new Vector3(-9f, 0f, -6f), 0f, new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, -2f));
            BuildStation(e, "Station_Strength", new Vector3(9f, 0f, 2f), 0f, new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, -0.8f));

            // Якоря появления и выхода.
            Anchor(e, GymSceneController.Names.SpawnTrainer, new Vector3(0f, 0f, -6f), 0f);
            Anchor(e, GymSceneController.Names.SpawnStudent, new Vector3(-2.5f, 0f, -4f), 0f);
            Anchor(e, GymSceneController.Names.SpawnNewcomer, new Vector3(-5f, 0f, -8f), 0f);
            Anchor(e, GymSceneController.Names.Door, new Vector3(-10f, 0f, -11.6f), 0f);
            Anchor(e, GymSceneController.Names.Exit, new Vector3(-10f, 0f, -11.6f), 0f);

            // Интерактивные объекты.
            AddInteract(e, GymSceneController.Names.InteractPc, new Vector3(10.2f, 0f, 6f), "E — открыть компьютер");
            AddInteract(e, GymSceneController.Names.InteractBoard, new Vector3(-10f, 0f, 2f), "E — журнал тренировок");
            AddInteract(e, GymSceneController.Names.InteractWall, new Vector3(0f, 0f, 10.5f), "E — стена памяти");

            AddLight("Ceiling_A", new Vector3(0f, 5.5f, 0f), LightType.Point, 2.2f, 18f, Vector3.zero, Color.white);
            AddLight("Ceiling_B", new Vector3(-7f, 5.5f, 6f), LightType.Point, 1.6f, 14f, Vector3.zero, Grey(0.95f));
            AddLight("Ceiling_C", new Vector3(7f, 5.5f, -6f), LightType.Point, 1.6f, 14f, Vector3.zero, Grey(0.95f));
            AddLight("Ring_Spot", new Vector3(0f, 5.8f, 4f), LightType.Spot, 110f, 14f, new Vector3(90f, 0f, 0f), Color.white);

            // Камеры катсцен: по имени их включает CameraDirector.
            Transform cams = new GameObject("Cameras").transform;
            CutCam(cams, "CamRecruit", new Vector3(-3.6f, 1.9f, -8.6f), new Vector3(0f, 1.3f, 2f));
            CutCam(cams, "CamBag", new Vector3(3.2f, 1.9f, -8.4f), new Vector3(5.4f, 1.3f, -4f));

            BakeNavigation(e);
            var mainCam = Object.FindObjectOfType<Camera>();
            AddBrain(mainCam);
            mainCam.transform.position = new Vector3(0f, 2.2f, -9f);
            mainCam.transform.LookAt(new Vector3(0f, 1.2f, 2f));

            new GameObject("[Gym]").AddComponent<GymSceneController>();
            SaveScene(scene, "SasTeam_Gym");
        }

        /// <summary>Станция тренировки: дочерние «Trainer» и «Student» задают места тренера и ученика.</summary>
        private static void BuildStation(Transform parent, string name, Vector3 pos, float yaw, Vector3 trainerLocal, Vector3 studentLocal)
        {
            GameObject station = Anchor(parent, name, pos, yaw);
            Anchor(station.transform, "Trainer", trainerLocal, Yaw(trainerLocal, studentLocal));
            Anchor(station.transform, "Student", studentLocal, Yaw(studentLocal, trainerLocal));
        }

        /// <summary>Поворот, чтобы смотреть с точки from на точку to (по горизонтали).</summary>
        private static float Yaw(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>Интерактивный объект: Id совпадает с именем объекта, по нему зал находит кнопку.</summary>
        private static void AddInteract(Transform parent, string name, Vector3 pos, string prompt)
        {
            GameObject go = Anchor(parent, name, pos, 0f);
            var i = go.AddComponent<SasTeam.Gym.Interactable>();
            i.Id = name;
            i.Prompt = prompt;
            i.Radius = 2.4f;
        }

        // ------------------------- Арена -------------------------

        private static void BuildArenaScene()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(Setup(), NewSceneMode.Single);
            Environment(Grey(0.18f));
            GameObject env = new GameObject("Environment");
            Transform e = env.transform;
            Box(e, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(80f, 0.2f, 80f), Grey(0.1f), true, 0.2f);

            BuildRing(e, Vector3.zero, 3.2f, 0.9f, Grey(0.95f), Grey(0.2f));
            // Зрительские ряды по обеим сторонам (Row_0…Row_11), на них ставит публику ArenaSetup.
            // Ряды Row_0…Row_5 (ArenaSetup ставит в них публику). Трибуна с дальней стороны ринга.
            var stands = new GameObject("Crowd_Rows").transform;
            stands.SetParent(e, false);
            for (int k = 0; k < 6; k++)
            {
                float y = 1.0f + k * 1.1f;
                float zPos = 13f + k * 1.6f;
                Anchor(stands, "Row_" + k, new Vector3(0f, y, zPos), 180f);
                Box(e, "StandBlock_" + k, new Vector3(0f, y * 0.5f, zPos + 0.5f), new Vector3(26f, y, 1.4f), Grey(0.14f), true, 0.2f);
            }
            var spots = new GameObject("Arena_Spots").transform;
            spots.SetParent(e, false);
            Vector3[] spotPos = { new Vector3(-8f, 12f, -6f), new Vector3(8f, 12f, -6f), new Vector3(-8f, 12f, 6f), new Vector3(8f, 12f, 6f) };
            for (int s = 0; s < spotPos.Length; s++)
            {
                Light l = AddLight("Spot_" + s, spotPos[s], LightType.Spot, 220f, 30f, Vector3.zero, Grey(0.98f));
                l.transform.LookAt(Vector3.zero);
                l.transform.SetParent(spots, true);
            }
            GameObject screen = Quad(e, "Arena_Screen", new Vector3(0f, 7f, 22f), new Vector2(16f, 8f), Grey(0.05f));
            screen.name = "Arena_Screen";

            Anchor(e, FightController.Names.RingCenter, new Vector3(0f, 0.9f, 0f));
            Anchor(e, FightController.Names.CornerStudent, new Vector3(-2.4f, 0.9f, -2.4f));
            Anchor(e, FightController.Names.CornerOpponent, new Vector3(2.4f, 0.9f, 2.4f));
            Anchor(e, FightController.Names.CornerTrainer, new Vector3(-3.6f, 0.9f, -4.2f));
            Anchor(e, FightController.Names.RingEntry, new Vector3(0f, 0.9f, -4.4f));

            AddLight("Arena_Key", new Vector3(0f, 9f, -3f), LightType.Point, 2f, 26f, Vector3.zero, Color.white);
            AddLight("Arena_Back", new Vector3(0f, 6f, 9f), LightType.Point, 1.2f, 22f, Vector3.zero, Grey(0.9f));

            Transform cams = new GameObject("Cameras").transform;
            CutCam(cams, "CamRing", new Vector3(0f, 4.2f, -15f), new Vector3(0f, 1.2f, 0f), 50f);
            CutCam(cams, "CamCorner", new Vector3(-4.2f, 2.3f, -6.2f), new Vector3(0.6f, 1.3f, 0.8f), 55f);
            CutCam(cams, "CamHug", new Vector3(-3.4f, 2.0f, -6.6f), new Vector3(-0.8f, 1.2f, -0.6f), 50f);
            CutCam(cams, "CamLoss", new Vector3(-6.2f, 1.6f, -1.8f), new Vector3(-2.4f, 1.0f, -2.4f), 48f);
            CutCam(cams, "CamBelt", new Vector3(-1.6f, 1.9f, -5.6f), new Vector3(-1.2f, 1.3f, -1.6f), 45f);
            CutCam(cams, "CamPhoto", new Vector3(-3.4f, 1.7f, -3.4f), new Vector3(-1.0f, 1.3f, -1.4f), 40f);

            BakeNavigation(e);
            var mainCam = Object.FindObjectOfType<Camera>();
            AddBrain(mainCam);
            mainCam.transform.position = new Vector3(-4.2f, 2.3f, -6.2f);
            mainCam.transform.LookAt(new Vector3(0.6f, 1.3f, 0.8f));

            new GameObject("[Arena]").AddComponent<FightController>();
            SaveScene(scene, "SasTeam_Arena");
        }

        // ------------------------- Самолёт -------------------------

        private static void BuildAirplaneScene()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(Setup(), NewSceneMode.Single);
            Environment(Grey(0.45f));
            GameObject env = new GameObject("Cabin");
            Transform e = env.transform;
            Color cabin = Grey(0.8f);
            Box(e, "CabinFloor", new Vector3(0f, -0.05f, 0f), new Vector3(4.4f, 0.1f, 9f), Grey(0.2f), false);
            Box(e, "CabinLeft", new Vector3(-2.2f, 1.5f, 0f), new Vector3(0.1f, 3f, 9f), cabin, false);
            Box(e, "CabinRight", new Vector3(2.2f, 1.5f, 0f), new Vector3(0.1f, 3f, 9f), cabin, false);
            Box(e, "CabinRoof", new Vector3(0f, 3f, 0f), new Vector3(4.4f, 0.1f, 9f), cabin, false);
            Box(e, "CabinBack", new Vector3(0f, 1.5f, 4.5f), new Vector3(4.4f, 3f, 0.1f), cabin, false);
            Box(e, "CabinFront", new Vector3(0f, 1.5f, -4.5f), new Vector3(4.4f, 3f, 0.1f), cabin, false);
            for (int w = 0; w < 4; w++)
            {
                float z = -3f + w * 2f;
                Quad(e, "WindowL" + w, new Vector3(-2.14f, 1.9f, z), new Vector2(1.2f, 0.9f), new Color(0.55f, 0.62f, 0.7f));
                Quad(e, "WindowR" + w, new Vector3(2.14f, 1.9f, z), new Vector2(1.2f, 0.9f), new Color(0.55f, 0.62f, 0.7f));
            }
            Box(e, "SeatRow", new Vector3(0f, 0.45f, 0f), new Vector3(3.2f, 0.9f, 0.6f), Grey(0.15f), false);
            Anchor(e, AirplaneController.Names.SeatTrainer, new Vector3(-0.8f, 0f, 0f), 0f);
            Anchor(e, AirplaneController.Names.SeatStudent, new Vector3(0.8f, 0f, 0f), 0f);

            var clouds = new GameObject(AirplaneController.Names.Clouds).transform;
            clouds.SetParent(e, false);
            clouds.position = new Vector3(0f, 0f, 0f);
            for (int c = 0; c < 8; c++)
            {
                GameObject cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cloud.name = "Cloud_" + c;
                cloud.transform.SetParent(clouds, false);
                cloud.transform.position = new Vector3(-30f + c * 9f, -20f + (c % 3) * 4f, 40f + (c % 2) * 6f);
                cloud.transform.localScale = new Vector3(8f, 3f, 5f);
                cloud.GetComponent<Renderer>().sharedMaterial = Mat("Cloud", Grey(0.95f), 0f);
                Object.DestroyImmediate(cloud.GetComponent<Collider>());
            }

            Transform cams = new GameObject("Cameras").transform;
            CutCam(cams, "CamPlane", new Vector3(0f, 1.6f, -3.8f), new Vector3(0f, 1.1f, 1f), 55f);

            var mainCam = Object.FindObjectOfType<Camera>();
            AddBrain(mainCam);
            mainCam.transform.position = new Vector3(0f, 1.6f, -3.8f);
            mainCam.transform.LookAt(new Vector3(0f, 1.1f, 1f));
            mainCam.backgroundColor = new Color(0.45f, 0.62f, 0.8f);

            new GameObject("[Airplane]").AddComponent<AirplaneController>();
            SaveScene(scene, "SasTeam_Airplane");
        }

        // ------------------------- Настройки сборки -------------------------

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + "/SasTeam_Menu.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/SasTeam_Gym.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/SasTeam_Arena.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/SasTeam_Airplane.unity", true)
            };
        }

        /// <summary>Компания, название, DirectX 11 для Windows, линейное цветовое пространство.</summary>
        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "SasTeam";
            PlayerSettings.productName = "SasTeam";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        }
    }
}
