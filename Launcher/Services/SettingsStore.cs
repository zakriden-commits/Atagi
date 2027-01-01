using System;
using System.IO;
using System.Text.Json;
using Atagi.Launcher.Models;

namespace Atagi.Launcher.Services
{
    /// <summary>Чтение/запись настроек лаунчера с атомарной записью и мягкой деградацией.</summary>
    public sealed class SettingsStore
    {
        private readonly string _path;

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        public SettingsStore(string path)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public LauncherSettings Load()
        {
            try
            {
                if (!File.Exists(_path))
                    return new LauncherSettings();

                string json = File.ReadAllText(_path);
                if (string.IsNullOrWhiteSpace(json))
                    return new LauncherSettings();

                return JsonSerializer.Deserialize<LauncherSettings>(json, Options) ?? new LauncherSettings();
            }
            catch (Exception exception)
            {
                FileLogger.Error("Не удалось прочитать настройки лаунчера: " + _path, exception);
                return new LauncherSettings();
            }
        }

        public void Save(LauncherSettings settings)
        {
            if (settings == null)
                return;

            try
            {
                AppPaths.EnsureDataDirectory();

                string temp = _path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));

                if (File.Exists(_path))
                    File.Delete(_path);

                File.Move(temp, _path);
            }
            catch (Exception exception)
            {
                FileLogger.Error("Не удалось сохранить настройки лаунчера.", exception);
            }
        }
    }
}
