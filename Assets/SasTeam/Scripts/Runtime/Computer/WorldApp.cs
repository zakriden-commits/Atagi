using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.Tutorial;
using SasTeam.UI;
using SasTeam.World;

namespace SasTeam.Computer
{
    /// <summary>
    /// Приложение «Мир бокса»: вымышленный спортивный сайт.
    /// Вкладки: новости с фото, лиги и рейтинги, эфиры и пресс-конференции (счётчики меняются),
    /// уведомления с контрактами на 1–3 боя.
    /// </summary>
    public class WorldApp
    {
        private readonly RectTransform content;
        private readonly GameSave save;
        private readonly Action<ContractData> onAccept;
        private readonly Action<ContractData> onDecline;
        private readonly List<LiveCounter> counters = new List<LiveCounter>();
        private readonly System.Random rng = new System.Random();
        private string tab = "news";
        private string selectedLeague;
        private float tickTimer;
        private TextMeshProUGUI liveViewersText;
        private int liveViewers;

        private class LiveCounter
        {
            public TextMeshProUGUI Label;
            public NewsArticle Article;
        }

        /// <summary>Создать сайт внутри окна.</summary>
        public WorldApp(RectTransform parent, GameSave gameSave, Action<ContractData> accept, Action<ContractData> decline)
        {
            content = parent;
            save = gameSave;
            onAccept = accept;
            onDecline = decline;
            GameConfig config = GameManager.Instance.Config;
            WorldSimulation.EnsureInitialized(save, config, GameManager.Instance.Rng);
            ContractGenerator.EnsureOffers(config, save, GameManager.Instance.Rng);
            LeagueData current = WorldSimulation.CurrentLeague(config, save);
            selectedLeague = current != null ? current.Id : "";
            Show("news");
        }

        /// <summary>Периодическое обновление счётчиков просмотров (раз в секунду).</summary>
        public void Tick(float dt)
        {
            tickTimer += dt;
            if (tickTimer < 1f) return;
            tickTimer = 0f;
            foreach (LiveCounter c in counters)
            {
                if (c.Label == null || c.Article == null) continue;
                c.Article.Views += rng.Next(3, 45);
                c.Label.text = "Просмотров: " + FormatViews(c.Article.Views);
            }
            if (liveViewersText != null)
            {
                liveViewers = Mathf.Max(1200, liveViewers + rng.Next(-180, 240));
                liveViewersText.text = "Сейчас смотрят: " + FormatViews(liveViewers);
            }
        }

        private void Show(string newTab)
        {
            tab = newTab;
            UiKit.Clear(content);
            counters.Clear();
            liveViewersText = null;
            BuildTabs();

            switch (tab)
            {
                case "leagues": BuildLeagues(); break;
                case "broadcasts": BuildBroadcasts(); break;
                case "offers": BuildOffers(); break;
                default: BuildNews(); break;
            }
        }

        private void BuildTabs()
        {
            int offers = CountOffers();
            string[] keys = { "news", "leagues", "broadcasts", "offers" };
            string[] labels = { "Новости", "Лиги и рейтинги", "Эфиры и бои", "Уведомления (" + offers + ")" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                Color color = key == tab ? UiKit.Red : UiKit.PanelLight;
                UiKit.ButtonAt(content, "Tab_" + key, labels[i], () => Show(key), new Vector2(0f, 1f), new Vector2(300f, 56f), new Vector2(160f + i * 310f, -40f), color, 24);
            }
        }

        // ------------------------- Новости -------------------------

        private void BuildNews()
        {
            var list = new List<NewsArticle>();
            foreach (NewsArticle a in save.News)
            {
                if (a.Category == "Новости") list.Add(a);
            }
            RectTransform scroll = UiKit.ScrollList(content, "News", new Vector2(0.5f, 0.5f), new Vector2(1360f, 640f), new Vector2(0f, -40f), 10f);
            if (list.Count == 0)
            {
                UiKit.Label(UiKit.ListRow(scroll, 60f, UiKit.PanelLight), "Text", "Новостей пока нет. Проведите бой — и здесь появятся репортажи с реальными кадрами.", 24f, UiKit.Grey, TextAlignmentOptions.Left).margin = new Vector4(16, 4, 16, 4);
                return;
            }
            foreach (NewsArticle a in list)
            {
                AddArticleRow(scroll, a, 150f);
            }
        }

