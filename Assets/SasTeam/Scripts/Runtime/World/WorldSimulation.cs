using System.Collections.Generic;
using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;

namespace SasTeam.World
{
    /// <summary>
    /// Симуляция мира бокса: лиги, рейтинги бойцов, результаты боёв NPC и продвижение игрока.
    /// Данные лиг и стартовый состав берутся из ScriptableObject (LeagueData, FighterData).
    /// </summary>
    public static class WorldSimulation
    {
        /// <summary>Сколько бойцов в каждой лиге (включая ростер из ScriptableObject).</summary>
        public const int FightersPerLeague = 8;

        /// <summary>Рейтинговых очков за победу и штраф за поражение.</summary>
        public const int RankWin = 10;
        public const int RankLoss = 4;

        /// <summary>Очков для перехода в лигу выше.</summary>
        public const int PromotionPoints = 30;

        /// <summary>Лиги из конфигурации, отсортированные от лучшей (Tier 1) к худшей.</summary>
        public static List<LeagueData> SortedLeagues(GameConfig config)
        {
            var list = new List<LeagueData>();
            if (config == null) return list;
            foreach (LeagueData l in config.Leagues)
            {
                if (l != null) list.Add(l);
            }
            list.Sort((a, b) => a.Tier.CompareTo(b.Tier));
            return list;
        }

        /// <summary>Лига по идентификатору или null.</summary>
        public static LeagueData FindLeague(GameConfig config, string id)
        {
            foreach (LeagueData l in SortedLeagues(config))
            {
                if (l.Id == id) return l;
            }
            return null;
        }

        /// <summary>Текущая лига игрока.</summary>
        public static LeagueData CurrentLeague(GameConfig config, GameSave save)
        {
            LeagueData league = FindLeague(config, save.Progress.CurrentLeagueId);
            if (league == null)
            {
                List<LeagueData> leagues = SortedLeagues(config);
                if (leagues.Count > 0) league = leagues[leagues.Count - 1];
            }
            return league;
        }

        /// <summary>Базовый уровень характеристик бойцов лиги.</summary>
        public static int BaseValue(int tier)
        {
            switch (tier)
            {
                case 1: return 78;
                case 2: return 68;
                case 3: return 58;
                case 4: return 50;
                default: return 42;
            }
        }

        /// <summary>Создать лиги и стартовых бойцов, если мир ещё не создан.</summary>
        public static void EnsureInitialized(GameSave save, GameConfig config, System.Random rng)
        {
            if (save.Leagues.Count > 0) return;
            foreach (LeagueData league in SortedLeagues(config))
            {
                var state = new LeagueState { Id = league.Id };
                foreach (FighterData data in config.Roster)
                {
                    if (data == null || data.LeagueId != league.Id) continue;
                    state.Fighters.Add(new FighterState
                    {
                        Id = data.Id,
                        Name = data.FullName,
                        LeagueId = league.Id,
                        Wins = data.Wins,
                        Losses = data.Losses,
                        Rating = data.Rating,
                        IsChampion = data.IsChampion,
                        WeightKg = data.WeightKg,
                        HeightCm = data.HeightCm,
                        Style = StyleNames.Get(data.Style)
                    });
                }
                while (state.Fighters.Count < FightersPerLeague)
                {
                    FighterProfile npc = NameGenerator.GenerateOpponent(rng, league.Id, BaseValue(league.Tier), false);
                    state.Fighters.Add(new FighterState
                    {
                        Id = npc.Id,
                        Name = npc.ShortName,
                        LeagueId = league.Id,
                        Wins = npc.Wins,
                        Losses = npc.Losses,
                        Rating = 1000 + Mathf.RoundToInt((npc.Stats.Average - 50f) * 12f),
                        WeightKg = npc.WeightKg,
                        HeightCm = npc.HeightCm,
                        Style = StyleNames.Get(npc.Style)
                    });
                }
                state.Fighters.Sort((a, b) => b.Rating.CompareTo(a.Rating));
                if (state.Fighters.Count > 0) state.ChampionId = state.Fighters[0].Id;
                save.Leagues.Add(state);
            }
        }

