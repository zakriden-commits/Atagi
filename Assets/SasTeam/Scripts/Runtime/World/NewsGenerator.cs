using System.Collections.Generic;
using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.Fight;

namespace SasTeam.World
{
    /// <summary>
    /// Новости вымышленного сайта «Мир бокса». Фото в статьях о боях — реальные снимки экрана
    /// из ключевых моментов боя (FightSession.Shots), а не заранее нарисованные картинки.
    /// </summary>
    public static class NewsGenerator
    {
        /// <summary>Максимум статей в ленте.</summary>
        public const int MaxArticles = 60;

        /// <summary>Просмотры для статьи о бою: аудитория лиги, популярность, нокаут и титул.</summary>
        public static int FightViews(GameConfig config, GameSave save, string leagueId, bool knockout, bool title)
        {
            int baseViewers = WorldSimulation.BaseViewers(config, leagueId);
            float popularity = 1f + save.Progress.Popularity / 100f;
            float mult = (knockout ? 1.5f : 1f) * (title ? 2f : 1f);
            return Mathf.RoundToInt(baseViewers * popularity * mult * Random.Range(0.8f, 1.3f));
        }

        /// <summary>Статьи после боя: итог, прямой эфир, пресс-конференция к следующему бою.</summary>
        public static List<NewsArticle> AfterFight(GameConfig config, GameSave save, FighterProfile student, FighterProfile opponent, FightResult result, int views, bool isTitle)
        {
            var list = new List<NewsArticle>();
            string leagueId = FightSession.LeagueId;
            bool knockout = result.Method == "НО" || result.Method == "ТКО";
            string who = student.ShortName;
            string opp = opponent.ShortName;
            string outcome = result.PlayerWon ? "побеждает" : "проигрывает";
            string method = result.Method == "РЕШ" ? "по решению судей" : (result.Method == "ТКО" ? "техническим нокаутом" : "нокаутом");

            string resultPhoto = result.PlayerWon ? FightSession.FindShot("Нокаут") ?? FightSession.FindShot("Удар") : FightSession.FindShot("Поражение") ?? FightSession.FindShot("Удар");
            if (string.IsNullOrEmpty(resultPhoto)) resultPhoto = FightSession.FindShot("Удар");
            string hugPhoto = FightSession.FindShot("Объятия");
            string punchPhoto = FightSession.FindShot("Удар");

            list.Add(new NewsArticle
            {
                Id = NameGenerator.UniqueId("news"),
                Title = who + " " + outcome + " " + opp + " " + method + (result.Method == "РЕШ" ? "" : ", раунд " + result.Round),
                Body = "Счёт судей: " + (string.IsNullOrEmpty(result.Scorecards) ? "—" : result.Scorecards)
                    + ". Ударов: " + result.PunchesLanded[0] + " из " + result.PunchesThrown[0]
                    + ". Нокдаунов у соперника: " + result.KnockdownsByFighter[1] + ".",
                PhotoPath = resultPhoto ?? "",
                LeagueId = leagueId,
                Views = views,
                Day = save.Progress.Day,
                IsPlayerFight = true,
                IsHot = isTitle || (result.PlayerWon && knockout),
                Category = "Новости"
            });

            list.Add(new NewsArticle
            {
                Id = NameGenerator.UniqueId("news"),
                Title = "Прямой эфир: " + FightSession.LeagueName + ". " + who + " против " + opp,
                Body = "Запись трансляции доступна на сайте. Пиковый онлайн — " + (views * 2 / 1000f).ToString("0.0") + " тыс. зрителей.",
                PhotoPath = punchPhoto ?? "",
                LeagueId = leagueId,
                Views = views * 2,
                Day = save.Progress.Day,
                IsPlayerFight = true,
                Category = "Прямой эфир"
            });

            if (result.PlayerWon && hugPhoto != null)
            {
                list.Add(new NewsArticle
                {
                    Id = NameGenerator.UniqueId("news"),
                    Title = "Тренер и ученик: первые эмоции после боя",
                    Body = "Тренер SasTeam выбежал на ринг и обнял ученика. Кадр из зала — в галерее сайта.",
                    PhotoPath = hugPhoto,
                    LeagueId = leagueId,
                    Views = views / 2,
                    Day = save.Progress.Day,
                    IsPlayerFight = true,
                    Category = "Новости"
                });
            }

            list.Add(new NewsArticle
            {
                Id = NameGenerator.UniqueId("news"),
                Title = "Пресс-конференция: " + who + " о бое с " + opp,
                Body = result.PlayerWon
                    ? "«Я сделал то, что мы готовили. Тренер верил в меня с первого дня»."
                    : "«Соперник был сильнее в этот вечер. Мы разберём ошибки и вернёмся»."
                    + (string.IsNullOrEmpty(opponent.Nickname) ? "" : " Соперник — " + opponent.FullName + "."),
                PhotoPath = result.PlayerWon ? (hugPhoto ?? resultPhoto ?? "") : (FightSession.FindShot("Поражение") ?? resultPhoto ?? ""),
                LeagueId = leagueId,
                Views = views / 3,
                Day = save.Progress.Day,
                IsPlayerFight = true,
                Category = "Пресс-конференция"
            });
            return list;
        }

        /// <summary>Добавить статьи в начало ленты (старые обрезаются).</summary>
        public static void Push(GameSave save, IEnumerable<NewsArticle> articles)
        {
            var list = new List<NewsArticle>(articles);
            list.AddRange(save.News);
            if (list.Count > MaxArticles) list.RemoveRange(MaxArticles, list.Count - MaxArticles);
            save.News = list;
        }

        /// <summary>Сюжетные новости дня о лигах (без фото — показывается заглушка).</summary>
        public static NewsArticle WorldArticle(GameConfig config, GameSave save, System.Random rng)
        {
            LeagueData league = WorldSimulation.CurrentLeague(config, save);
            string leagueId = league != null ? league.Id : "";
            string[] titles =
            {
                "Рейтинг лиги обновлён: новые имена в первой десятке",
                "Судьи получили новые правила подсчёта очков",
                "Организаторы анонсировали шоу на следующий сезон",
                "Тренеры обсуждают стиль контрпанчеров",
                "Прогноз букмекеров на вечер: фаворит не очевиден"
            };
            return new NewsArticle
            {
                Id = NameGenerator.UniqueId("news"),
                Title = titles[rng.Next(titles.Length)],
                Body = "Материал подготовлен редакцией «Мир бокса» по данным лиги.",
                LeagueId = leagueId,
                Views = Mathf.RoundToInt(WorldSimulation.BaseViewers(config, leagueId) * Random.Range(0.2f, 0.6f)),
                Day = save.Progress.Day,
                Category = "Новости"
            };
        }
    }
}
