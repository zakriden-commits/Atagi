using System;
using System.IO;
using System.Text;
using UnityEngine;

#if UNITY_5_3_OR_NEWER
// UAL0010/UAL0013 — информационные проверки нового анализатора Unity 6.7 (статическое состояние).
// На игру не влияют; вне Unity (например, в лаунчере) этот блок не компилируется.
#pragma warning disable UAL0010, UAL0013
#endif

namespace Atagi.Game.Core
{
    /// <summary>
    /// Простой потокобезопасный логгер: пишет в Unity Console и в файл
    /// AtagiPaths.LogsDirectory/session_yyyy-MM-dd_HH-mm-ss.log.
    /// Файл нужен, чтобы разбирать баги лаунчера/клиента у игроков.
    /// </summary>
    public static class AtagiLog
    {
        private static readonly object Sync = new object();
        private static string _filePath;
        private static bool _initialized;
        private static bool _fileEnabled = true;

        public static string FilePath => _filePath;

        public static void Init(bool writeToFile = true)
        {
            lock (Sync)
            {
                if (_initialized)
                    return;

                _initialized = true;
                _fileEnabled = writeToFile;

                if (!writeToFile)
                    return;

                try
                {
                    AtagiPaths.EnsureDirectory(AtagiPaths.LogsDirectory);
                    _filePath = Path.Combine(
                        AtagiPaths.LogsDirectory,
                        "session_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".log");

                    File.WriteAllText(_filePath,
                        "# Atagi client log · " + DateTime.Now.ToString("u") + Environment.NewLine +
                        "# version " + Application.version + " · unity " + Application.unityVersion + Environment.NewLine,
                        Encoding.UTF8);
                }
                catch (Exception e)
                {
                    _fileEnabled = false;
                    Debug.LogWarning("[Atagi] Не удалось создать файл лога: " + e.Message);
                }
            }

            Info("Лог открыт: " + _filePath);
        }

        public static void Info(string message) => Write("INFO ", message, null, LogType.Log);
        public static void Warn(string message) => Write("WARN ", message, null, LogType.Warning);
        public static void Error(string message, Exception exception = null) => Write("ERROR", message, exception, LogType.Error);

        private static void Write(string level, string message, Exception exception, LogType type)
        {
            string line = DateTime.Now.ToString("HH:mm:ss.fff") + " [" + level + "] " + message;
            if (exception != null)
                line += Environment.NewLine + exception;

            if (type == LogType.Error)
                Debug.LogError(line);
            else if (type == LogType.Warning)
                Debug.LogWarning(line);
            else
                Debug.Log(line);

            AppendToFile(line);
        }

        private static void AppendToFile(string line)
        {
            if (!_fileEnabled)
                return;

            lock (Sync)
            {
                if (string.IsNullOrEmpty(_filePath))
                    return;

                try
                {
                    File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                    // Лог не должен ронять игру.
                    _fileEnabled = false;
                }
            }
        }
    }
}
