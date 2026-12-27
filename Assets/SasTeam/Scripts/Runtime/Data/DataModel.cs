using System;
using System.Collections.Generic;
using UnityEngine;

namespace SasTeam.Data
{
    // ========================= ХАРАКТЕРИСТИКИ =========================

    /// <summary>Типы характеристик бойца.</summary>
    public enum StatType
    {
        Power = 0,       // Сила удара
        Speed = 1,       // Скорость
        Stamina = 2,     // Выносливость
        Defense = 3,     // Защита
        Technique = 4,   // Техника
        PunchCount = 5   // Число ударов
    }

    /// <summary>Названия характеристик на русском для интерфейса.</summary>
    public static class StatNames
    {
        public static readonly string[] Ru =
        {
            "Сила удара", "Скорость", "Выносливость", "Защита", "Техника", "Число ударов"
        };

        public static string Get(StatType type) => Ru[(int)type];

        public static string Short(StatType type)
        {
            switch (type)
            {
                case StatType.Power: return "СИЛ";
                case StatType.Speed: return "СКР";
                case StatType.Stamina: return "ВЫН";
                case StatType.Defense: return "ЗЩТ";
                case StatType.Technique: return "ТЕХ";
                default: return "УДР";
            }
        }
    }

    /// <summary>Характеристики бойца (1..100). Хранятся полями, чтобы работал JsonUtility.</summary>
    [Serializable]
    public class FighterStats
    {
        public int Power = 50;
        public int Speed = 50;
        public int Stamina = 50;
        public int Defense = 50;
        public int Technique = 50;
        public int PunchCount = 50;

        public int Get(StatType type)
        {
            switch (type)
            {
                case StatType.Power: return Power;
                case StatType.Speed: return Speed;
                case StatType.Stamina: return Stamina;
                case StatType.Defense: return Defense;
                case StatType.Technique: return Technique;
                default: return PunchCount;
            }
        }

        public void Set(StatType type, int value)
        {
            int v = Mathf.Clamp(value, 1, 100);
            switch (type)
            {
                case StatType.Power: Power = v; break;
                case StatType.Speed: Speed = v; break;
                case StatType.Stamina: Stamina = v; break;
                case StatType.Defense: Defense = v; break;
                case StatType.Technique: Technique = v; break;
                default: PunchCount = v; break;
            }
        }

        /// <summary>Добавить характеристику с ограничением сверху.</summary>
        public void Add(StatType type, int delta) => Set(type, Get(type) + delta);

        /// <summary>Суммарный рейтинг — используется для анализа соперника.</summary>
        public int Total => Power + Speed + Stamina + Defense + Technique + PunchCount;

        /// <summary>Средний рейтинг.</summary>
        public float Average => Total / 6f;

        /// <summary>Копия характеристик.</summary>
        public FighterStats Clone()
        {
            return new FighterStats
            {
                Power = Power,
                Speed = Speed,
                Stamina = Stamina,
                Defense = Defense,
                Technique = Technique,
                PunchCount = PunchCount
            };
        }
    }

    // ========================= СТИЛЬ БОЯ =========================

    /// <summary>Боевой стиль — влияет на ИИ и на то, какие советы работают.</summary>
    public enum FightStyle
    {
        Brawler = 0,      // Гроза ринга: давит силой
        OutBoxer = 1,     // Боксёр с дистанции:  jab и движение
        CounterPuncher = 2,// Контрпанчер: ждёт ошибку
        Swarmer = 3       // Рой: много ударов подряд
    }

    public static class StyleNames
    {
        public static string Get(FightStyle style)
        {
            switch (style)
            {
                case FightStyle.Brawler: return "Гроза ринга";
                case FightStyle.OutBoxer: return "Боксёр с дистанции";
                case FightStyle.CounterPuncher: return "Контрпанчер";
                default: return "Рой";
            }
        }
    }

    // ========================= ВНЕШНОСТЬ =========================

    /// <summary>Телосложение — видно в анкете и влияет на подбор соперников.</summary>
    public enum BodyType
    {
        Lean = 0,      // Щуплый
        Athletic = 1,  // Атлетичный
        Stocky = 2,    // Коренастый
        Heavy = 3      // Тяжёлый
    }

