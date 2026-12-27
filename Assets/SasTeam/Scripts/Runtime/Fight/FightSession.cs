using System.Collections.Generic;
using SasTeam.Data;

namespace SasTeam.Fight
{
    /// <summary>Ключевой кадр боя — реальный снимок экрана, который попадает в новости.</summary>
    public class KeyShot
    {
        public string Kind;   // Удар, Нокдаун, Нокаут, Объятия, Поражение, Чемпион
        public string Path;   // файл PNG в persistentDataPath/photos
    }

    /// <summary>
    /// Текущий бой: передаётся между сценами (гимнастика → самолёт → арена → самолёт).
    /// Хранится статически, потому что живёт дольше одной сцены.
    /// </summary>
    public static class FightSession
    {
        public static bool Active;
        public static ContractData Contract;
        public static int FightIndex;             // номер боя внутри контракта (0..N-1)
        public static FighterProfile Opponent;
        public static bool IsTitle;
        public static string LeagueId = "";
        public static string LeagueName = "";
        public static int LeagueTier = 5;
        public static FightResult Result;
        public static readonly List<KeyShot> Shots = new List<KeyShot>();

        /// <summary>Очистить данные боя перед новым боем.</summary>
        public static void Reset()
        {
            Active = false;
            Result = null;
            Shots.Clear();
        }

        /// <summary>Добавить снимок ключевого момента.</summary>
        public static void AddShot(string kind, string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            Shots.Add(new KeyShot { Kind = kind, Path = path });
        }

        /// <summary>Путь к снимку нужного вида (или null).</summary>
        public static string FindShot(string kind)
        {
            foreach (KeyShot s in Shots)
            {
                if (s.Kind == kind) return s.Path;
            }
            return null;
        }
    }
}
