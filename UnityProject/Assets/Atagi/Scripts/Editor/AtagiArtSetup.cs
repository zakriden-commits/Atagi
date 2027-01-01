using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

#if UNITY_5_3_OR_NEWER
// UAL0010/UAL0013 — информационные проверки нового анализатора Unity 6.7.
#pragma warning disable UAL0010, UAL0013
#endif

namespace Atagi.Game.EditorTools
{
    /// <summary>
    /// Импорт настоящих ассетов: Humanoid-модель «Рыжика», Animator с BlendTree
    /// (Idle → Walk → Run + Jump) и модульный кит вокзала.
    ///
    /// Меню:
    ///   Atagi → 2. «Рыжик»: модель + анимации   (FBX → Humanoid → Animator → префаб в Resources)
    ///   Atagi → 3. Кит вокзала: проверить/подготовить
    ///   Atagi → 4. TMP: импорт Essentials и переключение нейм-плейтов
    ///
    /// Куда класть файлы — docs/ASSET_IMPORT_PLAYBOOK.md.
    /// </summary>
    public static class AtagiArtSetup
    {
        public const string CharacterSourceFolder = "Assets/Atagi/Art/Characters/Ryzhik";
        public const string CharacterOutputFolder = "Assets/Atagi/Resources/Atagi/Characters";
        public const string CharacterPrefabPath = CharacterOutputFolder + "/Ryzhik.prefab";
        public const string ControllerPath = CharacterOutputFolder + "/RyzhikController.controller";
        public const string StationFolder = "Assets/Atagi/Resources/Atagi/Station";

        private static readonly string[] StationModules =
        {
            "platform", "canopy", "rail", "station_building", "sign", "bench", "lamp", "bin"
        };

        // =====================================================================
        //  2. Модель «Рыжика»
        // =====================================================================
        [MenuItem("Atagi/2. Рыжик: модель + анимации", false, 2)]
        public static void SetupRyzhik()
        {
            EnsureRyzhikPrefab(true);
        }

        /// <summary>
        /// Полный пайплайн «FBX → Humanoid → Animator → префаб в Resources».
        /// Вызывается из меню 2 и автоматически из меню 1, если префаба ещё нет.
        /// </summary>
        public static bool EnsureRyzhikPrefab(bool interactive)
        {
            EnsureFolder(CharacterOutputFolder);

            if (!interactive && AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabPath) != null)
                return true;

            string bodyPath = FindBodyModel(CharacterSourceFolder);

            if (string.IsNullOrEmpty(bodyPath))
            {
                string message = "Не нашёл FBX-модель в папке:\n" + CharacterSourceFolder +
                                 "\n\nПоложите .fbx туда же и запустите меню снова.";

                if (interactive)
                    EditorUtility.DisplayDialog("Atagi · Рыжик", message, "Понятно");
                else
                    Debug.LogWarning("[Atagi] " + message);

                return false;
            }

            // Humanoid нужен и телу, и клипам: только тогда Unity привязывает анимацию
            // по «мышцам», а не по путям костей (иначе модель просто стоит).
            ConfigureImportForAll(true);

            Avatar avatar = LoadAvatar(bodyPath);
            bool humanoid = avatar != null && avatar.isValid && avatar.isHuman;

            if (!humanoid)
            {
                // Риг не смапился в Humanoid (например, кастомные имена костей).
                // Переключаем на Generic — но тогда нужны клипы с точно таким же скелетом.
                ConfigureImportForAll(false);
                avatar = null;

                Debug.LogWarning("[Atagi] Humanoid-маппинг не удался для " + bodyPath +
                                 " — модель импортирована как Generic. Анимации из этой же папки всё равно играют " +
                                 "(это один скелет). Для ретаргета клипов с других моделей нужен Humanoid: " +
                                 "FBX → Rig → Humanoid → Auto Map.");
            }

            Dictionary<string, AnimationClip> clips = CollectClips(CharacterSourceFolder);