    public static class BodyTypeNames
    {
        public static string Get(BodyType t)
        {
            switch (t)
            {
                case BodyType.Lean: return "Щуплое";
                case BodyType.Athletic: return "Атлетичное";
                case BodyType.Stocky: return "Коренастое";
                default: return "Тяжёлое";
            }
        }
    }

    /// <summary>Внешность для процедурной заглушки. При подключении Mixamo-моделей
    /// эти данные используются как настройка материалов.</summary>
    [Serializable]
    public class FighterAppearance
    {
        public Color Skin = new Color(0.85f, 0.65f, 0.5f);
        public Color Hair = new Color(0.15f, 0.1f, 0.08f);
        public Color Shorts = new Color(0.8f, 0.1f, 0.1f);
        public Color Gloves = new Color(0.7f, 0.05f, 0.05f);
        public BodyType Body = BodyType.Athletic;
        public float HeightScale = 1f;
        public int HairStyle = 0;
        public bool HasBeard = false;
        public bool IsOld = false; // для тренера
    }

    // ========================= БОЕЦ =========================

    /// <summary>Запись в истории боёв.</summary>
    [Serializable]
    public class FightHistoryEntry
    {
        public string OpponentName = "";
        public string OpponentId = "";
        public string Result = "";       // Победа / Поражение / Ничья
        public string Method = "";       // НО, ТКО, РЕШ, нокаут...
        public int Round = 0;
        public string LeagueId = "";
        public int Day = 0;
        public bool IsTitle = false;
        public int Views = 0;
    }

    /// <summary>Боец (ученик или соперник) — runtime-модель, сериализуется в JSON.</summary>
    [Serializable]
    public class FighterProfile
    {
        public string Id = "";
        public string FirstName = "";
        public string LastName = "";
        public string Nickname = "";
        public int Age = 20;
        public float HeightCm = 178f;
        public float WeightKg = 75f;
        public BodyType Body = BodyType.Athletic;
        public FightStyle Style = FightStyle.Brawler;

        public FighterStats Stats = new FighterStats();
        public FighterAppearance Appearance = new FighterAppearance();

        public int Wins = 0;
        public int Losses = 0;
        public int Draws = 0;
        public int Knockouts = 0;
        public int AmateurWins = 0;
        public int AmateurLosses = 0;
        public int AmateurDraws = 0;

        public string PhotoPath = "";
        public string TrainerName = "Тренер";
        public string GymName = "SasTeam";

        public string LeagueId = "";
        public int RankPoints = 0;
        public bool IsChampion = false;
        public bool IsGraduated = false;

        public List<FightHistoryEntry> History = new List<FightHistoryEntry>();

        /// <summary>Полное имя для интерфейса.</summary>
        public string FullName => string.IsNullOrEmpty(Nickname)
            ? $"{FirstName} {LastName}"
            : $"{FirstName} «{Nickname}» {LastName}";

        /// <summary>Короткое имя для новостей.</summary>
        public string ShortName => $"{FirstName} {LastName}";

        /// <summary>Любительский рекорд строкой.</summary>
        public string AmateurRecord => $"{AmateurWins}–{AmateurLosses}:{AmateurDraws}";

        /// <summary>Профессиональный рекорд строкой.</summary>
        public string ProRecord => $"{Wins}–{Losses}:{Draws}";

        /// <summary>Любительские бои для анкеты (1–2).</summary>
        public List<FightHistoryEntry> AmateurFights
        {
            get
            {
                var list = new List<FightHistoryEntry>();
                int count = Mathf.Clamp(AmateurWins + AmateurLosses + AmateurDraws, 0, 2);
                for (int i = 0; i < count; i++)
                {
                    list.Add(new FightHistoryEntry
                    {
                        OpponentName = "Любительский соперник",
                        Result = i < AmateurWins ? "Победа" : (i == AmateurWins && AmateurDraws > 0 ? "Ничья" : "Поражение"),
                        Method = "РЕШ"
                    });
                }
                return list;
            }
        }
    }

    // ========================= КОНТРАКТ =========================

