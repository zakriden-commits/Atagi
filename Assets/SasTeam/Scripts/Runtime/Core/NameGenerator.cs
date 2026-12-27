using UnityEngine;
using SasTeam.Data;

namespace SasTeam.Core
{
    /// <summary>Генератор имён, внешности и характеристик новичков и соперников.</summary>
    public static class NameGenerator
    {
        private static readonly string[] FirstNames =
        {
            "Александр", "Дмитрий", "Сергей", "Андрей", "Михаил", "Иван", "Николай", "Павел",
            "Владимир", "Евгений", "Олег", "Виктор", "Роман", "Кирилл", "Максим", "Артём",
            "Денис", "Игорь", "Тимур", "Рустам", "Марат", "Борис", "Станислав", "Юрий",
            "Геннадий", "Пётр", "Константин", "Василий", "Анатолий", "Григорий", "Леонид", "Эдуард"
        };

        private static readonly string[] LastNames =
        {
            "Смирнов", "Иванов", "Кузнецов", "Попов", "Соколов", "Лебедев", "Козлов", "Новиков",
            "Морозов", "Петров", "Волков", "Соловьёв", "Васильев", "Зайцев", "Павлов", "Семёнов",
            "Голубев", "Виноградов", "Богданов", "Воробьёв", "Фёдоров", "Михайлов", "Беляев",
            "Тарасов", "Белов", "Комаров", "Орлов", "Киселёв", "Макаров", "Андреев", "Гусев",
            "Титов", "Жуков", "Харитонов", "Фролов", "Медведев", "Герасимов", "Щербаков"
        };

        private static readonly string[] Nicknames =
        {
            "Молния", "Тайфун", "Кувалда", "Стальной", "Тихий", "Гром", "Соколиный Глаз", "Медведь",
            "Пантера", "Крейсер", "Шторм", "Филин", "Булат", "Север", "Вихрь", "Гранит",
            "Кобра", "Орёл", "Барс", "Титан", "Факел", "Стрела", "Ураган", "Сабля"
        };

        private static readonly string[] BodyDescriptions = { "Щуплое", "Атлетичное", "Коренастое", "Тяжёлое" };
        private static int idCounter;

        /// <summary>Случайное имя.</summary>
        public static string FirstName(System.Random rng) => FirstNames[rng.Next(FirstNames.Length)];

        /// <summary>Случайная фамилия.</summary>
        public static string LastName(System.Random rng) => LastNames[rng.Next(LastNames.Length)];

        /// <summary>Случайное прозвище.</summary>
        public static string Nickname(System.Random rng) => Nicknames[rng.Next(Nicknames.Length)];

        /// <summary>Описание телосложения.</summary>
        public static string BodyDescription(BodyType body) => BodyDescriptions[(int)body];

        /// <summary>Уникальный идентификатор с префиксом.</summary>
        public static string UniqueId(string prefix)
        {
            idCounter++;
            return prefix + "_" + System.DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + idCounter.ToString("D4");
        }

        /// <summary>Внешность бойца. Для стариков волосы седые.</summary>
        public static FighterAppearance RandomAppearance(System.Random rng, bool old = false)
        {
            return new FighterAppearance
            {
                Skin = Color.HSVToRGB(Random.Range(0.05f, 0.11f), Random.Range(0.25f, 0.55f), Random.Range(0.55f, 0.9f)),
                Hair = old ? new Color(0.85f, 0.85f, 0.85f) : Color.HSVToRGB(Random.Range(0.05f, 0.11f), Random.Range(0.3f, 0.8f), Random.Range(0.08f, 0.45f)),
                Shorts = Color.HSVToRGB(Random.value, Random.Range(0.5f, 0.95f), Random.Range(0.4f, 0.9f)),
                Gloves = Color.HSVToRGB(0f, Random.Range(0.6f, 0.9f), Random.Range(0.5f, 0.85f)),
                Body = (BodyType)rng.Next(4),
                HeightScale = Random.Range(0.92f, 1.08f),
                HairStyle = rng.Next(4),
                HasBeard = !old && rng.Next(0, 3) == 0,
                IsOld = old
            };
        }

        /// <summary>Внешность тренера — седой пожилой мужчина.</summary>
        public static FighterAppearance TrainerAppearance()
        {
            return new FighterAppearance
            {
                Skin = new Color(0.86f, 0.68f, 0.55f),
                Hair = new Color(0.9f, 0.9f, 0.9f),
                Shorts = new Color(0.1f, 0.1f, 0.12f),
                Gloves = new Color(0.6f, 0.05f, 0.05f),
                Body = BodyType.Athletic,
                HeightScale = 0.97f,
                HairStyle = 0,
                HasBeard = true,
                IsOld = true
            };
        }

