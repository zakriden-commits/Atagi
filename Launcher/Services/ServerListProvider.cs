using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Atagi.Launcher.Models;

namespace Atagi.Launcher.Services
{
    /// <summary>
    /// Список серверов: читается из servers.json рядом с лаунчером.
    /// Если файла нет/он битый — отдаётся один сервер «Chechnya» с зелёным маркером.
    /// Позже сюда добавляется HTTP-пинг (GET /status) и обновление каждые N секунд.
    /// </summary>
    public static class ServerListProvider
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        public static IReadOnlyList<GameServer> Load(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    ServerListFile file = JsonSerializer.Deserialize<ServerListFile>(json, Options);

                    if (file?.Servers != null && file.Servers.Count > 0)
                        return file.Servers;
                }
            }
            catch (Exception exception)
            {
                FileLogger.Error("servers.json повреждён — использую встроенный список.", exception);
            }

            return CreateDefault();
        }

        public static IReadOnlyList<GameServer> CreateDefault()
        {
            return new List<GameServer>
            {
                new GameServer
                {
                    Name = "Chechnya",
                    Endpoint = "play.atagi.local:7777",
                    Channel = "основной",
                    IsOnline = true,
                    Players = 0,
                    MaxPlayers = 200,
                    PingMs = 24
                }
            };
        }
    }
}
