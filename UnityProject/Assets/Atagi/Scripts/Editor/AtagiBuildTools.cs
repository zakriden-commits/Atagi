using System;
using System.IO;
using Atagi.Game.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Atagi.Game.EditorTools
{
    /// <summary>
    /// Сервисные пункты меню Atagi: проверка настроек проекта, сборка Windows-клиента,
    /// доступ к локальным данным (аккаунты/логи) — чтобы не лазить руками в AppData.
    /// </summary>
    public static class AtagiBuildTools
    {
        [MenuItem("Atagi/2. Проверить настройки проекта", false, 2)]
        public static void ValidateProject()
        {
            int errors = 0;
            int warnings = 0;

            void Ok(string message) => Debug.Log("<color=#7FD4FF>[Atagi ✓]</color> " + message);
            void Warn(string message)
            {
                warnings++;
                Debug.LogWarning("<color=#F2D68E>[Atagi !]</color> " + message);
            }
            void Fail(string message)
            {
                errors++;
                Debug.LogError("<color=#FF6B6B>[Atagi ✗]</color> " + message);
            }

            Debug.Log("<b>[Atagi] Проверка проекта…</b>");

            // 1. Input System.
            Type inputSystemType = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
            if (inputSystemType != null)
                Ok("Input System установлен (новый ввод доступен).");
            else
                Warn("Пакет com.unity.inputsystem не найден — останется только старый Input Manager.");

            int handler = ReadActiveInputHandler();
            if (handler == 0)
                Warn("Active Input Handling = Input Manager (Old). Рекомендуем «Both» или «Input System Package» " +
                     "(Project Settings → Player).");
            else
                Ok("Active Input Handling настроен корректно (" + (handler == 1 ? "Input System" : "Both") + ").");

            // 2. Графика.
            if (PlayerSettings.colorSpace == ColorSpace.Linear)
                Ok("Color Space = Linear.");
            else
                Warn("Color Space = Gamma. Для зимней сцены лучше Linear (Project Settings → Player).");

            Ok("Рендер-пайплайн: " + (GraphicsSettingsHasUrp() ? "URP" : "Built-in (тоже поддерживается)"));

            // 3. Идентификация сборки.
            if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
                Warn("Укажите Company Name (влияет на путь сохранений: persistentDataPath).");
            else
                Ok("Company: " + PlayerSettings.companyName + " · Product: " + PlayerSettings.productName);

            // 4. Сцена и префаб.
            if (!File.Exists(AtagiSceneBuilder.ScenePath))
                Fail("Нет сцены " + AtagiSceneBuilder.ScenePath + " — запустите «Atagi → 1. Создать сцену Bootstrap».");
            else if (!IsSceneInBuildSettings(AtagiSceneBuilder.ScenePath))
                Warn("Сцена не добавлена в Build Settings (добавится автоматически при генерации).");
            else
                Ok("Bootstrap-сцена в Build Settings.");

            if (!File.Exists("Assets/Atagi/Prefabs/Player_Ryzhik.prefab"))
                Warn("Префаб «Рыжик» не найден — пересоздайте сцену через пункт 1.");

            // 5. Платформа.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                Warn("Активная платформа: " + EditorUserBuildSettings.activeBuildTarget +
                     ". Для Windows-сборки переключитесь на StandaloneWindows64.");

            if (PlayerSettings.runInBackground == false)
                Warn("Run In Background выключен — окно клиента будет замирать при потере фокуса.");

            string summary = "Ошибок: " + errors + " · предупреждений: " + warnings;
            Debug.Log("<b>[Atagi] Проверка завершена.</b> " + summary);

            EditorUtility.DisplayDialog("Atagi · проверка проекта", summary + "\n\nПодробности — в Console.", "Ок");
        }

        [MenuItem("Atagi/3. Собрать Windows x64", false, 3)]
        public static void BuildWindows()
        {
            if (!File.Exists(AtagiSceneBuilder.ScenePath))
            {
                EditorUtility.DisplayDialog("Atagi",
                    "Сначала создайте сцену: Atagi → 1. Создать сцену Bootstrap.", "Ок");
                return;
            }

            const string outputDirectory = "Builds/Windows";
            const string outputPath = outputDirectory + "/Atagi.exe";

            Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { AtagiSceneBuilder.ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("<b>[Atagi]</b> Сборка готова: " + outputPath +
                          " (" + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " МБ).\n" +
                          "Лаунчер ищет клиент рядом с собой или по пути из launcher.json.");

                EditorUtility.RevealInFinder(outputPath);
            }
            else
            {
                Debug.LogError("[Atagi] Сборка не удалась: " + summary.result + " · ошибок: " + summary.totalErrors);
            }
        }

        [MenuItem("Atagi/4. Открыть папку данных игрока", false, 20)]
        public static void OpenPlayerDataFolder()
        {
            string path = Application.persistentDataPath;
            Directory.CreateDirectory(path);
            EditorUtility.RevealInFinder(path + "/");
        }

        [MenuItem("Atagi/5. Сбросить локальные аккаунты (тест первого входа)", false, 21)]
        public static void ResetLocalAccounts()
        {
            string path = AtagiPaths.AccountsFile;

            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("Atagi", "Файл аккаунтов ещё не создан:\n" + path, "Ок");
                return;
            }

            if (!EditorUtility.DisplayDialog("Atagi",
                    "Удалить локальную базу аккаунтов?\n" + path + "\n\nЭто позволит снова пройти создание пароля.",
                    "Удалить", "Отмена"))
                return;

            File.Delete(path);
            Debug.Log("[Atagi] Локальная база аккаунтов удалена: " + path);
        }

        [MenuItem("Atagi/Документация/Архитектура", false, 60)]
        public static void OpenArchitectureDoc()
        {
            RevealDoc("docs/ARCHITECTURE.md");
        }

        [MenuItem("Atagi/Документация/Плагины и ассеты", false, 61)]
        public static void OpenPluginsDoc()
        {
            RevealDoc("docs/PLUGINS_AND_ASSETS.md");
        }

        private static void RevealDoc(string relativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            string docsPath = Path.GetFullPath(Path.Combine(projectRoot, "..", relativePath));

            if (File.Exists(docsPath))
                EditorUtility.RevealInFinder(docsPath);
            else
                Debug.Log("[Atagi] Документ не найден: " + docsPath);
        }

        private static int ReadActiveInputHandler()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
                return 2;

            var serialized = new SerializedObject(assets[0]);
            SerializedProperty property = serialized.FindProperty("activeInputHandler");
            return property != null ? property.intValue : 2;
        }

        private static bool GraphicsSettingsHasUrp()
        {
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            return pipeline != null && pipeline.GetType().Name.Contains("Universal");
        }

        private static bool IsSceneInBuildSettings(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == path)
                    return true;
            }

            return false;
        }
    }
}