        /// <summary>Случайный стиль боя с весами.</summary>
        public static FightStyle RandomStyle(System.Random rng)
        {
            int roll = rng.Next(100);
            if (roll < 30) return FightStyle.Brawler;
            if (roll < 55) return FightStyle.OutBoxer;
            if (roll < 78) return FightStyle.Swarmer;
            return FightStyle.CounterPuncher;
        }

        /// <summary>Характеристики по стилю. baseValue — средний уровень лиги.</summary>
        public static FighterStats MakeStats(System.Random rng, FightStyle style, int baseValue, int spread)
        {
            int Roll() => Mathf.Clamp(baseValue + rng.Next(-spread, spread + 1), 10, 99);
            var s = new FighterStats
            {
                Power = Roll(),
                Speed = Roll(),
                Stamina = Roll(),
                Defense = Roll(),
                Technique = Roll(),
                PunchCount = Roll()
            };
            switch (style)
            {
                case FightStyle.Brawler: s.Power = Mathf.Min(99, s.Power + 10); break;
                case FightStyle.OutBoxer: s.Speed = Mathf.Min(99, s.Speed + 8); s.Technique = Mathf.Min(99, s.Technique + 6); break;
                case FightStyle.CounterPuncher: s.Defense = Mathf.Min(99, s.Defense + 10); break;
                case FightStyle.Swarmer: s.PunchCount = Mathf.Min(99, s.PunchCount + 10); s.Stamina = Mathf.Min(99, s.Stamina + 4); break;
            }
            return s;
        }

        /// <summary>Рост и вес по телосложению.</summary>
        public static void BodySize(BodyType body, out float height, out float weight)
        {
            switch (body)
            {
                case BodyType.Lean: height = Random.Range(178f, 192f); weight = Random.Range(62f, 72f); break;
                case BodyType.Stocky: height = Random.Range(168f, 180f); weight = Random.Range(78f, 92f); break;
                case BodyType.Heavy: height = Random.Range(175f, 190f); weight = Random.Range(95f, 118f); break;
                default: height = Random.Range(172f, 188f); weight = Random.Range(70f, 86f); break;
            }
        }

        /// <summary>Профиль новичка: слабые стартовые характеристики, любительский рекорд 1–2 боя.</summary>
        public static FighterProfile GenerateNewcomer(System.Random rng)
        {
            FightStyle style = RandomStyle(rng);
            BodyType body = (BodyType)rng.Next(4);
            BodySize(body, out float height, out float weight);

            var profile = new FighterProfile
            {
                Id = UniqueId("rookie"),
                FirstName = FirstName(rng),
                LastName = LastName(rng),
                Nickname = rng.Next(100) < 45 ? Nickname(rng) : "",
                Age = rng.Next(18, 30),
                HeightCm = Mathf.Round(height),
                WeightKg = Mathf.Round(weight),
                Body = body,
                Style = style,
                Stats = MakeStats(rng, style, 34, 8),
                Appearance = RandomAppearance(rng),
                TrainerName = "Тренер",
                GymName = "SasTeam",
                LeagueId = "club"
            };
            int fights = rng.Next(1, 3);
            profile.AmateurWins = rng.Next(0, fights + 1);
            profile.AmateurLosses = fights - profile.AmateurWins;
            profile.AmateurDraws = 0;
            return profile;
        }

        /// <summary>Профиль соперника. baseValue — уровень лиги; differentWeight — подстава из другой весовой категории.</summary>
        public static FighterProfile GenerateOpponent(System.Random rng, string leagueId, int baseValue, bool differentWeight)
        {
            FightStyle style = RandomStyle(rng);
            BodyType body = (BodyType)rng.Next(4);
            BodySize(body, out float height, out float weight);
            if (differentWeight)
            {
                weight += Random.Range(14f, 24f);
                height += Random.Range(4f, 9f);
                body = BodyType.Heavy;
            }
            return new FighterProfile
            {
                Id = UniqueId("opponent"),
                FirstName = FirstName(rng),
                LastName = LastName(rng),
                Nickname = rng.Next(100) < 40 ? Nickname(rng) : "",
                Age = rng.Next(20, 36),
                HeightCm = Mathf.Round(height),
                WeightKg = Mathf.Round(weight),
                Body = body,
                Style = style,
                Stats = MakeStats(rng, style, baseValue, 7),
                Appearance = RandomAppearance(rng),
                Wins = rng.Next(3, 25),
                Losses = rng.Next(0, 8),
                Draws = rng.Next(0, 2),
                Knockouts = rng.Next(0, 12),
                TrainerName = "Тренер соперника",
                GymName = "Клуб соперника",
                LeagueId = leagueId
            };
        }
    }
}
