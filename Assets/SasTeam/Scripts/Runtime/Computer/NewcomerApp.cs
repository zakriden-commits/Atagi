using UnityEngine;
using SasTeam.Data;
using SasTeam.UI;

namespace SasTeam.Computer
{
    /// <summary>Приложение «Новички»: анкета пришедшего. Пока есть ученик, набор закрыт.</summary>
    public static class NewcomerApp
    {
        /// <summary>Построить анкету в окне.</summary>
        public static void Build(Transform content, GameSave save, FighterProfile newcomer, System.Action<FighterProfile> onTake)
        {
            if (newcomer == null)
            {
                DossierKit.Line(content, "Сейчас в зале никого нет. Новички приходят по одному.", 32, UiKit.Grey, 0f, 0f, 1200f, TMPro.TextAlignmentOptions.Center);
                return;
            }

            DossierKit.Photo(content, newcomer.PhotoPath, -480f, 150f, 360f);
            DossierKit.Line(content, newcomer.FullName, 40, UiKit.White, -480f, -70f, 760f, TMPro.TextAlignmentOptions.Center).fontStyle = TMPro.FontStyles.Bold;
            DossierKit.Line(content, "Возраст " + newcomer.Age + " · " + StyleNames.Get(newcomer.Style), 26, UiKit.Grey, -480f, -125f, 760f, TMPro.TextAlignmentOptions.Center);

            DossierKit.Heading(content, "Любительские бои", -480f, -190f, 700f);
            var fights = newcomer.AmateurFights;
            float y = -235f;
            if (fights.Count == 0)
            {
                DossierKit.Line(content, "Любительских боёв нет", 24, UiKit.Grey, -480f, y, 700f);
            }
            foreach (FightHistoryEntry f in fights)
            {
                DossierKit.Line(content, "• " + f.Result + " (" + f.Method + ") против любительского соперника", 24, UiKit.White, -480f, y, 700f);
                y -= 40f;
            }
            DossierKit.Line(content, "Любительский рекорд: " + newcomer.AmateurRecord, 26, UiKit.Gold, -480f, y - 20f, 700f);

            DossierKit.Heading(content, "Анкета", 110f, 330f, 600f);
            DossierKit.Pair(content, "Телосложение", BodyTypeNames.Get(newcomer.Body), 110f, 280f);
            DossierKit.Pair(content, "Вес", newcomer.WeightKg + " кг", 110f, 235f);
            DossierKit.Pair(content, "Рост", newcomer.HeightCm + " см", 110f, 190f);
            DossierKit.Pair(content, "Стиль", StyleNames.Get(newcomer.Style), 110f, 145f);
            DossierKit.Pair(content, "Статус", save.Student == null ? "Свободен, ждёт тренера" : "Набор закрыт", 110f, 100f);

            DossierKit.Heading(content, "Характеристики", 110f, 40f, 600f);
            string[] names = StatNames.Ru;
            for (int i = 0; i < 6; i++)
            {
                UiKit.StatBar(content, names[i], newcomer.Stats.Get((StatType)i), new Vector2(0.5f, 0.5f), new Vector2(620f, 40f), new Vector2(430f, -10f - i * 44f));
            }

            bool closed = save.Student != null;
            bool canTake = !closed && onTake != null;
            string buttonText = closed ? "Набор закрыт: у вас уже есть ученик" : "Взять в ученики";
            UiKit.ButtonAt(content, "TakeButton", buttonText, canTake ? () => onTake(newcomer) : (System.Action)null,
                new Vector2(0.5f, 0.5f), new Vector2(560f, 76f), new Vector2(430f, -360f), canTake ? UiKit.Red : UiKit.PanelLight, 30).interactable = canTake;
            TutorialManagerHint();
        }

        private static void TutorialManagerHint()
        {
            SasTeam.Tutorial.TutorialManager.Instance?.Hint("newcomer_take");
        }
    }
}
