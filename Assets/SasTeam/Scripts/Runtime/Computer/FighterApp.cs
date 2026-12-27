using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.UI;
using SasTeam.World;

namespace SasTeam.Computer
{
    /// <summary>Приложение «Мой боец»: профиль ученика, рекорды, история боёв и открытые тренировки.</summary>
    public static class FighterApp
    {
        /// <summary>Построить профиль ученика в окне.</summary>
        public static void Build(Transform content, GameSave save)
        {
            FighterProfile s = save.Student;
            if (s == null)
            {
                DossierKit.Line(content, "У вас пока нет ученика. Загляните в «Новички», когда появится новичок.", 32, UiKit.Grey, 0f, 0f, 1200f, TMPro.TextAlignmentOptions.Center);
                return;
            }

            LeagueData league = WorldSimulation.FindLeague(GameManager.Instance.Config, save.Progress.CurrentLeagueId);
            string leagueName = league != null ? league.Name : "—";

            DossierKit.Photo(content, s.PhotoPath, -480f, 170f, 340f);
            DossierKit.Line(content, s.FullName, 40, UiKit.White, -480f, -40f, 760f, TMPro.TextAlignmentOptions.Center).fontStyle = TMPro.FontStyles.Bold;
            DossierKit.Line(content, "Тренер: " + GameManager.Instance.Config.TrainerName, 26, UiKit.Gold, -480f, -100f, 760f, TMPro.TextAlignmentOptions.Center);
            DossierKit.Line(content, "Зал: " + GameManager.Instance.Config.GymName, 26, UiKit.White, -480f, -140f, 760f, TMPro.TextAlignmentOptions.Center);
            DossierKit.Line(content, "Лига: " + leagueName, 26, UiKit.White, -480f, -180f, 760f, TMPro.TextAlignmentOptions.Center);
            DossierKit.Line(content, "Рейтинг: " + WorldSimulation.PlayerRating(save) + " · Популярность: " + save.Progress.Popularity + "%", 26, UiKit.Grey, -480f, -220f, 760f, TMPro.TextAlignmentOptions.Center);

            DossierKit.Heading(content, "Рекорды", -480f, -290f, 700f);
            DossierKit.Line(content, "Профессиональный: " + s.ProRecord + " (нокаутов: " + s.Knockouts + ")", 26, UiKit.White, -480f, -335f, 700f);
            DossierKit.Line(content, "Любительский: " + s.AmateurRecord, 26, UiKit.White, -480f, -375f, 700f);
            DossierKit.Line(content, "Чемпионских поясов: " + save.Progress.TitleFightsWon + " · Выпускников: " + save.Progress.GraduatedCount, 26, UiKit.Gold, -480f, -415f, 700f);

            DossierKit.Heading(content, "Характеристики", 150f, 330f, 560f);
            string[] names = StatNames.Ru;
            for (int i = 0; i < 6; i++)
            {
                UiKit.StatBar(content, names[i], s.Stats.Get((StatType)i), new Vector2(0.5f, 0.5f), new Vector2(620f, 40f), new Vector2(470f, 280f - i * 44f));
            }

            DossierKit.Heading(content, "История боёв", 150f, 0f, 560f);
            RectTransform list = UiKit.ScrollList(content, "History", new Vector2(0.5f, 0.5f), new Vector2(640f, 300f), new Vector2(470f, -160f), 6f);
            if (s.History == null || s.History.Count == 0)
            {
                UiKit.ListRow(list, 50f, UiKit.PanelLight);
                UiKit.Label(list.GetChild(list.childCount - 1), "Text", "Боёв пока не было", 24f, UiKit.Grey, TMPro.TextAlignmentOptions.Left);
            }
            else
            {
                for (int i = s.History.Count - 1; i >= 0; i--)
                {
                    FightHistoryEntry h = s.History[i];
                    RectTransform row = UiKit.ListRow(list, 58f, UiKit.PanelLight);
                    string title = (h.IsTitle ? "ТИТУЛ · " : "") + h.Result + " · " + h.Method + " · раунд " + h.Round + " · против " + h.OpponentName;
                    UiKit.Label(row, "Text", title, 22f, h.Result == "Победа" ? UiKit.Gold : UiKit.White, TMPro.TextAlignmentOptions.Left).margin = new Vector4(16, 4, 16, 4);
                }
            }

            int wins = save.Progress.Wins;
            int next = NextUnlockAt(GameManager.Instance.Config, wins);
            string nextText = next < 0 ? "Все тренировки открыты" : "Следующая тренировка откроется через " + (next - wins) + " побед";
            DossierKit.Line(content, nextText, 26, UiKit.Gold, 150f, -330f, 560f, TMPro.TextAlignmentOptions.Center);
            DossierKit.Line(content, "Открыто тренировок: " + save.Progress.UnlockedTrainings.Count + " из " + (GameManager.Instance.Config.Trainings.Count), 24, UiKit.Grey, 150f, -370f, 560f, TMPro.TextAlignmentOptions.Center);
        }

        /// <summary>Число побед, при котором откроется следующая тренировка (или -1).</summary>
        private static int NextUnlockAt(SasTeam.Data.GameConfig config, int wins)
        {
            int best = -1;
            foreach (TrainingData t in config.Trainings)
            {
                if (t == null || t.UnlockWins <= wins) continue;
                if (best < 0 || t.UnlockWins < best) best = t.UnlockWins;
            }
            return best;
        }
    }
}