            AnimationClip idle;
            AnimationClip walk;
            AnimationClip run;
            AnimationClip jump;

            clips.TryGetValue("idle", out idle);
            clips.TryGetValue("walk", out walk);
            clips.TryGetValue("run", out run);
            clips.TryGetValue("jump", out jump);

            AnimatorController controller = BuildController(idle, walk, run, jump, interactive);

            if (controller == null)
                return false;

            BuildCharacterPrefab(bodyPath, avatar, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<b>[Atagi]</b> «Рыжик» готов: " + CharacterPrefabPath +
                      "\nРиг: " + (humanoid ? "Humanoid" : "Generic (Humanoid не смапился)") +
                      "\nКлипы — idle: " + (idle != null ? idle.name : "НЕТ") +
                      ", walk: " + (walk != null ? walk.name : "НЕТ") +
                      ", run: " + (run != null ? run.name : "НЕТ") +
                      ", jump: " + (jump != null ? jump.name : "НЕТ"));

            return true;
        }

        private static string FindBodyModel(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return null;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            var candidates = new List<string>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (!path.ToLowerInvariant().EndsWith(".fbx"))
                    continue;

                // Mixamo кладёт анимации в отдельные файлы с «@» в имени — тело без него.
                if (Path.GetFileNameWithoutExtension(path).Contains("@"))
                    continue;

                candidates.Add(path);
            }

