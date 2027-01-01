using System.Collections;
using System.IO;
using System.Collections.Generic;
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
    /// Пайплайн ассетов: модель «Рыжика» (Humanoid/Generic), Animator с BlendTree
    /// Idle → Walk → Run + Jump/Fall, префаб в Resources и проверка кита вокзала.
    ///
    /// Понимает файлы Mixamo как есть: роли клипов определяются по ИМЕНИ ФАЙЛА
    /// («Standing Idle.fbx», «Running.fbx», «Jump.fbx»), потому что внутри Mixamo
    /// клип всегда называется «mixamo.com».
    ///
    /// Меню: Atagi → 2 (персонаж), Atagi → Проверить вокзал, Atagi → TMP.
    /// </summary>
    public static class AtagiArtSetup
    {
        public const string CharacterSourceFolder = "Assets/Atagi/Art/Characters/Ryzhik";
        public const string CharacterOutputFolder = "Assets/Atagi/Resources/Atagi/Characters";
        public const string CharacterPrefabPath = CharacterOutputFolder + "/Ryzhik.prefab";
        public const string ControllerPath = CharacterOutputFolder + "/RyzhikController.controller";
        public const string StationFolder = "Assets/Atagi/Resources/Atagi/Station";

        private static readonly string[] StationRoles =
        {
            "platform", "rail", "station_building", "canopy", "sign", "bench", "lamp", "bin", "road"
        };

        // =====================================================================
        //  2. Модель «Рыжика»
        // =====================================================================
        [MenuItem("Atagi/2. Собрать персонажа", false, 1)]
        public static void SetupRyzhik()
        {
            EnsureRyzhikPrefab(true);
        }

        /// <summary>
        /// FBX → Humanoid → Animator → префаб в Resources.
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
                                 "\n\nПоложите туда файлы Mixamo (персонаж + анимации) и запустите меню снова.";

                if (interactive)
                    EditorUtility.DisplayDialog("Atagi · Рыжик", message, "Понятно");
                else
                    Debug.LogWarning("[Atagi] " + message);

                return false;
            }

            // Humanoid нужен и телу, и клипам: тогда Unity привязывает анимацию по «мышцам».
            ConfigureImportForAll(true);

            Avatar avatar = LoadAvatar(bodyPath);
            bool humanoid = avatar != null && avatar.isValid && avatar.isHuman;

            if (!humanoid)
            {
                ConfigureImportForAll(false);
                avatar = null;

                Debug.LogWarning("[Atagi] Humanoid-маппинг не удался — импорт переключён на Generic.\n" +
                                 "Если персонаж стоит неподвижно: FBX → Rig → Animation Type = Humanoid → " +
                                 "Avatar Definition = Create From This Model → Apply.");
            }

            LogBodyChoice(bodyPath);
            LogModelReport();

            Dictionary<string, AnimationClip> clips = CollectClips(CharacterSourceFolder);

            AnimationClip idle;
            AnimationClip walk;
            AnimationClip run;
            AnimationClip jump;
            AnimationClip fall;
            AnimationClip attack;

            clips.TryGetValue("idle", out idle);
            clips.TryGetValue("walk", out walk);
            clips.TryGetValue("run", out run);
            clips.TryGetValue("jump", out jump);
            clips.TryGetValue("fall", out fall);
            clips.TryGetValue("attack", out attack);

            if (jump == null)
                jump = fall;

            AnimatorController controller = BuildController(idle, walk, run, jump, fall, attack, interactive);

            if (controller == null)
                return false;

            BuildCharacterPrefab(bodyPath, avatar, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<b>[Atagi]</b> «Рыжик» готов: " + CharacterPrefabPath +
                      "\nРиг: " + (humanoid ? "Humanoid" : "Generic (Humanoid не смапился)") +
                      "\nКлипы — idle: " + ClipName(idle) + ", walk: " + ClipName(walk) +
                      ", run: " + ClipName(run) + ", jump: " + ClipName(jump) +
                      ", fall: " + ClipName(fall) + ", удар: " + ClipName(attack));

            if (walk == null && run != null)
                Debug.LogWarning("[Atagi] Нет клипа ходьбы (walk) — на малой скорости используется бег. " +
                                 "Скачайте в Mixamo «Walking» и запустите меню 2 снова.");

            return true;
        }

        /// <summary>Какое тело выбрано и почему — одной строкой в Console.</summary>
        private static void LogBodyChoice(string bodyPath)
        {
            long megabytes = 0;

            try
            {
                megabytes = new FileInfo(bodyPath).Length / (1024 * 1024);
            }
            catch
            {
                // размер недоступен
            }

            Debug.Log("<b>[Atagi] Тело персонажа: " + Path.GetFileName(bodyPath) + " (" + megabytes + " МБ, клипов: " +
                      CountClips(bodyPath) + ")</b>");

            if (CountClips(bodyPath) > 0)
            {
                Debug.LogWarning("[Atagi] ВНИМАНИЕ: тело взято из АНИМАЦИОННОГО файла (" + Path.GetFileName(bodyPath) +
                                 ") — у Mixamo это голая тестовая болванка. Одетый персонаж качается в Mixamo → Characters " +
                                 "(Download FBX Binary, T-pose, With Skin); файл кладётся в Atagi/Art/Characters/Ryzhik, " +
                                 "затем Atagi → 1. Скачать ассеты из Drive (Ch42_nonPBR.fbx) и Atagi → 2.");
            }
        }

        private static void LogModelReport()
        {
            var models = ListModels(CharacterSourceFolder);
            var builder = new System.Text.StringBuilder();
            builder.Append("[Atagi] Файлы персонажа (").Append(models.Count).Append("):");

            for (int i = 0; i < models.Count; i++)
            {
                builder.Append("\n  ").Append(Path.GetFileName(models[i]))
                       .Append(" → роль: ").Append(RoleOf(models[i]))
                       .Append(", клипов: ").Append(CountClips(models[i]));
            }

            Debug.Log(builder.ToString());
        }

        private static string ClipName(AnimationClip clip)
        {
            return clip != null ? clip.name : "НЕТ";
        }

        private static string FindBodyModel(string folder)
        {
            var models = ListModels(folder);

            if (models.Count == 0)
                return null;

            string namedBody = null;
            string skinned = null;
            string heaviest = null;
            long heaviestSize = 0;

            for (int i = 0; i < models.Count; i++)
            {
                if (namedBody == null && RoleOf(models[i]) == "body")
                    namedBody = models[i];

                if (skinned == null && HasSkinnedMesh(models[i]) && CountClips(models[i]) == 0)
                    skinned = models[i];

                try
                {
                    long size = new FileInfo(models[i]).Length;

                    if (size > heaviestSize)
                    {
                        heaviestSize = size;
                        heaviest = models[i];
                    }
                }
                catch
                {
                    // размер файла может быть недоступен — не критично
                }
            }

            // 1) имя говорит «это тело»; 2) скин без анимаций (чистая T-поза); 3) самый большой файл.
            return namedBody ?? skinned ?? heaviest ?? models[0];
        }

        private static bool HasSkinnedMesh(string modelPath)
        {
            SkinnedMeshRenderer renderer = null;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (prefab != null)
                renderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);

            if (renderer != null)
                return true;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);

            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Mesh)
                    return true;
            }

            return false;
        }

        private static int CountClips(string modelPath)
        {
            int count = 0;
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);

            for (int i = 0; i < assets.Length; i++)
            {
                var clip = assets[i] as AnimationClip;

                if (clip != null && !clip.name.StartsWith("__preview__"))
                    count++;
            }

            return count;
        }

        private static List<string> ListModels(string folder)
        {
            var result = new List<string>();

            if (!AssetDatabase.IsValidFolder(folder))
                return result;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (path.ToLowerInvariant().EndsWith(".fbx"))
                    result.Add(path);
            }

            result.Sort();

            return result;
        }

        /// <summary>Роль файла по имени (Mixamo: внутрь FBX клип называется «mixamo.com»).</summary>
        private static string RoleOf(string assetPath)
        {
            string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();

            // Персонаж (Ch42_nonPBR и любые «модельные» имена) — раньше всех остальных проверок.
            if (name.Contains("nonpbr") || name.Contains("non_pbr") || name.Contains("ch42") ||
                name.Contains("body") || name.Contains("ryzhik") || name.Contains("character") ||
                name.Contains("tpose") || name.Contains("t-pose") || name.Contains("avatar"))
                return "body";

            if (name.Contains("punch") || name.Contains("hook") || name.Contains("attack") ||
                name.Contains("hit") || name.Contains("zombie"))
                return "attack";

            if (name.Contains("dying") || name.Contains("die") || name.Contains("death"))
                return "death";

            if (name.Contains("injured") || name.Contains("fall") || name.Contains("air") || name.Contains("land"))
                return "fall";

            if (name.Contains("idle") || name.Contains("breath"))
                return "idle";

            if (name.Contains("walk"))
                return "walk";

            if (name.Contains("run") || name.Contains("jog") || name.Contains("sprint"))
                return "run";

            if (name.Contains("jump"))
                return "jump";

            return "other";
        }

        private static void ConfigureImportForAll(bool humanoid)
        {
            var models = ListModels(CharacterSourceFolder);

            for (int i = 0; i < models.Count; i++)
                ConfigureImport(models[i], humanoid);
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

            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                dirty = true;
            }

            // Зацикливание: без loopTime клип проигрывается ОДИН раз и замирает на последнем кадре.
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                string role = RoleOf(path);
                bool loop = role != "attack" && role != "jump" && role != "fall";
                bool clipsChanged = false;

                for (int c = 0; c < clips.Length; c++)
                {
                    if (clips[c].loopTime != loop || clips[c].loopPose != loop)
                        clipsChanged = true;

                    clips[c].loopTime = loop;
                    clips[c].loopPose = loop;
                }

                if (clipsChanged)
                {
                    importer.clipAnimations = clips;
                    dirty = true;
                }
            }

            if (dirty)
                importer.SaveAndReimport();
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

        /// <summary>Раскладывает клипы по ролям: сначала по имени файла, затем по имени клипа.</summary>
        /// <summary>
        /// Порядок кандидатов на клипы: удар берём из «zombie punch» (это новая анимация удара),
        /// остальные роли — из самых лёгких файлов (чистые анимации без скина).
        /// </summary>
        private static int CompareClipSources(string a, string b)
        {
            int punchA = Path.GetFileName(a).ToLowerInvariant().Contains("zombie") ? 0 : 1;
            int punchB = Path.GetFileName(b).ToLowerInvariant().Contains("zombie") ? 0 : 1;

            if (punchA != punchB)
                return punchA - punchB;

            try
            {
                return new FileInfo(a).Length.CompareTo(new FileInfo(b).Length);
            }
            catch
            {
                return string.Compare(a, b, System.StringComparison.Ordinal);
            }
        }

        private static Dictionary<string, AnimationClip> CollectClips(string folder)
        {
            var result = new Dictionary<string, AnimationClip>();
            var models = ListModels(folder);

            // Сначала лёгкие файлы: у Mixamo это чистые анимации (Without Skin),
            // тяжёлые «with skin» нужны только для меша тела.
            models.Sort(CompareClipSources);

            for (int i = 0; i < models.Count; i++)
            {
                string role = RoleOf(models[i]);
                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(models[i]);
                AnimationClip firstClip = null;

                for (int a = 0; a < assets.Length; a++)
                {
                    var clip = assets[a] as AnimationClip;

                    if (clip == null || clip.name.StartsWith("__preview__"))
                        continue;

                    if (firstClip == null)
                        firstClip = clip;

                    // Роль по имени файла имеет приоритет (Mixamo), иначе — по имени клипа.
                    string byClip = RoleOf(clip.name);

                    if (!result.ContainsKey(byClip) && byClip != "other")
                        result[byClip] = clip;
                }

                if (firstClip != null && role != "other" && role != "body" && !result.ContainsKey(role))
                    result[role] = firstClip;
            }

            if (!result.ContainsKey("walk") && result.ContainsKey("run"))
                result["walk"] = result["run"];

            return result;
        }

        /// <summary>BlendTree Idle/Walk/Run по параметру Speed + состояния Jump и Fall.</summary>
        private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run,
            AnimationClip jump, AnimationClip fall, AnimationClip attack, bool interactive)
        {
            if (idle == null && walk == null && run == null)
            {
                string message = "Клипов (idle/walk/run) не найдено в " + CharacterSourceFolder +
                                 "\nПоложите туда FBX из Mixamo: Standing Idle, Walking, Running, Jump.";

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
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState locomotion = machine.AddState("Locomotion");

            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(tree, controller);

            if (idle != null)
                tree.AddChild(idle, 0f);

            if (walk != null)
                tree.AddChild(walk, 0.43f);

            if (run != null)
                tree.AddChild(run, 1f);

            locomotion.motion = tree;
            machine.defaultState = locomotion;

            if (jump != null)
            {
                AnimatorState jumpState = machine.AddState("Jump");
                jumpState.motion = jump;

                // Скорость состояния подгоняем под реальное время полёта (~0.85 с),
                // иначе прыжок обрезается на середине и «начинается» не с начала.
                float airtime = 0.85f;
                jumpState.speed = Mathf.Clamp(jump.length / airtime, 0.5f, 2.2f);

                AnimatorStateTransition toJump = locomotion.AddTransition(jumpState);
                toJump.hasExitTime = false;
                toJump.exitTime = 0f;
                toJump.offset = 0f;
                toJump.duration = 0.14f;
                toJump.hasFixedDuration = true;
                toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

                AnimatorStateTransition back = jumpState.AddTransition(locomotion);
                back.hasExitTime = false;
                back.duration = 0.18f;
                back.hasFixedDuration = true;
                back.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

                AnimatorState fallState = null;

                if (fall != null)
                {
                    fallState = machine.AddState("Fall");
                    fallState.motion = fall;

                    AnimatorStateTransition toFall = jumpState.AddTransition(fallState);
                    toFall.hasExitTime = true;
                    toFall.exitTime = 0.7f;
                    toFall.duration = 0.1f;

                    AnimatorStateTransition fallToGround = fallState.AddTransition(locomotion);
                    fallToGround.hasExitTime = false;
                    fallToGround.duration = 0.12f;
                    fallToGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                }
            }

            if (attack != null)
            {
                AnimatorState attackState = machine.AddState("Attack");
                attackState.motion = attack;

                // Плавный вход/выход: резкий щелчок из Idle в удар выглядел как телепорт.
                AnimatorStateTransition toAttack = locomotion.AddTransition(attackState);
                toAttack.hasExitTime = false;
                toAttack.exitTime = 0f;
                toAttack.offset = 0f;
                toAttack.duration = 0.2f;
                toAttack.hasFixedDuration = true;
                toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                toAttack.canTransitionToSelf = false;

                AnimatorStateTransition fromAttack = attackState.AddTransition(locomotion);
                fromAttack.hasExitTime = true;
                fromAttack.exitTime = 0.78f;
                fromAttack.duration = 0.22f;
                fromAttack.hasFixedDuration = true;
                fromAttack.canTransitionToSelf = false;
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

            ApplyBodyMaterial(instance, modelPath);

            EnsureFolder(CharacterOutputFolder);
            PrefabUtility.SaveAsPrefabAsset(instance, CharacterPrefabPath);
            Object.DestroyImmediate(instance);

            return CharacterPrefabPath;
        }

        /// <summary>
        /// Если у модели нет текстур (FBX с внешними .png), ставим зимний материал —
        /// без «розовых» и «голых» болванок.
        /// </summary>
        /// <summary>
        /// Материалы модели НЕ перекрашиваем: персонаж должен выглядеть так, как скачан.
        /// Подменяем только пустые слоты — иначе «Рыжик» становится однотонным.
        /// </summary>
        private static void ApplyBodyMaterial(GameObject instance, string bodyModelPath = null)
        {
            Material body = CreateBodyMaterial(bodyModelPath);

            if (body == null)
                return;

            var renderers = instance.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                bool changed = false;

                if (materials.Length == 0)
                {
                    renderers[i].sharedMaterial = body;
                    continue;
                }

                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null)
                    {
                        materials[m] = body;
                        changed = true;
                    }
                }

                if (changed)
                    renderers[i].sharedMaterials = materials;
            }
        }

        /// <summary>
        /// Текстура персонажа: сначала встроенная в FBX (Mixamo кладёт её внутрь),
        /// затем любая PNG/JPG рядом с моделями в папке персонажа.
        /// </summary>
        /// <summary>
        /// Текстура персонажа: ТОЛЬКО из его собственного FBX (Mixamo кладёт её внутрь)
        /// либо из файлов с тем же именем (Ch42_nonPBR_0.png). Текстуры чужих моделей
        /// брать нельзя — именно из-за этого «Рыжик» становился голым: подхватывалась
        /// кожа от тестовой болванки Mixamo.
        /// </summary>
        private static Texture2D FindCharacterTexture(string bodyModelPath = null)
        {
            if (string.IsNullOrEmpty(bodyModelPath))
                return null;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(bodyModelPath);

            for (int i = 0; i < assets.Length; i++)
            {
                var embedded = assets[i] as Texture2D;

                if (embedded != null)
                    return embedded;
            }

            string baseName = Path.GetFileNameWithoutExtension(bodyModelPath).ToLowerInvariant();
            string folder = Path.GetDirectoryName(bodyModelPath);

            if (string.IsNullOrEmpty(folder))
                return null;

            folder = folder.Replace('\\', '/');

            if (!AssetDatabase.IsValidFolder(folder))
                return null;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            Texture2D best = null;
            int bestPixels = -1;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                if (!fileName.StartsWith(baseName))
                    continue;

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

                if (texture == null)
                    continue;

                int pixels = texture.width * texture.height;

                if (pixels > bestPixels)
                {
                    bestPixels = pixels;
                    best = texture;
                }
            }

            return best;
        }

        private static Material CreateBodyMaterial(string bodyModelPath = null)
        {
            string path = CharacterOutputFolder + "/M_Ryzhik_Body.mat";
            // Пересоздаём всегда: раньше сюда могла попасть текстура кожи от чужой модели,
            // и персонаж становился однотонно-жёлтым.
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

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
            var color = new Color(0.26f, 0.31f, 0.40f, 1f); // тёмно-синяя зимняя куртка

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            Texture2D skin = FindCharacterTexture(bodyModelPath);

            if (skin != null)
            {
                material.mainTexture = skin;

                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", skin);
            }
            else
            {
                Debug.LogWarning("[Atagi] У модели персонажа нет текстуры — используется однотонный материал. " +
                                 "В Mixamo качайте персонажа в разделе Characters (With Skin), у него текстура встроена в FBX.");
            }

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
        [MenuItem("Atagi/Проверить вокзал", false, 20)]
        public static void CheckStationKit()
        {
            EnsureFolder(StationFolder);

            var present = new List<string>();
            var missing = new List<string>();

            for (int i = 0; i < StationRoles.Length; i++)
            {
                if (FindModuleAsset(StationRoles[i]) != null)
                    present.Add(StationRoles[i]);
                else
                    missing.Add(StationRoles[i]);
            }

            MakeModelsReadable(StationFolder);
            AtagiKitTextures.RelinkAll();

            string report = "Папка кита: " + StationFolder +
                            "\n\nЕсть: " + (present.Count > 0 ? string.Join(", ", present.ToArray()) : "—") +
                            "\nНе хватает: " + (missing.Count > 0 ? string.Join(", ", missing.ToArray()) : "—") +
                            "\n\nИмена файлов не важны — модуль находится по ключевому слову " +
                            "(platform/rail/building/bench/lamp/bin/sign/canopy/road)." +
                            "\n\nИсточники CC0 — docs/ASSET_IMPORT_PLAYBOOK.md.";

            EditorUtility.DisplayDialog("Atagi · Вокзал", report, "Ок");
            Debug.Log("[Atagi] Кит вокзала: есть " + present.Count + " из " + StationRoles.Length +
                      (missing.Count > 0 ? " · нет: " + string.Join(", ", missing.ToArray()) : string.Empty));
        }

        /// <summary>Публичный поиск модуля по роли (используется генератором сцены и StationKit).</summary>
        public static string FindModuleAsset(string role)
        {
            if (!AssetDatabase.IsValidFolder(StationFolder))
                return null;

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { StationFolder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                if (name == role)
                    return path;
            }

            string[] keywords = KeywordsFor(role);

            for (int k = 0; k < keywords.Length; k++)
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                    if (name.Contains(keywords[k]))
                        return path;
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
                case "bench": return new[] { "bench", "seat", "furniture" };
                case "lamp": return new[] { "lamp", "light", "post" };
                case "bin": return new[] { "bin", "trash", "barrel" };
                case "road": return new[] { "road", "street", "asphalt", "sidewalk" };
                default: return new string[0];
            }
        }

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
        [MenuItem("Atagi/TMP: нейм-плейты", false, 25)]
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
                Debug.LogWarning("[Atagi] TMP Essentials не найдены. Импорт: Window → TextMeshPro → Import TMP Essential Resources.");
            }

            bool enabledNow = ToggleDefine("ATAGI_TMP");

            EditorUtility.DisplayDialog(
                "Atagi · TMP",
                (essentialsPresent || !string.IsNullOrEmpty(packagePath)
                    ? "TMP Essentials: ок\n"
                    : "TMP Essentials: не найдены — импортируйте вручную\n") +
                "\nНейм-плейты TMP: " + (enabledNow ? "ВКЛЮЧЕНЫ" : "ВЫКЛЮЧЕНЫ") +
                "\n\nUnity перезагрузит скрипты. Если появятся красные ошибки — запустите меню снова, " +
                "чтобы вернуть обычные 3D-надписи.",
                "Ок");
        }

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