        private void AddArticleRow(RectTransform parent, NewsArticle a, float height)
        {
            RectTransform row = UiKit.ListRow(parent, height, UiKit.PanelLight);
            UiKit.ImageAt(row, "Photo", UiKit.PhotoOrPlaceholder(a.PhotoPath), new Vector2(0f, 0.5f), new Vector2(200f, height - 20f), new Vector2(120f, 0f), Color.white);
            UiKit.Label(row, "Title", a.Title, 27f, a.IsHot ? UiKit.Gold : UiKit.White, TextAlignmentOptions.TopLeft).margin = new Vector4(240, 14, 16, 0);
            UiKit.Label(row, "Body", a.Body, 21f, UiKit.Grey, TextAlignmentOptions.BottomLeft).margin = new Vector4(240, 0, 260, 42);
            TextMeshProUGUI views = UiKit.LabelAt(row, "Views", "Просмотров: " + FormatViews(a.Views), 22f, UiKit.Gold, TextAlignmentOptions.Right, new Vector2(1f, 0f), new Vector2(340f, 36f), new Vector2(-18f, 14f));
            views.raycastTarget = false;
            UiKit.LabelAt(row, "Meta", a.Category + " · лига: " + LeagueName(a.LeagueId) + " · день " + a.Day, 20f, UiKit.Grey, TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(480f, 30f), new Vector2(-18f, -18f));
            counters.Add(new LiveCounter { Label = views, Article = a });
        }

        // ------------------------- Лиги -------------------------

        private void BuildLeagues()
        {
            GameConfig config = GameManager.Instance.Config;
            var leagues = WorldSimulation.SortedLeagues(config);
            for (int i = 0; i < leagues.Count; i++)
            {
                LeagueData l = leagues[i];
                Color c = l.Id == selectedLeague ? UiKit.Red : UiKit.PanelLight;
                string id = l.Id;
                UiKit.ButtonAt(content, "League_" + l.Id, (i + 1) + ". " + l.Name, () => { selectedLeague = id; Show("leagues"); },
                    new Vector2(0f, 1f), new Vector2(262f, 56f), new Vector2(160f + i * 268f, -110f), c, 22);
            }

            LeagueData current = FindSelected(leagues);
            if (current == null) return;
            LeagueState state = WorldSimulation.FindLeagueState(save, current.Id);
            string desc = current.Description + " Уровень лиги: " + current.Tier + " из 5.";
            UiKit.Paragraph(content, "Desc", desc, 24f, UiKit.Grey, new Vector2(0.5f, 1f), new Vector2(1340f, 60f), new Vector2(0f, -190f));

            RectTransform table = UiKit.ScrollList(content, "Table", new Vector2(0.5f, 0.5f), new Vector2(1360f, 520f), new Vector2(0f, -60f), 6f);
            var rows = new List<(string name, int rating, string record, string style, float weight, bool player)>();
            if (state != null)
            {
                foreach (FighterState f in state.Fighters)
                {
                    rows.Add((f.Name + (f.IsChampion ? " (чемпион)" : ""), f.Rating, f.Wins + "–" + f.Losses, f.Style, f.WeightKg, false));
                }
            }
            if (save.Progress.CurrentLeagueId == current.Id && save.Student != null)
            {
                FighterProfile s = save.Student;
                rows.Add(("ВАШ БОЕЦ: " + s.ShortName, WorldSimulation.PlayerRating(save), s.ProRecord.Replace(":", "–"), StyleNames.Get(s.Style), s.WeightKg, true));
            }
            rows.Sort((a, b) => b.rating.CompareTo(a.rating));
            UiKit.Label(UiKit.ListRow(table, 44f, UiKit.RedDark), "Header", "    #      Боец                                   Рейтинг       Рекорд       Стиль                    Вес", 22f, UiKit.White, TextAlignmentOptions.Left);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                Color bg = r.player ? new Color(0.45f, 0.05f, 0.07f, 0.95f) : (i % 2 == 0 ? UiKit.PanelLight : UiKit.Panel);
                RectTransform row = UiKit.ListRow(table, 44f, bg);
                string text = (i + 1).ToString().PadRight(6) + r.name.PadRight(40) + r.rating.ToString().PadRight(14) + r.record.PadRight(14) + r.style.PadRight(26) + Mathf.RoundToInt(r.weight) + " кг";
                UiKit.Label(row, "Text", text, 21f, r.player ? UiKit.Gold : UiKit.White, TextAlignmentOptions.Left).margin = new Vector4(14, 2, 14, 2);
            }
        }

