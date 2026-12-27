namespace SasTeam.Core
{
    /// <summary>Маршрут между сценами: куда лететь после самолёта.</summary>
    public static class SceneFlow
    {
        /// <summary>Сцена, которая загрузится после перелёта.</summary>
        public static string Destination = "";

        /// <summary>Причина перелёта — влияет на текст в самолёте.</summary>
        public static string Reason = "";
    }
}