            if (candidates.Count == 0)
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                    if (path.ToLowerInvariant().EndsWith(".fbx"))
                        candidates.Add(path);
                }
            }

            candidates.Sort();

            return candidates.Count > 0 ? candidates[0] : null;
        }

        private static void ConfigureImport(string path, bool humanoid)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
                return;

            bool dirty = false;
            ModelImporterAnimationType wanted = humanoid
                ? ModelImporterAnimationType.Human
                : ModelImporterAnimationType.Generic;

            if (importer.animationType != wanted)
            {
                importer.animationType = wanted;
                dirty = true;
            }

            if (humanoid && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        /// <summary>Приводит к одному типу рига ВСЕ FBX в папке персонажа (тело + клипы).</summary>
        private static void ConfigureImportForAll(bool humanoid)
        {
            if (!AssetDatabase.IsValidFolder(CharacterSourceFolder))
                return;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { CharacterSourceFolder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (path.ToLowerInvariant().EndsWith(".fbx"))
                    ConfigureImport(path, humanoid);
            }
        }

        private static Avatar LoadAvatar(string modelPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);

            for (int i = 0; i < assets.Length; i++)
            {
                var avatar = assets[i] as Avatar;

                if (avatar != null)
                    return avatar;
            }

            return null;
        }

        /// <summary>Собирает клипы по всем FBX папки и раскладывает по ролям.</summary>
        private static Dictionary<string, AnimationClip> CollectClips(string folder)
        {
            var result = new Dictionary<string, AnimationClip>();

            if (!AssetDatabase.IsValidFolder(folder))
                return result;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (!path.ToLowerInvariant().EndsWith(".fbx"))
                    continue;

                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);

                for (int a = 0; a < assets.Length; a++)
                {
                    var clip = assets[a] as AnimationClip;

                    if (clip == null || clip.name.StartsWith("__preview__"))
                        continue;

                    string id = clip.name.ToLowerInvariant();

                    if (!result.ContainsKey("idle") && id.Contains("idle") && !id.Contains("idle_"))
                        result["idle"] = clip;
                    else if (!result.ContainsKey("idle") && id.Contains("idle"))
                        result["idle"] = clip;

                    if (!result.ContainsKey("walk") && id.Contains("walk"))
                        result["walk"] = clip;

                    if (!result.ContainsKey("run") && (id.Contains("run") || id.Contains("jog") || id.Contains("sprint")))
                        result["run"] = clip;

                    if (!result.ContainsKey("jump") && (id.Contains("jump") || id.Contains("fall") || id.Contains("air")))
                        result["jump"] = clip;
                }
            }

            if (!result.ContainsKey("walk") && result.ContainsKey("run"))
                result["walk"] = result["run"];

            return result;
        }

        /// <summary>Animator Controller: BlendTree Idle/Walk/Run по параметру Speed + состояние Jump.</summary>
        private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip jump, bool interactive)
        {
            if (idle == null && walk == null && run == null)
            {
                string message = "Клипов (idle/walk/run) не найдено в " + CharacterSourceFolder +
                                 "\nСкачайте анимации на Mixamo (In Place, FBX for Unity) и положите .fbx туда же.";

                if (interactive)
                    EditorUtility.DisplayDialog("Atagi · Анимации", message, "Понятно");
                else
                    Debug.LogWarning("[Atagi] " + message);

                return null;
            }

            AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState locomotion = machine.AddState("Locomotion");
            locomotion.speed = 1f;

            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(tree, controller);

            // Пороги под скорости PlayerMotor: Speed01 = PlanarSpeed / runSpeed.
            // walk 2.0 м/с при runSpeed 4.6 → 0.43; бег → 1.0.
            float walkThreshold = 0.43f;

            if (idle != null)
                tree.AddChild(idle, 0f);

            if (walk != null)
                tree.AddChild(walk, walkThreshold);

            if (run != null)
                tree.AddChild(run, 1f);

            locomotion.motion = tree;
            machine.defaultState = locomotion;

            if (jump != null)
            {
                AnimatorState jumpState = machine.AddState("Jump");
                jumpState.motion = jump;

                AnimatorStateTransition toJump = locomotion.AddTransition(jumpState);
                toJump.hasExitTime = false;
                toJump.duration = 0.08f;
                toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

                AnimatorStateTransition back = jumpState.AddTransition(locomotion);
                back.hasExitTime = false;
                back.duration = 0.12f;
                back.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            }

            EditorUtility.SetDirty(controller);

            return controller;
        }

        private static string BuildCharacterPrefab(string modelPath, Avatar avatar, RuntimeAnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (model == null)
                return null;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Ryzhik";
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var animator = instance.GetComponent<Animator>();

            if (animator == null)
                animator = instance.AddComponent<Animator>();

            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var colliders = instance.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
                Object.DestroyImmediate(colliders[i]);

            ApplyBodyMaterial(instance);

            EnsureFolder(CharacterOutputFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, CharacterPrefabPath);
            Object.DestroyImmediate(instance);

            return CharacterPrefabPath;
        }

        /// <summary>
        /// Если у модели нет текстур (частый случай у FBX с внешними .png/.tga),
        /// ставим единый «рыжий» материал — без розовых и серых «болванок».
        /// </summary>
        private static void ApplyBodyMaterial(GameObject instance)
        {
            Material body = CreateBodyMaterial();

            if (body == null)
                return;

            var renderers = instance.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                bool needsBody = materials.Length == 0;

                for (int m = 0; m < materials.Length && !needsBody; m++)
                {
                    if (materials[m] == null || materials[m].mainTexture == null)
                        needsBody = true;
                }

                if (!needsBody)
                    continue;

                int count = Mathf.Max(1, materials.Length);
                var replacement = new Material[count];

                for (int m = 0; m < count; m++)
                    replacement[m] = body;

                renderers[i].sharedMaterials = replacement;
            }
        }

        private static Material CreateBodyMaterial()
        {
            string path = CharacterOutputFolder + "/M_Ryzhik_Body.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (existing != null)
                return existing;

            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Shader shader = pipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
                return null;

            var material = new Material(shader) { name = "M_Ryzhik_Body" };
            var color = new Color(0.26f, 0.31f, 0.40f, 1f);   // тёмно-синяя зимняя куртка, не «кожа»

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.14f);

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.14f);

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // =====================================================================
        //  3. Кит вокзала
        // =====================================================================
        [MenuItem("Atagi/3. Кит вокзала: проверить", false, 3)]
        public static void CheckStationKit()
        {
            EnsureFolder(StationFolder);

            var present = new List<string>();
            var missing = new List<string>();

            for (int i = 0; i < StationModules.Length; i++)
            {
                string name = StationModules[i];
                string path = StationFolder + "/" + name + ".prefab";
                string modelPath = StationFolder + "/" + name + ".fbx";

                bool exists = File.Exists(path) || File.Exists(modelPath) ||
                              AssetDatabase.LoadAssetAtPath<GameObject>(StationFolder + "/" + name) != null;

                if (exists)
                    present.Add(name);
                else
                    missing.Add(name);
            }

            MakeModelsReadable(StationFolder);

            string report = "Папка кита: " + StationFolder +
                            "\n\nЕсть: " + (present.Count > 0 ? string.Join(", ", present.ToArray()) : "—") +
                            "\nНе хватает: " + (missing.Count > 0 ? string.Join(", ", missing.ToArray()) : "—") +
                            "\n\nИмена файлов должны совпадать: " + string.Join(", ", StationModules) +
                            "\n(FBX кладётся прямо сюда, префаб не обязателен.)" +
                            "\n\nИсточники CC0 — docs/ASSET_IMPORT_PLAYBOOK.md.";

            EditorUtility.DisplayDialog("Atagi · Вокзал", report, "Ок");
            Debug.Log("[Atagi] Кит вокзала: есть " + present.Count + " из " + StationModules.Length);
        }

        /// <summary>MeshCollider работает только с читаемыми мешами — включаем Read/Write у моделей кита.</summary>
        private static void MakeModelsReadable(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;

                if (importer == null || importer.isReadable)
                    continue;

                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        // =====================================================================
        //  4. TMP
        // =====================================================================
        [MenuItem("Atagi/4. TMP: Essentials + нейм-плейты", false, 4)]
        public static void SetupTextMeshPro()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string packageRoot = Path.Combine(projectRoot, "Packages/com.unity.ugui");
            string packagePath = null;

            if (Directory.Exists(packageRoot))
            {
                string[] files = Directory.GetFiles(packageRoot, "*Essential*.unitypackage", SearchOption.AllDirectories);

                if (files.Length > 0)
                    packagePath = files[0];
            }

            bool essentialsPresent = File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset");

            if (!essentialsPresent && !string.IsNullOrEmpty(packagePath))
            {
                AssetDatabase.ImportPackage(packagePath, false);
                Debug.Log("[Atagi] Импортированы TMP Essentials: " + packagePath);
            }
            else if (!essentialsPresent)
            {
                Debug.LogWarning("[Atagi] Не нашёл TMP Essentials в пакете. Импортируйте вручную: Window → TextMeshPro → Import TMP Essential Resources.");
            }

            bool enabledNow = ToggleDefine("ATAGI_TMP");

            EditorUtility.DisplayDialog(
                "Atagi · TMP",
                (essentialsPresent || !string.IsNullOrEmpty(packagePath)
                    ? "TMP Essentials: ок\n"
                    : "TMP Essentials: не найдены — импортируйте вручную\n") +
                "\nНейм-плейты TMP: " + (enabledNow ? "ВКЛЮЧЕНЫ" : "ВЫКЛЮЧЕНЫ") +
                "\n\nUnity перезагрузит скрипты. Если появятся красные ошибки — запустите это меню ещё раз, " +
                "чтобы вернуть обычные 3D-надписи.",
                "Ок");
        }

        /// <summary>Переключает define ATAGI_TMP. Возвращает новое состояние (true = включён).</summary>
        private static bool ToggleDefine(string define)
        {
            var target = UnityEditor.Build.NamedBuildTarget.Standalone;
            string symbols = PlayerSettings.GetScriptingDefineSymbols(target) ?? string.Empty;

            var list = new List<string>(symbols.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries));
            bool enabled = list.Contains(define);

            if (enabled)
                list.Remove(define);
            else
                list.Add(define);

            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list.ToArray()));

            return !enabled;
        }

        // =====================================================================
        //  Утилиты
        // =====================================================================
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];

                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);

                current = next;
            }
        }
    }
}