        private LeagueData FindSelected(System.Collections.Generic.List<LeagueData> leagues)
        {
            foreach (LeagueData l in leagues)
            {
                if (l.Id == selectedLeague) return l;
            }
            return leagues.Count > 0 ? leagues[0] : null;
        }

        // ------------------------- Эфиры -------------------------

        private void BuildBroadcasts()
        {
            RectTransform live = UiKit.Place(content, "Live", new Color(0.4f, 0.03f, 0.05f, 0.95f), new Vector2(0.5f, 1f), new Vector2(1340f, 90f), new Vector2(0f, -150f));
            UiKit.LabelAt(live, "Badge", "● ЭФИР", 30f, UiKit.White, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(200f, 50f), new Vector2(120f, 0f)).fontStyle = FontStyles.Bold;
            UiKit.LabelAt(live, "Name", LiveTitle(), 26f, UiKit.White, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(680f, 50f), new Vector2(470f, 0f));
            liveViewers = 2000 + rng.Next(0, 4000);
            liveViewersText = UiKit.LabelAt(live, "Viewers", "Сейчас смотрят: " + FormatViews(liveViewers), 26f, UiKit.Gold, TextAlignmentOptions.Right, new Vector2(1f, 0.5f), new Vector2(360f, 50f), new Vector2(-30f, 0f));

            RectTransform scroll = UiKit.ScrollList(content, "Broadcasts", new Vector2(0.5f, 0.5f), new Vector2(1360f, 560f), new Vector2(0f, -100f), 10f);
            bool any = false;
            foreach (NewsArticle a in save.News)
            {
                if (a.Category != "Прямой эфир" && a.Category != "Пресс-конференция") continue;
                any = true;
                AddArticleRow(scroll, a, 150f);
            }
            if (!any)
            {
                UiKit.Label(UiKit.ListRow(scroll, 60f, UiKit.PanelLight), "Text", "Эфиров пока нет. После боя здесь появятся прямые эфиры и пресс-конференции.", 24f, UiKit.Grey, TextAlignmentOptions.Left).margin = new Vector4(16, 4, 16, 4);
            }
            TutorialManager.Instance?.Hint("world_broadcasts");
        }

        private string LiveTitle()
        {
            foreach (NewsArticle a in save.News)
            {
                if (a.Category == "Прямой эфир") return a.Title;
            }
            return "Ожидание ближайшего вечера бокса";
        }

        // ------------------------- Уведомления (контракты) -------------------------

        private void BuildOffers()
        {
            RectTransform scroll = UiKit.ScrollList(content, "Offers", new Vector2(0.5f, 0.5f), new Vector2(1360f, 660f), new Vector2(0f, -40f), 12f);
            if (save.Progress.ActiveContractId != "" && GameManager.Instance.ActiveContract != null)
            {
                ContractData active = GameManager.Instance.ActiveContract;
                RectTransform activeRow = UiKit.ListRow(scroll, 90f, new Color(0.4f, 0.03f, 0.05f, 0.95f));
                UiKit.Label(activeRow, "Text", "Активный контракт: бой " + (save.Progress.ContractIndex + 1) + " из " + active.FightsCount + " против " + active.Opponents[Mathf.Min(save.Progress.ContractIndex, active.Opponents.Count - 1)].FullName + ". Следующий бой назначит тренер в зале.", 24f, UiKit.White, TextAlignmentOptions.Left).margin = new Vector4(18, 6, 18, 6);
            }

            int shown = 0;
            foreach (ContractData c in save.Contracts)
            {
                if (c.Accepted || c.Declined) continue;
                shown++;
                BuildOfferCard(scroll, c);
            }
            if (shown == 0)
            {
                UiKit.Label(UiKit.ListRow(scroll, 60f, UiKit.PanelLight), "Text", "Новых предложений нет. Предложения приходят в течение недели.", 24f, UiKit.Grey, TextAlignmentOptions.Left).margin = new Vector4(16, 4, 16, 4);
            }
            TutorialManager.Instance?.Hint("world_offers");
        }

