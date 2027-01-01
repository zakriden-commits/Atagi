using System;
using System.IO;
using System.Text;

namespace Atagi.Launcher.Services
{
    /// <summary>
    /// Простой файловый лог лаунчера. Нужен, чтобы разбирать «у меня не запускается»
    /// без экрана консоли: %LOCALAPPDATA%\Atagi\launcher.log.
    /// </summary>
    public static class FileLogger
    {
        private static readonly object Sync = new object();
        private static bool _disabled;

        public static void Init()
        {
            try
            {
                AppPaths.EnsureDataDirectory();

                // Не даём логу расти бесконечно: > 2 МБ → пересоздаём.
                if (File.Exists(AppPaths.LogFile) && new FileInfo(AppPaths.LogFile).Length > 2 * 1024 * 1024)
                    File.Delete(AppPaths.LogFile);

                Write("INFO", "Лаунчер запущен · " + DateTime.Now.ToString("u"));
            }
            catch
            {
                _disabled = true;
            }
        }

        public static void Info(string message) => Write("INFO", message);
        public static void Warn(string message) => Write("WARN", message);
        public static void Error(string message, Exception exception = null) =>
            Write("ERROR", message + (exception == null ? string.Empty : Environment.NewLine + exception));

        private static void Write(string level, string message)
        {
            if (_disabled)
                return;

            lock (Sync)
            {
                try
                {
                    File.AppendAllText(AppPaths.LogFile,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + message + Environment.NewLine,
                        Encoding.UTF8);
                }
                catch
                {
                    _disabled = true;
                }
            }
        }
    }
}
