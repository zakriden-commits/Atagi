using System;
using System.Globalization;

namespace Atagi.Game.Core
{
    /// <summary>
    /// Разбор аргументов командной строки, которые передаёт лаунчер клиенту.
    ///
    /// Формат (поддерживаются оба варианта записи):
    ///   Atagi.exe -nick "Дени_Закри" -server "Chechnya" -launcherPid 12345
    ///   Atagi.exe --nick=Дени_Закри --server=Chechnya
    ///
    /// Клиент НЕ доверяет нику из командной строки: он прогоняет его через
    /// <see cref="Atagi.Shared.NicknameRule"/> и, при нарушении формата,
    /// показывает экран исправления ника (или уходит в dev-режим в редакторе).
    /// </summary>
    public sealed class LaunchArguments
    {
        public const string DefaultServer = "Chechnya";

        public string Nickname { get; private set; } = string.Empty;
        public string ServerName { get; private set; } = DefaultServer;
        public int LauncherPid { get; private set; }
        public bool DevMode { get; private set; }
        public bool SkipIntro { get; private set; }

        /// <summary>Признак того, что игру запустил лаунчер (а не двойной клик по exe).</summary>
        public bool StartedByLauncher => LauncherPid > 0 || !string.IsNullOrEmpty(Nickname);

        public static LaunchArguments FromEnvironment()
        {
            return Parse(Environment.GetCommandLineArgs());
        }

        public static LaunchArguments Parse(string[] args)
        {
            var result = new LaunchArguments();
            if (args == null)
                return result;

            for (int i = 0; i < args.Length; i++)
            {
                string raw = args[i];
                if (string.IsNullOrEmpty(raw))
                    continue;

                // Игнорируем нулевой элемент (путь к exe) и обычные позиционные аргументы.
                char first = raw[0];
                if (first != '-' && first != '+' && first != '/')
                    continue;

                string token = raw.TrimStart('-', '+', '/');

                string key = token;
                string value = null;
                int eq = token.IndexOf('=');
                if (eq >= 0)
                {
                    key = token.Substring(0, eq);
                    value = token.Substring(eq + 1);
                }

                key = key.Trim().ToLowerInvariant();

                switch (key)
                {
                    case "nick":
                    case "nickname":
                    case "name":
                        result.Nickname = TakeValue(value, args, ref i);
                        break;

                    case "server":
                    case "servername":
                        string server = TakeValue(value, args, ref i);
                        if (!string.IsNullOrEmpty(server))
                            result.ServerName = server;
                        break;

                    case "launcherpid":
                    case "pid":
                        string pid = TakeValue(value, args, ref i);
                        int parsed;
                        if (int.TryParse(pid, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                            result.LauncherPid = parsed;
                        break;

                    case "dev":
                    case "develop":
                        result.DevMode = true;
                        break;

                    case "skipintro":
                        result.SkipIntro = true;
                        break;
                }
            }

            return result;
        }

        private static string TakeValue(string inlineValue, string[] args, ref int index)
        {
            if (!string.IsNullOrEmpty(inlineValue))
                return StripQuotes(inlineValue);

            // Значение отдельным аргументом: -nick "Дени_Закри"
            if (index + 1 < args.Length)
            {
                string next = args[index + 1];
                if (!string.IsNullOrEmpty(next) && (next[0] != '-' && next[0] != '+'))
                {
                    index++;
                    return StripQuotes(next);
                }
            }

            return string.Empty;
        }

        private static string StripQuotes(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            if (value.Length >= 2 &&
                ((value[0] == '"' && value[value.Length - 1] == '"') ||
                 (value[0] == '\'' && value[value.Length - 1] == '\'')))
                return value.Substring(1, value.Length - 2);

            return value;
        }

        public override string ToString()
        {
            return "nick=" + Nickname + ", server=" + ServerName + ", launcherPid=" + LauncherPid;
        }
    }
}