    /// <summary>Эффект правильного совета угла.</summary>
    public enum AdviceEffect
    {
        None = 0,
        PressAttack = 1,   // Давить
        Counter = 2,       // Контратаковать
        BodyPunch = 3,     // Бить по корпусу
        KeepDistance = 4,  // Держать дистанцию
        Rest = 5,          // Отдохнуть
        Dodge = 6,         // Уклоняться
        Combo = 7          // Серия ударов
    }

    public static class AdviceEffectNames
    {
        public static string Get(AdviceEffect e)
        {
            switch (e)
            {
                case AdviceEffect.PressAttack: return "Давление";
                case AdviceEffect.Counter: return "Контратака";
                case AdviceEffect.BodyPunch: return "Работа по корпусу";
                case AdviceEffect.KeepDistance: return "Дистанция";
                case AdviceEffect.Rest: return "Передышка";
                case AdviceEffect.Dodge: return "Уклонение";
                case AdviceEffect.Combo: return "Серия ударов";
                default: return "—";
            }
        }
    }

    /// <summary>Контракт на бои — приходит через «Уведомления» на компьютере.</summary>
    [Serializable]
    public class ContractData
    {
        public string Id = "";
        public string OpponentId = "";
        public string OpponentName = "";
        public string OpponentRecord = "";
        public float OpponentWeightKg = 0f;
        public float OpponentHeightCm = 0f;
        public string OpponentStyle = "";
        public int OpponentRating = 0;
        public string OpponentPhotoPath = "";

        public string LeagueId = "";
        public string LeagueName = "";
        public int FightsCount = 1;          // 1, 2 или 3 боя
        public List<FighterProfile> Opponents = new List<FighterProfile>(); // соперники по порядку боёв
        public int PrizeMoney = 1000;
        public bool IsTitleFight = false;
        public bool IsTrap = false;           // подстава: соперник сильно выше по классу
        public bool IsDifferentWeight = false;// соперник из другой весовой категории
        public string Description = "";
        public bool Accepted = false;
        public bool Declined = false;
        public int ExpireDay = 0;

        /// <summary>Насколько соперник опасен (0..1) — для отображения в анкете.</summary>
        public float Danger => Mathf.Clamp01(OpponentRating / 600f);
    }

    // ========================= НОВОСТИ =========================

    /// <summary>Новость вымышленного сайта «Мир бокса».</summary>
    [Serializable]
    public class NewsArticle
    {
        public string Id = "";
        public string Title = "";
        public string Body = "";
        public string PhotoPath = "";
        public string LeagueId = "";
        public int Views = 0;
        public int Day = 0;
        public bool IsPlayerFight = false;
        public bool IsHot = false;
        public string Category = "Новости"; // Новости / Прямой эфир / Пресс-конференция
    }

    // ========================= ТРЕНИРОВКИ =========================

    /// <summary>Тип тренировки.</summary>
    public enum TrainingType
    {
        Pads = 0,      // Лапы
        Sparring = 1,  // Спарринг
        HeavyBag = 2,  // Груша
        JumpRope = 3,  // Скакалка
        Defense = 4,   // Защита
        Running = 5,   // Бег
        Strength = 6   // Силовая
    }

    public static class TrainingNames
    {
        public static string Get(TrainingType t)
        {
            switch (t)
            {
                case TrainingType.Pads: return "Лапы";
                case TrainingType.Sparring: return "Спарринг";
                case TrainingType.HeavyBag: return "Боксёрская груша";
                case TrainingType.JumpRope: return "Скакалка";
                case TrainingType.Defense: return "Защита";
                case TrainingType.Running: return "Бег";
                default: return "Силовая";
            }
        }

        public static string Description(TrainingType t)
        {
            switch (t)
            {
                case TrainingType.Pads: return "Отработка ударов по лапам тренера. ЛКМ — левая лапа, ПКМ — правая, ЛКМ+ПКМ — апперкот.";
                case TrainingType.Sparring: return "Спарринг 1 минута. ЛКМ — левый удар, ПКМ — правый, Q/E — уклоны.";
                case TrainingType.HeavyBag: return "Ударная работа по груше 1 минуту. Ученик работает сам, вы наблюдаете.";
                case TrainingType.JumpRope: return "Скакалка: ритм и координация. Жмите вовремя.";
                case TrainingType.Defense: return "Защита: блоки и уклоны от атак партнёра.";
                case TrainingType.Running: return "Бег: развивает выносливость и скорость.";
                default: return "Силовая: работа с весом развивает силу удара.";
            }
        }
    }

