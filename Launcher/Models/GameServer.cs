using System.Text.Json.Serialization;
using System.Windows.Media;

namespace Atagi.Launcher.Models
{
    /// <summary>
    /// Сервер в списке лаунчера. Пока сервер один — «Chechnya» с зелёным маркером,
    /// но структура готова к списку из servers.json (и к пингу в будущем).
    /// </summary>
    public sealed class GameServer
    {
        public string Name { get; set; } = "Chechnya";
        public string Endpoint { get; set; } = "play.atagi.local:7777";
        public string Channel { get; set; } = "основной";
        public bool IsOnline { get; set; } = true;
        public int Players { get; set; }
        public int MaxPlayers { get; set; } = 200;
        public int PingMs { get; set; } = 24;

        [JsonIgnore]
        public Brush StatusBrush => IsOnline
            ? new SolidColorBrush(Color.FromRgb(0x46, 0xE0, 0x8A))
            : new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x6B));

        [JsonIgnore]
        public Brush StatusGlowBrush => IsOnline
            ? new SolidColorBrush(Color.FromArgb(0x55, 0x46, 0xE0, 0x8A))
            : new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0x6B, 0x6B));

        [JsonIgnore]
        public string StatusText => IsOnline ? "онлайн" : "оффлайн";

        [JsonIgnore]
        public string PlayersText => Players + " / " + MaxPlayers;

        [JsonIgnore]
        public string DetailsText => Endpoint + "  ·  " + Channel + (IsOnline ? "  ·  " + PingMs + " мс" : string.Empty);
    }

    /// <summary>Файл servers.json (лежит рядом с лаунчером, можно править без пересборки).</summary>
    public sealed class ServerListFile
    {
        public System.Collections.Generic.List<GameServer> Servers { get; set; }
    }
}