        private void BuildOfferCard(RectTransform parent, ContractData c)
        {
            RectTransform card = UiKit.ListRow(parent, 300f, UiKit.PanelLight);
            UiKit.Label(card, "Header", "Контракт на " + c.FightsCount + (c.FightsCount == 1 ? " бой" : " боя") + " · " + c.LeagueName + (c.IsTitleFight ? " · ТИТУЛЬНЫЙ БОЙ" : "") + " · призовые " + c.PrizeMoney + " $", 26f, UiKit.Gold, TextAlignmentOptions.TopLeft).margin = new Vector4(18, 12, 18, 0);
            FighterProfile first = c.Opponents.Count > 0 ? c.Opponents[0] : null;
            if (first != null)
            {
                string opp = "Соперник: " + first.FullName + " · рекорд " + first.ProRecord + " · " + first.WeightKg + " кг (" + ContractGenerator.WeightClass(first.WeightKg) + " категория) · рост " + first.HeightCm + " см · стиль: " + StyleNames.Get(first.Style) + " · средний показатель " + Mathf.RoundToInt(first.Stats.Average);
                UiKit.Paragraph(card, "Opponent", opp, 22f, UiKit.White, new Vector2(0.5f, 1f), new Vector2(1000f, 60f), new Vector2(-170f, -90f)).alignment = TextAlignmentOptions.TopLeft;
            }
            if (c.Opponents.Count > 1)
            {
                string more = "Далее по контракту: " + string.Join("; ", c.Opponents.GetRange(1, c.Opponents.Count - 1).ConvertAll(o => o.FullName + " (" + o.WeightKg + " кг, средний " + Mathf.RoundToInt(o.Stats.Average) + ")"));
                UiKit.Paragraph(card, "More", more, 20f, UiKit.Grey, new Vector2(0.5f, 1f), new Vector2(1000f, 40f), new Vector2(-170f, -160f)).alignment = TextAlignmentOptions.TopLeft;
            }
            UiKit.Paragraph(card, "Terms", "Ваш вес: " + Mathf.RoundToInt(save.Student != null ? save.Student.WeightKg : 0) + " кг. Средний показатель вашего бойца: " + (save.Student != null ? Mathf.RoundToInt(save.Student.Stats.Average).ToString() : "—") + ".", 20f, UiKit.Grey, new Vector2(0.5f, 1f), new Vector2(1000f, 40f), new Vector2(-170f, -205f)).alignment = TextAlignmentOptions.TopLeft;

            bool canAccept = save.Student != null && save.Progress.ActiveContractId == "";
            string acceptText = save.Student == null ? "Нужен ученик" : (save.Progress.ActiveContractId != "" ? "Уже есть контракт" : "Принять");
            UiKit.ButtonAt(card, "Accept", acceptText, canAccept ? () => AcceptOffer(c) : (Action)null, new Vector2(1f, 0.5f), new Vector2(200f, 60f), new Vector2(-230f, 30f), canAccept ? UiKit.Green : UiKit.PanelLight, 24).interactable = canAccept;
            UiKit.ButtonAt(card, "Decline", "Отклонить", () => onDecline?.Invoke(c), new Vector2(1f, 0.5f), new Vector2(200f, 60f), new Vector2(-30f, 30f), UiKit.PanelLight, 24);
        }

        private void AcceptOffer(ContractData c)
        {
            if (save.Student == null || save.Progress.ActiveContractId != "") return;
            c.Accepted = true;
            GameManager.Instance.SetActiveContract(c);
            onAccept?.Invoke(c);
        }

        // ------------------------- Вспомогательные -------------------------

        private int CountOffers()
        {
            int n = 0;
            foreach (ContractData c in save.Contracts)
            {
                if (!c.Accepted && !c.Declined) n++;
            }
            return n;
        }

        private string LeagueName(string id)
        {
            LeagueData l = WorldSimulation.FindLeague(GameManager.Instance.Config, id);
            return l != null ? l.Name : "—";
        }

        /// <summary>Просмотры в читаемом виде: 1 200, 45 300, 1.2 млн.</summary>
        public static string FormatViews(int views)
        {
            if (views >= 1000000) return (views / 1000000f).ToString("0.0") + " млн";
            if (views >= 10000) return (views / 1000f).ToString("0") + " тыс.";
            return views.ToString("N0").Replace(',', ' ');
        }
    }
}
