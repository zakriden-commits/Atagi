using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SasTeam.Data
{
    /// <summary>Боец как ScriptableObject — используется для ростера лиг и анкет.</summary>
    [CreateAssetMenu(fileName = "Fighter", menuName = "SasTeam/Боец")]
    public class FighterData : ScriptableObject
    {
        public string Id = "";
        public string FirstName = "";
        public string LastName = "";
        public string Nickname = "";
        public int Age = 22;
        public float HeightCm = 180f;
        public float WeightKg = 76f;
        public BodyType Body = BodyType.Athletic;
        public FightStyle Style = FightStyle.Brawler;

        public FighterStats Stats = new FighterStats();
        public FighterAppearance Appearance = new FighterAppearance();

        public int Wins = 0;
        public int Losses = 0;
        public int Draws = 0;
        public int Knockouts = 0;
        public int Rating = 1000;
        public string LeagueId = "";
        public bool IsChampion = false;

        public Sprite Photo;
        public string Description = "";
        public List<FightHistoryEntry> History = new List<FightHistoryEntry>();

        /// <summary>Полное имя.</summary>
        public string FullName => string.IsNullOrEmpty(Nickname)
            ? $"{FirstName} {LastName}"
            : $"{FirstName} «{Nickname}» {LastName}";

        /// <summary>Перенос данных SO в runtime-профиль.</summary>
        public FighterProfile ToProfile()
        {
            return new FighterProfile
            {
                Id = Id,
                FirstName = FirstName,
                LastName = LastName,
                Nickname = Nickname,
                Age = Age,
                HeightCm = HeightCm,
                WeightKg = WeightKg,
                Body = Body,
                Style = Style,
                Stats = Stats != null ? Stats.Clone() : new FighterStats(),
                Appearance = SystemUtility.CloneAppearance(Appearance),
                Wins = Wins,
                Losses = Losses,
                Draws = Draws,
                Knockouts = Knockouts,
                AmateurWins = Mathf.Max(0, Wins - 2),
                AmateurLosses = Mathf.Max(0, Losses),
                AmateurDraws = 0,
                TrainerName = "Тренер",
                GymName = "SasTeam",
                LeagueId = LeagueId,
                RankPoints = Rating - 1000,
                IsChampion = IsChampion,
                History = new List<FightHistoryEntry>(History)
            };
        }
    }

    /// <summary>Лига — ScriptableObject с описанием уровня и базовым зрительским интересом.</summary>
    [CreateAssetMenu(fileName = "League", menuName = "SasTeam/Лига")]
    public class LeagueData : ScriptableObject
    {
        public string Id = "";
        public string Name = "";
        public int Tier = 5; // 1 — лучшая
        public string Description = "";
        public int BaseViewers = 5000;
        public Color Color = Color.white;
        public int PrizeBase = 1000;
        public bool IsTop = false;

        /// <summary>Множитель престижа лиги.</summary>
        public float Prestige => Mathf.Clamp01(1f - (Tier - 1) * 0.18f);
    }

    /// <summary>Тренировка — ScriptableObject с длительностью и весами характеристик.</summary>
    [CreateAssetMenu(fileName = "Training", menuName = "SasTeam/Тренировка")]
    public class TrainingData : ScriptableObject
    {
        public string Id = "Pads";
        public TrainingType Type = TrainingType.Pads;
        public float Duration = 60f;
        public int[] StatWeights = new int[6]; // вклад в каждую характеристику
        public int UnlockWins = 0;             // сколько побед нужно для открытия
        public string IconName = "icon_pads";
        public Color Accent = Color.white;

        /// <summary>Характеристика с максимальным весом.</summary>
        public StatType MainStat
        {
            get
            {
                int best = 0;
                for (int i = 1; i < StatWeights.Length; i++)
                    if (StatWeights[i] > StatWeights[best]) best = i;
                return (StatType)best;
            }
        }
    }

    /// <summary>Системные утилиты для моделей данных.</summary>
    public static class SystemUtility
    {
        /// <summary>Копия внешности (ссылки на класс не заводим — значение копируется).</summary>
        public static FighterAppearance CloneAppearance(FighterAppearance src)
        {
            if (src == null) return new FighterAppearance();
            return new FighterAppearance
            {
                Skin = src.Skin,
                Hair = src.Hair,
                Shorts = src.Shorts,
                Gloves = src.Gloves,
                Body = src.Body,
                HeightScale = src.HeightScale,
                HairStyle = src.HairStyle,
                HasBeard = src.HasBeard,
                IsOld = src.IsOld
            };
        }
    }

    /// <summary>Глобальная конфигурация проекта. Создаётся редактором, лежит в Resources.</summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "SasTeam/Конфигурация")]
    public class GameConfig : ScriptableObject
    {
        [Header("Сцены")]
        public string MenuScene = "SasTeam_Menu";
        public string GymScene = "SasTeam_Gym";
        public string ArenaScene = "SasTeam_Arena";
        public string AirplaneScene = "SasTeam_Airplane";

        [Header("Шрифт и логотип")]
        public TMP_FontAsset Font;
        public Sprite Logo;

        [Header("Префабы")]
        public GameObject TrainerPrefab;
        public GameObject StudentPrefab;
        public GameObject OpponentPrefab;
        public GameObject SpectatorPrefab;
        public GameObject RefereePrefab;
        public GameObject CrowdPersonPrefab;
        public GameObject AirplaneSeatPrefab;

        [Header("Данные")]
        public List<TrainingData> Trainings = new List<TrainingData>();
        public List<LeagueData> Leagues = new List<LeagueData>();
        public List<FighterData> Roster = new List<FighterData>();

        [Header("Сохранения и фото")]
        public string SaveFileName = "sasteam_save.json";
        public string PhotoFolder = "photos";
        public string HallPhotoFolder = "hall";

        [Header("Тренер")]
        public string TrainerName = "Тренер Саша";
        public string GymName = "SasTeam";
    }
}
