namespace Atagi.Launcher.Models
{
    /// <summary>Настройки лаунчера (хранятся в %LOCALAPPDATA%\Atagi\launcher.json).</summary>
    public sealed class LauncherSettings
    {
        public string LastNickname { get; set; } = string.Empty;
        public bool RememberNickname { get; set; } = true;
        public string ServerName { get; set; } = "Chechnya";
        public string GamePath { get; set; } = string.Empty;
        public bool MinimizeWhilePlaying { get; set; } = true;
    }
}
