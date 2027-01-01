using System;

namespace Atagi.Game.Core
{
    /// <summary>
    /// Сессия текущего запуска: ник, сервер, статус авторизации, выбранный скин.
    /// Заполняется один раз при старте (GameBootstrap) и только читается остальными системами.
    /// </summary>
    public static class SessionContext
    {
        public static string Nickname { get; private set; } = string.Empty;
        public static string ServerName { get; private set; } = LaunchArguments.DefaultServer;
        public static string SkinId { get; private set; } = "rookie_ryzhik";
        public static bool IsAuthenticated { get; private set; }

        /// <summary>Событие для UI/аналитики: сессия изменилась.</summary>
        public static event Action Changed;

        public static void Begin(string nickname, string serverName)
        {
            Nickname = nickname ?? string.Empty;
            ServerName = string.IsNullOrEmpty(serverName) ? LaunchArguments.DefaultServer : serverName;
            IsAuthenticated = false;
            RaiseChanged();
        }

        public static void MarkAuthenticated(string skinId = null)
        {
            IsAuthenticated = true;
            if (!string.IsNullOrEmpty(skinId))
                SkinId = skinId;

            RaiseChanged();
        }

        public static void Reset()
        {
            Nickname = string.Empty;
            ServerName = LaunchArguments.DefaultServer;
            SkinId = "rookie_ryzhik";
            IsAuthenticated = false;
            RaiseChanged();
        }

        private static void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null)
                handler();
        }
    }
}
