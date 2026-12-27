using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;

namespace SasTeam.World
{
    /// <summary>
    /// Генерация контрактов на 1, 2 или 3 боя.
    /// В средних и слабых лигах часто (но не всегда) предлагается соперник из другой весовой категории,
    /// заметно сильнее ученика. Признаки видны в карточке: вес, рейтинг, весовая категория.
    /// </summary>
    public static class ContractGenerator
    {
        /// <summary>Вероятность «подставы» по уровню лиги (Tier 1 — лучшая).</summary>
        public static float TrapChance(int tier)
        {
            switch (tier)
            {
                case 1: return 0.05f;
                case 2: return 0.15f;
                case 3: return 0.35f;
                case 4: return 0.42f;
                default: return 0.48f;
            }
        }

        /// <summary>Весовая категория по массе тела.</summary>
        public static string WeightClass(float kg)
        {
            if (kg < 70f) return "Лёгкая";
            if (kg < 82f) return "Средняя";
            if (kg < 95f) return "Полутяжёлая";
            return "Тяжёлая";
        }

        /// <summary>Поддерживает 2 актуальных предложения, пока у игрока есть ученик и нет активного контракта.</summary>
        public static void EnsureOffers(GameConfig config, GameSave save, System.Random rng)
        {
            save.Contracts.RemoveAll(c => !c.Accepted && (c.Declined || c.ExpireDay < save.Progress.Day));
            if (save.Student == null || save.Progress.ActiveContractId != "") return;
            int attempts = 0;
            while (CountOffers(save) < 2 && attempts < 4)
            {
                attempts++;
                save.Contracts.Add(Generate(config, save, rng));
            }
        }

        /// <summary>Число предложений, которые ещё можно принять или отклонить.</summary>
        public static int CountOffers(GameSave save)
        {
            int n = 0;
            foreach (ContractData c in save.Contracts)
            {
                if (!c.Accepted && !c.Declined) n++;
            }
            return n;
        }

        /// <summary>Создать контракт в текущей лиге игрока.</summary>
        public static ContractData Generate(GameConfig config, GameSave save, System.Random rng)
        {
            LeagueData league = WorldSimulation.CurrentLeague(config, save);
            int tier = league != null ? league.Tier : 5;
            string leagueId = league != null ? league.Id : "club";
            FighterProfile student = save.Student;

            int roll = rng.Next(100);
            int fights = roll < 45 ? 1 : (roll < 80 ? 2 : 3);
            bool titleOffer = tier == 1 && save.Progress.TitleFightsWon == 0 && save.Progress.RankPoints >= WorldSimulation.PromotionPoints / 2;
            if (titleOffer) fights = 1;

            var contract = new ContractData
            {
                Id = NameGenerator.UniqueId("contract"),
                LeagueId = leagueId,
                LeagueName = league != null ? league.Name : "Лига",
                FightsCount = fights,
                IsTitleFight = titleOffer,
                ExpireDay = save.Progress.Day + 7
            };

            float trap = TrapChance(tier);
            bool anyTrap = false;
            for (int i = 0; i < fights; i++)
            {
                bool useTrap = rng.NextDouble() < trap && !titleOffer;
                if (useTrap && i > 0 && anyTrap) useTrap = false;
                int baseValue = WorldSimulation.BaseValue(tier) + rng.Next(-4, 5) + (titleOffer ? 8 : 0);
                if (useTrap) baseValue += 18;
                FighterProfile opp = NameGenerator.GenerateOpponent(rng, leagueId, baseValue, useTrap);
                contract.Opponents.Add(opp);
                if (useTrap) anyTrap = true;
            }
            contract.IsTrap = anyTrap;

            FighterProfile first = contract.Opponents[0];
            contract.OpponentId = first.Id;
            contract.OpponentName = first.FullName;
            contract.OpponentRecord = first.ProRecord;
            contract.OpponentWeightKg = first.WeightKg;
            contract.OpponentHeightCm = first.HeightCm;
            contract.OpponentStyle = StyleNames.Get(first.Style);
            contract.OpponentRating = 1000 + Mathf.RoundToInt((first.Stats.Average - 50f) * 12f);
            contract.IsDifferentWeight = student != null && WeightClass(first.WeightKg) != WeightClass(student.WeightKg);
            contract.IsDifferentWeight = contract.IsDifferentWeight || anyTrap;

            float popularity = save.Progress.Popularity / 100f;
            contract.PrizeMoney = Mathf.RoundToInt((league != null ? league.PrizeBase : 1000) * fights * (1f + popularity) * (titleOffer ? 4f : 1f));
            contract.Description = BuildDescription(contract, student);
            return contract;
        }

        /// <summary>Текст условий: факты о соперниках, без прямых подсказок.</summary>
        private static string BuildDescription(ContractData contract, FighterProfile student)
        {
            string text = "Боёв: " + contract.FightsCount + ". Призовые: " + contract.PrizeMoney + " $.";
            if (contract.IsTitleFight) text += " Титульный бой.";
            if (student != null)
            {
                text += "\nВаш вес: " + Mathf.RoundToInt(student.WeightKg) + " кг (" + WeightClass(student.WeightKg) + " категория). ";
                text += "Средний показатель вашего бойца: " + Mathf.RoundToInt(student.Stats.Average) + ".";
            }
            for (int i = 0; i < contract.Opponents.Count; i++)
            {
                FighterProfile o = contract.Opponents[i];
                text += "\nБой " + (i + 1) + ": " + o.FullName + ", " + Mathf.RoundToInt(o.WeightKg) + " кг, "
                    + WeightClass(o.WeightKg) + " категория, средний показатель " + Mathf.RoundToInt(o.Stats.Average) + ".";
            }
            return text;
        }
    }
}
