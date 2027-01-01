using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Atagi.Launcher.Services
{
    /// <summary>
    /// Поиск и запуск клиента Unity. Ник передаётся аргументом командной строки:
    ///   Atagi.exe -nick "Дени_Закри" -server "Chechnya" -launcherPid 12345
    /// Клиент повторно валидирует ник (см. NicknameRule) — лаунчеру он не доверяет.
    /// </summary>
    public sealed class GameProcessLauncher
    {
        public const string GameExecutableName = "Atagi.exe";

        /// <summary>Ищет клиент: сначала явный путь из настроек, потом типовые места рядом с лаунчером.</summary>
        public string ResolveGamePath(string configuredPath)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
                return configuredPath;

            foreach (string candidate in GetCandidatePaths())
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        private static System.Collections.Generic.IEnumerable<string> GetCandidatePaths()
        {
            string baseDir = AppPaths.BaseDirectory;

            yield return Path.Combine(baseDir, GameExecutableName);
            yield return Path.Combine(baseDir, "Game", GameExecutableName);
            yield return Path.Combine(baseDir, "..", "Game", GameExecutableName);
            yield return Path.Combine(baseDir, "..", GameExecutableName);
            yield return Path.Combine(baseDir, "..", "..", "Builds", "Windows", GameExecutableName);
            yield return Path.Combine(baseDir, "..", "..", "..", "Builds", "Windows", GameExecutableName);

            // Dev-режим: лаунчер запускается из bin/Debug внутри репозитория —
            // ищем корень репозитория (папка с UnityProject/Assets) и сборку Unity в нём.
            string repoRoot = FindRepositoryRoot(baseDir);
            if (!string.IsNullOrEmpty(repoRoot))
            {
                yield return Path.Combine(repoRoot, "UnityProject", "Builds", "Windows", GameExecutableName);
                yield return Path.Combine(repoRoot, "Builds", "Windows", GameExecutableName);
                yield return Path.Combine(repoRoot, "UnityProject", "Builds", GameExecutableName);
            }
        }

        private static string FindRepositoryRoot(string startDirectory)
        {
            DirectoryInfo directory = new DirectoryInfo(startDirectory);

            for (int depth = 0; depth < 8 && directory != null; depth++)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, "UnityProject", "Assets")))
                    return directory.FullName;

                directory = directory.Parent;
            }

            return null;
        }

        /// <summary>Запускает клиент. Бросает исключение, если запуск невозможен.</summary>
        public Process Start(string gamePath, string nickname, string serverName)
        {
            if (string.IsNullOrWhiteSpace(gamePath) || !File.Exists(gamePath))
                throw new FileNotFoundException("Клиент игры не найден.", gamePath);

            var startInfo = new ProcessStartInfo
            {
                FileName = gamePath,
                WorkingDirectory = Path.GetDirectoryName(gamePath) ?? AppPaths.BaseDirectory,
                UseShellExecute = false
            };

            // ArgumentList сам корректно экранирует кириллицу и пробелы.
            startInfo.ArgumentList.Add("-nick");
            startInfo.ArgumentList.Add(nickname);

            startInfo.ArgumentList.Add("-server");
            startInfo.ArgumentList.Add(serverName);

            startInfo.ArgumentList.Add("-launcherPid");
            startInfo.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));

            try
            {
                Process process = Process.Start(startInfo);

                if (process == null)
                    throw new InvalidOperationException("Process.Start вернул null.");

                FileLogger.Info("Клиент запущен: " + gamePath + " · ник " + nickname + " · сервер " + serverName);
                return process;
            }
            catch (Win32Exception exception)
            {
                FileLogger.Error("Не удалось запустить клиент: " + gamePath, exception);
                throw;
            }
        }
    }
}