        /// <summary>Таблица лиги (состояние мира).</summary>
        public static LeagueState FindLeagueState(GameSave save, string leagueId)
        {
            foreach (LeagueState l in save.Leagues)
            {
                if (l.Id == leagueId) return l;
            }
            return null;
        }

        /// <summary>Один игровой день в мире: NPC проводят бои внутри лиг, рейтинги меняются.</summary>
        public static void SimulateDay(GameSave save, GameConfig config, System.Random rng, List<NewsArticle> newsOut)
        {
            foreach (LeagueState league in save.Leagues)
            {
                if (league.Fighters.Count < 2) continue;
                int matches = 2;
                for (int m = 0; m < matches; m++)
                {
                    int a = rng.Next(league.Fighters.Count);
                    int b = rng.Next(league.Fighters.Count);
                    if (a == b) continue;
                    FighterState fa = league.Fighters[a];
                    FighterState fb = league.Fighters[b];
                    float expected = 1f / (1f + Mathf.Pow(10f, (fb.Rating - fa.Rating) / 400f));
                    bool aWins = rng.NextDouble() < expected;
                    int k = 24;
                    int delta = Mathf.RoundToInt(k * (aWins ? 1f - expected : -expected));
                    fa.Rating += delta;
                    fb.Rating -= delta;
                    if (aWins) { fa.Wins++; fb.Losses++; }
                    else { fb.Wins++; fa.Losses++; }
                    if (newsOut != null && Mathf.Abs(delta) >= 14 && rng.Next(100) < 35)
                    {
                        FighterState w = aWins ? fa : fb;
                        FighterState l = aWins ? fb : fa;
                        newsOut.Add(new NewsArticle
                        {
                            Id = NameGenerator.UniqueId("news"),
                            Title = "Сенсация в лиге: " + w.Name + " обыграл " + l.Name,
                            Body = "Победа по очкам. Рейтинг " + w.Name + " растёт, рейтинг " + l.Name + " падает.",
                            LeagueId = league.Id,
                            Views = Mathf.Max(200, Mathf.RoundToInt(BaseViewers(config, league.Id) * 0.3f)),
                            Day = save.Progress.Day,
                            Category = "Новости"
                        });
                    }
                }
                league.Fighters.Sort((x, y) => y.Rating.CompareTo(x.Rating));
                if (league.Fighters.Count > 0) league.ChampionId = league.Fighters[0].Id;
            }
        }

        /// <summary>Базовая аудитория лиги (для счётчиков просмотров).</summary>
        public static int BaseViewers(GameConfig config, string leagueId)
        {
            LeagueData league = FindLeague(config, leagueId);
            return league != null ? league.BaseViewers : 3000;
        }

        /// <summary>Очки рейтинга игрока: победы и поражения в текущей лиге.</summary>
        public static void ApplyPlayerRank(GameSave save, bool won)
        {
            save.Progress.RankPoints = won ? save.Progress.RankPoints + RankWin : Mathf.Max(0, save.Progress.RankPoints - RankLoss);
        }

        /// <summary>Можно ли перейти в лигу выше: набрано очков и есть следующая лига.</summary>
        public static bool TryPromote(GameConfig config, GameSave save, out LeagueData newLeague)
        {
            newLeague = null;
            if (save.Progress.RankPoints < PromotionPoints) return false;
            LeagueData current = CurrentLeague(config, save);
            if (current == null) return false;
            List<LeagueData> leagues = SortedLeagues(config);
            int index = leagues.IndexOf(current);
            if (index <= 0) return false;
            newLeague = leagues[index - 1];
            save.Progress.CurrentLeagueId = newLeague.Id;
            save.Progress.RankPoints = 0;
            return true;
        }

        /// <summary>Рейтинг игрока для таблицы (1000 + очки).</summary>
        public static int PlayerRating(GameSave save)
        {
            return 1000 + save.Progress.RankPoints + save.Progress.Wins * 5;
        }
    }
}