    /// <summary>Итог тренировки.</summary>
    [Serializable]
    public class TrainingResult
    {
        public TrainingType Type;
        public StatType Stat;          // основная характеристика (для отображения)
        public int Amount;             // итоговый прирост основной характеристики
        public float Duration;
        public float Quality;          // качество выполнения 0..1
        public int[] Gains = new int[6]; // прирост по каждой характеристике (порядок StatType)
    }

    // ========================= НАСТРОЙКИ =========================

    /// <summary>Настройки игры — хранятся в JSON.</summary>
    [Serializable]
    public class GameSettings
    {
        public float MusicVolume = 0.7f;
        public float SfxVolume = 0.8f;
        public float DialogueVolume = 1f;
        public float MouseSensitivity = 1f;
        public bool ShowHints = true;
        public bool Subtitles = true;
        public bool CameraShake = true;
        public bool InvertY = false;
        public int QualityIndex = 2; // 0 низкое, 1 среднее, 2 высокое, 3 ультра
        public int ResolutionIndex = 0;
        public bool Fullscreen = true;
    }

    // ========================= ПРОГРЕСС =========================

    /// <summary>Состояние бойца в лиге (для сохранения рейтингов).</summary>
    [Serializable]
    public class FighterState
    {
        public string Id = "";
        public string Name = "";
        public string LeagueId = "";
        public int Wins = 0;
        public int Losses = 0;
        public int Rating = 1000;
        public bool IsPlayer = false;
        public bool IsChampion = false;
        public float WeightKg = 0f;
        public float HeightCm = 0f;
        public string Style = "";
        public string PhotoPath = "";
    }

    [Serializable]
    public class LeagueState
    {
        public string Id = "";
        public List<FighterState> Fighters = new List<FighterState>();
        public string ChampionId = "";
    }

    /// <summary>Прогресс игрока.</summary>
    [Serializable]
    public class PlayerProgress
    {
        public int Wins = 0;
        public int Losses = 0;
        public int Draws = 0;
        public int KnockoutWins = 0;
        public int TechnicalWins = 0;
        public int DecisionWins = 0;
        public int Popularity = 10;          // 0..100
        public int Money = 500;
        public int Day = 1;
        public int RankPoints = 0;
        public string CurrentLeagueId = "regional";
        public bool TitleFightWon = false;
        public int TitleFightsWon = 0;
        public int GraduatedCount = 0;
        public List<string> UnlockedTrainings = new List<string> { "Pads", "Sparring", "HeavyBag" };
        public List<string> SeenTutorials = new List<string>();
        public List<string> DeclinedContractIds = new List<string>();
        public string ActiveContractId = "";
        public int ContractIndex = 0; // сколько боёв контракта уже проведено
        public bool FightCallPending = false; // ждёт сцена вызова на следующий бой в зале
        public bool NewcomerArrivalPending = false; // новичок ещё не зашёл в зал (после чемпионского цикла)
    }

    // ========================= СОХРАНЕНИЕ =========================

    /// <summary>Корневой объект сохранения.</summary>
    [Serializable]
    public class GameSave
    {
        public string Version = "1.0";
        public GameSettings Settings = new GameSettings();
        public PlayerProgress Progress = new PlayerProgress();
        public FighterProfile Student = null;
        public FighterProfile WaitingNewcomer = null;
        public List<FighterProfile> Graduated = new List<FighterProfile>();
        public List<NewsArticle> News = new List<NewsArticle>();
        public List<ContractData> Contracts = new List<ContractData>();
        public List<LeagueState> Leagues = new List<LeagueState>();
        public List<string> HallOfFame = new List<string>(); // имена чемпионов
        public int TotalFights = 0;
        public int TotalTrainings = 0;
        public bool IntroShown = false;
        public bool ChampionCycleActive = false;
    }
}
